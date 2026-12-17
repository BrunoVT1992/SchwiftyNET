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
            Assert.Equal("AAAAZZ01", account.FindBic(specification, banks)?.Value);
            Assert.Equal(["AAAAZZ01"], account.GetBicCandidates(specification, banks).Select(bic => bic.Value));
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

    /// <summary>
    /// Checks, for every built-in layout, that the convenience properties of an IBAN and its BBAN equal the
    /// specification-based members with the built-in registries.
    /// </summary>
    [Fact]
    public void ConveniencePropertiesMatchTheSpecificationBasedMembersForEveryLayout()
    {
        var tested = 0;
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;
            var iban = Iban.FromBban(fixture.CountryCode, new Bban(fixture.CountryCode, fixture.ValidBban));
            foreach (var account in new AccountNumber[] { iban, iban.Bban })
            {
                Assert.Same(specification, account.Specification);
                Assert.Equal(account.GetComponent(specification, BbanComponent.BankCode), account.BankCode);
                Assert.Equal(account.GetComponent(specification, BbanComponent.BranchCode), account.BranchCode);
                Assert.Equal(account.GetComponent(specification, BbanComponent.AccountCode), account.AccountCode);
                Assert.Equal(account.GetComponent(specification, BbanComponent.AccountId), account.AccountId);
                Assert.Equal(account.GetComponent(specification, BbanComponent.AccountType), account.AccountType);
                Assert.Equal(account.GetComponent(specification, BbanComponent.AccountHolderId), account.AccountHolderId);
                Assert.Equal(account.GetComponent(specification, BbanComponent.CurrencyCode), account.CurrencyCode);
                Assert.Equal(account.GetComponent(specification, BbanComponent.NationalChecksumDigits), account.NationalChecksumDigits);
                var bank = account.FindBank(specification);
                Assert.Equal(bank, account.Bank);
                Assert.Equal(bank?.Name, account.BankName);
                Assert.Equal(bank?.ShortName, account.BankShortName);
                Assert.Equal(account.FindBic(specification), account.Bic);
                Assert.Equal(account.GetCountry(), account.Country);
                Assert.Equal(fixture.InSepaZone, account.InSepaZone);
                Assert.Equal(fixture.Aspirational, account.Aspirational);
                Assert.True(account.GetSepaSchemes(specification).SetEquals(account.SepaSchemes));
            }

            tested++;
        }

        Assert.Equal(127, tested);
    }

    /// <summary>Checks the convenience properties of a German IBAN against the built-in registries.</summary>
    [Fact]
    public void ConveniencePropertiesUseTheBuiltInRegistries()
    {
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");

        Assert.Equal("37040044", iban.BankCode);
        Assert.Equal("0532013000", iban.AccountCode);
        Assert.Equal("", iban.BranchCode);
        Assert.Equal("Commerzbank", iban.BankName);
        Assert.Equal(Bic.Parse("COBADEFF"), iban.Bic);
        Assert.Equal("Germany", iban.Country!.Name);
        Assert.True(iban.InSepaZone);
        Assert.False(iban.Aspirational);
        Assert.Contains(SepaScheme.CoreDirectDebit, iban.SepaSchemes);
        Assert.Equal(iban.BankCode, iban.Bban.BankCode);
    }

    /// <summary>Checks that the convenience properties are empty when the country is not listed or the value does not match the built-in layout.</summary>
    [Fact]
    public void ConveniencePropertiesAreEmptyWithoutAMatchingBuiltInLayout()
    {
        var unlisted = Iban.FromBban("ZZ", new Bban("ZZ", "000000000000001"));
        var mismatch = Iban.FromBban("DE", new Bban("DE", "3704004405320130001"));

        foreach (var account in new AccountNumber[] { unlisted, unlisted.Bban, mismatch, mismatch.Bban })
        {
            Assert.Equal("", account.BankCode);
            Assert.Equal("", account.AccountCode);
            Assert.Equal("", account.NationalChecksumDigits);
            Assert.Null(account.Bank);
            Assert.Null(account.BankName);
            Assert.Null(account.BankShortName);
            Assert.Null(account.Bic);
            Assert.False(account.InSepaZone);
            Assert.False(account.Aspirational);
            Assert.Empty(account.SepaSchemes);
        }

        Assert.Null(unlisted.Specification);
        Assert.Null(unlisted.Country);
        Assert.NotNull(mismatch.Specification);
        Assert.Equal("Germany", mismatch.Country!.Name);
    }
}
