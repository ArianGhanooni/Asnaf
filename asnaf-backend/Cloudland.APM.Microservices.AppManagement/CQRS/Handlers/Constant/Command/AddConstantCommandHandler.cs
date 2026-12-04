using AutoMapper;
using EntityFrameworkCore.UnitOfWork.Interfaces;
using MassTransit;
using Cloudland.APM.DataBaseContext;
using Cloudland.APM.DTO;
using Cloudland.APM.Microservices.AppManagement.CQRS.Commands;
using Cloudland.APM.Microservices.AppManagement.CQRS.Handlers.Base;
using Cloudland.APM.Microservices.AppManagement.Extensions;
using MediatR;
using Microsoft.Extensions.Caching.Distributed;
using Elastic.Clients.Elasticsearch;
using Raven.Client.Documents.Session;

namespace Cloudland.APM.Microservices.AppManagement.CQRS.Handlers.Constant.Command;

public sealed class AddConstantCommandHandler(
    IUnitOfWork unitOfWork,
    EntityFrameworkCore.Repository.Interfaces.IRepository<Cloudland.APM.Models.Constant> repository,
    IMapper mapper,
    IPublishEndpoint publishEndpoint,
    ElasticsearchClient elasticClient,
    IDistributedCache distributedCache,
    IHttpContextAccessor httpContextAccessor,
    IAsyncDocumentSession dbSession)
    : BaseHandler<Cloudland.APM.Models.Constant, Guid>(unitOfWork, repository, mapper, publishEndpoint, elasticClient,
            distributedCache, httpContextAccessor, dbSession),
        IRequestHandler<AddConstantCommand, ConstantDTO?>
{
    
    private Guid GetCurrentUserId()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user != null)
        {
            var val = user.FindFirst("userId")?.Value 
                   ?? user.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                   ?? user.FindFirst("sub")?.Value;
            if (!string.IsNullOrEmpty(val) && Guid.TryParse(val, out var parsed))
                return parsed;
        }
        return Guid.Empty;
    }

    public async Task<ConstantDTO?> Handle(AddConstantCommand request, CancellationToken cancellationToken)
    {
        if (_httpContextAccessor.HttpContext == null)
        {
            throw new Exception();
        }
        var apmDbContext = _unitOfWork.DbContext as APMDBContext;
        if (apmDbContext == null)
        {
            throw new Exception();
        }

        var newConstant = _mapper.Map<Cloudland.APM.Models.Constant>(request.constant);
        var queryDuplicate = _repository
            .SingleResultQuery()
            .AndFilter(item => item.title == request.constant.title && item.ParentId == newConstant.ParentId);
        var duplicate = await _repository.SingleOrDefaultAsync(queryDuplicate, cancellationToken);
        if (duplicate != null) return null;

        Cloudland.APM.Models.Constant? constantNode = null;
        if (request.constant.NodeTypeId.HasValue && request.constant.NodeTypeId.Value != Guid.Empty)
        {
            var constantNodeQuery = _repository.SingleResultQuery()
                .AndFilter(item => item.Id == request.constant.NodeTypeId);
            constantNode = await _repository.SingleOrDefaultAsync(constantNodeQuery, cancellationToken);
        }

        var currentUserId = GetCurrentUserId();
        newConstant.Id = Guid.NewGuid();
        newConstant.CreateAt = DateTime.Now;
        newConstant.LastModifiedAt = DateTime.Now;
        newConstant.UserCreated = currentUserId;
        newConstant.LastModifiedUser = currentUserId;
        newConstant.CustomerId = Guid.NewGuid();
        newConstant.AllowDelete = constantNode?.AllowDelete ?? true;
        newConstant.AllowUpdate = constantNode?.AllowUpdate ?? true;
        newConstant.Disabled = request.constant.Disabled;
        newConstant.hidden = constantNode?.hidden ?? false;
        newConstant.ChildMustBeShow = true;

        var constant = await _repository.AddAsync(newConstant, cancellationToken); 
        await CreateFolderConstant(constant.NodeTypeId, constant.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken: cancellationToken);

        // Sync to Elasticsearch
        try
        {
            var constantDto = _mapper.Map<ConstantDTO>(constant);
            await _elasticClient.IndexAsync(
                constantDto,
                ElasticsearchIndexNames.Constant,
                constantDto.Id.ToString(),
                cancellationToken);
        }
        catch
        {
            // ignore ES sync errors for now; logging can be added later
        }

        return _mapper.Map<ConstantDTO>(constant);
    }

    private async Task<bool> CreateFolderConstant(Guid? constantNodeTypeId,Guid? constantId,CancellationToken cancellationToken )
    {
        
        if (_httpContextAccessor.HttpContext == null)
        {
            throw new Exception();
        }
        
        List<FolderItemDTO> matchingFolders = FolderConstants.FolderList
            .Where(f => f.ParentNodeTypeId == constantNodeTypeId)
            .ToList();
        if(matchingFolders.Count == 0) return false;

        var currentUserId = GetCurrentUserId();
        foreach (var folderConstant in matchingFolders.Select(folder => new Cloudland.APM.Models.Constant()
                 {
                     Id = Guid.NewGuid(),
                     CreateAt = DateTime.Now,
                     LastModifiedAt = DateTime.Now,
                     UserCreated = currentUserId,
                     LastModifiedUser = currentUserId,
                     title = folder.FolderTitle,
                     Icon = folder.FolderIcon,
                     Color = "#93bee6",
                     ParentId = constantId,
                     NodeTypeId = Guid.Parse("ec640c73-0bda-42ee-b7f7-f946ea3354dd"),
                     ConstantValue = "Folder",
                     CustomerId = Guid.NewGuid(),
                     AllowDelete = false,
                     AllowUpdate = true,
                     Disabled = false,
                     hidden = false,
                     ChildMustBeShow = true
                 }))
        {
            await _repository.AddAsync(folderConstant, cancellationToken);
        }
        return true;
    }
}


