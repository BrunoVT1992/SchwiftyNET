using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class IbanAndBbanTests
{
    [Fact]
    public void Parse_NormalizesAndExposesComponentsAndFormatting()
    {
        var iban = Iban.Parse("de89\u00a03704 0044 0532 0130 00");

        Assert.Equal("DE", iban.CountryCode);
        Assert.Equal("89", iban.ChecksumDigits);
        Assert.Equal("370400440532013000", iban.Bban.Value);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Equal("DE89370400440532013000", iban.ToString());
    }

    [Fact]
    public void FromBban_CalculatesDigitsAndValidatesCountry()
    {
        var bban = new Bban("de", "3704 0044 0532 0130 00");

        var iban = Iban.FromBban("DE", bban);

        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban("AT", bban));
    }

    [Theory]
    [InlineData("DE00 3704 0044 0532 0130 00")]
    [InlineData("DE89 3704 0044 0532 0130 01")]
    [InlineData("DE89 3704 0044 0532 0130 000")]
    [InlineData("DE89 3704 0044 0532 0130 0!")]
    [InlineData("DE89")]
    public void Parse_ThrowsForInvalidIban(string value)
    {
        Assert.Throws<IbanFormatException>(() => Iban.Parse(value));
    }

    [Fact]
    public void TryParse_ReturnsFalseForInvalidOrNullInput()
    {
        Assert.False(Iban.TryParse(null, out var nullIban));
        Assert.Null(nullIban);
        Assert.False(Iban.TryParse("DE00 3704 0044 0532 0130 00", out var invalidIban));
        Assert.Null(invalidIban);
        Assert.True(Iban.TryParse("DE89 3704 0044 0532 0130 00", out var validIban));
        Assert.NotNull(validIban);
    }

    [Fact]
    public void Parse_ThrowsArgumentNullForNull()
    {
        Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!));
    }

    [Fact]
    public void EqualityAndOrderingUseCanonicalValues()
    {
        var first = Iban.Parse("de89 3704 0044 0532 0130 00");
        var second = Iban.Parse("DE89\u00a03704 0044 0532 0130 00");
        var later = Iban.FromBban("DE", new Bban("DE", "370400440532013001"));

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(Math.Sign(string.CompareOrdinal(first.Value, later.Value)), Math.Sign(first.CompareTo(later)));
    }

    [Fact]
    public void BbanNormalizesAndHasCountryScopedEquality()
    {
        var first = new Bban("de", "3704 0044");
        var same = new Bban("DE", "37040044");
        var otherCountry = new Bban("AT", "37040044");

        Assert.Equal(first, same);
        Assert.NotEqual(first, otherCountry);
        Assert.True(first == same);
        Assert.True(first != otherCountry);
        Assert.Equal("3704 0044", first.Formatted);
        Assert.Throws<BbanFormatException>(() => new Bban("DE", "3704!"));
        Assert.Throws<BbanFormatException>(() => new Bban("X", "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban(null!, "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban("DE", null!));
    }

    [Theory]
    [InlineData("", "1234", "countryCode")]
    [InlineData("DE", "", "value")]
    public void BbanRejectsEmptyArguments(string countryCode, string value, string parameterName)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Bban(countryCode, value));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(null, "1234")]
    [InlineData("", "1234")]
    [InlineData(" ", "1234")]
    [InlineData("Z", "1234")]
    [InlineData("ZZ", null)]
    [InlineData("ZZ", "")]
    [InlineData("ZZ", " ")]
    [InlineData("ZZ", "123!")]
    public void BbanTryParseReturnsFalseForInvalidInput(string? countryCode, string? value)
    {
        Assert.False(Bban.TryParse(countryCode, value, out var bban));
        Assert.Null(bban);
    }

    [Fact]
    public void BbanParseAndTryParseNormalizeValidInput()
    {
        var parsed = Bban.Parse("zz", "ab 123");

        Assert.Equal("ZZ", parsed.CountryCode);
        Assert.Equal("AB123", parsed.Value);
        Assert.True(Bban.TryParse("zz", "ab 123", out var result));
        Assert.Equal(parsed, result);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("ZZ", "123!"));
        Assert.Throws<ArgumentNullException>(() => Bban.Parse(null!, "123"));
        Assert.Throws<ArgumentException>(() => Bban.Parse("ZZ", ""));
    }
}
