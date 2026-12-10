using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>Converts SEPA schemes to and from their registry codes.</summary>
public static class SepaSchemeCodes
{
    /// <summary>Returns the registry code for a known SEPA scheme.</summary>
    /// <param name="scheme">The scheme to convert.</param>
    public static string ToCode(SepaScheme scheme) => scheme switch
    {
        SepaScheme.CreditTransfer => "SCT",
        SepaScheme.CoreDirectDebit => "COR",
        SepaScheme.BusinessToBusinessDirectDebit => "B2B",
        SepaScheme.CardClearing => "SCC",
        _ => throw new ArgumentOutOfRangeException(nameof(scheme))
    };

    /// <summary>Attempts to parse a normalized scheme code and returns whether it is recognized.</summary>
    /// <param name="code">The scheme code to normalize and parse.</param>
    /// <param name="scheme">Receives the parsed scheme, or its default value if parsing fails.</param>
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
