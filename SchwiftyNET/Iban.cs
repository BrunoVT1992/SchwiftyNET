using System.ComponentModel;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// An IBAN validated for generic structure and check digits. Supply an
/// <see cref="IbanSpecification"/> to additionally validate its country-specific format.
/// National BBAN checksums are not yet verified.
/// </summary>
[TypeConverter(typeof(IbanTypeConverter))]
public sealed class Iban : IEquatable<Iban>, IComparable<Iban>
{
    /// <summary>Creates an IBAN after normalizing and validating its generic structure and check digits.</summary>
    /// <param name="value">The IBAN to normalize and validate.</param>
    public Iban(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = CodeNormalization.Normalize(value);
        Validate(Value);
        CountryCode = Value[..2];
        ChecksumDigits = Value.Substring(2, 2);
        Bban = new Bban(CountryCode, Value[4..]);
    }

    /// <summary>Gets the normalized IBAN without formatting spaces.</summary>
    public string Value { get; }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public string CountryCode { get; }

    /// <summary>Gets the two ISO 7064 check digits.</summary>
    public string ChecksumDigits { get; }

    /// <summary>Gets the BBAN portion associated with the IBAN's country.</summary>
    public Bban Bban { get; }

    /// <summary>Gets the number of characters in the normalized IBAN.</summary>
    public int Length => Value.Length;

    /// <summary>Gets the IBAN grouped into blocks of four characters.</summary>
    public string Formatted => CodeFormatting.Group(Value);

    /// <summary>Parses an IBAN using generic structural and check-digit validation.</summary>
    /// <param name="value">The IBAN to parse.</param>
    public static Iban Parse(string value) => new(value);

    /// <summary>Parses an IBAN and validates its country and BBAN structure against the supplied specification.</summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <param name="specification">The country specification to validate against.</param>
    public static Iban Parse(string value, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        var iban = new Iban(value);
        iban.Validate(specification);
        return iban;
    }

    /// <summary>Attempts to parse an IBAN using generic structural and check-digit validation.</summary>
    /// <param name="value">The IBAN to parse, or null.</param>
    /// <param name="iban">Receives the parsed IBAN, or null if parsing fails.</param>
    public static bool TryParse(string? value, out Iban? iban)
    {
        iban = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            iban = new Iban(value);
            return true;
        }
        catch (IbanFormatException)
        {
            return false;
        }
    }

    /// <summary>Attempts to parse an IBAN and validate it against the supplied specification.</summary>
    /// <param name="value">The IBAN to parse, or null.</param>
    /// <param name="specification">The country specification to validate against.</param>
    /// <param name="iban">Receives the parsed IBAN, or null if parsing fails.</param>
    public static bool TryParse(string? value, IbanSpecification specification, out Iban? iban)
    {
        ArgumentNullException.ThrowIfNull(specification);
        iban = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            iban = Parse(value, specification);
            return true;
        }
        catch (IbanFormatException)
        {
            return false;
        }
    }

    /// <summary>Creates an IBAN from a matching country and BBAN, calculating its check digits.</summary>
    /// <param name="countryCode">The two-letter country code, which must match the BBAN.</param>
    /// <param name="bban">The BBAN from which to construct the IBAN.</param>
    public static Iban FromBban(string countryCode, Bban bban)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bban);

        var country = CodeNormalization.Normalize(countryCode);
        if (!CodeNormalization.IsCountryCode(country))
        {
            throw new IbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (!string.Equals(country, bban.CountryCode, StringComparison.Ordinal))
        {
            throw new IbanFormatException("The country code must match the BBAN country code.");
        }

        return new Iban(string.Concat(country, IbanCheckDigits.Calculate(country, bban.Value), bban.Value));
    }

    /// <summary>Creates an IBAN from a BBAN and validates it against the supplied specification.</summary>
    /// <param name="bban">The BBAN from which to construct the IBAN.</param>
    /// <param name="specification">The country specification to validate against.</param>
    public static Iban FromBban(Bban bban, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(bban);
        ArgumentNullException.ThrowIfNull(specification);

        var iban = FromBban(specification.CountryCode, bban);
        iban.Validate(specification);
        return iban;
    }

    /// <summary>
    /// Constructs an IBAN from positioned BBAN components and calculates its ISO 7064 check digits.
    /// National checksums are neither calculated nor validated.
    /// </summary>
    /// <param name="specification">The country specification defining component positions and format.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    public static Iban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components) =>
        FromBban(Bban.FromComponents(specification, components), specification);

    /// <summary>
    /// Generates a structurally valid IBAN using a supplied random source and country specification.
    /// This does not select a bank, calculate or validate national checksums, or establish that an account exists.
    /// </summary>
    /// <param name="specification">The country specification defining the BBAN format.</param>
    /// <param name="random">The random source used to select lengths and characters.</param>
    public static Iban GenerateRandom(IbanSpecification specification, Random random) =>
        FromBban(Bban.GenerateRandom(specification, random), specification);

    /// <summary>Validates the IBAN's country and BBAN structure against the supplied specification.</summary>
    /// <param name="specification">The country specification to validate against.</param>
    public void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (!string.Equals(CountryCode, specification.CountryCode, StringComparison.Ordinal))
        {
            throw new IbanFormatException("The country code does not match the IBAN specification.");
        }

        if (Value.Length != specification.IbanLength || !specification.MatchesBban(Bban.Value))
        {
            throw new IbanFormatException("IBAN does not match the country specification.");
        }
    }

    /// <summary>Returns a specified BBAN component, or an empty string if its position is absent.</summary>
    /// <param name="specification">The country specification defining component positions.</param>
    /// <param name="component">The component to extract.</param>
    public string GetComponent(IbanSpecification specification, BbanComponent component)
    {
        Validate(specification);
        return Bban.GetComponent(specification, component);
    }

    /// <summary>
    /// Determines whether the supplied specification places this IBAN's country in the SEPA zone.
    /// This does not establish that its bank participates in any SEPA scheme.
    /// </summary>
    /// <param name="specification">The matching country specification to validate and query.</param>
    public bool IsInSepaZone(IbanSpecification specification)
    {
        Validate(specification);
        return specification.InSepaZone;
    }

    /// <summary>Determines whether the supplied specification marks this IBAN's country layout as aspirational.</summary>
    /// <param name="specification">The matching country specification to validate and query.</param>
    public bool IsAspirational(IbanSpecification specification)
    {
        Validate(specification);
        return specification.Aspirational;
    }

    /// <summary>Returns the highest-ranked matching bank from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query.</param>
    public Bank? FindBank(IbanSpecification specification, BankRegistry registry)
    {
        Validate(specification);
        return Bban.FindBank(specification, registry);
    }

    /// <summary>Returns the highest-ranked available BIC from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query.</param>
    public string? FindBic(IbanSpecification specification, BankRegistry registry)
    {
        Validate(specification);
        return Bban.FindBic(specification, registry);
    }

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query.</param>
    public IReadOnlyList<string> GetBicCandidates(IbanSpecification specification, BankRegistry registry)
    {
        Validate(specification);
        return Bban.GetBicCandidates(specification, registry);
    }

    /// <summary>Returns BIC or primary-office schemes, or an empty set when participation is unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="bankRegistry">The bank registry used to find the BIC.</param>
    /// <param name="sepaRegistry">The SEPA registry used to look up schemes.</param>
    public IReadOnlySet<SepaScheme> GetSepaSchemes(
        IbanSpecification specification,
        BankRegistry bankRegistry,
        SepaRegistry sepaRegistry)
    {
        Validate(specification);
        return Bban.GetSepaSchemes(specification, bankRegistry, sepaRegistry);
    }

    /// <summary>Determines whether another IBAN has the same normalized value.</summary>
    /// <param name="other">The IBAN to compare, or null.</param>
    public bool Equals(Iban? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Determines whether an object is an IBAN with the same normalized value.</summary>
    /// <param name="obj">The object to compare, or null.</param>
    public override bool Equals(object? obj) => obj is Iban other && Equals(other);

    /// <summary>Returns a hash code based on the normalized value.</summary>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>Determines whether two IBANs have equal normalized values.</summary>
    /// <param name="left">The first IBAN, or null.</param>
    /// <param name="right">The second IBAN, or null.</param>
    public static bool operator ==(Iban? left, Iban? right) => object.Equals(left, right);

    /// <summary>Determines whether two IBANs have different normalized values.</summary>
    /// <param name="left">The first IBAN, or null.</param>
    /// <param name="right">The second IBAN, or null.</param>
    public static bool operator !=(Iban? left, Iban? right) => !object.Equals(left, right);

    /// <summary>Compares normalized IBAN values ordinally; an IBAN sorts after null.</summary>
    /// <param name="other">The IBAN to compare, or null.</param>
    public int CompareTo(Iban? other) =>
        other is null ? 1 : string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Returns the normalized IBAN without formatting spaces.</summary>
    public override string ToString() => Value;

    private static void Validate(string value)
    {
        if (value.Length is < 15 or > 34
            || !CodeNormalization.IsCountryCode(value.AsSpan(0, Math.Min(value.Length, 2)))
            || value.Length < 5
            || !char.IsAsciiDigit(value[2])
            || !char.IsAsciiDigit(value[3])
            || !CodeNormalization.IsAsciiAlphaNumeric(value.AsSpan(4)))
        {
            throw new IbanFormatException("IBAN must contain 15 to 34 ASCII characters with a two-letter country code.");
        }

        if (!IbanCheckDigits.IsValid(value))
        {
            throw new IbanFormatException("IBAN check digits are invalid.");
        }
    }
}

/// <summary>Indicates that an IBAN is invalid or does not match its specification.</summary>
public sealed class IbanFormatException : FormatException
{
    /// <summary>Creates an exception with the specified error message.</summary>
    /// <param name="message">The error message describing the invalid IBAN.</param>
    public IbanFormatException(string message) : base(message)
    {
    }
}
