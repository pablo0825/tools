using System.Text;

namespace NetworkToolbox.Core.Services;

public sealed record ProcessResult(int ExitCode, string Output, string Error);

public interface IProcessRunner
{
    /// <summary>Runs without a window; on cancel the process tree is killed and the task is cancelled.</summary>
    Task<ProcessResult> RunAsync(string exe, IReadOnlyList<string> args, CancellationToken token, Encoding? encoding = null);
}
