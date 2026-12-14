using System.ComponentModel;
using SchwiftyNET.Extensions;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// An IBAN validated for generic structure and check digits. Supply an
/// <see cref="IbanSpecification"/> to additionally validate its country-specific format.
/// Parsing does not automatically verify national BBAN checksums.
/// </summary>
[TypeConverter(typeof(IbanTypeConverter))]
public sealed class Iban : AccountNumber, IEquatable<Iban>, IComparable<Iban>
{
    /// <summary>Creates an IBAN after normalizing and validating its generic structure and check digits.</summary>
    /// <param name="value">The IBAN to normalize and validate.</param>
    public Iban(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = value.NormalizeCode();
        Validate(Value);
        CountryCode = new CountryCode(Value[..2]);
        ChecksumDigits = Value.Substring(2, 2);
        Bban = new Bban(CountryCode.Value, Value[4..]);
    }

    /// <summary>Gets the normalized IBAN without formatting spaces.</summary>
    public override string Value { get; }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public override CountryCode CountryCode { get; }

    /// <summary>Gets the two ISO 7064 check digits.</summary>
    public string ChecksumDigits { get; }

    /// <summary>Gets the BBAN portion associated with the IBAN's country.</summary>
    public Bban Bban { get; }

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

        var country = countryCode.NormalizeCode();
        if (!global::SchwiftyNET.CountryCode.IsWellFormed(country))
        {
            throw new IbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (!string.Equals(country, bban.CountryCode.Value, StringComparison.Ordinal))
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

        var iban = FromBban(specification.CountryCode.Value, bban);
        iban.Validate(specification);
        return iban;
    }

    /// <summary>
    /// Constructs an IBAN from positioned BBAN components using the built-in bank registry to apply
    /// defaults and national checksums, then calculates its ISO 7064 check digits.
    /// </summary>
    /// <param name="specification">The country specification defining component positions and format.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    public static Iban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components) =>
        FromComponents(specification, components, BankRegistry.Default);

    /// <summary>
    /// Constructs an IBAN with country defaults, repaired embedded national digits and calculated national
    /// and ISO 7064 check digits. Unsupported methods and unsolvable bodies throw explicitly.
    /// </summary>
    /// <param name="specification">The country specification defining positions, defaults and format.</param>
    /// <param name="components">Component bodies to copy, normalize and pad; national checksum digits may be overwritten.</param>
    /// <param name="bankRegistry">The registry used to select the highest-ranked bank's national checksum method, or null to use the built-in registry.</param>
    public static Iban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components,
        BankRegistry? bankRegistry = null) =>
        FromBban(Bban.FromComponents(specification, components, bankRegistry), specification);

    /// <summary>
    /// Generates an IBAN using the built-in bank registry and a supplied random source and country
    /// specification. This does not establish that an account exists.
    /// </summary>
    /// <param name="specification">The country specification defining the BBAN format.</param>
    /// <param name="random">The random source used to select lengths and characters.</param>
    public static Iban GenerateRandom(IbanSpecification specification, Random random) =>
        GenerateRandom(specification, random, out _);

    /// <summary>Generates an IBAN from constrained random BBAN components and explicitly reports national verification availability.</summary>
    /// <param name="specification">The country specification defining the format, positions and defaults.</param>
    /// <param name="random">The caller-supplied random source; reproducibility requires the same registry and runtime.</param>
    /// <param name="bankRegistry">The registry used for active-bank selection and ranked checksum-method lookup, or null to use the built-in registry.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints; empty values are omitted and separate checksum digits are recalculated when supported.</param>
    /// <param name="useRegistry">Whether to select an active bank when the lookup components are not all constrained.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Iban GenerateRandom(IbanSpecification specification, Random random, BankRegistry? bankRegistry,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200) =>
        FromBban(Bban.GenerateRandom(specification, random, bankRegistry, out checksumStatus, components, useRegistry, maxAttempts), specification);

    /// <summary>Generates a constrained IBAN with the built-in registry unless another registry is supplied.</summary>
    /// <param name="specification">The country specification defining the format, positions and defaults.</param>
    /// <param name="random">The caller-supplied random source; reproducibility requires the same registry and runtime.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints; empty values are omitted and separate checksum digits are recalculated when supported.</param>
    /// <param name="useRegistry">Whether to select an active bank when the lookup components are not all constrained.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    /// <param name="bankRegistry">The registry used for bank selection and checksum lookup, or null to use the built-in registry.</param>
    public static Iban GenerateRandom(IbanSpecification specification, Random random,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200, BankRegistry? bankRegistry = null) =>
        GenerateRandom(specification, random, bankRegistry, out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Chooses a country from the bank registry and generates a constrained IBAN with an explicit national verification outcome.</summary>
    /// <param name="random">The caller-supplied source for country, bank and body selection.</param>
    /// <param name="specifications">The registry supplying the selected country's format, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry defining eligible countries and bank records, or null to use the built-in registry.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints applied to the selected country.</param>
    /// <param name="useRegistry">Whether to select an active bank after choosing the country.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Iban GenerateRandom(Random random, IbanSpecificationRegistry? specifications, BankRegistry? bankRegistry,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200) =>
        GenerateRandom(Tools.BbanGeneration.ChooseSpecification(random, specifications ?? IbanSpecificationRegistry.Default,
                bankRegistry ?? BankRegistry.Default, maxAttempts),
            random, bankRegistry ?? BankRegistry.Default, out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Chooses a country from the built-in bank registry and generates a constrained IBAN.</summary>
    /// <param name="random">The caller-supplied source for country, bank and body selection.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="specifications">The registry supplying country formats, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry defining eligible countries and bank records, or null to use the built-in registry.</param>
    /// <param name="components">Optional component constraints applied to the selected country.</param>
    /// <param name="useRegistry">Whether to select an active bank after choosing the country.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Iban GenerateRandom(Random random, out NationalChecksumStatus checksumStatus,
        IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null,
        IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200) =>
        GenerateRandom(random, specifications ?? IbanSpecificationRegistry.Default, bankRegistry ?? BankRegistry.Default,
            out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Validates the IBAN's country and BBAN structure against the supplied specification.</summary>
    /// <param name="specification">The country specification to validate against.</param>
    public override void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (CountryCode != specification.CountryCode)
        {
            throw new IbanFormatException("The country code does not match the IBAN specification.");
        }

        if (Value.Length != specification.IbanLength || !specification.MatchesBban(Bban.Value))
        {
            throw new IbanFormatException("IBAN does not match the country specification.");
        }
    }

    /// <summary>Explicitly validates the BBAN's national checksum, reporting unavailable methods without accepting them as verified.</summary>
    /// <param name="specification">The matching country specification and component positions.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    public NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)
    {
        Validate(specification);
        return NationalChecksum.Validate(Bban, specification, bankRegistry);
    }

    /// <summary>Returns a specified BBAN component, or an empty string if its position is absent.</summary>
    /// <param name="specification">The country specification defining component positions.</param>
    /// <param name="component">The component to extract.</param>
    public override string GetComponent(IbanSpecification specification, BbanComponent component)
    {
        Validate(specification);
        return Bban.GetComponent(specification, component);
    }

    /// <summary>Returns the highest-ranked matching bank from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override Bank? FindBank(IbanSpecification specification, BankRegistry? registry = null)
    {
        Validate(specification);
        return Bban.FindBank(specification, registry);
    }

    /// <summary>Returns the highest-ranked available BIC from the supplied registry, or null if unknown.</summary>
    /// <remarks>A mapping does not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override string? FindBic(IbanSpecification specification, BankRegistry? registry = null)
    {
        Validate(specification);
        return Bban.FindBic(specification, registry);
    }

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <remarks>Mappings do not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override IReadOnlyList<string> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null)
    {
        Validate(specification);
        return Bban.GetBicCandidates(specification, registry);
    }

    /// <summary>Returns BIC or primary-office schemes, or an empty set when participation is unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="bankRegistry">The bank registry used to find the BIC, or null to use the built-in registry.</param>
    /// <param name="sepaRegistry">The SEPA registry used to look up schemes, or null to use the built-in registry.</param>
    public override IReadOnlySet<SepaScheme> GetSepaSchemes(
        IbanSpecification specification,
        BankRegistry? bankRegistry = null,
        SepaRegistry? sepaRegistry = null)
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

    private static void Validate(string value)
    {
        if (value.Length is < 15 or > 34
            || !global::SchwiftyNET.CountryCode.IsWellFormed(value.AsSpan(0, Math.Min(value.Length, 2)))
            || value.Length < 5
            || !char.IsAsciiDigit(value[2])
            || !char.IsAsciiDigit(value[3])
            || !value.AsSpan(4).IsAsciiAlphaNumeric())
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
