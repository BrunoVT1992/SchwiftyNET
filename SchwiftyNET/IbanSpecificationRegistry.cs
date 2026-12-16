using System.Collections.Frozen;

namespace SchwiftyNET;

/// <summary>
/// An immutable index over IBAN specifications, with an optional built-in reference snapshot.
/// </summary>
public sealed class IbanSpecificationRegistry
{
    private static readonly Lazy<IbanSpecificationRegistry> BuiltIn =
        new(() => new IbanSpecificationRegistry(Data.IbanSpecificationData.CreateSpecifications()));
    private readonly FrozenDictionary<string, IbanSpecification> _byCountry;

    /// <summary>Gets the immutable built-in specifications from schwifty revision 20ea643e4c1c9f0adec4d5529977a47df13f3af1, including aspirational formats.</summary>
    public static IbanSpecificationRegistry Default => BuiltIn.Value;

    /// <summary>Creates an index over the supplied specifications, requiring unique country codes.</summary>
    /// <param name="specifications">The country specifications to index.</param>
    public IbanSpecificationRegistry(IEnumerable<IbanSpecification> specifications)
    {
        ArgumentNullException.ThrowIfNull(specifications);

        var byCountry = new Dictionary<string, IbanSpecification>(StringComparer.Ordinal);
        foreach (var specification in specifications)
        {
            ArgumentNullException.ThrowIfNull(specification);
            if (!byCountry.TryAdd(specification.CountryCode.Value, specification))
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
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        return _byCountry.TryGetValue(country, out var specification) ? specification : null;
    }

    /// <summary>Parses an IBAN and validates it using the specification for its country.</summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <exception cref="IbanFormatException">The IBAN is invalid or its country is not listed.</exception>
    public Iban ParseIban(string value)
    {
        var iban = Iban.Parse(value);
        var specification = GetSpecification(iban.CountryCode.Value)
            ?? throw new IbanFormatException("No IBAN specification is available for the country.");
        iban.Validate(specification);
        return iban;
    }

    /// <summary>Attempts to parse an IBAN using the specification for its country.</summary>
    /// <param name="value">The IBAN to parse, or null.</param>
    /// <param name="iban">Receives the validated IBAN, or null if parsing fails or the country is unlisted.</param>
    public bool TryParseIban(string? value, out Iban? iban)
    {
        iban = null;
        if (!Iban.TryParse(value, out var parsed) || parsed is null)
        {
            return false;
        }

        var specification = GetSpecification(parsed.CountryCode.Value);
        if (specification is null)
        {
            return false;
        }

        try
        {
            parsed.Validate(specification);
            iban = parsed;
            return true;
        }
        catch (IbanFormatException)
        {
            return false;
        }
    }

    /// <summary>Checks an IBAN's country layout and requires its national checksum to be verified.</summary>
    /// <param name="value">The IBAN to validate, or null.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    /// <returns>True only when parsing succeeds and the national checksum status is <see cref="NationalChecksumStatus.Valid"/>; otherwise, false.</returns>
    public bool IsValidIbanWithNationalChecksum(string? value, BankRegistry? bankRegistry = null)
    {
        if (!TryParseIban(value, out var iban) || iban is null)
        {
            return false;
        }

        var specification = _byCountry[iban.CountryCode.Value];
        return iban.ValidateNationalChecksum(specification, bankRegistry) == NationalChecksumStatus.Valid;
    }

    /// <summary>Parses a BBAN and validates it using the specification for its country.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code.</param>
    /// <param name="value">The BBAN to parse.</param>
    /// <exception cref="BbanFormatException">The BBAN is invalid or its country is not listed.</exception>
    public Bban ParseBban(string countryCode, string value)
    {
        var bban = Bban.Parse(countryCode, value);
        var specification = GetSpecification(bban.CountryCode.Value)
            ?? throw new BbanFormatException("No BBAN specification is available for the country.");
        bban.Validate(specification);
        return bban;
    }

    /// <summary>Attempts to parse a BBAN using the specification for its country.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code, or null.</param>
    /// <param name="value">The BBAN to parse, or null.</param>
    /// <param name="bban">Receives the validated BBAN, or null if parsing fails or the country is unlisted.</param>
    public bool TryParseBban(string? countryCode, string? value, out Bban? bban)
    {
        bban = null;
        if (!Bban.TryParse(countryCode, value, out var parsed) || parsed is null)
        {
            return false;
        }

        var specification = GetSpecification(parsed.CountryCode.Value);
        if (specification is null)
        {
            return false;
        }

        try
        {
            parsed.Validate(specification);
            bban = parsed;
            return true;
        }
        catch (BbanFormatException)
        {
            return false;
        }
    }
}
