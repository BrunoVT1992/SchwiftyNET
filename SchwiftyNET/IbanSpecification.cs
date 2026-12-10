using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

public sealed class IbanSpecification
{
    private readonly Regex _bbanPattern;

    public IbanSpecification(
        string countryCode,
        string bbanFormat,
        int bbanLength,
        string ibanFormat,
        int ibanLength,
        bool inSepaZone,
        IReadOnlyDictionary<BbanComponent, ComponentRange>? positions = null,
        IEnumerable<BbanComponent>? bicLookupComponents = null,
        IReadOnlyDictionary<string, string>? defaults = null,
        bool aspirational = false)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(bbanFormat);
        ArgumentException.ThrowIfNullOrWhiteSpace(ibanFormat);
        if (!CodeNormalization.IsCountryCode(countryCode.AsSpan()))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        if (bbanLength <= 0 || ibanLength != bbanLength + 4)
        {
            throw new ArgumentOutOfRangeException(nameof(bbanLength), "IBAN length must equal BBAN length plus four.");
        }

        _bbanPattern = CreateBbanPattern(bbanFormat, bbanLength);
        var positionCopy = positions is null
            ? new Dictionary<BbanComponent, ComponentRange>()
            : new Dictionary<BbanComponent, ComponentRange>(positions);
        if (positionCopy.Any(pair => !Enum.IsDefined(pair.Key) || pair.Value.End > bbanLength))
        {
            throw new ArgumentException("Component positions must have known types and fit within the BBAN length.", nameof(positions));
        }

        var lookupCopy = (bicLookupComponents ?? [BbanComponent.BankCode]).ToArray();
        if (lookupCopy.Any(component => !Enum.IsDefined(component)))
        {
            throw new ArgumentException("Lookup components must have known types.", nameof(bicLookupComponents));
        }

        var defaultCopy = defaults is null
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : new Dictionary<string, string>(defaults, StringComparer.Ordinal);
        if (defaultCopy.Any(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null))
        {
            throw new ArgumentException("Default values must have non-empty keys and non-null values.", nameof(defaults));
        }

        CountryCode = CodeNormalization.Normalize(countryCode);
        BbanFormat = bbanFormat;
        BbanLength = bbanLength;
        IbanFormat = ibanFormat;
        IbanLength = ibanLength;
        InSepaZone = inSepaZone;
        Positions = new ReadOnlyDictionary<BbanComponent, ComponentRange>(positionCopy);
        BicLookupComponents = Array.AsReadOnly(lookupCopy);
        Defaults = new ReadOnlyDictionary<string, string>(defaultCopy);
        Aspirational = aspirational;
    }

    public string CountryCode { get; }

    public string BbanFormat { get; }

    public int BbanLength { get; }

    public string IbanFormat { get; }

    public int IbanLength { get; }

    public bool InSepaZone { get; }

    public IReadOnlyDictionary<BbanComponent, ComponentRange> Positions { get; }

    public IReadOnlyList<BbanComponent> BicLookupComponents { get; }

    public IReadOnlyDictionary<string, string> Defaults { get; }

    public bool Aspirational { get; }

    public bool HasPositions => Positions.Values.Any(position => !position.IsEmpty);

    internal bool MatchesBban(string value) =>
        value.Length == BbanLength && _bbanPattern.IsMatch(value);

    private static Regex CreateBbanPattern(string format, int bbanLength)
    {
        var pattern = new StringBuilder(@"\A");
        var position = 0;
        while (position < format.Length)
        {
            var count = 0;
            var digitStart = position;
            while (position < format.Length && char.IsAsciiDigit(format[position]))
            {
                var digit = format[position++] - '0';
                if (count > (bbanLength - digit) / 10)
                {
                    throw new ArgumentException("BBAN format contains an invalid component length.", nameof(format));
                }

                count = count * 10 + digit;
            }

            if (position == digitStart || count == 0 || count > bbanLength)
            {
                throw new ArgumentException("BBAN format contains an invalid component length.", nameof(format));
            }

            var fixedLength = position < format.Length && format[position] == '!';
            if (fixedLength)
            {
                position++;
            }

            if (position >= format.Length)
            {
                throw new ArgumentException("BBAN format is missing a component type.", nameof(format));
            }

            pattern.Append(format[position++] switch
            {
                'n' => "[0-9]",
                'a' => "[A-Z]",
                'c' => "[A-Z0-9]",
                'e' => " ",
                _ => throw new ArgumentException("BBAN format contains an unknown component type.", nameof(format))
            });
            pattern.Append(fixedLength ? "{" : "{1,");
            pattern.Append(count);
            pattern.Append('}');
        }

        pattern.Append(@"\z");
        return new Regex(pattern.ToString(), RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    }
}
