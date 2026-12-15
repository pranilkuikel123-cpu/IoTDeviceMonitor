using IoTDeviceMonitor.UI;
using IoTDeviceMonitor.UI.Commands;

namespace IoTDeviceMonitor.Tests;

/// <summary>Runs the real menu with typed input supplied by the test.</summary>
[TestClass]
public class MenuTests
{
    private readonly FakeRepository _repository = new();

    private string Run(params string[] input)
    {
        var output = new StringWriter();
        var io = new ConsoleIO(new StringReader(string.Join("\n", input)), output);
        DeviceFactory factory = Make.Factory();
        var service = new DeviceService(_repository, factory, new FakeLogger(), new FakeClock());
        new MainMenu(io, service, new FakeLogger(),
            new AddDeviceCommand(io, service, factory), new RemoveDeviceCommand(io, service)).Run();
        return output.ToString();
    }

    [TestMethod]
    public void AddDevice_AsksAgainAfterEachMistake()
    {
        Run("no", "banana", "1", "9", "2", "", "Core", "300.1.1.1", "10.0.0.1", "Rack", "500", "24", "", "1", "0");

        var router = (RouterDevice)_repository.Saved.All.Single();
        Assert.AreEqual("Core", router.Name);
        Assert.AreEqual(24, router.Ports);
        Assert.AreEqual("1.0", router.Firmware);
    }

    [TestMethod]
    public void Cancel_LeavesEverythingUnchanged()
    {
        string output = Run("no", "1", "2", "Core", "cancel", "0");
        StringAssert.Contains(output, "Nothing was changed");
        Assert.AreEqual(0, _repository.Saved.All.Count);
    }

    [TestMethod]
    public void FailedSave_IsReportedAndTheMenuCarriesOn()
    {
        _repository.DiskFull = true;
        string output = Run("no", "1", "2", "Core", "10.0.0.1", "Rack", "", "", "1", "0");
        StringAssert.Contains(output, "Disk full");
        StringAssert.Contains(output, "Goodbye");
    }

    [TestMethod]
    public void InputEndingEarly_ClosesCleanly() => StringAssert.Contains(Run("no", "1", "2"), "Goodbye");
}
