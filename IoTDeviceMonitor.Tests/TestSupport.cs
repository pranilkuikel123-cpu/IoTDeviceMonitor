global using IoTDeviceMonitor.Application;
global using IoTDeviceMonitor.Domain;
global using IoTDeviceMonitor.Domain.Devices;
global using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace IoTDeviceMonitor.Tests;

internal sealed class FakeLogger : IAppLogger
{
    public List<string> Entries { get; } = new();
    public void Info(string message) => Entries.Add("INFO " + message);
    public void Warning(string message) => Entries.Add("WARNING " + message);
    public void Error(string message) => Entries.Add("ERROR " + message);
}

internal sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 9, 0, 0, TimeSpan.Zero);
}

/// <summary>Keeps data in memory, and can be told to fail as if the disk were full.</summary>
internal sealed class FakeRepository : IRepository<DeviceInventory>
{
    public DeviceInventory Saved { get; private set; } = DeviceInventory.Empty;
    public bool DiskFull { get; set; }

    public LoadResult<DeviceInventory> Load() => new(Saved, LoadSource.MainFile);
    public void SetAsideDamagedFiles() => Saved = DeviceInventory.Empty;

    public void Save(DeviceInventory data)
    {
        if (DiskFull) throw new StorageException("Disk full.");
        Saved = data;
    }
}

internal static class Make
{
    public static DeviceFactory Factory() =>
        new(SensorDevice.Definition, RouterDevice.Definition, CameraDevice.Definition);

    public static DeviceProfile Profile(string name = "Device", string ip = "10.0.0.1",
                                        DeviceStatus status = DeviceStatus.Online, Guid? id = null)
    {
        DateTimeOffset now = new FakeClock().UtcNow;
        return new DeviceProfile(id ?? Guid.NewGuid(), name, IpAddressV4.Parse(ip), "Lab", status, now, now);
    }

    public static Device Sensor(string name = "Device", string ip = "10.0.0.1",
                                DeviceStatus status = DeviceStatus.Online, Guid? id = null) =>
        new SensorDevice(Profile(name, ip, status, id), "Temperature", "°C");

    public static Device Router(string name = "Router", string ip = "10.0.0.1",
                                DeviceStatus status = DeviceStatus.Online) =>
        new RouterDevice(Profile(name, ip, status), 8, "1.0");
}

/// <summary>Gives each test its own empty folder and deletes it afterwards.</summary>
public abstract class FileTest
{
    protected string Folder { get; private set; } = "";

    [TestInitialize]
    public void CreateFolder()
    {
        Folder = Path.Combine(Path.GetTempPath(), "IoTTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Folder);
    }

    [TestCleanup]
    public void DeleteFolder() => Directory.Delete(Folder, recursive: true);
}
