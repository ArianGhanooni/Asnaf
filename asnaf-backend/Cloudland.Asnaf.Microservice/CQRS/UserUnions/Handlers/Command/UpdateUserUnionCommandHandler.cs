using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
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

public sealed class UpdateUserUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Union> unionRepository,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IRepository<Constant> constantRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard,
    IUnionUserRoleResolver roleResolver)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<UpdateUserUnionCommand, UserUnionDTO>
{
    public async Task<UserUnionDTO> Handle(UpdateUserUnionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;

        var unionUserQuery = _repository.SingleResultQuery()
            .AndFilter(uu => !uu.hidden && uu.Id == dto.Id)
            .Include(q => q.Include(uu => uu.BaseProfile));
        var existingUnion = await _repository.SingleOrDefaultAsync(unionUserQuery, cancellationToken);

        UserInspector? existingInspector = null;
        if (existingUnion == null)
        {
            var inspectorQuery = userInspectorRepository.SingleResultQuery()
                .AndFilter(ui => !ui.hidden && ui.Id == dto.Id)
                .Include(q => q.Include(ui => ui.BaseProfile));
            existingInspector = await userInspectorRepository.SingleOrDefaultAsync(inspectorQuery, cancellationToken);
        }

        var profile = existingUnion?.BaseProfile ?? existingInspector?.BaseProfile;
        var existingUnionId = existingUnion?.UnionId ?? existingInspector?.UnionId;
        var createdAt = existingUnion?.CreateAt ?? existingInspector?.CreateAt ?? DateTime.Now;
        var customerId = existingUnion?.CustomerId ?? existingInspector?.CustomerId ?? Guid.NewGuid();

        if (profile == null || !existingUnionId.HasValue)
        {
            throw new KeyNotFoundException("رکورد کاربر اتحادیه یا بازرس یافت نشد.");
        }

        await accessGuard.EnsureCanManageUnionUsersAsync(existingUnionId.Value, cancellationToken);
        await accessGuard.EnsureCanManageUnionUsersAsync(dto.UnionId, cancellationToken);

        var unionQuery = unionRepository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.UnionId);
        var union = await unionRepository.SingleOrDefaultAsync(unionQuery, cancellationToken);

        if (union == null)
        {
            throw new KeyNotFoundException("اتحادیه انتخاب‌شده یافت نشد.");
        }

        var (targetRoleKey, targetRoleTitle) = await roleResolver.ResolveAndValidateRoleAsync(
            dto.RoleKey,
            dto.RoleTitle,
            cancellationToken);

        var cleanFirstName = dto.FirstName.CleanPersianText().NormalizeDigits();
        var cleanLastName = dto.LastName.CleanPersianText().NormalizeDigits();
        var cleanFullName = $"{cleanFirstName} {cleanLastName}".Trim();
        var cleanNationalCode = dto.NationalCode.NormalizeDigits().Trim().PadLeft(10, '0');
        var cleanPhone = dto.PhoneNumber.NormalizeIranianMobile();
        var cleanUsername = dto.Username.NormalizeUsername();

        var dupProfileQuery = baseProfileRepository.MultipleResultQuery()
            .AndFilter(p => !p.hidden && p.Id != profile.Id && (p.NationalCode == cleanNationalCode || p.PhoneNumber == cleanPhone));
        var duplicateProfile = (await baseProfileRepository.SearchAsync(dupProfileQuery, cancellationToken)).Any();
        if (duplicateProfile)
        {
            throw new InvalidOperationException("کدملی یا شماره همراه متعلق به کاربر دیگری در سامانه است.");
        }

        await unionIdentityService.UpdateUnionUserAsync(
            profile.FusionUserId,
            cleanUsername,
            cleanFirstName,
            cleanLastName,
            cleanPhone,
            dto.Password,
            targetRoleKey,
            dto.IsActive);

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.Now;

        profile.FirstName = cleanFirstName;
        profile.LastName = cleanLastName;
        profile.title = cleanFullName;
        profile.NationalCode = cleanNationalCode;
        profile.PhoneNumber = cleanPhone;
        profile.Disabled = !dto.IsActive;
        profile.LastModifiedAt = now;
        profile.LastModifiedUser = currentUserId;
        profile.Version = Guid.NewGuid();
        baseProfileRepository.Update(profile);

        var resultEntityId = dto.Id;

        if (targetRoleKey == "inspector")
        {
            if (existingInspector != null)
            {
                existingInspector.UnionId = union.Id;
                existingInspector.title = targetRoleTitle;
                existingInspector.Disabled = !dto.IsActive;
                existingInspector.LastModifiedAt = now;
                existingInspector.LastModifiedUser = currentUserId;
                existingInspector.Version = Guid.NewGuid();
                userInspectorRepository.Update(existingInspector);
            }
            else if (existingUnion != null)
            {
                _repository.Remove(existingUnion);
                var migratedInspector = new UserInspector
                {
                    Id = existingUnion.Id,
                    UnionId = union.Id,
                    BaseProfileId = profile.Id,
                    Score = 0,
                    title = targetRoleTitle,
                    CreateAt = existingUnion.CreateAt,
                    LastModifiedAt = now,
                    UserCreated = existingUnion.UserCreated,
                    LastModifiedUser = currentUserId,
                    CustomerId = customerId,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = !dto.IsActive,
                    hidden = false,
                    Version = Guid.NewGuid()
                };
                userInspectorRepository.Add(migratedInspector);
            }
        }
        else
        {
            if (existingUnion != null)
            {
                existingUnion.UnionId = union.Id;
                existingUnion.title = targetRoleTitle;
                existingUnion.Disabled = !dto.IsActive;
                existingUnion.LastModifiedAt = now;
                existingUnion.LastModifiedUser = currentUserId;
                existingUnion.Version = Guid.NewGuid();
                _repository.Update(existingUnion);
            }
            else if (existingInspector != null)
            {
                userInspectorRepository.Remove(existingInspector);
                var migratedUnion = new UserUnion
                {
                    Id = existingInspector.Id,
                    UnionId = union.Id,
                    BaseProfileId = profile.Id,
                    title = targetRoleTitle,
                    CreateAt = existingInspector.CreateAt,
                    LastModifiedAt = now,
                    UserCreated = existingInspector.UserCreated,
                    LastModifiedUser = currentUserId,
                    CustomerId = customerId,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = !dto.IsActive,
                    hidden = false,
                    Version = Guid.NewGuid()
                };
                _repository.Add(migratedUnion);
            }
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        string categoryTitle = string.Empty;
        if (union.UnionCategoryConstantId.HasValue)
        {
            var catQuery = constantRepository.SingleResultQuery().AndFilter(c => c.Id == union.UnionCategoryConstantId.Value);
            var category = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);
            categoryTitle = category?.title ?? string.Empty;
        }

        return new UserUnionDTO
        {
            Id = resultEntityId,
            UnionId = union.Id,
            UnionName = union.OfficialName,
            UnionCategoryTitle = categoryTitle,
            BaseProfileId = profile.Id,
            FusionUserId = profile.FusionUserId,
            FirstName = cleanFirstName,
            LastName = cleanLastName,
            FullName = cleanFullName,
            Username = cleanUsername,
            NationalCode = cleanNationalCode,
            PhoneNumber = cleanPhone,
            RoleKey = targetRoleKey,
            RoleTitle = targetRoleTitle,
            IsActive = dto.IsActive,
            CreatedAt = createdAt
        };
    }
}
