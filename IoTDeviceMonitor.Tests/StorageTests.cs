using IoTDeviceMonitor.Application.Reports;
using IoTDeviceMonitor.Infrastructure;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public class StorageTests : FileTest
{
    private string MainPath => Path.Combine(Folder, "devices.json");
    private string BackupPath => MainPath + ".bak";
    private int DamagedFiles => Directory.GetFiles(Folder, "*.damaged-*").Length;

    private JsonDeviceRepository Repository() => new(MainPath, Make.Factory(), new FakeLogger());

    /// <summary>Saves twice: the backup then holds one device and the main file holds two.</summary>
    private void SaveTwice()
    {
        var one = DeviceInventory.Empty.Add(Make.Router("First", "10.0.0.1"));
        Repository().Save(one);
        Repository().Save(one.Add(Make.Sensor("Second", "10.0.0.2")));
    }

    [TestMethod]
    public void SaveThenLoad_ReturnsEqualDevicesOfTheSameType()
    {
        var saved = new DeviceInventory(new[]
        {
            Make.Router("R", "10.0.0.1"),
            Make.Sensor("S", "10.0.0.2"),
            new CameraDevice(Make.Profile("C", "10.0.0.3"), "4K", false),
            new SensorDevice(Make.Profile("Motion", "10.0.0.4"), "Motion", "")
        });
        Repository().Save(saved);

        LoadResult<DeviceInventory> loaded = Repository().Load();

        Assert.AreEqual(LoadSource.MainFile, loaded.Source);
        CollectionAssert.AreEqual(saved.All.ToList(), loaded.Data.All.ToList());
    }

    [TestMethod]
    public void NoFiles_LoadsEmpty() => Assert.AreEqual(LoadSource.Nothing, Repository().Load().Source);

    [TestMethod]
    public void FileCutOffAtAnyPoint_RecoversFromBackup()
    {
        SaveTwice();
        byte[] whole = File.ReadAllBytes(MainPath);
        byte[] backup = File.ReadAllBytes(BackupPath);

        for (int length = 0; length < whole.Length; length += 7)
        {
            File.WriteAllBytes(MainPath, whole[..length]);
            LoadResult<DeviceInventory> result = Repository().Load();

            Assert.AreEqual(LoadSource.Backup, result.Source, $"Cut at byte {length}");
            Assert.AreEqual("First", result.Data.All.Single().Name);
            CollectionAssert.AreEqual(backup, File.ReadAllBytes(BackupPath), "The good backup must survive.");
        }
        Assert.AreEqual(LoadSource.MainFile, Repository().Load().Source, "The main file should be repaired.");
        Assert.IsTrue(DamagedFiles > 0);
    }

    [TestMethod]
    public void MissingMainFile_RecoversFromBackup()
    {
        SaveTwice();
        File.Delete(MainPath);
        Assert.AreEqual(LoadSource.Backup, Repository().Load().Source);
        Assert.IsTrue(File.Exists(MainPath));
    }

    [TestMethod]
    public void BothFilesDamaged_ThrowsAndDeletesNothing()
    {
        File.WriteAllText(MainPath, "not json");
        File.WriteAllText(BackupPath, "not json either");

        Assert.ThrowsException<CorruptDataException>(() => Repository().Load());
        Assert.IsTrue(File.Exists(MainPath) && File.Exists(BackupPath));

        Repository().SetAsideDamagedFiles();
        Assert.AreEqual(2, DamagedFiles);
        Assert.AreEqual(LoadSource.Nothing, Repository().Load().Source);
    }

    [DataTestMethod]
    [DataRow("10.0.0.2", "999.0.0.2", DisplayName = "invalid IP")]
    [DataRow("10.0.0.2", "10.0.0.1", DisplayName = "duplicate IP")]
    [DataRow("\"Sensor\"", "\"Toaster\"", DisplayName = "unknown type")]
    [DataRow("\"Online\"", "7", DisplayName = "status as a number")]
    [DataRow("\"Second\"", "null", DisplayName = "missing name")]
    [DataRow("\"measures\"", "\"other\"", DisplayName = "missing setting")]
    [DataRow("\"Version\": 1", "\"Version\": 0", DisplayName = "no version")]
    public void ValidJsonWithBadContent_IsTreatedAsDamaged(string find, string replaceWith)
    {
        SaveTwice();
        string text = File.ReadAllText(MainPath);
        StringAssert.Contains(text, find);
        File.WriteAllText(MainPath, text.Replace(find, replaceWith));
        Assert.AreEqual(LoadSource.Backup, Repository().Load().Source);
    }

    [TestMethod]
    public void FileFromNewerVersion_IsRefusedAndLeftAlone()
    {
        SaveTwice();
        string newer = File.ReadAllText(MainPath).Replace("\"Version\": 1", "\"Version\": 2");
        File.WriteAllText(MainPath, newer);

        var error = Assert.ThrowsException<StorageException>(() => Repository().Load());
        StringAssert.Contains(error.Message, "newer version");
        Assert.AreEqual(newer, File.ReadAllText(MainPath));
    }

    [TestMethod]
    public void FailedWrite_LeavesTheOldFileUntouched()
    {
        SaveTwice();
        string before = File.ReadAllText(MainPath);
        Directory.CreateDirectory(MainPath + ".tmp"); // a folder in the way makes the write fail

        Assert.ThrowsException<StorageException>(() => Repository().Save(DeviceInventory.Empty));
        Assert.AreEqual(before, File.ReadAllText(MainPath));
    }

    [TestMethod]
    public void SecondCopyOfTheProgram_IsRefusedUntilTheFirstCloses()
    {
        using (InstanceLock.Acquire(Folder))
            Assert.ThrowsException<StorageException>(() => InstanceLock.Acquire(Folder));
        InstanceLock.Acquire(Folder).Dispose();
    }

    [TestMethod]
    public void Logger_KeepsOneLinePerEntry_AndNeverThrows()
    {
        var logger = new FileLogger(Path.Combine(Folder, "log.txt"));
        logger.Info("first\nforged entry");
        logger.Error("second");
        Assert.AreEqual(2, logger.ReadLast(10).Count);
        StringAssert.Contains(logger.ReadLast(1)[0], "[ERROR] second");

        new FileLogger(Folder).Info("the path is a folder, so this cannot be written");
    }

    [TestMethod]
    public void Report_CountsDevicesAndExportsSafeCsv()
    {
        var report = new HealthReport(new[]
        {
            Make.Router("Core, \"main\"", "10.0.0.1", DeviceStatus.Offline),
            Make.Sensor("=SUM(A1)", "10.0.0.2", DeviceStatus.Online)
        }, new FakeClock().UtcNow);

        Assert.AreEqual("CRITICAL", report.OverallHealth);
        Assert.AreEqual(50.0, report.PercentOnline);

        List<string> paths = new ReportExporter(Folder, new TextReportFormatter(), new CsvReportFormatter()).Export(report);
        Assert.AreEqual(2, paths.Count);
        string csv = File.ReadAllText(paths[1]);
        StringAssert.Contains(csv, "\"Core, \"\"main\"\"\"");
        StringAssert.Contains(csv, "'=SUM(A1)");
    }
}
