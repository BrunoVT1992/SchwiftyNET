using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Sepa;

/// <summary>Checks SepaRegistry, SepaRegistryEntry and SepaSchemeCodes (README: SEPA participation).</summary>
public sealed class SepaRegistryTests
{
    /// <summary>Checks that <c>GetSchemes</c> returns null for an unlisted BIC and an empty set for a listed BIC without schemes, ignores an XXX suffix and returns a read-only set.</summary>
    [Fact]
    public void SepaLookupDistinguishesUnknownFromKnownEmptyAndCanonicalizesPrimaryOffice()
    {
        var source = new List<SepaRegistryEntry>
        {
            new("AAAAZZ01", [SepaScheme.CreditTransfer, SepaScheme.CoreDirectDebit]),
            new("BBBBZZ01", [])
        };
        var registry = new SepaRegistry(source);
        source.Clear();

        var schemes = registry.GetSchemes("aaaazz01xxx");
        Assert.NotNull(schemes);
        Assert.Contains(SepaScheme.CreditTransfer, schemes);
        Assert.Contains(SepaScheme.CoreDirectDebit, schemes);
        Assert.NotNull(registry.GetSchemes("BBBBZZ01"));
        Assert.Empty(registry.GetSchemes("BBBBZZ01")!);
        Assert.Null(registry.GetSchemes("CCCCZZ01"));
        Assert.Throws<NotSupportedException>(() => ((ISet<SepaScheme>)schemes).Clear());
        Assert.Throws<FormatException>(() => registry.GetSchemes("BAD"));
    }

    /// <summary>Checks that a registry rejects two entries whose BICs differ only by the XXX suffix.</summary>
    [Fact]
    public void SepaRegistryRejectsDuplicateCanonicalBics()
    {
        Assert.Throws<ArgumentException>(() => new SepaRegistry(
        [
            new SepaRegistryEntry("AAAAZZ01", []),
            new SepaRegistryEntry("AAAAZZ01XXX", [])
        ]));
    }

    /// <summary>Checks that an entry normalizes its BIC and exposes its schemes as a read-only set.</summary>
    [Fact]
    public void SepaRegistryEntryNormalizesBicAndFreezesSchemeSet()
    {
        var entry = new SepaRegistryEntry("examdeff", [SepaScheme.CreditTransfer, SepaScheme.CardClearing]);

        Assert.Equal("EXAMDEFF", entry.Bic);
        Assert.Contains(SepaScheme.CreditTransfer, entry.Schemes);
        Assert.Contains(SepaScheme.CardClearing, entry.Schemes);
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)entry.Schemes).Add(SepaScheme.CoreDirectDebit));
    }

    /// <summary>Checks that each scheme converts to its registry code and back.</summary>
    /// <param name="scheme">The SEPA scheme.</param>
    /// <param name="code">The registry code of the scheme.</param>
    [Theory]
    [InlineData(SepaScheme.CreditTransfer, "SCT")]
    [InlineData(SepaScheme.CoreDirectDebit, "COR")]
    [InlineData(SepaScheme.BusinessToBusinessDirectDebit, "B2B")]
    [InlineData(SepaScheme.CardClearing, "SCC")]
    public void SepaSchemeCodesRoundTrip(SepaScheme scheme, string code)
    {
        Assert.Equal(code, SepaSchemeCodes.ToCode(scheme));
        Assert.True(SepaSchemeCodes.TryParse(code, out var parsed));
        Assert.Equal(scheme, parsed);
    }
}
