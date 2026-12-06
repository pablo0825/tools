using NetworkToolbox.Core;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;
using NetworkToolbox.Core.ViewModels;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class CaptureViewModelTests
{
    private TempFolder _pending = null!;
    private FakeNetwork _network = null!;
    private FakeCaptureEngine _engine = null!;
    private FakeClock _clock = null!;

    [TestInitialize]
    public void Setup()
    {
        (_pending, _network, _engine, _clock) = (new TempFolder(), new FakeNetwork(), new FakeCaptureEngine(), new FakeClock());
        _network.Adapters.Add(FakeNetwork.Adapter("Ethernet") with { Id = "A902D133-DA6C-4CD1-BD2C-6E0E9683147F" });
    }

    [TestCleanup]
    public void Cleanup() => _pending.Dispose();

    private CaptureViewModel NewVm(FakeDialogs? dialogs = null)
    {
        var vm = TestApp.Capture(_network, _engine, _pending.Path, _clock, dialogs);
        vm.Initialize();
        return vm;
    }

    [TestMethod]
    public async Task Start_UsesGuidDeviceAndDuration_StopLeavesUnsavedSegment()
    {
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(CaptureState.Running, vm.State);
        Assert.AreEqual(new CaptureRequest(@"\Device\NPF_{A902D133-DA6C-4CD1-BD2C-6E0E9683147F}", _engine.Requests[0].OutputPath, 300, null), _engine.Requests[0]);
        Assert.IsFalse(vm.SaveCommand.CanExecute(null));
        vm.StopCommand.Execute(null);
        await vm.Completion;
        Assert.AreEqual((CaptureState.Stopped, BannerKind.Done), (vm.State, vm.Banner.Kind));
        Assert.AreEqual(Strings.SegmentsUnsaved(1), vm.SegmentsNote);
        Assert.IsTrue(vm.SaveCommand.CanExecute(null));
        Assert.AreEqual(CaptureTime.Packets(42), vm.PacketText);
        Assert.IsTrue(_engine.Current!.Disposed);
    }

    [TestMethod]
    public async Task PauseThenResume_NewSegmentWithRemainingTime()
    {
        var vm = NewVm();
        (vm.TargetIp, vm.Minutes) = ("192.168.0.20", "5");
        await vm.StartCommand.ExecuteAsync();
        _clock.Now = _clock.Now.AddSeconds(60);
        await vm.PauseCommand.ExecuteAsync();
        await vm.Completion;
        Assert.AreEqual((CaptureState.Paused, BannerKind.Paused, Strings.Resume), (vm.State, vm.Banner.Kind, vm.PauseLabel));
        await vm.PauseCommand.ExecuteAsync();
        Assert.AreEqual(CaptureState.Running, vm.State);
        Assert.AreEqual((240, "192.168.0.20"), (_engine.Requests[1].Seconds, _engine.Requests[1].TargetIp));
        vm.Stop();
        await vm.Completion;
        Assert.AreEqual(2, vm.PendingCount);
    }

    [TestMethod]
    public async Task StopWhilePaused_EndsRun()
    {
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        await vm.PauseCommand.ExecuteAsync();
        await vm.Completion;
        vm.Stop();
        Assert.AreEqual(CaptureState.Stopped, vm.State);
        Assert.HasCount(1, _engine.Requests);
    }

    [TestMethod]
    public async Task NoPacketsFor10Seconds_YellowWarning()
    {
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        await TestApp.Until(() => vm.Banner.Title == Strings.Capturing, "running banner");
        _clock.Now = _clock.Now.AddSeconds(11);
        await TestApp.Until(() => vm.Banner.Title == Strings.NoPacketsYet, "warning");
        Assert.AreEqual(BannerKind.Paused, vm.Banner.Kind);
        _engine.Current!.Snapshot = new PreviewSnapshot(3, [new PacketRow("t", "a", "b", "TCP", "60")]);
        await TestApp.Until(() => vm.Banner.Kind == BannerKind.Running && vm.Packets.Count == 1, "packets");
        Assert.AreEqual(Strings.PreviewCount(3), vm.PreviewNote);
        vm.Stop();
        await vm.Completion;
    }

    [TestMethod]
    public async Task UnknownPacketCount_ShowsDash()
    {
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        _engine.Current!.Snapshot = new PreviewSnapshot(null, [], "tshark failed");
        await TestApp.Until(() => vm.PacketText == "—" && vm.PreviewNote.Contains("tshark failed"), "dash and preview error");
        _engine.Current.Finish(packets: null);
        await vm.Completion;
        Assert.AreEqual("—", vm.PacketText);
    }

    [TestMethod]
    public async Task FailedSegment_RedAndNotOfferedForSave()
    {
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        _engine.Current!.Fail(Strings.CaptureForced);
        await vm.Completion;
        Assert.AreEqual((BannerKind.Error, Strings.CaptureForced), (vm.Banner.Kind, vm.Banner.Text));
        Assert.AreEqual(0, vm.PendingCount);
        Assert.IsFalse(vm.HasMetrics);
    }

    [TestMethod]
    public async Task EngineRefuses_ShowsMessage()
    {
        _engine.FailWith = Strings.NpcapMissing;
        var vm = NewVm();
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual((BannerKind.Error, Strings.NpcapMissing), (vm.Banner.Kind, vm.Banner.Text));
        Assert.AreEqual(CaptureState.Idle, vm.State);
    }

    [TestMethod]
    [DataRow("0", "")]
    [DataRow("121", "")]
    [DataRow("abc", "")]
    [DataRow("5", "192.168.0")]
    public async Task InvalidInputs_DoNotStart(string minutes, string ip)
    {
        var vm = NewVm();
        (vm.Minutes, vm.TargetIp) = (minutes, ip);
        await vm.StartCommand.ExecuteAsync();
        Assert.AreEqual(BannerKind.Error, vm.Banner.Kind);
        Assert.IsEmpty(_engine.Requests);
    }

    [TestMethod]
    public async Task Save_CopiesToCategory_TwiceDoesNotDuplicate_AndSurvivesRestart()
    {
        using var output = new TempFolder();
        var vm = NewVm(new FakeDialogs { FolderToPick = output.Path });
        await vm.StartCommand.ExecuteAsync();
        vm.Stop();
        await vm.Completion;
        Assert.AreEqual(1, NewVm().PendingCount);
        StringAssert.Contains(NewVm().Banner.Text, Strings.PendingFound(1));
        vm.SaveCommand.Execute(null);
        vm.SaveCommand.Execute(null);
        Assert.HasCount(1, Directory.GetFiles(Path.Combine(output.Path, Strings.CategoryCapture)));
        Assert.AreEqual((0, Strings.SegmentsSaved(1)), (vm.PendingCount, vm.SegmentsNote));
        Assert.IsFalse(vm.SaveCommand.CanExecute(null));
    }

    [TestMethod]
    public async Task Shell_ShowsDotWhileCapturing_AndCloseStopsFirst()
    {
        var dialogs = new FakeDialogs();
        var vm = NewVm(dialogs);
        var main = TestApp.Shell(dialogs, vm);
        await vm.StartCommand.ExecuteAsync();
        Assert.IsTrue(main.Pages[3].HasDot);
        Assert.AreEqual(CloseDecision.StopThenClose, main.DecideClose());
        await main.StopAllAsync();
        Assert.IsFalse(main.Pages[3].HasDot);
        dialogs.ConfirmAnswer = false;
        Assert.AreEqual(CloseDecision.Cancel, main.DecideClose());
        Assert.AreEqual(Strings.UnsavedCaptureClose, dialogs.Confirmations[^1]);
    }

    [TestMethod]
    public void Shell_ClosesFreelyWhenIdleAndSaved()
    {
        var dialogs = new FakeDialogs();
        Assert.AreEqual(CloseDecision.Close, TestApp.Shell(dialogs, NewVm(dialogs)).DecideClose());
        Assert.IsEmpty(dialogs.Confirmations);
    }
}
