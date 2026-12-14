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

    [Theory]
    [InlineData("1", "23")]
    [InlineData("01023", "")]
    [InlineData(" 0 1 0 2 3 ", "  ")]
    public void FromComponentsPadsValuesAndSplitsCombinedBankAndBranchCodes(string bank, string branch)
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            });
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = bank,
            [BbanComponent.BranchCode] = branch,
            [BbanComponent.AccountCode] = "123"
        };

        var bban = Bban.FromComponents(specification, components);
        var iban = Iban.FromComponents(specification, components);

        Assert.Equal("010230000000123", bban.Value);
        Assert.Equal(bban, iban.Bban);
        Assert.Equal(iban, Iban.Parse(iban.Value, specification));
    }

    [Fact]
    public void FromComponentsSupportsEveryComponentAndFillsUnusedPositionsWithZeros()
    {
        var components = Enum.GetValues<BbanComponent>();
        var positions = components.Select((component, index) => (component, index))
            .ToDictionary(item => item.component, item => new ComponentRange(item.index * 2, item.index * 2 + 2));
        var specification = new IbanSpecification("BE", "18!n", 18, "BE2!n18!n", 22, false, positions);
        var values = components.ToDictionary(component => component, _ => " 1 ");
        var expectedChecksum = SchwiftyNET.Tools.NationalChecksum.Calculate("BE",
            components.Where(component => component != BbanComponent.NationalChecksumDigits)
                .ToDictionary(component => component, _ => "01"));

        var bban = Bban.FromComponents(specification, values);

        foreach (var component in components)
        {
            Assert.Equal(component == BbanComponent.NationalChecksumDigits ? expectedChecksum : "01",
                bban.GetComponent(specification, component));
        }

        Assert.EndsWith("00", bban.Value);
        Assert.Equal(bban, Iban.FromComponents(specification, values).Bban);
    }

    [Fact]
    public void FromComponentsRejectsUnsupportedLayoutsAndInvalidValues()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.BranchCode] = new(2, 5),
            [BbanComponent.AccountCode] = new(5, 15)
        };
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false, positions);
        var empty = new Dictionary<BbanComponent, string>();
        var noPositions = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var overlapping = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 3),
                [BbanComponent.BranchCode] = new(2, 5)
            });

        Assert.Throws<ArgumentNullException>(() => Bban.FromComponents(null!, empty));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents(specification, null!));
        Assert.Equal("000000000000000", Bban.FromComponents(specification, empty).Value);
        Assert.Equal("000000000000000", Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = " " }).Value);
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(noPositions, empty));
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(overlapping, empty));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [(BbanComponent)999] = "1" }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = null! }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = "1" }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "123456" }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "12345",
                [BbanComponent.BranchCode] = "9"
            }));
        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "AB" }));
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
