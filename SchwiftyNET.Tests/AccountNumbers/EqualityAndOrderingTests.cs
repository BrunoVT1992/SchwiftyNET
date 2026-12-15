using System.Globalization;
using Xunit;

namespace SchwiftyNET.Tests.AccountNumbers;

/// <summary>Checks typed equality, ordering and hashing of IBAN and BBAN values (README: Equality, ordering and hashing).</summary>
public sealed class EqualityAndOrderingTests
{
    /// <summary>Checks typed equality, leading zeros, country-scoped hashing and null comparison contracts.</summary>
    [Fact]
    public void AccountValueSemanticsPreserveTypeCountryAndLeadingZeros()
    {
        var iban = Iban.Parse("DE42430609677000534100");
        var sameIban = Iban.Parse(iban.Formatted.ToLowerInvariant());
        Assert.True(iban.Equals((object)sameIban));
        Assert.False(iban.Equals((object)iban.Value));
        Assert.False(iban.Equals((object)iban.Bban));
        Assert.False(iban.Equals((Iban?)null));
        Assert.False(iban == null);
        Assert.True(iban != null);
        Assert.True((Iban?)null == null);
        Assert.Equal(0, iban.CompareTo(sameIban));
        Assert.True(iban.CompareTo(null) > 0);
        Assert.Single(new HashSet<Iban> { iban, sameIban });
        Assert.Equal(iban.GetHashCode(), StringComparer.Ordinal.GetHashCode(iban.Value));

        var bban = new Bban("DE", "00123");
        var sameBban = new Bban("de", "00 123");
        var otherCountry = new Bban("AT", "00123");
        Assert.True(bban.Equals((object)sameBban));
        Assert.False(bban.Equals((object)bban.Value));
        Assert.False(bban.Equals((object)iban));
        Assert.False(bban.Equals((Bban?)null));
        Assert.False(bban == null);
        Assert.True(bban != null);
        Assert.True((Bban?)null == null);
        Assert.Equal(0, bban.CompareTo(sameBban));
        Assert.True(bban.CompareTo(null) > 0);
        Assert.NotEqual(bban, new Bban("DE", "123"));
        Assert.Equal("0012 3", bban.Formatted);
        Assert.Equal(bban, Bban.Parse("DE", bban.Formatted));
        var values = new Dictionary<Bban, string> { [bban] = "Original" };
        Assert.Equal("Original", values[sameBban]);
        Assert.False(values.ContainsKey(otherCountry));
        Assert.Equal(2, new HashSet<Bban> { bban, sameBban, otherCountry }.Count);
    }

    /// <summary>Checks that IBANs written with different casing and spacing are equal and hash alike, and that ordering is ordinal by normalized value.</summary>
    [Fact]
    public void EqualityAndOrderingUseCanonicalValues()
    {
        var first = Iban.Parse("de89 3704 0044 0532 0130 00");
        var second = Iban.Parse("DE89\u00a03704 0044 0532 0130 00");
        var later = Iban.FromBban("DE", new Bban("DE", "370400440532013001"));

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(Math.Sign(string.CompareOrdinal(first.Value, later.Value)), Math.Sign(first.CompareTo(later)));
    }

    /// <summary>Checks that a BBAN is normalized, that its equality includes the country, and that the constructor rejects invalid or null arguments.</summary>
    [Fact]
    public void BbanNormalizesAndHasCountryScopedEquality()
    {
        var first = new Bban("de", "3704 0044");
        var same = new Bban("DE", "37040044");
        var otherCountry = new Bban("AT", "37040044");

        Assert.Equal(first, same);
        Assert.NotEqual(first, otherCountry);
        Assert.True(first == same);
        Assert.True(first != otherCountry);
        Assert.Equal("3704 0044", first.Formatted);
        Assert.Throws<BbanFormatException>(() => new Bban("DE", "3704!"));
        Assert.Throws<BbanFormatException>(() => new Bban("X", "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban(null!, "1234"));
        Assert.Throws<ArgumentNullException>(() => new Bban("DE", null!));
    }
}
