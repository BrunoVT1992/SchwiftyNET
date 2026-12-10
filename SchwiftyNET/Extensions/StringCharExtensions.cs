using System.Text.RegularExpressions;

namespace SchwiftyNET.Extensions;

internal static partial class StringCharExtensions
{
    /// <summary>Gets the generated, culture-invariant regular expression for whitespace sequences.</summary>
    [GeneratedRegex(@"\s+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceRegex();

    /// <summary>Removes whitespace and converts the remaining characters to invariant uppercase.</summary>
    /// <param name="value">The value to normalize.</param>
    internal static string NormalizeCode(this string value) =>
        WhitespaceRegex().Replace(value, string.Empty).ToUpperInvariant();

    /// <summary>Determines whether every character is an ASCII letter or digit.</summary>
    /// <param name="value">The characters to check; an empty value is accepted.</param>
    internal static bool IsAsciiAlphaNumeric(this ReadOnlySpan<char> value)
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
