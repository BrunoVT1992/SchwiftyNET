using System.Globalization;
using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class IbanAndBbanTests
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

    /// <summary>Checks typed equality, leading zeros, country-scoped hashing and null comparison contracts.</summary>
    [Fact]
    public void AccountValueSemanticsPreserveTypeCountryAndLeadingZeros()
    {
        var iban = Iban.Parse("DE42430609677000534100");
        var sameIban = Iban.Parse(iban.Formatted.ToLowerInvariant());
        Assert.True(iban.Equals((object)sameIban));
        Assert.False(iban.Equals((object)iban.Value));
        Assert.False(iban.Equals((object)iban.Bban));
        Assert.False(iban.Equals((Iban?)null));
        Assert.False(iban == null);
        Assert.True(iban != null);
        Assert.True((Iban?)null == null);
        Assert.Equal(0, iban.CompareTo(sameIban));
        Assert.True(iban.CompareTo(null) > 0);
        Assert.Single(new HashSet<Iban> { iban, sameIban });
        Assert.Equal(iban.GetHashCode(), StringComparer.Ordinal.GetHashCode(iban.Value));

        var bban = new Bban("DE", "00123");
        var sameBban = new Bban("de", "00 123");
        var otherCountry = new Bban("AT", "00123");
        Assert.True(bban.Equals((object)sameBban));
        Assert.False(bban.Equals((object)bban.Value));
        Assert.False(bban.Equals((object)iban));
        Assert.False(bban.Equals((Bban?)null));
        Assert.False(bban == null);
        Assert.True(bban != null);
        Assert.True((Bban?)null == null);
        Assert.Equal(0, bban.CompareTo(sameBban));
        Assert.True(bban.CompareTo(null) > 0);
        Assert.NotEqual(bban, new Bban("DE", "123"));
        Assert.Equal("0012 3", bban.Formatted);
        Assert.Equal(bban, Bban.Parse("DE", bban.Formatted));
        var values = new Dictionary<Bban, string> { [bban] = "Original" };
        Assert.Equal("Original", values[sameBban]);
        Assert.False(values.ContainsKey(otherCountry));
        Assert.Equal(2, new HashSet<Bban> { bban, sameBban, otherCountry }.Count);
    }

    /// <summary>Checks that both account number types expose their common behavior through the base class.</summary>
    [Fact]
    public void AccountNumberSupportsSharedRepresentationAndLookups()
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n13!n", 15, "ZZ2!n2!n13!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 2) });
        var bank = new Bank("ZZ", "00", "AAAAZZ01", "Example");
        var banks = new BankRegistry([bank]);
        var sepa = new SepaRegistry([new SepaRegistryEntry("AAAAZZ01", [SepaScheme.CreditTransfer])]);
        var bban = new Bban("zz", "001230000000001");
        AccountNumber[] accounts = [Iban.FromBban("ZZ", bban), bban];

        foreach (var account in accounts)
        {
            Assert.Equal(new CountryCode("ZZ"), account.CountryCode);
            Assert.Equal(account.Value.Length, account.Length);
            Assert.Equal(account.Value, account.ToString());
            account.Validate(specification);
            Assert.Equal("00", account.GetComponent(specification, BbanComponent.BankCode));
            Assert.Same(bank, account.FindBank(specification, banks));
            Assert.Equal("AAAAZZ01", account.FindBic(specification, banks));
            Assert.Equal(["AAAAZZ01"], account.GetBicCandidates(specification, banks));
            Assert.Equal([SepaScheme.CreditTransfer], account.GetSepaSchemes(specification, banks, sepa));
        }

        var wrongCountry = new IbanSpecification("YY", "15!n", 15, "YY2!n15!n", 19, false);
        Assert.Throws<IbanFormatException>(() => accounts[0].Validate(wrongCountry));
        Assert.Throws<BbanFormatException>(() => accounts[1].Validate(wrongCountry));
    }

    /// <summary>Checks account number formatting for each possible final group length.</summary>
    /// <param name="value">The unformatted BBAN value.</param>
    /// <param name="formatted">The expected grouped value.</param>
    [Theory]
    [InlineData("1234", "1234")]
    [InlineData("12345", "1234 5")]
    [InlineData("123456", "1234 56")]
    [InlineData("1234567", "1234 567")]
    public void AccountNumberFormatsFinalGroups(string value, string formatted)
    {
        AccountNumber account = new Bban("ZZ", value);

        Assert.Equal(formatted, account.Formatted);
    }

    [Fact]
    public void Parse_NormalizesAndExposesComponentsAndFormatting()
    {
        var iban = Iban.Parse("de89\u00a03704 0044 0532 0130 00");

        Assert.Equal(new CountryCode("DE"), iban.CountryCode);
        Assert.Equal("89", iban.ChecksumDigits);
        Assert.Equal("370400440532013000", iban.Bban.Value);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Equal("DE89370400440532013000", iban.ToString());
    }

    [Fact]
    public void FromBban_CalculatesDigitsAndValidatesCountry()
    {
        var bban = new Bban("de", "3704 0044 0532 0130 00");

        var iban = Iban.FromBban("DE", bban);

        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban("AT", bban));
    }

    /// <summary>Checks every pinned upstream BBAN-to-IBAN normalization vector through both construction overloads.</summary>
    /// <param name="country">The source country input.</param>
    /// <param name="body">The source BBAN input.</param>
    /// <param name="expected">The independently expected IBAN.</param>
    [Theory]
    [InlineData("DE", "370400440532013000", "DE89370400440532013000")]
    [InlineData("DE", "3704 0044 0532 0130 00", "DE89370400440532013000")]
    [InlineData("de", "370400440532013000", "DE89370400440532013000")]
    [InlineData("BE", "5390 0754 7034", "BE68539007547034")]
    public void FromBbanMatchesEverySourceNormalizationVector(string country, string body, string expected)
    {
        var bban = Bban.Parse(country, body);
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        Assert.Equal(expected, Iban.FromBban(country, bban).Value);
        Assert.Equal(expected, Iban.FromBban(bban, specification).Value);
        Assert.Equal(expected, IbanSpecificationRegistry.Default.ParseIban(expected).Value);
    }

    /// <summary>Checks both inclusive generic construction length limits and their adjacent rejected lengths.</summary>
    /// <param name="length">The total IBAN length, including country and ISO digits.</param>
    /// <param name="valid">Whether the total length is within the generic envelope.</param>
    [Theory]
    [InlineData(14, false)]
    [InlineData(15, true)]
    [InlineData(34, true)]
    [InlineData(35, false)]
    public void FromBbanEnforcesGenericEnvelopeBoundaries(int length, bool valid)
    {
        var bban = new Bban("ZZ", new string('0', length - 4));
        if (!valid)
        {
            Assert.Throws<IbanFormatException>(() => Iban.FromBban("ZZ", bban));
            return;
        }

        var iban = Iban.FromBban("zz", bban);
        Assert.Equal(length, iban.Length);
        Assert.Equal(bban, iban.Bban);
        Assert.True(IbanCheckDigits.IsValid(iban.Value));
        Assert.True(Iban.TryParse(iban.Value, out var parsed));
        Assert.Equal(iban, parsed);
        Assert.False(IbanSpecificationRegistry.Default.TryParseIban(iban.Value, out var unlisted));
        Assert.Null(unlisted);
    }

    /// <summary>Checks malformed and mismatched construction countries without changing the supplied BBAN.</summary>
    /// <param name="country">The invalid or mismatched country input.</param>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("D")]
    [InlineData("DEU")]
    [InlineData("D1")]
    [InlineData("D\u00e9")]
    [InlineData("AT")]
    public void FromBbanRejectsInvalidCountryCombinations(string country)
    {
        var bban = new Bban("DE", "370400440532013000");
        Assert.Throws<IbanFormatException>(() => Iban.FromBban(country, bban));
        Assert.Equal("DE", bban.CountryCode.Value);
        Assert.Equal("370400440532013000", bban.Value);
    }

    /// <summary>Checks exact null dependency errors for both BBAN-to-IBAN overloads.</summary>
    [Fact]
    public void FromBbanRejectsNullDependenciesExplicitly()
    {
        var bban = new Bban("DE", "370400440532013000");
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        Assert.Equal("countryCode", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(null!, bban)).ParamName);
        Assert.Equal("bban", Assert.Throws<ArgumentNullException>(() => Iban.FromBban("DE", null!)).ParamName);
        Assert.Equal("bban", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(null!, specification)).ParamName);
        Assert.Equal("specification", Assert.Throws<ArgumentNullException>(() => Iban.FromBban(bban, null!)).ParamName);
    }

    [Theory]
    [InlineData("DE00 3704 0044 0532 0130 00")]
    [InlineData("DE89 3704 0044 0532 0130 01")]
    [InlineData("DE89 3704 0044 0532 0130 000")]
    [InlineData("DE89 3704 0044 0532 0130 0!")]
    [InlineData("DE89")]
    public void Parse_ThrowsForInvalidIban(string value)
    {
        Assert.Throws<IbanFormatException>(() => Iban.Parse(value));
    }

    [Fact]
    public void TryParse_ReturnsFalseForInvalidOrNullInput()
    {
        Assert.False(Iban.TryParse(null, out var nullIban));
        Assert.Null(nullIban);
        Assert.False(Iban.TryParse("DE00 3704 0044 0532 0130 00", out var invalidIban));
        Assert.Null(invalidIban);
        Assert.True(Iban.TryParse("DE89 3704 0044 0532 0130 00", out var validIban));
        Assert.NotNull(validIban);
    }

    [Fact]
    public void Parse_ThrowsArgumentNullForNull()
    {
        Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!));
    }

    [Fact]
    public void EqualityAndOrderingUseCanonicalValues()
    {
        var first = Iban.Parse("de89 3704 0044 0532 0130 00");
        var second = Iban.Parse("DE89\u00a03704 0044 0532 0130 00");
        var later = Iban.FromBban("DE", new Bban("DE", "370400440532013001"));

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(Math.Sign(string.CompareOrdinal(first.Value, later.Value)), Math.Sign(first.CompareTo(later)));
    }

    [Fact]
    public void BbanNormalizesAndHasCountryScopedEquality()
    {
        var first = new Bban("de", "3704 0044");
        var same = new Bban("DE", "37040044");
        var otherCountry = new Bban("AT", "37040044");

        Assert.Equal(first, same);
        Assert.NotEqual(first, otherCountry);
        Assert.True(first == same);
        Assert.True(first != otherCountry);
        Assert.Equal("3704 0044", first.Formatted);
        Assert.Throws<BbanFormatException>(() => new Bban("DE", "3704!"));
        Assert.Throws<BbanFormatException>(() => new Bban("X", "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban(null!, "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban("DE", null!));
    }

    [Theory]
    [InlineData("", "1234", "countryCode")]
    [InlineData("DE", "", "value")]
    public void BbanRejectsEmptyArguments(string countryCode, string value, string parameterName)
    {
        var exception = Assert.Throws<ArgumentException>(() => new Bban(countryCode, value));

        Assert.Equal(parameterName, exception.ParamName);
    }

    [Theory]
    [InlineData(null, "1234")]
    [InlineData("", "1234")]
    [InlineData(" ", "1234")]
    [InlineData("Z", "1234")]
    [InlineData("ZZ", null)]
    [InlineData("ZZ", "")]
    [InlineData("ZZ", " ")]
    [InlineData("ZZ", "123!")]
    public void BbanTryParseReturnsFalseForInvalidInput(string? countryCode, string? value)
    {
        Assert.False(Bban.TryParse(countryCode, value, out var bban));
        Assert.Null(bban);
    }

    [Fact]
    public void BbanParseAndTryParseNormalizeValidInput()
    {
        var parsed = Bban.Parse("zz", "ab 123");

        Assert.Equal(new CountryCode("ZZ"), parsed.CountryCode);
        Assert.Equal("AB123", parsed.Value);
        Assert.True(Bban.TryParse("zz", "ab 123", out var result));
        Assert.Equal(parsed, result);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("ZZ", "123!"));
        Assert.Throws<ArgumentNullException>(() => Bban.Parse(null!, "123"));
        Assert.Throws<ArgumentException>(() => Bban.Parse("ZZ", ""));
    }
}
