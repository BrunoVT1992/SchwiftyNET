using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class BuiltInBankRegistryTests
{
    /// <summary>Checks built-in country enumeration, uniqueness and agreement with every bank record.</summary>
    [Fact]
    public void BuiltInCountryEnumerationCoversEveryBankRecord()
    {
        var registry = BankRegistry.Default;
        var countrySet = registry.Countries.ToHashSet(StringComparer.Ordinal);

        Assert.Equal(47, registry.Countries.Count);
        Assert.Equal(registry.Countries.Count, countrySet.Count);
        Assert.All(registry.Countries, country => Assert.NotEmpty(registry.GetBanksByCountry(country)));
        Assert.All(registry.Banks, bank => Assert.Contains(bank.CountryCode.Value, countrySet));
    }

    /// <summary>Checks every enabled IBAN-to-BIC vector from the pinned upstream test_iban.py, including foreign BICs.</summary>
    /// <param name="value">The reference IBAN.</param>
    /// <param name="expectedBic">The reference's canonical BIC.</param>
    [Theory]
    [InlineData("AD1200012030200359100100", "BACAADAD")]
    [InlineData("AE070331234567890123456", "BOMLAEAD")]
    [InlineData("AT483200000012345864", "RLNWATWW")]
    [InlineData("AT930100000000123145", "BUNDATWW")]
    [InlineData("BA393385804800211234", "UNCRBA22")]
    [InlineData("BE71096123456769", "GKCCBEBB")]
    [InlineData("BG18RZBB91550123456789", "RZBBBGSF")]
    [InlineData("CH5604835012345678009", "UBSWCHZH80A")]
    [InlineData("CH5489202000081021990", "SKHRDE6W")]
    [InlineData("CH3889214000012345678", "SKLODE66")]
    [InlineData("CH5989095000014438787", "CITIGB2L")]
    [InlineData("CH6330520000012345678", "CITIGB2L")]
    [InlineData("CH5489022000012345678", "DEUTDEFF")]
    [InlineData("CR23015108410026012345", "BNCRCRSJ")]
    [InlineData("CY21002001950000357001234567", "BCYPCY2N")]
    [InlineData("CZ5508000000001234567899", "GIBACZPX")]
    [InlineData("DE37206905000009027378", "GENODEF1S11")]
    [InlineData("EE471000001020145685", "EEUHEE2X")]
    [InlineData("ES7921000813610123456789", "CAIXESBB")]
    [InlineData("FI1410093000123458", "NDEAFIHH")]
    [InlineData("FR7630006000011234567890189", "AGRIFRPP")]
    [InlineData("GB33BUKB20201555555555", "BUKBGB22")]
    [InlineData("GR9608100010000001234567890", "BOFAGR2X")]
    [InlineData("HR1723600001101234565", "ZABAHR2X")]
    [InlineData("HU42117730161111101800000000", "OTPVHUHB")]
    [InlineData("IE64IRCE92050112345678", "IRCEIE2D")]
    [InlineData("IT60X0542811101000000123456", "BCITITMM")]
    [InlineData("IS480114007083000000000000", "NBIIISRE")]
    [InlineData("KZ244350000012344567", "SHBKKZKA")]
    [InlineData("LT601010012345678901", "LIABLT2X")]
    [InlineData("LU120010001234567891", "BCEELULL")]
    [InlineData("LV97HABA0012345678910", "HABALV22")]
    [InlineData("MD21EX000000000001234567", "EXMMMD22")]
    [InlineData("MD24AG000225100013104168", "AGRNMD2X")]
    [InlineData("NL02ABNA0123456789", "ABNANL2A")]
    [InlineData("NO8330001234567", "SPAVNOBB")]
    [InlineData("PL50860000020000000000093122", "POLUPLPR")]
    [InlineData("PL66114010100000123400005678", "BREXPLPWWA1")]
    [InlineData("PT50002700000001234567833", "BPIPPTPL")]
    [InlineData("RO66BACX0000001234567890", "BACXROBU")]
    [InlineData("RS35105008123123123173", "AIKBRS22")]
    [InlineData("SE7280000810340009783242", "SWEDSESS")]
    [InlineData("SI56192001234567892", "SZKBSI2X")]
    [InlineData("SK8975000000000012345671", "CEKOSKBX")]
    [InlineData("LI21088100002324013AA", "BLFLLI2X")]
    public void ReferenceAccountsResolveExpectedBankAndBic(string value, string expectedBic)
    {
        var iban = IbanSpecificationRegistry.Default.ParseIban(value);
        var specification = IbanSpecificationRegistry.Default.GetSpecification(iban.CountryCode.Value)!;
        foreach (var account in new AccountNumber[] { iban, iban.Bban })
        {
            Assert.Equal(expectedBic, account.FindBic(specification, BankRegistry.Default));
            Assert.Equal(expectedBic, account.GetBicCandidates(specification, BankRegistry.Default)[0]);
            Assert.Equal(expectedBic, account.FindBank(specification, BankRegistry.Default)!.Bic);
        }
    }

    /// <summary>Checks every compiled record and field against the independently captured imported snapshot hash.</summary>
    [Fact]
    public void BuiltInSnapshotPreservesEveryBankFieldAndDuplicate()
    {
        var snapshot = JsonSerializer.Serialize(BankRegistry.Default.Banks.ToArray(),
            new JsonSerializerOptions { WriteIndented = true }) + "\n";
        Assert.Equal("26d226b234641066b402f72d7bf76dcb366829573566fd54ecb6968eb3bfd66e",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot))));
        Assert.Same(BankRegistry.Default, BankRegistry.Default);
        var copy = new BankRegistry([]);
        Assert.Empty(copy.Banks);
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)BankRegistry.Default.Banks).Clear());
    }

    /// <summary>Checks every country's records, domestic-code indexes and current/legacy BIC indexes.</summary>
    /// <param name="country">The country represented by the source snapshot.</param>
    /// <param name="count">The independently captured expanded record count.</param>
    [Theory]
    [InlineData("AD", 6)]
    [InlineData("AE", 56)]
    [InlineData("AT", 890)]
    [InlineData("BA", 25)]
    [InlineData("BE", 816)]
    [InlineData("BG", 25)]
    [InlineData("CH", 1160)]
    [InlineData("CR", 24)]
    [InlineData("CY", 49)]
    [InlineData("CZ", 76)]
    [InlineData("DE", 4922)]
    [InlineData("DK", 6947)]
    [InlineData("EE", 21)]
    [InlineData("ES", 556)]
    [InlineData("FI", 675)]
    [InlineData("FR", 889)]
    [InlineData("GB", 2754)]
    [InlineData("GE", 26)]
    [InlineData("GR", 24)]
    [InlineData("HR", 24)]
    [InlineData("HU", 185)]
    [InlineData("IE", 273)]
    [InlineData("IL", 1)]
    [InlineData("IS", 4)]
    [InlineData("IT", 1066)]
    [InlineData("KZ", 49)]
    [InlineData("LI", 21)]
    [InlineData("LT", 288)]
    [InlineData("LU", 118)]
    [InlineData("LV", 31)]
    [InlineData("MC", 19)]
    [InlineData("MD", 21)]
    [InlineData("ME", 12)]
    [InlineData("MT", 46)]
    [InlineData("NL", 99)]
    [InlineData("NO", 2328)]
    [InlineData("PK", 2)]
    [InlineData("PL", 3182)]
    [InlineData("PT", 86)]
    [InlineData("RO", 101)]
    [InlineData("RS", 30)]
    [InlineData("SA", 129)]
    [InlineData("SE", 51)]
    [InlineData("SI", 933)]
    [InlineData("SK", 48)]
    [InlineData("TR", 52)]
    [InlineData("UA", 5002)]
    public void BuiltInCountryIndexesPreserveAllRecords(string country, int count)
    {
        var registry = BankRegistry.Default;
        var banks = registry.GetBanksByCountry(country);
        Assert.Equal(count, banks.Count);
        foreach (var group in banks.Where(bank => bank.BankCode.Length > 0).GroupBy(bank => bank.BankCode))
        {
            Assert.Equal(group, registry.GetBanksByCode(country, group.Key));
        }

        var bicIndex = new Dictionary<string, List<Bank>>(StringComparer.Ordinal);
        foreach (var bank in banks)
        {
            foreach (var bic in new[] { bank.Bic, bank.LegacyBic }.Where(bic => !string.IsNullOrEmpty(bic)).Distinct())
            {
                if (bic!.Substring(4, 2) != country)
                {
                    continue;
                }

                if (!bicIndex.TryGetValue(bic, out var records))
                {
                    bicIndex.Add(bic, records = []);
                }

                records.Add(bank);
            }
        }

        foreach (var pair in bicIndex)
        {
            Assert.Equal(pair.Value, registry.GetBanksByBic(pair.Key));
        }
    }
}
