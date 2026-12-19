// Mini player do Spotify preso à barra de tarefas do Windows 11.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using Windows.Media.Control;

[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("Mini player do Spotify")]
[assembly: AssemblyVersion("1.0.0.0")]

static class Native
{
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();

    static readonly int OwnPid = Process.GetCurrentProcess().Id;
    public static bool IsOurs(IntPtr h)
    {
        int pid;
        GetWindowThreadProcessId(h, out pid);
        return pid == OwnPid;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string name);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string name);
    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern short GetKeyState(int key);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
}

class Player : Application
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string RunName = "SpotifyMiniPlayer";
    const double IdealWidth = 204, MinWidth = 120;

    const string Ui = @"
<Window xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'
        Title='Mini player do Spotify' WindowStyle='None' ResizeMode='NoResize' AllowsTransparency='True' Background='Transparent'
        ShowInTaskbar='False' Topmost='True' ShowActivated='False' Left='-5000' Top='0' Width='204' Height='48'
        FontFamily='Segoe UI Variable Text, Segoe UI' UseLayoutRounding='True' TextOptions.TextFormattingMode='Display'>
  <Window.Resources>
    <SolidColorBrush x:Key='Fg' Color='White'/>
    <SolidColorBrush x:Key='Hover' Color='#18FFFFFF'/>
    <SolidColorBrush x:Key='Glow' Color='#0EFFFFFF'/>
    <SolidColorBrush x:Key='Edge' Color='#08FFFFFF'/>
    <Style TargetType='Button'>
      <Setter Property='Focusable' Value='False'/>
      <Setter Property='ToolTipService.Placement' Value='Top'/>
      <Setter Property='ToolTipService.VerticalOffset' Value='-12'/>
      <Setter Property='Width' Value='26'/>
      <Setter Property='Height' Value='28'/>
      <Setter Property='FontFamily' Value='Segoe Fluent Icons, Segoe MDL2 Assets'/>
      <Setter Property='FontSize' Value='12'/>
      <Setter Property='Foreground' Value='{DynamicResource Fg}'/>
      <Setter Property='Template'>
        <Setter.Value>
          <ControlTemplate TargetType='Button'>
            <Border x:Name='B' CornerRadius='4' Background='#01808080'>
              <ContentPresenter x:Name='C' HorizontalAlignment='Center' VerticalAlignment='Center'/>
            </Border>
            <ControlTemplate.Triggers>
              <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='B' Property='Background' Value='{DynamicResource Hover}'/></Trigger>
              <Trigger Property='IsPressed' Value='True'><Setter TargetName='C' Property='Opacity' Value='0.6'/></Trigger>
              <Trigger Property='IsEnabled' Value='False'><Setter TargetName='C' Property='Opacity' Value='0.35'/></Trigger>
            </ControlTemplate.Triggers>
          </ControlTemplate>
        </Setter.Value>
      </Setter>
    </Style>
  </Window.Resources>
  <Border x:Name='Root' Margin='0,4' CornerRadius='4' BorderThickness='1' Visibility='Collapsed'>
    <Border.Style>
      <Style TargetType='Border'>
        <Setter Property='Background' Value='#01808080'/>
        <Setter Property='BorderBrush' Value='Transparent'/>
        <Style.Triggers>
          <Trigger Property='IsMouseOver' Value='True'>
            <Setter Property='Background' Value='{DynamicResource Glow}'/>
            <Setter Property='BorderBrush' Value='{DynamicResource Edge}'/>
          </Trigger>
        </Style.Triggers>
      </Style>
    </Border.Style>
    <DockPanel LastChildFill='True' Margin='3,0'>
      <StackPanel DockPanel.Dock='Right' Orientation='Horizontal' VerticalAlignment='Center'>
        <Button x:Name='Prev' Content='&#xE892;'/>
        <Button x:Name='Play' Content='&#xF5B0;' FontSize='14'/>
        <Button x:Name='Next' Content='&#xE893;'/>
      </StackPanel>
      <Border x:Name='Info' Background='#01808080' Cursor='Hand'>
        <DockPanel>
          <Border x:Name='Art' DockPanel.Dock='Left' Width='28' Height='28' CornerRadius='4' Background='#40808080'/>
          <StackPanel VerticalAlignment='Center' Margin='7,0,3,0'>
            <Canvas x:Name='SongBox' Height='16' ClipToBounds='True'><TextBlock x:Name='Song' FontSize='12' FontWeight='SemiBold' Foreground='{DynamicResource Fg}'/></Canvas>
            <Canvas x:Name='ArtistBox' Height='15' ClipToBounds='True'><TextBlock x:Name='Artist' FontSize='11' Opacity='0.75' Foreground='{DynamicResource Fg}'/></Canvas>
          </StackPanel>
        </DockPanel>
      </Border>
    </DockPanel>
  </Border>
</Window>";

    static readonly string Folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
    static Mutex mutex;

    Window win;
    IntPtr hwnd, taskbar;
    Border root, art, info;
    TextBlock song, artist;
    Canvas songBox, artistBox;
    Button prev, play, next;
    GlobalSystemMediaTransportControlsSessionManager manager;
    GlobalSystemMediaTransportControlsSession session;
    string trackKey;
    int ticksOnTrack;
    bool announce; // música pulada (ou sem acesso à fila): mostra o cartão dela
    DateTime? endsAt;         // quando a música atual acaba (nulo se pausada)
    string preparedFor;       // música para a qual já buscamos a próxima
    Track upcoming;
    string previewed;         // título já mostrado no cartão "A seguir"
    QueueWindow queue;
    bool queueWasOpen;
    bool refreshing, lightTheme;
    volatile bool quitting;
    volatile int probeX = -1;
    volatile bool covered;
    volatile bool soundFound; // posição do botão de som conhecida
    LockToast lockToast;
    NextToast nextToast;
    MixerWindow mixer;
    SoundButton sound;
    readonly bool[] lockOn = new bool[3];
    static readonly int[] LockKeys = { 0x14, 0x90, 0x91 };
    static readonly string[] LockNames = { "Caps Lock", "Num Lock", "Scroll Lock" };
    bool opening; // abrindo o Spotify a pedido do botão de tocar

    [STAThread]
    static void Main(string[] args)
    {
        mutex = new Mutex(false, "SpotifyMiniPlayerTaskbar");
        try { if (!mutex.WaitOne(args.Contains("--restart") ? 10000 : 0)) return; }
        catch (AbandonedMutexException) { }
        var app = new Player { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.DispatcherUnhandledException += (s, e) => { Log(e.Exception); e.Handled = true; };
        app.Startup += (s, e) => app.Begin();
        app.Run();
    }

    public static void Log(Exception ex)
    {
        try
        {
            string f = Path.Combine(Path.GetTempPath(), "SpotifyMiniPlayer.log");
            if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now + " " + ex + Environment.NewLine);
        }
        catch { }
    }

    T Get<T>(string name) where T : class { return (T)win.FindName(name); }

    async void Begin()
    {
        // No login, a barra pode demorar a aparecer.
        while ((taskbar = Native.FindWindow("Shell_TrayWnd", null)) == IntPtr.Zero) await Task.Delay(1000);

        string saved = off.FirstOrDefault(x => x.StartsWith(PrefLang));
        Lang.Set(saved == null ? null : saved.Substring(PrefLang.Length));
        Resources.MergedDictionaries.Add((ResourceDictionary)XamlReader.Parse(Theme.MenuStyles));
        Theme.Load();
        win = (Window)XamlReader.Parse(Ui);
        root = Get<Border>("Root"); art = Get<Border>("Art"); info = Get<Border>("Info");
        song = Get<TextBlock>("Song"); artist = Get<TextBlock>("Artist");
        prev = Get<Button>("Prev"); play = Get<Button>("Play"); next = Get<Button>("Next");

        prev.Click += (s, e) => Command(x => x.TrySkipPreviousAsync());
        play.Click += (s, e) => { if (session == null) OpenAndPlay(); else Command(x => x.TryTogglePlayPauseAsync()); };
        next.Click += (s, e) => Command(x => x.TrySkipNextAsync());
        info.MouseLeftButtonUp += (s, e) => ClickInfo();
        songBox = Get<Canvas>("SongBox"); artistBox = Get<Canvas>("ArtistBox");
        songBox.SizeChanged += (s, e) => Marquee(songBox, song);
        artistBox.SizeChanged += (s, e) => Marquee(artistBox, artist);

        ShowLast();
        win.Show();
        Attach();

        Theme.Load();
        lockToast = new LockToast();
        queue = new QueueWindow();
        nextToast = new NextToast(queue);
        mixer = new MixerWindow();
        sound = new SoundButton(taskbar, mixer);
        sound.Show();
        ApplyLanguage();
        for (int i = 0; i < 3; i++) lockOn[i] = (Native.GetKeyState(LockKeys[i]) & 1) != 0;
        var keys = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        keys.Tick += (s, e) => CheckLocks();
        keys.Start();

        var watcher = new Thread(WatchTaskbar) { IsBackground = true };
        watcher.SetApartmentState(ApartmentState.MTA);
        watcher.Start();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        timer.Tick += (s, e) => Refresh();
        timer.Start();
        var cover = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        cover.Tick += (s, e) => { UpdateVisibility(); CheckNext(); };
        cover.Start();
        Refresh();
    }

    ContextMenu BuildMenu()
    {
        var menu = new ContextMenu();
        var open = new MenuItem { Header = Lang.T("Abrir Spotify") };
        open.Click += (s, e) => OpenSpotify();
        var auto = new MenuItem { Header = Lang.T("Iniciar com o Windows"), IsCheckable = true };
        auto.Click += (s, e) =>
        {
            using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (auto.IsChecked) k.SetValue(RunName, "\"" + Assembly.GetExecutingAssembly().Location + "\"");
                else k.DeleteValue(RunName, false);
            }
        };
        var quit = new MenuItem { Header = Lang.T("Fechar mini player") };
        quit.Click += (s, e) => { quitting = true; Shutdown(); };
        menu.Opened += (s, e) =>
        {
            Theme.Load();
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey))
                auto.IsChecked = k != null && k.GetValue(RunName) != null;
        };
        menu.Items.Add(open);
        menu.Items.Add(new Separator());
        if (SpotifyQueue.Available) menu.Items.Add(Toggle("Abrir a fila ao clicar na música", PrefQueue));
        menu.Items.Add(Toggle("Mostrar a próxima música", PrefNext));
        menu.Items.Add(Toggle("Avisar Caps, Num e Scroll Lock", PrefLocks));
        menu.Items.Add(Toggle("Abrir o mixer no botão de som", PrefMixer));
        menu.Items.Add(new Separator());
        menu.Items.Add(auto);
        menu.Items.Add(LanguageMenu());
        menu.Items.Add(new Separator());
        menu.Items.Add(quit);
        ClickAway.Watch(menu);
        return menu;
    }

    static void OpenSpotify() { Open("spotify:"); }

    void ClickInfo()
    {
        if (session == null || !SpotifyQueue.Available || off.Contains(PrefQueue)) OpenSpotify();
        else if (queueWasOpen) queue.Close2();
        else queue.OpenAt(win.Left);
    }

    MenuItem LanguageMenu()
    {
        string saved = off.FirstOrDefault(x => x.StartsWith(PrefLang));
        var menu = new MenuItem { Header = Lang.T("Idioma") + (Lang.English ? "" : " (Language)") };
        menu.Items.Add(LanguageItem(Lang.T("Automático (Windows)"), null, saved));
        foreach (var x in Lang.All) menu.Items.Add(LanguageItem(x[1], x[0], saved));
        return menu;
    }

    MenuItem LanguageItem(string name, string code, string saved)
    {
        var i = new MenuItem { Header = name, IsCheckable = true, IsChecked = saved == (code == null ? null : PrefLang + code) };
        i.Click += (s, e) =>
        {
            off.RemoveWhere(x => x.StartsWith(PrefLang));
            if (code != null) off.Add(PrefLang + code);
            SavePrefs();
            Lang.Set(code);
            Dispatcher.BeginInvoke(new Action(ApplyLanguage)); // depois que o menu fechar
        };
        return i;
    }

    void ApplyLanguage()
    {
        root.ContextMenu = BuildMenu();
        sound.ApplyLanguage();
        prev.ToolTip = Lang.T("Anterior");
        next.ToolTip = Lang.T("Próxima");
        AutomationProperties.SetName(prev, Lang.T("Anterior"));
        AutomationProperties.SetName(next, Lang.T("Próxima"));
        AutomationProperties.SetName(play, Lang.T("Tocar ou pausar"));
        Refresh();
    }

    public static void Open(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); }
        catch (Exception ex) { Log(ex); }
    }

    // ---------- Preferências (menu do botão direito) ----------

    const string PrefLocks = "sem-aviso-teclas", PrefNext = "sem-aviso-musica", PrefMixer = "sem-mixer", PrefQueue = "sem-fila", PrefLang = "idioma=";
    static readonly string PrefFile = Path.Combine(Folder, "preferencias.txt");
    readonly System.Collections.Generic.HashSet<string> off = new System.Collections.Generic.HashSet<string>(
        File.Exists(PrefFile) ? File.ReadAllLines(PrefFile) : new string[0]);

    MenuItem Toggle(string text, string pref)
    {
        var i = new MenuItem { Header = Lang.T(text), IsCheckable = true, IsChecked = !off.Contains(pref) };
        i.Click += (s, e) =>
        {
            if (i.IsChecked) off.Remove(pref); else off.Add(pref);
            SavePrefs();
        };
        return i;
    }

    void SavePrefs()
    {
        try { File.WriteAllLines(PrefFile, off.ToArray()); } catch (Exception ex) { Log(ex); }
    }

    void CheckLocks()
    {
        for (int i = 0; i < 3; i++)
        {
            bool on = (Native.GetKeyState(LockKeys[i]) & 1) != 0;
            if (on == lockOn[i]) continue;
            lockOn[i] = on;
            if (!covered && !off.Contains(PrefLocks)) lockToast.Pop(LockNames[i], on);
        }
    }

    // ---------- Posição na barra ----------

    void Attach()
    {
        hwnd = new WindowInteropHelper(win).Handle;
        long ex = Native.GetLong(hwnd, -20).ToInt64();
        Native.SetLong(hwnd, -20, new IntPtr(ex | 0x08000000L | 0x80L)); // não rouba o foco, fora do Alt+Tab
        // A barra vira dona da janela: o Windows mantém o player sempre acima dela.
        Native.SetLong(hwnd, -8, taskbar);
        // Com a fila aberta, o WPF descartaria o apertar do mouse (igual ao botão de som).
        HwndSource.FromHwnd(hwnd).AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == 0x21) { handled = true; return new IntPtr(3); } // WM_MOUSEACTIVATE -> MA_NOACTIVATE
            if (msg == 0x201 && queue != null) queueWasOpen = queue.OpenOrJustClosed; // WM_LBUTTONDOWN
            return IntPtr.Zero;
        });
    }

    static Rect FindRect(AutomationElement bar, string id)
    {
        var el = bar.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));
        return el == null ? Rect.Empty : el.Current.BoundingRectangle;
    }

    void WatchTaskbar()
    {
        var lastTray = new Native.RECT();
        for (int turn = 0; !quitting; turn++)
        {
            // O Explorer reiniciou e levou a janela junto: abre de novo.
            if (!Native.IsWindow(hwnd) || !Native.IsWindow(taskbar)) { Restart(); return; }
            // Ícones perto do relógio mudaram de lugar: reposiciona na hora, sem esperar os 2 s.
            Native.RECT tray;
            Native.GetWindowRect(Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null), out tray);
            bool moved = tray.Left != lastTray.Left || tray.Right != lastTray.Right || tray.Top != lastTray.Top;
            if (moved) soundFound = false;
            if (moved || turn % 10 == 0)
            {
                lastTray = tray;
                try { Place(); } catch (Exception ex) { Log(ex); }
            }
            Thread.Sleep(200);
        }
    }

    void Place()
    {
        Native.RECT bar;
        if (!Native.GetWindowRect(taskbar, out bar)) return;
        double k = Native.GetDpiForWindow(taskbar) / 96.0;
        var el = AutomationElement.FromHandle(taskbar);
        PlaceSound(el, bar);
        Rect widgets = FindRect(el, "WidgetsButton"), start = FindRect(el, "StartButton");
        // Com um painel do Windows aberto, a barra some da leitura: fica onde está.
        if (start.IsEmpty || start.Width <= 0) return;
        object align = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAl", 1);
        bool iconsLeft = align is int && (int)align == 0;

        int gap = (int)(6 * k), width = (int)(IdealWidth * k), left = bar.Left + gap;
        bool widgetsLeft = !iconsLeft && !widgets.IsEmpty && widgets.Width > 0 && widgets.Left < start.Left;
        if (widgetsLeft) left = (int)widgets.Right + gap;

        if (!iconsLeft && start.Left - left <= MinWidth * k) return; // sem espaço
        if (!iconsLeft)
            width = Math.Min(width, (int)start.Left - gap - left);
        else
        {
            // Ícones alinhados à esquerda: fica encostado na área do relógio.
            Native.RECT tray;
            if (!Native.GetWindowRect(Native.FindWindowEx(taskbar, IntPtr.Zero, "TrayNotifyWnd", null), out tray)) return;
            int right = tray.Left;
            if (!widgets.IsEmpty && widgets.Width > 0 && !widgetsLeft) right = Math.Min(right, (int)widgets.Left);
            left = right - width - gap;
        }
        probeX = left + width + (int)(3 * k);
        // Só move, sem mexer na ordem (NOZORDER | NOOWNERZORDER): senão a barra subiria junto, por cima da tela cheia.
        Native.SetWindowPos(hwnd, IntPtr.Zero, left, bar.Top, width, bar.Bottom - bar.Top, 0x4214);
    }

    // Começo do nome do ícone de som em cada idioma do Windows.
    static readonly string[] SoundNames = { "Vol", "Laut", "Громк", "音量", "ボリューム", "볼륨" };

    void PlaceSound(AutomationElement el, Native.RECT bar)
    {
        if (sound == null || sound.Handle == IntPtr.Zero) return;
        var all = el.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, "SystemTrayIcon"));
        foreach (AutomationElement x in all)
        {
            if (!SoundNames.Any(n => x.Current.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase))) continue;
            Rect r = x.Current.BoundingRectangle;
            if (r.IsEmpty || r.Width <= 0) continue;
            Native.SetWindowPos(sound.Handle, IntPtr.Zero, (int)r.Left, bar.Top, (int)r.Width, bar.Bottom - bar.Top, 0x4214);
            soundFound = true;
            return;
        }
    }

    // Esconde quando algo em tela cheia (jogo, vídeo) cobre a barra.
    void UpdateVisibility()
    {
        Native.RECT r;
        bool hidden = false;
        if (probeX >= 0 && Native.GetWindowRect(hwnd, out r))
        {
            var p = new Native.POINT { X = probeX, Y = (r.Top + r.Bottom) / 2 };
            IntPtr at = Native.WindowFromPoint(p);
            IntPtr top = at == IntPtr.Zero ? IntPtr.Zero : Native.GetAncestor(at, 2);
            Native.RECT over, bar;
            // Só conta o que cobre a barra inteira: menus e dicas que passam por cima dela não escondem o player.
            hidden = top != IntPtr.Zero && top != taskbar && !Native.IsOurs(top)
                && Native.GetWindowRect(top, out over) && Native.GetWindowRect(taskbar, out bar)
                && over.Left <= bar.Left && over.Right >= bar.Right && over.Top <= bar.Top && over.Bottom >= bar.Bottom;
        }
        covered = hidden;
        sound.SetShown(soundFound && !covered && !off.Contains(PrefMixer));
        root.Visibility = probeX >= 0 && !covered ? Visibility.Visible : Visibility.Collapsed;
    }

    void Restart()
    {
        if (quitting) return;
        quitting = true;
        Process.Start(Assembly.GetExecutingAssembly().Location, "--restart");
        Environment.Exit(0);
    }

    // ---------- Spotify ----------

    async void Command(Func<GlobalSystemMediaTransportControlsSession, Windows.Foundation.IAsyncOperation<bool>> action)
    {
        if (session == null) return;
        try { await action(session); await Task.Delay(150); }
        catch (Exception ex) { Log(ex); }
        Refresh();
    }

    async void Refresh()
    {
        if (refreshing) return;
        refreshing = true;
        try
        {
            ApplyTheme();
            if (manager == null) manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            session = FindSession();
            if (session == null)
            {
                // Spotify fechado: a última música continua na tela.
                trackKey = null;
                endsAt = null;
                queue.Close2();
                play.Content = "\uF5B0";
                play.ToolTip = Lang.T(opening ? "Abrindo o Spotify..." : "Abrir o Spotify e tocar");
                prev.IsEnabled = next.IsEnabled = false;
                return;
            }

            var pb = session.GetPlaybackInfo();
            bool playing = pb.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            play.Content = playing ? "\uF8AE" : "\uF5B0";
            play.ToolTip = Lang.T(playing ? "Pausar" : "Tocar");
            prev.IsEnabled = pb.Controls.IsPreviousEnabled;
            next.IsEnabled = pb.Controls.IsNextEnabled;

            var time = session.GetTimelineProperties();
            bool repeatOne = pb.AutoRepeatMode == global::Windows.Media.MediaPlaybackAutoRepeatMode.Track;
            endsAt = playing && !repeatOne && time.EndTime > TimeSpan.Zero
                ? (DateTime?)(time.LastUpdatedTime + (time.EndTime - time.Position)).UtcDateTime : null;

            var p = await session.TryGetMediaPropertiesAsync();
            if (string.IsNullOrEmpty(p.Title)) return; // abrindo ou fechando: mantém o que já está na tela
            string key = p.Title + "\n" + p.Artist;
            if (key != trackKey)
            {
                bool changed = trackKey != null;
                trackKey = key;
                preparedFor = null;
                upcoming = null;
                ticksOnTrack = 0;
                announce = changed && playing && p.Title != previewed; // o cartão já apareceu antes do fim da anterior
                previewed = null;
                queue.Reload();
                ShowText(p.Title, p.Artist);
                try { File.WriteAllText(LastText, key); } catch (Exception ex) { Log(ex); }
            }
            // A capa costuma chegar um pouco depois do título.
            if (ticksOnTrack < 4)
            {
                ticksOnTrack++;
                await LoadArt(p);
                // Na segunda leitura a capa nova já chegou.
                if (ticksOnTrack == 2 && announce)
                {
                    announce = false;
                    if (!covered && !off.Contains(PrefNext)) nextToast.Pop("Tocando agora", p.Title, p.Artist, art.Background, win.Left);
                }
            }
        }
        catch (Exception ex) { Log(ex); manager = null; }
        finally { refreshing = false; }
    }

    // Busca a próxima música 8 s antes do fim e mostra o cartão faltando 2 s.
    async void CheckNext()
    {
        if (endsAt == null || trackKey == null || !SpotifyQueue.Available || off.Contains(PrefNext)) return;
        double left = (endsAt.Value - DateTime.UtcNow).TotalSeconds;
        if (left > 8.5) { preparedFor = null; upcoming = null; return; } // voltou a música: busca de novo depois
        if (left < -1) return;
        if (preparedFor != trackKey)
        {
            string key = preparedFor = trackKey;
            try
            {
                var found = await Task.Run(() => SpotifyQueue.Next());
                if (preparedFor == key && trackKey == key) upcoming = found;
            }
            catch (Exception ex) { Log(ex); }
            return;
        }
        if (left > 2 || upcoming == null) return;
        var next = upcoming;
        upcoming = null;
        if (covered) return;
        previewed = next.Title;
        nextToast.Pop("A seguir", next.Title, next.Artist, CoverBrush(next.Cover), win.Left);
    }

    GlobalSystemMediaTransportControlsSession FindSession()
    {
        return manager.GetSessions().FirstOrDefault(
            s => s.SourceAppUserModelId.IndexOf("spotify", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    // Abre o Spotify minimizado e manda tocar assim que ele responder.
    async void OpenAndPlay()
    {
        if (opening) return;
        opening = true;
        play.IsEnabled = false;
        try
        {
            string exe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\WindowsApps\Spotify.exe");
            Process.Start(new ProcessStartInfo(exe, "--minimized") { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Minimized });
            var limit = DateTime.UtcNow.AddSeconds(45);
            while (DateTime.UtcNow < limit)
            {
                await Task.Delay(700);
                try
                {
                    var s = manager == null ? null : FindSession();
                    if (s == null) continue;
                    if (s.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) break;
                    await s.TryPlayAsync();
                }
                catch (Exception ex) { Log(ex); } // ainda iniciando
            }
        }
        catch (Exception ex) { Log(ex); }
        opening = false;
        play.IsEnabled = true;
        Refresh();
    }

    // ---------- Última música (guardada ao lado do programa) ----------

    static readonly string LastText = Path.Combine(Folder, "ultima-musica.txt");
    static readonly string LastArt = Path.Combine(Folder, "ultima-capa.img");

    void ShowLast()
    {
        string title = "Spotify", by = "";
        try
        {
            if (File.Exists(LastText))
            {
                var parts = File.ReadAllText(LastText).Split(new[] { (char)10 }, 2);
                title = parts[0];
                by = parts.Length > 1 ? parts[1] : "";
                if (File.Exists(LastArt)) ShowArt(File.ReadAllBytes(LastArt));
            }
        }
        catch (Exception ex) { Log(ex); }
        ShowText(title, by);
    }

    void ShowText(string title, string by)
    {
        song.Text = title;
        artist.Text = by;
        artistBox.Visibility = string.IsNullOrEmpty(by) ? Visibility.Collapsed : Visibility.Visible;
        Marquee(songBox, song);
        Marquee(artistBox, artist);
    }

    void ShowArt(byte[] image) { art.Background = CoverBrush(image); }

    public static Brush CoverBrush(byte[] image)
    {
        if (image == null) return new SolidColorBrush(Color.FromArgb(64, 128, 128, 128));
        using (var mem = new MemoryStream(image))
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.DecodePixelHeight = 96;
            bmp.StreamSource = mem;
            bmp.EndInit();
            bmp.Freeze();
            var brush = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapScalingMode(brush, BitmapScalingMode.HighQuality);
            return brush;
        }
    }

    async Task LoadArt(GlobalSystemMediaTransportControlsSessionMediaProperties p)
    {
        try
        {
            if (p.Thumbnail == null)
            {
                art.Background = new SolidColorBrush(Color.FromArgb(64, 128, 128, 128));
                File.Delete(LastArt);
                return;
            }
            using (var ras = await p.Thumbnail.OpenReadAsync())
            using (var src = ras.AsStreamForRead())
            using (var mem = new MemoryStream())
            {
                await src.CopyToAsync(mem);
                ShowArt(mem.ToArray());
                File.WriteAllBytes(LastArt, mem.ToArray());
            }
        }
        catch (Exception ex) { Log(ex); }
    }

    // Texto que não cabe desliza até o fim, espera e volta, como no Spotify.
    static void Marquee(Canvas box, TextBlock text)
    {
        text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double room = box.ActualWidth, extra = text.DesiredSize.Width - room;
        var move = new TranslateTransform();
        text.RenderTransform = move;
        box.OpacityMask = null;
        if (room <= 0 || extra <= 0.5) return;

        const double Fade = 10, Speed = 25, Wait = 2;
        var mask = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(room, 0), MappingMode = BrushMappingMode.Absolute };
        mask.GradientStops.Add(new GradientStop(Colors.Black, 0));
        mask.GradientStops.Add(new GradientStop(Colors.Black, Math.Max(0, 1 - Fade / room)));
        mask.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
        box.OpacityMask = mask;

        double end = -(extra + Fade), run = -end / Speed, t = Wait;
        var anim = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        Action<double, double> key = (v, at) => anim.KeyFrames.Add(new LinearDoubleKeyFrame(v, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(at))));
        key(0, 0); key(0, t);
        key(end, t += run); key(end, t += Wait);
        key(0, t += run);
        Timeline.SetDesiredFrameRate(anim, 30);
        move.BeginAnimation(TranslateTransform.XProperty, anim);
    }

    void ApplyTheme()
    {
        object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
        bool light = v is int && (int)v == 1;
        if (light == lightTheme) return;
        lightTheme = light;
        win.Resources["Fg"] = new SolidColorBrush(light ? Color.FromRgb(26, 26, 26) : Colors.White);
        win.Resources["Edge"] = new SolidColorBrush(light ? Color.FromArgb(8, 0, 0, 0) : Color.FromArgb(8, 255, 255, 255));
        win.Resources["Glow"] = new SolidColorBrush(light ? Color.FromArgb(128, 255, 255, 255) : Color.FromArgb(14, 255, 255, 255));
        win.Resources["Hover"] = new SolidColorBrush(light ? Color.FromArgb(24, 0, 0, 0) : Color.FromArgb(24, 255, 255, 255));
    }
}
