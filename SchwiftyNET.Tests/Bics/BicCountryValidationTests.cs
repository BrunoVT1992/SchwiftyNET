using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace SchwiftyNET.Tests.Bics;

/// <summary>Checks the BIC ISO-country checks and the XK exception (README: Bic, Parsing and validation).</summary>
public sealed class BicCountryValidationTests
{
    /// <summary>Checks ISO-country parsing for every two-letter country code with 8- and 11-character BICs: listed codes and XK are accepted, all others are rejected.</summary>
    [Fact]
    public void IsoCountryParsingChecksAllTwoLetterCodesAndBothBicLengths()
    {
        var assignedCodes = Country.All.Select(country => country.Alpha2.Value).ToHashSet(StringComparer.Ordinal);
        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var country = string.Concat(first, second);
                var expected = assignedCodes.Contains(country) || country == "XK";
                foreach (var suffix in new[] { "", "ABC" })
                {
                    var value = $"AAAA{country}01{suffix}";
                    Assert.Equal(expected, Bic.TryParse(value, out _));
                    Assert.Equal(expected, Bic.TryParseWithIsoCountry(value, out var bic));
                    if (expected)
                    {
                        Assert.Equal(value, Bic.ParseWithIsoCountry(value).Value);
                        Assert.NotNull(bic);
                    }
                    else
                    {
                        Assert.Null(bic);
                        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry(value));
                    }
                }
            }
        }
    }

    /// <summary>Checks that ISO-country parsing accepts the XK exception and rejects reserved or obsolete codes, and that <c>Country.IsAssigned</c> rejects null and malformed codes.</summary>
    [Fact]
    public void IsoCountryParsingDistinguishesExceptionReservedAndObsoleteCodes()
    {
        Assert.False(Country.IsAssigned("XK"));
        Assert.True(Bic.TryParseWithIsoCountry("AAAAXK01", out _));
        Assert.True(Bic.TryParseWithIsoCountry("AAAAUS01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAACQ01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAASU01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAAYU01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAAAN01", out _));
        Assert.Throws<ArgumentNullException>(() => Country.IsAssigned(null!));
        Assert.Throws<ArgumentException>(() => Country.IsAssigned("A1"));
    }

    /// <summary>Checks that ISO-country parsing keeps the optional SWIFT-prefix check, handles null input and, like plain parsing, rejects an unassigned country.</summary>
    [Fact]
    public void IsoCountryParsingPreservesBasicAndStrictValidationModes()
    {
        Assert.True(Bic.TryParseWithIsoCountry("A1AAUS01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("A1AAUS01", true, out _));
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("A1AAUS01", true));
        Assert.False(Bic.TryParseWithIsoCountry(null, out _));
        Assert.Throws<ArgumentNullException>(() => Bic.ParseWithIsoCountry(null!));
        Assert.False(Bic.TryParse("AAAAZZ01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAAZZ01", out _));
    }

    /// <summary>
    /// Checks <c>Bic.Validate</c> for every two-letter country code with 8- and 11-character BICs, with and without
    /// the SWIFT-prefix check. BICs with an unassigned country can only come from a bank registry, because parsing
    /// rejects them.
    /// </summary>
    [Fact]
    public void BicValidationChecksEveryCountryForBothLengths()
    {
        var assignedCodes = Country.All.Select(country => country.Alpha2.Value).ToHashSet(StringComparer.Ordinal);
        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var country = string.Concat(first, second);
                var expected = assignedCodes.Contains(country) || country == "XK";
                foreach (var suffix in new[] { "", "ABC" })
                {
                    var value = $"AAAA{country}01{suffix}";
                    var registry = new BankRegistry([new Bank(country, "01", value, "Bank")]);
                    var bic = Bic.FromBankCode(country, "01", registry);
                    if (expected)
                    {
                        bic.Validate();
                        bic.Validate(enforceSwiftStructure: true);
                    }
                    else
                    {
                        Assert.Throws<FormatException>(() => bic.Validate());
                        Assert.Throws<FormatException>(() => bic.Validate(enforceSwiftStructure: true));
                    }
                }
            }
        }
    }

    /// <summary>Checks that a digit in any party-prefix position is accepted by default and rejected when the SWIFT structure is enforced.</summary>
    /// <param name="value">A BIC with a digit in its party prefix.</param>
    [Theory]
    [InlineData("1AAAUS01")]
    [InlineData("A1AAUS01")]
    [InlineData("AA1AUS01")]
    [InlineData("AAA1US01")]
    [InlineData("1AAAUS01ABC")]
    [InlineData("A1AAUS01ABC")]
    [InlineData("AA1AUS01ABC")]
    [InlineData("AAA1US01ABC")]
    public void BicValidationOptionallyRequiresAlphabeticPartyPrefix(string value)
    {
        var bic = Bic.Parse(value);

        bic.Validate();
        Assert.Throws<FormatException>(() => bic.Validate(enforceSwiftStructure: true));
        Assert.True(Bic.TryParse(value, out _));
        Assert.False(Bic.TryParse(value, true, out _));
    }
}
