using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Bban".</summary>
public sealed class BbanExamples
{
    private const string Value = "370400440532013000";
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;

    /// <summary>A BBAN is normalized and bound to its country.</summary>
    [Fact]
    public void ConstructorNormalizesAndBindsTheCountry()
    {
        var bban = new Bban("de", "3704 0044 0532 0130 00");

        Assert.Equal(new CountryCode("DE"), bban.CountryCode);
        Assert.Equal(Value, bban.Value);
        Assert.Equal(18, bban.Length);
        Assert.Equal("3704 0044 0532 0130 00", bban.Formatted);
    }

    /// <summary><c>Parse</c> without a specification only checks the country code and the characters.</summary>
    [Fact]
    public void ParseUsesBasicValidationOnly()
    {
        Assert.Equal("123", Bban.Parse("DE", "123").Value);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", "12-3"));
    }

    /// <summary><c>Parse</c> with a specification also validates the layout.</summary>
    [Fact]
    public void ParseWithSpecificationValidatesTheLayout()
    {
        Assert.Equal(Value, Bban.Parse("DE", Value, German).Value);
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", "123", German));
    }

    /// <summary>Both <c>TryParse</c> overloads return <c>false</c> and a <c>null</c> result instead of throwing.</summary>
    [Fact]
    public void TryParseReturnsFalseInsteadOfThrowing()
    {
        Assert.True(Bban.TryParse("DE", Value, out var parsed));
        Assert.Equal(Value, parsed!.Value);
        Assert.True(Bban.TryParse("DE", Value, German, out _));

        Assert.False(Bban.TryParse("DE", "12-3", out var invalid));
        Assert.Null(invalid);
        Assert.False(Bban.TryParse("DE", "123", German, out _));
        Assert.False(Bban.TryParse(null, null, out _));
    }

    /// <summary><c>Validate</c> throws when the country or the format does not match the specification.</summary>
    [Fact]
    public void ValidateThrowsOnACountryOrFormatMismatch()
    {
        new Bban("DE", Value).Validate(German);

        Assert.Throws<BbanFormatException>(() => new Bban("DE", "123").Validate(German));
        Assert.Throws<BbanFormatException>(() => new Bban("FR", Value).Validate(German));
    }

    /// <summary><c>ValidateNationalChecksum</c> reports the national checksum status of the BBAN.</summary>
    [Fact]
    public void ValidateNationalChecksumReportsAStatus()
    {
        var bban = new Bban("DE", Value);

        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(German));
    }

    /// <summary><c>ThrowIfInvalidNationalChecksum</c> throws only for an invalid national checksum.</summary>
    [Fact]
    public void ThrowIfInvalidNationalChecksumThrowsOnlyForAnInvalidChecksum()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var hungarian = IbanSpecificationRegistry.Default.GetSpecification("HU")!;

        new Bban("DE", "370400440532013000").ThrowIfInvalidNationalChecksum(german);
        new Bban("HU", "117730161111101800000000").ThrowIfInvalidNationalChecksum(hungarian);
        Assert.Throws<BbanFormatException>(() => new Bban("DE", "370400440532014000").ThrowIfInvalidNationalChecksum(german));
    }
}
