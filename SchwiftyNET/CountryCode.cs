using SchwiftyNET.Extensions;

namespace SchwiftyNET;

/// <summary>Represents a normalized two-letter country code without checking whether it is assigned.</summary>
public sealed record CountryCode
{
    /// <summary>Creates a country code after removing whitespace and checking its ASCII structure.</summary>
    /// <param name="value">The two-letter country code to normalize and validate.</param>
    public CountryCode(string value)
    {
        Value = Normalize(value, nameof(value));
    }

    /// <summary>Gets the normalized uppercase two-letter country code.</summary>
    public string Value { get; }

    /// <summary>Returns the normalized two-letter country code.</summary>
    public override string ToString() => Value;

    /// <summary>Normalizes and validates a country code using the specified argument name.</summary>
    /// <param name="countryCode">The code to normalize and validate.</param>
    /// <param name="parameterName">The argument name to report if validation fails.</param>
    internal static string Normalize(string countryCode, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(countryCode, parameterName);
        var normalized = countryCode.NormalizeCode();
        if (!IsWellFormed(normalized))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", parameterName);
        }

        return normalized;
    }

    /// <summary>Determines whether the value contains exactly two ASCII letters.</summary>
    /// <param name="value">The characters to check without normalization.</param>
    internal static bool IsWellFormed(ReadOnlySpan<char> value) =>
        value.Length == 2 && char.IsAsciiLetter(value[0]) && char.IsAsciiLetter(value[1]);
}
