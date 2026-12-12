using System.Diagnostics;
using IoTDeviceMonitor.Algorithms;
using IoTDeviceMonitor.Application;
using IoTDeviceMonitor.Application.Reports;
using IoTDeviceMonitor.Domain.Devices;
using IoTDeviceMonitor.Domain.Sorting;
using IoTDeviceMonitor.Infrastructure;

namespace IoTDeviceMonitor.UI.Commands;

public sealed class SearchCommand : DeviceCommand
{
    public SearchCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "Search devices";

    public override void Execute()
    {
        var searches = new (string Label, Func<List<Device>> Run)[]
        {
            ("ID, or the start of one (binary search)",
                () => Service.Inventory.FindByIdPrefix(AskText("ID starts with"))),
            ("Name (linear search)", () => ByText("Name contains", d => d.Name)),
            ("IP address (linear search)", () => ByText("IP address contains", d => d.IpAddress.ToString())),
            ("Status (linear search)", ByStatus)
        };
        IO.Table(IO.Choose("Search by", searches, s => s.Label).Run());
    }

    private string AskText(string prompt) => IO.Ask(prompt, a => Domain.Guard.Text(a, "Search text", 40));

    private List<Device> ByText(string prompt, Func<Device, string> field)
    {
        string text = AskText(prompt);
        return Service.Inventory.Search(d => field(d).Contains(text, StringComparison.OrdinalIgnoreCase));
    }

    private List<Device> ByStatus()
    {
        DeviceStatus status = IO.ChooseStatus();
        return Service.Inventory.Search(d => d.Status == status);
    }
}

public sealed class SortCommand : DeviceCommand
{
    private readonly IReadOnlyList<ISortStrategy<Device>> _strategies;

    public SortCommand(ConsoleIO io, DeviceService service, IReadOnlyList<ISortStrategy<Device>> strategies)
        : base(io, service) => _strategies = strategies;

    public override string Title => "Sort devices";

    public override void Execute()
    {
        ISortStrategy<Device> order = IO.Choose("Sort by", _strategies, s => s.Name);
        IO.Table(SortAlgorithms.MergeSort(Service.Inventory.All, order));
    }
}

public sealed class CompareSortsCommand : DeviceCommand
{
    private const int SampleSize = 4000;

    public CompareSortsCommand(ConsoleIO io, DeviceService service) : base(io, service) { }
    public override string Title => "Compare sorting algorithms";

    public override void Execute()
    {
        IReadOnlyList<Device> devices = Service.Inventory.All;
        if (devices.Count == 0)
        {
            IO.Line("Add some devices first.");
            return;
        }

        // A handful of devices sorts too fast to measure, so the real ones are repeated in random order.
        var random = new Random(1);
        List<Device> data = Enumerable.Range(0, SampleSize).Select(_ => devices[random.Next(devices.Count)]).ToList();
        var order = new SortByIpAddress();

        IO.Line($"Sorting {SampleSize} records by {order.Name}:");
        List<Device> expected = Measure("Built-in OrderBy", () => data.OrderBy(d => d, order).ToList());
        List<Device> merged = Measure("Merge sort, O(n log n)", () => SortAlgorithms.MergeSort(data, order));
        List<Device> inserted = Measure("Insertion sort, O(n²)", () => SortAlgorithms.InsertionSort(data, order));
        bool same = merged.SequenceEqual(expected) && inserted.SequenceEqual(expected);
        IO.Line(same ? "All three gave the same result." : "The results differ!");
    }

    private List<Device> Measure(string name, Func<List<Device>> sort)
    {
        sort(); // the first run includes compile time, so it is not measured
        var timer = Stopwatch.StartNew();
        List<Device> result = sort();
        IO.Line($"  {name,-24}{timer.Elapsed.TotalMilliseconds,10:F2} ms");
        return result;
    }
}

public sealed class HealthReportCommand : DeviceCommand
{
    private readonly ReportExporter _exporter;
    private readonly IAppLogger _logger;
    private readonly IClock _clock;

    public HealthReportCommand(ConsoleIO io, DeviceService service, ReportExporter exporter, IAppLogger logger,
                               IClock clock) : base(io, service)
    {
        _exporter = exporter;
        _logger = logger;
        _clock = clock;
    }

    public override string Title => "System health report";

    public override void Execute()
    {
        var report = new HealthReport(Service.Inventory.All, _clock.UtcNow);
        IO.Line(new TextReportFormatter().Format(report));
        if (!IO.Confirm("Export to files?")) return;

        foreach (string path in _exporter.Export(report))
        {
            IO.Success($"Saved {path}");
            _logger.Info($"Exported {Path.GetFileName(path)}.");
        }
    }
}

public sealed class ViewLogCommand : IMenuCommand
{
    private readonly ConsoleIO _io;
    private readonly FileLogger _logger;

    public ViewLogCommand(ConsoleIO io, FileLogger logger)
    {
        _io = io;
        _logger = logger;
    }

    public string Title => "View recent activity";

    public void Execute()
    {
        foreach (string line in _logger.ReadLast(15)) _io.Line(line);
    }
}
