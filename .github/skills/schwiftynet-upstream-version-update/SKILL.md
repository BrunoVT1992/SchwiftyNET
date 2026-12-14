---
name: schwiftynet-upstream-version-update
description: Update SchwiftyNET against a requested schwifty revision, including API, behavior, data, documentation, tests, and rights review.
---

# Upstream version updates

Follow `docs\iban-to-bic-proposal.md` and `.github\copilot-instructions.md`.
Never publish, silently upgrade dependencies or claim parity without evidence.

## Acquire a verified reference

Resolve the requested version to a full commit and record its source. If
`schwifty-python` is missing, run
`git clone https://github.com/mdomke/schwifty.git schwifty-python` from the
repository root. For an existing directory, verify its actual Git top-level
directory, `origin` and `git status --porcelain=v1 --untracked-files=all`;
Git finding the parent repository is not proof of an upstream checkout.
Stop if the directory is unrelated, the remote is unexpected or the tree is
dirty. Fetch the commit from the verified upstream remote if needed; get owner
approval before switching an existing checkout. Use
`git -C schwifty-python checkout --detach --no-overwrite-ignore <commit>` and
verify `git -C schwifty-python rev-parse HEAD` matches the requested full
commit. Stop rather than overwriting files or using an unverified snapshot.

Owner-authorized copied files may be compared read-only after verifying their
Git blob hashes against the requested full commit, allowing only CRLF-to-LF
normalization. Never infer their revision from the parent repository or fetch,
switch or replace the copied directory. This exception is for comparison,
not acquiring or updating a checkout.

## Update and verify

1. Compare the previous and requested commits' public APIs, defaults, errors,
   warnings, behavior, documentation, tests, dependencies, licenses and data.
   Record changes and affected parity-matrix entries before porting them.
2. Load or follow `.github\skills\schwiftynet-readme-license-update\SKILL.md`
   and `.github\skills\schwiftynet-registry-update\SKILL.md` for the *same*
   verified commit. For a registry refresh, ask the user for a fresh SWIFT TXT
   and verify all input rights. Stop affected updates if a prerequisite,
   rights review or reproducible procedure is missing.
3. Port approved, legally usable behavior without introducing runtime Python,
   network, JSON or data-file dependencies. Update the inventory, snapshot
   metadata, documentation and any approved compatibility differences.
4. Add and run applicable xUnit and independent differential tests for each
   changed behavior and failure case. Run `dotnet test SchwiftyNET.slnx` on
   both target frameworks. Review registry and license diffs and disclose
   missing inputs, exclusions, mismatches and release blockers.
5. Exercise the complete procedure on a reversible version-change fixture
   before marking its workplan acceptance complete. Never discard changes in
   an existing checkout or automatically publish.
