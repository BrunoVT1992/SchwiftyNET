namespace SchwiftyNET;

/// <summary>Identifies the status of a bank record.</summary>
public enum BankStatus
{
    /// <summary>The record is active.</summary>
    Active,
    /// <summary>The bank has merged.</summary>
    Merged,
    /// <summary>The bank has closed.</summary>
    Closed,
    /// <summary>The record has been delisted.</summary>
    Delisted
}
