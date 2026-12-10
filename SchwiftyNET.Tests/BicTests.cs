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
}
