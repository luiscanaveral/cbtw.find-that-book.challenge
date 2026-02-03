using System.Collections;
using System.Collections.Generic;
using System.IO.Compression;
using System.Text.Json;

public record Book(
    string Key,
    string Title,
    string Description,
    List<string> Authors
);

public record TempBook(
    string Key,
    string Json
);


public class Util
{
    public static string ExtractText(string line)
    {
        var parts = line.Split('\t');
        if (parts.Length < 5) return "";

        var json = parts[4];

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var title = root.TryGetProperty("title", out var t)
            ? t.GetString()
            : "";

        var desc = root.TryGetProperty("description", out var d)
            ? d.ValueKind == JsonValueKind.String
                ? d.GetString()
                : d.TryGetProperty("value", out var v)
                    ? v.GetString()
                    : ""
            : "";

        return $"{title}. {desc}".Trim();
    }
    public static void ProcessAuthor(
    string json,
    Dictionary<string, string> authorMap)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("key", out var keyProp))
            return;

        if (!root.TryGetProperty("name", out var nameProp))
            return;

        var key = keyProp.GetString();
        var name = nameProp.GetString();

        if (!string.IsNullOrWhiteSpace(key) &&
            !string.IsNullOrWhiteSpace(name))
        {
            authorMap[key] = name;
        }
    }

    public static Book? ExtractWork(
        string sourceKey,
        string json,
        Dictionary<string, string> authorMap)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("title", out var t))
            return null;

        var title = t.GetString() ?? "";

        var description = "";
        if (root.TryGetProperty("description", out var d))
        {
            if (d.ValueKind == JsonValueKind.String)
                description = d.GetString() ?? "";
            else if (d.ValueKind == JsonValueKind.Object &&
                     d.TryGetProperty("value", out var v))
                description = v.GetString() ?? "";
        }

        var authors = new List<string>();

        if (root.TryGetProperty("authors", out var a) &&
            a.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in a.EnumerateArray())
            {
                if (item.TryGetProperty("author", out var auth) &&
                    auth.TryGetProperty("key", out var keyProp))
                {
                    var key = keyProp.GetString();
                    if (key != null &&
                        authorMap.TryGetValue(key, out var name))
                    {
                        authors.Add(name);
                    }
                }
            }
        }

        return new Book(sourceKey, title, description, authors);
    }
}

public static class TryCatch
{
    public static void Execute(Action action, Action<Exception> onError = null)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            onError?.Invoke(ex);
        }
    }
    public static async Task ExecuteAsync(Func<Task> action, Func<Exception, Task> onError = null)
    {
        try
        {
            await action();
        }
        catch (Exception ex)
        {
            if (onError != null) await onError(ex);
        }
    }
}

public class HugeFile
{
    public static StreamReader GetReader(string path)
    {
        var fileStream = File.OpenRead(path);
        var gzipStream = new GZipStream(fileStream, CompressionMode.Decompress);
        return new StreamReader(gzipStream);
    }
}


public static class ListUtils
{
    /// <summary>
    /// Returns a random 20% sample from a generic list.
    /// </summary>
    public static List<T> GetSample<T>(List<T> source, double percent)
    {
        if (source == null || source.Count == 0)
            return new List<T>();

        var sampleSize = (int)Math.Ceiling(source.Count * percent);

        return source
            .OrderBy(_ => Random.Shared.Next())
            .Take(sampleSize)
            .ToList();
    }
}
