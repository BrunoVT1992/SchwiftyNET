namespace SchwiftyNET;

/// <summary>Describes a zero-based, end-exclusive component range within a BBAN.</summary>
public readonly record struct ComponentRange
{
    /// <summary>Creates a range from a start offset and an exclusive end offset.</summary>
    /// <param name="start">The zero-based inclusive start offset.</param>
    /// <param name="end">The exclusive end offset, which must not precede the start.</param>
    public ComponentRange(int start, int end)
    {
        if (start < 0 || end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Component positions must be non-negative and ordered.");
        }

        Start = start;
        End = end;
    }

    /// <summary>Gets the zero-based inclusive start offset.</summary>
    public int Start { get; }

    /// <summary>Gets the exclusive end offset.</summary>
    public int End { get; }

    /// <summary>Gets the number of characters in the range.</summary>
    public int Length => End - Start;

    /// <summary>Gets whether both offsets are zero, indicating the empty-position sentinel.</summary>
    public bool IsEmpty => Start == 0 && End == 0;
}
