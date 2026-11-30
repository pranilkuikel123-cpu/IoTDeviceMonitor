using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Application;

public enum ChangeKind
{
    Added,
    StatusChanged,
    DetailsChanged,
    Removed
}

/// <summary>What changed. Before is null for an added device; After is null for a removed one.</summary>
public sealed record DeviceChange(ChangeKind Kind, Device? Before, Device? After);

/// <summary>
/// Carries out every change to the device list. Each change follows the same order in
/// <see cref="Commit"/>: build the new inventory (rules checked), save it, then start using it.
/// If any step fails, memory and disk both still hold the previous version.
/// </summary>
public sealed class DeviceService
{
    private readonly IRepository<DeviceInventory> _repository;
    private readonly DeviceFactory _factory;
    private readonly IAppLogger _logger;
    private readonly IClock _clock;

    public DeviceService(IRepository<DeviceInventory> repository, DeviceFactory factory, IAppLogger logger, IClock clock)
    {
        _repository = repository;
        _factory = factory;
        _logger = logger;
        _clock = clock;
    }

    /// <summary>Observer pattern: raised after a change has been saved.</summary>
    public event Action<DeviceChange>? Changed;

    /// <summary>The current devices. Immutable, so callers can read it but not alter it.</summary>
    public DeviceInventory Inventory { get; private set; } = DeviceInventory.Empty;

    public LoadSource Load()
    {
        LoadResult<DeviceInventory> result = _repository.Load();
        Inventory = result.Data;
        _logger.Info($"Loaded {Inventory.All.Count} device(s). Source: {result.Source}.");
        return result.Source;
    }

    /// <summary>Keeps the damaged files under another name and begins with an empty inventory.</summary>
    public void StartFresh()
    {
        _repository.SetAsideDamagedFiles();
        Inventory = DeviceInventory.Empty;
    }

    public Device Add(string typeName, string name, IpAddressV4 ip, string location, DeviceStatus status,
                      IReadOnlyDictionary<string, string> settings)
    {
        DateTimeOffset now = _clock.UtcNow;
        // The system creates the ID. A random Guid needs no counter, so it stays unique across restarts.
        var profile = new DeviceProfile(Guid.NewGuid(), name, ip, location, status, now, now);
        Device device = _factory.Create(typeName, profile, settings);

        Commit(Inventory.Add(device), new DeviceChange(ChangeKind.Added, null, device));
        return device;
    }

    public Device ChangeStatus(Guid id, DeviceStatus status)
    {
        Device before = Inventory.Get(id);
        if (before.Status == status) return before;

        Device after = before.WithStatus(status, _clock.UtcNow);
        Commit(Inventory.Replace(after), new DeviceChange(ChangeKind.StatusChanged, before, after));
        return after;
    }

    public Device ChangeDetails(Guid id, string name, IpAddressV4 ip, string location)
    {
        Device before = Inventory.Get(id);
        Device after = before.WithDetails(name, ip, location, _clock.UtcNow);
        if (after.Name == before.Name && after.IpAddress == before.IpAddress && after.Location == before.Location)
            return before;

        Commit(Inventory.Replace(after), new DeviceChange(ChangeKind.DetailsChanged, before, after));
        return after;
    }

    public void Remove(Guid id)
    {
        Device before = Inventory.Get(id);
        Commit(Inventory.Remove(id), new DeviceChange(ChangeKind.Removed, before, null));
    }

    private void Commit(DeviceInventory next, DeviceChange change)
    {
        _repository.Save(next); // if this throws, the next line never runs
        Inventory = next;
        Notify(change);
    }

    /// <summary>The change is already saved, so a faulty listener must not make it look as if it failed.</summary>
    private void Notify(DeviceChange change)
    {
        if (Changed is null) return;
        foreach (Action<DeviceChange> listener in Changed.GetInvocationList().Cast<Action<DeviceChange>>())
        {
            try
            {
                listener(change);
            }
            catch (Exception ex)
            {
                _logger.Error($"A listener failed after {change.Kind}: {ex.Message}");
            }
        }
    }
}
