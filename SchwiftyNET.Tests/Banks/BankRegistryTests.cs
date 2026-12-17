using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Banks;

/// <summary>Checks caller-supplied BankRegistry lookups, ranking and BIC candidates (README: BankRegistry).</summary>
public sealed class BankRegistryTests
{
    /// <summary>Checks that the registry copies its input, keeps duplicate records, normalizes lookup keys, matches current and legacy BICs, and limits BIC lookups to banks in the BIC's country.</summary>
    [Fact]
    public void BankLookupsPreserveDuplicatesAndScopeReverseBicLookupToBicCountry()
    {
        var local = new Bank("ZZ", "001", "AAAAZZ01XXX", "Local", legacyBic: "OLDXZZ01XXX");
        var foreign = new Bank("YY", "002", "AAAAZZ01", "Cross-border");
        var banks = new List<Bank> { local, local, foreign };
        var registry = new BankRegistry(banks);
        banks.Clear();

        Assert.Equal(3, registry.Banks.Count);
        Assert.Equal([new CountryCode("ZZ"), new CountryCode("YY")], registry.Countries);
        Assert.Equal([local, local], registry.GetBanksByCountry(" z z "));
        Assert.Equal([local, local], registry.GetBanksByCode("zz", "001"));
        Assert.Equal([local, local], registry.GetBanksByBic("aaaazz01xxx"));
        Assert.Equal([local, local], registry.GetBanksByBic("AAAAZZ01"));
        Assert.Equal([local, local], registry.GetBanksByBic("oldxzz01"));
        Assert.Empty(registry.GetBanksByCountry("XX"));
        Assert.Empty(registry.GetBanksByCode("ZZ", "999"));
        Assert.Empty(registry.GetBanksByBic("AAAAZZ02"));
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.Banks).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.GetBanksByCode("ZZ", "001")).Clear());
    }

    /// <summary>Checks that BIC candidates are ranked by status, office before branch, primary flag and BIC, without duplicates or records that lack a BIC.</summary>
    [Fact]
    public void CandidatesRankStatusThenBicOfficePrimaryAndTieBreakAndDeduplicate()
    {
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "001", "HIGHZZ01", "Closed", primary: true, status: BankStatus.Closed),
            new Bank("ZZ", "001", "MERGZZ01", "Merged", primary: true, status: BankStatus.Merged),
            new Bank("ZZ", "001", "BRANZZ01ABC", "Active branch", primary: true),
            new Bank("ZZ", "001", "AONEZZ01", "Active office"),
            new Bank("ZZ", "001", "ZONEZZ01XXX", "Active preferred", primary: true),
            new Bank("ZZ", "001", "BONEZZ01", "Active office", primary: true),
            new Bank("ZZ", "001", "ZONEZZ01", "Duplicate", primary: true),
            new Bank("ZZ", "001", null, "Active without BIC", primary: true),
        ]);

        var candidates = registry.GetBicCandidates("ZZ", "001");

        Assert.Equal(
            ["ZONEZZ01", "BONEZZ01", "AONEZZ01", "BRANZZ01ABC", "MERGZZ01", "HIGHZZ01"],
            candidates);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)candidates).Clear());
    }

    /// <summary>Checks that a known bank code without a BIC gives an empty candidate list, an unknown code throws, and malformed or null lookup arguments are rejected.</summary>
    [Fact]
    public void CandidateLookupDistinguishesUnknownCodeFromKnownCodeWithoutBic()
    {
        var registry = new BankRegistry([new Bank("ZZ", "001", "", "No BIC")]);

        Assert.Empty(registry.GetBicCandidates("ZZ", "001"));
        Assert.Throws<KeyNotFoundException>(() => registry.GetBicCandidates("ZZ", "002"));
        Assert.Throws<ArgumentException>(() => registry.GetBanksByCode("Z", "001"));
        Assert.Throws<FormatException>(() => registry.GetBanksByBic("INVALID"));
        Assert.Throws<ArgumentNullException>(() => registry.GetBanksByBic(null!));
    }
}
