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

public sealed class GetShopsQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<Shop> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUnionAccessGuard accessGuard,
    IAsnafLookupService lookupService)
    : AsnafBaseHandler<Shop, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetShopsQuery, List<ShopDTO>>
{
    public async Task<List<ShopDTO>> Handle(GetShopsQuery request, CancellationToken cancellationToken)
    {
        var multiQuery = _repository.MultipleResultQuery()
            .AndFilter(s => !s.hidden)
            .Include(q => q.Include(s => s.Union))
            .Include(q => q.Include(s => s.Mission).ThenInclude(m => m!.BaseProfile));

        var user = _httpContextAccessor.HttpContext?.User;
        var hasAdminPrivilege = accessGuard.HasChamberOrAdminPrivilege();
        if (user != null && !hasAdminPrivilege && user.HasRole("union"))
        {
            var scopedUnionId = await accessGuard.ResolveScopedUnionIdAsync(cancellationToken);
            if (!scopedUnionId.HasValue || scopedUnionId.Value == Guid.Empty)
            {
                return [];
            }
            multiQuery.AndFilter(s => s.UnionId == scopedUnionId.Value);
        }
        else if (user != null && !hasAdminPrivilege && !user.HasRole("union") && (user.HasRole("inspector") || user.HasRole("roomInspector")))
        {
            var currentProfileId = await lookupService.ResolveCurrentBaseProfileIdAsync(cancellationToken);
            if (!currentProfileId.HasValue || currentProfileId.Value == Guid.Empty)
            {
                return [];
            }
            multiQuery.AndFilter(s => s.Mission != null && s.Mission.BaseProfileId == currentProfileId.Value);
        }
        else if (request.UnionId.HasValue && request.UnionId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(s => s.UnionId == request.UnionId.Value);
        }

        if (request.NeighborhoodId.HasValue && request.NeighborhoodId.Value != Guid.Empty)
        {
            multiQuery.AndFilter(s => s.NeighborhoodConstantId == request.NeighborhoodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Status))
        {
            var status = request.Status.Trim();
            multiQuery.AndFilter(s => s.CurrentStatus == status);
        }

        var search = request.Search.CleanPersianText().NormalizeDigits();
        if (!string.IsNullOrWhiteSpace(search))
        {
            multiQuery.AndFilter(s =>
                (s.BusinessUnitName != null && s.BusinessUnitName.Contains(search)) ||
                (s.OperatorLastName != null && s.OperatorLastName.Contains(search)) ||
                (s.OperatorNationalCode != null && s.OperatorNationalCode.Contains(search)) ||
                (s.OperatorPhoneNumber != null && s.OperatorPhoneNumber.Contains(search)));
        }

        multiQuery.OrderByDescending(s => s.CreateAt);

        var shops = (await _repository.SearchAsync(multiQuery, cancellationToken)).ToList();
        var enriched = await lookupService.EnrichShopsAsync(shops, cancellationToken);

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

        return enriched;
    }
}
