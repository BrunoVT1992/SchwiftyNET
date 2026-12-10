using System.Collections.Frozen;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>Associates a BIC with its listed SEPA schemes.</summary>
public sealed record SepaRegistryEntry
{
    /// <summary>Creates an entry and copies the supplied schemes into an immutable set.</summary>
    /// <param name="bic">The BIC associated with the schemes.</param>
    /// <param name="schemes">The listed schemes to copy.</param>
    public SepaRegistryEntry(string bic, IEnumerable<SepaScheme> schemes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(bic);
        ArgumentNullException.ThrowIfNull(schemes);

        Bic = CodeNormalization.Normalize(bic);
        Schemes = schemes.ToFrozenSet();
        if (Schemes.Any(scheme => !Enum.IsDefined(scheme)))
        {
            throw new ArgumentOutOfRangeException(nameof(schemes));
        }
    }

    /// <summary>Gets the normalized BIC supplied for the entry.</summary>
    public string Bic { get; }

    /// <summary>Gets the immutable set of schemes listed for the BIC.</summary>
    public IReadOnlySet<SepaScheme> Schemes { get; }
}
