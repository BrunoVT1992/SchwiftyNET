using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Error handling": which exception each situation throws.</summary>
public sealed class ErrorHandlingExamples
{
    private static readonly IbanSpecification German = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
    private static readonly IbanSpecification French = IbanSpecificationRegistry.Default.GetSpecification("FR")!;
    private static readonly Iban GermanIban = Iban.Parse("DE89370400440532013000");

    /// <summary>A malformed IBAN, or one that does not match the layout, throws <see cref="IbanFormatException"/>.</summary>
    [Fact]
    public void MalformedIbanOrLayoutMismatchThrowsIbanFormatException()
    {
        Assert.Throws<IbanFormatException>(() => Iban.Parse("DE00370400440532013000"));
        Assert.Throws<IbanFormatException>(() => GermanIban.Validate(French));
    }

    /// <summary>A malformed BBAN, or one that does not match the layout, throws <see cref="BbanFormatException"/>.</summary>
    [Fact]
    public void MalformedBbanOrLayoutMismatchThrowsBbanFormatException()
    {
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", "12-3"));
        Assert.Throws<BbanFormatException>(() => Bban.Parse("DE", "123", German));
    }

    /// <summary>A malformed BIC, an unassigned BIC country or an invalid SWIFT prefix throws <see cref="FormatException"/>.</summary>
    [Fact]
    public void InvalidBicThrowsFormatException()
    {
        Assert.Throws<FormatException>(() => Bic.Parse("COBADEF"));
        Assert.Throws<FormatException>(() => Bic.ParseWithIsoCountry("COBAZZFF"));
        Assert.Throws<FormatException>(() => Bic.Parse("1OBADEFF", enforceSwiftStructure: true));
    }

    /// <summary>Null, empty or otherwise invalid arguments throw the standard argument exceptions.</summary>
    [Fact]
    public void InvalidArgumentsThrowArgumentExceptions()
    {
        Assert.Throws<ArgumentNullException>(() => Iban.Parse(null!));
        Assert.Throws<ArgumentException>(() => Bban.Parse("DE", ""));
        Assert.Throws<ArgumentException>(() => Country.GetByAlpha2("D"));
        Assert.Throws<ArgumentOutOfRangeException>(() => GermanIban.GetComponent(German, (BbanComponent)99));
    }

    /// <summary>An unknown bank code throws <see cref="KeyNotFoundException"/> where a bank is required.</summary>
    [Fact]
    public void UnknownBankCodeThrowsKeyNotFoundException()
    {
        Assert.Throws<KeyNotFoundException>(() => BankRegistry.Default.GetBicCandidates("DE", "00000000"));
        Assert.Throws<KeyNotFoundException>(() => Bic.FromBankCode("DE", "00000000"));
    }

    /// <summary>An unregistered checksum method throws <see cref="NotSupportedException"/>.</summary>
    [Fact]
    public void UnregisteredChecksumMethodThrowsNotSupportedException()
    {
        var components = new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = "0417164300" };

        Assert.Throws<NotSupportedException>(() => NationalChecksum.Calculate("NL", components));
    }

    /// <summary>Random generation that runs out of attempts throws <see cref="BbanGenerationException"/>.</summary>
    [Fact]
    public void ExhaustedRandomGenerationThrowsBbanGenerationException()
    {
        var norwegian = IbanSpecificationRegistry.Default.GetSpecification("NO")!;
        var bodyWithoutValidCheckDigit = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "8601",
            [BbanComponent.AccountCode] = "000006"
        };

        Assert.Throws<BbanGenerationException>(() =>
            Iban.GenerateRandom(norwegian, new Random(1), out _, bodyWithoutValidCheckDigit, maxAttempts: 3));
    }

    /// <summary>The <c>TryParse</c> methods return <c>false</c> for malformed input but still throw for invalid dependencies.</summary>
    [Fact]
    public void TryParseReturnsFalseForMalformedInputOnly()
    {
        Assert.False(Iban.TryParse("not an iban", out var iban));
        Assert.Null(iban);
        Assert.Throws<ArgumentNullException>(() => Iban.TryParse("DE89370400440532013000", null!, out _));
    }

    /// <summary>Members that take a specification first validate the account number against it.</summary>
    [Fact]
    public void LookupsThrowWhenTheSpecificationDoesNotMatch()
    {
        Assert.Throws<IbanFormatException>(() => GermanIban.FindBank(French));
        Assert.Throws<IbanFormatException>(() => GermanIban.IsInSepaZone(French));
        Assert.Throws<BbanFormatException>(() => GermanIban.Bban.GetBicCandidates(French));
    }
}
