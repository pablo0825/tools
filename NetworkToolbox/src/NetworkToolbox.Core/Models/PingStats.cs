namespace NetworkToolbox.Core.Models;

/// <summary>Running totals for continuous ping (immutable; Add returns a new value).</summary>
public sealed record PingStats(int Sent, int Received, long TotalMs)
{
    public static readonly PingStats Empty = new(0, 0, 0);

    public double LossPercent => Sent == 0 ? 0 : 100.0 * (Sent - Received) / Sent;
    public bool HasLoss => Received < Sent;
    public string LossText => $"{LossPercent:0.0}%";
    public string AverageText => Received == 0 ? "—" : $"{(double)TotalMs / Received:0.0} ms";

    public PingStats Add(PingOutcome outcome) => outcome.Success
        ? new PingStats(Sent + 1, Received + 1, TotalMs + outcome.RoundtripMs)
        : this with { Sent = Sent + 1 };
}
