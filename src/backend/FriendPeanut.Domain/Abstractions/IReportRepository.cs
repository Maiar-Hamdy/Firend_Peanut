using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Domain.Abstractions
{
    public interface IReportRepository
    {
        // REP-03: Receipts and Issues
        Task<IReadOnlyList<ReceiptsIssuesRecord>> GetReceiptsIssuesReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? itemId, Guid? warehouseId, CancellationToken ct = default);

        // REP-06: Factory 1 Production
        Task<IReadOnlyList<Factory1ProductionRecord>> GetFactory1ProductionReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? factoryId, CancellationToken ct = default);

        // REP-12: Work Unit
        Task<IReadOnlyList<WorkUnitRecord>> GetWorkUnitReportAsync(
            Guid? seasonId, CancellationToken ct = default);

        // REP-09: Nesba Report (NEW)
        Task<NesbaReport> GetNesbaReportAsync(
            DateOnly fromDate, DateOnly toDate, Guid? itemId, CancellationToken ct = default);

        // REP-15: Party Activity Report (NEW)
        Task<PartyActivityReport> GetPartyActivityReportAsync(
            Guid? partyId, DateTime? fromDate, DateTime? toDate, CancellationToken ct = default);

        // REP-18: Executive KPIs (NEW)
        Task<ExecutiveKPIs> GetExecutiveKPIsAsync(
            DateOnly fromDate, DateOnly toDate, CancellationToken ct = default);
    }
}
