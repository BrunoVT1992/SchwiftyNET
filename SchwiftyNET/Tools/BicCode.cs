namespace SchwiftyNET.Tools;

internal static class BicCode
{
    internal static string Canonicalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var normalized = CodeNormalization.Normalize(value);
        if (normalized.Length is not (8 or 11)
            || !CodeNormalization.IsAsciiAlphaNumeric(normalized)
            || !CodeNormalization.IsCountryCode(normalized.AsSpan(4, 2)))
        {
            throw new FormatException("BIC must have 8 or 11 ASCII alphanumeric characters and a two-letter country code.");
        }

        return normalized.Length == 11 && normalized.EndsWith("XXX", StringComparison.Ordinal)
            ? normalized[..8]
            : normalized;
    }
}
