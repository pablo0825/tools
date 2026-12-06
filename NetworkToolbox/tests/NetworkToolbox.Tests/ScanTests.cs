using System.Net.NetworkInformation;
using NetworkToolbox.Core;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class ScanTests
{
    [TestMethod]
    [DataRow("192.168.0.10", "255.255.255.0", "192.168.0.1", "192.168.0.254", "/24")]
    [DataRow("192.168.0.20", "255.255.255.240", "192.168.0.17", "192.168.0.30", "/28")]
    [DataRow("10.1.2.3", "255.255.0.0", "10.1.2.1", "10.1.2.254", "/16" + Strings.Only24Note)]
    [DataRow("192.168.0.9", "255.255.255.255", "192.168.0.9", "192.168.0.9", "/32")]
    [DataRow("192.168.0.9", "255.255.255.254", "192.168.0.8", "192.168.0.9", "/31")]
    public void Target_FromSubnet(string ip, string mask, string first, string last, string suffix)
    {
        var adapter = FakeNetwork.Adapter("Ethernet", ip) with { Masks = [mask] };
        var target = ScanTarget.FromAdapter(adapter)!;
        Assert.AreEqual((first, last), (target.First, target.Last));
        Assert.AreEqual($"Ethernet　{ip}{suffix}", target.Label);
    }

    [TestMethod]
    public void Target_NonContiguousMaskOrNoIp_IsNull()
    {
        Assert.IsNull(ScanTarget.FromAdapter(FakeNetwork.Adapter("x") with { Masks = ["255.0.255.0"] }));
        Assert.IsNull(ScanTarget.FromAdapter(FakeNetwork.Adapter("x") with { Ipv4 = [] }));
    }

    [TestMethod]
    public void Csv_QuotesAndHeader()
    {
        var csv = ScanCsv.Format([new ScanRow("192.168.0.2", true, "plc", "AA-BB-CC-DD-EE-FF", "Vendor, \"A\"")]);
        Assert.AreEqual("IP,狀態,名稱,MAC,廠商\r\n192.168.0.2,在線,plc,AA-BB-CC-DD-EE-FF,\"Vendor, \"\"A\"\"\"\r\n", csv);
    }

    [TestMethod]
    public async Task BasicPing_AtMost64InFlight_AllAddressesSorted()
    {
        var probe = new ConcurrencyProbe();
        var outcome = await new BasicPingScanner(probe).RunAsync(ScanRange.Parse("192.168.0.0", "192.168.0.199"), null, CancellationToken.None);
        Assert.HasCount(200, outcome.Rows);
        Assert.IsTrue(probe.MaxSeen is > 1 and <= BasicPingScanner.MaxInFlight, $"max {probe.MaxSeen}");
        Assert.AreEqual("192.168.0.0", outcome.Rows[0].Ip);
        Assert.AreEqual("192.168.0.199", outcome.Rows[^1].Ip);
        Assert.IsTrue(outcome.Rows.All(r => r.Online && r.Name == "" && r.Mac == ""));
    }

    [TestMethod]
    public async Task BasicPing_StopKeepsPartialResults()
    {
        using var stop = new CancellationTokenSource();
        var probe = new ConcurrencyProbe { AfterPings = (n) => { if (n == 70) stop.Cancel(); } };
        var outcome = await new BasicPingScanner(probe).RunAsync(ScanRange.Parse("192.168.0.0", "192.168.0.255"), null, stop.Token);
        Assert.IsTrue(outcome.Cancelled);
        Assert.IsTrue(outcome.Rows.Count is >= 70 and < 256, $"rows {outcome.Rows.Count}");
    }

    [TestMethod]
    public async Task Advanced_RunsConsoleWithRangeAndFile_ThenParses()
    {
        using var temp = new TempFolder();
        var runner = new FileWritingRunner("alive|plc|192.168.0.5|10-11-12-13-14-15|Vendor");
        var scanner = new AdvancedScanner(runner, () => "scanner.exe", temp.Path);
        var outcome = await scanner.RunAsync(ScanRange.Parse("192.168.0.1", "192.168.0.9"), null, CancellationToken.None);
        StringAssert.StartsWith(runner.Args, "/r:192.168.0.1-192.168.0.9 /f:" + temp.Path);
        Assert.AreEqual("plc", outcome.Rows.Single().Name);
        Assert.IsTrue(File.Exists(outcome.RawPath));
    }

    [TestMethod]
    public async Task Advanced_MissingConsole_Throws() =>
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() =>
            new AdvancedScanner(new FakeRunner(), () => null, ".").RunAsync(ScanRange.Parse("192.168.0.1", "192.168.0.1"), null, CancellationToken.None));

    [TestMethod]
    public void ViewModel_AdapterFillsRange()
    {
        var network = new FakeNetwork();
        network.Adapters.AddRange([FakeNetwork.Adapter("WSL", "172.16.0.1", isVirtual: true), FakeNetwork.Adapter("Ethernet")]);
        var vm = TestApp.Scan(network, new FakeScanner());
        vm.LoadAdapters();
        Assert.HasCount(1, vm.Adapters);
        Assert.AreEqual(("192.168.0.1", "192.168.0.254"), (vm.FirstIp, vm.LastIp));
    }

    [TestMethod]
    public async Task ViewModel_Done_ShowsSummary_AndOnlineFilter()
    {
        var scanner = new FakeScanner { Outcome = new([new("192.168.0.1", true), new("192.168.0.2", false), new("192.168.0.3", false)], false) };
        var vm = TestApp.Scan(new FakeNetwork(), scanner);
        (vm.FirstIp, vm.LastIp) = ("192.168.0.1", "192.168.0.3");
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual((BannerKind.Done, Strings.ScanDone), (vm.Banner.Kind, vm.Banner.Title));
        Assert.AreEqual((3, 1, 2), (vm.Total, vm.OnlineCount, vm.NoReplyCount));
        vm.OnlineOnly = true;
        Assert.HasCount(1, vm.VisibleRows);
        Assert.IsTrue(vm.SaveCsvCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task ViewModel_Stopped_SaysPartial()
    {
        var vm = TestApp.Scan(new FakeNetwork(), new FakeScanner { Outcome = new([new("192.168.0.1", true)], true) });
        (vm.FirstIp, vm.LastIp) = ("192.168.0.1", "192.168.0.3");
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(Strings.ScanStopped, vm.Banner.Title);
    }

    [TestMethod]
    public async Task ViewModel_BadRange_IsRedAndDoesNotScan()
    {
        var scanner = new FakeScanner();
        var vm = TestApp.Scan(new FakeNetwork(), scanner);
        (vm.FirstIp, vm.LastIp) = ("10.0.0.1", "10.0.9.1");
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual((BannerKind.Error, Strings.RangeTooLarge), (vm.Banner.Kind, vm.Banner.Text));
        Assert.IsNull(scanner.LastRange);
    }

    [TestMethod]
    public async Task ViewModel_SaveCsvCopiesRaw_AndImagesArePaged()
    {
        using var temp = new TempFolder();
        var raw = Path.Combine(temp.Path, "raw.txt");
        File.WriteAllText(raw, "RAW");
        var rows = Enumerable.Range(1, 30).Select(i => new ScanRow($"192.168.0.{i}", true)).ToList();
        var images = new FakeImages();
        var vm = TestApp.Scan(new FakeNetwork(), new FakeScanner { Outcome = new(rows, false, raw) },
            new FakeDialogs { FolderToPick = temp.Path }, images);
        (vm.FirstIp, vm.LastIp) = ("192.168.0.1", "192.168.0.30");
        await vm.StartCommand.ExecuteAsync();
        vm.SaveCsvCommand.Execute(null);
        vm.SaveImageCommand.Execute(null);
        var saved = Directory.GetFiles(Path.Combine(temp.Path, Strings.CategoryScan)).Select(Path.GetFileName).ToList();
        Assert.IsTrue(saved.Any(f => f!.EndsWith(".csv")) && saved.Any(f => f!.EndsWith(".csv.raw.txt")));
        Assert.AreEqual((30, Strings.ImageTitle("192.168.0.1-192.168.0.30", false)), images.Exports.Single());
        Assert.AreEqual(Strings.SavedImages(2), vm.SaveNote);
    }

    [TestMethod]
    public void ToolLocator_FirstExisting()
    {
        var real = Path.GetTempFileName();
        try { Assert.AreEqual(real, ToolLocator.FirstExisting(["/no/such/file.exe", real])); }
        finally { File.Delete(real); }
    }

    private sealed class ConcurrencyProbe : INetworkProbe
    {
        private int _inFlight, _done;
        public int MaxSeen;
        public Action<int>? AfterPings;

        public async Task<PingOutcome> PingAsync(string ip, int timeoutMs, int? ttl, CancellationToken token)
        {
            var now = Interlocked.Increment(ref _inFlight);
            InterlockedMax(ref MaxSeen, now);
            await Task.Delay(5, CancellationToken.None);
            Interlocked.Decrement(ref _inFlight);
            AfterPings?.Invoke(Interlocked.Increment(ref _done));
            return new PingOutcome(IPStatus.Success, ip, 1, 64);
        }

        public Task<TcpOutcome> ConnectAsync(string ip, int port, int timeoutMs, CancellationToken token) => throw new NotSupportedException();

        private static void InterlockedMax(ref int target, int value)
        {
            int current;
            while ((current = target) < value && Interlocked.CompareExchange(ref target, value, current) != current) { }
        }
    }

    private sealed class FileWritingRunner(string content) : IProcessRunner
    {
        public string Args { get; private set; } = "";

        public Task<ProcessResult> RunAsync(string exe, IReadOnlyList<string> args, CancellationToken token, System.Text.Encoding? encoding = null)
        {
            Args = string.Join(' ', args);
            File.WriteAllText(args[1][3..], content);
            return Task.FromResult(new ProcessResult(0, "", ""));
        }
    }
}
