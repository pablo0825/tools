using InstallToolbox.Core.Models;

namespace InstallToolbox.Core.ViewModels;

/// <summary>Turns operation results into the one-line summary under the buttons.</summary>
public static class ResultMessages
{
    public static List<string> Summarize(IReadOnlyList<(string Name, OperationResult Result)> results)
    {
        var lines = results.Where(r => !r.Result.Ok).Select(r => Strings.PackageResult(r.Name, r.Result.Message)).ToList();
        if (lines.Count == 0) lines.Add(Strings.AllDone);
        if (results.Any(r => r.Result.Ok && r.Result.RebootNeeded)) lines.Add(Strings.RebootHint);
        return lines;
    }

    public static string? Npcap(NpcapResult result) => result switch
    {
        NpcapResult.Installed => Strings.NpcapInstalled,
        NpcapResult.OpenedDownloadPage => Strings.NpcapManual,
        NpcapResult.Failed => Strings.NpcapFailed,
        _ => null,
    };
}
