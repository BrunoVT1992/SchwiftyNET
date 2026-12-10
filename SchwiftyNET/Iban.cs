using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// An IBAN validated for generic structure and check digits. Supply an
/// <see cref="IbanSpecification"/> to additionally validate its country-specific format.
/// National BBAN checksums are not yet verified.
/// </summary>
public sealed class Iban : IEquatable<Iban>, IComparable<Iban>
{
    public Iban(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = CodeNormalization.Normalize(value);
        Validate(Value);
        CountryCode = Value[..2];
        ChecksumDigits = Value.Substring(2, 2);
        Bban = new Bban(CountryCode, Value[4..]);
    }

    public string Value { get; }

    public string CountryCode { get; }

    public string ChecksumDigits { get; }

    public Bban Bban { get; }

    public int Length => Value.Length;

    public string Formatted => CodeFormatting.Group(Value);

    public static Iban Parse(string value) => new(value);

    public static Iban Parse(string value, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        var iban = new Iban(value);
        iban.Validate(specification);
        return iban;
    }

    public static bool TryParse(string? value, out Iban? iban)
    {
        iban = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            iban = new Iban(value);
            return true;
        }
        catch (IbanFormatException)
        {
            return false;
        }
    }

    public static bool TryParse(string? value, IbanSpecification specification, out Iban? iban)
    {
        ArgumentNullException.ThrowIfNull(specification);
        iban = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            iban = Parse(value, specification);
            return true;
        }
        catch (IbanFormatException)
        {
            return false;
        }
    }

    public static Iban FromBban(string countryCode, Bban bban)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bban);

        var country = CodeNormalization.Normalize(countryCode);
        if (!CodeNormalization.IsCountryCode(country))
        {
            throw new IbanFormatException("Country code must contain exactly two ASCII letters.");
        }

        if (!string.Equals(country, bban.CountryCode, StringComparison.Ordinal))
        {
            throw new IbanFormatException("The country code must match the BBAN country code.");
        }

        return new Iban(string.Concat(country, IbanCheckDigits.Calculate(country, bban.Value), bban.Value));
    }

    public static Iban FromBban(Bban bban, IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(bban);
        ArgumentNullException.ThrowIfNull(specification);

        var iban = FromBban(specification.CountryCode, bban);
        iban.Validate(specification);
        return iban;
    }

    public void Validate(IbanSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (!string.Equals(CountryCode, specification.CountryCode, StringComparison.Ordinal))
        {
            throw new IbanFormatException("The country code does not match the IBAN specification.");
        }

        if (Value.Length != specification.IbanLength || !specification.MatchesBban(Bban.Value))
        {
            throw new IbanFormatException("IBAN does not match the country specification.");
        }
    }

    public string GetComponent(IbanSpecification specification, BbanComponent component)
    {
        Validate(specification);
        return Bban.GetComponent(specification, component);
    }

    public Bank? FindBank(IbanSpecification specification, BankRegistry registry)
    {
        Validate(specification);
        return Bban.FindBank(specification, registry);
    }

    public string? FindBic(IbanSpecification specification, BankRegistry registry)
    {
        Validate(specification);
        return Bban.FindBic(specification, registry);
    }

    /// <summary>Returns the listed schemes, or an empty set when the BIC or its participation is unknown.</summary>
    public IReadOnlySet<SepaScheme> GetSepaSchemes(
        IbanSpecification specification,
        BankRegistry bankRegistry,
        SepaRegistry sepaRegistry)
    {
        Validate(specification);
        return Bban.GetSepaSchemes(specification, bankRegistry, sepaRegistry);
    }

    public bool Equals(Iban? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is Iban other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public static bool operator ==(Iban? left, Iban? right) => object.Equals(left, right);

    public static bool operator !=(Iban? left, Iban? right) => !object.Equals(left, right);

    public int CompareTo(Iban? other) =>
        other is null ? 1 : string.Compare(Value, other.Value, StringComparison.Ordinal);

    public override string ToString() => Value;

    private static void Validate(string value)
    {
        if (value.Length is < 15 or > 34
            || !CodeNormalization.IsCountryCode(value.AsSpan(0, Math.Min(value.Length, 2)))
            || value.Length < 5
            || !char.IsAsciiDigit(value[2])
            || !char.IsAsciiDigit(value[3])
            || !CodeNormalization.IsAsciiAlphaNumeric(value.AsSpan(4)))
        {
            throw new IbanFormatException("IBAN must contain 15 to 34 ASCII characters with a two-letter country code.");
        }

        if (!IbanCheckDigits.IsValid(value))
        {
            throw new IbanFormatException("IBAN check digits are invalid.");
        }
    }
}

public sealed class IbanFormatException : FormatException
{
    public IbanFormatException(string message) : base(message)
    {
    }
}
