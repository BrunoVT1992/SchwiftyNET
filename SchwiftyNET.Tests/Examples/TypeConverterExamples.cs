using System.ComponentModel;
using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Type converters".</summary>
public sealed class TypeConverterExamples
{
    /// <summary>The IBAN converter is attached to <see cref="Iban"/> and converts from and to strings.</summary>
    [Fact]
    public void IbanConverterConvertsFromAndToStrings()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Iban));

        var iban = Assert.IsType<Iban>(converter.ConvertFromInvariantString("de89 3704 0044 0532 0130 00"));

        Assert.IsType<IbanTypeConverter>(converter);
        Assert.Equal("DE89370400440532013000", iban.Value);
        Assert.Equal("DE89370400440532013000", converter.ConvertToInvariantString(iban));
    }

    /// <summary>The BIC converter is attached to <see cref="Bic"/> and converts from and to strings.</summary>
    [Fact]
    public void BicConverterConvertsFromAndToStrings()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Bic));

        var bic = Assert.IsType<Bic>(converter.ConvertFromInvariantString("cobadeffxxx"));

        Assert.IsType<BicTypeConverter>(converter);
        Assert.Equal("COBADEFFXXX", bic.Value);
        Assert.Equal("COBADEFFXXX", converter.ConvertToInvariantString(bic));
    }

    /// <summary>
    /// The converters parse with <c>Iban.Parse</c> and <c>Bic.Parse</c>: an IBAN is not checked against its country
    /// layout, while a BIC with an unassigned country is rejected. Invalid text throws the usual format exceptions.
    /// </summary>
    [Fact]
    public void ConvertersUseIbanParseAndBicParse()
    {
        var ibanConverter = TypeDescriptor.GetConverter(typeof(Iban));
        var bicConverter = TypeDescriptor.GetConverter(typeof(Bic));

        Assert.Throws<IbanFormatException>(() => ibanConverter.ConvertFromInvariantString("DE00370400440532013000"));
        Assert.Throws<FormatException>(() => bicConverter.ConvertFromInvariantString("COBADEF"));
        Assert.Throws<FormatException>(() => bicConverter.ConvertFromInvariantString("COBAZZFF"));
        Assert.Equal("ZZ49010000000000000", ((Iban)ibanConverter.ConvertFromInvariantString("ZZ49010000000000000")!).Value);
    }
}
