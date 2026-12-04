using AutoMapper;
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

public sealed class CreateUnionCommandHandler(
    IUnitOfWork unitOfWork,
    IRepository<Union> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Cloudland.APM.Models.Constant> constantRepository,
    IOptions<AsnafLookupOptions> lookupOptions)
    : AsnafBaseHandler<Union, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<CreateUnionCommand, UnionDTO>
{
    public async Task<UnionDTO> Handle(CreateUnionCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Union;
        var cleanName = dto.OfficialName.CleanPersianText().NormalizeDigits();
        var cleanPresident = dto.PresidentName.CleanPersianText().NormalizeDigits();
        var cleanPhone = dto.PhoneNumber.NormalizeIranianPhone();
        var cleanAddress = dto.Address.CleanPersianText().NormalizeDigits();

        var dupQuery = _repository.SingleResultQuery().AndFilter(u => !u.hidden && u.OfficialName == cleanName);
        var duplicate = await _repository.SingleOrDefaultAsync(dupQuery, cancellationToken);
        if (duplicate != null)
        {
            throw new InvalidOperationException($"اتحادیه‌ای با نام «{cleanName}» قبلاً در سامانه ثبت شده است.");
        }

        var categoryRootCode = lookupOptions.Value.UnionCategoryRootCode;
        var rootQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.ConstantValue == categoryRootCode);
        var categoryRoot = await constantRepository.SingleOrDefaultAsync(rootQuery, cancellationToken);

        var catQuery = constantRepository.SingleResultQuery()
            .AndFilter(c => !c.hidden && !c.Disabled && c.Id == dto.UnionCategoryConstantId &&
                            (categoryRoot == null || c.ParentId == categoryRoot.Id));
        var categoryConstant = await constantRepository.SingleOrDefaultAsync(catQuery, cancellationToken);

        if (categoryConstant == null)
        {
            throw new InvalidOperationException("رسته صنفی انتخاب‌شده در جدول ثوابت سامانه معتبر نیست.");
        }

        var currentUserId = _httpContextAccessor.HttpContext?.User.GetUserId() ?? Guid.Empty;
        var now = DateTime.UtcNow;

        var entity = new Union
        {
            Id = Guid.NewGuid(),
            OfficialName = cleanName,
            PresidentName = cleanPresident,
            PhoneNumber = cleanPhone,
            Address = cleanAddress,
            UnionCategoryConstantId = dto.UnionCategoryConstantId,
            title = cleanName,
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

        await _repository.AddAsync(entity, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        var result = _mapper.Map<UnionDTO>(entity);
        result.CategoryTitle = categoryConstant.title ?? string.Empty;
        result.CategoryCode = categoryConstant.ConstantValue ?? string.Empty;
        return result;
    }
}
