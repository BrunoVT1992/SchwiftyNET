using SchwiftyNET.Tools;
using System.Collections.Frozen;

namespace SchwiftyNET;

/// <summary>
/// An immutable index over SEPA entries, with an optional built-in reference snapshot.
/// </summary>
public sealed class SepaRegistry
{
    private static readonly Lazy<SepaRegistry> BuiltIn =
        new(() => new SepaRegistry(Data.SepaRegistryData.CreateEntries()));
    private static readonly IReadOnlySet<SepaScheme> NoSchemes = Array.Empty<SepaScheme>().ToFrozenSet();
    private readonly FrozenDictionary<string, IReadOnlySet<SepaScheme>> _schemes;

    /// <summary>Gets the immutable built-in SCL participation snapshot from schwifty revision 20ea643e4c1c9f0adec4d5529977a47df13f3af1.</summary>
    public static SepaRegistry Default => BuiltIn.Value;

    /// <summary>Creates an index over the supplied SEPA entries, requiring unique canonical BICs.</summary>
    /// <param name="entries">The SEPA participation entries to index.</param>
    public SepaRegistry(IEnumerable<SepaRegistryEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var schemes = new Dictionary<string, IReadOnlySet<SepaScheme>>(StringComparer.Ordinal);
        var records = new List<SepaRegistryEntry>();
        foreach (var entry in entries)
        {
            ArgumentNullException.ThrowIfNull(entry);
            var bic = BicCode.Canonicalize(entry.Bic);
            if (!schemes.TryAdd(bic, entry.Schemes))
            {
                throw new ArgumentException("SEPA entries contain duplicate canonical BICs.", nameof(entries));
            }
            records.Add(entry);
        }

        _schemes = schemes.ToFrozenDictionary(StringComparer.Ordinal);
        Entries = Array.AsReadOnly(records.ToArray());
    }

    /// <summary>Gets the immutable supplied participation entries in their original order.</summary>
    public IReadOnlyList<SepaRegistryEntry> Entries { get; }

    /// <summary>Returns null when the BIC is not listed, or a possibly empty set when it is listed.</summary>
    /// <param name="bic">The BIC whose directly listed schemes are requested.</param>
    public IReadOnlySet<SepaScheme>? GetSchemes(string bic)
    {
        var canonical = BicCode.Canonicalize(bic);
        return _schemes.TryGetValue(canonical, out var schemes) ? schemes : null;
    }

    internal IReadOnlySet<SepaScheme> GetSchemesOrEmpty(string? bic)
    {
        if (bic is null)
        {
            return NoSchemes;
        }

        var canonical = BicCode.Canonicalize(bic);
        if (_schemes.TryGetValue(canonical, out var schemes))
        {
            return schemes;
        }

        if (canonical.Length == 11 && _schemes.TryGetValue(canonical[..8], out schemes))
        {
            return schemes;
        }

        return NoSchemes;
    }
}
