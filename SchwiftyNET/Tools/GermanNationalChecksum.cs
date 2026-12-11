namespace SchwiftyNET.Tools;

internal static partial class GermanNationalChecksum
{
    private static readonly IReadOnlyList<string> RegisteredMethods = Array.AsReadOnly(
    [
        "00", "01", "02", "03", "04", "05", "06", "07", "08", "09", "10", "11",
        "13", "14", "15", "16", "17", "18", "19", "20", "21", "22", "23", "24",
        "25", "26", "27", "28", "29", "30", "31", "32", "33", "34", "38", "40",
        "41", "42", "43", "44", "46", "47", "48", "49", "50", "51", "53", "56",
        "57", "58", "59", "60", "61", "63", "64", "65", "66", "67", "68", "71",
        "74", "75", "76", "78", "81", "88", "91", "92", "93", "94", "95", "96",
        "98", "99", "A2", "A3", "A4", "A5", "A6", "A7", "A8", "B1", "B2", "B3",
        "B5", "B6", "B7", "B8", "C0", "C1", "C2", "C3", "C5", "C7", "C8", "C9",
        "D0", "D2", "D6", "D7", "D8", "E0", "E3", "E4"
    ]);

    internal static IReadOnlyList<string> Methods => RegisteredMethods;

    internal static string Calculate(string method, string accountCode, string bankCode)
    {
        ValidateMethod(method);
        ValidateAccountCode(accountCode);
        if (NeedsBankCode(method))
        {
            ValidateBankCode(bankCode);
        }

        if (TryCalculate(method, accountCode, bankCode, out var digit))
        {
            return digit;
        }

        throw new BbanFormatException($"German checksum method {method} has no check digit for this account code.");
    }

    internal static bool IsValid(string method, string accountCode, string bankCode)
    {
        ValidateMethod(method);
        ValidateAccountCode(accountCode);
        if (NeedsBankCode(method))
        {
            ValidateBankCode(bankCode);
        }

        return IsValidCore(method, accountCode, bankCode);
    }

    private static void ValidateMethod(string method)
    {
        ArgumentNullException.ThrowIfNull(method);
        if (!RegisteredMethods.Contains(method, StringComparer.Ordinal))
        {
            throw new NotSupportedException($"German checksum method '{method}' is not registered.");
        }
    }

    private static void ValidateAccountCode(string accountCode)
    {
        ArgumentNullException.ThrowIfNull(accountCode);
        if (accountCode.Length != 10 || accountCode.Any(c => c is < '0' or > '9'))
        {
            throw new BbanFormatException("German account code must contain exactly 10 ASCII digits.");
        }
    }

    private static void ValidateBankCode(string bankCode)
    {
        ArgumentNullException.ThrowIfNull(bankCode);
        if (bankCode.Length != 8 || bankCode.Any(c => c is < '0' or > '9'))
        {
            throw new BbanFormatException("German bank code must contain exactly 8 ASCII digits.");
        }
    }

    internal static bool NeedsBankCode(string method) => method is "53" or "B6" or "C0";

    private static bool TryCalculate(string method, string account, string bank, out string digit)
    {
        digit = string.Empty;
        switch (method)
        {
            case "09":
            case "57-v4":
                return true;
            case "08":
                return Number(account) < 60_000 || TryWeighted("00", account, out digit);
            case "59":
                return Number(account) < 100_000_000 || TryWeighted("00", account, out digit);
            case "13":
            case "50":
            case "63":
            case "66":
            case "68":
            case "76":
                return TryWeighted(method, account, out digit);
            case "27":
                return Number(account) >= 1_000_000_000
                    ? TryCalculate("29", account, bank, out digit)
                    : TryWeighted("00", account, out digit);
            case "29":
                digit = TransformationDigit(account);
                return true;
            case "51":
            case "81":
            case "A4":
            case "A8":
            case "B2":
            case "B3":
            case "B7":
            case "C1":
            case "C3":
            case "C5":
            case "D0":
            case "75":
                return TryCalculate(SelectedMethod(method, account), account, bank, out digit);
            case "53":
                return TryCalculate53(account, bank, out digit);
            case "41":
                return TryWeighted(account[3] == '9' ? "41-special" : "00", account, out digit);
            case "57":
                return TryCalculate(SelectedMethod57(account), account, bank, out digit);
            case "78":
                return Number(account) is >= 10_000_000 and < 100_000_000
                    || TryWeighted("00", account, out digit);
            case "26":
                return TryWeighted("26", account.StartsWith("00", StringComparison.Ordinal)
                    ? account[2..] + "00"
                    : account, out digit);
            case "B6":
                return TryCalculate(Number(account[..5]) is >= 2691 and <= 2699 || account[0] != '0'
                    ? "20"
                    : "53", account, bank, out digit);
            case "C0":
                return HasTwoLeadingZeros(account)
                    ? TryEser(bank[4..8] + account[2], account[4..].TrimStart('0'), out digit)
                    : TryWeighted("20", account, out digit);
            case "D8":
                if (Number(account) is >= 10_000_000 and < 100_000_000) return true;
                return Number(account) >= 1_000_000_000 && TryWeighted("00", account, out digit);
            case "49": return TryWeighted("00", account, out digit);
            case "A2": return TryWeighted("00", account, out digit);
            case "A3": return TryWeighted("00", account, out digit);
            case "A5": return TryWeighted("00", account, out digit);
            case "A7": return TryWeighted("00", account, out digit);
            case "B1": return TryWeighted("05", account, out digit);
            case "B5": return TryWeighted("05", account, out digit);
            case "B8": return TryWeighted("20", account, out digit);
            case "C2": return TryWeighted("22", account, out digit);
            case "C7": return TryWeighted("63", account, out digit);
            case "C8": return TryWeighted("00", account, out digit);
            case "C9": return TryWeighted("00", account, out digit);
            case "D2": return TryWeighted("95", account, out digit);
            case "D6": return TryWeighted("07", account, out digit);
            case "E3": return TryWeighted("00", account, out digit);
            case "E4": return TryWeighted("02", account, out digit);
            case "74": return TryWeighted("00", account, out digit);
            case "91": return TryWeighted("91-1", account, out digit);
            case "93": return TryWeighted("93-1", account, out digit);
            case "96": return TryWeighted("19", account, out digit);
            case "98": return TryWeighted("98-first", account, out digit);
            default:
                return TryWeighted(method, account, out digit);
        }
    }

    private static bool IsValidCore(string method, string account, string bank)
    {
        switch (method)
        {
            case "09": return true;
            case "08": return Number(account) < 60_000 || IsValidCore("00", account, bank);
            case "59": return Number(account) < 100_000_000 || IsValidCore("00", account, bank);
            case "13":
                return WeightedValid("13", account)
                    || (account.StartsWith("00", StringComparison.Ordinal)
                        && WeightedValid("13", account[2..] + "00"));
            case "16":
            case "23":
                return WeightedValid(method, account, true);
            case "25":
                return WeightedValid("25", account, true);
            case "27":
                return IsValidCore(Number(account) >= 1_000_000_000 ? "29" : "00", account, bank);
            case "29":
                return TransformationDigit(account) == account[9].ToString();
            case "41":
                return WeightedValid(account[3] == '9' ? "41-special" : "00", account);
            case "50":
                return WeightedValid("50", account)
                    || (account.StartsWith("000", StringComparison.Ordinal)
                        && WeightedValid("50", account[3..] + "000"));
            case "51":
                return IsValidSelected("51", account, bank);
            case "53":
                return IsValid53(account, bank);
            case "56":
                return WeightedValid("56", account);
            case "57":
                return IsValid57(account);
            case "63":
                return account[0] == '0' &&
                    (WeightedValid("63", account)
                     || (account.StartsWith("000", StringComparison.Ordinal)
                         && WeightedValid("63", account[2..] + "00")));
            case "66":
                return account[0] == '0' && (account[1] == '9' || WeightedValid("66", account));
            case "68":
                if (Number(account) is >= 400_000_000 and <= 499_999_999) return true;
                if (WeightedValid("68", account)) return true;
                return WeightedValid("68", account[..2] + "00" + account[4..]);
            case "74":
                return Fallback(account, ["74-first", "04"]);
            case "75":
                return IsValidSelected("75", account, bank);
            case "76":
                return IsValid76(account);
            case "78":
                return Number(account) is >= 10_000_000 and < 100_000_000 || IsValidCore("00", account, bank);
            case "81":
                return IsValidSelected("81", account, bank);
            case "91":
                return Fallback(account, ["91-1", "91-2", "91-3", "91-4"]);
            case "93":
                return Fallback(account, ["93-1", "93-2"]);
            case "95":
                return IsException95(account) || WeightedValid("06", account);
            case "96":
                return Fallback(account, ["19", "00", "96-range"]);
            case "98":
                return Fallback(account, ["98-first", "32"]);
            case "99":
                return Number(account) is >= 396_000_000 and <= 499_999_999 || WeightedValid("06", account);
            case "49": return Fallback(account, ["00", "01"]);
            case "A2": return Fallback(account, ["00", "04"]);
            case "A3": return Fallback(account, ["00", "10"]);
            case "A4": return IsValidSelected("A4", account, bank);
            case "A5": return Fallback(account, account[0] == '9' ? ["00"] : ["00", "10"]);
            case "A6": return IsValidCore(account[1] == '8' ? "00" : "01", account, bank);
            case "A7": return Fallback(account, ["00", "03"]);
            case "A8": return IsValidSelected("A8", account, bank);
            case "B1": return Fallback(account, ["05", "01", "00"]);
            case "B2": return IsValidCore(account[0] is '8' or '9' ? "00" : "02", account, bank);
            case "B3": return IsValidCore(account[0] == '9' ? "06" : "32", account, bank);
            case "B5": return Fallback(account, account[0] is '8' or '9' ? ["05"] : ["05", "00"]);
            case "B6": return IsValidCore(Number(account[..5]) is >= 2691 and <= 2699 || account[0] != '0'
                ? "20" : "53", account, bank);
            case "B7":
                return IsRangeB7(account) ? IsValidCore("01", account, bank) : true;
            case "B8": return Fallback(account, ["20", "29", "B8-range"]);
            case "C0":
                return (HasTwoLeadingZeros(account) && TryEser(bank[4..8] + account[2], account[4..].TrimStart('0'), out var eres)
                        && eres == account[3].ToString())
                    || IsValidCore("20", account, bank);
            case "C1": return IsValidSelected("C1", account, bank);
            case "C2": return Fallback(account, ["22", "00", "04"]);
            case "C3": return IsValidCore(account[0] == '9' ? "58" : "00", account, bank);
            case "C5": return IsValidSelected("C5", account, bank);
            case "C7": return Fallback(account, ["63", "06"]);
            case "C8": return Fallback(account, ["00", "04", "07"]);
            case "C9": return Fallback(account, ["00", "07"]);
            case "D0": return account.StartsWith("57", StringComparison.Ordinal) || IsValidCore("20", account, bank);
            case "D2": return Fallback(account, ["95", "00", "68"]);
            case "D6": return Fallback(account, ["07", "03", "00"]);
            case "D7": return WeightedValid("D7", account);
            case "D8":
                return Number(account) >= 1_000_000_000
                    ? IsValidCore("00", account, bank)
                    : Number(account) is >= 10_000_000 and < 100_000_000;
            case "E0": return WeightedValid("E0", account);
            case "E3": return Fallback(account, ["00", "21"]);
            case "E4": return Fallback(account, ["02", "00"]);
            default:
                return WeightedValid(method, account);
        }
    }

    private static bool WeightedValid(string method, string account, bool allowSpecialRemainder = false)
    {
        if (method == "74-first")
        {
            if (WeightedValid("00", account)) return true;
            return Number(account) is >= 100_000 and <= 999_999
                && TryWeightedRemainder("00", account, out var remainder)
                && account[9] == (char)('0' + ((5 - remainder % 5) % 5));
        }

        if (method == "96-range")
            return Number(account) is >= 1_300_000 and < 99_400_000;
        if (method == "B8-range")
            return Number(account) is >= 5_100_000_000 and < 6_000_000_000
                or >= 9_010_000_000 and < 9_110_000_000;

        if (method == "41-special")
        {
            if (!TryWeighted(method, account, out var selected)) return false;
            return selected == account[9].ToString();
        }

        var digits = account;
        if (method == "26" && account.StartsWith("00", StringComparison.Ordinal))
            digits = account[2..] + "00";

        if (method == "63" && account[0] != '0') return false;
        if (method == "66" && account[0] != '0') return false;

        if (!TryWeighted(method, digits, out var expected)) return false;
        var config = GetConfig(method, digits);
        if (allowSpecialRemainder && method is "16" or "23" && TryWeightedRemainder(method, digits, out var rem)
            && rem == 1 && digits[config.Check - 1] == digits[config.Check - 2])
            return true;
        if (method == "25" && TryWeightedRemainder(method, digits, out rem) && rem == 1 && account[1] is not ('8' or '9'))
            return false;
        return expected == digits[config.Check - 1].ToString();
    }

    private static bool Fallback(string account, IReadOnlyList<string> variants)
    {
        foreach (var variant in variants)
        {
            try
            {
                if (IsValidCore(variant, account, string.Empty)) return true;
            }
            catch (BbanFormatException)
            {
            }

            if (variant == "A5" && account[0] == '9' || variant == "B5" && account[0] is '8' or '9')
                return false;
        }

        return false;
    }

    private static bool IsValidSelected(string method, string account, string bank)
    {
        if (method == "51")
        {
            return account[2] == '9'
                ? Fallback(account, ["51-s1", "51-s2"])
                : Fallback(account, ["32", "33", "51-mc", "51-md"]);
        }

        if (method == "81")
            return account[2] == '9' ? Fallback(account, ["51-s1", "51-s2"]) : IsValidCore("32", account, bank);
        if (method == "A4")
            return account[2..4] == "99"
                ? Fallback(account, ["33", "93"])
                : Fallback(account, ["32", "A4-mod7", "93"]);
        if (method == "A8")
            return account[2] == '9'
                ? Fallback(account, ["51-s1", "51-s2"])
                : Fallback(account, ["32", "A8-second"]);
        if (method == "C1")
            return WeightedValid(account[0] == '5' ? "C1-variant2" : "17", account);
        if (method == "C5")
        {
            var value = Number(account);
            if (value is >= 100_000 and < 900_000 or >= 100_000_000 and < 900_000_000)
                return IsValidCore("75", account, bank);
            if (account[0] is '1' or '4' or '5' or '6' or '9')
                return IsValidCore("29", account, bank);
            if (account[0] == '3') return IsValidCore("00", account, bank);
            return value is >= 30_000_000 and < 60_000_000
                or >= 7_000_000_000 and < 7_100_000_000
                or >= 8_500_000_000 and < 8_600_000_000;
        }
        if (method == "75")
        {
            var value = Number(account);
            if (value is >= 100_000 and < 10_000_000) return WeightedValid("75-v1", account);
            if (value is >= 100_000_000 and < 1_000_000_000)
                return WeightedValid(account[1] == '9' ? "75-v3" : "75-v2", account);
            return false;
        }
        if (method == "B7")
            return IsRangeB7(account) && WeightedValid("01", account);
        if (method == "D0")
            return account.StartsWith("57", StringComparison.Ordinal) || WeightedValid("20", account);
        if (method == "D8")
            return Number(account) >= 1_000_000_000 ? WeightedValid("00", account)
                : Number(account) is >= 10_000_000 and < 100_000_000;
        return false;
    }

    private static string SelectedMethod(string method, string account) => method switch
    {
        "51" => account[2] == '9' ? "51-sach" : "51-methods",
        "81" => account[2] == '9' ? "51-sach" : "32",
        "A4" => account[2..4] == "99" ? "A4-chain2" : "A4-chain1",
        "A8" => account[2] == '9' ? "51-sach" : "A8-methods",
        "B2" => account[0] is '8' or '9' ? "00" : "02",
        "B3" => account[0] == '9' ? "06" : "32",
        "B7" => IsRangeB7(account) ? "01" : "09",
        "C1" => account[0] == '5' ? "C1-variant2" : "17",
        "C3" => account[0] == '9' ? "58" : "00",
        "C5" => SelectC5(account),
        "D0" => account.StartsWith("57", StringComparison.Ordinal) ? "09" : "20",
        "D8" => Number(account) >= 1_000_000_000 ? "00"
            : Number(account) is >= 10_000_000 and < 100_000_000 ? "09" : "D8-invalid",
        "75" => Select75(account),
        _ => throw new BbanFormatException($"German checksum method {method} selects no variant for this account code.")
    };

    private static string SelectC5(string account)
    {
        var value = Number(account);
        if (value is >= 100_000 and < 900_000 or >= 100_000_000 and < 900_000_000) return "75";
        if (account[0] is '1' or '4' or '5' or '6' or '9') return "29";
        if (account[0] == '3') return "00";
        if (value is >= 30_000_000 and < 60_000_000
            or >= 7_000_000_000 and < 7_100_000_000
            or >= 8_500_000_000 and < 8_600_000_000) return "09";
        return "C5-invalid";
    }

    private static string Select75(string account)
    {
        var value = Number(account);
        if (value is >= 100_000 and < 10_000_000) return "75-v1";
        if (value is >= 100_000_000 and < 1_000_000_000) return account[1] == '9' ? "75-v3" : "75-v2";
        return "75-invalid";
    }

    private static bool IsRangeB7(string account) =>
        Number(account) is >= 1_000_000 and < 6_000_000 or >= 700_000_000 and < 900_000_000;

    private static bool IsValid57(string account)
    {
        if (account == "0185125434" || account.StartsWith("777777", StringComparison.Ordinal)
            || account.StartsWith("888888", StringComparison.Ordinal)) return true;
        var prefix = Number(account[..2]);
        if (prefix == 0) return false;
        if (prefix <= 31) return Number(account[2..4]) is >= 1 and <= 12 && Number(account[6..9]) < 500;
        if (prefix is 51 or 55 or 61 or 64 or 65 or 66 or 70 or >= 73 and <= 82 or 88 or 94 or 95)
            return WeightedValid("57-v1", account);
        if (prefix is 40 or 50 or 91 or 99) return true;
        return WeightedValid("57-v2", account);
    }

    private static string SelectedMethod57(string account)
    {
        if (account == "0185125434" || account.StartsWith("777777", StringComparison.Ordinal)
            || account.StartsWith("888888", StringComparison.Ordinal)) return "09";
        var prefix = Number(account[..2]);
        if (prefix == 0) return "57-invalid";
        if (prefix <= 31) return "57-v4";
        if (prefix is 51 or 55 or 61 or 64 or 65 or 66 or 70 or >= 73 and <= 82 or 88 or 94 or 95)
            return "57-v1";
        if (prefix is 40 or 50 or 91 or 99) return "09";
        return "57-v2";
    }

    private static bool IsValid76(string account)
    {
        if (account[0] is not ('0' or '4' or '6' or '7' or '8' or '9')) return false;
        if (WeightedValid("76", account)) return true;
        return account.StartsWith("00", StringComparison.Ordinal)
            && account[2] is '0' or '4' or '6' or '7' or '8' or '9'
            && WeightedValid("76", account[2..] + "00");
    }

    private static bool IsException95(string account)
    {
        var value = Number(account);
        return value is >= 1 and <= 1_999_999
            or >= 9_000_000 and <= 25_999_999
            or >= 396_000_000 and <= 499_999_999
            or >= 700_000_000 and <= 799_999_999
            or >= 910_000_000 and <= 989_999_999;
    }

    private static bool IsValid53(string account, string bank)
    {
        if (account[0] == '9') return IsValidCore("20", account, bank);
        if (account[0] != '0' || account[1] == '0') return false;
        return TryEser(bank[4..6] + account[2] + bank[7] + account[1], account[4..].TrimStart('0'), out var digit)
            && digit == account[3].ToString();
    }

    private static bool TryCalculate53(string account, string bank, out string digit)
    {
        digit = string.Empty;
        if (account[0] == '9') return TryWeighted("20", account, out digit);
        if (account[0] != '0' || account[1] == '0') return false;
        return TryEser(bank[4..6] + account[2] + bank[7] + account[1], account[4..].TrimStart('0'), out digit);
    }

    private static bool HasTwoLeadingZeros(string account) =>
        account.StartsWith("00", StringComparison.Ordinal) && account[2] != '0';

    private static bool TryEser(string head, string tail, out string digit)
    {
        int[] weights = [2, 4, 8, 5, 10, 9, 7, 3, 6, 1, 2, 4];
        var digits = head + "0" + tail;
        var remainder = 0;
        for (var index = 0; index < digits.Length && index < weights.Length; index++)
            remainder += (digits[digits.Length - 1 - index] - '0') * weights[index];
        remainder %= 11;
        var checkWeight = weights[tail.Length];
        for (var candidate = 0; candidate <= 9; candidate++)
        {
            if ((remainder + candidate * checkWeight) % 11 != 10) continue;
            digit = candidate.ToString();
            return true;
        }

        digit = string.Empty;
        return false;
    }

    private static string TransformationDigit(string account)
    {
        int[][] table =
        [
            [0, 1, 5, 9, 3, 7, 4, 8, 2, 6],
            [0, 1, 7, 6, 9, 8, 3, 2, 5, 4],
            [0, 1, 8, 4, 6, 2, 9, 5, 7, 3],
            [0, 1, 2, 3, 4, 5, 6, 7, 8, 9]
        ];
        int[] rows = [1, 4, 3, 2, 1, 4, 3, 2, 1];
        var total = 0;
        for (var index = 0; index < 9; index++) total += table[rows[index] - 1][account[index] - '0'];
        return ((10 - total % 10) % 10).ToString();
    }

    private readonly record struct Rule(int Start, int End, int Check, int Modulus, int? Minuend, bool Reverse, int[] Weights);

    private static Rule GetConfig(string method, string account)
    {
        var standard = new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7]);
        return method switch
        {
            "00" or "08" or "59" or "E0"
                => new Rule(1, 9, 10, 10, method == "D7" ? null : 10, true, [2, 1]),
            "13" => new Rule(2, 7, 8, 10, 10, true, [2, 1]),
            "01" => new Rule(1, 9, 10, 10, 10, true, [3, 7, 1]),
            "02" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9]),
            "03" => new Rule(1, 9, 10, 10, 10, true, [2, 1]),
            "04" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "05" => new Rule(1, 9, 10, 10, 10, true, [7, 3, 1]),
            "06" => standard,
            "07" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 10]),
            "10" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 10]),
            "11" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 10]),
            "13-spec" => new Rule(2, 7, 8, 10, 10, true, [2, 1]),
            "14" => new Rule(4, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "15" => new Rule(6, 9, 10, 11, 11, true, [2, 3, 4, 5]),
            "16" => standard with { },
            "17" => new Rule(2, 7, 8, 11, 10, false, [1, 2]),
            "18" => new Rule(1, 9, 10, 10, 10, true, [3, 9, 7, 1]),
            "19" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 1]),
            "20" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 3]),
            "21" => new Rule(1, 9, 10, 10, 10, true, [2, 1]),
            "22" => new Rule(1, 9, 10, 10, 10, true, [3, 1]),
            "23" => new Rule(1, 6, 7, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "24" => new Rule(1, 9, 10, 10, null, false, [1, 2, 3]),
            "25" => new Rule(2, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9]),
            "26" => new Rule(1, 7, 8, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "28" => new Rule(1, 7, 8, 11, 11, true, [2, 3, 4, 5, 6, 7, 8]),
            "30" => new Rule(1, 9, 10, 10, 10, false, [2, 0, 0, 0, 0, 1, 2, 1, 2]),
            "31" => new Rule(1, 9, 10, 11, null, true, [9, 8, 7, 6, 5, 4, 3, 2, 1]),
            "32" => new Rule(4, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "33" => new Rule(5, 9, 10, 11, 11, true, [2, 3, 4, 5, 6]),
            "34" => new Rule(1, 7, 8, 11, 11, true, [2, 4, 8, 5, 10, 9, 7]),
            "38" => new Rule(4, 9, 10, 11, 11, true, [2, 4, 8, 5, 10, 9]),
            "40" => new Rule(1, 9, 10, 11, 11, true, [2, 4, 8, 5, 10, 9, 7, 3, 6]),
            "41-special" => new Rule(4, 9, 10, 10, 10, true, [2, 1]),
            "42" => new Rule(2, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9]),
            "43" => new Rule(1, 9, 10, 10, 10, true, [1, 2, 3, 4, 5, 6, 7, 8, 9]),
            "44" => new Rule(5, 9, 10, 11, 11, true, [2, 4, 8, 5, 10]),
            "46" => new Rule(3, 7, 8, 11, 11, true, [2, 3, 4, 5, 6]),
            "47" => new Rule(4, 8, 9, 11, 11, true, [2, 3, 4, 5, 6]),
            "48" => new Rule(3, 8, 9, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "50" => new Rule(1, 6, 7, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "57-v1" => new Rule(1, 9, 10, 10, 10, true, [1, 2]),
            "57-v2" => new Rule(1, 10, 3, 10, 10, false, [1, 2]),
            "57-v3" => new Rule(1, 9, 10, 10, 10, true, [1, 2]),
            "58" => new Rule(5, 9, 10, 11, 11, true, [2, 3, 4, 5, 6]),
            "60" => new Rule(3, 9, 10, 10, 10, true, [2, 1]),
            "61" => new Rule(1, 7, 8, 10, 10, true, [2, 1]),
            "63" => new Rule(2, 7, 8, 10, 10, true, [2, 1]),
            "64" => new Rule(1, 6, 7, 11, 11, false, [9, 10, 5, 8, 4, 2]),
            "65" => new Rule(1, 7, 8, 10, 10, false, [2, 1]),
            "66" => new Rule(2, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 0, 0, 7]),
            "67" => new Rule(1, 7, 8, 10, 10, true, [2, 1]),
            "68" => new Rule(1, 9, 10, 10, 10, true, [2, 1]),
            "71" => new Rule(2, 7, 10, 11, 11, false, [6, 5, 4, 3, 2, 1]),
            "75-v1" => new Rule(5, 9, 10, 10, 10, true, [2, 1]),
            "75-v2" => new Rule(2, 6, 7, 10, 10, true, [2, 1]),
            "75-v3" => new Rule(3, 7, 8, 10, 10, true, [2, 1]),
            "76" => new Rule(2, 7, 8, 11, null, true, [2, 3, 4, 5, 6, 7, 8]),
            "51-s1" => new Rule(3, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8]),
            "51-s2" => new Rule(1, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8, 9, 10]),
            "88" => account[2] == '9'
                ? new Rule(3, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8])
                : new Rule(4, 9, 10, 11, 11, true, [2, 3, 4, 5, 6, 7, 8]),
            "91-1" => new Rule(1, 6, 7, 11, 11, true, [2, 3, 4, 5, 6, 7]),
            "91-2" => new Rule(1, 6, 7, 11, 11, true, [7, 6, 5, 4, 3, 2]),
            "91-3" => new Rule(1, 10, 7, 11, 11, true, [2, 3, 4, 0, 5, 6, 7, 8, 9, 10]),
            "91-4" => new Rule(1, 6, 7, 11, 11, true, [2, 4, 8, 5, 10, 9]),
            "92" => new Rule(4, 9, 10, 10, 10, true, [3, 7, 1]),
            "93-1" => CustomerRule(account, false),
            "93-2" => CustomerRule(account, true),
            "98-first" => new Rule(3, 9, 10, 10, 10, true, [3, 1, 7]),
            "94" => new Rule(1, 9, 10, 10, 10, true, [1, 2]),
            "A4-mod7" => new Rule(4, 9, 10, 7, 7, true, [2, 3, 4, 5, 6, 7]),
            "51-mc" or "A8-second" => new Rule(4, 9, 10, 10, 10, true, [2, 1]),
            "51-md" => new Rule(5, 9, 10, 7, 7, true, [2, 3, 4, 5, 6]),
            "C1-variant2" => new Rule(1, 9, 10, 11, 10, false, [1, 2]),
            "74-first" => new Rule(1, 9, 10, 10, 10, true, [2, 1]),
            "D7" => new Rule(1, 9, 10, 10, null, true, [2, 1]),
            _ => standard
        };
    }

    private static Rule CustomerRule(string account, bool modulus7)
    {
        var start = account.StartsWith("0000", StringComparison.Ordinal) ? 5 : 1;
        var end = start + 4;
        var check = end + 1;
        return new Rule(start, end, check, modulus7 ? 7 : 11, modulus7 ? 7 : 11, true, [2, 3, 4, 5, 6]);
    }

    private static bool TryWeighted(string method, string account, out string digit)
    {
        digit = string.Empty;
        if (method is "D8-invalid" or "C5-invalid" or "75-invalid" or "57-invalid") return false;
        if (method == "51-methods") return TryWeighted("32", account, out digit);
        if (method == "51-sach") return TryWeighted("51-s1", account, out digit);
        if (method == "A4-chain1") return TryWeighted("32", account, out digit);
        if (method == "A4-chain2") return TryWeighted("33", account, out digit);
        if (method == "A8-methods") return TryWeighted("32", account, out digit);
        if (method == "09" || method == "57-v4" || method is "96-range" or "B8-range") return true;

        var rule = GetConfig(method, account);
        var digits = account[(rule.Start - 1)..rule.End];
        if (method == "57-v2") digits = account[..2] + account[3..];
        if (method == "24")
        {
            if (digits.Length > 0 && digits[0] is '3' or '4' or '5' or '6') digits = digits[1..];
            else if (digits.Length > 0 && digits[0] == '9') digits = digits[3..];
            digits = digits.TrimStart('0');
        }
        if (method == "68")
        {
            digits = new string(digits.Reverse().ToArray()).TrimEnd('0');
            if (digits.Length == 9)
            {
                if (digits[5] != '9') return false;
                digits = digits[..6];
            }
            rule = rule with { Reverse = false };
        }
        if (method == "65" && account[8] == '9') digits += account[8..];
        if (rule.Reverse) digits = new string(digits.Reverse().ToArray());
        if (method == "61" && account[8] == '8') digits = account[9].ToString() + account[8] + digits;

        var total = 0;
        for (var index = 0; index < digits.Length; index++)
        {
            var number = digits[index] - '0';
            var weight = rule.Weights[index % rule.Weights.Length];
            var product = number * weight;
            if (method is "00" or "13" or "17" or "21" or "60" or "61" or "63"
                or "57-v1" or "57-v2" or "65" or "67" or "68" or "75-v1" or "75-v2" or "75-v3" or "51-mc" or "A8-second"
                or "D7" or "E0" or "94" or "41-special" or "C1-variant2") product = DigitSum(product);
            if (method == "22") product %= 10;
            if (method == "24") product = (product + weight) % 11;
            total += product;
        }

        if (method is "17" or "C1-variant2") total--;
        if (method == "21")
        {
            while (total >= 10) total = DigitSum(total);
        }
        if (method == "E0") total += 7;
        var remainder = total % rule.Modulus;
        var result = rule.Minuend is null ? remainder : rule.Minuend.Value - remainder;

        switch (method)
        {
            case "02" or "04" or "07" or "14" or "58":
                if (remainder == 1) return false;
                if (remainder == 0) result = 0;
                break;
            case "11":
                if (result == 10) result = 9;
                break;
            case "31":
                if (remainder == 10) return false;
                result = remainder;
                break;
            case "56":
                if (result >= 10)
                {
                    if (account[0] != '9') return false;
                    result = result == 10 ? 7 : 8;
                }
                break;
            case "66":
                result = remainder == 0 ? 1 : remainder == 1 ? 0 : result;
                break;
            case "71":
                if (result == 10) result = 1;
                break;
            case "76":
                if (remainder == 10) return false;
                result = remainder;
                break;
            case "A4-mod7":
            case "51-md":
            case "93-2":
                result %= 7;
                break;
        }

        if (method == "24") result = remainder;
        if (method == "D7") result = remainder;
        if (result >= 10) result = 0;
        if (method is "91-3" && result < 0) result = ((result % 10) + 10) % 10;
        digit = result.ToString();
        return true;
    }

    private static bool TryWeightedRemainder(string method, string account, out int remainder)
    {
        var rule = GetConfig(method, account);
        var digits = account[(rule.Start - 1)..rule.End];
        if (rule.Reverse) digits = new string(digits.Reverse().ToArray());
        var sum = 0;
        for (var index = 0; index < digits.Length; index++)
        {
            var product = (digits[index] - '0') * rule.Weights[index % rule.Weights.Length];
            if (method is "00" or "13" or "17" or "21" or "63" or "65" or "67"
                or "75-v1" or "75-v2" or "75-v3" or "51-mc" or "A8-second"
                or "D7" or "E0" or "94" or "C1-variant2") product = DigitSum(product);
            sum += product;
        }
        if (method == "17") sum--;
        remainder = sum % rule.Modulus;
        return true;
    }

    private static int DigitSum(int number)
    {
        var sum = 0;
        while (number > 0)
        {
            sum += number % 10;
            number /= 10;
        }
        return sum;
    }

    private static long Number(string account) => long.Parse(account, System.Globalization.CultureInfo.InvariantCulture);
}
