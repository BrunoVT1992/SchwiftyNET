namespace SchwiftyNET;

/// <summary>Describes a country or territory from the built-in or a caller-supplied dataset.</summary>
/// <remarks>Each named built-in country property creates a new record; <see cref="All"/> retains its own instances.</remarks>
public sealed partial record Country
{
    /// <summary>Creates a country record without verifying that its codes are assigned by ISO.</summary>
    /// <param name="alpha2">The two-letter country code.</param>
    /// <param name="alpha3">The three-letter country code.</param>
    /// <param name="numeric">The three-digit country code, including leading zeros.</param>
    /// <param name="name">The country's short name.</param>
    /// <param name="officialName">The country's official name, if supplied.</param>
    /// <param name="commonName">The country's common name, if supplied.</param>
    public Country(string alpha2, string alpha3, string numeric, string name, string? officialName = null, string? commonName = null)
    {
        Alpha2 = new CountryCode(CountryCode.Normalize(alpha2, nameof(alpha2)));
        Alpha3 = NormalizeAlpha3(alpha3);
        Numeric = NormalizeNumeric(numeric);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
        OfficialName = officialName;
        CommonName = commonName;
    }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public CountryCode Alpha2 { get; }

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
}
