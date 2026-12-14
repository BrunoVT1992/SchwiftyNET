using System.Collections.Frozen;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Text;
using SchwiftyNET.Extensions;

namespace SchwiftyNET.Tools;

/// <summary>Calculates, validates and repairs national checksums without changing ordinary IBAN or BBAN parsing.</summary>
public static class NationalChecksum
{
    private static readonly FrozenSet<string> DefaultCountries =
        new[] { "BA", "BE", "CZ", "EE", "ES", "FI", "FR", "IS", "IT", "MC", "ME", "MK",
            "MR", "NO", "PL", "PT", "RS", "SI", "SK", "SM", "TL", "TN", "XK" }
        .ToFrozenSet(StringComparer.Ordinal);
    private static readonly IReadOnlyList<string> DefaultMethods = Array.AsReadOnly(new[] { "default" });
    private static readonly int[] ItalianOdds =
        [1, 0, 5, 7, 9, 13, 15, 17, 19, 21, 2, 4, 18, 20, 11, 3, 6, 8, 12, 14, 16, 10, 22, 25, 24, 23];

    /// <summary>Returns the immutable method identifiers registered for a country, or an empty list when none are registered.</summary>
    /// <param name="countryCode">The two-letter country code.</param>
    public static IReadOnlyList<string> GetAlgorithms(string countryCode)
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        return country == "DE" ? GermanNationalChecksum.Methods :
            DefaultCountries.Contains(country) ? DefaultMethods : Array.Empty<string>();
    }

    /// <summary>Calculates the selected national check digits; embedded-checksum algorithms may return an empty string.</summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="components">The named component values consumed by the country's algorithm, preserving leading zeros.</param>
    /// <param name="algorithm">The registered method identifier, or default for countries with a common method.</param>
    public static string Calculate(string countryCode, IReadOnlyDictionary<BbanComponent, string> components,
        string algorithm = "default")
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        var method = NormalizeMethod(algorithm);
        ArgumentNullException.ThrowIfNull(components);
        if (!GetAlgorithms(country).Contains(method, StringComparer.Ordinal))
        {
            throw new NotSupportedException($"National checksum method {country}:{method} is not registered.");
        }
        if (country == "DE")
        {
            return GermanNationalChecksum.Calculate(method, Component(components, BbanComponent.AccountCode),
                components.ContainsKey(BbanComponent.BankCode) ? Component(components, BbanComponent.BankCode) : "");
        }
        var values = AcceptedComponents(country).Select(component => Component(components, component)).ToArray();
        var joined = string.Concat(values);
        switch (country)
        {
            case "BE":
                return NationalChecksumPrimitives.Iso7064(NationalChecksumPrimitives.Numerify(joined), 97,
                    remainder => remainder == 0 ? 97 : remainder);
            case "FR":
            case "MC":
                return NationalChecksumPrimitives.Iso7064(
                    89 * FrenchNumber(values[0]) + 15 * FrenchNumber(values[1]) + 3 * FrenchNumber(values[2]),
                    97, remainder => 97 - remainder);
            case "MR":
            case "TN":
                return NationalChecksumPrimitives.Iso7064(NationalChecksumPrimitives.Numerify(joined) * 100,
                    97, remainder => 97 - remainder);
            case "CZ":
            case "SK":
                return "";
            case "EE":
                return Digit((10 - NationalChecksumPrimitives.Weighted(joined.Reverse(), 10,
                    Repeat([7, 3, 1]))) % 10);
            case "FI":
                return NationalChecksumPrimitives.Luhn(joined);
            case "IS":
                var remainder = NationalChecksumPrimitives.Weighted(joined, 11, [3, 2, 7, 6, 5, 4, 3, 2]);
                return Digit(remainder == 0 ? 0 : 11 - remainder);
            case "IT":
            case "SM":
                var sum = 0;
                for (var index = 0; index < joined.Length; index++)
                {
                    var number = char.IsAsciiDigit(joined[index]) ? joined[index] - '0' : joined[index] - 'A';
                    sum = (sum + (index % 2 == 0 ? ItalianOdds[number] : number)) % 26;
                }
                return ((char)('A' + sum % 26)).ToString();
            case "NO":
                var digit = 11 - NationalChecksumPrimitives.Weighted(joined, 11, [5, 4, 3, 2, 7, 6, 5, 4, 3, 2]);
                if (digit == 10)
                {
                    throw new BbanFormatException("The Norwegian account has no valid national check digit.");
                }
                return Digit(digit % 11);
            case "PL":
                return Digit((10 - NationalChecksumPrimitives.Weighted(joined, 10, [3, 9, 7, 1, 3, 9, 7])) % 10);
            case "ES":
                return Digit(SpanishDigit(11 - NationalChecksumPrimitives.Weighted(values[0] + values[1], 11,
                    [4, 8, 5, 10, 9, 7, 3, 6]))) +
                    Digit(SpanishDigit(11 - NationalChecksumPrimitives.Weighted(values[2], 11,
                        [1, 2, 4, 8, 5, 10, 9, 7, 3, 6])));
            default:
                return NationalChecksumPrimitives.Iso7064(NationalChecksumPrimitives.Numerify(joined) * 100,
                    97, remainder => 98 - remainder);
        }
    }

    /// <summary>Checks the selected national method, including algorithms whose digits are embedded in a component.</summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="components">The component values consumed by the algorithm.</param>
    /// <param name="expected">The separate national check digits, or an empty string for embedded-checksum algorithms.</param>
    /// <param name="algorithm">The registered method identifier.</param>
    public static bool IsValid(string countryCode, IReadOnlyDictionary<BbanComponent, string> components,
        string expected, string algorithm = "default")
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        var method = NormalizeMethod(algorithm);
        ArgumentNullException.ThrowIfNull(components);
        ArgumentNullException.ThrowIfNull(expected);
        if (!GetAlgorithms(country).Contains(method, StringComparer.Ordinal))
        {
            throw new NotSupportedException($"National checksum method {country}:{method} is not registered.");
        }
        if (country == "DE")
        {
            return GermanNationalChecksum.IsValid(method, Component(components, BbanComponent.AccountCode),
                components.ContainsKey(BbanComponent.BankCode) ? Component(components, BbanComponent.BankCode) : "");
        }
        if (country is "CZ" or "SK")
        {
            return NationalChecksumPrimitives.Weighted(Component(components, BbanComponent.BranchCode), 11,
                [10, 5, 8, 4, 2, 1]) == 0 &&
                NationalChecksumPrimitives.Weighted(Component(components, BbanComponent.AccountCode), 11,
                    [6, 3, 7, 9, 10, 5, 8, 4, 2, 1]) == 0;
        }
        if (country == "IS")
        {
            var holder = Component(components, BbanComponent.AccountHolderId);
            if (holder.Length != 10)
            {
                throw new ArgumentException("The Icelandic account holder identifier must contain ten digits.", nameof(components));
            }
            return Calculate(country, components, method) == holder[8].ToString();
        }
        return Calculate(country, components, method) == expected.NormalizeCode();
    }

    /// <summary>Validates a structurally valid BBAN using the highest-ranked bank's checksum method, reporting unavailable verification explicitly.</summary>
    /// <param name="bban">The BBAN whose national checksum is requested.</param>
    /// <param name="specification">The matching country specification and component positions.</param>
    /// <param name="bankRegistry">The registry used to select bank-specific methods, or null to use the built-in registry.</param>
    public static NationalChecksumStatus Validate(Bban bban, IbanSpecification specification, BankRegistry? bankRegistry = null)
    {
        ArgumentNullException.ThrowIfNull(bban);
        ArgumentNullException.ThrowIfNull(specification);
        bankRegistry ??= BankRegistry.Default;
        bban.Validate(specification);
        var bank = bban.FindBank(specification, bankRegistry);
        var country = bban.CountryCode.Value;
        var method = NormalizeMethod(bank?.ChecksumAlgorithm ?? "default");
        if (!GetAlgorithms(country).Contains(method, StringComparer.Ordinal))
        {
            if (country == "DE" && bank is null)
            {
                return NationalChecksumStatus.UnknownBank;
            }
            return method == "default" && GetAlgorithms(country).Count == 0 &&
                (!specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var range) || range.Length == 0)
                ? NationalChecksumStatus.NotApplicable : NationalChecksumStatus.UnsupportedAlgorithm;
        }
        var components = Enum.GetValues<BbanComponent>().ToDictionary(component => component,
            component => bban.GetComponent(specification, component));
        try
        {
            return IsValid(country, components, components[BbanComponent.NationalChecksumDigits], method)
                ? NationalChecksumStatus.Valid : NationalChecksumStatus.Invalid;
        }
        catch (BbanFormatException)
        {
            return NationalChecksumStatus.Invalid;
        }
    }

    /// <summary>
    /// Repairs embedded national check digits in a copy of the components. Separate checksum fields
    /// are left unchanged; use <see cref="Calculate"/> to calculate them. Unsupported methods and
    /// malformed inputs throw rather than being reported as an unsolvable checksum.
    /// </summary>
    /// <param name="countryCode">The two-letter country code.</param>
    /// <param name="components">The complete, padded component bodies consumed by the selected method.</param>
    /// <param name="solution">Receives an immutable component copy, or null when embedded digits cannot be solved.</param>
    /// <param name="algorithm">The registered method identifier.</param>
    /// <returns>True when embedded digits are solved or no embedded repair is required; false when no solution exists.</returns>
    public static bool TrySolve(string countryCode, IReadOnlyDictionary<BbanComponent, string> components,
        [NotNullWhen(true)] out IReadOnlyDictionary<BbanComponent, string>? solution, string algorithm = "default")
    {
        var country = CountryCode.Normalize(countryCode, nameof(countryCode));
        var method = NormalizeMethod(algorithm);
        ArgumentNullException.ThrowIfNull(components);
        if (!GetAlgorithms(country).Contains(method, StringComparer.Ordinal))
        {
            throw new NotSupportedException($"National checksum method {country}:{method} is not registered.");
        }
        var values = new Dictionary<BbanComponent, string>();
        foreach (var component in components.Keys)
        {
            if (!Enum.IsDefined(component))
            {
                throw new ArgumentOutOfRangeException(nameof(components), "An unknown component was supplied.");
            }
            values.Add(component, Component(components, component));
        }
        solution = null;
        if (country == "DE")
        {
            var account = GermanNationalChecksum.Solve(method, Component(values, BbanComponent.AccountCode),
                values.ContainsKey(BbanComponent.BankCode) ? Component(values, BbanComponent.BankCode) : "");
            if (account is null)
            {
                return false;
            }
            values[BbanComponent.AccountCode] = account;
        }
        else
        {
            foreach (var component in AcceptedComponents(country))
            {
                _ = Component(values, component);
            }
            if (country is "CZ" or "SK")
            {
                var branch = SolveTrailingDigit(values[BbanComponent.BranchCode], [10, 5, 8, 4, 2, 1]);
                var account = SolveTrailingDigit(values[BbanComponent.AccountCode], [6, 3, 7, 9, 10, 5, 8, 4, 2, 1]);
                if (branch is null || account is null)
                {
                    return false;
                }
                values[BbanComponent.BranchCode] = branch;
                values[BbanComponent.AccountCode] = account;
            }
            else if (country == "IS")
            {
                var holder = values[BbanComponent.AccountHolderId];
                if (holder.Length != 10 || holder.Any(character => !char.IsAsciiDigit(character)))
                {
                    throw new ArgumentException("The Icelandic account holder identifier must contain ten digits.", nameof(components));
                }
                var digit = Calculate(country, values, method);
                if (digit.Length != 1)
                {
                    return false;
                }
                values[BbanComponent.AccountHolderId] = holder[..8] + digit + holder[9..];
            }
        }
        solution = new ReadOnlyDictionary<BbanComponent, string>(values);
        return true;
    }

    private static string? SolveTrailingDigit(string code, int[] weights)
    {
        if (code.Length != weights.Length || code.Any(character => !char.IsAsciiDigit(character)))
        {
            throw new ArgumentException($"The component must contain {weights.Length} digits.", nameof(code));
        }
        for (var digit = '0'; digit <= '9'; digit++)
        {
            var candidate = code[..^1] + digit;
            if (NationalChecksumPrimitives.Weighted(candidate, 11, weights) == 0)
            {
                return candidate;
            }
        }
        return null;
    }

    internal static BbanComponent[] AcceptedComponents(string country, string method = "default") => country switch
    {
        "DE" => GermanNationalChecksum.NeedsBankCode(method)
            ? [BbanComponent.BankCode, BbanComponent.AccountCode] : [BbanComponent.AccountCode],
        "CZ" or "SK" or "EE" => [BbanComponent.BranchCode, BbanComponent.AccountCode],
        "FI" or "NO" => [BbanComponent.BankCode, BbanComponent.AccountCode],
        "IS" => [BbanComponent.AccountHolderId],
        "PL" => [BbanComponent.BankCode, BbanComponent.BranchCode],
        _ => [BbanComponent.BankCode, BbanComponent.BranchCode, BbanComponent.AccountCode]
    };

    private static string Component(IReadOnlyDictionary<BbanComponent, string> components, BbanComponent component)
    {
        if (!components.TryGetValue(component, out var value))
        {
            throw new ArgumentException($"Required component {component} was not supplied.", nameof(components));
        }
        if (value is null)
        {
            throw new ArgumentException($"Component {component} cannot be null.", nameof(components));
        }
        var normalized = value.NormalizeCode();
        if (normalized.Any(character => !char.IsAsciiLetterOrDigit(character)))
        {
            throw new ArgumentException($"Component {component} must contain ASCII letters and digits.", nameof(components));
        }
        return normalized;
    }

    internal static string NormalizeMethod(string algorithm)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(algorithm);
        var method = algorithm.NormalizeCode();
        return method == "DEFAULT" ? "default" : method;
    }

    private static BigInteger FrenchNumber(string value)
    {
        ArgumentException.ThrowIfNullOrEmpty(value);
        var digits = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            digits.Append(char.IsAsciiDigit(character) ? character :
                (char)('0' + (character < 'S' ? (character - 'A') % 9 + 1 : character - 'A' - 16)));
        }
        return BigInteger.Parse(digits.ToString(), CultureInfo.InvariantCulture);
    }

    private static IEnumerable<int> Repeat(int[] weights)
    {
        while (true)
        {
            foreach (var weight in weights)
            {
                yield return weight;
            }
        }
    }

    private static string Digit(int value) => value.ToString(CultureInfo.InvariantCulture);
    private static int SpanishDigit(int value) => value == 11 ? 0 : value == 10 ? 1 : value;
}
