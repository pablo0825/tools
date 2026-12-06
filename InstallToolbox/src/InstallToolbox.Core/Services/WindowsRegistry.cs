using System.Runtime.Versioning;
using System.Security;
using InstallToolbox.Core.Models;
using Microsoft.Win32;

namespace InstallToolbox.Core.Services;

/// <summary>Reads the Windows registry; returns nothing on other OSes.</summary>
public sealed class WindowsRegistry : IRegistryReader
{
    private const string Uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
    private const string UninstallWow = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall";
    private const string PythonCore = @"SOFTWARE\Python\PythonCore";
    private const string PythonCoreWow = @"SOFTWARE\WOW6432Node\Python\PythonCore";

    public IReadOnlyList<InstalledEntry> UninstallEntries()
    {
        if (!OperatingSystem.IsWindows()) return [];
        return [.. ReadSubKeys(Registry.LocalMachine, Uninstall, ToEntry)
            .Concat(ReadSubKeys(Registry.LocalMachine, UninstallWow, ToEntry))
            .Concat(ReadSubKeys(Registry.CurrentUser, Uninstall, ToEntry))];
    }

    public IReadOnlyList<string> PythonExePaths()
    {
        if (!OperatingSystem.IsWindows()) return [];
        return [.. ReadSubKeys(Registry.CurrentUser, PythonCore, ToPythonExe)
            .Concat(ReadSubKeys(Registry.LocalMachine, PythonCore, ToPythonExe))
            .Concat(ReadSubKeys(Registry.LocalMachine, PythonCoreWow, ToPythonExe))];
    }

    public bool ServiceExists(string name)
    {
        if (!OperatingSystem.IsWindows()) return false;
        using var key = TryOpen(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\" + name);
        return key != null;
    }

    [SupportedOSPlatform("windows")]
    private static List<T> ReadSubKeys<T>(RegistryKey hive, string path, Func<RegistryKey, T?> read) where T : class
    {
        using var parent = TryOpen(hive, path);
        var result = new List<T>();
        foreach (var name in parent?.GetSubKeyNames() ?? [])
        {
            using var key = TryOpen(parent!, name);
            if (key != null && read(key) is { } value) result.Add(value);
        }
        return result;
    }

    [SupportedOSPlatform("windows")]
    private static InstalledEntry? ToEntry(RegistryKey key) =>
        key.GetValue("DisplayName") is string { Length: > 0 } name
            ? new InstalledEntry(name, key.GetValue("DisplayVersion") as string ?? Strings.ExeVersionUnknown)
            : null;

    [SupportedOSPlatform("windows")]
    private static string? ToPythonExe(RegistryKey versionKey)
    {
        using var key = TryOpen(versionKey, "InstallPath");
        if (key?.GetValue("ExecutablePath") is string { Length: > 0 } exe) return exe;
        return key?.GetValue("") is string { Length: > 0 } folder ? Path.Combine(folder, "python.exe") : null;
    }

    [SupportedOSPlatform("windows")]
    private static RegistryKey? TryOpen(RegistryKey parent, string name)
    {
        try { return parent.OpenSubKey(name); }
        catch (Exception e) when (e is SecurityException or UnauthorizedAccessException) { return null; }
    }
}
