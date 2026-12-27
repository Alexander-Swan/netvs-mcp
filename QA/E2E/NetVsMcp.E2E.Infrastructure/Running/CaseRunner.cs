using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// Runs one case in the live run: prepares its fixture, runs its steps and its independent check, cleans up and records
/// the result.
/// </summary>
internal sealed class CaseRunner(LiveRun run)
{
    private static readonly string[] WebFixtures = ["FX-WEB", "FX-BLAZOR"];

    /// <summary>Its cases open dialogs on purpose.</summary>
    private const string DialogSuite = "S16";

    private static readonly string[] RoutedByCase = ["FX-MULTI", "FX-NONE"];

    public async Task RunAsync(QaCaseAttribute info, Func<TestCase, Task> steps)
    {
        var clock = Stopwatch.StartNew();

        if (run.StopReason is { } reason)
        {
            Record(info, null, CaseStatus.NotRun, "The run stopped: " + reason, "not started", clock.Elapsed);

            throw new BlockedException("Not run. The run stopped: " + reason);
        }

        var client = run.Client;
        // A workflow case runs other cases and goes on in its own solution afterwards.
        var outerSolution = client.CaseId is null ? null : run.OpenedSolution;
        client.CaseId = info.Id;
        client.DialogsDuringCase.Clear();
        TestCase? test = null;
        Exception? failure = null;

        try
        {
            await RequireOwnedInstanceAsync();
            await client.RequireIdleAsync(requireUnpaused: true);

            // Running web applications lock their output folders, and a later solution build could not write to them.
            if (!WebFixtures.Contains(info.Fixture))
            {
                run.Web.StopAll();
            }

            await run.Cleanup.RequireBaselineAsync();
            test = new TestCase(info.Id, info.Fixture, run, info.Suite);

            if (info.OwnInstance || info.Tools.Split(' ').Contains("vs_launch_instance"))
            {
                run.RequireLaunchBuild();
            }

            await OpenFixtureAsync(info.Solution);

            client.AddRoute = info.MainSolution || !RoutedByCase.Contains(info.Fixture);

            if (info.IsPerformance)
            {
                test.Performance.Watch = new ResourceWatch(run.Main.Identity.Id);
            }

            if (info.OwnInstance)
            {
                await InOwnInstanceAsync(test, () => JudgeAsync(info, test, steps));
            }
            else
            {
                await JudgeAsync(info, test, steps);
            }
        }
        catch (Exception exception)
        {
            failure = exception;
        }
        finally
        {
            client.AddRoute = true;
            client.RecoverDialogs = true;

            if (test?.Performance.Watch is { } watch)
            {
                await watch.DisposeAsync();
            }
        }

        // A dialog nobody expected means that Visual Studio reported something the steps do not see.
        if (failure is null && info.Suite != DialogSuite && client.DialogsDuringCase.Count > 0)
        {
            failure = new InvalidOperationException(
                "An unexpected dialog interrupted the case: " + string.Join("; ", client.DialogsDuringCase));
        }

        string cleanup;

        try
        {
            cleanup = await run.Cleanup.RunAsync(test?.Group ?? info.Id.ToLowerInvariant(), outerSolution);
        }
        catch (Exception exception)
        {
            cleanup = "NOT CERTIFIED: " + exception.Message;
            run.StopReason = $"cleanup after {info.Id}: {exception.Message}";
            failure ??= new InvalidOperationException(cleanup, exception);
        }

        // The prompt is Visual Studio's own and disables its window, so the case says nothing about the tools.
        if (run.Cleanup.SignInPrompt && failure is not null and not BlockedException)
        {
            failure =
                new BlockedException("Visual Studio's sign-in prompt held the launched instance: " + failure.Message);
        }

        var status = failure switch
        {
            null => CaseStatus.Passed,
            BlockedException => CaseStatus.Blocked,
            // Wrong data or a failed call says nothing about the speed.
            _ when info.IsPerformance && failure is not LimitExceededException => CaseStatus.Invalid,
            _ => CaseStatus.Failed,
        };

        Record(info, test, status, failure?.Message, cleanup, clock.Elapsed);
        client.CaseId = null;

        if (failure is not null)
        {
            throw new CaseFailedException($"{info.Id} {status}: {failure.Message}", failure);
        }
    }

    private static async Task JudgeAsync(QaCaseAttribute info, TestCase test, Func<TestCase, Task> steps)
    {
        var check = info.VerifiedBy is null ? null : (IndependentCheck)Activator.CreateInstance(info.VerifiedBy, test)!;
        test.IndependentCheck = check;

        try
        {
            if (check is not null)
            {
                await check.Start();
            }

            await steps(test);

            if (check is not null)
            {
                await check.Finish();
            }
        }
        finally
        {
            foreach (var proof in check?.Proofs ?? [])
            {
                test.Log((check is ReadBackCheck ? "read back: " : "independent record: ") + Json.Write(proof));
            }
        }

        if (check is { Proofs.Count: 0 })
        {
            throw new BlockedException("The independent check proved nothing.");
        }

        if (test.Results.All(result => result.Status != "pass"))
        {
            throw new BlockedException("No step was judged.");
        }

        if (info.IsPerformance && !test.Performance.IsJudged)
        {
            throw new BlockedException("No measurement was compared with a limit.");
        }
    }

    private async Task InOwnInstanceAsync(TestCase test, Func<Task> action)
    {
        var client = run.Client;

        // vs_close_instance only closes instances that vs_launch_instance started.
        var launched = (await client.CallAsync(
            new VsLaunchInstance(run.Files.MainSolution, experimental: true, timeoutSeconds: 240),
            route: false)).Require("vs_launch_instance");

        var session =
            launched as string
                ?? launched.GetString("sessionId")
                ?? throw new InvalidOperationException("vs_launch_instance returned no session.");

        var pid = long.Parse(session["vs-".Length..], CultureInfo.InvariantCulture);

        test.Values["ownedSessionId"] = session;
        client.SessionId = session;
        client.OtherOwnedSessions.Add(session);

        try
        {
            await action();
        }
        finally
        {
            if (ProcessFacts.Find(pid) is not null)
            {
                // The case failed before it closed the instance.
                await client.AnswerStopPromptAsync();
                await client.AnswerDialogsAsync(cleanup: true);
                await client.CallAsync(new DebugStop());
                await client.CallAsync(new VsCloseInstance(timeoutSeconds: 60, sessionId: session), route: false);
                // Cleanup sees to it that the instance ends.
                await client.AnswerDialogsAsync(cleanup: true, rounds: 2);
            }

            client.SessionId = run.Main.SessionId;
            client.OtherOwnedSessions.Remove(session);
        }
    }

    /// <summary>The session must still be the process this run started, before anything is changed in it.</summary>
    private async Task RequireOwnedInstanceAsync()
    {
        if (run.Main.HasExited || !ProcessFacts.IsRunning(run.Main.Identity))
        {
            run.StopReason = "Visual Studio has ended.";

            throw new InvalidOperationException(run.StopReason);
        }

        var sessions = (await run.ListSessionsAsync()).Require("vs_list_sessions").Items();

        if (!sessions.Any(session =>
            session.GetString("sessionId") == run.Main.SessionId
                && session.GetInteger("processId") == run.Main.Identity.Id))
        {
            throw new InvalidOperationException("The server does not list the run's own instance "
                + $"{run.Main.SessionId}.");
        }
    }

    /// <summary>Opens the solution of the case, unless the case before it left it open.</summary>
    private async Task OpenFixtureAsync(CaseSolution solution)
    {
        switch (solution)
        {
            case CaseSolution.Main:
                await run.UseSolutionAsync(run.Files.MainSolution);
                break;
            case CaseSolution.UnicodePath:
                await run.UseSolutionAsync(run.Files.PathOf(FixtureFiles.PathsSolution));
                break;
            case CaseSolution.Contracts:
                await run.UseSolutionAsync(run.Files.PathOf(ContractSteps.Solution));
                await run.Client.ReadAsync(new StartupProjectSet("LiveFixture"));
                await run.Client.ReadAsync(new BuildSolution(waitForBuildToFinish: true));
                break;
            case CaseSolution.Native:
                var toolsets = Path.GetFullPath(Path.Combine(run.Settings.IdePath, @"..\..\..\MSBuild\Microsoft\VC"));

                if (!Directory.Exists(toolsets)
                    || !Directory.GetDirectories(toolsets).Any(folder =>
                        File.Exists(Path.Combine(folder, @"Platforms\x64\PlatformToolsets\v145\Toolset.props"))))
                {
                    throw new BlockedException("Visual Studio has no desktop C++ x64 toolset v145.");
                }

                await run.UseSolutionAsync(run.Files.PathOf("QaNative.slnx"));

                // A C++ project goes on loading after the solution opened.
                await Wait.UntilAsync(
                    async () => (await run.Client.CallAsync(new ProjectList())).Text.Contains("QaCpp"),
                    TimeSpan.FromSeconds(60),
                    TimeSpan.FromSeconds(1));

                break;
            case CaseSolution.TwoInstances:
                await run.EnsureSecondInstanceAsync();
                break;
        }
    }

    private void Record(
        QaCaseAttribute info,
        TestCase? test,
        string status,
        string? failure,
        string cleanup,
        TimeSpan duration) =>
        run.Ledger.Record(new CaseResult(
            info.Id,
            info.Area,
            info.Suite,
            status,
            failure,
            test?.Results ?? [],
            cleanup,
            duration,
            test?.LogText ?? "")
        {
            ProvenTools = test?.ProvenTools ?? [],
            NotCovered = test?.NotCovered ?? [],
            Dialogs = [.. run.Client.DialogsDuringCase],
            Performance = info.IsPerformance ? test?.Performance.ToRecord(duration) : null,
            TooSlow = duration > info.TimeLimit
                ? $"{duration.TotalSeconds:0} s, limit {info.TimeLimit.Value.TotalSeconds:0} s. "
                    + (info.SlowBecause ?? "No reason is given.")
                : null,
        });
}

internal sealed class CaseFailedException(string message, Exception inner) : Exception(message, inner);
