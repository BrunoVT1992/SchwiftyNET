using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "IbanSpecification, ComponentRange, BbanComponent".</summary>
public sealed class IbanSpecificationExamples
{
    /// <summary>A specification describes the IBAN and BBAN layout of one country.</summary>
    [Fact]
    public void ConstructorDescribesACountryLayout()
    {
        var specification = new IbanSpecification(
            "zz", "2!n3!a10!n", 15, "ZZ2!n2!n3!a10!n", 19, inSepaZone: true,
            positions: new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.CurrencyCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            },
            defaults: new Dictionary<string, string> { ["default_currency_code"] = "EUR" });

        Assert.Equal(new CountryCode("ZZ"), specification.CountryCode);
        Assert.Equal("2!n3!a10!n", specification.BbanFormat);
        Assert.Equal(15, specification.BbanLength);
        Assert.Equal("ZZ2!n2!n3!a10!n", specification.IbanFormat);
        Assert.Equal(19, specification.IbanLength);
        Assert.True(specification.InSepaZone);
        Assert.Equal(new ComponentRange(2, 5), specification.Positions[BbanComponent.CurrencyCode]);
        Assert.Equal("EUR", specification.Defaults["default_currency_code"]);
        Assert.False(specification.Aspirational);
        Assert.True(specification.HasPositions);
    }

    /// <summary>Without explicit lookup components, the bank lookup key is the bank code.</summary>
    [Fact]
    public void BankCodeIsTheDefaultLookupComponent()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);

        Assert.Equal([BbanComponent.BankCode], specification.BicLookupComponents);
        Assert.False(specification.HasPositions);
    }

    /// <summary>The built-in German layout has an eight-digit bank code and a ten-digit account code.</summary>
    [Fact]
    public void BuiltInGermanLayoutDescribesBankAndAccountCode()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;

        Assert.Equal("8!n10!n", german.BbanFormat);
        Assert.Equal(18, german.BbanLength);
        Assert.Equal(22, german.IbanLength);
        Assert.True(german.InSepaZone);
        Assert.Equal(new ComponentRange(0, 8), german.Positions[BbanComponent.BankCode]);
        Assert.Equal(new ComponentRange(8, 18), german.Positions[BbanComponent.AccountCode]);
    }

    /// <summary>
    /// A BBAN format is a sequence of <c>length[!]type</c> segments: <c>n</c> digits, <c>a</c> letters,
    /// <c>c</c> letters or digits; <c>!</c> means exactly that many characters, otherwise 1 to that many.
    /// </summary>
    /// <param name="format">The BBAN format expression.</param>
    /// <param name="length">The required BBAN length.</param>
    /// <param name="value">The BBAN to validate.</param>
    /// <param name="matches">Whether the BBAN matches the format.</param>
    [Theory]
    [InlineData("4!n", 4, "1234", true)]
    [InlineData("4!n", 4, "12A4", false)]
    [InlineData("4!a", 4, "ABCD", true)]
    [InlineData("4!a", 4, "AB1D", false)]
    [InlineData("4!c", 4, "A1B2", true)]
    [InlineData("4!n", 4, "123", false)]
    [InlineData("4c2!n", 4, "AB12", true)]
    [InlineData("4c2!n", 4, "ABCD", false)]
    public void BbanFormatSegmentsRestrictTheCharacters(string format, int length, string value, bool matches)
    {
        var specification = new IbanSpecification("ZZ", format, length, "ZZ2!n" + format, length + 4, false);

        Assert.Equal(matches, Bban.TryParse("ZZ", value, specification, out _));
    }

    /// <summary>A component range is zero-based and end-exclusive; <c>(0, 0)</c> means "no position".</summary>
    [Fact]
    public void ComponentRangeIsZeroBasedAndEndExclusive()
    {
        var range = new ComponentRange(8, 18);

        Assert.Equal(8, range.Start);
        Assert.Equal(18, range.End);
        Assert.Equal(10, range.Length);
        Assert.False(range.IsEmpty);
        Assert.True(new ComponentRange(0, 0).IsEmpty);
        Assert.Throws<ArgumentOutOfRangeException>(() => new ComponentRange(5, 2));
    }

    /// <summary><see cref="BbanComponent"/> names the parts a BBAN layout can contain.</summary>
    [Fact]
    public void BbanComponentNamesTheParts()
    {
        Assert.Equal(
            [
                "AccountId", "AccountType", "AccountCode", "AccountHolderId",
                "CurrencyCode", "BankCode", "BranchCode", "NationalChecksumDigits"
            ],
            Enum.GetNames<BbanComponent>());
    }

    /// <summary>The constructor rejects inconsistent lengths, formats, country codes and positions.</summary>
    [Fact]
    public void ConstructorRejectsInconsistentInput()
    {
        var outsideTheBban = new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 5) };

        Assert.Throws<ArgumentOutOfRangeException>(() => new IbanSpecification("ZZ", "2!n", 2, "ZZ2!n2!n", 7, false));
        Assert.Throws<ArgumentException>(() => new IbanSpecification("ZZ", "2!x", 2, "ZZ2!n2!x", 6, false));
        Assert.Throws<ArgumentException>(() => new IbanSpecification("Z", "2!n", 2, "ZZ2!n2!n", 6, false));
        Assert.Throws<ArgumentException>(() => new IbanSpecification("ZZ", "2!n", 2, "ZZ2!n2!n", 6, false, outsideTheBban));
    }

    /// <summary>Territory aliases keep the IBAN format prefix of their source, such as FR for French Guiana.</summary>
    [Fact]
    public void TerritoryAliasesKeepTheirSourceFormatPrefix()
    {
        var frenchGuiana = IbanSpecificationRegistry.Default.GetSpecification("GF")!;

        Assert.StartsWith("FR", frenchGuiana.IbanFormat);
        Assert.Equal(new CountryCode("GF"), frenchGuiana.CountryCode);
    }

    /// <summary>Niger's descriptive IBAN format is preserved verbatim; validation uses the BBAN format and lengths.</summary>
    [Fact]
    public void NigerDescriptiveIbanFormatIsPreserved()
    {
        var niger = IbanSpecificationRegistry.Default.GetSpecification("NE")!;

        Assert.Equal("NE2!n22!n", niger.IbanFormat);
        Assert.Equal("2!a22!n", niger.BbanFormat);
        Assert.Equal(24, niger.BbanLength);
        Assert.Equal(28, niger.IbanLength);
    }
}
