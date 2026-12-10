using SchwiftyNET.Extensions;

namespace SchwiftyNET.Tools;

internal static class BicCode
{
    /// <summary>Normalizes and checks a BIC's basic structure, removing the primary-office XXX suffix when present.</summary>
    /// <param name="value">The BIC to normalize and validate.</param>
    internal static string Canonicalize(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var normalized = value.NormalizeCode();
        if (normalized.Length is not (8 or 11)
            || !normalized.AsSpan().IsAsciiAlphaNumeric()
            || !CountryCode.IsWellFormed(normalized.AsSpan(4, 2)))
        {
            throw new FormatException("BIC must have 8 or 11 ASCII alphanumeric characters and a two-letter country code.");
        }

        return normalized.Length == 11 && normalized.EndsWith("XXX", StringComparison.Ordinal)
            ? normalized[..8]
            : normalized;
    }
}
