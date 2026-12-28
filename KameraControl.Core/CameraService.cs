using System.Net.Http;
using System.Net.Sockets;

namespace KameraControl.Core;

public sealed class CameraService
{
    static readonly HttpClient Shared = new(new HttpClientHandler { AllowAutoRedirect = false });
    readonly HttpClient client;
    readonly SemaphoreSlim queue = new(1,1);
    CancellationTokenSource? power;
    (Profile Camera, string Command)? motion;
    public CameraService(HttpClient? http = null) => client = http ?? Shared;

    static Uri Url(Profile p, string path)
    {
        p.Validate();
        return new Uri($"http://{p.Host}:{p.HttpPort}{path}");
    }

    async Task Run(Func<Task> work, CancellationToken token = default)
    {
        await queue.WaitAsync(token);
        try { token.ThrowIfCancellationRequested(); await work(); }
        finally { queue.Release(); }
    }

    async Task Send(Profile p, string cmd, CancellationToken token = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(p.Timeout));
        using var response = await client.GetAsync(Url(p,"/cgi-bin/ptzctrl.cgi?ptzcmd&"+cmd),timeout.Token);
        response.EnsureSuccessStatusCode();
    }

    static readonly string[] SnapshotPaths =
    [
        "/snapshot1.jpg", "/snapshot0.jpg", "/snapshot.jpg", "/cgi-bin/snapshot.cgi",
        "/axis-cgi/jpg/image.cgi", "/ISAPI/Streaming/channels/102/picture",
        "/ISAPI/Streaming/channels/101/picture", "/jpg/image.jpg"
    ];

    public async Task<(string Path, byte[] Image)?> FindPreview(Profile p, Func<byte[], bool> decode,
        CancellationToken token)
    {
        p.Validate();
        foreach (var path in SnapshotPaths)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var bytes = await FetchPreview(p, path, token).ConfigureAwait(false);
                if (decode(bytes)) return (path, bytes);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            catch (HttpRequestException) { }
            catch (IOException) { }
            catch (InvalidDataException) { }
        }
        token.ThrowIfCancellationRequested();
        return null;
    }

    public Task<byte[]> Preview(Profile p, CancellationToken token)
    {
        if (string.IsNullOrEmpty(p.Snapshot)) throw new InvalidOperationException("JPEG-Pfad in den Einstellungen eintragen.");
        return FetchPreview(p, p.Snapshot, token);
    }

    async Task<byte[]> FetchPreview(Profile p, string path, CancellationToken token)
    {
        const int limit = 8 * 1024 * 1024;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(p.Timeout));
        using var response = await client.GetAsync(Url(p, path), HttpCompletionOption.ResponseHeadersRead, timeout.Token)
            .ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        if (response.Content.Headers.ContentLength > limit ||
            response.Content.Headers.ContentType?.MediaType?.StartsWith("multipart/", StringComparison.OrdinalIgnoreCase) == true)
            throw new InvalidDataException("Kein JPEG-Einzelbild bis 8 MB.");
        using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
        using var data = new MemoryStream();
        var buffer = new byte[16384];
        int count;
        while ((count = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
        {
            if (data.Length + count > limit) throw new InvalidDataException("JPEG größer als 8 MB.");
            data.Write(buffer, 0, count);
        }
        var bytes = data.ToArray();
        if (bytes is not [0xff, 0xd8, 0xff, .., 0xff, 0xd9])
            throw new InvalidDataException("Kein vollständiges JPEG-Einzelbild empfangen.");
        return bytes;
    }

    public static async Task Test(Profile p, CancellationToken token = default)
    {
        p.Validate();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(p.Timeout));
        using var socket = new TcpClient();
        await socket.ConnectAsync(p.Host,p.HttpPort,timeout.Token);
    }

    public Task Preset(Profile p,int n,bool save=false)
    {
        if (n is <0 or >9) throw new ArgumentOutOfRangeException(nameof(n));
        return Run(async () => {
            await StopCore();
            await Send(p,(save ? "posset&" : "poscall&")+n);
        });
    }

    public Task Move(Profile p,string direction) => Run(async () =>
    {
        bool zoom = direction is "zoomin" or "zoomout";
        if (!zoom && direction is not ("up" or "down" or "left" or "right"))
            throw new ArgumentException(nameof(direction));
        await StopCore();
        var speed = p.Speed;
        motion = (p,zoom ? $"zoomstop&{speed}" : $"ptzstop&{speed}&{speed}");
        try { await Send(p, direction + "&" + speed + (zoom ? "" : "&"+speed)); }
        catch { await StopCore(); throw; }
    });

    public Task Stop() => Run(StopCore);

    async Task StopCore()
    {
        if (motion is not { } m) return;
        try { await Send(m.Camera,m.Command); }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        { await Send(m.Camera,m.Command); }
        motion = null;
    }

    public void CancelPower() => power?.Cancel();

    public async Task Power(Profile p,bool on)
    {
        p.Validate();
        CancelPower();
        using var request = new CancellationTokenSource();
        power = request;
        var token = request.Token;
        try
        {
            await Run(async () => {
                await StopCore();
                if (!on && p.Off is int park)
                {
                    await Send(p,"poscall&"+park,token);
                    await Task.Delay(5000,token);
                }
                using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                using (var socket = new TcpClient())
                {
                    timeout.CancelAfter(TimeSpan.FromSeconds(p.Timeout));
                    await socket.ConnectAsync(p.Host,p.TcpPort,timeout.Token);
                    await socket.GetStream().WriteAsync(new byte[]{0x81,1,4,0,on ? (byte)2 : (byte)3,255},timeout.Token);
                }
                if (on && p.On is int start)
                {
                    using var ready = CancellationTokenSource.CreateLinkedTokenSource(token);
                    ready.CancelAfter(TimeSpan.FromSeconds(30));
                    while (true)
                    {
                        await Task.Delay(750,ready.Token);
                        try { await Send(p,"poscall&"+start,ready.Token); break; }
                        catch (HttpRequestException e) when (e.StatusCode == null || (int)e.StatusCode >= 500) {}
                        catch (OperationCanceledException) when (!ready.IsCancellationRequested) {}
                    }
                }
            },token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        finally { if (power == request) power = null; }
    }

    public static async Task<List<string>> Discover(CancellationToken token)
    {
        var found = new HashSet<string>();
        await foreach (var device in new OnvifDiscovery.Discovery().DiscoverAsync(2,token))
            found.Add(device.Address);
        return found.ToList();
    }
}
