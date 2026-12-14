using SchwiftyNET.Extensions;

namespace SchwiftyNET;

public sealed partial record Country
{
    /// <summary>Determines whether a well-formed country code is assigned in the built-in snapshot.</summary>
    /// <param name="countryCode">The two-letter country code to normalize and look up.</param>
    /// <param name="registry">The registry to search, or null to use the built-in registry.</param>
    public static bool IsAssigned(string countryCode, CountryRegistry? registry = null) =>
        (registry ?? CountryRegistry.Default).IsAssigned(countryCode);

    /// <summary>Finds a country by its two-letter code, using the built-in registry when no registry is supplied.</summary>
    /// <param name="alpha2">The two-letter code to look up.</param>
    /// <param name="registry">The registry to search, or null to use the built-in registry.</param>
    public static Country? GetByAlpha2(string alpha2, CountryRegistry? registry = null) =>
        (registry ?? CountryRegistry.Default).GetByAlpha2(alpha2);

    /// <summary>Finds a country by its three-letter code, using the built-in registry when no registry is supplied.</summary>
    /// <param name="alpha3">The three-letter code to look up.</param>
    /// <param name="registry">The registry to search, or null to use the built-in registry.</param>
    public static Country? GetByAlpha3(string alpha3, CountryRegistry? registry = null) =>
        (registry ?? CountryRegistry.Default).GetByAlpha3(alpha3);

    /// <summary>Finds a country by its three-digit code, using the built-in registry when no registry is supplied.</summary>
    /// <param name="numeric">The three-digit code to look up, including leading zeros.</param>
    /// <param name="registry">The registry to search, or null to use the built-in registry.</param>
    public static Country? GetByNumeric(string numeric, CountryRegistry? registry = null) =>
        (registry ?? CountryRegistry.Default).GetByNumeric(numeric);

    internal static string NormalizeAlpha3(string alpha3)
    {
        ArgumentNullException.ThrowIfNull(alpha3);
        var value = alpha3.NormalizeCode();
        if (value.Length != 3 || !value.All(char.IsAsciiLetter))
        {
            throw new ArgumentException("Country code must contain exactly three ASCII letters.", nameof(alpha3));
        }

        return value;
    }

    internal static string NormalizeNumeric(string numeric)
    {
        ArgumentNullException.ThrowIfNull(numeric);
        var value = numeric.NormalizeCode();
        if (value.Length != 3 || !value.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("Country code must contain exactly three ASCII digits.", nameof(numeric));
        }

        return value;
    }
}
