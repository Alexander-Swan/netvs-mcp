using NetVsMcp.E2E.Tests.S06_Editing;
using NetVsMcp.E2E.Tests.S07_Builds;
using NetVsMcp.E2E.Tests.S12_Inspection;
using System.Reflection;

namespace NetVsMcp.E2E.Infrastructure.Tests.ScriptedCases;

/// <summary>
/// Runs whole contract cases against scripted replies: each passes with the right ones, and one wrong reply at a time
/// has to fail it with the check that is meant for it.
/// </summary>
public sealed class ContractCaseTests : OfflineRun
{
    private readonly Dictionary<string, string> _buffers = [];
    private string? _solution;
    private int _frame = Leaf;
    private string _fault = "";
    private string _firstFile = "";
    private string _faultyFile = "";
    private bool _ending;

    private const int Leaf = 1;
    private const int Caller = 2;

    protected override void Prepare()
    {
        Studio.Answer("solution_open", arguments =>
        {
            _solution = arguments.GetString("path");

            return (true, "{}");
        });

        Studio.Answer("solution_info", _ => (true, Json.Write(new { path = _solution ?? Run.Files.MainSolution })));
        Studio.Answer("build_status", """{"state":"vsBuildStateDone"}""");
        Studio.Answer("document_open", "{}");

        Studio.Answer(
            "document_read",
            arguments => (true, Json.Write(new { text = Text(FullPath(arguments)), source = "live" })));

        Studio.Answer("document_write", Write);
        Studio.Answer("document_save", Save);
        Studio.Answer("document_close", Close);

        // Not used by every case, but the run reads the inventory once.
        foreach (var tool in new[]
        {
            "build_and_get_errors",
            "diagnostics_for_document",
            "code_document_symbols",
            "code_actions_list",
            "code_actions_preview",
            "code_actions_apply",
            "code_actions_revert",
            "debug_wait_for_break",
            "debug_select_frame",
            "debug_snapshot",
            "debug_eval_many"
        })
        {
            Studio.Answer(tool, "{}");
        }
    }

    [Theory]
    [InlineData("", "", null)]
    [InlineData("OtherErrors.cs", "write refused", "document_write failed")]
    [InlineData("OtherErrors.cs", "save refused", "document_save failed")]
    [InlineData("OtherErrors.cs", "close refused", "document_close failed")]
    [InlineData("OtherErrors.cs", "close without success", "document_close failed")]
    [InlineData("OtherErrors.cs", "other text saved", "does not hold its final text")]
    [InlineData("TargetErrors.cs", "write refused", "document_write failed")]
    [InlineData("TargetErrors.cs", "save refused", "document_save failed")]
    [InlineData("TargetErrors.cs", "close refused", "document_close failed")]
    [InlineData("TargetErrors.cs", "close without success", "document_close failed")]
    [InlineData("TargetErrors.cs", "other text saved", "does not hold its final text")]
    // Takes the 45 seconds the case waits.
    [InlineData("", "errors stay", "SDK project reevaluation")]
    public async Task DiagnosticsCaseEndsWithACleanBuild(string file, string fault, string? expected)
    {
        Studio.Answer(
            "build_and_get_errors",
            _ =>
                (true, Build(
                    fault == "errors stay" || HasErrors("OtherErrors.cs") || HasErrors("TargetErrors.cs") ? 1 : 0)));

        Studio.Answer(
            "diagnostics_for_document",
            """{"errors":[{"position":"TargetErrors.cs:2:1","description":"#error: 'target-first'"}]}""");

        BreakEnding("OtherErrors.cs", file, fault);

        Expect(
            expected,
            await RunContractAsync(
                new BuildDiagnosticsContractTests(Fixture()),
                nameof(BuildDiagnosticsContractTests.DiagnosticsFilterTheDocumentBeforeLimitingResults)));

        if (expected is null)
        {
            Assert.Equal(["OtherErrors.cs", "TargetErrors.cs"], ClosedWithSave());
        }
    }

    [Theory]
    [InlineData("", "", null)]
    [InlineData("MultiFileTarget.cs", "write refused", "document_write failed")]
    [InlineData("MultiFileTarget.cs", "save refused", "document_save failed")]
    [InlineData("MultiFileTarget.cs", "close refused", "document_close failed")]
    [InlineData("MultiFileTarget.cs", "close without success", "document_close failed")]
    [InlineData("MultiFileTarget.cs", "other text saved", "does not hold its final text")]
    [InlineData("MultiFileCaller.cs", "write refused", "document_write failed")]
    [InlineData("MultiFileCaller.cs", "save refused", "document_save failed")]
    [InlineData("MultiFileCaller.cs", "close refused", "document_close failed")]
    [InlineData("MultiFileCaller.cs", "close without success", "document_close failed")]
    [InlineData("MultiFileCaller.cs", "other text saved", "does not hold its final text")]
    public async Task RecoveryCaseEndsWithBothFilesSavedAndClosed(string file, string fault, string? expected)
    {
        Studio.Answer(
            "code_document_symbols",
            """["MultiFileCaller (NamedType) MultiFileCaller.cs:1:1","MultiFileCaller.Call (Method) """
                + """MultiFileCaller.cs:1:50"]""");

        ScriptActions("Introduce parameter", "MultiFileTarget.cs", "MultiFileCaller.cs");
        BreakEnding("MultiFileTarget.cs", file, fault);

        Expect(
            expected,
            await RunContractAsync(
                new CodeActionRecoveryTests(Fixture()),
                nameof(CodeActionRecoveryTests.MultiDocumentPreviewConflictApplyAndOwnedRecovery)));

        if (expected is null)
        {
            Assert.Equal(["MultiFileTarget.cs", "MultiFileCaller.cs"], ClosedWithSave());
        }
    }

    [Theory]
    [InlineData("", "", null)]
    [InlineData("EncodedAction.cs", "write refused", "document_write failed")]
    [InlineData("EncodedAction.cs", "save refused", "document_save failed")]
    [InlineData("EncodedAction.cs", "close refused", "document_close failed")]
    [InlineData("EncodedAction.cs", "close without success", "document_close failed")]
    [InlineData("EncodedAction.cs", "other text saved", "does not hold its final text")]
    public async Task EncodingCaseEndsWithTheFileSavedAndClosed(string file, string fault, string? expected)
    {
        ScriptActions("Convert number > Convert to hex", "EncodedAction.cs");
        BreakEnding("EncodedAction.cs", file, fault);

        Expect(
            expected,
            await RunContractAsync(
                new CodeActionRecoveryTests(Fixture()),
                nameof(CodeActionRecoveryTests.CodeActionApplySaveAndGuardedRecoveryPreserveEncoding)));

        if (expected is null)
        {
            Assert.Equal(["EncodedAction.cs"], ClosedWithSave());
        }
    }

    [Theory]
    [InlineData("", null)]
    [InlineData("stop", "Snapshot changed the guarded pause.")]
    [InlineData("default locals", "Snapshot lost source or local evidence.")]
    [InlineData("default location", "Snapshot lost source or local evidence.")]
    [InlineData("state", "Snapshot repeated identical pause state.")]
    [InlineData("default batch", "Compact batch lost the guarded expression values.")]
    [InlineData("asked locals", "Snapshot ignored the requested frame.")]
    [InlineData("asked batch", "Compact batch ignored the requested frame.")]
    public async Task CompactInspectionStartsInTheFrameOfTheStop(string fault, string? expected)
    {
        object state = new { mode = "dbgBreakMode", breakReason = "breakpoint", stopId = "stop-1", generation = 3 };

        Studio.Answer("build_and_get_errors", Build(0));

        Studio.Answer("debug_wait_for_break", Json.Write(new
        {
            state,
            callStack = new { frames = new[]
            {
                new { index = Leaf, function = "Program.Leaf" },
                new { index = Caller, function = "Program.Caller" }
            } },
            modules = new { processes = new[] { new
            {
                processId = 7,
                modules = new[] { new { path = "bin/Debug/net10.0/LiveFixture.dll", symbols = ".pdb" } }
            } } },
        }));

        Studio.Answer("debug_select_frame", arguments =>
        {
            _frame = (int)arguments.GetInteger("frameIndex")!;

            return (true, "{}");
        });

        // A fault makes one reply come from the caller, as if the wrong frame had been used.
        bool InLeaf(Dictionary<string, object?> arguments, string part) =>
            (arguments.GetInteger("stackFrame") ?? _frame) == Leaf
                && fault != (arguments.ContainsKey("stackFrame") ? "asked " : "default ") + part;

        Studio.Answer("debug_snapshot", arguments => (true, Json.Write(new Dictionary<string, object?>
        {
            ["state"] = fault == "stop" ? new { stopId = "stop-2", generation = 4 } : state,
            ["callStack"] = new { frames = new[] { new { location = InLeaf(arguments, "location")
                ? "Program.cs:12:9"
                : "[External Code]" } } },
            ["locals"] = new Dictionary<string, object?>(
                InLeaf(arguments, "locals") ? [new("leafLocal", "7")] : [new("callerLocal", "42")])
            {
                ["$note"] = "",
                [fault == "state" ? "state" : "$other"] = "x",
            },
        })));

        Studio.Answer("debug_eval_many", arguments => (true, Json.Write(new
        {
            results = InLeaf(arguments, "batch")
                ? new Dictionary<string, object?> { ["leafLocal"] = "7", ["leafLocal + 1"] = "8" }
                : [],
        })));

        Expect(
            expected,
            await RunContractAsync(
                new SnapshotContractTests(Fixture()),
                nameof(SnapshotContractTests.CompactCompositesPreservePauseAndSourceEvidence)));

        if (expected is not null)
        {
            return;
        }

        string[] inspection = ["debug_snapshot", "debug_eval_many", "debug_select_frame"];

        Assert.Equal(
            ["debug_snapshot", "debug_eval_many", "debug_select_frame", "debug_snapshot", "debug_eval_many"],
            Studio.Received
                .Where(request => inspection.Contains(request.Tool))
                .Select(request => request.Tool));

        var calls = Studio.Received
            .Where(request => request.Tool is "debug_snapshot" or "debug_eval_many")
            .Select(request => request.Arguments)
            .ToArray();

        Assert.Equal([false, false, true, true], calls.Select(call => call.ContainsKey("stackFrame")));
        Assert.All(calls, call => Assert.Equal("stop-1", call.GetString("expectedStopId")));
    }

    /// <summary>A fixture that hands this offline run to a case class.</summary>
    private RunFixture Fixture()
    {
        var fixture = new RunFixture();

        typeof(RunFixture).GetField("_run", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(
            fixture,
            Task.FromResult(Run));

        return fixture;
    }

    private static async Task<string?> RunContractAsync(QaSuite suite, string method)
    {
        try
        {
            await (Task)suite.GetType().GetMethod(method)!.Invoke(suite, null)!;

            return null;
        }
        catch (CaseFailedException exception)
        {
            return exception.Message;
        }
    }

    private static void Expect(string? expected, string? failure)
    {
        if (expected is null)
        {
            Assert.Null(failure);
        }
        else
        {
            Assert.Contains(expected, failure);
        }
    }

    // --- an editor with buffers over the files of the fixture copy

    /// <summary>
    /// Spoils one reply of the ending only, so that the same call earlier in the case still works. The ending starts
    /// when
    /// the first of its files is written with a text that is not a developer's edit.
    /// </summary>
    private void BreakEnding(
        string firstFile,
        string faultyFile,
        string fault) => (_firstFile, _faultyFile, _fault) = (firstFile, faultyFile, fault);

    private bool Fails(
        string path,
        string fault) => _ending && fault == _fault && Path.GetFileName(path) == _faultyFile;

    private string FullPath(Dictionary<string, object?> arguments) =>
        Path.Combine(Run.Files.PathOf("Contracts"), arguments.GetString("path")!);

    private string Text(string path) => _buffers.TryGetValue(path, out var text) ? text : File.ReadAllText(path);

    private (bool, string) Write(Dictionary<string, object?> arguments)
    {
        var (path, text) = (FullPath(arguments), arguments.GetString("text")!);
        _ending |= Path.GetFileName(path) == _firstFile && !text.Contains("developer");

        if (Fails(path, "write refused"))
        {
            return (false, "\"refused\"");
        }

        _buffers[path] = text;

        return arguments.IsTrue("saveAfterWrite") ? Save(arguments) : (true, "{}");
    }

    private (bool, string) Save(Dictionary<string, object?> arguments)
    {
        var path = FullPath(arguments);

        if (Fails(path, "save refused"))
        {
            return (false, "\"refused\"");
        }

        var unicode = File.ReadAllBytes(path) is [0xFF, 0xFE, ..];

        File.WriteAllText(
            path,
            Text(path) + (Fails(path, "other text saved") ? " " : ""),
            unicode ? Encoding.Unicode : new UTF8Encoding(false));

        return (true, "{}");
    }

    private (bool, string) Close(Dictionary<string, object?> arguments)
    {
        var path = FullPath(arguments);

        if (Fails(path, "close refused"))
        {
            return (false, "\"refused\"");
        }

        _buffers.Remove(path);

        return (true, Fails(path, "close without success") ? """{"success":false}""" : "{}");
    }

    private string[] ClosedWithSave() => [.. Studio.Received
        .Where(request => request.Tool == "document_close" && request.Arguments.GetString("policy") == "Save")
        .Select(request => Path.GetFileName(request.Arguments.GetString("path")!))];

    private bool HasErrors(string file) =>
        File.ReadAllText(Run.Files.PathOf(Path.Combine("Contracts", file))).Contains("#error");

    private static string Build(int failedProjects) =>
        Json.Write(
            new
            {
                build = new
                {
                    lastBuildInfo = failedProjects,
                    outcome = failedProjects == 0 ? "completed" : "failed"
                }
            });

    /// <summary>
    /// One code action that turns 123 into hexadecimal. It and its recovery refuse once a developer changed a file.
    /// </summary>
    private void ScriptActions(string title, params string[] files)
    {
        var before = new Dictionary<string, string>();

        string[] Paths() => [.. files.Select(file => Path.Combine(Run.Files.PathOf("Contracts"), file))];
        bool Stale() => Paths().Any(candidate => Text(candidate).Contains("developer"));
        var stale = (false, Json.Write(new { error = "stale", metadata = new { error_code = "stale_action" } }));

        Studio.Answer("code_actions_list", Json.Write(new[] { new { actionId = "action-1", title } }));

        Studio.Answer(
            "code_actions_preview",
            Json.Write(new { changes = files.ToDictionary(file => file, _ => "123 -> 0x7B") }));

        Studio.Answer("code_actions_apply", _ =>
        {
            if (Stale())
            {
                return stale;
            }

            foreach (var path in Paths())
            {
                _buffers[path] = (before[path] = Text(path)).Replace("123", "0x7B");
            }

            return (true, Json.Write(new { outcome = "applied", files, recoveryId = "recovery-1" }));
        });

        Studio.Answer("code_actions_revert", _ =>
        {
            if (Stale())
            {
                return stale;
            }

            foreach (var (path, text) in before)
            {
                _buffers[path] = text;
            }

            return (true, Json.Write(new { outcome = "reverted", recoveryId = "recovery-2" }));
        });
    }

    /// <summary>The shape every preview reply had in the runs of the former suites and of this one.</summary>
    [Theory]
    [InlineData(
        """{"title":"t","changes":{"MultiFileCaller.cs":[{"start":"1:1"}],"""
            + """ "MultiFileTarget.cs":[{"start":"1:1"},{"start":"2:1"}]}}""",
        2)]
    [InlineData("""{"title":"t","changes":{"EncodedAction.cs":[{"start":"1:1"}]}}""", 1)]
    [InlineData("""{"success":false,"changes":[],"hasObservedChanges":false}""", 0)]
    [InlineData("{}", 0)]
    public void APreviewCountsTheDocumentsItChanges(string preview, int documents)
    {
        Assert.True(JsonValue.TryParse(preview, out var value));
        Assert.Equal(documents, CodeActionRecoveryTests.ChangedDocuments(value));
    }
}
