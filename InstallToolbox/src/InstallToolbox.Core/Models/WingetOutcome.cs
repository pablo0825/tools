namespace InstallToolbox.Core.Models;

public enum WingetOutcome
{
    Ok,
    OkRebootNeeded,
    PackageNotFound,
    NoApplicableUpdate,
    Failed,
}
