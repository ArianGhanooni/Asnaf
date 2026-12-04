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

public sealed class CreateShopCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Union> unionRepository,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService,
    IFuzzyRiskEngineService fuzzyRiskEngine)
    : AsnafBaseHandler<Shop, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<CreateShopCommand, ShopDTO>
{
    public async Task<ShopDTO> Handle(CreateShopCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Payload;

        var user = _httpContextAccessor.HttpContext?.User;
        if (user != null && !accessGuard.HasChamberOrAdminPrivilege() && user.HasRole("union"))
        {
            await accessGuard.EnsureCanManageUnionUsersAsync(dto.UnionId, cancellationToken);
        }

        var unionQuery = unionRepository.SingleResultQuery().AndFilter(u => !u.hidden && u.Id == dto.UnionId);
        var union = await unionRepository.SingleOrDefaultAsync(unionQuery, cancellationToken);
        if (union == null)
        {
            throw new InvalidOperationException("اتحادیه انتخاب‌شده در سامانه یافت نشد.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;
        var riskSettings = await fuzzyRiskEngine.GetSettingsAsync(cancellationToken);
        var simbaCode = string.IsNullOrWhiteSpace(dto.SimbaTrackingCode)
            ? null
            : dto.SimbaTrackingCode.NormalizeDigits().Trim();

        var entity = new Shop
        {
            Id = Guid.NewGuid(),
            UnionId = dto.UnionId,
            BusinessUnitName = dto.BusinessUnitName.CleanPersianText().NormalizeDigits(),
            OperatorFirstName = dto.OperatorFirstName.CleanPersianText().NormalizeDigits(),
            OperatorLastName = dto.OperatorLastName.CleanPersianText().NormalizeDigits(),
            OperatorNationalCode = string.IsNullOrWhiteSpace(dto.OperatorNationalCode) ? null : dto.OperatorNationalCode.NormalizeDigits(),
            OperatorBirthDate = dto.OperatorBirthDate,
            OperatorPhoneNumber = string.IsNullOrWhiteSpace(dto.OperatorPhoneNumber) ? null : dto.OperatorPhoneNumber.NormalizeIranianPhone(),
            BusinessUnitAddress = string.IsNullOrWhiteSpace(dto.BusinessUnitAddress) ? null : dto.BusinessUnitAddress.CleanPersianText().NormalizeDigits(),
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            NeighborhoodConstantId = dto.NeighborhoodConstantId,
            MunicipalDistrictConstantId = dto.MunicipalDistrictConstantId,
            InspectionReasonConstantId = dto.InspectionReasonConstantId,
            CurrentStatus = "field_inspection",
            HasLicense = dto.HasLicense ?? false,
            SimbaTrackingCode = simbaCode,
            HasNonCooperation = dto.HasNonCooperation ?? false,
            HasNoSignboard = dto.HasNoSignboard ?? false,
            IsWarningExpired = dto.IsWarningExpired ?? false,
            title = dto.BusinessUnitName.CleanPersianText().NormalizeDigits(),
            CreateAt = now,
            LastModifiedAt = now,
            UserCreated = currentUserId,
            LastModifiedUser = currentUserId,
            CustomerId = Guid.NewGuid(),
            AllowDelete = true,
            AllowUpdate = true,
            Disabled = false,
            hidden = false,
            Version = Guid.NewGuid()
        };

        fuzzyRiskEngine.ApplyEvaluationToShop(entity, riskSettings, null, now);

        await _repository.AddAsync(entity, cancellationToken);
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
