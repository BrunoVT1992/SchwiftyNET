---
name: schwiftynet-readme-license-update
description: Update SchwiftyNET's GitHub and NuGet READMEs (including the API reference after any public API change), the matching tests, license notices, and package metadata against a verified schwifty revision.
---

# README and license updates

## Ground rules

- Never silently change the C# project's license or copy restricted source data.
- Use the same full upstream commit as the requested update.
- Always update the tests together with the documentation (see
  [Tests](#tests)). A change is not complete until the full suite passes on
  all target frameworks.

## Files in scope

- `README.md` (GitHub; contains the full API reference)
- `SchwiftyNET\README.md` (NuGet; compact overview that links to the
  repository for the full API reference and licenses)
- `SchwiftyNET.Tests\Examples\` (one example test class per README section)
- `SchwiftyNET.Tests\<Area>\` (the detailed tests for each README area)
- `LICENSE`
- `THIRD-PARTY-NOTICES.md`
- Package metadata in `SchwiftyNET\SchwiftyNET.csproj`

## Upstream documentation sources

Base the structure and content of `README.md` on these schwifty documentation
pages, translated to the actual C# API:

| Page | README content |
| --- | --- |
| [Examples](https://schwifty.readthedocs.io/en/latest/examples.html) | Usage examples: IBAN and BIC validation, generation, bank lookups, BBAN, pydantic-style integrations. |
| [National accounts](https://schwifty.readthedocs.io/en/latest/national-accounts.html) | National account numbers, national checksums and IBAN construction from bank code and account code. |
| [Registries](https://schwifty.readthedocs.io/en/latest/registries.html) | Built-in registries (IBAN specifications, banks, countries, SEPA), their sources and custom registries. |
| [API](https://schwifty.readthedocs.io/en/latest/api.html) | Public types and members for the **API reference** section. |

Rules:

- The `latest` pages follow upstream `main`. When a pinned revision is
  required, use the matching `docs\source\*.rst` files of that revision
  (`examples.rst`, `national-accounts.rst`, `registries.rst`, `api.rst`)
  obtained through [Step 1](#step-1-obtain-the-reference).
- Document only what the C# implementation actually supports. Report upstream
  features that are missing or behave differently as gaps instead of
  documenting them.
- Python-only integrations (for example pydantic) belong in consumer
  applications; mention them only as out of scope.
- The NuGet README stays a short summary that links to the GitHub README for
  details.

## Tests

Every change made with this skill also updates the tests. Every feature,
sample value and count that `README.md` states must be checked by a test.

| Change | Tests to update |
| --- | --- |
| Public API or behavior | The detailed tests in the matching `SchwiftyNET.Tests\<Area>\` folder, for every applicable country, bank, method and variant, and the example tests. |
| Documented statement, sample value, count or code example | The example test that checks it, for example the registry counts in `Examples\BuiltInRegistryExamples.cs`. |
| New README section | A new `Examples\<ReadmeSection>Examples.cs` class, linked from the section with a "Runnable examples" line. |
| Removed feature or README section | Remove its tests, its example class and the link. |
| License, notice or package metadata only | Nothing to test; say so in the report. |

Rules:

- Keep one short example test per documented feature, using the same sample
  values as the README.
- A documented value and the test that checks it must always change together.
- Follow the test layout and naming rules in `.github\copilot-instructions.md`.
- Give every new or changed test an XML summary, and describe every parameter
  of a data-driven test.

## When the public API changes

Any change to a public type, member, signature, default value, thrown
exception or documented behavior requires an update of `README.md`. No
upstream reference is needed for this; skip Steps 1–3 unless attribution also change.

1. Update the matching entry under **API reference** in `README.md`:
   - signatures, parameter defaults and return types;
   - descriptions, `null`/empty results and thrown exceptions;
   - added or removed types, members and overloads.
2. Update the affected **Core concepts** tables (namespaces, validation levels,
   built-in registries, equality, error handling).
3. Keep the **Contents** list and section anchors in sync with the headings.
4. Update code examples in `README.md`, and the quick start and feature
   summary in `SchwiftyNET\README.md`, so that they match the changed API.
   Keep the NuGet README compact; do not copy the API reference into it.
5. Update the tests (see [Tests](#tests)):
   - the detailed tests in the matching `SchwiftyNET.Tests\<Area>\` folder;
   - one short example test in `SchwiftyNET.Tests\Examples\` for every
     documented feature that was added, changed or removed.
6. Continue with Steps 5 and 6.

## Step 1: Obtain the reference

Pick the case that applies, run commands from the repository root, and stop if
the requested commit cannot be obtained or selecting it would overwrite files.

### A. No `schwifty-python` directory

1. Clone it:

   ```powershell
   git clone https://github.com/mdomke/schwifty.git schwifty-python
   ```

2. Continue with case B, step 3.

### B. Existing `schwifty-python` checkout

1. Verify the checkout (a parent repository is not a nested checkout):

   ```powershell
   git -C schwifty-python rev-parse --show-toplevel
   git -C schwifty-python remote get-url origin
   git -C schwifty-python status --porcelain=v1 --untracked-files=all
   ```

2. Stop if the top-level path is not that directory, the remote is unexpected,
   or the working tree is dirty.
3. If needed, fetch the requested revision from the verified remote only.
4. Obtain owner approval before switching an existing checkout.
5. Select and verify the full commit:

   ```powershell
   git -C schwifty-python checkout --detach --no-overwrite-ignore <full-commit>
   git -C schwifty-python rev-parse HEAD
   ```

### C. Owner-authorized copied reference

- Inspect it read-only, only after its files match the requested revision's Git
  blob hashes (CRLF-to-LF normalization is the only allowed difference).
- It is not a checkout: do not infer its revision from the parent repository,
  and do not fetch, switch or replace that directory.
- If the update requires a checkout, use case A or B instead.

## Step 2: Compare

- Compare the pinned upstream README, license and data-source attribution with
  the actual C# implementation and every file in scope.
- Compare the [upstream documentation sources](#upstream-documentation-sources)
  with the C# public API and list every gap.

## Step 3: Update documentation and metadata

- Update both READMEs, notices and package metadata consistently.
- Keep upstream links in both public READMEs on `main` and state that
  SchwiftyNET follows schwifty's release version numbers.
- For a reference-version update, update the current full commit and
  commit-pinned links in `THIRD-PARTY-NOTICES.md` to the verified revision;
  follow the upstream-version skill's commit-reference checklist for the
  repository-wide sweep. Preserve historical references.
- Update the tests for every statement that changed (see [Tests](#tests)).
- Use the verified C# repository URL.
- Use only absolute, publicly resolvable links in the NuGet README (no
  relative paths and no GitHub-only syntax such as `> [!NOTE]` alerts).
- Keep the NuGet README compact: overview, installation, quick start,
  key caveats and links to the repository's API reference, license and
  third-party notices.
- Document the actual:
  - supported frameworks;
  - behavior and exceptions;
  - privacy caveats;
  - stale-data caveats.
- Do not imply that a feature or snapshot is complete.

## Step 4: Validate

1. Verify every command and link in the changed documents.
   - Check that every API reference entry matches the public API in
     `SchwiftyNET\` (names, signatures, defaults, exceptions).
   - Check that changed code examples compile and print the documented values.
2. Run the tests:
   - the full suite on all target frameworks:

     ```powershell
     dotnet test SchwiftyNET.slnx
     ```

   - the doc comments of the tests, which a normal build does not check:

     ```powershell
     dotnet build SchwiftyNET.Tests\SchwiftyNET.Tests.csproj -p:GenerateDocumentationFile=true --no-incremental
     ```

3. Pack locally:

   ```powershell
   dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release
   ```

4. Inspect the package's README, license metadata and notices.
5. Preview the NuGet README when possible.
6. Exercise the procedure against a reversible documentation/license change.

## Step 5: Report

- List documented features without a test, and changes that could not be
  tested.
- List release blockers.
