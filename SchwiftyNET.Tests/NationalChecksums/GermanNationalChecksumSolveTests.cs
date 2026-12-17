using SchwiftyNET.Tools;
using Xunit;

namespace SchwiftyNET.Tests.NationalChecksums;

/// <summary>Checks embedded check-digit repair for the German methods (README: National checksums, TrySolve).</summary>
public sealed class GermanNationalChecksumSolveTests
{
    private static readonly RepairVector[] UpstreamRepairs =
    [
        new("68", "00000000", "1234567890", "1239567892"),
        new("68", "00000000", "0987654321", "0987654324"),
        new("91", "00000000", "2974118000", "2974118000"),
        new("49", "00000000", "3456789010", "3456789019"),
        new("A2", "00000000", "3456789010", "3456789019"),
        new("A3", "00000000", "3456789010", "3456789019"),
        new("A7", "00000000", "3456789010", "3456789019"),
        new("B7", "00000000", "0123456789", "0123456789"),
        new("B7", "00000000", "0001234567", "0001234569"),
        new("D0", "00000000", "5712345678", "5712345678"),
        new("57", "00000000", "1909700805", "1909700805"),
        new("57", "00000000", "5512345670", "5512345673"),
        new("57", "00000000", "3412345670", "3452345670"),
        new("57", "00000000", "4012345678", "4012345678"),
        new("57", "00000000", "0185125434", "0185125434"),
        new("75", "00000000", "0000123450", "0000123455"),
        new("75", "00000000", "0001234560", "0001234567"),
        new("75", "00000000", "0123450789", "0123455789"),
        new("75", "00000000", "0912345089", "0912345589"),
        new("51", "00000000", "0099000000", "0099000008"),
        new("81", "00000000", "0099000000", "0099000008"),
        new("A8", "00000000", "0099000000", "0099000008"),
        new("A4", "00000000", "0099000000", "0099000000"),
        new("53", "16052072", "9123456780", "9123456784"),
        new("53", "80053782", "0487310010", "0483310010"),
        new("B6", "80053762", "9110000000", "9110000000"),
        new("B6", "80053782", "0487310010", "0483310010"),
        new("48", "00000000", "1234567890", "1234567810"),
        new("31", "00000000", "0263160160", "0263160165"),
        new("40", "00000000", "0003231960", "0003231963"),
        new("41", "00000000", "4019110000", "4019110008"),
        new("42", "00000000", "0000059490", "0000059498"),
        new("43", "00000000", "9516893470", "9516893476"),
        new("44", "00000000", "2618040500", "2618040504"),
        new("46", "00000000", "0235468012", "0235468612"),
        new("47", "00000000", "1003554400", "1003554450"),
        new("50", "00000000", "4444440001", "4444442001"),
        new("B2", "00000000", "0020012350", "0020012357"),
        new("B2", "00000000", "8000990050", "8000990054"),
        new("B3", "00000000", "1002798410", "1002798417"),
        new("B3", "00000000", "9635000100", "9635000101"),
        new("C1", "00000000", "0446786940", "0446786040"),
        new("C1", "00000000", "5432112340", "5432112349"),
        new("C0", "13051172", "0040001500", "0040001504"),
        new("C0", "13051172", "1234567890", "1234567896"),
        new("D8", "00000000", "6899999950", "6899999954"),
        new("D8", "00000000", "0012345678", "0012345678"),
        new("27", "00000000", "0539290850", "0539290858"),
        new("27", "00000000", "2847169480", "2847169488"),
        new("29", "00000000", "3145863020", "3145863029"),
        new("29", "00000000", "2938692520", "2938692523"),
        new("66", "00000000", "1234567890", "0234567890"),
        new("78", "00000000", "1234567890", "1234567897"),
        new("78", "00000000", "0012345678", "0012345678"),
    ];

    private static readonly RepairVector[] MethodCoverageAdditions =
    [
        new("01", "00000000", "0000000000", "0000000000"),
        new("03", "00000000", "0000000000", "0000000000"),
        new("04", "00000000", "0000000000", "0000000000"),
        new("05", "00000000", "0000000000", "0000000000"),
        new("07", "00000000", "0000000000", "0000000000"),
        new("09", "00000000", "0000000000", "0000000000"),
        new("14", "00000000", "0000000000", "0000000000"),
        new("15", "00000000", "0000000000", "0000000000"),
        new("18", "00000000", "0000000000", "0000000000"),
        new("20", "00000000", "0000000000", "0000000000"),
        new("28", "00000000", "0000000000", "0000000000"),
        new("33", "00000000", "0000000000", "0000000000"),
        new("53", "80053782", "0487310010", "0483310010"),
        new("60", "00000000", "0000000000", "0000000000"),
        new("75", "00000000", "0000123450", "0000123455"),
        new("B6", "80053782", "0487310010", "0483310010"),
        new("C0", "13051172", "1234567890", "1234567896"),
    ];

    private static readonly RepairVector[] UpstreamUnsolvable =
    [
        new("31", "00000000", "1000000010", null),
        new("76", "00000000", "9012347000", null),
        new("53", "16052072", "0100000002", null),
        new("53", "16052072", "0012345678", null),
        new("53", "80053783", "0487310010", null),
        new("B6", "80053783", "0487310010", null),
        new("57", "00000000", "1813499124", null),
        new("D8", "00000000", "0123456789", null),
    ];

    private static readonly string[] ChainAccounts =
    [
        "0000000000", "1234567890", "3456789010", "9876543210",
    ];

    private static readonly string[] PhaseThreeAccounts =
    [
        "0000000000", "0000123450", "1234567890", "5712345670", "8876543210",
    ];

    private static readonly string[] PhaseFourAccounts =
    [
        "0000123450", "0001234560", "0123450789", "0912345089", "1234567890",
        "3456789010", "5512345670", "7012345678", "9876543210", "0099000000",
    ];

    /// <summary>Checks exact German repair vectors extracted from upstream solve tests.</summary>
    [Fact]
    public void UpstreamRepairVectorsMatchExactly()
    {
        foreach (var vector in UpstreamRepairs)
        {
            var input = Components(vector.AccountCode, vector.BankCode);
            Assert.True(NationalChecksum.TrySolve("DE", input, out var solution, vector.Method),
                $"{vector.Method} should solve {vector.AccountCode}.");
            Assert.NotNull(solution);
            Assert.Equal(vector.ExpectedAccountCode, solution[BbanComponent.AccountCode]);
            Assert.Equal(vector.BankCode, solution[BbanComponent.BankCode]);
            Assert.Equal(vector.AccountCode, input[BbanComponent.AccountCode]);
            Assert.True(NationalChecksum.IsValid("DE", solution, "", vector.Method),
                $"{vector.Method} should validate its repair.");
            AssertConstructionMatchesSolve(vector.Method, vector.BankCode, vector.AccountCode,
                solution[BbanComponent.AccountCode]);
        }
    }

    /// <summary>Exercises at least one successful repair for every registered German method.</summary>
    [Fact]
    public void EveryRegisteredMethodCanSolveAReferenceVector()
    {
        var vectors = GermanNationalChecksumFixtures.Success
            .GroupBy(vector => vector.Method, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().AccountCode, StringComparer.Ordinal);

        foreach (var vector in MethodCoverageAdditions)
        {
            vectors[vector.Method] = vector.AccountCode;
        }

        foreach (var method in NationalChecksum.GetAlgorithms("DE"))
        {
            Assert.True(vectors.TryGetValue(method, out var accountCode), $"No solve vector for {method}.");
            var bankCode = method is "53" or "B6" or "C0"
                ? MethodCoverageAdditions.First(vector => vector.Method == method).BankCode
                : "00000000";
            var components = Components(accountCode!, bankCode);
            Assert.True(NationalChecksum.TrySolve("DE", components, out var solution, method),
                $"{method} should solve {accountCode}.");
            Assert.NotNull(solution);
            Assert.True(NationalChecksum.IsValid("DE", solution, "", method),
                $"{method} should validate its repair.");
            AssertConstructionMatchesSolve(method, bankCode, accountCode!, solution[BbanComponent.AccountCode]);
        }
    }

    /// <summary>Exercises the upstream fallback chains, selected branches, and phase-three variants.</summary>
    [Fact]
    public void UpstreamVariantAndFallbackProbesRemainSolvable()
    {
        foreach (var method in new[] { "96", "98", "B1", "B8", "C2", "C7", "C8", "C9", "D2", "D6", "E3", "E4" })
        {
            foreach (var accountCode in ChainAccounts)
            {
                AssertSolvesAndValidates(method, accountCode);
            }
        }

        foreach (var method in new[] { "74", "A5", "A6", "B5", "B7", "D0" })
        {
            foreach (var accountCode in PhaseThreeAccounts)
            {
                AssertSolvesAndValidates(method, accountCode);
            }
        }

        foreach (var method in new[] { "51", "57", "58", "75", "81", "93", "A4", "A8", "C3", "C5" })
        {
            var anySolved = false;
            foreach (var accountCode in PhaseFourAccounts)
            {
                var components = Components(accountCode, "00000000");
                if (!NationalChecksum.TrySolve("DE", components, out var solution, method))
                {
                    AssertConstructionRejectsUnsolvable(method, "00000000", accountCode);
                    continue;
                }

                anySolved = true;
                Assert.NotNull(solution);
                Assert.True(NationalChecksum.IsValid("DE", solution, "", method),
                    $"{method} should validate its repair for {accountCode}.");
                AssertConstructionMatchesSolve(method, "00000000", accountCode,
                    solution[BbanComponent.AccountCode]);
            }

            Assert.True(anySolved, $"{method} should solve at least one phase-four vector.");
        }
    }

    /// <summary>Checks that unsolvable German account bodies return false and a null solution.</summary>
    [Fact]
    public void UnsolvableGermanVectorsReturnNoSolution()
    {
        foreach (var vector in UpstreamUnsolvable)
        {
            Assert.False(NationalChecksum.TrySolve("DE", Components(vector.AccountCode, vector.BankCode),
                out var solution, vector.Method), $"{vector.Method} should not solve {vector.AccountCode}.");
            Assert.Null(solution);
            AssertConstructionRejectsUnsolvable(vector.Method, vector.BankCode, vector.AccountCode);
        }
    }

    /// <summary>Checks that malformed German input and unsupported methods throw explicit errors.</summary>
    [Fact]
    public void MalformedAndUnsupportedInputsThrow()
    {
        Assert.Throws<NotSupportedException>(() =>
            NationalChecksum.TrySolve("DE", Components("0000000000", "00000000"), out _, "12"));
        Assert.Throws<BbanFormatException>(() =>
            NationalChecksum.TrySolve("DE", Components("12345", "00000000"), out _, "00"));
        Assert.Throws<BbanFormatException>(() =>
            NationalChecksum.TrySolve("DE", Components("0487310010", "123"), out _, "53"));
        Assert.Throws<ArgumentNullException>(() =>
            NationalChecksum.TrySolve("DE", null!, out _, "00"));
    }

    private static void AssertSolvesAndValidates(string method, string accountCode)
    {
        var components = Components(accountCode, "00000000");
        Assert.True(NationalChecksum.TrySolve("DE", components, out var solution, method),
            $"{method} should solve {accountCode}.");
        Assert.NotNull(solution);
        Assert.True(NationalChecksum.IsValid("DE", solution, "", method),
            $"{method} should validate its repair for {accountCode}.");
        AssertConstructionMatchesSolve(method, "00000000", accountCode, solution[BbanComponent.AccountCode]);
    }

    private static void AssertConstructionMatchesSolve(
        string method,
        string bankCode,
        string accountCode,
        string repairedAccountCode)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var registry = RepairRegistry(bankCode, method);
        var components = Components(accountCode, bankCode);
        var expectedBban = bankCode + repairedAccountCode;

        var bban = Bban.FromComponents(specification, components, registry, repairNationalChecksum: true);
        var iban = Iban.FromComponents(specification, components, registry, repairNationalChecksum: true);

        Assert.Equal(expectedBban, bban.Value);
        Assert.Equal(expectedBban, iban.Bban.Value);
        Assert.Equal(NationalChecksumStatus.Valid, bban.ValidateNationalChecksum(specification, registry));
        Assert.Equal(NationalChecksumStatus.Valid, iban.ValidateNationalChecksum(specification, registry));
    }

    private static void AssertConstructionRejectsUnsolvable(string method, string bankCode, string accountCode)
    {
        var specification = IbanSpecificationRegistry.Default.GetSpecification("DE")!;
        var registry = RepairRegistry(bankCode, method);
        var components = Components(accountCode, bankCode);

        Assert.Throws<BbanFormatException>(() => Bban.FromComponents(specification, components, registry, repairNationalChecksum: true));
        Assert.Throws<BbanFormatException>(() => Iban.FromComponents(specification, components, registry, repairNationalChecksum: true));
    }

    private static BankRegistry RepairRegistry(string bankCode, string method) =>
        new([new Bank("DE", bankCode, null, "Repair", checksumAlgorithm: method)]);

    private static IReadOnlyDictionary<BbanComponent, string> Components(string accountCode, string bankCode) =>
        new Dictionary<BbanComponent, string>
        {
            [BbanComponent.AccountCode] = accountCode,
            [BbanComponent.BankCode] = bankCode,
        };

    private sealed record RepairVector(string Method, string BankCode, string AccountCode, string? ExpectedAccountCode);
}
