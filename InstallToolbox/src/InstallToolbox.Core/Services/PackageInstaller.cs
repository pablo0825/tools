using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

/// <summary>Installs / removes one package with winget and checks the result by detecting again.</summary>
public sealed class PackageInstaller(IWingetService winget, IDetectionService detection, IUrlOpener urls) : IPackageInstaller
{
    public async Task<OperationResult> InstallAsync(Package package, string version)
    {
        if ((await StateOf(package)).Installed) return new OperationResult(true, Strings.AlreadyInstalledSkipped);
        if (!VersionParser.IsVersion(version)) return new OperationResult(false, Strings.InvalidVersion);
        var code = await winget.RunAsync(WingetArgs.Install(package, version));
        return await FinishAsync(package, code, expectInstalled: true);
    }

    public async Task<OperationResult> UninstallAsync(Package package)
    {
        var code = await winget.RunAsync(WingetArgs.Uninstall((await StateOf(package)).UninstallId));
        return await FinishAsync(package, code, expectInstalled: false);
    }

    public async Task<NpcapResult> InstallNpcapAsync()
    {
        if (detection.IsNpcapInstalled()) return NpcapResult.AlreadyInstalled;
        foreach (var id in PackageCatalog.NpcapIds)
        {
            var code = await winget.RunAsync(WingetArgs.InstallInteractive(id));
            if (detection.IsNpcapInstalled()) return NpcapResult.Installed;
            if (code != WingetExitCodes.PackageNotFound) return NpcapResult.Failed; // found but not installed, e.g. cancelled
        }
        urls.Open(PackageCatalog.NpcapDownloadUrl);
        return NpcapResult.OpenedDownloadPage;
    }

    private async Task<OperationResult> FinishAsync(Package package, int code, bool expectInstalled)
    {
        var outcome = WingetExitCodes.Map(code);
        if (outcome is not (WingetOutcome.Ok or WingetOutcome.OkRebootNeeded)) return new OperationResult(false, FailureText(outcome, code));
        if ((await StateOf(package)).Installed != expectInstalled) return new OperationResult(false, Strings.Unchanged);
        var reboot = outcome == WingetOutcome.OkRebootNeeded;
        return new OperationResult(true, reboot ? Strings.DoneRebootNeeded : Strings.Done, reboot);
    }

    private string FailureText(WingetOutcome outcome, int code) => outcome switch
    {
        WingetOutcome.PackageNotFound => Strings.PackageNotFound,
        WingetOutcome.NoApplicableUpdate => Strings.NoApplicableUpdate,
        _ => Strings.WingetFailed(code, winget.LogPath),
    };

    private async Task<PackageState> StateOf(Package package) =>
        (await detection.DetectAsync()).GetValueOrDefault(package.Id) ?? PackageState.Missing(package.Id);
}
