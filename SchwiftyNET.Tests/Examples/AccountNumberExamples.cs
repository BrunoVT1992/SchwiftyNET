using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "AccountNumber (shared IBAN/BBAN members)".</summary>
public sealed class AccountNumberExamples
{
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
    private static readonly Iban GermanIban = Iban.Parse("DE89370400440532013000");
    private static readonly Iban UnknownBankIban = Iban.FromBban("DE", new Bban("DE", "000000000532013000"));

    /// <summary>IBAN and BBAN share their representation members through <see cref="AccountNumber"/>.</summary>
    [Fact]
    public void IbanAndBbanShareTheirRepresentation()
    {
        AccountNumber[] accounts = [GermanIban, GermanIban.Bban];

        foreach (var account in accounts)
        {
            Assert.Equal(new CountryCode("DE"), account.CountryCode);
            Assert.Equal(account.Value.Length, account.Length);
            Assert.Equal(account.Value, account.ToString());
            Assert.Equal("Germany", account.GetCountry()!.Name);
        }
    }

    /// <summary><c>Formatted</c> groups the value in blocks of four characters.</summary>
    [Fact]
    public void FormattedGroupsTheValueInBlocksOfFour()
    {
        Assert.Equal("DE89 3704 0044 0532 0130 00", GermanIban.Formatted);
        Assert.Equal("3704 0044 0532 0130 00", GermanIban.Bban.Formatted);
    }

    /// <summary><c>GetCountry</c> returns <c>null</c> for a code that is not in the country snapshot, such as XK.</summary>
    [Fact]
    public void GetCountryReturnsNullForUnlistedCodes()
    {
        Assert.Null(new Bban("XK", "1212012345678906").GetCountry());
    }

    /// <summary><c>IsInSepaZone</c> and <c>IsAspirational</c> read the flags of the matching specification.</summary>
    [Fact]
    public void SepaZoneAndAspirationalFlagsComeFromTheSpecification()
    {
        Assert.True(GermanIban.IsInSepaZone(German));
        Assert.False(GermanIban.IsAspirational(German));
    }

    /// <summary><c>GetComponent</c> returns a named part, or an empty string when the layout has no position for it.</summary>
    [Fact]
    public void GetComponentReturnsANamedPart()
    {
        Assert.Equal("37040044", GermanIban.GetComponent(German, BbanComponent.BankCode));
        Assert.Equal("0532013000", GermanIban.GetComponent(German, BbanComponent.AccountCode));
        Assert.Equal("", GermanIban.GetComponent(German, BbanComponent.CurrencyCode));
    }

    /// <summary>The bank lookups return the highest-ranked bank, its BIC and all ranked BIC candidates.</summary>
    [Fact]
    public void BankLookupsUseTheBankRegistry()
    {
        Assert.Equal("Commerzbank", GermanIban.FindBank(German)!.Name);
        Assert.Equal("COBADEFF", GermanIban.FindBic(German)?.Value);
        Assert.Equal(["COBADEFF"], GermanIban.GetBicCandidates(German).Select(bic => bic.Value));
    }

    /// <summary>An unknown bank gives no bank, no BIC and an empty candidate list.</summary>
    [Fact]
    public void UnknownBanksGiveNoResult()
    {
        Assert.Null(UnknownBankIban.FindBank(German));
        Assert.Null(UnknownBankIban.FindBic(German));
        Assert.Empty(UnknownBankIban.GetBicCandidates(German));
    }

    /// <summary>A known bank can have no BIC.</summary>
    [Fact]
    public void AKnownBankCanHaveNoBic()
    {
        var banks = new BankRegistry([new Bank("DE", "37040044", null, "Bank without BIC")]);

        Assert.Equal("Bank without BIC", GermanIban.FindBank(German, banks)!.Name);
        Assert.Null(GermanIban.FindBic(German, banks));
        Assert.Empty(GermanIban.GetBicCandidates(German, banks));
    }

    /// <summary><c>GetSepaSchemes</c> returns the schemes of the BIC found by <c>FindBic</c>, or an empty set.</summary>
    [Fact]
    public void GetSepaSchemesUsesTheResolvedBic()
    {
        Assert.Equal(4, GermanIban.GetSepaSchemes(German).Count);
        Assert.Empty(UnknownBankIban.GetSepaSchemes(German));
    }

    /// <summary>The bank lookup key joins the layout's lookup components; Slovenia uses bank and branch code.</summary>
    [Fact]
    public void BankLookupKeyJoinsTheLookupComponents()
    {
        var slovenian = IbanSpecificationRegistry.Default.GetSpecification("SI")!;
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var banks = new BankRegistry([new Bank("ZZ", "00123", "AAAAZZ01", "Example Bank")]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);

        Assert.Equal([BbanComponent.BankCode, BbanComponent.BranchCode], slovenian.BicLookupComponents);
        Assert.Equal("AAAAZZ01", iban.FindBic(specification, banks)?.Value);
    }

    /// <summary>Matching banks are ranked by status, BIC availability, BIC length, primary flag and BIC.</summary>
    [Fact]
    public void MatchingBanksAreRanked()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var banks = new BankRegistry(
        [
            new Bank("ZZ", "01", "CLOSZZ01", "Closed", status: BankStatus.Closed),
            new Bank("ZZ", "01", "MERGZZ01", "Merged", status: BankStatus.Merged),
            new Bank("ZZ", "01", null, "Active without BIC"),
            new Bank("ZZ", "01", "BRANZZ01ABC", "Active branch"),
            new Bank("ZZ", "01", "AAAAZZ01", "Active office"),
            new Bank("ZZ", "01", "CCCCZZ01", "Another active office"),
            new Bank("ZZ", "01", "BBBBZZ01", "Active primary office", primary: true)
        ]);
        var iban = Iban.FromBban(new Bban("ZZ", "010000000000000"), specification);

        Assert.Equal("Active primary office", iban.FindBank(specification, banks)!.Name);
        Assert.Equal(
            ["BBBBZZ01", "CCCCZZ01", "AAAAZZ01", "BRANZZ01ABC", "MERGZZ01", "CLOSZZ01"],
            iban.GetBicCandidates(specification, banks).Select(bic => bic.Value));
    }

    /// <summary>The convenience properties read components and look up the bank with the built-in registries.</summary>
    [Fact]
    public void ConveniencePropertiesUseTheBuiltInRegistries()
    {
        var iban = Iban.Parse("DE89370400440532013000");

        Assert.Same(IbanSpecificationRegistry.Default.GetSpecification("DE"), iban.Specification);
        Assert.Equal("37040044", iban.BankCode);
        Assert.Equal("0532013000", iban.AccountCode);
        Assert.Equal("Commerzbank", iban.Bank!.Name);
        Assert.Equal("Commerzbank", iban.BankName);
        Assert.Equal(Bic.Parse("COBADEFF"), iban.Bic);
        Assert.Equal("Germany", iban.Country!.Name);
        Assert.True(iban.InSepaZone);
        Assert.False(iban.Aspirational);
        Assert.Contains(SepaScheme.CreditTransfer, iban.SepaSchemes);
    }

    /// <summary>The convenience properties are empty or null when the country has no built-in layout.</summary>
    [Fact]
    public void ConveniencePropertiesAreEmptyWithoutABuiltInLayout()
    {
        var bban = new Bban("ZZ", "000000000000001");

        Assert.Null(bban.Specification);
        Assert.Equal("", bban.BankCode);
        Assert.Null(bban.Bank);
        Assert.Null(bban.Bic);
        Assert.Empty(bban.SepaSchemes);
    }
}
