---
name: schwiftynet-registry-update
description: Update and verify SchwiftyNET registry data, provenance, licensing, and parity against a pinned schwifty reference.
---

# Registry updates

Follow `docs\iban-to-bic-proposal.md` and the repository instructions.

## Sources and prerequisites

- The pinned upstream `scripts\get_iban_registry.py` obtains the **IBAN Registry
  (TXT)** from [SWIFT's IBAN page](https://www.swift.com/standards/data-standards/iban-international-bank-account-number).
  Its `schwifty\iban_registry\README.md` also identifies the SWIFT
  specification as the source. For each update, ask the user to download the
  newest TXT from that page and provide the file; do not assume an existing
  copy is current.
- If `schwifty-python` is missing, clone the upstream repository into that
  directory and verify the requested commit. If it already exists, inspect its
  identity, remote and working tree first; do not overwrite or discard changes.
  Stop if the directory is not a suitable verified checkout or its state cannot
  be preserved.

## Update and verification

1. Review the pinned input files, including manual, generated, override and v2
   formats. Review the country snapshot and its separate source and baseline as described in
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
   cases. Update the README and workplan without
   checking unfinished acceptance criteria.
