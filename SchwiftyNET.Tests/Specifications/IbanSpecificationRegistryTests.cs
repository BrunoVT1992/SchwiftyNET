using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Specifications;

/// <summary>Checks caller-supplied IbanSpecificationRegistry instances (README: IbanSpecificationRegistry).</summary>
public sealed class IbanSpecificationRegistryTests
{
    /// <summary>Checks that a caller-supplied registry copies its input, keeps the order and the aspirational flag, normalizes lookup keys and is read-only.</summary>
    [Fact]
    public void SpecificationRegistryIndexesAllSuppliedCountriesAndPreservesAspirationalEntries()
    {
        var first = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var aspirational = new IbanSpecification("YY", "15!c", 15, "YY2!n15!c", 19, false, aspirational: true);
        var source = new List<IbanSpecification> { first, aspirational };
        var registry = new IbanSpecificationRegistry(source);
        source.Clear();

        Assert.Equal([new CountryCode("ZZ"), new CountryCode("YY")], registry.Countries);
        Assert.Equal([first, aspirational], registry.Specifications);
        Assert.Same(first, registry.GetSpecification(" z z "));
        Assert.Same(aspirational, registry.GetSpecification("yy"));
        Assert.True(registry.GetSpecification("YY")!.Aspirational);
        Assert.Null(registry.GetSpecification("XX"));
        Assert.Throws<NotSupportedException>(() => ((IList<CountryCode>)registry.Countries).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<IbanSpecification>)registry.Specifications).Clear());

        var iban = Iban.FromBban(new Bban("YY", "A00000000000001"), registry.GetSpecification("YY")!);
        Assert.Equal(iban, Iban.Parse(iban.Value, registry.GetSpecification(iban.CountryCode.Value)!));
    }

    /// <summary>Checks that a registry supports an empty set and rejects null input, null entries and duplicate country codes.</summary>
    [Fact]
    public void SpecificationRegistryRejectsDuplicatesAndNullInputsAndSupportsEmptyRegistry()
    {
        var first = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var duplicate = new IbanSpecification("zz", "15!c", 15, "ZZ2!n15!c", 19, false, aspirational: true);
        var registry = new IbanSpecificationRegistry([]);

        Assert.Empty(registry.Countries);
        Assert.Empty(registry.Specifications);
        Assert.Null(registry.GetSpecification("ZZ"));
        Assert.Throws<ArgumentNullException>(() => new IbanSpecificationRegistry(null!));
        Assert.Throws<ArgumentNullException>(() => new IbanSpecificationRegistry([null!]));
        Assert.Throws<ArgumentNullException>(() => registry.GetSpecification(null!));
        var exception = Assert.Throws<ArgumentException>(() => new IbanSpecificationRegistry([first, duplicate]));
        Assert.Equal("specifications", exception.ParamName);
    }

    /// <summary>Checks that <c>GetSpecification</c> rejects a malformed country code and names the parameter.</summary>
    /// <param name="countryCode">The malformed country code.</param>
    [Theory]
    [InlineData("")]
    [InlineData("Z")]
    [InlineData("ZZZ")]
    [InlineData("Z1")]
    [InlineData("\u00c9Z")]
    public void SpecificationRegistryRejectsMalformedCountryCodes(string countryCode)
    {
        var registry = new IbanSpecificationRegistry([]);

        var exception = Assert.Throws<ArgumentException>(() => registry.GetSpecification(countryCode));
        Assert.Equal("countryCode", exception.ParamName);
    }

    /// <summary>Checks that the registry parses IBANs and BBANs with the specification of their country, including an aspirational one.</summary>
    /// <param name="country">The country code of the supplied specification.</param>
    /// <param name="format">The BBAN format expression.</param>
    /// <param name="value">A BBAN that matches the format.</param>
    /// <param name="aspirational">Whether the specification is marked aspirational.</param>
    [Theory]
    [InlineData("ZZ", "15!n", "000000000000001", false)]
    [InlineData("YY", "15!c", "ABC000000000001", true)]
    public void SpecificationRegistryParsesUsingEachSuppliedCountry(
        string country, string format, string value, bool aspirational)
    {
        var specification = new IbanSpecification(country, format, 15, country + "2!n" + format, 19, false,
            aspirational: aspirational);
        var registry = new IbanSpecificationRegistry([specification]);
        var expected = Iban.FromBban(new Bban(country, value), specification);

        Assert.Equal(expected, registry.ParseIban(expected.Formatted.ToLowerInvariant()));
        Assert.True(registry.TryParseIban(expected.Value, out var parsedIban));
        Assert.Equal(expected, parsedIban);
        Assert.Equal(expected.Bban, registry.ParseBban(country.ToLowerInvariant(), value));
        Assert.True(registry.TryParseBban(country, value, out var parsedBban));
        Assert.Equal(expected.Bban, parsedBban);
    }

    /// <summary>Checks that registry parsing rejects unlisted countries, layout mismatches and malformed or null input, with the <c>TryParse</c> methods returning false.</summary>
    [Fact]
    public void SpecificationRegistryParsingRejectsUnknownCountriesAndInvalidValues()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var registry = new IbanSpecificationRegistry([specification]);
        var unknown = Iban.FromBban("YY", new Bban("YY", "000000000000001"));
        var wrongFormat = Iban.FromBban("ZZ", new Bban("ZZ", "A00000000000001"));

        Assert.Throws<IbanFormatException>(() => registry.ParseIban(unknown.Value));
        Assert.Throws<IbanFormatException>(() => registry.ParseIban(wrongFormat.Value));
        Assert.Throws<IbanFormatException>(() => registry.ParseIban("bad"));
        Assert.Throws<ArgumentNullException>(() => registry.ParseIban(null!));
        Assert.False(registry.TryParseIban(unknown.Value, out var unknownIban));
        Assert.Null(unknownIban);
        Assert.False(registry.TryParseIban(wrongFormat.Value, out _));
        Assert.False(registry.TryParseIban("bad", out _));
        Assert.False(registry.TryParseIban(null, out _));

        Assert.Throws<BbanFormatException>(() => registry.ParseBban("YY", "000000000000001"));
        Assert.Throws<BbanFormatException>(() => registry.ParseBban("ZZ", "A00000000000001"));
        Assert.Throws<BbanFormatException>(() => registry.ParseBban("ZZ", "123!"));
        Assert.Throws<ArgumentNullException>(() => registry.ParseBban(null!, "1"));
        Assert.False(registry.TryParseBban("YY", "000000000000001", out var unknownBban));
        Assert.Null(unknownBban);
        Assert.False(registry.TryParseBban("ZZ", "A00000000000001", out _));
        Assert.False(registry.TryParseBban("ZZ", "123!", out _));
        Assert.False(registry.TryParseBban(null, null, out _));
    }
}
