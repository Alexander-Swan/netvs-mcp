---
name: netvsmcp-live-test
description: Route NetVsMcp live testing and qualification to the authoritative QA materials.
metadata:
  short-description: Use the canonical QA runbook and catalog
---

# NetVsMcp QA

Use this skill for live tests, functional/regression passes, tool coverage and qualification requests.

`QA/` is the sole source of active QA rules. Read `QA/README.md`, then `QA/RUNBOOK.md` and the selected catalog cases. Procedures, prerequisites, fixture ownership, channel routing, validation, execution, status/coverage rules and reporting belong there; do not maintain another test plan in skills, scripts or product guides.

For channel-specific pointers see [Debug](references/debug.md) or [Release](references/release.md); [execution](references/regression.md) points to canonical runners. These files are redirects, not additional procedures.

Results, reports and history under `QA/` are local and uncommitted. Historical evidence may remain under `_live-test/qualification`, but it is not an active runner or specification. If `QA/` is missing, report that prerequisite; do not silently revive retired scripts or claim qualification from unit tests alone.

Client-facing `BestPractices/` guides describe product use. When executing QA as an MCP client, obtain relevant guides through `netvs_get_best_practices` as specified by the QA runbook; do not treat them as repository-agent instructions.
