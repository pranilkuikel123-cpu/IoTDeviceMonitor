using IoTDeviceMonitor.Algorithms;
using IoTDeviceMonitor.Domain.Devices;
using IoTDeviceMonitor.Domain.Sorting;

namespace IoTDeviceMonitor.Application.Reports;

/// <summary>The facts in a health report. How they are laid out is decided by an <see cref="IReportFormatter"/>.</summary>
public sealed class HealthReport
{
    public HealthReport(IReadOnlyList<Device> devices, DateTimeOffset generatedUtc)
    {
        GeneratedUtc = generatedUtc;
        Devices = SortAlgorithms.MergeSort(devices, new SortByUrgency());
        Problems = Devices.Where(d => d.Status != DeviceStatus.Online).ToList();
        CountByType = devices.GroupBy(d => d.TypeName).ToDictionary(g => g.Key, g => g.Count());
        Online = Count(DeviceStatus.Online);
        Offline = Count(DeviceStatus.Offline);
        Maintenance = Count(DeviceStatus.Maintenance);
        CriticalOffline = devices.Count(d => d.Status == DeviceStatus.Offline && d.IsCritical);
        PercentOnline = devices.Count == 0 ? 0 : Math.Round(100.0 * Online / devices.Count, 1);

        int Count(DeviceStatus status) => devices.Count(d => d.Status == status);
    }

    public DateTimeOffset GeneratedUtc { get; }
    public IReadOnlyList<Device> Devices { get; }
    public IReadOnlyList<Device> Problems { get; }
    public IReadOnlyDictionary<string, int> CountByType { get; }
    public int Online { get; }
    public int Offline { get; }
    public int Maintenance { get; }
    public int CriticalOffline { get; }
    public double PercentOnline { get; }

    public string OverallHealth =>
        Devices.Count == 0 ? "NO DEVICES"
        : CriticalOffline > 0 ? "CRITICAL"
        : Problems.Count > 0 ? "DEGRADED"
        : "HEALTHY";
}
