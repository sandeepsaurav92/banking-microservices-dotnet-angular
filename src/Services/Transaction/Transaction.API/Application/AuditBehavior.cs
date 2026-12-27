using System.Security.Claims;
using BuildingBlocks.Auditing;
using MediatR;

namespace Transaction.API.Application;

/// <summary>
/// MediatR pipeline behaviour that writes an audit record for every
/// command/query: who (JWT subject), what (request type), when, success or
/// failure, plus the correlation id. Audit rows live in this service's DB.
/// </summary>
public sealed class AuditBehavior<TRequest, TResponse>(
    Data.TransactionDbContext db, IHttpContextAccessor accessor)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request,
        RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var http = accessor.HttpContext;
        var userIdText = http?.User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? http?.User.FindFirstValue("sub");
        var entry = new AuditEntry
        {
            UserId = Guid.TryParse(userIdText, out var uid) ? uid : null,
            Action = typeof(TRequest).Name,
            CorrelationId = http?.Items["X-Correlation-ID"]?.ToString()
        };
        try
        {
            var response = await next();
            entry.Succeeded = true;
            return response;
        }
        catch (Exception ex)
        {
            entry.Succeeded = false;
            entry.Error = ex.Message;
            throw;
        }
        finally
        {
            db.AuditEntries.Add(entry);
            await db.SaveChangesAsync(ct);
        }
    }
}
