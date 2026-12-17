using Xunit;

namespace SchwiftyNET.Tests.Countries;

/// <summary>Checks built-in and caller-supplied CountryRegistry instances (README: Countries, CountryRegistry).</summary>
public sealed class CountryRegistryTests
{
    /// <summary>Checks that the built-in registry finds every country by each of its codes and reports assignment correctly for every two-letter code.</summary>
    [Fact]
    public void DefaultRegistryIndexesEveryBuiltInCountryAndCode()
    {
        var registry = CountryRegistry.Default;

        Assert.Same(registry, CountryRegistry.Default);
        Assert.Equal(Country.All, registry.Countries);
        foreach (var country in Country.All)
        {
            Assert.Same(country, registry.GetByAlpha2(country.Alpha2.Value));
            Assert.Same(country, registry.GetByAlpha3(country.Alpha3));
            Assert.Same(country, registry.GetByNumeric(country.Numeric));
            Assert.True(registry.IsAssigned(country.Alpha2.Value));
        }

        for (var first = 'A'; first <= 'Z'; first++)
        {
            for (var second = 'A'; second <= 'Z'; second++)
            {
                var code = string.Concat(first, second);
                Assert.Equal(Country.All.Any(country => country.Alpha2.Value == code), registry.IsAssigned(code));
            }
        }
    }

    /// <summary>Checks that a caller-supplied registry copies its input, keeps the order and names, normalizes lookup keys and is read-only.</summary>
    [Fact]
    public void SuppliedRegistryPreservesOrderMetadataAndReadOnlyResults()
    {
        var second = new Country("YY", "YYY", "002", "Second", "Official second", "Common second");
        var first = new Country("ZZ", "ZZZ", "001", "First");
        var supplied = new List<Country> { second, first };
        var registry = new CountryRegistry(supplied);
        supplied.Clear();

        Assert.Equal(new[] { second, first }, registry.Countries);
        Assert.Same(second, registry.GetByAlpha2(" y y "));
        Assert.Same(second, registry.GetByAlpha3("y y y"));
        Assert.Same(second, registry.GetByNumeric("0 0 2"));
        Assert.Equal("Official second", registry.GetByAlpha2("YY")!.OfficialName);
        Assert.Equal("Common second", registry.GetByAlpha2("YY")!.CommonName);
        Assert.Null(registry.GetByAlpha2("ZZ")!.OfficialName);
        Assert.True(registry.IsAssigned("yy"));
        Assert.False(registry.IsAssigned("WW"));
        Assert.Null(registry.GetByAlpha2("WW"));
        Assert.Null(registry.GetByAlpha3("WWW"));
        Assert.Null(registry.GetByNumeric("999"));
        Assert.Throws<NotSupportedException>(() => ((IList<Country>)registry.Countries).Clear());
    }

    /// <summary>Checks that a registry rejects null input and duplicate codes, supports an empty set, and rejects null or malformed lookup codes.</summary>
    [Fact]
    public void RegistryRejectsNullMalformedAndDuplicateCountryRecords()
    {
        Assert.Throws<ArgumentNullException>(() => new CountryRegistry(null!));
        Assert.Throws<ArgumentNullException>(() => new CountryRegistry([null!]));

        var first = new Country("ZZ", "ZZZ", "001", "First");
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("ZZ", "YYY", "002", "Second")]));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("YY", "ZZZ", "002", "Second")]));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("YY", "YYY", "001", "Second")]));

        var registry = new CountryRegistry([]);
        Assert.Empty(registry.Countries);
        Assert.False(registry.IsAssigned("ZZ"));
        Assert.Throws<ArgumentNullException>(() => registry.GetByAlpha2(null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetByAlpha3(null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetByNumeric(null!));
        Assert.Throws<ArgumentException>(() => registry.GetByAlpha2("Z"));
        Assert.Throws<ArgumentException>(() => registry.GetByAlpha3("Z1Z"));
        Assert.Throws<ArgumentException>(() => registry.GetByNumeric("1"));
    }
}
