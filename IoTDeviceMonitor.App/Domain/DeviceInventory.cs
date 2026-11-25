using IoTDeviceMonitor.Algorithms;
using IoTDeviceMonitor.Domain.Devices;
using IoTDeviceMonitor.Domain.Sorting;

namespace IoTDeviceMonitor.Domain;

/// <summary>
/// The full set of devices, and the one place that enforces "no duplicate IDs or IP addresses".
/// It is immutable: Add, Replace and Remove return a new inventory and leave this one untouched,
/// so a change that fails halfway has changed nothing.
/// </summary>
public sealed class DeviceInventory
{
    public static readonly DeviceInventory Empty = new(Array.Empty<Device>());

    private readonly Dictionary<Guid, Device> _byId = new();
    private readonly Dictionary<IpAddressV4, Device> _byIp = new();

    // Sorted once, when the inventory is built, so each binary search really is O(log n).
    private readonly List<Device> _sortedById;

    public DeviceInventory(IEnumerable<Device> devices)
    {
        var all = new List<Device>();
        foreach (Device device in devices)
        {
            if (!_byId.TryAdd(device.Id, device))
                throw new DuplicateDeviceException($"The ID {device.Id} is already in use.");
            if (!_byIp.TryAdd(device.IpAddress, device))
                throw new DuplicateDeviceException(
                    $"{device.IpAddress} is already used by '{_byIp[device.IpAddress].Name}'.");
            all.Add(device);
        }
        All = all.AsReadOnly();
        _sortedById = SortAlgorithms.MergeSort(all, new SortById());
    }

    /// <summary>Every device, in the order they were added.</summary>
    public IReadOnlyList<Device> All { get; }

    public Device Get(Guid id) =>
        _byId.TryGetValue(id, out Device? device) ? device : throw new DeviceNotFoundException(id);

    public Device? FindByIp(IpAddressV4 ip) => _byIp.GetValueOrDefault(ip);

    /// <summary>
    /// Binary search for IDs that start with the given characters, so "3fa8" is enough to find a device.
    /// Returns every match, because a short prefix could fit more than one.
    /// </summary>
    public List<Device> FindByIdPrefix(string prefix)
    {
        string key = prefix.Trim().Replace("-", "").ToLowerInvariant();
        var matches = new List<Device>();
        if (key.Length == 0) return matches;

        int index = SearchAlgorithms.LowerBound(_sortedById, key, SortById.Key);
        while (index < _sortedById.Count && SortById.Key(_sortedById[index]).StartsWith(key, StringComparison.Ordinal))
            matches.Add(_sortedById[index++]);
        return matches;
    }

    /// <summary>Linear search: works for any condition, on unsorted data.</summary>
    public List<Device> Search(Predicate<Device> match) => SearchAlgorithms.LinearSearch(All, match);

    public DeviceInventory Add(Device device) => new(All.Append(device));

    public DeviceInventory Replace(Device device)
    {
        Get(device.Id); // throws if it does not exist
        return new DeviceInventory(All.Select(d => d.Id == device.Id ? device : d));
    }

    public DeviceInventory Remove(Guid id)
    {
        Get(id);
        return new DeviceInventory(All.Where(d => d.Id != id));
    }
}
