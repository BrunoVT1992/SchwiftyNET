using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class IbanSpecificationValidationTests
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

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void IbanCountryMetadataUsesMatchingSpecification(bool inSepaZone, bool aspirational)
    {
        var specification = new IbanSpecification(
            "ZZ", "15!n", 15, "ZZ2!n15!n", 19, inSepaZone, aspirational: aspirational);
        var iban = Iban.FromBban(new Bban("ZZ", "123456789012345"), specification);

        Assert.Equal(inSepaZone, iban.IsInSepaZone(specification));
        Assert.Equal(aspirational, iban.IsAspirational(specification));
    }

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
    }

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

    [Fact]
    public void VariableLengthAndAlphanumericComponentsAreMatchedAcrossTheFullBban()
    {
        var spec = new IbanSpecification("ZZ", "2a3c", 4, "ZZ2!n2a3c", 8, false);

        new Bban("ZZ", "A1B2").Validate(spec);
        new Bban("ZZ", "AB12").Validate(spec);
        Assert.Throws<BbanFormatException>(() => new Bban("ZZ", "1234").Validate(spec));
        Assert.Throws<BbanFormatException>(() => new Bban("ZZ", "AB123").Validate(spec));
    }

    [Theory]
    [InlineData("n")]
    [InlineData("0!n")]
    [InlineData("3!")]
    [InlineData("3!x")]
    [InlineData("3!n!")]
    [InlineData("999999999999999999999999!n")]
    public void InvalidFormatSpecificationsFailExplicitly(string format)
    {
        Assert.Throws<ArgumentException>(() => new IbanSpecification("ZZ", format, 3, "ZZ2!n3!n", 7, false));
    }

    [Fact]
    public void ComponentAccessRejectsInvalidComponentAndNullSpecification()
    {
        var bban = new Bban("DE", "370400440532013000");

        Assert.Throws<ArgumentOutOfRangeException>(() => bban.GetComponent(NumericSpecification, (BbanComponent)999));
        Assert.Throws<ArgumentNullException>(() => bban.Validate(null!));
        Assert.Throws<ArgumentNullException>(() => Iban.TryParse(null, null!, out _));
    }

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

    [Fact]
    public void BbanParsingRejectsNullSpecification()
    {
        Assert.Throws<ArgumentNullException>(() => Bban.Parse("ZZ", "1234", null!));
        Assert.Throws<ArgumentNullException>(() => Bban.TryParse(null, null, null!, out _));
    }
}
