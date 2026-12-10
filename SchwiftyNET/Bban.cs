using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// A normalized BBAN. Supply an <see cref="IbanSpecification"/> to validate
/// the country-specific structure; national checksums are not yet verified.
/// </summary>
public sealed class Bban : IEquatable<Bban>, IComparable<Bban>
{
    /// <summary>Creates a BBAN after normalizing and checking its basic structure.</summary>
    /// <param name="countryCode">The BBAN's two-letter country code.</param>
    /// <param name="value">The BBAN to normalize and validate.</param>
    public Bban(string countryCode, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(countryCode);
        ArgumentException.ThrowIfNullOrEmpty(value);

        CountryCode = CodeNormalization.Normalize(countryCode);
        Value = CodeNormalization.Normalize(value);
        if (!CodeNormalization.IsCountryCode(CountryCode))
        {
            throw new BbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (Value.Length == 0 || !CodeNormalization.IsAsciiAlphaNumeric(Value))
        {
            throw new BbanFormatException("BBAN must contain only ASCII letters and digits.");
        }
    }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public string CountryCode { get; }

    /// <summary>Gets the normalized BBAN without formatting spaces.</summary>
    public string Value { get; }

    /// <summary>Gets the number of characters in the normalized BBAN.</summary>
    public int Length => Value.Length;

    /// <summary>Gets the BBAN grouped into blocks of four characters.</summary>
    public string Formatted => CodeFormatting.Group(Value);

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
    /// are ignored; nonempty values without a position are rejected. National checksums are neither
    /// calculated nor validated; supply checksum digits explicitly when required.
    /// </summary>
    /// <param name="specification">The country specification defining component positions and format.</param>
    /// <param name="components">Component values to normalize and left-pad with zeros.</param>
    public static Bban FromComponents(
        IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(components);

        var occupied = new bool[specification.BbanLength];
        var hasPosition = false;
        foreach (var range in specification.Positions.Values)
        {
            for (var index = range.Start; index < range.End; index++)
            {
                if (occupied[index])
                {
                    throw new NotSupportedException("BBAN construction does not support overlapping component positions.");
                }

                occupied[index] = true;
                hasPosition = true;
            }
        }

        if (!hasPosition)
        {
            throw new NotSupportedException("BBAN construction requires component positions.");
        }

        var values = new Dictionary<BbanComponent, string>();
        foreach (var (component, value) in components)
        {
            if (!Enum.IsDefined(component))
            {
                throw new ArgumentOutOfRangeException(nameof(components), "An unknown component was supplied.");
            }

            if (value is null)
            {
                throw new ArgumentException("Component values cannot be null.", nameof(components));
            }

            var normalized = CodeNormalization.Normalize(value);
            if (!specification.Positions.TryGetValue(component, out var range) || range.Length == 0)
            {
                if (normalized.Length != 0)
                {
                    throw new ArgumentException("A supplied component has no position in the specification.", nameof(components));
                }

                continue;
            }

            values.Add(component, normalized);
        }

        if (specification.Positions.TryGetValue(BbanComponent.BankCode, out var bankRange)
            && specification.Positions.TryGetValue(BbanComponent.BranchCode, out var branchRange)
            && branchRange.Length > 0
            && values.TryGetValue(BbanComponent.BankCode, out var bankCode)
            && (!values.TryGetValue(BbanComponent.BranchCode, out var branchCode) || branchCode.Length == 0)
            && bankCode.Length == bankRange.Length + branchRange.Length)
        {
            values[BbanComponent.BankCode] = bankCode[..bankRange.Length];
            values[BbanComponent.BranchCode] = bankCode[bankRange.Length..];
        }

        var result = new string('0', specification.BbanLength).ToCharArray();
        foreach (var (component, value) in values)
        {
            var range = specification.Positions[component];
            if (value.Length > range.Length)
            {
                throw new ArgumentException($"Component {component} exceeds its maximum length of {range.Length}.", nameof(components));
            }

            value.AsSpan().CopyTo(result.AsSpan(range.End - value.Length));
        }

        return Parse(specification.CountryCode, new string(result), specification);
    }

    /// <summary>
    /// Generates a structurally valid BBAN using a supplied random source and country specification.
    /// This does not select a bank, calculate or validate national checksums, or establish that an account exists.
    /// </summary>
    /// <param name="specification">The country specification defining the BBAN format.</param>
    /// <param name="random">The random source used to select lengths and characters.</param>
    public static Bban GenerateRandom(IbanSpecification specification, Random random)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(random);
        return Parse(specification.CountryCode, specification.GenerateBban(random), specification);
    }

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
    public void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (!string.Equals(CountryCode, specification.CountryCode, StringComparison.Ordinal))
        {
            throw new BbanFormatException("The country code does not match the BBAN specification.");
        }

        if (!specification.MatchesBban(Value))
        {
            throw new BbanFormatException("BBAN does not match the country specification.");
        }
    }

    /// <summary>Returns a specified BBAN component, or an empty string if its position is absent.</summary>
    /// <param name="specification">The country specification defining component positions.</param>
    /// <param name="component">The component to extract.</param>
    public string GetComponent(IbanSpecification specification, BbanComponent component)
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
    /// <param name="registry">The bank registry to query.</param>
    public Bank? FindBank(IbanSpecification specification, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.FindBank(CountryCode, GetBankLookupKey(specification));
    }

    /// <summary>Returns the highest-ranked available BIC from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query.</param>
    public string? FindBic(IbanSpecification specification, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.FindBic(CountryCode, GetBankLookupKey(specification));
    }

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query.</param>
    public IReadOnlyList<string> GetBicCandidates(IbanSpecification specification, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var banks = registry.GetBanksByCode(CountryCode, GetBankLookupKey(specification));
        return BankRegistry.GetBicCandidatesForBanks(banks);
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
        ArgumentNullException.ThrowIfNull(bankRegistry);
        ArgumentNullException.ThrowIfNull(sepaRegistry);
        var bic = FindBic(specification, bankRegistry);
        return sepaRegistry.GetSchemesOrEmpty(bic);
    }

    private string GetBankLookupKey(IbanSpecification specification)
    {
        Validate(specification);
        var components = specification.BicLookupComponents.Count == 0
            ? [BbanComponent.BankCode]
            : specification.BicLookupComponents;
        return string.Concat(components.Select(component => GetComponent(specification, component)));
    }

    /// <summary>Determines whether another BBAN has the same normalized country and value.</summary>
    /// <param name="other">The BBAN to compare, or null.</param>
    public bool Equals(Bban? other) =>
        other is not null
        && string.Equals(CountryCode, other.CountryCode, StringComparison.Ordinal)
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

        var countryComparison = string.Compare(CountryCode, other.CountryCode, StringComparison.Ordinal);
        return countryComparison != 0
            ? countryComparison
            : string.Compare(Value, other.Value, StringComparison.Ordinal);
    }

    /// <summary>Returns the normalized BBAN without formatting spaces.</summary>
    public override string ToString() => Value;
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
