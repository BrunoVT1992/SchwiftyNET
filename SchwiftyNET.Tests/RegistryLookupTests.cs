using SchwiftyNET;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RegistryLookupTests
{
    /// <summary>Checks omitted and null registry arguments use the built-in bank and SEPA registries.</summary>
    [Fact]
    public void LookupUsesBuiltInRegistriesWhenOmittedOrNull()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var iban = Iban.Parse("DE89370400440532013000", specification);
        var bic = Bic.Parse("COBADEFFXXX");

        Assert.Equal(iban.FindBic(specification, BankRegistry.Default), iban.FindBic(specification));
        Assert.Equal(iban.FindBic(specification, BankRegistry.Default), iban.FindBic(specification, null));
        Assert.Equal(iban.FindBank(specification, BankRegistry.Default), iban.FindBank(specification));
        Assert.Equal(iban.FindBank(specification, BankRegistry.Default), iban.FindBank(specification, null));
        Assert.Equal(iban.GetBicCandidates(specification, BankRegistry.Default), iban.GetBicCandidates(specification));
        Assert.Equal(iban.GetBicCandidates(specification, BankRegistry.Default), iban.GetBicCandidates(specification, null));
        Assert.Equal(iban.GetSepaSchemes(specification, BankRegistry.Default, SepaRegistry.Default),
            iban.GetSepaSchemes(specification));
        Assert.Equal(iban.GetSepaSchemes(specification, BankRegistry.Default, SepaRegistry.Default),
            iban.GetSepaSchemes(specification, null, null));
        Assert.Equal(bic.GetBanks(BankRegistry.Default), bic.GetBanks());
        Assert.Equal(bic.GetBanks(BankRegistry.Default), bic.GetBanks(null));
        Assert.Equal(bic.GetBankNames(BankRegistry.Default), bic.GetBankNames());
        Assert.Equal(bic.GetBankNames(BankRegistry.Default), bic.GetBankNames(null));
        Assert.Equal(bic.GetSepaSchemes(SepaRegistry.Default), bic.GetSepaSchemes());
        Assert.Equal(bic.GetSepaSchemes(SepaRegistry.Default), bic.GetSepaSchemes(null));
        Assert.Equal(NationalChecksum.Validate(iban.Bban, specification, BankRegistry.Default),
            iban.ValidateNationalChecksum(specification));
        Assert.Equal(NationalChecksum.Validate(iban.Bban, specification, BankRegistry.Default),
            NationalChecksum.Validate(iban.Bban, specification));
        Assert.Equal(iban.ValidateNationalChecksum(specification, BankRegistry.Default),
            iban.ValidateNationalChecksum(specification, null));
    }

    /// <summary>Checks all country lookup layouts against independent source positions, including absent components.</summary>
    [Fact]
    public void EveryCountryLayoutResolvesAllAccountAccessPathsUsingSourceComponents()
    {
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;
            var positions = BuiltInIbanSpecificationRegistryTests.ParsePositions(fixture.Positions);
            var components = fixture.LookupComponents.Length == 0
                ? new[] { BbanComponent.BankCode }
                : BuiltInIbanSpecificationRegistryTests.ParseComponents(fixture.LookupComponents);
            var body = new string(fixture.ValidBban.Select((character, index) =>
                char.IsAsciiDigit(character) ? (char)('0' + index % 10) :
                char.IsAsciiLetter(character) ? (char)('A' + index % 26) : character).ToArray());
            var key = string.Concat(components.Select(component =>
                positions.TryGetValue(component, out var range)
                    ? body.Substring(range.Start, range.Length) : string.Empty));
            var active = new Bank(fixture.CountryCode, key, "TESTDEFFABC", "Active branch");
            var banks = new BankRegistry(
            [
                new Bank(fixture.CountryCode, key, "TESTDEFFXXX", "Merged primary", status: BankStatus.Merged),
                active
            ]);
            var sepa = new SepaRegistry([new SepaRegistryEntry("TESTDEFF", [SepaScheme.CoreDirectDebit])]);
            var bban = new Bban(fixture.CountryCode, body);
            var iban = Iban.FromBban(bban, specification);
            foreach (var account in new AccountNumber[] { bban, iban })
            {
                foreach (var component in Enum.GetValues<BbanComponent>())
                {
                    var expected = positions.TryGetValue(component, out var range)
                        ? body.Substring(range.Start, range.Length) : string.Empty;
                    Assert.Equal(expected, account.GetComponent(specification, component));
                }

                Assert.Same(key.Length == 0 ? null : active, account.FindBank(specification, banks));
                Assert.Equal(key.Length == 0 ? null : "TESTDEFFABC", account.FindBic(specification, banks));
                Assert.Equal(key.Length == 0 ? [] : new[] { "TESTDEFFABC", "TESTDEFF" },
                    account.GetBicCandidates(specification, banks));
                Assert.True(account.GetSepaSchemes(specification, banks, sepa).SetEquals(
                    key.Length == 0 ? [] : new[] { SepaScheme.CoreDirectDebit }), fixture.CountryCode);
                Assert.Null(account.FindBank(specification, new BankRegistry([])));
                Assert.Null(account.FindBic(specification, new BankRegistry([])));
                Assert.Empty(account.GetBicCandidates(specification, new BankRegistry([])));
                Assert.Empty(account.GetSepaSchemes(specification, banks, new SepaRegistry([])));
                Assert.Equal(fixture.InSepaZone, account.IsInSepaZone(specification));
            }
        }
    }

    [Fact]
    public async Task SharedRegistriesAndCountryLookupsRemainConsistentDuringConcurrentReads()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.BranchCode] = new(2, 5)
        };
        var specification = new IbanSpecification(
            "ZZ", "15!n", 15, "ZZ2!n15!n", 19, true, positions,
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var bank = new Bank("ZZ", "00123", "AAAAZZ01ABC", "Active", legacyBic: "OLDXZZ01");
        var sourceBanks = new List<Bank>
        {
            bank,
            new Bank("ZZ", "00123", "BBBBZZ01", "Merged", status: BankStatus.Merged),
            new Bank("ZZ", "00123", "CCCCZZ01", "Closed", status: BankStatus.Closed),
            new Bank("ZZ", "00123", "DDDDZZ01", "Delisted", status: BankStatus.Delisted)
        };
        var schemes = Enum.GetValues<SepaScheme>().ToHashSet();
        var bankRegistry = new BankRegistry(sourceBanks);
        var sepaRegistry = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", schemes)]);
        var specifications = new IbanSpecificationRegistry([specification]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);
        var branch = Bic.Parse("AAAAZZ01ABC");
        positions.Clear();
        sourceBanks.Clear();
        schemes.Clear();

        const int workerCount = 8;
        using var start = new Barrier(workerCount);
        var tasks = Enumerable.Range(0, workerCount).Select(_ => Task.Factory.StartNew(() =>
        {
            Assert.True(start.SignalAndWait(TimeSpan.FromSeconds(15)));
            foreach (var country in Country.All)
            {
                Assert.Same(country, Country.GetByAlpha2(country.Alpha2));
                Assert.Same(country, Country.GetByAlpha3(country.Alpha3));
                Assert.Same(country, Country.GetByNumeric(country.Numeric));
                Assert.Same(country, Bic.ParseWithIsoCountry($"AAAA{country.Alpha2}01").GetCountry());
                Assert.Same(specification, specifications.GetSpecification("zz"));
                Assert.Same(bank, iban.FindBank(specification, bankRegistry));
                Assert.Equal(["AAAAZZ01ABC", "BBBBZZ01", "DDDDZZ01", "CCCCZZ01"],
                    iban.GetBicCandidates(specification, bankRegistry));
                Assert.Equal([bank], bankRegistry.GetBanksByBic("OLDXZZ01XXX"));
                Assert.Equal(["Active"], branch.GetBankNames(bankRegistry));
                Assert.True(iban.GetSepaSchemes(specification, bankRegistry, sepaRegistry)
                    .SetEquals(Enum.GetValues<SepaScheme>()));
                Assert.True(branch.GetSepaSchemes(sepaRegistry).SetEquals(Enum.GetValues<SepaScheme>()));
                Assert.Null(sepaRegistry.GetSchemes("UNKNZZ01"));
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        await Task.WhenAll(tasks);
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)bankRegistry.Banks).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<BbanComponent, ComponentRange>)specification.Positions).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)iban.GetSepaSchemes(specification, bankRegistry, sepaRegistry)).Clear());
    }

    [Fact]
    public void GermanIbanResolvesCallerSuppliedBankAndPreservesUnknownAndRetiredCases()
    {
        var specification = new IbanSpecification(
            "DE", "8!n10!n", 18, "DE2!n8!n10!n", 22, true,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 8),
                [BbanComponent.AccountCode] = new(8, 18)
            });
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00", specification);
        var bank = new Bank("DE", "37040044", "COBADEFF", "Example");
        var merged = new Bank("DE", "37040044", "MERGDEFF", "Former bank",
            status: BankStatus.Merged, successorBankCode: "12345678");
        var closed = new Bank("DE", "37040044", "CLOSDEFF", "Closed bank",
            status: BankStatus.Closed);
        var registry = new BankRegistry([closed, merged, bank]);

        Assert.Same(bank, iban.FindBank(specification, registry));
        Assert.Equal("COBADEFF", iban.FindBic(specification, registry));
        Assert.Equal(["COBADEFF", "MERGDEFF", "CLOSDEFF"], iban.GetBicCandidates(specification, registry));
        Assert.Equal(iban.GetBicCandidates(specification, registry), iban.Bban.GetBicCandidates(specification, registry));

        var mergedOnly = new BankRegistry([merged, new Bank("DE", "12345678", "SUCCDEFF", "Successor")]);
        Assert.Same(merged, iban.FindBank(specification, mergedOnly));
        Assert.Equal(["MERGDEFF"], iban.GetBicCandidates(specification, mergedOnly));

        var empty = new BankRegistry([]);
        Assert.Null(iban.FindBank(specification, empty));
        Assert.Null(iban.FindBic(specification, empty));
        Assert.Empty(iban.GetBicCandidates(specification, empty));
        var withoutBic = new BankRegistry([new Bank("DE", "37040044", null, "Unmapped")]);
        Assert.NotNull(iban.FindBank(specification, withoutBic));
        Assert.Null(iban.FindBic(specification, withoutBic));
        Assert.Empty(iban.GetBicCandidates(specification, withoutBic));
    }

    [Fact]
    public void SpecificationRegistryIndexesAllSuppliedCountriesAndPreservesAspirationalEntries()
    {
        var first = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var aspirational = new IbanSpecification("YY", "15!c", 15, "YY2!n15!c", 19, false, aspirational: true);
        var source = new List<IbanSpecification> { first, aspirational };
        var registry = new IbanSpecificationRegistry(source);
        source.Clear();

        Assert.Equal(["ZZ", "YY"], registry.Countries);
        Assert.Equal([first, aspirational], registry.Specifications);
        Assert.Same(first, registry.GetSpecification(" z z "));
        Assert.Same(aspirational, registry.GetSpecification("yy"));
        Assert.True(registry.GetSpecification("YY")!.Aspirational);
        Assert.Null(registry.GetSpecification("XX"));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)registry.Countries).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<IbanSpecification>)registry.Specifications).Clear());

        var iban = Iban.FromBban(new Bban("YY", "A00000000000001"), registry.GetSpecification("YY")!);
        Assert.Equal(iban, Iban.Parse(iban.Value, registry.GetSpecification(iban.CountryCode.Value)!));
    }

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

    [Fact]
    public void BankLookupsPreserveDuplicatesAndScopeReverseBicLookupToBicCountry()
    {
        var local = new Bank("ZZ", "001", "AAAAZZ01XXX", "Local", legacyBic: "OLDXZZ01XXX");
        var foreign = new Bank("YY", "002", "AAAAZZ01", "Cross-border");
        var banks = new List<Bank> { local, local, foreign };
        var registry = new BankRegistry(banks);
        banks.Clear();

        Assert.Equal(3, registry.Banks.Count);
        Assert.Equal(["ZZ", "YY"], registry.Countries);
        Assert.Equal([local, local], registry.GetBanksByCountry(" z z "));
        Assert.Equal([local, local], registry.GetBanksByCode("zz", "001"));
        Assert.Equal([local, local], registry.GetBanksByBic("aaaazz01xxx"));
        Assert.Equal([local, local], registry.GetBanksByBic("AAAAZZ01"));
        Assert.Equal([local, local], registry.GetBanksByBic("oldxzz01"));
        Assert.Empty(registry.GetBanksByCountry("XX"));
        Assert.Empty(registry.GetBanksByCode("ZZ", "999"));
        Assert.Empty(registry.GetBanksByBic("AAAAZZ02"));
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.Banks).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)registry.GetBanksByCode("ZZ", "001")).Clear());
    }

    [Fact]
    public void CandidatesRankStatusThenBicOfficePrimaryAndTieBreakAndDeduplicate()
    {
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "001", "HIGHZZ01", "Closed", primary: true, status: BankStatus.Closed),
            new Bank("ZZ", "001", "MERGZZ01", "Merged", primary: true, status: BankStatus.Merged),
            new Bank("ZZ", "001", "BRANZZ01ABC", "Active branch", primary: true),
            new Bank("ZZ", "001", "AONEZZ01", "Active office"),
            new Bank("ZZ", "001", "ZONEZZ01XXX", "Active preferred", primary: true),
            new Bank("ZZ", "001", "BONEZZ01", "Active office", primary: true),
            new Bank("ZZ", "001", "ZONEZZ01", "Duplicate", primary: true),
            new Bank("ZZ", "001", null, "Active without BIC", primary: true),
        ]);

        var candidates = registry.GetBicCandidates("ZZ", "001");

        Assert.Equal(
            ["ZONEZZ01", "BONEZZ01", "AONEZZ01", "BRANZZ01ABC", "MERGZZ01", "HIGHZZ01"],
            candidates);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)candidates).Clear());
    }

    [Fact]
    public void CandidateLookupDistinguishesUnknownCodeFromKnownCodeWithoutBic()
    {
        var registry = new BankRegistry([new Bank("ZZ", "001", "", "No BIC")]);

        Assert.Empty(registry.GetBicCandidates("ZZ", "001"));
        Assert.Throws<KeyNotFoundException>(() => registry.GetBicCandidates("ZZ", "002"));
        Assert.Throws<ArgumentException>(() => registry.GetBanksByCode("Z", "001"));
        Assert.Throws<FormatException>(() => registry.GetBanksByBic("INVALID"));
        Assert.Throws<ArgumentNullException>(() => registry.GetBanksByBic(null!));
    }

    [Fact]
    public void IbanAndBbanLookupsUseCompositeComponentsAndPreserveUnknownStates()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var bank = new Bank("ZZ", "00123", "AAAAZZ01XXX", "Composite");
        var registry = new BankRegistry([bank]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);

        Assert.Equal(bank, iban.FindBank(specification, registry));
        Assert.Equal("AAAAZZ01", iban.FindBic(specification, registry));
        Assert.Equal("AAAAZZ01", iban.Bban.FindBic(specification, registry));

        var unknown = Iban.FromBban(new Bban("ZZ", "001240000000001"), specification);
        Assert.Null(unknown.FindBank(specification, registry));
        Assert.Null(unknown.FindBic(specification, registry));
        var noBicRegistry = new BankRegistry([new Bank("ZZ", "00123", null, "No BIC")]);
        Assert.NotNull(iban.FindBank(specification, noBicRegistry));
        Assert.Null(iban.FindBic(specification, noBicRegistry));
    }

    [Fact]
    public void FindBicCanSkipHigherRankedRecordWithoutBic()
    {
        var active = new Bank("ZZ", "001", null, "Active");
        var registry = new BankRegistry(
        [
            active,
            new Bank("ZZ", "001", "MERGZZ01", "Merged", status: BankStatus.Merged)
        ]);

        Assert.Same(active, registry.FindBank("ZZ", "001"));
        Assert.Equal("MERGZZ01", registry.FindBic("ZZ", "001"));
    }

    [Fact]
    public void IbanAndBbanExposeAllRankedCandidatesForCompositeBankCodes()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5)
            },
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var registry = new BankRegistry(
        [
            new Bank("ZZ", "00123", "BRANZZ01ABC", "Branch"),
            new Bank("ZZ", "00123", "AAAAZZ01XXX", "Office", primary: true),
            new Bank("ZZ", "00123", "AAAAZZ01", "Duplicate", primary: true),
            new Bank("ZZ", "00123", "MERGZZ01", "Merged", status: BankStatus.Merged),
            new Bank("ZZ", "00124", null, "No BIC")
        ]);
        var iban = Iban.FromBban(new Bban("ZZ", "001230000000001"), specification);
        var knownWithoutBic = Iban.FromBban(new Bban("ZZ", "001240000000001"), specification);
        var unknown = Iban.FromBban(new Bban("ZZ", "001250000000001"), specification);

        Assert.Equal(["AAAAZZ01", "BRANZZ01ABC", "MERGZZ01"], iban.GetBicCandidates(specification, registry));
        Assert.Equal(iban.GetBicCandidates(specification, registry), iban.Bban.GetBicCandidates(specification, registry));
        Assert.Equal(iban.FindBic(specification, registry), iban.GetBicCandidates(specification, registry)[0]);
        Assert.Empty(knownWithoutBic.GetBicCandidates(specification, registry));
        Assert.Empty(knownWithoutBic.Bban.GetBicCandidates(specification, registry));
        Assert.Empty(unknown.GetBicCandidates(specification, registry));
        Assert.Empty(unknown.Bban.GetBicCandidates(specification, registry));
        Assert.Throws<NotSupportedException>(() => ((IList<string>)iban.GetBicCandidates(specification, registry)).Clear());
        Assert.Throws<NotSupportedException>(() => ((IList<string>)unknown.GetBicCandidates(specification, registry)).Clear());
        Assert.Empty(iban.GetBicCandidates(specification, null));
        Assert.Empty(iban.Bban.GetBicCandidates(specification, null));
        Assert.Throws<ArgumentNullException>(() => iban.GetBicCandidates(null!, registry));
        Assert.Throws<ArgumentNullException>(() => iban.Bban.GetBicCandidates(null!, registry));
        var wrongCountry = new IbanSpecification("YY", "15!n", 15, "YY2!n15!n", 19, false);
        Assert.Throws<IbanFormatException>(() => iban.GetBicCandidates(wrongCountry, registry));
        Assert.Throws<BbanFormatException>(() => iban.Bban.GetBicCandidates(wrongCountry, registry));
    }

    [Fact]
    public void IbanCandidatesUseIbanCountryEvenForCrossCountryBics()
    {
        var specification = new IbanSpecification(
            "YY", "2!n13!n", 15, "YY2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var registry = new BankRegistry(
        [
            new Bank("YY", "01", "BBBBZZ02", "Cross-border"),
            new Bank("ZZ", "01", "CCCCZZ01", "Different IBAN country")
        ]);
        var iban = Iban.FromBban(new Bban("YY", "010000000000000"), specification);

        Assert.Equal(["BBBBZZ02"], iban.GetBicCandidates(specification, registry));
        Assert.Equal(["BBBBZZ02"], iban.Bban.GetBicCandidates(specification, registry));
        Assert.Equal("BBBBZZ02", iban.FindBic(specification, registry));
        Assert.Empty(Bic.Parse("BBBBZZ02").GetBanks(registry));
    }

    [Fact]
    public void SepaLookupDistinguishesUnknownFromKnownEmptyAndCanonicalizesPrimaryOffice()
    {
        var source = new List<SepaRegistryEntry>
        {
            new("AAAAZZ01", [SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit]),
            new("BBBBZZ01", [])
        };
        var registry = new SepaRegistry(source);
        source.Clear();

        var schemes = registry.GetSchemes("aaaazz01xxx");
        Assert.NotNull(schemes);
        Assert.Contains(SepaScheme.CreditTransfer, schemes);
        Assert.Contains(SepaScheme.CoreDirectDebit, schemes);
        Assert.NotNull(registry.GetSchemes("BBBBZZ01"));
        Assert.Empty(registry.GetSchemes("BBBBZZ01")!);
        Assert.Null(registry.GetSchemes("CCCCZZ01"));
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)schemes).Clear());
        Assert.Throws<FormatException>(() => registry.GetSchemes("BAD"));
    }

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

    [Fact]
    public void SepaRegistryRejectsDuplicateCanonicalBics()
    {
        Assert.Throws<ArgumentException>(() => new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAZZ01", []),
            new SepaRegistryEntry("AAAAZZ01XXX", [])
        ]));
    }

    [Fact]
    public void RegistryRejectsMalformedBicsInsteadOfIgnoringRecords()
    {
        Assert.Throws<FormatException>(() => new BankRegistry([new Bank("ZZ", "001", "BAD", "Bad")]));
        Assert.Throws<FormatException>(() => new SepaRegistry([new SepaRegistryEntry("BAD", [])]));
    }
}
