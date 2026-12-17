using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Registries".</summary>
public sealed class RegistryExamples
{
    /// <summary>BankRegistry looks up banks by bank code, BIC and country.</summary>
    [Fact]
    public void BankRegistryLooksUpBanks()
    {
        var banks = BankRegistry.Default;

        var bank = Assert.Single(banks.GetBanksByCode("DE", "37040044"));

        Assert.Equal("COBADEFF", bank.Bic);
        Assert.Equal("Commerzbank", bank.Name);
        Assert.Equal(285, banks.GetBanksByBic("COBADEFF").Count);
        Assert.Equal(285, banks.GetBanksByBic("COBADEFFXXX").Count);
        Assert.Equal(273, banks.GetBanksByCountry("IE").Count);
    }

    /// <summary>SepaRegistry returns the schemes of a listed BIC and null for an unlisted one.</summary>
    [Fact]
    public void SepaRegistryReturnsTheSchemesOfAListedBic()
    {
        Assert.Equal([SepaScheme.CreditTransfer], SepaRegistry.Default.GetSchemes("DEUTDEDBPAL")!);
        Assert.Null(SepaRegistry.Default.GetSchemes("AAAADEFF"));
    }

    /// <summary>An IBAN specification describes the IBAN format, length and SEPA membership of a country.</summary>
    [Fact]
    public void IbanSpecificationRegistryDescribesACountry()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;

        Assert.Equal("DE2!n8!n10!n", german.IbanFormat);
        Assert.Equal(22, german.IbanLength);
        Assert.True(german.InSepaZone);
        Assert.True(IbanSpecificationRegistry.Default.GetSpecification("MA")!.Aspirational);
    }
}
