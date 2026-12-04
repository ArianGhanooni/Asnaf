using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.UserUnions.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Handlers.Query;

public sealed class GetUserUnionsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<Constant> constantRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetUserUnionsQuery, List<UserUnionDTO>>
{
    public async Task<List<UserUnionDTO>> Handle(GetUserUnionsQuery request, CancellationToken cancellationToken)
    {
        var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);

        var unionsMultiQuery = _repository.MultipleResultQuery()
            .AndFilter(uu => !uu.hidden && uu.Union != null && !uu.Union.hidden && uu.BaseProfile != null && !uu.BaseProfile.hidden)
            .Include(q => q.Include(uu => uu.Union))
            .Include(q => q.Include(uu => uu.BaseProfile));

        var inspectorsMultiQuery = userInspectorRepository.MultipleResultQuery()
            .AndFilter(ui => !ui.hidden && ui.Union != null && !ui.Union.hidden && ui.BaseProfile != null && !ui.BaseProfile.hidden)
            .Include(q => q.Include(ui => ui.Union))
            .Include(q => q.Include(ui => ui.BaseProfile));

        if (scopedUnionId.HasValue)
        {
            if (scopedUnionId.Value == Guid.Empty)
            {
                return [];
            }
            unionsMultiQuery.AndFilter(uu => uu.UnionId == scopedUnionId.Value);
            inspectorsMultiQuery.AndFilter(ui => ui.UnionId == scopedUnionId.Value || ui.desc == "ALL_UNIONS");
        }
        else if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
        {
            unionsMultiQuery.AndFilter(uu => uu.UnionId == request.UnionId.Value);
            inspectorsMultiQuery.AndFilter(ui => ui.UnionId == request.UnionId.Value || ui.desc == "ALL_UNIONS");
        }

        var unionEntities = (await _repository.SearchAsync(unionsMultiQuery, cancellationToken)).ToList();
        var inspectorEntities = (await userInspectorRepository.SearchAsync(inspectorsMultiQuery, cancellationToken)).ToList();

        var categoryIds = unionEntities
            .Select(e => e.Union?.UnionCategoryConstantId)
            .Concat(inspectorEntities.Select(e => e.Union?.UnionCategoryConstantId))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var categoriesMap = new Dictionary<Guid, string>();
        if (categoryIds.Count > 0)
        {
            var constQuery = constantRepository.MultipleResultQuery().AndFilter(c => categoryIds.Contains(c.Id));
            var constants = await constantRepository.SearchAsync(constQuery, cancellationToken);
            foreach (var c in constants)
            {
                categoriesMap[c.Id] = c.title ?? string.Empty;
            }
        }

        var fusionUsersMap = await unionIdentityService.GetAllFusionUsersAsync();

        var result = new List<UserUnionDTO>(unionEntities.Count + inspectorEntities.Count);

        UserUnionDTO MapAndEnrich(object entity, Union? union, BaseProfile? profile)
        {
            var dto = _mapper.Map<UserUnionDTO>(entity);
            if (entity is UserInspector ui && ui.desc == "ALL_UNIONS")
            {
                dto.IsAllUnions = true;
            }
            if (union?.UnionCategoryConstantId is { } catId && categoriesMap.TryGetValue(catId, out var catTitle))
            {
                dto.UnionCategoryTitle = catTitle;
            }
            if (profile != null && fusionUsersMap.TryGetValue(profile.FusionUserId, out var fInfo))
            {
                if (!string.IsNullOrWhiteSpace(fInfo.Username))
                {
                    dto.Username = fInfo.Username;
                }
                if (!string.IsNullOrWhiteSpace(fInfo.Role))
                {
                    dto.RoleKey = fInfo.Role;
                    dto.RoleTitle = UnionIdentityService.ResolvePersianRoleTitle(fInfo.Role);
                }
            }
            if (string.IsNullOrWhiteSpace(dto.RoleTitle) || dto.RoleTitle == "بازرس" || dto.RoleTitle == "کاربر")
            {
                dto.RoleTitle = UnionIdentityService.ResolvePersianRoleTitle(dto.RoleKey);
            }
            return dto;
        }

        foreach (var entity in unionEntities)
        {
            result.Add(MapAndEnrich(entity, entity.Union, entity.BaseProfile));
        }

        foreach (var entity in inspectorEntities)
        {
            result.Add(MapAndEnrich(entity, entity.Union, entity.BaseProfile));
        }

        return result.OrderByDescending(u => u.CreatedAt).ToList();
    }
}
