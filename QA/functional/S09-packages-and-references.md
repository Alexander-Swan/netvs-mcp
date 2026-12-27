# S09 Packages and references — functional cases

NuGet search/list/install/update/uninstall, restore.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S09-001](#s09-001--nuget-search-and-list) | NuGet search and list | P1 | positive | FX-CONSOLE |
| [S09-002](#s09-002--install-update-uninstall-a-pinned-package) | Install, update, uninstall a pinned package | P0 | positive | FX-CONSOLE |
| [S09-003](#s09-003--unknown-package-and-offline-restore) | Unknown package and offline restore | P1 | negative | FX-CONSOLE |
| [S09-004](#s09-004--packages-versions-of-central-package-management-are-listed) | Packages: versions of central package management are listed | P1 | positive | FX-CONSOLE |
| [S09-C001](#s09-c001--packages-one-broken-file-of-versions-does-not-hide-the-other-projects) | Packages: one broken file of versions does not hide the other projects | P1 | positive | FX-CONTRACTS |
| [S09-C002](#s09-c002--packages-central-versions-that-are-not-in-use-are-not-reported) | Packages: central versions that are not in use are not reported | P2 | positive | FX-CONTRACTS |
| [S09-C003](#s09-c003--restore-ends-although-its-worker-processes-live-on) | Restore: ends although its worker processes live on | P0 | positive | FX-FULL |

### S09-001 — NuGet search and list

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
| 1 | `nuget_search` | `{"query": "Newtonsoft.Json", "maxResults": 5}` | package with versions |
| 2 | `nuget_list` | `{"projectName": "${fx.consoleProject}"}` | installed packages |

**Expected result**: Search hits the configured feed; list matches the project file.

### S09-002 — Install, update, uninstall a pinned package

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
| 1 | `nuget_install` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core", "version": "2.14.1"}` | installed |
| 2 | `nuget_update` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core", "version": "3.0.1"}` | updated |
| 3 | `nuget_uninstall` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core"}` | removed |
| 4 | `package_restore` | `{"projectName": "${fx.consoleProject}"}` | restored |

**Expected result**: The project file reflects each step and is restored at the end; no silent revert.

**Independent oracle**: Read .csproj after each step.

**Cleanup**: Restore .csproj and rebuild. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S09-003 — Unknown package and offline restore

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
| 1 | `nuget_install` | `{"projectName": "${fx.consoleProject}", "packageId": "No.Such.Package.QA"}` | rejected |

**Expected result**: Nothing is written to the project.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S09-004 — Packages: versions of central package management are listed

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `nuget_list`, `project_dependencies`, `solution_add_project` |
| Execution | auto |
| C# test | [S09_Packages/CentralVersionsContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S09_Packages/CentralVersionsContractTests.cs) |

**Procedure**

1. Add a project that uses central package management: a plain version, one from a property and one override.
2. Call `nuget_list` and `project_dependencies`.

**Expected result**: Both list the version that applies to each of the three packages.

### S09-C001 — Packages: one broken file of versions does not hide the other projects

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `nuget_list`, `solution_add_project` |
| Execution | auto |
| C# test | [S09_Packages/PackageVersionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S09_Packages/PackageVersionContractTests.cs) |

**Procedure**

1. Add two projects, one of them next to a broken `Directory.Packages.props`.
2. List the packages of the solution.

**Expected result**: The packages of the other project are listed.

### S09-C002 — Packages: central versions that are not in use are not reported

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `nuget_list`, `solution_add_project` |
| Execution | auto |
| C# test | [S09_Packages/PackageVersionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S09_Packages/PackageVersionContractTests.cs) |

**Procedure**

1. Add a project next to central versions that are not turned on.
2. List its packages.

**Expected result**: The package is listed without the central version, which NuGet ignores.

### S09-C003 — Restore: ends although its worker processes live on

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `package_restore` |
| Execution | auto |
| C# test | [S09_Packages/ColdRestoreTests.cs](../E2E/NetVsMcp.E2E.Tests/S09_Packages/ColdRestoreTests.cs) |

**Procedure**

1. Restore with worker processes that live on after the restore.

**Expected result**: `package_restore` works and returns within its limit, while the workers still run.
