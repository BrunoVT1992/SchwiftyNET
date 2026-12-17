using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "SEPA participation".</summary>
public sealed class SepaExamples
{
    private static readonly SepaRegistry Registry = new(
    [
        new SepaRegistryEntry("AAAAAQ01", [SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit]),
        new SepaRegistryEntry("AAAAAQ01GHI", [SepaScheme.CardClearing]),
        new SepaRegistryEntry("AAAAAQ01DEF", [])
    ]);

    /// <summary>Each scheme has a registry code.</summary>
    /// <param name="scheme">The SEPA scheme.</param>
    /// <param name="code">The registry code of the scheme.</param>
    [Theory]
    [InlineData(SepaScheme.CreditTransfer, "SCT")]
    [InlineData(SepaScheme.CoreDirectDebit, "COR")]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit, "B2B")]
    [InlineData(SepaScheme.CardClearing, "SCC")]
    public void SchemeCodesMapToTheSchemes(SepaScheme scheme, string code)
    {
        Assert.Equal(code, SepaSchemeCodes.ToCode(scheme));
        Assert.True(SepaSchemeCodes.TryParse(code, out var parsed));
        Assert.Equal(scheme, parsed);
    }

    /// <summary><c>SepaSchemeCodes.TryParse</c> normalizes the code and returns <c>false</c> for an unknown one.</summary>
    [Fact]
    public void TryParseNormalizesAndRejectsUnknownCodes()
    {
        Assert.True(SepaSchemeCodes.TryParse(" sct ", out var scheme));
        Assert.Equal(SepaScheme.CreditTransfer, scheme);
        Assert.False(SepaSchemeCodes.TryParse("XYZ", out _));
        Assert.False(SepaSchemeCodes.TryParse(null, out _));
    }

    /// <summary>An entry normalizes its BIC and keeps a read-only copy of its schemes.</summary>
    [Fact]
    public void EntryNormalizesTheBicAndCopiesTheSchemes()
    {
        var schemes = new List<SepaScheme> { SepaScheme.CreditTransfer };
        var entry = new SepaRegistryEntry("aaaaaq01", schemes);

        schemes.Clear();

        Assert.Equal("AAAAAQ01", entry.Bic);
        Assert.True(entry.Schemes.SetEquals([SepaScheme.CreditTransfer]));
    }

    /// <summary>The built-in registry lists the four schemes of COBADEFF.</summary>
    [Fact]
    public void BuiltInRegistryListsTheSchemesOfABic()
    {
        var listed = SepaRegistry.Default.GetSchemes("COBADEFF");

        Assert.NotNull(listed);
        Assert.True(listed.SetEquals(Enum.GetValues<SepaScheme>()));
        Assert.True(Bic.Parse("COBADEFF").GetSepaSchemes().SetEquals(listed));
    }

    /// <summary>For an unlisted BIC, <c>GetSchemes</c> returns <c>null</c> and the BIC lookup returns an empty set.</summary>
    [Fact]
    public void UnlistedBicGivesNullOrAnEmptySet()
    {
        Assert.Null(Registry.GetSchemes("BBBBAQ01"));
        Assert.Empty(Bic.Parse("BBBBAQ01").GetSepaSchemes(Registry));
    }

    /// <summary>For a listed BIC, both lookups return its schemes; an <c>XXX</c> suffix is ignored.</summary>
    [Fact]
    public void ListedBicGivesItsSchemes()
    {
        var expected = new[] { SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit };

        Assert.True(Registry.GetSchemes("AAAAAQ01")!.SetEquals(expected));
        Assert.True(Registry.GetSchemes("AAAAAQ01XXX")!.SetEquals(expected));
        Assert.True(Bic.Parse("AAAAAQ01").GetSepaSchemes(Registry).SetEquals(expected));
    }

    /// <summary>
    /// For an unlisted branch of a listed primary office, <c>GetSchemes</c> returns <c>null</c> while the
    /// BIC lookup falls back to the primary office.
    /// </summary>
    [Fact]
    public void UnlistedBranchFallsBackToThePrimaryOffice()
    {
        Assert.Null(Registry.GetSchemes("AAAAAQ01ABC"));
        Assert.True(Bic.Parse("AAAAAQ01ABC").GetSepaSchemes(Registry)
            .SetEquals([SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit]));
    }

    /// <summary>A directly listed branch overrides its primary office, even when its own set is empty.</summary>
    [Fact]
    public void ListedBranchOverridesItsPrimaryOffice()
    {
        Assert.True(Bic.Parse("AAAAAQ01GHI").GetSepaSchemes(Registry).SetEquals([SepaScheme.CardClearing]));
        Assert.Empty(Bic.Parse("AAAAAQ01DEF").GetSepaSchemes(Registry));
        Assert.Empty(Registry.GetSchemes("AAAAAQ01DEF")!);
    }

    /// <summary>An IBAN or BBAN lookup uses the schemes of the BIC found in the bank registry.</summary>
    [Fact]
    public void IbanAndBbanUseTheBicFoundInTheBankRegistry()
    {
        var specification = new IbanSpecification(
            "AQ", "2!n13!n", 15, "AQ2!n2!n13!n", 19, inSepaZone: true,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var banks = new BankRegistry([new Bank("AQ", "01", "AAAAAQ01GHI", "Example Bank")]);
        var iban = Iban.FromBban(new Bban("AQ", "010000000000000"), specification);

        Assert.True(iban.GetSepaSchemes(specification, banks, Registry).SetEquals([SepaScheme.CardClearing]));
        Assert.True(iban.Bban.GetSepaSchemes(specification, banks, Registry).SetEquals([SepaScheme.CardClearing]));
    }

    /// <summary>The country-level SEPA-zone flag is independent of scheme participation.</summary>
    [Fact]
    public void SepaZoneFlagIsIndependentOfSchemeParticipation()
    {
        var specification = new IbanSpecification(
            "AQ", "2!n13!n", 15, "AQ2!n2!n13!n", 19, inSepaZone: true,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var banks = new BankRegistry([new Bank("AQ", "01", "BBBBAQ01", "Bank without SEPA listing")]);
        var iban = Iban.FromBban(new Bban("AQ", "010000000000000"), specification);

        Assert.True(iban.IsInSepaZone(specification));
        Assert.Empty(iban.GetSepaSchemes(specification, banks, Registry));
    }

    /// <summary>A registry requires unique canonical BICs and keeps its entries in their original order.</summary>
    [Fact]
    public void RegistryRequiresUniqueCanonicalBics()
    {
        Assert.Equal(["AAAAAQ01", "AAAAAQ01GHI", "AAAAAQ01DEF"], Registry.Entries.Select(entry => entry.Bic));
        Assert.Throws<ArgumentException>(() => new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAAQ01", []),
            new SepaRegistryEntry("AAAAAQ01XXX", [])
        ]));
    }

    /// <summary>The built-in snapshot has no listed BIC with an empty scheme set.</summary>
    [Fact]
    public void BuiltInSnapshotHasNoKnownEmptyEntries()
    {
        Assert.DoesNotContain(SepaRegistry.Default.Entries, entry => entry.Schemes.Count == 0);
    }
}
