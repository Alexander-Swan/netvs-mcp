# S08 IDE windows, commands and tasks — functional cases

Windows/tool windows, commands, task list, selection, git context.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S08-001](#s08-001--window-list-and-activation) | Window list and activation | P1 | positive | FX-CONSOLE |
| [S08-002](#s08-002--execute-command) | Execute command | P1 | positive | FX-CONSOLE |
| [S08-003](#s08-003--task-list-add-check-remove-by-live-index) | Task list add, check, remove by live index | P1 | positive | FX-CONSOLE |
| [S08-004](#s08-004--git-context) | Git context | P1 | positive | FX-CONSOLE |
| [S08-C001](#s08-c001--windows-hiding-one-that-was-never-open-does-not-create-it) | Windows: hiding one that was never open does not create it | P2 | positive | FX-CONTRACTS |
| [S08-C002](#s08-c002--git-very-many-new-files-do-not-cost-the-answer) | Git: very many new files do not cost the answer | P2 | positive | FX-CONTRACTS |
| [S08-C003](#s08-c003--task-list-comment-and-user-tasks-name-their-priority-alike) | Task list: comment and user tasks name their priority alike | P2 | positive | FX-CONTRACTS |

### S08-001 — Window list and activation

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
| 1 | `window_list` | `{"includeObjectKind": true}` | captions and kinds |
| 2 | `window_activate` | `{"caption": "Solution Explorer"}` | activated |
| 3 | `toolwindow_show` | `{"caption": "Error List"}` | shown |
| 4 | `toolwindow_hide` | `{"caption": "Error List"}` | hidden |
| 5 | `toolwindow_show` | `{"objectKind": "{34E76E81-EE4A-11D0-AE2E-00A0C90FFFC3}"}` | shown by kind |

**Expected result**: Windows open/close as requested.

**Independent oracle**: window_list after each step.

### S08-002 — Execute command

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
| 1 | `execute_command` | `{"commandName": "View.SolutionExplorer"}` | executed |
| 2 | `execute_command` | `{"commandName": "No.Such.Command"}` | rejected |

**Expected result**: Valid commands run; unknown ones fail clearly.

### S08-003 — Task list add, check, remove by live index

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
| 1 | `task_list_add` | `{"description": "QA task", "priority": "high"}` | added |
| 2 | `task_list_get` | `{"includeUserTasks": true}` | index of QA task — capture: index |
| 3 | `task_list_set_checked` | `{"index": "${index}", "checked": true}` | checked |
| 4 | `task_list_remove` | `{"index": "${index}"}` | removed |

**Expected result**: Only the test task changes.

**Independent oracle**: task_list_get before/after.

**Cleanup**: Remove test tasks only.

### S08-004 — Git context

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
| 1 | `git_context` | `{"maxFiles": 50}` | branch and changed files |

**Expected result**: Matches git status of the fixture root.

**Independent oracle**: git status --short.

### S08-C001 — Windows: hiding one that was never open does not create it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `toolwindow_hide`, `window_list` |
| Execution | auto |
| C# test | [S08_Ide/WindowContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S08_Ide/WindowContractTests.cs) |

**Procedure**

1. Choose a tool window that was never open.
2. Hide it.

**Expected result**: The window list has no new window.

### S08-C002 — Git: very many new files do not cost the answer

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `git_context` |
| Execution | auto |
| C# test | [S08_Ide/GitContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S08_Ide/GitContractTests.cs) |

**Procedure**

1. Create a repository with thousands of new files.
2. Call `git_context` with `maxFiles: 10`.

**Expected result**: The call works and lists new files.

### S08-C003 — Task list: comment and user tasks name their priority alike

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `document_write`, `task_list_add`, `task_list_get` |
| Execution | auto |
| C# test | [S08_Ide/CommentTaskTests.cs](../E2E/NetVsMcp.E2E.Tests/S08_Ide/CommentTaskTests.cs) |

**Procedure**

1. Write a `TODO` comment and add a user task of medium priority.
2. Read the task list.

**Expected result**: Both tasks name their priority in the same way.
