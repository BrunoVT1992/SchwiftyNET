using System.Collections.Frozen;
using SchwiftyNET.Tools;

namespace SchwiftyNET;

public sealed record SepaRegistryEntry
{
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

    public string Bic { get; }

    public IReadOnlySet<SepaScheme> Schemes { get; }
}
