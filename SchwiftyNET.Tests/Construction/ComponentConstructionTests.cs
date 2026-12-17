using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.Construction;

/// <summary>Checks Bban.FromComponents and Iban.FromComponents (README: Construction from components).</summary>
public sealed class ComponentConstructionTests
{
    /// <summary>Checks independent source construction examples, including padding and replaced national digits.</summary>
    /// <param name="country">The country whose built-in layout is used.</param>
    /// <param name="bank">The domestic bank code.</param>
    /// <param name="branch">The branch code.</param>
    /// <param name="account">The account body.</param>
    /// <param name="expected">The independently expected BBAN.</param>
    [Theory]
    [InlineData("BE", "539", "", "75470", "539007547034")]
    [InlineData("FR", "20041", "01005", "0500013M026", "20041010050500013M02606")]
    [InlineData("MC", "20041", "01005", "0500013M026", "20041010050500013M02606")]
    [InlineData("ES", "2100", "0418", "0200051332", "21000418450200051332")]
    [InlineData("FI", "123", "", "4560000078", "12345600000785")]
    [InlineData("IT", "05428", "11101", "123456", "X0542811101000000123456")]
    [InlineData("SM", "03225", "09800", "270100", "U0322509800000000270100")]
    [InlineData("NO", "6042", "", "143964", "60421439640")]
    [InlineData("MR", "00020", "00101", "00001234567", "00020001010000123456753")]
    [InlineData("TN", "10", "006", "0351835984788", "10006035183598478831")]
    public void ConstructionMatchesIndependentExamples(string country, string bank, string branch, string account, string expected)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = bank,
            [BbanComponent.BranchCode] = branch,
            [BbanComponent.AccountCode] = account,
            [BbanComponent.NationalChecksumDigits] = "0"
        };
        var original = values.ToArray();
        var registry = new BankRegistry([]);
        var bban = Bban.FromComponents(specification, values, registry, repairNationalChecksum: true);
        var iban = Iban.FromComponents(specification, values, registry, repairNationalChecksum: true);
        Assert.Equal(expected, bban.Value);
        Assert.Equal(bban, iban.Bban);
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(specification, registry));
        Assert.Equal(iban, Iban.Parse(iban.Value, specification));
        Assert.Equal(original, values.ToArray());
    }

    /// <summary>Checks two-argument and null-registry component construction use the built-in bank registry.</summary>
    [Fact]
    public void ComponentConstructionDefaultsToBuiltInBankRegistry()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "37040044",
            [BbanComponent.AccountCode] = "0532013000"
        };
        var expected = Iban.FromComponents(specification, values, BankRegistry.Default, repairNationalChecksum: true);

        Assert.Equal(expected, Iban.FromComponents(specification, values, repairNationalChecksum: true));
        Assert.Equal(expected, Iban.FromComponents(specification, values, null, repairNationalChecksum: true));
        Assert.Equal(expected.Bban, Bban.FromComponents(specification, values, repairNationalChecksum: true));
        Assert.Equal(expected.Bban, Bban.FromComponents(specification, values, null, repairNationalChecksum: true));
        Assert.Equal("0532013000", values[BbanComponent.AccountCode]);
    }

    /// <summary>Checks Polish overlapping bank/checksum positions independently of input dictionary order.</summary>
    [Fact]
    public void PolishChecksumOverlaysBankDigitAndPreservesAccount()
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("PL")!;
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.NationalChecksumDigits] = "9",
            [BbanComponent.AccountCode] = "71219812874",
            [BbanComponent.BankCode] = "10901010"
        };
        var registry = new BankRegistry([]);
        Assert.Equal("PL61109010140000071219812874", Iban.FromComponents(specification, values, registry, repairNationalChecksum: true).Value);
        var reversed = values.Reverse().ToDictionary(pair => pair.Key, pair => pair.Value);
        Assert.Equal(Bban.FromComponents(specification, values, registry, repairNationalChecksum: true), Bban.FromComponents(specification, reversed, registry, repairNationalChecksum: true));
        Assert.Equal("10901010", values[BbanComponent.BankCode]);
        Assert.Equal(Bban.FromComponents(specification, values, BankRegistry.Default, repairNationalChecksum: true), Bban.FromComponents(specification, values, repairNationalChecksum: true));
    }

    /// <summary>Checks exact country repair vectors and preservation of unrelated fields.</summary>
    /// <param name="country">The country whose embedded digits are repaired.</param>
    /// <param name="branch">The padded branch body.</param>
    /// <param name="account">The padded account body.</param>
    /// <param name="expectedAccount">The independent repaired account.</param>
    [Theory]
    [InlineData("CZ", "000010", "2000145390", "2000145399")]
    [InlineData("SK", "000010", "8742637540", "8742637541")]
    public void RepairsBothCzechAndSlovakTrailingDigits(string country, string branch, string account, string expectedAccount)
    {
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "0800",
            [BbanComponent.BranchCode] = branch,
            [BbanComponent.AccountCode] = account
        };
        Assert.True(NationalChecksum.TrySolve(country, values, out var solution));
        Assert.NotNull(solution);
        Assert.Equal("000019", solution[BbanComponent.BranchCode]);
        Assert.Equal(expectedAccount, solution[BbanComponent.AccountCode]);
        Assert.True(NationalChecksum.IsValid(country, solution, ""));
        Assert.Equal(account, values[BbanComponent.AccountCode]);
        Assert.Throws<NotSupportedException>(() => ((IDictionary<BbanComponent, string>)solution).Clear());
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        var bban = Bban.FromComponents(specification, values, new BankRegistry([]), repairNationalChecksum: true);
        Assert.Equal("0800000019" + expectedAccount, bban.Value);
        Assert.Equal("0800", bban.GetComponent(specification, BbanComponent.BankCode));
        if (country == "CZ")
        {
            Assert.Equal("CZ6508000000192000145399", Iban.FromComponents(specification, values, new BankRegistry([]), repairNationalChecksum: true).Value);
        }
    }

    /// <summary>Checks Iceland's fixed holder digit without changing its other nine digits or other components.</summary>
    [Fact]
    public void RepairsIcelandicHolderAndSplitsCombinedBankCode()
    {
        var values = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "0159",
            [BbanComponent.BranchCode] = " ",
            [BbanComponent.AccountType] = "26",
            [BbanComponent.AccountCode] = "7654",
            [BbanComponent.AccountHolderId] = "5510730309"
        };
        var specification = IbanSpecificationRegistry.Default.GetSpecification("IS")!;
        Assert.Equal("IS140159260076545510730339", Iban.FromComponents(specification, values, new BankRegistry([]), repairNationalChecksum: true).Value);
        Assert.True(NationalChecksum.TrySolve("IS", values, out var solution));
        Assert.NotNull(solution);
        Assert.Equal("5510730339", solution[BbanComponent.AccountHolderId]);
        Assert.Equal("5510730309", values[BbanComponent.AccountHolderId]);
    }

    /// <summary>Checks every embedded non-German no-solution path and malformed-input distinction.</summary>
    [Fact]
    public void UnsolvableBodiesFailExplicitlyWithoutMutatingInputs()
    {
        foreach (var country in new[] { "CZ", "SK" })
        {
            foreach (var (branch, account) in new[] { ("000060", "0000000000"), ("000000", "0000000060") })
            {
                var values = new Dictionary<BbanComponent, string>
                {
                    [BbanComponent.BranchCode] = branch,
                    [BbanComponent.AccountCode] = account
                };
                Assert.False(NationalChecksum.TrySolve(country, values, out var solution));
                Assert.Null(solution);
                Assert.Equal(account, values[BbanComponent.AccountCode]);
                Assert.Throws<BbanFormatException>(() => Bban.FromComponents(
                    IbanSpecificationRegistry.Default.GetSpecification(country)!, values, new BankRegistry([]), repairNationalChecksum: true));
            }
        }
        var holder = new Dictionary<BbanComponent, string> { [BbanComponent.AccountHolderId] = "4000000000" };
        Assert.False(NationalChecksum.TrySolve("IS", holder, out var absent));
        Assert.Null(absent);
        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(
            IbanSpecificationRegistry.Default.GetSpecification("IS")!, holder, new BankRegistry([]), repairNationalChecksum: true));
        var norwegian = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = "0000",
            [BbanComponent.AccountCode] = "000006"
        };
        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(
            IbanSpecificationRegistry.Default.GetSpecification("NO")!, norwegian, new BankRegistry([]), repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => NationalChecksum.TrySolve("CZ",
            new Dictionary<BbanComponent, string> { [BbanComponent.BranchCode] = "123", [BbanComponent.AccountCode] = "0000000000" }, out _));
        Assert.Throws<ArgumentException>(() => NationalChecksum.TrySolve("IS",
            new Dictionary<BbanComponent, string> { [BbanComponent.AccountHolderId] = "55107303A9" }, out _));
        Assert.Throws<NotSupportedException>(() => NationalChecksum.TrySolve("NL", new Dictionary<BbanComponent, string>(), out _));
    }

    /// <summary>Checks both real country defaults, normalization and explicit overrides while preserving legacy behavior.</summary>
    /// <param name="country">The country with a currency default.</param>
    /// <param name="currency">The independently recorded default currency.</param>
    [Theory]
    [InlineData("MU", "MUR")]
    [InlineData("SC", "SCR")]
    public void CountryDefaultsFillOnlyOmittedOrEmptyValues(string country, string currency)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification(country)!;
        foreach (var supplied in new[] { null, " ", " usd " })
        {
            var values = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "ABCD12" };
            if (supplied is not null)
            {
                values[BbanComponent.CurrencyCode] = supplied;
            }
            var bban = Bban.FromComponents(specification, values, new BankRegistry([]), repairNationalChecksum: true);
            Assert.Equal(supplied == " usd " ? "USD" : currency, bban.GetComponent(specification, BbanComponent.CurrencyCode));
            Assert.Equal(NationalChecksumStatus.NotApplicable, bban.ValidateNationalChecksum(specification, new BankRegistry([])));
            Assert.Equal(supplied == " usd " ? "USD" : currency,
                Bban.FromComponents(specification, values, repairNationalChecksum: true).GetComponent(specification, BbanComponent.CurrencyCode));
        }
    }

    /// <summary>Checks construction through every actual layout, including explicit unavailable and missing-position paths.</summary>
    [Fact]
    public void EveryCountryLayoutHasAnExplicitConstructionOutcome()
    {
        var tested = 0;
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;
            var values = specification.Positions.ToDictionary(pair => pair.Key,
                pair => fixture.ValidBban.Substring(pair.Value.Start, pair.Value.Length));
            var registry = fixture.CountryCode == "DE"
                ? new BankRegistry([new Bank("DE", "11111111", null, "No checksum", checksumAlgorithm: "09")])
                : new BankRegistry([]);
            tested++;
            if (!specification.HasPositions || (NationalChecksum.GetAlgorithms(fixture.CountryCode).Count == 0 &&
                specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0))
            {
                Assert.Throws<NotSupportedException>(() => Bban.FromComponents(specification, values, registry, repairNationalChecksum: true));
                Assert.Throws<NotSupportedException>(() => Iban.FromComponents(specification, values, registry, repairNationalChecksum: true));
                continue;
            }
            var bban = Bban.FromComponents(specification, values, registry, repairNationalChecksum: true);
            var iban = Iban.FromComponents(specification, values, registry, repairNationalChecksum: true);
            Assert.Equal(bban, iban.Bban);
            Assert.Equal(fixture.BbanLength, bban.Length);
            Assert.Equal(fixture.IbanLength, iban.Length);
            var expectedStatus = NationalChecksum.GetAlgorithms(fixture.CountryCode).Count > 0
                ? NationalChecksumStatus.Valid : NationalChecksumStatus.NotApplicable;
            Assert.Equal(expectedStatus, bban.ValidateNationalChecksum(specification, registry));
            foreach (var (component, value) in values)
            {
                if (component == BbanComponent.NationalChecksumDigits ||
                    (fixture.CountryCode is "CZ" or "SK" && component is BbanComponent.BranchCode or BbanComponent.AccountCode) ||
                    (fixture.CountryCode == "IS" && component == BbanComponent.AccountHolderId) ||
                    (fixture.CountryCode == "PL" && component == BbanComponent.BankCode))
                {
                    continue;
                }
                Assert.Equal(value, bban.GetComponent(specification, component));
            }
        }
        Assert.Equal(127, tested);
    }

    /// <summary>Checks every positioned component's maximum length and preservation of explicit branch constraints.</summary>
    [Fact]
    public void RejectsOversizedComponentsAndExplicitBranches()
    {
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;
            foreach (var (component, range) in specification.Positions.Where(pair => pair.Value.Length > 0))
            {
                var values = new Dictionary<BbanComponent, string> { [component] = new string('1', range.Length + 1) };
                if (component == BbanComponent.BankCode)
                {
                    values[BbanComponent.BranchCode] = specification.Positions.TryGetValue(BbanComponent.BranchCode, out var branch)
                        && branch.Length > 0 ? "1" : "";
                }
                Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification, values, new BankRegistry([]), repairNationalChecksum: true));
            }
        }
        var british = IbanSpecificationRegistry.Default.GetSpecification("GB")!;
        foreach (var branch in new[] { "", " ", "601613", "999999" })
        {
            var values = new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "NWBK601613",
                [BbanComponent.BranchCode] = branch,
                [BbanComponent.AccountCode] = "31926819"
            };
            if (string.IsNullOrWhiteSpace(branch))
            {
                Assert.Equal("GB29NWBK60161331926819", Iban.FromComponents(british, values, new BankRegistry([]), repairNationalChecksum: true).Value);
            }
            else
            {
                Assert.Throws<ArgumentException>(() => Bban.FromComponents(british, values, new BankRegistry([]), repairNationalChecksum: true));
            }
        }
    }

    /// <summary>Checks ranked and composite method selection, unavailable methods, invalid values and unsupported overlaps.</summary>
    [Fact]
    public void MethodSelectionAndInvalidInputsRemainExplicit()
    {
        var german = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var values = new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "37040044", [BbanComponent.AccountCode] = "0532013000" };
        Assert.Throws<KeyNotFoundException>(() => Bban.FromComponents(german, values, new BankRegistry([]), repairNationalChecksum: true));
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(german, values,
            new BankRegistry([new Bank("DE", "37040044", null, "Missing method")]), repairNationalChecksum: true));
        var ranked = new BankRegistry([
            new Bank("DE", "37040044", null, "Wrong method", primary: false, checksumAlgorithm: "ZZ"),
            new Bank("DE", "37040044", null, "Primary bank", primary: true, checksumAlgorithm: "09")]);
        Assert.Equal("DE89370400440532013000", Iban.FromComponents(german, values, ranked, repairNationalChecksum: true).Value);
        var composite = new IbanSpecification("DE", "8!n10!n", 18, "DE2!n8!n10!n", 22, false, german.Positions,
            [BbanComponent.BankCode, BbanComponent.AccountCode]);
        Assert.Equal("DE89370400440532013000", Iban.FromComponents(composite, values,
            new BankRegistry([new Bank("DE", "370400440532013000", null, "Composite bank", checksumAlgorithm: "09")]), repairNationalChecksum: true).Value);
        Assert.Throws<ArgumentNullException>(() => Bban.FromComponents(null!, values, ranked, repairNationalChecksum: true));
        Assert.Throws<ArgumentNullException>(() => Bban.FromComponents(german, null!, ranked, repairNationalChecksum: true));
        Assert.Equal("DE89370400440532013000", Iban.FromComponents(german, values, null, repairNationalChecksum: true).Value);
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.FromComponents(german,
            new Dictionary<BbanComponent, string> { [(BbanComponent)999] = "1" }, ranked, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(german,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = null! }, ranked, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(german,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = "EUR" }, ranked, repairNationalChecksum: true));
        var belgian = IbanSpecificationRegistry.Default.GetSpecification("BE")!;
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(belgian,
            new Dictionary<BbanComponent, string> { [BbanComponent.NationalChecksumDigits] = "!" }, ranked, repairNationalChecksum: true));
        Assert.Equal("DE89370400440532013000", Iban.FromComponents(german, values, BankRegistry.Default, repairNationalChecksum: true).Value);
        var overlap = new IbanSpecification("BE", "12!n", 12, "BE2!n12!n", 16, false,
            new Dictionary<BbanComponent, ComponentRange> { [BbanComponent.BankCode] = new(0, 3), [BbanComponent.AccountCode] = new(2, 10) });
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(overlap, new Dictionary<BbanComponent, string>(), ranked, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => NationalChecksum.TrySolve("BE",
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "!" }, out _));
        Assert.Throws<ArgumentNullException>(() => NationalChecksum.TrySolve("BE", null!, out _));
    }

    /// <summary>Checks that construction pads short values with zeros and splits a combined bank and branch code when the branch is empty or blank.</summary>
    /// <param name="bank">The bank code, or the combined bank and branch code.</param>
    /// <param name="branch">The branch code, or an empty or blank value.</param>
    [Theory]
    [InlineData("1", "23")]
    [InlineData("01023", "")]
    [InlineData(" 0 1 0 2 3 ", "  ")]
    public void FromComponentsPadsValuesAndSplitsCombinedBankAndBranchCodes(string bank, string branch)
    {
        var specification = new IbanSpecification(
            "ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            });
        var components = new Dictionary<BbanComponent, string>
        {
            [BbanComponent.BankCode] = bank,
            [BbanComponent.BranchCode] = branch,
            [BbanComponent.AccountCode] = "123"
        };

        var bban = Bban.FromComponents(specification, components, repairNationalChecksum: true);
        var iban = Iban.FromComponents(specification, components, repairNationalChecksum: true);

        Assert.Equal("010230000000123", bban.Value);
        Assert.Equal(bban, iban.Bban);
        Assert.Equal(iban, Iban.Parse(iban.Value, specification));
    }

    /// <summary>Checks that construction places every component type, calculates the national checksum and fills unused positions with zeros.</summary>
    [Fact]
    public void FromComponentsSupportsEveryComponentAndFillsUnusedPositionsWithZeros()
    {
        var components = Enum.GetValues<BbanComponent>();
        var positions = components.Select((component, index) => (component, index))
            .ToDictionary(item => item.component, item => new ComponentRange(item.index * 2, item.index * 2 + 2));
        var specification = new IbanSpecification("BE", "18!n", 18, "BE2!n18!n", 22, false, positions);
        var values = components.ToDictionary(component => component, _ => " 1 ");
        var expectedChecksum = SchwiftyNET.Tools.NationalChecksum.Calculate("BE",
            components.Where(component => component != BbanComponent.NationalChecksumDigits)
                .ToDictionary(component => component, _ => "01"));

        var bban = Bban.FromComponents(specification, values, repairNationalChecksum: true);

        foreach (var component in components)
        {
            Assert.Equal(component == BbanComponent.NationalChecksumDigits ? expectedChecksum : "01",
                bban.GetComponent(specification, component));
        }

        Assert.EndsWith("00", bban.Value);
        Assert.Equal(bban, Iban.FromComponents(specification, values, repairNationalChecksum: true).Bban);
    }

    /// <summary>Checks that construction rejects null arguments, layouts without positions or with overlapping ranges, and unknown, null, unpositioned, oversized or wrongly typed values.</summary>
    [Fact]
    public void FromComponentsRejectsUnsupportedLayoutsAndInvalidValues()
    {
        var positions = new Dictionary<BbanComponent, ComponentRange>
        {
            [BbanComponent.BankCode] = new(0, 2),
            [BbanComponent.BranchCode] = new(2, 5),
            [BbanComponent.AccountCode] = new(5, 15)
        };
        var specification = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false, positions);
        var empty = new Dictionary<BbanComponent, string>();
        var noPositions = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false);
        var overlapping = new IbanSpecification("ZZ", "15!n", 15, "ZZ2!n15!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 3),
                [BbanComponent.BranchCode] = new(2, 5)
            });

        Assert.Throws<ArgumentNullException>(() => Bban.FromComponents((IbanSpecification)null!, empty, repairNationalChecksum: true));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents(specification, null!, repairNationalChecksum: true));
        Assert.Equal("000000000000000", Bban.FromComponents(specification, empty, repairNationalChecksum: true).Value);
        Assert.Equal("000000000000000", Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = " " }, repairNationalChecksum: true).Value);
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(noPositions, empty, repairNationalChecksum: true));
        Assert.Throws<NotSupportedException>(() => Bban.FromComponents(overlapping, empty, repairNationalChecksum: true));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [(BbanComponent)999] = "1" }, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = null! }, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.CurrencyCode] = "1" }, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "123456" }, repairNationalChecksum: true));
        Assert.Throws<ArgumentException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string>
            {
                [BbanComponent.BankCode] = "12345",
                [BbanComponent.BranchCode] = "9"
            }, repairNationalChecksum: true));
        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(specification,
            new Dictionary<BbanComponent, string> { [BbanComponent.BankCode] = "AB" }, repairNationalChecksum: true));
    }

    /// <summary>
    /// Checks the default construction for every built-in layout, through the specification and country-code
    /// overloads: separate national check digits are calculated with the country's common method, and all other
    /// components, including embedded check digits, are kept as given.
    /// </summary>
    [Fact]
    public void EveryCountryLayoutKeepsTheGivenComponentsByDefault()
    {
        var tested = 0;
        foreach (var fixture in IbanSpecificationFixtures.All)
        {
            var specification = IbanSpecificationRegistry.Default.GetSpecification(fixture.CountryCode)!;
            var values = specification.Positions.ToDictionary(pair => pair.Key,
                pair => fixture.ValidBban.Substring(pair.Value.Start, pair.Value.Length));
            tested++;
            if (!specification.HasPositions)
            {
                Assert.Throws<NotSupportedException>(() => Bban.FromComponents(specification, values));
                Assert.Throws<NotSupportedException>(() => Iban.FromComponents(fixture.CountryCode, values));
                continue;
            }

            var bban = Bban.FromComponents(specification, values);
            Assert.Equal(bban, Bban.FromComponents(fixture.CountryCode, values));
            Assert.Equal(bban, Iban.FromComponents(specification, values).Bban);
            Assert.Equal(bban, Iban.FromComponents(fixture.CountryCode, values).Bban);
            var calculated = NationalChecksum.GetAlgorithms(fixture.CountryCode).Contains("default") &&
                specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0;
            foreach (var (component, value) in values)
            {
                if (calculated && (component == BbanComponent.NationalChecksumDigits ||
                    (fixture.CountryCode == "PL" && component == BbanComponent.BankCode)))
                {
                    continue;
                }

                Assert.Equal(value, bban.GetComponent(specification, component));
            }

            if (calculated)
            {
                Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(specification, new BankRegistry([])));
            }
        }

        Assert.Equal(127, tested);
    }

    /// <summary>Checks the overloads that take a country code, bank code, account code and branch code, and their registry parameters.</summary>
    [Fact]
    public void CountryCodeOverloadsUseTheSuppliedOrBuiltInRegistries()
    {
        var custom = new IbanSpecification("ZZ", "2!n3!n10!n", 15, "ZZ2!n2!n3!n10!n", 19, false,
            new Dictionary<BbanComponent, ComponentRange>
            {
                [BbanComponent.BankCode] = new(0, 2),
                [BbanComponent.BranchCode] = new(2, 5),
                [BbanComponent.AccountCode] = new(5, 15)
            });
        var specifications = new IbanSpecificationRegistry([custom]);

        Assert.Equal("ES9121000418450200051332", Iban.FromComponents("es", "2100", "0200051332", "0418").Value);
        Assert.Equal("ES9121000418450200051332", Iban.FromComponents("ES", "21000418", "0200051332").Value);
        Assert.Equal("CZ6508000000192000145399",
            Iban.FromComponents("CZ", "0800", "2000145390", "000010", repairNationalChecksum: true).Value);
        Assert.Equal("010020000000003", Bban.FromComponents("ZZ", "1", "3", "2", specifications: specifications).Value);
        Assert.Throws<KeyNotFoundException>(() => Bban.FromComponents("ZZ", "1", "3"));
        Assert.Throws<KeyNotFoundException>(() => Iban.FromComponents("DE", "1", "3", specifications: specifications));
        Assert.Throws<ArgumentException>(() => Iban.FromComponents("1", "1", "3"));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents((string)null!, "1", "3"));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents("DE", null!, "3"));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents("DE", "1", null!));
        Assert.Throws<ArgumentNullException>(() => Iban.FromComponents("DE", "1", "3", null!));
    }
}
