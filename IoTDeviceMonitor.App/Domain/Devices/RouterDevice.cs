namespace IoTDeviceMonitor.Domain.Devices;

public sealed record RouterDevice : Device
{
    private const string Type = "Router";

    public static readonly DeviceDefinition Definition = new(Type,
        new SettingField[]
        {
            new("ports", "Number of ports (1-128)", "8", v => ParsePorts(v).ToString()),
            new("firmware", "Firmware version", "1.0", CheckFirmware)
        },
        (profile, s) => new RouterDevice(profile, ParsePorts(s["ports"]), s["firmware"]));

    public RouterDevice(DeviceProfile profile, int ports, string firmware) : base(profile)
    {
        Ports = Guard.InRange(ports, "Ports", 1, 128);
        Firmware = CheckFirmware(firmware);
    }

    public int Ports { get; }
    public string Firmware { get; }

    public override string TypeName => Type;
    public override string Details => $"{Ports}-port router, firmware {Firmware}";

    /// <summary>Other devices depend on a router, so losing one is always serious.</summary>
    public override bool IsCritical => true;

    protected override string OfflineAdvice =>
        "Devices behind this router may be unreachable. Check its uplink and power first.";

    public override IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["ports"] = Ports.ToString(), ["firmware"] = Firmware };

    private static int ParsePorts(string value) => Guard.Number(value, "Ports", 1, 128);
    private static string CheckFirmware(string value) => Guard.Text(value, "Firmware", 20);
}
