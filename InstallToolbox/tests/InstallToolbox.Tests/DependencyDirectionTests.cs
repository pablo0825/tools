namespace InstallToolbox.Tests;

/// <summary>Enforces Views → ViewModels → Services → Models by scanning source files.</summary>
[TestClass]
public sealed class DependencyDirectionTests
{
    private const string Core = "InstallToolbox.Core.";

    [TestMethod]
    [DataRow("Models", "Services")]
    [DataRow("Models", "ViewModels")]
    [DataRow("Services", "ViewModels")]
    public void LowerLayer_DoesNotUseHigherLayer(string folder, string forbidden)
    {
        foreach (var file in CoreFiles(folder))
            Assert.IsFalse(Mentions(file, Core + forbidden), $"{file} uses {forbidden}");
    }

    [TestMethod]
    public void CoreRootFiles_UseNoLayer()
    {
        foreach (var file in Directory.GetFiles(SourceRoot.CoreFolder, "*.cs"))
            Assert.IsFalse(Mentions(file, Core), $"{file} uses a layer namespace");
    }

    [TestMethod]
    public void Core_DoesNotUseWpf()
    {
        foreach (var file in CoreFiles(""))
            Assert.IsFalse(UsingLines(file).Any(IsWpfNamespace), $"{file} uses WPF");
    }

    [TestMethod]
    public void EachLayer_HasSourceFiles()
    {
        foreach (var folder in new[] { "Models", "Services", "ViewModels" })
            Assert.IsNotEmpty(CoreFiles(folder), folder);
    }

    private static string[] CoreFiles(string folder) =>
        [.. Directory.GetFiles(Path.Combine(SourceRoot.CoreFolder, folder), "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))];

    private static bool Mentions(string file, string ns) => UsingLines(file).Any(line => line.Contains(ns));

    private static IEnumerable<string> UsingLines(string file) =>
        File.ReadLines(file).Select(l => l.Trim()).Where(l => l.StartsWith("using ", StringComparison.Ordinal));

    // ICommand lives in System.Windows.Input but ships with .NET itself, not WPF.
    private static bool IsWpfNamespace(string line) =>
        line.Contains("System.Windows") && !line.Contains("System.Windows.Input");
}
