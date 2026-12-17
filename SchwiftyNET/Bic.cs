using System.ComponentModel;
using SchwiftyNET.Extensions;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// A normalized BIC whose structure (ISO 9362) and country are validated, like schwifty's <c>BIC</c>. The
/// country must be in the built-in ISO country snapshot or be XK (Kosovo). An optional check enforces the
/// SWIFT alphabetic party prefix; reachability is not established.
/// </summary>
[TypeConverter(typeof(BicTypeConverter))]
public sealed class Bic : IEquatable<Bic>, IComparable<Bic>
{
    /// <summary>Creates a BIC after normalizing and validating its structure and country.</summary>
    /// <param name="value">The BIC to normalize and validate.</param>
    /// <exception cref="FormatException">The length, structure or country is invalid.</exception>
    public Bic(string value) : this(value, false)
    {
    }

    /// <summary>Creates a BIC after validating its structure and country, optionally requiring an alphabetic SWIFT party prefix.</summary>
    /// <param name="value">The BIC to normalize and validate.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <exception cref="FormatException">The length, structure, country or requested SWIFT party prefix is invalid.</exception>
    public Bic(string value, bool enforceSwiftStructure) : this(value, enforceSwiftStructure, true)
    {
    }

    private Bic(string value, bool enforceSwiftStructure, bool validateCountry)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = value.NormalizeCode();
        CanonicalValue = BicCode.Canonicalize(Value);
        CountryCode = GetCountryCode(Value);
        if (enforceSwiftStructure)
        {
            ValidateSwiftPrefix();
        }

        if (validateCountry)
        {
            ValidateIsoCountry();
        }
    }

    // Registry data is caller-supplied, so only its structure is checked; fictitious countries stay usable.
    internal static Bic FromRegistry(string value) => new(value, false, false);

    /// <summary>Gets the normalized BIC, retaining an explicit primary-office suffix if present.</summary>
    public string Value { get; }

    /// <summary>Gets the normalized BIC with an explicit primary-office XXX suffix removed.</summary>
    public string CanonicalValue { get; }

    /// <summary>Gets the BIC with an explicit primary-office XXX suffix removed, like schwifty's <c>BIC.canonical</c>.</summary>
    public Bic Canonical => CanonicalValue.Length == Value.Length ? this : FromRegistry(CanonicalValue);

    /// <summary>Gets the four-character business party prefix.</summary>
    public string BankCode => Value[..4];

    /// <summary>Gets the two-letter country code.</summary>
    public CountryCode CountryCode { get; }

    /// <summary>Gets the two-character location code.</summary>
    public string LocationCode => Value.Substring(6, 2);

    /// <summary>Gets the category indicated by the second location-code character.</summary>
    public BicType Type => Value[7] switch
    {
        '0' => BicType.Testing,
        '1' => BicType.Passive,
        '2' => BicType.ReverseBilling,
        _ => BicType.Default
    };

    /// <summary>Gets the three-character branch code, or an empty string when it is absent.</summary>
    public string BranchCode => Value[8..];

    /// <summary>Gets the number of characters in the normalized BIC.</summary>
    public int Length => Value.Length;

    /// <summary>Gets the BIC with spaces separating its components.</summary>
    public string Formatted => Value.Length == 8
        ? $"{BankCode} {CountryCode} {LocationCode}"
        : $"{BankCode} {CountryCode} {LocationCode} {BranchCode}";

    /// <summary>Parses a BIC and validates its structure and country.</summary>
    /// <param name="value">The BIC to parse.</param>
    /// <exception cref="FormatException">The length, structure or country is invalid.</exception>
    public static Bic Parse(string value) => new(value);

    /// <summary>Parses a BIC, validating its structure and country and optionally requiring an alphabetic SWIFT party prefix.</summary>
    /// <param name="value">The BIC to parse.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <exception cref="FormatException">The length, structure, country or requested SWIFT party prefix is invalid.</exception>
    public static Bic Parse(string value, bool enforceSwiftStructure) => new(value, enforceSwiftStructure);

    /// <summary>Same as <see cref="Parse(string, bool)"/>, which also validates the country.</summary>
    /// <param name="value">The BIC to parse.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <exception cref="FormatException">The length, structure, country or requested SWIFT party prefix is invalid.</exception>
    public static Bic ParseWithIsoCountry(string value, bool enforceSwiftStructure = false) =>
        new(value, enforceSwiftStructure);

    /// <summary>Attempts to parse a BIC, validating its structure and country.</summary>
    /// <param name="value">The BIC to parse, or null.</param>
    /// <param name="bic">Receives the parsed BIC, or null if parsing fails.</param>
    public static bool TryParse(string? value, out Bic? bic) => TryParse(value, false, out bic);

    /// <summary>Attempts to parse a BIC, validating its structure and country and optionally requiring an alphabetic SWIFT party prefix.</summary>
    /// <param name="value">The BIC to parse, or null.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <param name="bic">Receives the parsed BIC, or null if parsing fails.</param>
    public static bool TryParse(string? value, bool enforceSwiftStructure, out Bic? bic)
    {
        bic = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            bic = new Bic(value, enforceSwiftStructure);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>Same as <see cref="TryParse(string?, out Bic?)"/>, which also validates the country.</summary>
    /// <param name="value">The BIC to parse, or null.</param>
    /// <param name="bic">Receives the parsed BIC, or null if parsing fails.</param>
    public static bool TryParseWithIsoCountry(string? value, out Bic? bic) =>
        TryParseWithIsoCountry(value, false, out bic);

    /// <summary>Same as <see cref="TryParse(string?, bool, out Bic?)"/>, which also validates the country.</summary>
    /// <param name="value">The BIC to parse, or null.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <param name="bic">Receives the parsed BIC, or null if parsing fails.</param>
    public static bool TryParseWithIsoCountry(string? value, bool enforceSwiftStructure, out Bic? bic) =>
        TryParse(value, enforceSwiftStructure, out bic);

    /// <summary>Returns the built-in country record for this BIC, or null when it is not listed.</summary>
    public Country? GetCountry() => Country.GetByAlpha2(CountryCode.Value);

    /// <summary>
    /// Validates country assignment and optionally the stricter SWIFT party-prefix structure. Parsed BICs
    /// already have a valid country; BICs returned from a bank registry are only checked for structure.
    /// </summary>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    /// <remarks>This does not establish reachability.</remarks>
    /// <exception cref="FormatException">The country or the requested SWIFT party prefix is invalid.</exception>
    public void Validate(bool enforceSwiftStructure = false)
    {
        if (enforceSwiftStructure)
        {
            ValidateSwiftPrefix();
        }

        ValidateIsoCountry();
    }

    private void ValidateSwiftPrefix()
    {
        foreach (var character in Value.AsSpan(0, 4))
        {
            if (!char.IsAsciiLetter(character))
            {
                throw new FormatException("Invalid BIC party prefix; SWIFT requires four ASCII letters.");
            }
        }
    }

    /// <summary>Validates this BIC's country against the built-in ISO snapshot and the separate XK exception.</summary>
    /// <exception cref="FormatException">The country is neither listed nor the XK exception.</exception>
    public void ValidateCountry() => ValidateIsoCountry();

    /// <summary>Validates this BIC's country against the built-in ISO snapshot and the separate XK exception.</summary>
    /// <exception cref="FormatException">The country is neither ISO-assigned in the snapshot nor XK.</exception>
    public void ValidateIsoCountry()
    {
        if (CountryCode.Value != "XK" && !Country.IsAssigned(CountryCode.Value))
        {
            throw new FormatException($"Invalid BIC country code {CountryCode}; it is not in the ISO country snapshot.");
        }
    }

    /// <summary>Gets the normalized country code from a BIC string without validating its full structure.</summary>
    /// <param name="bic">The BIC string to extract the country code from.</param>
    /// <returns>The normalized two-letter country code.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="bic"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="bic"/> is shorter than 6 characters or its country segment is not two ASCII letters.</exception>
    public static CountryCode GetCountryCode(string bic)
    {
        ArgumentNullException.ThrowIfNull(bic);
        if (bic.Length < 6)
        {
            throw new ArgumentException("Invalid BIC length.", nameof(bic));
        }
        return new CountryCode(bic.Substring(4, 2));
    }

    /// <summary>
    /// Returns ranked, canonical, distinct BIC candidates for a known domestic bank code.
    /// Returns an empty list when the bank is known but has no BIC.
    /// </summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    /// <exception cref="KeyNotFoundException">No bank records match the country and bank code.</exception>
    public static IReadOnlyList<Bic> CandidatesFromBankCode(string countryCode, string bankCode, BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        var candidates = registry.GetBicCandidates(countryCode, bankCode);
        return Array.AsReadOnly(candidates.Select(FromRegistry).ToArray());
    }

    /// <summary>
    /// Returns the highest-ranked available BIC for a domestic bank code.
    /// </summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    /// <exception cref="KeyNotFoundException">The bank code is unknown or has no available BIC.</exception>
    public static Bic FromBankCode(string countryCode, string bankCode, BankRegistry? registry = null)
    {
        var candidates = CandidatesFromBankCode(countryCode, bankCode, registry);
        if (candidates.Count == 0)
        {
            throw new KeyNotFoundException("No BIC is available for the supplied country and bank code.");
        }

        return candidates[0];
    }

    /// <summary>
    /// Returns ranked bank records directly matching this BIC, without falling back to the primary office.
    /// </summary>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public IReadOnlyList<Bank> GetBanks(BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        var records = BankRegistry.RankBanks(registry.GetBanksByBic(Value))
            .ThenBy(bank => bank.Name, StringComparer.Ordinal)
            .ThenBy(bank => bank.BankCode, StringComparer.Ordinal)
            .ToArray();
        return Array.AsReadOnly(records);
    }

    /// <summary>
    /// Returns the highest-ranked matching bank, falling back to the primary office for an unlisted branch.
    /// Returns null if no bank is found.
    /// </summary>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public Bank? FindBank(BankRegistry? registry = null)
    {
        return GetBanksWithFallback(registry ?? BankRegistry.Default).FirstOrDefault();
    }

    /// <summary>Determines whether this BIC has a direct bank-registry match, without branch fallback.</summary>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public bool Exists(BankRegistry? registry = null)
    {
        registry ??= BankRegistry.Default;
        return registry.GetBanksByBic(Value).Count != 0;
    }

    /// <summary>Returns distinct domestic bank codes from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches, or null to use the built-in registry.</param>
    public IReadOnlyList<string> GetDomesticBankCodes(BankRegistry? registry = null) =>
        GetBankValues(registry ?? BankRegistry.Default, bank => bank.BankCode);

    /// <summary>Returns distinct full bank names from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches, or null to use the built-in registry.</param>
    public IReadOnlyList<string> GetBankNames(BankRegistry? registry = null) =>
        GetBankValues(registry ?? BankRegistry.Default, bank => bank.Name);

    /// <summary>Returns distinct nonempty short bank names from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches, or null to use the built-in registry.</param>
    public IReadOnlyList<string> GetBankShortNames(BankRegistry? registry = null) =>
        GetBankValues(registry ?? BankRegistry.Default, bank => bank.ShortName);

    /// <summary>Gets the first of <see cref="GetDomesticBankCodes"/> from the built-in bank registry, or null when the BIC is unknown.</summary>
    public string? CountryBankCode => GetDomesticBankCodes().FirstOrDefault();

    /// <summary>Gets the first of <see cref="GetBankNames"/> from the built-in bank registry, or null when the BIC is unknown.</summary>
    public string? BankName => GetBankNames().FirstOrDefault();

    /// <summary>Gets the first of <see cref="GetBankShortNames"/> from the built-in bank registry, or null when no short name is known.</summary>
    public string? BankShortName => GetBankShortNames().FirstOrDefault();

    private IReadOnlyList<Bank> GetBanksWithFallback(BankRegistry registry)
    {
        var records = GetBanks(registry);
        return records.Count == 0 && Value.Length == 11
            ? FromRegistry(Value[..8]).GetBanks(registry)
            : records;
    }

    private IReadOnlyList<string> GetBankValues(BankRegistry registry, Func<Bank, string?> selector)
    {
        var values = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var bank in GetBanksWithFallback(registry))
        {
            var value = selector(bank);
            if (!string.IsNullOrEmpty(value) && seen.Add(value))
            {
                values.Add(value);
            }
        }

        return Array.AsReadOnly(values.ToArray());
    }

    /// <summary>
    /// Returns schemes for this BIC or its primary office, or an empty set when participation is unknown.
    /// </summary>
    /// <param name="registry">The SEPA registry to query, or null to use the built-in registry.</param>
    public IReadOnlySet<SepaScheme> GetSepaSchemes(SepaRegistry? registry = null)
    {
        registry ??= SepaRegistry.Default;
        return registry.GetSchemesOrEmpty(Value);
    }

    /// <summary>Determines whether another BIC has the same normalized value.</summary>
    /// <param name="other">The BIC to compare, or null.</param>
    public bool Equals(Bic? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Determines whether an object is a BIC with the same normalized value.</summary>
    /// <param name="obj">The object to compare, or null.</param>
    public override bool Equals(object? obj) => obj is Bic other && Equals(other);

    /// <summary>Returns a hash code based on the normalized value.</summary>
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    /// <summary>Determines whether two BICs have equal normalized values.</summary>
    /// <param name="left">The first BIC, or null.</param>
    /// <param name="right">The second BIC, or null.</param>
    public static bool operator ==(Bic? left, Bic? right) => object.Equals(left, right);

    /// <summary>Determines whether two BICs have different normalized values.</summary>
    /// <param name="left">The first BIC, or null.</param>
    /// <param name="right">The second BIC, or null.</param>
    public static bool operator !=(Bic? left, Bic? right) => !object.Equals(left, right);

    /// <summary>Compares normalized BIC values ordinally; a BIC sorts after null.</summary>
    /// <param name="other">The BIC to compare, or null.</param>
    public int CompareTo(Bic? other) =>
        other is null ? 1 : string.Compare(Value, other.Value, StringComparison.Ordinal);

    /// <summary>Returns the normalized BIC without formatting spaces.</summary>
    public override string ToString() => Value;
}
