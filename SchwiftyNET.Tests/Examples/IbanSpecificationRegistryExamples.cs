using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "IbanSpecificationRegistry".</summary>
public sealed class IbanSpecificationRegistryExamples
{
    private const string GermanIban = "DE89370400440532013000";
    private static readonly IbanSpecificationRegistry Registry = IbanSpecificationRegistry.Default;

    /// <summary>The registry lists its specifications and their country codes in the same order.</summary>
    [Fact]
    public void RegistryListsSpecificationsAndCountries()
    {
        Assert.Equal(Registry.Specifications.Count, Registry.Countries.Count);
        Assert.Equal(Registry.Specifications.Select(specification => specification.CountryCode.Value), Registry.Countries);
        Assert.Contains("DE", Registry.Countries);
    }

    /// <summary><c>GetSpecification</c> normalizes the country code and returns <c>null</c> for an unlisted country.</summary>
    [Fact]
    public void GetSpecificationReturnsNullForUnlistedCountries()
    {
        Assert.Equal(new CountryCode("DE"), Registry.GetSpecification("de")!.CountryCode);
        Assert.Null(Registry.GetSpecification("US"));
    }

    /// <summary><c>ParseIban</c> parses generically and then validates the layout of the IBAN's country.</summary>
    [Fact]
    public void ParseIbanValidatesTheCountryLayout()
    {
        Assert.Equal(GermanIban, Registry.ParseIban("DE89 3704 0044 0532 0130 00").Value);
        Assert.True(Registry.TryParseIban(GermanIban, out var parsed));
        Assert.Equal(GermanIban, parsed!.Value);
    }

    /// <summary>An IBAN of an unlisted country is rejected instead of falling back to generic validation.</summary>
    [Fact]
    public void ParseIbanRejectsUnlistedCountries()
    {
        var american = Iban.FromBban("US", new Bban("US", "12345678901234"));

        Assert.Throws<IbanFormatException>(() => Registry.ParseIban(american.Value));
        Assert.False(Registry.TryParseIban(american.Value, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary><c>ParseBban</c> validates a BBAN against the layout of its country.</summary>
    [Fact]
    public void ParseBbanValidatesTheCountryLayout()
    {
        Assert.Equal("370400440532013000", Registry.ParseBban("DE", "3704 0044 0532 0130 00").Value);
        Assert.True(Registry.TryParseBban("DE", "370400440532013000", out _));
        Assert.Throws<BbanFormatException>(() => Registry.ParseBban("DE", "123"));
        Assert.False(Registry.TryParseBban("DE", "123", out _));
    }

    /// <summary>A BBAN of an unlisted country is rejected.</summary>
    [Fact]
    public void ParseBbanRejectsUnlistedCountries()
    {
        Assert.Throws<BbanFormatException>(() => Registry.ParseBban("US", "12345678901234"));
        Assert.False(Registry.TryParseBban("US", "12345678901234", out _));
    }

    /// <summary>A registry can be created from your own specifications; country codes must be unique.</summary>
    [Fact]
    public void RegistryCanBeCreatedFromYourOwnSpecifications()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var registry = new IbanSpecificationRegistry([specification]);

        Assert.Same(specification, registry.GetSpecification("ZZ"));
        Assert.Equal(["ZZ"], registry.Countries);
        Assert.Throws<ArgumentException>(() => new IbanSpecificationRegistry([specification, specification]));
    }
}
