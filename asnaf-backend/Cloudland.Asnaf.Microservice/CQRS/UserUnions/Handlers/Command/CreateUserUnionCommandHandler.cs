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

namespace Cloudland.Asnaf.Microservice.CQRS.UserUnions.Handlers.Command;

public sealed class CreateUserUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<UserUnion> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Union> unionRepository,
    IRepository<BaseProfile> baseProfileRepository,
    IRepository<UserInspector> userInspectorRepository,
    IRepository<Constant> constantRepository,
    IUnionIdentityService unionIdentityService,
    IUnionAccessGuard accessGuard,
    IUnionUserRoleResolver roleResolver)
    : AsnafBaseHandler<UserUnion, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<CreateUserUnionCommand, UserUnionDTO>
{
    public async Task<UserUnionDTO> Handle(CreateUserUnionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;
        await accessGuard.EnsureCanManageUnionUsersAsync(dto.UnionId, cancellationToken);

        var unionQuery = unionRepository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.UnionId);
        var union = await unionRepository.SingleOrDefaultAsync(unionQuery, cancellationToken);

        if (union == null)
        {
            throw new KeyNotFoundException("اتحادیه متبوع یافت نشد.");
        }

        var (roleKey, roleTitle) = await roleResolver.ResolveAndValidateRoleAsync(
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
            .AndFilter(p => !p.hidden && (p.NationalCode == cleanNationalCode || p.PhoneNumber == cleanPhone));
        var duplicateProfile = (await baseProfileRepository.SearchAsync(dupProfileQuery, cancellationToken)).Any();
        if (duplicateProfile)
        {
            throw new InvalidOperationException("کاربری با این کدملی یا شماره همراه قبلاً در سامانه ثبت شده است.");
        }

        var fusionUserId = await unionIdentityService.CreateOrRegisterUnionUserAsync(
            cleanUsername,
            cleanFirstName,
            cleanLastName,
            cleanPhone,
            dto.Password,
            roleKey,
            dto.IsActive);

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.Now;
        var profileId = Guid.NewGuid();
        var roleEntityId = Guid.NewGuid();
        var customerId = Guid.NewGuid();

        var profile = new BaseProfile
        {
            Id = profileId,
            FusionUserId = fusionUserId,
            NationalCode = cleanNationalCode,
            PhoneNumber = cleanPhone,
            FirstName = cleanFirstName,
            LastName = cleanLastName,
            title = cleanFullName,
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = currentUserId,
            LastModifiedUser = currentUserId,
            CustomerId = customerId,
            AllowDelete = true,
            AllowUpdate = true,
            Disabled = !dto.IsActive,
            hidden = false,
            Version = Guid.NewGuid()
        };

        try
        {
            baseProfileRepository.Add(profile);

            if (roleKey == "inspector")
            {
                var inspector = new UserInspector
                {
                    Id = roleEntityId,
                    UnionId = union.Id,
                    BaseProfileId = profileId,
                    Score = 0,
                    title = roleTitle,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = currentUserId,
                    LastModifiedUser = currentUserId,
                    CustomerId = customerId,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = !dto.IsActive,
                    hidden = false,
                    Version = Guid.NewGuid()
                };
                userInspectorRepository.Add(inspector);
            }
            else
            {
                var userUnion = new UserUnion
                {
                    Id = roleEntityId,
                    UnionId = union.Id,
                    BaseProfileId = profileId,
                    title = roleTitle,
                    CreateAt = now,
                    LastModifiedAt = now,
                    UserCreated = currentUserId,
                    LastModifiedUser = currentUserId,
                    CustomerId = customerId,
                    AllowDelete = true,
                    AllowUpdate = true,
                    Disabled = !dto.IsActive,
                    hidden = false,
                    Version = Guid.NewGuid()
                };
                _repository.Add(userUnion);
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);
        }
        catch
        {
            await unionIdentityService.DeleteOrUnregisterUnionUserAsync(fusionUserId, true);
            throw;
        }

        string categoryTitle = string.Empty;
        if (union.UnionCategoryConstantId.HasValue)
        {
            var catQuery = constantRepository.SingleResultQuery().AndFilter(c => c.Id == union.UnionCategoryConstantId.Value);
            var category = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);
            categoryTitle = category?.title ?? string.Empty;
        }

        return new UserUnionDTO
        {
            Id = roleEntityId,
            UnionId = union.Id,
            UnionName = union.OfficialName,
            UnionCategoryTitle = categoryTitle,
            BaseProfileId = profile.Id,
            FusionUserId = fusionUserId,
            FirstName = cleanFirstName,
            LastName = cleanLastName,
            FullName = cleanFullName,
            Username = cleanUsername,
            NationalCode = cleanNationalCode,
            PhoneNumber = cleanPhone,
            RoleKey = roleKey,
            RoleTitle = roleTitle,
            IsActive = dto.IsActive,
            CreatedAt = now
        };
    }
}
