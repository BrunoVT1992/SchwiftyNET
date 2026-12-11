namespace SchwiftyNET.Tools;

internal static partial class GermanNationalChecksum
{
    internal static string? Solve(string method, string accountCode, string bankCode)
    {
        ValidateMethod(method);
        ValidateAccountCode(accountCode);
        if (NeedsBankCode(method))
        {
            ValidateBankCode(bankCode);
        }

        switch (method)
        {
            case "09":
                return accountCode;
            case "27":
                return SolveVariant(Number(accountCode) >= 1_000_000_000 ? "29" : "00", accountCode, bankCode);
            case "53":
                return Solve53(accountCode, bankCode);
            case "57":
                return SolveVariant(SelectedMethod57(accountCode), accountCode, bankCode);
            case "74":
                return SolveFallback(method, accountCode, bankCode, ["74-first", "04"]);
            case "75":
                return SolveVariant(Select75(accountCode), accountCode, bankCode);
            case "78":
                return Number(accountCode) is >= 10_000_000 and < 100_000_000
                    ? accountCode
                    : SolveVariant("00", accountCode, bankCode);
            case "81":
                return accountCode[2] == '9'
                    ? SolveFallback(method, accountCode, bankCode, ["51-s1", "51-s2"])
                    : SolveVariant("32", accountCode, bankCode);
            case "91":
                return SolveFallback(method, accountCode, bankCode, ["91-1", "91-2", "91-3", "91-4"]);
            case "93":
                return SolveFallback(method, accountCode, bankCode, ["93-1", "93-2"]);
            case "96":
                return SolveFallback(method, accountCode, bankCode, ["19", "00", "96-range"]);
            case "98":
                return SolveFallback(method, accountCode, bankCode, ["98-first", "32"]);
            case "49":
                return SolveFallback(method, accountCode, bankCode, ["00", "01"]);
            case "A2":
                return SolveFallback(method, accountCode, bankCode, ["00", "04"]);
            case "A3":
                return SolveFallback(method, accountCode, bankCode, ["00", "10"]);
            case "A4":
                return accountCode[2..4] == "99"
                    ? SolveFallback(method, accountCode, bankCode, ["33", "93-1", "93-2"])
                    : SolveFallback(method, accountCode, bankCode, ["32", "A4-mod7", "93-1", "93-2"]);
            case "A5":
                return SolveFallback(method, accountCode, bankCode, ["00", "10"]);
            case "A6":
                return SolveVariant(accountCode[1] == '8' ? "00" : "01", accountCode, bankCode);
            case "A7":
                return SolveFallback(method, accountCode, bankCode, ["00", "03"]);
            case "A8":
                return accountCode[2] == '9'
                    ? SolveFallback(method, accountCode, bankCode, ["51-s1", "51-s2"])
                    : SolveFallback(method, accountCode, bankCode, ["32", "A8-second"]);
            case "B1":
                return SolveFallback(method, accountCode, bankCode, ["05", "01", "00"]);
            case "B2":
                return SolveVariant(accountCode[0] is '8' or '9' ? "00" : "02", accountCode, bankCode);
            case "B3":
                return SolveVariant(accountCode[0] == '9' ? "06" : "32", accountCode, bankCode);
            case "B5":
                return SolveFallback(method, accountCode, bankCode, ["05", "00"]);
            case "B6":
                return SolveVariant(Number(accountCode[..5]) is >= 2691 and <= 2699 || accountCode[0] != '0'
                    ? "20"
                    : "53", accountCode, bankCode);
            case "B7":
                return SolveVariant(IsRangeB7(accountCode) ? "01" : "09", accountCode, bankCode);
            case "B8":
                return SolveFallback(method, accountCode, bankCode, ["20", "29", "B8-range"]);
            case "C0":
                return SolveVariant("20", accountCode, bankCode);
            case "C1":
                return SolveVariant(accountCode[0] == '5' ? "C1-variant2" : "17", accountCode, bankCode);
            case "C2":
                return SolveFallback(method, accountCode, bankCode, ["22", "00", "04"]);
            case "C3":
                return SolveVariant(accountCode[0] == '9' ? "58" : "00", accountCode, bankCode);
            case "C5":
                return SolveVariant(SelectC5(accountCode), accountCode, bankCode);
            case "C7":
                return SolveFallback(method, accountCode, bankCode, ["63", "06"]);
            case "C8":
                return SolveFallback(method, accountCode, bankCode, ["00", "04", "07"]);
            case "C9":
                return SolveFallback(method, accountCode, bankCode, ["00", "07"]);
            case "D0":
                return SolveVariant(accountCode.StartsWith("57", StringComparison.Ordinal) ? "09" : "20",
                    accountCode, bankCode);
            case "D2":
                return SolveFallback(method, accountCode, bankCode, ["95", "00", "68"]);
            case "D6":
                return SolveFallback(method, accountCode, bankCode, ["07", "03", "00"]);
            case "D8":
                return SolveVariant(Number(accountCode) >= 1_000_000_000
                    ? "00"
                    : Number(accountCode) is >= 10_000_000 and < 100_000_000 ? "09" : "D8-invalid",
                    accountCode, bankCode);
            case "E3":
                return SolveFallback(method, accountCode, bankCode, ["00", "21"]);
            case "E4":
                return SolveFallback(method, accountCode, bankCode, ["02", "00"]);
            default:
                return SolveVariant(method, accountCode, bankCode);
        }
    }

    private static string? SolveFallback(
        string method,
        string accountCode,
        string bankCode,
        IReadOnlyList<string> variants)
    {
        foreach (var variant in variants)
        {
            var candidate = SolveVariant(variant, accountCode, bankCode);
            if (candidate is null)
            {
                continue;
            }

            try
            {
                if (IsValidCore(method, candidate, bankCode))
                {
                    return candidate;
                }
            }
            catch (BbanFormatException)
            {
            }
        }

        return null;
    }

    private static string? SolveVariant(string variant, string accountCode, string bankCode)
    {
        if (variant == "75")
        {
            return SolveVariant(Select75(accountCode), accountCode, bankCode);
        }

        if (variant is "09" or "96-range" or "B8-range")
        {
            try
            {
                return IsValidCore(variant, accountCode, bankCode) ? accountCode : null;
            }
            catch (BbanFormatException)
            {
                return null;
            }
        }

        if (variant == "57-v4")
        {
            return IsValidCore("57", accountCode, bankCode) ? accountCode : null;
        }

        if (variant is "29")
        {
            return accountCode[..9] + TransformationDigit(accountCode);
        }

        if (variant == "53")
        {
            return Solve53(accountCode, bankCode);
        }

        if (variant is "C5-invalid" or "D8-invalid" or "75-invalid" or "57-invalid")
        {
            return null;
        }

        var working = accountCode;
        switch (variant)
        {
            case "63":
            case "66":
                working = "0" + working[1..];
                break;
            case "68":
                if (working[0] != '0')
                {
                    working = working[..3] + "9" + working[4..];
                }
                break;
            case "76":
                if (working[0] is not ('0' or '4' or '6' or '7' or '8' or '9'))
                {
                    working = "0" + working[1..];
                }
                break;
        }

        var checkPosition = GetConfig(variant, working).Check - 1;
        for (var digit = '0'; digit <= '9'; digit++)
        {
            var candidate = working[..checkPosition] + digit + working[(checkPosition + 1)..];
            try
            {
                if (IsValidCore(variant, candidate, bankCode))
                {
                    return candidate;
                }
            }
            catch (BbanFormatException)
            {
            }
        }

        return null;
    }

    private static string? Solve53(string accountCode, string bankCode)
    {
        if (accountCode[0] == '9')
        {
            return SolveVariant("20", accountCode, bankCode);
        }

        if (accountCode[0] != '0' || accountCode[1] == '0'
            || !TryCalculate53(accountCode, bankCode, out var digit))
        {
            return null;
        }

        return accountCode[..3] + digit + accountCode[4..];
    }
}
