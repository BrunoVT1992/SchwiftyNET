using System.Numerics;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.NationalChecksums;

/// <summary>Checks the national checksum algorithms, statuses and shared primitives (README: National checksums).</summary>
public sealed class NationalChecksumTests
{
    /// <summary>Checks every upstream IBAN example with a registered default algorithm through validation, repair and generation.</summary>
    /// <param name="reference">The independently supplied valid or experimental upstream IBAN.</param>
    [Theory]
    [InlineData("BA39 1290 0794 0102 8494")]
    [InlineData("BE68 5390 0754 7034")]
    [InlineData("CZ65 0800 0000 1920 0014 5399")]
    [InlineData("CZ94 5500 0000 0010 1103 8930")]
    [InlineData("EE38 2200 2210 2014 5685")]
    [InlineData("FI21 1234 5600 0007 85")]
    [InlineData("FR14 2004 1010 0505 0001 3M02 606")]
    [InlineData("IS14 0159 2600 7654 5510 7303 39")]
    [InlineData("IT60 X054 2811 1010 0000 0123 456")]
    [InlineData("XK05 1212 0123 4567 8906")]
    [InlineData("MK07 2501 2000 0058 984")]
    [InlineData("MR13 0002 0001 0100 0012 3456 753")]
    [InlineData("MC58 1122 2000 0101 2345 6789 030")]
    [InlineData("ME25 5050 0001 2345 6789 51")]
    [InlineData("NO93 8601 1117 947")]
    [InlineData("PL61 1090 1014 0000 0712 1981 2874")]
    [InlineData("PT50 0002 0123 1234 5678 9015 4")]
    [InlineData("RS35 2600 0560 1001 6113 79")]
    [InlineData("SM86 U032 2509 8000 0000 0270 100")]
    [InlineData("SK31 1200 0000 1987 4263 7541")]
    [InlineData("SI56 1910 0000 0123 438")]
    [InlineData("ES91 2100 0418 4502 0005 1332")]
    [InlineData("TL38 0080 0123 4567 8910 157")]
    [InlineData("TN59 1000 6035 1835 9847 8831")]
    public void EverySourceDefaultCountryExamplePreservesItsNationalChecksum(string reference)
    {
        var expected = reference.Replace(" ", "", StringComparison.Ordinal);
        var iban = IbanSpecificationRegistry.Default.ParseIban(reference);
        var specification = IbanSpecificationRegistry.Default.GetSpecification(iban.CountryCode.Value)!;
        var components = Enum.GetValues<BbanComponent>().ToDictionary(component => component,
            component => specification.Positions.TryGetValue(component, out var range)
                ? expected.Substring(4 + range.Start, range.Length) : "");
        var original = components.OrderBy(pair => pair.Key).ToArray();
        var banks = new BankRegistry([]);
        Assert.Equal(NationalChecksumStatus.Valid, iban.ValidateNationalChecksum(specification, banks));
        Assert.True(IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(reference, banks));
        Assert.Equal(NationalChecksumStatus.Valid, iban.Bban.ValidateNationalChecksum(specification, banks));
        Assert.True(NationalChecksum.TrySolve(iban.CountryCode.Value, components, out var solution));
        Assert.Equal(original, solution!.OrderBy(pair => pair.Key));
        Assert.Equal(expected[4..], Bban.FromComponents(specification, components, banks).Value);
        Assert.Equal(expected, Iban.FromComponents(specification, components, banks).Value);
        Assert.Equal(expected[4..], Bban.GenerateRandom(specification, new Random(17), banks, out var bbanStatus,
            components, useRegistry: false, maxAttempts: 1).Value);
        Assert.Equal(NationalChecksumStatus.Valid, bbanStatus);
        Assert.Equal(expected, Iban.GenerateRandom(specification, new Random(17), banks, out var ibanStatus,
            components, useRegistry: false, maxAttempts: 1).Value);
        Assert.Equal(NationalChecksumStatus.Valid, ibanStatus);
        Assert.Equal(original, components.OrderBy(pair => pair.Key));
    }

    /// <summary>Checks strict IBAN validation accepts only an explicitly verified national checksum.</summary>
    /// <param name="value">The IBAN to validate, or null.</param>
    /// <param name="expected">Whether the national checksum can be verified as valid.</param>
    [Theory]
    [InlineData("BE68 5390 0754 7034", true)]
    [InlineData("DE89370400440532013000", true)]
    [InlineData("BE41539007547035", false)]
    [InlineData("AL47212110090000000235698741", false)]
    [InlineData("NL91ABNA0417164300", false)]
    [InlineData("DE00370400440532013000", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidIbanWithNationalChecksumRequiresVerifiedStatus(string? value, bool expected)
    {
        Assert.Equal(expected, IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(value));
    }

    /// <summary>Checks that valid generic IBANs with an unknown bank, missing country or invalid layout are rejected.</summary>
    [Fact]
    public void IsValidIbanWithNationalChecksumRejectsUnknownBanksAndLayouts()
    {
        var registry = IbanSpecificationRegistry.Default;
        var unknownBank = Iban.FromBban("DE", new Bban("DE", "000000000532013000"));
        var unlistedCountry = Iban.FromBban("US", new Bban("US", "12345678901234"));
        var wrongLayout = Iban.FromBban("DE", new Bban("DE", "37040044053201300"));

        Assert.False(registry.IsValidIbanWithNationalChecksum(unknownBank.Value));
        Assert.False(registry.IsValidIbanWithNationalChecksum(unlistedCountry.Value));
        Assert.False(registry.IsValidIbanWithNationalChecksum(wrongLayout.Value));
    }

    /// <summary>Checks that supplied specification and bank registries replace the built-in data.</summary>
    [Fact]
    public void IsValidIbanWithNationalChecksumUsesSuppliedRegistries()
    {
        const string germanIban = "DE89370400440532013000";
        var registry = IbanSpecificationRegistry.Default;
        var german = registry.GetSpecification("DE")!;
        var germanOnly = new IbanSpecificationRegistry([german]);
        var differentLayout = new IbanSpecification("DE", "17!n", 17, "DE2!n17!n", 21, false);
        var customSpecifications = new IbanSpecificationRegistry([differentLayout]);
        var noBanks = new BankRegistry([]);
        var unsupportedBank = new BankRegistry(
            [new Bank("DE", "37040044", "COBADEFF", "Example Bank", checksumAlgorithm: "ZZ")]);

        Assert.True(germanOnly.IsValidIbanWithNationalChecksum(germanIban));
        Assert.True(germanOnly.IsValidIbanWithNationalChecksum(germanIban, null));
        Assert.True(germanOnly.IsValidIbanWithNationalChecksum(germanIban, BankRegistry.Default));
        Assert.False(germanOnly.IsValidIbanWithNationalChecksum(germanIban, noBanks));
        Assert.False(germanOnly.IsValidIbanWithNationalChecksum(germanIban, unsupportedBank));
        Assert.False(germanOnly.IsValidIbanWithNationalChecksum("BE68539007547034"));
        Assert.False(customSpecifications.IsValidIbanWithNationalChecksum(germanIban));
    }

    /// <summary>Checks the exact invalid default-country vectors in both upstream checksum test modules.</summary>
    /// <param name="country">The registered country algorithm.</param>
    /// <param name="bank">The source bank component.</param>
    /// <param name="branch">The source branch component.</param>
    /// <param name="account">The source account component.</param>
    /// <param name="holder">The source holder identifier.</param>
    /// <param name="digits">The source invalid check digits, or empty for embedded checks.</param>
    [Theory]
    [InlineData("BE", "050", "", "0001234", "", "56")]
    [InlineData("FR", "20041", "01005", "0500013M026", "", "07")]
    [InlineData("ES", "2100", "0418", "0200051332", "", "46")]
    [InlineData("IT", "05428", "11101", "000000123456", "", "A")]
    [InlineData("CZ", "", "000019", "2000145390", "", "")]
    [InlineData("EE", "", "00", "22102014568", "", "6")]
    [InlineData("FI", "123", "", "4560000078", "", "6")]
    [InlineData("IS", "", "", "", "5510730349", "")]
    [InlineData("PL", "109", "0101", "", "", "5")]
    [InlineData("NO", "1204", "", "001234", "", "3")]
    [InlineData("BA", "", "", "0002012312345678901", "", "55")]
    [InlineData("ME", "", "", "0002012312345678901", "", "55")]
    [InlineData("MK", "", "", "0002012312345678901", "", "55")]
    [InlineData("PT", "", "", "0002012312345678901", "", "55")]
    [InlineData("RS", "", "", "0002012312345678901", "", "55")]
    [InlineData("SI", "", "", "0002012312345678901", "", "55")]
    [InlineData("TL", "", "", "0002012312345678901", "", "55")]
    public void DefaultAlgorithmsRejectEveryExplicitSourceInvalidVector(
        string country, string bank, string branch, string account, string holder, string digits)
    {
        Assert.False(NationalChecksum.IsValid(country, Components(bank, branch, account, holder), digits));
    }

    /// <summary>Checks the exact Czech repair and idempotence vectors, including the Slovak alias.</summary>
    /// <param name="country">The Czech or Slovak registered algorithm.</param>
    [Theory]
    [InlineData("CZ")]
    [InlineData("SK")]
    public void CzechSourceSolveVectorsRepairOrPreserveTheTrailingDigit(string country)
    {
        foreach (var account in new[] { "2000145390", "2000145399" })
        {
            var components = Components("0000", "000019", account, "");
            Assert.True(NationalChecksum.TrySolve(country, components, out var solution));
            Assert.Equal("000019", solution![BbanComponent.BranchCode]);
            Assert.Equal("2000145399", solution[BbanComponent.AccountCode]);
            Assert.Equal(account, components[BbanComponent.AccountCode]);
        }
    }

    /// <summary>Checks shared primitives against the independent upstream helper vectors and input boundaries.</summary>
    [Fact]
    public void SharedPrimitivesMatchUpstreamAndRejectMalformedInputs()
    {
        Assert.Equal(BigInteger.Zero, NationalChecksumPrimitives.Numerify("0"));
        Assert.Equal(new BigInteger(9), NationalChecksumPrimitives.Numerify("9"));
        Assert.Equal(new BigInteger(10), NationalChecksumPrimitives.Numerify("A"));
        Assert.Equal(new BigInteger(359), NationalChecksumPrimitives.Numerify("Z9"));
        Assert.Equal(new BigInteger(131489), NationalChecksumPrimitives.Numerify("DE89"));
        Assert.Equal(BigInteger.Parse(new string('9', 100)), NationalChecksumPrimitives.Numerify(new string('9', 100)));
        Assert.Equal(4, NationalChecksumPrimitives.Weighted("123", 10, [1, 2, 3]));
        Assert.Equal(3, NationalChecksumPrimitives.Weighted("12345", 10, [1, 1]));
        Assert.Equal(0, NationalChecksumPrimitives.Weighted("", 11, [1]));
        Assert.Equal(9, NationalChecksumPrimitives.Weighted("1", 10, [-1]));
        Assert.Equal("3", NationalChecksumPrimitives.Luhn("7992739871"));
        Assert.Equal("4", NationalChecksumPrimitives.Luhn("12345600007"));
        Assert.Equal("72", NationalChecksumPrimitives.Iso7064(12345, 97, remainder => 98 - remainder));
        Assert.Equal("1", NationalChecksumPrimitives.Iso7064(100, 11, remainder => remainder, 1));
        Assert.Equal("96", NationalChecksumPrimitives.Iso7064(-1, 97, remainder => remainder));
        Assert.Throws<ArgumentException>(() => NationalChecksumPrimitives.Numerify("a"));
        Assert.Throws<ArgumentException>(() => NationalChecksumPrimitives.Luhn("!"));
        Assert.Throws<ArgumentException>(() => NationalChecksumPrimitives.Weighted("X", 10, [1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => NationalChecksumPrimitives.Weighted("1", 0, [1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => NationalChecksumPrimitives.Iso7064(1, 0, value => value));
        Assert.Throws<ArgumentNullException>(() => NationalChecksumPrimitives.Iso7064(1, 97, null!));
    }

    /// <summary>Checks independently specified national check digits and invalid counterparts for every registered country.</summary>
    /// <param name="country">The registered country or alias.</param>
    /// <param name="bank">The bank-code component.</param>
    /// <param name="branch">The branch-code component.</param>
    /// <param name="account">The account-code component.</param>
    /// <param name="holder">The account-holder identifier component.</param>
    /// <param name="expected">The independent expected check digits.</param>
    [Theory]
    [InlineData("BE", "539", "", "0075470", "", "34")]
    [InlineData("BE", "050", "", "0000177", "", "97")]
    [InlineData("FR", "20041", "01005", "0500013M026", "", "06")]
    [InlineData("MC", "20041", "01005", "0500013M026", "", "06")]
    [InlineData("ES", "2100", "0418", "0200051332", "", "45")]
    [InlineData("ES", "0000", "0000", "0000000000", "", "00")]
    [InlineData("IT", "05428", "11101", "000000123456", "", "X")]
    [InlineData("SM", "03225", "09800", "000000270100", "", "U")]
    [InlineData("CZ", "", "000019", "2000145399", "", "")]
    [InlineData("SK", "", "000019", "8742637541", "", "")]
    [InlineData("EE", "", "00", "22102014568", "", "5")]
    [InlineData("FI", "123", "", "4560000078", "", "5")]
    [InlineData("IS", "", "", "", "5510730339", "3")]
    [InlineData("PL", "109", "0101", "", "", "4")]
    [InlineData("PL", "114", "0101", "", "", "0")]
    [InlineData("BA", "", "", "0002012312345678901", "", "54")]
    [InlineData("ME", "", "", "0002012312345678901", "", "54")]
    [InlineData("MK", "", "", "0002012312345678901", "", "54")]
    [InlineData("PT", "", "", "0002012312345678901", "", "54")]
    [InlineData("RS", "", "", "0002012312345678901", "", "54")]
    [InlineData("SI", "", "", "0002012312345678901", "", "54")]
    [InlineData("TL", "", "", "0002012312345678901", "", "54")]
    [InlineData("XK", "", "", "0002012312345678901", "", "54")]
    [InlineData("BA", "", "", "12900794010284", "", "94")]
    [InlineData("MR", "00020", "00101", "00001234567", "", "53")]
    [InlineData("TN", "10", "006", "0351835984788", "", "31")]
    [InlineData("NO", "6042", "", "143964", "", "0")]
    [InlineData("NO", "1204", "", "001234", "", "4")]
    public void CountryAlgorithmsMatchIndependentUpstreamVectors(
        string country, string bank, string branch, string account, string holder, string expected)
    {
        var components = Components(bank, branch, account, holder);
        Assert.Equal(expected, NationalChecksum.Calculate(country, components));
        Assert.True(NationalChecksum.IsValid(country, components, expected));
        if (country is "CZ" or "SK")
        {
            components[BbanComponent.AccountCode] = account[..^1] + (account[^1] == '0' ? "1" : "0");
        }
        else if (country == "IS")
        {
            components[BbanComponent.AccountHolderId] = holder[..8] + (holder[8] == '0' ? "1" : "0") + holder[9..];
        }
        else
        {
            expected = (expected[0] == '0' ? "1" : "0") + expected[1..];
        }
        Assert.False(NationalChecksum.IsValid(country, components, expected));
    }

    /// <summary>Checks each registered country's zero-remainder boundary through its actual built-in layout and account APIs.</summary>
    /// <param name="country">The country whose built-in layout is used.</param>
    /// <param name="expected">The independent zero-body national check digits.</param>
    [Theory]
    [InlineData("BA", "98")]
    [InlineData("BE", "97")]
    [InlineData("CZ", "")]
    [InlineData("EE", "0")]
    [InlineData("ES", "00")]
    [InlineData("FI", "0")]
    [InlineData("FR", "97")]
    [InlineData("IS", "0")]
    [InlineData("IT", "L")]
    [InlineData("MC", "97")]
    [InlineData("ME", "98")]
    [InlineData("MK", "98")]
    [InlineData("MR", "97")]
    [InlineData("NO", "0")]
    [InlineData("PL", "0")]
    [InlineData("PT", "98")]
    [InlineData("RS", "98")]
    [InlineData("SI", "98")]
    [InlineData("SK", "")]
    [InlineData("SM", "L")]
    [InlineData("TL", "98")]
    [InlineData("TN", "97")]
    [InlineData("XK", "98")]
    public void EveryDefaultCountryValidatesThroughItsActualSpecification(string country, string expected)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        var body = new string('0', specification.BbanLength);
        var components = Enum.GetValues<BbanComponent>().ToDictionary(component => component,
            component => specification.Positions.TryGetValue(component, out var range)
                ? body.Substring(range.Start, range.Length) : "");
        Assert.Equal(expected, NationalChecksum.Calculate(country, components));
        if (specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0)
        {
            body = body[..checksum.Start] + expected + body[checksum.End..];
        }
        var bban = Bban.Parse(country, body, specification);
        var iban = Iban.FromBban(bban, specification);
        var banks = new BankRegistry([]);
        Assert.Equal(body, Bban.FromComponents(specification, components, banks).Value);
        Assert.Equal(iban, Iban.FromComponents(specification, components, banks));
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(specification, banks));
        Assert.Equal(NationalChecksumStatus.Valid, iban.ValidateNationalChecksum(specification, banks));
        var index = country == "IS" ? specification.Positions[BbanComponent.AccountHolderId].Start + 8 :
            country is "CZ" or "SK" ? specification.Positions[BbanComponent.AccountCode].End - 1 : checksum.Start;
        var replacement = body[index] == '0' ? '1' : char.IsAsciiLetter(body[index]) ? 'A' : '0';
        var invalidBody = body[..index] + replacement + body[(index + 1)..];
        var invalid = Bban.Parse(country, invalidBody, specification);
        Assert.Equal(NationalChecksumStatus.Invalid, invalid.ValidateNationalChecksum(specification, banks));
        Assert.Equal(NationalChecksumStatus.Invalid,
            Iban.FromBban(invalid, specification).ValidateNationalChecksum(specification, banks));
    }

    /// <summary>Checks unavailable methods, missing banks, embedded-only layouts and explicit error contracts.</summary>
    [Fact]
    public void UnavailableMethodsAreNeverReportedAsVerified()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var bban = Bban.Parse("DE", "000000000000000000", german);
        Assert.Equal(NationalChecksumStatus.UnknownBank, bban.ValidateNationalChecksum(german, new BankRegistry([])));
        var unsupported = new BankRegistry([new Bank("DE", "00000000", null, "Unknown method", checksumAlgorithm: "ZZ")]);
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, bban.ValidateNationalChecksum(german, unsupported));
        var absent = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.NationalChecksumDigits] = new(0, 2) });
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm,
            Bban.Parse("ZZ", "000000000000000", absent).ValidateNationalChecksum(absent, new BankRegistry([])));
        var dutch = IbanSpecificationRegistry.Default.GetSpecification("NL")!;
        Assert.Equal(NationalChecksumStatus.NotApplicable,
            Bban.Parse("NL", "ABNA0417164300", dutch).ValidateNationalChecksum(dutch, new BankRegistry([])));
        var unsupportedDutch = new BankRegistry([new Bank("NL", "ABNA", null, "Unknown method", checksumAlgorithm: "missing")]);
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm,
            Bban.Parse("NL", "ABNA0417164300", dutch).ValidateNationalChecksum(dutch, unsupportedDutch));
        Assert.Empty(NationalChecksum.GetAlgorithms("NL"));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)NationalChecksum.GetAlgorithms("BE")).Clear());
        foreach (var country in new[] { "BE", "DE" })
        {
            if (NationalChecksum.GetAlgorithms(country) is IList<string> methods)
            {
                Assert.Throws<NotSupportedException>(() => methods[0] = "missing");
            }
        }
        Assert.Throws<NotSupportedException>(() => NationalChecksum.Calculate("NL", Components("", "", "0417164300", "")));
        Assert.Throws<NotSupportedException>(() => NationalChecksum.Calculate("BE", Components("539", "", "0075470", ""), "missing"));
        Assert.Throws<ArgumentException>(() => NationalChecksum.Calculate("BE", new Dictionary<BbanComponent, string>()));
        Assert.Throws<ArgumentNullException>(() => NationalChecksum.Calculate("BE", null!));
        Assert.Throws<ArgumentNullException>(() => NationalChecksum.IsValid("BE", Components("539", "", "0075470", ""), null!));
        Assert.Throws<ArgumentException>(() => NationalChecksum.GetAlgorithms("BAD"));
        Assert.Throws<ArgumentNullException>(() => bban.ValidateNationalChecksum(null!, new BankRegistry([])));
        Assert.Equal(NationalChecksumStatus.UnknownBank, bban.ValidateNationalChecksum(german, null));
    }

    /// <summary>Checks explicit unverified outcomes for every unregistered country and territory layout.</summary>
    [Fact]
    public void EveryUnregisteredLayoutReportsUnavailableOrNotApplicable()
    {
        var count = 0;
        foreach (var specification in IbanSpecificationRegistry.Default.Specifications)
        {
            if (NationalChecksum.GetAlgorithms(specification.CountryCode.Value).Count > 0)
            {
                continue;
            }
            count++;
            var bban = Bban.GenerateRandom(specification, new Random(1));
            var expected = specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var range) &&
                range.Length > 0 ? NationalChecksumStatus.UnsupportedAlgorithm : NationalChecksumStatus.NotApplicable;
            Assert.Equal(expected, bban.ValidateNationalChecksum(specification, new BankRegistry([])));
            Assert.Equal(expected, Iban.FromBban(bban, specification)
                .ValidateNationalChecksum(specification, new BankRegistry([])));
        }
        Assert.Equal(103, count);
    }

    /// <summary>Checks unsolvable Norwegian and Icelandic bodies and the pinned unregistered Dutch method.</summary>
    [Fact]
    public void UnsolvableBodiesRemainExplicitlyInvalid()
    {
        Assert.Throws<BbanFormatException>(() => NationalChecksum.Calculate("NO", Components("6042", "", "100007", "")));
        Assert.Throws<BbanFormatException>(() => NationalChecksum.IsValid("NO", Components("6042", "", "100007", ""), ""));
        var norwegian = IbanSpecificationRegistry.Default.GetSpecification("NO")!;
        Assert.Equal(NationalChecksumStatus.Invalid,
            Bban.Parse("NO", "60421000070", norwegian).ValidateNationalChecksum(norwegian, new BankRegistry([])));
        var holder = Components("", "", "", "0000000600");
        Assert.Equal("10", NationalChecksum.Calculate("IS", holder));
        Assert.False(NationalChecksum.IsValid("IS", holder, ""));
        Assert.False(NationalChecksum.TrySolve("IS", holder, out var solution));
        Assert.Null(solution);
    }

    /// <summary>Checks the pinned German example without changing generic parsing or the ordinary ISO checksum.</summary>
    [Fact]
    public void GermanReferenceAccountUsesItsBuiltInBankMethod()
    {
        var iban = IbanSpecificationRegistry.Default.ParseIban("DE89 3704 0044 0532 0130 00");
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        Assert.Equal(NationalChecksumStatus.Valid, iban.ValidateNationalChecksum(specification, BankRegistry.Default));
        Assert.Equal(NationalChecksumStatus.Valid, iban.Bban.ValidateNationalChecksum(specification, BankRegistry.Default));
    }

    /// <summary>Checks every French alphanumeric mapping, including the exceptional S-through-Z sequence.</summary>
    /// <param name="characters">The independent group of characters sharing a French numeric value.</param>
    /// <param name="expected">The independent national checksum for the single-character account body.</param>
    [Theory]
    [InlineData("0", "97")]
    [InlineData("AJ1", "94")]
    [InlineData("BKS2", "91")]
    [InlineData("CLT3", "88")]
    [InlineData("DMU4", "85")]
    [InlineData("ENV5", "82")]
    [InlineData("FOW6", "79")]
    [InlineData("GPX7", "76")]
    [InlineData("HQY8", "73")]
    [InlineData("IRZ9", "70")]
    public void FrenchCharacterMappingMatchesEverySourceCharacter(string characters, string expected)
    {
        foreach (var character in characters)
        {
            Assert.Equal(expected, NationalChecksum.Calculate("FR", Components("0", "0", character.ToString(), "")));
            Assert.Equal(expected, NationalChecksum.Calculate("MC", Components("0", "0", character.ToString(), "")));
        }
    }

    /// <summary>Checks both Italian positional transformations for every uppercase letter and decimal digit.</summary>
    [Fact]
    public void ItalianCharacterMappingPreservesOddAndEvenPositions()
    {
        const string characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
        const string odd = "BAFHJNPRTVCESULDGIMOQKWZYXBAFHJNPRTV";
        const string evenAfterZero = "BCDEFGHIJKLMNOPQRSTUVWXYZA" + "BCDEFGHIJK";
        foreach (var country in new[] { "IT", "SM" })
        {
            for (var index = 0; index < characters.Length; index++)
            {
                Assert.Equal(odd[index].ToString(),
                    NationalChecksum.Calculate(country, Components(characters[index].ToString(), "", "", "")));
                Assert.Equal(evenAfterZero[index].ToString(),
                    NationalChecksum.Calculate(country, Components("0" + characters[index], "", "", "")));
            }
        }
    }

    /// <summary>Checks highest-ranked bank metadata and composite bank keys when selecting national methods.</summary>
    [Fact]
    public void MethodSelectionUsesExistingBankRankingAndCompositeLookupComponents()
    {
        var belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
        var bban = Bban.Parse("BE", "539007547034", belgian);
        var ranked = new BankRegistry(
        [
            new Bank("BE", "539", null, "Retired", checksumAlgorithm: "missing", status: BankStatus.Closed),
            new Bank("BE", "539", null, "Active", primary: true)
        ]);
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(belgian, ranked));
        var primaryUnsupported = new BankRegistry(
        [
            new Bank("BE", "539", null, "Secondary"),
            new Bank("BE", "539", null, "Primary", primary: true, checksumAlgorithm: "missing")
        ]);
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm,
            bban.ValidateNationalChecksum(belgian, primaryUnsupported));
        var composite = new IbanSpecification("DE", "2!n3!n10!n", 15, "DE2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            }, [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var banks = new BankRegistry([new Bank("DE", "00123", null, "Composite", checksumAlgorithm: "09")]);
        Assert.Equal(NationalChecksumStatus.Valid,
            Bban.Parse("DE", "001230000000001", composite).ValidateNationalChecksum(composite, banks));
    }

    private static Dictionary<BbanComponent, string> Components(string bank, string branch, string account, string holder) =>
        new()
        {
            [BbanComponent.BankCode] = bank,
            [BbanComponent.BranchCode] = branch,
            [BbanComponent.AccountCode] = account,
            [BbanComponent.AccountHolderId] = holder
        };

    /// <summary>
    /// Checks the throwing and boolean national checksum helpers: only an invalid checksum throws, while the
    /// boolean checks require a verified checksum.
    /// </summary>
    /// <param name="country">The country code.</param>
    /// <param name="bban">The BBAN.</param>
    /// <param name="status">The expected national checksum status.</param>
    [Theory]
    [InlineData("DE", "370400440532013000", NationalChecksumStatus.Valid)]
    [InlineData("DE", "290909008840017000", NationalChecksumStatus.Invalid)]
    [InlineData("HU", "117730161111101800000000", NationalChecksumStatus.UnsupportedAlgorithm)]
    [InlineData("NL", "ABNA0417164300", NationalChecksumStatus.NotApplicable)]
    [InlineData("DE", "000000000532013000", NationalChecksumStatus.UnknownBank)]
    public void NationalChecksumHelpersAgreeWithTheStatus(string country, string bban, NationalChecksumStatus status)
    {
        var registry = IbanSpecificationRegistry.Default;
        var specification = registry.GetSpecification(country)!;
        var parsedBban = registry.ParseBban(country, bban);
        var iban = Iban.FromBban(parsedBban, specification);
        var invalid = status == NationalChecksumStatus.Invalid;

        Assert.Equal(status, parsedBban.ValidateNationalChecksum(specification));
        Assert.Equal(status == NationalChecksumStatus.Valid, registry.IsValidBbanWithNationalChecksum(country, bban));
        Assert.Equal(status == NationalChecksumStatus.Valid, registry.IsValidIbanWithNationalChecksum(iban.Value));
        if (invalid)
        {
            Assert.Equal($"Invalid national checksum for {country}.",
                Assert.Throws<BbanFormatException>(() => parsedBban.ThrowIfInvalidNationalChecksum(specification)).Message);
            Assert.Equal($"Invalid national checksum for {country}.",
                Assert.Throws<IbanFormatException>(() => iban.ThrowIfInvalidNationalChecksum(specification)).Message);
            Assert.Throws<IbanFormatException>(() => Iban.FromBban(parsedBban, specification, validateNationalChecksum: true));
            Assert.Throws<IbanFormatException>(() => registry.ParseIban(iban.Value, validateNationalChecksum: true));
        }
        else
        {
            parsedBban.ThrowIfInvalidNationalChecksum(specification);
            iban.ThrowIfInvalidNationalChecksum(specification);
            Assert.Equal(iban, Iban.FromBban(parsedBban, specification, validateNationalChecksum: true));
            Assert.Equal(iban, registry.ParseIban(iban.Value, validateNationalChecksum: true));
        }

        Assert.Equal(iban, Iban.FromBban(parsedBban, specification, validateNationalChecksum: false));
        Assert.Equal(iban, registry.ParseIban(iban.Value, validateNationalChecksum: false));
    }

    /// <summary>Checks that the boolean BBAN check rejects null, malformed and unlisted input and honours a caller-supplied bank registry.</summary>
    [Fact]
    public void IsValidBbanWithNationalChecksumRejectsUnusableInput()
    {
        var registry = IbanSpecificationRegistry.Default;

        Assert.False(registry.IsValidBbanWithNationalChecksum(null, "370400440532013000"));
        Assert.False(registry.IsValidBbanWithNationalChecksum("DE", null));
        Assert.False(registry.IsValidBbanWithNationalChecksum("ZZ", "370400440532013000"));
        Assert.False(registry.IsValidBbanWithNationalChecksum("DE", "37040044053201300"));
        Assert.True(registry.IsValidBbanWithNationalChecksum("de", "3704 0044 0532 0130 00"));
        Assert.False(registry.IsValidBbanWithNationalChecksum("DE", "370400440532013000", new BankRegistry([])));
    }
}
