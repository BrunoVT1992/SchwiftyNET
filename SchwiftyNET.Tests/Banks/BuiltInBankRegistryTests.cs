using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace SchwiftyNET.Tests.Banks;

/// <summary>Checks the built-in bank snapshot against the pinned source data and upstream IBAN-to-BIC vectors (README: Built-in registries).</summary>
public sealed class BuiltInBankRegistryTests
{
    /// <summary>Checks built-in country enumeration, uniqueness and agreement with every bank record.</summary>
    [Fact]
    public void BuiltInCountryEnumerationCoversEveryBankRecord()
    {
        var registry = BankRegistry.Default;
        var countrySet = registry.Countries.Select(country => country.Value).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(47, registry.Countries.Count);
        Assert.Equal(registry.Countries.Count, countrySet.Count);
        Assert.All(registry.Countries, country => Assert.NotEmpty(registry.GetBanksByCountry(country.Value)));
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
            Assert.Equal(expectedBic, account.FindBic(specification, BankRegistry.Default)?.Value);
            Assert.Equal(expectedBic, account.GetBicCandidates(specification, BankRegistry.Default)[0].Value);
            Assert.Equal(expectedBic, account.FindBank(specification, BankRegistry.Default)!.Bic);
        }
    }

    /// <summary>Checks supplied IBAN examples against their expected BIC outputs.</summary>
    /// <param name="value">The IBAN to resolve.</param>
    /// <param name="expectedBic">The BIC associated with the IBAN.</param>
    [Theory]
    [InlineData("BE63523080842808", "TRIOBEBB")]
    [InlineData("BE31000000005555", "GEBABEBB")]
    [InlineData("NL33ABNA0497164833", "ABNANL2A")]
    [InlineData("DE09370205000003287300", "BFSWDE33XXX")]
    [InlineData("GB33CITI18500818797250", "CITIGB2L")]
    [InlineData("GB12CITI18500818796270", "CITIGB2L")]
    [InlineData("BG32UBBS81551065034919", "UBBSBGSF")]
    [InlineData("ES4414910001262045620719", "TRIOESMMXXX")]
    [InlineData("AT152011182453640304", "GIBAATWWXXX")]
    [InlineData("AT396000000006000839", "BAWAATWW")]
    [InlineData("IT03Y0306909606100000146060", "BCITITMM")]
    [InlineData("FR7630004028370001057425794", "BNPAFRPPXXX")]
    [InlineData("LU830019100200506000", "BCEELULL")]
    [InlineData("LU750030156978660000", "BGLLLULL")]
    [InlineData("LU770029101467300000", "BILLLULL")]
    [InlineData("LU091111070600810000", "CCPLLULL")]
    [InlineData("LU790090000000900001", "CCRALULL")]
    [InlineData("CZ9407100000350000623101", "CNBACZPP")]
    [InlineData("CZ4007100100300000623101", "CNBACZPP")]
    [InlineData("CZ3507100037110000623101", "CNBACZPP")]
    [InlineData("CZ8507100037540000623101", "CNBACZPP")]
    [InlineData("DE89370400440532013000", "COBADEFFXXX")]
    [InlineData("DE07100500006603032331", "BELADEBEXXX")]
    [InlineData("DE40100101780123456789", "REVODEB2XXX")]
    [InlineData("AT551200051644156601", "BKAUATWWXXX")]
    [InlineData("BE32123456789002", "CTBKBEBXXXX")]
    [InlineData("ES0215761212141010296874", "BUNQESM2XXX")]
    [InlineData("FI2112345600000785", "NDEAFIHHXXX")]
    [InlineData("GB79ABBY09012603367219", "ABBYGB2LXXX")]
    [InlineData("GR2511600000000000001234567", "PRCBGRAAXXX")]
    [InlineData("HR1210010051863000160", "NBHRHR2XXXX")]
    [InlineData("HU42117730161111101800000000", "OTPVHUHBXXX")]
    [InlineData("IE29AIBK93115212345678", "AIBKIE2DXXX")]
    [InlineData("LT591010000123456789", "LIABLT2XXXX")]
    [InlineData("LU951111234567890000", "CCPLLULLXXX")]
    [InlineData("MC2412739000710075018000P14", "CFMOMCMXXXX")]
    [InlineData("NL91ABNA0417164300", "ABNANL2AXXX")]
    [InlineData("NO5015032080119", "DNBANOKKXXX")]
    [InlineData("PL34103011200000000123456789", "CITIPLPXXXX")]
    [InlineData("SI56191000000123438", "SZKBSI2XXXX")]
    [InlineData("SK1811000000002629752727", "TATRSKBXXXX")]
    [InlineData("AT781400039828399259", "BAWAATWWXXX")]
    [InlineData("BE16897275256574", "VDSPBE91")]
    [InlineData("DE51500105179975341634", "INGDDEFFXXX")]
    [InlineData("NL52ABNA9565235778", "ABNANL2A")]
    [InlineData("ES9121000418450200051332", "CAIXESBB")]
    [InlineData("FR1420041010050500013M02606", "PSSTFRPPXXX")]
    [InlineData("DE43100500000920018963", "BELADEBEXXX")]
    [InlineData("DE30701500001000506517", "SSKMDEMMXXX")]
    [InlineData("DE98370501980015002223", "COLSDE33XXX")]
    [InlineData("DE89500502010000180802", "HELADEF1822")]
    [InlineData("DE36320500000000047803", "SPKRDE33XXX")]
    [InlineData("DE95500500005000002096", "HELADEFFXXX")]
    [InlineData("DE15300500000000060624", "WELADEDDXXX")]
    [InlineData("DE92370601930002130041", "GENODED1PAX")]
    [InlineData("DE68371600870018128012", "GENODED1CGN")]
    [InlineData("DE95380601865000500013", "GENODED1BRS")]
    [InlineData("DE61390601801221864014", "GENODED1AAC")]
    [InlineData("DE22430609672222200000", "GENODEM1GLS")]
    [InlineData("DE76265900251000700800", "GENODEF1OSV")]
    [InlineData("DE21350601900000055111", "GENODED1DKD")]
    [InlineData("DE23320603620000004444", "GENODED1HTK")]
    [InlineData("DE69250501800000017095", "SPKHDE2HXXX")]
    [InlineData("DE02512108000260123456", "SOGEDEFFXXX")]
    [InlineData("DE41300107000000123456", "BOTKDEDXXXX")]
    [InlineData("DE46280200501234567490", "OLBODEH2XXX")]
    [InlineData("DE96500604000000011404", "GENODEFFXXX")]
    [InlineData("DE51680501010002282022", "FRSPDE66XXX")]
    [InlineData("DE63201333001234567800", "SCFBDE33XXX")]
    public void AccountExamplesResolveExpectedBic(string value, string expectedBic)
    {
        var specifications = IbanSpecificationRegistry.Default;
        var iban = specifications.ParseIban(value);
        var specification = specifications.GetSpecification(iban.CountryCode.Value)!;
        var canonicalBic = Bic.Parse(expectedBic).CanonicalValue;

        foreach (var account in new AccountNumber[] { iban, iban.Bban })
        {
            var candidates = account.GetBicCandidates(specification, BankRegistry.Default);
            Assert.NotEmpty(candidates);
            Assert.Equal(canonicalBic, account.FindBic(specification, BankRegistry.Default)?.Value);
            Assert.Equal(canonicalBic, candidates[0].Value);
        }
    }

    /// <summary>Checks every compiled record and field against the independently captured imported snapshot hash using its CRLF JSON formatting on every platform.</summary>
    [Fact]
    public void BuiltInSnapshotPreservesEveryBankFieldAndDuplicate()
    {
        var snapshot = JsonSerializer.Serialize(BankRegistry.Default.Banks.ToArray(),
            new JsonSerializerOptions { WriteIndented = true })
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\n", "\r\n", StringComparison.Ordinal) + "\n";
        Assert.Equal("26d226b234641066b402f72d7bf76dcb366829573566fd54ecb6968eb3bfd66e",
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot))).ToLowerInvariant());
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
