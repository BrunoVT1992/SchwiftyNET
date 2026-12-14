using System.Globalization;
using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class BuiltInIbanSpecificationRegistryTests
{
    /// <summary>Checks every built-in country specification against the independent source snapshot.</summary>
    [Fact]
    public void BuiltInSpecificationsPreserveEverySourceField()
    {
        var registry = IbanSpecificationRegistry.Default;
        var fixtures = IbanSpecificationFixtures.All;

        Assert.Equal(127, fixtures.Length);
        Assert.Equal(fixtures.Length, registry.Specifications.Count);
        Assert.Equal(fixtures.Length, registry.Countries.Count);
        Assert.Equal(
            fixtures.Select(fixture => fixture.CountryCode).OrderBy(code => code, StringComparer.Ordinal),
            registry.Countries.OrderBy(code => code, StringComparer.Ordinal));
        Assert.Same(registry, IbanSpecificationRegistry.Default);

        foreach (var expected in fixtures)
        {
            var specification = Assert.IsType<IbanSpecification>(registry.GetSpecification(expected.CountryCode));

            Assert.Equal(new CountryCode(expected.CountryCode), specification.CountryCode);
            Assert.Equal(expected.BbanFormat, specification.BbanFormat);
            Assert.Equal(expected.BbanLength, specification.BbanLength);
            Assert.Equal(expected.IbanFormat, specification.IbanFormat);
            Assert.Equal(expected.IbanLength, specification.IbanLength);
            Assert.Equal(expected.InSepaZone, specification.InSepaZone);
            Assert.Equal(expected.Aspirational, specification.Aspirational);
            Assert.Equal(expected.IbanLength, expected.BbanLength + 4);
            Assert.InRange(expected.IbanLength, 15, 34);
            Assert.Equal(
                ParsePositions(expected.Positions).OrderBy(pair => pair.Key),
                specification.Positions.OrderBy(pair => pair.Key));
            Assert.Equal(
                expected.LookupComponents.Length == 0
                    ? new[] { BbanComponent.BankCode }
                    : ParseComponents(expected.LookupComponents),
                specification.BicLookupComponents);
            Assert.Equal(
                ParseDefaults(expected.Defaults).OrderBy(pair => pair.Key, StringComparer.Ordinal),
                specification.Defaults.OrderBy(pair => pair.Key, StringComparer.Ordinal));
            Assert.Equal(specification.Positions.Values.Any(range => range.Length > 0), specification.HasPositions);
            Assert.Same(specification, registry.GetSpecification(expected.CountryCode.ToLowerInvariant()));
        }
    }

    /// <summary>
    /// Validates independent source-format vectors and registry parsing for every country.
    /// These vectors check structural syntax only, not national checksums or account existence.
    /// </summary>
    [Fact]
    public void BuiltInSpecificationsParseValidSourceVectorsAndRejectInvalidVectors()
    {
        var registry = IbanSpecificationRegistry.Default;
        var banks = BankRegistry.Default;

        foreach (var expected in IbanSpecificationFixtures.All)
        {
            var specification = Assert.IsType<IbanSpecification>(registry.GetSpecification(expected.CountryCode));
            Assert.Equal(expected.BbanLength, expected.ValidBban.Length);

            var bban = Bban.Parse(expected.CountryCode, expected.ValidBban, specification);
            Assert.Equal(expected.ValidBban, bban.Value);
            Assert.Equal(bban, registry.ParseBban(expected.CountryCode, expected.ValidBban));
            Assert.True(Bban.TryParse(expected.CountryCode, expected.ValidBban, specification, out var parsedBban));
            Assert.Equal(bban, parsedBban);
            Assert.True(registry.TryParseBban(expected.CountryCode, expected.ValidBban, out parsedBban));
            Assert.Equal(bban, parsedBban);

            var ibanValue = CreateIban(expected.CountryCode, expected.ValidBban);
            var iban = Iban.Parse(ibanValue, specification);
            Assert.Equal(ibanValue, iban.Value);
            Assert.Equal(expected.CountryCode, iban.CountryCode.Value);
            Assert.Equal(ibanValue.Substring(2, 2), iban.ChecksumDigits);
            Assert.Equal(expected.ValidBban, iban.Bban.Value);
            Assert.Equal(expected.BbanLength, bban.Length);
            Assert.Equal(expected.IbanLength, iban.Length);
            Assert.Equal(ibanValue, iban.ToString());
            Assert.Equal(expected.ValidBban, bban.ToString());
            Assert.Equal(string.Join(" ", ibanValue.Chunk(4).Select(group => new string(group))), iban.Formatted);
            Assert.Equal(string.Join(" ", expected.ValidBban.Chunk(4).Select(group => new string(group))), bban.Formatted);
            Assert.Equal(iban, Iban.Parse(iban.Formatted, specification));
            Assert.Equal(bban, Bban.Parse(expected.CountryCode.ToLowerInvariant(), bban.Formatted, specification));
            Assert.Equal(iban, registry.ParseIban(ibanValue));
            Assert.True(Iban.TryParse(ibanValue, specification, out var parsedIban));
            Assert.Equal(iban, parsedIban);
            Assert.True(registry.TryParseIban(ibanValue, out parsedIban));
            Assert.Equal(iban, parsedIban);
            Assert.Equal(iban, Iban.FromBban(bban, specification));
            Assert.Equal(iban, Iban.FromBban(expected.CountryCode.ToLowerInvariant(), bban));

            var randomBban = Bban.GenerateRandom(specification, new Random(8731));
            var randomIban = Iban.GenerateRandom(specification, new Random(8731));
            randomBban.Validate(specification);
            randomIban.Validate(specification);
            Assert.Equal(expected.BbanLength, randomBban.Length);
            Assert.Equal(expected.IbanLength, randomIban.Length);

            foreach (var component in Enum.GetValues<BbanComponent>())
            {
                var expectedComponent = specification.Positions.TryGetValue(component, out var range)
                    ? expected.ValidBban.Substring(range.Start, range.Length)
                    : string.Empty;
                Assert.Equal(expectedComponent, bban.GetComponent(specification, component));
                Assert.Equal(expectedComponent, iban.GetComponent(specification, component));
            }

            var candidates = iban.GetBicCandidates(specification, banks);
            Assert.Equal(iban.FindBic(specification, banks), candidates.FirstOrDefault());

            var longerBbanValue = expected.ValidBban + "1";
            Assert.Throws<BbanFormatException>(() =>
                Bban.Parse(expected.CountryCode, longerBbanValue, specification));
            Assert.False(Bban.TryParse(expected.CountryCode, longerBbanValue, specification, out var rejectedBban));
            Assert.Null(rejectedBban);
            Assert.Throws<BbanFormatException>(() =>
                registry.ParseBban(expected.CountryCode, longerBbanValue));
            Assert.False(registry.TryParseBban(expected.CountryCode, longerBbanValue, out rejectedBban));
            Assert.Null(rejectedBban);

            var longerIbanValue = CreateIban(expected.CountryCode, longerBbanValue);
            Assert.InRange(longerIbanValue.Length, 15, 34);
            Assert.Throws<IbanFormatException>(() => Iban.Parse(longerIbanValue, specification));
            Assert.False(Iban.TryParse(longerIbanValue, specification, out var rejectedIban));
            Assert.Null(rejectedIban);
            Assert.False(registry.TryParseIban(longerIbanValue, out rejectedIban));
            Assert.Null(rejectedIban);

            var invalidBbanValue = MakeInvalidCharacterVector(expected);
            Assert.Throws<BbanFormatException>(() =>
                Bban.Parse(expected.CountryCode, invalidBbanValue, specification));
            Assert.False(Bban.TryParse(expected.CountryCode, invalidBbanValue, specification, out rejectedBban));
            Assert.Null(rejectedBban);
            Assert.Throws<BbanFormatException>(() =>
                registry.ParseBban(expected.CountryCode, invalidBbanValue));
            Assert.False(registry.TryParseBban(expected.CountryCode, invalidBbanValue, out rejectedBban));
            Assert.Null(rejectedBban);

            var invalidIbanValue = CreateInvalidCharacterIban(expected.CountryCode, invalidBbanValue);
            Assert.Throws<IbanFormatException>(() =>
                Iban.Parse(invalidIbanValue, specification));
            Assert.False(Iban.TryParse(invalidIbanValue, specification, out rejectedIban));
            Assert.Null(rejectedIban);
            Assert.False(registry.TryParseIban(invalidIbanValue, out rejectedIban));
            Assert.Null(rejectedIban);

            var wrongCheckDigits = ((int.Parse(ibanValue.Substring(2, 2), CultureInfo.InvariantCulture) + 1) % 100)
                .ToString("D2", CultureInfo.InvariantCulture);
            var invalidChecksum = string.Concat(ibanValue.AsSpan(0, 2), wrongCheckDigits, ibanValue.AsSpan(4));
            Assert.Throws<IbanFormatException>(() => Iban.Parse(invalidChecksum, specification));
            Assert.False(Iban.TryParse(invalidChecksum, specification, out rejectedIban));
            Assert.Null(rejectedIban);
            Assert.Throws<IbanFormatException>(() => registry.ParseIban(invalidChecksum));
            Assert.False(registry.TryParseIban(invalidChecksum, out rejectedIban));
            Assert.Null(rejectedIban);
        }
    }

    /// <summary>Checks registry collection and specification metadata immutability.</summary>
    [Fact]
    public void BuiltInSpecificationAndRegistryCollectionsAreImmutable()
    {
        var registry = IbanSpecificationRegistry.Default;
        var specification = Assert.IsType<IbanSpecification>(registry.GetSpecification("AD"));
        var lookupSpecification = Assert.IsType<IbanSpecification>(registry.GetSpecification("SI"));

        Assert.Throws<NotSupportedException>(() =>
            ((IList<IbanSpecification>)registry.Specifications).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IList<string>)registry.Countries).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<BbanComponent, ComponentRange>)specification.Positions)
            .Add(BbanComponent.BranchCode, new ComponentRange(0, 1)));
        Assert.Throws<NotSupportedException>(() =>
            ((IList<BbanComponent>)lookupSpecification.BicLookupComponents)[0] = BbanComponent.AccountCode);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<string, string>)specification.Defaults).Add("currency_code", "EUR"));

        Assert.Equal("4!n4!n12!c", specification.BbanFormat);
        Assert.Equal(127, registry.Specifications.Count);
    }

    /// <summary>Checks lookup of a known German IBAN against the built-in specification and bank registries.</summary>
    [Fact]
    public void GermanReferenceIbanFindsItsBuiltInBankAndBic()
    {
        var registry = IbanSpecificationRegistry.Default;
        var specification = Assert.IsType<IbanSpecification>(registry.GetSpecification("DE"));
        var iban = registry.ParseIban("DE89370400440532013000");

        Assert.Equal("37040044", iban.GetComponent(specification, BbanComponent.BankCode));
        Assert.Equal("0532013000", iban.GetComponent(specification, BbanComponent.AccountCode));
        Assert.Equal("COBADEFF", iban.FindBic(specification, BankRegistry.Default));
        Assert.Contains("COBADEFF", iban.GetBicCandidates(specification, BankRegistry.Default));
    }

    /// <summary>Checks unknown-country and null behavior for lookup, parse, and try-parse operations.</summary>
    [Fact]
    public void UnknownCountriesAndNullInputsFollowRegistryContract()
    {
        var registry = IbanSpecificationRegistry.Default;
        var unknownIban = CreateIban("ZZ", "11111111111");

        Assert.Null(registry.GetSpecification("ZZ"));
        Assert.Throws<ArgumentNullException>(() => registry.GetSpecification(null!));
        Assert.Throws<ArgumentException>(() => registry.GetSpecification(" "));
        Assert.Throws<IbanFormatException>(() => registry.ParseIban(unknownIban));
        Assert.False(registry.TryParseIban(unknownIban, out var parsedIban));
        Assert.Null(parsedIban);
        Assert.Throws<BbanFormatException>(() => registry.ParseBban("ZZ", "11111111111"));
        Assert.False(registry.TryParseBban("ZZ", "11111111111", out var parsedBban));
        Assert.Null(parsedBban);

        Assert.Throws<ArgumentNullException>(() => registry.ParseIban(null!));
        Assert.Throws<ArgumentNullException>(() => registry.ParseBban(null!, "11111111111"));
        Assert.False(registry.TryParseIban(null, out parsedIban));
        Assert.Null(parsedIban);
        Assert.False(registry.TryParseBban(null, "11111111111", out parsedBban));
        Assert.Null(parsedBban);
        Assert.False(registry.TryParseBban("DE", null, out parsedBban));
        Assert.Null(parsedBban);
    }

    /// <summary>Checks the source prefixes for alias territories and the deliberately inconsistent Niger descriptors.</summary>
    [Fact]
    public void SourceAliasPrefixesAndNigerDescriptorsArePreservedVerbatim()
    {
        var registry = IbanSpecificationRegistry.Default;
        var aliasPrefixes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["AX"] = "FI",
            ["BL"] = "FR",
            ["GF"] = "FR",
            ["GG"] = "GB",
            ["GP"] = "FR",
            ["IM"] = "GB",
            ["JE"] = "GB",
            ["MF"] = "FR",
            ["MQ"] = "FR",
            ["NC"] = "FR",
            ["PF"] = "FR",
            ["PM"] = "FR",
            ["RE"] = "FR",
            ["TF"] = "FR",
            ["WF"] = "FR",
            ["YT"] = "FR"
        };

        foreach (var (country, expectedPrefix) in aliasPrefixes)
        {
            var fixture = Assert.Single(
                IbanSpecificationFixtures.All,
                item => item.CountryCode == country);
            var specification = Assert.IsType<IbanSpecification>(registry.GetSpecification(country));
            Assert.Equal(expectedPrefix, fixture.IbanFormat[..2]);
            Assert.Equal(fixture.IbanFormat, specification.IbanFormat);
            Assert.Equal(country, specification.CountryCode.Value);
        }

        var niger = Assert.Single(
            IbanSpecificationFixtures.All,
            item => item.CountryCode == "NE");
        Assert.Equal("2!a22!n", niger.BbanFormat);
        Assert.Equal("NE2!n22!n", niger.IbanFormat);
        Assert.True(niger.Aspirational);

        var aspirationalCountries = IbanSpecificationFixtures.All
            .Where(item => item.Aspirational)
            .Select(item => item.CountryCode)
            .OrderBy(code => code, StringComparer.Ordinal);
        Assert.Equal(
            new[]
            {
                "AO", "BF", "BJ", "CF", "CG", "CI", "CM", "CV", "DZ", "GA", "GQ",
                "GW", "IR", "KM", "MA", "MG", "ML", "MZ", "NE", "SN", "TD", "TG"
            },
            aspirationalCountries);
    }

    internal static Dictionary<BbanComponent, ComponentRange> ParsePositions(string positions)
    {
        var result = new Dictionary<BbanComponent, ComponentRange>();
        if (positions.Length == 0)
        {
            return result;
        }

        foreach (var entry in positions.Split(';'))
        {
            var parts = entry.Split('=');
            var bounds = parts[1].Split('-');
            result.Add(
                ParseComponent(parts[0]),
                new ComponentRange(
                    int.Parse(bounds[0], CultureInfo.InvariantCulture),
                    int.Parse(bounds[1], CultureInfo.InvariantCulture)));
        }

        return result;
    }

    private static Dictionary<string, string> ParseDefaults(string defaults)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (defaults.Length == 0)
        {
            return result;
        }

        foreach (var entry in defaults.Split(';'))
        {
            var parts = entry.Split('=', 2);
            result.Add(parts[0], parts[1]);
        }

        return result;
    }

    internal static BbanComponent[] ParseComponents(string components) =>
        components.Split(',').Select(ParseComponent).ToArray();

    private static BbanComponent ParseComponent(string component) =>
        Enum.Parse<BbanComponent>(component.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true);

    private static string CreateIban(string countryCode, string bban) =>
        string.Concat(countryCode, CalculateCheckDigits(countryCode, bban), bban);

    private static string CreateInvalidCharacterIban(string countryCode, string bban) =>
        bban.All(char.IsAsciiLetterOrDigit)
            ? CreateIban(countryCode, bban)
            : string.Concat(countryCode, "00", bban);

    private static string CalculateCheckDigits(string countryCode, string bban)
    {
        var rearranged = string.Concat(bban, countryCode, "00");
        var remainder = 0;
        foreach (var character in rearranged)
        {
            if (char.IsAsciiDigit(character))
            {
                remainder = (remainder * 10 + character - '0') % 97;
            }
            else
            {
                var expanded = character - 'A' + 10;
                remainder = (remainder * 100 + expanded) % 97;
            }
        }

        return (98 - remainder).ToString("D2", CultureInfo.InvariantCulture);
    }

    private static string MakeInvalidCharacterVector(IbanSpecificationFixture fixture)
    {
        var type = System.Text.RegularExpressions.Regex.Match(fixture.BbanFormat, @"\d+!([nac])").Groups[1].Value;
        var invalidCharacter = type switch
        {
            "n" => 'A',
            "a" => '0',
            "c" => '!',
            _ => throw new InvalidOperationException($"Unexpected source BBAN segment type: {type}")
        };

        return string.Concat(invalidCharacter, fixture.ValidBban[1..]);
    }
}
