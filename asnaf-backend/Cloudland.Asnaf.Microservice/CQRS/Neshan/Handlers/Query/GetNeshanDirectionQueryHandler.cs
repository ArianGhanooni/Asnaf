using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;
using Cloudland.Asnaf.Microservice.Services;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Neshan.Handlers.Query;

public sealed class GetNeshanDirectionQueryHandler(INeshanProxyService neshanProxyService)
    : IRequestHandler<GetNeshanDirectionQuery, NeshanDirectionResultDTO>
{
    public Task<NeshanDirectionResultDTO> Handle(GetNeshanDirectionQuery request, CancellationToken cancellationToken)
        => neshanProxyService.GetDirectionAsync(
            request.OriginLatitude,
            request.OriginLongitude,
            request.DestinationLatitude,
            request.DestinationLongitude,
            request.VehicleType,
            request.WithTraffic,
            request.Alternative,
            cancellationToken);
}
