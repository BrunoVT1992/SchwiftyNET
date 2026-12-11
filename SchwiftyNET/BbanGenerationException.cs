namespace SchwiftyNET;

/// <summary>Reports exhaustion of the bounded random BBAN generation attempts.</summary>
public sealed class BbanGenerationException : InvalidOperationException
{
    /// <summary>Creates an exhaustion error retaining the last rejected candidate's failure.</summary>
    /// <param name="attempts">The number of candidate bodies attempted.</param>
    /// <param name="innerException">The last structural or national-checksum rejection.</param>
    public BbanGenerationException(int attempts, BbanFormatException innerException)
        : base($"No valid BBAN could be generated after {attempts} attempts.", innerException)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attempts);
        ArgumentNullException.ThrowIfNull(innerException);
        Attempts = attempts;
    }

    /// <summary>Gets the number of candidate bodies attempted before exhaustion.</summary>
    public int Attempts { get; }
}
