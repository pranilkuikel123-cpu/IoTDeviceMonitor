using IoTDeviceMonitor.Application;
using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.UI.Commands;

/// <summary>Command pattern: each menu option is an object, so options can be added without editing the menu.</summary>
public interface IMenuCommand
{
    string Title { get; }
    void Execute();
}

/// <summary>Base class for commands that work on devices.</summary>
public abstract class DeviceCommand : IMenuCommand
{
    protected DeviceCommand(ConsoleIO io, DeviceService service)
    {
        IO = io;
        Service = service;
    }

    protected ConsoleIO IO { get; }
    protected DeviceService Service { get; }

    public abstract string Title { get; }
    public abstract void Execute();

    /// <summary>Asks for an ID, or just the start of one, until it identifies exactly one device.</summary>
    protected Device AskForDevice() => IO.Ask("Device ID (the first few characters are enough)", answer =>
    {
        List<Device> matches = Service.Inventory.FindByIdPrefix(answer);
        return matches.Count switch
        {
            1 => matches[0],
            0 => throw new ValidationException($"No device ID starts with '{answer}'."),
            _ => throw new ValidationException($"{matches.Count} device IDs start with '{answer}'. Type more characters.")
        };
    });

    /// <summary>Asks for an IP address that is free, or already belongs to <paramref name="owner"/>.</summary>
    protected IpAddressV4 AskForFreeIp(Device? owner = null) => IO.Ask("IP address", answer =>
    {
        IpAddressV4 ip = IpAddressV4.Parse(answer);
        Device? user = Service.Inventory.FindByIp(ip);
        return user is null || user.Id == owner?.Id
            ? ip
            : throw new DuplicateDeviceException($"{ip} is already used by '{user.Name}'.");
    }, owner?.IpAddress.ToString());
}

public sealed class ListDevicesCommand : DeviceCommand
{
    public ListDevicesCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "View all devices";
    public override void Execute() => IO.Table(Service.Inventory.All);
}

public sealed class AddDeviceCommand : DeviceCommand
{
    private readonly DeviceFactory _factory;

    public AddDeviceCommand(ConsoleIO io, DeviceService service, DeviceFactory factory) : base(io, service) =>
        _factory = factory;

    public override string Title => "Add a device";

    public override void Execute()
    {
        DeviceDefinition type = IO.Choose("Type", _factory.Definitions, d => d.TypeName);
        string name = IO.Ask("Name", Device.CheckName);
        IpAddressV4 ip = AskForFreeIp();
        string location = IO.Ask("Location", Device.CheckLocation);

        var settings = new Dictionary<string, string>();
        foreach (SettingField field in type.Fields)
            settings[field.Key] = IO.Ask(field.Prompt, field.Check, field.Default);

        DeviceStatus status = IO.ChooseStatus();
        Device device = Service.Add(type.TypeName, name, ip, location, status, settings);
        IO.Success($"Added and saved '{device.Name}' with ID {device.Id}.");
    }
}

public sealed class ChangeStatusCommand : DeviceCommand
{
    public ChangeStatusCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "Change a device's status";

    public override void Execute()
    {
        Device device = AskForDevice();
        IO.Line($"'{device.Name}' is {device.Status}.");
        Device updated = Service.ChangeStatus(device.Id, IO.ChooseStatus());
        IO.Success($"'{updated.Name}' is {updated.Status}.");
        if (updated.IsCritical && updated.Status == DeviceStatus.Offline)
            IO.Warn($"This is a critical device. {updated.HealthAdvice}");
    }
}

public sealed class EditDeviceCommand : DeviceCommand
{
    public EditDeviceCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "Edit a device's details";

    public override void Execute()
    {
        Device device = AskForDevice();
        IO.Line("Press Enter to keep the value in brackets.");
        string name = IO.Ask("Name", Device.CheckName, device.Name);
        IpAddressV4 ip = AskForFreeIp(device);
        string location = IO.Ask("Location", Device.CheckLocation, device.Location);
        Device updated = Service.ChangeDetails(device.Id, name, ip, location);
        IO.Success($"Saved '{updated.Name}', {updated.IpAddress}, {updated.Location}.");
    }
}

public sealed class RemoveDeviceCommand : DeviceCommand
{
    public RemoveDeviceCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "Remove a device";

    public override void Execute()
    {
        Device device = AskForDevice();
        if (!IO.Confirm($"Remove '{device.Name}' ({device.IpAddress})?")) return;
        Service.Remove(device.Id);
        IO.Success($"Removed '{device.Name}'.");
    }
}
