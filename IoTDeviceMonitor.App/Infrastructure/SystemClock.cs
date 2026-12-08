using IoTDeviceMonitor.Application;

namespace IoTDeviceMonitor.Infrastructure;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
