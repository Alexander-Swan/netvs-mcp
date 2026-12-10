using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace NetVsMcp.Broker.Services;

// Advisory preference only: the ownership mutex remains the exclusive router lease.
internal sealed class RouterOwnershipPreference
{
    private readonly string path;
    public RouterOwnershipPreference(string identity)
    {
        using var hash = SHA256.Create();
        var key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity))).Replace("-", "");
        path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NetVsMcp", "RouterOwnership", key);
    }

    public void Request(int processId)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        File.WriteAllText(temporary, processId + "\n" + DateTime.UtcNow.AddSeconds(30).Ticks);
        if (File.Exists(path)) File.Replace(temporary, path, null);
        else File.Move(temporary, path);
    }

    public bool Allows(int processId)
    {
        try
        {
            var fields = File.ReadAllLines(path);
            if (fields.Length != 2 || !int.TryParse(fields[0], out var preferred) ||
                !long.TryParse(fields[1], out var until) || until <= DateTime.UtcNow.Ticks || preferred == processId) return true;
            try { using var target = System.Diagnostics.Process.GetProcessById(preferred); return target.HasExited; }
            catch (ArgumentException) { return true; }
        }
        catch (FileNotFoundException) { return true; }
        catch (DirectoryNotFoundException) { return true; }
    }

    public void Complete() { if (File.Exists(path)) File.Delete(path); }
}
