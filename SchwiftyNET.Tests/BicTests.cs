using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class BicTests
{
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
        Assert.Equal(country, bic.CountryCode);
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
        Assert.Throws<ArgumentNullException>(() => Bic.Parse("AAAAZZ01").GetSepaSchemes(null!));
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

        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode("ZZ", "001", null!));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode("ZZ", "001", null!));
        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode(null!, "001", registry));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode(null!, "001", registry));
        Assert.Throws<ArgumentNullException>(() => Bic.CandidatesFromBankCode("ZZ", null!, registry));
        Assert.Throws<ArgumentNullException>(() => Bic.FromBankCode("ZZ", null!, registry));
        Assert.Throws<ArgumentException>(() => Bic.CandidatesFromBankCode("Z", "001", registry));
        Assert.Throws<ArgumentException>(() => Bic.FromBankCode("Z", "001", registry));
    }
}
