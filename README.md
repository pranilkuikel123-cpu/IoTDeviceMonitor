# IoT Device Monitor

A C# console application for managing the devices on a client's network. Users can add sensors, routers
and cameras, update their status, search and sort them, and export a system health report. Every change
is saved to JSON immediately and recorded in a TXT activity log.

## How to run

You need the .NET 7 SDK or newer.

- **Visual Studio:** open `IoTDeviceMonitor.sln`, set **IoTDeviceMonitor.App** as the startup project, press **Ctrl+F5**.
- **Command line:** `dotnet run --project IoTDeviceMonitor.App`
- **Tests:** **Test > Run All Tests**, or `dotnet test`

Type `cancel` at any question to go back without changing anything.

## Files it creates

Everything is in the `Data` folder beside the solution file.

| File | Purpose |
|---|---|
| `devices.json` | The current devices |
| `devices.json.bak` | The previous save, used if the main file is missing or damaged |
| `devices.json.damaged-*` | A damaged file, kept so nothing is lost |
| `activity_log.txt` | Important actions and errors, with UTC times |
| `Reports/` | Exported health reports (TXT and CSV) |

## Structure

| Folder | Responsibility | Uses |
|---|---|---|
| `Domain` | Devices and the rules about them. No files, no console. | `Algorithms` |
| `Algorithms` | Generic searching and sorting | nothing |
| `Application` | Carries out changes, builds reports, defines the interfaces it needs | `Domain`, `Algorithms` |
| `Infrastructure` | JSON, log and report files, which implement those interfaces | `Application`, `Domain` |
| `UI` | Menu, questions and tables | all of the above |

`Program.cs` is the only place that chooses concrete classes and connects them.

## UML diagrams

The editable Mermaid source for these pictures is in [docs/UML.md](docs/UML.md).

### Class diagram

`Device` is the abstract parent of the three device types. `DeviceService` depends on interfaces, which the
file-handling classes implement.

![Class diagram](docs/images/class-diagram.png)

### Sequence diagram: adding a device

The new inventory is saved before the program starts using it, so a failed save changes nothing.

![Sequence diagram for adding a device](docs/images/sequence-add-device.png)

### Sequence diagram: loading with recovery

If the main file is missing or damaged, the backup is used and the main file is repaired.

![Sequence diagram for loading with recovery](docs/images/sequence-load-recovery.png)

## Design decisions

### Why a Guid for the ID

The system creates a random `Guid` for each device and the user never types or chooses one. A counter such as
DEV-001 has to be remembered between runs and can repeat if a file is restored or two lists are merged.
A Guid needs no coordination, and the chance of two matching is so small that it can be ignored in practice.
It is not impossible, and a hand-edited file could still contain a copy, so the inventory checks for duplicates anyway.

Guids are awkward to type, so the first few characters are enough to find a device. If they fit more than one,
the program asks for more.

### Preventing errors

No program can prevent every error: disks fill up and files get damaged. This design works in three steps.

1. **Make bad states impossible.**
   - A `Device` checks everything in its constructor, so an invalid one cannot exist.
   - `IpAddressV4` can only be created by `Parse`, so any code holding one knows it is valid.
   - Devices and the inventory are immutable. A change creates a new version, so no code can alter a device
     without going through the rules, and a failed change has changed nothing.
   - Nullable checking is on and compiler warnings fail the build.
2. **Detect what cannot be prevented.** Data from the file is rebuilt through the same factory and checks as typed input.
3. **Recover safely.** See the next section.

### Robust files

| Problem | What happens |
|---|---|
| Crash, power cut or full disk during a save | The new data is written to a temporary file, flushed to disk, then swapped in. The old file stays whole. |
| A save fails | `DeviceService.Commit` saves before updating memory, so both still hold the old version. The user sees the reason. |
| Main file missing or damaged | The backup is loaded, the main file repaired, and the damaged copy kept. The user is told. |
| Both files damaged | The user is asked before starting an empty list. Nothing is deleted. |
| File cannot be opened (permissions, in use) | Reported as an access problem. The file is not treated as damaged. |
| File from a newer version | Refused and left alone. |
| Two copies of the program running | The second is refused, so they cannot overwrite each other. |
| Log cannot be written | One warning, and the program carries on. |

**Known limits.** The backup is one save old, so recovery can lose the latest change. It is on the same disk, so it does
not protect against losing the disk. A hand edit that is still valid (one correct IP changed to another) cannot be detected.

### Object-oriented principles

- **Encapsulation:** only `DeviceInventory` enforces uniqueness, and only `DeviceService` makes changes.
- **Inheritance and polymorphism:** `SensorDevice`, `RouterDevice` and `CameraDevice` each decide `IsCritical`,
  `Details` and their offline advice. The report uses them without checking types.
- **Interfaces:** the application depends on `IRepository<T>`, `IAppLogger` and `IClock`, not on files or the system clock.
- **Open for extension:** a new device type is one new class plus its definition in `Program.cs`. The menu,
  factory and JSON code stay the same.

### Design patterns

| Pattern | Where | Why |
|---|---|---|
| Repository | `IRepository<T>`, `JsonDeviceRepository` | The service does not know data is JSON. Tests use one that can act as a full disk. |
| Factory | `DeviceFactory`, `DeviceDefinition` | Menu input and loaded files build devices the same way, with the same checks. |
| Strategy | `ISortStrategy<T>`, `IReportFormatter` | New sort orders and report formats are new classes, not edits to old ones. |
| Observer | `DeviceService.Changed`, `AuditLog` | Logging is separate from making changes. |
| Command | `IMenuCommand` | Each menu option is its own class, so there is no large `switch`. |

A Singleton was left out on purpose. `Program.cs` creates one logger and passes it in, which gives a single shared
logger without hiding the dependency, and tests can supply their own.

### Data structures and algorithms

- `Dictionary` finds devices by ID or IP address in O(1) on average, which makes duplicate checks cheap.
- **Binary search** (`LowerBound`) finds IDs by their first characters in O(log n). The inventory sorts its ID list
  once when it is built, not on every search.
- **Linear search** handles partial names, IP addresses and statuses, where the data is not sorted by that field.
- **Merge sort** is written by hand: O(n log n), and stable, so equal items keep their order. The menu compares it
  with a hand-written insertion sort, O(n²), and the built-in sort.

**Trade-off:** each change rebuilds the inventory and rewrites the file. That is simple and safe for thousands of
devices. For far more, a database would be the better choice, and only the repository would need replacing.

## Tests

49 MSTest tests. They include cutting the data file off at many different points and checking it recovers every time,
failing a save and checking nothing changed, and running the real menu with typed input.
