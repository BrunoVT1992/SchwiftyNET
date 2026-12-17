using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Generation;

/// <summary>Checks Bban.GenerateRandom and Iban.GenerateRandom (README: Constrained random generation).</summary>
public sealed class RandomGenerationTests
{
    /// <summary>Checks every real layout with deterministic generation and explicit verification availability.</summary>
    [Fact]
    public void EveryCountryGeneratesReproduciblyWithExplicitStatus()
    {
        foreach (var specification in IbanSpecificationRegistry.Default.Specifications)
        {
            var banks = new BankRegistry([]);
            var bban = Bban.GenerateRandom(specification, new Random(73), banks, out var status, useRegistry: false);
            var iban = Iban.GenerateRandom(specification, new Random(73), banks, out var ibanStatus, useRegistry: false);
            Assert.Equal(bban, iban.Bban);
            Assert.Equal(status, ibanStatus);
            Assert.Equal(status, bban.ValidateNationalChecksum(specification, banks));
            Assert.Equal(iban, Iban.Parse(iban.Value, specification));
            Assert.Equal(NationalChecksum.GetAlgorithms(specification.CountryCode.Value).Count > 0 &&
                specification.CountryCode.Value != "DE" ? NationalChecksumStatus.Valid :
                specification.CountryCode.Value == "DE" ? NationalChecksumStatus.UnknownBank :
                specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0
                    ? NationalChecksumStatus.UnsupportedAlgorithm : NationalChecksumStatus.NotApplicable, status);
            var registered = Bban.GenerateRandom(specification, new Random(73), BankRegistry.Default, out var registeredStatus);
            Assert.Equal(registeredStatus, registered.ValidateNationalChecksum(specification, BankRegistry.Default));
        }
    }

    /// <summary>Checks omitted and null registry arguments use the built-in registries for generation.</summary>
    [Fact]
    public void GenerationDefaultsToBuiltInRegistries()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var expectedBban = Bban.GenerateRandom(specification, new Random(73), BankRegistry.Default, out var expectedStatus);
        var expectedIban = Iban.GenerateRandom(specification, new Random(73), BankRegistry.Default, out var expectedIbanStatus);

        Assert.Equal(expectedBban, Bban.GenerateRandom(specification, new Random(73)));
        Assert.Equal(expectedBban, Bban.GenerateRandom(specification, new Random(73), null, out var nullBbanStatus));
        Assert.Equal(expectedStatus, nullBbanStatus);
        Assert.Equal(expectedBban, Bban.GenerateRandom(specification, new Random(73), out var omittedBbanStatus));
        Assert.Equal(expectedStatus, omittedBbanStatus);
        Assert.Equal(expectedIban, Iban.GenerateRandom(specification, new Random(73)));
        Assert.Equal(expectedIban, Iban.GenerateRandom(specification, new Random(73), null, out var nullIbanStatus));
        Assert.Equal(expectedIbanStatus, nullIbanStatus);
        Assert.Equal(expectedIban, Iban.GenerateRandom(specification, new Random(73), out var omittedIbanStatus));
        Assert.Equal(expectedIbanStatus, omittedIbanStatus);

        var selectedBban = Bban.GenerateRandom(new SelectionRandom(0), IbanSpecificationRegistry.Default,
            BankRegistry.Default, out var selectedStatus);
        var defaultSelectedBban = Bban.GenerateRandom(new SelectionRandom(0), out var defaultSelectedStatus);
        Assert.Equal(selectedBban, defaultSelectedBban);
        Assert.Equal(selectedStatus, defaultSelectedStatus);
        var nullSelectedBban = Bban.GenerateRandom(new SelectionRandom(0), null, null, out var nullSelectedStatus);
        Assert.Equal(selectedBban, nullSelectedBban);
        Assert.Equal(selectedStatus, nullSelectedStatus);
        var selectedIban = Iban.GenerateRandom(new SelectionRandom(0), IbanSpecificationRegistry.Default,
            BankRegistry.Default, out var selectedIbanStatus);
        var defaultSelectedIban = Iban.GenerateRandom(new SelectionRandom(0), out var defaultSelectedIbanStatus);
        Assert.Equal(selectedIban, defaultSelectedIban);
        Assert.Equal(selectedIbanStatus, defaultSelectedIbanStatus);
        var nullSelectedIban = Iban.GenerateRandom(new SelectionRandom(0), null, null, out var nullSelectedIbanStatus);
        Assert.Equal(selectedIban, nullSelectedIban);
        Assert.Equal(selectedIbanStatus, nullSelectedIbanStatus);
    }

    /// <summary>Checks active-only sampling, explicit retired-bank lookup and no-registry behavior.</summary>
    [Fact]
    public void BankSelectionUsesActiveRecordsAndAlwaysResolvesExplicitKeys()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var banks = new BankRegistry([
            new Bank("DE", "11111111", null, "Active", checksumAlgorithm: "09"),
            new Bank("DE", "22222222", null, "Closed", checksumAlgorithm: "ZZ", status: BankStatus.Closed)]);
        for (var seed = 0; seed < 10; seed++)
        {
            var generated = Bban.GenerateRandom(specification, new Random(seed), banks, out var status);
            Assert.Equal("11111111", generated.GetComponent(specification, BbanComponent.BankCode));
            Assert.Equal(NationalChecksumStatus.Valid, status);
        }
        var explicitBank = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "22222222" };
        var pinned = Bban.GenerateRandom(specification, new Random(1), banks, out var unsupported, explicitBank, useRegistry: false);
        Assert.Equal("22222222", pinned.GetComponent(specification, BbanComponent.BankCode));
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, unsupported);
        var randomBank = Bban.GenerateRandom(specification, new Random(1), banks, out var unknown, useRegistry: false);
        Assert.NotEqual("11111111", randomBank.GetComponent(specification, BbanComponent.BankCode));
        Assert.Equal(NationalChecksumStatus.UnknownBank, unknown);
        var retiredOnly = new BankRegistry([new Bank("DE", "22222222", null, "Closed", checksumAlgorithm: "09", status: BankStatus.Closed)]);
        Bban.GenerateRandom(specification, new Random(1), retiredOnly, out var missing);
        Assert.Equal(NationalChecksumStatus.UnknownBank, missing);
    }

    /// <summary>Checks exact constraint goldens, combined-code splitting and explicit branch precedence.</summary>
    [Fact]
    public void ConstraintsAreNormalizedPaddedAndNotMutated()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("GB")!;
        foreach (var branch in new[] { "", " ", "999999" })
        {
            var constraints = new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = " nwbk 601613 ",
                [BbanComponent.BranchCode] = branch,
                [BbanComponent.AccountCode] = "31926819"
            };
            var original = constraints.ToArray();
            var bban = Bban.GenerateRandom(specification, new Random(1), new BankRegistry([]), out var status, constraints);
            Assert.Equal(branch == "999999" ? "NWBK99999931926819" : "NWBK60161331926819", bban.Value);
            Assert.Equal(NationalChecksumStatus.NotApplicable, status);
            Assert.Equal(original, constraints.ToArray());
        }
        var belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "539", [BbanComponent.AccountCode] = "75470",
            [BbanComponent.NationalChecksumDigits] = "99"
        };
        Assert.Equal("BE68539007547034", Iban.GenerateRandom(belgian, new Random(1), new BankRegistry([]), out var valid, values).Value);
        Assert.Equal(NationalChecksumStatus.Valid, valid);
        var unsupportedBank = new BankRegistry([new Bank("BE", "539", null, "Unavailable", checksumAlgorithm: "ZZ")]);
        Assert.Equal("BE68539007547034", Iban.GenerateRandom(belgian, new Random(1), unsupportedBank, out var unsupportedStatus, values).Value);
        Assert.Equal(NationalChecksumStatus.UnsupportedAlgorithm, unsupportedStatus);
    }

    /// <summary>Checks ranked composite lookup and generation of missing lookup components from bank metadata.</summary>
    [Fact]
    public void CompositeKeysUseTheSameRankingAsValidation()
    {
        var specification = new IbanSpecification("DE", "8!n10!n", 18, "DE2!n8!n10!n", 22, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 4), [BbanComponent.BranchCode] = new(4, 8),
                [BbanComponent.AccountCode] = new(8, 18)
            }, [BbanComponent.BankCode, BbanComponent.BranchCode]);
        var banks = new BankRegistry([
            new Bank("DE", "37040044", null, "Lower", checksumAlgorithm: "ZZ"),
            new Bank("DE", "37040044", null, "Primary", primary: true, checksumAlgorithm: "09")]);
        var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "3704", [BbanComponent.BranchCode] = "44" };
        var bban = Bban.GenerateRandom(specification, new Random(1), banks, out var status, constraints, useRegistry: false);
        Assert.StartsWith("37040044", bban.Value);
        Assert.Equal(NationalChecksumStatus.Valid, status);
        Assert.Equal(status, bban.ValidateNationalChecksum(specification, banks));
        Assert.StartsWith("37040044", Bban.GenerateRandom(specification, new Random(1), banks, out status).Value);
        Assert.Equal(NationalChecksumStatus.Valid, status);
    }

    /// <summary>Checks pinned embedded inputs are never repaired, including exact bounded exhaustion and a later successful candidate.</summary>
    [Fact]
    public void PinnedEmbeddedDigitsExhaustRatherThanBeingChanged()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var banks = new BankRegistry([new Bank("DE", "00000000", null, "Modulus", checksumAlgorithm: "00")]);
        var invalid = new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = "0000000001" };
        var error = Assert.Throws<BbanGenerationException>(() => Bban.GenerateRandom(
            specification, new Random(1), banks, out _, invalid, maxAttempts: 3));
        Assert.Equal(3, error.Attempts);
        Assert.IsType<BbanFormatException>(error.InnerException);
        Assert.Equal("0000000001", invalid[BbanComponent.AccountCode]);
        var scripted = new ScriptedRandom("000000000000000000", "000000000000000000", "000000000000000000");
        Assert.Throws<BbanGenerationException>(() => Bban.GenerateRandom(specification, scripted, banks, out _, invalid, maxAttempts: 3));
        Assert.Equal(54, scripted.DigitsConsumed);
        var retryBank = new BankRegistry([new Bank("DE", "00000000", null, "Retry", checksumAlgorithm: "31")]);
        var retryRandom = new ScriptedRandom("000000001000000010", "000000000263160160");
        var retry = Bban.GenerateRandom(specification, retryRandom, retryBank, out var retryStatus, maxAttempts: 2);
        Assert.Equal("000000000263160165", retry.Value);
        Assert.Equal(36, retryRandom.DigitsConsumed);
        Assert.Equal(NationalChecksumStatus.Valid, retryStatus);
        var complexBank = new BankRegistry([new Bank("DE", "00000000", null, "Complex", checksumAlgorithm: "68")]);
        Assert.Equal("000000001239567892", Bban.GenerateRandom(specification,
            new ScriptedRandom("000000001234567890"), complexBank, out var complexStatus, maxAttempts: 1).Value);
        Assert.Equal(NationalChecksumStatus.Valid, complexStatus);
        var norwegian = IbanSpecificationRegistry.Default.GetSpecification("NO")!;
        var norwegianBank = new BankRegistry([new Bank("NO", "0000", null, "Modulus")]);
        var norwegianRandom = new ScriptedRandom("0000" + "000006" + "0", "0000" + "000000" + "0");
        Assert.Equal("00000000000", Bban.GenerateRandom(norwegian, norwegianRandom, norwegianBank,
            out var norwegianStatus, maxAttempts: 2).Value);
        Assert.Equal(22, norwegianRandom.DigitsConsumed);
        Assert.Equal(NationalChecksumStatus.Valid, norwegianStatus);
        var czech = IbanSpecificationRegistry.Default.GetSpecification("CZ")!;
        var branch = new Dictionary<BbanComponent, string> { [BbanComponent.BranchCode] = "000060" };
        Assert.Throws<BbanGenerationException>(() => Bban.GenerateRandom(czech, new Random(1), new BankRegistry([]), out _, branch, maxAttempts: 2));
        var validBranch = new Dictionary<BbanComponent, string> { [BbanComponent.BranchCode] = "000019" };
        var generated = Bban.GenerateRandom(czech, new Random(1), new BankRegistry([]), out var status, validBranch);
        Assert.Equal("000019", generated.GetComponent(czech, BbanComponent.BranchCode));
        Assert.Equal(NationalChecksumStatus.Valid, status);
    }

    /// <summary>Checks every German registration and source repair variant through pinned generation inputs.</summary>
    [Fact]
    public void GermanReferenceVectorsSupportPinnedAndUnpinnedGeneration()
    {
        foreach (var (account, method) in GermanNationalChecksumFixtures.Success)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
            var banks = new BankRegistry([new Bank("DE", "00000000", null, "Method", checksumAlgorithm: method)]);
            var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = account };
            var bban = Bban.GenerateRandom(specification, new Random(1), banks, out var status, constraints, maxAttempts: 1);
            Assert.Equal(account, bban.GetComponent(specification, BbanComponent.AccountCode));
            Assert.Equal(NationalChecksumStatus.Valid, status);
            var repaired = Bban.GenerateRandom(specification, new ScriptedRandom("00000000" + account), banks,
                out var repairedStatus, maxAttempts: 1);
            Assert.Equal(NationalChecksumStatus.Valid, repairedStatus);
            Assert.Equal(repairedStatus, repaired.ValidateNationalChecksum(specification, banks));
        }
        foreach (var method in new[] { "01", "03", "04", "05", "07", "09", "14", "15", "18", "20", "28", "33", "60", "75" })
        {
            var account = method == "75" ? "0000123455" : "0000000000";
            var banks = new BankRegistry([new Bank("DE", "00000000", null, "Method", checksumAlgorithm: method)]);
            var bban = Bban.GenerateRandom(IbanSpecificationRegistry.Default.GetSpecification("DE")!, new Random(1), banks,
                out var status, new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = account }, maxAttempts: 1);
            Assert.EndsWith(account, bban.Value);
            Assert.Equal(NationalChecksumStatus.Valid, status);
            Bban.GenerateRandom(IbanSpecificationRegistry.Default.GetSpecification("DE")!, new ScriptedRandom("00000000" + account),
                banks, out var repairedStatus, maxAttempts: 1);
            Assert.Equal(NationalChecksumStatus.Valid, repairedStatus);
        }
        foreach (var (method, bank, account) in new[] { ("53", "80053782", "0483310010"), ("B6", "80053782", "0483310010"), ("C0", "13051172", "1234567896") })
        {
            var banks = new BankRegistry([new Bank("DE", bank, null, "ESER", checksumAlgorithm: method)]);
            var values = new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = account };
            Assert.Equal(bank + account, Bban.GenerateRandom(IbanSpecificationRegistry.Default.GetSpecification("DE")!,
                new Random(1), banks, out var status, values, maxAttempts: 1).Value);
            Assert.Equal(NationalChecksumStatus.Valid, status);
            Bban.GenerateRandom(IbanSpecificationRegistry.Default.GetSpecification("DE")!, new ScriptedRandom(bank + account),
                banks, out var repairedStatus, maxAttempts: 1);
            Assert.Equal(NationalChecksumStatus.Valid, repairedStatus);
        }
    }

    /// <summary>Checks real currency defaults, explicit override and their unverified status.</summary>
    /// <param name="country">The country with a default.</param>
    /// <param name="currency">The expected default currency.</param>
    [Theory]
    [InlineData("MU", "MUR")]
    [InlineData("SC", "SCR")]
    public void DefaultsAndOverridesAreApplied(string country, string currency)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        var constraints = new Dictionary<BbanComponent, string>();
        Assert.Equal(currency, Bban.GenerateRandom(specification, new Random(1), new BankRegistry([]), out _, constraints)
            .GetComponent(specification, BbanComponent.CurrencyCode));
        constraints[BbanComponent.CurrencyCode] = " usd ";
        Assert.Equal("USD", Bban.GenerateRandom(specification, new Random(1), new BankRegistry([]), out var status, constraints)
            .GetComponent(specification, BbanComponent.CurrencyCode));
        Assert.Equal(NationalChecksumStatus.NotApplicable, status);
    }

    /// <summary>Checks invalid arguments, unsupported constraints and generation formats without retrying unrelated failures.</summary>
    [Fact]
    public void InvalidAndUnsupportedInputsFailExplicitly()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
        var banks = new BankRegistry([]);
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(null!, new Random(1), banks, out _));
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(specification, null!, banks, out _));
        var fallback = Bban.GenerateRandom(specification, new Random(1), null, out var fallbackStatus);
        Assert.Equal(fallbackStatus, fallback.ValidateNationalChecksum(specification));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.GenerateRandom(specification, new Random(1), banks, out _, maxAttempts: 0));
        foreach (var value in new[] { "!", "1234", null! })
        {
            Assert.Throws<ArgumentException>(() => Bban.GenerateRandom(specification, new Random(1), banks, out _,
                new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = value }));
        }
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.GenerateRandom(specification, new Random(1), banks, out _,
            new Dictionary<BbanComponent, string> { [(BbanComponent)999] = "1" }));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(specification, new Random(1), banks, out _,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = "EUR" }));
        var noPositions = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        Assert.Equal(NationalChecksumStatus.NotApplicable,
            GenerateStatus(noPositions, banks));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(noPositions, new Random(1), banks, out _,
            new Dictionary<BbanComponent, string> { [BbanComponent.AccountCode] = "1" }));
        var spaces = new IbanSpecification("ZZ", "1!e14!n", 15, "ZZ2!n1!e14!n", 19, false);
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(spaces, new Random(1), banks, out _));
        var noChecksumPositions = new IbanSpecification("BE", "12!n", 12, "BE2!n12!n", 16, false);
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(noChecksumPositions, new Random(1), banks, out _));
        var mismatch = new BankRegistry([new Bank("BE", "1234", null, "Oversized metadata")]);
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(specification, new Random(1), mismatch, out _));
        var variable = new IbanSpecification("ZZ", "2n3a15c", 15, "ZZ2!n2n3a15c", 19, false);
        var generated = Bban.GenerateRandom(variable, new Random(1), banks, out var variableStatus);
        generated.Validate(variable);
        Assert.Equal(NationalChecksumStatus.NotApplicable, variableStatus);
    }

    private static NationalChecksumStatus GenerateStatus(IbanSpecification specification, BankRegistry banks)
    {
        Bban.GenerateRandom(specification, new Random(1), banks, out var status);
        return status;
    }

    /// <summary>Checks every bank-registry country can be selected, and absent country/specification errors are explicit.</summary>
    [Fact]
    public void CountrySelectionUsesTheBankRegistryCountryInventory()
    {
        var banks = BankRegistry.Default;
        var specifications = IbanSpecificationRegistry.Default;
        for (var index = 0; index < banks.Countries.Count; index++)
        {
            var bban = Bban.GenerateRandom(new SelectionRandom(index), specifications, banks, out var status);
            var iban = Iban.GenerateRandom(new SelectionRandom(index), specifications, banks, out var ibanStatus);
            Assert.Equal(banks.Countries[index], bban.CountryCode);
            Assert.Equal(bban, iban.Bban);
            Assert.Equal(status, ibanStatus);
        }
        Assert.Throws<KeyNotFoundException>(() => Bban.GenerateRandom(new Random(1), specifications, new BankRegistry([]), out _));
        Assert.Throws<KeyNotFoundException>(() => Bban.GenerateRandom(new Random(1), new IbanSpecificationRegistry([]), banks, out _));
        var builtInSpecifications = Bban.GenerateRandom(new Random(1), null, banks, out _);
        Assert.Contains(builtInSpecifications.CountryCode, banks.Countries);
        var builtInBanks = Bban.GenerateRandom(new Random(1), specifications, null, out _);
        Assert.Contains(builtInBanks.CountryCode, banks.Countries);
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(null!, specifications, banks, out _));
    }

    /// <summary>Exercises selection of every active bank record against its real layout and ranked registry lookup.</summary>
    [Fact]
    public void EveryActiveBankRecordHasAnExplicitGenerationOutcome()
    {
        var banks = BankRegistry.Default;
        foreach (var country in banks.Countries)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(country.Value)!;
            var active = banks.GetBanksByCountry(country.Value).Where(bank => bank.Status == BankStatus.Active).ToArray();
            for (var index = 0; index < active.Length; index++)
            {
                var bban = Bban.GenerateRandom(specification, new SelectionRandom(index), banks, out var status);
                Assert.Equal(status, bban.ValidateNationalChecksum(specification, banks));
                var key = string.Concat((specification.BicLookupComponents.Count == 0
                    ? [BbanComponent.BankCode] : specification.BicLookupComponents)
                    .Select(component => bban.GetComponent(specification, component)));
                Assert.Equal(active[index].BankCode.Trim().ToUpperInvariant().PadLeft(key.Length, '0'), key);
            }
        }
    }

    private sealed class SelectionRandom(int selection) : Random(73)
    {
        private bool _selected;
        /// <summary>Selects the requested country or bank, then uses seeded body randomness.</summary>
        /// <param name="maxValue">The exclusive upper selection bound.</param>
        public override int Next(int maxValue)
        {
            if (_selected)
            {
                return base.Next(maxValue);
            }
            _selected = true;
            return selection;
        }
    }

    private sealed class ScriptedRandom(params string[] bodies) : Random
    {
        private readonly string _digits = string.Concat(bodies);
        private bool _selected;
        internal int DigitsConsumed { get; private set; }

        /// <summary>Selects the single bank, then emits the scripted candidate digits.</summary>
        /// <param name="maxValue">The exclusive upper selection bound.</param>
        public override int Next(int maxValue)
        {
            if (!_selected)
            {
                _selected = true;
                return 0;
            }
            if (DigitsConsumed >= _digits.Length || maxValue != 10)
            {
                throw new InvalidOperationException("Unexpected random generation call.");
            }
            return _digits[DigitsConsumed++] - '0';
        }

        /// <summary>Selects the required fixed segment length without consuming digits.</summary>
        /// <param name="minValue">The required fixed segment length.</param>
        /// <param name="maxValue">The exclusive upper length bound.</param>
        public override long NextInt64(long minValue, long maxValue) => minValue;
    }

    /// <summary>Checks that equal seeds generate equal values and that each fixed-length segment type produces only its allowed characters.</summary>
    /// <param name="country">The country code of the generated layout.</param>
    /// <param name="format">The fixed-length BBAN format expression.</param>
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

    /// <summary>Checks that variable-length segments are generated at different lengths while the BBAN keeps its required total length.</summary>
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

    /// <summary>Checks that generation rejects null arguments, formats that cannot produce the required length, literal spaces and a layout that is too short for an IBAN.</summary>
    [Fact]
    public void RandomGenerationRejectsUnsupportedFormatsAndNullDependencies()
    {
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var impossible = new IbanSpecification("ZZ", "1!n1!a", 15, "ZZ2!n1!n1!a", 19, false);
        var tooLong = new IbanSpecification("ZZ", "10!n10!n", 15, "ZZ2!n10!n10!n", 19, false);
        var literalSpace = new IbanSpecification("ZZ", "1!e14!n", 15, "ZZ2!n1!e14!n", 19, false);
        var shortIban = new IbanSpecification("ZZ", "4!n", 4, "ZZ2!n4!n", 8, false);

        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom((IbanSpecification)null!, new Random(1)));
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom(specification, null!));
        Assert.Throws<ArgumentNullException>(() => Iban.GenerateRandom((IbanSpecification)null!, new Random(1)));
        Assert.Throws<ArgumentNullException>(() => Iban.GenerateRandom(specification, null!));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(impossible, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Iban.GenerateRandom(impossible, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(tooLong, new Random(1)));
        Assert.Throws<NotSupportedException>(() => Bban.GenerateRandom(literalSpace, new Random(1)));
        Assert.Throws<IbanFormatException>(() => Iban.GenerateRandom(shortIban, new Random(1)));
    }

    /// <summary>
    /// Checks, for every built-in layout, that the country-code overloads of <c>GenerateRandom</c> give the same
    /// result and status, or the same exception type, as the specification overloads with the same seed.
    /// </summary>
    [Fact]
    public void CountryCodeOverloadsMatchTheSpecificationOverloadsForEveryLayout()
    {
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;

            var expected = Capture(() => Iban.GenerateRandom(specification, new Random(7), out var status) is var iban ? (iban.Value, status) : default);
            var actual = Capture(() => Iban.GenerateRandom(fixture.CountryCode, new Random(7), out var status) is var iban ? (iban.Value, status) : default);
            var expectedBban = Capture(() => Bban.GenerateRandom(specification, new Random(7), out var status) is var bban ? (bban.Value, status) : default);
            var actualBban = Capture(() => Bban.GenerateRandom(fixture.CountryCode, new Random(7), out var status) is var bban ? (bban.Value, status) : default);

            Assert.Equal(expected, actual);
            Assert.Equal(expectedBban, actualBban);
            if (expected.Error is null)
            {
                Assert.Equal(expected.Result.Value, Iban.GenerateRandom(fixture.CountryCode, new Random(7)).Value);
                Assert.Equal(expectedBban.Result.Value, Bban.GenerateRandom(fixture.CountryCode, new Random(7)).Value);
            }
        }
    }

    /// <summary>Checks that the country-code overloads of <c>GenerateRandom</c> apply constraints and registries, and reject unlisted countries.</summary>
    [Fact]
    public void CountryCodeOverloadsApplyConstraintsAndRegistries()
    {
        var constraints = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "LOYD" };
        var custom = new IbanSpecificationRegistry([new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false)]);

        Assert.Equal("LOYD", Iban.GenerateRandom("gb", new Random(1), out _, constraints).BankCode);
        Assert.Equal("ZZ", Iban.GenerateRandom("ZZ", new Random(1), out _, specifications: custom).CountryCode.Value);
        Assert.Throws<KeyNotFoundException>(() => Iban.GenerateRandom("ZZ", new Random(1)));
        Assert.Throws<KeyNotFoundException>(() => Bban.GenerateRandom("DE", new Random(1), out _, specifications: custom));
        Assert.Throws<ArgumentNullException>(() => Iban.GenerateRandom((string)null!, new Random(1)));
        Assert.Throws<ArgumentNullException>(() => Bban.GenerateRandom("DE", null!));
    }

    private static ((string Value, NationalChecksumStatus Status) Result, Type? Error) Capture(
        Func<(string Value, NationalChecksumStatus Status)> generate)
    {
        try
        {
            return (generate(), null);
        }
        catch (Exception exception)
        {
            return (default, exception.GetType());
        }
    }
}
