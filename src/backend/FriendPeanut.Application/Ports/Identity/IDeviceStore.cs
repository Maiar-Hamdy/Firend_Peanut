using FriendPeanut.Domain.Identity;

namespace FriendPeanut.Application.Ports.Identity;

/// <summary>Persistence for devices, certificates, and enrollments (AUTH-06; DATA §3).</summary>
public interface IDeviceStore
{
    void AddDevice(Device device, DeviceCertificate certificate, DeviceEnrollment enrollment);

    Task<Device?> FindDeviceByIdAsync(Guid deviceId, CancellationToken cancellationToken);

    Task<DeviceEnrollment?> FindPendingEnrollmentAsync(Guid deviceId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DeviceCertificate>> GetCertificatesAsync(Guid deviceId, CancellationToken cancellationToken);
}
