using IoTDeviceMonitor.Domain;

namespace IoTDeviceMonitor.Infrastructure;

/// <summary>
/// Held while the program runs, so a second copy cannot open the same data and overwrite changes.
/// The operating system releases it when the program ends, even after a crash.
/// </summary>
public sealed class InstanceLock : IDisposable
{
    private readonly FileStream _stream;

    private InstanceLock(FileStream stream) => _stream = stream;

    public static InstanceLock Acquire(string dataFolder)
    {
        try
        {
            Directory.CreateDirectory(dataFolder);
            return new InstanceLock(new FileStream(Path.Combine(dataFolder, ".lock"),
                FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException(
                $"The data folder cannot be used. Is the program already running? ({ex.Message})", ex);
        }
    }

    public void Dispose() => _stream.Dispose();
}
