using Account.API.Data;
using Account.API.Domain;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace Account.API.Application.Commands;

public record CloseAccountCommand(Guid AccountId, Guid RequestingUserId, bool IsAdmin)
    : IRequest<AccountDto>;

public sealed class CloseAccountHandler(AccountDbContext db, IDistributedCache cache)
    : IRequestHandler<CloseAccountCommand, AccountDto>
{
    public async Task<AccountDto> Handle(CloseAccountCommand cmd, CancellationToken ct)
    {
        var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == cmd.AccountId, ct)
            ?? throw new NotFoundException("Account");
        if (!cmd.IsAdmin && account.OwnerUserId != cmd.RequestingUserId)
            throw new NotFoundException("Account"); // do not leak other customers' accounts
        if (account.Balance != 0)
            throw new BadRequestException("Account balance must be zero before closing.");
        account.Status = AccountStatus.Closed;
        await db.SaveChangesAsync(ct);
        await cache.RemoveAsync($"account:{account.Id}", ct); // cache invalidation on write
        return AccountDto.From(account);
    }
}
