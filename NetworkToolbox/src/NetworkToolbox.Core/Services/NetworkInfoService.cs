using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetworkToolbox.Core.Models;

namespace NetworkToolbox.Core.Services;

public sealed class NetworkInfoService : INetworkInfo
{
    public IReadOnlyList<AdapterInfo> GetAdapters() =>
        NetworkInterface.GetAllNetworkInterfaces().Select(ToAdapter).ToList();

    private static AdapterInfo ToAdapter(NetworkInterface nic)
    {
        var props = nic.GetIPProperties();
        var unicast = props.UnicastAddresses.Where(a => IsV4(a.Address)).ToList();
        var gateways = props.GatewayAddresses.Select(g => g.Address)
            .Where(a => IsV4(a) && !a.Equals(IPAddress.Any)).Select(a => a.ToString()).ToList();
        return new AdapterInfo(
            AdapterInfo.NormalizeId(nic.Id), nic.Name, nic.Description,
            unicast.Select(a => a.Address.ToString()).ToList(),
            unicast.Select(a => a.IPv4Mask.ToString()).ToList(),
            gateways,
            nic.OperationalStatus == OperationalStatus.Up,
            AdapterInfo.LooksVirtual(nic.Description, nic.NetworkInterfaceType == NetworkInterfaceType.Loopback));
    }

    private static bool IsV4(IPAddress address) => address.AddressFamily == AddressFamily.InterNetwork;
}
