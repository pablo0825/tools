namespace InstallToolbox.Core.Models;

/// <summary>Detection result for one package.</summary>
public sealed record PackageState(bool Installed, string Version, string UninstallId)
{
    public static PackageState Missing(string id) => new(false, "", id);
}
