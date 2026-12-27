using Account.API.Data;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Application.Queries;

public record GetMyAccountsQuery(Guid OwnerUserId, bool IsAdmin)
    : IRequest<IReadOnlyList<AccountDto>>;

public sealed class GetMyAccountsHandler(AccountDbContext db)
    : IRequestHandler<GetMyAccountsQuery, IReadOnlyList<AccountDto>>
{
    public async Task<IReadOnlyList<AccountDto>> Handle(
        GetMyAccountsQuery query, CancellationToken ct)
    {
        // Admin sees all accounts; a customer only ever sees their own.
        var accounts = db.Accounts.AsNoTracking();
        if (!query.IsAdmin)
            accounts = accounts.Where(a => a.OwnerUserId == query.OwnerUserId);
        var list = await accounts.OrderByDescending(a => a.CreatedAtUtc).ToListAsync(ct);
        return list.Select(AccountDto.From).ToList();
    }
}
