using System;
using System.Collections.Generic;

namespace FriendPeanut.Domain.Reports
{
    // REP-09: Nesba and Recovered-Product Report
    public record NesbaReportLine(
        string ItemCode,
        decimal InputQty,
        decimal OutputQty,
        decimal RecoveredQty,
        decimal NesbaPercentage);

    public record NesbaReport(
        DateOnly FromDate,
        DateOnly ToDate,
        IReadOnlyList<NesbaReportLine> Lines,
        decimal TotalInput,
        decimal TotalOutput,
        decimal AverageNesba);

    // REP-15: Customer and Supplier Activity Report
    public record PartyActivityLine(
        string PartyCode,
        string PartyName,
        string DocumentType,
        decimal TotalAmount,
        int DocumentCount,
        DateTime LastActivity);

    public record PartyActivityReport(
        IReadOnlyList<PartyActivityLine> Lines,
        decimal GrandTotal);

    // REP-18: Executive Operational KPIs
    public record ExecutiveKPIs(
        DateOnly FromDate,
        DateOnly ToDate,
        decimal TotalStockValue,
        decimal TotalReceipts,
        decimal TotalIssues,
        decimal ProductionEfficiency,
        decimal WastePercentage,
        int ActiveSeasons,
        int ActiveBayfts,
        int TotalDocuments,
        int ActiveItems);
}
