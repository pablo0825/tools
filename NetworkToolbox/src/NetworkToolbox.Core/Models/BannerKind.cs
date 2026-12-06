namespace NetworkToolbox.Core.Models;

/// <summary>Status banner colour (spec: shared rule). Hidden = no banner.</summary>
public enum BannerKind
{
    Hidden,
    Idle,
    Running,
    Done,
    Paused,
    Error,
}
