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

public sealed class GetUserUnionByIdQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<Constant> constantRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetUserUnionByIdQuery, UserUnionDTO?>
{
    public async Task<UserUnionDTO?> Handle(GetUserUnionByIdQuery request, CancellationToken cancellationToken)
    {
        var unionUserQuery = _repository.SingleResultQuery()
            .AndFilter(uu => !uu.hidden && uu.Id == request.Id)
            .Include(q => q.Include(uu => uu.Union))
            .Include(q => q.Include(uu => uu.BaseProfile));
        var userUnion = await _repository.SingleOrDefaultAsync(unionUserQuery, cancellationToken);

        UserInspector? inspector = null;
        if (userUnion == null)
        {
            var inspectorQuery = userInspectorRepository.SingleResultQuery()
                .AndFilter(ui => !ui.hidden && ui.Id == request.Id)
                .Include(q => q.Include(ui => ui.Union))
                .Include(q => q.Include(ui => ui.BaseProfile));
            inspector = await userInspectorRepository.SingleOrDefaultAsync(inspectorQuery, cancellationToken);
        }

        if (userUnion == null && inspector == null)
        {
            return null;
        }

        var union = userUnion?.Union ?? inspector?.Union;
        var profile = userUnion?.BaseProfile ?? inspector?.BaseProfile;
        var unionId = userUnion?.UnionId ?? inspector!.UnionId;

        var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
        if (scopedUnionId.HasValue && scopedUnionId.Value != unionId)
        {
            throw new UnauthorizedAccessException("شما مجوز مشاهده کاربر این اتحادیه را ندارید.");
        }

        var dto = userUnion != null
            ? _mapper.Map<UserUnionDTO>(userUnion)
            : _mapper.Map<UserUnionDTO>(inspector!);

        if (union?.UnionCategoryConstantId is { } catId)
        {
            var catQuery = constantRepository.SingleResultQuery().AndFilter(c => c.Id == catId);
            var constant = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);
            dto.UnionCategoryTitle = constant?.title ?? string.Empty;
        }

        if (profile != null)
        {
            var fusionUsers = await unionIdentityService.GetAllFusionUsersAsync();
            if (fusionUsers.TryGetValue(profile.FusionUserId, out var fInfo))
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
        }

        if (string.IsNullOrWhiteSpace(dto.RoleTitle) || dto.RoleTitle == "بازرس" || dto.RoleTitle == "کاربر")
        {
            dto.RoleTitle = UnionIdentityService.ResolvePersianRoleTitle(dto.RoleKey);
        }

        return dto;
    }
}
