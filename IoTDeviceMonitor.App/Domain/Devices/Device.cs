namespace IoTDeviceMonitor.Domain.Devices;

public enum DeviceStatus
{
    Online,
    Offline,
    Maintenance
}

/// <summary>The data every kind of device has. Grouped so constructors stay short.</summary>
public sealed record DeviceProfile(
    Guid Id,
    string Name,
    IpAddressV4 IpAddress,
    string Location,
    DeviceStatus Status,
    DateTimeOffset CreatedUtc,
    DateTimeOffset LastChangedUtc);

/// <summary>
/// Base class for every monitored device. Devices are immutable: a "change" returns a new object.
/// Nobody can alter a device behind the inventory's back, and an old copy is always available to
/// compare with or go back to. The constructor checks everything, so an invalid device cannot exist.
/// </summary>
public abstract record Device
{
    protected Device(DeviceProfile profile)
    {
        if (profile.Id == Guid.Empty)
            throw new ValidationException("A device must have an ID.");

        Id = profile.Id;
        Name = CheckName(profile.Name);
        IpAddress = profile.IpAddress ?? throw new ValidationException("A device must have an IP address.");
        Location = CheckLocation(profile.Location);
        Status = Guard.Defined(profile.Status, "Status");
        CreatedUtc = profile.CreatedUtc;
        LastChangedUtc = profile.LastChangedUtc;
    }

    /// <summary>Globally unique, created by the system and never changed.</summary>
    public Guid Id { get; }

    public string Name { get; private init; }
    public IpAddressV4 IpAddress { get; private init; }
    public string Location { get; private init; }
    public DeviceStatus Status { get; private init; }
    public DateTimeOffset CreatedUtc { get; }
    public DateTimeOffset LastChangedUtc { get; private init; }

    /// <summary>The first 8 characters of the ID, easier to read and type than all 32.</summary>
    public string ShortId => Id.ToString("N")[..8];

    public abstract string TypeName { get; }

    /// <summary>Type-specific values as text, used for saving to file.</summary>
    public abstract IReadOnlyDictionary<string, string> Settings { get; }

    public abstract string Details { get; }

    /// <summary>True when losing this device is serious. Each type decides for itself.</summary>
    public virtual bool IsCritical => false;

    protected virtual string OfflineAdvice => "Check power and network connection.";

    public string HealthAdvice => Status switch
    {
        DeviceStatus.Offline => OfflineAdvice,
        DeviceStatus.Maintenance => "Maintenance in progress.",
        _ => "No action needed."
    };

    public Device WithStatus(DeviceStatus status, DateTimeOffset now) =>
        this with { Status = Guard.Defined(status, "Status"), LastChangedUtc = now };

    public Device WithDetails(string name, IpAddressV4 ipAddress, string location, DateTimeOffset now) =>
        this with
        {
            Name = CheckName(name),
            IpAddress = ipAddress,
            Location = CheckLocation(location),
            LastChangedUtc = now
        };

    public static string CheckName(string? name) => Guard.Text(name, "Name", 40);

    public static string CheckLocation(string? location) => Guard.Text(location, "Location", 40);
}
