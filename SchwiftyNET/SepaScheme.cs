namespace SchwiftyNET;

/// <summary>Identifies a SEPA scheme represented in the registry.</summary>
public enum SepaScheme
{
    /// <summary>SEPA credit transfers.</summary>
    CreditTransfer,
    /// <summary>SEPA core direct debits.</summary>
    CoreDirectDebit,
    /// <summary>SEPA business-to-business direct debits.</summary>
    BusinessToBusinessDirectDebit,
    /// <summary>SEPA card clearing.</summary>
    CardClearing
}
