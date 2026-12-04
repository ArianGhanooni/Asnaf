using Elastic.Clients.Elasticsearch;
using Elastic.Transport;

namespace Cloudland.Asnaf.Microservice.Extensions;

public static class ElasticsearchExtensions
{
    public static void AddAsnafElasticsearch(this IServiceCollection services, IConfiguration configuration)
    {
        var url = configuration["elasticsearch:url"]
            ?? configuration["Elasticsearch:NodeUris:0"];

        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return;
        }

        var defaultIndex = configuration["elasticsearch:missionsIndex"]
            ?? configuration["elasticsearch:index"]
            ?? "asnaf-missions";

        var settings = new ElasticsearchClientSettings(uri)
            .DefaultIndex(defaultIndex)
            .EnableHttpCompression()
            .RequestTimeout(TimeSpan.FromSeconds(10))
            .ServerCertificateValidationCallback((_, _, _, _) => true);

        var apiKeyId = configuration["Elasticsearch:Credentials:ApiKeyId"];
        var apiKey = configuration["Elasticsearch:Credentials:ApiKey"];
        var username = configuration["elasticsearch:userName"];
        var password = configuration["elasticsearch:password"];

        if (!string.IsNullOrWhiteSpace(apiKeyId) && !string.IsNullOrWhiteSpace(apiKey))
        {
            settings.Authentication(new ApiKey(Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes($"{apiKeyId}:{apiKey}"))));
        }
        else if (!string.IsNullOrWhiteSpace(apiKey))
        {
            settings.Authentication(new ApiKey(apiKey));
        }
        else if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
        {
            settings.Authentication(new BasicAuthentication(username, password));
        }

        services.AddSingleton(new ElasticsearchClient(settings));
    }
}
