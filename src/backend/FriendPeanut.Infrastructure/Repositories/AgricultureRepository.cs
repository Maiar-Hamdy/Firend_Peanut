using System;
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

        public async Task<AgriStage?> GetActiveStageAsync(Guid seasonId, CancellationToken ct)
        {
            // AgriStage مرتبط بـ WorkUnitId وليس SeasonId مباشرة
            // نبحث عن المراحل النشطة (التي لم تنته بعد)
            return await _context.Set<AgriStage>()
                .Where(s => !s.EndsOn.HasValue || s.EndsOn.Value >= DateOnly.FromDateTime(DateTime.UtcNow))
                .FirstOrDefaultAsync(ct);
        }

        public async Task<AgriculturalSeason?> GetSeasonByIdAsync(Guid seasonId, CancellationToken ct)
            => await _context.Set<AgriculturalSeason>().FirstOrDefaultAsync(s => s.Id == seasonId, ct);

        public async Task AddSeasonAsync(AgriculturalSeason season, CancellationToken ct)
            => await _context.Set<AgriculturalSeason>().AddAsync(season, ct);

        public async Task UpdateSeasonAsync(AgriculturalSeason season, CancellationToken ct)
        {
            _context.Set<AgriculturalSeason>().Update(season);
            await Task.CompletedTask;
        }

        public async Task<Bayft?> GetBayftByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Bayft>().FirstOrDefaultAsync(b => b.Id == id, ct);

        public async Task AddBayftAsync(Bayft bayft, CancellationToken ct)
            => await _context.Set<Bayft>().AddAsync(bayft, ct);

        public async Task<Equipment?> GetEquipmentByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Equipment>().FirstOrDefaultAsync(e => e.Id == id, ct);

        public async Task AddEquipmentAsync(Equipment equipment, CancellationToken ct)
            => await _context.Set<Equipment>().AddAsync(equipment, ct);

        public async Task AddEquipmentUsageAsync(EquipmentUsage usage, CancellationToken ct)
            => await _context.Set<EquipmentUsage>().AddAsync(usage, ct);

        public async Task<Vehicle?> GetVehicleByIdAsync(Guid id, CancellationToken ct)
            => await _context.Set<Vehicle>().FirstOrDefaultAsync(v => v.Id == id, ct);

        public async Task AddVehicleAsync(Vehicle vehicle, CancellationToken ct)
            => await _context.Set<Vehicle>().AddAsync(vehicle, ct);

        public async Task AddTripAsync(Trip trip, CancellationToken ct)
            => await _context.Set<Trip>().AddAsync(trip, ct);
    }
}
