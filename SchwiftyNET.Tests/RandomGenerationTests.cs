using SchwiftyNET;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RandomGenerationTests
{
    [Theory]
    [InlineData("ZZ", "15!n")]
    [InlineData("YY", "15!a")]
    [InlineData("XX", "15!c")]
    [InlineData("WW", "3!a4!n8!c")]
    public void RandomGenerationIsSeededAndValidatesEachSupportedFixedFormat(string country, string format)
    {
        var specification = new IbanSpecification(country, format, 15, country + "2!n" + format, 19, false);
        var first = Bban.GenerateRandom(specification, new Random(123));
        var second = Bban.GenerateRandom(specification, new Random(123));
        var iban = Iban.GenerateRandom(specification, new Random(123));

        Assert.Equal(first, second);
        Assert.Equal(first, iban.Bban);
        Assert.Equal(iban, Iban.Parse(iban.Value, specification));
        if (format == "15!n")
        {
            Assert.All(first.Value, character => Assert.True(char.IsAsciiDigit(character)));
        }
        else if (format == "15!a")
        {
            Assert.All(first.Value, character => Assert.InRange(character, 'A', 'Z'));
        }
        else if (format == "3!a4!n8!c")
        {
            Assert.All(first.Value[..3], character => Assert.InRange(character, 'A', 'Z'));
            Assert.All(first.Value[3..7], character => Assert.True(char.IsAsciiDigit(character)));
        }
    }

    [Fact]
    public void RandomGenerationHandlesVariableSegmentsWithoutExceedingRequiredLength()
    {
        var specification = new IbanSpecification("ZZ", "3a4n12!c", 15, "ZZ2!n3a4n12!c", 19, false);
        var seenLetterLengths = new HashSet<int>();
        var random = new Random(42);

        for (var index = 0; index < 100; index++)
        {
            var bban = Bban.GenerateRandom(specification, random);
            bban.Validate(specification);
            Assert.Equal(15, bban.Length);
            Assert.Matches("^[A-Z]{1,2}[0-9]{1,2}[A-Z0-9]{12}$", bban.Value);
            seenLetterLengths.Add(char.IsAsciiLetter(bban.Value[1]) ? 2 : 1);
        }

        Assert.Equal([1, 2], seenLetterLengths.OrderBy(value => value));
    }

    [Fact]
    public void RandomGenerationRejectsUnsupportedFormatsAndNullDependencies()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var impossible = new IbanSpecification("ZZ", "1!n1!a", 15, "ZZ2!n1!n1!a", 19, false);
        var tooLong = new IbanSpecification("ZZ", "10!n10!n", 15, "ZZ2!n10!n10!n", 19, false);
        var literalSpace = new IbanSpecification("ZZ", "1!e14!n", 15, "ZZ2!n1!e14!n", 19, false);
        var shortIban = new IbanSpecification("ZZ", "4!n", 4, "ZZ2!n4!n", 8, false);

        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(null!, new Random(1)));
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(specification, null!));
        Assert.Throws<ArgumentNullException>(() => Iban.GenerateRandom(null!, new Random(1)));
        Assert.Throws<ArgumentNullException>(() => Iban.GenerateRandom(specification, null!));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(impossible, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Iban.GenerateRandom(impossible, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(tooLong, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(literalSpace, new Random(1)));
        Assert.Throws<IbanFormatException>(() => Iban.GenerateRandom(shortIban, new Random(1)));
    }
}
