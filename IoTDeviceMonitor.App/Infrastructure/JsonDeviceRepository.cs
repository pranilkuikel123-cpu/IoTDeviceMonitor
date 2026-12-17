using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using IoTDeviceMonitor.Application;
using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Infrastructure;

/// <summary>
/// Stores the inventory as JSON, keeping the previous save as a backup. Nothing in the file is trusted:
/// every device is rebuilt through the factory, so loaded data passes the same checks as typed data.
/// </summary>
public sealed class JsonDeviceRepository : IRepository<DeviceInventory>
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) }
    };

    private readonly string _path;
    private readonly string _backupPath;
    private readonly DeviceFactory _factory;
    private readonly IAppLogger _logger;

    public JsonDeviceRepository(string path, DeviceFactory factory, IAppLogger logger)
    {
        _path = path;
        _backupPath = path + ".bak";
        _factory = factory;
        _logger = logger;
    }

    public void Save(DeviceInventory inventory) => AtomicFile.Write(_path, Serialise(inventory), _backupPath);

    public LoadResult<DeviceInventory> Load()
    {
        bool mainExists = File.Exists(_path);
        if (!mainExists && !File.Exists(_backupPath))
            return new LoadResult<DeviceInventory>(DeviceInventory.Empty, LoadSource.Nothing);

        if (mainExists)
        {
            try
            {
                return new LoadResult<DeviceInventory>(Read(_path), LoadSource.MainFile);
            }
            catch (CorruptDataException ex)
            {
                _logger.Error(ex.Message);
            }
        }
        return RecoverFromBackup(mainExists);
    }

    private LoadResult<DeviceInventory> RecoverFromBackup(bool mainExists)
    {
        if (!File.Exists(_backupPath))
            throw new CorruptDataException("The device file is damaged and there is no backup.");

        DeviceInventory inventory = Read(_backupPath); // throws if the backup is damaged too

        // Keep the damaged file for inspection, then repair the main file without touching the good backup.
        if (mainExists) SetAside(_path);
        AtomicFile.Write(_path, Serialise(inventory));
        _logger.Warning("Recovered the device list from the backup file.");
        return new LoadResult<DeviceInventory>(inventory, LoadSource.Backup);
    }

    public void SetAsideDamagedFiles()
    {
        SetAside(_path);
        SetAside(_backupPath);
    }

    private void SetAside(string path)
    {
        if (!File.Exists(path)) return;

        string newPath = $"{path}.damaged-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}";

        try
        {
            File.Move(path, newPath);
            _logger.Warning($"Kept the damaged file as {Path.GetFileName(newPath)}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new StorageException(
                $"Could not set aside {Path.GetFileName(path)}: {ex.Message}", ex);
        }
    }

    private DeviceInventory Read(string path)
    {
        string file = Path.GetFileName(path);
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // "Cannot open" is not "damaged": the data may be fine, so it is left alone.
            throw new StorageException($"Could not read {file}: {ex.Message}", ex);
        }

        try
        {
            FileContent? content = JsonSerializer.Deserialize<FileContent>(text, Json);
            if (content?.Devices is null || content.Version < 1)
                throw new ValidationException("the file has no version or device list.");
            if (content.Version > CurrentVersion)
                throw new StorageException($"{file} was made by a newer version of this program.");
            return new DeviceInventory(content.Devices.Select(ToDevice));
        }
        catch (Exception ex) when (ex is JsonException or ValidationException or DuplicateDeviceException)
        {
            throw new CorruptDataException($"{file} is damaged: {ex.Message}", ex);
        }
    }

    private static string Serialise(DeviceInventory inventory) =>
        JsonSerializer.Serialize(new FileContent(CurrentVersion, inventory.All.Select(ToRecord).ToList()), Json);

    private Device ToDevice(DeviceRecord? r)
    {
        if (r?.Id is null || r.Status is null || r.CreatedUtc is null || r.LastChangedUtc is null)
            throw new ValidationException("a device is missing its ID, status or dates.");

        var profile = new DeviceProfile(r.Id.Value, r.Name ?? "", IpAddressV4.Parse(r.IpAddress), r.Location ?? "",
                                        r.Status.Value, r.CreatedUtc.Value, r.LastChangedUtc.Value);
        return _factory.Create(r.Type, profile, r.Settings);
    }

    private static DeviceRecord? ToRecord(Device d) =>
        new(d.Id, d.TypeName, d.Name, d.IpAddress.ToString(), d.Location, d.Status, d.CreatedUtc, d.LastChangedUtc,
            d.Settings);

    // The file's shape, kept separate from Device so either can change without breaking the other.
    // Everything is nullable because a damaged file can leave anything out.
    private sealed record FileContent(int Version, List<DeviceRecord?>? Devices);

    private sealed record DeviceRecord(
        Guid? Id, string? Type, string? Name, string? IpAddress, string? Location, DeviceStatus? Status,
        DateTimeOffset? CreatedUtc, DateTimeOffset? LastChangedUtc, IReadOnlyDictionary<string, string>? Settings);
}
