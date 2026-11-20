namespace IoTDeviceMonitor.Domain;

/// <summary>Base class for every problem the application expects and can explain to the user.</summary>
public abstract class DeviceMonitorException : Exception
{
    protected DeviceMonitorException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>A value breaks a rule, such as an empty name or a badly formed IP address.</summary>
public sealed class ValidationException : DeviceMonitorException
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>Two devices would share an ID or an IP address.</summary>
public sealed class DuplicateDeviceException : DeviceMonitorException
{
    public DuplicateDeviceException(string message) : base(message) { }
}

public sealed class DeviceNotFoundException : DeviceMonitorException
{
    public DeviceNotFoundException(Guid id) : base($"No device has the ID {id}.") { }
}

/// <summary>A file could not be read or written (disk full, no permission, file in use...).</summary>
public class StorageException : DeviceMonitorException
{
    public StorageException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>The stored data was read, but its content is damaged and no usable backup exists.</summary>
public sealed class CorruptDataException : StorageException
{
    public CorruptDataException(string message, Exception? inner = null) : base(message, inner) { }
}
