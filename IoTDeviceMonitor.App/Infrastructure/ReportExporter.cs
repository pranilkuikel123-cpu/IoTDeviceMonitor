using IoTDeviceMonitor.Application.Reports;

namespace IoTDeviceMonitor.Infrastructure;

/// <summary>Writes a report once in each available format.</summary>
public sealed class ReportExporter
{
    private readonly string _folder;
    private readonly IReadOnlyList<IReportFormatter> _formatters;

    public ReportExporter(string folder, params IReportFormatter[] formatters)
    {
        _folder = folder;
        _formatters = formatters;
    }

    /// <returns>The paths of the files written.</returns>
    public List<string> Export(HealthReport report)
    {
        var paths = new List<string>();
        foreach (IReportFormatter formatter in _formatters)
        {
            string name = $"health_{report.GeneratedUtc:yyyyMMdd_HHmmss_fff}.{formatter.FileExtension}";
            string path = Path.Combine(_folder, name);
            AtomicFile.Write(path, formatter.Format(report));
            paths.Add(path);
        }
        return paths;
    }
}
