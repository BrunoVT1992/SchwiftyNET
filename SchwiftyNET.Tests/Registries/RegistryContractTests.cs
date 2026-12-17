using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Registries;

/// <summary>Checks the contracts shared by all registries: built-in defaults, thread-safe reads and input validation (README: Built-in registries).</summary>
public sealed class RegistryContractTests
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

    /// <summary>Checks that registries copy their input and return consistent, read-only results while eight threads read them at the same time.</summary>
    [Fact]
    public async Task SharedRegistriesAndCountryLookupsRemainConsistentDuringConcurrentReads()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.BranchCode] = new(2, 5)
        };
        var specification = new IbanSpecification(
            "AQ", "15!n", 15, "AQ2!n15!n", 19, true, positions,
            [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var bank = new Bank("AQ", "00123", "AAAAAQ01ABC", "Active", legacyBic: "OLDXAQ01");
        var sourceBanks = new List<Bank>
        {
            bank,
            new Bank("AQ", "00123", "BBBBAQ01", "Merged", status: BankStatus.Merged),
            new Bank("AQ", "00123", "CCCCAQ01", "Closed", status: BankStatus.Closed),
            new Bank("AQ", "00123", "DDDDAQ01", "Delisted", status: BankStatus.Delisted)
        };
        var schemes = Enum.GetValues<SepaScheme>().ToHashSet();
        var bankRegistry = new BankRegistry(sourceBanks);
        var sepaRegistry = new SepaRegistry([new SepaRegistryEntry("AAAAAQ01", schemes)]);
        var specifications = new IbanSpecificationRegistry([specification]);
        var iban = Iban.FromBban(new Bban("AQ", "001230000000001"), specification);
        var branch = Bic.Parse("AAAAAQ01ABC");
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
                Assert.Same(country, Country.GetByAlpha2(country.Alpha2.Value));
                Assert.Same(country, Country.GetByAlpha3(country.Alpha3));
                Assert.Same(country, Country.GetByNumeric(country.Numeric));
                Assert.Same(country, Bic.ParseWithIsoCountry($"AAAA{country.Alpha2}01").GetCountry());
                Assert.Same(specification, specifications.GetSpecification("aq"));
                Assert.Same(bank, iban.FindBank(specification, bankRegistry));
                Assert.Equal(["AAAAAQ01ABC", "BBBBAQ01", "DDDDAQ01", "CCCCAQ01"],
                    iban.GetBicCandidates(specification, bankRegistry).Select(bic => bic.Value));
                Assert.Equal([bank], bankRegistry.GetBanksByBic("OLDXAQ01XXX"));
                Assert.Equal(["Active"], branch.GetBankNames(bankRegistry));
                Assert.True(iban.GetSepaSchemes(specification, bankRegistry, sepaRegistry)
                    .SetEquals(Enum.GetValues<SepaScheme>()));
                Assert.True(branch.GetSepaSchemes(sepaRegistry).SetEquals(Enum.GetValues<SepaScheme>()));
                Assert.Null(sepaRegistry.GetSchemes("UNKNAQ01"));
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();

        await Task.WhenAll(tasks);
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)bankRegistry.Banks).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<BbanComponent, ComponentRange>)specification.Positions).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)iban.GetSepaSchemes(specification, bankRegistry, sepaRegistry)).Clear());
    }

    /// <summary>Checks that bank and SEPA registries throw for a record with a malformed BIC instead of skipping it.</summary>
    [Fact]
    public void RegistryRejectsMalformedBicsInsteadOfIgnoringRecords()
    {
        Assert.Throws<FormatException>(() => new BankRegistry([new Bank("AQ", "001", "BAD", "Bad")]));
        Assert.Throws<FormatException>(() => new SepaRegistry([new SepaRegistryEntry("BAD", [])]));
    }

    /// <summary>Checks that <c>Bank</c> and <c>IbanSpecification</c> normalize their country code and reject malformed, blank or null codes.</summary>
    [Fact]
    public void RegistryModelsNormalizeCountryCodesAndRejectMalformedCodes()
    {
        var bank = new Bank(" d e ", "001", null, "Example");
        var specification = new IbanSpecification(" d e ", "18!n", 18, "DE2!n18!n", 22, true);

        Assert.Equal(new CountryCode("DE"), bank.CountryCode);
        Assert.Equal(new CountryCode("DE"), specification.CountryCode);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new Bank("D1", "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new IbanSpecification("D1", "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new Bank(" \t ", "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentException>(() =>
            new IbanSpecification(" \t ", "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() =>
            new Bank(null!, "001", null, "Example")).ParamName);
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() =>
            new IbanSpecification(null!, "18!n", 18, "DE2!n18!n", 22, true)).ParamName);
    }
}
