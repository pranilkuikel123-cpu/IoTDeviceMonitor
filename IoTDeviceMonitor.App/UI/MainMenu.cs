using IoTDeviceMonitor.Application;
using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.UI.Commands;

namespace IoTDeviceMonitor.UI;

/// <summary>Shows the commands and runs the chosen one. It does not know what any of them do.</summary>
public sealed class MainMenu
{
    private readonly ConsoleIO _io;
    private readonly DeviceService _service;
    private readonly IAppLogger _logger;
    private readonly IReadOnlyList<IMenuCommand> _commands;

    public MainMenu(ConsoleIO io, DeviceService service, IAppLogger logger, params IMenuCommand[] commands)
    {
        _io = io;
        _service = service;
        _logger = logger;
        _commands = commands;
    }

    public void Run()
    {
        try
        {
            if (!LoadData()) return;
            while (RunOneCommand()) { }
        }
        catch (InputCancelledException) { }
        catch (InputEndedException) { }
        // Nothing to save on the way out: every change was saved when it was made.
        _io.Line("Goodbye.");
    }

    private bool LoadData()
    {
        try
        {
            LoadSource source = _service.Load();
            if (source == LoadSource.Backup)
                _io.Warn("The device file was missing or damaged. Your devices were recovered from the last backup, " +
                         "so the most recent change may be missing.");
        }
        catch (CorruptDataException ex)
        {
            _logger.Error(ex.Message);
            _io.Error(ex.Message);
            if (!_io.Confirm("Start with an empty list? The damaged files will be kept"))
                return false;
            _service.StartFresh();
        }

        if (_service.Inventory.All.Count == 0 && _io.Confirm("There are no devices yet. Add sample devices?"))
            SampleData.AddTo(_service);
        return true;
    }

    /// <returns>False when the user chooses to exit.</returns>
    private bool RunOneCommand()
    {
        _io.Line();
        _io.Heading($"IoT Device Monitor: {_service.Inventory.All.Count} device(s)");
        for (int i = 0; i < _commands.Count; i++)
            _io.Line($"  {i + 1,2}. {_commands[i].Title}");
        _io.Line("   0. Exit");

        int choice;
        try
        {
            choice = _io.Ask("Choose", a => Guard.Number(a, "Choice", 0, _commands.Count));
        }
        catch (InputCancelledException)
        {
            return true;
        }
        if (choice == 0) return false;

        IMenuCommand command = _commands[choice - 1];
        _io.Line();
        _io.Heading($"{command.Title} (type cancel to go back)");
        try
        {
            command.Execute();
        }
        catch (InputCancelledException)
        {
            _io.Line("Cancelled. Nothing was changed.");
        }
        catch (StorageException ex)
        {
            _logger.Error($"{command.Title}: {ex.Message}");
            _io.Error($"{ex.Message} Your last saved data is still safe.");
        }
        catch (DeviceMonitorException ex)
        {
            _logger.Warning($"{command.Title}: {ex.Message}");
            _io.Error(ex.Message);
        }
        return true;
    }
}
