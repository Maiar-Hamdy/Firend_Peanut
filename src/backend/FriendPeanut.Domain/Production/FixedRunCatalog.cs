namespace FriendPeanut.Domain.Production;

public enum RunKind { Primary, Resort, External }

/// <summary>CAT-06/MFG: one approved run path with its frozen allowed input and output catalog.</summary>
public sealed record RunPath(string Code, int Factory, RunKind Kind, string NameAr, IReadOnlyList<string> AllowedInputs, IReadOnlyList<string> AllowedOutputs);

/// <summary>
/// The 21 baseline runs (10 sorting/re-sorting, 5 peeling, 6 cracking) generated from the source
/// evidence. External runs consume customer-owned material, so their inputs are not company stock.
/// </summary>
public static class FixedRunCatalog
{
    public static readonly IReadOnlyList<RunPath> All =
    [
        new("f1-aw", 1, RunKind.Primary, "تشغيلة عوينات",
            ["RM-001"],
            ["MZ-001", "MZ-002", "MZ-003", "MZ-004", "MZ-005", "MZ-006", "MZ-007", "MZ-008", "MZ-009", "MZ-010", "MZ-011", "MZ-013", "MZ-014", "MZ-015"]),
        new("f1-fr", 1, RunKind.Primary, "تشغيلة فرافرة",
            ["RM-002"],
            ["MZ-001", "MZ-002", "MZ-003", "MZ-004", "MZ-005", "MZ-006", "MZ-007", "MZ-008", "MZ-009", "MZ-010", "MZ-011", "MZ-013", "MZ-014", "MZ-015"]),
        new("f1-bl", 1, RunKind.Primary, "تشغيلة بلدي",
            ["RM-003"],
            ["MZ-001", "MZ-002", "MZ-003", "MZ-004", "MZ-005", "MZ-006", "MZ-007", "MZ-008", "MZ-009", "MZ-010", "MZ-011", "MZ-013", "MZ-014", "MZ-015"]),
        new("f1-nc", 1, RunKind.Primary, "تشغيلة NC",
            ["RM-004"],
            ["MZ-001", "MZ-002", "MZ-003", "MZ-004", "MZ-005", "MZ-006", "MZ-007", "MZ-008", "MZ-009", "MZ-010", "MZ-011", "MZ-013", "MZ-014", "MZ-015"]),
        new("f1-ex", 1, RunKind.External, "تشغيلة خارج",
            ["RM-001", "RM-002", "RM-003", "RM-004"],
            ["MZ-001", "MZ-002", "MZ-003", "MZ-004", "MZ-005", "MZ-006", "MZ-007", "MZ-008", "MZ-009", "MZ-010", "MZ-011", "MZ-013", "MZ-014", "MZ-015"]),
        new("f1-rj", 1, RunKind.Resort, "تشغيلة روچيكت",
            ["MZ-009"],
            ["MZ-014", "MZ-015", "RM-005"]),
        new("f1-bn", 1, RunKind.Resort, "تشغيلة فرزة بنات",
            ["MZ-010"],
            ["MZ-014", "MZ-015", "RM-005"]),
        new("f1-1113", 1, RunKind.Resort, "تشغيلة 11/13",
            ["MZ-005"],
            ["MZ-005", "RM-005"]),
        new("f1-1316", 1, RunKind.Resort, "تشغيلة 13/16",
            ["MZ-006"],
            ["MZ-006", "RM-005"]),
        new("f1-und", 1, RunKind.Resort, "تشغيلة اندرسيز",
            ["MZ-007"],
            ["MZ-007", "RM-005"]),
        new("f2-1", 2, RunKind.Primary, "تشغيلة نمرة 1",
            ["DS-001", "DS-006", "DS-011"],
            ["MK-001", "MK-005", "MK-006", "MK-007", "MK-008", "MK-009"]),
        new("f2-2", 2, RunKind.Primary, "تشغيلة نمرة 2",
            ["DS-002", "DS-007", "DS-012"],
            ["MK-002", "MK-005", "MK-006", "MK-007", "MK-008", "MK-009"]),
        new("f2-3", 2, RunKind.Primary, "تشغيلة نمرة 3",
            ["DS-003", "DS-008", "DS-013", "MZ-011"],
            ["MK-003", "MK-005", "MK-006", "MK-007", "MK-008", "MK-009"]),
        new("f2-12", 2, RunKind.Primary, "تشغيلة نمرة 1×2",
            ["DS-005", "DS-010", "DS-015"],
            ["MK-004", "MK-005", "MK-006", "MK-007", "MK-008", "MK-009"]),
        new("f2-ex", 2, RunKind.External, "تشغيلة مفروك خارج",
            ["DS-001", "DS-002", "DS-003", "DS-005", "DS-006", "DS-007", "DS-008", "DS-010", "DS-011", "DS-012", "DS-013", "DS-015", "MZ-011"],
            ["MK-001", "MK-002", "MK-003", "MK-004", "MK-005", "MK-006", "MK-007", "MK-008", "MK-009"]),
        new("f3-aw", 3, RunKind.Primary, "تشغيلة دش عوينات",
            ["RM-001"],
            ["DS-001", "DS-002", "DS-005", "DS-003", "DS-004", "DS-017", "DS-016"]),
        new("f3-fr", 3, RunKind.Primary, "تشغيلة دش فرافرة",
            ["RM-002"],
            ["DS-001", "DS-002", "DS-005", "DS-003", "DS-004", "DS-017", "DS-016"]),
        new("f3-only", 3, RunKind.Primary, "تشغيلة دش فقط",
            ["RM-005"],
            ["DS-001", "DS-002", "DS-005", "DS-003", "DS-004", "DS-017", "DS-016"]),
        new("f3-nc", 3, RunKind.Primary, "تشغيلة دش NC",
            ["RM-004"],
            ["DS-006", "DS-007", "DS-010", "DS-008", "DS-009", "DS-017", "DS-016"]),
        new("f3-bl", 3, RunKind.Primary, "تشغيلة دش بلدي",
            ["RM-003"],
            ["DS-011", "DS-012", "DS-015", "DS-013", "DS-014", "DS-017", "DS-016"]),
        new("f3-ex", 3, RunKind.External, "تشغيلة دش خارج",
            ["RM-001", "RM-002", "RM-003", "RM-004", "RM-005"],
            ["DS-001", "DS-002", "DS-005", "DS-003", "DS-004", "DS-017", "DS-016"]),
    ];

    public static RunPath? Find(string runCode) =>
        All.FirstOrDefault(run => string.Equals(run.Code, runCode, StringComparison.Ordinal));
}
