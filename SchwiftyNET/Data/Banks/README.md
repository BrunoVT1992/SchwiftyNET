# Bank registry snapshot

| Metadata | Value |
| --- | --- |
| Upstream revision | `20ea643e4c1c9f0adec4d5529977a47df13f3af1` |
| Snapshot date | 2026-12-10 |
| Input manifest SHA-256 | `0787e3472e6263afb3c71b587be921d0a0fe605e065edefa51c5d4387a946c21` |
| Bank records | 34142 |
| Countries | 47 |

Source: [schwifty](https://github.com/mdomke/schwifty/tree/20ea643e4c1c9f0adec4d5529977a47df13f3af1).
The hash identifies the complete input manifest, including bank, IBAN and SCL inputs;
only bank records are compiled in this directory.

Bank initializers are grouped in country-named files such as
`BankRegistryData.Banks.DE.cs`, with exactly one method per country, such as `BanksDE`.
The shared factory preserves the
original source order, including generated/manual records and duplicates.

These generated C# files belong to the library project and are exposed through
`BankRegistry.Default`. Normal builds and runtime use do not read this README,
JSON inputs, the reference checkout or network services.

See the [input manifest](../../../tools/registry-inputs.json),
[update procedure](../../../README.md#offline-registry-import-and-review) and
[third-party notices](../../../THIRD-PARTY-NOTICES.md).
Update generated sources through the importer and reviewed source inputs,
not by editing records manually. Redistribution evidence remains pending;
this metadata does not assert cleared rights or public release readiness.
