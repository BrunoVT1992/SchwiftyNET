using Xunit;

namespace SchwiftyNET.Tests.Sepa;

/// <summary>Checks the built-in SCL participation snapshot against the independently decoded fixtures (README: Built-in registries).</summary>
public sealed class BuiltInSepaRegistryTests
{
    /// <summary>Checks every representable domestic key through IBAN, BBAN and the independent SCL snapshot.</summary>
    [Fact]
    public void EveryBuiltInBankLookupKeyResolvesThroughAllThreeRegistries()
    {
        var schemes = ReadFixtures();
        var banks = BankRegistry.Default;
        var specifications = IbanSpecificationRegistry.Default;
        var unsupported = new List<string>();
        var countries = banks.Banks.GroupBy(bank => bank.CountryCode.Value).ToArray();
        Assert.Equal(47, countries.Length);
        foreach (var country in countries)
        {
            var fixture = Assert.Single(IbanSpecificationFixtures.All, item => item.CountryCode == country.Key);
            var specification = specifications.GetSpecification(country.Key)!;
            var positions = IbanSpecificationFixtureParser.ParsePositions(fixture.Positions);
            var components = fixture.LookupComponents.Length == 0
                ? new[] { BbanComponent.BankCode }
                : IbanSpecificationFixtureParser.ParseComponents(fixture.LookupComponents);
            var ranges = components.Where(positions.ContainsKey).Select(component => positions[component]).ToArray();
            foreach (var group in country.Where(bank => bank.BankCode.Length > 0).GroupBy(bank => bank.BankCode))
            {
                var key = group.Key;
                var label = country.Key + ":" + key;
                if (key.Length != ranges.Sum(range => range.Length))
                {
                    unsupported.Add(label);
                    continue;
                }

                var body = fixture.ValidBban.ToCharArray();
                var offset = 0;
                foreach (var range in ranges)
                {
                    key.CopyTo(offset, body, range.Start, range.Length);
                    offset += range.Length;
                }

                if (!specifications.TryParseBban(country.Key, new string(body), out var bban))
                {
                    unsupported.Add(label);
                    continue;
                }

                var iban = Iban.FromBban(bban!, specification);
                var expectedBank = banks.FindBank(country.Key, key);
                var expectedBic = banks.FindBic(country.Key, key);
                var expectedCandidates = banks.GetBicCandidates(country.Key, key);
                var expectedSchemes = new HashSet<SepaScheme>();
                if (expectedBic is not null &&
                    (schemes.TryGetValue(expectedBic, out var participation) ||
                     schemes.TryGetValue(expectedBic[..8], out participation)))
                {
                    expectedSchemes = participation;
                }

                foreach (var account in new AccountNumber[] { bban!, iban })
                {
                    Assert.Same(expectedBank, account.FindBank(specification, banks));
                    Assert.Equal(expectedBic, account.FindBic(specification, banks)?.Value);
                    Assert.Equal(expectedCandidates, account.GetBicCandidates(specification, banks).Select(bic => bic.Value));
                    Assert.True(account.GetSepaSchemes(specification, banks, SepaRegistry.Default)
                        .SetEquals(expectedSchemes), label);
                    Assert.Equal(fixture.InSepaZone, account.IsInSepaZone(specification));
                }
            }
        }

        Assert.True(unsupported.Count == 0, string.Join(", ", unsupported));
    }

    /// <summary>Checks every compiled BIC and scheme against independently decoded source fixtures.</summary>
    [Fact]
    public void BuiltInSnapshotPreservesEveryBicCountryAndMembership()
    {
        var expected = ReadFixtures();
        var registry = SepaRegistry.Default;
        Assert.Equal(4724, expected.Count);
        Assert.Equal(expected.Count, registry.Entries.Count);
        Assert.Equal(49, expected.Keys.Select(bic => bic.Substring(4, 2)).Distinct().Count());
        Assert.Equal(13166, registry.Entries.Sum(entry => entry.Schemes.Count));
        Assert.Equal(expected.Keys.Order(StringComparer.Ordinal),
            registry.Entries.Select(entry => entry.Bic).Order(StringComparer.Ordinal));
        foreach (var entry in registry.Entries)
        {
            Assert.True(entry.Schemes.SetEquals(expected[entry.Bic]), entry.Bic);
            Assert.True(registry.GetSchemes(entry.Bic)!.SetEquals(expected[entry.Bic]), entry.Bic);
            Assert.True(registry.GetSchemes(entry.Bic.ToLowerInvariant())!.SetEquals(expected[entry.Bic]), entry.Bic);
            Assert.True(Bic.Parse(entry.Bic).GetSepaSchemes(registry).SetEquals(expected[entry.Bic]), entry.Bic);
        }
        foreach (var country in expected.GroupBy(pair => pair.Key.Substring(4, 2)))
        {
            Assert.Equal(country.Count(), registry.Entries.Count(entry => entry.Bic.Substring(4, 2) == country.Key));
        }
        Assert.Equal(4704, registry.Entries.Count(entry => entry.Schemes.Contains(SepaScheme.CreditTransfer)));
        Assert.Equal(3616, registry.Entries.Count(entry => entry.Schemes.Contains(SepaScheme.CoreDirectDebit)));
        Assert.Equal(2988, registry.Entries.Count(entry => entry.Schemes.Contains(SepaScheme.BusinessToBusinessDirectDebit)));
        Assert.Equal(1858, registry.Entries.Count(entry => entry.Schemes.Contains(SepaScheme.CardClearing)));
    }

    /// <summary>Checks canonical primary offices, every fallback and each directly listed branch override.</summary>
    [Fact]
    public void BuiltInBranchesUseDirectEntriesBeforePrimaryOfficeFallback()
    {
        var expected = ReadFixtures();
        var registry = SepaRegistry.Default;
        var differentBranches = 0;
        foreach (var pair in expected)
        {
            if (pair.Key.Length == 8)
            {
                Assert.True(registry.GetSchemes(pair.Key + "XXX")!.SetEquals(pair.Value), pair.Key);
                var branch = new[] { "AQZ", "AQY", "AQX" }
                    .Select(suffix => pair.Key + suffix).First(bic => !expected.ContainsKey(bic));
                Assert.Null(registry.GetSchemes(branch));
                Assert.True(Bic.Parse(branch).GetSepaSchemes(registry).SetEquals(pair.Value), branch);
            }
            else if (expected.TryGetValue(pair.Key[..8], out var primary) && !primary.SetEquals(pair.Value))
            {
                differentBranches++;
                Assert.True(Bic.Parse(pair.Key).GetSepaSchemes(registry).SetEquals(pair.Value), pair.Key);
            }
        }
        Assert.True(differentBranches > 0);
    }

    /// <summary>Checks immutable snapshots and the distinction between unknown and caller-supplied empty entries.</summary>
    [Fact]
    public void DefaultSnapshotIsImmutableAndKeepsExistingRegistryContracts()
    {
        var registry = SepaRegistry.Default;
        Assert.Same(registry, SepaRegistry.Default);
        Assert.Throws<NotSupportedException>(() => ((IList<SepaRegistryEntry>)registry.Entries).Clear());
        Assert.Throws<NotSupportedException>(() =>
            ((ISet<SepaScheme>)registry.GetSchemes("COBADEFF")!).Clear());
        Assert.Null(registry.GetSchemes("AQAQAQAQ"));
        Assert.Empty(Bic.Parse("AQAQAQAQ").GetSepaSchemes(registry));
        Assert.Throws<ArgumentNullException>(() => registry.GetSchemes(null!));
        Assert.Throws<FormatException>(() => registry.GetSchemes("BAD"));
        var entries = new List<SepaRegistryEntry> { new("AQAQAQAQ", []) };
        var custom = new SepaRegistry(entries);
        entries.Clear();
        Assert.Single(custom.Entries);
        Assert.Empty(custom.GetSchemes("AQAQAQAQ")!);
        Assert.Empty(new SepaRegistry([]).Entries);
    }

    /// <summary>Checks the German reference IBAN and BBAN through all three built-in registries.</summary>
    [Fact]
    public void GermanReferenceAccountResolvesAllFourBuiltInSchemes()
    {
        var specifications = IbanSpecificationRegistry.Default;
        var iban = specifications.ParseIban("DE89 3704 0044 0532 0130 00");
        var specification = specifications.GetSpecification("DE")!;
        var expected = ReadFixtures()["COBADEFF"];
        Assert.True(iban.IsInSepaZone(specification));
        Assert.True(iban.GetSepaSchemes(specification, BankRegistry.Default, SepaRegistry.Default).SetEquals(expected));
        Assert.True(iban.Bban.GetSepaSchemes(specification, BankRegistry.Default, SepaRegistry.Default).SetEquals(expected));
    }

    private static Dictionary<string, HashSet<SepaScheme>> ReadFixtures() =>
        SclFixtures.Entries.Split('\n').Select(line => line.Trim().Split('|')).ToDictionary(
            parts => parts[0],
            parts => parts[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(code => code switch
            {
                "SCT" => SepaScheme.CreditTransfer,
                "COR" => SepaScheme.CoreDirectDebit,
                "B2B" => SepaScheme.BusinessToBusinessDirectDebit,
                "SCC" => SepaScheme.CardClearing,
                _ => throw new InvalidDataException("Unknown fixture scheme: " + code)
            }).ToHashSet(),
            StringComparer.Ordinal);
}
