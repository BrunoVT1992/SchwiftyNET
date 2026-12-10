using SchwiftyNET.Extensions;

namespace SchwiftyNET;

/// <summary>Calculates and checks ISO 7064 IBAN check digits independently of country specifications.</summary>
public static class IbanCheckDigits
{
    /// <summary>Calculates the two IBAN check digits for a country code and BBAN.</summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="bban">The BBAN used to calculate the digits.</param>
    public static string Calculate(string countryCode, string bban)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bban);

        var country = countryCode.NormalizeCode();
        var basicBankAccountNumber = bban.NormalizeCode();

        if (!CountryCode.IsWellFormed(country))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        if (basicBankAccountNumber.Length == 0 || !basicBankAccountNumber.AsSpan().IsAsciiAlphaNumeric())
        {
            throw new ArgumentException("BBAN must contain only ASCII letters and digits.", nameof(bban));
        }

        var remainder = GetRemainder(string.Concat(basicBankAccountNumber, country, "00"));
        return (98 - remainder).ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Checks an IBAN's basic structure and canonical ISO 7064 check digits, not its country layout.</summary>
    /// <param name="iban">The IBAN whose check digits are to be checked.</param>
    public static bool IsValid(string iban)
    {
        ArgumentNullException.ThrowIfNull(iban);

        var normalized = iban.NormalizeCode();
        if (normalized.Length < 5
            || !CountryCode.IsWellFormed(normalized.AsSpan(0, 2))
            || !char.IsAsciiDigit(normalized[2])
            || !char.IsAsciiDigit(normalized[3])
            || normalized.AsSpan(2, 2).SequenceEqual("00")
            || normalized.AsSpan(2, 2).SequenceEqual("01")
            || normalized.AsSpan(2, 2).SequenceEqual("99")
            || !normalized.AsSpan(4).IsAsciiAlphaNumeric())
        {
            return false;
        }

        var rearranged = string.Concat(normalized.AsSpan(4), normalized.AsSpan(0, 4));
        return GetRemainder(rearranged) == 1;
    }

    /// <summary>Calculates the ISO 7064 MOD 97-10 remainder, or -1 for an invalid character.</summary>
    /// <param name="value">The rearranged uppercase alphanumeric characters to process.</param>
    private static int GetRemainder(ReadOnlySpan<char> value)
    {
        var remainder = 0;
        foreach (var character in value)
        {
            if (char.IsAsciiDigit(character))
            {
                remainder = (remainder * 10 + character - '0') % 97;
            }
            else if (character is >= 'A' and <= 'Z')
            {
                var number = character - 'A' + 10;
                remainder = (remainder * 10 + number / 10) % 97;
                remainder = (remainder * 10 + number % 10) % 97;
            }
            else
            {
                return -1;
            }
        }

        return remainder;
    }
}
