# UML diagrams

These display automatically on GitHub. To export an image, paste one into <https://mermaid.live>.

## Class diagram

```mermaid
classDiagram
    class Device {
        <<abstract>>
        +Guid Id
        +string Name
        +IpAddressV4 IpAddress
        +string Location
        +DeviceStatus Status
        +bool IsCritical
        +string Details*
        +WithStatus(status, now) Device
        +WithDetails(name, ip, location, now) Device
    }
    class SensorDevice {
        +string Measures
        +string Unit
    }
    class RouterDevice {
        +int Ports
        +string Firmware
    }
    class CameraDevice {
        +string Resolution
        +bool IsRecording
    }
    class IpAddressV4 {
        +Parse(text)$ IpAddressV4
        +CompareTo(other) int
    }
    class DeviceInventory {
        +IReadOnlyList~Device~ All
        +Get(id) Device
        +FindByIdPrefix(prefix) List~Device~
        +Search(match) List~Device~
        +Add(device) DeviceInventory
        +Replace(device) DeviceInventory
        +Remove(id) DeviceInventory
    }
    class DeviceFactory {
        +Create(type, profile, settings) Device
    }
    class DeviceService {
        +DeviceInventory Inventory
        +Changed event
        +Load() LoadSource
        +Add(type, name, ip, location, status, settings) Device
        +ChangeStatus(id, status) Device
        +ChangeDetails(id, name, ip, location) Device
        +Remove(id)
        -Commit(next, change)
    }
    class AuditLog {
        +Watch(service)
    }
    class IRepository~T~ {
        <<interface>>
        +Load() LoadResult~T~
        +Save(data)
        +SetAsideDamagedFiles()
    }
    class IAppLogger {
        <<interface>>
        +Info(message)
        +Warning(message)
        +Error(message)
    }
    class IClock {
        <<interface>>
        +DateTimeOffset UtcNow
    }
    class IReportFormatter {
        <<interface>>
        +Format(report) string
    }
    class ISortStrategy~T~ {
        <<interface>>
        +string Name
        +Compare(x, y) int
    }
    class IMenuCommand {
        <<interface>>
        +string Title
        +Execute()
    }
    class DeviceSort {
        <<abstract>>
    }
    class DeviceCommand {
        <<abstract>>
    }

    Device <|-- SensorDevice
    Device <|-- RouterDevice
    Device <|-- CameraDevice
    Device *-- IpAddressV4
    DeviceInventory o-- "0..*" Device
    DeviceFactory ..> Device : creates
    DeviceService --> DeviceInventory
    DeviceService --> DeviceFactory
    DeviceService --> IRepository
    DeviceService --> IAppLogger
    DeviceService --> IClock
    AuditLog ..> DeviceService : observes
    AuditLog --> IAppLogger
    IRepository <|.. JsonDeviceRepository
    JsonDeviceRepository --> DeviceFactory
    JsonDeviceRepository ..> AtomicFile
    IAppLogger <|.. FileLogger
    IClock <|.. SystemClock
    IReportFormatter <|.. TextReportFormatter
    IReportFormatter <|.. CsvReportFormatter
    ReportExporter o-- IReportFormatter
    ReportExporter ..> AtomicFile
    ISortStrategy <|.. DeviceSort
    DeviceSort <|-- SortByName
    DeviceSort <|-- SortByIpAddress
    DeviceSort <|-- SortByUrgency
    DeviceSort <|-- SortByLastChanged
    DeviceSort <|-- SortById
    IMenuCommand <|.. DeviceCommand
    DeviceCommand <|-- AddDeviceCommand
    DeviceCommand <|-- SearchCommand
    DeviceCommand --> DeviceService
    MainMenu o-- "1..*" IMenuCommand
    note for DeviceCommand "Other menu commands follow the same pattern and are left out for space"
```

## Sequence diagram: adding a device

```mermaid
sequenceDiagram
    actor User
    participant Cmd as AddDeviceCommand
    participant Service as DeviceService
    participant Factory as DeviceFactory
    participant Inventory as DeviceInventory
    participant Repo as JsonDeviceRepository
    participant Audit as AuditLog

    User->>Cmd: name, IP address, location, settings
    Note over User,Cmd: Each answer is checked and asked again if invalid
    Cmd->>Service: Add(...)
    Service->>Service: Guid.NewGuid()
    Service->>Factory: Create(type, profile, settings)
    Factory-->>Service: valid Device
    Service->>Inventory: Add(device)
    Inventory-->>Service: new inventory, no duplicates
    Service->>Repo: Save(new inventory)
    alt Save fails
        Repo-->>Service: StorageException
        Service-->>Cmd: StorageException
        Note over Service: Still using the old inventory
        Cmd-->>User: Error shown by the menu
    else Saved
        Repo-->>Service: done
        Service->>Service: use the new inventory
        Service->>Audit: Changed
        Service-->>Cmd: Device
        Cmd-->>User: Added and saved
    end
```

## Sequence diagram: loading with recovery

```mermaid
sequenceDiagram
    participant Service as DeviceService
    participant Repo as JsonDeviceRepository
    participant Main as devices.json
    participant Backup as devices.json.bak

    Service->>Repo: Load()
    Repo->>Main: read and check every device
    alt Main file is good
        Repo-->>Service: devices, MainFile
    else Missing or damaged
        Repo->>Backup: read and check every device
        alt Backup is good
            Repo->>Main: keep damaged copy, write repaired file
            Repo-->>Service: devices, Backup
        else Backup missing or damaged too
            Repo-->>Service: CorruptDataException
            Note over Service: The user decides what to do
        end
    end
```
