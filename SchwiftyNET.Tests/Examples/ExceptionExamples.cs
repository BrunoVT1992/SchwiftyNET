using Xunit;

namespace SchwiftyNET.Tests.Examples;

/// <summary>Examples for the README section "Exceptions".</summary>
public sealed class ExceptionExamples
{
    /// <summary><see cref="IbanFormatException"/> and <see cref="BbanFormatException"/> can be handled as <see cref="FormatException"/>.</summary>
    [Fact]
    public void FormatExceptionsCanBeHandledAsFormatException()
    {
        Assert.ThrowsAny<FormatException>(() => Iban.Parse("DE00370400440532013000"));
        Assert.ThrowsAny<FormatException>(() => Bban.Parse("DE", "12-3"));
    }

    /// <summary>
    /// <see cref="BbanGenerationException"/> is an <see cref="InvalidOperationException"/> that reports
    /// the number of attempts and keeps the last rejection as its inner exception.
    /// </summary>
    [Fact]
    public void BbanGenerationExceptionReportsTheAttemptsAndTheLastRejection()
    {
        var norwegian = IbanSpecificationRegistry.Default.GetSpecification("NO")!;
        var bodyWithoutValidCheckDigit = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "8601",
            [BbanComponent.AccountCode] = "000006"
        };

        var exception = Assert.ThrowsAny<InvalidOperationException>(() =>
            Bban.GenerateRandom(norwegian, new Random(1), out _, bodyWithoutValidCheckDigit, maxAttempts: 3));

        var generationException = Assert.IsType<BbanGenerationException>(exception);
        Assert.Equal(3, generationException.Attempts);
        Assert.IsType<BbanFormatException>(generationException.InnerException);
    }
}
