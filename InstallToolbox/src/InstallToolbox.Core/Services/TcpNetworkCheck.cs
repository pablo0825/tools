using System.Net.Sockets;

namespace InstallToolbox.Core.Services;

/// <summary>TCP connect to the winget CDN; offline is reported at once instead of per package.</summary>
public sealed class TcpNetworkCheck(string host = "cdn.winget.microsoft.com", int port = 443) : INetworkCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    public async Task<bool> IsOnlineAsync(CancellationToken cancel)
    {
        using var client = new TcpClient();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(Timeout);
        try
        {
            await client.ConnectAsync(host, port, deadline.Token);
            return true;
        }
        catch (Exception e) when (e is SocketException || (e is OperationCanceledException && !cancel.IsCancellationRequested))
        {
            return false;
        }
    }
}
