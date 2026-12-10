using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RegistryModelsTests
{
    [Fact]
    public void BankStoresAllRegistryFieldsAsImmutableProperties()
    {
        var bank = new Bank(
            "de",
            "00123",
            "EXAMDEFF",
            "Example Bank",
            "Example",
            primary: true,
            checksumAlgorithm: "00",
            status: BankStatus.Merged,
            successorBankCode: "00456",
            legacyName: "Old Example Bank",
            legacyBic: "OLDEXADE");

        Assert.Equal(new CountryCode("DE"), bank.CountryCode);
        Assert.Equal("00123", bank.BankCode);
        Assert.Equal("EXAMDEFF", bank.Bic);
        Assert.Equal("Example Bank", bank.Name);
        Assert.Equal("Example", bank.ShortName);
        Assert.True(bank.Primary);
        Assert.Equal("00", bank.ChecksumAlgorithm);
        Assert.Equal(BankStatus.Merged, bank.Status);
        Assert.Equal("00456", bank.SuccessorBankCode);
        Assert.Equal("Old Example Bank", bank.LegacyName);
        Assert.Equal("OLDEXADE", bank.LegacyBic);
    }

    [Theory]
    [InlineData(BankStatus.Active)]
    [InlineData(BankStatus.Merged)]
    [InlineData(BankStatus.Closed)]
    [InlineData(BankStatus.Delisted)]
    public void BankPreservesStatusAndOptionalValues(BankStatus status)
    {
        var bank = new Bank("DE", "", null, "Example", status: status);

        Assert.Equal(status, bank.Status);
        Assert.Equal("", bank.BankCode);
        Assert.Null(bank.Bic);
        Assert.Null(bank.ShortName);
        Assert.Null(bank.SuccessorBankCode);
        Assert.Null(bank.LegacyName);
        Assert.Null(bank.LegacyBic);
    }

    [Fact]
    public void RegistryModelsNormalizeCountryCodesAndRejectMalformedCodes()
    {
        var bank = new Bank(" d e ", "001", null, "Example");
        var specification = new IbanSpecification(" d e ", "18!n", 18, "DE2!n18!n", 22, true);

        Assert.Equal(new CountryCode("DE"), bank.CountryCode);
        Assert.Equal(new CountryCode("DE"), specification.CountryCode);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new Bank("D1", "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new IbanSpecification("D1", "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new Bank(" \t ", "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new IbanSpecification(" \t ", "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() =>
            new Bank(null!, "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() =>
            new IbanSpecification(null!, "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
    }

    [Fact]
    public void IbanSpecificationCopiesAndExposesRequiredLayoutMetadata()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 8),
            [BbanComponent.AccountCode] = new(8, 18)
        };
        var defaults = new Dictionary<string, string> { ["currency_code"] = "EUR" };
        var specification = new IbanSpecification(
            "de",
            "8!n10!n",
            18,
            "DE2!n8!n10!n",
            22,
            inSepaZone: true,
            positions,
            bicLookupComponents: [BbanComponent.BankCode],
            defaults,
            aspirational: false);

        positions.Clear();
        defaults["currency_code"] = "USD";

        Assert.Equal(new CountryCode("DE"), specification.CountryCode);
        Assert.Equal(18, specification.BbanLength);
        Assert.Equal(22, specification.IbanLength);
        Assert.True(specification.InSepaZone);
        Assert.True(specification.HasPositions);
        Assert.Equal(new ComponentRange(0, 8), specification.Positions[BbanComponent.BankCode]);
        Assert.Equal("EUR", specification.Defaults["currency_code"]);
        Assert.Equal([BbanComponent.BankCode], specification.BicLookupComponents);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<BbanComponent, ComponentRange>)specification.Positions).Add(
                BbanComponent.BranchCode,
                new ComponentRange(0, 1)));
    }

    [Fact]
    public void IbanSpecificationValidatesRequiredLengthsAndComponentBounds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new IbanSpecification("DE", "8!n", 8, "DE2!n8!n", 11, false));
        Assert.Throws<ArgumentException>(() =>
            new IbanSpecification(
                "DE",
                "8!n",
                8,
                "DE2!n8!n",
                12,
                false,
                new Dictionary<BbanComponent, ComponentRange>
                {
                    [BbanComponent.BankCode] = new(0, 9)
                }));
    }

    [Fact]
    public void SepaRegistryEntryNormalizesBicAndFreezesSchemeSet()
    {
        var entry = new SepaRegistryEntry("examdeff", [SepaScheme.CreditTransfer, SepaScheme.CardClearing]);

        Assert.Equal("EXAMDEFF", entry.Bic);
        Assert.Contains(SepaScheme.CreditTransfer, entry.Schemes);
        Assert.Contains(SepaScheme.CardClearing, entry.Schemes);
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)entry.Schemes).Add(SepaScheme.CoreDirectDebit));
    }

    [Theory]
    [InlineData(SepaScheme.CreditTransfer, "SCT")]
    [InlineData(SepaScheme.CoreDirectDebit, "COR")]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit, "B2B")]
    [InlineData(SepaScheme.CardClearing, "SCC")]
    public void SepaSchemeCodesRoundTrip(SepaScheme scheme, string code)
    {
        Assert.Equal(code, SepaSchemeCodes.ToCode(scheme));
        Assert.True(SepaSchemeCodes.TryParse(code, out var parsed));
        Assert.Equal(scheme, parsed);
    }
}
