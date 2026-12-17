using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Construction from components".</summary>
public sealed class ConstructionExamples
{
    private static readonly IbanSpecification Belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
    private static readonly IbanSpecification Norwegian = IbanSpecificationRegistry.Default.GetSpecification("NO")!;

    private static readonly IbanSpecification WithCurrencyDefault = new(
        "ZZ", "2!n3!a10!n", 15, "ZZ2!n2!n3!a10!n", 19, false,
        new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.CurrencyCode] = new(2, 5),
            [BbanComponent.AccountCode] = new(5, 15)
        },
        defaults: new Dictionary<string, string> { ["default_currency_code"] = "EUR" });

    /// <summary>Builds an IBAN from named components, including its national and ISO 7064 check digits.</summary>
    [Fact]
    public void FromComponentsBuildsAnIbanWithItsCheckDigits()
    {
        var created = Iban.FromComponents(
            Belgian,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "539",
                [BbanComponent.AccountCode] = "75470"
            });

        Assert.Equal("BE68539007547034", created.Value);
    }

    /// <summary><c>Bban.FromComponents</c> builds the BBAN part in the same way.</summary>
    [Fact]
    public void BbanFromComponentsBuildsTheBban()
    {
        var created = Bban.FromComponents(
            Belgian,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "539",
                [BbanComponent.AccountCode] = "75470"
            });

        Assert.Equal("539007547034", created.Value);
    }

    /// <summary>Values are normalized and left-padded with zeros.</summary>
    [Fact]
    public void ValuesAreNormalizedAndLeftPaddedWithZeros()
    {
        var created = Bban.FromComponents(
            WithCurrencyDefault,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = " 7 ",
                [BbanComponent.CurrencyCode] = "usd",
                [BbanComponent.AccountCode] = "1"
            });

        Assert.Equal("07USD0000000001", created.Value);
    }

    /// <summary>The caller's dictionary is never modified, and supplied checksum digits are replaced.</summary>
    [Fact]
    public void SuppliedChecksumDigitsAreReplacedInACopy()
    {
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "539",
            [BbanComponent.AccountCode] = "75470",
            [BbanComponent.NationalChecksumDigits] = "99"
        };

        var created = Iban.FromComponents(Belgian, components);

        Assert.Equal("BE68539007547034", created.Value);
        Assert.Equal("99", components[BbanComponent.NationalChecksumDigits]);
        Assert.Equal("75470", components[BbanComponent.AccountCode]);
    }

    /// <summary>A combined bank and branch value is split over both components.</summary>
    [Fact]
    public void CombinedBankAndBranchValueIsSplit()
    {
        var spanish = IbanSpecificationRegistry.Default.GetSpecification("ES")!;

        var created = Bban.FromComponents(
            spanish,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "21000418",
                [BbanComponent.AccountCode] = "0200051332"
            });

        Assert.Equal("2100", created.GetComponent(spanish, BbanComponent.BankCode));
        Assert.Equal("0418", created.GetComponent(spanish, BbanComponent.BranchCode));
        Assert.Equal("21000418450200051332", created.Value);
    }

    /// <summary>Country defaults fill omitted or empty components only; explicit values win.</summary>
    [Fact]
    public void CountryDefaultsFillOmittedComponentsOnly()
    {
        var omitted = Bban.FromComponents(
            WithCurrencyDefault,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "42", [BbanComponent.AccountCode] = "1" });
        var explicitValue = Bban.FromComponents(
            WithCurrencyDefault,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "42",
                [BbanComponent.CurrencyCode] = "USD",
                [BbanComponent.AccountCode] = "1"
            });

        Assert.Equal("42EUR0000000001", omitted.Value);
        Assert.Equal("42USD0000000001", explicitValue.Value);
        Assert.Equal("MUR", IbanSpecificationRegistry.Default.GetSpecification("MU")!.Defaults["default_currency_code"]);
    }

    /// <summary>The overloads that take a country code use the built-in specification registry.</summary>
    [Fact]
    public void FromComponentsAcceptsACountryCode()
    {
        var fromParts = Iban.FromComponents("ES", "2100", "0200051332", "0418");
        var fromDictionary = Bban.FromComponents("ES", new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "2100",
            [BbanComponent.BranchCode] = "0418",
            [BbanComponent.AccountCode] = "0200051332"
        });

        Assert.Equal("ES9121000418450200051332", fromParts.Value);
        Assert.Equal(fromParts.Bban, fromDictionary);
        Assert.Equal("370400440532013000", Bban.FromComponents("DE", "37040044", "532013000").Value);
        Assert.Throws<KeyNotFoundException>(() => Iban.FromComponents("US", "1", "1"));
    }

    /// <summary>By default, check digits embedded in other components are kept as given and nothing is verified.</summary>
    [Fact]
    public void EmbeddedDigitsAreKeptByDefault()
    {
        var created = Iban.FromComponents("DE", "10010010", "12345");

        Assert.Equal("DE40100100100000012345", created.Value);
        Assert.Equal(NationalChecksumStatus.Invalid, created.ValidateNationalChecksum(German));
    }

    /// <summary>With <c>repairNationalChecksum</c>, the method of the highest-ranked bank in the bank registry repairs the digits.</summary>
    [Fact]
    public void RepairSelectsTheChecksumMethodFromTheBankRegistry()
    {
        var repaired = Iban.FromComponents("DE", "10010010", "12345", repairNationalChecksum: true);
        var created = Iban.FromComponents(
            German,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "37040044",
                [BbanComponent.AccountCode] = "532013000"
            },
            repairNationalChecksum: true);

        Assert.Equal("DE67100100100000012344", repaired.Value);
        Assert.Equal(NationalChecksumStatus.Valid, repaired.ValidateNationalChecksum(German));

        Assert.Equal("DE89370400440532013000", created.Value);
        Assert.Equal(NationalChecksumStatus.Valid, created.ValidateNationalChecksum(German));
    }

    /// <summary>With <c>repairNationalChecksum</c>, embedded check digits are repaired, here the trailing Czech branch and account digits.</summary>
    [Fact]
    public void EmbeddedDigitsAreRepairedOnRequest()
    {
        var czech = IbanSpecificationRegistry.Default.GetSpecification("CZ")!;
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "0800",
            [BbanComponent.BranchCode] = "000010",
            [BbanComponent.AccountCode] = "2000145390"
        };

        Assert.Equal("CZ6508000000192000145399", Iban.FromComponents(czech, components, repairNationalChecksum: true).Value);
        Assert.Equal("2000145390", Iban.FromComponents(czech, components).GetComponent(czech, BbanComponent.AccountCode));
    }

    /// <summary>Poland's check digit overlaps the bank code and overwrites its last digit.</summary>
    [Fact]
    public void PolishChecksumOverwritesTheLastBankCodeDigit()
    {
        var polish = IbanSpecificationRegistry.Default.GetSpecification("PL")!;

        var created = Iban.FromComponents(
            polish,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "10901010",
                [BbanComponent.AccountCode] = "0000071219812874"
            });

        Assert.Equal("10901014", created.GetComponent(polish, BbanComponent.BankCode));
        Assert.Equal("PL61109010140000071219812874", created.Value);
    }

    /// <summary>A country without a national checksum is built without claiming verification.</summary>
    [Fact]
    public void CountriesWithoutNationalChecksumAreBuiltWithoutVerification()
    {
        var dutch = IbanSpecificationRegistry.Default.GetSpecification("NL")!;

        var created = Iban.FromComponents(
            dutch,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "ABNA",
                [BbanComponent.AccountCode] = "417164300"
            });

        Assert.Equal("NL91ABNA0417164300", created.Value);
        Assert.Equal(NationalChecksumStatus.NotApplicable, created.ValidateNationalChecksum(dutch));
    }

    /// <summary>An oversized or non-alphanumeric value, or a value for a component without a position, throws <see cref="ArgumentException"/>.</summary>
    [Fact]
    public void InvalidComponentValuesThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(
            Belgian, new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "5399" }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(
            Belgian, new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "5-9" }));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(
            Belgian, new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = "EUR" }));
    }

    /// <summary>An undefined component value throws <see cref="ArgumentOutOfRangeException"/>.</summary>
    [Fact]
    public void UndefinedComponentThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.FromComponents(
            Belgian, new Dictionary<BbanComponent, string> { [(BbanComponent)99] = "1" }));
    }

    /// <summary>A layout without positions, or with overlapping body ranges, throws <see cref="NotSupportedException"/>.</summary>
    [Fact]
    public void UnsupportedLayoutsThrowNotSupportedException()
    {
        var withoutPositions = IbanSpecificationRegistry.Default.GetSpecification("GW")!;
        var overlapping = new IbanSpecification(
            "ZZ", "15!n", 15, "ZZ2!n15!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 4),
                [BbanComponent.BranchCode] = new(2, 6)
            });

        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(withoutPositions, new Dictionary<BbanComponent, string>()));
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(overlapping, new Dictionary<BbanComponent, string>()));
    }

    /// <summary>
    /// When repairing, a layout with a national checksum field but no registered algorithm throws
    /// <see cref="NotSupportedException"/>; by default the supplied digits are kept.
    /// </summary>
    [Fact]
    public void UnregisteredChecksumMethodThrowsNotSupportedExceptionWhenRepairing()
    {
        var hungarian = IbanSpecificationRegistry.Default.GetSpecification("HU")!;
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "117",
            [BbanComponent.AccountCode] = "1",
            [BbanComponent.NationalChecksumDigits] = "7"
        };

        Assert.Throws<NotSupportedException>(() => Iban.FromComponents(hungarian, components, repairNationalChecksum: true));
        Assert.Equal("7", Iban.FromComponents(hungarian, components).GetComponent(hungarian, BbanComponent.NationalChecksumDigits));
    }

    /// <summary>When repairing, an unknown German bank throws <see cref="KeyNotFoundException"/>; no other bank is picked.</summary>
    [Fact]
    public void UnknownGermanBankThrowsKeyNotFoundExceptionWhenRepairing()
    {
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "00000000",
            [BbanComponent.AccountCode] = "532013000"
        };

        Assert.Throws<KeyNotFoundException>(() => Iban.FromComponents(German, components, repairNationalChecksum: true));
        Assert.Equal("DE57000000000532013000", Iban.FromComponents(German, components).Value);
    }

    /// <summary>A body without a valid check digit, or a result that does not match the layout, throws <see cref="BbanFormatException"/>.</summary>
    [Fact]
    public void UnsolvableBodyThrowsBbanFormatException()
    {
        var withoutValidCheckDigit = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "8601",
            [BbanComponent.AccountCode] = "000006"
        };
        var lettersInADigitField = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "37040044",
            [BbanComponent.AccountCode] = "ABC"
        };

        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(Norwegian, withoutValidCheckDigit));
        Assert.Throws<BbanFormatException>(() => Iban.FromComponents(Norwegian, withoutValidCheckDigit));
        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(German, lettersInADigitField));
    }
}
