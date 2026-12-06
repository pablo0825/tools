using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public sealed record CaptureRequest(string Device, string OutputPath, int Seconds, string? TargetIp);

/// <summary>Completed = the pcapng was closed cleanly. Packets is null when dumpcap did not say.</summary>
public sealed record CaptureResult(bool Completed, long? Packets, string Message = "");

public sealed record PreviewSnapshot(long? Count, IReadOnlyList<PacketRow> Rows, string Error = "");

/// <summary>One running capture segment.</summary>
public interface ICaptureSession : IDisposable
{
    Task<CaptureResult> Completion { get; }

    /// <summary>Asks the capture to close its file (Ctrl+C); Completion finishes when it has.</summary>
    void RequestStop();

    PreviewSnapshot Preview();
}

public interface ICaptureEngine
{
    /// <summary>Checks tools and Npcap, then starts a segment. Throws InvalidOperationException with a user message.</summary>
    Task<ICaptureSession> StartAsync(CaptureRequest request);
}
