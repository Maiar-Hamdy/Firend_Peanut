using FriendPeanut.Application.Ports.Identity;
using FriendPeanut.Domain.Identity;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FriendPeanut.Infrastructure.Identity;

/// <summary>EF-backed device enrollment persistence (AUTH-06).</summary>
public sealed class EfDeviceStore(FriendPeanutDbContext db) : IDeviceStore
{
    public void AddDevice(Device device, DeviceCertificate certificate, DeviceEnrollment enrollment)
    {
        db.Devices.Add(device);
        db.DeviceCertificates.Add(certificate);
        db.DeviceEnrollments.Add(enrollment);
    }

    public Task<Device?> FindDeviceByIdAsync(Guid deviceId, CancellationToken cancellationToken)
        => db.Devices.AsNoTracking().SingleOrDefaultAsync(d => d.Id == deviceId, cancellationToken);

    public Task<DeviceEnrollment?> FindPendingEnrollmentAsync(Guid deviceId, CancellationToken cancellationToken)
        => db.DeviceEnrollments.AsNoTracking()
            .Where(e => e.DeviceId == deviceId && e.Status == DeviceEnrollmentStatus.Pending)
            .OrderByDescending(e => e.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DeviceCertificate>> GetCertificatesAsync(Guid deviceId, CancellationToken cancellationToken)
        => await db.DeviceCertificates.AsNoTracking()
            .Where(c => c.DeviceId == deviceId)
            .ToListAsync(cancellationToken);
}
