using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

[TestClass]
public sealed class CaptureModelTests
{
    [TestMethod]
    public void Device_UsesExactAdapterGuid()
    {
        var adapter = FakeNetwork.Adapter("乙太網路", "192.168.0.25") with { Id = "A902D133-DA6C-4CD1-BD2C-6E0E9683147F" };
        var capture = CaptureAdapter.FromAdapter(adapter);
        Assert.AreEqual(@"\Device\NPF_{A902D133-DA6C-4CD1-BD2C-6E0E9683147F}", capture.Device);
        Assert.AreEqual("乙太網路　192.168.0.25", capture.Label);
        Assert.AreEqual(capture.Device, CaptureAdapter.DeviceFor("{a902d133-da6c-4cd1-bd2c-6e0e9683147f}"));
    }

    [TestMethod]
    public void Label_WithoutIpv4() =>
        StringAssert.EndsWith(CaptureAdapter.FromAdapter(FakeNetwork.Adapter("Wi-Fi") with { Ipv4 = [] }).Label, "沒有 IPv4");

    [TestMethod]
    public void DumpcapArgs_DurationCapAndHostFilter()
    {
        var args = CaptureArgs.Dumpcap(new CaptureRequest(@"\Device\NPF_{X}", @"C:\測試 folder\a.pcapng", 300, "192.168.0.20"));
        CollectionAssert.AreEqual(new[] { "-i", @"\Device\NPF_{X}", "-w", @"C:\測試 folder\a.pcapng", "-a", "duration:300",
            "-a", "filesize:512000", "-f", "host 192.168.0.20" }, args);
        Assert.HasCount(8, CaptureArgs.Dumpcap(new CaptureRequest("d", "o", 60, null)));
    }

    [TestMethod]
    public void DumpcapArgs_RejectInvalidHost() =>
        Assert.ThrowsExactly<ArgumentException>(() => CaptureArgs.Dumpcap(new CaptureRequest("d", "o", 60, "1.2.3.4 or port 80")));

    [TestMethod]
    public void TsharkArgs_UseLowercaseProtocolColumn()
    {
        var args = CaptureArgs.TsharkPreview();
        CollectionAssert.Contains(args, "_ws.col.protocol");
        CollectionAssert.DoesNotContain(args, "_ws.col.Protocol");
        CollectionAssert.IsSubsetOf(new[] { "-r", "-" }, args);
    }

    [TestMethod]
    [DataRow("File: x.pcapng\r\nPackets captured: 1284\r\nPackets received/dropped on interface", 1284L)]
    [DataRow("Packets: 7", 7L)]
    [DataRow("Capturing on 'Ethernet'", null)]
    [DataRow("Capturing on 'Ethernet'\rPackets: 1\rPackets: 37\rPackets: 1484\r\nPackets captured: 1484\r\n" +
             "Packets received/dropped on interface 'Ethernet': 1484/0 (pcap:0/dumpcap:0/flushed:0/ps_ifdrop:0) (100.0%)", 1484L)]
    [DataRow("Packets: 1\nPackets: 2\nPackets: 9\n", 9L)]
    public void PacketCount_FromStderr(string stderr, long? expected) => Assert.AreEqual(expected, CaptureArgs.PacketCount(stderr));

    [TestMethod]
    public void PacketRow_ParsesTsharkFields()
    {
        var row = PacketRow.Parse("1767225600.123\t192.168.0.2\t\t\t192.168.0.20\t\t\tModbus/TCP\t66")!;
        Assert.AreEqual(("192.168.0.2", "192.168.0.20", "Modbus/TCP", "66"), (row.Source, row.Destination, row.Protocol, row.Length));
        Assert.AreEqual(DateTimeOffset.FromUnixTimeMilliseconds(1767225600123).ToLocalTime().ToString("HH:mm:ss.fff"), row.Time);
    }

    [TestMethod]
    public void PacketRow_ArpAndIpv6FallBack()
    {
        var arp = PacketRow.Parse("1.0\t\t\t192.168.0.20\t\t\t192.168.0.255\tARP\t60")!;
        Assert.AreEqual(("192.168.0.20", "192.168.0.255"), (arp.Source, arp.Destination));
        var v6 = PacketRow.Parse("1.0\t\tfe80::1\t\t\tff02::1\t\tICMPv6\t86")!;
        Assert.AreEqual(("fe80::1", "ff02::1"), (v6.Source, v6.Destination));
        Assert.IsNull(PacketRow.Parse("tshark: error"));
    }

    [TestMethod]
    public void Times_Format()
    {
        Assert.AreEqual("00:02:14", CaptureTime.Elapsed(134.9));
        Assert.AreEqual("05:00", CaptureTime.Total(5));
        Assert.AreEqual("120:00", CaptureTime.Total(120));
        Assert.AreEqual("—", CaptureTime.Packets(null));
        Assert.AreEqual(1284.ToString("N0"), CaptureTime.Packets(1284));
    }

    [TestMethod]
    public void Pending_OnlyMarkedSegmentsAreOffered()
    {
        using var temp = new TempFolder();
        var pending = new PendingCaptures(temp.Path);
        var done = pending.NewSegmentPath();
        var broken = pending.NewSegmentPath();
        File.WriteAllText(done, "a");
        File.WriteAllText(broken, "b");
        pending.MarkComplete(done);
        CollectionAssert.AreEqual(new[] { done }, pending.Completed().ToList());
    }

    [TestMethod]
    public void Pending_SaveCopiesVerifiesAndRemoves_SecondSaveDoesNothing()
    {
        using var temp = new TempFolder();
        using var output = new TempFolder();
        var pending = new PendingCaptures(temp.Path);
        var path = pending.NewSegmentPath();
        File.WriteAllText(path, "pcapng-bytes");
        pending.MarkComplete(path);
        Assert.AreEqual(1, pending.SaveAll(output.Path));
        Assert.AreEqual("pcapng-bytes", File.ReadAllText(Path.Combine(output.Path, Path.GetFileName(path))));
        Assert.IsFalse(File.Exists(path));
        Assert.AreEqual(0, pending.SaveAll(output.Path));
    }

    [TestMethod]
    public void Pending_ExistingTargetKeepsPendingCopy()
    {
        using var temp = new TempFolder();
        using var output = new TempFolder();
        var pending = new PendingCaptures(temp.Path);
        var path = pending.NewSegmentPath();
        File.WriteAllText(path, "x");
        pending.MarkComplete(path);
        File.WriteAllText(Path.Combine(output.Path, Path.GetFileName(path)), "other");
        Assert.ThrowsExactly<IOException>(() => pending.SaveAll(output.Path));
        Assert.IsTrue(File.Exists(path));
        Assert.HasCount(1, pending.Completed());
    }
}
