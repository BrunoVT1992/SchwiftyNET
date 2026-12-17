using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks generic BBAN parsing (README: Bban).</summary>
public sealed class BbanParsingTests
{
    /// <summary>Checks that the BBAN constructor rejects an empty country code or value and names the offending parameter.</summary>
    /// <param name="countryCode">The country code passed to the constructor.</param>
    /// <param name="value">The BBAN value passed to the constructor.</param>
    /// <param name="parameterName">The parameter name expected on the exception.</param>
    [Theory]
    [InlineData("", "1234", "countryCode")]
    [InlineData("DE", "", "value")]
    public void BbanRejectsEmptyArguments(string countryCode, string value, string parameterName)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Bban(countryCode, value));

        Assert.Equal(parameterName, exception.ParamName);
    }

    /// <summary>Checks that <c>Bban.TryParse</c> returns false and a null result for null, empty, blank or malformed input.</summary>
    /// <param name="countryCode">The country code to parse, or null.</param>
    /// <param name="value">The BBAN value to parse, or null.</param>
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

    /// <summary>Checks that <c>Bban.Parse</c> and <c>Bban.TryParse</c> normalize valid input, and that <c>Parse</c> throws for invalid, null or empty input.</summary>
    [Fact]
    public void BbanParseAndTryParseNormalizeValidInput()
    {
        var parsed = Bban.Parse("zz", "ab 123");

        Assert.Equal(new CountryCode("ZZ"), parsed.CountryCode);
        Assert.Equal("AB123", parsed.Value);
        Assert.True(Bban.TryParse("zz", "ab 123", out var result));
        Assert.Equal(parsed, result);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("ZZ", "123!"));
        Assert.Throws<ArgumentNullException>(() => Bban.Parse(null!, "123"));
        Assert.Throws<ArgumentException>(() => Bban.Parse("ZZ", ""));
    }

    /// <summary>Checks that BBAN layout validation reports the country, length and format with their own messages.</summary>
    [Fact]
    public void ValidateReportsTheReasonInTheMessage()
    {
        var registry = IbanSpecificationRegistry.Default;
        var german = registry.GetSpecification("DE")!;

        Assert.Equal("BBAN country code FR does not match the DE specification.",
            Assert.Throws<BbanFormatException>(() => new Bban("FR", "370400440532013000").Validate(german)).Message);
        Assert.Equal("Invalid BBAN length 17 for DE; expected 18.",
            Assert.Throws<BbanFormatException>(() => new Bban("DE", "37040044053201300").Validate(german)).Message);
        Assert.Equal("BBAN does not match the format 8!n10!n of DE.",
            Assert.Throws<BbanFormatException>(() => new Bban("DE", "A70400440532013000").Validate(german)).Message);
        Assert.Equal("Unknown BBAN country code ZZ.",
            Assert.Throws<BbanFormatException>(() => registry.ParseBban("ZZ", "1")).Message);
    }
}
