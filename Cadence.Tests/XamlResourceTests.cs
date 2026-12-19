using System.Xml.Linq;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The shell's XAML is checked as data, because the alternative is finding out on a Windows runner that a brush key does
/// not exist: the window throws XamlParseException while it loads and the app dies before it can show anything. That is
/// exactly what happened with <c>CardStrokeColorDefaultBrush</c>, which is not in this WinUI version's lookup. The rule
/// these tests hold the shell to: every resource it asks for by name is one it defines itself, and the control set's own
/// theme resources are merged so the controls have their styles.
/// </summary>
public class XamlResourceTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

    /// <summary>The app project, found by walking up from the test binary to the repository root.</summary>
    private static DirectoryInfo AppFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Cadence.App");
            if (File.Exists(Path.Combine(candidate, "App.xaml"))) return new DirectoryInfo(candidate);
            directory = directory.Parent;
        }
        throw new DirectoryNotFoundException($"Cadence.App was not found above {AppContext.BaseDirectory}");
    }

    private static List<XDocument> AppXaml() =>
        AppFolder().GetFiles("*.xaml").OrderBy(file => file.Name, StringComparer.Ordinal)
            .Select(file => XDocument.Load(file.FullName)).ToList();

    [Fact]
    public void EveryResourceTheShellAsksForIsOneItDefines()
    {
        var documents = AppXaml();
        var defined = documents
            .SelectMany(document => document.Descendants())
            .Select(element => element.Attribute(Xaml + "Key")?.Value)
            .Where(key => !string.IsNullOrEmpty(key))
            .Select(key => key!)
            .ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(defined);

        var used = documents
            .SelectMany(document => document.Descendants().Attributes())
            .SelectMany(attribute => References(attribute.Value))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var missing = used.Where(key => !defined.Contains(key)).OrderBy(key => key, StringComparer.Ordinal).ToList();
        Assert.True(missing.Count == 0,
            "the shell's XAML asks for resources it does not define, and a missing key crashes the window at load: " +
            string.Join(", ", missing));
    }

    [Fact]
    public void TheControlSetsOwnThemeResourcesAreMerged()
    {
        var app = XDocument.Load(Path.Combine(AppFolder().FullName, "App.xaml"));
        Assert.Contains(app.Descendants(), element => element.Name.LocalName == "XamlControlsResources");
    }

    [Fact]
    public void EveryBrushHasADictionaryForEachTheme()
    {
        var app = XDocument.Load(Path.Combine(AppFolder().FullName, "App.xaml"));
        var dictionaries = app.Descendants()
            .Where(element => element.Name.LocalName == "ResourceDictionary" && element.Attribute(Xaml + "Key") is not null)
            .ToList();
        var themes = dictionaries.Select(dictionary => dictionary.Attribute(Xaml + "Key")!.Value).ToHashSet(StringComparer.Ordinal);
        Assert.Contains("Default", themes);
        Assert.Contains("Light", themes);
        Assert.Contains("Dark", themes);

        var keys = dictionaries
            .SelectMany(dictionary => dictionary.Elements().Select(element => element.Attribute(Xaml + "Key")?.Value))
            .Where(key => key is not null)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(keys);
        foreach (var dictionary in dictionaries)
        {
            var theme = dictionary.Attribute(Xaml + "Key")!.Value;
            var present = dictionary.Elements().Select(element => element.Attribute(Xaml + "Key")?.Value).ToHashSet(StringComparer.Ordinal);
            foreach (var key in keys)
                Assert.True(present.Contains(key), $"the {theme} dictionary does not define {key}, so that theme falls back to nothing");
        }
    }

    /// <summary>Every key named by <c>{ThemeResource Key}</c> or <c>{StaticResource Key}</c> in an attribute value.</summary>
    private static IEnumerable<string> References(string value)
    {
        foreach (var prefix in new[] { "{ThemeResource ", "{StaticResource " })
        {
            var index = value.IndexOf(prefix, StringComparison.Ordinal);
            while (index >= 0)
            {
                var start = index + prefix.Length;
                var end = value.IndexOf('}', start);
                if (end < 0) break;
                yield return value[start..end].Trim();
                index = value.IndexOf(prefix, end, StringComparison.Ordinal);
            }
        }
    }
}
