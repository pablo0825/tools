using InstallToolbox.Core.Models;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

internal sealed class FakeDetection : IDetectionService
{
    public Dictionary<string, PackageState> States { get; } = [];
    public bool NpcapInstalled { get; set; } = true;
    public int DetectCalls { get; private set; }

    public void SetInstalled(string id, string version = "1.0") => States[id] = new PackageState(true, version, id);

    public Task<IReadOnlyDictionary<string, PackageState>> DetectAsync()
    {
        DetectCalls++;
        return Task.FromResult<IReadOnlyDictionary<string, PackageState>>(new Dictionary<string, PackageState>(States));
    }

    public bool IsNpcapInstalled() => NpcapInstalled;
}
