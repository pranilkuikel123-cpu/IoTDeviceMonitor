namespace IoTDeviceMonitor.Tests;

[TestClass]
public class DeviceServiceTests
{
    private readonly FakeRepository _repository = new();
    private readonly FakeLogger _logger = new();
    private readonly FakeClock _clock = new();
    private DeviceService _service = null!;

    [TestInitialize]
    public void Setup() => _service = new DeviceService(_repository, Make.Factory(), _logger, _clock);

    private Device AddRouter(string name = "Core", string ip = "10.0.0.1") =>
        _service.Add("Router", name, IpAddressV4.Parse(ip), "Rack", DeviceStatus.Online,
            new Dictionary<string, string> { ["ports"] = "8", ["firmware"] = "1.0" });

    [TestMethod]
    public void Add_CreatesUniqueIdsAndSavesStraightAway()
    {
        Device a = AddRouter("A", "10.0.0.1");
        Device b = AddRouter("B", "10.0.0.2");

        Assert.AreNotEqual(Guid.Empty, a.Id);
        Assert.AreNotEqual(a.Id, b.Id);
        Assert.AreEqual(2, _repository.Saved.All.Count);
    }

    [TestMethod]
    public void FailedSave_ChangesNothingAndNotifiesNobody()
    {
        Device device = AddRouter();
        int notifications = 0;
        _service.Changed += _ => notifications++;
        _repository.DiskFull = true;

        Assert.ThrowsException<StorageException>(() => _service.ChangeStatus(device.Id, DeviceStatus.Offline));
        Assert.ThrowsException<StorageException>(() => _service.Remove(device.Id));
        Assert.ThrowsException<StorageException>(() => AddRouter("New", "10.0.0.9"));

        Assert.AreEqual(device, _service.Inventory.All.Single());
        Assert.AreEqual(0, notifications);
    }

    [TestMethod]
    public void ChangeDetails_IsAllOrNothing()
    {
        Device device = AddRouter();
        AddRouter("Other", "10.0.0.2");

        Assert.ThrowsException<ValidationException>(() =>
            _service.ChangeDetails(device.Id, "", IpAddressV4.Parse("10.0.0.50"), "Rack"));
        Assert.ThrowsException<DuplicateDeviceException>(() =>
            _service.ChangeDetails(device.Id, "Renamed", IpAddressV4.Parse("10.0.0.2"), "Rack"));

        Assert.AreEqual(device, _service.Inventory.Get(device.Id));
    }

    [TestMethod]
    public void ChangeDetails_FreesTheOldIpAddress()
    {
        Device device = AddRouter(ip: "10.0.0.1");
        _service.ChangeDetails(device.Id, "Core", IpAddressV4.Parse("10.0.0.2"), "Rack");
        AddRouter("New", "10.0.0.1");
        Assert.AreEqual(2, _service.Inventory.All.Count);
    }

    [TestMethod]
    public void ChangeStatus_RecordsTimeAndLogsCriticalDevice()
    {
        new AuditLog(_logger).Watch(_service);
        Device device = AddRouter();
        _clock.UtcNow = _clock.UtcNow.AddHours(2);

        Device updated = _service.ChangeStatus(device.Id, DeviceStatus.Offline);

        Assert.AreEqual(_clock.UtcNow, updated.LastChangedUtc);
        Assert.IsTrue(_logger.Entries.Any(e => e.StartsWith("WARNING") && e.Contains("Online -> Offline")));
    }

    [TestMethod]
    public void UnknownId_ThrowsNotFound()
    {
        Assert.ThrowsException<DeviceNotFoundException>(() => _service.Remove(Guid.NewGuid()));
        Assert.ThrowsException<DeviceNotFoundException>(() => _service.ChangeStatus(Guid.NewGuid(), DeviceStatus.Online));
    }

    [TestMethod]
    public void FaultyListener_DoesNotBreakTheChangeOrOtherListeners()
    {
        bool secondRan = false;
        _service.Changed += _ => throw new InvalidOperationException("bug");
        _service.Changed += _ => secondRan = true;

        AddRouter();

        Assert.IsTrue(secondRan);
        Assert.AreEqual(1, _repository.Saved.All.Count);
        Assert.IsTrue(_logger.Entries.Any(e => e.StartsWith("ERROR")));
    }
}
