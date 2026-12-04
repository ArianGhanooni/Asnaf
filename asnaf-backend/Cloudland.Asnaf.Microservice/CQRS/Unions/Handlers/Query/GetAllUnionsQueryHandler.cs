using AutoMapper;
using Cloudland.APM.Models;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Unions.Queries;
using Cloudland.Asnaf.Microservice.Extensions;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Cloudland.Asnaf.Microservice.CQRS.Unions.Handlers.Query;

public sealed class GetAllUnionsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Union> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IRepository<Constant> constantRepository,
    IOptions<AsnafLookupOptions> lookupOptions,
    IRepository<UserInspector> userInspectorRepository)
    : AsnafBaseHandler<Union, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetAllUnionsQuery, List<UnionDTO>>
{
    public async Task<List<UnionDTO>> Handle(GetAllUnionsQuery request, CancellationToken cancellationToken)
    {
        var categoryRootCode = lookupOptions.Value.UnionCategoryRootCode;
        var rootQuery = constantRepository.SingleResultQuery().AndFilter(c => !c.hidden && c.ConstantValue == categoryRootCode);
        var categoryRoot = await constantRepository.SingleOrDefaultAsync(rootQuery, cancellationToken);

        var categoriesMap = new Dictionary<Guid, (string Title, string Code)>();
        if (categoryRoot != null)
        {
            var childQuery = constantRepository.MultipleResultQuery().AndFilter(c => !c.hidden && c.ParentId == categoryRoot.Id);
            var categoryChildren = await constantRepository.SearchAsync(childQuery, cancellationToken);

            foreach (var cat in categoryChildren)
            {
                categoriesMap[cat.Id] = (cat.title ?? string.Empty, cat.ConstantValue ?? string.Empty);
            }
        }

        var multiQuery = _repository.MultipleResultQuery()
            .AndFilter(u => !u.hidden)
            .Include(q => q.Include(u => u.UserUnions))
            .Include(q => q.Include(u => u.UserInspectors))
            .Include(q => q.Include(u => u.Shops));

        if (request.CategoryId.HasValue && request.CategoryId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(u => u.UnionCategoryConstantId == request.CategoryId.Value);
        }

        var search = request.Search.CleanPersianText().NormalizeDigits();
        if (!string.IsNullOrWhiteSpace(search))
        {
            multiQuery.AndFilter(u =>
                u.OfficialName.Contains(search) ||
                (u.PresidentName != null && u.PresidentName.Contains(search)) ||
                (u.PhoneNumber != null && u.PhoneNumber.Contains(search)) ||
                (u.Address != null && u.Address.Contains(search)));
        }

        var unions = (await _repository.SearchAsync(multiQuery, cancellationToken))
            .OrderByDescending(u => u.CreateAt)
            .ThenBy(u => u.OfficialName)
            .ToList();

        var allUnionsInspectorsCount = (await userInspectorRepository.SearchAsync(
            userInspectorRepository.MultipleResultQuery()
                .AndFilter(ui => !ui.hidden && !ui.Disabled && ui.desc == "ALL_UNIONS"),
            cancellationToken))
            .Select(ui => ui.BaseProfileId)
            .Distinct()
            .Count();

        var result = new List<UnionDTO>(unions.Count);
        foreach (var u in unions)
        {
            var dto = _mapper.Map<UnionDTO>(u);
            if (u.UnionCategoryConstantId.HasValue &&
                categoriesMap.TryGetValue(u.UnionCategoryConstantId.Value, out var catInfo))
            {
                dto.CategoryTitle = catInfo.Title;
                dto.CategoryCode = catInfo.Code;
            }

            var unionSpecificInspectorsCount = u.UserInspectors
                .Where(ui => !ui.hidden && !ui.Disabled && ui.desc != "ALL_UNIONS")
                .Select(ui => ui.BaseProfileId)
                .Distinct()
                .Count();

            var unionUsersCount = u.UserUnions
                .Where(uu => !uu.hidden && !uu.Disabled)
                .Select(uu => uu.BaseProfileId)
                .Distinct()
                .Count();

            dto.UsersCount = unionUsersCount + unionSpecificInspectorsCount + allUnionsInspectorsCount;
            dto.ActiveMembersCount = u.Shops.Count(s => !s.hidden && !s.Disabled);
            dto.ActiveWarningsCount = u.Shops.Count(s => !s.hidden && (s.CurrentStatus == "warning" || s.CurrentStatus == "warning_1" || s.CurrentStatus == "warning_2"));
            dto.SealedCount = u.Shops.Count(s => !s.hidden && s.CurrentStatus == "sealed");
            result.Add(dto);
        }

        return result;
    }
}
