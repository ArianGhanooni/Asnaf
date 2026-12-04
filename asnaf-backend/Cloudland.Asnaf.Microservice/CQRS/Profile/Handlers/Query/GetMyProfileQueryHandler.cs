using AutoMapper;
using Cloudland.APM.ShareObjects.Extensions;
using Cloudland.Asnaf.DTO;
using Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;
using Cloudland.Asnaf.Microservice.CQRS.Profile.Queries;
using Cloudland.Asnaf.Microservice.Services;
using Cloudland.Asnaf.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CQRS.Profile.Handlers.Query;

public sealed class GetMyProfileQueryHandler(
    IUnitOfWork unitOfWork,
    IRepository<BaseProfile> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor,
    IUserProfileService userProfileService)
    : AsnafBaseHandler<BaseProfile, Guid>(unitOfWork, repository, mapper, httpContextAccessor),
        IRequestHandler<GetMyProfileQuery, UserProfileDTO>
{
    public async Task<UserProfileDTO> Handle(GetMyProfileQuery request, CancellationToken cancellationToken)
    {
        var query = _repository.SingleResultQuery()
            .AndFilter(p => !p.hidden && p.FusionUserId == request.FusionUserId)
            .Include(q => q.Include(p => p.UserAdmin))
            .Include(q => q.Include(p => p.UserRoom))
            .Include(q => q.Include(p => p.UserUnion).ThenInclude(uu => uu.Union))
            .Include(q => q.Include(p => p.UserInspector).ThenInclude(ui => ui.Union));

        var profile = await _repository.SingleOrDefaultAsync(query, cancellationToken);

        if (profile == null)
        {
            throw new KeyNotFoundException("اطلاعات پروفایل کاربری در پایگاه داده یافت نشد.");
        }

        var userPrincipal = _httpContextAccessor.HttpContext?.User;
        return await userProfileService.BuildUserProfileDtoAsync(
            profile,
            userPrincipal.GetRoles(),
            userPrincipal.GetUsername(),
            cancellationToken);
    }
}
