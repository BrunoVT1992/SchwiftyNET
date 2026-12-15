using System.Globalization;
using System.Numerics;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks ISO 7064 IBAN check-digit calculation and validation (README: IbanCheckDigits).</summary>
public sealed class IbanCheckDigitsTests
{
    /// <summary>Checks calculated check digits against an independent big-integer calculation for every two-letter country code and several BBAN lengths.</summary>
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

    /// <summary>Checks that <c>Calculate</c> returns the known check digits 89 for the German reference account.</summary>
    [Fact]
    public void CalculateReturnsKnownGermanCheckDigits()
    {
        Assert.Equal("89", IbanCheckDigits.Calculate("DE", "370400440532013000"));
    }

    /// <summary>Checks that <c>Calculate</c> returns the highest and lowest possible check digits, 98 and 02.</summary>
    /// <param name="bban">A BBAN whose remainder lies on a boundary.</param>
    /// <param name="expected">The expected check digits.</param>
    [Theory]
    [InlineData("00048", "98")]
    [InlineData("00030", "02")]
    public void CalculateHandlesRemainderBoundaries(string bban, string expected)
    {
        Assert.Equal(expected, IbanCheckDigits.Calculate("DE", bban));
    }

    /// <summary>Checks that <c>IsValid</c> rejects the check digits 00, 01 and 99, although they leave the same remainder as 97, 98 and 02.</summary>
    /// <param name="alias">An IBAN with the rejected check digits.</param>
    /// <param name="canonical">The same IBAN with the valid check digits.</param>
    [Theory]
    [InlineData("DE0000066", "DE9700066")]
    [InlineData("DE0100048", "DE9800048")]
    [InlineData("DE9900030", "DE0200030")]
    public void IsValidRejectsNoncanonicalAliasesWithIdenticalRemainders(string alias, string canonical)
    {
        Assert.True(IbanCheckDigits.IsValid(canonical));
        Assert.False(IbanCheckDigits.IsValid(alias));
    }

    /// <summary>Checks that calculation and validation handle a 64-character BBAN.</summary>
    [Fact]
    public void CalculateAndIsValidHandleLongInputs()
    {
        var bban = new string('0', 64);
        var iban = string.Concat("DE", IbanCheckDigits.Calculate("DE", bban), bban);

        Assert.True(IbanCheckDigits.IsValid(iban));
    }

    /// <summary>Checks that <c>IsValid</c> removes white space and uppercases letters before validating.</summary>
    /// <param name="iban">A valid IBAN with spaces or lowercase letters.</param>
    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00")]
    [InlineData("de89\u00a03704 0044 0532 0130 00")]
    public void IsValidAcceptsNormalizedValidIban(string iban)
    {
        Assert.True(IbanCheckDigits.IsValid(iban));
    }

    /// <summary>Checks that <c>IsValid</c> rejects wrong check digits, a non-alphanumeric character and fullwidth letters.</summary>
    /// <param name="iban">The invalid IBAN.</param>
    [Theory]
    [InlineData("DE00 3704 0044 0532 0130 00")]
    [InlineData("DE01 3704 0044 0532 0130 00")]
    [InlineData("DE99 3704 0044 0532 0130 00")]
    [InlineData("DE89 3704 0044 0532 0130 0!")]
    [InlineData("ＤＥ89 3704 0044 0532 0130 00")]
    public void IsValidRejectsInvalidChecksumsAndNonAsciiStructure(string iban)
    {
        Assert.False(IbanCheckDigits.IsValid(iban));
    }

    /// <summary>Checks that <c>Calculate</c> rejects a sharp s instead of expanding it to SS, and names the <c>bban</c> parameter.</summary>
    [Fact]
    public void CalculateRejectsUnicodeUppercaseExpansion()
    {
        var exception = Assert.Throws<ArgumentException>(() => IbanCheckDigits.Calculate("DE", "ß"));

        Assert.Equal("bban", exception.ParamName);
    }

    /// <summary>Checks that <c>Calculate</c> rejects a malformed country code and a malformed or empty BBAN, and names the offending parameter.</summary>
    /// <param name="countryCode">The country code passed to <c>Calculate</c>.</param>
    /// <param name="bban">The BBAN passed to <c>Calculate</c>.</param>
    /// <param name="parameterName">The parameter name expected on the exception.</param>
    [Theory]
    [InlineData("USA", "123", "countryCode")]
    [InlineData("DE", "AB!", "bban")]
    [InlineData("DE", "", "bban")]
    public void CalculateRejectsInvalidInputs(string countryCode, string bban, string parameterName)
    {
        var exception = Assert.Throws<ArgumentException>(() => IbanCheckDigits.Calculate(countryCode, bban));
        Assert.Equal(parameterName, exception.ParamName);
    }

    /// <summary>Checks that <c>Calculate</c> and <c>IsValid</c> throw <see cref="ArgumentNullException"/> for null arguments.</summary>
    [Fact]
    public void NullArgumentsThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.Calculate(null!, "123"));
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.Calculate("DE", null!));
        Assert.Throws<ArgumentNullException>(() => IbanCheckDigits.IsValid(null!));
    }

    /// <summary>Checks that <c>IsValid</c> returns false, without throwing, for input that is too short to be an IBAN.</summary>
    /// <param name="iban">The input that is too short.</param>
    [Theory]
    [InlineData("")]
    [InlineData("D")]
    [InlineData("DE8")]
    public void IsValidReturnsFalseForShortInputs(string iban)
    {
        Assert.False(IbanCheckDigits.IsValid(iban));
    }
}
