using System.IO;

namespace TodoWidget.Tests;

public class GlassTextStyleTests
{
    [Fact]
    public void Palette_DefinesWhiteTextBrushes()
    {
        var styles = ReadRepoFile("src", "TodoWidget", "Styles", "PastelBrutalism.xaml");

        Assert.Contains("x:Key=\"TextBrush\" Color=\"#FFFFFFFF\"", styles);
        Assert.Contains("x:Key=\"MutedTextBrush\"", styles);
    }

    [Fact]
    public void MainWindow_GlassTextIsWhiteAndBold()
    {
        var xaml = ReadRepoFile("src", "TodoWidget", "MainWindow.xaml");

        Assert.Contains("Text=\"{Binding Slogan}\"", xaml);
        Assert.Contains("Foreground=\"{StaticResource TextBrush}\"", xaml);
        // Usage tips: bold white, no dark muted ink left on the glass
        Assert.Contains("FontSize=\"11\" FontWeight=\"Bold\" Foreground=\"{StaticResource MutedTextBrush}\"", xaml);
        Assert.DoesNotContain("FontSize=\"11\" Foreground=\"{StaticResource MutedInkBrush}\"", xaml);
    }

    private static string ReadRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TodoWidget.sln")))
            dir = dir.Parent;
        if (dir is null)
            throw new DirectoryNotFoundException("TodoWidget.sln not found");
        return File.ReadAllText(Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray()));
    }
}
