using System.Collections.Frozen;
using SchwiftyNET.Extensions;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// An immutable index over bank records, with an optional built-in reference snapshot.
/// </summary>
public sealed class BankRegistry
{
    private static readonly Lazy<BankRegistry> BuiltIn = new(() => new BankRegistry(Data.BankRegistryData.CreateBanks()));
    private static readonly IReadOnlyList<Bank> NoBanks = Array.AsReadOnly(Array.Empty<Bank>());
    private readonly FrozenDictionary<string, IReadOnlyList<Bank>> _byCountry;
    private readonly FrozenDictionary<(string Country, string BankCode), IReadOnlyList<Bank>> _byCode;
    private readonly FrozenDictionary<(string Country, string Bic), IReadOnlyList<Bank>> _byBic;

    /// <summary>Gets the immutable built-in bank snapshot from schwifty revision 20ea643e4c1c9f0adec4d5529977a47df13f3af1.</summary>
    public static BankRegistry Default => BuiltIn.Value;

    /// <summary>Creates an index over the supplied bank records.</summary>
    /// <param name="banks">Bank records to index; duplicates are preserved.</param>
    public BankRegistry(IEnumerable<Bank> banks)
    {
        ArgumentNullException.ThrowIfNull(banks);

        var all = new List<Bank>();
        var byCountry = new Dictionary<string, List<Bank>>(StringComparer.Ordinal);
        var byCode = new Dictionary<(string Country, string BankCode), List<Bank>>();
        var byBic = new Dictionary<(string Country, string Bic), List<Bank>>();

        foreach (var bank in banks)
        {
            ArgumentNullException.ThrowIfNull(bank);
            all.Add(bank);
            Add(byCountry, bank.CountryCode.Value, bank);
            if (!string.IsNullOrEmpty(bank.BankCode))
            {
                Add(byCode, (bank.CountryCode.Value, bank.BankCode.NormalizeCode()), bank);
            }

            var bic = string.IsNullOrEmpty(bank.Bic) ? null : BicCode.Canonicalize(bank.Bic);
            var legacyBic = string.IsNullOrEmpty(bank.LegacyBic) ? null : BicCode.Canonicalize(bank.LegacyBic);
            if (bic is not null)
            {
                Add(byBic, (bank.CountryCode.Value, bic), bank);
            }

            if (legacyBic is not null && legacyBic != bic)
            {
                Add(byBic, (bank.CountryCode.Value, legacyBic), bank);
            }
        }

        Banks = Array.AsReadOnly(all.ToArray());
        Countries = Array.AsReadOnly(byCountry.Keys.Select(country => new CountryCode(country)).ToArray());
        _byCountry = Freeze(byCountry);
        _byCode = Freeze(byCode);
        _byBic = Freeze(byBic);
    }

    /// <summary>Gets all supplied bank records, including duplicates, in their original order.</summary>
    public IReadOnlyList<Bank> Banks { get; }

    /// <summary>Gets the countries represented by the supplied records, in first-seen order.</summary>
    public IReadOnlyList<CountryCode> Countries { get; }

    /// <summary>Returns all records for a country, or an empty list when none are found.</summary>
    /// <param name="countryCode">The country whose records are requested.</param>
    public IReadOnlyList<Bank> GetBanksByCountry(string countryCode)
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        return _byCountry.TryGetValue(country, out var banks) ? banks : NoBanks;
    }

    /// <summary>Returns records for a country and domestic bank code, or an empty list when none are found.</summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    public IReadOnlyList<Bank> GetBanksByCode(string countryCode, string bankCode)
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        ArgumentNullException.ThrowIfNull(bankCode);
        var code = bankCode.NormalizeCode();
        return _byCode.TryGetValue((country, code), out var banks) ? banks : NoBanks;
    }

    /// <summary>Returns records matching a current or legacy BIC within the BIC's country.</summary>
    /// <param name="bic">The current or legacy BIC to look up.</param>
    public IReadOnlyList<Bank> GetBanksByBic(string bic)
    {
        var canonical = BicCode.Canonicalize(bic);
        var country = canonical.Substring(4, 2);
        return _byBic.TryGetValue((country, canonical), out var banks) ? banks : NoBanks;
    }

    /// <summary>
    /// Returns ranked, canonical, distinct BICs for a known bank code; throws when the code is unknown.
    /// A known bank code without BICs returns an empty list.
    /// </summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    public IReadOnlyList<string> GetBicCandidates(string countryCode, string bankCode)
    {
        var banks = GetBanksByCode(countryCode, bankCode);
        if (banks.Count == 0)
        {
            throw new KeyNotFoundException("No bank records were found for the supplied country and bank code.");
        }

        return GetBicCandidatesForBanks(banks);
    }

    internal static IReadOnlyList<string> GetBicCandidatesForBanks(IReadOnlyList<Bank> banks)
    {
        var candidates = RankBanks(banks)
            .Where(bank => !string.IsNullOrEmpty(bank.Bic))
            .Select(bank => BicCode.Canonicalize(bank.Bic!))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return Array.AsReadOnly(candidates);
    }

    /// <summary>Returns the highest-ranked matching bank record, or null when none is found.</summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    public Bank? FindBank(string countryCode, string bankCode) =>
        RankBanks(GetBanksByCode(countryCode, bankCode)).FirstOrDefault();

    /// <summary>Returns the highest-ranked available canonical BIC, or null when none is found.</summary>
    /// <param name="countryCode">The country containing the domestic bank code.</param>
    /// <param name="bankCode">The domestic bank code to look up.</param>
    public string? FindBic(string countryCode, string bankCode) =>
        RankBanks(GetBanksByCode(countryCode, bankCode))
            .Where(bank => !string.IsNullOrEmpty(bank.Bic))
            .Select(bank => BicCode.Canonicalize(bank.Bic!))
            .FirstOrDefault();

    internal static IOrderedEnumerable<Bank> RankBanks(IEnumerable<Bank> banks) => banks
        .OrderByDescending(bank => StatusRank(bank.Status))
        .ThenByDescending(bank => !string.IsNullOrEmpty(bank.Bic))
        .ThenByDescending(bank => !string.IsNullOrEmpty(bank.Bic) && BicCode.Canonicalize(bank.Bic).Length == 8)
        .ThenByDescending(bank => bank.Primary)
        .ThenByDescending(bank => string.IsNullOrEmpty(bank.Bic) ? string.Empty : BicCode.Canonicalize(bank.Bic), StringComparer.Ordinal);

    private static int StatusRank(BankStatus status) => status switch
    {
        BankStatus.Active => 2,
        BankStatus.Merged => 1,
        BankStatus.Closed or BankStatus.Delisted => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    private static void Add<TKey>(Dictionary<TKey, List<Bank>> index, TKey key, Bank bank)
        where TKey : notnull
    {
        if (!index.TryGetValue(key, out var records))
        {
            records = [];
            index.Add(key, records);
        }

        records.Add(bank);
    }

    private static FrozenDictionary<TKey, IReadOnlyList<Bank>> Freeze<TKey>(Dictionary<TKey, List<Bank>> index)
        where TKey : notnull =>
        index.ToFrozenDictionary(pair => pair.Key, pair => (IReadOnlyList<Bank>)Array.AsReadOnly(pair.Value.ToArray()), index.Comparer);
}
