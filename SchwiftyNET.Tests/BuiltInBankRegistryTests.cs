using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class BuiltInBankRegistryTests
{
    /// <summary>Checks every compiled record and field against the independently captured imported snapshot hash.</summary>
    [Fact]
    public void BuiltInSnapshotPreservesEveryBankFieldAndDuplicate()
    {
        var snapshot = JsonSerializer.Serialize(BankRegistry.Default.Banks.ToArray(),
            new JsonSerializerOptions { WriteIndented = true }) + "\n";
        Assert.Equal("26d226b234641066b402f72d7bf76dcb366829573566fd54ecb6968eb3bfd66e",
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(snapshot))));
        Assert.Same(BankRegistry.Default, BankRegistry.Default);
        var copy = new BankRegistry([]);
        Assert.Empty(copy.Banks);
        Assert.Throws<NotSupportedException>(() => ((IList<Bank>)BankRegistry.Default.Banks).Clear());
    }

    /// <summary>Checks every country's records, domestic-code indexes and current/legacy BIC indexes.</summary>
    /// <param name="country">The country represented by the source snapshot.</param>
    /// <param name="count">The independently captured expanded record count.</param>
    [Theory]
    [InlineData("AD", 6)]
    [InlineData("AE", 56)]
    [InlineData("AT", 890)]
    [InlineData("BA", 25)]
    [InlineData("BE", 816)]
    [InlineData("BG", 25)]
    [InlineData("CH", 1160)]
    [InlineData("CR", 24)]
    [InlineData("CY", 49)]
    [InlineData("CZ", 76)]
    [InlineData("DE", 4922)]
    [InlineData("DK", 6947)]
    [InlineData("EE", 21)]
    [InlineData("ES", 556)]
    [InlineData("FI", 675)]
    [InlineData("FR", 889)]
    [InlineData("GB", 2754)]
    [InlineData("GE", 26)]
    [InlineData("GR", 24)]
    [InlineData("HR", 24)]
    [InlineData("HU", 185)]
    [InlineData("IE", 273)]
    [InlineData("IL", 1)]
    [InlineData("IS", 4)]
    [InlineData("IT", 1066)]
    [InlineData("KZ", 49)]
    [InlineData("LI", 21)]
    [InlineData("LT", 288)]
    [InlineData("LU", 118)]
    [InlineData("LV", 31)]
    [InlineData("MC", 19)]
    [InlineData("MD", 21)]
    [InlineData("ME", 12)]
    [InlineData("MT", 46)]
    [InlineData("NL", 99)]
    [InlineData("NO", 2328)]
    [InlineData("PK", 2)]
    [InlineData("PL", 3182)]
    [InlineData("PT", 86)]
    [InlineData("RO", 101)]
    [InlineData("RS", 30)]
    [InlineData("SA", 129)]
    [InlineData("SE", 51)]
    [InlineData("SI", 933)]
    [InlineData("SK", 48)]
    [InlineData("TR", 52)]
    [InlineData("UA", 5002)]
    public void BuiltInCountryIndexesPreserveAllRecords(string country, int count)
    {
        var registry = BankRegistry.Default;
        var banks = registry.GetBanksByCountry(country);
        Assert.Equal(count, banks.Count);
        foreach (var group in banks.Where(bank => bank.BankCode.Length > 0).GroupBy(bank => bank.BankCode))
        {
            Assert.Equal(group, registry.GetBanksByCode(country, group.Key));
        }

        var bicIndex = new Dictionary<string, List<Bank>>(StringComparer.Ordinal);
        foreach (var bank in banks)
        {
            foreach (var bic in new[] { bank.Bic, bank.LegacyBic }.Where(bic => !string.IsNullOrEmpty(bic)).Distinct())
            {
                if (bic!.Substring(4, 2) != country)
                {
                    continue;
                }

                if (!bicIndex.TryGetValue(bic, out var records))
                {
                    bicIndex.Add(bic, records = []);
                }

                records.Add(bank);
            }
        }

        foreach (var pair in bicIndex)
        {
            Assert.Equal(pair.Value, registry.GetBanksByBic(pair.Key));
        }
    }
}
