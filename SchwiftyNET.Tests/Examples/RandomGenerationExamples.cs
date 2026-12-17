using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Constrained random generation".</summary>
public sealed class RandomGenerationExamples
{
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;

    private static readonly IbanSpecification Custom = new(
        "ZZ", "2!n3!a10!n", 15, "ZZ2!n2!n3!a10!n", 19, false,
        new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.CurrencyCode] = new(2, 5),
            [BbanComponent.AccountCode] = new(5, 15)
        },
        defaults: new Dictionary<string, string> { ["default_currency_code"] = "EUR" });

    private static readonly BankRegistry CustomBanks = new(
    [
        new Bank("ZZ", "42", "AAAAZZ01", "Active bank"),
        new Bank("ZZ", "07", "BBBBZZ01", "Closed bank", status: BankStatus.Closed)
    ]);

    /// <summary>The simplest overload generates a synthetic IBAN or BBAN that matches the country layout.</summary>
    [Fact]
    public void SimplestOverloadGeneratesAValueThatMatchesTheLayout()
    {
        var iban = Iban.GenerateRandom(German, new Random(42));
        var bban = Bban.GenerateRandom(German, new Random(42));

        iban.Validate(German);
        bban.Validate(German);
        Assert.Equal(22, iban.Length);
    }

    /// <summary>The status overload reports whether the national checksum was verified.</summary>
    [Fact]
    public void StatusOverloadReportsTheNationalChecksumOutcome()
    {
        var generated = Iban.GenerateRandom(German, new Random(42), out var checksumStatus);

        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
        Assert.Equal(NationalChecksumStatus.Valid, generated.ValidateNationalChecksum(German));
    }

    /// <summary>Equal seeds reproduce the same value with the same runtime and registry.</summary>
    [Fact]
    public void EqualSeedsReproduceTheSameValue()
    {
        var first = Iban.GenerateRandom(German, new Random(42), out _);
        var second = Iban.GenerateRandom(German, new Random(42), out _);

        Assert.Equal(first, second);
    }

    /// <summary>A constraint pins a component to the given value.</summary>
    [Fact]
    public void ConstraintsPinComponentValues()
    {
        var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "37040044" };

        var generated = Iban.GenerateRandom(German, new Random(1), out var checksumStatus, constraints);

        Assert.Equal("37040044", generated.GetComponent(German, BbanComponent.BankCode));
        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
    }

    /// <summary>Constraints are normalized and padded; empty constraints are ignored.</summary>
    [Fact]
    public void ConstraintsAreNormalizedAndPadded()
    {
        var constraints = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = " 7 ",
            [BbanComponent.CurrencyCode] = "usd",
            [BbanComponent.AccountCode] = ""
        };

        var generated = Bban.GenerateRandom(Custom, new Random(1), CustomBanks, out _, constraints);

        Assert.Equal("07", generated.GetComponent(Custom, BbanComponent.BankCode));
        Assert.Equal("USD", generated.GetComponent(Custom, BbanComponent.CurrencyCode));
    }

    /// <summary>Without constraints, a random active bank is taken from the registry and country defaults are applied.</summary>
    /// <param name="seed">The random seed.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ActiveBanksAndCountryDefaultsAreUsed(int seed)
    {
        var generated = Bban.GenerateRandom(Custom, new Random(seed), CustomBanks, out _);

        Assert.Equal("42", generated.GetComponent(Custom, BbanComponent.BankCode));
        Assert.Equal("EUR", generated.GetComponent(Custom, BbanComponent.CurrencyCode));
    }

    /// <summary><c>useRegistry: false</c> skips bank selection, so a random German bank code is usually unknown.</summary>
    [Fact]
    public void UseRegistryFalseSkipsBankSelection()
    {
        Iban.GenerateRandom(German, new Random(1), out var checksumStatus, useRegistry: false);

        Assert.Equal(NationalChecksumStatus.UnknownBank, checksumStatus);
    }

    /// <summary>A fully constrained lookup key is always resolved, even with <c>useRegistry: false</c>.</summary>
    [Fact]
    public void FullyConstrainedLookupKeysAreAlwaysResolved()
    {
        var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "37040044" };

        Iban.GenerateRandom(German, new Random(1), out var checksumStatus, constraints, useRegistry: false);

        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
    }

    /// <summary>Pinned components that an embedded algorithm uses are never changed.</summary>
    [Fact]
    public void PinnedChecksumComponentsAreNeverChanged()
    {
        var czech = IbanSpecificationRegistry.Default.GetSpecification("CZ")!;
        var constraints = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BranchCode] = "000019",
            [BbanComponent.AccountCode] = "2000145399"
        };

        var generated = Iban.GenerateRandom(czech, new Random(3), out var checksumStatus, constraints);

        Assert.Equal("000019", generated.GetComponent(czech, BbanComponent.BranchCode));
        Assert.Equal("2000145399", generated.GetComponent(czech, BbanComponent.AccountCode));
        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
    }

    /// <summary>The country-choosing overloads pick a country from the bank registry.</summary>
    [Fact]
    public void CountryOverloadsPickACountryFromTheBankRegistry()
    {
        var belgianBanksOnly = new BankRegistry([new Bank("BE", "539", "AAAABEBB", "Example Bank")]);

        var fromBuiltIn = Iban.GenerateRandom(new Random(7), out _);
        var fromCustom = Iban.GenerateRandom(new Random(7), out _, bankRegistry: belgianBanksOnly);
        var withExplicitRegistries = Iban.GenerateRandom(
            new Random(7), IbanSpecificationRegistry.Default, belgianBanksOnly, out _);
        var bban = Bban.GenerateRandom(new Random(7), out _, bankRegistry: belgianBanksOnly);

        Assert.Contains(fromBuiltIn.CountryCode, BankRegistry.Default.Countries);
        Assert.Equal(new CountryCode("BE"), fromCustom.CountryCode);
        Assert.Equal(new CountryCode("BE"), withExplicitRegistries.CountryCode);
        Assert.Equal(new CountryCode("BE"), bban.CountryCode);
    }

    /// <summary>Separate national check digits are recalculated, so the pinned Belgian body gets its digits <c>34</c>.</summary>
    [Fact]
    public void SeparateNationalDigitsAreRecalculated()
    {
        var belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
        var constraints = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "539",
            [BbanComponent.AccountCode] = "75470"
        };

        var generated = Iban.GenerateRandom(belgian, new Random(1), out var checksumStatus, constraints);

        Assert.Equal("BE68539007547034", generated.Value);
        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
    }

    /// <summary>A candidate with an invalid national checksum is retried, so the status is never <c>Invalid</c>.</summary>
    [Fact]
    public void StatusIsNeverInvalid()
    {
        for (var seed = 0; seed < 50; seed++)
        {
            Iban.GenerateRandom(new Random(seed), out var checksumStatus);

            Assert.NotEqual(NationalChecksumStatus.Invalid, checksumStatus);
        }
    }

    /// <summary>A layout without positions, such as Guinea-Bissau's, supports only unconstrained generation.</summary>
    [Fact]
    public void LayoutsWithoutPositionsSupportOnlyUnconstrainedGeneration()
    {
        var withoutPositions = IbanSpecificationRegistry.Default.GetSpecification("GW")!;
        var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "1" };

        Iban.GenerateRandom(withoutPositions, new Random(1)).Validate(withoutPositions);
        Assert.Throws<NotSupportedException>(() => Iban.GenerateRandom(withoutPositions, new Random(1), out _, constraints));
    }

    /// <summary>A non-positive attempt bound or an oversized constraint is rejected.</summary>
    [Fact]
    public void InvalidArgumentsAreRejected()
    {
        var oversized = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "123456789" };

        Assert.Throws<ArgumentOutOfRangeException>(() => Iban.GenerateRandom(German, new Random(1), out _, maxAttempts: 0));
        Assert.Throws<ArgumentException>(() => Iban.GenerateRandom(German, new Random(1), out _, oversized));
    }

    /// <summary>A format with a literal space (<c>e</c>) is not supported by random generation.</summary>
    [Fact]
    public void LiteralSpaceFormatsAreNotSupported()
    {
        var withSpace = new IbanSpecification("ZZ", "2!n1!e2!n", 5, "ZZ2!n2!n1!e2!n", 9, false);

        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(withSpace, new Random(1)));
    }

    /// <summary>A layout without positions cannot be generated for a country that has a registered national method.</summary>
    [Fact]
    public void NationalMethodCountriesNeedComponentPositions()
    {
        var belgianWithoutPositions = new IbanSpecification("BE", "12!n", 12, "BE2!n12!n", 16, true);

        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(belgianWithoutPositions, new Random(1)));
    }

    /// <summary>The country-choosing overloads throw when no country, or no specification for it, is available.</summary>
    [Fact]
    public void CountryOverloadsThrowWhenNoCountryIsAvailable()
    {
        var noBanks = new BankRegistry([]);
        var countryWithoutSpecification = new BankRegistry([new Bank("ZZ", "01", "AAAAZZ01", "Example Bank")]);

        Assert.Throws<KeyNotFoundException>(() => Iban.GenerateRandom(new Random(1), out _, bankRegistry: noBanks));
        Assert.Throws<KeyNotFoundException>(() =>
            Iban.GenerateRandom(new Random(1), out _, bankRegistry: countryWithoutSpecification));
    }

    /// <summary>The country-code overloads use the built-in registries.</summary>
    [Fact]
    public void GenerateRandomAcceptsACountryCode()
    {
        var generated = Iban.GenerateRandom("DE", new Random(42), out var checksumStatus);

        Assert.Equal(new CountryCode("DE"), generated.CountryCode);
        Assert.Equal(NationalChecksumStatus.Valid, checksumStatus);
        Assert.Throws<KeyNotFoundException>(() => Bban.GenerateRandom("US", new Random(42)));
    }
}
