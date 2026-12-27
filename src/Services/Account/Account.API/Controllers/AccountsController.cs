using System.Security.Claims;
using Account.API.Application;
using Account.API.Application.Commands;
using Account.API.Application.Queries;
using Account.API.Domain;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Account.API.Controllers;

public record CreateAccountRequest(AccountType Type, decimal OpeningBalance);

/// <summary>
/// Thin controller: it only translates HTTP -> MediatR command/query.
/// All business logic lives in the CQRS handlers.
/// </summary>
[ApiController]
[Authorize]
[Route("api/accounts")]
public sealed class AccountsController(IMediator mediator) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")!);
    private bool IsAdmin => User.IsInRole("Admin");

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<AccountDto>>>> GetMine(
        CancellationToken ct)
        => Ok(ApiResponse<IReadOnlyList<AccountDto>>.Ok(
            await mediator.Send(new GetMyAccountsQuery(UserId, IsAdmin), ct)));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<AccountDto>>> GetById(
        Guid id, CancellationToken ct)
        => Ok(ApiResponse<AccountDto>.Ok(
            await mediator.Send(new GetAccountByIdQuery(id, UserId, IsAdmin), ct)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<AccountDto>>> Create(
        CreateAccountRequest request, CancellationToken ct)
    {
        var dto = await mediator.Send(
            new CreateAccountCommand(UserId, request.Type, request.OpeningBalance), ct);
        return CreatedAtAction(nameof(GetById), new { id = dto.Id },
            ApiResponse<AccountDto>.Ok(dto, "Account created."));
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<ApiResponse<AccountDto>>> Close(
        Guid id, CancellationToken ct)
        => Ok(ApiResponse<AccountDto>.Ok(
            await mediator.Send(new CloseAccountCommand(id, UserId, IsAdmin), ct),
            "Account closed."));
}
