using System.Security.Claims;
using Account.API.Application;
using BuildingBlocks.Common;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Account.API.Controllers;

public record AddBeneficiaryRequest(string Name, Guid DestinationAccountId);

/// <summary>Beneficiary (payee) management for the logged-in customer.</summary>
[ApiController]
[Authorize]
[Route("api/beneficiaries")]
public sealed class BeneficiariesController(IMediator mediator) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<BeneficiaryDto>>>> GetMine(
        CancellationToken ct)
        => Ok(ApiResponse<IReadOnlyList<BeneficiaryDto>>.Ok(
            await mediator.Send(new GetBeneficiariesQuery(UserId), ct)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<BeneficiaryDto>>> Add(
        AddBeneficiaryRequest request, CancellationToken ct)
        => Ok(ApiResponse<BeneficiaryDto>.Ok(await mediator.Send(
            new AddBeneficiaryCommand(UserId, request.Name, request.DestinationAccountId),
            ct), "Beneficiary added."));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await mediator.Send(new DeleteBeneficiaryCommand(id, UserId), ct);
        return Ok(ApiResponse<object>.Ok(new { }, "Beneficiary removed."));
    }
}
