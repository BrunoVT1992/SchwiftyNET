using SchwiftyNET.Tools;

namespace SchwiftyNET;

public static class IbanCheckDigits
{
    public static string Calculate(string countryCode, string bban)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bban);

        var country = CodeNormalization.Normalize(countryCode);
        var basicBankAccountNumber = CodeNormalization.Normalize(bban);

        if (country.Length != 2 || !IsAsciiLetters(country))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        if (basicBankAccountNumber.Length == 0 || !IsAsciiAlphaNumeric(basicBankAccountNumber))
        {
            throw new ArgumentException("BBAN must contain only ASCII letters and digits.", nameof(bban));
        }

        var remainder = GetRemainder(string.Concat(basicBankAccountNumber, country, "00"));
        return (98 - remainder).ToString("D2", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static bool IsValid(string iban)
    {
        ArgumentNullException.ThrowIfNull(iban);

        var normalized = CodeNormalization.Normalize(iban);
        if (normalized.Length < 5
            || !IsAsciiLetters(normalized.AsSpan(0, 2))
            || !char.IsAsciiDigit(normalized[2])
            || !char.IsAsciiDigit(normalized[3])
            || normalized.AsSpan(2, 2).SequenceEqual("00")
            || normalized.AsSpan(2, 2).SequenceEqual("01")
            || normalized.AsSpan(2, 2).SequenceEqual("99")
            || !IsAsciiAlphaNumeric(normalized.AsSpan(4)))
        {
            return false;
        }

        var rearranged = string.Concat(normalized.AsSpan(4), normalized.AsSpan(0, 4));
        return GetRemainder(rearranged) == 1;
    }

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

    private static bool IsAsciiLetters(ReadOnlySpan<char> value)
    {
        foreach (var character in value)
        {
            if (character is < 'A' or > 'Z')
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsAsciiAlphaNumeric(ReadOnlySpan<char> value)
    {
        foreach (var character in value)
        {
            if (!char.IsAsciiLetterOrDigit(character))
            {
                return false;
            }
        }

        return true;
    }
}
