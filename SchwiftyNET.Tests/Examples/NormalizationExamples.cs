using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Normalization".</summary>
public sealed class NormalizationExamples
{
    /// <summary>Unicode white space, such as spaces, tabs and no-break spaces, is removed.</summary>
    [Fact]
    public void WhiteSpaceIsRemoved()
    {
        var iban = Iban.Parse("DE89 3704\t0044\u00A00532\u30000130 00");

        Assert.Equal("DE89370400440532013000", iban.Value);
    }

    /// <summary>Letters are uppercased in IBAN, BBAN, BIC and country-code inputs.</summary>
    [Fact]
    public void LettersAreUppercased()
    {
        Assert.Equal("DE89370400440532013000", Iban.Parse("de89370400440532013000").Value);
        Assert.Equal("AB12", Bban.Parse("zz", "ab12").Value);
        Assert.Equal("COBADEFF", Bic.Parse("cobadeff").Value);
        Assert.Equal("DE", new CountryCode("de").Value);
    }

    /// <summary>Uppercasing uses invariant casing, so the result does not depend on the current culture.</summary>
    [Fact]
    public void CasingIgnoresTheCurrentCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");

            Assert.Equal("IABCDEII", Bic.Parse("iabcdeii").Value);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    /// <summary>A character that is not an ASCII letter or digit after normalization is rejected.</summary>
    /// <param name="codePoint">The code point of the rejected character.</param>
    [Theory]
    [InlineData(0x001C)] // Information separator four; schwifty strips U+001C to U+001F.
    [InlineData(0x00DF)] // Sharp s, whose uppercase expands to two characters.
    [InlineData(0x0131)] // Turkish dotless i.
    [InlineData(0xFF26)] // Fullwidth F, a compatibility form.
    public void NonAsciiCharactersAreRejected(int codePoint)
    {
        var value = "COBADEF" + (char)codePoint;

        Assert.False(Bic.TryParse(value, out _));
    }

    /// <summary>Long s (U+017F) is accepted because its invariant uppercase is the ASCII letter S.</summary>
    [Fact]
    public void LongSIsAcceptedAsAsciiS()
    {
        Assert.Equal("SOLADEST", Bic.Parse("\u017Foladest").Value);
    }

    /// <summary>Leading zeros are significant and are never removed.</summary>
    [Fact]
    public void LeadingZerosArePreserved()
    {
        Assert.Equal("00123", new Bban("DE", "00123").Value);
        Assert.NotEqual(new Bban("DE", "123"), new Bban("DE", "00123"));
    }
}
