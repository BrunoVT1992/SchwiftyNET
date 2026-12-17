using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Built-in registries".</summary>
public sealed class BuiltInRegistryExamples
{
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
    private static readonly Iban GermanIban = Iban.Parse("DE89370400440532013000");

    /// <summary>The built-in IBAN specification registry has 127 layouts, 22 of them aspirational.</summary>
    [Fact]
    public void SpecificationRegistryContainsTheDocumentedLayouts()
    {
        var specifications = IbanSpecificationRegistry.Default.Specifications;

        Assert.Equal(127, specifications.Count);
        Assert.Equal(22, specifications.Count(specification => specification.Aspirational));
    }

    /// <summary>The built-in bank registry has 34,142 records across 47 countries.</summary>
    [Fact]
    public void BankRegistryContainsTheDocumentedRecords()
    {
        Assert.Equal(34142, BankRegistry.Default.Banks.Count);
        Assert.Equal(47, BankRegistry.Default.Countries.Count);
    }

    /// <summary>The built-in SEPA registry has 4,724 BICs across 49 countries and 13,166 scheme memberships.</summary>
    [Fact]
    public void SepaRegistryContainsTheDocumentedMemberships()
    {
        var entries = SepaRegistry.Default.Entries;

        Assert.Equal(4724, entries.Count);
        Assert.Equal(49, entries.Select(entry => entry.Bic.Substring(4, 2)).Distinct().Count());
        Assert.Equal(13166, entries.Sum(entry => entry.Schemes.Count));
        Assert.Equal(4704, entries.Count(entry => entry.Schemes.Contains(SepaScheme.CreditTransfer)));
        Assert.Equal(3616, entries.Count(entry => entry.Schemes.Contains(SepaScheme.CoreDirectDebit)));
        Assert.Equal(2988, entries.Count(entry => entry.Schemes.Contains(SepaScheme.BusinessToBusinessDirectDebit)));
        Assert.Equal(1858, entries.Count(entry => entry.Schemes.Contains(SepaScheme.CardClearing)));
    }

    /// <summary>The built-in country registry has 249 records.</summary>
    [Fact]
    public void CountryRegistryContainsTheDocumentedRecords()
    {
        Assert.Equal(249, CountryRegistry.Default.Countries.Count);
    }

    /// <summary>Each <c>Default</c> registry is one shared, read-only instance.</summary>
    [Fact]
    public void DefaultRegistriesAreSharedAndReadOnly()
    {
        Assert.Same(IbanSpecificationRegistry.Default, IbanSpecificationRegistry.Default);
        Assert.Same(BankRegistry.Default, BankRegistry.Default);
        Assert.Same(SepaRegistry.Default, SepaRegistry.Default);
        Assert.Same(CountryRegistry.Default, CountryRegistry.Default);
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)BankRegistry.Default.Banks).Clear());
    }

    /// <summary>An omitted or <c>null</c> registry argument uses the built-in registry.</summary>
    [Fact]
    public void OmittedOrNullRegistryArgumentsUseTheBuiltInRegistry()
    {
        Assert.Equal("COBADEFF", GermanIban.FindBic(German)?.Value);
        Assert.Equal("COBADEFF", GermanIban.FindBic(German, null)?.Value);
        Assert.Equal("COBADEFF", GermanIban.FindBic(German, BankRegistry.Default)?.Value);
    }

    /// <summary>A caller-supplied registry replaces the built-in one for that call.</summary>
    [Fact]
    public void CallerSuppliedRegistryOverridesTheBuiltInRegistry()
    {
        var banks = new BankRegistry([new Bank("DE", "37040044", "AAAADEFF", "Example Bank")]);

        Assert.Equal("AAAADEFF", GermanIban.FindBic(German, banks)?.Value);
    }

    /// <summary>Aspirational layouts belong to countries outside the SWIFT IBAN registry, such as Senegal.</summary>
    [Fact]
    public void AspirationalLayoutsAreFlagged()
    {
        Assert.True(IbanSpecificationRegistry.Default.GetSpecification("SN")!.Aspirational);
        Assert.False(German.Aspirational);
    }

    /// <summary>Specifications and registries can be created from your own data; these values are fictitious.</summary>
    [Fact]
    public void UseYourOwnSpecificationAndBankRegistry()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2)
            });
        var banks = new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01", "Example Bank")]);

        var iban = Iban.FromBban(new Bban("ZZ", "010000000000000"), specification);
        var candidates = iban.GetBicCandidates(specification, banks);

        Assert.Equal("ZZ49010000000000000", iban.Value);
        Assert.Equal(["AAAAZZ01"], candidates.Select(bic => bic.Value));
    }

    /// <summary>All registry data is compiled into the library: it references only .NET assemblies and embeds no data files.</summary>
    [Fact]
    public void BuiltInDataNeedsNoExternalPackagesOrDataFiles()
    {
        var assembly = typeof(Iban).Assembly;

        Assert.All(assembly.GetReferencedAssemblies(), reference => Assert.StartsWith("System.", reference.Name));
        Assert.Empty(assembly.GetManifestResourceNames());
    }
}
