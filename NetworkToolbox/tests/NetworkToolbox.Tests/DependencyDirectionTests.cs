using System.Text.RegularExpressions;

namespace NetworkToolbox.Tests;

/// <summary>Views → ViewModels → Services → Models. Lower layers never name higher ones.</summary>
[TestClass]
public sealed class DependencyDirectionTests
{
    private static readonly string CoreDir = Path.Combine(FindToolRoot(), "src", "NetworkToolbox.Core");

    [TestMethod]
    [DataRow("Models", "Services")]
    [DataRow("Models", "ViewModels")]
    [DataRow("Services", "ViewModels")]
    public void LowerLayerDoesNotUseHigherLayer(string folder, string forbidden)
    {
        var offenders = SourceFiles(folder).Where(f => Mentions(f, "NetworkToolbox.Core." + forbidden)).ToList();
        Assert.IsEmpty(offenders, string.Join(", ", offenders));
    }

    [TestMethod]
    public void CoreHasNoWpfOrViews()
    {
        var wpf = new Regex(@"^\s*using\s+System\.Windows(?!\.Input;)", RegexOptions.Multiline);
        var offenders = SourceFiles("").Where(f => wpf.IsMatch(File.ReadAllText(f)) || Mentions(f, "NetworkToolbox.Views")).ToList();
        Assert.IsEmpty(offenders, string.Join(", ", offenders));
    }

    [TestMethod]
    public void EveryCoreLayerHasSources()
    {
        foreach (var folder in new[] { "Models", "Services", "ViewModels" })
            Assert.IsNotEmpty(SourceFiles(folder), folder);
    }

    private static bool Mentions(string file, string ns) =>
        Regex.IsMatch(File.ReadAllText(file), $@"\b{Regex.Escape(ns)}\b");

    private static List<string> SourceFiles(string folder) =>
        Directory.GetFiles(Path.Combine(CoreDir, folder), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                     && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();

    private static string FindToolRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "NetworkToolbox.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("NetworkToolbox.slnx not found");
    }
}
