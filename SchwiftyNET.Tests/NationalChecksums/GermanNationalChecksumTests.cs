using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.NationalChecksums;

/// <summary>Checks every registered German bank-specific checksum method (README: National checksums, Supported algorithms).</summary>
public sealed class GermanNationalChecksumTests
{
    private static readonly string[] RegisteredMethods =
    [
        "00", "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11",
        "13", "14", "15", "16", "17", "18", "19", "20", "21", "22", "23", "24",
        "25", "26", "27", "28", "29", "30", "31", "32", "33", "34", "38", "40",
        "41", "42", "43", "44", "46", "47", "48", "49", "50", "51", "53", "56",
        "57", "58", "59", "60", "61", "63", "64", "65", "66", "67", "68", "71",
        "74", "75", "76", "78", "81", "88", "91", "92", "93", "94", "95", "96",
        "98", "99", "A2", "A3", "A4", "A5", "A6", "A7", "A8", "B1", "B2", "B3",
        "B5", "B6", "B7", "B8", "C0", "C1", "C2", "C3", "C5", "C7", "C8", "C9",
        "D0", "D2", "D6", "D7", "D8", "E0", "E3", "E4"
    ];

    /// <summary>Checks that Germany exposes every registered upstream method.</summary>
    [Fact]
    public void RegisteredMethodsMatchReferenceInventory()
    {
        Assert.Equal(RegisteredMethods, NationalChecksum.GetAlgorithms("DE"));
    }

    /// <summary>Checks all independently supplied upstream German success vectors.</summary>
    [Fact]
    public void GermanSuccessVectorsValidate()
    {
        foreach (var (accountCode, method) in GermanNationalChecksumFixtures.Success)
        {
            Assert.True(IsValid(method, accountCode), $"{method} should accept {accountCode}.");
        }
    }

    /// <summary>Checks all independently supplied upstream German failure vectors.</summary>
    [Fact]
    public void GermanFailureVectorsAreRejected()
    {
        foreach (var (accountCode, method) in GermanNationalChecksumFixtures.Failure)
        {
            Assert.False(IsValid(method, accountCode), $"{method} should reject {accountCode}.");
        }
    }

    /// <summary>Checks methods that depend on the German bank code and former ESER account numbering.</summary>
    [Fact]
    public void BankDependentMethodsUseBankCodeAndPreserveFallbacks()
    {
        Assert.True(IsValid("B6", "0487310018", "80053782"));
        Assert.False(IsValid("B6", "0467310018", "80053782"));
        Assert.True(IsValid("B6", "9110000000", "80053762"));
        Assert.True(IsValid("B6", "0269100008", "80053762"));
        Assert.False(IsValid("B6", "0269000000", "80053762"));
        Assert.True(IsValid("B6", "0269900004", "80053762"));
        Assert.False(IsValid("B6", "0270000000", "80053762"));
        Assert.True(IsValid("53", "0382432256", "16052072"));
        Assert.Equal("2", Calculate("53", "0382432256", "16052072"));
        Assert.False(IsValid("53", "0012345678", "16052072"));
        Assert.Throws<BbanFormatException>(() => Calculate("53", "0012345678", "16052072"));

        Assert.True(IsValid("C0", "0043001500", "13051172"));
        Assert.False(IsValid("C0", "0043001500", "13051042"));
        Assert.True(IsValid("C0", "0082335729", "13051172"));
        Assert.Equal("3", Calculate("C0", "0040001500", "13051172"));
    }

    /// <summary>Checks special account ranges, variant selection, and fallback restrictions.</summary>
    [Fact]
    public void GermanSpecialRangesAndVariantBranchesArePreserved()
    {
        Assert.Equal("", Calculate("57", "1909700805"));
        Assert.True(IsValid("57", "1909700805"));
        Assert.False(IsValid("57", "1813499124"));
        Assert.False(IsValid("57", "0012345678"));

        Assert.True(IsValid("74", "0000100065"));
        Assert.True(IsValid("74", "0000100040"));
        Assert.False(IsValid("74", "0000100045"));
        Assert.False(IsValid("A5", "9000000009"));
        Assert.False(IsValid("B5", "8000000003"));
        Assert.True(IsValid("B7", "0123456789"));
        Assert.True(IsValid("D0", "5712345678"));
        Assert.Equal("", Calculate("D8", "0012345678"));
        Assert.False(IsValid("D8", "0123456789"));
        Assert.True(IsValid("96", "0099012345"));
    }

    /// <summary>Checks German methods that omit digits or reject a checksum remainder.</summary>
    [Fact]
    public void NoDigitAndFallbackBranchesArePreserved()
    {
        Assert.Equal("", Calculate("08", "0000001000"));
        Assert.True(IsValid("08", "0000001000"));
        Assert.Equal("", Calculate("09", "1234567890"));
        Assert.True(IsValid("09", "1234567890"));

        Assert.False(IsValid("A2", "1234567060"));
        Assert.False(IsValid("B2", "0020012399"));
        Assert.False(IsValid("B2", "0080012370"));
        Assert.False(IsValid("63", "1123456600"));
        Assert.Throws<BbanFormatException>(() => Calculate("56", "1000000090"));
        Assert.Throws<BbanFormatException>(() => Calculate("56", "1000000040"));
        Assert.Equal("7", Calculate("56", "9000000130"));
        Assert.Equal("8", Calculate("56", "9000000040"));
    }

    /// <summary>Exercises registered methods with no standalone reference vector and the direct method 75 variants.</summary>
    [Fact]
    public void RemainingRegisteredMethodsAndMethod75VariantsValidate()
    {
        foreach (var method in new[] { "01", "03", "04", "05", "07", "14", "15", "18", "20", "33", "60" })
        {
            Assert.True(IsValid(method, "0000000000"), $"{method} should accept the zero account.");
        }

        Assert.True(IsValid("28", "1234567990"));
        Assert.True(IsValid("75", "0000123455"));
        Assert.True(IsValid("75", "0001234567"));
        Assert.True(IsValid("75", "0123455789"));
        Assert.True(IsValid("75", "0912345589"));
        Assert.False(IsValid("75", "0000012345"));
        Assert.False(IsValid("75", "0012345678"));
        Assert.False(IsValid("75", "1234567890"));
    }

    /// <summary>Checks upstream expected check digits across composite fallbacks and selected variants.</summary>
    [Fact]
    public void CompositeAndSelectedMethodsCalculateReferenceDigits()
    {
        foreach (var method in new[] { "49", "A2", "A3", "A7" })
        {
            Assert.Equal("9", Calculate(method, "3456789010"));
        }

        Assert.Equal("7", Calculate("B3", "1002798410"));
        Assert.Equal("1", Calculate("B3", "9635000100"));
        Assert.Equal("", Calculate("D0", "5712345678"));
        Assert.Equal("4", Calculate("D8", "6899999950"));
        Assert.Equal("5", Calculate("75", "0000123450"));
        Assert.Equal("7", Calculate("75", "0001234560"));
        Assert.Equal("5", Calculate("75", "0123450789"));
        Assert.Equal("5", Calculate("75", "0912345089"));
        Assert.Equal("7", Calculate("78", "1234567890"));
        Assert.Equal("", Calculate("78", "0012345678"));
        Assert.Equal("8", Calculate("91", "2974118000"));
        Assert.True(IsValid("98", "3009800016"));
    }

    /// <summary>Checks computed digits, malformed components, and unsupported methods.</summary>
    [Fact]
    public void CalculationAndArgumentErrorsAreExplicit()
    {
        Assert.Equal("1", Calculate("48", "1234567890"));
        Assert.Equal("8", Calculate("27", "2847169480"));
        Assert.Equal("9", Calculate("29", "3145863020"));
        Assert.Equal("7", Calculate("B2", "0020012350"));
        Assert.Equal("0", Calculate("D7", "0501006100"));
        Assert.Equal("4", Calculate("61", "0260760481"));
        Assert.Equal("5", Calculate("31", "0263160160"));
        Assert.Equal("3", Calculate("40", "0003231960"));
        Assert.Equal("8", Calculate("41", "4019110000"));
        Assert.Equal("8", Calculate("42", "0000059490"));
        Assert.Equal("6", Calculate("43", "9516893470"));
        Assert.Equal("4", Calculate("44", "2618040500"));
        Assert.Equal("6", Calculate("46", "0235468012"));
        Assert.Equal("5", Calculate("47", "1003554400"));
        Assert.Equal("2", Calculate("50", "4444440001"));
        Assert.Equal("0", Calculate("C1", "0446786940"));
        Assert.Equal("9", Calculate("C1", "5432112340"));
        Assert.Equal("3", Calculate("98", "9619439210"));
        Assert.Equal("", Calculate("09", "0000000000"));
        Assert.Equal("", Calculate("B7", "0123456789"));
        Assert.False(IsValid("02", "0000000060"));
        Assert.Throws<BbanFormatException>(() => Calculate("02", "0000000060"));
        Assert.False(IsValid("31", "1000000010"));
        Assert.Throws<BbanFormatException>(() => Calculate("31", "1000000010"));
        Assert.False(IsValid("76", "0000123470"));
        Assert.False(IsValid("76", "9012347000"));
        Assert.Throws<BbanFormatException>(() => Calculate("76", "9012347000"));
        Assert.Throws<BbanFormatException>(() => Calculate("00", "12345"));
        Assert.Throws<BbanFormatException>(() => IsValid("00", "00000000a0"));
        Assert.Throws<BbanFormatException>(() => Calculate("53", "0382432256", "123"));
        Assert.Throws<NotSupportedException>(() => Calculate("12", "0000000000"));
        Assert.Throws<NotSupportedException>(() => IsValid("F0", "0000000000"));
    }

    private static bool IsValid(string method, string accountCode, string bankCode = "00000000") =>
        NationalChecksum.IsValid("DE", Components(accountCode, bankCode), "", method);

    private static string Calculate(string method, string accountCode, string bankCode = "00000000") =>
        NationalChecksum.Calculate("DE", Components(accountCode, bankCode), method);

    private static IReadOnlyDictionary<BbanComponent, string> Components(string accountCode, string bankCode) =>
        new Dictionary<BbanComponent, string>
        {
            [BbanComponent.AccountCode] = accountCode,
            [BbanComponent.BankCode] = bankCode
        };
}
