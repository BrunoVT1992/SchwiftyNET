using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>
/// A normalized BIC with its basic structure validated. Country assignment and strict SWIFT
/// compliance are not yet checked.
/// </summary>
public sealed class Bic : IEquatable<Bic>, IComparable<Bic>
{
    public Bic(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        Value = CodeNormalization.Normalize(value);
        CanonicalValue = BicCode.Canonicalize(Value);
    }

    public string Value { get; }

    public string CanonicalValue { get; }

    public string BankCode => Value[..4];

    public string CountryCode => Value.Substring(4, 2);

    public string LocationCode => Value.Substring(6, 2);

    public string BranchCode => Value[8..];

    public int Length => Value.Length;

    public string Formatted => Value.Length == 8
        ? $"{BankCode} {CountryCode} {LocationCode}"
        : $"{BankCode} {CountryCode} {LocationCode} {BranchCode}";

    public static Bic Parse(string value) => new(value);

    public static bool TryParse(string? value, out Bic? bic)
    {
        bic = null;
        if (value is null)
        {
            return false;
        }

        try
        {
            bic = new Bic(value);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public bool Equals(Bic? other) =>
        other is not null && string.Equals(Value, other.Value, StringComparison.Ordinal);

    public override bool Equals(object? obj) => obj is Bic other && Equals(other);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Value);

    public static bool operator ==(Bic? left, Bic? right) => object.Equals(left, right);

    public static bool operator !=(Bic? left, Bic? right) => !object.Equals(left, right);

    public int CompareTo(Bic? other) =>
        other is null ? 1 : string.Compare(Value, other.Value, StringComparison.Ordinal);

    public override string ToString() => Value;
}
