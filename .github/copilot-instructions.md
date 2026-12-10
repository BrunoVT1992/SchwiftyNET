# SchwiftyNET instructions

- Follow the workplan in `docs\iban-to-bic-proposal.md` and update its checkboxes only when the stated acceptance criteria are met.
- Keep all runtime library code and registry data in `SchwiftyNET\SchwiftyNET.csproj` and tests in `SchwiftyNET.Tests\`.
- Keep public domain types at the library root. Place helpers and utilities, including public utilities, in `SchwiftyNET\Tools\` or another appropriate subdirectory; preserve existing public namespaces.
- Store runtime registry data in directly readable C# classes or collections. The library must not read JSON or depend on Python, network services, or external data files at runtime. Do not add a generator project.
- Verify the upstream revision and redistribution rights before including upstream-derived data. Do not publish packages or claim full parity until the workplan's release requirements are met.
- Maintain nullable support and both target frameworks. From the repository root, run `dotnet test SchwiftyNET.slnx` for changes to library behavior, testing both target frameworks.
