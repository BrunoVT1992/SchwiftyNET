using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks generic IBAN parsing, including the pinned test_iban.py vectors from schwifty revision 20ea643e4c1c9f0adec4d5529977a47df13f3af1 (README: Iban, Parsing).</summary>
public sealed class IbanParsingTests
{
    private static readonly string[] Valid =
    [
        "AL47 2121 1009 0000 0002 3569 8741",
        "AD12 0001 2030 2003 5910 0100",
        "AT61 1904 3002 3457 3201",
        "AZ21 NABZ 0000 0000 1370 1000 1944",
        "BH67 BMAG 0000 1299 1234 56",
        "BE68 5390 0754 7034",
        "BA39 1290 0794 0102 8494",
        "BR97 0036 0305 0000 1000 9795 493P 1",
        "BR18 0000 0000 1414 5512 3924 100C 2",
        "BG80 BNBG 9661 1020 3456 78",
        "CR05 0152 0200 1026 2840 66",
        "HR12 1001 0051 8630 0016 0",
        "CY17 0020 0128 0000 0012 0052 7600",
        "CZ65 0800 0000 1920 0014 5399",
        "CZ94 5500 0000 0010 1103 8930",
        "DK50 0040 0440 1162 43",
        "FO62 6460 0001 6316 34",
        "GL89 6471 0001 0002 06",
        "DO28 BAGR 0000 0001 2124 5361 1324",
        "EE38 2200 2210 2014 5685",
        "FI21 1234 5600 0007 85",
        "FR14 2004 1010 0505 0001 3M02 606",
        "GE29 NB00 0000 0101 9049 17",
        "DE89 3704 0044 0532 0130 00",
        "GI75 NWBK 0000 0000 7099 453",
        "GR16 0110 1250 0000 0001 2300 695",
        "GT82 TRAJ 0102 0000 0012 1002 9690",
        "HU42 1177 3016 1111 1018 0000 0000",
        "IS14 0159 2600 7654 5510 7303 39",
        "IE29 AIBK 9311 5212 3456 78",
        "IL62 0108 0000 0009 9999 999",
        "IT60 X054 2811 1010 0000 0123 456",
        "JO94 CBJO 0010 0000 0000 0131 0003 02",
        "KZ86 125K ZT50 0410 0100",
        "XK05 1212 0123 4567 8906",
        "KW81 CBKU 0000 0000 0000 1234 5601 01",
        "LV80 BANK 0000 4351 9500 1",
        "LB62 0999 0000 0001 0019 0122 9114",
        "LI21 0881 0000 2324 013A A",
        "LT12 1000 0111 0100 1000",
        "LU28 0019 4006 4475 0000",
        "MK07 2501 2000 0058 984",
        "MT84 MALT 0110 0001 2345 MTLC AST0 01S",
        "MR13 0002 0001 0100 0012 3456 753",
        "MU17 BOMM 0101 1010 3030 0200 000M UR",
        "MD24 AG00 0225 1000 1310 4168",
        "MC58 1122 2000 0101 2345 6789 030",
        "ME25 5050 0001 2345 6789 51",
        "NL91 ABNA 0417 1643 00",
        "NO93 8601 1117 947",
        "PK36 SCBL 0000 0011 2345 6702",
        "PS92 PALS 0000 0000 0400 1234 5670 2",
        "PL61 1090 1014 0000 0712 1981 2874",
        "PT50 0002 0123 1234 5678 9015 4",
        "QA58 DOHB 0000 1234 5678 90AB CDEF G",
        "RO49 AAAA 1B31 0075 9384 0000",
        "LC55 HEMM 0001 0001 0012 0012 0002 3015",
        "SM86 U032 2509 8000 0000 0270 100",
        "ST68 0001 0001 0051 8453 1011 2",
        "SA03 8000 0000 6080 1016 7519",
        "RS35 2600 0560 1001 6113 79",
        "SN08 SN01 0015 2000 0485 0000 3035",
        "SC18 SSCB 1101 0000 0000 0000 1497 USD",
        "SK31 1200 0000 1987 4263 7541",
        "SI56 1910 0000 0123 438",
        "ES91 2100 0418 4502 0005 1332",
        "SE45 5000 0000 0583 9825 7466",
        "CH93 0076 2011 6238 5295 7",
        "TL38 0080 0123 4567 8910 157",
        "TN59 1000 6035 1835 9847 8831",
        "TR33 0006 1005 1978 6457 8413 26",
        "UA21 3996 2200 0002 6007 2335 6600 1",
        "AE07 0331 2345 6789 0123 456",
        "GB29 NWBK 6016 1331 9268 19",
        "VG96 VPVG 0000 0123 4567 8901",
        "BY13 NBRB 3600 9000 0000 2Z00 AB00",
        "SV62 CENR 0000 0000 0000 0070 0025",
        "FO62 6460 0001 6316 34",
        "GL89 6471 0001 0002 06",
        "IQ98 NBIQ 8501 2345 6789 012"
    ];

    private static readonly string[] Experimental =
    [
        "DZ58 0002 1000 0111 3000 0005 70",
        "AO06 0044 0000 6729 5030 1010 2",
        "BJ66 BJ06 1010 0100 1443 9000 0769",
        "BF42 BF08 4010 1300 4635 7400 0390",
        "CM21 1000 2000 3002 7797 6315 008",
        "CV64 0005 0000 0020 1082 1514 4",
        "CF42 2000 1000 0101 2006 9700 160",
        "TD89 6000 2000 0102 7109 1600 153",
        "KM46 0000 5000 0100 1090 4400 137",
        "CG39 3001 1000 1010 1345 1300 019",
        "GQ70 5000 2001 0037 1522 8190 196",
        "GA21 4002 1010 0320 0189 0020 126",
        "GW04 GW14 3001 0181 8006 3760 1",
        "HN54 PISA 0000 0000 0000 0012 3124",
        "IR71 0570 0299 7160 1460 6410 01",
        "CI93 CI00 8011 1301 1342 9120 0589",
        "MG46 0000 5030 0712 8942 1016 045",
        "ML13 ML01 6012 0102 6001 0066 8497",
        "MA64 0115 1900 0001 2050 0053 4921",
        "MZ59 0003 0108 0016 3671 0237 1",
        "NE58 NE03 8010 0100 1303 0500 0268",
        "SN08 SN01 0015 2000 0485 0000 3035",
        "TG53 TG00 9060 4310 3465 0040 0070",
        "YE15 CBYE 0001 0188 6123 4567 8912 34"
    ];

    private static readonly string[] Invalid =
    [
        "DE89 3704 0044 0532 0130",
        "DE89 3704 0044 0532 0130 0000",
        "GB96 BARC 2020 1530 0934 591",
        "XX89 3704 0044 0532 0130 00",
        "DE99 3704 0044 0532 0130 00",
        "DEAA 3704 0044 0532 0130 00",
        "GB2L ABBY 0901 2857 2017 07",
        "DE89 AA04 0044 0532 0130 00",
        "GB12 BARC 2020 1530 093A 59",
        "GB01 BARC 2071 4583 6083 87",
        "GB00 HLFX 1101 6111 4553 65",
        "GB94 BARC 2020 1530 0934 59"
    ];

    /// <summary>Checks every valid and experimental upstream parsing vector through generic and specification-aware APIs.</summary>
    [Fact]
    public void ParsesEveryValidAndExperimentalUpstreamVector()
    {
        var registry = IbanSpecificationRegistry.Default;
        Assert.Equal(80, Valid.Length);
        Assert.Equal(24, Experimental.Length);
        Assert.Equal(12, Invalid.Length);
        foreach (var value in Valid.Concat(Experimental))
        {
            var generic = Iban.Parse(value);
            Assert.True(Iban.TryParse(value, out var genericTry), value);
            Assert.Equal(generic, genericTry);
            Assert.Equal(value, generic.Formatted);

            var specification = registry.GetSpecification(generic.CountryCode.Value);
            Assert.NotNull(specification);
            var countryAware = Iban.Parse(value, specification);
            Assert.Equal(generic, countryAware);
            Assert.True(registry.TryParseIban(value, out var registryTry), value);
            Assert.Equal(countryAware, registryTry);
            Assert.Equal(countryAware, registry.ParseIban(value));
            Assert.Equal(countryAware.Bban,
                Bban.Parse(countryAware.CountryCode.Value, countryAware.Bban.Formatted, specification));
        }
    }

    /// <summary>Checks every invalid upstream parsing vector across generic, specified and registry entry points.</summary>
    [Fact]
    public void RejectsEveryInvalidUpstreamVector()
    {
        var registry = IbanSpecificationRegistry.Default;
        Assert.Equal(12, Invalid.Length);
        foreach (var value in Invalid)
        {
            var genericMayAccept = value is
                "GB96 BARC 2020 1530 0934 591" or
                "GB12 BARC 2020 1530 093A 59";
            if (Iban.TryParse(value, out var genericTry))
            {
                Assert.True(genericMayAccept, $"Unexpected generic acceptance: {value}");
                Assert.Equal(string.Concat(value.Where(character => !char.IsWhiteSpace(character))), genericTry!.Value);
            }
            else
            {
                Assert.False(genericMayAccept, $"Expected generic acceptance: {value}");
                Assert.Null(genericTry);
                Assert.Throws<IbanFormatException>(() => Iban.Parse(value));
            }

            var compact = string.Concat(value.Where(character => !char.IsWhiteSpace(character)));
            var country = compact.Length >= 2 ? compact[..2] : "";
            var specification = registry.GetSpecification(country);
            if (specification is null)
            {
                Assert.False(registry.TryParseIban(value, out var unknownTry), value);
                Assert.Null(unknownTry);
                Assert.Throws<IbanFormatException>(() => registry.ParseIban(value));
            }
            else
            {
                Assert.False(Iban.TryParse(value, specification, out var specifiedTry), value);
                Assert.Null(specifiedTry);
                Assert.False(registry.TryParseIban(value, out var registryTry), value);
                Assert.Null(registryTry);
                Assert.Throws<IbanFormatException>(() => Iban.Parse(value, specification));
                Assert.Throws<IbanFormatException>(() => registry.ParseIban(value));
            }
        }
    }

    /// <summary>Checks explicit dependency and country-mismatch errors for throwing parsing overloads.</summary>
    [Fact]
    public void ParsingPreservesExplicitNullAndMismatchContracts()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        const string valid = "DE89370400440532013000";
        const string malformed = "AT89370400440532013000";

        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!)).ParamName);
        Assert.Equal("value", Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!, specification)).ParamName);
        Assert.Equal("specification", Assert.Throws<ArgumentNullException>(() => Iban.Parse(valid, null!)).ParamName);
        Assert.Throws<IbanFormatException>(() => Iban.Parse(malformed, specification));
        Assert.Throws<IbanFormatException>(() => IbanSpecificationRegistry.Default.ParseIban(malformed));
        Assert.False(Iban.TryParse(null, specification, out var nullTry));
        Assert.Null(nullTry);
    }

    /// <summary>Checks that <c>Iban.Parse</c> normalizes its input and exposes the country, check digits, BBAN and formatted value.</summary>
    [Fact]
    public void ParseNormalizesAndExposesComponentsAndFormatting()
    {
        var iban = Iban.Parse("de89\u00a03704 0044 0532 0130 00");

        Assert.Equal(new CountryCode("DE"), iban.CountryCode);
        Assert.Equal("89", iban.ChecksumDigits);
        Assert.Equal("370400440532013000", iban.Bban.Value);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Equal("DE89370400440532013000", iban.ToString());
    }

    /// <summary>Checks that <c>Iban.Parse</c> throws for wrong check digits, an extra or invalid character and a value that is too short.</summary>
    /// <param name="value">The invalid IBAN.</param>
    [Theory]
    [InlineData("DE00 3704 0044 0532 0130 00")]
    [InlineData("DE89 3704 0044 0532 0130 01")]
    [InlineData("DE89 3704 0044 0532 0130 000")]
    [InlineData("DE89 3704 0044 0532 0130 0!")]
    [InlineData("DE89")]
    public void ParseThrowsForInvalidIban(string value)
    {
        Assert.Throws<IbanFormatException>(() => Iban.Parse(value));
    }

    /// <summary>Checks that <c>Iban.TryParse</c> returns false and a null result for null or invalid input, and true for a valid IBAN.</summary>
    [Fact]
    public void TryParseReturnsFalseForInvalidOrNullInput()
    {
        Assert.False(Iban.TryParse(null, out var nullIban));
        Assert.Null(nullIban);
        Assert.False(Iban.TryParse("DE00 3704 0044 0532 0130 00", out var invalidIban));
        Assert.Null(invalidIban);
        Assert.True(Iban.TryParse("DE89 3704 0044 0532 0130 00", out var validIban));
        Assert.NotNull(validIban);
    }

    /// <summary>Checks that <c>Iban.Parse</c> throws <see cref="ArgumentNullException"/> for null input.</summary>
    [Fact]
    public void ParseThrowsArgumentNullForNull()
    {
        Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!));
    }

    /// <summary>Checks that generic IBAN parsing reports each reason with its own message.</summary>
    /// <param name="value">The invalid IBAN.</param>
    /// <param name="message">The expected start of the exception message.</param>
    [Theory]
    [InlineData("DE8", "Invalid IBAN length 3; an IBAN has 15 to 34 characters.")]
    [InlineData("DE89370400440", "Invalid IBAN length 13; an IBAN has 15 to 34 characters.")]
    [InlineData("DE8937040044053201300012345678901234", "Invalid IBAN length 36; an IBAN has 15 to 34 characters.")]
    [InlineData("D189370400440532013000", "Invalid IBAN country code; the first two characters must be ASCII letters.")]
    [InlineData("DEA9370400440532013000", "Invalid IBAN check digits; the third and fourth characters must be ASCII digits.")]
    [InlineData("DE89370400440532013-00", "Invalid IBAN characters; the BBAN may only contain ASCII letters and digits.")]
    [InlineData("DE99370400440532013000", "Invalid IBAN check digits 99.")]
    public void ParseReportsTheReasonInTheMessage(string value, string message)
    {
        Assert.Equal(message, Assert.Throws<IbanFormatException>(() => Iban.Parse(value)).Message);
    }

    /// <summary>
    /// Checks that layout-checked parsing reports the country, length and BBAN format before the check digits,
    /// like schwifty, so an unknown country is not reported as invalid check digits.
    /// </summary>
    [Fact]
    public void LayoutCheckedParsingReportsTheCountryBeforeTheCheckDigits()
    {
        var registry = IbanSpecificationRegistry.Default;
        var french = registry.GetSpecification("FR")!;

        Assert.Equal("Unknown IBAN country code DX.",
            Assert.Throws<IbanFormatException>(() => registry.ParseIban("DX89 3704 0044 0532 0130 00")).Message);
        Assert.Equal("Invalid IBAN length 21 for DE; expected 22.",
            Assert.Throws<IbanFormatException>(() => registry.ParseIban("DE99370400440532013000"[..21])).Message);
        Assert.Equal("IBAN does not match the BBAN format 8!n10!n of DE.",
            Assert.Throws<IbanFormatException>(() => registry.ParseIban("DE99A70400440532013000")).Message);
        Assert.Equal("Invalid IBAN check digits 99.",
            Assert.Throws<IbanFormatException>(() => registry.ParseIban("DE99370400440532013000")).Message);
        Assert.Equal("IBAN country code DE does not match the FR specification.",
            Assert.Throws<IbanFormatException>(() => Iban.Parse("DE99370400440532013000", french)).Message);
        Assert.Equal("IBAN country code DE does not match the FR specification.",
            Assert.Throws<IbanFormatException>(() => Iban.Parse("DE89370400440532013000").Validate(french)).Message);
        Assert.False(registry.TryParseIban("DX89370400440532013000", out _));
    }

    /// <summary>Checks, for every built-in layout, that <c>Numeric</c> is the ISO 7064 number of the IBAN, whose remainder modulo 97 is 1.</summary>
    [Fact]
    public void NumericIsTheIso7064NumberForEveryLayout()
    {
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var iban = Iban.FromBban(fixture.CountryCode, new Bban(fixture.CountryCode, fixture.ValidBban));

            Assert.Equal(1, (int)(iban.Numeric % 97));
            Assert.Equal(Tools.NationalChecksumPrimitives.Numerify(iban.Bban.Value + iban.Value[..4]), iban.Numeric);
        }

        Assert.Equal(System.Numerics.BigInteger.Parse("370400440532013000131489"), Iban.Parse("DE89370400440532013000").Numeric);
    }
}
