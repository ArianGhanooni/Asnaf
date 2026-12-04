using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Handlers.Command;

public sealed class DeleteUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Union> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Shop> shopRepository,
    IRepository<Mission> missionRepository,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<UserUnion> userUnionRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IUnionIdentityService unionIdentityService)
    : AsnafBaseHandler<Union, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<DeleteUnionCommand, bool>
{
    public async Task<bool> Handle(DeleteUnionCommand request, CancellationToken cancellationToken)
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var canDelete = user.HasRole("admin") || user.HasRole("bossRoom") || user.HasRole("bossroom");
        if (!canDelete)
        {
            throw new UnauthorizedAccessException("تنها مدیر سامانه و مدیر اتاق اصناف مجاز به حذف اتحادیه می‌باشند.");
        }

        var unionQuery = _repository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == request.Id);
        var union = await _repository.SingleOrDefaultAsync(unionQuery, cancellationToken);

        if (union == null)
        {
            throw new KeyNotFoundException("اتحادیه مورد نظر یافت نشد.");
        }

        var shopQuery = shopRepository.MultipleResultQuery().AndFilter(s => s.UnionId == request.Id && !s.hidden);
        var hasShops = (await shopRepository.SearchAsync(shopQuery, cancellationToken)).Any();
        if (hasShops)
        {
            throw new InvalidOperationException("به دلیل وجود واحدهای صنفی ثبت‌شده زیرمجموعه این اتحادیه، امکان حذف وجود ندارد.");
        }

        var missionQuery = missionRepository.MultipleResultQuery().AndFilter(m => m.UnionId == request.Id && !m.hidden);
        var hasMissions = (await missionRepository.SearchAsync(missionQuery, cancellationToken)).Any();
        if (hasMissions)
        {
            throw new InvalidOperationException("به دلیل وجود مأموریت‌ها و سوابق بازرسی ثبت‌شده برای این اتحادیه، امکان حذف وجود ندارد.");
        }

        var inspectorQuery = userInspectorRepository.MultipleResultQuery().AndFilter(i => i.UnionId == request.Id && !i.hidden);
        var hasInspectors = (await userInspectorRepository.SearchAsync(inspectorQuery, cancellationToken)).Any();
        if (hasInspectors)
        {
            throw new InvalidOperationException("به دلیل وجود بازرسان متصل به این اتحادیه، ابتدا بازرسان را منتقل یا حذف نمایید.");
        }

        var userUnionQuery = userUnionRepository.MultipleResultQuery()
            .Include(q => q.Include(uu => uu.BaseProfile))
            .AndFilter(uu => uu.UnionId == request.Id && !uu.hidden);
        var linkedUserUnions = (await userUnionRepository.SearchAsync(userUnionQuery, cancellationToken)).ToList();

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.Now;

        // Deactivate and soft-delete linked union user accounts
        foreach (var uu in linkedUserUnions)
        {
            uu.Disabled = true;
            uu.hidden = true;
            uu.LastModifiedAt = now;
            uu.LastModifiedUser = currentUserId;
            uu.Version = Guid.NewGuid();
            userUnionRepository.Update(uu);

            if (uu.BaseProfile != null)
            {
                uu.BaseProfile.Disabled = true;
                uu.BaseProfile.LastModifiedAt = now;
                uu.BaseProfile.LastModifiedUser = currentUserId;
                baseProfileRepository.Update(uu.BaseProfile);

                if (uu.BaseProfile.FusionUserId != Guid.Empty)
                {
                    await unionIdentityService.SetUserActiveStateAsync(uu.BaseProfile.FusionUserId, false);
                }
            }
        }

        var historicalShopQuery = shopRepository.MultipleResultQuery().AndFilter(s => s.UnionId == request.Id);
        var hasHistoricalShops = (await shopRepository.SearchAsync(historicalShopQuery, cancellationToken)).Any();

        var historicalMissionQuery = missionRepository.MultipleResultQuery().AndFilter(m => m.UnionId == request.Id);
        var hasHistoricalMissions = (await missionRepository.SearchAsync(historicalMissionQuery, cancellationToken)).Any();

        var historicalInspectorQuery = userInspectorRepository.MultipleResultQuery().AndFilter(i => i.UnionId == request.Id);
        var hasHistoricalInspectors = (await userInspectorRepository.SearchAsync(historicalInspectorQuery, cancellationToken)).Any();

        var hasAnyHistoricalChild = hasHistoricalShops
            || hasHistoricalMissions
            || hasHistoricalInspectors
            || linkedUserUnions.Count > 0;

        if (hasAnyHistoricalChild)
        {
            union.Disabled = true;
            union.hidden = true;
            union.LastModifiedAt = now;
            union.LastModifiedUser = currentUserId;
            union.Version = Guid.NewGuid();
            _repository.Update(union);
        }
        else
        {
            _repository.Remove(union);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        return true;
    }
}
