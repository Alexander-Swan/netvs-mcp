using System.Xml.Linq;

namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// Reads files that Visual Studio, the product or a fixture program may hold open for writing. <see cref="File"/> would
/// refuse such a file, and would keep its writer out while it reads. An offline test keeps other reads out of this
/// project.
/// </summary>
internal static class SharedFile
{
    public static FileStream Open(string path) =>
        new(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    public static string ReadAllText(string path)
    {
        using var reader = new StreamReader(Open(path));

        return reader.ReadToEnd();
    }

    /// <summary>The text from a byte position on, by default all of it.</summary>
    public static async Task<string> ReadAllTextAsync(string path, long from = 0)
    {
        using var reader = new StreamReader(Open(path));
        reader.BaseStream.Position = from;

        return await reader.ReadToEndAsync();
    }

    public static byte[] ReadAllBytes(string path)
    {
        using var stream = Open(path);
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);

        return bytes.ToArray();
    }

    /// <summary>The lines without their ends, as <see cref="File.ReadAllLines(string)"/> gives them.</summary>
    public static string[] ReadAllLines(string path)
    {
        using var reader = new StreamReader(Open(path));
        var lines = new List<string>();

        while (reader.ReadLine() is { } line)
        {
            lines.Add(line);
        }

        return [.. lines];
    }

    public static XDocument LoadXml(string path)
    {
        using var stream = Open(path);

        return XDocument.Load(stream);
    }
}
