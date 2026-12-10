using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RegistryLookupTests
{
    [Fact]
    public void BankLookupsPreserveDuplicatesAndScopeReverseBicLookupToBicCountry()
    {
        var local = new Bank("ZZ", "001", "AAAAZZ01XXX", "Local", legacyBic: "OLDXZZ01XXX");
        var foreign = new Bank("YY", "002", "AAAAZZ01", "Cross-border");
        var banks = new List<Bank> { local, local, foreign };
        var registry = new BankRegistry(banks);
        banks.Clear();

        Assert.Equal(3, registry.Banks.Count);
        Assert.Equal(["ZZ", "YY"], registry.Countries);
        Assert.Equal([local, local], registry.GetBanksByCountry(" z z "));
        Assert.Equal([local, local], registry.GetBanksByCode("zz", "001"));
        Assert.Equal([local, local], registry.GetBanksByBic("aaaazz01xxx"));
        Assert.Equal([local, local], registry.GetBanksByBic("oldxzz01"));
        Assert.Empty(registry.GetBanksByCountry("XX"));
        Assert.Empty(registry.GetBanksByCode("ZZ", "999"));
        Assert.Empty(registry.GetBanksByBic("AAAAZZ02"));
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.Banks).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.GetBanksByCode("ZZ", "001")).Clear());
    }

    [Fact]
    public void CandidatesRankStatusThenBicOfficePrimaryAndTieBreakAndDeduplicate()
    {
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "001", "HIGHZZ01", "Closed", primary: true, status: BankStatus.Closed),
            new Bank("ZZ", "001", "MERGZZ01", "Merged", primary: true, status: BankStatus.Merged),
            new Bank("ZZ", "001", "BRANZZ01ABC", "Active branch", primary: true),
            new Bank("ZZ", "001", "AONEZZ01", "Active office"),
            new Bank("ZZ", "001", "ZONEZZ01XXX", "Active preferred", primary: true),
            new Bank("ZZ", "001", "BONEZZ01", "Active office", primary: true),
            new Bank("ZZ", "001", "ZONEZZ01", "Duplicate", primary: true),
            new Bank("ZZ", "001", null, "Active without BIC", primary: true),
        ]);

        var candidates = registry.GetBicCandidates("ZZ", "001");

        Assert.Equal(
            ["ZONEZZ01", "BONEZZ01", "AONEZZ01", "BRANZZ01ABC", "MERGZZ01", "HIGHZZ01"],
            candidates);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)candidates).Clear());
    }

    [Fact]
    public void CandidateLookupDistinguishesUnknownCodeFromKnownCodeWithoutBic()
    {
        var registry = new BankRegistry([new Bank("ZZ", "001", "", "No BIC")]);

        Assert.Empty(registry.GetBicCandidates("ZZ", "001"));
        Assert.Throws<KeyNotFoundException>(() => registry.GetBicCandidates("ZZ", "002"));
        Assert.Throws<ArgumentException>(() => registry.GetBanksByCode("Z", "001"));
        Assert.Throws<FormatException>(() => registry.GetBanksByBic("INVALID"));
        Assert.Throws<ArgumentNullException>(() => registry.GetBanksByBic(null!));
    }

    [Fact]
    public void IbanAndBbanLookupsUseCompositeComponentsAndPreserveUnknownStates()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var bank = new Bank("ZZ", "00123", "AAAAZZ01XXX", "Composite");
        var registry = new BankRegistry([bank]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);

        Assert.Equal(bank, iban.FindBank(specification, registry));
        Assert.Equal("AAAAZZ01", iban.FindBic(specification, registry));
        Assert.Equal("AAAAZZ01", iban.Bban.FindBic(specification, registry));

        var unknown = Iban.FromBban(new Bban("ZZ", "001240000000001"), specification);
        Assert.Null(unknown.FindBank(specification, registry));
        Assert.Null(unknown.FindBic(specification, registry));
        var noBicRegistry = new BankRegistry([new Bank("ZZ", "00123", null, "No BIC")]);
        Assert.NotNull(iban.FindBank(specification, noBicRegistry));
        Assert.Null(iban.FindBic(specification, noBicRegistry));
    }

    [Fact]
    public void FindBicCanSkipHigherRankedRecordWithoutBic()
    {
        var active = new Bank("ZZ", "001", null, "Active");
        var registry = new BankRegistry(
        [
            active,
            new Bank("ZZ", "001", "MERGZZ01", "Merged", status: BankStatus.Merged)
        ]);

        Assert.Same(active, registry.FindBank("ZZ", "001"));
        Assert.Equal("MERGZZ01", registry.FindBic("ZZ", "001"));
    }

    [Fact]
    public void SepaLookupDistinguishesUnknownFromKnownEmptyAndCanonicalizesPrimaryOffice()
    {
        var source = new List<SepaRegistryEntry>
        {
            new("AAAAZZ01", [SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit]),
            new("BBBBZZ01", [])
        };
        var registry = new SepaRegistry(source);
        source.Clear();

        var schemes = registry.GetSchemes("aaaazz01xxx");
        Assert.NotNull(schemes);
        Assert.Contains(SepaScheme.CreditTransfer, schemes);
        Assert.Contains(SepaScheme.CoreDirectDebit, schemes);
        Assert.NotNull(registry.GetSchemes("BBBBZZ01"));
        Assert.Empty(registry.GetSchemes("BBBBZZ01")!);
        Assert.Null(registry.GetSchemes("CCCCZZ01"));
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)schemes).Clear());
        Assert.Throws<FormatException>(() => registry.GetSchemes("BAD"));
    }

    [Fact]
    public void SepaRegistryRejectsDuplicateCanonicalBics()
    {
        Assert.Throws<ArgumentException>(() => new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAZZ01", []),
            new SepaRegistryEntry("AAAAZZ01XXX", [])
        ]));
    }

    [Fact]
    public void RegistryRejectsMalformedBicsInsteadOfIgnoringRecords()
    {
        Assert.Throws<FormatException>(() => new BankRegistry([new Bank("ZZ", "001", "BAD", "Bad")]));
        Assert.Throws<FormatException>(() => new SepaRegistry([new SepaRegistryEntry("BAD", [])]));
    }
}
