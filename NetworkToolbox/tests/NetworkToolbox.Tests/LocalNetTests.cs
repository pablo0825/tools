using NetworkToolbox.Core;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class LocalNetTests
{
    [TestMethod]
    [DataRow("Hyper-V Virtual Ethernet Adapter", true)]
    [DataRow("Microsoft Hyper-V Network Adapter", false)]
    [DataRow("VirtualBox Host-Only Ethernet Adapter", true)]
    [DataRow("VMware Virtual Ethernet Adapter for VMnet8", true)]
    [DataRow("TAP-Windows Adapter V9", true)]
    [DataRow("Realtek PCIe GbE Family Controller", false)]
    [DataRow("Intel(R) Wi-Fi 6 AX201 160MHz", false)]
    public void LooksVirtual_MatchesV039Pattern(string description, bool expected) =>
        Assert.AreEqual(expected, AdapterInfo.LooksVirtual(description, false));

    [TestMethod]
    public void LooksVirtual_LoopbackType() => Assert.IsTrue(AdapterInfo.LooksVirtual("anything", true));

    [TestMethod]
    public void NormalizeId_StripsBracesAndUppercases() =>
        Assert.AreEqual("A902D133-DA6C", AdapterInfo.NormalizeId("{a902d133-da6c}"));

    [TestMethod]
    public void AdapterTexts_UseDashWhenEmpty()
    {
        var a = FakeNetwork.Adapter("Wi-Fi", up: false);
        Assert.AreEqual("—", a.GatewayText);
        Assert.AreEqual(Strings.Disconnected, a.StatusText);
        Assert.IsFalse(a.IsMain);
    }

    [TestMethod]
    public void ForDisplay_MainFirst_HidesVirtualAndDown()
    {
        var list = new[]
        {
            FakeNetwork.Adapter("B"), FakeNetwork.Adapter("A"), FakeNetwork.Adapter("Main", gateway: "192.168.0.1"),
            FakeNetwork.Adapter("Down", up: false), FakeNetwork.Adapter("WSL", isVirtual: true),
        };
        CollectionAssert.AreEqual(new[] { "Main", "A", "B" }, AdapterOrder.ForDisplay(list, false).Select(a => a.Name).ToList());
        CollectionAssert.AreEqual(new[] { "Main", "A", "B", "WSL", "Down" }, AdapterOrder.ForDisplay(list, true).Select(a => a.Name).ToList());
    }

    /// <summary>CI runner / VM guest: the only NIC is "Microsoft Hyper-V Network Adapter", up, IPv4, gateway.</summary>
    private static AdapterInfo VmGuestNic() => new("A902D133-DA6C-4CD1-BD2C-6E0E9683147F", "Ethernet 3",
        "Microsoft Hyper-V Network Adapter", ["192.168.0.22"], ["255.255.255.0"], ["192.168.0.1"], true,
        AdapterInfo.LooksVirtual("Microsoft Hyper-V Network Adapter", false));

    [TestMethod]
    public void ForDisplay_ShowsVmGuestNic()
    {
        var nic = VmGuestNic();
        Assert.IsFalse(nic.IsVirtual);
        Assert.IsTrue(nic.IsMain);
        Assert.AreEqual("Ethernet 3", AdapterOrder.ForDisplay([nic], false).Single().Name);
    }

    [TestMethod]
    public void ForDisplay_NeverHidesMainAdapter_EvenIfVirtual()
    {
        var vpn = FakeNetwork.Adapter("VPN", gateway: "192.168.0.1", isVirtual: true);
        var wsl = FakeNetwork.Adapter("vEthernet (WSL)", isVirtual: true);
        CollectionAssert.AreEqual(new[] { "VPN" }, AdapterOrder.ForDisplay([vpn, wsl], false).Select(a => a.Name).ToList());
    }

    [TestMethod]
    public async Task VmGuestNic_FillsLocalNetAndScanAdapters()
    {
        var network = new FakeNetwork();
        network.Adapters.Add(VmGuestNic());
        var localNet = TestApp.LocalNet(network, new FakeRunner(), TestApp.Folder());
        await localNet.RefreshAsync();
        var scan = TestApp.Scan(network, new FakeScanner());
        scan.LoadAdapters();
        Assert.HasCount(1, localNet.Rows);
        Assert.AreEqual(("192.168.0.1", "192.168.0.254"), (scan.FirstIp, scan.LastIp));
    }

    [TestMethod]
    public void Report_HasTableAndIpconfig()
    {
        var text = LocalNetReport.Format([FakeNetwork.Adapter("Ethernet", gateway: "192.168.0.1")], "IPCONFIG-TEXT", new DateTime(2026, 1, 2, 3, 4, 5));
        StringAssert.Contains(text, "2026-01-02 03:04:05");
        StringAssert.Contains(text, "Ethernet\t192.168.0.10\t255.255.255.0\t192.168.0.1\t" + Strings.Connected);
        StringAssert.Contains(text, "ipconfig /all");
        StringAssert.Contains(text, "IPCONFIG-TEXT");
    }

    [TestMethod]
    public async Task Refresh_LoadsRows_AndRunsIpconfigAll()
    {
        var network = new FakeNetwork();
        network.Adapters.AddRange([FakeNetwork.Adapter("Ethernet"), FakeNetwork.Adapter("WSL", isVirtual: true)]);
        var runner = new FakeRunner();
        var vm = TestApp.LocalNet(network, runner, TestApp.Folder());
        await vm.RefreshAsync();
        Assert.HasCount(1, vm.Rows);
        CollectionAssert.AreEqual(new[] { "ipconfig.exe /all" }, runner.Calls);
        vm.ShowAll = true;
        Assert.HasCount(2, vm.Rows);
    }

    [TestMethod]
    public async Task Refresh_IpconfigFailure_ShowsRedBanner()
    {
        var runner = new FakeRunner { Result = new ProcessResult(1, "", "") };
        var vm = TestApp.LocalNet(new FakeNetwork(), runner, TestApp.Folder());
        await vm.RefreshAsync();
        Assert.AreEqual(BannerKind.Error, vm.Banner.Kind);
        Assert.AreEqual(Strings.IpconfigFailed, vm.Banner.Text);
    }

    [TestMethod]
    public async Task Save_WritesTxtIntoCategoryFolder()
    {
        using var temp = new TempFolder();
        var network = new FakeNetwork();
        network.Adapters.Add(FakeNetwork.Adapter("Ethernet"));
        var runner = new FakeRunner { Result = new ProcessResult(0, "IPCONFIG", "") };
        var vm = TestApp.LocalNet(network, runner, TestApp.Folder(new FakeDialogs { FolderToPick = temp.Path }));
        await vm.RefreshAsync();
        vm.SaveCommand.Execute(null);
        var file = Directory.GetFiles(Path.Combine(temp.Path, Strings.CategoryLocalNet)).Single();
        StringAssert.Contains(File.ReadAllText(file), "IPCONFIG");
        Assert.AreEqual(BannerKind.Done, vm.Banner.Kind);
        Assert.AreEqual(Path.GetFileName(file), vm.Banner.Text);
    }

    [TestMethod]
    public void Save_CancelledPicker_WritesNothing()
    {
        var vm = TestApp.LocalNet(new FakeNetwork(), new FakeRunner(), TestApp.Folder());
        vm.SaveCommand.Execute(null);
        Assert.AreEqual(BannerKind.Hidden, vm.Banner.Kind);
    }

    [TestMethod]
    public async Task ProcessRunner_CapturesOutputAndExitCode()
    {
        var result = await new ProcessRunner().RunAsync("dotnet", ["--version"], CancellationToken.None);
        Assert.AreEqual(0, result.ExitCode);
        StringAssert.StartsWith(result.Output, "11.");
    }

    [TestMethod]
    public void NetworkInfo_ReadsAdaptersWithoutThrowing() =>
        Assert.IsNotNull(new NetworkInfoService().GetAdapters());
}
