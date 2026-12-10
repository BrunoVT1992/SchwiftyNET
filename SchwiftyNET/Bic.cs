using System.ComponentModel;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// A normalized BIC with its basic structure validated. An optional check enforces the SWIFT
/// alphabetic party prefix; country assignment and full SWIFT compliance are not yet checked.
/// </summary>
[TypeConverter(typeof(BicTypeConverter))]
public sealed class Bic : IEquatable<Bic>, IComparable<Bic>
{
    /// <summary>Creates a BIC after normalizing and checking its basic structure.</summary>
    /// <param name="value">The BIC to normalize and validate.</param>
    public Bic(string value) : this(value, false)
    {
    }

    /// <summary>Creates a BIC, optionally requiring an alphabetic SWIFT party prefix.</summary>
    /// <param name="value">The BIC to normalize and validate.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    public Bic(string value, bool enforceSwiftStructure)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = CodeNormalization.Normalize(value);
        CanonicalValue = BicCode.Canonicalize(Value);
        if (enforceSwiftStructure)
        {
            foreach (var character in Value.AsSpan(0, 4))
            {
                if (!char.IsAsciiLetter(character))
                {
                    throw new FormatException("SWIFT BIC structure requires four ASCII letters in the party prefix.");
                }
            }
        }
    }

    /// <summary>Gets the normalized BIC, retaining an explicit primary-office suffix if present.</summary>
    public string Value { get; }

    /// <summary>Gets the normalized BIC with an explicit primary-office XXX suffix removed.</summary>
    public string CanonicalValue { get; }

    /// <summary>Gets the four-character business party prefix.</summary>
    public string BankCode => Value[..4];

    /// <summary>Gets the two-letter country code; its assignment is not validated.</summary>
    public string CountryCode => Value.Substring(4, 2);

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

    /// <summary>Parses a BIC using basic structural validation.</summary>
    /// <param name="value">The BIC to parse.</param>
    public static Bic Parse(string value) => new(value);

    /// <summary>Parses a BIC, optionally requiring an alphabetic SWIFT party prefix.</summary>
    /// <param name="value">The BIC to parse.</param>
    /// <param name="enforceSwiftStructure">Whether to require four ASCII letters in the party prefix.</param>
    public static Bic Parse(string value, bool enforceSwiftStructure) => new(value, enforceSwiftStructure);

    /// <summary>Attempts to parse a BIC using basic structural validation.</summary>
    /// <param name="value">The BIC to parse, or null.</param>
    /// <param name="bic">Receives the parsed BIC, or null if parsing fails.</param>
    public static bool TryParse(string? value, out Bic? bic) => TryParse(value, false, out bic);

    /// <summary>Attempts to parse a BIC, optionally requiring an alphabetic SWIFT party prefix.</summary>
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

    /// <summary>
    /// Returns ranked, canonical, distinct BIC candidates for a known domestic bank code.
    /// Returns an empty list when the bank is known but has no BIC.
    /// </summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    /// <param name="registry">The bank registry to query.</param>
    /// <exception cref="KeyNotFoundException">No bank records match the country and bank code.</exception>
    public static IReadOnlyList<Bic> CandidatesFromBankCode(string countryCode, string bankCode, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        var candidates = registry.GetBicCandidates(countryCode, bankCode);
        return Array.AsReadOnly(candidates.Select(value => new Bic(value)).ToArray());
    }

    /// <summary>
    /// Returns the highest-ranked available BIC for a domestic bank code.
    /// </summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    /// <param name="registry">The bank registry to query.</param>
    /// <exception cref="KeyNotFoundException">The bank code is unknown or has no available BIC.</exception>
    public static Bic FromBankCode(string countryCode, string bankCode, BankRegistry registry)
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
    /// <param name="registry">The bank registry to query.</param>
    public IReadOnlyList<Bank> GetBanks(BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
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
    /// <param name="registry">The bank registry to query.</param>
    public Bank? FindBank(BankRegistry registry)
    {
        return GetBanksWithFallback(registry).FirstOrDefault();
    }

    /// <summary>Determines whether this BIC has a direct bank-registry match, without branch fallback.</summary>
    /// <param name="registry">The bank registry to query.</param>
    public bool Exists(BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.GetBanksByBic(Value).Count != 0;
    }

    /// <summary>Returns distinct domestic bank codes from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches.</param>
    public IReadOnlyList<string> GetDomesticBankCodes(BankRegistry registry) =>
        GetBankValues(registry, bank => bank.BankCode);

    /// <summary>Returns distinct full bank names from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches.</param>
    public IReadOnlyList<string> GetBankNames(BankRegistry registry) =>
        GetBankValues(registry, bank => bank.Name);

    /// <summary>Returns distinct nonempty short bank names from ranked matching bank records.</summary>
    /// <param name="registry">The bank registry to query, including primary-office fallback for unlisted branches.</param>
    public IReadOnlyList<string> GetBankShortNames(BankRegistry registry) =>
        GetBankValues(registry, bank => bank.ShortName);

    private IReadOnlyList<Bank> GetBanksWithFallback(BankRegistry registry)
    {
        var records = GetBanks(registry);
        return records.Count == 0 && Value.Length == 11
            ? new Bic(Value[..8]).GetBanks(registry)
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
    /// <param name="registry">The SEPA registry to query.</param>
    public IReadOnlySet<SepaScheme> GetSepaSchemes(SepaRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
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
