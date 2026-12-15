using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "IbanCheckDigits".</summary>
public sealed class IbanCheckDigitsExamples
{
    /// <summary><c>Calculate</c> returns the two ISO 7064 check digits for a country code and BBAN.</summary>
    [Fact]
    public void CalculateReturnsTheTwoCheckDigits()
    {
        Assert.Equal("89", IbanCheckDigits.Calculate("DE", "370400440532013000"));
        Assert.Equal("89", IbanCheckDigits.Calculate("de", "3704 0044 0532 0130 00"));
    }

    /// <summary><c>IsValid</c> checks the structure and the check digits, not the country layout.</summary>
    [Fact]
    public void IsValidChecksStructureAndCheckDigitsOnly()
    {
        var tooShortForGermany = "DE" + IbanCheckDigits.Calculate("DE", "12345678901") + "12345678901";

        Assert.True(IbanCheckDigits.IsValid("DE89370400440532013000"));
        Assert.True(IbanCheckDigits.IsValid(tooShortForGermany));
        Assert.False(IbanCheckDigits.IsValid("DE88370400440532013000"));
        Assert.False(IbanCheckDigits.IsValid("DE89"));
    }

    /// <summary>
    /// The check digits <c>00</c>, <c>01</c> and <c>99</c> are rejected, although they leave the same
    /// remainder as the valid digits <c>97</c>, <c>98</c> and <c>02</c>.
    /// </summary>
    /// <param name="valid">An IBAN with the valid check digits.</param>
    /// <param name="rejected">The same IBAN with the equivalent rejected check digits.</param>
    [Theory]
    [InlineData("DE97370400440000000060", "DE00370400440000000060")]
    [InlineData("DE98370400440000000042", "DE01370400440000000042")]
    [InlineData("DE02370400440000000024", "DE99370400440000000024")]
    public void IsValidRejectsTheCheckDigits00And01And99(string valid, string rejected)
    {
        Assert.True(IbanCheckDigits.IsValid(valid));
        Assert.False(IbanCheckDigits.IsValid(rejected));
    }
}
