using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Validation levels".</summary>
public sealed class ValidationLevelExamples
{
    private const string GermanIban = "DE89370400440532013000";
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;

    /// <summary>Level 1: generic IBAN parsing checks characters, length, country code and ISO 7064 check digits.</summary>
    [Fact]
    public void GenericIbanParsingChecksStructureAndCheckDigits()
    {
        Assert.Equal(GermanIban, Iban.Parse(GermanIban).Value);
        Assert.Throws<IbanFormatException>(() => Iban.Parse("DE00370400440532013000"));
        Assert.Throws<IbanFormatException>(() => Iban.Parse("DE89-3704"));
    }

    /// <summary>Level 1 does not know country layouts: a German IBAN that is too short still parses generically.</summary>
    [Fact]
    public void GenericIbanParsingDoesNotCheckTheCountryLayout()
    {
        var tooShort = Iban.FromBban("DE", new Bban("DE", "12345678901"));

        Assert.True(Iban.TryParse(tooShort.Value, out _));
        Assert.False(IbanSpecificationRegistry.Default.TryParseIban(tooShort.Value, out _));
    }

    /// <summary>Level 1 for a BBAN only checks the country code and the characters.</summary>
    [Fact]
    public void GenericBbanParsingChecksCountryCodeAndCharactersOnly()
    {
        Assert.Equal("123", Bban.Parse("DE", "123").Value);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", "12-3"));
        Assert.Throws<BbanFormatException>(() => Bban.Parse("D1", "123"));
    }

    /// <summary>Level 2: a specification adds the country, the exact length and the BBAN character format.</summary>
    [Fact]
    public void CountryLayoutValidationChecksLengthAndFormat()
    {
        var tooShort = Iban.FromBban("DE", new Bban("DE", "12345678901"));

        Assert.Equal(GermanIban, IbanSpecificationRegistry.Default.ParseIban(GermanIban).Value);
        Assert.Equal(GermanIban, Iban.Parse(GermanIban, German).Value);
        Assert.Throws<IbanFormatException>(() => IbanSpecificationRegistry.Default.ParseIban(tooShort.Value));
        Assert.Throws<IbanFormatException>(() => Iban.Parse(tooShort.Value, German));
        Assert.Throws<IbanFormatException>(() => tooShort.Validate(German));
    }

    /// <summary>Level 3: a national checksum is only verified when requested, so a wrong one still parses.</summary>
    [Fact]
    public void NationalChecksumsAreOnlyVerifiedOnRequest()
    {
        var belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;

        var iban = IbanSpecificationRegistry.Default.ParseIban("BE41539007547035");

        Assert.Equal(NationalChecksumStatus.Invalid, iban.ValidateNationalChecksum(belgian));
        Assert.False(IbanSpecificationRegistry.Default.IsValidIbanWithNationalChecksum(iban.Value));
    }

    /// <summary>An invalid IBAN cannot be represented as an <see cref="Iban"/> value.</summary>
    [Fact]
    public void InvalidIbansCannotBeRepresented()
    {
        Assert.False(Iban.TryParse("DE00370400440532013000", out var iban));
        Assert.Null(iban);
        Assert.Throws<IbanFormatException>(() => new Iban("DE00370400440532013000"));
    }

    /// <summary>BIC parsing checks structure only; country assignment and the SWIFT prefix are separate checks.</summary>
    [Fact]
    public void BicParsingChecksStructureOnly()
    {
        Assert.Equal("COBAZZFF", Bic.Parse("COBAZZFF").Value);
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("COBAZZFF"));
        Assert.Equal("1OBADEFF", Bic.Parse("1OBADEFF").Value);
        Assert.Throws<FormatException>(() => Bic.Parse("1OBADEFF", enforceSwiftStructure: true));
    }
}
