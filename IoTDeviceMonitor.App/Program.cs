using System.Text;
using IoTDeviceMonitor.Application;
using IoTDeviceMonitor.Application.Reports;
using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;
using IoTDeviceMonitor.Domain.Sorting;
using IoTDeviceMonitor.Infrastructure;
using IoTDeviceMonitor.UI;
using IoTDeviceMonitor.UI.Commands;

// The only place that chooses concrete classes and connects them. There is no logic here.
Console.OutputEncoding = Encoding.UTF8;
var io = new ConsoleIO(Console.In, Console.Out);
var logger = new FileLogger(AppPaths.Log);

try
{
    using InstanceLock instance = InstanceLock.Acquire(AppPaths.Data);

    var clock = new SystemClock();
    var factory = new DeviceFactory(SensorDevice.Definition, RouterDevice.Definition, CameraDevice.Definition);
    var service = new DeviceService(new JsonDeviceRepository(AppPaths.Devices, factory, logger), factory, logger, clock);
    new AuditLog(logger).Watch(service);

    var exporter = new ReportExporter(AppPaths.Reports, new TextReportFormatter(), new CsvReportFormatter());
    var sorts = new ISortStrategy<Device>[]
        { new SortByName(), new SortByIpAddress(), new SortByUrgency(), new SortByLastChanged() };

    new MainMenu(io, service, logger,
        new ListDevicesCommand(io, service),
        new AddDeviceCommand(io, service, factory),
        new ChangeStatusCommand(io, service),
        new EditDeviceCommand(io, service),
        new RemoveDeviceCommand(io, service),
        new SearchCommand(io, service),
        new SortCommand(io, service, sorts),
        new CompareSortsCommand(io, service),
        new HealthReportCommand(io, service, exporter, logger, clock),
        new ViewLogCommand(io, logger)).Run();
    return 0;
}
catch (DeviceMonitorException ex)
{
    logger.Error(ex.Message);
    io.Error(ex.Message);
    return 1;
}
catch (Exception ex)
{
    // Last resort for a bug nobody predicted: record the details and close cleanly.
    logger.Error($"Unexpected error: {ex}");
    io.Error("Something unexpected went wrong and the program must close. Details are in the activity log.");
    return 2;
}
