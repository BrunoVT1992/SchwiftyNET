using SchwiftyNET.Tools;
using System.Collections.Frozen;

namespace SchwiftyNET;

/// <summary>
/// An immutable index over explicitly supplied SEPA entries. No participation data is included by default.
/// </summary>
public sealed class SepaRegistry
{
    private readonly FrozenDictionary<string, IReadOnlySet<SepaScheme>> _schemes;

    public SepaRegistry(IEnumerable<SepaRegistryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var schemes = new Dictionary<string, IReadOnlySet<SepaScheme>>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var bic = BicCode.Canonicalize(entry.Bic);
            if (!schemes.TryAdd(bic, entry.Schemes))
            {
                throw new ArgumentException("SEPA entries contain duplicate canonical BICs.", nameof(entries));
            }
        }

        _schemes = schemes.ToFrozenDictionary(StringComparer.Ordinal);
    }

    /// <summary>Returns null when the BIC is not listed, or a possibly empty set when it is listed.</summary>
    public IReadOnlySet<SepaScheme>? GetSchemes(string bic)
    {
        var canonical = BicCode.Canonicalize(bic);
        return _schemes.TryGetValue(canonical, out var schemes) ? schemes : null;
    }
}
