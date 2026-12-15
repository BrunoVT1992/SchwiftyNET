using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.Fixtures;

/// <summary>Parses the compact position and component strings used by the IBAN specification fixtures.</summary>
internal static class IbanSpecificationFixtureParser
{
    internal static Dictionary<BbanComponent, ComponentRange> ParsePositions(string positions)
    {
        var result = new Dictionary<BbanComponent, ComponentRange>();
        if (positions.Length == 0)
        {
            return result;
        }

        foreach (var entry in positions.Split(';'))
        {
            var parts = entry.Split('=');
            var bounds = parts[1].Split('-');
            result.Add(
                ParseComponent(parts[0]),
                new ComponentRange(
                    int.Parse(bounds[0], CultureInfo.InvariantCulture),
                    int.Parse(bounds[1], CultureInfo.InvariantCulture)));
        }

        return result;
    }

    internal static BbanComponent[] ParseComponents(string components) =>
        components.Split(',').Select(ParseComponent).ToArray();

    private static BbanComponent ParseComponent(string component) =>
        Enum.Parse<BbanComponent>(component.Replace("_", string.Empty, StringComparison.Ordinal), ignoreCase: true);
}
