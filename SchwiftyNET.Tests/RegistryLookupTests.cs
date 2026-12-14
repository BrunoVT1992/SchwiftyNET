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

    /// <summary>Checks synthetic IBANs and their supported BIC mappings; null expectations identify source conflicts tested for parsing only.</summary>
    /// <param name="value">The synthetic IBAN to resolve.</param>
    /// <param name="expectedBic">The expected BIC for the IBAN.</param>
    [Theory]
    [InlineData("BE34523451032190", "TRIOBEBB")]
    [InlineData("NL84ABNA6395922386", "ABNANL2A")]
    [InlineData("DE96370205008425590385", "BFSWDE33XXX")]
    [InlineData("GB16CITI18500851208554", "CITIGB2L")]
    [InlineData("CH4200240634931594494", null)]
    [InlineData("BG27UBBS81551065962717", "UBBSBGSF")]
    [InlineData("ES4314910001263044622476", "TRIOESMMXXX")]
    [InlineData("AT066000099949445966", "BAWAATWW")]
    [InlineData("IT65Y0306909606554628233802", "BCITITMM")]
    [InlineData("FR2330004028373883733326754", "BNPAFRPPXXX")]
    [InlineData("LU910098843780979061", "CCRALULL")]
    [InlineData("CZ3307100000350781255852", "CNBACZPP")]
    [InlineData("BE36523987557681", "TRIOBEBB")]
    [InlineData("NL32ABNA0143985426", "ABNANL2A")]
    [InlineData("DE89370205004147879259", "BFSWDE33XXX")]
    [InlineData("GB84CITI18500815136134", "CITIGB2L")]
    [InlineData("CH2500240491754544301", null)]
    [InlineData("BG55UBBS81551065551806", "UBBSBGSF")]
    [InlineData("ES3914910001269943273509", "TRIOESMMXXX")]
    [InlineData("AT832011101090493040", "GIBAATWWXXX")]
    [InlineData("IT29Y0306909606403578401275", "BCITITMM")]
    [InlineData("FR3830004028371119762337906", "BNPAFRPPXXX")]
    [InlineData("LU951112352176278605", "CCPLLULL")]
    [InlineData("CZ1307100037544719010238", "CNBACZPP")]
    [InlineData("BE96523209687605", "TRIOBEBB")]
    [InlineData("NL02ABNA5203522650", "ABNANL2A")]
    [InlineData("DE76370205001529129171", "BFSWDE33XXX")]
    [InlineData("GB05CITI18500851694528", "CITIGB2L")]
    [InlineData("CH1400240139086016462", null)]
    [InlineData("BG33UBBS81551065928271", "UBBSBGSF")]
    [InlineData("ES9014910001262698517967", "TRIOESMMXXX")]
    [InlineData("AT072011159347615283", "GIBAATWWXXX")]
    [InlineData("IT14Y0306909606210425133557", "BCITITMM")]
    [InlineData("FR5430004028373060329475375", "BNPAFRPPXXX")]
    [InlineData("LU190029330316815024", "BILLLULL")]
    [InlineData("CZ2107100000359421047717", "CNBACZPP")]
    [InlineData("BE22523989503947", "TRIOBEBB")]
    [InlineData("NL96ABNA8523355561", "ABNANL2A")]
    [InlineData("DE54370205004545031839", "BFSWDE33XXX")]
    [InlineData("GB23CITI18500853715878", "CITIGB2L")]
    [InlineData("CH3200240847341184516", null)]
    [InlineData("BG32UBBS81551065423889", "UBBSBGSF")]
    [InlineData("ES6614910001265666993103", "TRIOESMMXXX")]
    [InlineData("AT296000049894208565", "BAWAATWW")]
    [InlineData("IT65Y0306909606712649210306", "BCITITMM")]
    [InlineData("FR2230004028376787600201751", "BNPAFRPPXXX")]
    [InlineData("LU230098721446338507", "CCRALULL")]
    [InlineData("CZ4607100037542706229962", "CNBACZPP")]
    [InlineData("BE40523410386463", "TRIOBEBB")]
    [InlineData("NL63ABNA8738337061", "ABNANL2A")]
    [InlineData("DE71370205003669255684", "BFSWDE33XXX")]
    [InlineData("GB75CITI18500894927235", "CITIGB2L")]
    [InlineData("CH7400240400973217687", null)]
    [InlineData("BG64UBBS81551065629826", "UBBSBGSF")]
    [InlineData("ES5714910001260149741614", "TRIOESMMXXX")]
    [InlineData("AT796000089175614882", "BAWAATWW")]
    [InlineData("IT78Y0306909606533262133778", "BCITITMM")]
    [InlineData("FR1930004028378993781641640", "BNPAFRPPXXX")]
    [InlineData("LU681116784728474145", "CCPLLULL")]
    [InlineData("CZ9807100037116575821481", "CNBACZPP")]
    [InlineData("BE13523750398139", "TRIOBEBB")]
    [InlineData("NL42ABNA2865887502", "ABNANL2A")]
    [InlineData("DE82370205000463843053", "BFSWDE33XXX")]
    [InlineData("GB36CITI18500878502539", "CITIGB2L")]
    [InlineData("CH7400240983716885938", null)]
    [InlineData("BG30UBBS81551065676416", "UBBSBGSF")]
    [InlineData("ES2714910001267249218908", "TRIOESMMXXX")]
    [InlineData("AT312011172094927566", "GIBAATWWXXX")]
    [InlineData("IT84Y0306909606984945190590", "BCITITMM")]
    [InlineData("FR7530004028375639812472046", "BNPAFRPPXXX")]
    [InlineData("LU240097906925300207", "CCRALULL")]
    [InlineData("CZ3107100000359905602695", "CNBACZPP")]
    [InlineData("BE46000238439336", "GEBABEBB")]
    [InlineData("NL22ABNA2270627768", "ABNANL2A")]
    [InlineData("DE06370205004462483084", "BFSWDE33XXX")]
    [InlineData("GB70CITI18500858651653", "CITIGB2L")]
    [InlineData("CH9200240413674609696", null)]
    [InlineData("BG43UBBS81551065522049", "UBBSBGSF")]
    [InlineData("ES0914910001268859409920", "TRIOESMMXXX")]
    [InlineData("AT132011177359211786", "GIBAATWWXXX")]
    [InlineData("IT57Y0306909606930265316905", "BCITITMM")]
    [InlineData("FR5030004028377142944088418", "BNPAFRPPXXX")]
    [InlineData("LU490023488303741475", "BILLLULL")]
    [InlineData("CZ6507100100307845739569", "CNBACZPP")]
    [InlineData("BE19000448286712", null)]
    [InlineData("NL18ABNA4590411067", "ABNANL2A")]
    [InlineData("DE06370205008908554132", "BFSWDE33XXX")]
    [InlineData("GB17CITI18500897015137", "CITIGB2L")]
    [InlineData("CH8000240176022130010", null)]
    [InlineData("BG65UBBS81551065821383", "UBBSBGSF")]
    [InlineData("ES0814910001266672102521", "TRIOESMMXXX")]
    [InlineData("AT592011148267703211", "GIBAATWWXXX")]
    [InlineData("IT63Y0306909606242191970456", "BCITITMM")]
    [InlineData("FR1030004028375229234922481", "BNPAFRPPXXX")]
    [InlineData("LU201116284559699108", "CCPLLULL")]
    [InlineData("CZ2407100100307822133514", "CNBACZPP")]
    [InlineData("BE77000601792242", null)]
    [InlineData("NL57ABNA6993849496", "ABNANL2A")]
    [InlineData("DE71370205005698246588", "BFSWDE33XXX")]
    [InlineData("GB18CITI18500823764502", "CITIGB2L")]
    [InlineData("CH3600240087111334058", null)]
    [InlineData("BG66UBBS81551065152841", "UBBSBGSF")]
    [InlineData("ES6614910001262553845227", "TRIOESMMXXX")]
    [InlineData("AT126000017248340697", "BAWAATWW")]
    [InlineData("IT08Y0306909606204522376078", "BCITITMM")]
    [InlineData("FR0630004028371296762221011", "BNPAFRPPXXX")]
    [InlineData("LU100097164692978968", "CCRALULL")]
    [InlineData("CZ8407100000352227872000", "CNBACZPP")]
    [InlineData("BE75000029202151", "GEBABEBB")]
    [InlineData("NL11ABNA8386237988", "ABNANL2A")]
    [InlineData("DE63370205003891514450", "BFSWDE33XXX")]
    [InlineData("GB92CITI18500893464072", "CITIGB2L")]
    [InlineData("CH0300240602126608028", null)]
    [InlineData("BG90UBBS81551065616748", "UBBSBGSF")]
    [InlineData("ES8114910001260932219909", "TRIOESMMXXX")]
    [InlineData("AT896000001369566575", "BAWAATWW")]
    [InlineData("IT41Y0306909606860054148730", "BCITITMM")]
    [InlineData("FR7630004028374595454104552", "BNPAFRPPXXX")]
    [InlineData("LU900027498273812011", "BILLLULL")]
    [InlineData("CZ0607100000357703495371", "CNBACZPP")]
    [InlineData("BE68000484120734", null)]
    [InlineData("NL96ABNA1860347088", "ABNANL2A")]
    [InlineData("DE28370205005722934638", "BFSWDE33XXX")]
    [InlineData("GB10CITI18500851035226", "CITIGB2L")]
    [InlineData("CH8600240778628470984", null)]
    [InlineData("BG54UBBS81551065912761", "UBBSBGSF")]
    [InlineData("ES9714910001269823789999", "TRIOESMMXXX")]
    [InlineData("AT762011123025125670", "GIBAATWWXXX")]
    [InlineData("IT75Y0306909606463756799740", "BCITITMM")]
    [InlineData("FR6130004028379717557646857", "BNPAFRPPXXX")]
    [InlineData("LU391111265616793183", "CCPLLULL")]
    [InlineData("CZ7607100100304877737833", "CNBACZPP")]
    [InlineData("BE35000848162037", "GEBABEBB")]
    [InlineData("NL89ABNA6516615225", "ABNANL2A")]
    [InlineData("DE34370205003943865290", "BFSWDE33XXX")]
    [InlineData("GB38CITI18500876204282", "CITIGB2L")]
    [InlineData("CH0800240707471582734", null)]
    [InlineData("BG44UBBS81551065809054", "UBBSBGSF")]
    [InlineData("ES3314910001267661720612", "TRIOESMMXXX")]
    [InlineData("AT142011176151064740", "GIBAATWWXXX")]
    [InlineData("IT25Y0306909606194647211911", "BCITITMM")]
    [InlineData("FR9630004028375421713395132", "BNPAFRPPXXX")]
    [InlineData("LU510099664775092970", "CCRALULL")]
    [InlineData("CZ8407100037543509065395", "CNBACZPP")]
    [InlineData("BE68523087140734", "TRIOBEBB")]
    [InlineData("NL28ABNA0431207542", "ABNANL2A")]
    [InlineData("DE66370205005545669655", "BFSWDE33XXX")]
    [InlineData("GB11CITI18500887437368", "CITIGB2L")]
    [InlineData("CH8300240796760816644", null)]
    [InlineData("BG45UBBS81551065379811", "UBBSBGSF")]
    [InlineData("ES3314910001262386766037", "TRIOESMMXXX")]
    [InlineData("AT582011112196869136", "GIBAATWWXXX")]
    [InlineData("IT02Y0306909606188321271674", "BCITITMM")]
    [InlineData("FR1130004028373033534811808", "BNPAFRPPXXX")]
    [InlineData("LU430010994347201399", "BCEELULL")]
    [InlineData("CZ2807100000356925299768", "CNBACZPP")]
    [InlineData("BE22000842226647", "GEBABEBB")]
    [InlineData("NL93ABNA8358369867", "ABNANL2A")]
    [InlineData("DE12370205003630057688", "BFSWDE33XXX")]
    [InlineData("GB63CITI18500861479232", "CITIGB2L")]
    [InlineData("CH4300240466000783532", null)]
    [InlineData("BG42UBBS81551065055109", "UBBSBGSF")]
    [InlineData("ES1114910001267358795828", "TRIOESMMXXX")]
    [InlineData("AT282011136383324297", "GIBAATWWXXX")]
    [InlineData("IT82Y0306909606709151228883", "BCITITMM")]
    [InlineData("FR7430004028372042282686369", "BNPAFRPPXXX")]
    [InlineData("LU281113422502871822", "CCPLLULL")]
    [InlineData("CZ7707100037544128789015", "CNBACZPP")]
    [InlineData("BE84523641769859", "TRIOBEBB")]
    [InlineData("NL17ABNA7382019675", "ABNANL2A")]
    [InlineData("DE23370205002938875842", "BFSWDE33XXX")]
    [InlineData("GB66CITI18500848853464", "CITIGB2L")]
    [InlineData("CH4100240509443072327", null)]
    [InlineData("BG34UBBS81551065827858", "UBBSBGSF")]
    [InlineData("ES8614910001266376557637", "TRIOESMMXXX")]
    [InlineData("AT506000097199411851", "BAWAATWW")]
    [InlineData("IT76Y0306909606509949546373", "BCITITMM")]
    [InlineData("FR4330004028370118787103552", "BNPAFRPPXXX")]
    [InlineData("LU310093098268420861", "CCRALULL")]
    [InlineData("CZ9407100037116821619941", "CNBACZPP")]
    [InlineData("BE94523662426314", "TRIOBEBB")]
    [InlineData("NL43ABNA1882139674", "ABNANL2A")]
    [InlineData("DE85370205003339373564", "BFSWDE33XXX")]
    [InlineData("GB22CITI18500812339091", "CITIGB2L")]
    [InlineData("CH1100240896632352493", null)]
    [InlineData("BG72UBBS81551065457410", "UBBSBGSF")]
    [InlineData("ES7514910001261492557104", "TRIOESMMXXX")]
    [InlineData("AT722011199557827564", "GIBAATWWXXX")]
    [InlineData("IT62Y0306909606317291953584", "BCITITMM")]
    [InlineData("FR4930004028370606981612689", "BNPAFRPPXXX")]
    [InlineData("LU740032913597513323", "BGLLLULL")]
    [InlineData("CZ2907100100301573147044", "CNBACZPP")]
    [InlineData("BE44000838540445", "GEBABEBB")]
    [InlineData("NL68ABNA0713885386", "ABNANL2A")]
    [InlineData("DE09370205007808303642", "BFSWDE33XXX")]
    [InlineData("GB36CITI18500849471700", "CITIGB2L")]
    [InlineData("CH9200240589914988530", null)]
    [InlineData("BG82UBBS81551065002688", "UBBSBGSF")]
    [InlineData("ES5814910001268249292133", "TRIOESMMXXX")]
    [InlineData("AT952011157894950526", "GIBAATWWXXX")]
    [InlineData("IT10Y0306909606137744523355", "BCITITMM")]
    [InlineData("FR8330004028376506250957439", "BNPAFRPPXXX")]
    [InlineData("LU660015832835720650", "BCEELULL")]
    [InlineData("CZ8507100037116509259248", "CNBACZPP")]
    [InlineData("BE60523013618370", "TRIOBEBB")]
    [InlineData("NL31ABNA6350576810", "ABNANL2A")]
    [InlineData("DE68370205007692032269", "BFSWDE33XXX")]
    [InlineData("GB41CITI18500844937636", "CITIGB2L")]
    [InlineData("CH3200240192449846786", null)]
    [InlineData("BG80UBBS81551065498782", "UBBSBGSF")]
    [InlineData("ES0314910001261699276943", "TRIOESMMXXX")]
    [InlineData("AT262011101156810735", "GIBAATWWXXX")]
    [InlineData("IT11Y0306909606450179549193", "BCITITMM")]
    [InlineData("FR3930004028377988922055596", "BNPAFRPPXXX")]
    [InlineData("LU431112903078145016", "CCPLLULL")]
    [InlineData("CZ0607100000352827615674", "CNBACZPP")]
    [InlineData("BE15000902093330", null)]
    [InlineData("NL93ABNA2291225022", "ABNANL2A")]
    [InlineData("DE31370205009379432228", "BFSWDE33XXX")]
    [InlineData("GB60CITI18500876956994", "CITIGB2L")]
    [InlineData("CH4300240174635571451", null)]
    [InlineData("BG55UBBS81551065626884", "UBBSBGSF")]
    [InlineData("ES5714910001267782312714", "TRIOESMMXXX")]
    [InlineData("AT396000053202697383", "BAWAATWW")]
    [InlineData("IT82Y0306909606958904366150", "BCITITMM")]
    [InlineData("FR3930004028375436790921249", "BNPAFRPPXXX")]
    [InlineData("LU350010308033153611", "BCEELULL")]
    [InlineData("CZ9807100037112503332353", "CNBACZPP")]
    [InlineData("BE13523786976839", "TRIOBEBB")]
    [InlineData("NL66ABNA5720722297", "ABNANL2A")]
    [InlineData("DE79370205005056074725", "BFSWDE33XXX")]
    [InlineData("GB41CITI18500818923012", "CITIGB2L")]
    [InlineData("CH4300240269633649852", null)]
    [InlineData("BG54UBBS81551065744563", "UBBSBGSF")]
    [InlineData("ES3114910001267309272797", "TRIOESMMXXX")]
    [InlineData("AT906000010173335057", "BAWAATWW")]
    [InlineData("IT50Y0306909606678290654433", "BCITITMM")]
    [InlineData("FR0330004028377745479490463", "BNPAFRPPXXX")]
    [InlineData("LU560039709871571714", "BGLLLULL")]
    [InlineData("CZ9307100037543438846642", "CNBACZPP")]
    [InlineData("BE06000612974322", "GEBABEBB")]
    [InlineData("NL45ABNA4190162779", "ABNANL2A")]
    [InlineData("DE66370205008303154421", "BFSWDE33XXX")]
    [InlineData("GB10CITI18500836390069", "CITIGB2L")]
    [InlineData("CH5600240169122565450", null)]
    [InlineData("BG47UBBS81551065708314", "UBBSBGSF")]
    [InlineData("ES5914910001265157011170", "TRIOESMMXXX")]
    [InlineData("AT542011191729961838", "GIBAATWWXXX")]
    [InlineData("IT32Y0306909606209377236995", "BCITITMM")]
    [InlineData("FR4630004028374226093595507", "BNPAFRPPXXX")]
    public void SyntheticAccountExamplesResolveExpectedBic(string value, string? expectedBic)
    {
        var specificationRegistry = IbanSpecificationRegistry.Default;
        var iban = specificationRegistry.ParseIban(value);
        if (expectedBic is null)
        {
            return;
        }

        var specification = specificationRegistry.GetSpecification(iban.CountryCode.Value)!;
        var canonicalBic = Bic.Parse(expectedBic).CanonicalValue;

        foreach (var account in new AccountNumber[] { iban, iban.Bban })
        {
            var candidates = account.GetBicCandidates(specification);
            Assert.NotEmpty(candidates);
            Assert.Equal(canonicalBic, account.FindBic(specification));
            Assert.Equal(canonicalBic, candidates[0]);
        }
    }

    /// <summary>Checks countries with built-in BIC data that have no independent IBAN/BIC vector.</summary>
    /// <param name="countryCode">The country whose built-in bank mapping is exercised.</param>
    [Theory]
    [InlineData("DK")]
    [InlineData("GE")]
    [InlineData("IL")]
    [InlineData("ME")]
    [InlineData("MT")]
    [InlineData("PK")]
    [InlineData("TR")]
    [InlineData("UA")]
    public void RemainingBuiltInBicCountriesResolveSyntheticIbans(string countryCode)
    {
        var specifications = IbanSpecificationRegistry.Default;
        var specification = specifications.GetSpecification(countryCode);
        Assert.NotNull(specification);

        var banks = BankRegistry.Default;
        (Iban Iban, Bank Bank)? example = null;
        foreach (var bank in banks.GetBanksByCountry(countryCode))
        {
            var rankedBank = banks.FindBank(countryCode, bank.BankCode);
            if (string.IsNullOrEmpty(rankedBank?.Bic))
            {
                continue;
            }

            var candidate = CreateIbanForBank(bank, specification!);
            if (candidate is null)
            {
                continue;
            }

            var lookupKey = string.Concat(specification!.BicLookupComponents
                .Select(component => candidate.GetComponent(specification, component)));
            if (string.Equals(lookupKey, rankedBank.BankCode, StringComparison.Ordinal))
            {
                example = (candidate, rankedBank);
                break;
            }
        }

        Assert.True(example.HasValue, $"No format-valid BIC-backed bank code was found for {countryCode}.");
        if (!example.HasValue)
        {
            return;
        }

        var parsed = specifications.ParseIban(example.Value.Iban.Value);
        var expectedBic = Bic.Parse(example.Value.Bank.Bic!).CanonicalValue;
        foreach (var account in new AccountNumber[] { parsed, parsed.Bban })
        {
            var candidates = account.GetBicCandidates(specification!);
            Assert.NotEmpty(candidates);
            Assert.Equal(expectedBic, account.FindBic(specification!));
            Assert.Equal(expectedBic, candidates[0]);
        }
    }

    [Fact]
    public void SaudiIbanHasNoResolvableBicBecauseBuiltInBankCodesAreEmpty()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("SA")!;
        var bban = new Bban("SA", "11" + new string('0', 18));
        var iban = Iban.FromBban(bban, specification);
        var banks = BankRegistry.Default.GetBanksByCountry("SA");

        Assert.NotEmpty(banks);
        Assert.All(banks, bank => Assert.Empty(bank.BankCode));
        Assert.Null(iban.FindBic(specification));
        Assert.Empty(iban.GetBicCandidates(specification));
    }

    private static Iban? CreateIbanForBank(Bank bank, IbanSpecification specification)
    {
        var bban = Enumerable.Repeat('0', specification.BbanLength).ToArray();
        var remainingBankCode = bank.BankCode;
        foreach (var component in specification.BicLookupComponents)
        {
            if (!specification.Positions.TryGetValue(component, out var range)
                || range.IsEmpty
                || remainingBankCode.Length < range.Length)
            {
                return null;
            }

            var componentValue = remainingBankCode[..range.Length];
            if (componentValue.Any(character => !char.IsAsciiLetterOrDigit(character)))
            {
                return null;
            }

            componentValue.CopyTo(0, bban, range.Start, range.Length);
            remainingBankCode = remainingBankCode[range.Length..];
        }

        if (remainingBankCode.Length != 0)
        {
            return null;
        }

        try
        {
            return Iban.FromBban(new Bban(bank.CountryCode.Value, new string(bban)), specification);
        }
        catch (BbanFormatException)
        {
            return null;
        }
        catch (IbanFormatException)
        {
            return null;
        }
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
