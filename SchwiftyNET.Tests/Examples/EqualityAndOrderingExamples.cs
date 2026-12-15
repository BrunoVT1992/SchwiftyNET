using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Equality, ordering and hashing".</summary>
public sealed class EqualityAndOrderingExamples
{
    /// <summary>Two IBANs are equal when their normalized values match.</summary>
    [Fact]
    public void IbansCompareByNormalizedValue()
    {
        var first = Iban.Parse("DE89 3704 0044 0532 0130 00");
        var second = Iban.Parse("de89370400440532013000");

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(0, first.CompareTo(second));
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Single(new HashSet<Iban> { first, second });
    }

    /// <summary>BBAN equality and ordering include the country.</summary>
    [Fact]
    public void BbansCompareByCountryAndValue()
    {
        var sorted = new[] { new Bban("DE", "A"), new Bban("DE", "1"), new Bban("AT", "Z") };

        Array.Sort(sorted);

        Assert.Equal(new Bban("DE", "00123"), new Bban("de", "00 123"));
        Assert.NotEqual(new Bban("DE", "00123"), new Bban("AT", "00123"));
        Assert.Equal(["AT:Z", "DE:1", "DE:A"], sorted.Select(bban => $"{bban.CountryCode}:{bban.Value}"));
    }

    /// <summary>A BIC with an explicit <c>XXX</c> suffix differs from the same BIC without it, although the canonical values match.</summary>
    [Fact]
    public void BicsKeepAnExplicitPrimaryOfficeSuffix()
    {
        var shortForm = Bic.Parse("COBADEFF");
        var longForm = Bic.Parse("COBADEFFXXX");

        Assert.NotEqual(shortForm, longForm);
        Assert.Equal(shortForm.CanonicalValue, longForm.CanonicalValue);
        Assert.True(shortForm.CompareTo(longForm) < 0);
    }

    /// <summary>Equality is typed: an IBAN never equals a string or its own BBAN.</summary>
    [Fact]
    public void EqualityIsTyped()
    {
        var iban = Iban.Parse("DE89370400440532013000");

        Assert.False(iban.Equals((object)iban.Value));
        Assert.False(iban.Equals((object)iban.Bban));
    }

    /// <summary>Ordering is ordinal, and <c>null</c> sorts before any value.</summary>
    [Fact]
    public void NullSortsBeforeAnyValue()
    {
        var spanish = Iban.Parse("ES9121000418450200051332");
        var german = Iban.Parse("DE89370400440532013000");
        var values = new List<Iban?> { spanish, null, german };

        values.Sort();

        Assert.Null(values[0]);
        Assert.Same(german, values[1]);
        Assert.Same(spanish, values[2]);
    }

    /// <summary>The registry model types are records with value equality.</summary>
    [Fact]
    public void RegistryModelsUseValueEquality()
    {
        Assert.Equal(new CountryCode("BE"), new CountryCode("be"));
        Assert.Equal(new ComponentRange(0, 2), new ComponentRange(0, 2));
        Assert.Equal(new Bank("ZZ", "01", null, "Example"), new Bank("ZZ", "01", null, "Example"));
        Assert.Equal(Country.Belgium, Country.Belgium);
    }
}
