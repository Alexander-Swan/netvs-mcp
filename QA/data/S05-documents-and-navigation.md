# S05 Documents and navigation — data cases

Open/read/list, outline, symbols, definitions, references, call hierarchy, search.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S05-DT01](#s05-dt01--large-document-read-in-pages-is-complete) | Large document read in pages is complete | P1 | positive | FX-CONSOLE |

### S05-DT01 — Large document read in pages is complete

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
| 1 | `document_read` | `{"path": "${fx.largeFile}", "startLine": 1}` | page 1: text starts with "line 00001 of 20000\n"; totalLines 20001 (the final newline starts an empty last line); truncated, with nextLine/nextColumn (each response is capped at 65536 UTF-16 code units, the file has 400,000); save them as ${nextLine} and ${nextColumn} — capture: nextLine, nextColumn |
| 2 | `document_read` | `{"path": "${fx.largeFile}", "startLine": "${nextLine}", "startColumn": "${nextColumn}"}` | the next page, continuing exactly where page 1 stopped (possibly mid-line); save the new nextLine/nextColumn — capture: nextLine, nextColumn |
| 3 | fixture action | — | repeat the previous step with the returned nextLine/nextColumn until a response is not truncated (7 pages in all for 400,000 characters at 65,536 per page); no page may exceed 65,536 UTF-16 code units |
| 4 | fixture action | — | concatenate the pages' text in order: it has exactly 20,000 lines `line 00001 of 20000` .. `line 20000 of 20000` in order, each ending with \n, and nothing else; its UTF-8 bytes have the SHA-256 that fixture-bindings.json records for QaConsole/Data/Large.txt |
| 5 | `document_read` | `{"path": "${fx.largeFile}", "startLine": 20002}` | past EOF: empty text, lineCount 0 |

**Expected result**: The pages concatenate to the 20,000-line file byte for byte; no gap, overlap or oversize page.

**Independent oracle**: SHA-256 of the concatenation against the bound hash of Large.txt.
