namespace IoTDeviceMonitor.Domain.Devices;

public sealed record SensorDevice : Device
{
    private const string Type = "Sensor";

    public static readonly DeviceDefinition Definition = new(Type,
        new SettingField[]
        {
            new("measures", "What does it measure", "Temperature", CheckMeasures),
            new("unit", "Unit (type none if it has no unit)", "°C",
                v => v.Trim().Equals("none", StringComparison.OrdinalIgnoreCase) ? "" : CheckUnit(v))
        },
        (profile, s) => new SensorDevice(profile, s["measures"], s["unit"]));

    public SensorDevice(DeviceProfile profile, string measures, string unit) : base(profile)
    {
        Measures = CheckMeasures(measures);
        Unit = CheckUnit(unit);
    }

    public string Measures { get; }
    public string Unit { get; }

    public override string TypeName => Type;
    public override string Details => Unit.Length == 0 ? $"{Measures} sensor" : $"{Measures} sensor ({Unit})";
    protected override string OfflineAdvice => "Readings are missing. Check the battery and wireless signal.";

    public override IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["measures"] = Measures, ["unit"] = Unit };

    private static string CheckMeasures(string value) => Guard.Text(value, "Measurement", 30);
    private static string CheckUnit(string value) => Guard.Text(value, "Unit", 10, allowEmpty: true);
}
