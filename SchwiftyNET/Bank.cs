using SchwiftyNET.Tools;

namespace SchwiftyNET;

/// <summary>Describes a bank record supplied to a registry.</summary>
public sealed record Bank
{
    /// <summary>Creates a bank record with its identifying, status, and optional historical metadata.</summary>
    /// <param name="countryCode">The bank record's two-letter country code.</param>
    /// <param name="bankCode">The domestic bank code, including any leading zeros.</param>
    /// <param name="bic">The bank's BIC, if known.</param>
    /// <param name="name">The bank's full name.</param>
    /// <param name="shortName">The bank's short name, if supplied.</param>
    /// <param name="primary">Whether this is a primary bank record.</param>
    /// <param name="checksumAlgorithm">The identifier of the national checksum algorithm.</param>
    /// <param name="status">The record's operational status.</param>
    /// <param name="successorBankCode">The successor's domestic bank code, if supplied.</param>
    /// <param name="legacyName">The bank's former name, if supplied.</param>
    /// <param name="legacyBic">The bank's former BIC, if supplied.</param>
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

    /// <summary>Gets the normalized country code associated with the bank record.</summary>
    public string CountryCode { get; }

    /// <summary>Gets the domestic bank lookup code, preserving its original characters and leading zeros.</summary>
    public string BankCode { get; }

    /// <summary>Gets the BIC, or null when none was supplied.</summary>
    public string? Bic { get; }

    /// <summary>Gets the bank's full name.</summary>
    public string Name { get; }

    /// <summary>Gets the bank's short name, or null when none was supplied.</summary>
    public string? ShortName { get; }

    /// <summary>Gets whether the record is marked as a primary bank record.</summary>
    public bool Primary { get; }

    /// <summary>Gets the identifier of the bank's national checksum algorithm.</summary>
    public string ChecksumAlgorithm { get; }

    /// <summary>Gets the record's operational status.</summary>
    public BankStatus Status { get; }

    /// <summary>Gets the successor's domestic bank code, or null when none was supplied.</summary>
    public string? SuccessorBankCode { get; }

    /// <summary>Gets the bank's former name, or null when none was supplied.</summary>
    public string? LegacyName { get; }

    /// <summary>Gets the bank's former BIC, or null when none was supplied.</summary>
    public string? LegacyBic { get; }
}
