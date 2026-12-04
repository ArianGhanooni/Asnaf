using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Inspectors.Commands;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Inspectors.Handlers.Command;

public sealed class ClearInspectorLocationCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserInspector> repository,
    IRepository<UserRoom> userRoomRepository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor)
    : AsnafBaseHandler<UserInspector, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<ClearInspectorLocationCommand, bool>
{
    public async Task<bool> Handle(ClearInspectorLocationCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        if (currentUserId == Guid.Empty)
        {
            throw new UnauthorizedAccessException("کاربر احراز هویت نشده است.");
        }

        var query = _repository.MultipleResultQuery()
            .AndFilter(i => !i.hidden && i.BaseProfile != null && !i.BaseProfile.hidden && i.BaseProfile.FusionUserId == currentUserId)
            .Include(q => q.Include(i => i.BaseProfile));

        var inspectors = (await _repository.SearchAsync(query, cancellationToken)).ToList();
        if (inspectors.Count == 0)
        {
            var fallbackQuery = _repository.MultipleResultQuery()
                .AndFilter(i => !i.hidden && (i.BaseProfileId == currentUserId || i.Id == currentUserId));
            inspectors = (await _repository.SearchAsync(fallbackQuery, cancellationToken)).ToList();
        }

        var now = DateTime.UtcNow;

        if (inspectors.Count > 0)
        {
            foreach (var inspector in inspectors)
            {
                inspector.LastLatitude = null;
                inspector.LastLongitude = null;
                inspector.LastLocationAt = null;
                inspector.LastModifiedAt = now;
                inspector.LastModifiedUser = currentUserId;
                _repository.Update(inspector);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
            return true;
        }

        // Fallback for Chamber Inspector (UserRoom with desc == "roomInspector")
        var roomQuery = userRoomRepository.MultipleResultQuery()
            .AndFilter(r => !r.hidden && (r.desc == "roomInspector" || r.desc == "inspectorroom") && r.BaseProfile != null && !r.BaseProfile.hidden && r.BaseProfile.FusionUserId == currentUserId)
            .Include(q => q.Include(r => r.BaseProfile));

        var roomInspectors = (await userRoomRepository.SearchAsync(roomQuery, cancellationToken)).ToList();
        if (roomInspectors.Count == 0)
        {
            var fallbackRoomQuery = userRoomRepository.MultipleResultQuery()
                .AndFilter(r => !r.hidden && (r.desc == "roomInspector" || r.desc == "inspectorroom") && (r.BaseProfileId == currentUserId || r.Id == currentUserId));
            roomInspectors = (await userRoomRepository.SearchAsync(fallbackRoomQuery, cancellationToken)).ToList();
        }

        if (roomInspectors.Count == 0)
        {
            return false;
        }

        foreach (var roomInspector in roomInspectors)
        {
            roomInspector.LastLatitude = null;
            roomInspector.LastLongitude = null;
            roomInspector.LastLocationAt = null;
            roomInspector.LastModifiedAt = now;
            roomInspector.LastModifiedUser = currentUserId;
            userRoomRepository.Update(roomInspector);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        return true;
    }
}
