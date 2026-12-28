using KameraControl.Mobile;
using KameraControl.Core;
using System.Net;
using System.Net.Sockets;

static void Check(bool success,string label)
{
    if(!success) throw new Exception(label);
    Console.WriteLine("OK "+label);
}

var first = News.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "news.md")))!;
Check(first.Lines.Any(line => line.Level == 1) && first.Lines.SelectMany(line => line.Parts).Any(part => part.Link != null),
    "Erste Meldung mit Überschrift und Link");
Check(first.ShouldShow("", false) && first.ShouldShow(first.Key, false), "Erneut anzeigen ohne Häkchen");
Check(!first.ShouldShow(first.Key, true), "Gelesene Meldung ausblenden");
var newer = first with { Date = first.Date.AddDays(1) };
Check(newer.ShouldShow(first.Key, true) && !first.ShouldShow(newer.Key, false), "Nur neuere Nachricht reaktiviert Anzeige");
Check(News.Parse("kein Datum\nText") == null && News.Parse("2026-12-26\n") == null, "Ungültige Meldungen ignorieren");
var mixed = News.Parse("\uFEFF26.12.2026\r\n## Titel\r\nVor [Link](https://example.org) nach [Datei](file:///a)")!;
Check(mixed.Lines[0].Level == 2 && mixed.Lines[1].Parts.Count(part => part.Link != null) == 1, "Nur Weblinks aktiv");
using (var simulated = new HttpClient(new NewsHandler()))
{
    Check(await News.FetchAsync(simulated) == null, "Offline ohne Fehlermeldung");
    Check(await News.FetchAsync(simulated) == null, "Fehlende news.md ignorieren");
    Check(await News.FetchAsync(simulated) == null, "Zeitüberschreitung ignorieren");
    Check((await News.FetchAsync(simulated))?.Key == "2026-12-26", "Laden nach Verbindungsfehler");
}
var p=new Profile { Host="127.0.0.1",HttpPort=8080, On=null };
var copy=Profile.Receive(p.Transfer());
Check(copy.Json()==p.Json(),"QR-Profil mit Umlauten");
using (var qr = QRCoder.QRCodeGenerator.GenerateQrCode(p.Transfer(), QRCoder.QRCodeGenerator.ECCLevel.M))
{
    var matrix = qr.ModuleMatrix;
    int side = matrix.Count * 5;
    var luminance = new byte[side * side];
    for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
            luminance[y * side + x] = matrix[y / 5][x / 5] ? (byte)0 : (byte)255;
    var result = new ZXing.BarcodeReaderGeneric().Decode(luminance, side, side, ZXing.RGBLuminanceSource.BitmapFormat.Gray8);
    Check(result != null && Profile.Receive(result.Text).Json() == p.Json(), "QR vom Windows-Generator mit ZXing gelesen");
}
try { Profile.Receive("https://example.org"); throw new Exception(); }
catch (InvalidDataException) { Check(true, "Fremder QR-Code abgewiesen"); }
byte[] response = "<Envelope><RelatesTo>abc</RelatesTo><ProbeMatch/></Envelope>"u8.ToArray();
Check(CameraSearch.Matches(response, "abc"), "Passende ONVIF-Antwort");
Check(!CameraSearch.Matches(response, "xyz") && !CameraSearch.Matches([0,1,2], "abc"), "Fremde und fehlerhafte Antworten ignoriert");
copy.Scenes.Clear();
Check(p.Scenes.Count==10,"Unabhängige Szenen");
try { copy.Validate(); throw new Exception(); } catch(InvalidDataException) {}
var handler=new Fake();
using var client=new HttpClient(handler);
var camera=new CameraService(client);
try { await camera.Preset(p,10); throw new Exception(); }
catch(ArgumentOutOfRangeException) { Check(handler.Log.Count==0,"Preset 10 blockiert"); }
var legacy = new Profile();
legacy.Scenes.Add(new Scene(10,"Extra","Redner 01"));
Check(Profile.Parse(legacy.Json()).Scenes.Count==10,"Altes Profil begrenzt");
legacy.Scenes.RemoveRange(8,3);
var restored=Profile.Parse(legacy.Json());
Check(restored.Scenes.Count==10 && restored.Scenes.Skip(8).All(s=>!s.Visible),"Fehlende Szenen ausgeblendet ergänzt");
await camera.Preset(p,9);
Check(handler.Log.Last()=="http://127.0.0.1:8080/cgi-bin/ptzctrl.cgi?ptzcmd&poscall&9","HTTP-Port und Preset 9");
handler.Fail=true;
try { await camera.Preset(p,1); throw new Exception(); }
catch(HttpRequestException) { Check(true,"HTTP-Fehler sichtbar"); }
await Task.WhenAll(camera.Move(p,"left"),camera.Stop(),camera.Move(p,"zoomin"),camera.Stop());
Check(handler.Log.TakeLast(4).Select(s=>s.Split("ptzcmd&")[1]).SequenceEqual(
    new[]{"left&5&5","ptzstop&5&5","zoomin&5","zoomstop&5"}),"Bewegung und Zoom in Reihenfolge");
await camera.Move(p,"right");
handler.Fail=true;
await camera.Stop();
Check(handler.Log.TakeLast(2).All(x=>x.Contains("ptzstop")),"Fehlgeschlagenen Stopp wiederholen");

using var listener=new TcpListener(IPAddress.Loopback,0);
listener.Start();
p.TcpPort=((IPEndPoint)listener.LocalEndpoint).Port;
var off=camera.Power(p,false);
await Task.Delay(100);
await camera.Power(p,true);
try { await off; throw new Exception(); } catch(OperationCanceledException) {}
using var connection=await listener.AcceptTcpClientAsync();
var packet=new byte[6];
await connection.GetStream().ReadExactlyAsync(packet);
Check(packet.SequenceEqual(new byte[]{129,1,4,0,2,255}) && !listener.Pending(),"Aus durch Ein abgebrochen");

var snapshots = new SnapshotHandler();
using (var http = new HttpClient(snapshots))
{
    var service = new CameraService(http);
    var settings = new Profile { Host = "localhost", HttpPort = 8080, Snapshot = "/custom.jpg" };
    var found = await service.FindPreview(settings, data => data[3] == 1, default);
    Check(found?.Path == "/cgi-bin/snapshot.cgi" && snapshots.Paths.Count == 4,
        "HTML, unlesbares JPEG und HTTP-Fehler überspringen");
    Check(snapshots.Paths[0] == "/snapshot1.jpg" && snapshots.Paths[1] == "/snapshot0.jpg",
        "Zweiten Stream zuerst prüfen");
    Check(settings.Snapshot == "/custom.jpg" && (await service.Preview(settings, default))[3] == 1
        && snapshots.Paths.Last() == "/custom.jpg", "Manuellen Pfad erhalten und testen");
    Check(await service.FindPreview(settings, _ => false, default) == null, "Kein lesbares Einzelbild");
    using var cancel = new CancellationTokenSource();
    cancel.Cancel();
    var before = snapshots.Paths.Count;
    try { await service.FindPreview(settings, _ => true, cancel.Token); throw new Exception(); }
    catch (OperationCanceledException) { Check(before == snapshots.Paths.Count, "Abbruch ohne weitere Anfragen"); }
}

var file=Path.GetTempFileName();
try
{
    Storage.Write(file,"alt");
    Storage.Write(file,"neu");
    Check(File.ReadAllText(file)=="neu" && File.ReadAllText(file+".bak")=="alt","Sicherung");
}
finally { File.Delete(file); File.Delete(file+".bak"); }

sealed class SnapshotHandler : HttpMessageHandler
{
    public List<string> Paths { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        var uri = request.RequestUri!;
        if (uri.Authority != "localhost:8080") throw new Exception("Falsches Kameraziel");
        Paths.Add(uri.AbsolutePath);
        return Task.FromResult(uri.AbsolutePath switch
        {
            "/snapshot1.jpg" => new HttpResponseMessage { Content = new StringContent("<html>Login</html>") },
            "/snapshot.jpg" => new HttpResponseMessage(HttpStatusCode.NotFound),
            _ => new HttpResponseMessage { Content = new ByteArrayContent(
                [255, 216, 255, (byte)(uri.AbsolutePath == "/snapshot0.jpg" ? 0 : 1), 255, 217]) }
        });
    }
}

sealed class Fake : HttpMessageHandler
{
    public List<string> Log {get;}=[];
    public bool Fail;
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)
    {
        Log.Add(request.RequestUri!.ToString());
        await Task.Delay(10,token);
        var code=Fail?HttpStatusCode.BadRequest:HttpStatusCode.OK;
        Fail=false;
        return new HttpResponseMessage(code);
    }
}

sealed class NewsHandler : HttpMessageHandler
{
    int call;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri?.AbsoluteUri != News.Source) throw new Exception("URL");
        return ++call switch
        {
            1 => throw new HttpRequestException(),
            2 => Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound)),
            3 => throw new TaskCanceledException(),
            _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("2026-12-26\n# Test") })
        };
    }
}
