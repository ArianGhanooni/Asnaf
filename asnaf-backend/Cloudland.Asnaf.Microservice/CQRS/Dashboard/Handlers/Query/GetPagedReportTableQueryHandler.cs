using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.APM.Utils.Calendar;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Dashboard.Queries;
using Cloudland.Asnaf.Microservice.CQRS.Inspectors.Queries;
using Cloudland.Asnaf.Microservice.CQRS.Missions.Queries;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Microservice.Services;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Dashboard.Handlers.Query;

public sealed class GetPagedReportTableQueryHandler(
    IMediator mediator,
    IMissionSearchService missionSearchService)
    : IRequestHandler<GetPagedReportTableQuery, PagedReportTableDTO>
{
    private static readonly HashSet<string> WarningStatuses =
        ["warning_72h", "warning_1", "warning"];

    private static readonly HashSet<string> EnforcementStatuses =
        ["amaken_secondary", "warning_2", "seal_requested", "seal_ordered", "readySeal", "sealed", "unsealed", "dismissed"];

    public async Task<PagedReportTableDTO> Handle(GetPagedReportTableQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var key = (request.TableKey ?? string.Empty).Trim().ToLowerInvariant();
        var cleanSearch = (request.Search ?? string.Empty).Trim().NormalizePersian();

        var searchTokens = string.IsNullOrWhiteSpace(cleanSearch)
            ? []
            : cleanSearch.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        bool usedElasticsearch = false;
        HashSet<Guid>? elasticMissionIds = null;
        if (searchTokens.Length > 0 && key is "registered_missions" or "completed_inspections")
        {
            var esResult = await missionSearchService.SearchMissionIdsAsync(cleanSearch, cancellationToken);
            usedElasticsearch = esResult.UsedElasticsearch;
            if (esResult.UsedElasticsearch)
            {
                elasticMissionIds = esResult.MatchedIds.ToHashSet();
            }
        }

        List<object> items;

        switch (key)
        {
            case "violations":
            case "warnings":
            case "enforcement":
            {
                var shops = await mediator.Send(new GetShopsQuery(request.UnionId), cancellationToken);
                var filtered = shops.AsEnumerable();

                if (key == "warnings")
                {
                    filtered = filtered.Where(s => s.CurrentStatus != null && WarningStatuses.Contains(s.CurrentStatus));
                }
                else if (key == "enforcement")
                {
                    filtered = filtered.Where(s => s.CurrentStatus != null && EnforcementStatuses.Contains(s.CurrentStatus));
                }

                filtered = FilterByUnionInspectorRegionDate(
                    filtered,
                    s => s.UnionName,
                    s => s.InspectorFullName,
                    s => s.NeighborhoodName ?? s.BusinessUnitAddress,
                    s => JalaliDateHelper.ToJalaliDateString(s.CreateAt),
                    request);

                if (searchTokens.Length > 0)
                {
                    filtered = filtered.Where(s => MatchesFullText(searchTokens,
                        s.BusinessUnitName, s.OperatorFullName, s.OperatorNationalCode,
                        s.OperatorPhoneNumber, s.UnionName, s.NeighborhoodName,
                        s.BusinessUnitAddress, s.InspectorFullName, s.InspectionReasonTitle, s.CurrentStatus));
                }

                items = filtered.Cast<object>().ToList();
                break;
            }

            case "registered_missions":
            case "completed_inspections":
            {
                var pagedMissions = await mediator.Send(
                    new GetPagedMissionsQuery(
                        Page: page,
                        PageSize: pageSize,
                        FromDatePersian: request.FromDatePersian,
                        ToDatePersian: request.ToDatePersian,
                        Status: null,
                        UnionId: request.UnionId,
                        UnionName: request.UnionName,
                        InspectorName: request.InspectorName,
                        RegionName: request.RegionName,
                        Search: cleanSearch,
                        MissionKind: key == "completed_inspections" ? "units" : null),
                    cancellationToken);

                return new PagedReportTableDTO
                {
                    Items = pagedMissions.Items.Cast<object>().ToList(),
                    TotalCount = pagedMissions.TotalCount,
                    Page = pagedMissions.Page,
                    PageSize = pagedMissions.PageSize,
                    TotalPages = pagedMissions.TotalPages,
                    SearchEngineUsed = pagedMissions.SearchEngineUsed,
                };
            }

            case "live_inspectors":
            case "inspector_gps":
            case "inspectors_performance":
            {
                var inspectors = await mediator.Send(new GetInspectorsMonitoringQuery(), cancellationToken);
                var filtered = inspectors.AsEnumerable();

                if (!string.IsNullOrWhiteSpace(request.UnionName) && request.UnionName != "all")
                {
                    var u = request.UnionName.NormalizePersian();
                    filtered = filtered.Where(i => (i.UnionName ?? string.Empty).NormalizePersian().Contains(u, StringComparison.OrdinalIgnoreCase));
                }
                if (!string.IsNullOrWhiteSpace(request.InspectorName) && request.InspectorName != "all")
                {
                    var ins = request.InspectorName.NormalizePersian();
                    filtered = filtered.Where(i => i.FullName.NormalizePersian().Contains(ins, StringComparison.OrdinalIgnoreCase));
                }
                if (searchTokens.Length > 0)
                {
                    filtered = filtered.Where(i => MatchesFullText(searchTokens,
                        i.FullName, i.PhoneNumber, i.NationalCode, i.UnionName));
                }

                items = filtered.Cast<object>().ToList();
                break;
            }

            case "repeat_offenders":
            {
                var shops = await mediator.Send(new GetShopsQuery(request.UnionId), cancellationToken);
                var grouped = shops
                    .GroupBy(s => !string.IsNullOrWhiteSpace(s.OperatorNationalCode)
                        ? s.OperatorNationalCode.Trim()
                        : $"{s.BusinessUnitName}|{s.OperatorFullName}")
                    .Where(g => g.Count() > 1)
                    .Select(g =>
                    {
                        var first = g.OrderByDescending(x => x.CreateAt).First();
                        return new RepeatOffenderReportItemDTO
                        {
                            IdentifierKey = g.Key,
                            ShopName = first.BusinessUnitName ?? string.Empty,
                            OperatorFullName = first.OperatorFullName ?? string.Empty,
                            OperatorNationalCode = first.OperatorNationalCode ?? string.Empty,
                            OperatorPhoneNumber = first.OperatorPhoneNumber ?? string.Empty,
                            UnionName = first.UnionName ?? string.Empty,
                            NeighborhoodName = first.NeighborhoodName ?? string.Empty,
                            TotalCasesCount = g.Count(),
                            WarningsCount = g.Count(x => x.CurrentStatus != null && WarningStatuses.Contains(x.CurrentStatus)),
                            SealedCount = g.Count(x => x.CurrentStatus == "sealed"),
                            DismissedOrUnsealedCount = g.Count(x => x.CurrentStatus is "dismissed" or "unsealed"),
                            LatestStatus = first.CurrentStatus ?? string.Empty,
                            LastIncidentDatePersian = JalaliDateHelper.ToJalaliDateString(first.CreateAt),
                        };
                    });

                grouped = FilterByUnion(grouped, r => r.UnionName, request);
                items = FilterGeneric(
                    grouped,
                    searchTokens,
                    r => [r.ShopName, r.OperatorFullName, r.OperatorNationalCode, r.UnionName, r.NeighborhoodName, r.LatestStatus]);
                break;
            }

            default:
            {
                var overview = await mediator.Send(
                    new GetAdminReportsQuery(request.UnionId, request.FromDatePersian, request.ToDatePersian),
                    cancellationToken);

                items = key switch
                {
                    "regional_coverage" => FilterGeneric(
                        overview.NeighborhoodCoverages,
                        searchTokens,
                        r => [r.DistrictName, r.NeighborhoodName]),
                    "sla_aging" => FilterGeneric(
                        FilterByUnion(FilterByInspector(overview.SlaAgingItems, r => r.InspectorName, request), r => r.UnionName, request),
                        searchTokens,
                        r => [r.ShopName, r.OperatorName, r.UnionName, r.NeighborhoodName, r.CurrentStatus, r.InspectorName]),
                    "monthly_trends" => FilterGeneric(
                        overview.MonthlyTrends,
                        searchTokens,
                        r => [r.Month]),
                    "unions_performance" => FilterGeneric(
                        FilterByUnion(overview.UnionPerformances, r => r.UnionName, request),
                        searchTokens,
                        r => [r.UnionName, r.CategoryTitle, r.PresidentName]),
                    "financial_resolutions" => FilterGeneric(
                        FilterByUnion(overview.FinancialResolutions, r => r.UnionName, request),
                        searchTokens,
                        r => [r.ShopName, r.OperatorFullName, r.UnionName, r.ResolutionTitle, r.PaymentCode, r.LetterNo]),
                    _ => []
                };
                break;
            }
        }

        var totalCount = items.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var safePage = Math.Min(page, totalPages);
        var pagedItems = items
            .Skip((safePage - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedReportTableDTO
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = pageSize,
            TotalPages = totalPages,
            SearchEngineUsed = usedElasticsearch,
        };
    }

    private static List<object> FilterGeneric<T>(
        IEnumerable<T> source,
        string[] tokens,
        Func<T, IEnumerable<string?>> fieldsSelector)
    {
        if (tokens.Length == 0) return source.Cast<object>().ToList();
        return source
            .Where(item => MatchesFullText(tokens, fieldsSelector(item).ToArray()))
            .Cast<object>()
            .ToList();
    }

    private static IEnumerable<T> FilterByUnion<T>(
        IEnumerable<T> source,
        Func<T, string?> unionSelector,
        GetPagedReportTableQuery request)
    {
        if (string.IsNullOrWhiteSpace(request.UnionName) || request.UnionName == "all") return source;
        var target = request.UnionName.NormalizePersian();
        return source.Where(item =>
            (unionSelector(item) ?? string.Empty).NormalizePersian().Contains(target, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<T> FilterByInspector<T>(
        IEnumerable<T> source,
        Func<T, string?> inspectorSelector,
        GetPagedReportTableQuery request)
    {
        if (string.IsNullOrWhiteSpace(request.InspectorName) || request.InspectorName == "all") return source;
        var target = request.InspectorName.NormalizePersian();
        return source.Where(item =>
            (inspectorSelector(item) ?? string.Empty).NormalizePersian().Contains(target, StringComparison.OrdinalIgnoreCase));
    }

    private static IEnumerable<T> FilterByUnionInspectorRegionDate<T>(
        IEnumerable<T> source,
        Func<T, string?> unionSelector,
        Func<T, string?> inspectorSelector,
        Func<T, string?> regionSelector,
        Func<T, string?> dateSelector,
        GetPagedReportTableQuery request)
    {
        var result = FilterByUnion(source, unionSelector, request);
        result = FilterByInspector(result, inspectorSelector, request);

        if (!string.IsNullOrWhiteSpace(request.RegionName) && request.RegionName != "all")
        {
            var reg = request.RegionName.NormalizePersian();
            result = result.Where(item =>
                (regionSelector(item) ?? string.Empty).NormalizePersian().Contains(reg, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(request.FromDatePersian) || !string.IsNullOrWhiteSpace(request.ToDatePersian))
        {
            var from = (request.FromDatePersian ?? string.Empty).NormalizePersian().Replace('-', '/');
            var to = (request.ToDatePersian ?? string.Empty).NormalizePersian().Replace('-', '/');
            result = result.Where(item =>
            {
                var d = (dateSelector(item) ?? string.Empty).NormalizePersian().Replace('-', '/');
                if (string.IsNullOrWhiteSpace(d)) return true;
                if (!string.IsNullOrWhiteSpace(from) && string.CompareOrdinal(d, from) < 0) return false;
                if (!string.IsNullOrWhiteSpace(to) && string.CompareOrdinal(d, to) > 0) return false;
                return true;
            });
        }

        return result;
    }

    private static bool MatchesFullText(string[] tokens, params string?[] fields)
    {
        var combined = string.Join(" ", fields.Where(f => !string.IsNullOrWhiteSpace(f)))
            .NormalizePersian()
            .ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(combined)) return false;
        return tokens.All(t => combined.Contains(t.ToLowerInvariant(), StringComparison.Ordinal));
    }
}

internal static class ReportStringExtensions
{
    public static string NormalizePersian(this string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        return value
            .Replace('ي', 'ی')
            .Replace('ك', 'ک')
            .Replace('\u200c', ' ')
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3').Replace('۴', '4')
            .Replace('۵', '5').Replace('۶', '6').Replace('۷', '7').Replace('۸', '8').Replace('۹', '9')
            .Replace('٠', '0').Replace('١', '1').Replace('٢', '2').Replace('٣', '3').Replace('٤', '4')
            .Replace('٥', '5').Replace('٦', '6').Replace('٧', '7').Replace('٨', '8').Replace('٩', '9')
            .Trim();
    }
}
