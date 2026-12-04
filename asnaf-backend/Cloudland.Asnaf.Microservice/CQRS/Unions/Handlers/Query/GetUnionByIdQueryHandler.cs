using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Queries;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Handlers.Query;

public sealed class GetUnionByIdQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Union> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Constant> constantRepository,
    IRepository<UserInspector> userInspectorRepository)
    : AsnafBaseHandler<Union, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetUnionByIdQuery, UnionDTO?>
{
    public async Task<UnionDTO?> Handle(GetUnionByIdQuery request, CancellationToken cancellationToken)
    {
        var singleQuery = _repository.SingleResultQuery()
            .AndFilter(u => !u.hidden && u.Id == request.Id)
            .Include(q => q.Include(u => u.UserUnions))
            .Include(q => q.Include(u => u.UserInspectors))
            .Include(q => q.Include(u => u.Shops));

        var union = await _repository.SingleOrDefaultAsync(singleQuery, cancellationToken);
        if (union == null)
        {
            return null;
        }

        var dto = _mapper.Map<UnionDTO>(union);
        if (union.UnionCategoryConstantId.HasValue)
        {
            var catQuery = constantRepository.SingleResultQuery().AndFilter(c => c.Id == union.UnionCategoryConstantId.Value && !c.hidden);
            var category = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);
            if (category != null)
            {
                dto.CategoryTitle = category.title ?? string.Empty;
                dto.CategoryCode = category.ConstantValue ?? string.Empty;
            }
        }

        var allUnionsInspectorsCount = (await userInspectorRepository.SearchAsync(
            userInspectorRepository.MultipleResultQuery()
                .AndFilter(ui => !ui.hidden && !ui.Disabled && ui.desc == "ALL_UNIONS"),
            cancellationToken))
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var unionSpecificInspectorsCount = union.UserInspectors
            .Where(ui => !ui.hidden && !ui.Disabled && ui.desc != "ALL_UNIONS")
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var unionUsersCount = union.UserUnions
            .Where(uu => !uu.hidden && !uu.Disabled)
            .Select(uu => uu.BaseProfileId)
            .Distinct()
            .Count();

        dto.UsersCount = unionUsersCount + unionSpecificInspectorsCount + allUnionsInspectorsCount;
        dto.ActiveMembersCount = union.Shops.Count(s => !s.hidden && !s.Disabled);
        dto.ActiveWarningsCount = union.Shops.Count(s => !s.hidden && (s.CurrentStatus == "warning" || s.CurrentStatus == "warning_1" || s.CurrentStatus == "warning_2"));
        dto.SealedCount = union.Shops.Count(s => !s.hidden && s.CurrentStatus == "sealed");
        return dto;
    }
}
