using SchwiftyNET.Tools;

namespace SchwiftyNET;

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
