using System.ComponentModel;
using System.Globalization;

namespace SchwiftyNET.Tools;

/// <summary>Converts IBANs to and from strings using generic structure and check-digit validation.</summary>
public sealed class IbanTypeConverter : TypeConverter
{
    /// <summary>Determines whether an IBAN can be converted from the specified source type.</summary>
    /// <param name="context">The optional type-descriptor context.</param>
    /// <param name="sourceType">The source type to convert from.</param>
    public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) =>
        sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

    /// <summary>Determines whether an IBAN can be converted to the specified destination type.</summary>
    /// <param name="context">The optional type-descriptor context.</param>
    /// <param name="destinationType">The destination type to convert to.</param>
    public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) =>
        destinationType == typeof(string) || base.CanConvertTo(context, destinationType);

    /// <summary>Converts a string to an IBAN, or delegates other source types to the base converter.</summary>
    /// <param name="context">The optional type-descriptor context.</param>
    /// <param name="culture">The optional culture supplied by the caller.</param>
    /// <param name="value">The value to convert.</param>
    public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) =>
        value is string text ? Iban.Parse(text) : base.ConvertFrom(context, culture, value);

    /// <summary>Converts an IBAN to its normalized string, or delegates other conversions to the base converter.</summary>
    /// <param name="context">The optional type-descriptor context.</param>
    /// <param name="culture">The optional culture supplied by the caller.</param>
    /// <param name="value">The value to convert.</param>
    /// <param name="destinationType">The destination type to convert to.</param>
    public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
    {
        ArgumentNullException.ThrowIfNull(destinationType);
        return destinationType == typeof(string) && value is Iban iban
            ? iban.Value
            : base.ConvertTo(context, culture, value, destinationType);
    }
}
