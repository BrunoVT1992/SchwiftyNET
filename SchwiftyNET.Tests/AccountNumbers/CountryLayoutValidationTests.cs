using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks IBAN and BBAN validation against a country specification (README: Validation levels, level 2).</summary>
public sealed class CountryLayoutValidationTests
{
    private static readonly IbanSpecification NumericSpecification = new(
        "DE",
        "8!n10!n",
        18,
        "DE2!n8!n10!n",
        22,
        true,
        new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 8),
            [BbanComponent.AccountCode] = new(8, 18)
        });

    /// <summary>Checks that parsing an IBAN with a specification validates the layout and exposes its components, with an empty string for a component without a position.</summary>
    [Fact]
    public void ParseWithSpecificationValidatesFormatAndExposesComponents()
    {
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00", NumericSpecification);

        Assert.Equal("37040044", iban.GetComponent(NumericSpecification, BbanComponent.BankCode));
        Assert.Equal("0532013000", iban.GetComponent(NumericSpecification, BbanComponent.AccountCode));
        Assert.Equal(string.Empty, iban.GetComponent(NumericSpecification, BbanComponent.BranchCode));
        Assert.True(Iban.TryParse(iban.Value, NumericSpecification, out var parsed));
        Assert.Equal(iban, parsed);
    }

    /// <summary>Checks that layout validation rejects IBANs with correct check digits but the wrong character format, length or country.</summary>
    [Fact]
    public void CountrySpecificValidationRejectsChecksumCorrectButInvalidFormatAndLength()
    {
        var wrongFormat = Iban.FromBban("DE", new Bban("DE", "A70400440532013000"));
        var wrongLength = Iban.FromBban("DE", new Bban("DE", "37040044053201300"));
        var wrongCountry = Iban.FromBban("FR", new Bban("FR", "370400440532013000"));

        Assert.Throws<IbanFormatException>(() => Iban.Parse(wrongFormat.Value, NumericSpecification));
        Assert.False(Iban.TryParse(wrongFormat.Value, NumericSpecification, out var rejected));
        Assert.Null(rejected);
        Assert.Throws<IbanFormatException>(() => wrongLength.Validate(NumericSpecification));
        Assert.Throws<IbanFormatException>(() => wrongCountry.Validate(NumericSpecification));
        Assert.Throws<BbanFormatException>(() => wrongFormat.Bban.Validate(NumericSpecification));
        Assert.Throws<BbanFormatException>(() => wrongCountry.Bban.Validate(NumericSpecification));
    }

    /// <summary>Checks country metadata for both account number types and every flag combination.</summary>
    /// <param name="inSepaZone">The expected SEPA-zone status.</param>
    /// <param name="aspirational">The expected aspirational-layout status.</param>
    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void AccountNumberCountryMetadataUsesMatchingSpecification(bool inSepaZone, bool aspirational)
    {
        var specification = new IbanSpecification(
            "ZZ", "15!n", 15, "ZZ2!n15!n", 19, inSepaZone, aspirational: aspirational);
        var iban = Iban.FromBban(new Bban("ZZ", "123456789012345"), specification);

        AccountNumber[] accounts = [iban, iban.Bban];
        foreach (var account in accounts)
        {
            Assert.Equal(inSepaZone, account.IsInSepaZone(specification));
            Assert.Equal(aspirational, account.IsAspirational(specification));
        }
    }

    /// <summary>Checks that country metadata rejects invalid specifications for both account number types.</summary>
    [Fact]
    public void IbanCountryMetadataRejectsNullMismatchedAndInvalidSpecifications()
    {
        var iban = Iban.FromBban("ZZ", new Bban("ZZ", "A23456789012345"));
        var otherCountry = new IbanSpecification("YY", "15!c", 15, "YY2!n15!c", 19, true);
        var wrongFormat = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, true);

        Assert.Throws<ArgumentNullException>(() => iban.IsInSepaZone(null!));
        Assert.Throws<ArgumentNullException>(() => iban.IsAspirational(null!));
        Assert.Throws<IbanFormatException>(() => iban.IsInSepaZone(otherCountry));
        Assert.Throws<IbanFormatException>(() => iban.IsAspirational(otherCountry));
        Assert.Throws<IbanFormatException>(() => iban.IsInSepaZone(wrongFormat));
        Assert.Throws<IbanFormatException>(() => iban.IsAspirational(wrongFormat));
        Assert.Throws<ArgumentNullException>(() => iban.Bban.IsInSepaZone(null!));
        Assert.Throws<ArgumentNullException>(() => iban.Bban.IsAspirational(null!));
        Assert.Throws<BbanFormatException>(() => iban.Bban.IsInSepaZone(otherCountry));
        Assert.Throws<BbanFormatException>(() => iban.Bban.IsAspirational(otherCountry));
        Assert.Throws<BbanFormatException>(() => iban.Bban.IsInSepaZone(wrongFormat));
        Assert.Throws<BbanFormatException>(() => iban.Bban.IsAspirational(wrongFormat));
    }

    /// <summary>Checks that <c>Iban.FromBban</c> with a specification builds a valid IBAN and rejects a BBAN with the wrong format or country.</summary>
    [Fact]
    public void FromBbanWithSpecificationRejectsInvalidFormatAndCountry()
    {
        var bban = new Bban("DE", "370400440532013000");
        var result = Iban.FromBban(bban, NumericSpecification);

        Assert.Equal("DE89370400440532013000", result.Value);
        Assert.Throws<IbanFormatException>(() =>
            Iban.FromBban(new Bban("DE", "A70400440532013000"), NumericSpecification));
        Assert.Throws<IbanFormatException>(() =>
            Iban.FromBban(new Bban("FR", bban.Value), NumericSpecification));
    }

    /// <summary>Checks that component access rejects an undefined component, and that validation and parsing reject a null specification.</summary>
    [Fact]
    public void ComponentAccessRejectsInvalidComponentAndNullSpecification()
    {
        var bban = new Bban("DE", "370400440532013000");

        Assert.Throws<ArgumentOutOfRangeException>(() => bban.GetComponent(NumericSpecification, (BbanComponent)999));
        Assert.Throws<ArgumentNullException>(() => bban.Validate(null!));
        Assert.Throws<ArgumentNullException>(() => Iban.TryParse(null, null!, out _));
    }

    /// <summary>Checks that BBAN parsing with a specification accepts a matching value and rejects a wrong character, length or country.</summary>
    /// <param name="countryCode">The country code of the supplied layout.</param>
    /// <param name="format">The four-character BBAN format expression.</param>
    /// <param name="valid">A BBAN that matches the format.</param>
    /// <param name="invalid">A BBAN that does not match the format.</param>
    [Theory]
    [InlineData("ZZ", "4!n", "1234", "12A4")]
    [InlineData("YY", "4!c", "AB12", "AB1!")]
    public void BbanParseWithSpecificationValidatesEachSuppliedLayout(
        string countryCode, string format, string valid, string invalid)
    {
        var specification = new IbanSpecification(countryCode, format, 4, countryCode + "2!n" + format, 8, false);

        Assert.Equal(valid, Bban.Parse(countryCode, valid, specification).Value);
        Assert.True(Bban.TryParse(countryCode, valid, specification, out var parsed));
        Assert.Equal(valid, parsed!.Value);
        Assert.Throws<BbanFormatException>(() => Bban.Parse(countryCode, invalid, specification));
        Assert.False(Bban.TryParse(countryCode, invalid, specification, out var rejected));
        Assert.Null(rejected);
        Assert.False(Bban.TryParse(countryCode, "123", specification, out _));
        Assert.False(Bban.TryParse("XX", valid, specification, out _));
        Assert.Throws<BbanFormatException>(() => Bban.Parse("XX", valid, specification));
    }

    /// <summary>Checks that <c>Bban.TryParse</c> with a specification returns false and a null result for a null or empty country code or value.</summary>
    /// <param name="countryCode">The country code to parse, or null.</param>
    /// <param name="value">The BBAN value to parse, or null.</param>
    [Theory]
    [InlineData(null, "1234")]
    [InlineData("", "1234")]
    [InlineData("ZZ", null)]
    [InlineData("ZZ", "")]
    public void BbanTryParseWithSpecificationReturnsFalseForNullOrEmptyInput(string? countryCode, string? value)
    {
        var specification = new IbanSpecification("ZZ", "4!n", 4, "ZZ2!n4!n", 8, false);

        Assert.False(Bban.TryParse(countryCode, value, specification, out var bban));
        Assert.Null(bban);
    }

    /// <summary>Checks that BBAN parsing throws for a null specification, also from <c>TryParse</c>.</summary>
    [Fact]
    public void BbanParsingRejectsNullSpecification()
    {
        Assert.Throws<ArgumentNullException>(() => Bban.Parse("ZZ", "1234", null!));
        Assert.Throws<ArgumentNullException>(() => Bban.TryParse(null, null, null!, out _));
    }
}
