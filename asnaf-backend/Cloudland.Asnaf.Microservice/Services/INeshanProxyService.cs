using Cloudland.Asnaf.DTO;

namespace Cloudland.Asnaf.Microservice.Services;

public interface INeshanProxyService
{
    Task<NeshanReverseResultDTO?> ReverseAsync(double lat, double lng, CancellationToken ct);
    Task<NeshanSearchResultDTO> SearchAsync(string term, double? lat, double? lng, CancellationToken ct);
    Task<NeshanDirectionResultDTO> GetDirectionAsync(
        double originLat,
        double originLng,
        double destLat,
        double destLng,
        string vehicleType,
        bool withTraffic,
        bool alternative,
        CancellationToken ct);
}
