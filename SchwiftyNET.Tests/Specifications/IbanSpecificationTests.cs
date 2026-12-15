using Xunit;

namespace SchwiftyNET.Tests.Specifications;

/// <summary>Checks the IbanSpecification model and its BBAN format expressions (README: IbanSpecification, ComponentRange, BbanComponent).</summary>
public sealed class IbanSpecificationTests
{
    /// <summary>Checks that a specification copies its positions and defaults, exposes its layout properties and returns read-only collections.</summary>
    [Fact]
    public void IbanSpecificationCopiesAndExposesRequiredLayoutMetadata()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 8),
            [BbanComponent.AccountCode] = new(8, 18)
        };
        var defaults = new Dictionary<string, string> { ["currency_code"] = "EUR" };
        var specification = new IbanSpecification(
            "de",
            "8!n10!n",
            18,
            "DE2!n8!n10!n",
            22,
            inSepaZone: true,
            positions,
            bicLookupComponents: [BbanComponent.BankCode],
            defaults,
            aspirational: false);

        positions.Clear();
        defaults["currency_code"] = "USD";

        Assert.Equal(new CountryCode("DE"), specification.CountryCode);
        Assert.Equal(18, specification.BbanLength);
        Assert.Equal(22, specification.IbanLength);
        Assert.True(specification.InSepaZone);
        Assert.True(specification.HasPositions);
        Assert.Equal(new ComponentRange(0, 8), specification.Positions[BbanComponent.BankCode]);
        Assert.Equal("EUR", specification.Defaults["currency_code"]);
        Assert.Equal([BbanComponent.BankCode], specification.BicLookupComponents);
        Assert.Throws<NotSupportedException>(() =>
            ((IDictionary<BbanComponent, ComponentRange>)specification.Positions).Add(
                BbanComponent.BranchCode,
                new ComponentRange(0, 1)));
    }

    /// <summary>Checks that a specification rejects an IBAN length other than the BBAN length plus four, and a position beyond the BBAN length.</summary>
    [Fact]
    public void IbanSpecificationValidatesRequiredLengthsAndComponentBounds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new IbanSpecification("DE", "8!n", 8, "DE2!n8!n", 11, false));
        Assert.Throws<ArgumentException>(() =>
            new IbanSpecification(
                "DE",
                "8!n",
                8,
                "DE2!n8!n",
                12,
                false,
                new Dictionary<BbanComponent, ComponentRange>
                {
                    [BbanComponent.BankCode] = new(0, 9)
                }));
    }

    /// <summary>Checks that variable-length letter and alphanumeric segments are matched against the whole BBAN at its required length.</summary>
    [Fact]
    public void VariableLengthAndAlphanumericComponentsAreMatchedAcrossTheFullBban()
    {
        var spec = new IbanSpecification("ZZ", "2a3c", 4, "ZZ2!n2a3c", 8, false);

        new Bban("ZZ", "A1B2").Validate(spec);
        new Bban("ZZ", "AB12").Validate(spec);
        Assert.Throws<BbanFormatException>(() => new Bban("ZZ", "1234").Validate(spec));
        Assert.Throws<BbanFormatException>(() => new Bban("ZZ", "AB123").Validate(spec));
    }

    /// <summary>Checks that a specification rejects a malformed BBAN format expression.</summary>
    /// <param name="format">The malformed BBAN format expression.</param>
    [Theory]
    [InlineData("n")]
    [InlineData("0!n")]
    [InlineData("3!")]
    [InlineData("3!x")]
    [InlineData("3!n!")]
    [InlineData("999999999999999999999999!n")]
    public void InvalidFormatSpecificationsFailExplicitly(string format)
    {
        Assert.Throws<ArgumentException>(() => new IbanSpecification("ZZ", format, 3, "ZZ2!n3!n", 7, false));
    }
}
