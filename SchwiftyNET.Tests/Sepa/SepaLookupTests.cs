using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Sepa;

/// <summary>Checks the SEPA scheme lookup rules for BIC, IBAN and BBAN values (README: SEPA participation, Lookup rules).</summary>
public sealed class SepaLookupTests
{
    /// <summary>Checks that a BIC lookup returns the primary office's scheme for the office, its XXX form and an unlisted branch, while the registry returns null for that branch.</summary>
    /// <param name="scheme">The scheme listed for the primary office.</param>
    [Theory]
    [InlineData(SepaScheme.CreditTransfer)]
    [InlineData(SepaScheme.CoreDirectDebit)]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit)]
    [InlineData(SepaScheme.CardClearing)]
    public void BicSepaLookupFallsBackToPrimaryOfficeForEachScheme(SepaScheme scheme)
    {
        var registry = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", [scheme])]);

        Assert.Equal([scheme], Bic.Parse("AAAAZZ01").GetSepaSchemes(registry));
        Assert.Equal([scheme], Bic.Parse("AAAAZZ01XXX").GetSepaSchemes(registry));
        Assert.Equal([scheme], Bic.Parse("AAAAZZ01ABC").GetSepaSchemes(registry));
        Assert.Null(registry.GetSchemes("AAAAZZ01ABC"));
    }

    /// <summary>Checks that a listed branch uses its own schemes, even an empty set, and that an unknown BIC gives a read-only empty set.</summary>
    [Fact]
    public void BicSepaLookupPrefersBranchEntryEvenWhenEmpty()
    {
        var registry = new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAZZ01", [SepaScheme.CreditTransfer]),
            new SepaRegistryEntry("AAAAZZ01ABC", [SepaScheme.CardClearing]),
            new SepaRegistryEntry("AAAAZZ01DEF", [])
        ]);

        Assert.Equal([SepaScheme.CardClearing], Bic.Parse("AAAAZZ01ABC").GetSepaSchemes(registry));
        Assert.Empty(Bic.Parse("AAAAZZ01DEF").GetSepaSchemes(registry));
        var unknown = Bic.Parse("BBBBYY02ABC").GetSepaSchemes(registry);
        Assert.Empty(unknown);
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)unknown).Add(SepaScheme.CreditTransfer));
        Assert.Equal(Bic.Parse("AAAAZZ01").GetSepaSchemes(), Bic.Parse("AAAAZZ01").GetSepaSchemes(null));
    }

    /// <summary>Checks that IBAN and BBAN lookups resolve a scheme through a bank found by its combined bank and branch code, and return a read-only set.</summary>
    /// <param name="scheme">The scheme listed for the bank's BIC.</param>
    [Theory]
    [InlineData(SepaScheme.CreditTransfer)]
    [InlineData(SepaScheme.CoreDirectDebit)]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit)]
    [InlineData(SepaScheme.CardClearing)]
    public void IbanAndBbanResolveEachSepaSchemeUsingCompositeBankKey(SepaScheme scheme)
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var banks = new BankRegistry([new Bank("ZZ", "00123", "AAAAZZ01XXX", "Composite")]);
        var sepa = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", [scheme])]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);

        Assert.Equal([scheme], iban.GetSepaSchemes(specification, banks, sepa));
        Assert.Equal([scheme], iban.Bban.GetSepaSchemes(specification, banks, sepa));
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)iban.GetSepaSchemes(specification, banks, sepa)).Add(scheme));
    }

    /// <summary>Checks that IBAN and BBAN lookups return a read-only empty set for a bank without a BIC, an unlisted BIC, a BIC without schemes and an unknown bank.</summary>
    /// <param name="bankCode">The bank code that selects one of the four cases.</param>
    [Theory]
    [InlineData("01")]
    [InlineData("02")]
    [InlineData("03")]
    [InlineData("04")]
    public void IbanAndBbanReturnImmutableEmptySchemesForUnknownOrEmptyParticipation(string bankCode)
    {
        var specification = new IbanSpecification(
            "YY", "2!n13!n", 15, "YY2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var banks = new BankRegistry(
        [
            new Bank("YY", "01", null, "No BIC"),
            new Bank("YY", "02", "AAAAYY01", "Unknown participation"),
            new Bank("YY", "03", "BBBBYY01", "Empty participation")
        ]);
        var sepa = new SepaRegistry([new SepaRegistryEntry("BBBBYY01", [])]);
        var iban = Iban.FromBban(new Bban("YY", bankCode + "0000000000000"), specification);

        Assert.Empty(iban.GetSepaSchemes(specification, banks, sepa));
        var schemes = iban.Bban.GetSepaSchemes(specification, banks, sepa);
        Assert.Empty(schemes);
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)schemes).Add(SepaScheme.CreditTransfer));
    }

    /// <summary>Checks that IBAN and BBAN scheme lookups reject a null or mismatched specification and use the built-in registries for null registry arguments.</summary>
    [Fact]
    public void IbanAndBbanSepaLookupRejectsNullDependenciesAndMismatchedSpecification()
    {
        var specification = new IbanSpecification(
            "ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var wrongCountry = new IbanSpecification("YY", "15!n", 15, "YY2!n15!n", 19, false);
        var banks = new BankRegistry([]);
        var sepa = new SepaRegistry([]);
        var iban = Iban.FromBban(new Bban("ZZ", "000000000000001"), specification);

        Assert.Throws<ArgumentNullException>(() => iban.GetSepaSchemes(null!, banks, sepa));
        Assert.Throws<ArgumentNullException>(() => iban.Bban.GetSepaSchemes(null!, banks, sepa));
        Assert.Empty(iban.GetSepaSchemes(specification, null, sepa));
        Assert.Empty(iban.Bban.GetSepaSchemes(specification, null, sepa));
        Assert.Empty(iban.GetSepaSchemes(specification, banks, null));
        Assert.Empty(iban.Bban.GetSepaSchemes(specification, banks, null));
        Assert.Throws<IbanFormatException>(() => iban.GetSepaSchemes(wrongCountry, banks, sepa));
        Assert.Throws<BbanFormatException>(() => iban.Bban.GetSepaSchemes(wrongCountry, banks, sepa));
    }

    /// <summary>Checks that IBAN and BBAN scheme lookups use the primary office only when the bank's branch BIC is not listed.</summary>
    [Fact]
    public void IbanAndBbanSepaLookupFallsBackToPrimaryOfficeOnlyForUnlistedBranches()
    {
        var specification = new IbanSpecification(
            "YY", "2!n13!n", 15, "YY2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var banks = new BankRegistry(
        [
            new Bank("YY", "01", "AAAAYY01ABC", "Unlisted branch"),
            new Bank("YY", "02", "AAAAYY01DEF", "Empty branch"),
            new Bank("YY", "03", null, "No BIC"),
            new Bank("YY", "04", "AAAAYY01GHI", "Listed branch")
        ]);
        var sepa = new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAYY01", [SepaScheme.CreditTransfer]),
            new SepaRegistryEntry("AAAAYY01DEF", []),
            new SepaRegistryEntry("AAAAYY01GHI", [SepaScheme.CardClearing])
        ]);
        var fallback = Iban.FromBban(new Bban("YY", "010000000000000"), specification);
        var empty = Iban.FromBban(new Bban("YY", "020000000000000"), specification);
        var noBic = Iban.FromBban(new Bban("YY", "030000000000000"), specification);
        var listed = Iban.FromBban(new Bban("YY", "040000000000000"), specification);

        Assert.Equal([SepaScheme.CreditTransfer], fallback.GetSepaSchemes(specification, banks, sepa));
        Assert.Equal([SepaScheme.CreditTransfer], fallback.Bban.GetSepaSchemes(specification, banks, sepa));
        Assert.Empty(empty.GetSepaSchemes(specification, banks, sepa));
        Assert.Empty(empty.Bban.GetSepaSchemes(specification, banks, sepa));
        Assert.Empty(noBic.GetSepaSchemes(specification, banks, sepa));
        Assert.Empty(noBic.Bban.GetSepaSchemes(specification, banks, sepa));
        Assert.Equal([SepaScheme.CardClearing], listed.GetSepaSchemes(specification, banks, sepa));
        Assert.Equal([SepaScheme.CardClearing], listed.Bban.GetSepaSchemes(specification, banks, sepa));
    }
}
