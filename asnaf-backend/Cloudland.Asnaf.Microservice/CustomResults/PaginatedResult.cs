using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Cloudland.Asnaf.Microservice.CustomResults;

public sealed class PaginatedResult<T> : ActionResult
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;

    internal PaginatedResult(int pageNumber, int pageSize = DefaultPageSize)
    {
        Limit = pageSize;
        Page = pageNumber;

        if (Limit is < 1 or > MaxPageSize) Limit = DefaultPageSize;
        if (pageNumber < 0) Page = 0;
    }

    public int Total { get; private set; }
    public int Limit { get; private set; }
    public int Page { get; private set; }
    public List<T>? Objects { get; private set; }

    internal async Task<PaginatedResult<T>> Paginate(IQueryable<T> queryable)
    {
        Total = await queryable.CountAsync();

        if (Limit > Total && Total > 0)
        {
            Limit = Total;
            Page = 0;
        }

        var skip = Page * Limit;
        if (Total > 0 && skip >= Total)
        {
            Page = Math.Max(0, (Total - 1) / Limit);
            skip = Page * Limit;
        }

        Objects = await queryable.Skip(skip).Take(Limit).ToListAsync();
        return this;
    }
}

