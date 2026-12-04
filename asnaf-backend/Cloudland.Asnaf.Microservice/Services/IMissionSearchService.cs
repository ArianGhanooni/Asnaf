namespace Cloudland.Asnaf.Microservice.Services;

public interface IMissionSearchService
{
    Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchMissionIdsAsync(
        string query,
        CancellationToken cancellationToken = default);

    Task IndexMissionByIdAsync(Guid missionId, CancellationToken cancellationToken = default);

    Task DeleteMissionAsync(Guid missionId, CancellationToken cancellationToken = default);

    Task<int> ReindexAllMissionsAsync(CancellationToken cancellationToken = default);

    Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchAuditTraceIdsAsync(
        string query,
        CancellationToken cancellationToken = default);

    Task<(List<Guid> MatchedIds, bool UsedElasticsearch)> SearchVoidedMissionIdsAsync(
        string query,
        CancellationToken cancellationToken = default);
}
