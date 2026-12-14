using IoTDeviceMonitor.Algorithms;
using IoTDeviceMonitor.Domain.Sorting;

namespace IoTDeviceMonitor.Tests;

[TestClass]
public class AlgorithmTests
{
    [TestMethod]
    public void ManualSorts_MatchBuiltInSortForManySizes()
    {
        var random = new Random(7);
        for (int size = 0; size < 60; size++)
        {
            // Few distinct keys means many ties, so this also checks that equal items keep their order.
            var items = Enumerable.Range(0, size).Select(i => (Key: random.Next(10), Position: i)).ToList();
            var byKey = Comparer<(int Key, int Position)>.Create((a, b) => a.Key.CompareTo(b.Key));
            var expected = items.OrderBy(i => i.Key).ToList();

            CollectionAssert.AreEqual(expected, SortAlgorithms.MergeSort(items, byKey));
            CollectionAssert.AreEqual(expected, SortAlgorithms.InsertionSort(items, byKey));
        }
    }

    [TestMethod]
    public void LowerBound_AgreesWithALinearScan()
    {
        var sorted = new[] { "b", "d", "d", "f" };
        foreach (string key in new[] { "a", "b", "c", "d", "e", "f", "g" })
        {
            int expected = sorted.TakeWhile(s => string.CompareOrdinal(s, key) < 0).Count();
            Assert.AreEqual(expected, SearchAlgorithms.LowerBound(sorted, key, s => s));
        }
    }

    [TestMethod]
    public void LinearSearch_ReturnsEveryMatch() =>
        CollectionAssert.AreEqual(new[] { 2, 4 }, SearchAlgorithms.LinearSearch(new[] { 1, 2, 3, 4 }, n => n % 2 == 0));

    [TestMethod]
    public void SortByUrgency_PutsCriticalOfflineDevicesFirst()
    {
        var devices = new[]
        {
            Make.Sensor("online", status: DeviceStatus.Online),
            Make.Sensor("maintenance", status: DeviceStatus.Maintenance),
            Make.Sensor("offline", status: DeviceStatus.Offline),
            Make.Router("critical", status: DeviceStatus.Offline)
        };
        CollectionAssert.AreEqual(new[] { "critical", "offline", "maintenance", "online" },
            SortAlgorithms.MergeSort(devices, new SortByUrgency()).Select(d => d.Name).ToList());
    }
}
