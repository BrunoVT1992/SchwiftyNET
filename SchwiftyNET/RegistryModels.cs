using System.Collections.Frozen;
using System.Collections.ObjectModel;
using System.Text;
using System.Text.RegularExpressions;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

public enum BankStatus
{
    Active,
    Merged,
    Closed,
    Delisted
}

public enum BbanComponent
{
    AccountId,
    AccountType,
    AccountCode,
    AccountHolderId,
    CurrencyCode,
    BankCode,
    BranchCode,
    NationalChecksumDigits
}

public enum SepaScheme
{
    CreditTransfer,
    CoreDirectDebit,
    BusinessToBusinessDirectDebit,
    CardClearing
}

public static class SepaSchemeCodes
{
    public static string ToCode(SepaScheme scheme) => scheme switch
    {
        SepaScheme.CreditTransfer => "SCT",
        SepaScheme.CoreDirectDebit => "COR",
        SepaScheme.BusinessToBusinessDirectDebit => "B2B",
        SepaScheme.CardClearing => "SCC",
        _ => throw new ArgumentOutOfRangeException(nameof(scheme))
    };

    public static bool TryParse(string? code, out SepaScheme scheme)
    {
        if (code is null)
        {
            scheme = default;
            return false;
        }

        switch (CodeNormalization.Normalize(code))
        {
            case "SCT":
                scheme = SepaScheme.CreditTransfer;
                return true;
            case "COR":
                scheme = SepaScheme.CoreDirectDebit;
                return true;
            case "B2B":
                scheme = SepaScheme.BusinessToBusinessDirectDebit;
                return true;
            case "SCC":
                scheme = SepaScheme.CardClearing;
                return true;
            default:
                scheme = default;
                return false;
        }
    }
}

public readonly record struct ComponentRange
{
    public ComponentRange(int start, int end)
    {
        if (start < 0 || end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Component positions must be non-negative and ordered.");
        }

        Start = start;
        End = end;
    }

    public int Start { get; }

    public int End { get; }

    public int Length => End - Start;

    public bool IsEmpty => Start == 0 && End == 0;
}

public sealed record Bank
{
    public Bank(
        string countryCode,
        string bankCode,
        string? bic,
        string name,
        string? shortName = null,
        bool primary = false,
        string checksumAlgorithm = "default",
        BankStatus status = BankStatus.Active,
        string? successorBankCode = null,
        string? legacyName = null,
        string? legacyBic = null)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bankCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(checksumAlgorithm);
        if (!CodeNormalization.IsCountryCode(countryCode.AsSpan()))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        CountryCode = CodeNormalization.Normalize(countryCode);
        BankCode = bankCode;
        Bic = bic;
        Name = name;
        ShortName = shortName;
        Primary = primary;
        ChecksumAlgorithm = checksumAlgorithm;
        Status = status;
        SuccessorBankCode = successorBankCode;
        LegacyName = legacyName;
        LegacyBic = legacyBic;
    }

    public string CountryCode { get; }

    public string BankCode { get; }

    public string? Bic { get; }

    public string Name { get; }

    public string? ShortName { get; }

    public bool Primary { get; }

    public string ChecksumAlgorithm { get; }

    public BankStatus Status { get; }

    public string? SuccessorBankCode { get; }

    public string? LegacyName { get; }

    public string? LegacyBic { get; }
}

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

public sealed record SepaRegistryEntry
{
    public SepaRegistryEntry(string bic, IEnumerable<SepaScheme> schemes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bic);
        ArgumentNullException.ThrowIfNull(schemes);

        Bic = CodeNormalization.Normalize(bic);
        Schemes = schemes.ToFrozenSet();
        if (Schemes.Any(scheme => !Enum.IsDefined(scheme)))
        {
            throw new ArgumentOutOfRangeException(nameof(schemes));
        }
    }

    public string Bic { get; }

    public IReadOnlySet<SepaScheme> Schemes { get; }
}
