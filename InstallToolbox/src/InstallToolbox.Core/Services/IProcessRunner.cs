using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.Services;

public interface IProcessRunner
{
    /// <summary>Runs without a console window; cancelling kills the process tree and throws.</summary>
    Task<ProcessResult> RunAsync(string file, IReadOnlyList<string> args, CancellationToken cancel);
}
