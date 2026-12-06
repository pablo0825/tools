using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetworkToolbox.Core;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class ConnectionTests
{
    private static readonly PingOutcome Timeout = new(IPStatus.TimedOut, null, 1000, null);

    [TestMethod]
    public void PingStats_CountsLossAndAverage()
    {
        var stats = PingStats.Empty.Add(new(IPStatus.Success, "x", 1, 64)).Add(new(IPStatus.Success, "x", 2, 64)).Add(Timeout);
        Assert.AreEqual(3, stats.Sent);
        Assert.AreEqual(2, stats.Received);
        Assert.AreEqual("33.3%", stats.LossText);
        Assert.AreEqual("1.5 ms", stats.AverageText);
        Assert.AreEqual("—", PingStats.Empty.AverageText);
    }

    [TestMethod]
    public void Texts_MatchDesign()
    {
        Assert.AreEqual("回覆自 192.168.0.5  時間=1ms  TTL=64", ConnectionText.Ping(new(IPStatus.Success, "192.168.0.5", 1, 64)));
        Assert.AreEqual(Strings.PingTimedOut, ConnectionText.Ping(Timeout));
        Assert.AreEqual("2  192.168.0.1  3 ms  " + Strings.PingTtlExpired, ConnectionText.Hop(2, new(IPStatus.TtlExpired, "192.168.0.1", 3, null)));
        Assert.AreEqual("3  *  " + Strings.PingTimedOut, ConnectionText.Hop(3, Timeout));
        Assert.AreEqual("TCP 502 連線逾時", ConnectionText.Tcp(502, new(TcpResult.TimedOut, 3000)));
        StringAssert.Matches(ConnectionText.Stamp(DateTime.Now, "x"), new(@"^\[\d\d:\d\d:\d\d\] x$"));
    }

    [TestMethod]
    public async Task Ping_RunsUntilStop_KeepsStatsAndLog()
    {
        var probe = new FakeProbe();
        var vm = TestApp.Connection(probe);
        probe.OnPing = n => { if (n == 3) vm.Stop(); };
        vm.Target = "192.168.0.5";
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(3, vm.Stats.Sent);
        Assert.IsTrue(vm.ShowStats);
        Assert.AreEqual(BannerKind.Done, vm.Banner.Kind);
        Assert.AreEqual(Strings.TestStopped, vm.Banner.Title);
        StringAssert.Contains(vm.Log[0].Text, Strings.PingHeader("192.168.0.5"));
        StringAssert.EndsWith(vm.Log[^1].Text, Strings.TestStopped);
        Assert.AreEqual(Strings.NotSaved, vm.SaveState);
        Assert.IsFalse(vm.IsRunning);
    }

    [TestMethod]
    public async Task InvalidTarget_ShowsRedBanner_AndDoesNotRun()
    {
        var probe = new FakeProbe();
        var vm = TestApp.Connection(probe);
        vm.Target = "192.168.0";
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(BannerKind.Error, vm.Banner.Kind);
        Assert.AreEqual(0, probe.Pings);
    }

    [TestMethod]
    public async Task Tcp_InvalidPort_IsRejected_PortOnlyEnabledForTcp()
    {
        var vm = TestApp.Connection(new FakeProbe());
        Assert.IsFalse(vm.IsPortEnabled);
        vm.ModeIndex = 1;
        Assert.IsTrue(vm.IsPortEnabled);
        (vm.Target, vm.Port) = ("192.168.0.5", "70000");
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(Strings.InvalidPort, vm.Banner.Text);
    }

    [TestMethod]
    public async Task Tcp_LogsOneResult()
    {
        var vm = TestApp.Connection(new FakeProbe { Tcp = new(TcpResult.Connected, 12) });
        (vm.ModeIndex, vm.Target) = (1, "192.168.0.5");
        await vm.StartCommand.ExecuteAsync();
        StringAssert.Contains(vm.Log[1].Text, "TCP 502 連線成功：12 ms");
        Assert.AreEqual(Strings.TestDone, vm.Banner.Title);
    }

    [TestMethod]
    public async Task Trace_StopsAtDestination()
    {
        var probe = new FakeProbe
        {
            Reply = (ip, ttl) => ttl < 3 ? new(IPStatus.TtlExpired, "192.168.0.1", 1, null) : new(IPStatus.Success, ip, 1, null),
        };
        var vm = TestApp.Connection(probe);
        (vm.ModeIndex, vm.Target) = (2, "192.168.0.5");
        await vm.StartCommand.ExecuteAsync();
        CollectionAssert.AreEqual(new int?[] { 1, 2, 3 }, probe.Ttls);
    }

    [TestMethod]
    public async Task Save_WritesLog_AndInputsDoNotRewriteIt()
    {
        using var temp = new TempFolder();
        var vm = TestApp.Connection(new FakeProbe(), new FakeDialogs { FolderToPick = temp.Path });
        (vm.ModeIndex, vm.Target) = (1, "192.168.0.5");
        await vm.StartCommand.ExecuteAsync();
        vm.Target = "192.168.0.99";
        vm.SaveCommand.Execute(null);
        var file = Directory.GetFiles(Path.Combine(temp.Path, Strings.CategoryConnection)).Single();
        StringAssert.Contains(File.ReadAllText(file), "192.168.0.5");
        Assert.DoesNotContain("192.168.0.99", File.ReadAllText(file));
        Assert.AreEqual(Strings.SavedFile(Path.GetFileName(file)), vm.SaveState);
    }

    [TestMethod]
    public async Task NewRun_WithUnsavedLog_AsksFirst()
    {
        var dialogs = new FakeDialogs { ConfirmAnswer = false };
        var vm = TestApp.Connection(new FakeProbe(), dialogs);
        (vm.ModeIndex, vm.Target) = (1, "192.168.0.5");
        await vm.StartCommand.ExecuteAsync();
        var lines = vm.Log.Count;
        await vm.StartCommand.ExecuteAsync();
        Assert.HasCount(1, dialogs.Confirmations);
        Assert.AreEqual(lines, vm.Log.Count);
    }

    [TestMethod]
    public async Task Probe_TcpConnectsToLocalListener()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var outcome = await new NetworkProbe().ConnectAsync("127.0.0.1", port, 3000, CancellationToken.None);
            Assert.AreEqual(TcpResult.Connected, outcome.Result);
        }
        finally { listener.Stop(); }
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Probe_PingsLoopback()
    {
        var outcome = await new NetworkProbe().PingAsync("127.0.0.1", 1000, null, CancellationToken.None);
        Assert.IsTrue(outcome.Success);
    }
}
