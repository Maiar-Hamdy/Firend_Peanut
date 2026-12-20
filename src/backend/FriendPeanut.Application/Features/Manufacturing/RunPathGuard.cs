using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Production;
using FriendPeanut.Domain.Repositories;

namespace FriendPeanut.Application.Features.Manufacturing;

/// <summary>
/// Resolves item identities to catalog codes and validates them against the frozen run definition,
/// so invalid factory/run/item combinations fail on the server (CAT-06, MFG-04/05/07).
/// </summary>
public interface IRunPathGuard
{
    /// <summary>Returns null when valid, otherwise a user-facing error message.</summary>
    Task<string?> ValidateAsync(
        string? runCode,
        int factory,
        IReadOnlyCollection<Guid> inputItemIds,
        IReadOnlyCollection<Guid> outputItemIds,
        bool requireExternalRun,
        CancellationToken ct);
}

public sealed class RunPathGuard : IRunPathGuard
{
    private readonly IMasterDataRepository _masterData;

    public RunPathGuard(IMasterDataRepository masterData)
    {
        _masterData = masterData ?? throw new ArgumentNullException(nameof(masterData));
    }

    public async Task<string?> ValidateAsync(
        string? runCode,
        int factory,
        IReadOnlyCollection<Guid> inputItemIds,
        IReadOnlyCollection<Guid> outputItemIds,
        bool requireExternalRun,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(runCode))
            return "RunCode is required.";

        var inputCodes = await ResolveCodesAsync(inputItemIds, ct);
        var outputCodes = await ResolveCodesAsync(outputItemIds, ct);
        if (inputCodes is null || outputCodes is null)
            return "One or more items do not exist.";

        var errors = RunPathValidator.Validate(runCode.Trim(), factory, inputCodes, outputCodes, requireExternalRun);
        return errors.Count == 0 ? null : string.Join(" ", errors);
    }

    private async Task<List<string>?> ResolveCodesAsync(IEnumerable<Guid> itemIds, CancellationToken ct)
    {
        var codes = new List<string>();
        foreach (var itemId in itemIds.Distinct())
        {
            var item = await _masterData.GetItemByIdAsync(itemId, ct);
            if (item is null) return null;
            codes.Add(item.Code);
        }

        return codes;
    }
}
