#if REGISTRY_REVIEW
using System.Reflection;
using SchwiftyNET.Data;
using SchwiftyNET.Development;
using Xunit;

namespace SchwiftyNET.Tests;

public sealed class RegistryGeneratedDataTests
{
    /// <summary>Checks compiled review sources against every imported record and field on the current target.</summary>
    [Fact]
    public void CompiledReviewDataPreservesEveryImportedRecordFieldAndLookup()
    {
        var metadata = typeof(RegistryGeneratedDataTests).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .ToDictionary(attribute => attribute.Key, attribute => attribute.Value!);
        var directory = metadata["RegistryReviewDirectory"];
        var manifest = RegistryImport.ReadDocument<InputManifest>(Path.Combine(directory, "manifest.json"));
        var imported = RegistryImport.Read(metadata["RegistryReferenceDirectory"], manifest);
        Assert.Equal(ReferenceRegistryData.Revision, manifest.Revision);
        Assert.Equal(ReferenceRegistryData.SnapshotDate, manifest.SnapshotDate);
        Assert.Equal(ReferenceRegistryData.ManifestSha256, RegistryImport.Hash(RegistryImport.Serialize(manifest)));

        var banks = ReferenceRegistryData.CreateBanks();
        Assert.Equal(imported.Banks, banks);
        Assert.Equal(imported.Banks, BankRegistry.Default.Banks);
        var registry = new BankRegistry(banks);
        foreach (var group in imported.Banks.GroupBy(bank => bank.CountryCode.Value))
        {
            Assert.Equal(group, registry.GetBanksByCountry(group.Key));
            foreach (var codes in group.Where(bank => bank.BankCode.Length > 0).GroupBy(bank => bank.BankCode))
            {
                Assert.Equal(codes, registry.GetBanksByCode(group.Key, codes.Key));
            }
        }

        var specifications = ReferenceRegistryData.CreateSpecifications();
        Assert.Equal(imported.Specifications.Length, specifications.Length);
        var specificationRegistry = new IbanSpecificationRegistry(specifications);
        foreach (var expected in imported.Specifications)
        {
            var actual = Assert.IsType<IbanSpecification>(specificationRegistry.GetSpecification(expected.CountryCode.Value));
            Assert.Equal(expected.BbanFormat, actual.BbanFormat);
            Assert.Equal(expected.BbanLength, actual.BbanLength);
            Assert.Equal(expected.IbanFormat, actual.IbanFormat);
            Assert.Equal(expected.IbanLength, actual.IbanLength);
            Assert.Equal(expected.InSepaZone, actual.InSepaZone);
            Assert.Equal(expected.Aspirational, actual.Aspirational);
            Assert.Equal(expected.Positions.OrderBy(pair => pair.Key), actual.Positions.OrderBy(pair => pair.Key));
            Assert.Equal(expected.BicLookupComponents, actual.BicLookupComponents);
            Assert.Equal(expected.Defaults.OrderBy(pair => pair.Key), actual.Defaults.OrderBy(pair => pair.Key));
        }

        var sepa = ReferenceRegistryData.CreateSepaEntries();
        Assert.Equal(imported.SepaEntries.Length, sepa.Length);
        var sepaRegistry = new SepaRegistry(sepa);
        foreach (var expected in imported.SepaEntries)
        {
            var actual = sepaRegistry.GetSchemes(expected.Bic);
            Assert.NotNull(actual);
            Assert.True(expected.Schemes.SetEquals(actual), expected.Bic);
        }
    }
}
#endif
