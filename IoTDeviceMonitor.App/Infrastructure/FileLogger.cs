using IoTDeviceMonitor.Application;

namespace IoTDeviceMonitor.Infrastructure;

/// <summary>Appends timestamped lines to a TXT file.</summary>
public sealed class FileLogger : IAppLogger
{
    private readonly string _path;
    private bool _warned;

    public FileLogger(string path) => _path = path;

    public void Info(string message) => Write("INFO", message);
    public void Warning(string message) => Write("WARNING", message);
    public void Error(string message) => Write("ERROR", message);

    /// <summary>The newest entries, oldest first.</summary>
    public IReadOnlyList<string> ReadLast(int count)
    {
        try
        {
            return File.Exists(_path) ? File.ReadLines(_path).TakeLast(count).ToList() : Array.Empty<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new[] { $"The log could not be read: {ex.Message}" };
        }
    }

    private void Write(string level, string message)
    {
        string oneLine = message.ReplaceLineEndings(" ");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
            File.AppendAllText(_path, $"{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}Z [{level}] {oneLine}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (_warned) return; // say it once, not after every action
            _warned = true;
            Console.Error.WriteLine($"Warning: the log file cannot be written ({ex.Message}).");
        }
    }
}
