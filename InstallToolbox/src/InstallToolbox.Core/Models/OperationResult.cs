namespace InstallToolbox.Core.Models;

/// <summary>Outcome of installing or removing one package.</summary>
public sealed record OperationResult(bool Ok, string Message, bool RebootNeeded = false);
