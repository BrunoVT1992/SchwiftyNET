using Xunit;

namespace SchwiftyNET.Tests.Bics;

/// <summary>Checks bank lookups from a BIC and BIC lookups from a domestic bank code (README: Bic, Bank and SEPA lookups).</summary>
public sealed class BicBankLookupTests
{
    /// <summary>Checks that the BIC candidates for a bank code are ranked, canonical, distinct, read-only and limited to the requested country.</summary>
    [Fact]
    public void BankCodeCandidatesReturnRankedCanonicalDistinctBicsScopedToCountry()
    {
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "001", "HIGHZZ01", "Closed", primary: true, status: BankStatus.Closed),
            new Bank("ZZ", "001", "LASTZZ01", "Delisted", status: BankStatus.Delisted),
            new Bank("ZZ", "001", "MERGZZ01", "Merged", primary: true, status: BankStatus.Merged),
            new Bank("ZZ", "001", "BRANZZ01ABC", "Active branch", primary: true),
            new Bank("ZZ", "001", "AONEZZ01", "Active office"),
            new Bank("ZZ", "001", "ZONEZZ01XXX", "Active preferred", primary: true),
            new Bank("ZZ", "001", "BONEZZ01", "Active office", primary: true),
            new Bank("ZZ", "001", "ZONEZZ01", "Duplicate", primary: true),
            new Bank("ZZ", "001", null, "Active without BIC", primary: true),
            new Bank("YY", "001", "CROSSZ01", "Other country")
        ]);

        var candidates = Bic.CandidatesFromBankCode(" z z ", "0 01", registry);

        Assert.Equal(
            ["ZONEZZ01", "BONEZZ01", "AONEZZ01", "BRANZZ01ABC", "MERGZZ01", "HIGHZZ01", "LASTZZ01"],
            candidates.Select(bic => bic.Value));
        Assert.Equal("ZONEZZ01", Bic.FromBankCode("ZZ", "001", registry).Value);
        Assert.Equal(["CROSSZ01"], Bic.CandidatesFromBankCode("YY", "001", registry).Select(bic => bic.Value));
        Assert.Equal("CROSSZ01", Bic.FromBankCode("YY", "001", registry).Value);
        Assert.Throws<NotSupportedException>(() => ((IList<Bic>)candidates).Clear());
    }

    /// <summary>Checks that a known bank without a BIC gives no candidates, an unknown bank code throws, and a lower-ranked record supplies the BIC when the highest-ranked one has none.</summary>
    [Fact]
    public void BankCodeCandidatesDistinguishUnknownBanksFromKnownBanksWithoutBics()
    {
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "001", null, "No BIC"),
            new Bank("ZZ", "002", "", "Empty BIC"),
            new Bank("ZZ", "003", null, "Active without BIC"),
            new Bank("ZZ", "003", "MERGZZ01", "Merged with BIC", status: BankStatus.Merged)
        ]);

        Assert.Empty(Bic.CandidatesFromBankCode("ZZ", "001", registry));
        Assert.Empty(Bic.CandidatesFromBankCode("ZZ", "002", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("ZZ", "001", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("ZZ", "002", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.CandidatesFromBankCode("ZZ", "999", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("ZZ", "999", registry));
        Assert.Equal("MERGZZ01", Bic.FromBankCode("ZZ", "003", registry).Value);
    }

    /// <summary>Checks that bank-code lookups use the built-in registry when it is omitted or null, and reject null or malformed arguments.</summary>
    [Fact]
    public void BankCodeCandidatesRejectInvalidArguments()
    {
        var registry = new BankRegistry([]);

        Assert.Equal("COBADEFF", Bic.FromBankCode("DE", "37040044").CanonicalValue);
        Assert.Equal(Bic.FromBankCode("DE", "37040044"), Bic.FromBankCode("DE", "37040044", null));
        Assert.Equal(["COBADEFF"], Bic.CandidatesFromBankCode("DE", "37040044").Select(bic => bic.CanonicalValue));
        Assert.Equal(Bic.CandidatesFromBankCode("DE", "37040044"),
            Bic.CandidatesFromBankCode("DE", "37040044", null));
        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode(null!, "001", registry));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode(null!, "001", registry));
        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode("ZZ", null!, registry));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode("ZZ", null!, registry));
        Assert.Throws<ArgumentException>(() => Bic.CandidatesFromBankCode("Z", "001", registry));
        Assert.Throws<ArgumentException>(() => Bic.FromBankCode("Z", "001", registry));
    }

    /// <summary>Checks that <c>GetBanks</c> ranks direct matches on a current or legacy BIC, keeps duplicates and ignores banks registered in another country.</summary>
    [Fact]
    public void BankLookupRanksDirectMatchesAndPreservesDuplicatesWithinBicCountry()
    {
        var alphaFirst = new Bank("ZZ", "001", "AAAAZZ01", "Alpha", primary: true, legacyBic: "AAAAZZ01XXX");
        var alphaSecond = new Bank("ZZ", "002", "AAAAZZ01XXX", "Alpha", primary: true);
        var beta = new Bank("ZZ", "003", "AAAAZZ01", "Beta", primary: true);
        var secondary = new Bank("ZZ", "004", "AAAAZZ01", "A Secondary");
        var branch = new Bank("ZZ", "005", "AAAAZZ01ABC", "A Branch", primary: true, legacyBic: "AAAAZZ01");
        var noBic = new Bank("ZZ", "006", null, "A No BIC", primary: true, legacyBic: "AAAAZZ01");
        var merged = new Bank("ZZ", "007", "AAAAZZ01", "Merged", primary: true, status: BankStatus.Merged);
        var closed = new Bank("ZZ", "008", "AAAAZZ01", "Closed", status: BankStatus.Closed);
        var delisted = new Bank("ZZ", "009", "AAAAZZ01", "Delisted", status: BankStatus.Delisted);
        var foreign = new Bank("YY", "010", "AAAAZZ01", "Foreign", primary: true);
        var registry = new BankRegistry(
            [delisted, branch, alphaSecond, noBic, closed, alphaFirst, merged, beta, secondary, alphaFirst, foreign]);
        var bic = Bic.Parse("aaaazz01xxx");

        var records = bic.GetBanks(registry);

        Assert.Equal([alphaFirst, alphaFirst, alphaSecond, beta, secondary, branch, noBic, merged, closed, delisted], records);
        Assert.Same(alphaFirst, bic.FindBank(registry));
        Assert.Equal(records, Bic.Parse("AAAAZZ01").GetBanks(registry));
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)records).Clear());
    }

    /// <summary>Checks that <c>FindBank</c> falls back to the primary office only for a branch without its own records, while <c>GetBanks</c> never falls back.</summary>
    [Fact]
    public void BankLookupFallsBackOnlyWhenBranchHasNoDirectRecords()
    {
        var office = new Bank("YY", "001", "BBBBYY02", "Office");
        var branch = new Bank("YY", "002", "BBBBYY02ABC", "Branch", status: BankStatus.Closed);
        var registry = new BankRegistry([office, branch]);
        var unlistedBranch = Bic.Parse("BBBBYY02DEF");
        var listedBranch = Bic.Parse("BBBBYY02ABC");

        Assert.Empty(unlistedBranch.GetBanks(registry));
        Assert.Same(office, unlistedBranch.FindBank(registry));
        Assert.Equal([branch], listedBranch.GetBanks(registry));
        Assert.Same(branch, listedBranch.FindBank(registry));
        Assert.Same(office, Bic.Parse("BBBBYY02XXX").FindBank(registry));
        Assert.Empty(Bic.Parse("CCCCYY02").GetBanks(registry));
        Assert.Null(Bic.Parse("CCCCYY02").FindBank(registry));
        Assert.Null(Bic.Parse("CCCCYY02ABC").FindBank(registry));
        Assert.Empty(listedBranch.GetBanks(null));
        Assert.Null(unlistedBranch.FindBank(null));
    }

    /// <summary>Checks that equally ranked banks are ordered by name using ordinal comparison.</summary>
    [Fact]
    public void BankLookupBreaksEqualRankTiesUsingOrdinalNames()
    {
        var supplementary = new Bank("YY", "001", "BBBBYY02", "\U00010000");
        var privateUse = new Bank("YY", "002", "BBBBYY02", "\uE000");
        var registry = new BankRegistry([privateUse, supplementary]);

        Assert.Equal([supplementary, privateUse], Bic.Parse("BBBBYY02").GetBanks(registry));
    }

    /// <summary>Checks that bank codes, names and short names are distinct, ranked and read-only, and come from the primary office only for an unlisted branch.</summary>
    [Fact]
    public void BankMetadataReturnsDistinctRankedValuesAndFallsBackOnlyForUnlistedBranches()
    {
        var first = new Bank("ZZ", "001", "AAAAZZ01", "Alpha", "A", primary: true);
        var second = new Bank("ZZ", "002", "AAAAZZ01", "Alpha", "A");
        var emptyCode = new Bank("ZZ", "", "AAAAZZ01", "Gamma", "");
        var merged = new Bank("ZZ", "003", "AAAAZZ01", "Beta", "B", status: BankStatus.Merged);
        var directBranch = new Bank("ZZ", "004", "AAAAZZ01ABC", "Branch");
        var foreign = new Bank("YY", "005", "AAAAZZ01", "Foreign", "F");
        var registry = new BankRegistry([merged, second, emptyCode, first, first, directBranch, foreign]);
        var office = Bic.Parse("AAAAZZ01");
        var unlistedBranch = Bic.Parse("AAAAZZ01DEF");
        var listedBranch = Bic.Parse("AAAAZZ01ABC");

        Assert.Equal(["001", "002", "003"], office.GetDomesticBankCodes(registry));
        Assert.Equal(["Alpha", "Gamma", "Beta"], office.GetBankNames(registry));
        Assert.Equal(["A", "B"], office.GetBankShortNames(registry));
        Assert.Equal(office.GetDomesticBankCodes(registry), unlistedBranch.GetDomesticBankCodes(registry));
        Assert.Equal(office.GetBankNames(registry), unlistedBranch.GetBankNames(registry));
        Assert.Equal(office.GetBankShortNames(registry), unlistedBranch.GetBankShortNames(registry));
        Assert.Equal(["004"], listedBranch.GetDomesticBankCodes(registry));
        Assert.Equal(["Branch"], listedBranch.GetBankNames(registry));
        Assert.Empty(listedBranch.GetBankShortNames(registry));
        Assert.True(office.Exists(registry));
        Assert.True(Bic.Parse("AAAAZZ01XXX").Exists(registry));
        Assert.True(listedBranch.Exists(registry));
        Assert.False(unlistedBranch.Exists(registry));
        Assert.Same(first, unlistedBranch.FindBank(registry));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)office.GetBankNames(registry)).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<string>)listedBranch.GetBankShortNames(registry)).Clear());
        Assert.Equal(office.GetBankNames(), office.GetBankNames(null));
    }

    /// <summary>Checks that an unknown BIC gives empty bank metadata and does not exist, in a custom registry and in the built-in one.</summary>
    [Fact]
    public void BankMetadataReturnsEmptyForUnknownBicsWithCustomOrDefaultRegistries()
    {
        var bic = Bic.Parse("BBBBYY02ABC");
        var registry = new BankRegistry([]);

        Assert.Empty(bic.GetDomesticBankCodes(registry));
        Assert.Empty(bic.GetBankNames(registry));
        Assert.Empty(bic.GetBankShortNames(registry));
        Assert.False(bic.Exists(registry));
        Assert.Empty(bic.GetDomesticBankCodes(null));
        Assert.Empty(bic.GetBankNames(null));
        Assert.Empty(bic.GetBankShortNames(null));
        Assert.False(bic.Exists(null));
    }

    /// <summary>Checks that bank metadata is found through a legacy BIC, including for an unlisted branch of that legacy BIC.</summary>
    [Fact]
    public void BankMetadataSupportsLegacyBicsAndUnlistedLegacyBranches()
    {
        var bank = new Bank("YY", "001", "NEWXYY02", "Current", "Short", legacyBic: "OLDXYY02XXX");
        var registry = new BankRegistry([bank]);
        var legacyOffice = Bic.Parse("OLDXYY02");
        var legacyBranch = Bic.Parse("OLDXYY02ABC");

        Assert.True(legacyOffice.Exists(registry));
        Assert.False(legacyBranch.Exists(registry));
        Assert.Equal(["001"], legacyBranch.GetDomesticBankCodes(registry));
        Assert.Equal(["Current"], legacyBranch.GetBankNames(registry));
        Assert.Equal(["Short"], legacyBranch.GetBankShortNames(registry));
    }
}
