---
name: schwiftynet-readme-license-update
description: Update SchwiftyNET's GitHub and NuGet READMEs, license notices, and package metadata against a verified schwifty revision and data-source rights.
---

# README and license updates

Follow `docs\iban-to-bic-proposal.md` and `.github\copilot-instructions.md`.
Do not publish or describe incomplete parity or unverified rights as complete.

## Reference acquisition

Use the same full upstream commit as the requested update. If a checkout is
needed and `schwifty-python` does not exist, run from the repository root:

```powershell
git clone https://github.com/mdomke/schwifty.git schwifty-python
```

For an existing directory, verify `git -C schwifty-python rev-parse
--show-toplevel` resolves to that directory, inspect `git -C schwifty-python
remote -v` and `git -C schwifty-python status --porcelain=v1
--untracked-files=all`. A parent repository is not a nested checkout. Stop if
the directory is unrelated, the remote is unexpected, or the tree is dirty.
Fetch the requested revision from the verified remote if needed; obtain owner
approval before changing an existing checkout. Select a verified full commit
with `git -C schwifty-python checkout --detach --no-overwrite-ignore <commit>`
and verify `git -C schwifty-python rev-parse HEAD`. Stop if it cannot be
obtained or selecting it would overwrite files.

An owner-authorized copied reference may instead be inspected read-only after
its files match the requested revision's Git blob hashes, allowing only
CRLF-to-LF normalization. It is not a checkout: do not infer its revision from
the parent repository or fetch, switch or replace that directory. A refresh
requiring a checkout must follow the acquisition procedure above.

## Update and verification

1. Compare the pinned upstream README, license and data-source attribution
   with the actual C# implementation, `README.md`, `SchwiftyNET\README.md`,
   `LICENSE`, `THIRD-PARTY-NOTICES.md` and package metadata.
2. Verify each source's applicable terms and required notices separately;
   upstream software's MIT license does not establish rights for its data.
   Record evidence and unresolved rights. Never silently change the C#
   project's license or copy restricted source data.
3. Update both READMEs, notices and package metadata consistently. Use the
   verified C# repository URL and publicly resolvable links in the NuGet README.
   Document actual supported frameworks, behavior, exceptions, privacy and
   stale-data caveats; do not imply a feature or snapshot is complete.
4. Verify commands and links, pack locally and inspect the package README,
   license metadata and notices. Preview the NuGet README when possible.
   Exercise the procedure against a reversible documentation/license change;
   report unverified notice requirements, rights and release blockers.
