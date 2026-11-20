namespace IoTDeviceMonitor.Domain;

/// <summary>Reusable checks. Each returns the cleaned value or throws <see cref="ValidationException"/>.</summary>
public static class Guard
{
    public static string Text(string? value, string field, int maxLength, bool allowEmpty = false)
    {
        string text = (value ?? string.Empty).Trim();
        if (text.Length == 0 && !allowEmpty)
            throw new ValidationException($"{field} cannot be empty.");
        if (text.Length > maxLength)
            throw new ValidationException($"{field} must be {maxLength} characters or fewer.");
        // Line breaks would let a device name forge extra lines in the log or reports.
        if (text.Any(char.IsControl))
            throw new ValidationException($"{field} cannot contain control characters.");
        return text;
    }

    public static int Number(string? value, string field, int min, int max)
    {
        if (!int.TryParse(value, out int number))
            throw new ValidationException($"{field} must be a whole number.");
        return InRange(number, field, min, max);
    }

    public static int InRange(int value, string field, int min, int max) =>
        value >= min && value <= max
            ? value
            : throw new ValidationException($"{field} must be between {min} and {max}.");

    public static bool YesNo(string? value, string field) => value?.Trim().ToLowerInvariant() switch
    {
        "y" or "yes" or "true" => true,
        "n" or "no" or "false" => false,
        _ => throw new ValidationException($"{field}: please answer yes or no.")
    };

    public static TEnum Defined<TEnum>(TEnum value, string field) where TEnum : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new ValidationException($"{field} '{value}' is not recognised.");
}
