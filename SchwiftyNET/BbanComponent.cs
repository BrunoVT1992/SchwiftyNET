namespace SchwiftyNET;

/// <summary>Identifies a component of a BBAN layout.</summary>
public enum BbanComponent
{
    /// <summary>The account identifier.</summary>
    AccountId,
    /// <summary>The account type.</summary>
    AccountType,
    /// <summary>The account code.</summary>
    AccountCode,
    /// <summary>The account holder identifier.</summary>
    AccountHolderId,
    /// <summary>The currency code.</summary>
    CurrencyCode,
    /// <summary>The domestic bank code.</summary>
    BankCode,
    /// <summary>The branch code.</summary>
    BranchCode,
    /// <summary>The national checksum digits.</summary>
    NationalChecksumDigits
}
