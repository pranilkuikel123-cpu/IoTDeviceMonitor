using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.Application;

/// <summary>Example devices for trying out the system.</summary>
public static class SampleData
{
    public static void AddTo(DeviceService service)
    {
        Add("Router", "Core Router", "10.0.0.1", "Server Room", DeviceStatus.Online, ("ports", "24"), ("firmware", "4.2.1"));
        Add("Router", "Floor 2 Router", "10.0.0.2", "Floor 2", DeviceStatus.Online, ("ports", "48"), ("firmware", "3.9.0"));
        Add("Sensor", "Server Room Temp", "10.0.1.10", "Server Room", DeviceStatus.Online, ("measures", "Temperature"), ("unit", "°C"));
        Add("Sensor", "Warehouse Humidity", "10.0.1.11", "Warehouse", DeviceStatus.Maintenance, ("measures", "Humidity"), ("unit", "%"));
        Add("Sensor", "Lobby Motion", "10.0.1.9", "Lobby", DeviceStatus.Online, ("measures", "Motion"), ("unit", ""));
        Add("Sensor", "Freezer Temp", "10.0.1.12", "Kitchen", DeviceStatus.Offline, ("measures", "Temperature"), ("unit", "°C"));
        Add("Camera", "Entrance Camera", "10.0.2.20", "Main Entrance", DeviceStatus.Online, ("resolution", "4K"), ("recording", "yes"));
        Add("Camera", "Car Park Camera", "10.0.2.21", "Car Park", DeviceStatus.Offline, ("resolution", "1080p"), ("recording", "yes"));

        void Add(string type, string name, string ip, string location, DeviceStatus status,
                 params (string Key, string Value)[] settings) =>
            service.Add(type, name, IpAddressV4.Parse(ip), location, status,
                        settings.ToDictionary(s => s.Key, s => s.Value));
    }
}
