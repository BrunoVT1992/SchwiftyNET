# Third-party notices and data provenance

- [schwifty](https://github.com/mdomke/schwifty) is the Python reference.
  The inspected revision is
  [`20ea643e4c1c9f0adec4d5529977a47df13f3af1`](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1).
  Its [MIT license](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE)
  identifies Martin Domke, copyright 2021. Its software license does not
  establish redistribution rights for third-party data.
- The built-in country records were independently selected from
  [Wikidata structured data](https://www.wikidata.org/wiki/Wikidata:Licensing),
  which Wikidata dedicates under CC0. The snapshot and exceptions are
  documented in the [workplan](https://github.com/BrunoVT1992/SchwiftyNET/blob/main/docs/iban-to-bic-proposal.md).
  Names and source rights are not yet fully reviewed for public release.
- The upstream IBAN registry identifies
  [SWIFT's IBAN specification](https://www.swift.com/standards/data-standards/iban-international-bank-account-number)
  as its source; bank registries have multiple sources and its SEPA updater
  identifies the [Bundesbank SCL directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672).
  Their redistribution rights have not been verified. No built-in IBAN-layout,
  bank or SCL participation registry is included in this library.

These notes do not grant rights to any third-party source. Complete the
workplan's rights and notice review before public distribution.
