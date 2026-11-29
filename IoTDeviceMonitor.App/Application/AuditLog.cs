using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Application;

/// <summary>Observer: writes every saved device change to the log.</summary>
public sealed class AuditLog
{
    private readonly IAppLogger _logger;

    public AuditLog(IAppLogger logger) => _logger = logger;

    public void Watch(DeviceService service) => service.Changed += Record;

    private void Record(DeviceChange change)
    {
        Device device = (change.After ?? change.Before)!;
        string subject = $"'{device.Name}' [{device.Id}]";

        switch (change.Kind)
        {
            case ChangeKind.Added:
                _logger.Info($"Added {device.TypeName} {subject} at {device.IpAddress}.");
                break;
            case ChangeKind.Removed:
                _logger.Info($"Removed {subject}.");
                break;
            case ChangeKind.DetailsChanged:
                _logger.Info($"Edited {subject}: {Describe(change.Before!)} -> {Describe(change.After!)}.");
                break;
            case ChangeKind.StatusChanged:
                string message = $"Status of {subject}: {change.Before!.Status} -> {device.Status}.";
                if (device.IsCritical && device.Status == DeviceStatus.Offline)
                    _logger.Warning(message + " Critical device is offline.");
                else
                    _logger.Info(message);
                break;
        }
    }

    private static string Describe(Device d) => $"{d.Name}, {d.IpAddress}, {d.Location}";
}
