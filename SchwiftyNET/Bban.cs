using SchwiftyNET.Extensions;

namespace SchwiftyNET;

/// <summary>
/// A normalized BBAN. Supply an <see cref="IbanSpecification"/> to validate
/// the country-specific structure; parsing does not automatically verify national checksums.
/// </summary>
public sealed class Bban : AccountNumber, IEquatable<Bban>, IComparable<Bban>
{
    /// <summary>Creates a BBAN after normalizing and checking its basic structure.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code.</param>
    /// <param name="value">The BBAN to normalize and validate.</param>
    public Bban(string countryCode, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(countryCode);
        ArgumentException.ThrowIfNullOrEmpty(value);

        var normalizedCountryCode = countryCode.NormalizeCode();
        Value = value.NormalizeCode();
        if (!global::SchwiftyNET.CountryCode.IsWellFormed(normalizedCountryCode))
        {
            throw new BbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (Value.Length == 0 || !Value.AsSpan().IsAsciiAlphaNumeric())
        {
            throw new BbanFormatException("BBAN must contain only ASCII letters and digits.");
        }

        CountryCode = new CountryCode(normalizedCountryCode);
    }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public override CountryCode CountryCode { get; }

    /// <summary>Gets the normalized BBAN without formatting spaces.</summary>
    public override string Value { get; }

    /// <summary>Parses a BBAN using basic country-code and character validation.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code.</param>
    /// <param name="value">The BBAN to parse.</param>
    public static Bban Parse(string countryCode, string value) => new(countryCode, value);

    /// <summary>Parses a BBAN and validates its country and structure against the supplied specification.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code.</param>
    /// <param name="value">The BBAN to parse.</param>
    /// <param name="specification">The country specification to validate against.</param>
    public static Bban Parse(string countryCode, string value, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        var bban = new Bban(countryCode, value);
        bban.Validate(specification);
        return bban;
    }

    /// <summary>
    /// Constructs a BBAN from components using nonoverlapping positions in the supplied specification.
    /// Missing components and unused positions are filled with zeros. Empty values without a position
    /// are ignored; nonempty values without a position are rejected. The built-in bank registry is
    /// used to apply defaults and national checksums.
    /// </summary>
    /// <param name="specification">The country specification defining component positions and format.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    public static Bban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components) =>
        FromComponents(specification, components, BankRegistry.Default);

    /// <summary>
    /// Constructs a BBAN using country defaults and the highest-ranked bank's national checksum method.
    /// Normalizes and pads components, repairs embedded digits and replaces supplied national checksum
    /// digits. Unsupported methods, unknown German banks and unsolvable bodies throw explicitly.
    /// Countries without a national checksum requirement are constructed without claiming verification.
    /// </summary>
    /// <param name="specification">The country specification defining positions, defaults and format.</param>
    /// <param name="components">Component bodies to copy, normalize and left-pad; checksum digits may be overwritten.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific methods, or null to use the built-in registry.</param>
    public static Bban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components,
        BankRegistry? bankRegistry = null) =>
        Tools.BbanConstruction.Create(specification, components, bankRegistry ?? BankRegistry.Default);

    /// <summary>
    /// Generates a BBAN using the built-in bank registry and a supplied random source and country
    /// specification. This does not establish that an account exists.
    /// </summary>
    /// <param name="specification">The country specification defining the BBAN format.</param>
    /// <param name="random">The random source used to select lengths and characters.</param>
    public static Bban GenerateRandom(IbanSpecification specification, Random random) =>
        GenerateRandom(specification, random, BankRegistry.Default, out _);

    /// <summary>
    /// Generates a constrained BBAN, optionally selecting an active bank and repairing unpinned national
    /// digits. Unavailable verification is reported explicitly; generation does not establish account existence.
    /// </summary>
    /// <param name="specification">The country specification defining the format, positions and defaults.</param>
    /// <param name="random">The caller-supplied random source; reproducibility requires the same registry and runtime.</param>
    /// <param name="bankRegistry">The registry used for active-bank selection and ranked checksum-method lookup, or null to use the built-in registry.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints; empty values are omitted and separate checksum digits are recalculated when supported.</param>
    /// <param name="useRegistry">Whether to select an active bank when the lookup components are not all constrained; explicit lookup keys are always resolved.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Bban GenerateRandom(IbanSpecification specification, Random random, BankRegistry? bankRegistry,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200) =>
        Tools.BbanGeneration.Create(specification, random, bankRegistry ?? BankRegistry.Default, out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Generates a constrained BBAN with the built-in registry unless another registry is supplied.</summary>
    /// <param name="specification">The country specification defining the format, positions and defaults.</param>
    /// <param name="random">The caller-supplied random source; reproducibility requires the same registry and runtime.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints; empty values are omitted and separate checksum digits are recalculated when supported.</param>
    /// <param name="useRegistry">Whether to select an active bank when the lookup components are not all constrained; explicit lookup keys are always resolved.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    /// <param name="bankRegistry">The registry used for bank selection and checksum lookup, or null to use the built-in registry.</param>
    public static Bban GenerateRandom(IbanSpecification specification, Random random,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200, BankRegistry? bankRegistry = null) =>
        GenerateRandom(specification, random, bankRegistry, out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Chooses a country from the bank registry and generates a constrained BBAN with an explicit national verification outcome.</summary>
    /// <param name="random">The caller-supplied source for country, bank and body selection.</param>
    /// <param name="specifications">The registry supplying the selected country's format, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry defining eligible countries and bank records, or null to use the built-in registry.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="components">Optional component constraints applied to the selected country.</param>
    /// <param name="useRegistry">Whether to select an active bank after choosing the country.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Bban GenerateRandom(Random random, IbanSpecificationRegistry? specifications, BankRegistry? bankRegistry,
        out NationalChecksumStatus checksumStatus, IReadOnlyDictionary<BbanComponent, string>? components = null,
        bool useRegistry = true, int maxAttempts = 200) =>
        GenerateRandom(Tools.BbanGeneration.ChooseSpecification(random, specifications ?? IbanSpecificationRegistry.Default,
                bankRegistry ?? BankRegistry.Default, maxAttempts),
            random, bankRegistry ?? BankRegistry.Default, out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Chooses a country from the built-in bank registry and generates a constrained BBAN.</summary>
    /// <param name="random">The caller-supplied source for country, bank and body selection.</param>
    /// <param name="checksumStatus">Receives the national verification outcome; unavailable outcomes are not verified.</param>
    /// <param name="specifications">The registry supplying country formats, or null to use the built-in registry.</param>
    /// <param name="bankRegistry">The registry defining eligible countries and bank records, or null to use the built-in registry.</param>
    /// <param name="components">Optional component constraints applied to the selected country.</param>
    /// <param name="useRegistry">Whether to select an active bank after choosing the country.</param>
    /// <param name="maxAttempts">The positive maximum number of candidate bodies before generation throws.</param>
    public static Bban GenerateRandom(Random random, out NationalChecksumStatus checksumStatus,
        IbanSpecificationRegistry? specifications = null, BankRegistry? bankRegistry = null,
        IReadOnlyDictionary<BbanComponent, string>? components = null, bool useRegistry = true, int maxAttempts = 200) =>
        GenerateRandom(random, specifications ?? IbanSpecificationRegistry.Default, bankRegistry ?? BankRegistry.Default,
            out checksumStatus, components, useRegistry, maxAttempts);

    /// <summary>Attempts to parse a BBAN using basic country-code and character validation.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code, or null.</param>
    /// <param name="value">The BBAN to parse, or null.</param>
    /// <param name="bban">Receives the parsed BBAN, or null if parsing fails.</param>
    public static bool TryParse(string? countryCode, string? value, out Bban? bban)
    {
        bban = null;
        if (string.IsNullOrEmpty(countryCode) || string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            bban = new Bban(countryCode, value);
            return true;
        }
        catch (BbanFormatException)
        {
            return false;
        }
    }

    /// <summary>Attempts to parse a BBAN and validate it against the supplied specification.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code, or null.</param>
    /// <param name="value">The BBAN to parse, or null.</param>
    /// <param name="specification">The country specification to validate against.</param>
    /// <param name="bban">Receives the parsed BBAN, or null if parsing fails.</param>
    public static bool TryParse(
        string? countryCode,
        string? value,
        IbanSpecification specification,
        out Bban? bban)
    {
        ArgumentNullException.ThrowIfNull(specification);
        bban = null;
        if (string.IsNullOrEmpty(countryCode) || string.IsNullOrEmpty(value))
        {
            return false;
        }

        try
        {
            bban = Parse(countryCode, value, specification);
            return true;
        }
        catch (BbanFormatException)
        {
            return false;
        }
    }

    /// <summary>Validates the BBAN's country and structure against the supplied specification.</summary>
    /// <param name="specification">The country specification to validate against.</param>
    public override void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (CountryCode != specification.CountryCode)
        {
            throw new BbanFormatException("The country code does not match the BBAN specification.");
        }

        if (!specification.MatchesBban(Value))
        {
            throw new BbanFormatException("BBAN does not match the country specification.");
        }
    }

    /// <summary>Explicitly validates the national checksum, reporting unavailable methods without accepting them as verified.</summary>
    /// <param name="specification">The matching country specification and component positions.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific checksum methods, or null to use the built-in registry.</param>
    public NationalChecksumStatus ValidateNationalChecksum(IbanSpecification specification, BankRegistry? bankRegistry = null) =>
        Tools.NationalChecksum.Validate(this, specification, bankRegistry);

    /// <summary>Returns a specified BBAN component, or an empty string if its position is absent.</summary>
    /// <param name="specification">The country specification defining component positions.</param>
    /// <param name="component">The component to extract.</param>
    public override string GetComponent(IbanSpecification specification, BbanComponent component)
    {
        Validate(specification);
        if (!Enum.IsDefined(component))
        {
            throw new ArgumentOutOfRangeException(nameof(component));
        }

        return specification.Positions.TryGetValue(component, out var range)
            ? Value.Substring(range.Start, range.Length)
            : string.Empty;
    }

    /// <summary>Returns the highest-ranked matching bank from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override Bank? FindBank(IbanSpecification specification, BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        return registry.FindBank(CountryCode.Value, GetBankLookupKey(specification));
    }

    /// <summary>Returns the highest-ranked available BIC from the supplied registry, or null if unknown.</summary>
    /// <remarks>A mapping does not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override string? FindBic(IbanSpecification specification, BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        return registry.FindBic(CountryCode.Value, GetBankLookupKey(specification));
    }

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <remarks>Mappings do not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public override IReadOnlyList<string> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        var banks = registry.GetBanksByCode(CountryCode.Value, GetBankLookupKey(specification));
        return BankRegistry.GetBicCandidatesForBanks(banks);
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
        bankRegistry ??= BankRegistry.Default;
        sepaRegistry ??= SepaRegistry.Default;
        var bic = FindBic(specification, bankRegistry);
        return sepaRegistry.GetSchemesOrEmpty(bic);
    }

    private string GetBankLookupKey(IbanSpecification specification)
    {
        Validate(specification);
        return Tools.BbanConstruction.GetBankLookupKey(specification, Value);
    }

    /// <summary>Determines whether another BBAN has the same normalized country and value.</summary>
    /// <param name="other">The BBAN to compare, or null.</param>
    public bool Equals(Bban? other) =>
        other is not null
        && CountryCode == other.CountryCode
        && string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Determines whether an object is a BBAN with the same normalized country and value.</summary>
    /// <param name="obj">The object to compare, or null.</param>
    public override bool Equals(object? obj) => obj is Bban other && Equals(other);

    /// <summary>Returns a hash code based on the normalized country and value.</summary>
    public override int GetHashCode() => HashCode.Combine(CountryCode, Value);

    /// <summary>Determines whether two BBANs have equal normalized countries and values.</summary>
    /// <param name="left">The first BBAN, or null.</param>
    /// <param name="right">The second BBAN, or null.</param>
    public static bool operator ==(Bban? left, Bban? right) => object.Equals(left, right);

    /// <summary>Determines whether two BBANs have different normalized countries or values.</summary>
    /// <param name="left">The first BBAN, or null.</param>
    /// <param name="right">The second BBAN, or null.</param>
    public static bool operator !=(Bban? left, Bban? right) => !object.Equals(left, right);

    /// <summary>Compares country and BBAN values ordinally; a BBAN sorts after null.</summary>
    /// <param name="other">The BBAN to compare, or null.</param>
    public int CompareTo(Bban? other)
    {
        if (other is null)
        {
            return 1;
        }

        var countryComparison = string.Compare(CountryCode.Value, other.CountryCode.Value, StringComparison.Ordinal);
        return countryComparison != 0
            ? countryComparison
            : string.Compare(Value, other.Value, StringComparison.Ordinal);
    }
}

/// <summary>Indicates that a BBAN has an invalid structure or does not match its specification.</summary>
public sealed class BbanFormatException : FormatException
{
    /// <summary>Creates an exception with the specified error message.</summary>
    /// <param name="message">The error message describing the invalid BBAN.</param>
    public BbanFormatException(string message) : base(message)
    {
    }
}
