using FriendPeanut.Domain.MasterData;
using FriendPeanut.Domain.Shared;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FriendPeanut.Application.Features.Finance.Parties;

public class CreatePartyHandler
{
    private readonly IPartyRepository _repository;

    public CreatePartyHandler(IPartyRepository repository)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
    }

    public async Task<PartyDto> HandleAsync(CreatePartyCommand command, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(command.Code) || command.Code.Length > 50)
            throw new DomainException("Party code is required and must be under 50 characters.");

        if (!Enum.TryParse<PartyType>(command.PartyType, true, out var partyType))
            throw new DomainException("Invalid party type. Must be Customer, Supplier, or Both.");

        if (!decimal.TryParse(command.CreditLimitDecimalString, out var creditLimit) || creditLimit < 0)
            throw new DomainException("Credit limit must be a valid, non-negative decimal string.");

        var normalizedCode = command.Code.Trim().ToUpperInvariant();
        var existingByCode = await _repository.GetByCodeAsync(normalizedCode, ct);
        if (existingByCode != null)
            throw new DomainException($"A party with code '{command.Code}' already exists.");

        if (!string.IsNullOrWhiteSpace(command.TaxNumber))
        {
            var existingByTax = await _repository.GetByTaxNumberAsync(command.TaxNumber.Trim(), ct);
            if (existingByTax != null)
                throw new DomainException("A party with this Tax Number already exists.");
        }

        var party = new Party(
            Guid.NewGuid(),
            normalizedCode,
            command.Name,
            string.IsNullOrWhiteSpace(command.NameAr) ? command.Name : command.NameAr,
            partyType
        );

        await _repository.AddAsync(party, ct);
        await _repository.SaveChangesAsync(ct);

        return PartyDto.FromDomain(party);
    }
}
