namespace IoTDeviceMonitor.Application;

// The application layer says what it needs; the infrastructure layer provides it.
// Tests provide their own versions instead.

/// <summary>Where the loaded data came from.</summary>
public enum LoadSource
{
    /// <summary>Nothing has been saved yet.</summary>
    Nothing,
    MainFile,
    /// <summary>The main file was missing or damaged, so the previous save was used.</summary>
    Backup
}

public sealed record LoadResult<T>(T Data, LoadSource Source);

/// <summary>Repository pattern: hides how and where data is stored.</summary>
public interface IRepository<T>
{
    /// <exception cref="Domain.CorruptDataException">The data and its backup are both unusable.</exception>
    /// <exception cref="Domain.StorageException">The files could not be read at all.</exception>
    LoadResult<T> Load();

    /// <summary>Saves everything or nothing. If this throws, the previous save is still intact.</summary>
    void Save(T data);

    /// <summary>Renames damaged files so a new set can be started without deleting anything.</summary>
    void SetAsideDamagedFiles();
}

/// <summary>Records events. Implementations must never throw: logging cannot be allowed to break the app.</summary>
public interface IAppLogger
{
    void Info(string message);
    void Warning(string message);
    void Error(string message);
}

/// <summary>Supplies the time, so tests can control it.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
