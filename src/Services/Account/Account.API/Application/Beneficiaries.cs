using Account.API.Data;
using Account.API.Domain;
using BuildingBlocks.Common;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Account.API.Application;

public record BeneficiaryDto(Guid Id, string Name, Guid DestinationAccountId,
    DateTime CreatedAtUtc)
{
    public static BeneficiaryDto From(Beneficiary b) =>
        new(b.Id, b.Name, b.DestinationAccountId, b.CreatedAtUtc);
}

public record AddBeneficiaryCommand(Guid OwnerUserId, string Name,
    Guid DestinationAccountId) : IRequest<BeneficiaryDto>;
public record GetBeneficiariesQuery(Guid OwnerUserId)
    : IRequest<IReadOnlyList<BeneficiaryDto>>;
public record DeleteBeneficiaryCommand(Guid BeneficiaryId, Guid OwnerUserId)
    : IRequest<bool>;

public sealed class AddBeneficiaryValidator : AbstractValidator<AddBeneficiaryCommand>
{
    public AddBeneficiaryValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(200);
        RuleFor(c => c.DestinationAccountId).NotEmpty();
    }
}

public sealed class AddBeneficiaryHandler(AccountDbContext db)
    : IRequestHandler<AddBeneficiaryCommand, BeneficiaryDto>
{
    public async Task<BeneficiaryDto> Handle(AddBeneficiaryCommand cmd, CancellationToken ct)
    {
        // Destination must be a real account in this bank.
        var exists = await db.Accounts.AnyAsync(a => a.Id == cmd.DestinationAccountId, ct);
        if (!exists) throw new NotFoundException("Destination account");
        var beneficiary = new Beneficiary
        {
            OwnerUserId = cmd.OwnerUserId,
            Name = cmd.Name.Trim(),
            DestinationAccountId = cmd.DestinationAccountId
        };
        db.Beneficiaries.Add(beneficiary);
        await db.SaveChangesAsync(ct);
        return BeneficiaryDto.From(beneficiary);
    }
}

public sealed class GetBeneficiariesHandler(AccountDbContext db)
    : IRequestHandler<GetBeneficiariesQuery, IReadOnlyList<BeneficiaryDto>>
{
    public async Task<IReadOnlyList<BeneficiaryDto>> Handle(
        GetBeneficiariesQuery query, CancellationToken ct)
    {
        var list = await db.Beneficiaries.AsNoTracking()
            .Where(b => b.OwnerUserId == query.OwnerUserId)
            .OrderBy(b => b.Name).ToListAsync(ct);
        return list.Select(BeneficiaryDto.From).ToList();
    }
}

public sealed class DeleteBeneficiaryHandler(AccountDbContext db)
    : IRequestHandler<DeleteBeneficiaryCommand, bool>
{
    public async Task<bool> Handle(DeleteBeneficiaryCommand cmd, CancellationToken ct)
    {
        var beneficiary = await db.Beneficiaries.FirstOrDefaultAsync(
            b => b.Id == cmd.BeneficiaryId && b.OwnerUserId == cmd.OwnerUserId, ct)
            ?? throw new NotFoundException("Beneficiary");
        db.Beneficiaries.Remove(beneficiary);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
