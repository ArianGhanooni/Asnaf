using Cloudland.Asnaf.DTO;
using MediatR;

namespace Cloudland.Asnaf.Microservice.CQRS.Neshan.Queries;

public sealed record GetNeshanDirectionQuery(
    double OriginLatitude,
    double OriginLongitude,
    double DestinationLatitude,
    double DestinationLongitude,
    string VehicleType = "car",
    bool WithTraffic = true,
    bool Alternative = true) : IRequest<NeshanDirectionResultDTO>;
