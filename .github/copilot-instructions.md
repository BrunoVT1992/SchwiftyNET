# SchwiftyNET instructions

## Project structure

- Keep all runtime library code and registry data in `SchwiftyNET\SchwiftyNET.csproj` and tests in `SchwiftyNET.Tests\`.
- Keep public domain types at the library root.
- Place helpers and utilities, including public utilities, in `SchwiftyNET\Tools\` or another appropriate subdirectory.
- Preserve existing public namespaces.

## Public API documentation

- Add an XML documentation summary to every public method.
- Explain every constructor and method parameter.
- Document every public property's purpose.

## Runtime registry data

- Store hardcoded runtime registry data in directly readable C# classes or collections under `SchwiftyNET\Data\`.
- The library must not read JSON or depend on Python, network services, or external data files at runtime.
- Do not add a generator project.

## Tests and examples

- Test each applicable country, region, bank, version, and variant for the behavior being implemented; do not rely solely on representative examples.
- Document unsupported or untestable cases.
- Organize tests:
  - Use `SchwiftyNET.Tests\<Area>\` folders that follow the README areas.
  - Use the folder as the last namespace part, for example `SchwiftyNET.Tests.Banks`.
  - Keep shared test data in `Fixtures\`.
- Name test classes `<Subject>Tests`.
- Name test methods as a sentence that starts with the member or subject under test, without underscores.
- Keep one short example test per documented README feature in `SchwiftyNET.Tests\Examples\<ReadmeSection>Examples.cs`, linked from that README section; update it together with the README when the public API changes.

## Compatibility, validation and packaging

- Maintain nullable support and all target frameworks.
- From the repository root, run `dotnet test SchwiftyNET.slnx` for changes to library behavior, testing all target frameworks.
- Run `dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release` for a local package.
- Whenever the NuGet package version in `SchwiftyNET\SchwiftyNET.csproj` changes, add a matching `ChangeLogs\<version>-ChangeLog.md` file with a `# V<version>` heading.
- Every changelog must end with a `## License and data sources` section, following the attribution format in the existing changelogs.
- Never publish automatically or commit credentials.

## Change-specific procedures

- Documentation and license changes: use `.github\skills\schwiftynet-readme-license-update\SKILL.md`.
- Registry updates: use `.github\skills\schwiftynet-registry-update\SKILL.md`.
- Reference-version changes: use `.github\skills\schwiftynet-upstream-version-update\SKILL.md` and both other procedures.
- When updating to a newer schwifty version, update all current upstream commit hashes and commit-pinned links to the verified full commit, including notices, snapshot manifests, source comments and test fixtures. Change provenance only after verifying the corresponding code or data; preserve historical references and report any intentionally retained older snapshots.
- Keep upstream links in both public READMEs on `main` and state that SchwiftyNET follows schwifty's release version numbers; retain exact commit provenance in the notices and manifests.

## Upstream reference

- The reference is an optional development input, not a build or runtime dependency.

### Obtaining and selecting a checkout

- When the reference is needed and `schwifty-python` is absent:
  - Clone `https://github.com/mdomke/schwifty.git` into that directory.
  - Select and verify the requested full commit using the checks below.
- For an existing directory, first verify its Git top-level path, upstream remote and working-tree status; a parent repository does not establish a nested checkout.
- Before fetching or switching, run:
  - `git -C schwifty-python rev-parse --show-toplevel`
  - `git -C schwifty-python remote get-url origin`
  - `git -C schwifty-python status --porcelain=v1 --untracked-files=all`
- Never replace an unrelated directory or discard changes.
- Stop on a dirty or unexpected checkout.
- Fetch the required commit only from the verified remote.
- Obtain approval before switching an existing checkout.
- After approval:
  - Select with `git -C schwifty-python checkout --detach --no-overwrite-ignore <full-commit>`.
  - Verify with `git -C schwifty-python rev-parse HEAD`.
- Do not blindly pull a moving branch or overwrite ignored files.

### Verifying owner-authorized copied reference files

- Verify files read-only against the pinned upstream Git blob hashes, allowing only CRLF-to-LF normalization.
- This is not a checkout-acquisition procedure:
  - Do not infer their revision from the parent repository.
  - Do not fetch, switch, replace or regenerate inside that directory.
