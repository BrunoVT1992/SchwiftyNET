---
name: schwiftynet-upstream-version-update
description: Update SchwiftyNET against a requested schwifty revision, including API, behavior, data, documentation, tests, and rights review.
---

# Upstream version updates

## Ground rules

- Never publish automatically.
- Never silently upgrade dependencies.
- Never claim parity without evidence.
- Never discard changes in an existing checkout.
- Do not introduce runtime Python, network, JSON or data-file dependencies.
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

## Step 4: Run the related skills

- Follow the README/license skill and the registry skill for the same
  verified commit.
- For a registry refresh:
  - ask the user for a fresh SWIFT IBAN Registry TXT;
  - verify the rights of every input.
- Stop the affected updates if a prerequisite, rights review or reproducible
  procedure is missing.

## Step 5: Port the changes

- Port only approved, legally usable behavior.
- Update:
  - the inventory;
  - the snapshot metadata;
  - the documentation;
  - any approved compatibility differences.

## Step 6: Test

- Add and run applicable xUnit and independent differential tests for each
  changed behavior and failure case.
- Run the full suite on both target frameworks:

  ```powershell
  dotnet test SchwiftyNET.slnx
  ```

## Step 7: Review and dry-run

- Review the registry and license diffs.
- Exercise the update procedure on a reversible version-change fixture before
  calling the migration complete.

## Step 8: Report

- Missing inputs.
- Exclusions.
- Mismatches.
- Release blockers.
