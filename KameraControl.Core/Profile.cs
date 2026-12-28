using System.Text.Json;
using System.Text.Json.Serialization;
using System.IO.Compression;
using System.Net;

namespace KameraControl.Core;

public record Scene(int Number, string Name, string Icon, bool Visible = true);

public sealed class Profile
{
    public string Host { get; set; } = "10.0.1.41";
    public int HttpPort { get; set; } = 80;
    public int TcpPort { get; set; } = 5678;
    public int Timeout { get; set; } = 2;
    public int Speed { get; set; } = 5;
    public int? On { get; set; } = 1;
    public int? Off { get; set; } = 9;
    public string Snapshot { get; set; } = "";
    public List<Scene> Scenes { get; set; } =
    [
        new(1,"Redner","Redner 01"), new(2,"Nah","Redner 02"),
        new(3,"Gespräch","2 Personen 04"), new(4,"Redner","Redner 03"),
        new(5,"Redner","Redner 04"), new(6,"Aus","Kamera Aus"),
        new(7,"Leser","Leser 01"), new(8,"Tisch","Tisch 02"),
        new(9,"Bühne","Bühne 01"), new(0,"Übersicht","Bühne 02")
    ];

    // Ältere Profile konnten eine variable Zahl von Szenen enthalten.
    public void NormalizeLegacyScenes()
    {
        if (Scenes == null || Scenes.Any(s => s == null)) throw new InvalidDataException("Szenen fehlen.");
        Scenes = Scenes.Where(s => s.Number is >= 0 and <= 9).Take(10).ToList();
        foreach (var scene in new Profile().Scenes)
        {
            if (Scenes.Count == 10) break;
            if (!Scenes.Any(s => s.Number == scene.Number)) Scenes.Add(scene with { Visible = false });
        }
        if (On is < 0 or > 9) On = null;
        if (Off is < 0 or > 9) Off = null;
    }

    public void Validate()
    {
        if (Uri.CheckHostName(Host) is not (UriHostNameType.IPv4 or UriHostNameType.Dns)
            || HttpPort is <1 or >65535 || TcpPort is <1 or >65535
            || Speed is <1 or >9 || Timeout is <1 or >30)
            throw new InvalidDataException("IP/Hostname, Ports, Geschwindigkeit oder Timeout ungültig.");
        if (Snapshot == null || Snapshot.Length > 0 && !Snapshot.StartsWith('/'))
            throw new InvalidDataException("Der JPEG-Pfad muss mit / beginnen.");
        if (On is <0 or >9 || Off is <0 or >9 || Scenes == null || Scenes.Count != 10 ||
            Scenes.Any(s => s == null || s.Number is <0 or >9 || string.IsNullOrWhiteSpace(s.Name)
                || string.IsNullOrEmpty(s.Icon) || s.Icon.Any(c => !char.IsLetterOrDigit(c) && c != ' ')))
            throw new InvalidDataException("Szenen prüfen. Zulässige Nummern 0–9.");
    }

    public string Json() => JsonSerializer.Serialize(this, ProfileJson.Default.Profile);
    public static Profile Parse(string json)
    {
        var p = JsonSerializer.Deserialize(json, ProfileJson.Default.Profile) ?? throw new InvalidDataException();
        p.NormalizeLegacyScenes();
        p.Validate();
        return p;
    }

    public string Transfer()
    {
        Validate();
        using var buffer = new MemoryStream();
        using (var zip = new DeflateStream(buffer, CompressionLevel.SmallestSize))
            JsonSerializer.Serialize(zip, this, ProfileJson.Default.Profile);
        return "KC1-" + Convert.ToBase64String(buffer.ToArray());
    }

    public static Profile Receive(string code)
    {
        if (!code.StartsWith("KC1-") || code.Length > 64000) throw new InvalidDataException("Ungültiger Code");
        using var zip = new DeflateStream(new MemoryStream(Convert.FromBase64String(code[4..])), CompressionMode.Decompress);
        using var reader = new StreamReader(zip);
        var chars = new char[131073];
        int n = reader.ReadBlock(chars);
        if (n == chars.Length) throw new InvalidDataException();
        return Parse(new string(chars,0,n));
    }
}

[JsonSerializable(typeof(Profile))]
internal partial class ProfileJson : JsonSerializerContext { }

public static class Storage
{
    public static void Write(string path, string value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string tmp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(tmp,value);
            if (File.Exists(path)) File.Replace(tmp,path,path+".bak");
            else File.Move(tmp,path);
        }
        finally { File.Delete(tmp); }
    }
}
