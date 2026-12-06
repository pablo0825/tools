using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class HiddenProcessRunnerTests
{
    private static (string File, string[] Args) Shell(string script) => OperatingSystem.IsWindows()
        ? ("cmd.exe", ["/c", script])
        : ("/bin/sh", ["-c", script]);

    [TestMethod]
    public async Task Run_ReturnsExitCodeAndOutput()
    {
        var (file, args) = Shell("echo hello&& exit 3");
        var result = await new HiddenProcessRunner().RunAsync(file, args, CancellationToken.None);
        Assert.AreEqual(3, result.ExitCode);
        StringAssert.Contains(result.Output, "hello");
    }

    [TestMethod]
    public async Task Cancel_KillsAndThrows()
    {
        var (file, args) = OperatingSystem.IsWindows() ? ("ping.exe", new[] { "-n", "30", "127.0.0.1" }) : Shell("sleep 30");
        using var cancel = new CancellationTokenSource(200);
        await Assert.ThrowsAsync<OperationCanceledException>(() => new HiddenProcessRunner().RunAsync(file, args, cancel.Token));
    }
}
