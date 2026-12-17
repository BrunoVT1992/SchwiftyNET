using SchwiftyNET.Extensions;

namespace SchwiftyNET.Tools;

internal static class BbanGeneration
{
    internal static IbanSpecification ChooseSpecification(Random random, IbanSpecificationRegistry specifications,
        BankRegistry bankRegistry, int maxAttempts)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(specifications);
        ArgumentNullException.ThrowIfNull(bankRegistry);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAttempts);
        if (bankRegistry.Countries.Count == 0)
        {
            throw new KeyNotFoundException("No bank-registry countries are available for random selection.");
        }
        var country = bankRegistry.Countries[random.Next(bankRegistry.Countries.Count)];
        return specifications.GetSpecification(country.Value)
            ?? throw new KeyNotFoundException("No IBAN specification is available for the selected country.");
    }

    internal static Bban Create(IbanSpecification specification, Random random, BankRegistry bankRegistry,
        out NationalChecksumStatus status, IReadOnlyDictionary<BbanComponent, string>? components, bool useRegistry, int maxAttempts)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(bankRegistry);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxAttempts);
        var constraints = NormalizeConstraints(specification, components);
        var country = specification.CountryCode.Value;
        if (!specification.HasPositions && NationalChecksum.GetAlgorithms(country).Count > 0)
        {
            throw new NotSupportedException("National-checksum generation requires component positions for this country.");
        }
        var lookup = specification.BicLookupComponents.Count == 0
            ? [BbanComponent.BankCode] : specification.BicLookupComponents;
        Bank? bank = null;
        if (lookup.All(constraints.ContainsKey))
        {
            bank = bankRegistry.FindBank(country, string.Concat(lookup.Select(component => constraints[component])));
        }
        else if (useRegistry && specification.HasPositions)
        {
            var active = bankRegistry.GetBanksByCountry(country).Where(record => record.Status == BankStatus.Active).ToArray();
            if (active.Length > 0)
            {
                bank = active[random.Next(active.Length)];
            }
        }
        BbanFormatException? lastFailure = null;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var raw = specification.GenerateBban(random);
            if (!specification.HasPositions)
            {
                var unpositioned = Bban.Parse(country, raw, specification);
                status = NationalChecksum.Validate(unpositioned, specification, bankRegistry);
                return unpositioned;
            }
            var values = specification.Positions.ToDictionary(pair => pair.Key,
                pair => raw.Substring(pair.Value.Start, pair.Value.Length));
            foreach (var (component, range) in specification.Positions)
            {
                if (!constraints.ContainsKey(component) &&
                    specification.Defaults.TryGetValue(BbanConstruction.DefaultKey(component), out var defaultValue))
                {
                    var normalized = defaultValue.NormalizeCode();
                    if (normalized.Length > range.Length)
                    {
                        throw new ArgumentException($"Default component {component} exceeds its maximum length.");
                    }
                    values[component] = normalized.PadLeft(range.Length, '0');
                }
            }
            ApplyBank(specification, lookup, bank, values, constraints);
            foreach (var (component, value) in constraints)
            {
                values[component] = value;
            }
            var key = string.Concat(lookup.Select(component => values.GetValueOrDefault(component, "")));
            var selected = bankRegistry.FindBank(country, key);
            var method = NationalChecksum.NormalizeMethod(selected?.ChecksumAlgorithm ?? "default");
            var repair = !NationalChecksum.AcceptedComponents(country, method).Any(constraints.ContainsKey);
            try
            {
                return BbanConstruction.CreateForGeneration(specification, values, bankRegistry, repair, out status);
            }
            catch (BbanFormatException exception)
            {
                lastFailure = exception;
            }
        }
        throw new BbanGenerationException(maxAttempts, lastFailure!);
    }

    private static Dictionary<BbanComponent, string> NormalizeConstraints(IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string>? components)
    {
        var values = new Dictionary<BbanComponent, string>();
        foreach (var (component, value) in components ?? new Dictionary<BbanComponent, string>())
        {
            if (!Enum.IsDefined(component))
            {
                throw new ArgumentOutOfRangeException(nameof(components), "An unknown component was supplied.");
            }
            if (value is null)
            {
                throw new ArgumentException("Component constraints cannot be null.", nameof(components));
            }
            var normalized = value.NormalizeCode();
            if (normalized.Length == 0)
            {
                continue;
            }
            if (!normalized.AsSpan().IsAsciiAlphaNumeric())
            {
                throw new ArgumentException($"Component {component} must contain only ASCII letters and digits.", nameof(components));
            }
            if (!specification.Positions.TryGetValue(component, out var range) || range.Length == 0)
            {
                throw new NotSupportedException($"The specification has no position for constraint {component}.");
            }
            values.Add(component, normalized);
        }
        if (specification.Positions.TryGetValue(BbanComponent.BankCode, out var bankRange) &&
            specification.Positions.TryGetValue(BbanComponent.BranchCode, out var branchRange) && branchRange.Length > 0 &&
            values.TryGetValue(BbanComponent.BankCode, out var combined) && combined.Length == bankRange.Length + branchRange.Length)
        {
            values[BbanComponent.BankCode] = combined[..bankRange.Length];
            if (!values.ContainsKey(BbanComponent.BranchCode))
            {
                values[BbanComponent.BranchCode] = combined[bankRange.Length..];
            }
        }
        foreach (var component in values.Keys.ToArray())
        {
            var range = specification.Positions[component];
            if (values[component].Length > range.Length)
            {
                throw new ArgumentException($"Component {component} exceeds its maximum length of {range.Length}.", nameof(components));
            }
            values[component] = values[component].PadLeft(range.Length, '0');
        }
        return values;
    }

    private static void ApplyBank(IbanSpecification specification, IReadOnlyList<BbanComponent> lookup, Bank? bank,
        Dictionary<BbanComponent, string> values, Dictionary<BbanComponent, string> constraints)
    {
        if (bank is null)
        {
            return;
        }
        var code = bank.BankCode.NormalizeCode();
        var total = lookup.Sum(component => specification.Positions.TryGetValue(component, out var range) ? range.Length : 0);
        if (code.Length > total)
        {
            throw new NotSupportedException("The selected bank code does not fit the specification's lookup components.");
        }
        code = code.PadLeft(total, '0');
        var offset = 0;
        foreach (var component in lookup)
        {
            if (!specification.Positions.TryGetValue(component, out var range))
            {
                continue;
            }
            if (!constraints.ContainsKey(component))
            {
                values[component] = code.Substring(offset, range.Length);
            }
            offset += range.Length;
        }
    }
}
