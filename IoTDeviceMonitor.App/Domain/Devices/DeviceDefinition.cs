namespace IoTDeviceMonitor.Domain.Devices;

/// <summary>One extra value a device type needs, how to ask for it, and how to check it.</summary>
public sealed record SettingField(string Key, string Prompt, string Default, Func<string, string> Check);

/// <summary>
/// Describes one device type. The menu uses it to ask the right questions and the repository uses it
/// to rebuild saved devices, so neither needs to know about individual device classes.
/// </summary>
public sealed record DeviceDefinition(
    string TypeName,
    IReadOnlyList<SettingField> Fields,
    Func<DeviceProfile, IReadOnlyDictionary<string, string>, Device> Build);
