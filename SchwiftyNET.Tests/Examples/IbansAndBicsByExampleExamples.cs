using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "IBANs and BICs by example".</summary>
public sealed class IbansAndBicsByExampleExamples
{
    private static readonly IbanSpecificationRegistry Specifications = IbanSpecificationRegistry.Default;

    /// <summary>A parsed IBAN exposes its value, formatting, country, components, length and BBAN as properties.</summary>
    [Fact]
    public void ParseIbanExposesTheIbanParts()
    {
        var iban = Specifications.ParseIban("DE89 3704 0044 0532 0130 00");

        Assert.Equal("DE89370400440532013000", iban.Value);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Equal(new CountryCode("DE"), iban.CountryCode);
        Assert.Equal("37040044", iban.BankCode);
        Assert.Equal("0532013000", iban.AccountCode);
        Assert.Equal(22, iban.Length);
        Assert.Equal("370400440532013000", iban.Bban.Value);
        Assert.Equal("89", iban.Value[2..4]);
    }

    /// <summary>The Bic and Bank properties return the bank behind the IBAN's bank code.</summary>
    [Fact]
    public void BicAndBankReturnTheBankOfTheIban()
    {
        var iban = Specifications.ParseIban("DE89 3704 0044 0532 0130 00");

        Assert.Equal(Bic.Parse("COBADEFF"), iban.Bic);
        Assert.Equal("Commerzbank", iban.Bank!.Name);
    }

    /// <summary>A parsed BIC exposes its parts and the domestic bank codes it belongs to.</summary>
    [Fact]
    public void BicParseExposesTheBicPartsAndDomesticBankCodes()
    {
        var bic = Bic.Parse("PBNKDEFFXXX");
        var codes = bic.GetDomesticBankCodes();

        Assert.Equal("PBNK", bic.BankCode);
        Assert.Equal("XXX", bic.BranchCode);
        Assert.Equal(new CountryCode("DE"), bic.CountryCode);
        Assert.Equal("FF", bic.LocationCode);
        Assert.Equal(17, codes.Count);
        Assert.Equal("10010010", codes[0]);
        Assert.Equal("86010090", codes[^1]);
    }

    /// <summary>Bic.BankName returns the name of the best-ranked bank, the institution that services the BIC today.</summary>
    [Fact]
    public void BicBankNameReturnsTheBestRankedBank()
    {
        Assert.Equal("BANCO DE SABADELL, S.A.", Bic.Parse("BSABESBB").BankName);
        Assert.Equal("BANCO DE SABADELL, S.A.", Bic.Parse("BSABESBB").FindBank()!.Name);
    }

    /// <summary>The code of a merged bank resolves to the merged record, which keeps its legacy name and BIC.</summary>
    [Fact]
    public void BankReturnsAMergedBankWithItsSuccessorAndLegacyData()
    {
        var iban = Iban.FromComponents("DE", "13061088", "1234567");
        var bank = iban.Bank!;

        Assert.Equal("Volks- und Raiffeisenbank", bank.Name);
        Assert.Equal(BankStatus.Merged, bank.Status);
        Assert.Equal("13061078", bank.SuccessorBankCode);
        Assert.Equal("Raiffeisenbank Wismar", bank.LegacyName);
        Assert.Equal("GENODEF1HWR", bank.LegacyBic);
        Assert.Equal(Bic.Parse("GENODEF1HWI"), iban.Bic);
        Assert.Equal(["13061088"], Bic.Parse("GENODEF1HWR").GetDomesticBankCodes());
    }

    /// <summary>A delisted bank is still returned, so check its status before initiating a payment.</summary>
    [Fact]
    public void BankReturnsADelistedBank()
    {
        var bank = Iban.FromComponents("DE", "29020200", "1234567890").Bank!;

        Assert.Equal("Greensill Bank", bank.Name);
        Assert.Equal(BankStatus.Delisted, bank.Status);
    }

    /// <summary>Bic.GetSepaSchemes tells which SEPA schemes the institution of a BIC takes part in.</summary>
    [Fact]
    public void BicGetSepaSchemesReturnsTheSchemesOfTheInstitution()
    {
        Assert.Contains(SepaScheme.CoreDirectDebit, Bic.Parse("AACSDE33").GetSepaSchemes());
        Assert.Equal([SepaScheme.CreditTransfer], Bic.Parse("DEUTDEDBPAL").GetSepaSchemes());
    }

    /// <summary>InSepaZone tells whether the country takes part in SEPA, SepaSchemes whether the bank does.</summary>
    [Fact]
    public void IbanSepaSchemesReturnsTheSchemesOfTheBank()
    {
        var iban = Specifications.ParseIban("DE89 3704 0044 0532 0130 00");

        Assert.True(iban.InSepaZone);
        Assert.Contains(SepaScheme.CoreDirectDebit, iban.SepaSchemes);
    }

    /// <summary>ParseIban reports an unknown country and invalid check digits with their own messages.</summary>
    /// <param name="value">The invalid IBAN.</param>
    /// <param name="message">The expected exception message.</param>
    [Theory]
    [InlineData("DX89 3704 0044 0532 0130 00", "Unknown IBAN country code DX.")]
    [InlineData("DE99 3704 0044 0532 0130 00", "Invalid IBAN check digits 99.")]
    public void ParseIbanRejectsAnInvalidIban(string value, string message)
    {
        Assert.Equal(message, Assert.Throws<IbanFormatException>(() => Specifications.ParseIban(value)).Message);
    }

    /// <summary>A wrong national checksum is rejected on request, or reported by ValidateNationalChecksum.</summary>
    [Fact]
    public void ParseIbanRejectsAnInvalidGermanChecksumOnRequest()
    {
        var exception = Assert.Throws<IbanFormatException>(
            () => Specifications.ParseIban("DE20 2909 0900 8840 0170 00", validateNationalChecksum: true));
        var iban = Specifications.ParseIban("DE20 2909 0900 8840 0170 00");

        Assert.Equal("Invalid national checksum for DE.", exception.Message);
        Assert.Equal(NationalChecksumStatus.Invalid, iban.ValidateNationalChecksum(iban.Specification!));
    }

    /// <summary>A national checksum without an algorithm is accepted but reported as unsupported, and the strict check rejects it.</summary>
    [Fact]
    public void ValidateNationalChecksumReportsAnUnsupportedHungarianChecksum()
    {
        var iban = Specifications.ParseIban("HU42 1177 3016 1111 1018 0000 0000", validateNationalChecksum: true);

        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, iban.ValidateNationalChecksum(iban.Specification!));
        Assert.False(Specifications.IsValidIbanWithNationalChecksum(iban.Value));
    }

    /// <summary>BIC parsing rejects an unknown country, a wrong length and a wrong structure, each with its own message.</summary>
    [Fact]
    public void BicParseRejectsAnInvalidBic()
    {
        var country = Assert.Throws<FormatException>(() => Bic.Parse("PBNKDXFFXXX"));
        var length = Assert.Throws<FormatException>(() => Bic.Parse("PBNKDXFFXXXX"));
        var structure = Assert.Throws<FormatException>(() => Bic.Parse("PBNKD1FF"));

        Assert.StartsWith("Invalid BIC country code DX", country.Message);
        Assert.StartsWith("Invalid BIC length 12", length.Message);
        Assert.StartsWith("Invalid BIC structure", structure.Message);
    }

    /// <summary>Digits in the business prefix are valid under ISO 9362:2022 but not under strict SWIFT rules.</summary>
    [Fact]
    public void BicParseEnforcesTheSwiftStructureOnRequest()
    {
        Assert.Equal("1234DEWWXXX", Bic.Parse("1234DEWWXXX").Value);
        Assert.Throws<FormatException>(() => Bic.Parse("1234DEWWXXX", enforceSwiftStructure: true));
    }

    /// <summary>TryParseIban returns false instead of throwing.</summary>
    [Fact]
    public void TryParseIbanReturnsFalseForAnInvalidIban()
    {
        Assert.False(Specifications.TryParseIban("DX89370400440532013000", out var invalid));
        Assert.Null(invalid);
        Assert.True(Specifications.TryParseIban("DE89370400440532013000", out var valid));
        Assert.NotNull(valid);
    }

    /// <summary>Iban.FromComponents with a country code pads the components and calculates the check digits like schwifty's IBAN.generate.</summary>
    [Fact]
    public void FromComponentsPadsTheComponentsAndCalculatesTheCheckDigits()
    {
        var iban = Iban.FromComponents("DE", "10010010", "12345");

        Assert.Equal("DE40100100100000012345", iban.Value);
        Assert.Equal("40", iban.ChecksumDigits);
    }

    /// <summary>Iban.FromComponents calculates the separate national check digits.</summary>
    [Fact]
    public void FromComponentsCalculatesTheSpanishNationalCheckDigits()
    {
        var iban = Iban.FromComponents("ES", "2100", "0200051332", "0418");

        Assert.Equal("ES9121000418450200051332", iban.Value);
        Assert.Equal("45", iban.NationalChecksumDigits);
    }

    /// <summary>With repairNationalChecksum, the check digit of a German account code is repaired with the bank's method.</summary>
    [Fact]
    public void FromComponentsRepairsTheGermanAccountCheckDigitOnRequest()
    {
        var repaired = Iban.FromComponents("DE", "10010010", "12345", repairNationalChecksum: true);
        var kept = Iban.FromComponents("DE", "10010010", "12345");

        Assert.Equal("DE67100100100000012344", repaired.Value);
        Assert.Equal(NationalChecksumStatus.Valid, repaired.ValidateNationalChecksum(repaired.Specification!));
        Assert.Equal(NationalChecksumStatus.Invalid, kept.ValidateNationalChecksum(kept.Specification!));
    }

    /// <summary>Bic.FromBankCode and Bic.CandidatesFromBankCode find the BICs of a domestic bank code.</summary>
    [Fact]
    public void FromBankCodeFindsTheBicsOfADomesticBankCode()
    {
        var candidates = Bic.CandidatesFromBankCode("FR", "30004");

        Assert.Equal("GENO DE M1 GLS", Bic.FromBankCode("DE", "43060967").Formatted);
        Assert.Equal(22, candidates.Count);
        Assert.Equal("BNPAFRPP", candidates[0].Value);
        Assert.Equal("BNPAFRPP039", candidates[^1].Value);
    }

    /// <summary>GenerateRandom creates valid IBANs, optionally for a given country and bank code.</summary>
    [Fact]
    public void GenerateRandomCreatesValidIbans()
    {
        var random = new Random(1);

        var any = Iban.GenerateRandom(random, out _);
        var british = Iban.GenerateRandom("GB", random);
        var lloyds = Iban.GenerateRandom("GB", random, out _,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "LOYD" });

        Assert.True(Specifications.TryParseIban(any.Value, out _));
        Assert.Equal(new CountryCode("GB"), british.CountryCode);
        Assert.Equal("LOYD", lloyds.BankCode);
    }

    /// <summary>GenerateRandom takes the bank code from the registry unless useRegistry is false.</summary>
    [Fact]
    public void GenerateRandomUsesTheBankRegistryByDefault()
    {
        var random = new Random(1);

        var german = Iban.GenerateRandom("DE", random);
        var unregistered = Iban.GenerateRandom("DE", random, out _, useRegistry: false);

        Assert.NotNull(german.Bank);
        Assert.True(Specifications.TryParseIban(unregistered.Value, out _));
    }
}
