using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Profile.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Profile.Handlers.Command;

public sealed class UpdateMyProfileCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<BaseProfile> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUserProfileService userProfileService)
    : AsnafBaseHandler<BaseProfile, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<UpdateMyProfileCommand, UserProfileDTO>
{
    public async Task<UserProfileDTO> Handle(UpdateMyProfileCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;
        var query = _repository.SingleResultQuery()
            .AndFilter(p => !p.hidden && p.FusionUserId == request.FusionUserId)
            .Include(q => q.Include(p => p.UserAdmin))
            .Include(q => q.Include(p => p.UserRoom))
            .Include(q => q.Include(p => p.UserUnion))
            .Include(q => q.Include(p => p.UserInspector));

        var profile = await _repository.SingleOrDefaultAsync(query, cancellationToken);

        if (profile == null)
        {
            throw new KeyNotFoundException("اطلاعات پروفایل کاربری در پایگاه داده یافت نشد.");
        }

        string cleanFirstName;
        string cleanLastName;
        if (!string.IsNullOrWhiteSpace(dto.FirstName) && !string.IsNullOrWhiteSpace(dto.LastName))
        {
            cleanFirstName = dto.FirstName.CleanPersianText().NormalizeDigits();
            cleanLastName = dto.LastName.CleanPersianText().NormalizeDigits();
        }
        else
        {
            (cleanFirstName, cleanLastName) = dto.FullName.SplitFullName();
        }

        var cleanFullName = $"{cleanFirstName} {cleanLastName}".Trim();
        var cleanNationalCode = dto.NationalCode.NormalizeDigits().Trim().PadLeft(10, '0');
        var cleanPhone = dto.PhoneNumber.NormalizeIranianMobile();

        var duplicateQuery = _repository.SingleResultQuery()
            .AndFilter(p => !p.hidden && p.Id != profile.Id && (p.NationalCode == cleanNationalCode || p.PhoneNumber == cleanPhone));
        var duplicate = await _repository.SingleOrDefaultAsync(duplicateQuery, cancellationToken);
        if (duplicate != null)
        {
            throw new InvalidOperationException("کاربری با این کدملی یا شماره همراه قبلاً در سامانه ثبت شده است.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? profile.FusionUserId;
        var now = DateTime.UtcNow;

        profile.FirstName = cleanFirstName;
        profile.LastName = cleanLastName;
        profile.NationalCode = cleanNationalCode;
        profile.PhoneNumber = cleanPhone;
        profile.title = cleanFullName;
        profile.LastModifiedAt = now;
        profile.LastModifiedUser = currentUserId;

        if (profile.UserAdmin != null)
        {
            profile.UserAdmin.title = cleanFullName;
            profile.UserAdmin.LastModifiedAt = now;
            profile.UserAdmin.LastModifiedUser = currentUserId;
        }

        if (profile.UserRoom != null)
        {
            profile.UserRoom.title = cleanFullName;
            profile.UserRoom.LastModifiedAt = now;
            profile.UserRoom.LastModifiedUser = currentUserId;
        }

        if (profile.UserUnion != null)
        {
            profile.UserUnion.title = cleanFullName;
            profile.UserUnion.LastModifiedAt = now;
            profile.UserUnion.LastModifiedUser = currentUserId;
        }

        if (profile.UserInspector != null)
        {
            profile.UserInspector.title = cleanFullName;
            profile.UserInspector.LastModifiedAt = now;
            profile.UserInspector.LastModifiedUser = currentUserId;
        }

        _repository.Update(profile);
        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        var userPrincipal = _httpContextAccessor.HttpContext?.User;
        return await userProfileService.BuildUserProfileDtoAsync(
            profile,
            userPrincipal.GetRoles(),
            userPrincipal.GetUsername(),
            cancellationToken);
    }
}
