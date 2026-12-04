using Cloudland.APM.DTO;
using Elastic.Clients.Elasticsearch;
using Elastic.Transport;

namespace Cloudland.APM.Microservices.AppPermissionManagement.Extensions;

public static class ElasticsearchExtensions
{
    public static void AddElasticsearch(this IServiceCollection services, IConfiguration configuration)
    {
        var url = configuration["elasticsearch:url"];
        var defaultIndex = configuration["elasticsearch:index"];

        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            services.AddSingleton(new ElasticsearchClient());
            return;
        }

        var settings = new ElasticsearchClientSettings(uri)
            .PrettyJson()
            .EnableHttpCompression()
            .ServerCertificateValidationCallback((_, _, _, _) => true);

        if (!string.IsNullOrWhiteSpace(defaultIndex))
        {
            settings.DefaultIndex(defaultIndex);
        }

        var userName = configuration["elasticsearch:userName"];
        var password = configuration["elasticsearch:password"];
        if (!string.IsNullOrEmpty(userName) && !string.IsNullOrEmpty(password))
        {
            settings.Authentication(new BasicAuthentication(userName, password));
        }

        AddDefaultMappings(settings);
        var client = new ElasticsearchClient(settings);
        services.AddSingleton(client);
    }

    private static void AddDefaultMappings(ElasticsearchClientSettings settings)
    {
        settings.DefaultMappingFor<ConstantDTO>(m => m
            .IndexName(nameof(ConstantDTO).ToLower())
            .IdProperty(p => p.Id));
    }
}