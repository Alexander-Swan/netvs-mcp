# Solutions, Projects, Files, And References

Use `solution_info` for basic state and `solution_overview` for solution info, projects, startup project and heuristic test-project detection together.

```json
solution_info({ "sessionId": "..." })
solution_overview({ "sessionId": "..." })
solution_open({ "path": "D:\\Work\\App\\App.sln", "sessionId": "..." })
solution_close({ "sessionId": "..." })
project_list({ "sessionId": "..." })
project_info({ "projectName": "App.Core", "sessionId": "..." })
startup_project_get({ "sessionId": "..." })
startup_project_set({ "projectName": "App.Web", "sessionId": "..." })
solution_add_project({ "projectPath": "D:\\Work\\App\\App.Core\\App.Core.csproj", "sessionId": "..." })
solution_remove_project({ "projectName": "App.Core", "sessionId": "..." })
```

`solution_info` returns `no solution open` when nothing is loaded. `solution_add_project` needs an existing project file. `solution_remove_project` keeps the project's files on disk. Both return the project's information.

Use the Solution Explorer display name; if ambiguous, use `project_list`'s unique name.

`project_add_file` requires an existing file. `project_remove_file` removes the project item but does not delete the file from disk.

SDK-style projects can include new files automatically. Inspect project membership before adding; an already-included file is rejected. Project information includes available `language`, evaluated `targetFramework`/multi-target frameworks and `outputType`; unavailable fields may be omitted. After opening or closing a solution by `sessionId`, refresh its solution identity before continuing with solution-based routes.

`project_add_reference` and `project_remove_reference` accept `referenceType: "assembly"` or `"project"`. For a project reference, `reference` is a solution project name or a project file path (absolute, relative to the referencing project, or relative to the solution); a reference that resolves to no existing project file is rejected. Confirm before changing references unless explicitly requested.
