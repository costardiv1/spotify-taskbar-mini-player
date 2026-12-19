// Fila de reprodução, pelo spotify_cli.exe que vem com o Spotify da Microsoft Store.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

class Track
{
    public string Uri, Uid, Title, Artist;
    public byte[] Cover; // só em Next(); nulo se não deu para baixar
    public bool Same(Track o) { return Uri == o.Uri && Uid == o.Uid; }
}

class QueueInfo
{
    public Track Current; // pode ser nulo
    public List<Track> Next = new List<Track>();
}

// Tudo aqui demora alguns décimos de segundo: chamar fora da interface.
static class SpotifyQueue
{
    static readonly string Cli = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\spotify_cli.exe");

    public static readonly bool Available = File.Exists(Cli);

    // Nulo se o Spotify não respondeu.
    public static QueueInfo Read()
    {
        var map = Json("queue --format json");
        if (map == null) return null;
        var info = new QueueInfo { Current = ToTrack(Get(map, "currently_playing")) };
        var list = Get(map, "next_tracks") as ArrayList;
        if (list != null) info.Next.AddRange(list.Cast<object>().Select(ToTrack));
        return info;
    }

    // A próxima música, já com a capa. Nulo se a fila acabou.
    public static Track Next()
    {
        var info = Read();
        if (info == null || info.Next.Count == 0) return null;
        var next = info.Next[0];
        try
        {
            string url;
            if (CoverUrls(new[] { next.Uri }).TryGetValue(next.Uri, out url))
                next.Cover = Download(url.Replace("ab67616d00004851", "ab67616d00001e02")); // 64 px -> 300 px
        }
        catch (Exception ex) { Player.Log(ex); }
        return next;
    }

    // Puxa a música para o começo da fila e pula para ela; as outras continuam na ordem.
    public static void Play(Track track)
    {
        var info = Read();
        int i = info == null ? -1 : info.Next.FindIndex(track.Same);
        if (i < 0) return; // a fila mudou nesse meio-tempo
        if (i > 0 && Run("queue move " + i + " 0") == null) return;
        Run("next");
    }

    // Endereço da capa (64 px) de cada música.
    public static Dictionary<string, string> CoverUrls(IEnumerable<string> uris)
    {
        var urls = new Dictionary<string, string>();
        // Os endereços vão para a linha de comando: só aceita o formato do Spotify.
        var ok = uris.Where(x => Regex.IsMatch(x, @"\Aspotify:[a-z]+:[A-Za-z0-9]+\z")).Distinct().ToArray();
        if (ok.Length == 0) return urls;
        var map = Json("lookup " + string.Join(" ", ok) + " --format json");
        var found = map == null ? null : Get(map, "entities") as ArrayList;
        if (found == null) return urls;
        foreach (var x in found.OfType<Dictionary<string, object>>())
        {
            string uri = Get(x, "uri") as string, url = Get(x, "image_url") as string;
            if (uri != null && url != null && url.StartsWith("https://")) urls[uri] = url;
        }
        return urls;
    }

    public static byte[] Download(string url)
    {
        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Timeout = 4000;
        req.ServicePoint.ConnectionLimit = 8;
        using (var res = req.GetResponse())
        using (var src = res.GetResponseStream())
        using (var mem = new MemoryStream()) { src.CopyTo(mem); return mem.ToArray(); }
    }

    static Track ToTrack(object o)
    {
        var map = o as Dictionary<string, object>;
        if (map == null) return null;
        return new Track
        {
            Uri = Get(map, "uri") as string ?? "", Uid = Get(map, "uid") as string ?? "",
            Title = Get(map, "name") as string ?? "", Artist = Get(map, "artist") as string ?? ""
        };
    }

    static object Get(Dictionary<string, object> map, string key)
    {
        object v;
        return map.TryGetValue(key, out v) ? v : null;
    }

    static Dictionary<string, object> Json(string args)
    {
        string text = Run(args);
        return text == null ? null : new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text);
    }

    // Nulo se falhou.
    static string Run(string args)
    {
        using (var p = Process.Start(new ProcessStartInfo(Cli, args)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8
        }))
        {
            var output = p.StandardOutput.ReadToEndAsync();
            if (!p.WaitForExit(4000)) { p.Kill(); return null; }
            return p.ExitCode == 0 ? output.Result : null;
        }
    }
}
