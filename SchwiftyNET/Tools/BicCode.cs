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
        if (normalized.Length is not (8 or 11))
        {
            throw new FormatException($"Invalid BIC length {normalized.Length}; a BIC has 8 or 11 characters.");
        }

        if (!normalized.AsSpan().IsAsciiAlphaNumeric() || !CountryCode.IsWellFormed(normalized.AsSpan(4, 2)))
        {
            throw new FormatException(
                "Invalid BIC structure; a BIC has ASCII letters and digits with a two-letter country code at positions 5 and 6.");
        }

        return normalized.Length == 11 && normalized.EndsWith("XXX", StringComparison.Ordinal)
            ? normalized[..8]
            : normalized;
    }
}
