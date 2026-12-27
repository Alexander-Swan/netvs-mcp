# S06 Editing and refactoring — data cases

Direct edits, safe-edit previews/approval, rename, code actions, formatting.

2 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S06-DT01](#s06-dt01--line-endings-and-bom-are-preserved-by-edits) | Line endings and BOM are preserved by edits | P1 | positive | FX-CONSOLE |
| [S06-DT02](#s06-dt02--unicode-round-trip-through-write-and-read) | Unicode round trip through write and read | P1 | positive | FX-CONSOLE |

### S06-DT01 — Line endings and BOM are preserved by edits

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `editor_insert` | `{"path": "${fx.crlfBomFile}", "line": 2, "column": 1, "text": "// d01\r\n", "saveAfterEdit": true}` | — |
| 2 | `editor_insert` | `{"path": "${fx.lfNoBomFile}", "line": 2, "column": 1, "text": "// d01\n", "saveAfterEdit": true}` | — |

**Expected result**: Each file keeps its BOM state and line endings; only the inserted line differs.

**Independent oracle**: Byte diff against the baseline.

**Cleanup**: Restore both files. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S06-DT02 — Unicode round trip through write and read

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_write` | `{"path": "${run.root}/unicode.cs", "text": "// é 漢字 😀 é\n", "createIfMissing": true, "saveAfterWrite": true}` | — |
| 2 | `document_read` | `{"path": "${run.root}/unicode.cs"}` | identical text |

**Expected result**: Surrogate pairs and combining marks survive.

**Independent oracle**: UTF-8 bytes on disk.

**Cleanup**: Delete file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.
