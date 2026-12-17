using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Bic".</summary>
public sealed class BicExamples
{
    private static readonly BankRegistry Banks = new(
    [
        new Bank("AQ", "01", "AAAAAQ01", "Example Bank", "Example", legacyBic: "OLDXAQ01"),
        new Bank("AQ", "02", null, "Bank without BIC")
    ]);

    /// <summary>A BIC exposes its party prefix, country, location and branch.</summary>
    [Fact]
    public void PropertiesExposeTheParts()
    {
        var bic = Bic.Parse("cobadeffxxx");

        Assert.Equal("COBADEFFXXX", bic.Value);
        Assert.Equal("COBADEFF", bic.CanonicalValue);
        Assert.Equal("COBA", bic.BankCode);
        Assert.Equal(new CountryCode("DE"), bic.CountryCode);
        Assert.Equal("FF", bic.LocationCode);
        Assert.Equal("XXX", bic.BranchCode);
        Assert.Equal(11, bic.Length);
        Assert.Equal("COBA DE FF XXX", bic.Formatted);
        Assert.Equal("COBADEFFXXX", bic.ToString());
    }

    /// <summary>An eight-character BIC has no branch code.</summary>
    [Fact]
    public void EightCharacterBicHasNoBranchCode()
    {
        var bic = Bic.Parse("COBADEFF");

        Assert.Equal("", bic.BranchCode);
        Assert.Equal(8, bic.Length);
        Assert.Equal("COBA DE FF", bic.Formatted);
    }

    /// <summary><c>GetCountryCode</c> returns the normalized country code from a BIC string.</summary>
    [Fact]
    public void GetCountryCodeExtractsTheCountryCode()
    {
        Assert.Equal("DE", Bic.GetCountryCode("COBADEFF").Value);
    }

    /// <summary><c>Type</c> follows the second character of the location code.</summary>
    /// <param name="value">The BIC to inspect.</param>
    /// <param name="expected">The expected BIC type.</param>
    [Theory]
    [InlineData("COBADEF0", BicType.Testing)]
    [InlineData("COBADEF1", BicType.Passive)]
    [InlineData("COBADEF2", BicType.ReverseBilling)]
    [InlineData("COBADEFF", BicType.Default)]
    public void TypeFollowsTheSecondLocationCharacter(string value, BicType expected)
    {
        Assert.Equal(expected, Bic.Parse(value).Type);
    }

    /// <summary>Parsing requires 8 or 11 letters or digits with a two-letter country code.</summary>
    [Fact]
    public void ParseValidatesTheBasicStructure()
    {
        Assert.Equal("COBADEFF", new Bic("COBADEFF").Value);
        Assert.Throws<FormatException>(() => Bic.Parse("COBADEF"));
        Assert.Throws<FormatException>(() => Bic.Parse("COBADEFFX"));
        Assert.Throws<FormatException>(() => Bic.Parse("COBA12FF"));
    }

    /// <summary><c>enforceSwiftStructure</c> additionally requires four letters in the party prefix.</summary>
    [Fact]
    public void EnforceSwiftStructureRequiresALetterPrefix()
    {
        Assert.Equal("1OBADEFF", Bic.Parse("1OBADEFF").Value);
        Assert.Equal("COBADEFF", Bic.Parse("COBADEFF", enforceSwiftStructure: true).Value);
        Assert.Throws<FormatException>(() => Bic.Parse("1OBADEFF", enforceSwiftStructure: true));
        Assert.Throws<FormatException>(() => new Bic("1OBADEFF", enforceSwiftStructure: true));
    }

    /// <summary>Parsing requires a country from the built-in snapshot, or XK; <c>ParseWithIsoCountry</c> is equivalent.</summary>
    [Fact]
    public void ParseRejectsUnassignedCountries()
    {
        Assert.Equal("AAAAXKPR", Bic.Parse("AAAAXKPR").Value);
        Assert.Throws<FormatException>(() => Bic.Parse("COBAZZFF"));
        Assert.Equal("COBADEFF", Bic.ParseWithIsoCountry("COBADEFF").Value);
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("COBAZZFF"));
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("1OBADEFF", enforceSwiftStructure: true));
    }

    /// <summary>The <c>TryParse</c> methods return <c>false</c> and a <c>null</c> result instead of throwing.</summary>
    [Fact]
    public void TryParseReturnsFalseInsteadOfThrowing()
    {
        Assert.True(Bic.TryParse("COBADEFF", out var parsed));
        Assert.Equal("COBADEFF", parsed!.Value);
        Assert.True(Bic.TryParseWithIsoCountry("COBADEFF", out _));
        Assert.True(Bic.TryParseWithIsoCountry("COBADEFF", true, out _));

        Assert.False(Bic.TryParse("COBADEF", out var invalid));
        Assert.Null(invalid);
        Assert.False(Bic.TryParse("1OBADEFF", true, out _));
        Assert.False(Bic.TryParse("COBAZZFF", out _));
        Assert.False(Bic.TryParseWithIsoCountry("COBAZZFF", out _));
        Assert.False(Bic.TryParseWithIsoCountry("1OBADEFF", true, out _));
        Assert.False(Bic.TryParse(null, out _));
    }

    /// <summary>
    /// <c>Validate</c> checks the ISO country and, on request, the SWIFT prefix of an existing BIC. BICs returned
    /// from a bank registry are only checked for structure, so their country can be unassigned.
    /// </summary>
    [Fact]
    public void ValidateChecksTheCountryAndOptionallyTheSwiftPrefix()
    {
        var registry = new BankRegistry([new Bank("ZZ", "01", "COBAZZFF", "Fictitious Bank")]);
        var unassignedCountry = Bic.FromBankCode("ZZ", "01", registry);
        var digitPrefix = Bic.Parse("1OBADEFF");

        Bic.Parse("COBADEFF").Validate(enforceSwiftStructure: true);
        digitPrefix.Validate();
        Assert.Throws<FormatException>(() => digitPrefix.Validate(enforceSwiftStructure: true));
        Assert.Throws<FormatException>(() => unassignedCountry.Validate());
        Assert.Throws<FormatException>(() => unassignedCountry.ValidateCountry());
        Assert.Throws<FormatException>(() => unassignedCountry.ValidateIsoCountry());
    }

    /// <summary><c>GetCountry</c> returns the built-in country record, or <c>null</c> when the code is not listed.</summary>
    [Fact]
    public void GetCountryReturnsTheBuiltInRecord()
    {
        Assert.Equal("Germany", Bic.Parse("COBADEFF").GetCountry()!.Name);
        Assert.Null(Bic.Parse("AAAAXKPR").GetCountry());
    }

    /// <summary><c>FromBankCode</c> returns the highest-ranked BIC of a domestic bank code.</summary>
    [Fact]
    public void FromBankCodeReturnsTheHighestRankedBic()
    {
        Assert.Equal("COBADEFF", Bic.FromBankCode("DE", "37040044").Value);
        Assert.Equal("AAAAAQ01", Bic.FromBankCode("AQ", "01", Banks).Value);
    }

    /// <summary><c>CandidatesFromBankCode</c> lists the ranked BICs; a bank without a BIC gives an empty list.</summary>
    [Fact]
    public void CandidatesFromBankCodeListsTheRankedBics()
    {
        Assert.Equal([Bic.Parse("AAAAAQ01")], Bic.CandidatesFromBankCode("AQ", "01", Banks));
        Assert.Empty(Bic.CandidatesFromBankCode("AQ", "02", Banks));
    }

    /// <summary>An unknown bank code, or a bank without a BIC, throws <see cref="KeyNotFoundException"/>.</summary>
    [Fact]
    public void BankCodeLookupsThrowWhenNoBicIsAvailable()
    {
        Assert.Throws<KeyNotFoundException>(() => Bic.CandidatesFromBankCode("AQ", "99", Banks));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("AQ", "99", Banks));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("AQ", "02", Banks));
    }

    /// <summary><c>GetBanks</c> and <c>Exists</c> use direct matches only, without falling back to the primary office.</summary>
    [Fact]
    public void GetBanksAndExistsUseDirectMatchesOnly()
    {
        var office = Bic.Parse("AAAAAQ01");
        var unlistedBranch = Bic.Parse("AAAAAQ01ABC");

        Assert.True(office.Exists(Banks));
        Assert.Equal("Example Bank", Assert.Single(office.GetBanks(Banks)).Name);
        Assert.False(unlistedBranch.Exists(Banks));
        Assert.Empty(unlistedBranch.GetBanks(Banks));
    }

    /// <summary><c>GetBanks</c> also matches a bank's legacy BIC.</summary>
    [Fact]
    public void GetBanksMatchesLegacyBics()
    {
        Assert.Equal("Example Bank", Assert.Single(Bic.Parse("OLDXAQ01").GetBanks(Banks)).Name);
    }

    /// <summary><c>FindBank</c> and the name lookups fall back to the primary office for an unlisted branch.</summary>
    [Fact]
    public void FindBankAndNameLookupsFallBackToThePrimaryOffice()
    {
        var unlistedBranch = Bic.Parse("AAAAAQ01ABC");

        Assert.Equal("Example Bank", unlistedBranch.FindBank(Banks)!.Name);
        Assert.Equal(["01"], unlistedBranch.GetDomesticBankCodes(Banks));
        Assert.Equal(["Example Bank"], unlistedBranch.GetBankNames(Banks));
        Assert.Equal(["Example"], unlistedBranch.GetBankShortNames(Banks));
        Assert.Null(Bic.Parse("BBBBAQ01").FindBank(Banks));
    }

    /// <summary><c>Canonical</c> returns the BIC without an explicit primary-office suffix.</summary>
    [Fact]
    public void CanonicalRemovesThePrimaryOfficeSuffix()
    {
        Assert.Equal(Bic.Parse("COBADEFF"), Bic.Parse("COBADEFFXXX").Canonical);
    }

    /// <summary><c>CountryBankCode</c>, <c>BankName</c> and <c>BankShortName</c> return the first ranked value from the built-in registry.</summary>
    [Fact]
    public void SingleValueLookupsReturnTheFirstRankedValue()
    {
        var bic = Bic.Parse("PBNKDEFFXXX");

        Assert.Equal("10010010", bic.CountryBankCode);
        Assert.Equal(bic.GetBankNames()[0], bic.BankName);
        Assert.Equal(bic.GetBankShortNames().FirstOrDefault(), bic.BankShortName);
        Assert.Null(Bic.Parse("AAAAAQ01").BankName);
    }
}
