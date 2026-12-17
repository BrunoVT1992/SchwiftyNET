using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Iban".</summary>
public sealed class IbanExamples
{
    private const string Value = "DE89370400440532013000";
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
    private static readonly IbanSpecification Belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;

    /// <summary>An IBAN exposes its normalized value, country, check digits and BBAN.</summary>
    [Fact]
    public void PropertiesExposeTheParts()
    {
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");

        Assert.Equal(Value, iban.Value);
        Assert.Equal(new CountryCode("DE"), iban.CountryCode);
        Assert.Equal("89", iban.ChecksumDigits);
        Assert.Equal(new Bban("DE", "370400440532013000"), iban.Bban);
        Assert.Equal(22, iban.Length);
        Assert.Equal("DE89 3704 0044 0532 0130 00", iban.Formatted);
        Assert.Equal(Value, iban.ToString());
    }

    /// <summary>The constructor and <c>Parse</c> validate the generic structure and the check digits.</summary>
    [Fact]
    public void ParseValidatesStructureAndCheckDigits()
    {
        Assert.Equal(new Iban(Value), Iban.Parse(Value));
        Assert.Throws<IbanFormatException>(() => Iban.Parse("DE00370400440532013000"));
    }

    /// <summary><c>Parse</c> with a specification also validates the country layout.</summary>
    [Fact]
    public void ParseWithSpecificationValidatesTheLayout()
    {
        Assert.Equal(Value, Iban.Parse(Value, German).Value);
        Assert.Throws<IbanFormatException>(() => Iban.Parse(Value, Belgian));
    }

    /// <summary>Both <c>TryParse</c> overloads return <c>false</c> and a <c>null</c> result instead of throwing.</summary>
    [Fact]
    public void TryParseReturnsFalseInsteadOfThrowing()
    {
        Assert.True(Iban.TryParse(Value, out var parsed));
        Assert.Equal(Value, parsed!.Value);
        Assert.True(Iban.TryParse(Value, German, out _));

        Assert.False(Iban.TryParse("DE00370400440532013000", out var invalid));
        Assert.Null(invalid);
        Assert.False(Iban.TryParse(Value, Belgian, out _));
        Assert.False(Iban.TryParse(null, out _));
    }

    /// <summary><c>FromBban</c> calculates the check digits; the country must match the BBAN.</summary>
    [Fact]
    public void FromBbanCalculatesTheCheckDigits()
    {
        var bban = new Bban("DE", "370400440532013000");

        Assert.Equal(Value, Iban.FromBban("DE", bban).Value);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban("AT", bban));
    }

    /// <summary><c>FromBban</c> with a specification also validates the result against the layout.</summary>
    [Fact]
    public void FromBbanWithSpecificationValidatesTheLayout()
    {
        Assert.Equal(Value, Iban.FromBban(new Bban("DE", "370400440532013000"), German).Value);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban(new Bban("DE", "37040044053201300A"), German));
    }

    /// <summary><c>Validate</c> throws when the country, length or BBAN format does not match the specification.</summary>
    [Fact]
    public void ValidateThrowsOnALayoutMismatch()
    {
        var iban = Iban.Parse(Value);

        iban.Validate(German);
        Assert.Throws<IbanFormatException>(() => iban.Validate(Belgian));
    }

    /// <summary><c>ValidateNationalChecksum</c> validates the layout first, then reports the national checksum status.</summary>
    [Fact]
    public void ValidateNationalChecksumReportsAStatus()
    {
        var iban = Iban.Parse(Value);

        Assert.Equal(NationalChecksumStatus.Valid, iban.ValidateNationalChecksum(German));
        Assert.Throws<IbanFormatException>(() => iban.ValidateNationalChecksum(Belgian));
    }

    /// <summary><c>Numeric</c> is the number used for the ISO 7064 check; its remainder modulo 97 is 1.</summary>
    [Fact]
    public void NumericIsTheIso7064Number()
    {
        var iban = Iban.Parse("DE89 3704 0044 0532 0130 00");

        Assert.Equal(System.Numerics.BigInteger.Parse("370400440532013000131489"), iban.Numeric);
        Assert.Equal(1, (int)(iban.Numeric % 97));
    }

    /// <summary><c>FromBban</c> and <c>ThrowIfInvalidNationalChecksum</c> reject an invalid national checksum on request.</summary>
    [Fact]
    public void FromBbanRejectsAnInvalidNationalChecksumOnRequest()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var invalid = new Bban("DE", "290909008840017000");

        Assert.Equal("DE20290909008840017000", Iban.FromBban(invalid, german).Value);
        Assert.Throws<IbanFormatException>(() => Iban.FromBban(invalid, german, validateNationalChecksum: true));
        Assert.Throws<IbanFormatException>(() => Iban.FromBban(invalid, german).ThrowIfInvalidNationalChecksum(german));
    }
}
