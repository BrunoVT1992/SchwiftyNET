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
        Countries = Array.AsReadOnly(byCountry.Values.Select(specification => specification.CountryCode).ToArray());
        _byCountry = byCountry.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>Gets the supplied specifications in their original order.</summary>
    public IReadOnlyList<IbanSpecification> Specifications { get; }

    /// <summary>Gets the country codes of the supplied specifications in their original order.</summary>
    public IReadOnlyList<CountryCode> Countries { get; }

    /// <summary>Returns the specification for a country, or null if it is not listed.</summary>
    /// <param name="countryCode">The country code to look up.</param>
    public IbanSpecification? GetSpecification(string countryCode)
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        return _byCountry.TryGetValue(country, out var specification) ? specification : null;
    }

    internal static IbanSpecification GetRequiredSpecification(IbanSpecificationRegistry? registry, string countryCode)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        return (registry ?? Default).GetSpecification(countryCode)
            ?? throw new KeyNotFoundException(
                $"No IBAN specification is available for country {CountryCode.Normalize(countryCode, nameof(countryCode))}.");
    }

    /// <summary>
    /// Parses an IBAN and validates it using the specification for its country. The country, length and BBAN
    /// format are checked before the check digits, so an unknown country is reported as such.
    /// </summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <exception cref="IbanFormatException">The IBAN is invalid or its country is not listed.</exception>
    public Iban ParseIban(string value) => Iban.ParseWithRegistry(value, this);

    /// <summary>
    /// Parses an IBAN, validates it using the specification for its country and optionally rejects an invalid
    /// national checksum, like schwifty's <c>IBAN(value, validate_bban=True)</c>.
    /// </summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <param name="validateNationalChecksum">Whether to throw when the national checksum is <see cref="NationalChecksumStatus.Invalid"/>; checksums that cannot be verified are accepted.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    /// <exception cref="IbanFormatException">The IBAN is invalid, its country is not listed, or its national checksum is invalid.</exception>
    public Iban ParseIban(string value, bool validateNationalChecksum, BankRegistry? bankRegistry = null)
    {
        var iban = ParseIban(value);
        if (validateNationalChecksum)
        {
            iban.ThrowIfInvalidNationalChecksum(_byCountry[iban.CountryCode.Value], bankRegistry);
        }

        return iban;
    }

    /// <summary>Attempts to parse an IBAN using the specification for its country.</summary>
    /// <param name="value">The IBAN to parse, or null.</param>
    /// <param name="iban">Receives the validated IBAN, or null if parsing fails or the country is unlisted.</param>
    public bool TryParseIban(string? value, out Iban? iban)
    {
        iban = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            iban = ParseIban(value);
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
            ?? throw new BbanFormatException($"Unknown BBAN country code {bban.CountryCode}.");
        bban.Validate(specification);
        return bban;
    }

    /// <summary>Checks a BBAN's country layout and requires its national checksum to be verified.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code, or null.</param>
    /// <param name="value">The BBAN to validate, or null.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    /// <returns>True only when parsing succeeds and the national checksum status is <see cref="NationalChecksumStatus.Valid"/>; otherwise, false.</returns>
    public bool IsValidBbanWithNationalChecksum(string? countryCode, string? value, BankRegistry? bankRegistry = null)
    {
        if (!TryParseBban(countryCode, value, out var bban) || bban is null)
        {
            return false;
        }

        var specification = _byCountry[bban.CountryCode.Value];
        return bban.ValidateNationalChecksum(specification, bankRegistry) == NationalChecksumStatus.Valid;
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
