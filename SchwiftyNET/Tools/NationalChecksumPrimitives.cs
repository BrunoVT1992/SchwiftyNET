using System.Globalization;
using System.Numerics;
using System.Text;

namespace SchwiftyNET.Tools;

/// <summary>Provides the shared numerical primitives used by the pinned national-checksum algorithms.</summary>
public static class NationalChecksumPrimitives
{
    /// <summary>Expands uppercase ASCII letters to 10 through 35 and parses the resulting decimal integer.</summary>
    /// <param name="value">The nonempty uppercase ASCII alphanumeric value to expand.</param>
    public static BigInteger Numerify(string value) =>
        BigInteger.Parse(Expand(value), CultureInfo.InvariantCulture);

    /// <summary>Formats a post-processed modulus remainder with a minimum number of decimal digits.</summary>
    /// <param name="number">The integer whose nonnegative remainder is required.</param>
    /// <param name="modulus">The positive modulus.</param>
    /// <param name="postProcess">The function applied to the remainder.</param>
    /// <param name="minimumDigits">The positive minimum width of the decimal result.</param>
    public static string Iso7064(BigInteger number, int modulus, Func<int, int> postProcess, int minimumDigits = 2)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(modulus);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minimumDigits);
        ArgumentNullException.ThrowIfNull(postProcess);
        var remainder = (int)((number % modulus + modulus) % modulus);
        return postProcess(remainder).ToString("D" + minimumDigits.ToString(CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture);
    }

    /// <summary>Returns a weighted decimal-digit sum modulo a positive modulus, stopping at the shorter input.</summary>
    /// <param name="value">The decimal digits to weight.</param>
    /// <param name="modulus">The positive modulus.</param>
    /// <param name="weights">The finite or repeating sequence of integer weights.</param>
    public static int Weighted(IEnumerable<char> value, int modulus, IEnumerable<int> weights)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(weights);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(modulus);
        using var digits = value.GetEnumerator();
        using var factors = weights.GetEnumerator();
        var sum = BigInteger.Zero;
        while (digits.MoveNext() && factors.MoveNext())
        {
            if (!char.IsAsciiDigit(digits.Current))
            {
                throw new ArgumentException("Weighted input must contain ASCII decimal digits.", nameof(value));
            }
            sum += (BigInteger)factors.Current * (digits.Current - '0');
        }
        return (int)((sum % modulus + modulus) % modulus);
    }

    /// <summary>Calculates a Luhn check digit after expanding uppercase ASCII letters to decimal numbers.</summary>
    /// <param name="value">The nonempty uppercase ASCII alphanumeric body, excluding the check digit.</param>
    public static string Luhn(string value)
    {
        var numerical = Expand(value);
        var sum = 0;
        for (var index = numerical.Length - 1; index >= 0; index--)
        {
            var digit = (numerical[index] - '0') * (2 - (numerical.Length - 1 - index) % 2);
            sum = (sum + digit / 10 + digit % 10) % 10;
        }
        return ((10 - sum) % 10).ToString(CultureInfo.InvariantCulture);
    }

    private static string Expand(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        var result = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (char.IsAsciiDigit(character))
            {
                result.Append(character);
            }
            else if (character is >= 'A' and <= 'Z')
            {
                result.Append((character - 'A' + 10).ToString(CultureInfo.InvariantCulture));
            }
            else
            {
                throw new ArgumentException("Input must contain uppercase ASCII letters and digits.", nameof(value));
            }
        }
        return result.ToString();
    }
}
