using System.Security.Cryptography.X509Certificates;
using Raven.Client.Documents;
using Raven.Client.Documents.Operations.Expiration;

namespace Cloudland.Asnaf.Microservice.Services;

public sealed class InspectorLocationHistoryDocument
{
    public string Id { get; set; } = string.Empty;
    public Guid InspectorId { get; set; }
    public Guid BaseProfileId { get; set; }
    public Guid UserId { get; set; }
    public string? InspectorName { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime RecordedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
}

public sealed class InspectorLocationHistoryService : IInspectorLocationHistoryService, IDisposable
{
    private readonly IDocumentStore? _store;
    private readonly ILogger<InspectorLocationHistoryService> _logger;
    private bool _expirationConfigured;

    public InspectorLocationHistoryService(
        IConfiguration configuration,
        ILogger<InspectorLocationHistoryService> logger)
    {
        _logger = logger;

        var url = configuration["RavenSettings:Urls:0"] ?? configuration["RavenDb:Url"];
        var database = configuration["RavenSettings:DatabaseName"] ?? configuration["RavenDb:DatabaseName"];
        var certPath = configuration["RavenSettings:CertFilePath"] ?? configuration["RavenDb:CertPath"];
        var certPassword = configuration["RavenSettings:CertPassword"] ?? configuration["RavenDb:CertPassword"];

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(database))
        {
            _logger.LogInformation("RavenDB is not configured; inspector location history will not be archived to RavenDB.");
            return;
        }

        try
        {
            var docStore = new DocumentStore
            {
                Urls = [url],
                Database = database
            };

            if (!string.IsNullOrWhiteSpace(certPath))
            {
                var resolvedCertPath = Path.IsPathRooted(certPath)
                    ? certPath
                    : Path.Combine(AppContext.BaseDirectory, certPath);

                if (File.Exists(resolvedCertPath))
                {
                    docStore.Certificate = string.IsNullOrEmpty(certPassword)
                        ? X509CertificateLoader.LoadPkcs12FromFile(resolvedCertPath, null)
                        : X509CertificateLoader.LoadPkcs12FromFile(resolvedCertPath, certPassword);
                }
                else
                {
                    _logger.LogWarning("RavenDB certificate file not found at {CertPath}; attempting connection without client cert.", resolvedCertPath);
                }
            }

            docStore.Initialize();
            _store = docStore;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to initialize RavenDB DocumentStore for inspector location history.");
        }
    }

    public async Task RecordLocationAsync(
        Guid inspectorId,
        Guid baseProfileId,
        Guid userId,
        string? inspectorName,
        double latitude,
        double longitude,
        DateTime recordedAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (_store == null) return;

        try
        {
            if (!_expirationConfigured)
            {
                _expirationConfigured = true;
                try
                {
                    await _store.Maintenance.SendAsync(
                        new ConfigureExpirationOperation(new ExpirationConfiguration
                        {
                            Disabled = false,
                            DeleteFrequencyInSec = 3600
                        }),
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Could not configure RavenDB expiration operation (may already be enabled).");
                }
            }

            var expiresAt = recordedAtUtc.AddDays(7);
            var doc = new InspectorLocationHistoryDocument
            {
                Id = $"InspectorLocations/{inspectorId}/{recordedAtUtc.Ticks}",
                InspectorId = inspectorId,
                BaseProfileId = baseProfileId,
                UserId = userId,
                InspectorName = inspectorName,
                Latitude = latitude,
                Longitude = longitude,
                RecordedAtUtc = recordedAtUtc,
                ExpiresAtUtc = expiresAt
            };

            using var session = _store.OpenAsyncSession();
            await session.StoreAsync(doc, doc.Id, cancellationToken);
            session.Advanced.GetMetadataFor(doc)[Raven.Client.Constants.Documents.Metadata.Expires] =
                expiresAt.ToString("O");
            await session.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to store inspector {InspectorId} location in RavenDB.", inspectorId);
        }
    }

    public void Dispose()
    {
        _store?.Dispose();
    }
}
