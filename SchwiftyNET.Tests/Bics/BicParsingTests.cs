using Xunit;

namespace SchwiftyNET.Tests.Bics;

/// <summary>Checks BIC parsing, components, the strict SWIFT prefix option and the BIC type (README: Bic, Properties and Parsing).</summary>
public sealed class BicParsingTests
{
    /// <summary>Checks that <c>Bic.GetCountryCode</c> returns normalized country codes for BIC strings.</summary>
    /// <param name="bic">The BIC string whose country segment is extracted.</param>
    /// <param name="expectedCountryCode">The expected normalized country code.</param>
    [Theory]
    [InlineData("COBADEFF", "DE")]
    [InlineData("NWBKGB2L", "GB")]
    [InlineData("BNPAFRPP", "FR")]
    [InlineData("BOFAUS3N", "US")]
    [InlineData("NDEAFIHH", "FI")]
    [InlineData("UBSWCHZH80A", "CH")]
    [InlineData("COBAdeFF", "DE")]
    [InlineData("AAAAAQ01", "AQ")]
    [InlineData("AAAADE", "DE")]
    [InlineData("xxxxde", "DE")]
    public void GetCountryCodeReturnsCountryCodeForBic(
        string bic, string expectedCountryCode)
    {
        Assert.Equal(new CountryCode(expectedCountryCode), Bic.GetCountryCode(bic));
    }

    /// <summary>Checks that <c>Bic.GetCountryCode</c> rejects null, short strings and malformed country segments.</summary>
    [Fact]
    public void GetCountryCodeRejectsNullShortAndMalformedInputs()
    {
        Assert.Throws<ArgumentException>(() => Bic.GetCountryCode("AAAAZ"));
        Assert.Throws<ArgumentException>(() => Bic.GetCountryCode("AAAA12"));
        Assert.Throws<ArgumentNullException>(() => Bic.GetCountryCode(null!));
    }

    /// <summary>Checks that <c>Bic.Parse</c> normalizes its input and exposes each component, the canonical value and the formatted value.</summary>
    /// <param name="input">The BIC text to parse.</param>
    /// <param name="value">The expected normalized value.</param>
    /// <param name="canonical">The expected canonical value.</param>
    /// <param name="bank">The expected party prefix.</param>
    /// <param name="country">The expected country code.</param>
    /// <param name="location">The expected location code.</param>
    /// <param name="branch">The expected branch code, or an empty string.</param>
    /// <param name="formatted">The expected formatted value.</param>
    [Theory]
    [InlineData("aaaa aq 01", "AAAAAQ01", "AAAAAQ01", "AAAA", "AQ", "01", "", "AAAA AQ 01")]
    [InlineData("aaaaaq01xxx", "AAAAAQ01XXX", "AAAAAQ01", "AAAA", "AQ", "01", "XXX", "AAAA AQ 01 XXX")]
    [InlineData("1a2bbv02a3b", "1A2BBV02A3B", "1A2BBV02A3B", "1A2B", "BV", "02", "A3B", "1A2B BV 02 A3B")]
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

    /// <summary>Checks that BIC parsing rejects a wrong length, a malformed country code and non-ASCII or non-alphanumeric characters.</summary>
    /// <param name="value">The malformed BIC.</param>
    [Theory]
    [InlineData("")]
    [InlineData("AAAAAQ0")]
    [InlineData("AAAAAQ011")]
    [InlineData("AAAAAQ0112")]
    [InlineData("AAAAAQ011234")]
    [InlineData("AAAAZ101")]
    [InlineData("AAAAAQ0!")]
    [InlineData("AAAAAQ01AB!")]
    [InlineData("\u00c9AAAAQ01")]
    public void ParsingRejectsInvalidStructure(string value)
    {
        Assert.Throws<FormatException>(() => Bic.Parse(value));
        Assert.False(Bic.TryParse(value, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary>Checks that <c>Bic.Parse</c> throws for null input and <c>Bic.TryParse</c> returns false.</summary>
    [Fact]
    public void ParsingHandlesNullInput()
    {
        Assert.Throws<ArgumentNullException>(() => Bic.Parse(null!));
        Assert.False(Bic.TryParse(null, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary>Checks that enforcing the SWIFT structure rejects a digit in each of the four party-prefix positions.</summary>
    /// <param name="value">A BIC with a digit in its party prefix.</param>
    [Theory]
    [InlineData("1AAAAQ01")]
    [InlineData("A1AAAQ01")]
    [InlineData("AA1AAQ01")]
    [InlineData("AAA1AQ01")]
    [InlineData("1AAA AQ 01 ABC")]
    public void StrictSwiftStructureRejectsDigitsInEachPartyPrefixPosition(string value)
    {
        Assert.True(Bic.TryParse(value, out _));
        Assert.Throws<FormatException>(() => new Bic(value, true));
        Assert.Throws<FormatException>(() => Bic.Parse(value, true));
        Assert.False(Bic.TryParse(value, true, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary>Checks that enforcing the SWIFT structure accepts BICs with an all-letter party prefix.</summary>
    /// <param name="value">A BIC with an all-letter party prefix.</param>
    [Theory]
    [InlineData("aaaa aq 01")]
    [InlineData("bbbb bv 12 abc")]
    public void StrictSwiftStructureAcceptsAlphabeticPrefixes(string value)
    {
        var parsed = Bic.Parse(value, true);

        Assert.Equal(new Bic(value, true), parsed);
        Assert.True(Bic.TryParse(value, true, out var result));
        Assert.Equal(parsed, result);
    }

    /// <summary>Checks that enforcing the SWIFT structure still rejects a malformed BIC and null input.</summary>
    [Fact]
    public void StrictSwiftStructureStillRejectsMalformedAndNullInput()
    {
        Assert.Throws<FormatException>(() => Bic.Parse("AAAAZ101", true));
        Assert.False(Bic.TryParse("AAAAZ101", true, out _));
        Assert.Throws<ArgumentNullException>(() => Bic.Parse(null!, true));
        Assert.False(Bic.TryParse(null, true, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary>Checks the BIC type for every possible second character of the location code.</summary>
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

            Assert.Equal(expected, Bic.Parse("AAAAAQ0" + character).Type);
        }
    }

    /// <summary>Checks that BIC parsing reports the length, structure, country and SWIFT party prefix with their own messages.</summary>
    /// <param name="value">The invalid BIC.</param>
    /// <param name="enforceSwiftStructure">Whether the SWIFT party prefix is enforced.</param>
    /// <param name="message">The expected exception message.</param>
    [Theory]
    [InlineData("PBNKDEFFXXXX", false, "Invalid BIC length 12; a BIC has 8 or 11 characters.")]
    [InlineData("PBNKD1FF", false, "Invalid BIC structure; a BIC has ASCII letters and digits with a two-letter country code at positions 5 and 6.")]
    [InlineData("PBNKDE-F", false, "Invalid BIC structure; a BIC has ASCII letters and digits with a two-letter country code at positions 5 and 6.")]
    [InlineData("PBNKDXFFXXX", false, "Invalid BIC country code DX; it is not in the ISO country snapshot.")]
    [InlineData("1234DEWWXXX", true, "Invalid BIC party prefix; SWIFT requires four ASCII letters.")]
    public void ParseReportsTheReasonInTheMessage(string value, bool enforceSwiftStructure, string message)
    {
        Assert.Equal(message, Assert.Throws<FormatException>(() => Bic.Parse(value, enforceSwiftStructure)).Message);
    }

    /// <summary>Checks that <c>Canonical</c> returns the BIC without an explicit primary-office suffix.</summary>
    [Fact]
    public void CanonicalRemovesThePrimaryOfficeSuffix()
    {
        var office = Bic.Parse("COBADEFF");
        var withSuffix = Bic.Parse("COBADEFFXXX");
        var branch = Bic.Parse("COBADEFF370");

        Assert.Same(office, office.Canonical);
        Assert.Same(branch, branch.Canonical);
        Assert.Equal(office, withSuffix.Canonical);
        Assert.NotEqual(withSuffix, withSuffix.Canonical);
        Assert.Equal(withSuffix.CanonicalValue, withSuffix.Canonical.Value);
    }
}
