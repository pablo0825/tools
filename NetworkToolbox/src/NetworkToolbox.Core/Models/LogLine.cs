namespace NetworkToolbox.Core.Models;

public enum LogKind
{
    Normal,
    Info,
    Warning,
}

public sealed record LogLine(string Text, LogKind Kind);
