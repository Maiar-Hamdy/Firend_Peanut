namespace FriendPeanut.Domain.MasterData;

/// <summary>
/// CAT-01/02: the fixed, approved catalog taken verbatim from the source evidence
/// (07_REFERENCES/LATEST_CATALOG_AND_RUNS.md). Codes are immutable identifiers; Arabic names are
/// business values. This file is generated data: change the source evidence, not this table by hand.
/// </summary>
public static class FixedCatalog
{
    public sealed record WarehouseSeed(string Code, string NameAr, string DescriptionAr);

    public sealed record ItemSeed(string Code, string NameAr, string UnitCode, string WarehouseCode);

    public static readonly IReadOnlyList<WarehouseSeed> Warehouses =
    [
        new("RM", "مخزن الخام", "الخام الأربعة + الدش الراجع من إعادة الفرز"),
        new("MZ", "مخزن المفروز", "نواتج مصنع 1 + الهالك MZ-012"),
        new("MK", "مخزن المفروك", "نواتج مصنع 2 (9 أصناف)"),
        new("DS", "مخزن الدش", "نواتج مصنع 3 (17 صنف)"),
        new("AW", "مخزن العوينات", "أسمدة، مبيدات، تقاوي، وقود + جامبوهات خام"),
        new("PK", "مخزن مواد التعبئة", "8 أصناف تعبئة"),
    ];

    public static readonly IReadOnlyList<ItemSeed> Items =
    [
        new("RM-001", "خام عوينات", "TON", "RM"),
        new("RM-002", "خام فرافرة", "TON", "RM"),
        new("RM-003", "خام بلدي", "TON", "RM"),
        new("RM-004", "خام NC", "TON", "RM"),
        new("RM-005", "دش", "TON", "RM"),
        new("MZ-001", "7/9", "TON", "MZ"),
        new("MZ-002", "8/10", "TON", "MZ"),
        new("MZ-003", "9/11", "TON", "MZ"),
        new("MZ-004", "10/12", "TON", "MZ"),
        new("MZ-005", "11/13", "TON", "MZ"),
        new("MZ-006", "13/16", "TON", "MZ"),
        new("MZ-007", "اندرسيز", "TON", "MZ"),
        new("MZ-008", "خفيف", "TON", "MZ"),
        new("MZ-009", "روچيكت", "TON", "MZ"),
        new("MZ-010", "فرزة بنات", "TON", "MZ"),
        new("MZ-011", "هردة", "TON", "MZ"),
        new("MZ-012", "هالك", "TON", "MZ"),
        new("MZ-013", "شوائب", "TON", "MZ"),
        new("MZ-014", "محلي نمرة 1", "TON", "MZ"),
        new("MZ-015", "محلي نمرة 2", "TON", "MZ"),
        new("MK-001", "مفروك نمرة 1", "TON", "MK"),
        new("MK-002", "مفروك نمرة 2", "TON", "MK"),
        new("MK-003", "مفروك نمرة 3", "TON", "MK"),
        new("MK-004", "مفروك نمرة 1×2", "TON", "MK"),
        new("MK-005", "لبسة", "TON", "MK"),
        new("MK-006", "حت", "TON", "MK"),
        new("MK-007", "بودرة", "TON", "MK"),
        new("MK-008", "كسر", "TON", "MK"),
        new("MK-009", "قشر أحمر", "TON", "MK"),
        new("DS-001", "نمرة 1", "TON", "DS"),
        new("DS-002", "نمرة 2", "TON", "DS"),
        new("DS-003", "نمرة 3", "TON", "DS"),
        new("DS-004", "نمرة 4", "TON", "DS"),
        new("DS-005", "نمرة 1×2", "TON", "DS"),
        new("DS-006", "نمرة 1 NC", "TON", "DS"),
        new("DS-007", "نمرة 2 NC", "TON", "DS"),
        new("DS-008", "نمرة 3 NC", "TON", "DS"),
        new("DS-009", "نمرة 4 NC", "TON", "DS"),
        new("DS-010", "نمرة 1×2 NC", "TON", "DS"),
        new("DS-011", "نمرة 1 بلدي", "TON", "DS"),
        new("DS-012", "نمرة 2 بلدي", "TON", "DS"),
        new("DS-013", "نمرة 3 بلدي", "TON", "DS"),
        new("DS-014", "نمرة 4 بلدي", "TON", "DS"),
        new("DS-015", "نمرة 1×2 بلدي", "TON", "DS"),
        new("DS-016", "معطنة", "TON", "DS"),
        new("DS-017", "قشر", "TON", "DS"),
        new("PK-001", "جامبوهات خام", "COUNT", "PK"),
        new("PK-002", "خيط", "ROLL", "PK"),
        new("PK-003", "إبر", "PACK", "PK"),
        new("PK-004", "شكاير", "COUNT", "PK"),
        new("PK-005", "شكاير خيش", "COUNT", "PK"),
        new("PK-006", "زيت", "L", "PK"),
        new("PK-007", "جاز", "L", "PK"),
        new("PK-008", "جامبوهات تصدير", "COUNT", "PK"),
    ];

    /// <summary>CAT-02: retired codes are never reused or re-inserted.</summary>
    public static readonly IReadOnlySet<string> RetiredCodes = new HashSet<string>(StringComparer.Ordinal)
    {
        "AW-001",
        "MK-010",
        "MK-011",
        "MK-012",
        "MK-013",
        "MK-014",
        "MK-015",
        "MK-016",
        "MK-017",
    };

    public static readonly IReadOnlySet<string> FactoryCodes = new HashSet<string>(StringComparer.Ordinal) { "F1", "F2", "F3" };

    public static bool IsRetired(string code) => RetiredCodes.Contains(code);

    public static ItemSeed? FindItem(string code) => Items.FirstOrDefault(item => item.Code == code);
}
