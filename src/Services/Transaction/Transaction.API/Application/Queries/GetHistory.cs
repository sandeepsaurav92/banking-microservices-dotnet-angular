using MediatR;
using Microsoft.EntityFrameworkCore;
using Transaction.API.Data;
using Transaction.API.Services;
using BuildingBlocks.Common;

namespace Transaction.API.Application.Queries;

public record GetTransactionHistoryQuery(Guid AccountId, Guid RequestingUserId, bool IsAdmin,
    int Page = 1, int PageSize = 20) : IRequest<IReadOnlyList<TransactionDto>>;

public sealed class GetTransactionHistoryHandler(
    TransactionDbContext db, AccountApiClient accounts)
    : IRequestHandler<GetTransactionHistoryQuery, IReadOnlyList<TransactionDto>>
{
    public async Task<IReadOnlyList<TransactionDto>> Handle(
        GetTransactionHistoryQuery query, CancellationToken ct)
    {
        if (!query.IsAdmin)
        {
            var account = await accounts.GetAccountAsync(query.AccountId, ct);
            if (account.OwnerUserId != query.RequestingUserId)
                throw new NotFoundException("Account");
        }
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var list = await db.Transactions.AsNoTracking()
            .Where(t => t.AccountId == query.AccountId)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);
        return list.Select(TransactionDto.From).ToList();
    }
}
