namespace SchwiftyNET;

public readonly record struct ComponentRange
{
    public ComponentRange(int start, int end)
    {
        if (start < 0 || end < start)
        {
            throw new ArgumentOutOfRangeException(nameof(start), "Component positions must be non-negative and ordered.");
        }

        Start = start;
        End = end;
    }

    public int Start { get; }

    public int End { get; }

    public int Length => End - Start;

    public bool IsEmpty => Start == 0 && End == 0;
}
