using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;
using Cloudland.Asnaf.Microservice.Services;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Neshan.Handlers.Query;

public sealed class ReverseGeocodeQueryHandler(INeshanProxyService neshanProxyService)
    : IRequestHandler<ReverseGeocodeQuery, NeshanReverseResultDTO?>
{
    public Task<NeshanReverseResultDTO?> Handle(ReverseGeocodeQuery request, CancellationToken cancellationToken)
        => neshanProxyService.ReverseAsync(request.Latitude, request.Longitude, cancellationToken);
}
