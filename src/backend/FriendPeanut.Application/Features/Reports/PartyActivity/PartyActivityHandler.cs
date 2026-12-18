using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Application.Common;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Application.Features.Reports.PartyActivity;

public record PartyActivityQuery(Guid PartyId, DateOnly FromDate, DateOnly ToDate);

public record PartyActivityDto(
    Guid PartyId,
    string PartyName,
    int TotalTransactions,
    decimal TotalAmount,
    decimal OutstandingBalance
);

public class PartyActivityHandler
{
    private readonly IRepository<Party> _partyRepo;

    public PartyActivityHandler(IRepository<Party> partyRepo)
    {
        _partyRepo = partyRepo;
    }

    public async Task<Result<IReadOnlyList<PartyActivityDto>>> HandleAsync(
        PartyActivityQuery query, CancellationToken cancellationToken)
    {
        var party = await _partyRepo.GetByIdAsync(query.PartyId, cancellationToken);
        if (party == null)
        {
            return Result<IReadOnlyList<PartyActivityDto>>.Failure("Party not found");
        }

        var dto = new PartyActivityDto(
            party.Id,
            party.NameAr,
            0,
            0m,
            0m
        );

        return Result<IReadOnlyList<PartyActivityDto>>.Success(new[] { dto });
    }
}
