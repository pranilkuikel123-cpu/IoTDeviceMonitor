using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Domain.Sorting;

/// <summary>Strategy pattern: one way of ordering items, which any sort algorithm can use.</summary>
public interface ISortStrategy<in T> : IComparer<T>
{
    string Name { get; }
}

/// <summary>Handles missing values once, so each strategy only contains its own rule.</summary>
public abstract class DeviceSort : ISortStrategy<Device>
{
    public abstract string Name { get; }

    public int Compare(Device? x, Device? y)
    {
        if (ReferenceEquals(x, y)) return 0;
        if (x is null) return -1;
        if (y is null) return 1;
        return CompareDevices(x, y);
    }

    protected abstract int CompareDevices(Device x, Device y);
}

public sealed class SortByName : DeviceSort
{
    public override string Name => "Name (A-Z)";
    protected override int CompareDevices(Device x, Device y) =>
        string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase);
}

public sealed class SortByIpAddress : DeviceSort
{
    public override string Name => "IP address";
    protected override int CompareDevices(Device x, Device y) => x.IpAddress.CompareTo(y.IpAddress);
}

public sealed class SortByUrgency : DeviceSort
{
    public override string Name => "Status (problems first)";

    protected override int CompareDevices(Device x, Device y) => Rank(x).CompareTo(Rank(y));

    private static int Rank(Device d) => d.Status switch
    {
        DeviceStatus.Offline => d.IsCritical ? 0 : 1,
        DeviceStatus.Maintenance => 2,
        _ => 3
    };
}

public sealed class SortByLastChanged : DeviceSort
{
    public override string Name => "Last changed (newest first)";
    protected override int CompareDevices(Device x, Device y) => y.LastChangedUtc.CompareTo(x.LastChangedUtc);
}

public sealed class SortById : DeviceSort
{
    public override string Name => "ID";

    /// <summary>The text used for both sorting and binary search. They must agree or the search fails.</summary>
    public static string Key(Device d) => d.Id.ToString("N");

    protected override int CompareDevices(Device x, Device y) => string.CompareOrdinal(Key(x), Key(y));
}
