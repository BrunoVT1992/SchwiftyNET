using System.Collections.Frozen;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// An immutable index over explicitly supplied IBAN specifications. No country data is included by default.
/// </summary>
public sealed class IbanSpecificationRegistry
{
    private readonly FrozenDictionary<string, IbanSpecification> _byCountry;

    /// <summary>Creates an index over the supplied specifications, requiring unique country codes.</summary>
    /// <param name="specifications">The country specifications to index.</param>
    public IbanSpecificationRegistry(IEnumerable<IbanSpecification> specifications)
    {
        ArgumentNullException.ThrowIfNull(specifications);

        var byCountry = new Dictionary<string, IbanSpecification>(StringComparer.Ordinal);
        foreach (var specification in specifications)
        {
            ArgumentNullException.ThrowIfNull(specification);
            if (!byCountry.TryAdd(specification.CountryCode, specification))
            {
                throw new ArgumentException("Specifications contain duplicate country codes.", nameof(specifications));
            }
        }

        Specifications = Array.AsReadOnly(byCountry.Values.ToArray());
        Countries = Array.AsReadOnly(byCountry.Keys.ToArray());
        _byCountry = byCountry.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>Gets the supplied specifications in their original order.</summary>
    public IReadOnlyList<IbanSpecification> Specifications { get; }

    /// <summary>Gets the country codes of the supplied specifications in their original order.</summary>
    public IReadOnlyList<string> Countries { get; }

    /// <summary>Returns the specification for a country, or null if it is not listed.</summary>
    /// <param name="countryCode">The country code to look up.</param>
    public IbanSpecification? GetSpecification(string countryCode)
    {
        var country = CodeNormalization.NormalizeCountryCode(countryCode);
        return _byCountry.TryGetValue(country, out var specification) ? specification : null;
    }
}
