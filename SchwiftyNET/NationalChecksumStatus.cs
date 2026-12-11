namespace SchwiftyNET;

/// <summary>Describes the outcome of an explicit national-checksum validation request.</summary>
public enum NationalChecksumStatus
{
    /// <summary>The selected national algorithm accepts the account.</summary>
    Valid,
    /// <summary>The selected national algorithm rejects the account.</summary>
    Invalid,
    /// <summary>The selected country or bank method is not implemented, so no checksum was verified.</summary>
    UnsupportedAlgorithm,
    /// <summary>No bank was found to select a required bank-specific checksum method.</summary>
    UnknownBank,
    /// <summary>No algorithm is registered and the layout declares no separate national checksum field.</summary>
    NotApplicable
}
