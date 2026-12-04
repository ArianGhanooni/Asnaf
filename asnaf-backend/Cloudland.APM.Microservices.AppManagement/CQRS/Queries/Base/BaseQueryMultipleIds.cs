using MediatR;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Queries.Base;

public record BaseQueryMultipleIds<T, PK>(PK Id1, PK Id2, PK Id3, PK Id4) : IRequest<T>;

