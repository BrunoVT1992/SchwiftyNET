#!/usr/bin/env dotnet
#:property TargetFramework=net11.0
#:property TargetFrameworks=
#:property PublishAot=false
#:project ..\SchwiftyNET\SchwiftyNET.csproj
#:include RegistryImport.cs

using System.Text;
using SchwiftyNET.Development;

try
{
    if (args is ["install-banks" or "rewrite-bank-layout", var bankSource, var bankManifest])
    {
        var manifest = RegistryImport.ReadDocument<InputManifest>(bankManifest);
        var data = RegistryImport.Read(bankSource, manifest);
        Warn(data);
        var generated = RegistryImport.Generate(data, manifest);
        var output = Path.GetFullPath(Path.Combine("SchwiftyNET", "Data", "Banks"));
        var rewrite = args[0] == "rewrite-bank-layout";
        var bankFiles = generated.Where(pair =>
            pair.Key.StartsWith("ReferenceRegistryData.Banks", StringComparison.Ordinal)).ToArray();
        if (rewrite)
        {
            if (!Directory.Exists(output) ||
                RegistryImport.Hash(RegistryImport.Serialize(SchwiftyNET.BankRegistry.Default.Banks.ToArray())) !=
                RegistryImport.Hash(RegistryImport.Serialize(data.Banks)))
            {
                throw new InvalidDataException("Layout-only regeneration requires an existing, identical compiled bank snapshot.");
            }

            var expected = bankFiles.Select(pair => pair.Key.Replace("ReferenceRegistryData", "BankRegistryData"))
                .Append("README.md").Order(StringComparer.Ordinal);
            if (!Directory.GetFiles(output).Select(Path.GetFileName).Order(StringComparer.Ordinal).SequenceEqual(expected) ||
                Directory.GetDirectories(output).Length > 0)
            {
                throw new InvalidDataException("Unexpected bank output inventory; layout-only regeneration will not overwrite it.");
            }

            if (!generated.SequenceEqual(RegistryImport.Generate(data, manifest)))
            {
                throw new InvalidDataException("Bank generation is not deterministic.");
            }
        }
        else if (Directory.Exists(output) || File.Exists(output))
        {
            throw new IOException("Bank output already exists. Review a generated update before replacing shipping data.");
        }

        Directory.CreateDirectory(output);
        foreach (var pair in bankFiles)
        {
            File.WriteAllText(Path.Combine(output, pair.Key.Replace("ReferenceRegistryData", "BankRegistryData")),
                pair.Value.Replace("ReferenceRegistryData", "BankRegistryData"), new UTF8Encoding(false));
        }

        File.WriteAllText(Path.Combine(output, "README.md"), RegistryImport.GenerateBankReadme(data, manifest),
            new UTF8Encoding(false));
        Console.WriteLine($"Installed {data.Banks.Length} compiled bank records for {data.Banks.Select(bank => bank.CountryCode.Value).Distinct().Count()} countries.");
        Console.WriteLine($"Bank snapshot SHA-256: {RegistryImport.Hash(RegistryImport.Serialize(data.Banks))}");
        Console.WriteLine("No redistribution rights are asserted by this command. No package was published.");
        return 0;
    }

    if (args is ["compare-swift", var comparisonSource, var comparisonManifest, var txt, var reportPath])
    {
        var comparison = RegistryImport.CompareSwift(comparisonSource,
            RegistryImport.ReadDocument<InputManifest>(comparisonManifest), txt);
        using var output = new StreamWriter(new FileStream(reportPath, FileMode.CreateNew), new UTF8Encoding(false));
        output.Write(RegistryImport.Serialize(comparison));
        Console.WriteLine($"SWIFT TXT: {comparison.MainCountries} main countries, {comparison.TerritoryAliases} aliases, {comparison.Changes.Length} differences from pinned generated.json. No inputs were modified.");
        return 0;
    }

    if (args is ["capture", var source, var revision, var date, var manifestPath])
    {
        var manifest = RegistryImport.Capture(source, revision, date);
        var data = RegistryImport.Read(source, manifest);
        Warn(data);
        using var output = new StreamWriter(new FileStream(manifestPath, FileMode.CreateNew), new UTF8Encoding(false));
        output.Write(RegistryImport.Serialize(manifest));
        Console.WriteLine(RegistryImport.Serialize(RegistryImport.Compare(null, data).Counts));
        Console.WriteLine("Captured local hashes only. Independently verify the manifest against upstream before generation.");
        return 0;
    }

    if (args.Length is >= 4 and <= 6 && args[0] == "generate")
    {
        var generationSource = args[1];
        var manifest = RegistryImport.ReadDocument<InputManifest>(args[2]);
        var output = Path.GetFullPath(args[3]);
        var reviewRoot = Path.GetFullPath(Path.Combine("artifacts", "registry-review")) + Path.DirectorySeparatorChar;
        if (!output.StartsWith(reviewRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Output must be a new directory under artifacts\\registry-review. Distribution rights remain a separate gate.");
        }

        if (Directory.Exists(output) || File.Exists(output))
        {
            throw new IOException("Output already exists. Use a new directory; existing review artifacts are never overwritten.");
        }

        var data = RegistryImport.Read(generationSource, manifest);
        Warn(data);
        var baseline = args.Length >= 5 ? RegistryImport.ReadDocument<RegistrySnapshot>(args[4]) : null;
        var approval = args.Length == 6 ? RegistryImport.ReadDocument<RemovalApproval>(args[5]) : null;
        var report = RegistryImport.Compare(baseline, data);
        var sources = RegistryImport.Generate(data, manifest);
        Directory.CreateDirectory(output);
        File.WriteAllText(Path.Combine(output, "report.json"), RegistryImport.Serialize(report), new UTF8Encoding(false));
        RegistryImport.ValidateApproval(report, approval);
        foreach (var pair in sources)
        {
            File.WriteAllText(Path.Combine(output, pair.Key), pair.Value, new UTF8Encoding(false));
        }

        File.WriteAllText(Path.Combine(output, "snapshot.json"), RegistryImport.Serialize(data.Snapshot), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(output, "manifest.json"), RegistryImport.Serialize(manifest), new UTF8Encoding(false));
        if (approval is not null)
        {
            File.WriteAllText(Path.Combine(output, "removal-approval.json"), RegistryImport.Serialize(approval), new UTF8Encoding(false));
        }

        Console.WriteLine($"Generated {sources.Count} C# review files. No runtime library data was changed.");
        return 0;
    }

    Console.Error.WriteLine("Usage:\n  dotnet run --file tools\\UpdateRegistries.cs -- capture <source> <full-sha> <yyyy-MM-dd> <new-manifest.json>\n  dotnet run --file tools\\UpdateRegistries.cs -- compare-swift <source> <reviewed-manifest.json> <swift.txt> <new-report.json>\n  dotnet run --file tools\\UpdateRegistries.cs -- generate <source> <reviewed-manifest.json> <artifacts\\registry-review\\new-directory> [baseline-snapshot.json] [removal-approval.json]\n  dotnet run --file tools\\UpdateRegistries.cs -- install-banks <source> <reviewed-manifest.json>\n  dotnet run --file tools\\UpdateRegistries.cs -- rewrite-bank-layout <source> <reviewed-manifest.json>");
    return 2;
}
catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or System.Text.Json.JsonException or InvalidOperationException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

static void Warn(ImportedRegistries data)
{
    foreach (var diagnostic in data.Diagnostics)
    {
        Console.Error.WriteLine($"WARNING {diagnostic.Key}: {diagnostic.Message}");
    }
}
