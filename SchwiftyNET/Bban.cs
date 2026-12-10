using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// A normalized BBAN. Supply an <see cref="IbanSpecification"/> to validate
/// the country-specific structure; national checksums are not yet verified.
/// </summary>
public sealed class Bban : IEquatable<Bban>, IComparable<Bban>
{
    public Bban(string countryCode, string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(countryCode);
        ArgumentException.ThrowIfNullOrEmpty(value);

        CountryCode = CodeNormalization.Normalize(countryCode);
        Value = CodeNormalization.Normalize(value);
        if (!CodeNormalization.IsCountryCode(CountryCode))
        {
            throw new BbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (Value.Length == 0 || !CodeNormalization.IsAsciiAlphaNumeric(Value))
        {
            throw new BbanFormatException("BBAN must contain only ASCII letters and digits.");
        }
    }

    public string CountryCode { get; }

    public string Value { get; }

    public int Length => Value.Length;

    public string Formatted => CodeFormatting.Group(Value);

    public void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (!string.Equals(CountryCode, specification.CountryCode, StringComparison.Ordinal))
        {
            throw new BbanFormatException("The country code does not match the BBAN specification.");
        }

        if (!specification.MatchesBban(Value))
        {
            throw new BbanFormatException("BBAN does not match the country specification.");
        }
    }

    public string GetComponent(IbanSpecification specification, BbanComponent component)
    {
        Validate(specification);
        if (!Enum.IsDefined(component))
        {
            throw new ArgumentOutOfRangeException(nameof(component));
        }

        return specification.Positions.TryGetValue(component, out var range)
            ? Value.Substring(range.Start, range.Length)
            : string.Empty;
    }

    public Bank? FindBank(IbanSpecification specification, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.FindBank(CountryCode, GetBankLookupKey(specification));
    }

    public string? FindBic(IbanSpecification specification, BankRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return registry.FindBic(CountryCode, GetBankLookupKey(specification));
    }

    private string GetBankLookupKey(IbanSpecification specification)
    {
        Validate(specification);
        var components = specification.BicLookupComponents.Count == 0
            ? [BbanComponent.BankCode]
            : specification.BicLookupComponents;
        return string.Concat(components.Select(component => GetComponent(specification, component)));
    }

    public bool Equals(Bban? other) =>
        other is not null
        && string.Equals(CountryCode, other.CountryCode, StringComparison.Ordinal)
        && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is Bban other && Equals(other);

    public override int GetHashCode() => HashCode.Combine(CountryCode, Value);

    public static bool operator ==(Bban? left, Bban? right) => object.Equals(left, right);

    public static bool operator !=(Bban? left, Bban? right) => !object.Equals(left, right);

    public int CompareTo(Bban? other)
    {
        if (other is null)
        {
            return 1;
        }

        var countryComparison = string.Compare(CountryCode, other.CountryCode, StringComparison.Ordinal);
        return countryComparison != 0
            ? countryComparison
            : string.Compare(Value, other.Value, StringComparison.Ordinal);
    }

    public override string ToString() => Value;
}

public sealed class BbanFormatException : FormatException
{
    public BbanFormatException(string message) : base(message)
    {
    }
}
