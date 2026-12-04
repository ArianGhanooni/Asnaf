using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;

public sealed record SearchNeshanQuery(string Term, double? Latitude = null, double? Longitude = null) : IRequest<NeshanSearchResultDTO>;
