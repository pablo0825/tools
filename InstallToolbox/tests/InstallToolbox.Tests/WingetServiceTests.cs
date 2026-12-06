using InstallToolbox.Core;
using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class WingetServiceTests
{
    private readonly FakeRunner _runner = new();
    private readonly string _logPath = Path.Combine(Path.GetTempPath(), $"winget-test-{Guid.NewGuid():N}.log");

    [TestCleanup]
    public void Cleanup() => File.Delete(_logPath);

    private WingetService NewService(string? winget = "winget.exe") =>
        new(_runner, () => winget, new WingetLog(_logPath)) { Deadline = TimeSpan.FromMilliseconds(300), RetryDeadline = TimeSpan.FromMilliseconds(300) };

    private Task<IReadOnlyDictionary<string, VersionResult>> Check(params string[] ids) =>
        NewService().GetLatestVersionsAsync(ids, CancellationToken.None);

    [TestMethod]
    public async Task AllPackages_AreQueriedInParallel()
    {
        _runner.Delay = TimeSpan.FromMilliseconds(150);
        _runner.Reply = _ => new ProcessResult(0, "Version\n-------\n1.2.3\n");
        var results = await Check("A", "B", "C", "D");
        Assert.IsTrue(results.Values.All(r => r.Version == "1.2.3"));
        Assert.AreEqual(4, _runner.MaxConcurrent);
    }

    [TestMethod]
    public async Task Timeout_IsReported_AndNotRetried()
    {
        _runner.Delay = TimeSpan.FromSeconds(5);
        var result = (await Check("A"))["A"];
        Assert.IsTrue(result.TimedOut);
        Assert.AreEqual(Strings.VersionTimeout, result.Error);
        Assert.AreEqual(1, _runner.Calls);
    }

    [TestMethod]
    public async Task Failure_IsRetriedOnce()
    {
        _runner.Reply = call => call == 1 ? new ProcessResult(1, "source busy") : new ProcessResult(0, "4.5.6");
        Assert.AreEqual("4.5.6", (await Check("A"))["A"].Version);
        Assert.AreEqual(2, _runner.Calls);
    }

    [TestMethod]
    public async Task TwoFailures_KeepWingetMessage()
    {
        _runner.Reply = _ => new ProcessResult(-1978335212, "No package found");
        var result = (await Check("A"))["A"];
        Assert.IsNull(result.Version);
        Assert.AreEqual("No package found", result.Error);
        Assert.AreEqual(2, _runner.Calls);
    }

    [TestMethod]
    public async Task NoVersionLine_IsUnrecognized()
    {
        _runner.Reply = _ => new ProcessResult(0, "Found AnyDesk 9");
        Assert.AreEqual(Strings.VersionUnrecognized, (await Check("A"))["A"].Error);
    }

    [TestMethod]
    public async Task UserCancel_Throws()
    {
        _runner.Delay = TimeSpan.FromSeconds(5);
        using var cancel = new CancellationTokenSource(50);
        await Assert.ThrowsAsync<OperationCanceledException>(() => NewService().GetLatestVersionsAsync(["A"], cancel.Token));
    }

    [TestMethod]
    public async Task Run_ReturnsExitCode_AndLogsCall()
    {
        _runner.Reply = _ => new ProcessResult(3010, "Installing\n  ██████▒▒▒  \nSuccessfully installed");
        Assert.AreEqual(3010, await NewService().RunAsync(["install", "--id", "X"]));
        var log = await File.ReadAllTextAsync(_logPath);
        StringAssert.Contains(log, "> winget install --id X");
        StringAssert.Contains(log, "Successfully installed");
        Assert.DoesNotContain("█", log);
    }

    [TestMethod]
    public void MissingWinget_IsNotAvailable() => Assert.IsFalse(NewService(winget: null).IsAvailable());
}
