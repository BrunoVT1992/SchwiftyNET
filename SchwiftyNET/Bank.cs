using SchwiftyNET.Tools;

namespace SchwiftyNET;

public sealed record Bank
{
    public Bank(
        string countryCode,
        string bankCode,
        string? bic,
        string name,
        string? shortName = null,
        bool primary = false,
        string checksumAlgorithm = "default",
        BankStatus status = BankStatus.Active,
        string? successorBankCode = null,
        string? legacyName = null,
        string? legacyBic = null)
    {
        ArgumentNullException.ThrowIfNull(countryCode);
        ArgumentNullException.ThrowIfNull(bankCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(checksumAlgorithm);
        if (!CodeNormalization.IsCountryCode(countryCode.AsSpan()))
        {
            throw new ArgumentException("Country code must contain exactly two ASCII letters.", nameof(countryCode));
        }

        if (!Enum.IsDefined(status))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        CountryCode = CodeNormalization.Normalize(countryCode);
        BankCode = bankCode;
        Bic = bic;
        Name = name;
        ShortName = shortName;
        Primary = primary;
        ChecksumAlgorithm = checksumAlgorithm;
        Status = status;
        SuccessorBankCode = successorBankCode;
        LegacyName = legacyName;
        LegacyBic = legacyBic;
    }

    public string CountryCode { get; }

    public string BankCode { get; }

    public string? Bic { get; }

    public string Name { get; }

    public string? ShortName { get; }

    public bool Primary { get; }

    public string ChecksumAlgorithm { get; }

    public BankStatus Status { get; }

    public string? SuccessorBankCode { get; }

    public string? LegacyName { get; }

    public string? LegacyBic { get; }
}
