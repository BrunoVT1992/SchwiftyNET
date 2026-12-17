using System.ComponentModel;
using System.Numerics;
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
    /// <exception cref="IbanFormatException">The IBAN's length, characters, country code format or check digits are invalid.</exception>
    public Iban(string value) : this(ValidateGeneric(value), true)
    {
    }

    // Only for values that are already normalized and validated.
    private Iban(string normalized, bool validated)
    {
        if (!validated)
            throw new ArgumentException("The IBAN has not been internally validated.", nameof(validated));

        Value = normalized;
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

    /// <summary>
    /// Gets the numeric representation used for the ISO 7064 MOD 97-10 check: the BBAN followed by the
    /// country code and check digits, with letters replaced by 10 to 35. The value modulo 97 is 1.
    /// </summary>
    public BigInteger Numeric => NationalChecksumPrimitives.Numerify(Bban.Value + Value[..4]);

    internal override string BbanValue => Bban.Value;

    /// <summary>Parses an IBAN using generic structural and check-digit validation.</summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <exception cref="IbanFormatException">The IBAN's length, characters, country code format or check digits are invalid.</exception>
    public static Iban Parse(string value) => new(value);

    /// <summary>
    /// Parses an IBAN and validates its country and BBAN structure against the supplied specification. The
    /// country, length and BBAN format are checked before the check digits.
    /// </summary>
    /// <param name="value">The IBAN to parse.</param>
    /// <param name="specification">The country specification to validate against.</param>
    /// <exception cref="IbanFormatException">The IBAN is invalid or does not match the specification.</exception>
    public static Iban Parse(string value, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        var normalized = ValidateStructure(value);
        ValidateLayout(normalized, specification);
        ValidateCheckDigits(normalized);
        return new Iban(normalized, true);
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
    /// Creates an IBAN from a BBAN, validates it against the supplied specification and optionally rejects an
    /// invalid national checksum, like schwifty's <c>IBAN.from_bban(validate_bban=True)</c>.
    /// </summary>
    /// <param name="bban">The BBAN from which to construct the IBAN.</param>
    /// <param name="specification">The country specification to validate against.</param>
    /// <param name="validateNationalChecksum">Whether to throw when the national checksum is <see cref="NationalChecksumStatus.Invalid"/>.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    /// <exception cref="IbanFormatException">The IBAN does not match the specification, or the national checksum is invalid.</exception>
    public static Iban FromBban(Bban bban, IbanSpecification specification, bool validateNationalChecksum,
        BankRegistry? bankRegistry = null)
    {
        var iban = FromBban(bban, specification);
        if (validateNationalChecksum)
        {
            iban.ThrowIfInvalidNationalChecksum(specification, bankRegistry);
        }

        return iban;
    }

    /// <summary>
    /// Constructs an IBAN from positioned BBAN components like schwifty's <c>IBAN.generate</c>, then
    /// calculates its ISO 7064 check digits. See <see cref="Bban.FromComponents(IbanSpecification, IReadOnlyDictionary{BbanComponent, string})"/>.
    /// </summary>
    /// <param name="specification">The country specification defining component positions and format.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    public static Iban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components) =>
        FromComponents(specification, components, null);

    /// <summary>
    /// Constructs an IBAN from positioned BBAN components and calculates its ISO 7064 check digits. See
    /// <see cref="Bban.FromComponents(IbanSpecification, IReadOnlyDictionary{BbanComponent, string}, BankRegistry?, bool)"/>
    /// for the national checksum handling.
    /// </summary>
    /// <param name="specification">The country specification defining positions, defaults and format.</param>
    /// <param name="components">Component bodies to copy, normalize and pad; national checksum digits may be overwritten.</param>
    /// <param name="bankRegistry">The registry used to select the highest-ranked bank's national checksum method when repairing, or null to use the built-in registry.</param>
    /// <param name="repairNationalChecksum">Whether to select the bank's method and repair the national check digits so that they are valid.</param>
    public static Iban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components,
        BankRegistry? bankRegistry = null,
        bool repairNationalChecksum = false) =>
        FromBban(Bban.FromComponents(specification, components, bankRegistry, repairNationalChecksum), specification);

    /// <summary>
    /// Constructs an IBAN from components for a country code, using the specification from the supplied or
    /// built-in specification registry. See <see cref="Bban.FromComponents(IbanSpecification, IReadOnlyDictionary{BbanComponent, string}, BankRegistry?, bool)"/>.
    /// </summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    /// <param name="repairNationalChecksum">Whether to select the bank's method and repair the national check digits so that they are valid.</param>
    /// <param name="specifications">The registry supplying the country's specification, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific methods when repairing, or null to use the built-in registry.</param>
    /// <exception cref="KeyNotFoundException">The registry has no specification for the country.</exception>
    public static Iban FromComponents(
        string countryCode,
        IReadOnlyDictionary<BbanComponent, string> components,
        bool repairNationalChecksum = false,
        IbanSpecificationRegistry? specifications = null,
        BankRegistry? bankRegistry = null) =>
        FromComponents(IbanSpecificationRegistry.GetRequiredSpecification(specifications, countryCode),
            components, bankRegistry, repairNationalChecksum);

    /// <summary>
    /// Constructs an IBAN from a country code, bank code, account code and optional branch code, like
    /// schwifty's <c>IBAN.generate</c>. Components shorter than their position are left-padded with zeros.
    /// See <see cref="Bban.FromComponents(IbanSpecification, IReadOnlyDictionary{BbanComponent, string}, BankRegistry?, bool)"/>.
    /// </summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="bankCode">The domestic bank code; a combined bank and branch code is split when no branch code is supplied.</param>
    /// <param name="accountCode">The account code.</param>
    /// <param name="branchCode">The branch code, or an empty string when there is none.</param>
    /// <param name="repairNationalChecksum">Whether to select the bank's method and repair the national check digits so that they are valid.</param>
    /// <param name="specifications">The registry supplying the country's specification, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific methods when repairing, or null to use the built-in registry.</param>
    /// <exception cref="KeyNotFoundException">The registry has no specification for the country.</exception>
    public static Iban FromComponents(
        string countryCode,
        string bankCode,
        string accountCode,
        string branchCode = "",
        bool repairNationalChecksum = false,
        IbanSpecificationRegistry? specifications = null,
        BankRegistry? bankRegistry = null) =>
        FromComponents(countryCode, Bban.CreateComponents(bankCode, accountCode, branchCode),
            repairNationalChecksum, specifications, bankRegistry);

    /// <summary>
    /// Generates an IBAN for a country code using the built-in registries. This does not establish that an
    /// account exists.
    /// </summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="random">The random source used to select banks, lengths and characters.</param>
    /// <exception cref="KeyNotFoundException">The built-in registry has no specification for the country.</exception>
    public static Iban GenerateRandom(string countryCode, Random random) =>
        GenerateRandom(countryCode, random, out _);

    /// <summary>Generates a constrained IBAN for a country code with an explicit national verification outcome.</summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="random">The caller-supplied random source; reproducibility requires the same registry and runtime.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints; empty values are omitted and separate checksum digits are recalculated when supported.</param>
    /// <param name="useRegistry">Whether to select an active bank when the lookup components are not all constrained.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    /// <param name="specifications">The registry supplying the country's specification, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry used for bank selection and checksum lookup, or null to use the built-in registry.</param>
    /// <exception cref="KeyNotFoundException">The registry has no specification for the country.</exception>
    public static Iban GenerateRandom(string countryCode, Random random, out NationalChecksumStatus checksumStatus,
        IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200,
        IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null) =>
        GenerateRandom(IbanSpecificationRegistry.GetRequiredSpecification(specifications, countryCode), random,
            bankRegistry, out checksumStatus, components, useRegistry, maxAttempts);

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
    /// <exception cref="IbanFormatException">The country, length or BBAN format does not match the specification.</exception>
    public override void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ValidateLayout(Value, specification);
    }

    /// <summary>Explicitly validates the BBAN's national checksum, reporting unavailable methods without accepting them as verified.</summary>
    /// <param name="specification">The matching country specification and component positions.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    public NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)
    {
        Validate(specification);
        return NationalChecksum.Validate(Bban, specification, bankRegistry);
    }

    /// <summary>
    /// Throws when the BBAN's national checksum is <see cref="NationalChecksumStatus.Invalid"/>, like schwifty's
    /// <c>validate(validate_bban=True)</c>. Checksums that cannot be verified are accepted; use
    /// <see cref="ValidateNationalChecksum"/> to find out whether a checksum was verified.
    /// </summary>
    /// <param name="specification">The matching country specification and component positions.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    /// <exception cref="IbanFormatException">The IBAN does not match the specification, or its national checksum is invalid.</exception>
    public void ThrowIfInvalidNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null)
    {
        if (ValidateNationalChecksum(specification, bankRegistry) == NationalChecksumStatus.Invalid)
        {
            throw new IbanFormatException($"Invalid national checksum for {CountryCode}.");
        }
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
    public override Bic? FindBic(IbanSpecification specification, BankRegistry? registry = null)
    {
        Validate(specification);
        return Bban.FindBic(specification, registry);
    }

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <remarks>Mappings do not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override IReadOnlyList<Bic> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null)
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

    private static string ValidateGeneric(string value)
    {
        var normalized = ValidateStructure(value);
        ValidateCheckDigits(normalized);
        return normalized;
    }

    private static string ValidateStructure(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var normalized = value.NormalizeCode();
        if (normalized.Length < 4)
        {
            throw new IbanFormatException($"Invalid IBAN length {normalized.Length}; an IBAN has 15 to 34 characters.");
        }

        if (!CountryCode.IsWellFormed(normalized.AsSpan(0, 2)))
        {
            throw new IbanFormatException("Invalid IBAN country code; the first two characters must be ASCII letters.");
        }

        if (!char.IsAsciiDigit(normalized[2]) || !char.IsAsciiDigit(normalized[3]))
        {
            throw new IbanFormatException("Invalid IBAN check digits; the third and fourth characters must be ASCII digits.");
        }

        if (!normalized.AsSpan(4).IsAsciiAlphaNumeric())
        {
            throw new IbanFormatException("Invalid IBAN characters; the BBAN may only contain ASCII letters and digits.");
        }

        if (normalized.Length is < 15 or > 34)
        {
            throw new IbanFormatException($"Invalid IBAN length {normalized.Length}; an IBAN has 15 to 34 characters.");
        }

        return normalized;
    }

    private static void ValidateCheckDigits(string normalized)
    {
        if (!IbanCheckDigits.IsValid(normalized))
        {
            throw new IbanFormatException($"Invalid IBAN check digits {normalized.Substring(2, 2)}.");
        }
    }

    private static void ValidateLayout(string normalized, IbanSpecification specification)
    {
        var country = normalized[..2];
        if (!string.Equals(country, specification.CountryCode.Value, StringComparison.Ordinal))
        {
            throw new IbanFormatException(
                $"IBAN country code {country} does not match the {specification.CountryCode} specification.");
        }

        if (normalized.Length != specification.IbanLength)
        {
            throw new IbanFormatException(
                $"Invalid IBAN length {normalized.Length} for {country}; expected {specification.IbanLength}.");
        }

        if (!specification.MatchesBban(normalized[4..]))
        {
            throw new IbanFormatException($"IBAN does not match the BBAN format {specification.BbanFormat} of {country}.");
        }
    }

    internal static Iban ParseWithRegistry(string value, IbanSpecificationRegistry registry)
    {
        var normalized = ValidateStructure(value);
        var specification = registry.GetSpecification(normalized[..2])
            ?? throw new IbanFormatException($"Unknown IBAN country code {normalized[..2]}.");
        ValidateLayout(normalized, specification);
        ValidateCheckDigits(normalized);
        return new Iban(normalized, true);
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
