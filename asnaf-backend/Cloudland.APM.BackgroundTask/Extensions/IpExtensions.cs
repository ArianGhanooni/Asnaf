using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using Cloudland.APM.DTO;

namespace Cloudland.APM.BackgroundTask.Extensions;

public class IpApiClient(HttpClient httpClient, IConfiguration configuration)
{
public async Task<IPApiResponseDTO?> Get(string? ipAddress, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(ipAddress)) return null;

        var baseUrl = (configuration["IpApi:BaseUrl"] ?? "https://ip-api.com").TrimEnd('/');
        var route = $"{baseUrl}/json/{ipAddress}";
        var response = await httpClient.GetFromJsonAsync<IPApiResponseDTO>(route, ct);
        return response;
    }
}