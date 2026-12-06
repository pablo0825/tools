using System.Net;
using System.Net.Sockets;
using InstallToolbox.Core.Services;

namespace InstallToolbox.Tests;

[TestClass]
public sealed class TcpNetworkCheckTests
{
    [TestMethod]
    public async Task OpenPort_IsOnline()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try { Assert.IsTrue(await new TcpNetworkCheck("127.0.0.1", Port(listener)).IsOnlineAsync(CancellationToken.None)); }
        finally { listener.Stop(); }
    }

    [TestMethod]
    public async Task ClosedPort_IsOffline()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = Port(listener);
        listener.Stop();
        Assert.IsFalse(await new TcpNetworkCheck("127.0.0.1", port).IsOnlineAsync(CancellationToken.None));
    }

    private static int Port(TcpListener listener) => ((IPEndPoint)listener.LocalEndpoint).Port;
}
