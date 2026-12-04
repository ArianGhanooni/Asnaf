using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Handlers.Command;

public sealed class ToggleUserUnionStatusCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<ToggleUserUnionStatusCommand, UserUnionStatusResultDTO>
{
    public async Task<UserUnionStatusResultDTO> Handle(
        ToggleUserUnionStatusCommand request,
        CancellationToken cancellationToken)
    {
        var unionUserQuery = _repository.SingleResultQuery()
            .AndFilter(uu => !uu.hidden && uu.Id == request.Id)
            .Include(q => q.Include(uu => uu.BaseProfile));
        var userUnion = await _repository.SingleOrDefaultAsync(unionUserQuery, cancellationToken);

        UserInspector? inspector = null;
        if (userUnion == null)
        {
            var inspectorQuery = userInspectorRepository.SingleResultQuery()
                .AndFilter(ui => !ui.hidden && ui.Id == request.Id)
                .Include(q => q.Include(ui => ui.BaseProfile));
            inspector = await userInspectorRepository.SingleOrDefaultAsync(inspectorQuery, cancellationToken);
        }

        var profile = userUnion?.BaseProfile ?? inspector?.BaseProfile;
        var unionId = userUnion?.UnionId ?? inspector?.UnionId;
        if (profile == null || !unionId.HasValue)
        {
            throw new KeyNotFoundException("رکورد کاربر اتحادیه یا بازرس یافت نشد.");
        }

        await accessGuard.EnsureCanManageUnionUsersAsync(unionId.Value, cancellationToken);

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.Now;
        var currentDisabled = userUnion?.Disabled ?? inspector!.Disabled;
        var newDisabled = !currentDisabled;

        if (userUnion != null)
        {
            userUnion.Disabled = newDisabled;
            userUnion.LastModifiedAt = now;
            userUnion.LastModifiedUser = currentUserId;
            userUnion.Version = Guid.NewGuid();
            _repository.Update(userUnion);
        }
        else if (inspector != null)
        {
            inspector.Disabled = newDisabled;
            inspector.LastModifiedAt = now;
            inspector.LastModifiedUser = currentUserId;
            inspector.Version = Guid.NewGuid();
            userInspectorRepository.Update(inspector);
        }

        profile.Disabled = newDisabled;
        profile.LastModifiedAt = now;
        profile.LastModifiedUser = currentUserId;
        profile.Version = Guid.NewGuid();
        baseProfileRepository.Update(profile);

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        await unionIdentityService.SetUserActiveStateAsync(profile.FusionUserId, !newDisabled);

        return new UserUnionStatusResultDTO
        {
            Id = request.Id,
            IsActive = !newDisabled
        };
    }
}
