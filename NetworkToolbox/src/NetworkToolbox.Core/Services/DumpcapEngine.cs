namespace NetworkToolbox.Core.Services;

/// <summary>Real capture: dumpcap + TShark from the Wireshark install, Npcap service required.</summary>
public sealed class DumpcapEngine(IProcessRunner runner) : ICaptureEngine
{
    public async Task<ICaptureSession> StartAsync(CaptureRequest request)
    {
        var dumpcap = ToolLocator.FindWireshark("dumpcap.exe") ?? throw new InvalidOperationException(Strings.DumpcapMissing);
        if (!await NpcapInstalledAsync()) throw new InvalidOperationException(Strings.NpcapMissing);
        var tshark = ToolLocator.FindWireshark("tshark.exe") ?? throw new InvalidOperationException(Strings.TsharkMissing);
        return new DumpcapSession(dumpcap, tshark, request);
    }

    /// <summary>Npcap is detected by its Windows service ("sc query" fails with 1060 when absent).</summary>
    private async Task<bool> NpcapInstalledAsync()
    {
        var sc = Path.Combine(Environment.SystemDirectory, "sc.exe");
        return (await runner.RunAsync(sc, ["query", "npcap"], CancellationToken.None)).ExitCode == 0;
    }
}
