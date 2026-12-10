using System.Text.RegularExpressions;

namespace SchwiftyNET.Tools;

internal static partial class CodeNormalization
{
    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    internal static string Normalize(string value) =>
        WhitespaceRegex().Replace(value, string.Empty).ToUpperInvariant();

    internal static string NormalizeCountryCode(string countryCode)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        var country = Normalize(countryCode);
        if (!IsCountryCode(country))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        return country;
    }

    internal static bool IsCountryCode(ReadOnlySpan<char> value) =>
        value.Length == 2 && char.IsAsciiLetter(value[0]) && char.IsAsciiLetter(value[1]);

    internal static bool IsAsciiAlphaNumeric(ReadOnlySpan<char> value)
    {
        foreach (var character in value)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }
}
