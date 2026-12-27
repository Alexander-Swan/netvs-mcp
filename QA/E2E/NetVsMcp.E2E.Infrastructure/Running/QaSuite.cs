using System.Reflection;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>Base of the classes that hold the cases.</summary>
public abstract class QaSuite(RunFixture fixture)
{
    private protected RunFixture LiveFixture => fixture;

    private TestCase? _plan;
    private Func<TestCase, Func<TestCase, Task>, Task>? _around;

    /// <summary>Lists the steps of a case without running anything.</summary>
    internal async Task<TestCase> PlanAsync(MethodInfo method, params object[] row)
    {
        var id = method.GetCustomAttribute<QaCaseAttribute>()?.Id ?? (string)row[0];
        _plan = new TestCase(id, method.GetCustomAttribute<QaCaseAttribute>()?.Fixture ?? "FX-CONSOLE", run: null);
        await (Task)method.Invoke(this, row)!;

        return _plan;
    }

    private protected Task Run(
        Func<TestCase, Task> steps,
        [CallerMemberName] string method = "") =>
        Run(GetType().GetMethod(method)!.GetCustomAttribute<QaCaseAttribute>()!, steps);

    private protected async Task Run(QaCaseAttribute info, Func<TestCase, Task> steps)
    {
        if (_plan is not null)
        {
            await steps(_plan);

            return;
        }

        var run = await fixture.RunAsync();
        await new CaseRunner(run).RunAsync(info, _around is { } around ? test => around(test, steps) : steps);
    }

    /// <summary>
    /// Runs another case completely, with its own checks, cleanup and ledger row. The calling case fails when it fails.
    /// </summary>
    /// <param name="around">Gets the case and its steps, to add calls to them or to run them differently.</param>
    private protected async Task RunCase(
        ContractSteps test,
        string id,
        Func<TestCase, Func<TestCase, Task>, Task>? around = null)
    {
        var method = GetType().Assembly.GetTypes()
            .SelectMany(type => type.GetMethods())
            .Single(candidate => candidate.GetCustomAttribute<QaCaseAttribute>()?.Id == id);

        var suite = (QaSuite)Activator.CreateInstance(method.DeclaringType!, fixture)!;
        suite._around = around;
        await (Task)method.Invoke(suite, null)!;
        test.Client.CaseId = test.Id;
        test.Check(true, $"{id} passed.");
    }

    /// <summary>A case that states its expectations as conditions, see <see cref="ContractSteps"/>.</summary>
    private protected Task Contract(Func<ContractSteps, Task> steps, [CallerMemberName] string method = "")
    {
        if (_plan is null)
        {
            return Run(test => steps(new ContractSteps(test)), method);
        }

        _plan.IsContract = true;

        return Task.CompletedTask;
    }

    /// <summary>Some contract cases look for the English labels of dialogs and code actions.</summary>
    private protected static void RequireEnglish(ContractSteps test)
    {
        if (test.Run.Settings.Lcid != 1033)
        {
            throw new BlockedException("Needs Visual Studio in English (LCID 1033).");
        }
    }

    /// <summary>
    /// The case is known but has no executable procedure here. It fails; it never counts as passed or skipped.
    /// </summary>
    private protected Task NotPorted(string reason, [CallerMemberName] string method = "") =>
        _plan is not null
            ? Task.CompletedTask
            : Run(_ => throw new BlockedException("blocked: not ported: " + reason), method);
}
