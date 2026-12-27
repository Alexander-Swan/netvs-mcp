namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// What a person observed for a procedure no program can judge. The rules are those of the former ledger: every item
/// has
/// its exact text, an observation, existing artifacts and a passing judgement, and the fixture was left clean. The
/// evidence also names the VSIX it was made with, so it never counts for another build.
/// </summary>
/// <example>
/// <c>S22-008.json</c>: <c>{ "caseId": "S22-008", "vsixSha256": "…", "checks": [ { "expected": "…", "observed": "…",
/// "passed": true, "artifacts": [ "before.png" ] } ] }</c>
/// with <c>cleanup.json</c> beside it: <c>{ "fixture": "clean", "debugMode": "\"dbgDesignMode\"", "points": "[]",
/// "pendingEdits": "[]" }</c>.
/// </example>
internal static class ManualEvidence
{
    /// <summary>Blocks the case unless evidence for every item was recorded.</summary>
    public static void Require(ContractSteps test, params string[] items) =>
        Require(test, Environment.GetEnvironmentVariable(RunSettings.ManualEvidenceVariable), items);

    internal static void Require(ContractSteps test, string? folder, string[] items)
    {
        if (string.IsNullOrEmpty(folder))
        {
            throw new BlockedException(
                "The manual part has no recorded evidence; "
                + $"set {RunSettings.ManualEvidenceVariable} to the folder with {test.Id}.json.");
        }

        folder = Path.GetFullPath(folder);
        var file = Path.Combine(folder, test.Id + ".json");

        if (!File.Exists(file))
        {
            throw new BlockedException($"The manual part has no recorded evidence: {file} does not exist.");
        }

        var steps = ReadSteps(test, folder, file, items);

        RequireCleanFixture(folder, file);

        test.Run.Evidence.Append(
            "manual-evidence.jsonl",
            new
            {
                caseId = test.Id,
                path = file,
                sha256 = FixtureFiles.Hash(file),
                items = steps.Select(step => new { step.Item, step.Observed, artifacts = step.Artifacts }),
            });

        foreach (var step in steps)
        {
            test.Check(true, $"Observed by a person: {step.Item} {step.Observed}");
        }
    }

    private sealed record ObservedStep(string Item, string Observed, object[] Artifacts);

    /// <summary>The evidence has to be for this case and this VSIX, and judge every item of the procedure.</summary>
    private static List<ObservedStep> ReadSteps(ContractSteps test, string folder, string file, string[] items)
    {
        var evidence = Json.ReadFile(file);

        if (evidence.GetString("caseId") != test.Id)
        {
            throw Refused(file, "it is for another case");
        }

        var candidate = test.Run.Candidate.VsixSha256;

        if (!string.Equals(evidence.GetString("vsixSha256"), candidate, StringComparison.OrdinalIgnoreCase))
        {
            throw Refused(file, "it was not recorded with the VSIX of this run");
        }

        var checks = evidence.Items("checks");

        if (checks.Count != items.Length)
        {
            throw Refused(file, $"it has {checks.Count} checks for {items.Length} procedure items");
        }

        return [.. checks.Zip(items, (check, item) => ReadStep(folder, file, check, item))];
    }

    private static ObservedStep ReadStep(string folder, string file, object? check, string item)
    {
        if (check.GetString("expected") != item)
        {
            throw Refused(file, $"a check has another text than the procedure item '{item}'");
        }

        if (check.Get("passed") is false)
        {
            throw new StepFailedException(
                $"Observed by a person, and judged as failed: {item} {check.GetString("observed")}");
        }

        var artifacts = check.Items("artifacts");

        if (!check.IsTrue("passed")
            || check.GetString("observed") is not { Length: > 0 } observed
            || artifacts.Count == 0)
        {
            throw Refused(file, $"a judgement, an observation or an artifact is missing for '{item}'");
        }

        return new ObservedStep(
            item,
            observed,
            [.. artifacts.Select(artifact => Describe(folder, file, artifact as string ?? ""))]);
    }

    private static void RequireCleanFixture(string folder, string file)
    {
        var receipt = Path.Combine(folder, "cleanup.json");
        var cleanup = File.Exists(receipt) ? Json.ReadFile(receipt) : null;

        var isClean =
            cleanup.GetString("fixture") == "clean"
            && cleanup.GetString("debugMode") == "\"dbgDesignMode\""
            && cleanup.GetString("points") == "[]"
            && cleanup.GetString("pendingEdits") == "[]";

        if (!isClean)
        {
            throw Refused(file, "cleanup.json does not show a clean fixture");
        }
    }

    private static object Describe(string folder, string file, string name)
    {
        var path = Path.GetFullPath(Path.Combine(folder, name));
        var isInFolder = path.StartsWith(folder.TrimEnd('\\') + '\\', StringComparison.OrdinalIgnoreCase);

        if (!isInFolder || !File.Exists(path))
        {
            throw Refused(file, $"the artifact '{name}' is not a file in its folder");
        }

        return new { path, sha256 = FixtureFiles.Hash(path) };
    }

    private static BlockedException Refused(string file, string reason) =>
        new($"The manual evidence {file} is not accepted: {reason}.");
}
