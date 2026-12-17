using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Bank, BankStatus, BankRegistry".</summary>
public sealed class BankRegistryExamples
{
    private static readonly Bank Office = new("ZZ", "00123", "AAAAZZ01", "Example Bank", legacyBic: "OLDXZZ01");
    private static readonly Bank WithoutBic = new("ZZ", "00456", null, "Bank without BIC");
    private static readonly Bank Other = new("YY", "00123", "BBBBYY01", "Other Bank");
    private static readonly BankRegistry Registry = new([Office, WithoutBic, Other, Office]);

    /// <summary>A bank record stores its fields; the optional ones have documented defaults.</summary>
    [Fact]
    public void BankRecordStoresItsFields()
    {
        var bank = new Bank("de", "00123", "AAAADEFF", "Example Bank");

        Assert.Equal(new CountryCode("DE"), bank.CountryCode);
        Assert.Equal("00123", bank.BankCode);
        Assert.Equal("AAAADEFF", bank.Bic);
        Assert.Equal("Example Bank", bank.Name);
        Assert.Null(bank.ShortName);
        Assert.False(bank.Primary);
        Assert.Equal("default", bank.ChecksumAlgorithm);
        Assert.Equal(BankStatus.Active, bank.Status);
        Assert.Null(bank.SuccessorBankCode);
        Assert.Null(bank.LegacyName);
        Assert.Null(bank.LegacyBic);
    }

    /// <summary><see cref="BankStatus"/> has four states.</summary>
    [Fact]
    public void BankStatusHasFourStates()
    {
        Assert.Equal(["Active", "Merged", "Closed", "Delisted"], Enum.GetNames<BankStatus>());
    }

    /// <summary>The registry keeps all records, including duplicates, and lists countries in first-seen order.</summary>
    [Fact]
    public void RegistryPreservesOrderAndDuplicates()
    {
        Assert.Equal([Office, WithoutBic, Other, Office], Registry.Banks);
        Assert.Equal([new CountryCode("ZZ"), new CountryCode("YY")], Registry.Countries);
    }

    /// <summary><c>GetBanksByCountry</c> and <c>GetBanksByCode</c> return matching records, or an empty list.</summary>
    [Fact]
    public void GetBanksByCountryAndCodeReturnMatchingRecords()
    {
        Assert.Equal(3, Registry.GetBanksByCountry("ZZ").Count);
        Assert.Equal(2, Registry.GetBanksByCode("ZZ", "00123").Count);
        Assert.Empty(Registry.GetBanksByCountry("XX"));
        Assert.Empty(Registry.GetBanksByCode("ZZ", "123"));
        Assert.NotEmpty(BankRegistry.Default.GetBanksByCode("DE", "37040044"));
    }

    /// <summary><c>GetBanksByBic</c> matches a current or legacy BIC within the BIC's country.</summary>
    [Fact]
    public void GetBanksByBicMatchesCurrentAndLegacyBics()
    {
        Assert.All(Registry.GetBanksByBic("AAAAZZ01XXX"), bank => Assert.Same(Office, bank));
        Assert.NotEmpty(Registry.GetBanksByBic("OLDXZZ01"));
        Assert.Empty(Registry.GetBanksByBic("CCCCZZ01"));
    }

    /// <summary><c>GetBicCandidates</c> returns the ranked, distinct canonical BICs of a bank code.</summary>
    [Fact]
    public void GetBicCandidatesReturnsDistinctCanonicalBics()
    {
        Assert.Equal(["AAAAZZ01"], Registry.GetBicCandidates("ZZ", "00123"));
        Assert.Equal(["COBADEFF"], BankRegistry.Default.GetBicCandidates("DE", "37040044"));
    }

    /// <summary>
    /// <c>BankRegistry.GetBicCandidates</c> throws for an unknown bank code, while the same lookup on an
    /// IBAN returns an empty list.
    /// </summary>
    [Fact]
    public void GetBicCandidatesThrowsForUnknownBankCodes()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var unknownBankIban = Iban.FromBban("DE", new Bban("DE", "000000000532013000"));

        Assert.Throws<KeyNotFoundException>(() => BankRegistry.Default.GetBicCandidates("DE", "00000000"));
        Assert.Empty(unknownBankIban.GetBicCandidates(german));
    }

    /// <summary>A known bank without a BIC gives an empty candidate list.</summary>
    [Fact]
    public void GetBicCandidatesIsEmptyForAKnownBankWithoutBic()
    {
        Assert.Empty(Registry.GetBicCandidates("ZZ", "00456"));
    }

    /// <summary><c>FindBank</c> and <c>FindBic</c> return the highest-ranked match, or <c>null</c>.</summary>
    [Fact]
    public void FindBankAndFindBicReturnNullWhenNothingMatches()
    {
        Assert.Same(Office, Registry.FindBank("ZZ", "00123"));
        Assert.Equal("AAAAZZ01", Registry.FindBic("ZZ", "00123"));
        Assert.Same(WithoutBic, Registry.FindBank("ZZ", "00456"));
        Assert.Null(Registry.FindBic("ZZ", "00456"));
        Assert.Null(Registry.FindBank("ZZ", "99999"));
        Assert.Null(Registry.FindBic("ZZ", "99999"));
    }
}
