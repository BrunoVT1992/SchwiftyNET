using Xunit;

namespace SchwiftyNET.Tests.Countries;

/// <summary>Checks the CountryCode value type (README: Countries, CountryCode).</summary>
public sealed class CountryCodeTests
{
    /// <summary>Checks that invariant normalization does not apply Turkish dotless or dotted-I folding.</summary>
    /// <param name="value">The country input that remains non-ASCII after invariant casing.</param>
    [Theory]
    [InlineData("\u0131t")]
    [InlineData("\u0130t")]
    [InlineData("\u0131 t")]
    public void CountryCodeRejectsTurkishSpecificCaseMappings(string value)
    {
        Assert.Throws<ArgumentException>(() => new CountryCode(value));
        Assert.Throws<BbanFormatException>(() => Bban.Parse(value, "1234"));
        Assert.False(Bban.TryParse(value, "1234", out var bban));
        Assert.Null(bban);
    }

    /// <summary>Checks normalization and value equality without requiring ISO assignment.</summary>
    [Fact]
    public void CountryCodeNormalizesAndUsesValueEquality()
    {
        var first = new CountryCode(" z\u00a0z ");
        var second = new CountryCode("ZZ");

        Assert.Equal("ZZ", first.Value);
        Assert.Equal("ZZ", first.ToString());
        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, new CountryCode("YY"));
        Assert.False(Country.IsAssigned(first.Value));
    }

    /// <summary>Checks that all two-letter ASCII codes are accepted and normalized.</summary>
    [Fact]
    public void CountryCodeAcceptsEveryTwoLetterAsciiCode()
    {
        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var expected = string.Concat(first, second);
                var code = new CountryCode(expected.ToLowerInvariant());

                Assert.Equal(expected, code.Value);
            }
        }
    }

    /// <summary>Checks rejection of malformed country codes.</summary>
    /// <param name="value">The malformed code to reject.</param>
    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("A")]
    [InlineData("ABC")]
    [InlineData("A1")]
    [InlineData("ÉA")]
    public void CountryCodeRejectsMalformedValues(string value)
    {
        var exception = Assert.Throws<ArgumentException>(() => new CountryCode(value));
        Assert.Equal("value", exception.ParamName);
    }

    /// <summary>Checks rejection of a null country code.</summary>
    [Fact]
    public void CountryCodeRejectsNull()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => new CountryCode(null!));
        Assert.Equal("value", exception.ParamName);
    }
}
