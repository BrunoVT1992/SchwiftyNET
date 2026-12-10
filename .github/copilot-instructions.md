# SchwiftyNET instructions

- Follow the workplan in `docs\iban-to-bic-proposal.md` and update its checkboxes only when the stated acceptance criteria are met.
- Keep all runtime library code and registry data in `SchwiftyNET\SchwiftyNET.csproj` and tests in `SchwiftyNET.Tests\`.
- Keep public domain types at the library root. Place helpers and utilities, including public utilities, in `SchwiftyNET\Tools\` or another appropriate subdirectory; preserve existing public namespaces.
- Add an XML documentation summary to every public method, explain every constructor and method parameter, and document every public property's purpose.
- Store hardcoded runtime registry data in directly readable C# classes or collections under `SchwiftyNET\Data\`. The library must not read JSON or depend on Python, network services, or external data files at runtime. Do not add a generator project.
- Verify the upstream revision and redistribution rights before including upstream-derived data. Do not publish packages or claim full parity until the workplan's release requirements are met.
- Test each applicable country, region, bank, version, and variant for the behavior being implemented; do not rely solely on representative examples. Document unsupported or untestable cases.
- Maintain nullable support and both target frameworks. From the repository root, run `dotnet test SchwiftyNET.slnx` for changes to library behavior, testing both target frameworks.
