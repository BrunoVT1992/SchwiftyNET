using System.Collections.Frozen;
using SchwiftyNET.Extensions;

namespace SchwiftyNET;

/// <summary>Describes a country or territory from the built-in or a caller-supplied dataset.</summary>
/// <remarks>Each named built-in country property creates a new record; <see cref="All"/> retains its own instances.</remarks>
public sealed partial record Country
{
    private static readonly Lazy<FrozenSet<string>> AssignedAlpha2Codes =
        new(CreateAssignedAlpha2Codes);

    /// <summary>Creates a country record without verifying that its codes are assigned by ISO.</summary>
    /// <param name="alpha2">The two-letter country code.</param>
    /// <param name="alpha3">The three-letter country code.</param>
    /// <param name="numeric">The three-digit country code, including leading zeros.</param>
    /// <param name="name">The country's short name.</param>
    /// <param name="officialName">The country's official name, if supplied.</param>
    /// <param name="commonName">The country's common name, if supplied.</param>
    public Country(string alpha2, string alpha3, string numeric, string name, string? officialName = null, string? commonName = null)
    {
        Alpha2 = CountryCode.Normalize(alpha2, nameof(alpha2));
        Alpha3 = NormalizeAlpha3(alpha3);
        Numeric = NormalizeNumeric(numeric);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        OfficialName = officialName;
        CommonName = commonName;
    }

    /// <summary>Gets the normalized two-letter code.</summary>
    public string Alpha2 { get; }

    /// <summary>Gets the normalized three-letter code.</summary>
    public string Alpha3 { get; }

    /// <summary>Gets the three-digit code, preserving leading zeros.</summary>
    public string Numeric { get; }

    /// <summary>Gets the country's short name.</summary>
    public string Name { get; }

    /// <summary>Gets the official name, or null when it was not supplied.</summary>
    public string? OfficialName { get; }

    /// <summary>Gets the common name, or null when it was not supplied.</summary>
    public string? CommonName { get; }

    /// <summary>Determines whether a well-formed country code is assigned in the built-in snapshot.</summary>
    /// <param name="countryCode">The two-letter country code to normalize and look up.</param>
    public static bool IsAssigned(string countryCode) =>
        AssignedAlpha2Codes.Value.Contains(CountryCode.Normalize(countryCode, nameof(countryCode)));

    private static FrozenSet<string> CreateAssignedAlpha2Codes() =>
        All.Select(country => country.Alpha2).ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Finds a built-in country by its two-letter code, or returns null when it is unlisted.</summary>
    /// <param name="alpha2">The two-letter code to look up.</param>
    public static Country? GetByAlpha2(string alpha2) => GetByAlpha2(alpha2, All);

    /// <summary>Finds a supplied country by its two-letter code, or returns null when it is unlisted.</summary>
    /// <param name="alpha2">The two-letter code to look up.</param>
    /// <param name="countries">The country records to search; all codes must be unique.</param>
    public static Country? GetByAlpha2(string alpha2, IEnumerable<Country> countries) =>
        FindCountry(CountryCode.Normalize(alpha2, nameof(alpha2)), countries, country => country.Alpha2);

    /// <summary>Finds a built-in country by its three-letter code, or returns null when it is unlisted.</summary>
    /// <param name="alpha3">The three-letter code to look up.</param>
    public static Country? GetByAlpha3(string alpha3) => GetByAlpha3(alpha3, All);

    /// <summary>Finds a supplied country by its three-letter code, or returns null when it is unlisted.</summary>
    /// <param name="alpha3">The three-letter code to look up.</param>
    /// <param name="countries">The country records to search; all codes must be unique.</param>
    public static Country? GetByAlpha3(string alpha3, IEnumerable<Country> countries) =>
        FindCountry(NormalizeAlpha3(alpha3), countries, country => country.Alpha3);

    /// <summary>Finds a built-in country by its three-digit code, or returns null when it is unlisted.</summary>
    /// <param name="numeric">The three-digit code to look up, including leading zeros.</param>
    public static Country? GetByNumeric(string numeric) => GetByNumeric(numeric, All);

    /// <summary>Finds a supplied country by its three-digit code, or returns null when it is unlisted.</summary>
    /// <param name="numeric">The three-digit code to look up, including leading zeros.</param>
    /// <param name="countries">The country records to search; all codes must be unique.</param>
    public static Country? GetByNumeric(string numeric, IEnumerable<Country> countries) =>
        FindCountry(NormalizeNumeric(numeric), countries, country => country.Numeric);

    private static Country? FindCountry(string code, IEnumerable<Country> countries, Func<Country, string> selectCode)
    {
        ArgumentNullException.ThrowIfNull(countries);
        if (ReferenceEquals(countries, All))
        {
            return All.FirstOrDefault(country => selectCode(country) == code);
        }

        var alpha2Codes = new HashSet<string>(StringComparer.Ordinal);
        var alpha3Codes = new HashSet<string>(StringComparer.Ordinal);
        var numericCodes = new HashSet<string>(StringComparer.Ordinal);
        Country? match = null;
        foreach (var country in countries)
        {
            ArgumentNullException.ThrowIfNull(country);
            if (!alpha2Codes.Add(country.Alpha2) || !alpha3Codes.Add(country.Alpha3) || !numericCodes.Add(country.Numeric))
            {
                throw new ArgumentException("Country records must have unique codes.", nameof(countries));
            }

            if (selectCode(country) == code)
            {
                match = country;
            }
        }

        return match;
    }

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
