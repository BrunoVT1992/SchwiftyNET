using System.Globalization;
using System.Numerics;
using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public class IbanCheckDigitsTests
{
    [Fact]
    public void CalculateMatchesBigIntegerReferenceForEveryAsciiCountryCodeAndMultipleLengths()
    {
        const string alphabet = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        int[] lengths = [1, 15, 30, 64];
        var random = new Random(173);

        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var country = string.Concat(first, second);
                foreach (var length in lengths)
                {
                    var bban = new string(Enumerable.Range(0, length)
                        .Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
                    var rearranged = bban + country + "00";
                    var numeric = string.Concat(rearranged.Select(character =>
                        character <= '9'
                            ? character.ToString()
                            : (character - 'A' + 10).ToString(CultureInfo.InvariantCulture)));
                    var expected = (98 - (int)(BigInteger.Parse(numeric, CultureInfo.InvariantCulture) % 97))
                        .ToString("D2", CultureInfo.InvariantCulture);

                    var actual = IbanCheckDigits.Calculate(country, bban);
                    Assert.Equal(expected, actual);
                    Assert.True(IbanCheckDigits.IsValid(country + actual + bban));
                    var wrongDigits = int.Parse(actual, CultureInfo.InvariantCulture) == 98 ? "02" : "98";
                    Assert.False(IbanCheckDigits.IsValid(country + wrongDigits + bban));
                }
            }
        }
    }

    [Fact]
    public void Calculate_ReturnsKnownGermanCheckDigits()
    {
        Assert.Equal("89", IbanCheckDigits.Calculate("DE", "370400440532013000"));
    }

    [Theory]
    [InlineData("00048", "98")]
    [InlineData("00030", "02")]
    public void Calculate_HandlesRemainderBoundaries(string bban, string expected)
    {
        Assert.Equal(expected, IbanCheckDigits.Calculate("DE", bban));
    }

    [Theory]
    [InlineData("DE0000066", "DE9700066")]
    [InlineData("DE0100048", "DE9800048")]
    [InlineData("DE9900030", "DE0200030")]
    public void IsValid_RejectsNoncanonicalAliasesWithIdenticalRemainders(string alias, string canonical)
    {
        Assert.True(IbanCheckDigits.IsValid(canonical));
        Assert.False(IbanCheckDigits.IsValid(alias));
    }

    [Fact]
    public void CalculateAndIsValid_HandleLongInputs()
    {
        var bban = new string('0', 64);
        var iban = string.Concat("DE", IbanCheckDigits.Calculate("DE", bban), bban);

        Assert.True(IbanCheckDigits.IsValid(iban));
    }

    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("de89\u00a03704 0044 0532 0130 00")]
    public void IsValid_AcceptsNormalizedValidIban(string iban)
    {
        Assert.True(IbanCheckDigits.IsValid(iban));
    }

    [Theory]
    [InlineData("DE00 3704 0044 0532 0130 00")]
    [InlineData("DE01 3704 0044 0532 0130 00")]
    [InlineData("DE99 3704 0044 0532 0130 00")]
    [InlineData("DE89 3704 0044 0532 0130 0!")]
    [InlineData("ＤＥ89 3704 0044 0532 0130 00")]
    public void IsValid_RejectsInvalidChecksumsAndNonAsciiStructure(string iban)
    {
        Assert.False(IbanCheckDigits.IsValid(iban));
    }

    [Fact]
    public void Calculate_RejectsUnicodeUppercaseExpansion()
    {
        var exception = Assert.Throws<ArgumentException>(() => IbanCheckDigits.Calculate("DE", "ß"));

        Assert.Equal("bban", exception.ParamName);
    }

    [Theory]
    [InlineData("USA", "123", "countryCode")]
    [InlineData("DE", "AB!", "bban")]
    [InlineData("DE", "", "bban")]
    public void Calculate_RejectsInvalidInputs(string countryCode, string bban, string parameterName)
    {
        var exception = Assert.Throws<ArgumentException>(() => IbanCheckDigits.Calculate(countryCode, bban));
        Assert.Equal(parameterName, exception.ParamName);
    }

    [Fact]
    public void NullArgumentsThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.Calculate(null!, "123"));
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.Calculate("DE", null!));
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.IsValid(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("D")]
    [InlineData("DE8")]
    public void IsValid_ReturnsFalseForShortInputs(string iban)
    {
        Assert.False(IbanCheckDigits.IsValid(iban));
    }
}
