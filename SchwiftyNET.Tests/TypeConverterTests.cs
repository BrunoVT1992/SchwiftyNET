using System.ComponentModel;
using SchwiftyNET;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class TypeConverterTests
{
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
