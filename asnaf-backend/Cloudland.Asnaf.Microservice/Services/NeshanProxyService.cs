using System.Globalization;
using System.Text.Json;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.Extensions;
using EntityFrameworkCore.Repository.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class NeshanProxyService(
    HttpClient httpClient,
    IOptions<NeshanOptions> options,
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IDistributedCache distributedCache,
    ILogger<NeshanProxyService> logger) : INeshanProxyService
{
    private const string NeighborhoodsConstantValue = "NEIGHBORHOODS";
    private const string MapSearchSettingsRootCode = "MAP_SEARCH_SETTINGS";
    private const string MapSearchCacheKey = "asnaf:map-search-settings";
    private static readonly TimeSpan SettingsCacheDuration = TimeSpan.FromSeconds(60);

    public async Task<NeshanReverseResultDTO?> ReverseAsync(double lat, double lng, CancellationToken ct)
    {
        if (!GeoCoordinateValidator.IsValidCoordinate(lat, lng))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(options.Value.ServiceKey))
        {
            logger.LogWarning("Neshan ServiceKey is not configured.");
            return null;
        }

        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        var url = string.Create(CultureInfo.InvariantCulture, $"{baseUrl}/v5/reverse?lat={lat}&lng={lng}");
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Api-Key", options.Value.ServiceKey);

        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            logger.LogWarning("Neshan reverse geocoding failed for ({Lat},{Lng}): {Message}", lat, lng, ex.Message);
            return null;
        }

        var body = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        var dto = new NeshanReverseResultDTO
        {
            FormattedAddress = GetString(root, "formatted_address"),
            Neighbourhood = GetString(root, "neighbourhood"),
            MunicipalityZone = GetString(root, "municipality_zone"),
            City = GetString(root, "city"),
            State = GetString(root, "state"),
            Place = GetString(root, "place"),
            RouteName = GetString(root, "route_name"),
            RouteType = GetString(root, "route_type"),
            Status = GetString(root, "status")
        };

        if (root.TryGetProperty("in_traffic_zone", out var inTz) && inTz.ValueKind is JsonValueKind.True or JsonValueKind.False)
            dto.InTrafficZone = inTz.GetBoolean();
        if (root.TryGetProperty("in_odd_even_zone", out var inOe) && inOe.ValueKind is JsonValueKind.True or JsonValueKind.False)
            dto.InOddEvenZone = inOe.GetBoolean();

        if (!string.IsNullOrWhiteSpace(dto.Neighbourhood))
        {
            dto.MatchedConstantNeighborhoodId = await MatchNeighborhoodAsync(dto.Neighbourhood, ct);
        }

        return dto;
    }

    public async Task<NeshanSearchResultDTO> SearchAsync(string term, double? lat, double? lng, CancellationToken ct)
    {
        var result = new NeshanSearchResultDTO();
        if (string.IsNullOrWhiteSpace(term))
        {
            return result;
        }

        var mapSettings = await LoadMapSearchSettingsAsync(ct);
        var targetLat = lat.HasValue && GeoCoordinateValidator.IsValidCoordinate(lat.Value, lng ?? 0)
            ? lat.Value
            : mapSettings.DefaultCenterLat;
        var targetLng = lng.HasValue && GeoCoordinateValidator.IsValidCoordinate(lat ?? 0, lng.Value)
            ? lng.Value
            : mapSettings.DefaultCenterLng;

        if (!string.IsNullOrWhiteSpace(options.Value.ServiceKey))
        {
            var baseUrl = options.Value.BaseUrl.TrimEnd('/');
            var encodedTerm = Uri.EscapeDataString(term.Trim());
            var url = string.Create(CultureInfo.InvariantCulture, $"{baseUrl}/v1/search?term={encodedTerm}&lat={targetLat}&lng={targetLng}");

            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Api-Key", options.Value.ServiceKey);

            try
            {
                var response = await httpClient.SendAsync(request, ct);
                if (response.IsSuccessStatusCode)
                {
                    var body = await response.Content.ReadAsStringAsync(ct);
                    result = ParseSearchResponse(body);
                    if (result.Items.Count > 0)
                    {
                        return result;
                    }
                }
                else
                {
                    logger.LogWarning("Neshan search returned HTTP {StatusCode} for term '{Term}', switching to configured Nominatim search.",
                        (int)response.StatusCode, term);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning("Neshan search failed for term '{Term}': {Message}", term, ex.Message);
            }
        }
        else
        {
            logger.LogWarning("Neshan ServiceKey is not configured; using configured Nominatim search.");
        }

        return await SearchNominatimAsync(term.Trim(), mapSettings, ct);
    }

    private async Task<NeshanSearchResultDTO> SearchNominatimAsync(
        string cleanTerm,
        (string NominatimUrl, string UserAgent, string DefaultCityName, double DefaultCenterLat, double DefaultCenterLng, string Viewbox, string CountryCodes, string AcceptLanguage, int SearchLimit) mapSettings,
        CancellationToken ct)
    {
        var withCity = !string.IsNullOrWhiteSpace(mapSettings.DefaultCityName)
            && !cleanTerm.Contains(mapSettings.DefaultCityName, StringComparison.OrdinalIgnoreCase)
            ? $"{cleanTerm} {mapSettings.DefaultCityName}"
            : cleanTerm;

        var items = await QueryNominatimAsync(withCity, mapSettings, bounded: true, ct);
        if (items.Count == 0 && !string.Equals(withCity, cleanTerm, StringComparison.Ordinal))
        {
            items = await QueryNominatimAsync(cleanTerm, mapSettings, bounded: true, ct);
        }
        if (items.Count == 0)
        {
            items = await QueryNominatimAsync(withCity, mapSettings, bounded: false, ct);
        }

        return new NeshanSearchResultDTO
        {
            Count = items.Count,
            Items = items
        };
    }

    private async Task<List<NeshanSearchItemDTO>> QueryNominatimAsync(
        string queryText,
        (string NominatimUrl, string UserAgent, string DefaultCityName, double DefaultCenterLat, double DefaultCenterLng, string Viewbox, string CountryCodes, string AcceptLanguage, int SearchLimit) mapSettings,
        bool bounded,
        CancellationToken ct)
    {
        var baseUrl = mapSettings.NominatimUrl.TrimEnd('/');
        var qs = $"format=json&addressdetails=1&accept-language={Uri.EscapeDataString(mapSettings.AcceptLanguage)}"
            + $"&countrycodes={Uri.EscapeDataString(mapSettings.CountryCodes)}"
            + $"&viewbox={Uri.EscapeDataString(mapSettings.Viewbox)}"
            + $"&limit={mapSettings.SearchLimit.ToString(CultureInfo.InvariantCulture)}"
            + $"&q={Uri.EscapeDataString(queryText)}";
        if (bounded)
        {
            qs += "&bounded=1";
        }

        var url = $"{baseUrl}?{qs}";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.TryAddWithoutValidation("User-Agent", mapSettings.UserAgent);

        try
        {
            var resp = await httpClient.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                logger.LogWarning("Nominatim search returned HTTP {StatusCode} for query '{Query}'.",
                    (int)resp.StatusCode, queryText);
                return [];
            }

            var body = await resp.Content.ReadAsStringAsync(ct);
            return ParseNominatimResponse(body);
        }
        catch (Exception ex)
        {
            logger.LogWarning("Nominatim search failed for query '{Query}': {Message}", queryText, ex.Message);
            return [];
        }
    }

    private static List<NeshanSearchItemDTO> ParseNominatimResponse(string body)
    {
        var list = new List<NeshanSearchItemDTO>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind != JsonValueKind.Array)
                return list;

            foreach (var elem in doc.RootElement.EnumerateArray())
            {
                var latStr = GetString(elem, "lat");
                var lonStr = GetString(elem, "lon");
                if (!double.TryParse(latStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lat) ||
                    !double.TryParse(lonStr, NumberStyles.Float, CultureInfo.InvariantCulture, out var lng) ||
                    !GeoCoordinateValidator.IsValidCoordinate(lat, lng))
                {
                    continue;
                }

                var displayName = GetString(elem, "display_name") ?? string.Empty;
                var explicitName = GetString(elem, "name");
                var title = !string.IsNullOrWhiteSpace(explicitName)
                    ? explicitName.Trim()
                    : displayName.Split(',', '،')[0].Trim();

                string? neighbourhood = null;
                string? region = null;
                if (elem.TryGetProperty("address", out var addrElem) && addrElem.ValueKind == JsonValueKind.Object)
                {
                    neighbourhood = GetString(addrElem, "neighbourhood")
                        ?? GetString(addrElem, "suburb")
                        ?? GetString(addrElem, "quarter")
                        ?? GetString(addrElem, "residential");
                    region = GetString(addrElem, "city_district")
                        ?? GetString(addrElem, "borough")
                        ?? GetString(addrElem, "county")
                        ?? GetString(addrElem, "city");
                }

                var dedupKey = string.Create(CultureInfo.InvariantCulture, $"{title}|{Math.Round(lat, 5)}|{Math.Round(lng, 5)}");
                if (!seen.Add(dedupKey))
                {
                    continue;
                }

                list.Add(new NeshanSearchItemDTO
                {
                    Title = title,
                    Address = displayName,
                    Neighbourhood = neighbourhood,
                    Region = region,
                    Type = GetString(elem, "type"),
                    Category = GetString(elem, "class"),
                    Latitude = lat,
                    Longitude = lng
                });
            }
        }
        catch
        {
            // Ignore malformed JSON gracefully
        }
        return list;
    }

    private sealed record MapSearchSettingsCache(
        string NominatimUrl,
        string UserAgent,
        string DefaultCityName,
        double DefaultCenterLat,
        double DefaultCenterLng,
        string Viewbox,
        string CountryCodes,
        string AcceptLanguage,
        int SearchLimit);

    private async Task<(string NominatimUrl, string UserAgent, string DefaultCityName, double DefaultCenterLat, double DefaultCenterLng, string Viewbox, string CountryCodes, string AcceptLanguage, int SearchLimit)> LoadMapSearchSettingsAsync(
        CancellationToken ct)
    {
        try
        {
            var cachedJson = await distributedCache.GetStringAsync(MapSearchCacheKey, ct);
            if (!string.IsNullOrWhiteSpace(cachedJson))
            {
                var cached = JsonSerializer.Deserialize<MapSearchSettingsCache>(cachedJson);
                if (cached is not null)
                {
                    return (cached.NominatimUrl, cached.UserAgent, cached.DefaultCityName, cached.DefaultCenterLat, cached.DefaultCenterLng, cached.Viewbox, cached.CountryCodes, cached.AcceptLanguage, cached.SearchLimit);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache read failed for {CacheKey}; falling back to database.", MapSearchCacheKey);
        }

        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId == null && c.ConstantValue == MapSearchSettingsRootCode);
        var root = await constantRepository.SingleOrDefaultAsync(rootQuery, ct)
            ?? throw new InvalidOperationException($"تنظیمات ریشه '{MapSearchSettingsRootCode}' در جدول tblConstant یافت نشد.");

        var childrenQuery = constantRepository.MultipleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ParentId == root.Id);
        var children = await constantRepository.SearchAsync(childrenQuery, ct);

        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var child in children)
        {
            var key = !string.IsNullOrWhiteSpace(child.desc) ? child.desc.Trim() : (child.title?.Trim() ?? string.Empty);
            if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(child.ConstantValue))
            {
                map[key] = child.ConstantValue.Trim();
            }
        }

        static string Req(Dictionary<string, string> dict, string key) =>
            dict.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val)
                ? val
                : throw new InvalidOperationException($"کلید تنظیمات '{key}' زیر '{MapSearchSettingsRootCode}' در جدول tblConstant یافت نشد.");

        static double ReqDouble(Dictionary<string, string> dict, string key)
        {
            var raw = Req(dict, key);
            return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : throw new InvalidOperationException($"مقدار عددی نامعتبر '{raw}' برای کلید '{key}'.");
        }

        static int ReqInt(Dictionary<string, string> dict, string key)
        {
            var raw = Req(dict, key);
            return int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : throw new InvalidOperationException($"مقدار صحیح نامعتبر '{raw}' برای کلید '{key}'.");
        }

        var loaded = (
            NominatimUrl: Req(map, "MAP_FALLBACK_NOMINATIM_URL"),
            UserAgent: Req(map, "MAP_FALLBACK_USER_AGENT"),
            DefaultCityName: Req(map, "MAP_DEFAULT_CITY_NAME"),
            DefaultCenterLat: ReqDouble(map, "MAP_DEFAULT_CENTER_LAT"),
            DefaultCenterLng: ReqDouble(map, "MAP_DEFAULT_CENTER_LNG"),
            Viewbox: Req(map, "MAP_VIEWBOX"),
            CountryCodes: Req(map, "MAP_COUNTRY_CODES"),
            AcceptLanguage: Req(map, "MAP_ACCEPT_LANGUAGE"),
            SearchLimit: ReqInt(map, "MAP_SEARCH_LIMIT")
        );

        var toCache = new MapSearchSettingsCache(
            loaded.NominatimUrl, loaded.UserAgent, loaded.DefaultCityName,
            loaded.DefaultCenterLat, loaded.DefaultCenterLng, loaded.Viewbox,
            loaded.CountryCodes, loaded.AcceptLanguage, loaded.SearchLimit);
        try
        {
            await distributedCache.SetStringAsync(
                MapSearchCacheKey,
                JsonSerializer.Serialize(toCache),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = SettingsCacheDuration },
                ct);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Distributed cache write failed for {CacheKey}.", MapSearchCacheKey);
        }
        return loaded;
    }

    private static NeshanSearchResultDTO ParseSearchResponse(string body)
    {
        var result = new NeshanSearchResultDTO();
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            if (root.TryGetProperty("count", out var countProp) && countProp.TryGetInt32(out var count))
                result.Count = count;

            if (root.TryGetProperty("items", out var itemsProp) && itemsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var itemElem in itemsProp.EnumerateArray())
                {
                    var item = new NeshanSearchItemDTO
                    {
                        Title = GetString(itemElem, "title") ?? string.Empty,
                        Address = GetString(itemElem, "address") ?? string.Empty,
                        Neighbourhood = GetString(itemElem, "neighbourhood"),
                        Region = GetString(itemElem, "region"),
                        Type = GetString(itemElem, "type"),
                        Category = GetString(itemElem, "category")
                    };

                    if (itemElem.TryGetProperty("location", out var loc))
                    {
                        if (loc.TryGetProperty("y", out var latProp) && latProp.TryGetDouble(out var y))
                            item.Latitude = y;
                        if (loc.TryGetProperty("x", out var lngProp) && lngProp.TryGetDouble(out var x))
                            item.Longitude = x;
                    }

                    result.Items.Add(item);
                }
            }
        }
        catch
        {
            // fallback
        }
        return result;
    }

    private async Task<Guid?> MatchNeighborhoodAsync(string neighbourhoodName, CancellationToken ct)
    {
        try
        {
            var rootsQuery = constantRepository.MultipleResultQuery()
                .AndFilter(c => !c.hidden &&
                    (c.ConstantValue == NeighborhoodsConstantValue ||
                     (c.ConstantValue != null && c.ConstantValue.StartsWith("REG_"))));
            var roots = (await constantRepository.SearchAsync(rootsQuery, ct)).ToList();
            var parentIds = roots.Select(c => c.Id).ToList();

            if (parentIds.Count == 0) return null;

            var normalized = NormalizeNeighborhoodKey(neighbourhoodName);
            if (string.IsNullOrWhiteSpace(normalized)) return null;

            var childrenQuery = constantRepository.MultipleResultQuery()
                .AndFilter(c => c.ParentId.HasValue && parentIds.Contains(c.ParentId.Value) && !c.hidden && !c.Disabled);
            var constants = await constantRepository.SearchAsync(childrenQuery, ct);

            // 1. Exact match after normalization
            var exact = constants.FirstOrDefault(c => NormalizeNeighborhoodKey(c.title) == normalized);
            if (exact != null) return exact.Id;

            // 2. Partial match
            var matched = constants.FirstOrDefault(c =>
            {
                var key = NormalizeNeighborhoodKey(c.title);
                if (string.IsNullOrEmpty(key)) return false;
                return key.Contains(normalized, StringComparison.Ordinal) ||
                       normalized.Contains(key, StringComparison.Ordinal);
            });

            return matched?.Id;
        }
        catch (Exception ex)
        {
            logger.LogWarning("MatchNeighborhood failed: {Message}", ex.Message);
            return null;
        }
    }

    private static string NormalizeNeighborhoodKey(string? value)
    {
        return (value ?? string.Empty)
            .CleanPersianText()
            .NormalizeDigits()
            .Replace("\u200c", string.Empty)
            .Replace(" ", string.Empty)
            .Trim();
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (element.TryGetProperty(propertyName, out var prop) && prop.ValueKind == JsonValueKind.String)
            return prop.GetString();
        return null;
    }

    public async Task<NeshanDirectionResultDTO> GetDirectionAsync(
        double originLat,
        double originLng,
        double destLat,
        double destLng,
        string vehicleType,
        bool withTraffic,
        bool alternative,
        CancellationToken ct)
    {
        var result = new NeshanDirectionResultDTO();
        if (!GeoCoordinateValidator.IsValidCoordinate(originLat, originLng) ||
            !GeoCoordinateValidator.IsValidCoordinate(destLat, destLng))
        {
            result.Status = "INVALID_COORDINATES";
            return result;
        }

        if (string.IsNullOrWhiteSpace(options.Value.ServiceKey))
        {
            logger.LogWarning("Neshan ServiceKey is not configured for direction routing.");
            result.Status = "MISSING_SERVICE_KEY";
            return result;
        }

        var normalizedType = string.Equals(vehicleType, "motorcycle", StringComparison.OrdinalIgnoreCase)
            ? "motorcycle"
            : "car";
        var endpointPath = withTraffic ? "/v4/direction" : "/v4/direction/no-traffic";
        var baseUrl = options.Value.BaseUrl.TrimEnd('/');
        var altParam = alternative ? "true" : "false";
        var url = string.Create(
            CultureInfo.InvariantCulture,
            $"{baseUrl}{endpointPath}?type={normalizedType}&origin={originLat},{originLng}&destination={destLat},{destLng}&alternative={altParam}");

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Api-Key", options.Value.ServiceKey);

        try
        {
            var response = await httpClient.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "Neshan direction returned HTTP {StatusCode} for ({OLat},{OLng}) -> ({DLat},{DLng})",
                    (int)response.StatusCode,
                    originLat,
                    originLng,
                    destLat,
                    destLng);
                result.Status = $"HTTP_{(int)response.StatusCode}";
                return result;
            }

            var body = await response.Content.ReadAsStringAsync(ct);
            return ParseDirectionResponse(body);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                "Neshan direction failed for ({OLat},{OLng}) -> ({DLat},{DLng}): {Message}",
                originLat,
                originLng,
                destLat,
                destLng,
                ex.Message);
            result.Status = "ERROR";
            return result;
        }
    }

    private static NeshanDirectionResultDTO ParseDirectionResponse(string body)
    {
        var result = new NeshanDirectionResultDTO { Status = "OK" };
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (!root.TryGetProperty("routes", out var routesProp) || routesProp.ValueKind != JsonValueKind.Array)
            {
                return result;
            }

            foreach (var routeElem in routesProp.EnumerateArray())
            {
                var routeDto = new NeshanDirectionRouteDTO();
                if (routeElem.TryGetProperty("overview_polyline", out var polyElem) &&
                    polyElem.ValueKind == JsonValueKind.Object)
                {
                    var pts = GetString(polyElem, "points") ?? string.Empty;
                    routeDto.EncodedPolyline = pts;
                    routeDto.Coordinates = DecodePolyline(pts);
                }

                if (routeElem.TryGetProperty("legs", out var legsElem) &&
                    legsElem.ValueKind == JsonValueKind.Array)
                {
                    var summaries = new List<string>();
                    foreach (var legElem in legsElem.EnumerateArray())
                    {
                        var legSummary = GetString(legElem, "summary");
                        if (!string.IsNullOrWhiteSpace(legSummary))
                        {
                            summaries.Add(legSummary);
                        }

                        if (legElem.TryGetProperty("distance", out var distElem) &&
                            distElem.ValueKind == JsonValueKind.Object)
                        {
                            if (distElem.TryGetProperty("value", out var dv) && dv.TryGetDouble(out var distVal))
                                routeDto.DistanceMeters += distVal;
                            var dt = GetString(distElem, "text");
                            if (!string.IsNullOrWhiteSpace(dt) && string.IsNullOrWhiteSpace(routeDto.DistanceText))
                                routeDto.DistanceText = dt;
                        }

                        if (legElem.TryGetProperty("duration", out var durElem) &&
                            durElem.ValueKind == JsonValueKind.Object)
                        {
                            if (durElem.TryGetProperty("value", out var duv) && duv.TryGetDouble(out var durVal))
                                routeDto.DurationSeconds += durVal;
                            var dut = GetString(durElem, "text");
                            if (!string.IsNullOrWhiteSpace(dut) && string.IsNullOrWhiteSpace(routeDto.DurationText))
                                routeDto.DurationText = dut;
                        }

                        if (legElem.TryGetProperty("steps", out var stepsElem) &&
                            stepsElem.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var stepElem in stepsElem.EnumerateArray())
                            {
                                var stepDto = new NeshanDirectionStepDTO
                                {
                                    Name = GetString(stepElem, "name") ?? string.Empty,
                                    Instruction = GetString(stepElem, "instruction") ?? string.Empty,
                                    Type = GetString(stepElem, "type") ?? string.Empty,
                                    Modifier = GetString(stepElem, "modifier"),
                                    EncodedPolyline = GetString(stepElem, "polyline") ?? string.Empty
                                };

                                if (stepElem.TryGetProperty("bearing_after", out var baProp) &&
                                    baProp.TryGetInt32(out var ba))
                                {
                                    stepDto.BearingAfter = ba;
                                }

                                if (stepElem.TryGetProperty("distance", out var sDist) &&
                                    sDist.ValueKind == JsonValueKind.Object)
                                {
                                    if (sDist.TryGetProperty("value", out var sdv) && sdv.TryGetDouble(out var sdVal))
                                        stepDto.DistanceMeters = sdVal;
                                    stepDto.DistanceText = GetString(sDist, "text") ?? string.Empty;
                                }

                                if (stepElem.TryGetProperty("duration", out var sDur) &&
                                    sDur.ValueKind == JsonValueKind.Object)
                                {
                                    if (sDur.TryGetProperty("value", out var sduv) && sduv.TryGetDouble(out var sduVal))
                                        stepDto.DurationSeconds = sduVal;
                                    stepDto.DurationText = GetString(sDur, "text") ?? string.Empty;
                                }

                                if (stepElem.TryGetProperty("start_location", out var startLoc) &&
                                    startLoc.ValueKind == JsonValueKind.Array &&
                                    startLoc.GetArrayLength() >= 2)
                                {
                                    // Neshan returns [lng, lat] in start_location
                                    if (startLoc[0].TryGetDouble(out var sLng) && startLoc[1].TryGetDouble(out var sLat))
                                    {
                                        stepDto.StartLatitude = sLat;
                                        stepDto.StartLongitude = sLng;
                                    }
                                }

                                routeDto.Steps.Add(stepDto);
                            }
                        }
                    }

                    routeDto.Summary = string.Join(" - ", summaries);
                }

                result.Routes.Add(routeDto);
            }
        }
        catch
        {
            result.Status = "PARSE_ERROR";
        }
        return result;
    }

    private static List<double[]> DecodePolyline(string encoded)
    {
        var poly = new List<double[]>();
        if (string.IsNullOrEmpty(encoded))
            return poly;

        int index = 0, len = encoded.Length;
        int lat = 0, lng = 0;

        while (index < len)
        {
            int b, shift = 0, result = 0;
            do
            {
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20 && index < len);
            int dlat = ((result & 1) != 0 ? ~(result >> 1) : (result >> 1));
            lat += dlat;

            shift = 0;
            result = 0;
            do
            {
                if (index >= len) break;
                b = encoded[index++] - 63;
                result |= (b & 0x1f) << shift;
                shift += 5;
            } while (b >= 0x20 && index < len);
            int dlng = ((result & 1) != 0 ? ~(result >> 1) : (result >> 1));
            lng += dlng;

            poly.Add([Math.Round(lat / 1E5, 6), Math.Round(lng / 1E5, 6)]);
        }

        return poly;
    }
}
