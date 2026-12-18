using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Exceptions;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Application.Common.Transactions;

namespace FriendPeanut.Application.Services
{
    public record SeasonRequest(string Name, DateTime StartDate);
    public record BayftRequest(string Code, string NameAr, Guid SeasonId, string Location);
    public record EquipmentRequest(string Code, string NameAr);
    public record EquipmentUsageRequest(Guid EquipmentId, Guid BayftId, Guid StageId, decimal Quantity, string Unit);
    public record VehicleRequest(string PlateNumber, string Type, string DriverName);
    public record TripRequest(Guid VehicleId, Guid BayftId, string Destination, decimal Quantity, DateTime TripDate);

    public interface ISeasonService { Task<Guid> CreateAsync(SeasonRequest request, CancellationToken ct); Task CloseAsync(Guid seasonId, CancellationToken ct); }
    public interface IBayftService { Task<Guid> CreateAsync(BayftRequest request, CancellationToken ct); }
    public interface IEquipmentService { Task<Guid> RegisterAsync(EquipmentRequest request, CancellationToken ct); Task<Guid> RecordUsageAsync(EquipmentUsageRequest request, CancellationToken ct); }
    public interface ITransportService { Task<Guid> RegisterVehicleAsync(VehicleRequest request, CancellationToken ct); Task<Guid> RecordTripAsync(TripRequest request, CancellationToken ct); }

    public class SeasonService : ISeasonService
    {
        private readonly IAgricultureRepository _repo; private readonly IUnitOfWork _uow;
        public SeasonService(IAgricultureRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }
        public async Task<Guid> CreateAsync(SeasonRequest request, CancellationToken ct)
        {
            var season = new AgriculturalSeason(Guid.NewGuid(), request.Name, request.StartDate);
            await _repo.AddSeasonAsync(season, ct); await _uow.SaveChangesAsync(ct); return season.Id;
        }
        public async Task CloseAsync(Guid seasonId, CancellationToken ct)
        {
            var season = await _repo.GetSeasonByIdAsync(seasonId, ct) ?? throw new NotFoundException("الموسم غير موجود");
            if (season.IsClosed) throw new DomainException("الموسم مغلق بالفعل");
            season.Close(DateTime.UtcNow);
            await _repo.UpdateSeasonAsync(season, ct); await _uow.SaveChangesAsync(ct);
        }
    }

    public class BayftService : IBayftService
    {
        private readonly IAgricultureRepository _repo; private readonly IUnitOfWork _uow;
        public BayftService(IAgricultureRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }
        public async Task<Guid> CreateAsync(BayftRequest request, CancellationToken ct)
        {
            var season = await _repo.GetSeasonByIdAsync(request.SeasonId, ct) ?? throw new NotFoundException("الموسم غير موجود");
            if (season.IsClosed) throw new DomainException("لا يمكن إنشاء وحدة عمل في موسم مغلق");
            var bayft = new Bayft(Guid.NewGuid(), request.Code, request.NameAr, request.SeasonId, request.Location);
            await _repo.AddBayftAsync(bayft, ct); await _uow.SaveChangesAsync(ct); return bayft.Id;
        }
    }

    public class EquipmentService : IEquipmentService
    {
        private readonly IAgricultureRepository _repo; private readonly IUnitOfWork _uow;
        public EquipmentService(IAgricultureRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }
        public async Task<Guid> RegisterAsync(EquipmentRequest request, CancellationToken ct)
        {
            var eq = new Equipment(Guid.NewGuid(), request.Code, request.NameAr);
            await _repo.AddEquipmentAsync(eq, ct); await _uow.SaveChangesAsync(ct); return eq.Id;
        }
        public async Task<Guid> RecordUsageAsync(EquipmentUsageRequest request, CancellationToken ct)
        {
            var usage = new EquipmentUsage(Guid.NewGuid(), request.EquipmentId, request.BayftId, request.StageId, request.Quantity, request.Unit, DateTime.UtcNow);
            await _repo.AddEquipmentUsageAsync(usage, ct); await _uow.SaveChangesAsync(ct); return usage.Id;
        }
    }

    public class TransportService : ITransportService
    {
        private readonly IAgricultureRepository _repo; private readonly IUnitOfWork _uow;
        public TransportService(IAgricultureRepository repo, IUnitOfWork uow) { _repo = repo; _uow = uow; }
        public async Task<Guid> RegisterVehicleAsync(VehicleRequest request, CancellationToken ct)
        {
            var v = new Vehicle(Guid.NewGuid(), request.PlateNumber, request.Type, request.DriverName);
            await _repo.AddVehicleAsync(v, ct); await _uow.SaveChangesAsync(ct); return v.Id;
        }
        public async Task<Guid> RecordTripAsync(TripRequest request, CancellationToken ct)
        {
            var trip = new Trip(Guid.NewGuid(), request.VehicleId, request.BayftId, request.Destination, request.Quantity, request.TripDate);
            await _repo.AddTripAsync(trip, ct); await _uow.SaveChangesAsync(ct); return trip.Id;
        }
    }
}



