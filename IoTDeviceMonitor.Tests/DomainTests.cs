namespace IoTDeviceMonitor.Tests;

[TestClass]
public class DomainTests
{
    [DataTestMethod]
    [DataRow("")]
    [DataRow(null)]
    [DataRow("10.0.0")]
    [DataRow("10.0.0.0.1")]
    [DataRow("256.0.0.1")]
    [DataRow("10.0.0.01")]
    [DataRow("10.0.0.-1")]
    [DataRow("a.b.c.d")]
    [DataRow("127.0.0.1")]
    [DataRow("255.255.255.255")]
    public void IpAddress_RejectsInvalidOrReserved(string? text) =>
        Assert.ThrowsException<ValidationException>(() => IpAddressV4.Parse(text));

    [TestMethod]
    public void IpAddress_ComparesNumericallyAndByValue()
    {
        Assert.IsTrue(IpAddressV4.Parse("10.0.0.9").CompareTo(IpAddressV4.Parse("10.0.0.10")) < 0);
        Assert.AreEqual(IpAddressV4.Parse("192.168.1.10"), IpAddressV4.Parse(" 192.168.1.10 "));
        Assert.AreEqual("192.168.1.10", IpAddressV4.Parse("192.168.1.10").ToString());
    }

    [TestMethod]
    public void Device_CannotBeCreatedInAnInvalidState()
    {
        Assert.ThrowsException<ValidationException>(() => Make.Sensor(name: "  "));
        Assert.ThrowsException<ValidationException>(() => Make.Sensor(name: "two\nlines"));
        Assert.ThrowsException<ValidationException>(() => Make.Sensor(id: Guid.Empty));
        Assert.ThrowsException<ValidationException>(() => Make.Sensor(status: (DeviceStatus)99));
        Assert.ThrowsException<ValidationException>(() => new RouterDevice(Make.Profile(), 0, "1.0"));
    }

    [TestMethod]
    public void Device_ChangeReturnsNewObjectAndKeepsTypeAndId()
    {
        Device before = Make.Router();
        Device after = before.WithStatus(DeviceStatus.Offline, before.CreatedUtc.AddHours(1));

        Assert.AreEqual(DeviceStatus.Online, before.Status);
        Assert.AreEqual(DeviceStatus.Offline, after.Status);
        Assert.AreEqual(before.Id, after.Id);
        Assert.IsInstanceOfType(after, typeof(RouterDevice));
    }

    [TestMethod]
    public void IsCritical_DependsOnDeviceType()
    {
        Assert.IsTrue(Make.Router().IsCritical);
        Assert.IsFalse(Make.Sensor().IsCritical);
        Assert.IsTrue(new CameraDevice(Make.Profile(), "4K", isRecording: true).IsCritical);
        Assert.IsFalse(new CameraDevice(Make.Profile(), "4K", isRecording: false).IsCritical);
    }

    [TestMethod]
    public void Factory_RejectsUnknownTypeAndMissingSettings()
    {
        DeviceFactory factory = Make.Factory();
        Assert.ThrowsException<ValidationException>(() => factory.Create("Toaster", Make.Profile(), null));
        Assert.ThrowsException<ValidationException>(() => factory.Create("Router", Make.Profile(), null));
    }

    [TestMethod]
    public void Inventory_RejectsDuplicateIdAndDuplicateIp()
    {
        Device first = Make.Sensor(ip: "10.0.0.1");
        var inventory = DeviceInventory.Empty.Add(first);

        Assert.ThrowsException<DuplicateDeviceException>(() => inventory.Add(Make.Sensor(ip: "10.0.0.2", id: first.Id)));
        Assert.ThrowsException<DuplicateDeviceException>(() => inventory.Add(Make.Sensor(ip: "10.0.0.1")));
        Assert.AreEqual(1, inventory.All.Count);
    }

    [TestMethod]
    public void FindByIdPrefix_FindsOneSeveralOrNone()
    {
        var inventory = new DeviceInventory(new[]
        {
            Make.Sensor("c", "10.0.0.3", id: Guid.Parse("ffff0000-0000-0000-0000-000000000000")),
            Make.Sensor("a", "10.0.0.1", id: Guid.Parse("abcd1111-0000-0000-0000-000000000000")),
            Make.Sensor("b", "10.0.0.2", id: Guid.Parse("abcd2222-0000-0000-0000-000000000000"))
        });

        Assert.AreEqual("b", inventory.FindByIdPrefix("ABCD2").Single().Name);
        Assert.AreEqual("c", inventory.FindByIdPrefix("ffff0000-0000-0000-0000-000000000000").Single().Name);
        Assert.AreEqual(2, inventory.FindByIdPrefix("abcd").Count);
        Assert.AreEqual(0, inventory.FindByIdPrefix("1234").Count);
        Assert.AreEqual(0, inventory.FindByIdPrefix("").Count);
    }
}
