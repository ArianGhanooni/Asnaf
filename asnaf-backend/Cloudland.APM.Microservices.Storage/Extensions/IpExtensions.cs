using Microsoft.Extensions.Configuration;
using cloudland.APM.DTO.JsonObjects;

namespace cloudland.APM.Microservices.Storage.Extensions;

public sealed class IpApiClient(HttpClient httpClient, IConfiguration configuration)
{
public async Task<IpApiResponse?> Get(string? ipAddress, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(ipAddress)) return null;

        var baseUrl = (configuration["IpApi:BaseUrl"] ?? "https://ip-api.com").TrimEnd('/');
        var route = $"{baseUrl}/json/{ipAddress}";
        var response = await httpClient.GetFromJsonAsync<IpApiResponse>(route, ct);
        return response;
    }
}