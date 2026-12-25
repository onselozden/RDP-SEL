using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RdpSel
{
    static class Bag
    {
        public const int Pano = 0, Disk = 1, Yazici = 2, Ses = 3, Mikrofon = 4, Aygit = 5, Kart = 6, Kapi = 7; public const int Varsayilan = 1 | 4 | 8; // pano, yazıcı, ses
        public static readonly string[] Ad = { "Pano ve dosya", "Diskler", "Yazıcılar", "Ses", "Mikrofon", "USB / aygıtlar", "Akıllı kart", "Seri port (COM)" };
    }
    class Bilgisayar
    {
        public string Ad = "", Adres = "", Kullanici = "", Parola = ""; public bool Favori; public DateTime Son; public int Baglar = Bag.Varsayilan, EkranW, EkranH; public volatile int Acik = -1; // -1 bakılmadı, 0 kapalı, 1 açık
        public bool Var(int b) { return (Baglar >> b & 1) != 0; } public bool[] Dizi() { var d = new bool[Bag.Ad.Length]; for (int i = 0; i < d.Length; i++) d[i] = Var(i); return d; }
        public string Baslik { get { return Ad != "" ? Ad : Adres; } }
        public string Sunucu { get { int i = Adres.LastIndexOf(':'); return i > 0 && Adres.IndexOf(':') == i ? Adres.Substring(0, i) : Adres; } }
        public int Kapi { get { int i = Adres.LastIndexOf(':'), p; return i > 0 && Adres.IndexOf(':') == i && int.TryParse(Adres.Substring(i + 1), out p) && p > 0 && p < 65536 ? p : 3389; } }
    }
    static class Gizle
    {
        public static string Kapa(string s) { return s == "" ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(s), null, DataProtectionScope.CurrentUser)); }
        public static string Ac(string s) { try { return s == "" ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(s), null, DataProtectionScope.CurrentUser)); } catch { return ""; } }
    }
    static class Liste
    {
        public static readonly List<Bilgisayar> L = new List<Bilgisayar>(); public static Action Degisti = () => { }; static bool okundu = true; static string Yol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RDP-SEL", "liste.txt"); } }
        public static void Yukle()
        {
            if (!File.Exists(Yol)) return; string[] l; try { l = File.ReadAllLines(Yol, Encoding.UTF8); } catch (Exception e) { okundu = false; Program.HataYaz(e); Mesaj.Hata("Liste okunamadı, üstüne yazılmayacak: " + e.Message); return; }
            foreach (var s in l) { var p = s.Split('\t'); if (p.Length < 9) continue; var b = new Bilgisayar { Ad = p[0], Adres = p[1], Kullanici = p[2], Parola = Gizle.Ac(p[3]), Favori = p[4] == "1" }; long t; if (long.TryParse(p[5], out t) && t > 0 && t < DateTime.MaxValue.Ticks) b.Son = new DateTime(t, DateTimeKind.Utc); int i; if (int.TryParse(p[6], out i)) b.Baglar = i; if (int.TryParse(p[7], out i)) b.EkranW = i; if (int.TryParse(p[8], out i)) b.EkranH = i; L.Add(b); }
        }
        static string T(string s) { return s.Replace("\t", " ").Replace("\r", " ").Replace("\n", " "); }
        static void Diske()
        {
            if (!okundu) return; try { Directory.CreateDirectory(Path.GetDirectoryName(Yol)); var l = new List<string>(); foreach (var k in L) l.Add(string.Join("\t", new[] { T(k.Ad), T(k.Adres), T(k.Kullanici), Gizle.Kapa(k.Parola), k.Favori ? "1" : "0", k.Son.Ticks.ToString(), k.Baglar.ToString(), k.EkranW.ToString(), k.EkranH.ToString() })); File.WriteAllLines(Yol + ".yeni", l.ToArray(), Encoding.UTF8); if (File.Exists(Yol)) File.Replace(Yol + ".yeni", Yol, null); else File.Move(Yol + ".yeni", Yol); }
            catch (Exception e) { Program.HataYaz(e); Mesaj.Hata("Liste kaydedilemedi: " + e.Message); }
        }
        public static void Kaydet(Bilgisayar k) { if (!L.Contains(k)) return; Diske(); Degisti(); } // listeye alınmadan bağlanılan kaydedilmez
        public static void Ekle(Bilgisayar k) { L.Add(k); Kaydet(k); }
        public static void Sil(Bilgisayar k) { L.Remove(k); Diske(); Degisti(); }
    }
    static class Yokla
    {
        public static bool Acik(string h, int port, int ms) { try { using (var c = new TcpClient()) { var a = c.BeginConnect(h, port, null, null); if (!a.AsyncWaitHandle.WaitOne(ms)) return false; c.EndConnect(a); return true; } } catch (Exception) { return false; } }
        static uint S(IPAddress a) { var b = a.GetAddressBytes(); return (uint)(b[0] << 24 | b[1] << 16 | b[2] << 8 | b[3]); }
        public static string Buag()
        {
            try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback && n.GetIPProperties().GatewayAddresses.Count > 0) foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) { var b = a.Address.GetAddressBytes(); return b[0] + "." + b[1] + "." + b[2] + ".0/24"; } } catch (Exception) { } return "";
        }
        public static List<IPAddress> Coz(string s)
        {   // 192.168.1.0/24, 192.168.1.0 veya 192.168.1 ; en çok 1024 adres
            int on = 24; var p = s.Trim().Split('/'); if (p.Length > 2 || (p.Length == 2 && (!int.TryParse(p[1], out on) || on < 22 || on > 32))) return null; var a = p[0].TrimEnd('.', '*', 'x'); if (a.Split('.').Length < 3) return null; while (a.Split('.').Length < 4) a += ".0"; IPAddress ip; if (!IPAddress.TryParse(a, out ip) || ip.AddressFamily != AddressFamily.InterNetwork) return null;
            uint m = 0xFFFFFFFFu << (32 - on), ag = S(ip) & m, son = ag | ~m; var l = new List<IPAddress>(); for (uint i = ag; ; i++) { if (on >= 31 || (i != ag && i != son)) l.Add(new IPAddress(new[] { (byte)(i >> 24), (byte)(i >> 16), (byte)(i >> 8), (byte)i })); if (i == son) break; } return l;
        }
    }

    class PcListe : ListBox
    {
        public PcListe() { DrawMode = DrawMode.OwnerDrawFixed; BorderStyle = BorderStyle.None; ItemHeight = Ui.O(66); IntegralHeight = false; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }
        static void Yildiz(Graphics g, float cx, float cy, float r, Color c)
        {
            var p = new PointF[10]; for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5; float q = i % 2 == 0 ? r : r * 0.45f; p[i] = new PointF(cx + (float)Math.Cos(a) * q, cy + (float)Math.Sin(a) * q); }
            using (var k = new Pen(c, 1.6f * Ui.S) { LineJoin = LineJoin.Round }) { using (var f = new SolidBrush(c)) g.FillPolygon(f, p); g.DrawPolygon(k, p); }
        }
        protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var t = Tema.Simdi; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            if (Items.Count == 0) { TextRenderer.DrawText(g, Liste.L.Count == 0 ? "Liste boş.\n\"Bilgisayar ekle\" ile başla." : "Bulunamadı.\nEnter ile bu adrese bağlanabilirsin.", Font, ClientRectangle, t.Soluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }
            for (int i = Math.Max(0, TopIndex); i < Items.Count; i++)
            {
                var r = GetItemRectangle(i); if (r.Top > Height) break; if (!e.ClipRectangle.IntersectsWith(r)) continue; var k = (Bilgisayar)Items[i]; bool sec = SelectedIndex == i; r = new Rectangle(r.X + 1, r.Y + 1, r.Width - Ui.O(4), r.Height - Ui.O(8));
                using (var p = Ui.Yuvarlak(r, 11 * Ui.S)) { using (var f = new SolidBrush(t.Kart)) g.FillPath(f, p); using (var kl = new Pen(sec ? t.Vurgu : t.Kenar, sec ? 2 : 1)) g.DrawPath(kl, p); }
                int d = Ui.O(11); using (var f = new SolidBrush(k.Acik == 1 ? t.Basari : Color.FromArgb(140, 146, 156))) g.FillEllipse(f, r.X + Ui.O(16), r.Y + (r.Height - d) / 2, d, d);
                if (k.Favori) { Yildiz(g, r.Right - Ui.O(23), r.Y + r.Height / 2f + Ui.O(1), 8.5f * Ui.S, Color.FromArgb(255, 178, 0)); r.Width -= Ui.O(30); } // yalnızca işaret, tıklanmaz
                int x = r.X + Ui.O(42), sag = Ui.O(170); var fl = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter; string du = k.Acik == 1 ? "Açık" : k.Acik == 0 ? "Kapalı" : "...";
                using (var b = new Font("Segoe UI", 11f, FontStyle.Bold)) TextRenderer.DrawText(g, k.Baslik, b, new Rectangle(x, r.Y + Ui.O(6), r.Right - sag - x, Ui.O(24)), t.Yazi, fl); TextRenderer.DrawText(g, k.Kullanici != "" ? "Kullanıcı: " + k.Kullanici : "Kullanıcı bağlanırken sorulur", Font, new Rectangle(x, r.Y + Ui.O(30), r.Right - sag - x, Ui.O(20)), t.Soluk, fl);
                TextRenderer.DrawText(g, k.Adres, Font, new Rectangle(r.Right - sag, r.Y + Ui.O(8), sag - Ui.O(14), Ui.O(20)), t.Yazi, fl | TextFormatFlags.Right); TextRenderer.DrawText(g, du, Font, new Rectangle(r.Right - sag, r.Y + Ui.O(30), sag - Ui.O(14), Ui.O(20)), k.Acik == 1 ? t.Basari : t.Soluk, fl | TextFormatFlags.Right);
            }
        }
    }

    class GirisForm : TemelForm
    {
        public readonly Kutu Kul, Par; public readonly CheckBox Hatirla;
        public GirisForm(string baslik, string aciklama, string kul) : base(baslik, 340, 252, true)
        {
            var t = Tema.Simdi; StartPosition = FormStartPosition.CenterParent; Controls.Add(Ui.Yazi(aciklama, 10, true, t.Yazi, 20, 12, 300, 28)); Kul = new Kutu(20, 48, 300, 38, false, "Kullanıcı adı (veya ALAN\\kullanıcı)"); Kul.Text = kul; Par = new Kutu(20, 96, 300, 38, true, "Parola"); Controls.Add(Kul); Controls.Add(Par);
            Hatirla = new CheckBox { Text = "Bu bilgisayar için hatırla", Checked = true, AutoSize = true, Location = new Point(Ui.O(22), Ui.O(146)), ForeColor = t.Yazi }; Controls.Add(Hatirla);
            var a = Ui.Buton("Bağlan", 220, 196, 100, 36); a.Click += (s, e) => { if (Kul.Text.Trim() == "") { Kul.Ic.Focus(); return; } if (Par.Text == "") { Par.Ic.Focus(); return; } DialogResult = DialogResult.OK; }; var b = Ui.Buton("İptal", 110, 196, 100, 36, false); b.DialogResult = DialogResult.Cancel; Controls.Add(a); Controls.Add(b); AcceptButton = a; CancelButton = b;
            Shown += (s, e) => { Activate(); (kul == "" ? Kul : Par).Ic.Focus(); };
        }
    }

    class EkleForm : TemelForm
    {
        static readonly int[,] Boylar = { { 0, 0 }, { 1920, 1080 }, { 1600, 900 }, { 1366, 768 }, { 1280, 720 } };
        public EkleForm(Bilgisayar b, bool yeni) : base(yeni ? "Bilgisayar ekle" : "Düzenle", 420, 562, true)
        {
            var t = Tema.Simdi; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; int y = 14; Func<string, string, bool, string, Kutu> K = (ad, v, p, ip) => { Controls.Add(Ui.Yazi(ad, 9.5f, false, t.Soluk, 20, y, 110, 36)); var k = new Kutu(130, y, 270, 36, p, ip); k.Text = v; Controls.Add(k); y += 44; return k; };
            var adr = K("Adres", b.Adres, false, "IP veya PC adı (istersen :port)"); var isim = K("Görünen ad", b.Ad, false, "Örnek: Muhasebe"); var kul = K("Kullanıcı", b.Kullanici, false, "Boşsa bağlanırken sorar"); var par = K("Parola", b.Parola, true, "Boşsa bağlanırken sorar");
            Controls.Add(Ui.Yazi("Ekran", 9.5f, false, t.Soluk, 20, y, 110, 36)); int bo = 0; for (int i = 0; i < Boylar.GetLength(0); i++) if (Boylar[i, 0] == b.EkranW && Boylar[i, 1] == b.EkranH) bo = i; Func<int, string> BA = i => i == 0 ? "Otomatik" : Boylar[i, 0] + " x " + Boylar[i, 1]; var eb = Ui.Buton(BA(bo) + "  ▾", 130, y, 270, 36, false); Controls.Add(eb);
            eb.Click += (s, e) => { var m = new ContextMenuStrip(); for (int i = 0; i < Boylar.GetLength(0); i++) { int v = i; m.Items.Add(new ToolStripMenuItem(BA(i), null, (o, q) => { bo = v; eb.Text = BA(v) + "  ▾"; }) { Checked = v == bo }); } MenuRenk.Boya(m); m.Show(eb, 0, eb.Height); };
            y += 50; Controls.Add(Ui.Yazi("Bağlantılar", 10.5f, true, t.Yazi, 20, y, 300, 26)); y += 30; var kart = new KartPanel(20, y, 380, 176); Controls.Add(kart); var an = new Anahtar[Bag.Ad.Length];
            for (int i = 0; i < an.Length; i++) { int sx = i % 2 * 190, sy = 8 + i / 2 * 41; kart.Controls.Add(Ui.Yazi(Bag.Ad[i], 9.5f, false, t.Yazi, sx + 14, sy, 122, 38)); an[i] = new Anahtar { Location = new Point(Ui.O(sx + 138), Ui.O(sy + 8)), Acik = b.Var(i) }; kart.Controls.Add(an[i]); }
            y += 192; var a = Ui.Buton(yeni ? "Ekle" : "Kaydet", 300, y, 100, 36); var c = Ui.Buton("İptal", 190, y, 100, 36, false); c.DialogResult = DialogResult.Cancel; Controls.Add(a); Controls.Add(c); AcceptButton = a; CancelButton = c; ClientSize = new Size(ClientSize.Width, Ui.O(y + 52));
            a.Click += (s, e) => { var q = adr.Text.Trim(); if (q == "" || q.IndexOf(' ') >= 0) { adr.Ic.Focus(); Mesaj.Hata("Adres yaz: IP veya bilgisayar adı."); return; } b.Adres = q; b.Ad = isim.Text.Trim(); b.Kullanici = kul.Text.Trim(); b.Parola = par.Text; b.EkranW = Boylar[bo, 0]; b.EkranH = Boylar[bo, 1]; b.Baglar = 0; for (int i = 0; i < an.Length; i++) if (an[i].Acik) b.Baglar |= 1 << i; DialogResult = DialogResult.OK; };
            Shown += (s, e) => { Activate(); adr.Ic.Focus(); };
        }
    }

    // Ağda Uzak Masaüstü açık olanları bulur
    class AramaForm : TemelForm
    {
        volatile bool bitti; int tur; readonly Kutu ag; readonly CheckedListBox l; readonly Label dur; readonly YuvarlakButon ara; public readonly List<Bilgisayar> Secilen = new List<Bilgisayar>(); readonly List<Bilgisayar> bulunan = new List<Bilgisayar>();
        public AramaForm() : base("Ağda ara", 420, 420, true)
        {
            var t = Tema.Simdi; StartPosition = FormStartPosition.CenterParent; ShowInTaskbar = false; ag = new Kutu(20, 16, 270, 38, false, "Örnek: 192.168.1.0/24"); ag.Text = Ayar.Oku("Ag", Yokla.Buag()); Controls.Add(ag); ara = Ui.Buton("Ara", 300, 16, 100, 38); ara.Click += (s, e) => Ara(); Controls.Add(ara); dur = Ui.Yazi("", 9.5f, false, t.Soluk, 20, 58, 380, 24); Controls.Add(dur);
            var kart = new KartPanel(20, 86, 380, 270); l = new CheckedListBox { BorderStyle = BorderStyle.None, CheckOnClick = true, IntegralHeight = false, BackColor = t.Kart, ForeColor = t.Yazi, Font = new Font("Segoe UI", 10f), Bounds = new Rectangle(Ui.O(12), Ui.O(10), Ui.O(356), Ui.O(250)) }; kart.Controls.Add(l); Controls.Add(kart);
            var a = Ui.Buton("Seçilenleri ekle", 260, 370, 140, 36); a.Click += (s, e) => { foreach (int i in l.CheckedIndices) Secilen.Add(bulunan[i]); DialogResult = DialogResult.OK; }; var b = Ui.Buton("İptal", 150, 370, 100, 36, false); b.DialogResult = DialogResult.Cancel; Controls.Add(a); Controls.Add(b); CancelButton = b; AcceptButton = ara; FormClosed += (s, e) => bitti = true; Shown += (s, e) => { if (ag.Text != "") Ara(); };
        }
        void Ara()
        {
            var ip = Yokla.Coz(ag.Text); if (ip == null) { Mesaj.Hata("Ağ anlaşılamadı. Örnek: 192.168.1.0/24"); return; } Ayar.Yaz("Ag", ag.Text.Trim()); int no = ++tur, sira = -1, kalan = ip.Count; l.Items.Clear(); bulunan.Clear(); dur.Text = "Aranıyor..."; var var_ = new HashSet<string>(); foreach (var k in Liste.L) var_.Add(k.Sunucu);
            Action<Action> U = a => { try { BeginInvoke((Action)(() => { if (!bitti && no == tur) a(); })); } catch (InvalidOperationException) { } };
            for (int i = 0; i < 48; i++) new Thread(() =>
            {
                for (;;)
                {
                    int n = Interlocked.Increment(ref sira); if (n >= ip.Count || bitti || no != tur) return; var h = ip[n].ToString(); if (Yokla.Acik(h, 3389, 700)) { string ad = ""; try { ad = Dns.GetHostEntry(ip[n]).HostName.Split('.')[0]; if (ad == h.Split('.')[0]) ad = ""; } catch (Exception) { } U(() => { bulunan.Add(new Bilgisayar { Adres = h, Ad = ad, Acik = 1 }); l.Items.Add(h + (ad != "" ? "   " + ad : "") + (var_.Contains(h) ? "   (listede)" : "")); }); }
                    if (Interlocked.Decrement(ref kalan) == 0) U(() => dur.Text = bulunan.Count == 0 ? "Uzak Masaüstü açık bilgisayar bulunamadı" : bulunan.Count + " bilgisayar bulundu, eklenecekleri işaretle");
                }
            }, 262144) { IsBackground = true }.Start();
        }
    }

    class AnaForm : TemelForm
    {
        PcListe liste; Kutu ara; Label say; volatile bool bitti, gizli; readonly AutoResetEvent bak = new AutoResetEvent(false); public static Func<RdpOlay, IRdp> RdpYap = o => new RdpKutu(o);
        public AnaForm() : base("RDP-SEL", 600, 600, false)
        {
            MinimumSize = new Size(Ui.O(520), Ui.O(400)); Liste.Yukle(); Kur(); Liste.Degisti = Doldur; Shown += (s, e) => new Thread(Bakici) { IsBackground = true }.Start();
        }
        // Listedekilerin açık olup olmadığına bakar
        void Bakici()
        {
            while (!bitti)
            {
                if (!gizli) { Bilgisayar[] l = null; try { Invoke((Action)(() => l = Liste.L.ToArray())); } catch (InvalidOperationException) { return; }
                    int sira = -1; var isler = new List<Thread>(); for (int i = 0; i < Math.Min(16, l.Length); i++) { var th = new Thread(() => { for (;;) { int n = Interlocked.Increment(ref sira); if (n >= l.Length || bitti) return; l[n].Acik = Yokla.Acik(l[n].Sunucu, l[n].Kapi, 1500) ? 1 : 0; } }, 262144) { IsBackground = true }; th.Start(); isler.Add(th); } foreach (var th in isler) th.Join();
                    try { BeginInvoke((Action)(() => { Say(); liste.Invalidate(); })); } catch (InvalidOperationException) { return; } }
                bak.WaitOne(30000);
            }
        }
        void Kur()
        {
            SuspendLayout(); string q0 = ara != null ? ara.Text : ""; while (Controls.Count > 0) Controls[0].Dispose(); var t = Tema.Simdi; BackColor = t.Zemin; int G = ClientSize.Width, sag = (int)(G / Ui.S); var sagUst = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(new PictureBox { Image = Logo.Al(), SizeMode = PictureBoxSizeMode.Zoom, Size = new Size(Ui.O(46), Ui.O(46)), Location = new Point(Ui.O(18), Ui.O(42)) }); Controls.Add(Ui.Yazi("RDP-SEL", 15, true, t.Yazi, 74, 40, 200, 28)); say = Ui.Yazi("", 9.5f, false, t.Soluk, 75, 67, 220, 20); Controls.Add(say);
            var ek = Ui.Buton("Bilgisayar ekle", sag - 18 - 140, 46, 140, 38); ek.Anchor = sagUst; ek.Click += (s, e) => Duzenle(null, ""); Controls.Add(ek); var ag = Ui.Buton("Ağda ara", sag - 18 - 140 - 8 - 100, 46, 100, 38, false); ag.Anchor = sagUst; ag.Click += (s, e) => AgdaAra(); Controls.Add(ag);
            ara = new Kutu(18, 102, sag - 36 - 108, 38, false, "Listede ara veya IP yaz") { Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right }; ara.Text = q0; Controls.Add(ara); var b = Ui.Buton("Bağlan", sag - 18 - 100, 102, 100, 38); b.Anchor = sagUst; b.Click += (s, e) => AraBaglan(); Controls.Add(b);
            liste = new PcListe { Location = new Point(Ui.O(18), Ui.O(154)), Size = new Size(G - Ui.O(32), ClientSize.Height - Ui.O(166)), Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right, BackColor = t.Zemin, Font = new Font("Segoe UI", 9.5f) }; Controls.Add(liste);
            ara.Ic.TextChanged += (s, e) => Doldur(); ara.Ic.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; AraBaglan(); } };
            liste.MouseDoubleClick += (s, e) => { int i = liste.IndexFromPoint(e.Location); if (e.Button == MouseButtons.Left && i >= 0 && i < liste.Items.Count) Baglan((Bilgisayar)liste.Items[i]); }; liste.KeyDown += (s, e) => { var k = liste.SelectedItem as Bilgisayar; if (k == null) return; if (e.KeyCode == Keys.Enter) Baglan(k); else if (e.KeyCode == Keys.Delete) Sil(k); };
            var m = new ContextMenuStrip(); Func<string, Action<Bilgisayar>, ToolStripItem> M = (ad, a) => m.Items.Add(ad, null, (s, e) => { var k = liste.SelectedItem as Bilgisayar; if (k != null) BeginInvoke((Action)(() => a(k))); }); M("Bağlan", Baglan); var mf = M("Favorilere ekle", k => { k.Favori = !k.Favori; Liste.Kaydet(k); }); M("Düzenle", k => Duzenle(k, "")); M("Listeden sil", Sil); m.Opening += (s, e) => { var k = liste.SelectedItem as Bilgisayar; mf.Text = k != null && k.Favori ? "Favorilerden çıkar" : "Favorilere ekle"; }; MenuRenk.Boya(m);
            liste.MouseDown += (s, e) => { if (e.Button != MouseButtons.Right) return; int i = liste.IndexFromPoint(e.Location); if (i < 0 || i >= liste.Items.Count) return; liste.SelectedIndex = i; m.Show(liste, e.Location); };
            var u = UstMenu.Yap(this, "RDP-SEL", Kur); Controls.Add(u); MainMenuStrip = u; ResumeLayout(); Doldur();
        }
        void Say() { int a = 0; foreach (var k in Liste.L) if (k.Acik == 1) a++; say.Text = Liste.L.Count + " bilgisayar, " + a + " açık"; }
        void Doldur()
        {
            var l = new List<Bilgisayar>(); var q = ara.Text.Trim(); foreach (var k in Liste.L) if (q == "" || (k.Ad + " " + k.Adres + " " + k.Kullanici).IndexOf(q, StringComparison.CurrentCultureIgnoreCase) >= 0) l.Add(k);
            l.Sort((a, b) => a.Favori != b.Favori ? (a.Favori ? -1 : 1) : string.Compare(a.Baslik, b.Baslik, StringComparison.CurrentCultureIgnoreCase)); Say(); var sec = liste.SelectedItem; int ust = liste.TopIndex; liste.BeginUpdate(); liste.Items.Clear(); foreach (var k in l) liste.Items.Add(k); if (sec != null && l.Contains((Bilgisayar)sec)) liste.SelectedItem = sec; if (ust > 0 && ust < l.Count) liste.TopIndex = ust; liste.EndUpdate(); liste.Invalidate();
        }
        void Duzenle(Bilgisayar k, string adres) { bool yeni = k == null; if (yeni) k = new Bilgisayar { Adres = adres }; using (var f = new EkleForm(k, yeni)) if (f.ShowDialog(this) != DialogResult.OK) return; k.Acik = -1; if (yeni) Liste.Ekle(k); else Liste.Kaydet(k); liste.SelectedItem = k; bak.Set(); }
        void AgdaAra() { using (var f = new AramaForm()) if (f.ShowDialog(this) == DialogResult.OK) foreach (var k in f.Secilen) if (!Liste.L.Exists(x => x.Adres == k.Adres)) Liste.Ekle(k); }
        void Sil(Bilgisayar k) { if (Mesaj.Sor(k.Baslik + " listeden silinsin mi?")) Liste.Sil(k); }
        void AraBaglan()
        {
            var q = ara.Text.Trim(); if (q == "") { if (liste.SelectedItem != null) Baglan((Bilgisayar)liste.SelectedItem); return; } var k = Liste.L.Find(x => x.Adres == q || string.Equals(x.Baslik, q, StringComparison.CurrentCultureIgnoreCase)); if (k == null && liste.Items.Count == 1) k = (Bilgisayar)liste.Items[0];
            if (k == null) { if (q.IndexOf(' ') >= 0) { Mesaj.Hata("Bilgisayar bulunamadı: " + q); return; } k = new Bilgisayar { Adres = q }; } Baglan(k);
        }
        void Baglan(Bilgisayar k)
        {
            foreach (var f in Oturumlar()) if (f.Pc == k && f.Visible) { if (f.WindowState == FormWindowState.Minimized) f.WindowState = FormWindowState.Normal; f.Activate(); f.Odak(); return; } // zaten açık olan öne gelir
            try { var o = new Oturum(k, RdpYap); o.FormClosed += (s, e) => { if (gizli && !Oturumlar().Exists(x => x != o)) Close(); }; o.Show(); } catch (Exception e) { Program.HataYaz(e); Mesaj.Hata("Uzak Masaüstü bileşeni açılamadı:\n" + (e.InnerException ?? e).Message); }
        }
        static List<Oturum> Oturumlar() { var l = new List<Oturum>(); foreach (Form f in Application.OpenForms) if (f is Oturum) l.Add((Oturum)f); return l; }
        // Bağlantı açıkken ana pencere kapatılırsa yalnızca gizlenir, bağlantılar sürer
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !gizli && Oturumlar().Count > 0) { e.Cancel = true; gizli = true; Hide(); return; }
            bitti = true; bak.Set(); foreach (var f in Oturumlar()) f.Close(); int s0 = Environment.TickCount; while (Oturumlar().Count > 0 && Environment.TickCount - s0 < 3500) { Application.DoEvents(); Thread.Sleep(20); } base.OnFormClosing(e);
        }
        public void Goster() { gizli = false; bak.Set(); Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Activate(); }
    }

    static class Program
    {
        const string Ad = "RDP-SEL", Exe = "RDP-SEL.exe", KaldirK = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\RDP-SEL"; static string Klasor { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Ad); } }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);
        [STAThread]
        static void Main(string[] a)
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) => HataYaz(e.ExceptionObject);
            try { Calis(a); } catch (Exception e) { HataYaz(e); MessageBox.Show("RDP-SEL açılamadı:\n" + e.Message + "\n\nAyrıntı: " + HataYol, Ad, MessageBoxButtons.OK, MessageBoxIcon.Error); }
        }
        static string HataYol { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Ad, "hata.txt"); } }
        public static void HataYaz(object e) { try { Directory.CreateDirectory(Path.GetDirectoryName(HataYol)); var f = new FileInfo(HataYol); if (f.Exists && f.Length > 300000) f.Delete(); File.AppendAllText(HataYol, DateTime.Now + " " + Surum.No + "\r\n" + e + "\r\n\r\n"); } catch { } if (!Wv.Windows) Console.WriteLine(e); }
        static void Calis(string[] a)
        {
            Ui.Baslat(); Application.ThreadException += (s, e) => HataYaz(e.Exception);
            var ben = Process.GetCurrentProcess().MainModule.FileName; var hedef = Path.Combine(Klasor, Exe); var lnk = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "RDP-SEL.lnk"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "RDP-SEL.lnk") };
            if (a.Length > 0 && a[0] == "--kaldir") { if (!Mesaj.Sor("RDP-SEL kaldırılsın mı?")) return; foreach (var l in lnk) try { File.Delete(l); } catch { } try { Registry.CurrentUser.DeleteSubKeyTree(KaldirK, false); } catch { } try { File.Move(ben, Path.Combine(Path.GetTempPath(), "RDP-SEL-" + DateTime.Now.Ticks + ".tmp")); Directory.Delete(Klasor, true); } catch { } Mesaj.Bilgi("Kaldırıldı."); return; }
            if (!string.Equals(ben, hedef, StringComparison.OrdinalIgnoreCase))
            {   // sessiz kurulum: kopyala, kısayol koy, kurulu olanı aç
                try
                {
                    Directory.CreateDirectory(Klasor); foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Exe))) try { if (string.Equals(p.MainModule.FileName, hedef, StringComparison.OrdinalIgnoreCase)) { p.CloseMainWindow(); if (!p.WaitForExit(3000)) p.Kill(); p.WaitForExit(2000); } } catch { }
                    File.Copy(ben, hedef, true); foreach (var l in lnk) Kisayol.Yap(l, hedef);
                    using (var k = Registry.CurrentUser.CreateSubKey(KaldirK)) { k.SetValue("DisplayName", Ad); k.SetValue("DisplayVersion", Surum.No); k.SetValue("Publisher", "Önsel Özden"); k.SetValue("DisplayIcon", hedef); k.SetValue("UninstallString", "\"" + hedef + "\" --kaldir"); k.SetValue("NoModify", 1); k.SetValue("NoRepair", 1); }
                    Process.Start(new ProcessStartInfo(hedef) { UseShellExecute = false }); return;
                }
                catch (Exception e) { HataYaz(e); } // kurulamazsa olduğu yerden çalış
            }
            bool ilk; using (new Mutex(true, @"Local\RDP-SEL", out ilk)) using (var ac = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\RDP-SEL_Ac"))
            {   // zaten çalışıyorsa (gizli olsa da) onun ana penceresini öne getir
                if (!ilk) { AllowSetForegroundWindow(-1); ac.Set(); return; }
                var f = new AnaForm(); new Thread(() => { for (;;) { ac.WaitOne(); try { f.BeginInvoke((Action)f.Goster); } catch (InvalidOperationException) { } } }) { IsBackground = true }.Start(); Application.Run(f);
            }
        }
    }
    static class Kisayol { public static void Yap(string lnk, string hedef) { try { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); dynamic k = sh.CreateShortcut(lnk); k.TargetPath = hedef; k.WorkingDirectory = Path.GetDirectoryName(hedef); k.Save(); } catch { } } }
}
