using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

/// <summary>Rows found (sorted by IP), whether the user stopped early, and the raw scanner file if any.</summary>
public sealed record ScanOutcome(List<ScanRow> Rows, bool Cancelled, string? RawPath = null);

public interface IScanner
{
    /// <summary>Cancelling stops the scan and returns the partial rows (never throws for cancel).</summary>
    Task<ScanOutcome> RunAsync(ScanRange range, IProgress<int>? progress, CancellationToken token);
}
