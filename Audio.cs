// Volume geral e por aplicativo (Windows Core Audio).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumerator { }

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    void EnumAudioEndpoints(int flow, int mask, out IntPtr devices);
    [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    void Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
    void OpenPropertyStore(int access, out IPropertyStore store);
}

[StructLayout(LayoutKind.Sequential)]
struct PropertyKey { public Guid Id; public int Pid; }

[StructLayout(LayoutKind.Sequential)]
struct PropVariant { public ushort Type, R1, R2, R3; public IntPtr P1, P2; }

[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore
{
    void GetCount(out int count);
    void GetAt(int i, out PropertyKey key);
    void GetValue(ref PropertyKey key, out PropVariant value);
}

[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    void RegisterControlChangeNotify(IntPtr n);
    void UnregisterControlChangeNotify(IntPtr n);
    void GetChannelCount(out int n);
    void SetMasterVolumeLevel(float db, ref Guid ctx);
    void SetMasterVolumeLevelScalar(float v, ref Guid ctx);
    void GetMasterVolumeLevel(out float db);
    void GetMasterVolumeLevelScalar(out float v);
    void SetChannelVolumeLevel(int ch, float db, ref Guid ctx);
    void SetChannelVolumeLevelScalar(int ch, float v, ref Guid ctx);
    void GetChannelVolumeLevel(int ch, out float db);
    void GetChannelVolumeLevelScalar(int ch, out float v);
    void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
    void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}

[ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionManager2
{
    void GetAudioSessionControl(IntPtr id, int flags, out IntPtr control);
    void GetSimpleAudioVolume(IntPtr id, int flags, out IntPtr volume);
    void GetSessionEnumerator(out IAudioSessionEnumerator e);
}

[ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionEnumerator
{
    void GetCount(out int n);
    void GetSession(int i, out IAudioSessionControl2 s);
}

[ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioSessionControl2
{
    void GetState(out int state);
    void GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string name);
    void SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, ref Guid ctx);
    void GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string path);
    void SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, ref Guid ctx);
    void GetGroupingParam(out Guid g);
    void SetGroupingParam(ref Guid g, ref Guid ctx);
    void RegisterAudioSessionNotification(IntPtr n);
    void UnregisterAudioSessionNotification(IntPtr n);
    void GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
    void GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
    [PreserveSig] int GetProcessId(out uint pid);
    [PreserveSig] int IsSystemSoundsSession();
}

[ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ISimpleAudioVolume
{
    void SetMasterVolume(float v, ref Guid ctx);
    void GetMasterVolume(out float v);
    void SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
    void GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}

// Um controle de volume: o dispositivo ou um app (que pode ter várias sessões).
class VolumeItem
{
    public string Key, Name, ExePath;
    public float Volume;
    public bool Muted;
    public IAudioEndpointVolume Device;
    public readonly List<ISimpleAudioVolume> Sessions = new List<ISimpleAudioVolume>();

    public void SetVolume(float v)
    {
        v = Math.Max(0, Math.Min(1, v));
        Guid none = Guid.Empty;
        if (Device != null) Device.SetMasterVolumeLevelScalar(v, ref none);
        foreach (var s in Sessions) s.SetMasterVolume(v, ref none);
        Volume = v;
        if (Muted && v > 0) SetMute(false);
    }

    public void SetMute(bool m)
    {
        Guid none = Guid.Empty;
        if (Device != null) Device.SetMute(m, ref none);
        foreach (var s in Sessions) s.SetMute(m, ref none);
        Muted = m;
    }
}

static class Audio
{
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropVariant v);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder s, ref int size);

    static readonly Dictionary<string, string> names = new Dictionary<string, string>();

    // Programas que não aparecem no mixer: um .exe por linha em "ocultos-no-mixer.txt", ao lado do programa.
    static readonly HashSet<string> hidden = LoadHidden();

    static HashSet<string> LoadHidden()
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            string f = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ocultos-no-mixer.txt");
            if (File.Exists(f)) set.UnionWith(File.ReadAllLines(f).Select(x => x.Trim()));
        }
        catch (Exception ex) { Player.Log(ex); }
        return set;
    }

    static IMMDevice DefaultDevice()
    {
        IMMDevice d;
        return ((IMMDeviceEnumerator)new MMDeviceEnumerator()).GetDefaultAudioEndpoint(0, 1, out d) == 0 ? d : null;
    }

    static T Activate<T>(IMMDevice d)
    {
        Guid iid = typeof(T).GUID;
        object o;
        d.Activate(ref iid, 23, IntPtr.Zero, out o);
        return (T)o;
    }

    // Nulo quando não há saída de som.
    public static VolumeItem Master(bool withName)
    {
        var d = DefaultDevice();
        if (d == null) return null;
        var item = new VolumeItem { Key = "*", Device = Activate<IAudioEndpointVolume>(d), Name = "Volume" };
        item.Device.GetMasterVolumeLevelScalar(out item.Volume);
        item.Device.GetMute(out item.Muted);
        if (withName)
        {
            IPropertyStore store;
            d.OpenPropertyStore(0, out store);
            var key = new PropertyKey { Id = new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), Pid = 14 };
            PropVariant v;
            store.GetValue(ref key, out v);
            if (v.Type == 31) item.Name = Marshal.PtrToStringUni(v.P1);
            PropVariantClear(ref v);
        }
        return item;
    }

    public static List<VolumeItem> Apps()
    {
        var map = new Dictionary<string, VolumeItem>(StringComparer.OrdinalIgnoreCase);
        var d = DefaultDevice();
        if (d == null) return new List<VolumeItem>();
        IAudioSessionEnumerator list;
        Activate<IAudioSessionManager2>(d).GetSessionEnumerator(out list);
        int n;
        list.GetCount(out n);
        for (int i = 0; i < n; i++)
        {
            try
            {
                IAudioSessionControl2 s;
                list.GetSession(i, out s);
                int state;
                s.GetState(out state);
                if (state == 2) continue; // app já fechado
                bool system = s.IsSystemSoundsSession() == 0;
                uint pid;
                s.GetProcessId(out pid);
                string path = system ? null : PathOf(pid);
                if (!system && (path == null || hidden.Contains(Path.GetFileName(path)))) continue;

                string key = system ? "sistema" : path;
                VolumeItem item;
                if (!map.TryGetValue(key, out item))
                {
                    item = new VolumeItem { Key = key, ExePath = path, Name = system ? Lang.T("Sons do sistema") : NameOf(path) };
                    map[key] = item;
                }
                var vol = (ISimpleAudioVolume)s;
                float v; bool m;
                vol.GetMasterVolume(out v);
                vol.GetMute(out m);
                // Várias sessões do mesmo app: mostra a mais alta, e mudo só se todas estiverem.
                item.Muted = item.Sessions.Count == 0 ? m : item.Muted && m;
                item.Volume = Math.Max(item.Volume, v);
                item.Sessions.Add(vol);
            }
            catch (COMException) { } // sessão encerrou no meio da leitura
        }
        return map.Values.OrderBy(x => x.ExePath == null).ThenBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    static string PathOf(uint pid)
    {
        IntPtr h = OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero) return null;
        var sb = new StringBuilder(1024);
        int size = sb.Capacity;
        bool ok = QueryFullProcessImageName(h, 0, sb, ref size);
        CloseHandle(h);
        return ok ? sb.ToString() : null;
    }

    static string NameOf(string path)
    {
        string name;
        if (names.TryGetValue(path, out name)) return name;
        try
        {
            var info = FileVersionInfo.GetVersionInfo(path);
            name = string.IsNullOrWhiteSpace(info.FileDescription) ? info.ProductName : info.FileDescription;
        }
        catch { }
        if (string.IsNullOrWhiteSpace(name)) name = Path.GetFileNameWithoutExtension(path);
        return names[path] = name.Trim();
    }
}
