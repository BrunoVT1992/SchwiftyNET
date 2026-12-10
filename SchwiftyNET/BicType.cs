namespace SchwiftyNET;

/// <summary>Identifies the BIC category indicated by the second location-code character.</summary>
public enum BicType
{
    /// <summary>The location code indicates a test BIC.</summary>
    Testing,

    /// <summary>The location code indicates a passive BIC.</summary>
    Passive,

    /// <summary>The location code indicates a reverse-billing BIC.</summary>
    ReverseBilling,

    /// <summary>The location code does not indicate one of the special categories.</summary>
    Default
}
