using System.Numerics;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "National checksums".</summary>
public sealed class NationalChecksumExamples
{
    private static readonly IbanSpecificationRegistry Specifications = IbanSpecificationRegistry.Default;

    private static readonly Dictionary<BbanComponent, string> BelgianComponents = new()
    {
        [BbanComponent.BankCode] = "539",
        [BbanComponent.BranchCode] = "",
        [BbanComponent.AccountCode] = "0075470"
    };

    private static readonly Dictionary<BbanComponent, string> CzechComponents = new()
    {
        [BbanComponent.BranchCode] = "000019",
        [BbanComponent.AccountCode] = "2000145399"
    };

    /// <summary><c>Valid</c>: the selected algorithm accepts the account.</summary>
    [Fact]
    public void ValidMeansTheAlgorithmAcceptsTheAccount()
    {
        Assert.Equal(NationalChecksumStatus.Valid, Status("DE89370400440532013000"));
        Assert.Equal(NationalChecksumStatus.Valid, Status("BE68539007547034"));
    }

    /// <summary><c>Invalid</c>: the selected algorithm rejects the account.</summary>
    [Fact]
    public void InvalidMeansTheAlgorithmRejectsTheAccount()
    {
        Assert.Equal(NationalChecksumStatus.Invalid, Status("BE41539007547035"));
    }

    /// <summary><c>UnsupportedAlgorithm</c>: the layout has a national checksum field but no registered algorithm.</summary>
    /// <param name="iban">An IBAN from a country without a registered algorithm.</param>
    [Theory]
    [InlineData("AL47212110090000000235698741")]
    [InlineData("HU42117730161111101800000000")]
    [InlineData("SE4550000000058398257466")]
    public void UnsupportedAlgorithmMeansNothingWasVerified(string iban)
    {
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, Status(iban));
    }

    /// <summary><c>UnknownBank</c>: no German bank was found to select a bank-specific method.</summary>
    [Fact]
    public void UnknownBankMeansNoGermanMethodCouldBeSelected()
    {
        var unknownBank = Iban.FromBban("DE", new Bban("DE", "000000000532013000"));

        Assert.Equal(NationalChecksumStatus.UnknownBank, Status(unknownBank.Value));
    }

    /// <summary><c>NotApplicable</c>: no algorithm is registered and the layout has no national checksum field.</summary>
    [Fact]
    public void NotApplicableMeansTheLayoutHasNoNationalChecksum()
    {
        Assert.Equal(NationalChecksumStatus.NotApplicable, Status("NL91ABNA0417164300"));
    }

    /// <summary>The common <c>default</c> method is registered for the 23 documented countries.</summary>
    [Fact]
    public void DefaultMethodIsRegisteredForTheDocumentedCountries()
    {
        string[] countries =
        [
            "BA", "BE", "CZ", "EE", "ES", "FI", "FR", "IS", "IT", "MC", "ME", "MK",
            "MR", "NO", "PL", "PT", "RS", "SI", "SK", "SM", "TL", "TN", "XK"
        ];

        Assert.All(countries, country => Assert.Equal(["default"], NationalChecksum.GetAlgorithms(country)));
    }

    /// <summary>Germany has 104 bank-specific methods and no <c>default</c> method.</summary>
    [Fact]
    public void GermanyHasBankSpecificMethodsOnly()
    {
        var methods = NationalChecksum.GetAlgorithms("DE");

        Assert.Equal(104, methods.Count);
        Assert.DoesNotContain("default", methods);
    }

    /// <summary>A country without a registered algorithm, such as the Netherlands, has an empty method list.</summary>
    [Fact]
    public void UnregisteredCountriesHaveNoAlgorithms()
    {
        Assert.Empty(NationalChecksum.GetAlgorithms("NL"));
    }

    /// <summary>The method comes from the highest-ranked bank; countries with a common method fall back to it.</summary>
    [Fact]
    public void MethodComesFromTheHighestRankedBank()
    {
        var german = Specifications.GetSpecification("DE")!;
        var belgian = Specifications.GetSpecification("BE")!;
        var unregisteredMethod = new BankRegistry(
            [new Bank("DE", "37040044", "COBADEFF", "Example Bank", checksumAlgorithm: "ZZ")]);
        var noBanks = new BankRegistry([]);

        Assert.Equal(
            NationalChecksumStatus.UnsupportedAlgorithm,
            Iban.Parse("DE89370400440532013000").ValidateNationalChecksum(german, unregisteredMethod));
        Assert.Equal(
            NationalChecksumStatus.Valid,
            Iban.Parse("BE68539007547034").ValidateNationalChecksum(belgian, noBanks));
    }

    /// <summary><c>Calculate</c> returns the check digits for the components.</summary>
    [Fact]
    public void CalculateReturnsTheCheckDigits()
    {
        Assert.Equal("34", NationalChecksum.Calculate("BE", BelgianComponents));
    }

    /// <summary>Czech and Slovak accounts have no separate check digit, so <c>Calculate</c> returns an empty string.</summary>
    [Fact]
    public void CalculateReturnsAnEmptyStringForCzechAndSlovakAccounts()
    {
        Assert.Equal("", NationalChecksum.Calculate("CZ", CzechComponents));
        Assert.Equal("", NationalChecksum.Calculate("SK", CzechComponents));
    }

    /// <summary><c>Calculate</c> throws for an unregistered method, missing components or a body without a valid digit.</summary>
    [Fact]
    public void CalculateThrowsWhenItCannotProduceADigit()
    {
        var norwegianWithoutValidDigit = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "8601",
            [BbanComponent.AccountCode] = "000006"
        };

        Assert.Throws<NotSupportedException>(() => NationalChecksum.Calculate("NL", BelgianComponents));
        Assert.Throws<ArgumentException>(() => NationalChecksum.Calculate("BE", new Dictionary<BbanComponent, string>()));
        Assert.Throws<BbanFormatException>(() => NationalChecksum.Calculate("NO", norwegianWithoutValidDigit));
    }

    /// <summary><c>IsValid</c> checks the components against the expected digits.</summary>
    [Fact]
    public void IsValidChecksTheExpectedDigits()
    {
        Assert.True(NationalChecksum.IsValid("BE", BelgianComponents, "34"));
        Assert.False(NationalChecksum.IsValid("BE", BelgianComponents, "35"));
    }

    /// <summary>The embedded methods (CZ, SK, IS, DE) ignore the expected digits.</summary>
    [Fact]
    public void IsValidIgnoresTheExpectedDigitsOfEmbeddedMethods()
    {
        Assert.True(NationalChecksum.IsValid("CZ", CzechComponents, ""));
        Assert.True(NationalChecksum.IsValid("CZ", CzechComponents, "99"));
    }

    /// <summary><c>NationalChecksum.Validate</c> gives the same result as the IBAN and BBAN methods.</summary>
    [Fact]
    public void ValidateMatchesTheInstanceMethods()
    {
        var german = Specifications.GetSpecification("DE")!;
        var iban = Iban.Parse("DE89370400440532013000");

        Assert.Equal(NationalChecksumStatus.Valid, NationalChecksum.Validate(iban.Bban, german));
        Assert.Equal(NationalChecksum.Validate(iban.Bban, german), iban.ValidateNationalChecksum(german));
        Assert.Equal(NationalChecksum.Validate(iban.Bban, german), iban.Bban.ValidateNationalChecksum(german));
    }

    /// <summary><c>TrySolve</c> repairs embedded check digits in a copy of the components.</summary>
    [Fact]
    public void TrySolveRepairsEmbeddedDigits()
    {
        var wrongDigits = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BranchCode] = "000010",
            [BbanComponent.AccountCode] = "2000145390"
        };

        var solved = NationalChecksum.TrySolve("CZ", wrongDigits, out var solution);

        Assert.True(solved);
        Assert.Equal("000019", solution![BbanComponent.BranchCode]);
        Assert.Equal("2000145399", solution[BbanComponent.AccountCode]);
        Assert.Equal("000010", wrongDigits[BbanComponent.BranchCode]);
    }

    /// <summary>For Iceland, <c>TrySolve</c> repairs the check digit at index 8 of the account holder identifier.</summary>
    [Fact]
    public void TrySolveRepairsTheIcelandicHolderDigit()
    {
        var wrongDigit = new Dictionary<BbanComponent, string> { [BbanComponent.AccountHolderId] = "5510730309" };

        var solved = NationalChecksum.TrySolve("IS", wrongDigit, out var solution);

        Assert.True(solved);
        Assert.Equal("5510730339", solution![BbanComponent.AccountHolderId]);
    }

    /// <summary>For Germany, <c>TrySolve</c> repairs the check position of the selected bank-specific method.</summary>
    [Fact]
    public void TrySolveRepairsAGermanAccountForTheSelectedMethod()
    {
        var wrongDigit = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "00000000",
            [BbanComponent.AccountCode] = "1003554400"
        };

        var solved = NationalChecksum.TrySolve("DE", wrongDigit, out var solution, algorithm: "47");

        Assert.True(solved);
        Assert.Equal("1003554450", solution![BbanComponent.AccountCode]);
    }

    /// <summary><c>TrySolve</c> returns <c>false</c> and a <c>null</c> solution when no digit fits.</summary>
    [Fact]
    public void TrySolveReturnsFalseWhenNoDigitFits()
    {
        var unsolvable = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BranchCode] = "000019",
            [BbanComponent.AccountCode] = "2000145410"
        };

        Assert.False(NationalChecksum.TrySolve("CZ", unsolvable, out var solution));
        Assert.Null(solution);
    }

    /// <summary>Methods with a separate check digit are returned unchanged; use <c>Calculate</c> for them.</summary>
    [Fact]
    public void TrySolveLeavesSeparateDigitMethodsUnchanged()
    {
        var solved = NationalChecksum.TrySolve("BE", BelgianComponents, out var solution);

        Assert.True(solved);
        Assert.Equal("0075470", solution![BbanComponent.AccountCode]);
    }

    /// <summary>The shared numeric helpers used by the algorithms are public.</summary>
    [Fact]
    public void PrimitivesProvideTheSharedArithmetic()
    {
        Assert.Equal(new BigInteger(101), NationalChecksumPrimitives.Numerify("A1"));
        Assert.Equal("95", NationalChecksumPrimitives.Iso7064(new BigInteger(100), 97, remainder => 98 - remainder));
        Assert.Equal(4, NationalChecksumPrimitives.Weighted("123", 10, [1, 2, 3]));
        Assert.Equal("3", NationalChecksumPrimitives.Luhn("7992739871"));
    }

    private static NationalChecksumStatus Status(string iban)
    {
        var parsed = Specifications.ParseIban(iban);
        return parsed.ValidateNationalChecksum(Specifications.GetSpecification(parsed.CountryCode.Value)!);
    }
}
