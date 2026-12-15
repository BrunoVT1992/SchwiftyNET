using Xunit;

namespace SchwiftyNET.Tests.Bics;

/// <summary>Checks typed equality, ordering and hashing of BIC values (README: Equality, ordering and hashing).</summary>
public sealed class BicEqualityAndOrderingTests
{
    /// <summary>Checks typed value equality and hashing without conflating canonical primary offices.</summary>
    [Fact]
    public void ValueSemanticsPreserveTypedEqualityAndExplicitPrimarySuffix()
    {
        var bic = Bic.Parse("GENODEM1GLS");
        var same = Bic.Parse("geno de m1 gls");
        var primary = Bic.Parse("GENODEM1");
        var explicitPrimary = Bic.Parse("GENODEM1XXX");
        Assert.True(bic.Equals((object)same));
        Assert.False(bic.Equals((object)bic.Value));
        Assert.False(bic.Equals((object)new Bban("DE", bic.Value)));
        Assert.False(bic.Equals((Bic?)null));
        Assert.False(bic == null);
        Assert.True(bic != null);
        Assert.True((Bic?)null == null);
        Assert.Equal(0, bic.CompareTo(same));
        Assert.True(bic.CompareTo(null) > 0);
        Assert.Equal(bic.GetHashCode(), StringComparer.Ordinal.GetHashCode(bic.Value));
        Assert.Single(new HashSet<Bic> { bic, same });
        Assert.NotEqual(primary, explicitPrimary);
        Assert.Equal(primary.CanonicalValue, explicitPrimary.CanonicalValue);
        Assert.Equal(2, new HashSet<Bic> { primary, explicitPrimary }.Count);
        Assert.Equal(primary, Bic.Parse(primary.Formatted));
        Assert.Equal(explicitPrimary, Bic.Parse(explicitPrimary.Formatted));
    }

    /// <summary>Checks that BIC equality, hashing and ordering use the normalized value, so an explicit XXX suffix makes a BIC differ from its eight-character form.</summary>
    [Fact]
    public void EqualityAndOrderingUseNormalizedValueRatherThanCanonicalValue()
    {
        var first = Bic.Parse("aaaazz01xxx");
        var same = Bic.Parse("AAAA ZZ 01 XXX");
        var primary = Bic.Parse("AAAAZZ01");

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.True(first == same);
        Assert.True(first != primary);
        Assert.Equal(first.CanonicalValue, primary.CanonicalValue);
        Assert.Equal(Math.Sign(string.CompareOrdinal(first.Value, primary.Value)), Math.Sign(first.CompareTo(primary)));
        Assert.True(first.CompareTo(null) > 0);
    }
}
