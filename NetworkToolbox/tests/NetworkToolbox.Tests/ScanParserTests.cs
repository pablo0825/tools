using System.Text;
using NetworkToolbox.Core.Models;
using NetworkToolbox.Core.Services;

namespace NetworkToolbox.Tests;

/// <summary>Same cases as v0.3.9 Test.ps1 (Get-ScanRange, Convert-ScanText, Read-ScanFile), plus the table header path.</summary>
[TestClass]
public sealed class ScanParserTests
{
    private const string Sample = "alive|plc-01|192.168.0.2|10-11-12-13-14-15|Vendor A\nunknown|192.168.0.3|00-00-00-00-00-00\n" +
        "dead|old-pc|192.168.0.4|11-22-33-44-55-66\nalive|192.168.0.201|01-02-03-04-05-06\nError 999.1.1.1";

    private static readonly ScanRange Range = ScanRange.Parse("192.168.0.1", "192.168.0.200");

    [TestMethod]
    public void Range_Text() => Assert.AreEqual("192.168.0.1-192.168.0.200", Range.Text);

    [TestMethod]
    public void Range_SingleHost() => Assert.AreEqual(1, ScanRange.Parse("192.168.0.20", "192.168.0.20").Count);

    [TestMethod]
    [DataRow("192.168.0.200", "192.168.0.1")]
    [DataRow("10.0.0.1", "10.0.5.1")]
    [DataRow("invalid", "10.0.0.1")]
    public void Range_Rejects(string first, string last) =>
        Assert.ThrowsExactly<ArgumentException>(() => ScanRange.Parse(first, last));

    [TestMethod]
    public void Range_Allows1024() => Assert.AreEqual(1024, ScanRange.Parse("10.0.0.0", "10.0.3.255").Addresses().Count());

    [TestMethod]
    public void Range_LastAddressDoesNotOverflow() =>
        Assert.AreEqual(2, ScanRange.Parse("255.255.255.254", "255.255.255.255").Addresses().Count());

    [TestMethod]
    public void Loose_RejectsInvalidAndOutOfRange() => Assert.HasCount(3, ScanResultParser.Parse(Sample, Range));

    [TestMethod]
    public void Loose_SplitsNameAndVendor()
    {
        var row = ScanResultParser.Parse(Sample, Range)[0];
        Assert.AreEqual(("plc-01", "Vendor A", true), (row.Name, row.Vendor, row.Online));
    }

    [TestMethod]
    public void Loose_UnknownIsNotOnline_ZeroMacIsEmpty()
    {
        var row = ScanResultParser.Parse(Sample, Range)[1];
        Assert.IsFalse(row.Online);
        Assert.AreEqual("", row.Mac);
    }

    [TestMethod]
    public void Loose_DeadIsNoReply() => Assert.IsFalse(ScanResultParser.Parse(Sample, Range)[2].Online);

    [TestMethod]
    public void Loose_TabFieldsAndColonMac()
    {
        var rows = ScanResultParser.Parse("192.168.0.8\tAlive\tPLC\tAA:BB:CC:DD:EE:FF\tVendor", ScanRange.Parse("192.168.0.1", "192.168.0.10"));
        Assert.AreEqual("AA-BB-CC-DD-EE-FF", rows[0].Mac);
        Assert.IsTrue(rows[0].Online);
    }

    [TestMethod]
    public void Table_KeepsEmptyColumns()
    {
        const string text = "﻿Status | Name | IP | Manufacturer | MAC address | Type\r\n" +
            "Alive |  | 192.168.0.9 | Vendor B | 00:1a:2b:3c:4d:5e | PLC\r\n" +
            "Dead | pc | 192.168.0.10 |  | 00-00-00-00-00-00 | \r\n" +
            "broken | line\r\n";
        var rows = ScanResultParser.Parse(text, Range);
        Assert.HasCount(2, rows);
        Assert.AreEqual(new ScanRow("192.168.0.9", true, "", "00-1A-2B-3C-4D-5E", "Vendor B | Type: PLC"), rows[0]);
        Assert.AreEqual(new ScanRow("192.168.0.10", false, "pc", "", ""), rows[1]);
    }

    [TestMethod]
    public void Table_FallsBackToNetbiosName()
    {
        const string text = "Status | Name | NetBIOS name | IP | MAC address\nAlive |  | NB-01 | 192.168.0.5 | ";
        Assert.AreEqual("NB-01", ScanResultParser.Parse(text, Range)[0].Name);
    }

    [TestMethod]
    public void Parse_SortsByAddress()
    {
        var rows = ScanResultParser.Parse("alive 192.168.0.20\nalive 192.168.0.3", Range);
        CollectionAssert.AreEqual(new[] { "192.168.0.3", "192.168.0.20" }, rows.Select(r => r.Ip).ToList());
    }

    [TestMethod]
    [DataRow("utf-16")]
    [DataRow("utf-16BE")]
    [DataRow("utf-8")]
    public void File_ReadsEncodings(string encoding)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, Sample, Encoding.GetEncoding(encoding));
            Assert.HasCount(3, ScanFileReader.Read(path, Range));
        }
        finally { File.Delete(path); }
    }

    [TestMethod]
    public void Decode_InvalidUtf8FallsBackToAnsi() =>
        StringAssert.Contains(ScanFileReader.Decode([0x41, 0xFF, 0x42]), "A");
}
