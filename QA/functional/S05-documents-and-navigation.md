# S05 Documents and navigation — functional cases

Open/read/list, outline, symbols, definitions, references, call hierarchy, search.

20 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S05-001](#s05-001--open-list-activate-read-and-close-a-document) | Open, list, activate, read and close a document | P0 | positive | FX-CONSOLE |
| [S05-002](#s05-002--outline-and-document-symbols) | Outline and document symbols | P0 | positive | FX-CONSOLE |
| [S05-003](#s05-003--definition-implementation-references) | Definition, implementation, references | P0 | positive | FX-CONSOLE |
| [S05-004](#s05-004--workspace-symbols-and-symbol-context) | Workspace symbols and symbol context | P1 | positive | FX-CONSOLE |
| [S05-005](#s05-005--call-hierarchy-both-directions) | Call hierarchy both directions | P1 | positive | FX-CONSOLE |
| [S05-006](#s05-006--find-in-files-and-editor-find) | Find in files and editor find | P1 | positive | FX-CONSOLE |
| [S05-007](#s05-007--open-relevant-files) | Open relevant files | P1 | positive | FX-CONSOLE |
| [S05-008](#s05-008--duplicate-file-names-and-unicode-paths) | Duplicate file names and Unicode paths | P1 | positive | FX-PATHS |
| [S05-009](#s05-009--read-boundaries) | Read boundaries | P1 | negative | FX-CONSOLE |
| [S05-010](#s05-010--vb-and-f-navigation) | VB and F# navigation | P1 | positive | FX-VB |
| [S05-C001](#s05-c001--current-contracts-paged-live-document) | Current contracts: paged live document | P0 | positive | FX-CONTRACTS |
| [S05-C002](#s05-c002--documents-ranged-reads-use-unsaved-buffers-and-report-metadata) | Documents: ranged reads use unsaved buffers and report metadata | P0 | positive | FX-CONTRACTS |
| [S05-C003](#s05-c003--documents-solution-search-finds-a-known-source-line) | Documents: solution search finds a known source line | P0 | positive | FX-CONTRACTS |
| [S05-011](#s05-011--references-right-after-a-solution-opened-are-never-silently-empty) | References right after a solution opened are never silently empty | P1 | positive | FX-CONSOLE |
| [S05-012](#s05-012--diagnostics-right-after-a-solution-opened-are-complete) | Diagnostics right after a solution opened are complete | P1 | positive | FX-CONSOLE |
| [S05-013](#s05-013--code-actions-right-after-a-solution-opened-are-offered) | Code actions right after a solution opened are offered | P1 | positive | FX-CONSOLE |
| [S05-C004](#s05-c004--documents-a-limited-search-with-a-line-anchor-reports-the-matches-it-left-out) | Documents: a limited search with a line anchor reports the matches it left out | P1 | positive | FX-CONTRACTS |
| [S05-C005](#s05-c005--documents-a-limited-search-keeps-its-matches-whatever-the-next-file-holds) | Documents: a limited search keeps its matches whatever the next file holds | P1 | positive | FX-CONTRACTS |
| [S05-C006](#s05-c006--documents-a-folder-that-cannot-be-read-does-not-end-the-search) | Documents: a folder that cannot be read does not end the search | P1 | positive | FX-CONTRACTS |
| [S05-C007](#s05-c007--document-symbols-each-has-a-name-a-kind-and-a-full-path) | Document symbols: each has a name, a kind and a full path | P2 | positive | FX-CONSOLE |
| [S05-C008](#s05-c008--documents-an-open-document-shows-what-another-program-saved) | Documents: an open document shows what another program saved | P0 | positive | FX-CONTRACTS |
| [S05-C009](#s05-c009--documents-unsaved-changes-outlive-a-change-by-another-program) | Documents: unsaved changes outlive a change by another program | P0 | positive | FX-CONTRACTS |
| [S05-C010](#s05-c010--documents-both-searches-obey-their-options) | Documents: both searches obey their options | P1 | positive | FX-CONTRACTS |

### S05-001 — Open, list, activate, read and close a document

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_open` | `{"path": "${fx.program}"}` | opened |
| 2 | `document_list` | — | contains Program.cs |
| 3 | `document_active` | — | Program.cs |
| 4 | `document_read` | `{"path": "${fx.program}", "startLine": 1, "lineCount": 20}` | matches disk lines 1-20 |
| 5 | `document_close` | `{"path": "${fx.program}"}` | closed |

**Expected result**: Reads return exact disk text and positions.

**Independent oracle**: Read the file from disk.

### S05-002 — Outline and document symbols

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_outline` | `{"documentPath": "${fx.program}"}` | types and members with lines |
| 2 | `code_document_symbols` | `{"documentPath": "${fx.program}"}` | symbols with ranges |

**Expected result**: Every declared member appears with its correct line.

**Independent oracle**: Roslyn parse of the file.

### S05-003 — Definition, implementation, references

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_go_to_definition` | `{"documentPath": "${fx.program}", "line": "${fx.callLine}", "column": "${fx.callColumn}"}` | declaration location |
| 2 | `code_go_to_implementation` | `{"documentPath": "${fx.interfaceFile}", "line": "${fx.interfaceLine}", "column": "${fx.interfaceColumn}"}` | implementations |
| 3 | `find_implementations` | `{"documentPath": "${fx.interfaceFile}", "line": "${fx.interfaceLine}", "column": "${fx.interfaceColumn}"}` | same set |
| 4 | `code_find_references` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}"}` | all reference locations |

**Expected result**: Locations are exact file:line:column.

**Independent oracle**: Grep for the symbol.

### S05-004 — Workspace symbols and symbol context

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `code_workspace_symbols` | `{"query": "${fx.searchText}", "maxResults": 20}` | type found |
| 2 | `symbol_context` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}", "contextLines": 3}` | symbol kind and surrounding lines |

**Expected result**: Symbol search finds the type and context lines match disk.

### S05-005 — Call hierarchy both directions

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `call_hierarchy_get` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}", "direction": "incoming", "maxDepth": 2}` | callers |
| 2 | `call_hierarchy_get` | `{"documentPath": "${fx.program}", "line": "${fx.declLine}", "column": "${fx.declColumn}", "direction": "outgoing", "maxDepth": 2}` | callees |

**Expected result**: Callers/callees match source.

### S05-006 — Find in files and editor find

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_in_files` | `{"query": "${fx.searchText}", "filePattern": "*.cs", "maxResults": 50, "contextLines": 1}` | every occurrence |
| 2 | `find_in_files` | `{"query": "Debugger\\w+", "useRegex": true}` | regex matches |
| 3 | `editor_find` | `{"query": "Main", "path": "${fx.program}", "wholeWord": true, "matchCase": true}` | matches in the document |

**Expected result**: Counts equal a ripgrep oracle.

**Independent oracle**: rg over the fixture root.

### S05-007 — Open relevant files

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `open_relevant_files` | `{"paths": ["${fx.program}", "${fx.interfaceFile}"]}` | both opened |
| 2 | `document_list` | — | both listed |

**Expected result**: Requested files open; missing paths reported.

### S05-008 — Duplicate file names and Unicode paths

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-PATHS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_read` | `{"path": "${fx.sharedA}"}` | ProjectA's file: namespace ProjectA; Name => "ProjectA" |
| 2 | `document_read` | `{"path": "${fx.sharedB}"}` | ProjectB's file: namespace ProjectB; Name => "ProjectB" |
| 3 | `document_read` | `{"path": "${fx.unicodeFile}"}` | the file under the Cyrillic/CJK folder and file name is read; its path is echoed unchanged |

**Expected result**: Same-name files are never confused.

### S05-009 — Read boundaries

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_read` | `{"path": "${fx.program}", "startLine": 0}` | rejected: lines are 1-based; buffer and disk unchanged |
| 2 | `document_read` | `{"path": "${fx.program}", "startLine": 100000}` | empty text with lineCount 0 past EOF; buffer and disk unchanged |
| 3 | `document_read` | `{"path": "Missing/File.cs"}` | not-found error |

**Expected result**: Invalid ranges and missing files are actionable.

### S05-010 — VB and F# navigation

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb, fsharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_outline` | `{"documentPath": "${fx.vbFile}"}` | VB members |
| 2 | `code_go_to_definition` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbCallLine}", "column": "${fx.vbCallColumn}"}` | VB declaration |
| 3 | `document_outline` | `{"documentPath": "${fx.fsFile}"}` | F# members or documented boundary |

**Expected result**: Language services work per language or report a precise boundary.

### S05-C001 — Current contracts: paged live document

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S05_Navigation/DocumentContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/DocumentContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Missing: a bounded first page with a same-line continuation.
- Paged document reconstruction changed the live buffer text.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S05-C002 — Documents: ranged reads use unsaved buffers and report metadata

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S05_Navigation/DocumentContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/DocumentContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Range did not read the unsaved buffer.
- Range metadata is incorrect.
- Default read no longer returns the complete document.
- Range was not clamped at EOF.
- Unsaved range test changed disk.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S05-C003 — Documents: solution search finds a known source line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S05_Navigation/SearchContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SearchContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- The search marker is missing from the fixture on disk.
- The search does not find the marker line of Program.cs.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S05-011 — References right after a solution opened are never silently empty

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `code_find_references`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S05_Navigation/SymbolTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SymbolTests.cs) |

**Procedure**

1. Close and open the solution, and ask for the references of a symbol at once.
2. Ask again until the solution has loaded. Repeat 3 times, or 20 in the long form.

**Expected result**: The first answer has the references or is an error. It is never an empty success.

### S05-012 — Diagnostics right after a solution opened are complete

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `document_diagnostics`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S05_Navigation/EarlyAnswerTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/EarlyAnswerTests.cs) |

**Procedure**

1. Add a class with one compile error to the program.
2. Close and open the solution, and ask for the document's diagnostics at once. Repeat 3 times.

**Expected result**: The first answer has exactly the one error (CS0246) or is an error itself.

### S05-013 — Code actions right after a solution opened are offered

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `code_actions_list`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S05_Navigation/EarlyAnswerTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/EarlyAnswerTests.cs) |

**Procedure**

1. Close and open the solution, and ask for the code actions of a marked number at once. Repeat 3 times.

**Expected result**: The first answer offers the "Convert number" action or is an error.

### S05-C004 — Documents: a limited search with a line anchor reports the matches it left out

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `find_in_files` |
| Execution | auto |
| C# test | [S05_Navigation/SearchLimitContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SearchLimitContractTests.cs) |

**Procedure**

1. Search two files with patterns that use `^` and `$`.
2. Repeat the search with `maxResults: 1`.

**Expected result**: The full search finds both lines. The limited one reports `truncated`.

### S05-C005 — Documents: a limited search keeps its matches whatever the next file holds

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `find_in_files` |
| Execution | auto |
| C# test | [S05_Navigation/SearchLimitContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SearchLimitContractTests.cs) |

**Procedure**

1. Put a match in the first file, and 40,000 blank lines that make the pattern slow in the second.
2. Search with and without `maxResults: 1`.

**Expected result**: Both searches return the match.

### S05-C006 — Documents: a folder that cannot be read does not end the search

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `find_in_files` |
| Execution | auto |
| C# test | [S05_Navigation/SearchLimitContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SearchLimitContractTests.cs) |

**Procedure**

1. Put a match in a folder and another in a subfolder that the user may not read.
2. Search the folder.

**Expected result**: The call works and returns the match it could read.

### S05-C007 — Document symbols: each has a name, a kind and a full path

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `code_document_symbols` |
| Execution | auto |
| C# test | [S05_Navigation/SymbolLabelTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SymbolLabelTests.cs) |

**Procedure**

1. List the symbols of a program that has anonymous types.

**Expected result**: Each symbol has a name, a kind and its full `path:line:column`.

### S05-C008 — Documents: an open document shows what another program saved

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_open`, `document_read`, `editor_find` |
| Execution | auto |
| C# test | [S05_Navigation/ChangedOnDiskContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/ChangedOnDiskContractTests.cs) |

**Procedure**

1. Open a document without unsaved changes.
2. Write another text to its file from outside Visual Studio, and read and search the document.

**Expected result**: Within 15 seconds, both tools see the new text.

### S05-C009 — Documents: unsaved changes outlive a change by another program

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_read`, `document_write` |
| Execution | auto |
| C# test | [S05_Navigation/ChangedOnDiskContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/ChangedOnDiskContractTests.cs) |

**Procedure**

1. Change a document without saving it.
2. Write another text to its file from outside Visual Studio, and read the document.

**Expected result**: The document still has the unsaved text, and the file has the text of the other program. No dialog blocks the calls.

### S05-C010 — Documents: both searches obey their options

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `editor_find`, `find_in_files` |
| Execution | auto |
| C# test | [S05_Navigation/SearchOptionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S05_Navigation/SearchOptionContractTests.cs) |

**Procedure**

1. Write a file with one word in several spellings.
2. Search it with `editor_find` and `find_in_files`, with `matchCase`, `wholeWord` and `useRegex`, alone and together.
3. Search with `maxResults` 2, and with `contextLines` 1.

**Expected result**: Both tools find the same, expected lines. A limited search returns two matches and reports that it left some out. With context, a match shows exactly one line on each side.
