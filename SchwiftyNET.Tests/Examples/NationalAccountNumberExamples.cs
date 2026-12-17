using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "National account numbers".</summary>
public sealed class NationalAccountNumberExamples
{
    /// <summary>A BBAN splits into its components and knows the bank behind it.</summary>
    [Fact]
    public void BbanExposesItsComponentsAndBank()
    {
        var bban = new Bban("DE", "370400440532013000");

        Assert.Equal("37040044", bban.BankCode);
        Assert.Equal("0532013000", bban.AccountCode);
        Assert.Equal("Commerzbank", bban.BankName);
        Assert.Equal(Bic.Parse("COBADEFF"), bban.Bic);
    }

    /// <summary>ThrowIfInvalidNationalChecksum throws for a wrong German check digit, and the status and boolean checks agree.</summary>
    [Fact]
    public void ThrowIfInvalidNationalChecksumRejectsAWrongGermanCheckDigit()
    {
        var bban = new Bban("DE", "370400440532013000");
        var specification = bban.Specification!;

        bban.ThrowIfInvalidNationalChecksum(specification);
        var exception = Assert.Throws<BbanFormatException>(
            () => new Bban("DE", "370400440532014000").ThrowIfInvalidNationalChecksum(specification));

        Assert.Equal("Invalid national checksum for DE.", exception.Message);
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(specification));
        Assert.False(IbanSpecificationRegistry.Default.IsValidBbanWithNationalChecksum("DE", "370400440532014000"));
    }

    /// <summary>A French BBAN has a bank code, branch code, account code and RIB key.</summary>
    [Fact]
    public void FrenchBbanHasABranchCodeAndRibKey()
    {
        var bban = new Bban("FR", "20041010050500013M02606");

        Assert.Equal("20041", bban.BankCode);
        Assert.Equal("01005", bban.BranchCode);
        Assert.Equal("0500013M026", bban.AccountCode);
        Assert.Equal("06", bban.NationalChecksumDigits);
    }

    /// <summary>Bban.FromComponents adds missing leading zeros and computes the national check digits.</summary>
    [Fact]
    public void FromComponentsComputesTheNationalCheckDigits()
    {
        Assert.Equal("21000418450200051332", Bban.FromComponents("ES", "2100", "0200051332", "0418").Value);
        Assert.Equal("20041010050500013M02606", Bban.FromComponents("FR", "20041", "0500013M026", "01005").Value);
        Assert.Equal("370400440532013000", Bban.FromComponents("DE", "37040044", "532013000").Value);
    }

    /// <summary>Bban.GenerateRandom never returns a BBAN whose national check digits are invalid.</summary>
    [Fact]
    public void GenerateRandomCreatesValidNationalCheckDigits()
    {
        var bban = Bban.GenerateRandom("ES", new Random(1), out var status);

        Assert.Equal(NationalChecksumStatus.Valid, status);
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(bban.Specification!));
    }

    /// <summary>National check digits are validated for 23 countries with a common method, plus Germany.</summary>
    [Fact]
    public void GetAlgorithmsListsTheSupportedCountries()
    {
        var countries = IbanSpecificationRegistry.Default.Countries
            .Select(country => country.Value)
            .Where(country => NationalChecksum.GetAlgorithms(country).Contains("default"))
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            ["BA", "BE", "CZ", "EE", "ES", "FI", "FR", "IS", "IT", "MC", "ME", "MK", "MR", "NO", "PL", "PT", "RS", "SI", "SK", "SM", "TL", "TN", "XK"],
            countries);
        Assert.Equal(104, NationalChecksum.GetAlgorithms("DE").Count);
    }

    /// <summary>Every check digit method that an active German bank in the built-in registry uses is implemented.</summary>
    [Fact]
    public void GetAlgorithmsCoversEveryMethodOfActiveGermanBanks()
    {
        var implemented = NationalChecksum.GetAlgorithms("DE").ToHashSet(StringComparer.Ordinal);
        var used = BankRegistry.Default.GetBanksByCountry("DE")
            .Where(bank => bank.Status == BankStatus.Active)
            .Select(bank => bank.ChecksumAlgorithm)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(91, used.Count);
        Assert.All(used, method => Assert.Contains(method, implemented));
    }

    /// <summary>Declared check digits without an algorithm are reported as UnsupportedAlgorithm, not as valid.</summary>
    [Fact]
    public void ValidateNationalChecksumReportsAnUnsupportedAlgorithm()
    {
        var bban = new Bban("HU", "117730161111101800000000");

        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, bban.ValidateNationalChecksum(bban.Specification!));
        bban.ThrowIfInvalidNationalChecksum(bban.Specification!);
    }
}
