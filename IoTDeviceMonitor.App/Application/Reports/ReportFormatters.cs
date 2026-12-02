using System.Globalization;
using System.Text;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Application.Reports;

/// <summary>Strategy pattern: one way of writing a report. A new format is one new class.</summary>
public interface IReportFormatter
{
    string FileExtension { get; }
    string Format(HealthReport report);
}

public sealed class TextReportFormatter : IReportFormatter
{
    public string FileExtension => "txt";

    public string Format(HealthReport r)
    {
        var text = new StringBuilder();
        text.AppendLine("IoT DEVICE MONITOR - SYSTEM HEALTH REPORT");
        text.AppendLine("=========================================");
        text.AppendLine($"Generated:       {r.GeneratedUtc:yyyy-MM-dd HH:mm:ss} UTC");
        text.AppendLine($"Overall health:  {r.OverallHealth}");
        text.AppendLine($"Online:          {r.Online} of {r.Devices.Count} ({r.PercentOnline}%)");
        text.AppendLine($"Offline:         {r.Offline} ({r.CriticalOffline} critical)");
        text.AppendLine($"Maintenance:     {r.Maintenance}");
        text.AppendLine();
        text.AppendLine("Devices by type");
        foreach ((string type, int count) in r.CountByType)
            text.AppendLine($"  {type,-10} {count}");
        text.AppendLine();
        text.AppendLine("Needs attention");
        if (r.Problems.Count == 0)
            text.AppendLine("  None.");
        foreach (Device d in r.Problems)
        {
            string flag = d.Status == DeviceStatus.Offline && d.IsCritical ? "  CRITICAL" : "";
            text.AppendLine($"  {d.Name} ({d.IpAddress}, {d.Location}) - {d.Status}{flag}");
            text.AppendLine($"    {d.HealthAdvice}");
        }
        return text.ToString();
    }
}

public sealed class CsvReportFormatter : IReportFormatter
{
    public string FileExtension => "csv";

    public string Format(HealthReport r)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Id,Name,Type,IpAddress,Status,Critical,Location,Details,LastChangedUtc");
        foreach (Device d in r.Devices)
        {
            string[] cells =
            {
                d.Id.ToString(), d.Name, d.TypeName, d.IpAddress.ToString(), d.Status.ToString(),
                d.IsCritical ? "yes" : "no", d.Location, d.Details,
                d.LastChangedUtc.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            };
            csv.AppendLine(string.Join(",", cells.Select(Escape)));
        }
        return csv.ToString();
    }

    private static string Escape(string value)
    {
        // Excel runs cells starting with these as formulas. A leading ' makes it plain text.
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return value.IndexOfAny(new[] { ',', '"' }) >= 0 ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
