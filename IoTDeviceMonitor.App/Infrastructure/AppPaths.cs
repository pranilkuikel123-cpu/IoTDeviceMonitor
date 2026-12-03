namespace IoTDeviceMonitor.Infrastructure;

/// <summary>
/// File locations. Uses a Data folder beside the .sln so files are easy to find and submit, or beside
/// the program itself if it has been copied somewhere without the solution.
/// </summary>
public static class AppPaths
{
    public static string Data { get; } = Path.Combine(FindSolutionFolder() ?? AppContext.BaseDirectory, "Data");
    public static string Devices => Path.Combine(Data, "devices.json");
    public static string Log => Path.Combine(Data, "activity_log.txt");
    public static string Reports => Path.Combine(Data, "Reports");

    private static string? FindSolutionFolder()
    {
        for (DirectoryInfo? folder = new(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "IoTDeviceMonitor.sln"))) return folder.FullName;
        }
        return null;
    }
}
