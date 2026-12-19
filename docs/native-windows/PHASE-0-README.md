# cadence-windows: branch core (Phase 0)

This branch currently holds Phase 0 only: the repository intelligence documents for the native Windows
build of Cadence, in `docs/native-windows/`.

Read in this order: MASTER-PLAN.md, FEATURE-PARITY.csv, UI-PARITY.csv, COMPONENT-MAPPING.csv,
API-MAPPING.md, DATABASE-COMPATIBILITY.md, SECURITY-MODEL.md, EXISTING-GAPS.md, TEST-MATRIX.md,
DEVELOPMENT-STATUS.md.

No production code exists yet. Nothing here is verified at runtime; every statement is a fact read from
the macOS reference (`ashwingopalsamy/Cadence`) or the earlier Windows attempt (`lakshanir8/Cadence-win`)
at the commits named in MASTER-PLAN.md.

## Interface ids

Row keys in `UI-PARITY.csv` are `CORE-UI-###` and belong to this inventory only. The shared scheme is the
frontend's `UI-<surface>-<n>` (and `MARK-<n>` for the 24 tray states). Where a row here corresponds to a row in
the frontend inventory, the `frontend_id` column carries that id; where it is blank, no counterpart was established
and none should be assumed. Every cross-reference in prose uses the shared scheme, never these row keys.
