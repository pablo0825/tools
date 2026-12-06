namespace InstallToolbox.Core.Services;

public interface INetworkCheck
{
    /// <summary>True when the winget package source answers within a few seconds.</summary>
    Task<bool> IsOnlineAsync(CancellationToken cancel);
}
