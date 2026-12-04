using AutoMapper;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.UserUnions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Handlers.Command;

public sealed class DeleteUserUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IRepository<UserAdmin> userAdminRepository,
    IRepository<UserRoom> userRoomRepository,
    IRepository<Mission> missionRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<DeleteUserUnionCommand, bool>
{
    public async Task<bool> Handle(DeleteUserUnionCommand request, CancellationToken cancellationToken)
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

        if (userUnion == null && inspector == null)
        {
            throw new KeyNotFoundException("کاربر یا بازرس مورد نظر یافت نشد.");
        }

        var unionId = userUnion?.UnionId ?? inspector!.UnionId;
        var profileId = userUnion?.BaseProfileId ?? inspector!.BaseProfileId;
        var profile = userUnion?.BaseProfile ?? inspector!.BaseProfile;

        await accessGuard.EnsureCanManageUnionUsersAsync(unionId, cancellationToken);

        var adminQuery = userAdminRepository.MultipleResultQuery().AndFilter(x => x.BaseProfileId == profileId);
        var hasAdmin = (await userAdminRepository.SearchAsync(adminQuery, cancellationToken)).Any();

        var roomQuery = userRoomRepository.MultipleResultQuery().AndFilter(x => x.BaseProfileId == profileId);
        var hasRoom = (await userRoomRepository.SearchAsync(roomQuery, cancellationToken)).Any();

        bool hasOtherRoles = hasAdmin || hasRoom;
        if (!hasOtherRoles)
        {
            if (userUnion != null)
            {
                var inspQ = userInspectorRepository.MultipleResultQuery().AndFilter(x => x.BaseProfileId == profileId);
                hasOtherRoles = (await userInspectorRepository.SearchAsync(inspQ, cancellationToken)).Any();
            }
            else
            {
                var uuQ = _repository.MultipleResultQuery().AndFilter(x => x.BaseProfileId == profileId);
                hasOtherRoles = (await _repository.SearchAsync(uuQ, cancellationToken)).Any();
            }
        }

        var missionQuery = missionRepository.MultipleResultQuery().AndFilter(m => m.BaseProfileId == profileId);
        var hasMissions = (await missionRepository.SearchAsync(missionQuery, cancellationToken)).Any();

        if (userUnion != null)
        {
            _repository.Remove(userUnion);
        }
        else if (inspector != null)
        {
            userInspectorRepository.Remove(inspector);
        }

        if (profile != null && !hasOtherRoles)
        {
            if (hasMissions)
            {
                profile.Disabled = true;
                profile.hidden = true;
                profile.LastModifiedAt = DateTime.Now;
                baseProfileRepository.Update(profile);
                await unionIdentityService.SetUserActiveStateAsync(profile.FusionUserId, false);
            }
            else
            {
                await unionIdentityService.DeleteOrUnregisterUnionUserAsync(profile.FusionUserId, deleteWholeAccount: true);
                baseProfileRepository.Remove(profile);
            }
        }
        else if (profile != null)
        {
            await unionIdentityService.DeleteOrUnregisterUnionUserAsync(profile.FusionUserId, deleteWholeAccount: false);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        return true;
    }
}
