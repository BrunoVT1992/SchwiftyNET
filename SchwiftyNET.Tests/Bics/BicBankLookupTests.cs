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
            new Bank("AQ", "001", "HIGHAQ01", "Closed", primary: true, status: BankStatus.Closed),
            new Bank("AQ", "001", "LASTAQ01", "Delisted", status: BankStatus.Delisted),
            new Bank("AQ", "001", "MERGAQ01", "Merged", primary: true, status: BankStatus.Merged),
            new Bank("AQ", "001", "BRANAQ01ABC", "Active branch", primary: true),
            new Bank("AQ", "001", "AONEAQ01", "Active office"),
            new Bank("AQ", "001", "ZONEAQ01XXX", "Active preferred", primary: true),
            new Bank("AQ", "001", "BONEAQ01", "Active office", primary: true),
            new Bank("AQ", "001", "ZONEAQ01", "Duplicate", primary: true),
            new Bank("AQ", "001", null, "Active without BIC", primary: true),
            new Bank("BV", "001", "CROSSZ01", "Other country")
        ]);

        var candidates = Bic.CandidatesFromBankCode(" a q ", "0 01", registry);

        Assert.Equal(
            ["ZONEAQ01", "BONEAQ01", "AONEAQ01", "BRANAQ01ABC", "MERGAQ01", "HIGHAQ01", "LASTAQ01"],
            candidates.Select(bic => bic.Value));
        Assert.Equal("ZONEAQ01", Bic.FromBankCode("AQ", "001", registry).Value);
        Assert.Equal(["CROSSZ01"], Bic.CandidatesFromBankCode("BV", "001", registry).Select(bic => bic.Value));
        Assert.Equal("CROSSZ01", Bic.FromBankCode("BV", "001", registry).Value);
        Assert.Throws<NotSupportedException>(() => ((IList<Bic>)candidates).Clear());
    }

    /// <summary>Checks that a known bank without a BIC gives no candidates, an unknown bank code throws, and a lower-ranked record supplies the BIC when the highest-ranked one has none.</summary>
    [Fact]
    public void BankCodeCandidatesDistinguishUnknownBanksFromKnownBanksWithoutBics()
    {
        var registry = new BankRegistry(
        [
            new Bank("AQ", "001", null, "No BIC"),
            new Bank("AQ", "002", "", "Empty BIC"),
            new Bank("AQ", "003", null, "Active without BIC"),
            new Bank("AQ", "003", "MERGAQ01", "Merged with BIC", status: BankStatus.Merged)
        ]);

        Assert.Empty(Bic.CandidatesFromBankCode("AQ", "001", registry));
        Assert.Empty(Bic.CandidatesFromBankCode("AQ", "002", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("AQ", "001", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("AQ", "002", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.CandidatesFromBankCode("AQ", "999", registry));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("AQ", "999", registry));
        Assert.Equal("MERGAQ01", Bic.FromBankCode("AQ", "003", registry).Value);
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
        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode("AQ", null!, registry));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode("AQ", null!, registry));
        Assert.Throws<ArgumentException>(() => Bic.CandidatesFromBankCode("Z", "001", registry));
        Assert.Throws<ArgumentException>(() => Bic.FromBankCode("Z", "001", registry));
    }

    /// <summary>Checks that <c>GetBanks</c> ranks direct matches on a current or legacy BIC, keeps duplicates and ignores banks registered in another country.</summary>
    [Fact]
    public void BankLookupRanksDirectMatchesAndPreservesDuplicatesWithinBicCountry()
    {
        var alphaFirst = new Bank("AQ", "001", "AAAAAQ01", "Alpha", primary: true, legacyBic: "AAAAAQ01XXX");
        var alphaSecond = new Bank("AQ", "002", "AAAAAQ01XXX", "Alpha", primary: true);
        var beta = new Bank("AQ", "003", "AAAAAQ01", "Beta", primary: true);
        var secondary = new Bank("AQ", "004", "AAAAAQ01", "A Secondary");
        var branch = new Bank("AQ", "005", "AAAAAQ01ABC", "A Branch", primary: true, legacyBic: "AAAAAQ01");
        var noBic = new Bank("AQ", "006", null, "A No BIC", primary: true, legacyBic: "AAAAAQ01");
        var merged = new Bank("AQ", "007", "AAAAAQ01", "Merged", primary: true, status: BankStatus.Merged);
        var closed = new Bank("AQ", "008", "AAAAAQ01", "Closed", status: BankStatus.Closed);
        var delisted = new Bank("AQ", "009", "AAAAAQ01", "Delisted", status: BankStatus.Delisted);
        var foreign = new Bank("BV", "010", "AAAAAQ01", "Foreign", primary: true);
        var registry = new BankRegistry(
            [delisted, branch, alphaSecond, noBic, closed, alphaFirst, merged, beta, secondary, alphaFirst, foreign]);
        var bic = Bic.Parse("aaaaaq01xxx");

        var records = bic.GetBanks(registry);

        Assert.Equal([alphaFirst, alphaFirst, alphaSecond, beta, secondary, branch, noBic, merged, closed, delisted], records);
        Assert.Same(alphaFirst, bic.FindBank(registry));
        Assert.Equal(records, Bic.Parse("AAAAAQ01").GetBanks(registry));
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)records).Clear());
    }

    /// <summary>Checks that <c>FindBank</c> falls back to the primary office only for a branch without its own records, while <c>GetBanks</c> never falls back.</summary>
    [Fact]
    public void BankLookupFallsBackOnlyWhenBranchHasNoDirectRecords()
    {
        var office = new Bank("BV", "001", "BBBBBV02", "Office");
        var branch = new Bank("BV", "002", "BBBBBV02ABC", "Branch", status: BankStatus.Closed);
        var registry = new BankRegistry([office, branch]);
        var unlistedBranch = Bic.Parse("BBBBBV02DEF");
        var listedBranch = Bic.Parse("BBBBBV02ABC");

        Assert.Empty(unlistedBranch.GetBanks(registry));
        Assert.Same(office, unlistedBranch.FindBank(registry));
        Assert.Equal([branch], listedBranch.GetBanks(registry));
        Assert.Same(branch, listedBranch.FindBank(registry));
        Assert.Same(office, Bic.Parse("BBBBBV02XXX").FindBank(registry));
        Assert.Empty(Bic.Parse("CCCCBV02").GetBanks(registry));
        Assert.Null(Bic.Parse("CCCCBV02").FindBank(registry));
        Assert.Null(Bic.Parse("CCCCBV02ABC").FindBank(registry));
        Assert.Empty(listedBranch.GetBanks(null));
        Assert.Null(unlistedBranch.FindBank(null));
    }

    /// <summary>Checks that equally ranked banks are ordered by name using ordinal comparison.</summary>
    [Fact]
    public void BankLookupBreaksEqualRankTiesUsingOrdinalNames()
    {
        var supplementary = new Bank("BV", "001", "BBBBBV02", "\U00010000");
        var privateUse = new Bank("BV", "002", "BBBBBV02", "\uE000");
        var registry = new BankRegistry([privateUse, supplementary]);

        Assert.Equal([supplementary, privateUse], Bic.Parse("BBBBBV02").GetBanks(registry));
    }

    /// <summary>Checks that bank codes, names and short names are distinct, ranked and read-only, and come from the primary office only for an unlisted branch.</summary>
    [Fact]
    public void BankMetadataReturnsDistinctRankedValuesAndFallsBackOnlyForUnlistedBranches()
    {
        var first = new Bank("AQ", "001", "AAAAAQ01", "Alpha", "A", primary: true);
        var second = new Bank("AQ", "002", "AAAAAQ01", "Alpha", "A");
        var emptyCode = new Bank("AQ", "", "AAAAAQ01", "Gamma", "");
        var merged = new Bank("AQ", "003", "AAAAAQ01", "Beta", "B", status: BankStatus.Merged);
        var directBranch = new Bank("AQ", "004", "AAAAAQ01ABC", "Branch");
        var foreign = new Bank("BV", "005", "AAAAAQ01", "Foreign", "F");
        var registry = new BankRegistry([merged, second, emptyCode, first, first, directBranch, foreign]);
        var office = Bic.Parse("AAAAAQ01");
        var unlistedBranch = Bic.Parse("AAAAAQ01DEF");
        var listedBranch = Bic.Parse("AAAAAQ01ABC");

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
        Assert.True(Bic.Parse("AAAAAQ01XXX").Exists(registry));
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
        var bic = Bic.Parse("BBBBBV02ABC");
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
        var bank = new Bank("BV", "001", "NEWXBV02", "Current", "Short", legacyBic: "OLDXBV02XXX");
        var registry = new BankRegistry([bank]);
        var legacyOffice = Bic.Parse("OLDXBV02");
        var legacyBranch = Bic.Parse("OLDXBV02ABC");

        Assert.True(legacyOffice.Exists(registry));
        Assert.False(legacyBranch.Exists(registry));
        Assert.Equal(["001"], legacyBranch.GetDomesticBankCodes(registry));
        Assert.Equal(["Current"], legacyBranch.GetBankNames(registry));
        Assert.Equal(["Short"], legacyBranch.GetBankShortNames(registry));
    }

    /// <summary>Checks that the single-value lookup properties return the first ranked value from the built-in registry, or null for an unknown BIC.</summary>
    [Fact]
    public void SingleValueLookupPropertiesReturnTheFirstRankedValue()
    {
        var bic = Bic.Parse("PBNKDEFFXXX");
        var unknown = Bic.Parse("AAAAAQ01");

        Assert.Equal(bic.GetDomesticBankCodes()[0], bic.CountryBankCode);
        Assert.Equal("10010010", bic.CountryBankCode);
        Assert.Equal(bic.GetBankNames()[0], bic.BankName);
        Assert.Equal(bic.GetBankShortNames().FirstOrDefault(), bic.BankShortName);
        Assert.Equal("BANCO DE SABADELL, S.A.", Bic.Parse("BSABESBB").BankName);
        Assert.Null(unknown.CountryBankCode);
        Assert.Null(unknown.BankName);
        Assert.Null(unknown.BankShortName);
    }

    /// <summary>Checks that BICs returned from a bank registry keep a fictitious country, because only their structure is checked.</summary>
    [Fact]
    public void RegistryBicsAreOnlyCheckedForStructure()
    {
        var specification = new IbanSpecification("ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var registry = new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01XXX", "Fictitious")]);
        var iban = Iban.FromBban(new Bban("ZZ", "010000000000000"), specification);

        Assert.Equal("AAAAZZ01", iban.FindBic(specification, registry)!.Value);
        Assert.Equal("AAAAZZ01", Assert.Single(iban.GetBicCandidates(specification, registry)).Value);
        Assert.Equal("AAAAZZ01", Bic.FromBankCode("ZZ", "01", registry).Value);
        Assert.Throws<FormatException>(() => Bic.FromBankCode("ZZ", "01", registry).Validate());
        Assert.Throws<FormatException>(() => Bic.Parse("AAAAZZ01"));
        Assert.Throws<FormatException>(() => Bic.FromBankCode("ZZ", "01", new BankRegistry([new Bank("ZZ", "01", "BAD", "Bad")])));
    }
}
