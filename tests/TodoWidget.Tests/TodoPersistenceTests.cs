using System.IO;
using TodoWidget.Models;
using TodoWidget.Services;

namespace TodoWidget.Tests;

public class TodoPersistenceTests
{
    [Fact]
    public void SaveAndLoad_RoundTripsState()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "TodoWidgetTests_" + Guid.NewGuid().ToString("N"));
        var filePath = Path.Combine(tempDir, "todos.json");
        try
        {
            var original = new TodoState
            {
                Slogan = "Stay Sharp!",
                LastActiveDate = "2026-12-14",
                Items =
                {
                    new TodoItem { Text = "Math homework", IsCompleted = true },
                    new TodoItem { Text = "English homework", IsCompleted = false }
                }
            };

            TodoPersistence.Save(filePath, original);
            var loaded = TodoPersistence.Load(filePath);

            Assert.Equal("Stay Sharp!", loaded.Slogan);
            Assert.Equal("2026-12-14", loaded.LastActiveDate);
            Assert.Equal(2, loaded.Items.Count);
            Assert.Equal("Math homework", loaded.Items[0].Text);
            Assert.True(loaded.Items[0].IsCompleted);
            Assert.Equal("English homework", loaded.Items[1].Text);
            Assert.False(loaded.Items[1].IsCompleted);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public void Load_MissingOrCorruptFile_ReturnsDefaultState()
    {
        var missingPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json");
        var loadedMissing = TodoPersistence.Load(missingPath);
        Assert.Equal(TodoState.DefaultSlogan, loadedMissing.Slogan);
        Assert.Empty(loadedMissing.Items);

        var corruptPath = Path.GetTempFileName();
        try
        {
            File.WriteAllText(corruptPath, "{ not valid json");
            var loadedCorrupt = TodoPersistence.Load(corruptPath);
            Assert.Equal(TodoState.DefaultSlogan, loadedCorrupt.Slogan);
            Assert.Empty(loadedCorrupt.Items);
        }
        finally
        {
            File.Delete(corruptPath);
        }
    }

    [Fact]
    public void ExportAndParseImport_SupportsJsonAndTxt()
    {
        var state = new TodoState
        {
            Slogan = "Ship It",
            Items =
            {
                new TodoItem { Text = "Write code", IsCompleted = true },
                new TodoItem { Text = "Run tests", IsCompleted = false }
            }
        };

        var json = TodoPersistence.ExportJson(state);
        var (jsonItems, jsonSlogan) = TodoPersistence.ParseImport(json, ".json");
        Assert.Equal("Ship It", jsonSlogan);
        Assert.Equal(2, jsonItems.Count);
        Assert.True(jsonItems[0].IsCompleted);

        var txt = TodoPersistence.ExportTxt(state);
        var (txtItems, txtSlogan) = TodoPersistence.ParseImport(txt, ".txt");
        Assert.Null(txtSlogan);
        Assert.Equal(2, txtItems.Count);
        Assert.Equal("Write code", txtItems[0].Text);
        Assert.True(txtItems[0].IsCompleted);
        Assert.Equal("Run tests", txtItems[1].Text);
        Assert.False(txtItems[1].IsCompleted);
    }

    [Fact]
    public void ParseImport_HandlesPlainTextAndMarkdownCheckboxes()
    {
        var text = "- [x] Buy milk\n- [ ] Walk dog\nPlain task\n   \n";
        var (items, _) = TodoPersistence.ParseImport(text, ".txt");

        Assert.Equal(3, items.Count);
        Assert.True(items[0].IsCompleted);
        Assert.Equal("Buy milk", items[0].Text);
        Assert.False(items[1].IsCompleted);
        Assert.Equal("Walk dog", items[1].Text);
        Assert.False(items[2].IsCompleted);
        Assert.Equal("Plain task", items[2].Text);
    }
}
