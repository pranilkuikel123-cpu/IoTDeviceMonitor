namespace IoTDeviceMonitor.Domain.Devices;

/// <summary>
/// Factory pattern: builds any registered device type from its name. Supporting a new type means
/// writing its class and adding its definition in Program.cs; nothing here changes.
/// </summary>
public sealed class DeviceFactory
{
    private readonly Dictionary<string, DeviceDefinition> _definitions;

    public DeviceFactory(params DeviceDefinition[] definitions)
    {
        Definitions = definitions;
        _definitions = definitions.ToDictionary(d => d.TypeName, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<DeviceDefinition> Definitions { get; }

    public Device Create(string? typeName, DeviceProfile profile, IReadOnlyDictionary<string, string>? settings)
    {
        if (typeName is null || !_definitions.TryGetValue(typeName, out DeviceDefinition? definition))
            throw new ValidationException($"Unknown device type '{typeName}'.");

        foreach (SettingField field in definition.Fields)
        {
            if (settings is null || !settings.TryGetValue(field.Key, out string? value) || value is null)
                throw new ValidationException($"{definition.TypeName} '{profile.Name}' is missing '{field.Key}'.");
        }
        return definition.Build(profile, settings!);
    }
}
