using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public interface INetworkInfo
{
    IReadOnlyList<AdapterInfo> GetAdapters();
}
