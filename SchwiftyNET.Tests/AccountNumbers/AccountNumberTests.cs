using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks the members that IBAN and BBAN share through the AccountNumber base class (README: AccountNumber).</summary>
public sealed class AccountNumberTests
{
    /// <summary>Checks that both account number types expose their common behavior through the base class.</summary>
    [Fact]
    public void AccountNumberSupportsSharedRepresentationAndLookups()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var bank = new Bank("ZZ", "00", "AAAAZZ01", "Example");
        var banks = new BankRegistry([bank]);
        var sepa = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", [SepaScheme.CreditTransfer])]);
        var bban = new Bban("zz", "001230000000001");
        AccountNumber[] accounts = [Iban.FromBban("ZZ", bban), bban];

        foreach (var account in accounts)
        {
            Assert.Equal(new CountryCode("ZZ"), account.CountryCode);
            Assert.Equal(account.Value.Length, account.Length);
            Assert.Equal(account.Value, account.ToString());
            account.Validate(specification);
            Assert.Equal("00", account.GetComponent(specification, BbanComponent.BankCode));
            Assert.Same(bank, account.FindBank(specification, banks));
            Assert.Equal("AAAAZZ01", account.FindBic(specification, banks));
            Assert.Equal(["AAAAZZ01"], account.GetBicCandidates(specification, banks));
            Assert.Equal([SepaScheme.CreditTransfer], account.GetSepaSchemes(specification, banks, sepa));
        }

        var wrongCountry = new IbanSpecification("YY", "15!n", 15, "YY2!n15!n", 19, false);
        Assert.Throws<IbanFormatException>(() => accounts[0].Validate(wrongCountry));
        Assert.Throws<BbanFormatException>(() => accounts[1].Validate(wrongCountry));
    }

    /// <summary>Checks account number formatting for each possible final group length.</summary>
    /// <param name="value">The unformatted BBAN value.</param>
    /// <param name="formatted">The expected grouped value.</param>
    [Theory]
    [InlineData("1234", "1234")]
    [InlineData("12345", "1234 5")]
    [InlineData("123456", "1234 56")]
    [InlineData("1234567", "1234 567")]
    public void AccountNumberFormatsFinalGroups(string value, string formatted)
    {
        AccountNumber account = new Bban("ZZ", value);

        Assert.Equal(formatted, account.Formatted);
    }
}
