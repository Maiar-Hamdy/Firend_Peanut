using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Services
{
    // =========================================================================
    // REP-03: Receipts and Issues Report
    // =========================================================================
    public record ReceiptsIssuesReportRequest(DateOnly FromDate, DateOnly ToDate, Guid? ItemId, Guid? WarehouseId);

    public interface IReceiptsIssuesReportService
    {
        Task<IReadOnlyList<ReceiptsIssuesRecord>> GenerateAsync(ReceiptsIssuesReportRequest request, CancellationToken ct);
    }

    public class ReceiptsIssuesReportService : IReceiptsIssuesReportService
    {
        private readonly IReportRepository _reportRepo;

        public ReceiptsIssuesReportService(IReportRepository reportRepo)
        {
            _reportRepo = reportRepo;
        }

        public async Task<IReadOnlyList<ReceiptsIssuesRecord>> GenerateAsync(ReceiptsIssuesReportRequest request, CancellationToken ct)
        {
            return await _reportRepo.GetReceiptsIssuesReportAsync(
                request.FromDate, request.ToDate, request.ItemId, request.WarehouseId, ct);
        }
    }

    // =========================================================================
    // REP-06: Factory 1 Production Report
    // =========================================================================
    public record Factory1ProductionReportRequest(DateOnly FromDate, DateOnly ToDate, Guid? FactoryId);

    public interface IFactory1ProductionReportService
    {
        Task<IReadOnlyList<Factory1ProductionRecord>> GenerateAsync(Factory1ProductionReportRequest request, CancellationToken ct);
    }

    public class Factory1ProductionReportService : IFactory1ProductionReportService
    {
        private readonly IReportRepository _reportRepo;

        public Factory1ProductionReportService(IReportRepository reportRepo)
        {
            _reportRepo = reportRepo;
        }

        public async Task<IReadOnlyList<Factory1ProductionRecord>> GenerateAsync(Factory1ProductionReportRequest request, CancellationToken ct)
        {
            return await _reportRepo.GetFactory1ProductionReportAsync(
                request.FromDate, request.ToDate, request.FactoryId, ct);
        }
    }

    // =========================================================================
    // REP-12: Work Unit Report
    // =========================================================================
    public record WorkUnitReportRequest(Guid? SeasonId);

    public interface IWorkUnitReportService
    {
        Task<IReadOnlyList<WorkUnitRecord>> GenerateAsync(WorkUnitReportRequest request, CancellationToken ct);
    }

    public class WorkUnitReportService : IWorkUnitReportService
    {
        private readonly IReportRepository _reportRepo;

        public WorkUnitReportService(IReportRepository reportRepo)
        {
            _reportRepo = reportRepo;
        }

        public async Task<IReadOnlyList<WorkUnitRecord>> GenerateAsync(WorkUnitReportRequest request, CancellationToken ct)
        {
            return await _reportRepo.GetWorkUnitReportAsync(request.SeasonId, ct);
        }
    }
}
