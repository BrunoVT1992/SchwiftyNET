---
name: schwiftynet-readme-license-update
description: Update SchwiftyNET's GitHub and NuGet READMEs (including the API reference after any public API change), license notices, and package metadata against a verified schwifty revision and data-source rights.
---

# README and license updates

## Ground rules

- Never publish or describe incomplete parity or unverified rights as complete.
- Upstream software's MIT license does not establish rights for its data.
- Never silently change the C# project's license or copy restricted source data.
- Use the same full upstream commit as the requested update.

## Files in scope

- `README.md` (GitHub; contains the full API reference)
- `SchwiftyNET\README.md` (NuGet; compact overview that links to the
  repository for the full API reference and licenses)
- `LICENSE`
- `THIRD-PARTY-NOTICES.md`
- Package metadata in `SchwiftyNET\SchwiftyNET.csproj`

## When the public API changes

Any change to a public type, member, signature, default value, thrown
exception or documented behavior requires an update of `README.md`. No
upstream reference is needed for this; skip Steps 1–3 unless rights or
attribution also change.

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
5. Continue with Steps 5 and 6.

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

## Step 3: Verify rights and notices

- Check each source's applicable terms and required notices separately.
- Record evidence for each source.
- Record unresolved rights explicitly.

## Step 4: Update documentation and metadata

- Update both READMEs, notices and package metadata consistently.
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

## Step 5: Validate

1. Verify every command and link in the changed documents.
   - Check that every API reference entry matches the public API in
     `SchwiftyNET\` (names, signatures, defaults, exceptions).
   - Check that changed code examples compile and print the documented values.
2. Pack locally:

   ```powershell
   dotnet pack SchwiftyNET\SchwiftyNET.csproj --configuration Release
   ```

3. Inspect the package's README, license metadata and notices.
4. Preview the NuGet README when possible.
5. Exercise the procedure against a reversible documentation/license change.

## Step 6: Report

- List unverified notice requirements.
- List unresolved rights.
- List release blockers.
