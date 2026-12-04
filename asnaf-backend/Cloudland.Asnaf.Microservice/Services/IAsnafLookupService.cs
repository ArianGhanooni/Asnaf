using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Models;

namespace Cloudland.Asnaf.Microservice.Services;

public interface IAsnafLookupService
{
    Task<Guid> ResolveRegionIdAsync(Guid? providedId, CancellationToken ct);
    Task<Guid> ResolvePriorityIdAsync(Guid? providedId, CancellationToken ct);
    Task<Guid> ResolvePriorityByCodeAsync(string priorityCode, CancellationToken ct);
    Task<Guid> ResolveMissionStatusConstantIdAsync(string statusKey, CancellationToken ct);
    Task<Guid?> ResolveCurrentBaseProfileIdAsync(CancellationToken ct);
    Task<Guid?> ResolveBaseProfileIdAsync(Guid providedId, CancellationToken ct);
    Task<List<ShopDTO>> EnrichShopsAsync(List<Shop> shops, CancellationToken ct);
    Task<List<MissionDTO>> EnrichMissionsAsync(List<Mission> missions, CancellationToken ct, bool includeTraces = true);
}
