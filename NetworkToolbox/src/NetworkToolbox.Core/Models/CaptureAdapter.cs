namespace NetworkToolbox.Core.Models;

/// <summary>Adapter offered for capture. Device is picked by GUID (\Device\NPF_{GUID}), never by name.</summary>
public sealed record CaptureAdapter(string Label, string Device)
{
    public static CaptureAdapter FromAdapter(AdapterInfo adapter)
    {
        var ip = adapter.Ipv4.Count > 0 ? adapter.Ipv4[0] : Strings.NoIpv4;
        return new CaptureAdapter($"{adapter.Name}　{ip}", DeviceFor(adapter.Id));
    }

    public static string DeviceFor(string adapterId) => $@"\Device\NPF_{{{AdapterInfo.NormalizeId(adapterId)}}}";

    public override string ToString() => Label;
}
