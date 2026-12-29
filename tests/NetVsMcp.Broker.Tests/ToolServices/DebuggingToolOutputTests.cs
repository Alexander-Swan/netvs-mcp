using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Testing;

namespace NetVsMcp.Broker.Tests.ToolServices;

public sealed class DebuggingToolOutputTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [Fact]
    public void TracepointSetReturnsExactNameAndToolsExposeOneSessionSelector()
    {
        var (node, _) = Output("tracepoint_set", new BreakpointInfo("exact trace name", "Order.cs", 42, 1, null, null, true));
        Assert.Equal("exact trace name", node!.GetValue<string>());
        var expected = new[] { "tracepoint_set", "tracepoint_data", "tracepoint_data_clear", "tracepoint_remove" };
        var methods = BrokerToolService.ToolMethods.Where(m => expected.Contains(m.GetCustomAttribute<McpServerToolAttribute>()?.Name)).ToArray();
        Assert.Equal(4, methods.Length);
        foreach (var method in methods)
        {
            Assert.Single(method.GetParameters(), p => p.Name == "session");
            Assert.DoesNotContain(method.GetParameters(), p => p.Name is "sessionId" or "solutionName" or "solutionPath");
        }
    }

    [Theory]
    [InlineData("debug_continue")]
    [InlineData("debug_step")]
    public void ContinueAndStepReturnTheStopLocationBesideTheState(string tool)
    {
        var stopped = new DebuggerStateInfo("dbgBreakMode", BreakReason: "breakpoint", Outcome: "stopped", Generation: 1, StopId: "next");
        var (top, _) = Output(tool, stopped with { StoppedAt = new("App.Program.Main", "App/Program.cs", 32, 9, 1, true) });
        Assert.Equal("App/Program.cs:32:9", top!["location"]!.GetValue<string>());
        Assert.Equal("App.Program.Main", top["function"]!.GetValue<string>());
        Assert.Null(top["frameIndex"]);
        Assert.Null(top["stoppedAt"]);
        Assert.Equal("next", top["stopId"]!.GetValue<string>());

        var (caller, _) = Output(tool, stopped with { StoppedAt = new("App.Program.Main", "App/Program.cs", 40, 0, 4) });
        Assert.StartsWith("App/Program.cs:40:", caller!["location"]!.GetValue<string>());
        Assert.Equal(4, caller["frameIndex"]!.GetValue<int>());

        var (native, _) = Output(tool, stopped with { StoppedAt = new("ntdll.dll!NtWaitForSingleObject", null, 0, 0, 1) });
        Assert.Null(native!["location"]);
        Assert.Equal("ntdll.dll!NtWaitForSingleObject", native["function"]!.GetValue<string>());

        var (unread, _) = Output(tool, stopped);
        Assert.Null(unread!["location"]);
        Assert.Null(unread["function"]);
    }

    [Fact]
    public void TracepointResultsPreserveCursorCollectionStatusAndMessageEvidence()
    {
        var (node, result) = Output("tracepoint_data", new TracepointResultsResult("exact name", "disabled",
            [new(42, 3, "file={value}\nsecond line", true)], 42, true, true, "Best effort"));
        Assert.False(result.IsError == true);
        Assert.Equal("disabled", node!["collectionStatus"]!.GetValue<string>());
        Assert.Equal(42, node["nextSequence"]!.GetValue<long>());
        Assert.True(node["truncated"]!.GetValue<bool>());
        Assert.True(node["hasMore"]!.GetValue<bool>());
        Assert.Equal("file={value}\nsecond line", node["records"]![0]!["message"]!.GetValue<string>());
        Assert.True(node["records"]![0]!["messageTruncated"]!.GetValue<bool>());
        Assert.Null(node["value"]);
    }

    [Fact]
    public void TracepointResultsExposeUsageAttributionAndObservationFailure()
    {
        var (node, _) = Output("tracepoint_data", new TracepointResultsResult(null, "unavailable",
            [new(1, 2, "price=42", false, "point", "pricing", @"C:\Repo\Order.cs", 42)],
            1, false, false, "Collection note", GroupName: "pricing", RetainedRecords: 1, MatchingRecords: 1,
            CollectionError: "The Debug pane does not expose text-buffer events."));
        Assert.Equal("pricing", node!["records"]![0]!["groupName"]!.GetValue<string>());
        Assert.Contains("Order.cs:42:", node["records"]![0]!["location"]!.GetValue<string>());
        Assert.Null(node["capacity"]);
        Assert.Equal(1, node["retainedRecords"]!.GetValue<int>());
        Assert.Contains("text-buffer events", node["collectionError"]!.GetValue<string>());
    }

    [Fact]
    public void TracepointResultsPreserveThreadAndEvaluationEvidenceWithoutInternalIds()
    {
        var (node, _) = Output("tracepoint_data", new TracepointResultsResult(null, "collecting",
            [new(1, 2, "<error: unknown variable>", false, ProcessId: 42, ThreadId: 7, EvaluationError: "unknown variable")],
            1, false, false, "Collection note"));
        var record = node!["records"]![0]!;
        Assert.Equal(42, record["processId"]!.GetValue<int>());
        Assert.Equal(7, record["threadId"]!.GetValue<int>());
        Assert.Equal("unknown variable", record["evaluationError"]!.GetValue<string>());
        Assert.Null(record["nativeBinding"]); Assert.Null(record["nativeBindingStatus"]);
    }

    [Theory]
    [InlineData("thread_switch")]
    [InlineData("thread_set_frozen")]
    [InlineData("watch_remove")]
    [InlineData("process_detach")]
    [InlineData("process_terminate")]
    public void SuccessfulCommandsReturnTrueWithoutState(string tool)
    {
        var (node, result) = Output(tool, new { success = true, message = "Completed", state = new { mode = "dbgBreakMode" } });
        Assert.True(node!.GetValue<bool>());
        Assert.Null(result.StructuredContent);
        Assert.False(result.IsError == true);
    }

    [Fact]
    public void SafeEditApprovalSeparatesUnsavedSuccessFromFailure()
    {
        var (saved, successful) = Output("edit_approve", new EditDecisionResult(true, null, "edit-1", true,
            null, new DocumentMutationResult(true, null, null, false, 5)));
        Assert.False(saved!.GetValue<bool>());
        Assert.False(successful.IsError == true);

        var (error, failed) = Output("edit_approve", new EditDecisionResult(false, "Stale preview", "edit-1", false, null, null));
        Assert.True(failed.IsError);
        Assert.Equal("Stale preview", error!["error"]!.GetValue<string>());
    }

    [Fact]
    public void BatchTestRunReturnsSummaryInsteadOfResultRows()
    {
        var run = new TestOperationResult(true, "Test run completed.", [], [new("Example.Test", "Failed", null, "Failure")],
            RunId: "run-1", Outcome: "testsFailed", Counts: new(20, 1, 0, 0), FailureSample: [new("Example.Test", "Failure")]);
        var (node, _) = Output("test_run_and_get_results", new TestRunAndGetResultsResult(run, run));

        Assert.Equal("run-1", node!["runId"]!.GetValue<string>());
        Assert.Equal(20, node["counts"]!["passed"]!.GetValue<int>());
        Assert.Equal("Example.Test", node["failures"]![0]!["name"]!.GetValue<string>());
        Assert.Null(node["results"]);
    }

    [Fact]
    public void ModalEvidenceNeverBecomesSuccessTrue()
    {
        var (node, _) = Output("process_detach", new { success = true, state = new { mode = "dbgModalBlock", operation = new { operationId = "op-1" } } });
        Assert.Equal("dbgModalBlock", node!["state"]!["mode"]!.GetValue<string>());
    }

    [Fact]
    public void FailedOperationUsesMcpErrorAndPreservesRecoveryEvidence()
    {
        var (node, result) = Output("debug_hot_reload_apply", new { success = false, message = "Build failed", errors = new[] { new { file = "Main.cs", line = 4, column = 2, description = "; expected" } } });
        Assert.True(result.IsError);
        Assert.Equal("Build failed", node!["error"]!.GetValue<string>());
        Assert.Equal("Main.cs:4:2", node["errors"]![0]!["location"]!.GetValue<string>());
    }

    [Fact]
    public void WatchesDistinguishUnavailableFromFailureToAdd()
    {
        var (node, result) = Output("watch_add", new WatchOperationResult(true, true, null, new("missing", "Not in scope", null, false)));
        Assert.Equal("Not in scope", node!["$unavailable"]!.GetValue<string>());
        Assert.False(result.IsError == true);
        var (_, failed) = Output("watch_add", new WatchOperationResult(true, false, "Could not add", null));
        Assert.True(failed.IsError);
    }

    [Fact]
    public void LocalsKeepStringsAndDuplicateNamesWithoutDataLoss()
    {
        var state = new DebuggerStateInfo("dbgBreakMode", StopId: "s", Generation: 1);
        var (node, _) = Output("debug_get_locals", new LocalsResult(state,
            [new("a", "001", "int", true), new("order", "{Shop.Order}", "Shop.Order", true), new("bad", "Out of scope", null, false)]));
        Assert.Equal("001", node!["a"]!.GetValue<string>());
        Assert.Equal("{Shop.Order}", node["order"]!["$preview"]!.GetValue<string>());
        Assert.Equal("Out of scope", node["bad"]!["$error"]!.GetValue<string>());
        var (duplicates, _) = Output("debug_get_locals", new LocalsResult(state, [new("a", "1", null, true), new("a", "2", null, true)]));
        Assert.Equal(2, duplicates!.AsArray().Count);
    }

    [Fact]
    public void ModulesGroupProcessesAndOnlyShortenActuallyAdjacentPdbPaths()
    {
        var root = Path.Combine(Path.GetTempPath(), "OutputModules");
        ModuleInfo Module(int pid, string path, string? symbols, bool loaded, string status = "notLoaded") =>
            new(pid, new Guid(pid, 0, 0, new byte[8]), Guid.NewGuid(), Path.GetFileName(path), path, "1.0", 100, 500,
                loaded, status, symbols, "Search diagnostics");
        var (node, _) = Output("module_list", new ModuleListResult(true, null,
            [Module(10, Path.Combine(root, "App.dll"), Path.Combine(root, "App.pdb"), true),
             Module(10, Path.Combine(root, "Lib.dll"), "C:/Symbols/Lib.pdb", true),
             Module(20, Path.Combine(root, "Worker.dll"), null, false)]), Path.Combine(root, "App.slnx"));
        var processes = node!["processes"]!.AsArray();
        Assert.Equal(2, processes.Count);
        Assert.Equal(".pdb", processes[0]!["modules"]![0]!["symbols"]!.GetValue<string>());
        Assert.Equal("App.dll", processes[0]!["modules"]![0]!["path"]!.GetValue<string>());
        Assert.Equal("C:/Symbols/Lib.pdb", processes[0]!["modules"]![1]!["symbols"]!.GetValue<string>());
        Assert.Equal("notLoaded", processes[1]!["modules"]![0]!["symbols"]!.GetValue<string>());
        Assert.Null(processes[0]!["modules"]![0]!["processId"]);
        Assert.Null(processes[0]!["modules"]![0]!["size"]);
        Assert.Equal("Search diagnostics", processes[0]!["modules"]![0]!["symbolLoadInformation"]!.GetValue<string>());
    }

    [Fact]
    public void ExpansionReturnsPlainObjectAndPreservesContinuationWhenIncomplete()
    {
        var root = new DebugValueNode("order", "Order", "{Order}", true, [],
            [new("Id", "int", "10", true, [1], [], null, null), new("Total", "decimal", "100.01", true, [2], [], null, null)], null, null);
        var (node, _) = Output("debug_expand", new DebugExpansionResult(root, 3, 2, false));
        Assert.Equal("10", node!["Id"]!.GetValue<string>());
        Assert.Equal("100.01", node["Total"]!.GetValue<string>());
        Assert.Equal(2, node.AsObject().Count);
        var (partial, _) = Output("debug_expand", new DebugExpansionResult(root with { NextOffset = 2, TruncationReason = "maxChildren" }, 3, 2, false));
        Assert.Equal(2, partial!["$expansion"]!["continuations"]![0]!["nextOffset"]!.GetValue<int>());
        Assert.Null(partial["$expansion"]!["root"]);
        Assert.Equal("10", partial["$value"]!["Id"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("QaTests", true)]
    [InlineData("App.Test", true)]
    [InlineData("app-tests", true)]
    [InlineData("Contest", false)]
    [InlineData("LatestNews", false)]
    [InlineData("QaConsole", false)]
    public void ATestProjectIsKnownByItsNameNotItsFolder(string name, bool expected) => Assert.Equal(expected,
        NetVsMcp.Broker.Core.ToolServices.Projects.ProjectsToolService.IsLikelyTestProject(name, $"C:/repo/Tests/{name}/{name}.csproj"));

    [Fact]
    public void ToolsWithoutAProjectionLoseOnlyTheirWrapper()
    {
        var (node, _) = Output("solution_info", new { success = true, supported = true, path = "C:/App/App.slnx", isOpen = false,
            cleanup = new { success = true } }, "C:/App/App.slnx");
        Assert.Equal(["supported", "path", "isOpen", "cleanup"], node!.AsObject().Select(member => member.Key));
        Assert.Equal("C:/App/App.slnx", node["path"]!.GetValue<string>());

        var (failed, result) = Output("nuget_install", new { success = false, message = "Not found." });
        Assert.True(result.IsError);
        Assert.Equal("Not found.", failed!["error"]!.GetValue<string>());

        var (web, _) = Output("web_status", new { success = true });
        Assert.True(web!["value"]!["success"]!.GetValue<bool>());
    }

    [Theory]
    [InlineData("task_list_add", "added")]
    [InlineData("task_list_remove", "removed")]
    [InlineData("task_list_set_checked", "updated")]
    public void AChangedTaskIsOneWord(string tool, string word)
    {
        var (node, _) = Output(tool, new TaskListMutationResult(true, "Done."));
        Assert.Equal(word, node!.GetValue<string>());

        var (failed, result) = Output(tool, new TaskListMutationResult(false, "No editable user task item was found at index 9."));
        Assert.True(result.IsError);
        Assert.Equal("No editable user task item was found at index 9.", failed!["error"]!.GetValue<string>());
    }

    [Fact]
    public void AClosedSolutionIsOneWord()
    {
        var (closed, _) = Output("solution_close", new { isOpen = false, projectCount = 0 });
        Assert.Equal("closed", closed!.GetValue<string>());

        var (open, _) = Output("solution_close", new { isOpen = true, projectCount = 2 });
        Assert.True(open!["isOpen"]!.GetValue<bool>());
    }

    [Fact]
    public void AnOpenedSolutionDoesNotSayThatItIsOpen()
    {
        var solution = new { name = "App", path = "C:/App/App.slnx", isOpen = true, projectCount = 2 };

        foreach (var tool in new[] { "solution_open", "solution_info" })
        {
            var (opened, _) = Output(tool, solution);
            Assert.Equal(["name", "path", "projectCount"], opened!.AsObject().Select(member => member.Key));
        }

        var (none, _) = Output("solution_info", new { isOpen = false, projectCount = 0 });
        Assert.Equal("no solution open", none!.GetValue<string>());

        var (unsaved, _) = Output("solution_info", new { isOpen = false, projectCount = 1 });
        Assert.Equal(1, unsaved!["projectCount"]!.GetValue<int>());
    }

    [Fact]
    public void TasksAreAPlainArray()
    {
        var (tasks, _) = Output("task_list_get", new { items = new[] { new { index = 1, description = "Check" } } });
        Assert.Equal(1, Assert.Single(tasks!.AsArray())!["index"]!.GetValue<int>());
    }

    [Fact]
    public void AClosedInstanceIsOneWordAndAPendingCloseKeepsItsReason()
    {
        var (closed, _) = Output("vs_close_instance", new VsCloseInstanceResult(7, "exited", true));
        Assert.Equal("closed", closed!.GetValue<string>());

        var (pending, _) = Output("vs_close_instance", new VsCloseInstanceResult(7, "closePending", false, "Inspect save dialogs."));
        Assert.Equal("closePending", pending!["outcome"]!.GetValue<string>());
        Assert.Equal("Inspect save dialogs.", pending["message"]!.GetValue<string>());
    }

    [Fact]
    public void AnExecutedCommandIsJustTrueAndAFailedOneKeepsItsReason()
    {
        var (executed, _) = Output("execute_command", new ExecuteCommandResult(true, "File.SaveAll", null, "Command executed."));
        Assert.True(executed!.GetValue<bool>());

        var (failed, result) = Output("execute_command", new ExecuteCommandResult(false, "No.Such", null, "Not found."));
        Assert.True(result.IsError);
        Assert.Equal("No.Such", failed!["commandName"]!.GetValue<string>());
        Assert.Equal("Not found.", failed["error"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("document_write")]
    [InlineData("document_save")]
    [InlineData("editor_insert")]
    [InlineData("editor_replace")]
    public void AnEditNamesItsDocumentAndWhetherItIsSaved(string tool)
    {
        var document = new EditorDocumentInfo("A.cs", "C:/App/A.cs", "CSharp", true, false);
        var (edited, _) = Output(tool, new DocumentMutationResult(true, null, document, false, 4));
        Assert.True(JsonNode.DeepEquals(edited,
            JsonNode.Parse("""{"document":{"name":"A.cs","path":"C:/App/A.cs"},"saved":false}""")), edited!.ToJsonString());

        var (failed, _) = Output(tool, new DocumentMutationResult(false, "Unsaved changes.", document, false, 0));
        Assert.False(failed!["document"]!["isSaved"]!.GetValue<bool>());
    }

    [Fact]
    public void AFormattedDocumentHasOnlyItsNameAndPath()
    {
        var cleanup = new DocumentCleanupResult(true, true, null, new("A.cs", "C:/App/A.cs", "CSharp", true, false), false,
            "Edit.FormatDocument", false, "Not available.");
        var (cleaned, _) = Output("document_cleanup", cleanup);
        Assert.Equal(["name", "path"], cleaned!["document"]!.AsObject().Select(member => member.Key));
        Assert.Null(cleaned["supported"]);

        var (organized, _) = Output("format_and_organize", new FormatAndOrganizeResult(cleanup, "Done."));
        Assert.Equal(["name", "path"], organized!["cleanup"]!["document"]!.AsObject().Select(member => member.Key));
        Assert.Equal("Not available.", organized["cleanup"]!["importsMessage"]!.GetValue<string>());
        Assert.Null(organized["cleanup"]!["supported"]);
        Assert.Null(organized["cleanup"]!["success"]);
    }

    [Theory]
    [InlineData("window_activate")]
    [InlineData("toolwindow_show")]
    [InlineData("toolwindow_hide")]
    public void AWindowIsTheReplyItself(string tool)
    {
        var (window, _) = Output(tool, new ToolWindowResult(true, "Done.", new("Error List", "Tool", "{D7}", true, true)));
        Assert.Equal(["caption", "kind", "objectKind"], window!.AsObject().Select(member => member.Key));
    }

    [Fact]
    public void ConsoleInputIsJustTrueUnlessItWasTypedIntoAWindow()
    {
        var (written, _) = Output("console_send", new { supported = true, success = true, metadata = new { backend = "windows-console" } });
        Assert.True(written!.GetValue<bool>());

        var (typed, _) = Output("console_send", new { supported = true, success = true, metadata = new { backend = "sendkeys" } });
        Assert.Equal("sendkeys", typed!["metadata"]!["backend"]!.GetValue<string>());
    }

    [Fact]
    public void BreakpointGroupsPreserveTracepointsAndExactIdentifiers()
    {
        var bp = new BreakpointInfo("C:/App/Main.cs, line 10", "C:/App/Main.cs", 10, 1, "Main", "count > 0", true,
            "Print", "count={count}", true, GroupName: "Trace");
        var (node, _) = Output("breakpoint_group_list", new BreakpointGroupListResult(["Trace"], [bp]));
        var trace = node!["Trace"]![0]!;
        Assert.Equal(bp.Name, trace["name"]!.GetValue<string>());
        Assert.Equal("Print", trace["action"]!.GetValue<string>());
        Assert.True(trace["continueAfterAction"]!.GetValue<bool>());
        Assert.Equal("C:/App/Main.cs:10:1", trace["location"]!.GetValue<string>());
        Assert.Null(trace["groupName"]);
    }

    [Fact]
    public void DiagnosticsGroupBySeverityAndKeepDistinctSourcePositions()
    {
        var (node, _) = Output("errors_list", new ErrorListResult(
            [new("Missing ;", "Main.cs", 10, 2, "Error", "App"), new("Possible null", "Other.cs", 3, 8, "Warning", "App")]));
        Assert.Equal("Main.cs:10:2", node!["errors"]![0]!["position"]!.GetValue<string>());
        Assert.Equal("Possible null", node["warnings"]![0]!["description"]!.GetValue<string>());
        Assert.Null(node["errors"]![0]!["level"]);
        Assert.Null(node["messages"]);
    }

    [Fact]
    public void IdeDiagnosticsKeepSeverityInErrorListsAndBuildResults()
    {
        var diagnostics = new ErrorListResult([
            new("Undefined name", "Probe.cs", 3, 1, "vsBuildErrorLevelHigh", "App"),
            new("Probe warning", "Probe.cs", 4, 1, "vsBuildErrorLevelMedium", "App"),
            new("Build message", null, 0, 0, "vsBuildErrorLevelLow", "App")]);
        var (errors, _) = Output("errors_list", diagnostics);
        var (build, _) = Output("build_and_get_errors", new BuildAndGetErrorsResult(
            new(new("Idle", 1), 1, "build-1", "failed"), diagnostics));
        foreach (var node in new[] { errors, build })
        {
            Assert.Equal("Undefined name", node!["errors"]![0]!["description"]!.GetValue<string>());
            Assert.Equal("Probe warning", node["warnings"]![0]!["description"]!.GetValue<string>());
            Assert.Equal("Build message", node["messages"]![0]!["description"]!.GetValue<string>());
        }
        Assert.Equal(1, build!["build"]!["lastBuildInfo"]!.GetValue<int>());
    }

    [Fact]
    public void CompletedBuildKeepsLastBuildInfoAndAutomationKeepsActiveMethod()
    {
        var (build, _) = Output("build_and_get_errors", new BuildAndGetErrorsResult(
            new(new("Idle", 0), 0, "build-1", "completed"), new([])));
        Assert.Equal(0, build!["build"]!["lastBuildInfo"]!.GetValue<int>());
        var (automation, _) = Output("session_automation_control", new SessionAutomationControl("vs-1", false, "EditorReplaceAsync"));
        Assert.False(automation!["paused"]!.GetValue<bool>());
        Assert.Equal("EditorReplaceAsync", automation["activeMethod"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("test_coverage_run")]
    [InlineData("test_coverage_results")]
    [InlineData("test_coverage_file")]
    public void CoveragePathsRemainExactRetainedHistoryKeys(string tool)
    {
        const string path = @"C:\Fixture\RegressionCoverage\CoverageProbe.cs";
        var (node, _) = Output(tool, new { runId = "run-1", path,
            coverage = new { files = new[] { new { path, lines = new[] { new { number = 3, hits = 1 } } } } } }, @"C:\Fixture\App.slnx");
        Assert.Equal(path, node!["path"]!.GetValue<string>());
        Assert.Equal(path, node["coverage"]!["files"]![0]!["path"]!.GetValue<string>());
        Assert.Equal(1, node["coverage"]!["files"]![0]!["lines"]!["3"]!.GetValue<int>());
    }

    [Fact]
    public void EventsInheritBatchIdentityOnlyWhenItMatches()
    {
        var (node, _) = Output("vs_events", new VsEventBatch("vs-1", "epoch", 2, false,
            [new("vs-1", "epoch", 1, "debugger", DateTimeOffset.UtcNow), new("other", "other-epoch", 2, "debugger", DateTimeOffset.UtcNow)]));
        Assert.Null(node!["events"]![0]!["sessionId"]);
        Assert.Null(node["events"]![0]!["epoch"]);
        Assert.Equal("other", node["events"]![1]!["sessionId"]!.GetValue<string>());
        Assert.Null(node["requiresReconciliation"]);
    }

    [Fact]
    public void SnapshotInheritsBrokerRoutingIdentityButNeverAChangedPause()
    {
        var state = new DebuggerStateInfo("dbgBreakMode", SessionId: "vs-1", StopId: "s", Generation: 1,
            EventCursor: new("vs-1", "epoch", 10));
        var child = state with { SessionId = null, EventCursor = null };
        var (node, _) = Output("debug_snapshot", new DebugSnapshotResult(state, new(child, []), new(child with { StopId = "other" }, []), null));
        Assert.Null(node!["callStack"]!["state"]);
        Assert.Equal("other", node["locals"]!["state"]!["stopId"]!.GetValue<string>());
    }

    [Fact]
    public void SameNumericPidOnDifferentTargetsKeepsDistinctProcessIdentity()
    {
        var first = new ModuleInfo(10, Guid.NewGuid(), Guid.NewGuid(), "App.dll", "App.dll", null, 0, 0, false, "notLoaded", null, null);
        var second = first with { ProcessUniqueId = Guid.NewGuid(), Path = "Other.dll" };
        var (node, _) = Output("module_list", new ModuleListResult(true, null, [first, second]));
        var processes = node!["processes"]!.AsArray();
        Assert.Equal(2, processes.Count);
        Assert.NotEqual(processes[0]!["processUniqueId"]!.GetValue<string>(), processes[1]!["processUniqueId"]!.GetValue<string>());
    }

    [Fact]
    public void DebugStartReportsHotReloadOnlyWhenItIsNotInitialized()
    {
        var (ready, _) = Output("debug_start", new DebuggerStateInfo("dbgRunMode", Outcome: "running"));
        Assert.False(ready!.AsObject().ContainsKey("hotReload"));
        var (notReady, _) = Output("debug_start", new DebuggerStateInfo("dbgRunMode", Outcome: "running", HotReload: "Not initialized"));
        Assert.Equal("Not initialized", notReady!["hotReload"]!.GetValue<string>());
    }

    [Fact]
    public void LaunchIdsAreObservedNotInvented()
    {
        var (single, _) = Output("debug_start_without_debugging", new DebuggerStateInfo("dbgDesignMode", LaunchedProcessIds: [123]));
        Assert.Equal(123, single!.GetValue<int>());
        var (many, _) = Output("debug_start_without_debugging", new DebuggerStateInfo("dbgDesignMode", LaunchedProcessIds: [123, 456]));
        Assert.Equal(2, many!.AsArray().Count);
        var (unknown, _) = Output("debug_start_without_debugging", new DebuggerStateInfo("dbgDesignMode"));
        Assert.True(unknown!["processIdUnavailable"]!.GetValue<bool>());
    }

    [Fact]
    public void ToolDescriptionsOmitOutputModeLabelsAndDebuggerInputsHaveNoCompactFlag()
    {
        foreach (var method in BrokerToolService.ToolMethods)
        {
            var tool = method.GetCustomAttribute<McpServerToolAttribute>();
            if (tool is null or { Name: "get_help" } || !new CompactMcpResponseFormatter().Handles(tool.Name)) continue;
            var description = method.GetCustomAttribute<DescriptionAttribute>()!.Description;
            Assert.False(string.IsNullOrWhiteSpace(description));
            Assert.DoesNotContain("Compact output", description, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(method.GetParameters(), p => p.Name == "compact");
        }
    }

    [Fact]
    public void BreakpointDiagnosticsOmitsInternalNotificationFieldsBeforeSerialization()
    {
        var diagnostics = new BreakpointDiagnosticsResult(
            new("dbgDesignMode"), 0, 1, 1,
            [new("bp", "Editor.cs", 1, true, "pending", null, null, [], false)],
            true, [new(7, DateTimeOffset.UnixEpoch, 2, 42, "engine", "warning", "Pending binding", true, 4)],
            true, "Binding evidence");

        var compact = new InspectionResponseFormatter().FormatBreakpointDiagnostics(diagnostics);
        var serialized = JsonSerializer.SerializeToNode(compact, Json)!;
        var notification = Assert.IsType<JsonObject>(serialized["errorNotifications"]![0]);
        Assert.False(notification.ContainsKey("observedUtc"));
        Assert.False(notification.ContainsKey("engineId"));

        var (output, result) = Output("breakpoint_diagnostics", compact);
        Assert.NotEqual(true, result.IsError);
        Assert.Equal(1, output!["nextOffset"]!.GetValue<int>());
        Assert.True(output["errorNotificationsTruncated"]!.GetValue<bool>());
        Assert.True(JsonNode.DeepEquals(notification, output["errorNotifications"]![0]));
        Assert.Equal("bp", output["breakpoints"]![0]!["name"]!.GetValue<string>());
        Assert.Null(output["breakpoints"]![0]!["location"]);
        Assert.Null(output["breakpoints"]![0]!["enabled"]);
    }

    [Fact]
    public void CompactDocumentReadPreservesPathAndContinuation()
    {
        var rpc = new DocumentReadResult(new("A.cs", "A.cs", "C#", true, false),
            "text", "live-buffer", true, TextVersion: "internal", NextLine: 2, NextColumn: 3);

        var compact = new InspectionResponseFormatter().FormatDocumentRead(rpc);
        var (output, _) = Output("document_read", compact);

        Assert.Equal("A.cs", output!["path"]!.GetValue<string>());
        Assert.Equal(2, output["nextLine"]!.GetValue<int>());
        Assert.Equal(3, output["nextColumn"]!.GetValue<int>());
        Assert.False(Assert.IsType<JsonObject>(output).ContainsKey("document"));
        Assert.False(Assert.IsType<JsonObject>(output).ContainsKey("usedLiveBuffer"));
        Assert.False(Assert.IsType<JsonObject>(output).ContainsKey("textVersion"));
    }

    [Fact]
    public void CompactProcessListsPreserveTransportOnlyForDebuggedProcesses()
    {
        var formatter = new InspectionResponseFormatter();
        var debugged = formatter.FormatDebuggedProcesses(new([new(42, "app", "SSH", "user")]));
        var local = formatter.FormatLocalProcesses(new([new(43, "local", null, false)]));

        var (debuggedOutput, _) = Output("process_list_debugged", debugged);
        var (localOutput, _) = Output("process_list_local", local);

        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""[{"id":42,"name":"app","transport":"SSH","userName":"user"}]"""), debuggedOutput));
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse("""[{"id":43,"name":"local"}]"""), localOutput));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CompactWindowListHonorsObjectKindAndVisibility(bool includeObjectKind)
    {
        var rpc = new WindowListResult([new("Editor", "document", "editor-kind", true, true),
            new("Output", "tool", "output-kind", false, false)]);

        var compact = new InspectionResponseFormatter().FormatWindows(rpc, includeObjectKind);
        var (output, _) = Output("window_list", compact);
        var windows = Assert.IsType<JsonArray>(output);

        Assert.True(windows[0]!["isActive"]!.GetValue<bool>());
        Assert.False(Assert.IsType<JsonObject>(windows[0]).ContainsKey("isVisible"));
        Assert.False(Assert.IsType<JsonObject>(windows[1]).ContainsKey("isActive"));
        Assert.False(windows[1]!["isVisible"]!.GetValue<bool>());
        Assert.Equal(includeObjectKind ? "editor-kind" : null, windows[0]!["objectKind"]?.GetValue<string>());
    }

    [Theory]
    [InlineData("completed")]
    [InlineData("running")]
    [InlineData("cancelRequested")]
    public void CompactTestPagePreservesContinuationOrActiveOutcome(string outcome)
    {
        var rpc = new TestResultPage("run", "test-explorer", outcome, null, 0, 2, 2, 1, true,
            DateTimeOffset.UnixEpoch, [new("Test", "Failed", null, "failure",
                TestId: "stable", ExecutionId: "execution", CaseId: "case")]);

        var compact = new InspectionResponseFormatter().FormatTestResultPage(rpc);
        var (output, _) = Output("test_results_page", compact);

        var expected = outcome == "completed"
            ? """{"results":[{"name":"Test","outcome":"Failed","message":"failure","testId":"stable"}],"nextOffset":1,"resultsTruncated":true}"""
            : JsonSerializer.Serialize(new { outcome });
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(expected), output));
    }

    [Fact]
    public void AnEmptyTestDiscoveryKeepsTheMessageThatSaysWhatToDo()
    {
        var empty = new TestOperationResult(true, "Build the project first.", [], [], "test-explorer", Outcome: "noTests");

        var (output, _) = Output("test_discover", empty);

        Assert.Equal("Build the project first.", output!["message"]?.GetValue<string>());
        Assert.Equal("noTests", output["outcome"]?.GetValue<string>());
    }

    private static (JsonNode? Node, CallToolResult Result) Output<T>(string tool, T payload, string? solution = null)
    {
        var envelope = ToolResponse<T>.Ok(payload);
        var text = new TextContentBlock { Text = JsonSerializer.Serialize(envelope, Json) };
        var result = new CallToolResult { Content = [text], StructuredContent = JsonSerializer.SerializeToElement(envelope, Json) };
        new CompactMcpResponseFormatter().Apply(result, tool, solution);
        var node = JsonNode.Parse(text.Text);
        if (node is JsonObject)
            Assert.True(JsonNode.DeepEquals(node, JsonSerializer.SerializeToNode(result.StructuredContent)));
        else Assert.Null(result.StructuredContent);
        return (node, result);
    }

    [Fact]
    public void ExceptionSettingsKeepOneShapeWhenGroupsShareAName()
    {
        var (output, _) = Output("exception_settings_get", new ExceptionSettingsResult(true, true, null,
        [
            new("CMake Exceptions", "Warning", false, false, false),
            new("Python Exceptions", "Warning", false, true, false),
            new("Common Language Runtime Exceptions", "System.Exception", true, false, false)
        ]));
        var settings = output!.AsObject();
        Assert.Equal(["CMake Exceptions/Warning", "Python Exceptions/Warning", "System.Exception"], settings.Select(s => s.Key));
        Assert.True(settings["Python Exceptions/Warning"]!["breakWhenUserUnhandled"]!.GetValue<bool>());
        Assert.Equal("CMake Exceptions", settings["CMake Exceptions/Warning"]!["groupName"]!.GetValue<string>());
    }
}
