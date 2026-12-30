# Building

```json
build_solution({ "waitForBuildToFinish": false, "sessionId": "..." })
build_project({ "projectName": "NetVsMcp.Broker", "waitForBuildToFinish": true, "sessionId": "..." })
rebuild_solution({ "waitForBuildToFinish": true, "sessionId": "..." })
clean_solution({ "sessionId": "..." })
build_cancel({ "sessionId": "..." })
build_status({ "sessionId": "..." })
build_configuration_get({ "sessionId": "..." })
build_configuration_set({ "configuration": "Release", "platform": "Any CPU", "sessionId": "..." })
```

`build_solution` defaults to fire-and-forget. `build_project` and `rebuild_solution` default to waiting. Pass `waitForBuildToFinish` explicitly when the distinction matters.

After `build_solution({ "waitForBuildToFinish": false, "sessionId": "..." })`, use `build_status`, `errors_list`, or output tools to check progress and results. Waiting builds use IDE build-completion events; canceling a wait alone does not prove that the build stopped. Use `build_cancel` when cancellation is intended, then inspect status: once the build has ended, its `outcome` is `canceled`. A build that Visual Studio ends without completion events (canceled during package restore, or nothing to build) is completed from the IDE's idle build state within a few seconds, so status never stays `accepted` or `running` while Visual Studio is idle.

`build_status.state` mirrors Visual Studio `SolutionBuild.BuildState`; `lastBuildInfo` is the number of projects that failed in the last completed build, not the number of errors; do not interpret it for a canceled build. Before the first build in a Visual Studio session, `build_status` fails because there is nothing to report.

Use `build_and_get_errors({ "includeWarnings": true, "maxItems": 200, "sessionId": "..." })` for build status and diagnostics from that build’s Output pane: `build`, and `errors`/`warnings` with `description` and `position`. The tool clears the Build pane before starting when accessible. Check `truncated` for omitted rows and `diagnosticsUnavailable` when fresh output could not be read or attributed. `errors_list` separately reads the IDE’s mixed Error List.
