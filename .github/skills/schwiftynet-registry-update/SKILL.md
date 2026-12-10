---
name: schwiftynet-registry-update
description: Update and verify SchwiftyNET registry data, provenance, licensing, and parity against a pinned schwifty reference.
---

# Registry updates

Follow `docs\iban-to-bic-proposal.md` and the repository instructions. Do not
publish a package or claim full parity until the workplan's release criteria
are met.

## Sources and prerequisites

- The recorded upstream revision is `20ea643e4c1c9f0adec4d5529977a47df13f3af1`.
  Verify the requested revision and the local inputs before use; a directory
  without Git metadata is not proof of its revision.
- The pinned upstream `scripts\get_iban_registry.py` obtains the **IBAN Registry
  (TXT)** from [SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number).
  Its `schwifty\iban_registry\README.md` also identifies the SWIFT
  specification as the source. For each update, ask the user to download the
  newest TXT from that page and provide the file; do not assume an existing
  copy is current. Record the source URL, release, retrieval date, checksum,
  terms and attribution; compare it with the pinned baseline and report
  differences. If the file is unavailable or the permission check fails, stop
  and report the blocker. Do not overwrite a pinned input or distribute a copy
  until its redistribution rights have been verified and any change approved.
- The upstream bank registries have multiple sources and may retain historical
  entries. The SCL updater identifies the Bundesbank SCL directory. Determine
  provenance and applicable redistribution rights for each input separately.
  Free access or the upstream MIT license alone does not establish rights for
  third-party data. Stop before including or distributing data whose rights
  remain unverified.
- If `schwifty-python` is missing, clone the upstream repository into that
  directory and verify the requested commit. If it already exists, inspect its
  identity, remote and working tree first; do not overwrite or discard changes.
  Stop if the directory is not a suitable verified checkout or its state cannot
  be preserved.

## Update and verification

1. Review the pinned input files, including manual, generated, override and v2
   formats. Record source versions and rights before using any dataset. Review
   the country snapshot and its separate source and baseline as described in
   the workplan.
2. Use a reviewed, reproducible offline update procedure. If none exists for
   the input, report that blocker instead of inventing or hand-editing
   generated data. Do not add a generator project. Runtime data must be
   directly readable C# in the library, without JSON, network or Python
   dependencies.
3. Compare all fields, counts and records with the verified inputs. Report
   additions, changes, duplicates and removals; require explicit recorded
   approval for every removal and reject malformed or incomplete input.
4. Verify deterministic output with two runs, test every applicable country
   and variant, and run `dotnet test SchwiftyNET.slnx`. Document unsupported
   cases and rights gaps. Update provenance, the README and workplan without
   checking unfinished acceptance criteria.
