using SchwiftyNET.Extensions;

namespace SchwiftyNET.Tools;

internal static class BbanConstruction
{
    // Mirrors schwifty's from_components: only the country's default algorithm computes separate check digits;
    // all other digits, including embedded check digits, are kept as given and nothing is verified.
    internal static Bban CreateAsGiven(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components)
    {
        var body = Build(specification, components, true, true);
        var country = specification.CountryCode.Value;
        if (NationalChecksum.GetAlgorithms(country).Contains("default", StringComparer.Ordinal) &&
            specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0)
        {
            var values = Enum.GetValues<BbanComponent>().ToDictionary(component => component,
                component => specification.Positions.TryGetValue(component, out var range)
                    ? new string(body, range.Start, range.Length) : "");
            Write(body, checksum, NationalChecksum.Calculate(country, values));
        }
        return Bban.Parse(country, new string(body), specification);
    }

    internal static Bban Create(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components,
        BankRegistry bankRegistry)
    {
        ArgumentNullException.ThrowIfNull(bankRegistry);
        var body = Build(specification, components, true);
        var bban = Complete(specification, body, bankRegistry, true, false, out var status);
        return status switch
        {
            NationalChecksumStatus.Valid or NationalChecksumStatus.NotApplicable => bban,
            NationalChecksumStatus.UnknownBank => throw new KeyNotFoundException("No German bank was found to select a national checksum method."),
            _ => throw new NotSupportedException("The constructed BBAN's national checksum method is not registered.")
        };
    }

    internal static Bban CreateForGeneration(IbanSpecification specification,
        IReadOnlyDictionary<BbanComponent, string> components, BankRegistry bankRegistry,
        bool repairEmbedded, out NationalChecksumStatus status) =>
        Complete(specification, Build(specification, components, true, true), bankRegistry, repairEmbedded, true, out status);

    private static Bban Complete(IbanSpecification specification, char[] body, BankRegistry bankRegistry,
        bool repairEmbedded, bool allowUnavailable, out NationalChecksumStatus status)
    {
        var country = specification.CountryCode.Value;
        var bank = bankRegistry.FindBank(country, GetBankLookupKey(specification, new string(body)));
        var method = NationalChecksum.NormalizeMethod(bank?.ChecksumAlgorithm ?? "default");
        var algorithms = NationalChecksum.GetAlgorithms(country);
        if (!allowUnavailable && country == "DE" && bank is null)
        {
            throw new KeyNotFoundException("No German bank was found to select a national checksum method.");
        }
        if (!allowUnavailable && !algorithms.Contains(method, StringComparer.Ordinal) &&
            (method != "default" || algorithms.Count != 0 ||
             (specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var field) && field.Length > 0)))
        {
            throw new NotSupportedException($"National checksum method {country}:{method} is not registered.");
        }
        var values = Enum.GetValues<BbanComponent>().ToDictionary(component => component,
            component => specification.Positions.TryGetValue(component, out var range)
                ? new string(body, range.Start, range.Length) : "");
        if (algorithms.Contains(method, StringComparer.Ordinal))
        {
            IReadOnlyDictionary<BbanComponent, string> solution = values;
            if (repairEmbedded)
            {
                if (!NationalChecksum.TrySolve(country, values, out var repaired, method))
                {
                    throw new BbanFormatException($"The component body has no solution for national checksum method {country}:{method}.");
                }
                solution = repaired;
            }
            foreach (var (component, value) in solution)
            {
                if (component != BbanComponent.NationalChecksumDigits &&
                    specification.Positions.TryGetValue(component, out var range))
                {
                    Write(body, range, value);
                }
            }
            if (specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var checksum) && checksum.Length > 0)
            {
                Write(body, checksum, NationalChecksum.Calculate(country, solution, method));
            }
        }
        else if (allowUnavailable && algorithms.Contains("default", StringComparer.Ordinal) &&
            specification.Positions.TryGetValue(BbanComponent.NationalChecksumDigits, out var defaultChecksum) && defaultChecksum.Length > 0)
        {
            Write(body, defaultChecksum, NationalChecksum.Calculate(country, values));
        }
        var bban = Bban.Parse(country, new string(body), specification);
        status = NationalChecksum.Validate(bban, specification, bankRegistry);
        if (status == NationalChecksumStatus.Invalid)
        {
            throw new BbanFormatException("The constructed BBAN's national checksum is invalid.");
        }
        return bban;
    }

    internal static string GetBankLookupKey(IbanSpecification specification, string body)
    {
        var components = specification.BicLookupComponents.Count == 0
            ? [BbanComponent.BankCode] : specification.BicLookupComponents;
        return string.Concat(components.Select(component =>
            specification.Positions.TryGetValue(component, out var range) ? body.Substring(range.Start, range.Length) : ""));
    }

    private static char[] Build(IbanSpecification specification, IReadOnlyDictionary<BbanComponent, string> components,
        bool checksumAware, bool preserveChecksum = false)
    {
        ArgumentNullException.ThrowIfNull(specification);
        ArgumentNullException.ThrowIfNull(components);
        var occupied = new bool[specification.BbanLength];
        var hasPosition = false;
        foreach (var (component, range) in specification.Positions)
        {
            hasPosition |= range.Length > 0;
            if (checksumAware && component == BbanComponent.NationalChecksumDigits)
            {
                continue;
            }
            for (var index = range.Start; index < range.End; index++)
            {
                if (occupied[index])
                {
                    throw new NotSupportedException("BBAN construction does not support overlapping body component positions.");
                }
                occupied[index] = true;
            }
        }
        if (!hasPosition)
        {
            throw new NotSupportedException("BBAN construction requires component positions.");
        }
        var values = new Dictionary<BbanComponent, string>();
        foreach (var (component, value) in components)
        {
            if (!Enum.IsDefined(component))
            {
                throw new ArgumentOutOfRangeException(nameof(components), "An unknown component was supplied.");
            }
            if (value is null)
            {
                throw new ArgumentException("Component values cannot be null.", nameof(components));
            }
            var normalized = value.NormalizeCode();
            if (checksumAware && normalized.Length > 0 && !normalized.AsSpan().IsAsciiAlphaNumeric())
            {
                throw new ArgumentException($"Component {component} must contain only ASCII letters and digits.", nameof(components));
            }
            if (!specification.Positions.TryGetValue(component, out var range) || range.Length == 0)
            {
                if (normalized.Length != 0)
                {
                    throw new ArgumentException("A supplied component has no position in the specification.", nameof(components));
                }
                continue;
            }
            values.Add(component, normalized);
        }
        if (specification.Positions.TryGetValue(BbanComponent.BankCode, out var bankRange)
            && specification.Positions.TryGetValue(BbanComponent.BranchCode, out var branchRange)
            && branchRange.Length > 0
            && values.TryGetValue(BbanComponent.BankCode, out var bankCode)
            && (!values.TryGetValue(BbanComponent.BranchCode, out var branchCode) || branchCode.Length == 0)
            && bankCode.Length == bankRange.Length + branchRange.Length)
        {
            values[BbanComponent.BankCode] = bankCode[..bankRange.Length];
            values[BbanComponent.BranchCode] = bankCode[bankRange.Length..];
        }
        if (checksumAware)
        {
            foreach (var (component, range) in specification.Positions)
            {
                if (range.Length > 0 && (!values.TryGetValue(component, out var value) || value.Length == 0) &&
                    specification.Defaults.TryGetValue(DefaultKey(component), out var defaultValue))
                {
                    values[component] = defaultValue.NormalizeCode();
                }
            }
        }
        var body = new string('0', specification.BbanLength).ToCharArray();
        foreach (var (component, value) in values)
        {
            var range = specification.Positions[component];
            if (value.Length > range.Length)
            {
                throw new ArgumentException($"Component {component} exceeds its maximum length of {range.Length}.", nameof(components));
            }
            if (!checksumAware || component != BbanComponent.NationalChecksumDigits)
            {
                value.AsSpan().CopyTo(body.AsSpan(range.End - value.Length));
            }
        }
        if (preserveChecksum && values.TryGetValue(BbanComponent.NationalChecksumDigits, out var digits))
        {
            var range = specification.Positions[BbanComponent.NationalChecksumDigits];
            digits.AsSpan().CopyTo(body.AsSpan(range.End - digits.Length));
        }
        return body;
    }

    private static void Write(char[] body, ComponentRange range, string value)
    {
        if (value.Length != range.Length)
        {
            throw new BbanFormatException("The national checksum method produced a component with an incompatible length.");
        }
        value.AsSpan().CopyTo(body.AsSpan(range.Start, range.Length));
    }

    internal static string DefaultKey(BbanComponent component) => component switch
    {
        BbanComponent.AccountId => "default_account_id",
        BbanComponent.AccountType => "default_account_type",
        BbanComponent.AccountCode => "default_account_code",
        BbanComponent.AccountHolderId => "default_account_holder_id",
        BbanComponent.CurrencyCode => "default_currency_code",
        BbanComponent.BankCode => "default_bank_code",
        BbanComponent.BranchCode => "default_branch_code",
        BbanComponent.NationalChecksumDigits => "default_national_checksum_digits",
        _ => throw new ArgumentOutOfRangeException(nameof(component))
    };
}
