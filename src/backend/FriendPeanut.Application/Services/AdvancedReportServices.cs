using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Abstractions;
using FriendPeanut.Domain.Reports;

namespace FriendPeanut.Application.Services
{
    // =========================================================================
    // REP-09: Nesba Report Service
    // =========================================================================
    public record NesbaReportRequest(DateOnly FromDate, DateOnly ToDate, Guid? ItemId);

    public interface INesbaReportService
    {
        Task<NesbaReport> GenerateAsync(NesbaReportRequest request, CancellationToken ct);
    }

    public class NesbaReportService : INesbaReportService
    {
        private readonly IReportRepository _repo;
        public NesbaReportService(IReportRepository repo) => _repo = repo;

        public async Task<NesbaReport> GenerateAsync(NesbaReportRequest request, CancellationToken ct)
            => await _repo.GetNesbaReportAsync(request.FromDate, request.ToDate, request.ItemId, ct);
    }

    // =========================================================================
    // REP-15: Party Activity Report Service
    // =========================================================================
    public record PartyActivityReportRequest(Guid? PartyId, DateTime? FromDate, DateTime? ToDate);

    public interface IPartyActivityReportService
    {
        Task<PartyActivityReport> GenerateAsync(PartyActivityReportRequest request, CancellationToken ct);
    }

    public class PartyActivityReportService : IPartyActivityReportService
    {
        private readonly IReportRepository _repo;
        public PartyActivityReportService(IReportRepository repo) => _repo = repo;

        public async Task<PartyActivityReport> GenerateAsync(PartyActivityReportRequest request, CancellationToken ct)
            => await _repo.GetPartyActivityReportAsync(request.PartyId, request.FromDate, request.ToDate, ct);
    }

    // =========================================================================
    // REP-18: Executive KPIs Service
    // =========================================================================
    public record ExecutiveKPIsRequest(DateOnly FromDate, DateOnly ToDate);

    public interface IExecutiveKPIsService
    {
        Task<ExecutiveKPIs> GenerateAsync(ExecutiveKPIsRequest request, CancellationToken ct);
    }

    public class ExecutiveKPIsService : IExecutiveKPIsService
    {
        private readonly IReportRepository _repo;
        public ExecutiveKPIsService(IReportRepository repo) => _repo = repo;

        public async Task<ExecutiveKPIs> GenerateAsync(ExecutiveKPIsRequest request, CancellationToken ct)
            => await _repo.GetExecutiveKPIsAsync(request.FromDate, request.ToDate, ct);
    }
}
