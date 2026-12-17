using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace SchwiftyNET.Tests.Countries;

/// <summary>Checks the Country record, its named properties and static lookups (README: Countries, Country).</summary>
public sealed class CountryTests
{
    /// <summary>Checks the built-in country codes and names against pinned hashes, and that every country has a read-only named property that returns an equal record.</summary>
    [Fact]
    public void BuiltInCountriesMatchAllReferenceCodesAndExposeReadOnlyNamedProperties()
    {
        var countries = Country.All;
        var codes = countries.Select(country => $"{country.Alpha2}|{country.Alpha3}|{country.Numeric}");
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", codes))));
        var names = countries.Select(country => $"{country.Alpha2}|{country.Name}|{country.OfficialName}");
        var namesHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", names))));
        var properties = typeof(Country).GetProperties(BindingFlags.Public | BindingFlags.Static)
            .Where(property => property.PropertyType == typeof(Country)).ToArray();

        Assert.Equal(249, countries.Count);
        Assert.Equal("87E5728BCF96BEF52CF10E9B6A98CDDFFF7E99AC2ED9372B99B2138DB4A1F87D", hash);
        Assert.Equal("4BC0A94173749ED8130DD6DA43E7272476874275E9746C52B43B8AEEE6B8C1BE", namesHash);
        Assert.Equal(105, countries.Count(country => country.OfficialName is not null));
        Assert.Equal(countries.Count, properties.Length);
        var namedCountries = properties.Select(property =>
        {
            Assert.False(property.CanWrite);
            return Assert.IsType<Country>(property.GetValue(null));
        }).ToArray();
        Assert.Equal(countries.Count, namedCountries.Distinct().Count());
        foreach (var country in countries)
        {
            Assert.Contains(country, namedCountries);
            var decomposed = country.Name.Normalize(NormalizationForm.FormD);
            var ascii = new string(decomposed.Where(character =>
                CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray());
            var words = Regex.Split(ascii, "[^A-Za-z0-9]+").Where(word => word.Length > 0);
            var propertyName = string.Concat(words.Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
            var property = typeof(Country).GetProperty(propertyName);
            Assert.NotNull(property);
            var fromProperty = Assert.IsType<Country>(property.GetValue(null));
            Assert.Equal(country, fromProperty);
            Assert.NotSame(country, fromProperty);
            Assert.NotSame(fromProperty, property.GetValue(null));
            Assert.Same(country, Country.GetByAlpha2(country.Alpha2.Value));
            Assert.Same(country, Country.GetByAlpha3(country.Alpha3));
            Assert.Same(country, Country.GetByNumeric(country.Numeric));
            Assert.False(string.IsNullOrWhiteSpace(country.Name));
            Assert.Null(country.CommonName);
        }

        Assert.False(typeof(Country).GetProperty(nameof(Country.All))!.CanWrite);
        Assert.Throws<NotSupportedException>(() => ((IList<Country>)countries).Clear());
        Assert.Equal(Country.Belgium, Country.GetByAlpha2("BE"));
        Assert.Equal("BEL", Country.Belgium.Alpha3);
        Assert.Equal("056", Country.Belgium.Numeric);
        Assert.Equal("Belgium", Country.Belgium.Name);
    }

    /// <summary>Checks that the complete country list is ordered, unique and immutable.</summary>
    [Fact]
    public void AllContainsEveryCountryOnceInCodeOrderAndCannotBeModified()
    {
        var countries = Country.All;
        var alpha2Codes = countries.Select(country => country.Alpha2.Value).ToArray();
        var collection = Assert.IsAssignableFrom<IList<Country>>(countries);

        Assert.Equal(249, countries.Count);
        Assert.Equal(alpha2Codes.OrderBy(code => code, StringComparer.Ordinal), alpha2Codes);
        Assert.Equal(countries.Count, alpha2Codes.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(countries.Count, countries.Select(country => country.Alpha3).Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(countries.Count, countries.Select(country => country.Numeric).Distinct(StringComparer.Ordinal).Count());
        Assert.Contains(Country.Belgium, countries);
        Assert.Throws<NotSupportedException>(() => collection.Add(Country.Belgium));
        Assert.Throws<NotSupportedException>(() => collection.RemoveAt(0));
        Assert.Throws<NotSupportedException>(() => collection[0] = Country.Belgium);
        Assert.Throws<NotSupportedException>(() => collection.Clear());
    }

    /// <summary>Checks that the static lookups use a caller-supplied registry, keep the supplied names, and use the built-in registry for a null registry.</summary>
    [Fact]
    public void CountryFindsAndPreservesSuppliedMetadata()
    {
        var first = new Country("zz", "zzz", "001", "First", "Official first", "Common first");
        var second = new Country("YY", "YYY", "002", "Second");
        var records = new List<Country> { first, second };
        var registry = new CountryRegistry(records);
        Assert.Same(first, Country.GetByAlpha2(" z z ", registry));
        Assert.Same(second, Country.GetByAlpha3("y y y", registry));
        Assert.Same(first, Country.GetByNumeric("0 0 1", registry));
        Assert.Equal("First", first.Name);
        Assert.Equal("Official first", first.OfficialName);
        Assert.Equal("Common first", first.CommonName);
        Assert.Null(second.OfficialName);
        Assert.Null(second.CommonName);
        Assert.Null(Country.GetByAlpha2("WW", registry));
        Assert.Null(Country.GetByAlpha3("WWW", registry));
        Assert.Null(Country.GetByNumeric("999", registry));
        records.Clear();
        Assert.Same(first, Country.GetByAlpha2("ZZ", registry));
        Assert.Same(Country.GetByAlpha2("BE"), Country.GetByAlpha2("BE", null));
        Assert.Same(Country.GetByAlpha3("BEL"), Country.GetByAlpha3("BEL", null));
        Assert.Same(Country.GetByNumeric("056"), Country.GetByNumeric("056", null));
    }

    /// <summary>Checks that malformed country records, duplicate registry codes and null or malformed lookup codes are rejected.</summary>
    [Fact]
    public void CountryRejectsInvalidAndDuplicateRecords()
    {
        var first = new Country("ZZ", "ZZZ", "001", "First");
        Assert.Throws<ArgumentNullException>(() => new CountryRegistry(null!));
        Assert.Throws<ArgumentNullException>(() => new CountryRegistry([null!]));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("ZZ", "YYY", "002", "Second")]));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("YY", "ZZZ", "002", "Second")]));
        Assert.Throws<ArgumentException>(() => new CountryRegistry([first, new Country("YY", "YYY", "001", "Second")]));
        Assert.Equal("alpha2", Assert.Throws<ArgumentException>(() => new Country("Z1", "ZZZ", "001", "Name")).ParamName);
        Assert.Throws<ArgumentException>(() => new Country("ZZ", "ZZ1", "001", "Name"));
        Assert.Throws<ArgumentException>(() => new Country("ZZ", "ZZZ", "01", "Name"));
        Assert.Throws<ArgumentException>(() => new Country("ZZ", "ZZZ", "00A", "Name"));
        Assert.Throws<ArgumentException>(() => new Country("ZZ", "ZZZ", "001", " "));
        Assert.Equal("alpha2", Assert.Throws<ArgumentNullException>(() => Country.GetByAlpha2(null!)).ParamName);
        Assert.Throws<ArgumentNullException>(() => Country.GetByAlpha3(null!));
        Assert.Throws<ArgumentNullException>(() => Country.GetByNumeric(null!));
        Assert.Throws<ArgumentException>(() => Country.GetByAlpha2("Z"));
        Assert.Throws<ArgumentException>(() => Country.GetByAlpha3("Z1Z"));
        Assert.Throws<ArgumentException>(() => Country.GetByNumeric("1"));
    }

    /// <summary>Checks built-in country lookup for every IBAN, BBAN and BIC country code.</summary>
    [Fact]
    public void AccountNumberAndBicLookupsUseEveryBuiltInCountry()
    {
        foreach (var country in Country.All)
        {
            var bic = Bic.ParseWithIsoCountry($"AAAA{country.Alpha2}01");
            var iban = Iban.FromBban(country.Alpha2.Value, new Bban(country.Alpha2.Value, "000000000000001"));
            Assert.Same(country, bic.GetCountry());
            Assert.Same(country, iban.GetCountry());
            Assert.Same(country, iban.Bban.GetCountry());
            bic.ValidateCountry();
        }
    }

    /// <summary>Checks that XK and unknown country codes have no built-in country record, while BIC country validation accepts only XK.</summary>
    [Fact]
    public void UnknownAndXkCountriesHaveNoBuiltInMetadata()
    {
        var bic = Bic.Parse("AAAAXK01");
        var unknown = Bic.FromBankCode("ZZ", "01", new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01", "Fictitious")]));
        var iban = Iban.FromBban("ZZ", new Bban("ZZ", "000000000000001"));

        Assert.Null(bic.GetCountry());
        bic.ValidateCountry();
        Assert.Null(unknown.GetCountry());
        Assert.Throws<FormatException>(() => unknown.ValidateCountry());
        Assert.Null(iban.GetCountry());
        Assert.Null(iban.Bban.GetCountry());
    }
}
