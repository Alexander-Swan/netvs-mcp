# S04 Solution and projects — functional cases

Open/close, overview, project files, references, startup project, configuration.

22 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S04-001](#s04-001--solution-info-overview-and-project-list) | Solution info, overview and project list | P0 | positive | FX-FULL |
| [S04-002](#s04-002--close-and-reopen-the-solution) | Close and reopen the solution | P0 | positive | FX-CONSOLE |
| [S04-003](#s04-003--add-and-remove-a-project) | Add and remove a project | P1 | positive | FX-CONSOLE |
| [S04-004](#s04-004--add-and-remove-a-project-file) | Add and remove a project file | P1 | positive | FX-CONSOLE |
| [S04-005](#s04-005--project-references-by-name-relative-and-absolute-path) | Project references by name, relative and absolute path | P1 | positive | FX-FULL |
| [S04-006](#s04-006--reference-to-a-missing-file) | Reference to a missing file | P1 | negative | FX-FULL |
| [S04-007](#s04-007--startup-project-getset) | Startup project get/set | P1 | positive | FX-FULL |
| [S04-008](#s04-008--build-configuration-getset) | Build configuration get/set | P1 | positive | FX-CONSOLE |
| [S04-009](#s04-009--rapid-successive-project-changes) | Rapid successive project changes | P1 | state | FX-CONSOLE |
| [S04-C001](#s04-c001--references-a-project-file-in-another-encoding-keeps-its-text) | References: a project file in another encoding keeps its text | P1 | positive | FX-CONTRACTS |
| [S04-C002](#s04-c002--references-add-and-remove-change-nothing-else-in-the-project-file) | References: add and remove change nothing else in the project file | P1 | positive | FX-CONTRACTS |
| [S04-C003](#s04-c003--references-one-spelled-with-other-slashes-is-not-added-twice) | References: one spelled with other slashes is not added twice | P1 | positive | FX-CONTRACTS |
| [S04-C004](#s04-c004--references-any-path-that-adds-a-reference-also-removes-it) | References: any path that adds a reference also removes it | P1 | positive | FX-CONTRACTS |
| [S04-C005](#s04-c005--references-a-project-cannot-reference-itself) | References: a project cannot reference itself | P2 | positive | FX-CONTRACTS |
| [S04-C006](#s04-c006--references-the-first-one-gets-its-own-line-and-leaves-nothing-behind) | References: the first one gets its own line and leaves nothing behind | P2 | positive | FX-CONTRACTS |
| [S04-C007](#s04-c007--overview-only-projects-with-tests-are-test-projects) | Overview: only projects with tests are test projects | P1 | positive | FX-FULL |
| [S04-C008](#s04-c008--files-the-path-that-added-a-file-also-removes-it) | Files: the path that added a file also removes it | P1 | positive | FX-FULL |
| [S04-C009](#s04-c009--references-a-reference-and-a-file-added-right-after-it-are-both-kept) | References: a reference and a file added right after it are both kept | P1 | positive | FX-CONTRACTS |
| [S04-C010](#s04-c010--projects-an-unknown-project-is-the-callers-mistake) | Projects: an unknown project is the caller's mistake | P1 | negative | FX-CONTRACTS |
| [S04-C011](#s04-c011--projects-a-file-outside-every-project-adds-none) | Projects: a file outside every project adds none | P2 | positive | FX-FULL |
| [S04-C012](#s04-c012--references-removing-one-keeps-those-whose-names-start-with-it) | References: removing one keeps those whose names start with it | P1 | positive | FX-CONTRACTS |
| [S04-C013](#s04-c013--files-adding-a-file-twice-is-refused-without-a-dialog) | Files: adding a file twice is refused without a dialog | P1 | negative | FX-FULL |
| [S04-C014](#s04-c014--solutions-a-sln-file-and-a-solution-filter-are-opened-and-built) | Solutions: a .sln file and a solution filter are opened and built | P1 | positive | FX-CONTRACTS |

### S04-001 — Solution info, overview and project list

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_info` | — | path and project count |
| 2 | `solution_overview` | — | project names and solution-relative paths match the solution file; compact rows need not repeat framework/type metadata |
| 3 | `project_list` | — | names match the .slnx |
| 4 | `project_info` | `{"projectName": "${fx.consoleProject}"}` | the requested project identity, full path, loaded state and output file match disk |
| 5 | `project_dependencies` | `{"projectName": "${fx.consoleProject}"}` | targetFrameworks, project references and packages match the project XML |

**Expected result**: IDE view matches the solution and project files.

**Independent oracle**: Parse .slnx/.csproj from disk.

### S04-002 — Close and reopen the solution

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
| 1 | `solution_close` | — | closed |
| 2 | `solution_open` | `{"path": "${fx.solutionPath}"}` | reopened |
| 3 | `solution_info` | — | same solution |

**Expected result**: Session stays registered across close/open.

### S04-003 — Add and remove a project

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
| 1 | fixture action | — | dotnet new classlib -o ${run.root}/Scratch -n Scratch -f net10.0 (a project outside the solution); save the .slnx bytes as the baseline |
| 2 | `solution_add_project` | `{"projectPath": "${run.root}/Scratch/Scratch.csproj"}` | added |
| 3 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |
| 4 | `solution_remove_project` | `{"projectName": "Scratch"}` | removed |
| 5 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |

**Expected result**: Solution file returns byte-identical to its baseline.

**Independent oracle**: Diff .slnx against baseline.

**Cleanup**: Restore .slnx baseline. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S04-004 — Add and remove a project file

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
| 1 | `project_add_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/QaAdded.cs"}` | added |
| 2 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |
| 3 | `project_remove_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/QaAdded.cs"}` | removed |
| 4 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |

**Expected result**: Disk XML and reloaded IDE agree after each step.

**Independent oracle**: Read the .csproj and project_info.

**Cleanup**: Restore .csproj. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S04-005 — Project references by name, relative and absolute path

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | added by solution project name |
| 2 | `project_remove_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | removed |
| 3 | `project_add_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProjectRelativeToTests}", "referenceType": "project"}` | added by relative path |
| 4 | `project_remove_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProjectRelativeToTests}", "referenceType": "project"}` | removed |

**Expected result**: Add followed by remove leaves the project file byte-identical.

**Independent oracle**: Diff .csproj.

**Cleanup**: Restore .csproj. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S04-006 — Reference to a missing file

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_reference` | `{"projectName": "${fx.testsProject}", "reference": "../Missing/Missing.csproj", "referenceType": "project"}` | rejected |

**Expected result**: No change to the project file.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S04-007 — Startup project get/set

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_get` | — | current startup — capture: startup, startup=..projects.[0] |
| 2 | `startup_project_set` | `{"projectName": "${fx.winformsProject}"}` | changed |
| 3 | `startup_project_get` | — | ${fx.winformsProject} |
| 4 | `startup_project_set` | `{"projectName": "${startup}"}` | restored |

**Expected result**: Startup project round-trips.

**Cleanup**: Restore the startup project recorded with startup_project_get before the case, in the fixture's session.

### S04-008 — Build configuration get/set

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
| 1 | `build_configuration_get` | — | Debug\|Any CPU — capture: configuration |
| 2 | `build_configuration_set` | `{"configuration": "Release"}` | changed |
| 3 | `build_configuration_set` | `{"configuration": "${configuration}"}` | restored |
| 4 | `build_configuration_set` | `{"configuration": "NoSuchConfig"}` | rejected |

**Expected result**: Configuration changes apply and invalid names are rejected.

### S04-009 — Rapid successive project changes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/A.cs"}` | — |
| 2 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |
| 3 | `project_add_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/B.cs"}` | — |
| 4 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |
| 5 | `project_remove_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/A.cs"}` | — |
| 6 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |
| 7 | `project_remove_file` | `{"projectName": "${fx.consoleProject}", "filePath": "${run.root}/B.cs"}` | — |
| 8 | `execute_command` | `{"commandName": "File.SaveAll"}` | persist the owned solution/project metadata before the independent disk XML checkpoint |

**Expected result**: No change is reverted by a stale IDE model save.

**Independent oracle**: Disk XML after each step.

**Cleanup**: Restore .csproj. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S04-C001 — References: a project file in another encoding keeps its text

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference`, `project_remove_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project whose file is ISO-8859-1 and has `Café Zürich` in it.
2. Add a project reference to it.

**Expected result**: The text keeps its letters, and the file can still be read with the encoding it names.

### S04-C002 — References: add and remove change nothing else in the project file

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference`, `project_remove_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project with unusual quotes, spacing and line breaks.
2. Add a project reference, then remove it.

**Expected result**: Adding changes no other line. After removing, the file is byte for byte what it was.

### S04-C003 — References: one spelled with other slashes is not added twice

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. LiveFixture already references NoSymbolsFixture, spelled with a forward slash.
2. Add the same reference again.

**Expected result**: The project file still has one reference.

### S04-C004 — References: any path that adds a reference also removes it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference`, `project_remove_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project that references NoSymbolsFixture.
2. Remove the reference by a short path, a relative path with backslashes and a full path, starting from the same file each time.

**Expected result**: Each spelling removes the reference.

### S04-C005 — References: a project cannot reference itself

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a reference from NoSymbolsFixture to itself.

**Expected result**: The call is refused, and the project file is unchanged.

### S04-C006 — References: the first one gets its own line and leaves nothing behind

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_add_reference`, `project_remove_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project without references.
2. Add its first project reference, then remove it.

**Expected result**: The reference gets an indented `ItemGroup` of its own. After removing, the file is byte for byte what it was.

### S04-C007 — Overview: only projects with tests are test projects

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `solution_overview` |
| Execution | auto |
| C# test | [S04_Projects/ProjectPathTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ProjectPathTests.cs) |

**Procedure**

1. The run's folder has "test" in its path.
2. Call `solution_overview`.

**Expected result**: Only QaTests is listed as a test project.

### S04-C008 — Files: the path that added a file also removes it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `project_add_file`, `project_remove_file` |
| Execution | auto |
| C# test | [S04_Projects/ProjectPathTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ProjectPathTests.cs) |

**Procedure**

1. Add `QaConsole/QaRelative.txt` to QaConsole by its relative path.
2. Remove it by the same path.

**Expected result**: The path that added the file also removes it.

### S04-C009 — References: a reference and a file added right after it are both kept

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `execute_command`, `project_add_file`, `project_add_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project without references.
2. Three times in a row: add an assembly reference, add a file from outside the project's folder right away, and save all.

**Expected result**: After each round the project file has every reference and file added so far.

### S04-C010 — Projects: an unknown project is the caller's mistake

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_project`, `project_add_file`, `project_add_reference`, `project_dependencies`, `project_info`, `project_remove_file`, `project_remove_reference`, `solution_remove_project`, `startup_project_set` |
| Execution | auto |
| C# test | [S04_Projects/UnknownProjectContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/UnknownProjectContractTests.cs) |

**Procedure**

1. Call each tool with the name of a project that the solution does not have.

**Expected result**: Every call is refused as an invalid request that names the project, not as a fault in Visual Studio.

### S04-C011 — Projects: a file outside every project adds none

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `document_close`, `document_open`, `project_list` |
| Execution | auto |
| C# test | [S04_Projects/MiscellaneousFilesTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/MiscellaneousFilesTests.cs) |

**Procedure**

1. Read `project_list`.
2. Open a file of the solution folder that belongs to no project, and read `project_list` again.

**Expected result**: Both lists have the same projects, without Miscellaneous Files.

### S04-C012 — References: removing one keeps those whose names start with it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `project_remove_reference`, `solution_add_project` |
| Execution | auto |
| C# test | [S04_Projects/ReferenceFileContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ReferenceFileContractTests.cs) |

**Procedure**

1. Add a project that references the assemblies System, System.Core and System.Xml.
2. Remove the reference `System`.

**Expected result**: System.Core and System.Xml are still referenced.

### S04-C013 — Files: adding a file twice is refused without a dialog

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `project_add_file` |
| Execution | auto |
| C# test | [S04_Projects/ProjectPathTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/ProjectPathTests.cs) |

**Procedure**

1. Add a file from outside the folder of QaConsole.
2. Add the same file again.

**Expected result**: The second call is refused as an invalid request that says the file is already in the project. No dialog opens.

### S04-C014 — Solutions: a .sln file and a solution filter are opened and built

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_solution`, `find_in_files`, `project_list`, `solution_info`, `solution_open` |
| Execution | auto |
| C# test | [S04_Projects/SolutionFormatContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S04_Projects/SolutionFormatContractTests.cs) |

**Procedure**

1. Open a `.slnf` file that names one of the two projects of a `.sln` file. List the projects, search the solution and build it.
2. Do the same with the `.sln` file.

**Expected result**: With the filter, the other project is listed as not loaded, and it is neither searched nor built. With the `.sln` file, both projects are.
