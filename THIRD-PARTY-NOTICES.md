# Third-party notices and data provenance

- [schwifty](https://github.com/mdomke/schwifty) is the Python reference.
  The inspected revision is
  [`20ea643e4c1c9f0adec4d5529977a47df13f3af1`](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1).
  Its [MIT license](https://github.com/mdomke/schwifty/blob/20ea643e4c1c9f0adec4d5529977a47df13f3af1/LICENSE)
  identifies Martin Domke, copyright 2021. Its software license does not
  establish redistribution rights for third-party data.
- The built-in country records were independently selected from
  [Wikidata structured data](https://www.wikidata.org/wiki/Wikidata:Licensing),
  which Wikidata dedicates under CC0.
- The upstream IBAN registry identifies
  [SWIFT's IBAN specification](https://www.swift.com/standards/data-standards/iban-international-bank-account-number)
  as its source; bank registries have multiple sources and its SEPA updater
  identifies the [Bundesbank SCL directory](https://www.bundesbank.de/en/tasks/payment-systems/rps/sepa-clearer/scl-directory/scl-directory-626672).

## Compiled bank snapshot

The library contains 34,142 bank records for 47 countries, imported from the
above pinned schwifty revision. Snapshot metadata is recorded in
`SchwiftyNET\Data\Banks\manifest.md`; maintenance details are in the
registry-update skill. Records are compiled C# under
`SchwiftyNET\Data\Banks`; neither JSON nor the reference checkout is needed
by consumers. Generated/manual records, duplicates and historical metadata
are preserved; primary-office BICs are canonicalized as in the reference.
The owner requested inclusion in the library. Provider-specific
redistribution evidence is still pending; this notice does not assert that
the upstream software license grants rights to all underlying datasets.
No package has been published as part of this work.

## Compiled IBAN specifications

The library also contains 127 country/territory specifications, including 22
aspirational layouts, from the same pinned revision's `generated.json` and
`overwrite.json`. They are directly readable compiled C# under
`SchwiftyNET\Data\IbanSpecifications`, with snapshot metadata in that directory's
`manifest.md`. `IbanSpecificationRegistry.Default` exposes the immutable snapshot.
The generated source identifies SWIFT's IBAN registry as its provider; manual
overrides augment and correct generated fields. Territory prefixes, component
positions, lookup overrides and defaults are preserved, including the
documented descriptive Niger format inconsistency.

## Upstream software license

The MIT License (MIT)

Copyright (c) 2021 Martin Domke

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
