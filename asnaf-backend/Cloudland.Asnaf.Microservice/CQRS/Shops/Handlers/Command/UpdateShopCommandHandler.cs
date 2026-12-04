using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Commands;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Handlers.Command;

public sealed class UpdateShopCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Union> unionRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IFuzzyRiskEngineService fuzzyRiskEngine)
    : AsnafBaseHandler<Shop, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<UpdateShopCommand, ShopDTO>
{
    public async Task<ShopDTO> Handle(UpdateShopCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;
        var query = _repository.SingleResultQuery().AndFilter(s => !s.hidden && s.Id == request.Id);
        var entity = await _repository.SingleOrDefaultAsync(query, cancellationToken);

        if (entity == null)
        {
            throw new KeyNotFoundException("واحد صنفی مورد نظر یافت نشد.");
        }

        var user = _httpContextAccessor.HttpContext?.User;
        if (user != null && !accessGuard.HasChamberOrAdminPrivilege() && user.HasRole("union"))
        {
            await accessGuard.EnsureCanManageUnionUsersAsync(entity.UnionId, cancellationToken);
            if (dto.UnionId != entity.UnionId)
            {
                await accessGuard.EnsureCanManageUnionUsersAsync(dto.UnionId, cancellationToken);
            }
        }

        var unionQuery = unionRepository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.UnionId);
        var union = await unionRepository.SingleOrDefaultAsync(unionQuery, cancellationToken);
        if (union == null)
        {
            throw new InvalidOperationException("اتحادیه انتخاب‌شده در سامانه یافت نشد.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;

        entity.UnionId = dto.UnionId;
        entity.BusinessUnitName = dto.BusinessUnitName.CleanPersianText().NormalizeDigits();
        entity.OperatorFirstName = dto.OperatorFirstName.CleanPersianText().NormalizeDigits();
        entity.OperatorLastName = dto.OperatorLastName.CleanPersianText().NormalizeDigits();
        entity.OperatorNationalCode = string.IsNullOrWhiteSpace(dto.OperatorNationalCode) ? null : dto.OperatorNationalCode.NormalizeDigits();
        entity.OperatorBirthDate = dto.OperatorBirthDate;
        entity.OperatorPhoneNumber = string.IsNullOrWhiteSpace(dto.OperatorPhoneNumber) ? null : dto.OperatorPhoneNumber.NormalizeIranianPhone();
        entity.BusinessUnitAddress = string.IsNullOrWhiteSpace(dto.BusinessUnitAddress) ? null : dto.BusinessUnitAddress.CleanPersianText().NormalizeDigits();
        entity.Latitude = dto.Latitude;
        entity.Longitude = dto.Longitude;
        entity.NeighborhoodConstantId = dto.NeighborhoodConstantId;
        entity.MunicipalDistrictConstantId = dto.MunicipalDistrictConstantId;
        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);
        entity.InspectionReasonConstantId = dto.InspectionReasonConstantId;
        if (!string.IsNullOrWhiteSpace(dto.CurrentStatus))
            entity.CurrentStatus = dto.CurrentStatus.Trim();
        if (dto.HasLicense.HasValue)
            entity.HasLicense = dto.HasLicense.Value;
        if (dto.LicenseNumber != null)
            entity.LicenseNumber = string.IsNullOrWhiteSpace(dto.LicenseNumber) ? null : dto.LicenseNumber.Trim().NormalizeDigits();
        if (dto.LicenseFileUrl != null)
            entity.LicenseFileUrl = string.IsNullOrWhiteSpace(dto.LicenseFileUrl) ? null : dto.LicenseFileUrl.Trim();
        if (dto.GraceEndDate.HasValue)
            entity.GraceEndDate = dto.GraceEndDate.Value;
        if (dto.SimbaTrackingCode != null)
            entity.SimbaTrackingCode = string.IsNullOrWhiteSpace(dto.SimbaTrackingCode) ? null : dto.SimbaTrackingCode.NormalizeDigits().Trim();
        if (dto.HasNonCooperation.HasValue)
            entity.HasNonCooperation = dto.HasNonCooperation.Value;
        if (dto.HasNoSignboard.HasValue)
            entity.HasNoSignboard = dto.HasNoSignboard.Value;
        if (dto.IsWarningExpired.HasValue)
            entity.IsWarningExpired = dto.IsWarningExpired.Value;

        var now = DateTime.UtcNow;
        entity.title = entity.BusinessUnitName;
        entity.LastModifiedAt = now;
        entity.LastModifiedUser = currentUserId;

        fuzzyRiskEngine.ApplyEvaluationToShop(entity, riskSettings, null, now);

        _repository.Update(entity);
        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        var loadQuery = _repository.SingleResultQuery()
            .AndFilter(s => s.Id == entity.Id)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.BaseProfile));
        var loaded = await _repository.SingleOrDefaultAsync(loadQuery, cancellationToken) ?? entity;

        var enriched = await lookupService.EnrichShopsAsync([loaded], cancellationToken);
        return enriched[0];
    }
}
