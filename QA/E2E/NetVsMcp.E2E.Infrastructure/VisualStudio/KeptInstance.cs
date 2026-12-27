namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// The Visual Studio a run left open for the next one. Its record names the process and what it was started with. A
/// run takes the record away, so an instance whose run was interrupted is never used again.
/// </summary>
internal sealed record KeptInstance(ProcessIdentity Identity, bool Reusable)
{
    private const string FileName = "kept-visual-studio.json";

    public static void Save(RunSettings settings, Candidate candidate, ProcessIdentity identity)
    {
        Directory.CreateDirectory(settings.RunsDirectory);

        File.WriteAllText(
            PathIn(settings),
            Json.Write(
                new
                {
                    id = identity.Id,
                    name = identity.Name,
                    startTimeUtc = identity.StartTimeUtc.ToString("O", CultureInfo.InvariantCulture),
                    startedWith = StartedWith(settings, candidate)
                },
                indented: true));
    }

    /// <summary>
    /// The instance the last run left open, or null when it has ended. It is reusable only with the same extension
    /// build, hive, language and address, and never for performance cases.
    /// </summary>
    public static KeptInstance? Take(RunSettings settings, Candidate candidate)
    {
        var path = PathIn(settings);

        if (!File.Exists(path))
        {
            return null;
        }

        var record = Json.ReadFile(path);
        File.Delete(path);

        if (record.GetInteger("id") is not { } id
            || ProcessFacts.Find(id) is not { } running
            || running.Name != record.GetString("name")
            || running.StartTimeUtc.ToString("O", CultureInfo.InvariantCulture) != record.GetString("startTimeUtc"))
        {
            return null;
        }

        var reusable = settings.KeepOpen && record.GetString("startedWith") == StartedWith(settings, candidate);

        return new KeptInstance(running, reusable);
    }

    private static string PathIn(RunSettings settings) => Path.Combine(settings.RunsDirectory, FileName);

    private static string StartedWith(RunSettings settings, Candidate candidate) => string.Join(
        " | ",
        settings.IdePath,
        settings.RootSuffix,
        settings.Lcid,
        settings.Visible,
        settings.Endpoint,
        candidate.InstalledDllPath,
        candidate.InstalledDllSha256);
}
