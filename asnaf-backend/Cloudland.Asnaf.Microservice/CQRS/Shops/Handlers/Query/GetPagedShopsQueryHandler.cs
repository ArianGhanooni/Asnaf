using AutoMapper;
using Cloudland.APM.ShareObjects.Common;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Shops.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Shops.Handlers.Query;

public sealed class GetPagedShopsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<Shop, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetPagedShopsQuery, PagedShopsDTO>
{
    public async Task<PagedShopsDTO> Handle(GetPagedShopsQuery request, CancellationToken cancellationToken)
    {
        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);

        var multiQuery = _repository.MultipleResultQuery()
            .AndFilter(s => !s.hidden)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.BaseProfile));

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (request.OnlyAssignedToCurrentInspector == true)
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value == Guid.Empty)
            {
                return new PagedShopsDTO { Page = page, PageSize = pageSize, TotalPages = 1 };
            }
            multiQuery.AndFilter(s => s.Mission != null && s.Mission.BaseProfileId == currentProfileId.Value);
        }
        else if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return new PagedShopsDTO { Page = page, PageSize = pageSize, TotalPages = 1 };
            }
            multiQuery.AndFilter(s => s.UnionId == scopedUnionId.Value);
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value == Guid.Empty)
            {
                return new PagedShopsDTO { Page = page, PageSize = pageSize, TotalPages = 1 };
            }
            multiQuery.AndFilter(s => s.Mission != null && s.Mission.BaseProfileId == currentProfileId.Value);
        }
        else if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(s => s.UnionId == request.UnionId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.UnionName))
        {
            var unionName = request.UnionName.CleanPersianText().Trim();
            multiQuery.AndFilter(s => s.Union != null && s.Union.OfficialName != null && s.Union.OfficialName.Contains(unionName));
        }

        if (request.NeighborhoodId.HasValue && request.NeighborhoodId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(s => s.NeighborhoodConstantId == request.NeighborhoodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var statuses = request.Status
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            if (statuses.Count == 1)
            {
                var single = statuses[0];
                multiQuery.AndFilter(s => s.CurrentStatus == single);
            }
            else if (statuses.Count > 1)
            {
                multiQuery.AndFilter(s => s.CurrentStatus != null && statuses.Contains(s.CurrentStatus));
            }
        }

        var search = request.Search.CleanPersianText().NormalizeDigits();
        if (!string.IsNullOrWhiteSpace(search))
        {
            multiQuery.AndFilter(s =>
                (s.BusinessUnitName != null && s.BusinessUnitName.Contains(search)) ||
                (s.OperatorFirstName != null && s.OperatorFirstName.Contains(search)) ||
                (s.OperatorLastName != null && s.OperatorLastName.Contains(search)) ||
                (s.OperatorNationalCode != null && s.OperatorNationalCode.Contains(search)) ||
                (s.OperatorPhoneNumber != null && s.OperatorPhoneNumber.Contains(search)) ||
                (s.BusinessUnitAddress != null && s.BusinessUnitAddress.Contains(search)));
        }

        multiQuery.OrderByDescending(s => s.CreateAt);

        var shops = (await _repository.SearchAsync(multiQuery, cancellationToken)).ToList();
        var enriched = await lookupService.EnrichShopsAsync(shops, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.RegionName))
        {
            var regionFilter = request.RegionName.CleanPersianText().Trim();
            enriched = enriched
                .Where(s =>
                    (!string.IsNullOrWhiteSpace(s.NeighborhoodName) && s.NeighborhoodName.CleanPersianText().Contains(regionFilter, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrWhiteSpace(s.BusinessUnitAddress) && s.BusinessUnitAddress.CleanPersianText().Contains(regionFilter, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.InspectorName))
        {
            var inspectorFilter = request.InspectorName.CleanPersianText().Trim();
            enriched = enriched
                .Where(s => !string.IsNullOrWhiteSpace(s.InspectorFullName) && s.InspectorFullName.CleanPersianText().Contains(inspectorFilter, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (request.MinRiskScore.HasValue)
        {
            enriched = enriched.Where(s => s.RiskScore >= request.MinRiskScore.Value).ToList();
        }

        if (!string.IsNullOrWhiteSpace(request.RiskLevel))
        {
            var levels = request.RiskLevel
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            enriched = enriched
                .Where(s => !string.IsNullOrWhiteSpace(s.RiskLevel) && levels.Contains(s.RiskLevel))
                .ToList();
        }

        if (request.OnlyExpiredWarnings == true &&
            request.OnlyAssignedToCurrentInspector != true &&
            user != null &&
            !hasAdminPrivilege &&
            !user.HasRole("union") &&
            (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var today = DateTime.UtcNow.Date;
            enriched = enriched.Where(s =>
            {
                var status = (s.CurrentStatus ?? string.Empty).Trim();
                var isSealStage = status is "amaken_secondary" or "warning_2" or "seal_ordered" or "readySeal" or "seal_requested";
                var allowedWorkingDays = isSealStage ? 10 : 3;
                var start = s.CreateAt.Date;
                var workingDays = 0;
                var cursor = start;
                while (cursor < today)
                {
                    cursor = cursor.AddDays(1);
                    if (cursor.DayOfWeek != DayOfWeek.Friday)
                        workingDays++;
                }
                return workingDays >= allowedWorkingDays;
            }).ToList();
        }

        if (string.Equals(request.SortBy, "risk_desc", StringComparison.OrdinalIgnoreCase))
        {
            enriched = enriched
                .OrderByDescending(s => s.RiskScore)
                .ThenByDescending(s => s.CreateAt)
                .ToList();
        }
        else if (string.Equals(request.SortBy, "risk_asc", StringComparison.OrdinalIgnoreCase))
        {
            enriched = enriched
                .OrderBy(s => s.RiskScore)
                .ThenByDescending(s => s.CreateAt)
                .ToList();
        }

        var totalCount = enriched.Count;
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
        var safePage = Math.Min(page, totalPages);
        var pagedItems = enriched
            .Skip((safePage - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedShopsDTO
        {
            Items = pagedItems,
            TotalCount = totalCount,
            Page = safePage,
            PageSize = pageSize,
            TotalPages = totalPages,
        };
    }
}
