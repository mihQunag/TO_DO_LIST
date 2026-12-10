using System.IO;
using System.Text;
using System.Text.Json;
using TodoWidget.Models;

namespace TodoWidget.Services;

public static class TodoPersistence
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    public static string DefaultFilePath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TodoWidget",
            "todos.json");

    public static TodoState Load(string filePath)
    {
        if (!File.Exists(filePath))
            return new TodoState();

        try
        {
            var json = File.ReadAllText(filePath, Encoding.UTF8);
            return JsonSerializer.Deserialize<TodoState>(json, JsonOptions) ?? new TodoState();
        }
        catch
        {
            return new TodoState();
        }
    }

    public static void Save(string filePath, TodoState state)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(state, JsonOptions);
        File.WriteAllText(filePath, json, Encoding.UTF8);
    }

    public static string ExportJson(TodoState state)
    {
        return JsonSerializer.Serialize(state, JsonOptions);
    }

    public static string ExportTxt(TodoState state)
    {
        var sb = new StringBuilder();
        foreach (var item in state.Items)
        {
            var mark = item.IsCompleted ? "[x]" : "[ ]";
            sb.AppendLine($"{mark} {item.Text}");
        }
        return sb.ToString();
    }

    public static (List<TodoItem> Items, string? Slogan) ParseImport(string content, string extension)
    {
        if (string.IsNullOrWhiteSpace(content))
            return (new List<TodoItem>(), null);

        var ext = extension.Trim().ToLowerInvariant();
        if (ext == ".json" || content.TrimStart().StartsWith('{') || content.TrimStart().StartsWith('['))
        {
            try
            {
                if (content.TrimStart().StartsWith('['))
                {
                    var list = JsonSerializer.Deserialize<List<TodoItem>>(content, JsonOptions);
                    return (list ?? new List<TodoItem>(), null);
                }

                var state = JsonSerializer.Deserialize<TodoState>(content, JsonOptions);
                if (state is not null)
                {
                    var slogan = string.IsNullOrWhiteSpace(state.Slogan) ? null : state.Slogan.Trim();
                    return (state.Items ?? new List<TodoItem>(), slogan);
                }
            }
            catch
            {
                if (ext == ".json")
                    return (new List<TodoItem>(), null);
            }
        }

        var items = new List<TodoItem>();
        using var reader = new StringReader(content);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            var trimmed = line.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            var isCompleted = false;
            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                trimmed = trimmed[2..].TrimStart();
            }

            if (trimmed.StartsWith("[x] ", StringComparison.OrdinalIgnoreCase))
            {
                isCompleted = true;
                trimmed = trimmed[4..].Trim();
            }
            else if (trimmed.StartsWith("[ ] ", StringComparison.Ordinal))
            {
                isCompleted = false;
                trimmed = trimmed[4..].Trim();
            }

            if (!string.IsNullOrEmpty(trimmed))
            {
                items.Add(new TodoItem { Text = trimmed, IsCompleted = isCompleted });
            }
        }

        return (items, null);
    }
}
