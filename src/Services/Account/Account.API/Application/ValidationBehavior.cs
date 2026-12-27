using BuildingBlocks.Common;
using FluentValidation;
using MediatR;

namespace Account.API.Application;

/// <summary>
/// MediatR pipeline behaviour: every command/query is validated with
/// FluentValidation before its handler runs. Invalid input never reaches
/// business logic. This is the standard CQRS cross-cutting pattern.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    public async Task<TResponse> Handle(TRequest request,
        RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(request, ct);
            if (!result.IsValid)
                throw new BadRequestException(
                    string.Join("; ", result.Errors.Select(e => e.ErrorMessage)));
        }
        return await next();
    }
}
