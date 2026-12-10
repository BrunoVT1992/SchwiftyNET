using System.Security.Cryptography;
using System.Text;
using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class CountryIsoTests
{
    [Fact]
    public void IsoCountrySnapshotMatchesEveryCodeInPinnedReference()
    {
        var codes = Country.All.Select(country => country.Alpha2).OrderBy(code => code, StringComparer.Ordinal).ToArray();
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", codes))));

        Assert.Equal(249, codes.Length);
        Assert.Equal("2CC33B8F9D0DA01BFB0652BAE26A661370DB79FF7FB4D05435BB935CE108BC2A", hash);
        Assert.All(codes, code => Assert.True(Country.IsAssigned(code.ToLowerInvariant())));
    }

    [Fact]
    public void IsoCountryParsingChecksAllTwoLetterCodesAndBothBicLengths()
    {
        var assignedCodes = Country.All.Select(country => country.Alpha2).ToHashSet(StringComparer.Ordinal);
        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var country = string.Concat(first, second);
                var expected = assignedCodes.Contains(country) || country == "XK";
                foreach (var suffix in new[] { "", "ABC" })
                {
                    var value = $"AAAA{country}01{suffix}";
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

    [Fact]
    public void IsoCountryParsingPreservesBasicAndStrictValidationModes()
    {
        Assert.True(Bic.TryParseWithIsoCountry("A1AAUS01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("A1AAUS01", true, out _));
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("A1AAUS01", true));
        Assert.False(Bic.TryParseWithIsoCountry(null, out _));
        Assert.Throws<ArgumentNullException>(() => Bic.ParseWithIsoCountry(null!));
        Assert.True(Bic.TryParse("AAAAZZ01", out _));
        Assert.False(Bic.TryParseWithIsoCountry("AAAAZZ01", out _));
    }

    [Fact]
    public void BicValidationChecksEveryCountryForBothLengths()
    {
        var assignedCodes = Country.All.Select(country => country.Alpha2).ToHashSet(StringComparer.Ordinal);
        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var country = string.Concat(first, second);
                var expected = assignedCodes.Contains(country) || country == "XK";
                foreach (var suffix in new[] { "", "ABC" })
                {
                    var bic = Bic.Parse($"AAAA{country}01{suffix}");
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
