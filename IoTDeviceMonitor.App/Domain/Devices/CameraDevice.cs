namespace IoTDeviceMonitor.Domain.Devices;

public sealed record CameraDevice : Device
{
    private const string Type = "Camera";

    public static readonly DeviceDefinition Definition = new(Type,
        new SettingField[]
        {
            new("resolution", "Resolution", "1080p", CheckResolution),
            new("recording", "Is it recording (yes/no)", "yes", v => ParseRecording(v) ? "yes" : "no")
        },
        (profile, s) => new CameraDevice(profile, s["resolution"], ParseRecording(s["recording"])));

    public CameraDevice(DeviceProfile profile, string resolution, bool isRecording) : base(profile)
    {
        Resolution = CheckResolution(resolution);
        IsRecording = isRecording;
    }

    public string Resolution { get; }
    public bool IsRecording { get; }

    public override string TypeName => Type;
    public override string Details => $"{Resolution} camera, {(IsRecording ? "recording" : "not recording")}";

    /// <summary>Losing a camera that should be recording leaves a security gap.</summary>
    public override bool IsCritical => IsRecording;

    protected override string OfflineAdvice => IsRecording
        ? "Recording has stopped, leaving a security gap. Check its power and network port."
        : base.OfflineAdvice;

    public override IReadOnlyDictionary<string, string> Settings =>
        new Dictionary<string, string> { ["resolution"] = Resolution, ["recording"] = IsRecording ? "yes" : "no" };

    private static string CheckResolution(string value) => Guard.Text(value, "Resolution", 20);
    private static bool ParseRecording(string value) => Guard.YesNo(value, "Recording");
}
