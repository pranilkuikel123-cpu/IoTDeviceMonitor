using IoTDeviceMonitor.Domain;
using IoTDeviceMonitor.Domain.Devices;

namespace IoTDeviceMonitor.UI;

/// <summary>The user typed "cancel" at a question.</summary>
public sealed class InputCancelledException : Exception { }

/// <summary>There is no more input, for example after Ctrl+Z or when input comes from a file.</summary>
public sealed class InputEndedException : Exception { }

/// <summary>
/// All reading and writing goes through here. It takes any reader and writer, so tests can run the menus.
/// </summary>
public sealed class ConsoleIO
{
    private readonly TextReader _in;
    private readonly TextWriter _out;

    public ConsoleIO(TextReader input, TextWriter output)
    {
        _in = input;
        _out = output;
    }

    public void Line(string text = "") => _out.WriteLine(text);
    public void Heading(string text) => Coloured($"--- {text} ---", ConsoleColor.Cyan);
    public void Success(string text) => Coloured($"OK: {text}", ConsoleColor.Green);
    public void Warn(string text) => Coloured($"Warning: {text}", ConsoleColor.Yellow);
    public void Error(string text) => Coloured($"Error: {text}", ConsoleColor.Red);

    /// <summary>
    /// Asks until <paramref name="parse"/> accepts the answer. The rules stay in the domain: this only
    /// shows their message and asks again.
    /// </summary>
    public T Ask<T>(string prompt, Func<string, T> parse, string? defaultAnswer = null)
    {
        while (true)
        {
            _out.Write(string.IsNullOrEmpty(defaultAnswer) ? $"{prompt}: " : $"{prompt} [{defaultAnswer}]: ");
            string answer = (_in.ReadLine() ?? throw new InputEndedException()).Trim();
            if (answer.Equals("cancel", StringComparison.OrdinalIgnoreCase))
                throw new InputCancelledException();
            if (answer.Length == 0 && defaultAnswer is not null)
                answer = defaultAnswer;

            try
            {
                return parse(answer);
            }
            catch (Exception ex) when (ex is ValidationException or DuplicateDeviceException)
            {
                Error(ex.Message);
            }
        }
    }

    public bool Confirm(string question) => Ask($"{question} (yes/no)", a => Guard.YesNo(a, "Answer"));

    /// <summary>Shows a numbered list and returns the chosen item.</summary>
    public T Choose<T>(string title, IReadOnlyList<T> options, Func<T, string> describe)
    {
        Line(title);
        for (int i = 0; i < options.Count; i++)
            Line($"  {i + 1,2}. {describe(options[i])}");
        return options[Ask("Choose", a => Guard.Number(a, "Choice", 1, options.Count)) - 1];
    }

    public DeviceStatus ChooseStatus() => Choose("Status", Enum.GetValues<DeviceStatus>(), s => s.ToString());

    public void Table(IReadOnlyList<Device> devices)
    {
        if (devices.Count == 0)
        {
            Line("No devices found.");
            return;
        }
        Line($"{"ID",-9}{"Name",-21}{"Type",-8}{"IP address",-16}{"Status",-12}{"Location",-15}Details");
        foreach (Device d in devices)
        {
            ConsoleColor colour = d.Status switch
            {
                DeviceStatus.Online => ConsoleColor.Green,
                DeviceStatus.Offline => ConsoleColor.Red,
                _ => ConsoleColor.Yellow
            };
            Coloured($"{d.ShortId,-9}{Fit(d.Name, 20),-21}{d.TypeName,-8}{d.IpAddress,-16}{d.Status,-12}" +
                     $"{Fit(d.Location, 14),-15}{d.Details}", colour);
        }
    }

    private static string Fit(string text, int width) => text.Length <= width ? text : text[..(width - 1)] + "~";

    private void Coloured(string text, ConsoleColor colour)
    {
        Console.ForegroundColor = colour;
        _out.WriteLine(text);
        Console.ResetColor();
    }
}
