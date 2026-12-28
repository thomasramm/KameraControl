using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace KameraControl.Mobile;

internal static class CameraSearch
{
    // WS-Discovery replies are unicast to the originating socket.
    public static async Task<string[]> Find(CancellationToken token)
    {
        using var udp = new UdpClient(AddressFamily.InterNetwork);
        var target = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 3702);
        var id = "uuid:" + Guid.NewGuid();
        var probe = Encoding.UTF8.GetBytes($"""
            <s:Envelope xmlns:s="http://www.w3.org/2003/05/soap-envelope"
              xmlns:a="http://schemas.xmlsoap.org/ws/2004/08/addressing"
              xmlns:d="http://schemas.xmlsoap.org/ws/2005/04/discovery"
              xmlns:dn="http://www.onvif.org/ver10/network/wsdl">
              <s:Header>
                <a:MessageID>{id}</a:MessageID>
                <a:To>urn:schemas-xmlsoap-org:ws:2005:04:discovery</a:To>
                <a:Action>http://schemas.xmlsoap.org/ws/2005/04/discovery/Probe</a:Action>
              </s:Header>
              <s:Body><d:Probe><d:Types>dn:NetworkVideoTransmitter</d:Types></d:Probe></s:Body>
            </s:Envelope>
            """);
        var hosts = new HashSet<string>();
        for (int attempt = 0; attempt < 2; attempt++)
        {
            await udp.SendAsync(probe, target, token);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeSpan.FromSeconds(2));
            try
            {
                while (hosts.Count < 32)
                {
                    var reply = await udp.ReceiveAsync(timeout.Token);
                    if (Matches(reply.Buffer, id)) hosts.Add(reply.RemoteEndPoint.Address.ToString());
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            if (hosts.Count > 0) break;
        }
        token.ThrowIfCancellationRequested();
        return hosts.ToArray();
    }

    internal static bool Matches(byte[] bytes, string id)
    {
        try
        {
            using var stream = new MemoryStream(bytes);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                MaxCharactersInDocument = 65536,
                XmlResolver = null
            });
            var xml = XDocument.Load(reader);
            return xml.Descendants().Any(x => x.Name.LocalName == "RelatesTo" && x.Value.Trim() == id)
                && xml.Descendants().Any(x => x.Name.LocalName == "ProbeMatch");
        }
        catch (XmlException) { return false; }
    }
}
