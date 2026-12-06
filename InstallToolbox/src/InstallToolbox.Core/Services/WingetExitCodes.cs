using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

public static class WingetExitCodes
{
    public const int PackageNotFound = -1978335212;     // 0x8A150014
    public const int NoApplicableUpdate = -1978335189;  // 0x8A15002B

    public static WingetOutcome Map(int exitCode) => exitCode switch
    {
        0 => WingetOutcome.Ok,
        3010 or 1641 => WingetOutcome.OkRebootNeeded,
        PackageNotFound => WingetOutcome.PackageNotFound,
        NoApplicableUpdate => WingetOutcome.NoApplicableUpdate,
        _ => WingetOutcome.Failed,
    };
}
