// Cartões: teclas de bloqueio, próxima música e mixer de volume.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

static class Theme
{
    public static bool Light;
    public static Brush Card, Edge, Text, Sub, Hover, Track, Accent;
    public static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");
    public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Text, Segoe UI");

    // Menus e dicas no estilo do Windows 11.
    public const string MenuStyles = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='ContextMenu'>
    <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Foreground' Value='{DynamicResource MText}'/>
    <Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ContextMenu'>
          <Border Background='{DynamicResource MCard}' BorderBrush='{DynamicResource MEdge}' BorderThickness='1' CornerRadius='8' Padding='3'>
            <ItemsPresenter/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='MenuItem'>
    <Setter Property='Foreground' Value='{DynamicResource MText}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='MenuItem'>
          <Grid>
            <Border x:Name='B' Background='Transparent' CornerRadius='4' Padding='10,7,18,8' Margin='1'>
              <DockPanel>
                <TextBlock x:Name='C' DockPanel.Dock='Left' Width='24' Text='&#xE73E;' Visibility='Collapsed' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='12' VerticalAlignment='Center'/>
                <TextBlock x:Name='A' DockPanel.Dock='Right' Margin='18,0,-8,0' Text='&#xE76C;' Visibility='Collapsed' FontFamily='Segoe Fluent Icons, Segoe MDL2 Assets' FontSize='10' VerticalAlignment='Center'/>
                <ContentPresenter ContentSource='Header' VerticalAlignment='Center'/>
              </DockPanel>
            </Border>
            <Popup x:Name='PART_Popup' IsOpen='{Binding IsSubmenuOpen, RelativeSource={RelativeSource TemplatedParent}}' Placement='Right' HorizontalOffset='3' AllowsTransparency='True' Focusable='False'>
              <Border Background='{DynamicResource MCard}' BorderBrush='{DynamicResource MEdge}' BorderThickness='1' CornerRadius='8' Padding='3'><ItemsPresenter/></Border>
            </Popup>
          </Grid>
          <ControlTemplate.Triggers>
            <Trigger Property='HasItems' Value='True'><Setter TargetName='A' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='IsCheckable' Value='True'><Setter TargetName='C' Property='Visibility' Value='Hidden'/></Trigger>
            <Trigger Property='IsChecked' Value='True'><Setter TargetName='C' Property='Visibility' Value='Visible'/></Trigger>
            <Trigger Property='IsHighlighted' Value='True'><Setter TargetName='B' Property='Background' Value='{DynamicResource MHover}'/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Separator'><Border Height='1' Margin='-3,3' Background='{DynamicResource MEdge}'/></ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='8'/>
    <Setter Property='MinWidth' Value='0'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ScrollBar'>
          <Track x:Name='PART_Track' IsDirectionReversed='True' Margin='0,6'>
            <Track.Thumb>
              <Thumb>
                <Thumb.Template>
                  <ControlTemplate TargetType='Thumb'><Border CornerRadius='2' Margin='1,0,3,0' Background='{DynamicResource MThumb}'/></ControlTemplate>
                </Thumb.Template>
              </Thumb>
            </Track.Thumb>
          </Track>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <Style TargetType='ToolTip'>
    <Setter Property='Foreground' Value='{DynamicResource MText}'/>
    <Setter Property='FontFamily' Value='Segoe UI Variable Text, Segoe UI'/>
    <Setter Property='HasDropShadow' Value='False'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border Background='{DynamicResource MCard}' BorderBrush='{DynamicResource MEdge}' BorderThickness='1' CornerRadius='4' Padding='8,5,8,6'><ContentPresenter/></Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";

    public static void Load()
    {
        LoadColors();
        var r = Application.Current.Resources;
        r["MCard"] = Card; r["MEdge"] = Edge; r["MText"] = Text; r["MHover"] = Hover; r["MThumb"] = Track;
    }

    static void LoadColors()
    {
        object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
        Light = v is int && (int)v == 1;
        Card = B(Light ? "#FAF3F3F3" : "#FA2A2A2A");
        Edge = B(Light ? "#22000000" : "#22FFFFFF");
        Text = B(Light ? "#FF1A1A1A" : "#FFFFFFFF");
        Sub = B(Light ? "#99000000" : "#B0FFFFFF");
        Hover = B(Light ? "#12000000" : "#16FFFFFF");
        Track = B(Light ? "#55000000" : "#55FFFFFF");
        // Cor de destaque do Windows: a paleta vai da mais clara (0) à mais escura (6).
        var p = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Accent", "AccentPalette", null) as byte[];
        int i = Light ? 16 : 4;
        if (p == null || p.Length < 28) { Accent = B("#FF60CDFF"); return; }
        // Destaque cinza some no cartão: usa a cor do texto.
        int max = Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])), min = Math.Min(p[i], Math.Min(p[i + 1], p[i + 2]));
        Accent = max - min < 40 ? Text : new SolidColorBrush(Color.FromRgb(p[i], p[i + 1], p[i + 2]));
    }

    static Brush B(string hex) { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }

    public static TextBlock Label(string text, double size, Brush color)
    {
        return new TextBlock { Text = text, FontSize = size, Foreground = color, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    }

    public static TextBlock Icon(string glyph, double size)
    {
        return new TextBlock
        {
            Text = glyph, FontFamily = Icons, FontSize = size, Foreground = Text,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
        };
    }
}

// Nossas janelas não ficam ativas, então o Windows não avisa o menu quando o clique é em outro programa.
static class ClickAway
{
    static readonly int[] Buttons = { 1, 2, 4 }; // esquerdo, direito e do meio

    public static void Watch(ContextMenu menu)
    {
        IntPtr front = IntPtr.Zero;
        var timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(30) };
        menu.Opened += (s, e) =>
        {
            front = Native.GetForegroundWindow();
            Pressed(0x1B);
            foreach (int b in Buttons) Pressed(b); // descarta o clique que abriu o menu
            timer.Start();
        };
        menu.Closed += (s, e) => timer.Stop();
        timer.Tick += (s, e) =>
        {
            bool click = false;
            foreach (int b in Buttons) click |= Pressed(b);
            Native.POINT p;
            bool outside = click && Native.GetCursorPos(out p) && !Native.IsOurs(Native.WindowFromPoint(p));
            IntPtr now = Native.GetForegroundWindow();
            bool switched = now != front && now != IntPtr.Zero && !Native.IsOurs(now); // Alt+Tab, tecla Windows
            if (outside || switched || Pressed(0x1B)) menu.IsOpen = false;
        };
    }

    // Apertada agora ou desde a última consulta.
    static bool Pressed(int key) { return Native.GetAsyncKeyState(key) != 0; }
}

// Janela em forma de cartão, com sombra. A margem existe para a sombra não ser cortada.
class CardWindow : Window
{
    public const double Pad = 14;
    protected readonly Border CardBorder = new Border { Margin = new Thickness(Pad), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(1) };
    readonly TranslateTransform slide = new TranslateTransform();

    public CardWindow(string title)
    {
        Title = title;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        FontFamily = Theme.Font;
        UseLayoutRounding = true;
        CardBorder.Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 3, Direction = 270, Opacity = 0.35 };
        CardBorder.RenderTransform = slide;
        Content = CardBorder;
    }

    protected void Paint()
    {
        Theme.Load();
        CardBorder.Background = Theme.Card;
        CardBorder.BorderBrush = Theme.Edge;
    }

    protected void AddExStyle(long bits)
    {
        IntPtr h = new WindowInteropHelper(this).Handle;
        Native.SetLong(h, -20, new IntPtr(Native.GetLong(h, -20).ToInt64() | bits));
    }

    protected void AnimateIn()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));
        slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(12, 0, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
    }
}

// Aviso que some sozinho. Não recebe cliques nem foco.
abstract class Toast : CardWindow
{
    readonly DispatcherTimer timer = new DispatcherTimer();
    bool leaving;

    protected Toast(string title, double seconds) : base(title)
    {
        ShowActivated = false;
        Focusable = false;
        SizeToContent = SizeToContent.WidthAndHeight;
        SourceInitialized += (s, e) => AddExStyle(0x08000000L | 0x80L | 0x20L);
        timer.Interval = TimeSpan.FromSeconds(seconds);
        timer.Tick += (s, e) => Leave();
    }

    protected abstract void Position();

    protected void Pop()
    {
        bool fresh = !IsVisible || leaving;
        leaving = false;
        timer.Stop();
        if (!IsVisible) { Left = -5000; Top = 0; Opacity = 0; Show(); }
        UpdateLayout();
        Position();
        if (fresh) AnimateIn();
        timer.Start();
    }

    void Leave()
    {
        timer.Stop();
        leaving = true;
        var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(180));
        fade.Completed += (s, e) => { if (leaving) { leaving = false; Hide(); } };
        BeginAnimation(OpacityProperty, fade);
    }
}

class LockToast : Toast
{
    readonly TextBlock icon = Theme.Icon("", 16), text = Theme.Label("", 13, null);

    public LockToast() : base("Teclas de bloqueio", 1.6)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 11, 18, 11) };
        text.Margin = new Thickness(12, 0, 0, 0);
        row.Children.Add(icon);
        row.Children.Add(text);
        CardBorder.Child = row;
    }

    public void Pop(string key, bool on)
    {
        Paint();
        icon.Text = on ? "\uE72E" : "\uE785";
        icon.Foreground = on ? Theme.Accent : Theme.Sub;
        text.Foreground = Theme.Text;
        text.Text = string.Format(Lang.T(on ? "{0} ativado" : "{0} desativado"), key);
        Pop();
    }

    protected override void Position()
    {
        Rect w = SystemParameters.WorkArea;
        Left = w.Left + (w.Width - ActualWidth) / 2;
        Top = w.Bottom - ActualHeight - 22 + Pad;
    }
}

class NextToast : Toast
{
    readonly TextBlock head = Theme.Label("", 11, null), song = Theme.Label("", 14, null), artist = Theme.Label("", 12, null);
    readonly Border art = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(5) };
    readonly Flyout below;
    double anchor;

    public NextToast(Flyout queue) : base("A seguir", 4)
    {
        below = queue;
        queue.Moved += () => { if (IsVisible) Position(); };
        var lines = new StackPanel { Margin = new Thickness(12, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center, MaxWidth = 240, MinWidth = 110 };
        song.FontWeight = FontWeights.SemiBold;
        lines.Children.Add(head);
        lines.Children.Add(song);
        lines.Children.Add(artist);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(10) };
        row.Children.Add(art);
        row.Children.Add(lines);
        CardBorder.Child = row;
    }

    public void Pop(string label, string title, string by, Brush cover, double leftEdge)
    {
        Paint();
        art.Background = cover;
        head.Foreground = Theme.Accent;
        head.Text = Lang.T(label);
        song.Foreground = Theme.Text;
        artist.Foreground = Theme.Sub;
        song.Text = title;
        artist.Text = by;
        anchor = leftEdge;
        Pop();
    }

    // Logo acima do player, ou da fila se ela estiver aberta.
    protected override void Position()
    {
        Rect w = SystemParameters.WorkArea;
        Left = Math.Max(w.Left + 8, Math.Min(anchor, w.Right - ActualWidth + 2 * Pad - 8)) - Pad;
        Top = below.CardTop - ActualHeight - 10 + Pad;
    }
}

class VolumeBar : FrameworkElement
{
    double value;
    bool muted;
    public bool Dragging;
    public event Action<double> Changed;

    public VolumeBar() { Height = 28; Focusable = true; FocusVisualStyle = null; Cursor = Cursors.Hand; }

    public void Set(double v, bool m) { value = v; muted = m; InvalidateVisual(); }

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, y = ActualHeight / 2, r = 9, x = r + (w - 2 * r) * value;
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, ActualHeight));
        dc.DrawRoundedRectangle(Theme.Track, null, new Rect(0, y - 2, w, 4), 2, 2);
        Brush fill = muted ? Theme.Track : Theme.Accent;
        dc.DrawRoundedRectangle(fill, null, new Rect(0, y - 2, x, 4), 2, 2);
        var ring = new SolidColorBrush(Theme.Light ? Colors.White : Color.FromRgb(69, 69, 69));
        dc.DrawEllipse(ring, IsKeyboardFocused ? new Pen(Theme.Text, 1.5) : null, new Point(x, y), r, r);
        dc.DrawEllipse(fill, null, new Point(x, y), Dragging ? 4.5 : IsMouseOver ? 6.5 : 5.5, Dragging ? 4.5 : IsMouseOver ? 6.5 : 5.5);
    }

    void Change(double v)
    {
        value = Math.Max(0, Math.Min(1, v));
        if (value > 0) muted = false;
        InvalidateVisual();
        if (Changed != null) Changed(value);
    }

    void FromMouse(MouseEventArgs e) { Change((e.GetPosition(this).X - 9) / Math.Max(1, ActualWidth - 18)); }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { Focus(); Dragging = true; CaptureMouse(); FromMouse(e); e.Handled = true; }
    protected override void OnMouseMove(MouseEventArgs e) { if (Dragging) FromMouse(e); }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { ReleaseMouseCapture(); }
    protected override void OnLostMouseCapture(MouseEventArgs e) { Dragging = false; InvalidateVisual(); }
    protected override void OnMouseEnter(MouseEventArgs e) { InvalidateVisual(); }
    protected override void OnMouseLeave(MouseEventArgs e) { InvalidateVisual(); }
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e) { InvalidateVisual(); }
    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        Change(value + Math.Sign(e.Delta) * 0.02);
        e.Handled = true;
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Left || e.Key == Key.Down) Change(value - 0.02);
        else if (e.Key == Key.Right || e.Key == Key.Up) Change(value + 0.02);
        else return;
        e.Handled = true;
    }
}

class VolumeRow : Grid
{
    static readonly Dictionary<string, ImageSource> icons = new Dictionary<string, ImageSource>();
    readonly VolumeBar bar = new VolumeBar();
    readonly TextBlock name, percent, glyph;
    readonly Image image;
    readonly Border button;
    VolumeItem item;

    public VolumeRow(VolumeItem first)
    {
        Margin = new Thickness(0, 4, 0, 4);
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
        ColumnDefinitions.Add(new ColumnDefinition());
        ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

        var face = new Grid();
        glyph = Theme.Icon("", 18);
        face.Children.Add(glyph);
        var src = first.ExePath == null ? null : IconOf(first.ExePath);
        if (src != null)
        {
            image = new Image { Source = src, Width = 24, Height = 24 };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            face.Children.Add(image);
        }
        button = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(5), Background = Brushes.Transparent, Child = face, HorizontalAlignment = HorizontalAlignment.Left, Cursor = Cursors.Hand };
        button.MouseEnter += (s, e) => button.Background = Theme.Hover;
        button.MouseLeave += (s, e) => button.Background = Brushes.Transparent;
        button.MouseLeftButtonUp += (s, e) => Try(() => { item.SetMute(!item.Muted); Draw(); });
        Children.Add(button);

        name = Theme.Label("", 12, Theme.Text);
        name.Margin = new Thickness(0, 0, 0, -2);
        var mid = new StackPanel();
        mid.Children.Add(name);
        mid.Children.Add(bar);
        SetColumn(mid, 1);
        Children.Add(mid);

        percent = Theme.Label("", 12, Theme.Sub);
        percent.HorizontalAlignment = HorizontalAlignment.Right;
        percent.VerticalAlignment = VerticalAlignment.Bottom;
        percent.Margin = new Thickness(0, 0, 2, 6);
        SetColumn(percent, 2);
        Children.Add(percent);

        bar.Changed += v => Try(() => { item.SetVolume((float)v); Draw(); });
        Update(first);
    }

    static void Try(Action a) { try { a(); } catch (Exception ex) { Player.Log(ex); } }

    public void Update(VolumeItem now)
    {
        item = now;
        if (!bar.Dragging) Draw();
    }

    void Draw()
    {
        if (!bar.Dragging) bar.Set(item.Volume, item.Muted);
        name.Text = item.Name;
        AutomationProperties.SetName(bar, string.Format(Lang.T("Volume de {0}"), item.Name));
        percent.Text = item.Muted ? Lang.T("mudo") : Math.Round(item.Volume * 100) + "%";
        button.ToolTip = item.Muted ? Lang.T("Ativar som") : Lang.T("Silenciar");
        if (image != null)
        {
            image.Opacity = item.Muted ? 0.25 : 1;
            glyph.Text = "";
            if (item.Muted) glyph.Text = "\uE74F";
            Panel.SetZIndex(glyph, 1);
        }
        else if (item.Device != null) glyph.Text = Speaker(item);
        else glyph.Text = item.Muted ? "\uE74F" : "\uE7F5";
    }

    static string Speaker(VolumeItem v)
    {
        if (v.Muted || v.Volume <= 0) return "\uE74F";
        return v.Volume < 0.34 ? "\uE993" : v.Volume < 0.67 ? "\uE994" : "\uE995";
    }

    static ImageSource IconOf(string path)
    {
        ImageSource src;
        if (icons.TryGetValue(path, out src)) return src;
        try
        {
            using (var ico = System.Drawing.Icon.ExtractAssociatedIcon(path))
            {
                src = Imaging.CreateBitmapSourceFromHIcon(ico.Handle, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                src.Freeze();
            }
        }
        catch (Exception ex) { Player.Log(ex); }
        return icons[path] = src;
    }
}

// Painel que abre com um clique e fecha ao clicar fora, com Esc ou com outro clique no mesmo lugar.
abstract class Flyout : CardWindow
{
    readonly DispatcherTimer timer = new DispatcherTimer();
    bool ready;
    DateTime closedAt;
    public event Action Moved = delegate { };

    protected Flyout(string title, double width, double refreshSeconds) : base(title)
    {
        Width = width + 2 * Pad;
        SizeToContent = SizeToContent.Height;
        SourceInitialized += (s, e) => AddExStyle(0x80L);
        Deactivated += (s, e) => Close2();
        PreviewKeyDown += (s, e) => { if (e.Key == Key.Escape) Close2(); };
        // O cartão cresce para cima quando entram itens.
        SizeChanged += (s, e) => Position();
        timer.Interval = TimeSpan.FromSeconds(refreshSeconds);
        timer.Tick += (s, e) => Fill();
    }

    protected abstract void Build();
    protected abstract void Fill();
    protected abstract Point Place();

    public void Open()
    {
        Paint();
        Build();
        // Desenha primeiro fora da tela e transparente: senão pisca a imagem da vez anterior.
        ready = false;
        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Left = -5000;
        Show();
        Activate();
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() =>
        {
            if (!IsVisible) return;
            ready = true;
            Position();
            AnimateIn();
            timer.Start();
        }));
    }

    // Aberto agora, ou fechado neste instante pelo próprio clique no botão.
    public bool OpenOrJustClosed { get { return IsVisible || (DateTime.UtcNow - closedAt).TotalMilliseconds < 250; } }

    // Borda de cima do cartão; com ele fechado, a da barra de tarefas.
    public double CardTop { get { return IsVisible && ready ? Top + Pad : SystemParameters.WorkArea.Bottom; } }

    public void Close2()
    {
        timer.Stop();
        if (!IsVisible) return;
        closedAt = DateTime.UtcNow;
        ready = false;
        Hide();
        Moved();
    }

    void Position()
    {
        if (!ready) return;
        Point p = Place();
        Left = p.X;
        Top = p.Y;
        Moved();
    }

    // Linha clicável no rodapé.
    protected Border Foot(string text, string uri)
    {
        var foot = new Border { Child = Theme.Label(Lang.T(text), 12, Theme.Text), Padding = new Thickness(14, 9, 14, 10), Background = Brushes.Transparent, CornerRadius = new CornerRadius(0, 0, 7, 7), Cursor = Cursors.Hand };
        foot.MouseEnter += (s, e) => foot.Background = Theme.Hover;
        foot.MouseLeave += (s, e) => foot.Background = Brushes.Transparent;
        foot.MouseLeftButtonUp += (s, e) => { Close2(); Player.Open(uri); };
        return foot;
    }
}

class MixerWindow : Flyout
{
    readonly Dictionary<string, VolumeRow> rows = new Dictionary<string, VolumeRow>();
    StackPanel top, apps;
    string layout;

    public MixerWindow() : base("Mixer de volume", 360, 0.5) { }

    protected override Point Place()
    {
        Rect w = SystemParameters.WorkArea;
        // Mesma margem de 12 px dos painéis do Windows.
        return new Point(w.Right - 12 - ActualWidth + Pad, w.Bottom - ActualHeight - 12 + Pad);
    }

    protected override void Build()
    {
        rows.Clear();
        layout = null;
        top = new StackPanel();
        apps = new StackPanel();
        var body = new StackPanel { Margin = new Thickness(14, 10, 14, 8) };
        body.Children.Add(top);
        body.Children.Add(new Border { Height = 1, Background = Theme.Edge, Margin = new Thickness(-14, 6, -14, 6) });
        body.Children.Add(new ScrollViewer
        {
            Content = apps, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false,
            MaxHeight = Math.Max(150, SystemParameters.WorkArea.Height * 0.6)
        });

        var all = new StackPanel();
        all.Children.Add(body);
        all.Children.Add(new Border { Height = 1, Background = Theme.Edge });
        all.Children.Add(Foot("Mais configurações de som", "ms-settings:sound"));
        CardBorder.Child = all;
        Fill();
    }

    protected override void Fill()
    {
        try
        {
            var master = Audio.Master(true);
            var list = master == null ? new List<VolumeItem>() : Audio.Apps();
            string now = string.Join("|", list.Select(x => x.Key)) + (master == null ? "" : "*");
            if (now != layout)
            {
                layout = now;
                top.Children.Clear();
                apps.Children.Clear();
                if (master == null) { rows.Clear(); top.Children.Add(Theme.Label(Lang.T("Nenhuma saída de som encontrada"), 13, Theme.Text)); }
                else top.Children.Add(Row(master));
                foreach (var x in list) apps.Children.Add(Row(x));
                if (master != null && list.Count == 0) apps.Children.Add(Theme.Label(Lang.T("Nenhum app usando o som"), 12, Theme.Sub));
            }
            if (master != null) Row(master).Update(master);
            foreach (var x in list) Row(x).Update(x);
        }
        catch (Exception ex) { Player.Log(ex); }
    }

    VolumeRow Row(VolumeItem x)
    {
        VolumeRow r;
        if (!rows.TryGetValue(x.Key, out r)) rows[x.Key] = r = new VolumeRow(x);
        return r;
    }
}

// Tampa invisível sobre o botão de som da barra: recebe o clique no lugar do Windows.
class SoundButton : Window
{
    [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, uint flags, IntPtr extra);

    readonly Border glow = new Border { CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 4, 0, 4), Background = new SolidColorBrush(Color.FromArgb(1, 128, 128, 128)) };
    readonly ToolTip tip = new ToolTip();
    public IntPtr Handle;
    bool wasOpen;

    public SoundButton(IntPtr taskbar, MixerWindow mixer)
    {
        Title = "Botão de som";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        ShowActivated = false;
        Topmost = true;
        Left = -5000; Top = 0; Width = 24; Height = 48;
        Content = glow;
        glow.Visibility = Visibility.Collapsed;

        SourceInitialized += (s, e) =>
        {
            Handle = new WindowInteropHelper(this).Handle;
            Native.SetLong(Handle, -20, new IntPtr(Native.GetLong(Handle, -20).ToInt64() | 0x08000000L | 0x80L));
            Native.SetLong(Handle, -8, taskbar);
            // Sem isto o WPF descarta o apertar do mouse quando o mixer está aberto, e o segundo clique reabria.
            HwndSource.FromHwnd(Handle).AddHook((IntPtr h, int msg, IntPtr w, IntPtr l, ref bool handled) =>
            {
                if (msg == 0x21) { handled = true; return new IntPtr(3); } // WM_MOUSEACTIVATE -> MA_NOACTIVATE
                if (msg == 0x201) wasOpen = mixer.OpenOrJustClosed; // WM_LBUTTONDOWN
                return IntPtr.Zero;
            });
        };
        MouseEnter += (s, e) => { Theme.Load(); glow.Background = Theme.Hover; };
        MouseLeave += (s, e) => glow.Background = new SolidColorBrush(Color.FromArgb(1, 128, 128, 128));
        MouseLeftButtonUp += (s, e) =>
        {
            tip.IsOpen = false;
            if (wasOpen) mixer.Close2(); else mixer.Open();
        };
        MouseWheel += (s, e) =>
        {
            try { var m = Audio.Master(false); if (m != null) m.SetVolume(m.Volume + Math.Sign(e.Delta) * 0.02f); ShowLevel(); }
            catch (Exception ex) { Player.Log(ex); }
        };
        ToolTipOpening += (s, e) => ShowLevel();
        ToolTip = tip;
        ToolTipService.SetPlacement(this, System.Windows.Controls.Primitives.PlacementMode.Top);

        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        AutomationProperties.SetName(this, Lang.T("Mixer de volume"));
        var menu = new ContextMenu();
        Add(menu, "Configurações rápidas", () => { Key2(0x5B, 0); Key2(0x41, 0); Key2(0x41, 2); Key2(0x5B, 2); }); // Win+A
        Add(menu, "Mixer do Windows", () => Player.Open("ms-settings:apps-volume"));
        Add(menu, "Configurações de som", () => Player.Open("ms-settings:sound"));
        menu.Opened += (s, e) => Theme.Load();
        ClickAway.Watch(menu);
        ContextMenu = menu;
    }

    static void Key2(byte k, uint flags) { keybd_event(k, 0, flags, IntPtr.Zero); }

    static void Add(ContextMenu menu, string text, Action act)
    {
        var i = new MenuItem { Header = Lang.T(text) };
        i.Click += (s, e) => act();
        menu.Items.Add(i);
    }

    void ShowLevel()
    {
        try { var m = Audio.Master(true); tip.Content = m == null ? Lang.T("Sem saída de som") : m.Name + ": " + (m.Muted ? Lang.T("mudo") : Math.Round(m.Volume * 100) + "%"); }
        catch (Exception ex) { Player.Log(ex); }
    }

    public void SetShown(bool on) { glow.Visibility = on ? Visibility.Visible : Visibility.Collapsed; }
}
