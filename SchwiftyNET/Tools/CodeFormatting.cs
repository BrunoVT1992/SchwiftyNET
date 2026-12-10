namespace SchwiftyNET.Tools;

internal static class CodeFormatting
{
    internal static string Group(string value)
    {
        var groups = new string[(value.Length + 3) / 4];
        for (var index = 0; index < groups.Length; index++)
        {
            var start = index * 4;
            groups[index] = value.Substring(start, Math.Min(4, value.Length - start));
        }

        return string.Join(' ', groups);
    }
}
