using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using FriendPeanut.Domain.Agriculture;
using FriendPeanut.Domain.Repositories;
using FriendPeanut.Infrastructure.Persistence;

namespace FriendPeanut.Infrastructure.Repositories
{
    public class AgricultureRepository : IAgricultureRepository
    {
        private readonly FriendPeanutDbContext _context;

        public AgricultureRepository(FriendPeanutDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        // =========================================================================
        // Seasons
        // =========================================================================
        public async Task<AgriculturalSeason?> GetSeasonByIdAsync(Guid seasonId, CancellationToken ct = default)
        {
            return await _context.Set<AgriculturalSeason>().FirstOrDefaultAsync(s => s.Id == seasonId, ct);
        }

        public async Task AddSeasonAsync(AgriculturalSeason season, CancellationToken ct = default)
        {
            await _context.Set<AgriculturalSeason>().AddAsync(season, ct);
        }

        public async Task UpdateSeasonAsync(AgriculturalSeason season, CancellationToken ct = default)
        {
            _context.Set<AgriculturalSeason>().Update(season);
            await Task.CompletedTask;
        }

        // =========================================================================
        // Bayft (Work Units)
        // =========================================================================
        public async Task<Bayft?> GetBayftByIdAsync(Guid bayftId, CancellationToken ct = default)
        {
            return await _context.Set<Bayft>().FirstOrDefaultAsync(b => b.Id == bayftId, ct);
        }

        public async Task AddBayftAsync(Bayft bayft, CancellationToken ct = default)
        {
            await _context.Set<Bayft>().AddAsync(bayft, ct);
        }

        // =========================================================================
        // Stages
        // =========================================================================
        public async Task<AgriStage?> GetActiveStageAsync(Guid seasonId, CancellationToken ct = default)
        {
            return await _context.Set<AgriStage>()
                .Where(s => !s.EndsOn.HasValue || s.EndsOn.Value >= DateOnly.FromDateTime(DateTime.UtcNow))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<AgriStage?> GetStageByIdAsync(Guid stageId, CancellationToken ct = default)
        {
            return await _context.Set<AgriStage>().FirstOrDefaultAsync(s => s.Id == stageId, ct);
        }

        // =========================================================================
        // Equipment
        // =========================================================================
        public async Task<Equipment?> GetEquipmentByIdAsync(Guid equipmentId, CancellationToken ct = default)
        {
            return await _context.Set<Equipment>().FirstOrDefaultAsync(e => e.Id == equipmentId, ct);
        }

        public async Task AddEquipmentAsync(Equipment equipment, CancellationToken ct = default)
        {
            await _context.Set<Equipment>().AddAsync(equipment, ct);
        }

        public async Task AddEquipmentUsageAsync(EquipmentUsage usage, CancellationToken ct = default)
        {
            await _context.Set<EquipmentUsage>().AddAsync(usage, ct);
        }

        // =========================================================================
        // Transport (Vehicles & Trips)
        // =========================================================================
        public async Task<Vehicle?> GetVehicleByIdAsync(Guid vehicleId, CancellationToken ct = default)
        {
            return await _context.Set<Vehicle>().FirstOrDefaultAsync(v => v.Id == vehicleId, ct);
        }

        public async Task AddVehicleAsync(Vehicle vehicle, CancellationToken ct = default)
        {
            await _context.Set<Vehicle>().AddAsync(vehicle, ct);
        }

        public async Task AddTripAsync(Trip trip, CancellationToken ct = default)
        {
            await _context.Set<Trip>().AddAsync(trip, ct);
        }

        // =========================================================================
        // Costs
        // =========================================================================
        public async Task AddCostAsync(AgriculturalCost cost, CancellationToken ct = default)
        {
            await _context.Set<AgriculturalCost>().AddAsync(cost, ct);
        }
    }
}
