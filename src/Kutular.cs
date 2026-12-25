using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace RdpSel
{
    static class Wv { public static readonly bool Windows = Environment.OSVersion.Platform == PlatformID.Win32NT; [System.Runtime.InteropServices.DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o); }

    // Tıklanınca odağı çalmayan, kenarları yumuşak (saydam) küçük pencere
    abstract class UstForm : Form
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PT { public int x, y; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)] struct BF { public byte op, fl, alfa, fmt; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref PT p, ref PT b, IntPtr s, ref PT k, int r, ref BF f, int bayrak);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d);
        [System.Runtime.InteropServices.DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o);
        public static readonly Color Koyu = Color.FromArgb(244, 24, 29, 38), Kenar = Color.FromArgb(46, 255, 255, 255), Mavi = Color.FromArgb(10, 92, 255), Beyaz = Color.FromArgb(240, 243, 248), Soluk = Color.FromArgb(165, 174, 188);
        public static int Pay { get { return Ui.O(8); } } // gölge payı
        protected UstForm() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; MinimumSize = new Size(1, 1); if (!Wv.Windows) SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x80000; return c; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); if (Visible) Tazele(); }
        protected abstract void Ciz(Graphics g);
        static void Hazir(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; }
        public void Tazele()
        {
            if (!IsHandleCreated) return; if (!Wv.Windows) { Invalidate(); return; }
            using (var b = new Bitmap(Width, Height, System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(b)) { Hazir(g); Ciz(g); }
                IntPtr e = GetDC(IntPtr.Zero), d = CreateCompatibleDC(e), h = b.GetHbitmap(Color.FromArgb(0)), es = SelectObject(d, h);
                try { var p = new PT { x = Left, y = Top }; var k = new PT { x = Width, y = Height }; var o = new PT(); var f = new BF { alfa = 255, fmt = 1 }; UpdateLayeredWindow(Handle, e, ref p, ref k, d, ref o, 0, ref f, 2); }
                finally { SelectObject(d, es); Wv.DeleteObject(h); DeleteDC(d); ReleaseDC(IntPtr.Zero, e); }
            }
        }
        protected override void OnPaint(PaintEventArgs e) { if (Wv.Windows) return; e.Graphics.Clear(Color.FromArgb(58, 66, 80)); Hazir(e.Graphics); Ciz(e.Graphics); }
        // Gölgeli, yuvarlak köşeli zemin
        public static void Zemin(Graphics g, RectangleF r, float rad, Color ust, Color alt)
        {
            for (int i = 6; i >= 1; i--) { var q = RectangleF.Inflate(r, i * 0.9f * Ui.S, i * 0.9f * Ui.S); q.Y += 1.5f * Ui.S; using (var p = Ui.Yuvarlak(q, rad + i * 0.9f * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(11, 0, 0, 0))) g.FillPath(f, p); }
            using (var p = Ui.Yuvarlak(r, rad)) using (var f = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), ust, alt, 90f)) g.FillPath(f, p);
            var c = RectangleF.Inflate(r, -0.5f, -0.5f); using (var p = Ui.Yuvarlak(c, rad)) using (var k = new Pen(Kenar)) g.DrawPath(k, p);
        }
        public static void Yazi(Graphics g, string s, string font, float px, FontStyle st, Color c, RectangleF r, StringAlignment ya = StringAlignment.Center)
        {
            var po = g.PixelOffsetMode; g.PixelOffsetMode = PixelOffsetMode.None; r = new RectangleF((float)Math.Round(r.X), (float)Math.Round(r.Y), (float)Math.Round(r.Width), (float)Math.Round(r.Height));
            using (var f = new Font(font, (float)Math.Round(px * Ui.S), st, GraphicsUnit.Pixel)) using (var b = new SolidBrush(c)) using (var o = new StringFormat(StringFormat.GenericTypographic) { Alignment = ya, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap }) g.DrawString(s, f, b, r, o); g.PixelOffsetMode = po;
        }
    }

    // Pencerenin sağında, dışarıda duran kutular
    class Kutular : UstForm
    {
        public const int CAD = 0, ORAN = 1, KALITE = 2, BAG = 3, TASI = 4, KUCULT = 5, KAPAT = 6; const int N = 7; static readonly string[] Ad = { "Ctrl+Alt+Del", "Oran", "Kalite", "Bağlantılar", "Taşı", "Küçült", "Kapat" }; readonly ToolTip ipucu = new ToolTip { ShowAlways = true, InitialDelay = 350 };
        public Action<int> Basildi = i => { }; public Action<int, int> Tasindi = (x, y) => { }; int ust = -1, basili = -1, acik = -1; Point son; public static int En { get { return Ui.O(42); } } static int By { get { return Ui.O(34); } } static int Ara { get { return Ui.O(4); } }
        public static int Boyu { get { return N * By + (N - 1) * Ara; } }
        public Kutular() { Size = new Size(En + 2 * Pay, Boyu + 2 * Pay); }
        public int Acik { set { acik = value; Tazele(); } }
        public static Rectangle Yer(int i) { return new Rectangle(Pay, Pay + i * (By + Ara), En, By); }
        int Bul(Point p) { for (int i = 0; i < N; i++) if (Yer(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (basili == TASI) { var s = Cursor.Position; if (s != son) { int dx = s.X - son.X, dy = s.Y - son.Y; son = s; Tasindi(dx, dy); } return; }
            int y = Bul(e.Location); if (y == ust) return; ust = y; Cursor = y == TASI ? Cursors.SizeAll : y < 0 ? Cursors.Default : Cursors.Hand; ipucu.SetToolTip(this, y < 0 ? "" : Ad[y]); Tazele();
        }
        protected override void OnMouseLeave(EventArgs e) { ust = -1; Tazele(); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; basili = Bul(e.Location); son = Cursor.Position; Capture = true; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { int b = basili; basili = -1; Capture = false; Tazele(); if (b >= 0 && b != TASI && Bul(e.Location) == b) Basildi(b); }
        protected override void Ciz(Graphics g)
        {
            for (int i = 0; i < N; i++)
            {
                RectangleF r = Yer(i); bool u = i == ust || i == acik, b = i == basili; Color a = Color.FromArgb(244, 34, 40, 52), z = Koyu, m = Beyaz;
                if (u || b) { bool k = i == KAPAT; a = k ? Color.FromArgb(226, 58, 58) : Color.FromArgb(38, 112, 255); z = k ? Color.FromArgb(200, 36, 36) : Mavi; if (b) a = z; m = Color.White; }
                Zemin(g, r, 8 * Ui.S, a, z); if (i == CAD) Tuslar(g, Yer(i), b); else Simge(g, i, Yer(i), m);
            }
        }
        // Küçük boy için çizildi: bütün ölçüler tam piksele oturur, sonradan küçültme yok
        static void Tuslar(Graphics g, Rectangle r, bool basik)
        {
            int h = Ui.O(13), a = Ui.O(2), w1 = Ui.O(20), w2 = Ui.O(16), x = r.X + (r.Width - w1 - w2 - a) / 2, y = r.Y + (r.Height - 2 * h - a) / 2 + (basik ? 1 : 0);
            Tus(g, "Ctrl", new Rectangle(x, y, w1, h)); Tus(g, "Alt", new Rectangle(x + w1 + a, y, w2, h)); Tus(g, "Del", new Rectangle(x, y + h + a, w1 + a + w2, h));
        }
        static void Tus(Graphics g, string y, Rectangle r)
        {
            int k = Math.Max(1, Ui.O(1)); using (var p = Ui.Yuvarlak(r, 3 * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(142, 152, 168))) g.FillPath(f, p);
            r.Height -= k; using (var p = Ui.Yuvarlak(r, 3 * Ui.S)) using (var f = new SolidBrush(Color.FromArgb(242, 245, 249))) g.FillPath(f, p);
            Yazi(g, y, "Segoe UI", 9, FontStyle.Bold, Color.FromArgb(20, 24, 31), new RectangleF(r.X - 2, r.Y, r.Width + 4, r.Height));
        }
        static void Simge(Graphics g, int i, Rectangle r, Color renk)
        {
            int k = Math.Max(1, (int)Math.Round(1.5 * Ui.S)); float t = k % 2 == 0 ? 0 : 0.5f, x = r.X + r.Width / 2 + t, y = r.Y + r.Height / 2 + t; Func<int, int> O = Ui.O;
            using (var p = new Pen(renk, k) { LineJoin = LineJoin.Miter }) using (var f = new SolidBrush(renk))
            {
                if (i == ORAN) foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) g.DrawLines(p, new[] { new PointF(x + a * O(3), y + b * O(6)), new PointF(x + a * O(8), y + b * O(6)), new PointF(x + a * O(8), y + b * O(2)) });
                else if (i == KALITE)
                {
                    using (var q = Ui.Yuvarlak(new RectangleF(x - O(8), y - O(6), 2 * O(8), 2 * O(6)), 2 * Ui.S)) g.DrawPath(p, q); g.FillEllipse(f, x + O(2), y - O(4), O(3), O(3));
                    g.FillPolygon(f, new[] { new PointF(x - O(7), y + O(5)), new PointF(x - O(3), y - O(1)), new PointF(x + O(1), y + O(3)), new PointF(x + O(3), y + O(1)), new PointF(x + O(7), y + O(5)) });
                }
                else if (i == BAG)
                {   // fiş
                    g.DrawLine(p, x - O(3), y - O(8), x - O(3), y - O(3)); g.DrawLine(p, x + O(3), y - O(8), x + O(3), y - O(3)); g.DrawLine(p, x, y + O(4), x, y + O(9));
                    g.FillRectangle(f, x - O(6), y - O(3), 2 * O(6), O(3)); g.FillPie(f, x - O(6), y - O(6), 2 * O(6), 2 * O(6) - O(1), 0, 180);
                }
                else if (i == TASI)
                {
                    g.DrawLine(p, x - O(6), y, x + O(6), y); g.DrawLine(p, x, y - O(6), x, y + O(6)); float u = O(9), v = O(5), e = O(4);
                    foreach (int a in new[] { -1, 1 }) { g.FillPolygon(f, new[] { new PointF(x + a * u, y), new PointF(x + a * v, y - e), new PointF(x + a * v, y + e) }); g.FillPolygon(f, new[] { new PointF(x, y + a * u), new PointF(x - e, y + a * v), new PointF(x + e, y + a * v) }); }
                }
                else if (i == KUCULT) g.DrawLine(p, x - O(6), y + O(3), x + O(6), y + O(3));
                else { p.StartCap = p.EndCap = LineCap.Round; g.DrawLine(p, x - O(5), y - O(5), x + O(5), y + O(5)); g.DrawLine(p, x + O(5), y - O(5), x - O(5), y + O(5)); }
            }
        }
    }

    // Kutunun yanına açılan seçim listesi
    class Acilir : UstForm
    {
        string[] satir = new string[0]; bool[] isaret; int secili = -1, ust = -1; Action<int> sec; public Action Kapandi = () => { }; static int Sy { get { return Ui.O(36); } } static int Ic { get { return Ui.O(6); } } readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 100 }; bool basiliydi = true;
        public Acilir() { Cursor = Cursors.Hand; t.Tick += (s, e) => { bool b = MouseButtons != MouseButtons.None; if (b && !basiliydi && !Bounds.Contains(Cursor.Position)) Kapa(); basiliydi = b; }; }
        public void Ac(Form sahip, string[] l, int s, Rectangle kutu, Action<int> f, bool[] coklu = null)
        {
            satir = l; isaret = coklu; secili = s; sec = f; ust = -1; Size = new Size(Ui.O(coklu != null ? 186 : 150) + 2 * Pay, l.Length * Sy + 2 * Ic + 2 * Pay); var ek = Screen.FromRectangle(kutu).Bounds; int x = kutu.Left - Width - Ui.O(2) + Pay, y = Math.Min(kutu.Top - Pay, ek.Bottom - Height); if (x < ek.Left) x = kutu.Right; Location = new Point(x, y); basiliydi = true; t.Start(); if (!Visible) Show(sahip); else Tazele();
        }
        public void Kapa() { if (!Visible) return; t.Stop(); Hide(); Kapandi(); }
        Rectangle Yer(int i) { return new Rectangle(Pay + Ic, Pay + Ic + i * Sy, Width - 2 * Pay - 2 * Ic, Sy); }
        int Bul(Point p) { for (int i = 0; i < satir.Length; i++) if (Yer(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { int y = Bul(e.Location); if (y != ust) { ust = y; Tazele(); } }
        protected override void OnMouseLeave(EventArgs e) { ust = -1; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { int i = Bul(e.Location); if (i < 0) return; if (isaret != null) { isaret[i] = !isaret[i]; Tazele(); sec(i); return; } Kapa(); sec(i); }
        protected override void Ciz(Graphics g)
        {
            Zemin(g, new RectangleF(Pay, Pay, Width - 2 * Pay, Height - 2 * Pay), 13 * Ui.S, Color.FromArgb(250, 34, 40, 52), Color.FromArgb(250, 24, 29, 38));
            for (int i = 0; i < satir.Length; i++)
            {
                RectangleF r = Yer(i); if (i == ust) using (var p = Ui.Yuvarlak(RectangleF.Inflate(r, 0, -1), 8 * Ui.S)) using (var f = new SolidBrush(Mavi)) g.FillPath(f, p);
                if (isaret != null) { var q = new RectangleF(r.X + 8 * Ui.S, r.Y + r.Height / 2 - 8 * Ui.S, 16 * Ui.S, 16 * Ui.S); using (var p = Ui.Yuvarlak(q, 4 * Ui.S)) using (var f = new SolidBrush(isaret[i] ? (i == ust ? Color.White : Mavi) : Color.FromArgb(40, 255, 255, 255))) using (var c = new Pen(Color.FromArgb(120, 255, 255, 255))) { g.FillPath(f, p); if (!isaret[i]) g.DrawPath(c, p); } if (isaret[i]) using (var c = new Pen(i == ust ? Mavi : Color.White, 2 * Ui.S)) g.DrawLines(c, new[] { new PointF(q.X + 4 * Ui.S, q.Y + 8 * Ui.S), new PointF(q.X + 7 * Ui.S, q.Y + 11.5f * Ui.S), new PointF(q.X + 12.5f * Ui.S, q.Y + 5 * Ui.S) }); }
                if (i == secili) using (var f = new SolidBrush(i == ust ? Color.White : Color.FromArgb(70, 135, 255))) g.FillEllipse(f, r.X + 11 * Ui.S, r.Y + r.Height / 2 - 3.5f * Ui.S, 7 * Ui.S, 7 * Ui.S);
                Yazi(g, satir[i], "Segoe UI", 13.5f, i == secili ? FontStyle.Bold : FontStyle.Regular, i == ust ? Color.White : Beyaz, new RectangleF(r.X + (isaret != null ? 33 : 28) * Ui.S, r.Y, r.Width - 37 * Ui.S, r.Height), StringAlignment.Near);
            }
        }
    }

    // Dosya aktarım göstergesi (pencerenin alt ortasında)
    class AktarimForm : UstForm
    {
        string yazi = ""; double oran = -1; string dugme; Action tik, iptal; Rectangle rD, rX; int ust; readonly System.Windows.Forms.Timer t = new System.Windows.Forms.Timer(); public Action Yerlestir = () => { };
        public AktarimForm() { Size = new Size(Ui.O(430) + 2 * Pay, Ui.O(56) + 2 * Pay); t.Tick += (s, e) => { t.Stop(); Hide(); }; }
        public void Goster(Form sahip, string y, double o, string d, Action tk, Action ip, int sure)
        {
            yazi = y; oran = o; dugme = d; tik = tk; iptal = ip; t.Stop(); if (sure > 0) { t.Interval = sure; t.Start(); } int h = Height, x = Width - Pay - Ui.O(42); rX = new Rectangle(x, (h - Ui.O(30)) / 2, Ui.O(30), Ui.O(30)); rD = d == null ? Rectangle.Empty : new Rectangle(x - Ui.O(94), (h - Ui.O(34)) / 2, Ui.O(86), Ui.O(34)); if (!Visible) { if (sahip.WindowState != FormWindowState.Minimized) { Yerlestir(); Show(sahip); } } else Tazele();
        }
        public void Kapa() { t.Stop(); Hide(); }
        protected override void OnMouseMove(MouseEventArgs e) { int y = rX.Contains(e.Location) ? 2 : rD.Contains(e.Location) ? 1 : 0; if (y != ust) { ust = y; Cursor = y > 0 ? Cursors.Hand : Cursors.Default; Tazele(); } }
        protected override void OnMouseLeave(EventArgs e) { ust = 0; Tazele(); }
        protected override void OnMouseUp(MouseEventArgs e) { if (rX.Contains(e.Location)) { var a = iptal; Kapa(); if (a != null) a(); } else if (rD.Contains(e.Location)) { var a = tik; if (a != null) a(); } }
        protected override void Ciz(Graphics g)
        {
            var z = new RectangleF(Pay, Pay, Width - 2 * Pay, Height - 2 * Pay); Zemin(g, z, 14 * Ui.S, Color.FromArgb(250, 34, 40, 52), Color.FromArgb(250, 24, 29, 38)); float s = Ui.S, x = z.X + 18 * s, sag = (rD.IsEmpty ? rX.X : rD.X) - 10 * s; bool c = oran >= 0;
            Yazi(g, yazi, "Segoe UI", 13f, FontStyle.Regular, Beyaz, new RectangleF(x, z.Y + (c ? 8 * s : 0), sag - x, c ? 24 * s : z.Height), StringAlignment.Near);
            if (c) { Yazi(g, "%" + (int)(Math.Min(1, oran) * 100), "Segoe UI", 12f, FontStyle.Regular, Soluk, new RectangleF(sag - 44 * s, z.Y + 8 * s, 44 * s, 24 * s), StringAlignment.Far); var r = new RectangleF(x, z.Y + 37 * s, sag - x, 6 * s); using (var p = Ui.Yuvarlak(r, 3 * s)) using (var f = new SolidBrush(Color.FromArgb(60, 255, 255, 255))) g.FillPath(f, p); r.Width = (float)(r.Width * Math.Min(1, oran)); if (r.Width > r.Height) using (var p = Ui.Yuvarlak(r, 3 * s)) using (var f = new SolidBrush(Color.FromArgb(38, 112, 255))) g.FillPath(f, p); }
            if (!rD.IsEmpty) { using (var p = Ui.Yuvarlak(rD, 9 * s)) using (var f = new SolidBrush(ust == 1 ? Color.FromArgb(48, 122, 255) : Mavi)) g.FillPath(f, p); Yazi(g, dugme, "Segoe UI", 13f, FontStyle.Bold, Color.White, rD); }
            if (ust == 2) using (var p = Ui.Yuvarlak(rX, 8 * s)) using (var f = new SolidBrush(Color.FromArgb(50, 255, 255, 255))) g.FillPath(f, p); using (var k = new Pen(ust == 2 ? Color.White : Soluk, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { float q = 4.5f * s, cx = rX.X + rX.Width / 2f, cy = rX.Y + rX.Height / 2f; g.DrawLine(k, cx - q, cy - q, cx + q, cy + q); g.DrawLine(k, cx + q, cy - q, cx - q, cy + q); }
        }
    }

    // Her bağlantı görev çubuğunda ana pencereden ayrı dursun
    static class GorevCubugu
    {
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PK { public Guid f; public uint pid; }
        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] struct PV { public ushort vt, r1, r2, r3; public IntPtr p, p2; }
        [System.Runtime.InteropServices.ComImport, System.Runtime.InteropServices.Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), System.Runtime.InteropServices.InterfaceType(System.Runtime.InteropServices.ComInterfaceType.InterfaceIsIUnknown)]
        interface IDepo { void Sayi(out uint n); void Sirada(uint i, out PK k); void Al(ref PK k, out PV v); void Koy(ref PK k, ref PV v); void Yaz(); }
        [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid g, out IDepo d);
        public static void Ayir(IntPtr h, string kimlik)
        {
            if (!Wv.Windows) return; try
            {
                var g = typeof(IDepo).GUID; IDepo d; if (SHGetPropertyStoreForWindow(h, ref g, out d) != 0) return; var k = new PK { f = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), pid = 5 };
                var v = new PV(); if (kimlik != null) { v.vt = 31; v.p = System.Runtime.InteropServices.Marshal.StringToCoTaskMemUni(kimlik); } d.Koy(ref k, ref v); d.Yaz(); if (v.p != IntPtr.Zero) System.Runtime.InteropServices.Marshal.FreeCoTaskMem(v.p); System.Runtime.InteropServices.Marshal.ReleaseComObject(d);
            }
            catch (Exception) { }
        }
    }

    // Pencerenin dışını saran görünmez şerit: ince çizgiyi tam tutturmak gerekmeden kenardan boyutlandırılır
    class TutmaSerit : Form
    {
        public static int En { get { return Ui.O(8); } } public Action Basla = () => { }, Bitti = () => { }; public Action<int, int, int> Cek = (k, x, y) => { }; int kenar; Point ilk;
        public TutmaSerit() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; BackColor = Color.Black; Opacity = 0.006; }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
        public void Sar(Rectangle r) { int e = En; Bounds = Rectangle.Inflate(r, e, e); var b = new Region(new Rectangle(0, 0, r.Width + 2 * e, r.Height + 2 * e)); b.Exclude(new Rectangle(e, e, r.Width, r.Height)); var es = Region; Region = b; if (es != null) es.Dispose(); }
        int Kenar(Point p) { int u = Ui.O(26); bool sol = p.X < u, sag = p.X >= Width - u, ust = p.Y < u, alt = p.Y >= Height - u; return ust && sol ? 4 : ust && sag ? 5 : alt && sol ? 7 : alt && sag ? 8 : p.X < En ? 1 : p.X >= Width - En ? 2 : p.Y < En ? 3 : 6; }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button != MouseButtons.Left) return; kenar = Kenar(e.Location); ilk = Cursor.Position; Capture = true; Basla(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (kenar != 0) { var s = Cursor.Position; Cek(kenar, s.X - ilk.X, s.Y - ilk.Y); return; } int k = Kenar(e.Location);
            Cursor = k < 3 ? Cursors.SizeWE : k == 3 || k == 6 ? Cursors.SizeNS : k == 4 || k == 8 ? Cursors.SizeNWSE : Cursors.SizeNESW;
        }
        void Son() { if (kenar == 0) return; kenar = 0; Bitti(); }
        protected override void OnMouseUp(MouseEventArgs e) { Capture = false; Son(); }
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (!Capture) Son(); }
    }
}
