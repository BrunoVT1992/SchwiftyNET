using System.Text;
using System.Text.Json.Nodes;
using SchwiftyNET.Development;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RegistryImportTests
{
    private const string Revision = "20ea643e4c1c9f0adec4d5529977a47df13f3af1";
    private const string BankJson = """
        {"country_code":"DE","bank_code":"00123","bic":"EXAMDEFFXXX","name":"Example \"Bank\"\n\\\t\u00e9",
         "short_name":"Example","primary":true,"checksum_algo":"00","status":"merged",
         "successor_bank_code":"00456","legacy_name":"Former","legacy_bic":"OLDXDEFFXXX"}
        """;
    private const string SpecificationJson = """
        {"country":"DE","bban_spec":"8!n10!n","bban_length":18,"iban_spec":"DE2!n8!n10!n","iban_length":22,
         "in_sepa_zone":true,"positions":{"bank_code":[0,8],"account_code":[8,18]},
         "bic_lookup_components":["bank_code","branch_code"],"default_currency_code":"EUR"}
        """;

    /// <summary>Checks complete fields, file precedence, recursive overrides and retained duplicates.</summary>
    [Fact]
    public void ReadsAllFieldsAndRecursivelyMergesWithoutLosingDuplicatesOrLeadingZeros()
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "manual_de.json", "[" + BankJson + "]");
        fixture.Write("iban", "overwrite.json", """
            {"DE":{"positions":{"branch_code":[1,4]},"aspirational":true,"default_currency_code":"USD"},
             "AX":{"country":"FI","bban_spec":"3!n11!n","bban_length":14,"iban_spec":"FI2!n3!n11!n","iban_length":18}}
            """);
        var data = fixture.Read();

        Assert.Equal(2, data.Banks.Length);
        Assert.Equal(data.Banks[0], data.Banks[1]);
        var bank = data.Banks[0];
        Assert.Equal("00123", bank.BankCode);
        Assert.Equal("EXAMDEFF", bank.Bic);
        Assert.Equal("Example \"Bank\"\n\\\t\u00e9", bank.Name);
        Assert.Equal("Example", bank.ShortName);
        Assert.True(bank.Primary);
        Assert.Equal("00", bank.ChecksumAlgorithm);
        Assert.Equal(BankStatus.Merged, bank.Status);
        Assert.Equal("00456", bank.SuccessorBankCode);
        Assert.Equal("Former", bank.LegacyName);
        Assert.Equal("OLDXDEFF", bank.LegacyBic);

        var spec = Assert.Single(data.Specifications, item => item.CountryCode.Value == "DE");
        Assert.Equal("8!n10!n", spec.BbanFormat);
        Assert.Equal("DE2!n8!n10!n", spec.IbanFormat);
        Assert.Equal(18, spec.BbanLength);
        Assert.Equal(22, spec.IbanLength);
        Assert.True(spec.InSepaZone);
        Assert.True(spec.Aspirational);
        Assert.Equal("USD", spec.Defaults["default_currency_code"]);
        Assert.Equal(new ComponentRange(0, 8), spec.Positions[BbanComponent.BankCode]);
        Assert.Equal(new ComponentRange(8, 18), spec.Positions[BbanComponent.AccountCode]);
        Assert.Equal(new ComponentRange(1, 4), spec.Positions[BbanComponent.BranchCode]);
        Assert.Equal([BbanComponent.BankCode, BbanComponent.BranchCode], spec.BicLookupComponents);
        var alias = Assert.Single(data.Specifications, item => item.CountryCode.Value == "AX");
        Assert.StartsWith("FI", alias.IbanFormat);
        Assert.Equal(4, Assert.Single(data.SepaEntries, entry => entry.Bic == "EXAMDEFF").Schemes.Count);
        Assert.Empty(Assert.Single(data.SepaEntries, entry => entry.Bic == "EMPTDEFF").Schemes);
        var report = RegistryImport.Compare(null, data);
        Assert.Equal(2, report.Counts["bank/DE"]);
        Assert.Equal(1, report.Duplicates["bank/DE/00123"]);
        Assert.Empty(report.Removals);
        Assert.Equal(5, report.Changes.Length);
    }

    /// <summary>Checks each source status and the distinction between absent and empty metadata.</summary>
    /// <param name="status">The source status code.</param>
    /// <param name="expected">The corresponding bank status.</param>
    [Theory]
    [InlineData("active", BankStatus.Active)]
    [InlineData("merged", BankStatus.Merged)]
    [InlineData("closed", BankStatus.Closed)]
    [InlineData("delisted", BankStatus.Delisted)]
    public void ReadsEveryBankStatusAndPreservesEmptyBics(string status, BankStatus expected)
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "generated_de.json", $$"""
            [{"country_code":"DE","bank_code":"","bic":"","name":"Example","status":"{{status}}"}]
            """);
        var bank = Assert.Single(fixture.Read().Banks);
        Assert.Equal(expected, bank.Status);
        Assert.Equal("", bank.Bic);
        Assert.Equal("", bank.BankCode);
        Assert.Equal("default", bank.ChecksumAlgorithm);
        Assert.Null(bank.ShortName);
        Assert.False(bank.Primary);
    }

    /// <summary>Checks ordered v2 expansion, repeated bank codes and the primary default.</summary>
    [Fact]
    public void ExpandsV2InOrderWithDuplicatesAndDefaultPrimary()
    {
        using var fixture = new Fixture();
        File.Delete(fixture.Input("bank", "generated_de.json"));
        fixture.Write("bank", "generated_de.v2.json", """
            {"expand_from":"bank_codes","expand_into":"bank_code","entries":[
              {"country_code":"DE","bank_codes":["0001","0002","0001"],"bic":null,"name":"First"},
              {"country_code":"DE","bank_codes":["0003"],"bic":"EXAMDEFF","name":"Second","primary":true}]}
            """);
        var banks = fixture.Read().Banks;
        Assert.Equal(["0001", "0002", "0001", "0003"], banks.Select(bank => bank.BankCode));
        Assert.All(banks[..3], bank => Assert.False(bank.Primary));
        Assert.True(banks[3].Primary);
        Assert.Null(banks[0].Bic);
    }

    /// <summary>Checks explicit rejection of invalid expansion envelopes and values.</summary>
    /// <param name="json">The malformed v2 input.</param>
    [Theory]
    [InlineData("""{"expand_from":"bics","expand_into":"bic","entries":[]}""")]
    [InlineData("""{"expand_from":"bank_codes","expand_into":"bank_code","entries":[{"bank_codes":[]}]}""")]
    [InlineData("""{"expand_from":"bank_codes","expand_into":"bank_code","entries":[{"bank_codes":["001"],"bank_code":"002"}]}""")]
    [InlineData("""{"expand_from":"bank_codes","expand_into":"bank_code","entries":[{"bank_codes":[1]}]}""")]
    [InlineData("""{"expand_from":"bank_codes","expand_into":"bank_code","entries":[]}""")]
    public void RejectsMalformedV2(string json)
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "manual_de.v2.json", json);
        Assert.Throws<InvalidDataException>(() => fixture.Read());
    }

    /// <summary>Checks invalid schemas and unknown fields across all three registries.</summary>
    /// <param name="group">The registry containing the invalid input.</param>
    /// <param name="file">The input filename.</param>
    /// <param name="json">The malformed input.</param>
    [Theory]
    [InlineData("bank", "generated_de.json", "[]")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":123,"bic":null,"name":"Example"}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"FR","bank_code":"001","bic":null,"name":"Example"}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":"001","name":"Example"}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":"001","bic":"bad","name":"Example"}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":"001","bic":null,"name":"Example","status":"unknown"}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":"001","bic":null,"name":"Example","primary":null}]""")]
    [InlineData("bank", "generated_de.json", """[{"country_code":"DE","bank_code":"001","bic":null,"name":"Example","extra":"unmapped"}]""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"positions":{"other":[0,1]}}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"positions":{"bank_code":[0]}}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"bic_lookup_components":["unknown"]}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"iban_length":"22"}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"bban_spec":"17!n"}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"iban_spec":"DE2!ninvalid"}}""")]
    [InlineData("iban", "overwrite.json", """{"DE":{"default_unknown":"value"}}""")]
    [InlineData("scl", "generated.json", """{"EXAMDEFF":["UNKNOWN"]}""")]
    [InlineData("scl", "generated.json", """{"EXAMDEFF":["SCT","SCT"]}""")]
    [InlineData("scl", "generated.json", """{"EXAMDEFF":null}""")]
    [InlineData("scl", "generated.json", """{"bad":[]}""")]
    [InlineData("scl", "generated.json", """{"EXAMDEFF":[],"EXAMDEFF":[]}""")]
    public void RejectsMalformedOrUnknownFields(string group, string file, string json)
    {
        using var fixture = new Fixture();
        fixture.Write(group, file, json);
        Assert.Throws<InvalidDataException>(() => fixture.Read());
    }

    /// <summary>Checks that canonical BIC collisions cannot discard SEPA schemes.</summary>
    [Fact]
    public void RejectsCanonicalSclCollisionsInsteadOfSilentlyDroppingParticipation()
    {
        using var fixture = new Fixture();
        fixture.Write("scl", "generated.json", """{"EXAMDEFF":["SCT"],"EXAMDEFFXXX":["COR"]}""");
        Assert.Throws<ArgumentException>(() => fixture.Read());
    }

    /// <summary>Checks diagnostics for inconsistent descriptive metadata without repairing the source.</summary>
    [Fact]
    public void PreservesDescriptiveIbanFormatInconsistencyWithExplicitDiagnostics()
    {
        using var fixture = new Fixture();
        fixture.Write("iban", "overwrite.json", """{"DE":{"iban_spec":"DE2!n17!n"}}""");
        var data = fixture.Read();
        Assert.Equal("DE2!n17!n", Assert.Single(data.Specifications).IbanFormat);
        var diagnostic = Assert.Single(RegistryImport.Compare(null, data).Diagnostics);
        Assert.Equal("iban/DE", diagnostic.Key);
        Assert.Contains("preserved verbatim", diagnostic.Message);
        Assert.Contains("DE2!n17!n", RegistryImport.Generate(data, fixture.Manifest())["ReferenceRegistryData.Specifications.0000.cs"]);
    }

    /// <summary>Checks complete inventories and exact byte hashes before decoding.</summary>
    [Fact]
    public void ManifestDetectsMissingAddedAndChangedFilesBeforeDecoding()
    {
        using var fixture = new Fixture();
        var manifest = fixture.Manifest();
        var path = fixture.Input("bank", "generated_de.json");
        var original = File.ReadAllText(path);
        File.Delete(path);
        Assert.Throws<InvalidDataException>(() => RegistryImport.Read(fixture.Root, manifest));
        File.WriteAllText(path, original + "\n");
        Assert.Throws<InvalidDataException>(() => RegistryImport.Read(fixture.Root, manifest));
        File.WriteAllText(path, original);
        fixture.Write("bank", "manual_de.json", "[" + BankJson + "]");
        Assert.Throws<InvalidDataException>(() => RegistryImport.Read(fixture.Root, manifest));
        Directory.Delete(Path.Combine(fixture.Root, "schwifty", "scl_registry"), recursive: true);
        Assert.Throws<InvalidDataException>(() => fixture.Read());
    }

    /// <summary>Checks changed fields, duplicate occurrence removals and snapshot-bound approval reasons.</summary>
    [Fact]
    public void ReportsChangedFieldsAndDuplicateRemovalsAndRequiresHashBoundReasons()
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "manual_de.json", "[" + BankJson + "," + BankJson + "]");
        var baseline = fixture.Read().Snapshot;
        fixture.Write("bank", "manual_de.json", "[" + BankJson.Replace("\"merged\"", "\"closed\"") + "]");
        var current = fixture.Read();
        var report = RegistryImport.Compare(baseline, current);
        var change = Assert.Single(report.Changes);
        Assert.Equal("bank/DE/00123", change.Key);
        Assert.Equal(3, change.Before.Length);
        Assert.Equal(2, change.After.Length);
        Assert.Equal(2, report.Removals.Length);
        Assert.Equal([2, 3], report.Removals.Select(removal => removal.Occurrence));
        Assert.Equal("closed", JsonNode.Parse(change.After[1])!["status"]!.GetValue<string>());
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, null));
        var reasons = new SortedDictionary<string, string>(report.Removals.ToDictionary(
            removal => removal.Id, _ => "Reviewed replacement and duplicate retirement."), StringComparer.Ordinal);
        var approval = new RemovalApproval(report.BaselineHash!, report.TargetHash, reasons);
        RegistryImport.ValidateApproval(report, approval);
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, approval with { TargetHash = "stale" }));
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, approval with { BaselineHash = "stale" }));
        reasons.Add("extra", "Not a removal in this report.");
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, approval));
        reasons.Remove("extra");
        reasons[report.Removals[0].Id] = "";
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, approval));
        reasons.Remove(report.Removals[0].Id);
        Assert.Throws<InvalidDataException>(() => RegistryImport.ValidateApproval(report, approval));
        Assert.Empty(RegistryImport.Compare(current.Snapshot, current).Changes);
    }

    /// <summary>Checks record removal reports for every registry, including duplicate bank occurrences.</summary>
    /// <param name="group">The registry containing the removed record.</param>
    /// <param name="file">The input file removed between snapshots.</param>
    [Theory]
    [InlineData("bank", "manual_de.json")]
    [InlineData("iban", "overwrite.json")]
    [InlineData("scl", "extra.json")]
    public void ReportsRemovalOfEveryRegistryRecord(string group, string file)
    {
        using var fixture = new Fixture();
        var json = group switch
        {
            "bank" => "[" + BankJson + "]",
            "iban" => """{"AX":{"bban_spec":"14!n","bban_length":14,"iban_spec":"FI2!n14!n","iban_length":18}}""",
            _ => """{"MOREDEFF":["SCT"]}"""
        };
        fixture.Write(group, file, json);
        var baseline = fixture.Read().Snapshot;
        File.Delete(fixture.Input(group, file));
        var report = RegistryImport.Compare(baseline, fixture.Read());
        Assert.Single(report.Removals);
        Assert.StartsWith(group + "/", report.Removals[0].Key);
    }

    /// <summary>Checks deterministic source emission, splitting, escaping and all emitted field types.</summary>
    [Fact]
    public void GenerationIsByteDeterministicSplitAndEscapesAllStringFields()
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "generated_de.json", "[" + string.Join(",", Enumerable.Repeat(BankJson, 300)) + "]");
        var first = RegistryImport.Generate(fixture.Read(), fixture.Manifest());
        var second = RegistryImport.Generate(fixture.Read(), fixture.Manifest());
        Assert.Equal(first.Keys, second.Keys);
        foreach (var key in first.Keys)
        {
            Assert.Equal(Encoding.UTF8.GetBytes(first[key]), Encoding.UTF8.GetBytes(second[key]));
            Assert.DoesNotContain("\r", first[key]);
        }

        var bankChunk = first["ReferenceRegistryData.Banks.DE.cs"];
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(
            bankChunk, @"private static Bank\[\] BanksDE\(\)").Cast<System.Text.RegularExpressions.Match>());
        Assert.DoesNotContain("BanksDE0000", bankChunk);
        Assert.Contains("\"00123\"", bankChunk);
        Assert.Contains("\"EXAMDEFF\"", bankChunk);
        Assert.Contains("\\u0022Bank\\u0022\\n\\\\\\t\\u00E9", bankChunk);
        Assert.Contains("BankStatus.Merged, \"00456\", \"Former\", \"OLDXDEFF\"", bankChunk);
        var specChunk = first["ReferenceRegistryData.Specifications.0000.cs"];
        Assert.Contains("[BbanComponent.AccountCode] = new(8, 18)", specChunk);
        Assert.Contains("[BbanComponent.BankCode, BbanComponent.BranchCode]", specChunk);
        Assert.Contains("[\"default_currency_code\"] = \"EUR\"", specChunk);
        var sepaChunk = first["ReferenceRegistryData.SepaEntries.0000.cs"];
        Assert.Contains("new SepaRegistryEntry(\"EMPTDEFF\", [])", sepaChunk);
        foreach (var scheme in Enum.GetNames<SepaScheme>())
        {
            Assert.Contains("SepaScheme." + scheme, sepaChunk);
        }

        Assert.Contains(Revision, first["ReferenceRegistryData.Metadata.cs"]);
        Assert.Contains(RegistryImport.Hash(RegistryImport.Serialize(fixture.Manifest())), first["ReferenceRegistryData.Metadata.cs"]);
    }

    /// <summary>Checks country grouping without reordering separated generated and manual country records.</summary>
    [Fact]
    public void CountryFilesPreserveFactoryOrderAcrossRepeatedCountryRuns()
    {
        using var fixture = new Fixture();
        fixture.Write("bank", "generated_fr.json", "[" + BankJson.Replace("DE", "FR") + "]");
        fixture.Write("bank", "manual_de.json", "[" + BankJson + "]");
        var generated = RegistryImport.Generate(fixture.Read(), fixture.Manifest());
        var de = generated["ReferenceRegistryData.Banks.DE.cs"];
        var fr = generated["ReferenceRegistryData.Banks.FR.cs"];
        Assert.Contains("BanksDE()", de);
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(de, @"private static Bank\[\]")
            .Cast<System.Text.RegularExpressions.Match>());
        Assert.DoesNotContain("new Bank(\"FR\"", de);
        Assert.Contains("BanksFR()", fr);
        Assert.DoesNotContain("new Bank(\"DE\"", fr);
        Assert.Equal("""
            // <auto-generated />
            #nullable enable
            namespace SchwiftyNET.Data;

            internal static partial class ReferenceRegistryData
            {
                internal static Bank[] CreateBanks()
                {
                    var banksDE = BanksDE();
                    var banksFR = BanksFR();
                    return
                    [
                        .. banksDE.AsSpan(0, 1),
                        .. banksFR.AsSpan(0, 1),
                        .. banksDE.AsSpan(1, 1),
                    ];
                }
            }
            """.Replace("\r\n", "\n") + "\n", generated["ReferenceRegistryData.Banks.cs"]);
    }

    /// <summary>Checks authoritative TXT comparison, territory expansion and immutable pinned inputs.</summary>
    [Fact]
    public void ComparesFreshSwiftTxtWithoutChangingPinnedInputsAndExpandsTerritories()
    {
        using var fixture = new Fixture();
        var spec = JsonNode.Parse(SpecificationJson)!.AsObject();
        spec.Remove("default_currency_code");
        spec.Remove("bic_lookup_components");
        fixture.Write("iban", "generated.json", new JsonObject { ["DE"] = spec }.ToJsonString());
        var manifest = fixture.Manifest();
        var txt = fixture.WriteSwift();
        var comparison = RegistryImport.CompareSwift(fixture.Root, manifest, txt);
        Assert.Empty(comparison.Changes);
        Assert.Equal(1, comparison.MainCountries);
        Assert.Equal(0, comparison.TerritoryAliases);
        Assert.Equal(RegistryImport.Hash(File.ReadAllBytes(txt)), comparison.Sha256);

        File.WriteAllText(txt, File.ReadAllText(txt).Replace("N/A", "AX").Replace("8!n10!n", "8!n9!n1!n"));
        comparison = RegistryImport.CompareSwift(fixture.Root, manifest, txt);
        Assert.Equal(1, comparison.TerritoryAliases);
        Assert.Equal(["iban/AX", "iban/DE"], comparison.Changes.Select(change => change.Key));
        Assert.Empty(comparison.Changes[0].Before);
        Assert.Contains("8!n9!n1!n", Assert.Single(comparison.Changes[1].After));
        Assert.Equal(manifest.Files, fixture.Manifest().Files);
    }

    /// <summary>Checks rejection of incomplete or ambiguous SWIFT TXT input.</summary>
    /// <param name="before">The valid input text to replace.</param>
    /// <param name="after">The malformed replacement text.</param>
    [Theory]
    [InlineData("BBAN length\t18", "BBAN length\tinvalid")]
    [InlineData("BBAN structure", "missing")]
    [InlineData("SEPA country\tYes", "SEPA country\t")]
    [InlineData("N/A", "DE")]
    [InlineData("Bank identifier position within the BBAN\t1-8", "Bank identifier position within the BBAN\t8")]
    [InlineData("BBAN length\t18", "BBAN length\t18\t18")]
    public void RejectsMalformedOrIncompleteSwiftTxt(string before, string after)
    {
        using var fixture = new Fixture();
        var path = fixture.WriteSwift();
        File.WriteAllText(path, File.ReadAllText(path).Replace(before, after));
        Assert.Throws<InvalidDataException>(() => RegistryImport.CompareSwift(fixture.Root, fixture.Manifest(), path));
    }

    private sealed class Fixture : IDisposable
    {
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "SchwiftyNET-registry-" + Guid.NewGuid().ToString("N"));

        internal Fixture()
        {
            Write("bank", "generated_de.json", "[" + BankJson + "]");
            Write("iban", "generated.json", "{\"DE\":" + SpecificationJson + "}");
            Write("scl", "generated.json", """{"EXAMDEFFXXX":["SCT","COR","B2B","SCC"],"EMPTDEFF":[]}""");
        }

        internal string Input(string group, string file) => Path.Combine(Root, "schwifty", group + "_registry", file);

        internal void Write(string group, string file, string json)
        {
            var path = Input(group, file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, json, new UTF8Encoding(false));
        }

        internal InputManifest Manifest() => RegistryImport.Capture(Root, Revision, "2026-12-10");

        internal ImportedRegistries Read() => RegistryImport.Read(Root, Manifest());

        internal string WriteSwift()
        {
            var path = Path.Combine(Root, "swift.txt");
            File.WriteAllText(path, """
                IBAN prefix country code (ISO 3166)	DE
                Country code includes other countries/territories	N/A
                BBAN structure	8!n10!n
                BBAN length	18
                IBAN structure	DE2!n8!n10!n
                IBAN length	22
                SEPA country	Yes
                Bank identifier position within the BBAN	1-8
                Branch identifier position within the BBAN	
                """.Replace("\r\n", "\n"));
            return path;
        }

        /// <summary>Removes only this fixture's uniquely allocated temporary directory.</summary>
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
