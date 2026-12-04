using AutoMapper;
using Cloudland.APM.Models;
using EntityFrameworkCore.Repository.Interfaces;
using EntityFrameworkCore.UnitOfWork.Interfaces;

namespace Cloudland.Asnaf.Microservice.CQRS.Handlers.Base;

public abstract class AsnafBaseHandler<T, TKey>(
    IUnitOfWork unitOfWork,
    IRepository<T> repository,
    IMapper mapper,
    IHttpContextAccessor httpContextAccessor)
    where T : BaseModel<TKey>
{
    protected readonly IUnitOfWork _unitOfWork = unitOfWork;
    protected readonly IRepository<T> _repository = repository;
    protected readonly IMapper _mapper = mapper;
    protected readonly IHttpContextAccessor _httpContextAccessor = httpContextAccessor;
}

