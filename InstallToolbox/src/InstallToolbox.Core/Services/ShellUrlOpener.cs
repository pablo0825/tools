using System.ComponentModel;
using System.Diagnostics;

namespace InstallToolbox.Core.Services;

/// <summary>Opens a web page in the default browser.</summary>
public sealed class ShellUrlOpener : IUrlOpener
{
    public void Open(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
        catch (Win32Exception) { } // no browser: the message still tells the user where to go
    }
}
