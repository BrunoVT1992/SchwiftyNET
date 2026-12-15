using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks IBAN construction from a BBAN and the calculated ISO 7064 check digits (README: Iban, Construction).</summary>
public sealed class IbanFromBbanTests
{
    /// <summary>Checks that <c>Iban.FromBban</c> calculates the check digits and rejects a country code that differs from the BBAN's country.</summary>
    [Fact]
    public void FromBbanCalculatesDigitsAndValidatesCountry()
    {
        var bban = new Bban("de", "3704 0044 0532 0130 00");

        var iban = Iban.FromBban("DE", bban);

        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban("AT", bban));
    }

    /// <summary>Checks every pinned upstream BBAN-to-IBAN normalization vector through both construction overloads.</summary>
    /// <param name="country">The source country input.</param>
    /// <param name="body">The source BBAN input.</param>
    /// <param name="expected">The independently expected IBAN.</param>
    [Theory]
    [InlineData("DE", "370400440532013000", "DE89370400440532013000")]
    [InlineData("DE", "3704 0044 0532 0130 00", "DE89370400440532013000")]
    [InlineData("de", "370400440532013000", "DE89370400440532013000")]
    [InlineData("BE", "5390 0754 7034", "BE68539007547034")]
    public void FromBbanMatchesEverySourceNormalizationVector(string country, string body, string expected)
    {
        var bban = Bban.Parse(country, body);
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        Assert.Equal(expected, Iban.FromBban(country, bban).Value);
        Assert.Equal(expected, Iban.FromBban(bban, specification).Value);
        Assert.Equal(expected, IbanSpecificationRegistry.Default.ParseIban(expected).Value);
    }

    /// <summary>Checks both inclusive generic construction length limits and their adjacent rejected lengths.</summary>
    /// <param name="length">The total IBAN length, including country and ISO digits.</param>
    /// <param name="valid">Whether the total length is within the generic envelope.</param>
    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(34, true)]
    [InlineData(35, false)]
    public void FromBbanEnforcesGenericEnvelopeBoundaries(int length, bool valid)
    {
        var bban = new Bban("ZZ", new string('0', length - 4));
        if (!valid)
        {
            Assert.Throws<IbanFormatException>(() => Iban.FromBban("ZZ", bban));
            return;
        }

        var iban = Iban.FromBban("zz", bban);
        Assert.Equal(length, iban.Length);
        Assert.Equal(bban, iban.Bban);
        Assert.True(IbanCheckDigits.IsValid(iban.Value));
        Assert.True(Iban.TryParse(iban.Value, out var parsed));
        Assert.Equal(iban, parsed);
        Assert.False(IbanSpecificationRegistry.Default.TryParseIban(iban.Value, out var unlisted));
        Assert.Null(unlisted);
    }

    /// <summary>Checks malformed and mismatched construction countries without changing the supplied BBAN.</summary>
    /// <param name="country">The invalid or mismatched country input.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("D")]
    [InlineData("DEU")]
    [InlineData("D1")]
    [InlineData("D\u00e9")]
    [InlineData("AT")]
    public void FromBbanRejectsInvalidCountryCombinations(string country)
    {
        var bban = new Bban("DE", "370400440532013000");
        Assert.Throws<IbanFormatException>(() => Iban.FromBban(country, bban));
        Assert.Equal("DE", bban.CountryCode.Value);
        Assert.Equal("370400440532013000", bban.Value);
    }

    /// <summary>Checks exact null dependency errors for both BBAN-to-IBAN overloads.</summary>
    [Fact]
    public void FromBbanRejectsNullDependenciesExplicitly()
    {
        var bban = new Bban("DE", "370400440532013000");
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(null!, bban)).ParamName);
        Assert.Equal("bban", Assert.Throws<ArgumentNullException>(() => Iban.FromBban("DE", null!)).ParamName);
        Assert.Equal("bban", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(null!, specification)).ParamName);
        Assert.Equal("specification", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(bban, null!)).ParamName);
    }
}
