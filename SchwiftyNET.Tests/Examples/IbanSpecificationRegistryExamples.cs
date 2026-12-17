using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "IbanSpecificationRegistry".</summary>
public sealed class IbanSpecificationRegistryExamples
{
    private const string GermanIban = "DE89370400440532013000";
    private static readonly IbanSpecificationRegistry Registry = IbanSpecificationRegistry.Default;

    /// <summary>The registry lists its specifications and their country codes in the same order.</summary>
    [Fact]
    public void RegistryListsSpecificationsAndCountries()
    {
        Assert.Equal(Registry.Specifications.Count, Registry.Countries.Count);
        Assert.Equal(Registry.Specifications.Select(specification => specification.CountryCode), Registry.Countries);
        Assert.Contains(new CountryCode("DE"), Registry.Countries);
    }

    /// <summary><c>GetSpecification</c> normalizes the country code and returns <c>null</c> for an unlisted country.</summary>
    [Fact]
    public void GetSpecificationReturnsNullForUnlistedCountries()
    {
        Assert.Equal(new CountryCode("DE"), Registry.GetSpecification("de")!.CountryCode);
        Assert.Null(Registry.GetSpecification("US"));
    }

    /// <summary><c>ParseIban</c> parses generically and then validates the layout of the IBAN's country.</summary>
    [Fact]
    public void ParseIbanValidatesTheCountryLayout()
    {
        Assert.Equal(GermanIban, Registry.ParseIban("DE89 3704 0044 0532 0130 00").Value);
        Assert.True(Registry.TryParseIban(GermanIban, out var parsed));
        Assert.Equal(GermanIban, parsed!.Value);
    }

    /// <summary>The strict check requires both a valid IBAN layout and a verified national checksum.</summary>
    /// <param name="iban">The IBAN to validate, or null.</param>
    /// <param name="expectedIsValid">Whether the IBAN has a verified national checksum.</param>
    [Theory]
    [InlineData("DE89 3704 0044 0532 0130 00", true)]
    [InlineData("BA39 1290 0794 0102 8494", true)]
    [InlineData("BE68 5390 0754 7034", true)]
    [InlineData("CZ65 0800 0000 1920 0014 5399", true)]
    [InlineData("CZ94 5500 0000 0010 1103 8930", true)]
    [InlineData("EE38 2200 2210 2014 5685", true)]
    [InlineData("FI21 1234 5600 0007 85", true)]
    [InlineData("FR14 2004 1010 0505 0001 3M02 606", true)]
    [InlineData("IS14 0159 2600 7654 5510 7303 39", true)]
    [InlineData("IT60 X054 2811 1010 0000 0123 456", true)]
    [InlineData("XK05 1212 0123 4567 8906", true)]
    [InlineData("MK07 2501 2000 0058 984", true)]
    [InlineData("MR13 0002 0001 0100 0012 3456 753", true)]
    [InlineData("MC58 1122 2000 0101 2345 6789 030", true)]
    [InlineData("ME25 5050 0001 2345 6789 51", true)]
    [InlineData("NO93 8601 1117 947", true)]
    [InlineData("PL61 1090 1014 0000 0712 1981 2874", true)]
    [InlineData("PT50 0002 0123 1234 5678 9015 4", true)]
    [InlineData("RS35 2600 0560 1001 6113 79", true)]
    [InlineData("SM86 U032 2509 8000 0000 0270 100", true)]
    [InlineData("SK31 1200 0000 1987 4263 7541", true)]
    [InlineData("SI56 1910 0000 0123 438", true)]
    [InlineData("ES91 2100 0418 4502 0005 1332", true)]
    [InlineData("TL38 0080 0123 4567 8910 157", true)]
    [InlineData("TN59 1000 6035 1835 9847 8831", true)]
    [InlineData("UA56 8474 3727 5915 2354 3827 1513 5", false)]
    [InlineData("BE41539007547035", false)]
    [InlineData("AL47 2121 1009 0000 0002 3569 8741", false)]
    [InlineData("AD12 0001 2030 2003 5910 0100", false)]
    [InlineData("AT61 1904 3002 3457 3201", false)]
    [InlineData("AZ21 NABZ 0000 0000 1370 1000 1944", false)]
    [InlineData("BH67 BMAG 0000 1299 1234 56", false)]
    [InlineData("BR97 0036 0305 0000 1000 9795 493P 1", false)]
    [InlineData("BG80 BNBG 9661 1020 3456 78", false)]
    [InlineData("CR05 0152 0200 1026 2840 66", false)]
    [InlineData("HR12 1001 0051 8630 0016 0", false)]
    [InlineData("CY17 0020 0128 0000 0012 0052 7600", false)]
    [InlineData("DK50 0040 0440 1162 43", false)]
    [InlineData("FO62 6460 0001 6316 34", false)]
    [InlineData("GL89 6471 0001 0002 06", false)]
    [InlineData("DO28 BAGR 0000 0001 2124 5361 1324", false)]
    [InlineData("GE29 NB00 0000 0101 9049 17", false)]
    [InlineData("GI75 NWBK 0000 0000 7099 453", false)]
    [InlineData("GR16 0110 1250 0000 0001 2300 695", false)]
    [InlineData("GT82 TRAJ 0102 0000 0012 1002 9690", false)]
    [InlineData("HU42 1177 3016 1111 1018 0000 0000", false)]
    [InlineData("IE29 AIBK 9311 5212 3456 78", false)]
    [InlineData("IL62 0108 0000 0009 9999 999", false)]
    [InlineData("JO94 CBJO 0010 0000 0000 0131 0003 02", false)]
    [InlineData("KZ86 125K ZT50 0410 0100", false)]
    [InlineData("NL91ABNA0417164300", false)]
    [InlineData("SE45 5000 0000 0583 9825 7466", false)]
    [InlineData("DE00 3704 0044 0532 0130 00", false)]
    [InlineData("DE89 3704 0044 0532 0130 01", false)]
    [InlineData("DE89 3704 0044 0532 0130 0!", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidIbanWithNationalChecksumRequiresAVerifiedChecksum(string? iban, bool expectedIsValid)
    {
        Assert.Equal(expectedIsValid, Registry.IsValidIbanWithNationalChecksum(iban));
    }

    /// <summary>An IBAN of an unlisted country is rejected instead of falling back to generic validation.</summary>
    [Fact]
    public void ParseIbanRejectsUnlistedCountries()
    {
        var american = Iban.FromBban("US", new Bban("US", "12345678901234"));

        Assert.Throws<IbanFormatException>(() => Registry.ParseIban(american.Value));
        Assert.False(Registry.TryParseIban(american.Value, out var parsed));
        Assert.Null(parsed);
    }

    /// <summary><c>ParseBban</c> validates a BBAN against the layout of its country.</summary>
    [Fact]
    public void ParseBbanValidatesTheCountryLayout()
    {
        Assert.Equal("370400440532013000", Registry.ParseBban("DE", "3704 0044 0532 0130 00").Value);
        Assert.True(Registry.TryParseBban("DE", "370400440532013000", out _));
        Assert.Throws<BbanFormatException>(() => Registry.ParseBban("DE", "123"));
        Assert.False(Registry.TryParseBban("DE", "123", out _));
    }

    /// <summary>A BBAN of an unlisted country is rejected.</summary>
    [Fact]
    public void ParseBbanRejectsUnlistedCountries()
    {
        Assert.Throws<BbanFormatException>(() => Registry.ParseBban("US", "12345678901234"));
        Assert.False(Registry.TryParseBban("US", "12345678901234", out _));
    }

    /// <summary>A registry can be created from your own specifications; country codes must be unique.</summary>
    [Fact]
    public void RegistryCanBeCreatedFromYourOwnSpecifications()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var registry = new IbanSpecificationRegistry([specification]);

        Assert.Same(specification, registry.GetSpecification("ZZ"));
        Assert.Equal([new CountryCode("ZZ")], registry.Countries);
        Assert.Throws<ArgumentException>(() => new IbanSpecificationRegistry([specification, specification]));
    }

    /// <summary><c>ParseIban</c> rejects an invalid national checksum on request.</summary>
    [Fact]
    public void ParseIbanValidatesTheNationalChecksumOnRequest()
    {
        Assert.Equal("DE20290909008840017000", Registry.ParseIban("DE20 2909 0900 8840 0170 00").Value);
        Assert.Throws<IbanFormatException>(() => Registry.ParseIban("DE20 2909 0900 8840 0170 00", validateNationalChecksum: true));
    }

    /// <summary><c>IsValidBbanWithNationalChecksum</c> returns <c>true</c> only for a verified national checksum.</summary>
    [Fact]
    public void IsValidBbanWithNationalChecksumRequiresAVerifiedChecksum()
    {
        Assert.True(Registry.IsValidBbanWithNationalChecksum("DE", "370400440532013000"));
        Assert.False(Registry.IsValidBbanWithNationalChecksum("DE", "370400440532014000"));
        Assert.False(Registry.IsValidBbanWithNationalChecksum("HU", "117730161111101800000000"));
    }
}
