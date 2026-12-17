using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Banks;

/// <summary>Checks bank and BIC lookups from an IBAN or BBAN with caller-supplied registries (README: AccountNumber, bank lookup key and ranking).</summary>
public sealed class AccountBankLookupTests
{
    /// <summary>Checks that an IBAN resolves banks from a caller-supplied registry, ranks active before merged and closed records, and finds nothing for an unknown bank or a bank without a BIC.</summary>
    [Fact]
    public void GermanIbanResolvesCallerSuppliedBankAndPreservesUnknownAndRetiredCases()
    {
        var specification = new IbanSpecification(
            "DE", "8!n10!n", 18, "DE2!n8!n10!n", 22, true,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 8),
                [BbanComponent.AccountCode] = new(8, 18)
            });
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00", specification);
        var bank = new Bank("DE", "37040044", "COBADEFF", "Example");
        var merged = new Bank("DE", "37040044", "MERGDEFF", "Former bank",
            status: BankStatus.Merged, successorBankCode: "12345678");
        var closed = new Bank("DE", "37040044", "CLOSDEFF", "Closed bank",
            status: BankStatus.Closed);
        var registry = new BankRegistry([closed, merged, bank]);

        Assert.Same(bank, iban.FindBank(specification, registry));
        Assert.Equal("COBADEFF", iban.FindBic(specification, registry)?.Value);
        Assert.Equal(["COBADEFF", "MERGDEFF", "CLOSDEFF"], iban.GetBicCandidates(specification, registry).Select(bic => bic.Value));
        Assert.Equal(iban.GetBicCandidates(specification, registry), iban.Bban.GetBicCandidates(specification, registry));

        var mergedOnly = new BankRegistry([merged, new Bank("DE", "12345678", "SUCCDEFF", "Successor")]);
        Assert.Same(merged, iban.FindBank(specification, mergedOnly));
        Assert.Equal(["MERGDEFF"], iban.GetBicCandidates(specification, mergedOnly).Select(bic => bic.Value));

        var empty = new BankRegistry([]);
        Assert.Null(iban.FindBank(specification, empty));
        Assert.Null(iban.FindBic(specification, empty));
        Assert.Empty(iban.GetBicCandidates(specification, empty));
        var withoutBic = new BankRegistry([new Bank("DE", "37040044", null, "Unmapped")]);
        Assert.NotNull(iban.FindBank(specification, withoutBic));
        Assert.Null(iban.FindBic(specification, withoutBic));
        Assert.Empty(iban.GetBicCandidates(specification, withoutBic));
    }

    /// <summary>Checks that IBAN and BBAN lookups join the bank and branch code into one lookup key, and return null for an unknown key or a bank without a BIC.</summary>
    [Fact]
    public void IbanAndBbanLookupsUseCompositeComponentsAndPreserveUnknownStates()
    {
        var specification = new IbanSpecification(
            "AQ", "2!n3!n10!n", 15, "AQ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var bank = new Bank("AQ", "00123", "AAAAAQ01XXX", "Composite");
        var registry = new BankRegistry([bank]);
        var iban = Iban.FromBban(new Bban("AQ", "001230000000001"), specification);

        Assert.Equal(bank, iban.FindBank(specification, registry));
        Assert.Equal("AAAAAQ01", iban.FindBic(specification, registry)?.Value);
        Assert.Equal("AAAAAQ01", iban.Bban.FindBic(specification, registry)?.Value);

        var unknown = Iban.FromBban(new Bban("AQ", "001240000000001"), specification);
        Assert.Null(unknown.FindBank(specification, registry));
        Assert.Null(unknown.FindBic(specification, registry));
        var noBicRegistry = new BankRegistry([new Bank("AQ", "00123", null, "No BIC")]);
        Assert.NotNull(iban.FindBank(specification, noBicRegistry));
        Assert.Null(iban.FindBic(specification, noBicRegistry));
    }

    /// <summary>Checks that <c>FindBic</c> skips the highest-ranked bank when it has no BIC, while <c>FindBank</c> still returns it.</summary>
    [Fact]
    public void FindBicCanSkipHigherRankedRecordWithoutBic()
    {
        var active = new Bank("AQ", "001", null, "Active");
        var registry = new BankRegistry(
        [
            active,
            new Bank("AQ", "001", "MERGAQ01", "Merged", status: BankStatus.Merged)
        ]);

        Assert.Same(active, registry.FindBank("AQ", "001"));
        Assert.Equal("MERGAQ01", registry.FindBic("AQ", "001"));
    }

    /// <summary>Checks that IBAN and BBAN candidate lists are ranked, distinct and read-only, are empty for unknown banks, and reject a null or mismatched specification.</summary>
    [Fact]
    public void IbanAndBbanExposeAllRankedCandidatesForCompositeBankCodes()
    {
        var specification = new IbanSpecification(
            "AQ", "2!n3!n10!n", 15, "AQ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var registry = new BankRegistry(
        [
            new Bank("AQ", "00123", "BRANAQ01ABC", "Branch"),
            new Bank("AQ", "00123", "AAAAAQ01XXX", "Office", primary: true),
            new Bank("AQ", "00123", "AAAAAQ01", "Duplicate", primary: true),
            new Bank("AQ", "00123", "MERGAQ01", "Merged", status: BankStatus.Merged),
            new Bank("AQ", "00124", null, "No BIC")
        ]);
        var iban = Iban.FromBban(new Bban("AQ", "001230000000001"), specification);
        var knownWithoutBic = Iban.FromBban(new Bban("AQ", "001240000000001"), specification);
        var unknown = Iban.FromBban(new Bban("AQ", "001250000000001"), specification);

        Assert.Equal(["AAAAAQ01", "BRANAQ01ABC", "MERGAQ01"], iban.GetBicCandidates(specification, registry).Select(bic => bic.Value));
        Assert.Equal(iban.GetBicCandidates(specification, registry), iban.Bban.GetBicCandidates(specification, registry));
        Assert.Equal(iban.FindBic(specification, registry), iban.GetBicCandidates(specification, registry)[0]);
        Assert.Empty(knownWithoutBic.GetBicCandidates(specification, registry));
        Assert.Empty(knownWithoutBic.Bban.GetBicCandidates(specification, registry));
        Assert.Empty(unknown.GetBicCandidates(specification, registry));
        Assert.Empty(unknown.Bban.GetBicCandidates(specification, registry));
        Assert.Throws<NotSupportedException>(() => ((IList<Bic>)iban.GetBicCandidates(specification, registry)).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<Bic>)unknown.GetBicCandidates(specification, registry)).Clear());
        Assert.Empty(iban.GetBicCandidates(specification, null));
        Assert.Empty(iban.Bban.GetBicCandidates(specification, null));
        Assert.Throws<ArgumentNullException>(() => iban.GetBicCandidates(null!, registry));
        Assert.Throws<ArgumentNullException>(() => iban.Bban.GetBicCandidates(null!, registry));
        var wrongCountry = new IbanSpecification("BV", "15!n", 15, "BV2!n15!n", 19, false);
        Assert.Throws<IbanFormatException>(() => iban.GetBicCandidates(wrongCountry, registry));
        Assert.Throws<BbanFormatException>(() => iban.Bban.GetBicCandidates(wrongCountry, registry));
    }

    /// <summary>Checks that IBAN lookups match banks by the IBAN's country, even when the bank's BIC belongs to another country.</summary>
    [Fact]
    public void IbanCandidatesUseIbanCountryEvenForCrossCountryBics()
    {
        var specification = new IbanSpecification(
            "BV", "2!n13!n", 15, "BV2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var registry = new BankRegistry(
        [
            new Bank("BV", "01", "BBBBAQ02", "Cross-border"),
            new Bank("AQ", "01", "CCCCAQ01", "Different IBAN country")
        ]);
        var iban = Iban.FromBban(new Bban("BV", "010000000000000"), specification);

        Assert.Equal(["BBBBAQ02"], iban.GetBicCandidates(specification, registry).Select(bic => bic.Value));
        Assert.Equal(["BBBBAQ02"], iban.Bban.GetBicCandidates(specification, registry).Select(bic => bic.Value));
        Assert.Equal("BBBBAQ02", iban.FindBic(specification, registry)?.Value);
        Assert.Empty(Bic.Parse("BBBBAQ02").GetBanks(registry));
    }
}
