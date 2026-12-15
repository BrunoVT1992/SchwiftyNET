using Xunit;

namespace SchwiftyNET.Tests.Banks;

/// <summary>Checks the Bank record and its status values (README: Bank, BankStatus, BankRegistry).</summary>
public sealed class BankTests
{
    /// <summary>Checks that a bank record stores every supplied field and normalizes its country code.</summary>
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

    /// <summary>Checks that a bank keeps its status and leaves omitted optional values empty or null.</summary>
    /// <param name="status">The bank status to store.</param>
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
}
