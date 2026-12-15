using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks the input normalization shared by IBAN, BBAN, BIC and country-code parsing (README: Normalization).</summary>
public sealed class NormalizationTests
{
    /// <summary>Checks every Unicode White_Space character through the shared normalization entry points.</summary>
    /// <param name="whitespace">The Unicode whitespace character to remove.</param>
    [Theory]
    [InlineData('\u0009')]
    [InlineData('\u000a')]
    [InlineData('\u000b')]
    [InlineData('\u000c')]
    [InlineData('\u000d')]
    [InlineData('\u0020')]
    [InlineData('\u0085')]
    [InlineData('\u00a0')]
    [InlineData('\u1680')]
    [InlineData('\u2000')]
    [InlineData('\u2001')]
    [InlineData('\u2002')]
    [InlineData('\u2003')]
    [InlineData('\u2004')]
    [InlineData('\u2005')]
    [InlineData('\u2006')]
    [InlineData('\u2007')]
    [InlineData('\u2008')]
    [InlineData('\u2009')]
    [InlineData('\u200a')]
    [InlineData('\u2028')]
    [InlineData('\u2029')]
    [InlineData('\u202f')]
    [InlineData('\u205f')]
    [InlineData('\u3000')]
    public void SharedNormalizationRemovesEveryUnicodeWhitespaceCharacter(char whitespace)
    {
        string Decorate(string value) => whitespace + string.Join(whitespace.ToString(),
            value.ToLowerInvariant().Select(character => character.ToString())) + whitespace;

        var country = Decorate("DE");
        var body = Decorate("370400440532013000");
        var rawIban = Decorate("DE89370400440532013000");
        var rawBic = Decorate("GENODEM1GLS");
        Assert.Equal(new CountryCode("DE"), new CountryCode(country));
        Assert.Equal(new Bban("DE", "370400440532013000"), Bban.Parse(country, body));
        Assert.Equal("DE89370400440532013000", Iban.Parse(rawIban).Value);
        Assert.Equal("DE89370400440532013000", Iban.FromBban(country, Bban.Parse(country, body)).Value);
        Assert.Equal("GENODEM1GLS", Bic.Parse(rawBic).Value);
        Assert.Equal("89", IbanCheckDigits.Calculate(country, body));
        Assert.True(IbanCheckDigits.IsValid(rawIban));
        Assert.True(Iban.TryParse(rawIban, out var iban));
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban!.Formatted);
        Assert.True(Bban.TryParse(country, body, out var bban));
        Assert.Equal("3704 0044 0532 0130 00", bban!.Formatted);
        Assert.True(Bic.TryParse(rawBic, out var bic));
        Assert.Equal("GENO DE M1 GLS", bic!.Formatted);
    }

    /// <summary>Checks the ASCII-compatible clean vectors in the pinned upstream test_common.py.</summary>
    /// <param name="raw">The source normalization input.</param>
    /// <param name="expected">The source's compact uppercase result.</param>
    [Theory]
    [InlineData("DE89 3704", "DE893704")]
    [InlineData("a b\tc\nd", "ABCD")]
    [InlineData("  x  ", "X")]
    [InlineData("already", "ALREADY")]
    [InlineData("a\u00a0b", "AB")]
    public void SharedNormalizationMatchesSupportedSourceCleanVectors(string raw, string expected)
    {
        Assert.Equal(expected, Bban.Parse("DE", raw).Value);
    }

    /// <summary>Checks that empty normalized values cannot become valid domain objects.</summary>
    /// <param name="value">The empty or whitespace-only source input.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" \t\r\n")]
    [InlineData("\u00a0\u2003")]
    public void SharedNormalizationRejectsEmptyNormalizedValues(string value)
    {
        Assert.Throws<ArgumentException>(() => new CountryCode(value));
        Assert.Throws<IbanFormatException>(() => Iban.Parse(value));
        Assert.Throws<FormatException>(() => Bic.Parse(value));
        Assert.False(Bban.TryParse("DE", value, out var bban));
        Assert.Null(bban);
        Assert.False(Iban.TryParse(value, out var iban));
        Assert.Null(iban);
        Assert.False(Bic.TryParse(value, out var bic));
        Assert.Null(bic);
    }

    /// <summary>Checks retained controls and format characters, including Python-only whitespace.</summary>
    /// <param name="character">The character that must not be silently stripped.</param>
    [Theory]
    [InlineData('\u0000')]
    [InlineData('\u0008')]
    [InlineData('\u000e')]
    [InlineData('\u001b')]
    [InlineData('\u001c')]
    [InlineData('\u001d')]
    [InlineData('\u001e')]
    [InlineData('\u001f')]
    [InlineData('\u180e')]
    [InlineData('\u200b')]
    [InlineData('\u2060')]
    [InlineData('\ufeff')]
    public void SharedNormalizationRejectsRetainedControlsAndFormatCharacters(char character)
    {
        var country = "D" + character + "E";
        var body = "37040044" + character + "0532013000";
        var rawIban = "DE89" + character + "370400440532013000";
        var rawBic = "GENO" + character + "DEM1GLS";
        Assert.Throws<ArgumentException>(() => new CountryCode(country));
        Assert.Throws<BbanFormatException>(() => Bban.Parse(country, "1234"));
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", body));
        Assert.Throws<IbanFormatException>(() => Iban.Parse(rawIban));
        Assert.Throws<FormatException>(() => Bic.Parse(rawBic));
        Assert.Throws<ArgumentException>(() => IbanCheckDigits.Calculate("DE", body));
        Assert.False(IbanCheckDigits.IsValid(rawIban));
        Assert.False(Bban.TryParse("DE", body, out var bban));
        Assert.Null(bban);
        Assert.False(Iban.TryParse(rawIban, out var iban));
        Assert.Null(iban);
        Assert.False(Bic.TryParse(rawBic, out var bic));
        Assert.Null(bic);
    }

    /// <summary>Checks the deliberate lack of Python uppercase expansion or dotless-i folding.</summary>
    /// <param name="character">The non-ASCII input character.</param>
    /// <param name="pythonUppercase">Its ASCII uppercase form under Python's Unicode casing.</param>
    [Theory]
    [InlineData("\u00df", "SS")]
    [InlineData("\u0131", "I")]
    [InlineData("\ufb00", "FF")]
    [InlineData("\ufb01", "FI")]
    [InlineData("\ufb02", "FL")]
    [InlineData("\ufb03", "FFI")]
    [InlineData("\ufb04", "FFL")]
    [InlineData("\ufb05", "ST")]
    [InlineData("\ufb06", "ST")]
    public void SharedNormalizationRejectsPythonOnlyAsciiUppercaseMappings(string character, string pythonUppercase)
    {
        var canonicalBody = "AB" + pythonUppercase + "0123456789";
        var canonicalIban = Iban.FromBban("ZZ", new Bban("ZZ", canonicalBody));
        var rawIban = canonicalIban.Value[..4] + "AB" + character + "0123456789";
        var prefix = new string('A', 4 - pythonUppercase.Length);
        Assert.Equal(prefix + pythonUppercase + "DEFF", Bic.Parse(prefix + pythonUppercase + "DEFF").Value);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("ZZ", "AB" + character + "0123456789"));
        Assert.Throws<IbanFormatException>(() => Iban.Parse(rawIban));
        Assert.Throws<FormatException>(() => Bic.Parse(prefix + character + "DEFF"));
        Assert.False(Bban.TryParse("ZZ", "AB" + character + "0123456789", out var bban));
        Assert.Null(bban);
        Assert.False(Iban.TryParse(rawIban, out var iban));
        Assert.Null(iban);
        Assert.False(Bic.TryParse(prefix + character + "DEFF", out var bic));
        Assert.Null(bic);
    }

    /// <summary>Checks the supported single-character uppercase mapping from long s to ASCII S.</summary>
    [Fact]
    public void SharedNormalizationAcceptsLongSWhenInvariantUppercaseProducesAscii()
    {
        Assert.Equal(new CountryCode("SE"), new CountryCode("\u017fe"));
        Assert.Equal(new Bban("SE", "S1"), Bban.Parse("\u017fe", "\u017f1"));
        Assert.Equal("SABCDEFF", Bic.Parse("\u017fabcdeff").Value);
        const string rawIban = "E\u017f9121000418450200051332";
        Assert.Equal("ES9121000418450200051332", Iban.Parse(rawIban).Value);
        Assert.True(Iban.TryParse(rawIban, out var iban));
        Assert.Equal("ES9121000418450200051332", iban!.Value);
        Assert.True(Bban.TryParse("\u017fe", "\u017f1", out var bban));
        Assert.Equal("S1", bban!.Value);
        Assert.True(Bic.TryParse("\u017fabcdeff", out var bic));
        Assert.Equal("SABCDEFF", bic!.Value);
        Assert.True(IbanCheckDigits.IsValid(rawIban));
        Assert.Equal("91", IbanCheckDigits.Calculate("E\u017f", "21000418450200051332"));
    }

    /// <summary>Checks that normalization never applies compatibility folding or removes combining marks.</summary>
    /// <param name="value">The non-ASCII input to reject.</param>
    [Theory]
    [InlineData("\uff21")]
    [InlineData("\uff11")]
    [InlineData("\u0661")]
    [InlineData("\u00e9")]
    [InlineData("stra\u00dfe")]
    [InlineData("e\u0301")]
    [InlineData("\u212a")]
    [InlineData("\ud835\udc00")]
    public void SharedNormalizationRejectsNonAsciiLettersDigitsAndMarks(string value)
    {
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", value));
        Assert.False(Bban.TryParse("DE", value, out var bban));
        Assert.Null(bban);
        Assert.Throws<ArgumentException>(() => new CountryCode(value + "E"));
    }

    /// <summary>Checks that isolated high and low UTF-16 surrogates cannot become valid codes.</summary>
    [Fact]
    public void SharedNormalizationRejectsUnpairedSurrogates()
    {
        foreach (var character in new[] { '\ud800', '\udbff', '\udc00', '\udfff' })
        {
            var value = character.ToString();
            Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", value));
            Assert.False(Bban.TryParse("DE", value, out var bban));
            Assert.Null(bban);
            Assert.Throws<ArgumentException>(() => new CountryCode(value + "E"));
        }
    }

    /// <summary>Checks invariant casing and ordinal ordering even under Turkish culture.</summary>
    /// <param name="cultureName">The current culture used during normalization and comparison.</param>
    [Theory]
    [InlineData("en-US")]
    [InlineData("tr-TR")]
    public void NormalizationAndOrderingAreCultureIndependent(string cultureName)
    {
        var originalCulture = CultureInfo.CurrentCulture;
        var originalUiCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(cultureName);
            Assert.Equal("IT", new CountryCode("i t").Value);
            Assert.Equal("I1", Bban.Parse("it", "i 1").Value);
            Assert.Equal("IABCDEII", Bic.Parse("iabcdeii").Value);
            var iban = Iban.Parse("it60x0542811101000000123456");
            Assert.Equal("IT60 X054 2811 1010 0000 0123 456", iban.Formatted);
            Assert.Equal("IT60X0542811101000000123456", Iban.Parse(iban.Formatted).Value);

            var accounts = new[] { new Bban("DE", "A"), new Bban("DE", "1"),
                new Bban("AT", "Z"), new Bban("DE", "09") };
            Array.Sort(accounts);
            Assert.Equal(["AT:Z", "DE:09", "DE:1", "DE:A"],
                accounts.Select(account => account.CountryCode.Value + ":" + account.Value));
            var bics = new[] { Bic.Parse("MARKDEF1100"), Bic.Parse("GENODEM1GLS"), Bic.Parse("AAAADE00") };
            Array.Sort(bics);
            Assert.Equal(["AAAADE00", "GENODEM1GLS", "MARKDEF1100"], bics.Select(bic => bic.Value));
            var ibans = new[] { Iban.Parse("ES9121000418450200051332"), Iban.Parse("DE42430609677000534100") };
            Array.Sort(ibans);
            Assert.Equal(["DE42430609677000534100", "ES9121000418450200051332"],
                ibans.Select(account => account.Value));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }
}
