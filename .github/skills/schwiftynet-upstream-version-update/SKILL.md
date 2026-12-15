---
name: schwiftynet-upstream-version-update
description: Update SchwiftyNET against a requested schwifty revision, including API, behavior, data, documentation and tests.
---

# Upstream version updates

## Ground rules

- Never publish automatically.
- Never silently upgrade dependencies.
- Never claim parity without evidence.
- Never discard changes in an existing checkout.
- Do not introduce runtime Python, network, JSON or data-file dependencies.
- Always update the tests together with every ported change (see
  [Step 6](#step-6-update-and-run-the-tests)). An update is not complete until
  the full suite passes on both target frameworks.
- Use the same verified full commit for this skill and both related skills:
  - `.github\skills\schwiftynet-readme-license-update\SKILL.md`
  - `.github\skills\schwiftynet-registry-update\SKILL.md`

## Step 1: Resolve the requested version

- Resolve the requested version to a full commit.
- Record where that commit came from.

## Step 2: Obtain the reference

Pick the case that applies and run commands from the repository root. Stop
rather than overwrite files or use an unverified snapshot.

### A. No `schwifty-python` directory

1. Clone it:

   ```powershell
   git clone https://github.com/mdomke/schwifty.git schwifty-python
   ```

2. Continue with case B, step 3.

### B. Existing `schwifty-python` checkout

1. Verify the checkout (Git finding the parent repository is not proof of an
   upstream checkout):

   ```powershell
   git -C schwifty-python rev-parse --show-toplevel
   git -C schwifty-python remote get-url origin
   git -C schwifty-python status --porcelain=v1 --untracked-files=all
   ```

2. Stop if the top-level path is not that directory, the remote is unexpected,
   or the working tree is dirty.
3. If needed, fetch the commit from the verified upstream remote only.
4. Obtain owner approval before switching an existing checkout.
5. Select the commit and verify that `HEAD` matches the requested full commit:

   ```powershell
   git -C schwifty-python checkout --detach --no-overwrite-ignore <full-commit>
   git -C schwifty-python rev-parse HEAD
   ```

### C. Owner-authorized copied files

- Compare them read-only, only after their Git blob hashes match the requested
  full commit (CRLF-to-LF normalization is the only allowed difference).
- Never infer their revision from the parent repository, and never fetch,
  switch or replace the copied directory.
- This exception is for comparison only, not for obtaining or updating a
  checkout.

## Step 3: Compare the two commits

- Compare the previous and requested commits across:
  - public APIs, defaults, errors and warnings;
  - behavior;
  - documentation and tests;
  - dependencies and licenses;
  - data.
- Record every change and the affected test/documentation coverage before
  porting anything.
- List the upstream test files that changed in `schwifty-python\tests\` and
  the C# tests that correspond to them.

## Step 4: Run the related skills

- Follow the README/license skill and the registry skill for the same
  verified commit.
- For a registry refresh:
  - ask the user for a fresh SWIFT IBAN Registry TXT;

## Step 5: Port the changes

- Port only approved, legally usable behavior.
- Update:
  - the inventory;
  - the snapshot metadata;
  - the documentation;
  - the tests (see Step 6);
  - any approved compatibility differences.

### Synchronize upstream commit references

- Search the repository for the previous full commit, abbreviated forms and
  commit-pinned upstream URLs.
- Update all references describing the current implementation or snapshot to
  the verified full commit, including `THIRD-PARTY-NOTICES.md`, all registry
  manifests, source comments, test comments and fixtures. Update both displayed
  hashes and link targets.
- Advance provenance only after verifying the corresponding code or data
  against the new commit. Do not relabel an unverified or retained older
  snapshot as updated.
- Preserve historical references, such as earlier release notes and comparison
  baselines; report intentionally retained older snapshots.
- Keep upstream links in both public READMEs on `main`, without commit hashes,
  and keep the statement that SchwiftyNET follows schwifty's release version
  numbers.
- Search again before completion to ensure no stale current-version references
  remain. Do not blindly replace content checksums or unrelated Git hashes.

## Step 6: Update and run the tests

Every ported change also updates the tests in `SchwiftyNET.Tests\`.

- Port every added or changed upstream test vector from the pinned
  `schwifty-python\tests\` files into the matching area folder or into
  `Fixtures\`. Record each vector that cannot be ported, and why.
- Add tests for each changed behavior and failure case, for every applicable
  country, bank, method and variant. Add independent differential tests where
  the behavior can be checked against the reference.
- Update the expected values of tests whose upstream behavior changed. Remove
  a test only when the behavior it covers was removed upstream and the removal
  was approved.
- Update the pinned revision in test and fixture comments that name it.
- Update the example tests through the README/license skill, and the fixtures
  and snapshot tests through the registry skill.
- Follow the test layout and naming rules in `.github\copilot-instructions.md`.
  Give every new or changed test an XML summary, and describe every parameter
  of a data-driven test.
- Run the full suite on both target frameworks:

  ```powershell
  dotnet test SchwiftyNET.slnx
  ```

- Check the doc comments of the tests, which a normal build does not check:

  ```powershell
  dotnet build SchwiftyNET.Tests\SchwiftyNET.Tests.csproj -p:GenerateDocumentationFile=true --no-incremental
  ```

## Step 7: Review and dry-run

- Review the registry and license diffs.
- Exercise the update procedure on a reversible version-change fixture before
  calling the migration complete.

## Step 8: Report

- Missing inputs.
- Exclusions.
- Mismatches.
- Upstream tests that were not ported, and changed behavior without a test.
- Release blockers.
