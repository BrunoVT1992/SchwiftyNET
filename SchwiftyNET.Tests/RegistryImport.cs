using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using SchwiftyNET;

namespace SchwiftyNET.Development;

internal sealed record InputManifest(
    string Revision,
    string SnapshotDate,
    SortedDictionary<string, string> Files);

internal sealed record RegistrySnapshot(SortedDictionary<string, string[]> Records);
internal sealed record Removal(string Id, string Key, string Record, int Occurrence);
internal sealed record RegistryChange(string Key, string[] Before, string[] After);
internal sealed record RegistryDiagnostic(string Key, string Message);
internal sealed record UpdateReport(
    string? BaselineHash,
    string TargetHash,
    RegistryChange[] Changes,
    Removal[] Removals,
    SortedDictionary<string, int> Counts,
    SortedDictionary<string, int> Duplicates,
    RegistryDiagnostic[] Diagnostics);
internal sealed record RemovalApproval(
    string BaselineHash,
    string TargetHash,
    SortedDictionary<string, string> Reasons);
internal sealed record SwiftComparison(string Sha256, int MainCountries, int TerritoryAliases, RegistryChange[] Changes);
internal sealed record ImportedRegistries(
    Bank[] Banks,
    IbanSpecification[] Specifications,
    SepaRegistryEntry[] SepaEntries,
    RegistrySnapshot Snapshot,
    RegistryDiagnostic[] Diagnostics);

internal static class RegistryImport
{
    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
    };

    private static readonly string[] Groups = ["bank", "iban", "scl"];
    private static readonly SortedDictionary<string, BbanComponent> Components = new(StringComparer.Ordinal)
    {
        ["account_id"] = BbanComponent.AccountId,
        ["account_type"] = BbanComponent.AccountType,
        ["account_code"] = BbanComponent.AccountCode,
        ["account_holder_id"] = BbanComponent.AccountHolderId,
        ["currency_code"] = BbanComponent.CurrencyCode,
        ["bank_code"] = BbanComponent.BankCode,
        ["branch_code"] = BbanComponent.BranchCode,
        ["national_checksum_digits"] = BbanComponent.NationalChecksumDigits
    };

    internal static string Hash(string text) => Hash(Encoding.UTF8.GetBytes(text));

    internal static string Hash(byte[] bytes) =>
        Convert.ToHexStringLower(SHA256.HashData(bytes));

    internal static string Serialize<T>(T value) => JsonSerializer.Serialize(value, JsonOptions) + "\n";

    internal static InputManifest Capture(string source, string revision, string snapshotDate)
    {
        Require(Regex.IsMatch(revision, @"\A[0-9a-f]{40}\z"), "A full lowercase upstream commit SHA is required.");
        Require(DateOnly.TryParseExact(snapshotDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _), "Snapshot date must be yyyy-MM-dd.");
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var group in Groups)
        {
            var directory = Path.Combine(source, "schwifty", group + "_registry");
            Require(Directory.Exists(directory), $"Missing input directory: {directory}");
            var inputs = Directory.GetFiles(directory, "*.json").Order(StringComparer.Ordinal).ToArray();
            Require(inputs.Length > 0, $"No JSON inputs in {directory}.");
            foreach (var path in inputs)
            {
                var name = $"schwifty/{group}_registry/{Path.GetFileName(path)}";
                files.Add(name, Hash(File.ReadAllBytes(path)));
            }
        }

        return new InputManifest(revision, snapshotDate, files);
    }

    internal static ImportedRegistries Read(string source, InputManifest manifest)
    {
        var actual = Capture(source, manifest.Revision, manifest.SnapshotDate);
        Require(manifest.Files is not null && actual.Files.SequenceEqual(manifest.Files.OrderBy(
            pair => pair.Key, StringComparer.Ordinal)), "Input inventory or SHA-256 differs from the reviewed manifest.");
        var banks = new List<Bank>();
        var diagnostics = new List<RegistryDiagnostic>();
        var specifications = new JsonObject();
        var scl = new JsonObject();
        var records = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var file in actual.Files.Keys)
        {
            var path = Path.Combine(source, file.Replace('/', Path.DirectorySeparatorChar));
            var bytes = File.ReadAllBytes(path);
            Require(Hash(bytes) == manifest.Files![file], $"Input changed while being read: {file}");
            using var reader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8);
            var node = Parse(reader.ReadToEnd());
            if (file.StartsWith("schwifty/bank_registry/", StringComparison.Ordinal))
            {
                var match = Regex.Match(Path.GetFileName(file), @"\A(?:generated|manual)_([a-z]{2})(?:\.v2)?\.json\z");
                Require(match.Success, $"Unexpected bank input filename: {file}");
                var country = match.Groups[1].Value.ToUpperInvariant();
                var entries = file.EndsWith(".v2.json", StringComparison.Ordinal) ? Expand(node) : Array(node);
                Require(entries.Count > 0, $"Empty bank input: {file}");
                foreach (var entry in entries)
                {
                    var raw = Object(entry);
                    var bank = ReadBank(raw);
                    Require(bank.CountryCode.Value == country, $"Country does not match bank input: {file}");
                    banks.Add(bank);
                    Add(records, $"bank/{country}/{bank.BankCode}", Canonical(raw));
                }
            }
            else
            {
                var chunk = Object(node);
                Require(chunk.Count > 0, $"Empty registry input: {file}");
                Merge(file.StartsWith("schwifty/iban_registry/", StringComparison.Ordinal) ? specifications : scl, chunk);
            }
        }

        var specs = specifications.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair =>
        {
            var raw = Object(pair.Value);
            var spec = ReadSpecification(pair.Key, raw, diagnostics);
            Add(records, $"iban/{pair.Key}", Canonical(raw));
            return spec;
        }).ToArray();
        var sepa = scl.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair =>
        {
            var bic = CanonicalBic(pair.Key);
            var schemes = Array(pair.Value).Select(value => Scheme(Text(value))).ToArray();
            Require(schemes.Distinct().Count() == schemes.Length, $"Duplicate SEPA scheme: {pair.Key}");
            Add(records, $"scl/{bic}", Canonical(pair.Value!));
            return new SepaRegistryEntry(bic, schemes);
        }).ToArray();
        _ = new BankRegistry(banks);
        _ = new IbanSpecificationRegistry(specs);
        _ = new SepaRegistry(sepa);
        return new ImportedRegistries(banks.ToArray(), specs, sepa,
            new RegistrySnapshot(new SortedDictionary<string, string[]>(records.ToDictionary(
                pair => pair.Key, pair => pair.Value.ToArray()), StringComparer.Ordinal)), diagnostics.ToArray());
    }

    internal static SwiftComparison CompareSwift(string source, InputManifest manifest, string txtPath)
    {
        _ = Read(source, manifest);
        var bytes = File.ReadAllBytes(txtPath);
        var columns = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string[] headers = ["IBAN prefix country code (ISO 3166)", "Country code includes other countries/territories",
            "BBAN structure", "BBAN length", "IBAN structure", "IBAN length", "SEPA country",
            "Bank identifier position within the BBAN", "Branch identifier position within the BBAN"];
        foreach (var line in Encoding.Latin1.GetString(bytes).Split(["\r\n", "\n"], StringSplitOptions.None))
        {
            var cells = line.Split('\t');
            if (headers.Contains(cells[0], StringComparer.Ordinal))
            {
                Require(columns.TryAdd(cells[0], cells[1..]), $"Duplicate SWIFT column: {cells[0]}");
            }
        }

        Require(headers.All(columns.ContainsKey), "SWIFT TXT is missing required data rows.");
        var countries = columns[headers[0]];
        Require(countries.Length > 0 && columns.Values.All(column => column.Length == countries.Length),
            "SWIFT TXT has inconsistent or empty country columns.");
        var latest = new JsonObject();
        for (var index = 0; index < countries.Length; index++)
        {
            Country(countries[index]);
            var bank = Range(columns[headers[7]][index]);
            var branch = Range(columns[headers[8]][index]);
            var bbanLength = Number(columns[headers[3]][index]);
            var sepa = columns[headers[6]][index];
            Require(sepa.Equals("yes", StringComparison.OrdinalIgnoreCase) || sepa.Equals("no", StringComparison.OrdinalIgnoreCase),
                $"Invalid SWIFT SEPA flag: {sepa}");
            var positions = new JsonObject
            {
                ["account_code"] = new JsonArray(Math.Max(bank.End, branch.End), bbanLength),
                ["bank_code"] = new JsonArray(bank.Start, bank.End)
            };
            if (!branch.IsEmpty)
            {
                positions.Add("branch_code", new JsonArray(branch.Start, branch.End));
            }

            var spec = new JsonObject
            {
                ["bban_spec"] = columns[headers[2]][index],
                ["bban_length"] = bbanLength,
                ["iban_spec"] = columns[headers[4]][index],
                ["iban_length"] = Number(columns[headers[5]][index]),
                ["in_sepa_zone"] = sepa.Equals("yes", StringComparison.OrdinalIgnoreCase),
                ["positions"] = positions
            };
            var aliases = Regex.Matches(columns[headers[1]][index], @"[A-Z]{2}").Select(match => match.Value);
            foreach (var code in new[] { countries[index] }.Concat(aliases))
            {
                Require(!latest.ContainsKey(code), $"Duplicate SWIFT country or territory: {code}");
                _ = ReadSpecification(code, spec);
                latest.Add(code, spec.DeepClone());
            }
        }

        var generated = Object(Parse(File.ReadAllText(Path.Combine(source, "schwifty", "iban_registry", "generated.json"))));
        var changes = new List<RegistryChange>();
        foreach (var code in generated.Select(pair => pair.Key).Union(latest.Select(pair => pair.Key)).Order(StringComparer.Ordinal))
        {
            var before = generated[code]?.DeepClone().AsObject();
            before?.Remove("country");
            var oldRecord = before is null ? null : Canonical(before);
            var newRecord = latest[code] is null ? null : Canonical(latest[code]!);
            if (oldRecord != newRecord)
            {
                changes.Add(new RegistryChange("iban/" + code,
                    oldRecord is null ? [] : [oldRecord], newRecord is null ? [] : [newRecord]));
            }
        }

        return new SwiftComparison(Hash(bytes), countries.Length, latest.Count - countries.Length, changes.ToArray());

        static int Number(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            && number > 0 ? number : throw new InvalidDataException($"Invalid SWIFT length: {value}");

        static ComponentRange Range(string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value == "N/A")
            {
                return new ComponentRange(0, 0);
            }

            var match = Regex.Match(value, @"\A(\d+)\s*-\s*(\d+)\z");
            Require(match.Success, $"Invalid SWIFT component range: {value}");
            return new ComponentRange(Number(match.Groups[1].Value) - 1, Number(match.Groups[2].Value));
        }
    }

    private static JsonArray Expand(JsonNode node)
    {
        var data = Object(node);
        Fields(data, ["expand_from", "expand_into", "entries"]);
        var from = Text(data["expand_from"]);
        var into = Text(data["expand_into"]);
        Require(from == "bank_codes" && into == "bank_code", "Unsupported bank v2 expansion.");
        var result = new JsonArray();
        foreach (var item in Array(data["entries"]))
        {
            var entry = Object(item).DeepClone().AsObject();
            Require(!entry.ContainsKey(into), "A v2 entry must not also supply bank_code.");
            var values = Array(entry[from]);
            Require(values.Count > 0, "A v2 bank_codes list must not be empty.");
            entry.Remove(from);
            if (!entry.ContainsKey("primary"))
            {
                entry["primary"] = false;
            }

            foreach (var value in values)
            {
                var expanded = entry.DeepClone().AsObject();
                expanded[into] = Text(value);
                result.Add(expanded);
            }
        }

        return result;
    }

    private static Bank ReadBank(JsonObject data)
    {
        Fields(data, ["country_code", "bank_code", "bic", "name", "short_name", "primary",
            "checksum_algo", "status", "successor_bank_code", "legacy_name", "legacy_bic"]);
        var country = Text(data["country_code"]);
        Country(country);
        var bankCode = Text(data["bank_code"]);
        var bic = OptionalText(data, "bic", required: true);
        var legacyBic = OptionalText(data, "legacy_bic");
        var status = data.ContainsKey("status") ? Text(data["status"]) : "active";
        var parsedStatus = status switch
        {
            "active" => BankStatus.Active,
            "merged" => BankStatus.Merged,
            "closed" => BankStatus.Closed,
            "delisted" => BankStatus.Delisted,
            _ => throw new InvalidDataException($"Unknown bank status: {status}")
        };
        return new Bank(country, bankCode, string.IsNullOrEmpty(bic) ? bic : CanonicalBic(bic),
            Text(data["name"]), OptionalText(data, "short_name"), Boolean(data, "primary"),
            data.ContainsKey("checksum_algo") ? Text(data["checksum_algo"]) : "default", parsedStatus,
            OptionalText(data, "successor_bank_code"), OptionalText(data, "legacy_name"),
            string.IsNullOrEmpty(legacyBic) ? null : CanonicalBic(legacyBic));
    }

    private static IbanSpecification ReadSpecification(
        string country, JsonObject data, List<RegistryDiagnostic>? diagnostics = null)
    {
        Country(country);
        Fields(data, ["country", "bban_spec", "bban_length", "iban_spec", "iban_length", "in_sepa_zone",
            "positions", "bic_lookup_components", "aspirational"], allowDefaults: true);
        // Upstream territory aliases can retain the original specification's country and IBAN prefix.
        if (data.ContainsKey("country"))
        {
            Country(Text(data["country"]));
        }

        var positions = new Dictionary<BbanComponent, ComponentRange>();
        if (data.ContainsKey("positions"))
        {
            foreach (var pair in Object(data["positions"]))
            {
                Require(Components.ContainsKey(pair.Key), $"Unknown BBAN component: {pair.Key}");
                var range = Array(pair.Value);
                Require(range.Count == 2, $"Component range must have two offsets: {pair.Key}");
                positions.Add(Components[pair.Key], new ComponentRange(Integer(range[0]), Integer(range[1])));
            }
        }

        var lookup = data["bic_lookup_components"] is null ? [] :
            Array(data["bic_lookup_components"]).Select(value =>
            {
                var key = Text(value);
                Require(Components.ContainsKey(key), $"Unknown BIC lookup component: {key}");
                return Components[key];
            }).ToArray();
        var defaults = data.Where(pair => pair.Key.StartsWith("default_", StringComparison.Ordinal) && pair.Value is not null)
            .ToDictionary(pair => pair.Key, pair => Text(pair.Value), StringComparer.Ordinal);
        var format = Text(data["iban_spec"]);
        Require(Regex.IsMatch(format, @"\A[A-Z]{2}2!n"), $"Invalid IBAN format prefix: {country}");
        var bbanFormat = Text(data["bban_spec"]);
        var bbanLength = Integer(data["bban_length"]);
        ValidateFormatLength(bbanFormat, bbanLength);
        if (!ValidateFormatLength(format[5..], bbanLength, descriptiveOnly: true))
        {
            var message = $"Descriptive iban_spec '{format}' disagrees with bban_length {bbanLength}; preserved verbatim. Validation uses bban_spec and declared lengths.";
            Require(diagnostics is not null, $"{country}: {message}");
            diagnostics!.Add(new RegistryDiagnostic("iban/" + country, message));
        }
        return new IbanSpecification(country, bbanFormat, bbanLength,
            format, Integer(data["iban_length"]), Boolean(data, "in_sepa_zone"), positions,
            lookup.Length == 0 ? null : lookup, defaults, Boolean(data, "aspirational"));
    }

    private static bool ValidateFormatLength(string format, int length, bool descriptiveOnly = false)
    {
        var segments = Regex.Matches(format, @"(\d+)(!)?[nace]");
        Require(string.Concat(segments.Select(segment => segment.Value)) == format && segments.Count > 0,
            $"Invalid registry format: {format}");
        long minimum = 0;
        long maximum = 0;
        foreach (Match segment in segments)
        {
            Require(int.TryParse(segment.Groups[1].Value, CultureInfo.InvariantCulture, out var count) && count > 0,
                $"Invalid format segment: {segment.Value}");
            maximum += count;
            minimum += segment.Groups[2].Success ? count : 1;
        }

        var fits = length >= minimum && length <= maximum;
        Require(descriptiveOnly || fits, $"Format cannot produce declared BBAN length: {format}");
        return fits;
    }

    internal static UpdateReport Compare(RegistrySnapshot? baseline, ImportedRegistries current)
    {
        var previous = baseline?.Records ?? new SortedDictionary<string, string[]>(StringComparer.Ordinal);
        var target = current.Snapshot.Records;
        var changes = new List<RegistryChange>();
        var removals = new List<Removal>();
        foreach (var key in previous.Keys.Union(target.Keys).Order(StringComparer.Ordinal))
        {
            var before = previous.GetValueOrDefault(key) ?? [];
            var after = target.GetValueOrDefault(key) ?? [];
            if (before.SequenceEqual(after))
            {
                continue;
            }

            changes.Add(new RegistryChange(key, before, after));
            var available = after.GroupBy(value => value).ToDictionary(group => group.Key, group => group.Count());
            var occurrences = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (var record in before)
            {
                var occurrence = occurrences.GetValueOrDefault(record) + 1;
                occurrences[record] = occurrence;
                var count = available.GetValueOrDefault(record);
                if (count > 0)
                {
                    available[record] = count - 1;
                }
                else
                {
                    var id = Hash(Serialize(new { Key = key, Record = record, Occurrence = occurrence }));
                    removals.Add(new Removal(id, key, record, occurrence));
                }
            }
        }

        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal)
        {
            ["bank_records"] = current.Banks.Length,
            ["bank_countries"] = current.Banks.Select(bank => bank.CountryCode.Value).Distinct().Count(),
            ["iban_countries"] = current.Specifications.Length,
            ["scl_bics"] = current.SepaEntries.Length,
            ["scl_memberships"] = current.SepaEntries.Sum(entry => entry.Schemes.Count)
        };
        foreach (var group in current.Banks.GroupBy(bank => bank.CountryCode.Value))
        {
            counts.Add("bank/" + group.Key, group.Count());
        }

        var duplicates = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var pair in target)
        {
            var count = pair.Value.Length - pair.Value.Distinct(StringComparer.Ordinal).Count();
            if (count > 0)
            {
                duplicates.Add(pair.Key, count);
            }
        }

        return new UpdateReport(baseline is null ? null : Hash(Serialize(baseline)),
            Hash(Serialize(current.Snapshot)), changes.ToArray(), removals.ToArray(), counts, duplicates, current.Diagnostics);
    }

    internal static void ValidateApproval(UpdateReport report, RemovalApproval? approval)
    {
        if (report.Removals.Length == 0 && approval is null)
        {
            return;
        }

        Require(approval is not null && approval.BaselineHash == report.BaselineHash &&
            approval.TargetHash == report.TargetHash, "Removal approval must match both snapshot hashes.");
        Require(approval!.Reasons is not null &&
            approval.Reasons.Keys.Order(StringComparer.Ordinal).SequenceEqual(
                report.Removals.Select(removal => removal.Id).Order(StringComparer.Ordinal)) &&
            approval.Reasons.Values.All(reason => !string.IsNullOrWhiteSpace(reason)),
            "Each removed or replaced record occurrence requires its exact ID and a non-empty approval reason.");
    }

    internal static string GenerateBankManifest(ImportedRegistries data, InputManifest manifest) =>
        "# Bank registry snapshot\n\n" +
        $"| Metadata | Value |\n| --- | --- |\n" +
        $"| Upstream revision | `{manifest.Revision}` |\n" +
        $"| Snapshot date | {manifest.SnapshotDate} |\n" +
        $"| Input manifest SHA-256 | `{Hash(Serialize(manifest))}` |\n" +
        $"| Bank records | {data.Banks.Length} |\n" +
        $"| Countries | {data.Banks.Select(bank => bank.CountryCode.Value).Distinct().Count()} |\n\n" +
        "Source: [schwifty bank registry](https://github.com/mdomke/schwifty/tree/" +
        manifest.Revision + "/schwifty/bank_registry).\n";

    internal static string GenerateIbanSpecificationManifest(ImportedRegistries data, InputManifest manifest) =>
        "# IBAN specification snapshot\n\n" +
        "| Metadata | Value |\n| --- | --- |\n" +
        $"| Upstream revision | `{manifest.Revision}` |\n" +
        $"| Snapshot date | {manifest.SnapshotDate} |\n" +
        $"| Input manifest SHA-256 | `{Hash(Serialize(manifest))}` |\n" +
        $"| Countries and territories | {data.Specifications.Length} |\n" +
        $"| Aspirational specifications | {data.Specifications.Count(specification => specification.Aspirational)} |\n\n" +
        "Source: [schwifty IBAN registry](https://github.com/mdomke/schwifty/tree/" +
        manifest.Revision + "/schwifty/iban_registry).\n";

    internal static SortedDictionary<string, string> Generate(ImportedRegistries data, InputManifest manifest)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        const string header = "// <auto-generated />\n#nullable enable\nnamespace SchwiftyNET.Data;\n\ninternal static partial class ReferenceRegistryData\n{\n";
        static string Literal(string? value) => JsonSerializer.Serialize(value);
        static string Flag(bool value) => value ? "true" : "false";
        var bankExpressions = data.Banks.Select(bank =>
            $"new Bank({Literal(bank.CountryCode.Value)}, {Literal(bank.BankCode)}, {Literal(bank.Bic)}, " +
            $"{Literal(bank.Name)}, {Literal(bank.ShortName)}, {Flag(bank.Primary)}, {Literal(bank.ChecksumAlgorithm)}, " +
            $"BankStatus.{bank.Status}, {Literal(bank.SuccessorBankCode)}, {Literal(bank.LegacyName)}, {Literal(bank.LegacyBic)})").ToArray();
        var specExpressions = data.Specifications.Select(spec =>
        {
            var positions = "new System.Collections.Generic.Dictionary<BbanComponent, ComponentRange> { " +
                string.Join(", ", spec.Positions.OrderBy(pair => pair.Key).Select(pair =>
                    $"[BbanComponent.{pair.Key}] = new({pair.Value.Start}, {pair.Value.End})")) + " }";
            var lookup = "[" + string.Join(", ", spec.BicLookupComponents.Select(component => $"BbanComponent.{component}")) + "]";
            var defaults = "new System.Collections.Generic.Dictionary<string, string> { " +
                string.Join(", ", spec.Defaults.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair =>
                    $"[{Literal(pair.Key)}] = {Literal(pair.Value)}")) + " }";
            return $"new IbanSpecification({Literal(spec.CountryCode.Value)}, {Literal(spec.BbanFormat)}, {spec.BbanLength}, " +
                $"{Literal(spec.IbanFormat)}, {spec.IbanLength}, {Flag(spec.InSepaZone)}, {positions}, {lookup}, {defaults}, {Flag(spec.Aspirational)})";
        }).ToArray();
        var sepaExpressions = data.SepaEntries.Select(entry =>
            $"new SepaRegistryEntry({Literal(entry.Bic)}, [{string.Join(", ", entry.Schemes.Order().Select(scheme => $"SepaScheme.{scheme}"))}])");
        EmitBanks();
        EmitSpecifications();
        Emit("SepaRegistryEntry", "SepaEntries", sepaExpressions);
        files.Add("ReferenceRegistryData.Metadata.cs", header +
            $"    internal const string Revision = {Literal(manifest.Revision)};\n" +
            $"    internal const string SnapshotDate = {Literal(manifest.SnapshotDate)};\n" +
            $"    internal const string ManifestSha256 = {Literal(Hash(Serialize(manifest)))};\n}}\n");
        return files;

        void EmitSpecifications()
        {
            Require(data.Specifications.Length > 0, "Cannot generate an empty Specifications registry.");
            var factory = new StringBuilder(header).Append("    internal static IbanSpecification[] CreateSpecifications() =>\n    [\n");
            for (var index = 0; index < data.Specifications.Length; index++)
            {
                var country = data.Specifications[index].CountryCode.Value;
                factory.Append($"        Specification{country}(),\n");
                files.Add($"ReferenceRegistryData.Specifications.{country}.cs", header +
                    $"    private static IbanSpecification Specification{country}() =>\n        {specExpressions[index]};\n}}\n");
            }

            files.Add("ReferenceRegistryData.Specifications.cs", factory.Append("    ];\n}\n").ToString());
        }

        void EmitBanks()
        {
            Require(data.Banks.Length > 0, "Cannot generate an empty Banks registry.");
            var factory = new StringBuilder(header).Append("    internal static Bank[] CreateBanks()\n    {\n");
            var countries = data.Banks.Select((bank, index) => (Country: bank.CountryCode.Value, Index: index))
                .GroupBy(bank => bank.Country, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal);
            foreach (var group in countries)
            {
                var country = group.Key;
                factory.Append($"        var banks{country} = Banks{country}();\n");
                files.Add($"ReferenceRegistryData.Banks.{country}.cs", header +
                    $"    private static Bank[] Banks{country}() =>\n    [\n" +
                    string.Join("", group.Select(bank => $"        {bankExpressions[bank.Index]},\n")) +
                    "    ];\n}\n");
            }

            factory.Append("        return\n        [\n");
            var countryOffsets = new Dictionary<string, int>(StringComparer.Ordinal);
            var start = 0;
            while (start < data.Banks.Length)
            {
                var country = data.Banks[start].CountryCode.Value;
                var end = start + 1;
                while (end < data.Banks.Length &&
                    data.Banks[end].CountryCode.Value == country)
                {
                    end++;
                }

                var offset = countryOffsets.GetValueOrDefault(country);
                var count = end - start;
                countryOffsets[country] = offset + count;
                factory.Append($"            .. banks{country}.AsSpan({offset}, {count}),\n");
                start = end;
            }

            files.Add("ReferenceRegistryData.Banks.cs", factory.Append("        ];\n    }\n}\n").ToString());
        }

        void Emit(string type, string name, IEnumerable<string> expressions)
        {
            var chunks = expressions.Chunk(128).ToArray();
            Require(chunks.Length > 0, $"Cannot generate an empty {name} registry.");
            var factory = new StringBuilder(header).Append($"    internal static {type}[] Create{name}() =>\n    [\n");
            for (var index = 0; index < chunks.Length; index++)
            {
                factory.Append($"        .. {name}{index:D4}(),\n");
                files.Add($"ReferenceRegistryData.{name}.{index:D4}.cs", header +
                    $"    private static {type}[] {name}{index:D4}() =>\n    [\n" +
                    string.Join("", chunks[index].Select(expression => $"        {expression},\n")) + "    ];\n}\n");
            }

            files.Add($"ReferenceRegistryData.{name}.cs", factory.Append("    ];\n}\n").ToString());
        }
    }

    internal static JsonNode Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        CheckDuplicates(document.RootElement);
        return JsonNode.Parse(json) ?? throw new InvalidDataException("Null JSON document.");
    }

    internal static T ReadDocument<T>(string path) =>
        Parse(File.ReadAllText(path, Encoding.UTF8)).Deserialize<T>(JsonOptions)
        ?? throw new InvalidDataException($"Null document: {path}");

    private static void CheckDuplicates(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                Require(names.Add(property.Name), $"Duplicate JSON property: {property.Name}");
                CheckDuplicates(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                CheckDuplicates(item);
            }
        }
    }

    private static void Merge(JsonObject target, JsonObject chunk)
    {
        foreach (var pair in chunk)
        {
            if (target[pair.Key] is JsonObject left && pair.Value is JsonObject right)
            {
                Merge(left, right);
            }
            else
            {
                target[pair.Key] = pair.Value?.DeepClone();
            }
        }
    }

    private static string Canonical(JsonNode node)
    {
        JsonNode? Sort(JsonNode? value) => value switch
        {
            JsonObject obj => new JsonObject(obj.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => KeyValuePair.Create(pair.Key, Sort(pair.Value)))),
            JsonArray array => new JsonArray(array.Select(Sort).ToArray()),
            _ => value?.DeepClone()
        };
        return Sort(node)!.ToJsonString();
    }

    private static void Add(SortedDictionary<string, List<string>> records, string key, string value)
    {
        if (!records.TryGetValue(key, out var values))
        {
            records.Add(key, values = []);
        }

        values.Add(value);
    }

    private static void Fields(JsonObject data, string[] allowed, bool allowDefaults = false)
    {
        foreach (var key in data.Select(pair => pair.Key))
        {
            Require(allowed.Contains(key, StringComparer.Ordinal) ||
                (allowDefaults && key.StartsWith("default_", StringComparison.Ordinal) &&
                 Components.ContainsKey(key["default_".Length..])), $"Unknown registry field: {key}");
        }
    }

    private static string CanonicalBic(string value)
    {
        Require(Bic.TryParse(value, out var bic) && bic is not null &&
            bic.Value == value, $"Invalid or non-normalized registry BIC: {value}");
        return bic!.CanonicalValue;
    }

    private static SepaScheme Scheme(string value) => value switch
    {
        "SCT" => SepaScheme.CreditTransfer,
        "COR" => SepaScheme.CoreDirectDebit,
        "B2B" => SepaScheme.BusinessToBusinessDirectDebit,
        "SCC" => SepaScheme.CardClearing,
        _ => throw new InvalidDataException($"Unknown SEPA scheme: {value}")
    };

    private static void Country(string value) =>
        Require(Regex.IsMatch(value, @"\A[A-Z]{2}\z"), $"Invalid registry country: {value}");

    private static JsonObject Object(JsonNode? value) =>
        value as JsonObject ?? throw new InvalidDataException("Expected a JSON object.");

    private static JsonArray Array(JsonNode? value) =>
        value as JsonArray ?? throw new InvalidDataException("Expected a JSON array.");

    private static string Text(JsonNode? value) =>
        value is JsonValue scalar && scalar.TryGetValue<string>(out var text) ? text :
            throw new InvalidDataException("Expected a JSON string.");

    private static string? OptionalText(JsonObject data, string key, bool required = false)
    {
        Require(!required || data.ContainsKey(key), $"Missing required bank field: {key}");
        return data[key] is null ? null : Text(data[key]);
    }

    private static int Integer(JsonNode? value) =>
        value is JsonValue scalar && scalar.TryGetValue<int>(out var number) ? number :
            throw new InvalidDataException("Expected a JSON integer.");

    private static bool Boolean(JsonObject data, string key) =>
        !data.ContainsKey(key) ? false :
        data[key] is JsonValue scalar && scalar.TryGetValue<bool>(out var flag) ? flag :
            throw new InvalidDataException($"Expected a JSON boolean: {key}");

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidDataException(message);
        }
    }
}
