// Fila de reprodução: abre acima do player ao clicar na música.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

class QueueWindow : Flyout
{
    static readonly Dictionary<string, Brush> covers = new Dictionary<string, Brush>();
    readonly Dictionary<string, List<Border>> arts = new Dictionary<string, List<Border>>();
    QueueInfo data;
    StackPanel list;
    string layout;
    double anchor;
    bool opening, loading, jumping;

    public QueueWindow() : base("Fila do Spotify", 320, 3) { }

    public async void OpenAt(double leftEdge)
    {
        if (opening) return;
        opening = true;
        anchor = leftEdge;
        await Load(); // lê antes de abrir, para a lista já aparecer pronta
        opening = false;
        Open();
    }

    protected override Point Place()
    {
        Rect w = SystemParameters.WorkArea;
        return new Point(Math.Max(w.Left + 8, Math.Min(anchor, w.Right - ActualWidth + 2 * Pad - 8)) - Pad, w.Bottom - ActualHeight - 10 + Pad);
    }

    protected override void Build()
    {
        layout = null;
        list = new StackPanel { Margin = new Thickness(6, 4, 6, 6) };
        var all = new StackPanel();
        all.Children.Add(new ScrollViewer
        {
            Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false,
            MaxHeight = Math.Min(440, SystemParameters.WorkArea.Height * 0.55) // sobra espaço para o cartão "A seguir"
        });
        all.Children.Add(new Border { Height = 1, Background = Theme.Edge });
        all.Children.Add(Foot("Abrir Spotify", "spotify:"));
        CardBorder.Child = all;
        Render();
    }

    protected override void Fill() { Reload(); }

    public async void Reload()
    {
        if (!IsVisible) return;
        await Load();
        if (IsVisible) Render();
    }

    async Task Load()
    {
        if (loading) return;
        loading = true;
        try { data = await Task.Run(() => SpotifyQueue.Read()) ?? data; }
        catch (Exception ex) { Player.Log(ex); }
        loading = false;
    }

    void Render()
    {
        var next = data == null ? new List<Track>() : data.Next;
        var current = data == null ? null : data.Current;
        string now = (current == null ? "" : current.Uri + current.Uid) + "|" + string.Join("|", next.Select(x => x.Uri + x.Uid));
        if (now == layout) return;
        layout = now;
        list.Children.Clear();
        arts.Clear();
        if (current != null)
        {
            list.Children.Add(Head("Tocando agora"));
            list.Children.Add(Row(current, false));
        }
        list.Children.Add(Head(next.Count == 0 ? "A fila está vazia" : "A seguir"));
        foreach (var x in next) list.Children.Add(Row(x, true));
        LoadCovers(now);
    }

    static TextBlock Head(string text)
    {
        var t = Theme.Label(Lang.T(text), 12, Theme.Sub);
        t.Margin = new Thickness(8, 8, 8, 4);
        return t;
    }

    Border Row(Track x, bool canPlay)
    {
        var art = new Border { Width = 38, Height = 38, CornerRadius = new CornerRadius(4) };
        Brush cover;
        art.Background = covers.TryGetValue(x.Uri, out cover) ? cover : Player.CoverBrush(null);
        List<Border> same;
        if (!arts.TryGetValue(x.Uri, out same)) arts[x.Uri] = same = new List<Border>();
        same.Add(art);

        var title = Theme.Label(x.Title, 13, canPlay ? Theme.Text : Theme.Accent);
        title.FontWeight = FontWeights.SemiBold;
        var lines = new StackPanel { Margin = new Thickness(10, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center };
        lines.Children.Add(title);
        if (x.Artist != "") lines.Children.Add(Theme.Label(x.Artist, 12, Theme.Sub));
        var dock = new DockPanel();
        DockPanel.SetDock(art, Dock.Left);
        dock.Children.Add(art);
        dock.Children.Add(lines);
        var row = new Border { Child = dock, Padding = new Thickness(8, 5, 4, 5), CornerRadius = new CornerRadius(4), Background = Brushes.Transparent };
        if (!canPlay) return row;
        row.Cursor = Cursors.Hand;
        row.MouseEnter += (s, e) => row.Background = Theme.Hover;
        row.MouseLeave += (s, e) => row.Background = Brushes.Transparent;
        row.MouseLeftButtonUp += (s, e) => Jump(x);
        return row;
    }

    async void Jump(Track x)
    {
        if (jumping) return;
        jumping = true;
        try { await Task.Run(() => SpotifyQueue.Play(x)); }
        catch (Exception ex) { Player.Log(ex); }
        jumping = false;
        Reload();
    }

    async void LoadCovers(string wanted)
    {
        try
        {
            if (covers.Count > 400) covers.Clear();
            var missing = arts.Keys.Where(x => !covers.ContainsKey(x)).ToArray();
            if (missing.Length == 0) return;
            var urls = await Task.Run(() => SpotifyQueue.CoverUrls(missing));
            var left = missing.Where(urls.ContainsKey).ToArray();
            for (int i = 0; i < left.Length && layout == wanted && IsVisible; i += 8)
                await Task.WhenAll(left.Skip(i).Take(8).Select(x => LoadCover(x, urls[x])));
        }
        catch (Exception ex) { Player.Log(ex); }
    }

    async Task LoadCover(string uri, string url)
    {
        try
        {
            var brush = covers[uri] = Player.CoverBrush(await Task.Run(() => SpotifyQueue.Download(url)));
            List<Border> same;
            if (arts.TryGetValue(uri, out same)) foreach (var art in same) art.Background = brush;
        }
        catch (Exception ex) { Player.Log(ex); }
    }
}
