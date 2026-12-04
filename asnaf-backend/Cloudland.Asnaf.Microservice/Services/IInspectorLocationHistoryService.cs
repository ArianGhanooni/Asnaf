namespace Cloudland.Asnaf.Microservice.Services;

public interface IInspectorLocationHistoryService
{
    Task RecordLocationAsync(
        Guid inspectorId,
        Guid baseProfileId,
        Guid userId,
        string? inspectorName,
        double latitude,
        double longitude,
        DateTime recordedAtUtc,
        CancellationToken cancellationToken = default);
}
