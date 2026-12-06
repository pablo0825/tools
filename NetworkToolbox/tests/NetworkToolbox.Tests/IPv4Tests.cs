using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Tests;

/// <summary>Same cases as v0.3.9 Test.ps1 (Test-IPv4 / Get-IPv4Number).</summary>
[TestClass]
public sealed class IPv4Tests
{
    [TestMethod]
    [DataRow("0.0.0.0")]
    [DataRow("192.168.1.20")]
    [DataRow("255.255.255.255")]
    public void Valid(string ip) => Assert.IsTrue(IPv4.IsValid(ip));

    [TestMethod]
    [DataRow("")]
    [DataRow("127.1")]
    [DataRow("256.1.1.1")]
    [DataRow("1.2.3.4;whoami")]
    [DataRow("1.2.3.04")]
    [DataRow("::1")]
    [DataRow("1.2.3.-1")]
    [DataRow(" 1.2.3.4")]
    [DataRow("1.2.3.4\n")]
    [DataRow("١.2.3.4")]
    public void Rejected(string ip) => Assert.IsFalse(IPv4.IsValid(ip));

    [TestMethod]
    public void Number_HasNoOverflow() => Assert.AreEqual(4294967295u, IPv4.ToNumber("255.255.255.255"));

    [TestMethod]
    public void Number_RoundTrips() => Assert.AreEqual("192.168.0.17", IPv4.FromNumber(IPv4.ToNumber("192.168.0.17")));

    [TestMethod]
    public void Number_InvalidThrows() => Assert.ThrowsExactly<FormatException>(() => IPv4.ToNumber("invalid"));
}
