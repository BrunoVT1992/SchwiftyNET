namespace SchwiftyNET;

/// <summary>Provides the common representation and lookup operations of an IBAN or BBAN.</summary>
public abstract class AccountNumber
{
    /// <summary>Initializes an account number base instance.</summary>
    protected AccountNumber()
    {
    }

    /// <summary>Gets the normalized account number without formatting spaces.</summary>
    public abstract string Value { get; }

    /// <summary>Gets the normalized two-letter country code.</summary>
    public abstract CountryCode CountryCode { get; }

    /// <summary>Gets the number of characters in the normalized account number.</summary>
    public int Length => Value.Length;

    /// <summary>Gets the account number grouped into blocks of four characters.</summary>
    public string Formatted
    {
        get
        {
            var groups = new string[(Value.Length + 3) / 4];
            for (var index = 0; index < groups.Length; index++)
            {
                var start = index * 4;
                groups[index] = Value.Substring(start, Math.Min(4, Value.Length - start));
            }

            return string.Join(' ', groups);
        }
    }

    /// <summary>Validates the account number against a country-specific specification.</summary>
    /// <param name="specification">The country specification to validate against.</param>
    public abstract void Validate(IbanSpecification specification);

    /// <summary>Returns the built-in country record for this account number, or null when it is not listed.</summary>
    public Country? GetCountry() => Country.GetByAlpha2(CountryCode.Value);

    /// <summary>
    /// Determines whether the supplied specification places this account number's country in the SEPA zone.
    /// This does not establish that its bank participates in any SEPA scheme.
    /// </summary>
    /// <param name="specification">The matching country specification to validate and query.</param>
    public bool IsInSepaZone(IbanSpecification specification)
    {
        Validate(specification);
        return specification.InSepaZone;
    }

    /// <summary>Determines whether the supplied specification marks the country layout as aspirational.</summary>
    /// <param name="specification">The matching country specification to validate and query.</param>
    public bool IsAspirational(IbanSpecification specification)
    {
        Validate(specification);
        return specification.Aspirational;
    }

    /// <summary>Returns a specified BBAN component, or an empty string if its position is absent.</summary>
    /// <param name="specification">The specification defining component positions.</param>
    /// <param name="component">The component to extract.</param>
    public abstract string GetComponent(IbanSpecification specification, BbanComponent component);

    /// <summary>Returns the highest-ranked matching bank from the supplied registry, or null if unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public abstract Bank? FindBank(IbanSpecification specification, BankRegistry? registry = null);

    /// <summary>Returns the highest-ranked available BIC from the supplied registry, or null if unknown.</summary>
    /// <remarks>A mapping does not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public abstract Bic? FindBic(IbanSpecification specification, BankRegistry? registry = null);

    /// <summary>Returns ranked, distinct BIC candidates, or an empty list when no mapping is available.</summary>
    /// <remarks>Mappings do not establish account ownership or payment reachability.</remarks>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="registry">The bank registry to query, or null to use the built-in registry.</param>
    public abstract IReadOnlyList<Bic> GetBicCandidates(IbanSpecification specification, BankRegistry? registry = null);

    /// <summary>Returns BIC or primary-office schemes, or an empty set when participation is unknown.</summary>
    /// <param name="specification">The specification defining the bank lookup components.</param>
    /// <param name="bankRegistry">The bank registry used to find the BIC, or null to use the built-in registry.</param>
    /// <param name="sepaRegistry">The SEPA registry used to look up schemes, or null to use the built-in registry.</param>
    public abstract IReadOnlySet<SepaScheme> GetSepaSchemes(
        IbanSpecification specification,
        BankRegistry? bankRegistry = null,
        SepaRegistry? sepaRegistry = null);

    /// <summary>
    /// Gets the country's specification from the built-in <see cref="IbanSpecificationRegistry"/>, or null when
    /// the country is not listed. The convenience properties below use it together with the built-in bank and
    /// SEPA registries; use the methods that take an <see cref="IbanSpecification"/> for your own registries.
    /// </summary>
    public IbanSpecification? Specification => IbanSpecificationRegistry.Default.GetSpecification(CountryCode.Value);

    /// <summary>Gets the domestic bank code, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string BankCode => GetBuiltInComponent(BbanComponent.BankCode);

    /// <summary>Gets the branch code, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string BranchCode => GetBuiltInComponent(BbanComponent.BranchCode);

    /// <summary>Gets the account code, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string AccountCode => GetBuiltInComponent(BbanComponent.AccountCode);

    /// <summary>Gets the account ID, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string AccountId => GetBuiltInComponent(BbanComponent.AccountId);

    /// <summary>Gets the account type, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string AccountType => GetBuiltInComponent(BbanComponent.AccountType);

    /// <summary>Gets the account holder ID, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string AccountHolderId => GetBuiltInComponent(BbanComponent.AccountHolderId);

    /// <summary>Gets the currency code, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string CurrencyCode => GetBuiltInComponent(BbanComponent.CurrencyCode);

    /// <summary>Gets the separate national check digits, or an empty string when the built-in layout has no such component or does not match.</summary>
    public string NationalChecksumDigits => GetBuiltInComponent(BbanComponent.NationalChecksumDigits);

    /// <summary>Gets the highest-ranked bank from the built-in bank registry, or null when it is unknown or the built-in layout does not match.</summary>
    public Bank? Bank => MatchingBuiltInSpecification is { } specification ? FindBank(specification) : null;

    /// <summary>Gets the full name of <see cref="Bank"/>, or null when the bank is unknown.</summary>
    public string? BankName => Bank?.Name;

    /// <summary>Gets the short name of <see cref="Bank"/>, or null when the bank is unknown or has no short name.</summary>
    public string? BankShortName => Bank?.ShortName;

    /// <summary>Gets the highest-ranked BIC from the built-in bank registry, or null when it is unknown or the built-in layout does not match.</summary>
    /// <remarks>A mapping does not establish account ownership or payment reachability.</remarks>
    public Bic? Bic => MatchingBuiltInSpecification is { } specification ? FindBic(specification) : null;

    /// <summary>Gets the built-in country record, or null when the country is not listed.</summary>
    public Country? Country => GetCountry();

    /// <summary>
    /// Gets whether the built-in layout places the country in the SEPA zone; false when it is not listed or does
    /// not match. This does not establish that the bank participates in any SEPA scheme; see <see cref="SepaSchemes"/>.
    /// </summary>
    public bool InSepaZone => MatchingBuiltInSpecification?.InSepaZone ?? false;

    /// <summary>Gets whether the built-in layout is aspirational; false when it is not listed or does not match.</summary>
    public bool Aspirational => MatchingBuiltInSpecification?.Aspirational ?? false;

    /// <summary>
    /// Gets the SEPA schemes of <see cref="Bic"/> or its primary office from the built-in registries, or an empty
    /// set when participation is unknown or the built-in layout does not match.
    /// </summary>
    public IReadOnlySet<SepaScheme> SepaSchemes => MatchingBuiltInSpecification is { } specification
        ? GetSepaSchemes(specification)
        : SepaRegistry.Default.GetSchemesOrEmpty(null);

    internal virtual string BbanValue => Value;

    private IbanSpecification? MatchingBuiltInSpecification =>
        Specification is { } specification && specification.MatchesBban(BbanValue) ? specification : null;

    private string GetBuiltInComponent(BbanComponent component) =>
        MatchingBuiltInSpecification is { } specification ? GetComponent(specification, component) : string.Empty;

    /// <summary>Returns the normalized account number without formatting spaces.</summary>
    public override string ToString() => Value;
}
