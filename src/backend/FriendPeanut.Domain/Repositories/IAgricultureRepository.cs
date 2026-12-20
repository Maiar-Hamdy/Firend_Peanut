using System;
using System.Threading;
using System.Threading.Tasks;
using FriendPeanut.Domain.Agriculture;

namespace FriendPeanut.Domain.Repositories
{
    public interface IAgricultureRepository
    {
        // Seasons
        Task<AgriStage?> GetActiveStageAsync(Guid seasonId, CancellationToken ct);
        Task<AgriculturalSeason?> GetSeasonByIdAsync(Guid seasonId, CancellationToken ct);
        Task AddSeasonAsync(AgriculturalSeason season, CancellationToken ct);
        Task UpdateSeasonAsync(AgriculturalSeason season, CancellationToken ct);

        // Bayfts
        Task<Bayft?> GetBayftByIdAsync(Guid id, CancellationToken ct);
        Task AddBayftAsync(Bayft bayft, CancellationToken ct);

        // Equipment
        Task<Equipment?> GetEquipmentByIdAsync(Guid id, CancellationToken ct);
        Task AddEquipmentAsync(Equipment equipment, CancellationToken ct);
        Task AddEquipmentUsageAsync(EquipmentUsage usage, CancellationToken ct);

        // Vehicles & Trips
        Task<Vehicle?> GetVehicleByIdAsync(Guid id, CancellationToken ct);
        Task AddVehicleAsync(Vehicle vehicle, CancellationToken ct);
        Task AddTripAsync(Trip trip, CancellationToken ct);

        Task<AgriStage?> GetStageByIdAsync(Guid stageId, CancellationToken ct = default);
        Task AddCostAsync(AgriculturalCost cost, CancellationToken ct = default);    }
}
