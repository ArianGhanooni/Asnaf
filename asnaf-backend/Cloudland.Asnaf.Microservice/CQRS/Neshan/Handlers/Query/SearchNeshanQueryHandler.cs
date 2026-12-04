using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;
using Cloudland.Asnaf.Microservice.Services;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Neshan.Handlers.Query;

public sealed class SearchNeshanQueryHandler(INeshanProxyService neshanProxyService)
    : IRequestHandler<SearchNeshanQuery, NeshanSearchResultDTO>
{
    public Task<NeshanSearchResultDTO> Handle(SearchNeshanQuery request, CancellationToken cancellationToken)
        => neshanProxyService.SearchAsync(request.Term, request.Latitude, request.Longitude, cancellationToken);
}
