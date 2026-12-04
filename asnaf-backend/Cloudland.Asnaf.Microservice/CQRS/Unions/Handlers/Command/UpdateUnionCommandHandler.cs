using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Commands;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Handlers.Command;

public sealed class UpdateUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Union> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Constant> constantRepository,
    IRepository<Shop> shopRepository,
    IRepository<UserUnion> userUnionRepository,
    IRepository<UserInspector> userInspectorRepository,
    IOptions<AsnafLookupOptions> lookupOptions)
    : AsnafBaseHandler<Union, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<UpdateUnionCommand, UnionDTO>
{
    public async Task<UnionDTO> Handle(UpdateUnionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Union;
        var unionQuery = _repository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.Id);
        var entity = await _repository.SingleOrDefaultAsync(unionQuery, cancellationToken);

        if (entity == null)
        {
            throw new KeyNotFoundException("اتحادیه مورد نظر جهت ویرایش یافت نشد.");
        }

        var cleanName = dto.OfficialName.CleanPersianText().NormalizeDigits();

        // Enforce security: changing union name after initial registration is only allowed by admin and bossRoom
        if (!string.Equals(entity.OfficialName, cleanName, StringComparison.OrdinalIgnoreCase))
        {
            var caller = _httpContextAccessor.HttpContext?.User;
            var canChangeName = caller.HasRole("admin") || caller.HasRole("bossRoom") || caller.HasRole("bossroom");
            if (!canChangeName)
            {
                throw new UnauthorizedAccessException("تغییر نام رسمی اتحادیه پس از ثبت اولیه، منحصراً در اختیار مدیر سامانه و مدیر اتاق اصناف می‌باشد.");
            }
        }

        var cleanPresident = dto.PresidentName.CleanPersianText().NormalizeDigits();
        var cleanPhone = dto.PhoneNumber.NormalizeIranianPhone();
        var cleanAddress = dto.Address.CleanPersianText().NormalizeDigits();

        var dupQuery = _repository.MultipleResultQuery().AndFilter(u => !u.hidden && u.Id != dto.Id && u.OfficialName == cleanName);
        var duplicateExists = (await _repository.SearchAsync(dupQuery, cancellationToken)).Any();
        if (duplicateExists)
        {
            throw new InvalidOperationException($"اتحادیه‌ای دیگر با نام «{cleanName}» قبلاً ثبت شده است.");
        }

        var categoryRootCode = lookupOptions.Value.UnionCategoryRootCode;
        var rootQuery = constantRepository.SingleResultQuery().AndFilter(c => !c.hidden && !c.Disabled && c.ConstantValue == categoryRootCode);
        var categoryRoot = await constantRepository.SingleOrDefaultAsync(rootQuery, cancellationToken);

        var catQuery = constantRepository.SingleResultQuery().AndFilter(c =>
            !c.hidden &&
            !c.Disabled &&
            c.Id == dto.UnionCategoryConstantId &&
            (categoryRoot == null || c.ParentId == categoryRoot.Id));
        var categoryConstant = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);

        if (categoryConstant == null)
        {
            throw new InvalidOperationException("رسته اتحادیه انتخاب‌شده در ثوابت سیستم معتبر نیست.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;

        entity.OfficialName = cleanName;
        entity.UnionCategoryConstantId = categoryConstant.Id;
        entity.PresidentName = cleanPresident;
        entity.PhoneNumber = cleanPhone;
        entity.Address = cleanAddress;
        entity.title = cleanName;
        entity.desc = dto.Desc.CleanPersianText();
        entity.Disabled = dto.Disabled;
        entity.LastModifiedAt = DateTime.UtcNow;
        entity.LastModifiedUser = currentUserId;

        _repository.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        var allUnionsInspectorsCount = (await userInspectorRepository.SearchAsync(
            userInspectorRepository.MultipleResultQuery()
                .AndFilter(ui => !ui.hidden && !ui.Disabled && ui.desc == "ALL_UNIONS"),
            cancellationToken))
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var userInspectorsQuery = userInspectorRepository.MultipleResultQuery()
            .AndFilter(ui => ui.UnionId == entity.Id && !ui.hidden && !ui.Disabled && ui.desc != "ALL_UNIONS");
        var unionSpecificInspectorsCount = (await userInspectorRepository.SearchAsync(userInspectorsQuery, cancellationToken))
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var userUnionsQuery = userUnionRepository.MultipleResultQuery().AndFilter(uu => uu.UnionId == entity.Id && !uu.hidden && !uu.Disabled);
        var unionUsersCount = (await userUnionRepository.SearchAsync(userUnionsQuery, cancellationToken))
            .Select(uu => uu.BaseProfileId)
            .Distinct()
            .Count();

        var usersCount = unionUsersCount + unionSpecificInspectorsCount + allUnionsInspectorsCount;

        var shopsQuery = shopRepository.MultipleResultQuery().AndFilter(s => s.UnionId == entity.Id && !s.hidden);
        var shops = (await shopRepository.SearchAsync(shopsQuery, cancellationToken)).ToList();
        var activeMembersCount = shops.Count(s => !s.Disabled);
        var activeWarningsCount = shops.Count(s => s.CurrentStatus == "warning" || s.CurrentStatus == "warning_1" || s.CurrentStatus == "warning_2");
        var sealedCount = shops.Count(s => s.CurrentStatus == "sealed");

        var result = _mapper.Map<UnionDTO>(entity);
        result.CategoryTitle = categoryConstant.title ?? string.Empty;
        result.CategoryCode = categoryConstant.ConstantValue ?? string.Empty;
        result.UsersCount = usersCount;
        result.ActiveMembersCount = activeMembersCount;
        result.ActiveWarningsCount = activeWarningsCount;
        result.SealedCount = sealedCount;

        return result;
    }
}
