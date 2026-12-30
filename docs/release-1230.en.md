# Auto SolidWorks 1230

**Repeated inspections of multi-body parts now make fewer calls to unrelated SolidWorks interfaces.** This addresses a reported source of RPC failures during detailed inspection.

Thanks to [@thumptech](https://github.com/thumptech) for reporting the issue and contributing [PR #2](https://github.com/qdaia/Auto-SolidWorks/pull/2). The original report involved a private model on SolidWorks 2027 SP0. We could not independently reproduce that specific case.

## Changes to model inspection

- **Feature-specific queries.** The plugin identifies each feature before reading sketch constraints, cosmetic threads or the driving edges of fillets and chamfers. It preserves constraints on explode-line sketches and edge references on round fillet corners.
- **Equation reuse.** The first dimension that needs equation data triggers a single read per read-only traversal. Subsequent dimensions reuse the result. Edits still read live equations.
- **Optional repeat inspection.** A regression test opens a copy twice, checks the file hash and compares body counts, features and complete dimension records. It also requires a readable sketch and driving-edge references. A normal inspection still runs once.

## Installation and test coverage

Extract `auto-solidworks-1230-windows-x64.zip`, run the following command in the extracted directory, then start a new Codex chat.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1
```

The Windows x64 package contains 11 executor builds for SolidWorks 2018–2026. Native checks on SolidWorks 2025 SP0 covered a two-body part with fillets and a copy with a dimension equation. Other targets passed build and offline installation checks. The package does not support SolidWorks 2027.

[Download and installation](download.en.md) · [简体中文](release-1230.zh-CN.md)
