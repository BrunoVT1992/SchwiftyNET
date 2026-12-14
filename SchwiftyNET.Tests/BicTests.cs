using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class BicTests
{
    /// <summary>Checks typed value equality and hashing without conflating canonical primary offices.</summary>
    [Fact]
    public void ValueSemanticsPreserveTypedEqualityAndExplicitPrimarySuffix()
    {
        var bic = Bic.Parse("GENODEM1GLS");
        var same = Bic.Parse("geno de m1 gls");
        var primary = Bic.Parse("GENODEM1");
        var explicitPrimary = Bic.Parse("GENODEM1XXX");
        Assert.True(bic.Equals((object)same));
        Assert.False(bic.Equals((object)bic.Value));
        Assert.False(bic.Equals((object)new Bban("DE", bic.Value)));
        Assert.False(bic.Equals((Bic?)null));
        Assert.False(bic == null);
        Assert.True(bic != null);
        Assert.True((Bic?)null == null);
        Assert.Equal(0, bic.CompareTo(same));
        Assert.True(bic.CompareTo(null) > 0);
        Assert.Equal(bic.GetHashCode(), StringComparer.Ordinal.GetHashCode(bic.Value));
        Assert.Single(new HashSet<Bic> { bic, same });
        Assert.NotEqual(primary, explicitPrimary);
        Assert.Equal(primary.CanonicalValue, explicitPrimary.CanonicalValue);
        Assert.Equal(2, new HashSet<Bic> { primary, explicitPrimary }.Count);
        Assert.Equal(primary, Bic.Parse(primary.Formatted));
        Assert.Equal(explicitPrimary, Bic.Parse(explicitPrimary.Formatted));
    }

    [Theory]
    [InlineData("aaaa zz 01", "AAAAZZ01", "AAAAZZ01", "AAAA", "ZZ", "01", "", "AAAA ZZ 01")]
    [InlineData("aaaazz01xxx", "AAAAZZ01XXX", "AAAAZZ01", "AAAA", "ZZ", "01", "XXX", "AAAA ZZ 01 XXX")]
    [InlineData("1a2byy02a3b", "1A2BYY02A3B", "1A2BYY02A3B", "1A2B", "YY", "02", "A3B", "1A2B YY 02 A3B")]
    public void ParseNormalizesAndExposesComponents(
        string input, string value, string canonical, string bank, string country,
        string location, string branch, string formatted)
    {
        var bic = Bic.Parse(input);

        Assert.Equal(value, bic.Value);
        Assert.Equal(canonical, bic.CanonicalValue);
        Assert.Equal(bank, bic.BankCode);
        Assert.Equal(new CountryCode(country), bic.CountryCode);
        Assert.Equal(location, bic.LocationCode);
        Assert.Equal(branch, bic.BranchCode);
        Assert.Equal(formatted, bic.Formatted);
        Assert.Equal(value.Length, bic.Length);
        Assert.Equal(value, bic.ToString());
        Assert.True(Bic.TryParse(input, out var parsed));
        Assert.Equal(bic, parsed);
    }

    [Theory]
    [InlineData("")]
    [InlineData("AAAAZZ0")]
    [InlineData("AAAAZZ011")]
    [InlineData("AAAAZZ0112")]
    [InlineData("AAAAZZ011234")]
    [InlineData("AAAAZ101")]
    [InlineData("AAAAZZ0!")]
    [InlineData("AAAAZZ01AB!")]
    [InlineData("\u00c9AAAZZ01")]
    public void ParsingRejectsInvalidStructure(string value)
    {
        Assert.Throws<FormatException>(() => Bic.Parse(value));
        Assert.False(Bic.TryParse(value, out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void ParsingHandlesNullInput()
    {
        Assert.Throws<ArgumentNullException>(() => Bic.Parse(null!));
        Assert.False(Bic.TryParse(null, out var parsed));
        Assert.Null(parsed);
    }

    [Fact]
    public void EqualityAndOrderingUseNormalizedValueRatherThanCanonicalValue()
    {
        var first = Bic.Parse("aaaazz01xxx");
        var same = Bic.Parse("AAAA ZZ 01 XXX");
        var primary = Bic.Parse("AAAAZZ01");

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.True(first == same);
        Assert.True(first != primary);
        Assert.Equal(first.CanonicalValue, primary.CanonicalValue);
        Assert.Equal(Math.Sign(string.CompareOrdinal(first.Value, primary.Value)), Math.Sign(first.CompareTo(primary)));
        Assert.True(first.CompareTo(null) > 0);
    }

    [Theory]
    [InlineData("1AAAZZ01")]
    [InlineData("A1AAZZ01")]
    [InlineData("AA1AZZ01")]
    [InlineData("AAA1ZZ01")]
    [InlineData("1AAA ZZ 01 ABC")]
    public void StrictSwiftStructureRejectsDigitsInEachPartyPrefixPosition(string value)
    {
        Assert.True(Bic.TryParse(value, out _));
        Assert.Throws<FormatException>(() => new Bic(value, true));
        Assert.Throws<FormatException>(() => Bic.Parse(value, true));
        Assert.False(Bic.TryParse(value, true, out var parsed));
        Assert.Null(parsed);
    }

    [Theory]
    [InlineData("aaaa zz 01")]
    [InlineData("bbbb yy 12 abc")]
    public void StrictSwiftStructureAcceptsAlphabeticPrefixes(string value)
    {
        var parsed = Bic.Parse(value, true);

        Assert.Equal(new Bic(value, true), parsed);
        Assert.True(Bic.TryParse(value, true, out var result));
        Assert.Equal(parsed, result);
    }

    [Fact]
    public void StrictSwiftStructureStillRejectsMalformedAndNullInput()
    {
        Assert.Throws<FormatException>(() => Bic.Parse("AAAAZ101", true));
        Assert.False(Bic.TryParse("AAAAZ101", true, out _));
        Assert.Throws<ArgumentNullException>(() => Bic.Parse(null!, true));
        Assert.False(Bic.TryParse(null, true, out var parsed));
        Assert.Null(parsed);
    }

    [Theory]
    [InlineData(SepaScheme.CreditTransfer)]
    [InlineData(SepaScheme.CoreDirectDebit)]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit)]
    [InlineData(SepaScheme.CardClearing)]
    public void SepaLookupFallsBackToPrimaryOfficeForEachScheme(SepaScheme scheme)
    {
        var registry = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", [scheme])]);

        Assert.Equal([scheme], Bic.Parse("AAAAZZ01").GetSepaSchemes(registry));
        Assert.Equal([scheme], Bic.Parse("AAAAZZ01XXX").GetSepaSchemes(registry));
        Assert.Equal([scheme], Bic.Parse("AAAAZZ01ABC").GetSepaSchemes(registry));
        Assert.Null(registry.GetSchemes("AAAAZZ01ABC"));
    }

    [Fact]
    public void SepaLookupPrefersBranchEntryEvenWhenEmpty()
    {
        var registry = new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAZZ01", [SepaScheme.CreditTransfer]),
            new SepaRegistryEntry("AAAAZZ01ABC", [SepaScheme.CardClearing]),
            new SepaRegistryEntry("AAAAZZ01DEF", [])
        ]);

        Assert.Equal([SepaScheme.CardClearing], Bic.Parse("AAAAZZ01ABC").GetSepaSchemes(registry));
        Assert.Empty(Bic.Parse("AAAAZZ01DEF").GetSepaSchemes(registry));
        var unknown = Bic.Parse("BBBBYY02ABC").GetSepaSchemes(registry);
        Assert.Empty(unknown);
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)unknown).Add(SepaScheme.CreditTransfer));
        Assert.Equal(Bic.Parse("AAAAZZ01").GetSepaSchemes(), Bic.Parse("AAAAZZ01").GetSepaSchemes(null));
    }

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

    [Fact]
    public void BankLookupBreaksEqualRankTiesUsingOrdinalNames()
    {
        var supplementary = new Bank("YY", "001", "BBBBYY02", "\U00010000");
        var privateUse = new Bank("YY", "002", "BBBBYY02", "\uE000");
        var registry = new BankRegistry([privateUse, supplementary]);

        Assert.Equal([supplementary, privateUse], Bic.Parse("BBBBYY02").GetBanks(registry));
    }

    [Fact]
    public void TypeUsesEveryPossibleSecondLocationCharacter()
    {
        const string characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        foreach (var character in characters)
        {
            var expected = character switch
            {
                '0' => BicType.Testing,
                '1' => BicType.Passive,
                '2' => BicType.ReverseBilling,
                _ => BicType.Default
            };

            Assert.Equal(expected, Bic.Parse("AAAAZZ0" + character).Type);
        }
    }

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
