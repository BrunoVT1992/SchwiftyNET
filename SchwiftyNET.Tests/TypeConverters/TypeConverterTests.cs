using System.ComponentModel;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.TypeConverters;

/// <summary>Checks the IBAN and BIC type converters (README: Type converters).</summary>
public sealed class TypeConverterTests
{
    /// <summary>Checks that the IBAN converter is found through <c>TypeDescriptor</c> and converts formatted lowercase text to an IBAN and back to its normalized value.</summary>
    /// <param name="country">The country code of the IBAN.</param>
    /// <param name="bban">The BBAN of the IBAN.</param>
    [Theory]
    [InlineData("ZZ", "000000000000001")]
    [InlineData("YY", "A00000000000001")]
    public void IbanConverterIsDiscoverableAndRoundTripsNormalizedValues(string country, string bban)
    {
        var expected = Iban.FromBban(country, new Bban(country, bban));
        var converter = TypeDescriptor.GetConverter(typeof(Iban));

        Assert.IsType<IbanTypeConverter>(converter);
        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(string)));
        var converted = Assert.IsType<Iban>(converter.ConvertFromInvariantString(expected.Formatted.ToLowerInvariant()));
        Assert.Equal(expected, converted);
        Assert.Equal(expected.Value, converter.ConvertToInvariantString(converted));
    }

    /// <summary>Checks that the BIC converter is found through <c>TypeDescriptor</c> and keeps an explicit branch or XXX suffix when converting back to text.</summary>
    /// <param name="value">The lowercase BIC text to convert.</param>
    [Theory]
    [InlineData("aaaazz01")]
    [InlineData("aaaazz01xxx")]
    [InlineData("bbbbyy01abc")]
    public void BicConverterIsDiscoverableAndPreservesExplicitBranch(string value)
    {
        var converter = TypeDescriptor.GetConverter(typeof(Bic));
        var converted = Assert.IsType<Bic>(converter.ConvertFromInvariantString(value));

        Assert.IsType<BicTypeConverter>(converter);
        Assert.True(converter.CanConvertFrom(typeof(string)));
        Assert.True(converter.CanConvertTo(typeof(string)));
        Assert.Equal(value.ToUpperInvariant(), converter.ConvertToInvariantString(converted));
    }

    /// <summary>Checks that the converters throw format exceptions for invalid text and <see cref="NotSupportedException"/> for non-string or null input.</summary>
    [Fact]
    public void ConvertersRejectInvalidAndUnsupportedInputs()
    {
        var ibanConverter = TypeDescriptor.GetConverter(typeof(Iban));
        var bicConverter = TypeDescriptor.GetConverter(typeof(Bic));

        Assert.Throws<IbanFormatException>(() => ibanConverter.ConvertFromInvariantString("invalid"));
        Assert.Throws<FormatException>(() => bicConverter.ConvertFromInvariantString("invalid"));
        Assert.Throws<NotSupportedException>(() => ibanConverter.ConvertFrom(123));
        Assert.Throws<NotSupportedException>(() => bicConverter.ConvertFrom(123));
        Assert.Throws<NotSupportedException>(() => ibanConverter.ConvertFrom(null!));
        Assert.Throws<NotSupportedException>(() => bicConverter.ConvertFrom(null!));
    }
}
