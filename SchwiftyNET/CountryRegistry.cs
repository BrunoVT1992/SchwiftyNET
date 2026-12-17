using System.Collections.Frozen;

namespace SchwiftyNET;

/// <summary>An immutable index of country records by alpha-2, alpha-3 and numeric code.</summary>
public sealed class CountryRegistry
{
    private static readonly Lazy<CountryRegistry> BuiltIn = new(() => new CountryRegistry(Country.All));
    private readonly FrozenDictionary<string, Country> _byAlpha2;
    private readonly FrozenDictionary<string, Country> _byAlpha3;
    private readonly FrozenDictionary<string, Country> _byNumeric;

    /// <summary>Gets the immutable built-in country snapshot.</summary>
    public static CountryRegistry Default => BuiltIn.Value;

    /// <summary>Creates an index over the supplied country records.</summary>
    /// <param name="countries">The country records to index; every alpha-2, alpha-3 and numeric code must be unique.</param>
    /// <exception cref="ArgumentNullException"><paramref name="countries"/> or one of its records is null.</exception>
    /// <exception cref="ArgumentException">The records contain duplicate alpha-2, alpha-3 or numeric codes.</exception>
    public CountryRegistry(IEnumerable<Country> countries)
    {
        ArgumentNullException.ThrowIfNull(countries);

        var all = new List<Country>();
        var byAlpha2 = new Dictionary<string, Country>(StringComparer.Ordinal);
        var byAlpha3 = new Dictionary<string, Country>(StringComparer.Ordinal);
        var byNumeric = new Dictionary<string, Country>(StringComparer.Ordinal);

        foreach (var country in countries)
        {
            ArgumentNullException.ThrowIfNull(country);
            if (!byAlpha2.TryAdd(country.Alpha2.Value, country) ||
                !byAlpha3.TryAdd(country.Alpha3, country) ||
                !byNumeric.TryAdd(country.Numeric, country))
            {
                throw new ArgumentException("Country records must have unique codes.", nameof(countries));
            }

            all.Add(country);
        }

        Countries = Array.AsReadOnly(all.ToArray());
        _byAlpha2 = byAlpha2.ToFrozenDictionary(StringComparer.Ordinal);
        _byAlpha3 = byAlpha3.ToFrozenDictionary(StringComparer.Ordinal);
        _byNumeric = byNumeric.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>Gets the indexed country records in their original order.</summary>
    public IReadOnlyList<Country> Countries { get; }

    /// <summary>Finds a country by its two-letter code, or returns null when it is not listed.</summary>
    /// <param name="alpha2">The two-letter country code to look up.</param>
    /// <exception cref="ArgumentNullException"><paramref name="alpha2"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="alpha2"/> is not a valid two-letter ASCII code.</exception>
    public Country? GetByAlpha2(string alpha2)
    {
        var code = CountryCode.Normalize(alpha2, nameof(alpha2));
        return _byAlpha2.TryGetValue(code, out var country) ? country : null;
    }

    /// <summary>Finds a country by its three-letter code, or returns null when it is not listed.</summary>
    /// <param name="alpha3">The three-letter country code to look up.</param>
    /// <exception cref="ArgumentNullException"><paramref name="alpha3"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="alpha3"/> is not a valid three-letter ASCII code.</exception>
    public Country? GetByAlpha3(string alpha3)
    {
        var code = Country.NormalizeAlpha3(alpha3);
        return _byAlpha3.TryGetValue(code, out var country) ? country : null;
    }

    /// <summary>Finds a country by its three-digit code, preserving leading zeros, or returns null when it is not listed.</summary>
    /// <param name="numeric">The three-digit country code to look up.</param>
    /// <exception cref="ArgumentNullException"><paramref name="numeric"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="numeric"/> is not a valid three-digit ASCII code.</exception>
    public Country? GetByNumeric(string numeric)
    {
        var code = Country.NormalizeNumeric(numeric);
        return _byNumeric.TryGetValue(code, out var country) ? country : null;
    }

    /// <summary>Determines whether a well-formed two-letter code is listed in this registry.</summary>
    /// <param name="countryCode">The two-letter country code to look up.</param>
    /// <exception cref="ArgumentNullException"><paramref name="countryCode"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="countryCode"/> is not a valid two-letter ASCII code.</exception>
    public bool IsAssigned(string countryCode) => GetByAlpha2(countryCode) is not null;
}
