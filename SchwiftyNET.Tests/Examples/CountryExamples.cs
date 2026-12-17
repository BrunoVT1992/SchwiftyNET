using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Countries".</summary>
public sealed class CountryExamples
{
    /// <summary><see cref="CountryCode"/> normalizes a two-letter code and checks its structure, not its assignment.</summary>
    [Fact]
    public void CountryCodeChecksStructureOnly()
    {
        Assert.Equal("ZZ", new CountryCode(" zz ").Value);
        Assert.Equal("ZZ", new CountryCode("zz").ToString());
        Assert.Throws<ArgumentException>(() => new CountryCode("D1"));
    }

    /// <summary>A country record exposes its three codes and its names.</summary>
    [Fact]
    public void CountryRecordExposesCodesAndNames()
    {
        var belgium = Country.Belgium;

        Assert.Equal(new CountryCode("BE"), belgium.Alpha2);
        Assert.Equal("BEL", belgium.Alpha3);
        Assert.Equal("056", belgium.Numeric);
        Assert.Equal("Belgium", belgium.Name);
    }

    /// <summary>A country can be created from your own data without checking ISO assignment.</summary>
    [Fact]
    public void CountryCanBeCreatedFromYourOwnData()
    {
        var country = new Country("zz", "zzz", "999", "Example", officialName: "Republic of Example");

        Assert.Equal(new CountryCode("ZZ"), country.Alpha2);
        Assert.Equal("ZZZ", country.Alpha3);
        Assert.Equal("999", country.Numeric);
        Assert.Equal("Republic of Example", country.OfficialName);
        Assert.Null(country.CommonName);
    }

    /// <summary><c>Country.All</c> lists the 249 built-in records.</summary>
    [Fact]
    public void AllListsEveryBuiltInCountry()
    {
        Assert.Equal(249, Country.All.Count);
        Assert.Contains(Country.Germany, Country.All);
    }

    /// <summary>Each named country property creates a new, equal record.</summary>
    [Fact]
    public void NamedPropertiesCreateEqualRecords()
    {
        Assert.Equal(Country.Belgium, Country.Belgium);
        Assert.NotSame(Country.Belgium, Country.Belgium);
    }

    /// <summary>The static lookups find a country by alpha-2, alpha-3 or numeric code.</summary>
    [Fact]
    public void StaticLookupsFindACountryByEachCode()
    {
        Assert.Equal("Belgium", Country.GetByAlpha2("be")!.Name);
        Assert.Equal("Belgium", Country.GetByAlpha3("BEL")!.Name);
        Assert.Equal("Belgium", Country.GetByNumeric("056")!.Name);
        Assert.True(Country.IsAssigned("BE"));
    }

    /// <summary>The registry lookups return the same records as the static lookups.</summary>
    [Fact]
    public void RegistryLookupsMatchTheStaticLookups()
    {
        var registry = CountryRegistry.Default;

        Assert.Same(Country.GetByAlpha2("BE"), registry.GetByAlpha2("BE"));
        Assert.Same(Country.GetByAlpha3("BEL"), registry.GetByAlpha3("BEL"));
        Assert.Same(Country.GetByNumeric("056"), registry.GetByNumeric("056"));
        Assert.True(registry.IsAssigned("BE"));
        Assert.Equal(249, registry.Countries.Count);
    }

    /// <summary>A registry created from your own records can replace the built-in one; codes must be unique.</summary>
    [Fact]
    public void CustomRegistryCanReplaceTheBuiltInRegistry()
    {
        var example = new Country("ZZ", "ZZZ", "999", "Example");
        var registry = new CountryRegistry([example]);

        Assert.Same(example, Country.GetByAlpha2("ZZ", registry));
        Assert.True(Country.IsAssigned("ZZ", registry));
        Assert.Null(Country.GetByAlpha2("ZZ"));
        Assert.Null(Country.GetByAlpha2("BE", registry));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([example, example]));
    }

    /// <summary>A malformed code throws; a well-formed but unlisted code returns <c>null</c> or <c>false</c>.</summary>
    [Fact]
    public void MalformedCodesThrowAndUnlistedCodesReturnNull()
    {
        Assert.Throws<ArgumentException>(() => Country.GetByAlpha2("D"));
        Assert.Throws<ArgumentException>(() => Country.GetByAlpha3("DE"));
        Assert.Throws<ArgumentException>(() => Country.GetByNumeric("56"));
        Assert.Null(Country.GetByAlpha2("ZZ"));
        Assert.False(Country.IsAssigned("ZZ"));
    }

    /// <summary>XK (Kosovo) is not in the country snapshot, but the BIC ISO-country checks accept it.</summary>
    [Fact]
    public void KosovoIsNotInTheCountrySnapshot()
    {
        Assert.False(Country.IsAssigned("XK"));
        Assert.Null(Bic.Parse("AAAAXKPR").GetCountry());
        Assert.Equal("AAAAXKPR", Bic.ParseWithIsoCountry("AAAAXKPR").Value);
    }
}
