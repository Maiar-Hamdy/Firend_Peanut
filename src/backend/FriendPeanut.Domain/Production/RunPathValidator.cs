using FriendPeanut.Domain.MasterData;

namespace FriendPeanut.Domain.Production;

/// <summary>
/// MFG-02/04/05/07, CAT-06: checks a proposed completion against the frozen run definition.
/// Pure domain logic over item codes; returns every violation so callers can report them together.
/// </summary>
public static class RunPathValidator
{
    private static readonly HashSet<string> MassUnitCodes = new(StringComparer.Ordinal) { "TON", "KG" };

    public static IReadOnlyList<string> Validate(
        string runCode,
        int expectedFactory,
        IReadOnlyCollection<string> inputItemCodes,
        IReadOnlyCollection<string> outputItemCodes,
        bool requireExternalRun = false)
    {
        var errors = new List<string>();

        var run = FixedRunCatalog.Find(runCode);
        if (run is null)
        {
            errors.Add($"Run '{runCode}' is not an approved run definition.");
            return errors;
        }

        if (run.Factory != expectedFactory)
            errors.Add($"Run '{run.Code}' belongs to factory {run.Factory}, not factory {expectedFactory}.");

        if (requireExternalRun && run.Kind != RunKind.External)
            errors.Add($"Run '{run.Code}' is not an external-customer run.");
        if (!requireExternalRun && run.Kind == RunKind.External)
            errors.Add($"Run '{run.Code}' is an external-customer run and cannot move company stock.");

        if (inputItemCodes.Count == 0) errors.Add("At least one input item is required.");
        if (outputItemCodes.Count == 0) errors.Add("At least one output item is required.");

        foreach (var code in inputItemCodes.Distinct(StringComparer.Ordinal))
        {
            if (!run.AllowedInputs.Contains(code, StringComparer.Ordinal))
                errors.Add($"Item '{code}' is not an allowed input of run '{run.Code}'.");
        }

        foreach (var code in outputItemCodes.Distinct(StringComparer.Ordinal))
        {
            if (!run.AllowedOutputs.Contains(code, StringComparer.Ordinal))
                errors.Add($"Item '{code}' is not an allowed output of run '{run.Code}'.");
        }

        // Mass reconciliation compares like with like: every moved item must be a mass-unit catalog item.
        foreach (var code in inputItemCodes.Concat(outputItemCodes).Distinct(StringComparer.Ordinal))
        {
            var item = FixedCatalog.FindItem(code);
            if (item is null)
                errors.Add($"Item '{code}' is not in the approved catalog.");
            else if (!MassUnitCodes.Contains(item.UnitCode))
                errors.Add($"Item '{code}' is measured in {item.UnitCode}, which cannot be mass-reconciled.");
        }

        return errors;
    }
}
