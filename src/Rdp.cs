using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace RdpSel
{
    // mstscax.dll olayları
    [ComImport, Guid("336D5562-EFA8-482E-8CB3-C5C0FC7A7DB6"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IMsTscAxEvents
    {
        [DispId(1)] void OnConnecting();
        [DispId(2)] void OnConnected();
        [DispId(3)] void OnLoginComplete();
        [DispId(4)] void OnDisconnected([In] int neden);
        [DispId(8)] void OnRequestGoFullScreen();
        [DispId(9)] void OnRequestLeaveFullScreen();
        [DispId(10)] void OnFatalError([In] int kod);
        [DispId(12)] void OnRemoteDesktopSizeChange([In] int w, [In] int h);
        [DispId(14)] void OnRequestContainerMinimize();
        [DispId(15)] bool OnConfirmClose();
        [DispId(22)] void OnLogonError([In] int kod);
    }

    [ComImport, Guid("302D8188-0052-4807-806A-362B628F9AC5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMsRdpExtendedSettings
    {
        void Koy([In, MarshalAs(UnmanagedType.BStr)] string ad, [In, MarshalAs(UnmanagedType.Struct)] ref object deger);
        [return: MarshalAs(UnmanagedType.Struct)] object Al([In, MarshalAs(UnmanagedType.BStr)] string ad);
    }

    // Pencerenin RDP bileşeninden bekledikleri
    interface IRdp
    {
        Control Kutu { get; } int Durum { get; } // 0 kapalı, 1 bağlı, 2 bağlanıyor
        void Baglan(Bilgisayar b, string kullanici, string parola, Size ekran, int kalite, int olcek);
        void Kes(); void EkranBoyu(Size s, int olcek); string Aciklama(int neden); int EkNeden { get; }
    }
    class RdpOlay
    {
        public Action Baglandi = () => { }, Girildi = () => { }, TamEkran = () => { }, Kucult = () => { }; public Action<int> Koptu = n => { }, Hata = n => { }; public Action<int, int> Boyut = (w, h) => { };
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    public class RdpDinleyici : IMsTscAxEvents
    {
        readonly RdpOlay o; internal RdpDinleyici(RdpOlay x) { o = x; }
        public void OnConnecting() { } public void OnConnected() { o.Baglandi(); } public void OnLoginComplete() { o.Girildi(); } public void OnDisconnected(int n) { o.Koptu(n); }
        public void OnRequestGoFullScreen() { o.TamEkran(); } public void OnRequestLeaveFullScreen() { o.TamEkran(); } public void OnFatalError(int k) { o.Hata(k); }
        public void OnRemoteDesktopSizeChange(int w, int h) { o.Boyut(w, h); } public void OnRequestContainerMinimize() { o.Kucult(); } public bool OnConfirmClose() { return true; } public void OnLogonError(int k) { }
    }

    // Windows'un kendi Uzak Masaüstü bileşeni
    class RdpKutu : AxHost, IRdp
    {
        readonly RdpOlay olay; ConnectionPointCookie cerez;
        public RdpKutu(RdpOlay o) : base("8b918b82-7985-4c24-89df-c33ad2bbfbcd") { olay = o; }
        public Control Kutu { get { return this; } }
        protected override void CreateSink() { try { cerez = new ConnectionPointCookie(GetOcx(), new RdpDinleyici(olay), typeof(IMsTscAxEvents)); } catch (Exception e) { Program.HataYaz(e); } }
        protected override void DetachSink() { try { if (cerez != null) cerez.Disconnect(); } catch (Exception) { } cerez = null; }
        public bool OlayVar { get { return cerez != null; } }
        static object Al(object n, string ad) { return n.GetType().InvokeMember(ad, BindingFlags.GetProperty, null, n, null); }
        static void Koy(object n, string ad, object v) { n.GetType().InvokeMember(ad, BindingFlags.SetProperty, null, n, new[] { v }); }
        static void Dene(object n, string ad, object v) { try { Koy(n, ad, v); } catch (Exception e) { Program.HataYaz(ad + ": " + (e.InnerException ?? e).Message); } } // eski Windows'ta olmayan ayar bağlantıyı engellemesin
        static object Cagir(object n, string ad, params object[] p) { return n.GetType().InvokeMember(ad, BindingFlags.InvokeMethod, null, n, p); }
        public int Durum { get { try { return Convert.ToInt32(Al(GetOcx(), "Connected")); } catch (Exception) { return 0; } } }
        public int EkNeden { get { try { return Convert.ToInt32(Al(GetOcx(), "ExtendedDisconnectReason")); } catch (Exception) { return 0; } } }
        public string Aciklama(int n) { try { return (Convert.ToString(Cagir(GetOcx(), "GetErrorDescription", (uint)n, (uint)EkNeden)) ?? "").Trim(); } catch (Exception) { return ""; } }
        public void Baglan(Bilgisayar b, string kul, string parola, Size ek, int kalite, int olcek)
        {
            var o = GetOcx(); Koy(o, "Server", b.Sunucu); string alan = ""; int i = kul.IndexOf('\\'); if (i > 0) { alan = kul.Substring(0, i); kul = kul.Substring(i + 1); }
            Koy(o, "UserName", kul); Dene(o, "Domain", alan); Koy(o, "DesktopWidth", ek.Width); Koy(o, "DesktopHeight", ek.Height); Dene(o, "ColorDepth", kalite == 0 ? 16 : 32);
            var a = Al(o, "AdvancedSettings9"); Koy(a, "RDPPort", b.Kapi); Koy(a, "ClearTextPassword", parola); Koy(a, "SmartSizing", true); Koy(a, "EnableCredSspSupport", true);
            Koy(a, "AuthenticationLevel", 2u); // karşının kimliği doğrulanamazsa Windows bir kere sorar
            Dene(a, "RedirectClipboard", b.Var(Bag.Pano)); Dene(a, "RedirectDrives", b.Var(Bag.Disk)); Dene(a, "RedirectPrinters", b.Var(Bag.Yazici)); Dene(a, "AudioRedirectionMode", b.Var(Bag.Ses) ? 0 : 2); Dene(a, "AudioCaptureRedirectionMode", b.Var(Bag.Mikrofon));
            Dene(a, "RedirectDevices", b.Var(Bag.Aygit)); Dene(a, "RedirectSmartCards", b.Var(Bag.Kart)); Dene(a, "RedirectPorts", b.Var(Bag.Kapi));
            Dene(a, "DisplayConnectionBar", false); Dene(a, "ContainerHandledFullScreen", 1); Dene(a, "GrabFocusOnConnect", true); Dene(a, "EnableAutoReconnect", true); Dene(a, "MaxReconnectAttempts", 20); Dene(a, "keepAliveInterval", 10000);
            Dene(a, "BandwidthDetection", kalite == 1); Dene(a, "NetworkConnectionType", kalite == 0 ? 1u : kalite == 1 ? 7u : 6u); Dene(a, "PerformanceFlags", kalite == 0 ? 0x2F : 0x180); // hızlı: duvar kağıdı, tema ve animasyon yok
            try { Dene(Al(o, "SecuredSettings3"), "KeyboardHookMode", 1); } catch (Exception e) { Program.HataYaz(e); }
            try { var x = (IMsRdpExtendedSettings)o; object v = (uint)olcek; x.Koy("DesktopScaleFactor", ref v); v = (uint)100; x.Koy("DeviceScaleFactor", ref v); } catch (Exception e) { Program.HataYaz("Ölçek: " + e.Message); }
            Cagir(o, "Connect");
        }
        public void Kes() { try { if (Durum != 0) Cagir(GetOcx(), "Disconnect"); } catch (Exception) { } }
        public void EkranBoyu(Size s, int olcek) { try { Cagir(GetOcx(), "UpdateSessionDisplaySettings", (uint)s.Width, (uint)s.Height, (uint)s.Width, (uint)s.Height, 0u, (uint)olcek, 100u); } catch (Exception e) { Program.HataYaz("Ekran boyu: " + (e.InnerException ?? e).Message); } } // karşı desteklemiyorsa görüntü ölçeklenir
    }

    static class Tuslar
    {
        [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte sc, uint f, UIntPtr x);
        static void Bas(byte vk, byte sc, bool uzat, bool birak) { keybd_event(vk, sc, (uint)((uzat ? 1 : 0) | (birak ? 2 : 0)), UIntPtr.Zero); }
        public static void CtrlAltDel() { if (!Wv.Windows) { Console.WriteLine("CAD"); return; } Bas(0x11, 0x1D, false, false); Bas(0x12, 0x38, false, false); Bas(0x23, 0x4F, true, false); Bas(0x23, 0x4F, true, true); Bas(0x12, 0x38, false, true); Bas(0x11, 0x1D, false, true); } // RDP'de Ctrl+Alt+End = karşıda Ctrl+Alt+Del
        public static void Yapistir() { if (!Wv.Windows) { Console.WriteLine("CTRLV"); return; } Bas(0x11, 0x1D, false, false); Bas(0x56, 0x2F, false, false); Bas(0x56, 0x2F, false, true); Bas(0x11, 0x1D, false, true); }
    }
}
