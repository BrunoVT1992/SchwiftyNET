using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Runnable version of the README "Quick start" example.</summary>
public sealed class QuickStartExamples
{
    private const string Input = "DE89 3704 0044 0532 0130 00";

    /// <summary>Parses an IBAN against the built-in country layouts and formats it.</summary>
    [Fact]
    public void ParseAnIbanAgainstTheBuiltInLayouts()
    {
        var iban = IbanSpecificationRegistry.Default.ParseIban(Input);

        Assert.Equal("DE89370400440532013000", iban.Value);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
    }

    /// <summary>Reads a component and looks up the bank, BIC and SEPA schemes in the built-in registries.</summary>
    [Fact]
    public void LookUpTheBankBicAndSepaSchemes()
    {
        var iban = IbanSpecificationRegistry.Default.ParseIban(Input);

        var schemes = iban.SepaSchemes;

        Assert.Equal("37040044", iban.BankCode);
        Assert.Equal("Commerzbank", iban.BankName);
        Assert.Equal("COBADEFF", iban.Bic?.Value);
        Assert.True(schemes.SetEquals(
        [
            SepaScheme.CreditTransfer,
            SepaScheme.CoreDirectDebit,
            SepaScheme.BusinessToBusinessDirectDebit,
            SepaScheme.CardClearing
        ]));
    }

    /// <summary>Verifies the national checksum explicitly, because parsing does not check it.</summary>
    [Fact]
    public void VerifyTheNationalChecksum()
    {
        var iban = IbanSpecificationRegistry.Default.ParseIban(Input);

        var status = iban.ValidateNationalChecksum(iban.Specification!);
        var verified = IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(iban.Value);

        Assert.Equal(NationalChecksumStatus.Valid, status);
        Assert.True(verified);
    }

    /// <summary>Parses a BIC and reads its canonical value without the primary-office suffix.</summary>
    [Fact]
    public void ParseABic()
    {
        Assert.True(Bic.TryParse("COBADEFFXXX", out var bic));
        Assert.Equal("COBADEFF", bic!.CanonicalValue);
        Assert.Equal("DE", Bic.GetCountryCode(bic!.Value).Value);
    }
}
