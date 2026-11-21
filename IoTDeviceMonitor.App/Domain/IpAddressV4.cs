namespace IoTDeviceMonitor.Domain;

/// <summary>
/// Value object for an IPv4 address. The only way to get one is <see cref="Parse"/>, so any code
/// holding an <see cref="IpAddressV4"/> knows it is valid and never needs to check it again.
/// </summary>
public sealed record IpAddressV4 : IComparable<IpAddressV4>
{
    private readonly uint _value;

    private IpAddressV4(uint value) => _value = value;

    public static IpAddressV4 Parse(string? text)
    {
        string[] parts = (text ?? string.Empty).Trim().Split('.');
        uint value = 0;
        bool valid = parts.Length == 4;

        foreach (string part in parts)
        {
            // Plain digits only, and no leading zeros (some systems read "010" as octal 8).
            valid = valid && part.Length is >= 1 and <= 3 && part.All(char.IsAsciiDigit)
                          && (part.Length == 1 || part[0] != '0') && int.Parse(part) <= 255;
            if (!valid) break;
            value = (value << 8) | uint.Parse(part);
        }

        if (!valid)
            throw new ValidationException($"'{text}' is not a valid IPv4 address (example: 192.168.1.10).");

        uint first = value >> 24;
        if (first is 0 or 127 or >= 224)
            throw new ValidationException($"{text!.Trim()} is a reserved address and cannot be given to a device.");

        return new IpAddressV4(value);
    }

    /// <summary>Compares numerically, so 10.0.0.9 comes before 10.0.0.10.</summary>
    public int CompareTo(IpAddressV4? other) => other is null ? 1 : _value.CompareTo(other._value);

    public override string ToString() =>
        $"{_value >> 24}.{(_value >> 16) & 255}.{(_value >> 8) & 255}.{_value & 255}";
}
