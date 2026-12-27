using System.Text.Json;
using Account.API.Data;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Account.API.Application.Queries;

// CQRS: a Query only reads state. This one uses Redis cache-aside:
// check cache -> miss -> read DB -> store in cache with a short TTL.
public record GetAccountByIdQuery(Guid AccountId, Guid RequestingUserId, bool IsAdmin)
    : IRequest<AccountDto>;

/// <summary>Cache entry keeps the owner id so authorization still applies on hits.</summary>
public record CachedAccount(Guid OwnerUserId, AccountDto Dto);

public sealed class GetAccountByIdHandler(AccountDbContext db, IDistributedCache cache)
    : IRequestHandler<GetAccountByIdQuery, AccountDto>
{
    public async Task<AccountDto> Handle(GetAccountByIdQuery query, CancellationToken ct)
    {
        var cacheKey = $"account:{query.AccountId}";
        var cached = await cache.GetStringAsync(cacheKey, ct);
        if (cached is not null)
        {
            var entry = JsonSerializer.Deserialize<CachedAccount>(cached)!;
            // Ownership is checked even on a cache hit - never leak another
            // customer's account just because it was cached.
            if (!query.IsAdmin && entry.OwnerUserId != query.RequestingUserId)
                throw new NotFoundException("Account");
            return entry.Dto;
        }
        var account = await db.Accounts.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == query.AccountId, ct)
            ?? throw new NotFoundException("Account");
        if (!query.IsAdmin && account.OwnerUserId != query.RequestingUserId)
            throw new NotFoundException("Account");
        var result = AccountDto.From(account);
        await cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(new CachedAccount(account.OwnerUserId, result)),
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
            }, ct);
        return result;
    }
}
