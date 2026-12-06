namespace InstallToolbox.Core.Models;

/// <summary>The seven applications this toolbox installs (same list as v0.3.9).</summary>
public static class PackageCatalog
{
    public const string WiresharkId = "WiresharkFoundation.Wireshark";
    public const string NpcapServiceName = "npcap";
    public const string NpcapDownloadUrl = "https://npcap.com/#download";

    /// <summary>Npcap winget ids, tried in order. Free Npcap cannot install silently.</summary>
    public static readonly IReadOnlyList<string> NpcapIds = ["Insecure.Npcap", "Nmap.Npcap"];

    public static readonly IReadOnlyList<Package> All =
    [
        new(WiresharkId, "Wireshark", @"^Wireshark(?:\s|$)", [@"Wireshark\Wireshark.exe"], "Wireshark.exe"),
        new("Famatech.AdvancedIPScanner", "Advanced IP Scanner", @"^Advanced IP Scanner(?:\s|$)",
            [@"Advanced IP Scanner\advanced_ip_scanner.exe"], "advanced_ip_scanner.exe"),
        new("AnyDesk.AnyDesk", "AnyDesk", @"^AnyDesk(?:\s|$)", [@"AnyDesk\AnyDesk.exe"], "AnyDesk.exe"),
        new("Git.Git", "Git", @"^Git(?:$|\s)", [@"Git\cmd\git.exe", @"Programs\Git\cmd\git.exe"], "git.exe", RequireExe: true),
        new("OpenJS.NodeJS.LTS", "Node.js", @"^Node\.js$", [@"nodejs\node.exe"], "node.exe"),
        new("Python.Python.3.14", "Python", @"^Python 3\.\d+(?:\.\d+)?(?:\s|$)", [], "",
            Override: "/quiet InstallAllUsers=1 PrependPath=1 Include_test=0"),
        new("Microsoft.VisualStudioCode", "Visual Studio Code", @"^(?:Microsoft )?Visual Studio Code(?: \(User\))?$",
            [@"Microsoft VS Code\Code.exe", @"Programs\Microsoft VS Code\Code.exe"], "Code.exe"),
    ];
}
