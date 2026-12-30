using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace RdpSel
{
    class Oturum : Form
    {
        readonly Kanca kanca; int kancaSay; public readonly Bilgisayar Pc; readonly IRdp rdp; readonly RdpOlay olay = new RdpOlay(); readonly Panel alan = new Panel(), ortu = new Panel(); readonly Label bilgi; readonly YuvarlakButon yeniden, vazgec;
        readonly Kutular kutu = new Kutular(); readonly Acilir liste = new Acilir(); readonly AktarimForm gost = new AktarimForm(); readonly TutmaSerit serit = new TutmaSerit(); readonly System.Windows.Forms.Timer saat = new System.Windows.Forms.Timer { Interval = 100 };
        int kalite, W, H, sonAcik = -1, eskiBag, bekle; double oran, olcek; bool tam, kapali, kapaniyor, girildi, yenidenBaglan, ustunde; Rectangle eskiYer, cekIlk; Size ilkBoy, normalEkran; string kul, parola; bool sakla;
        static int Cizgi { get { return Ui.O(3); } } static readonly int[] Oranlar = { 0, 100, 75, 50 }; static int DpiOlcek { get { return Math.Max(100, Math.Min(500, (int)Math.Round(Ui.S * 100))); } }
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.Style |= 0x20000 | 0x80000; return p; } } // görev çubuğundan küçültülebilsin

        public Oturum(Bilgisayar b, Func<RdpOlay, IRdp> yap)
        {
            Pc = b; kul = b.Kullanici; parola = b.Parola; int.TryParse(Ayar.Oku("Kalite", "1"), out kalite); int or; int.TryParse(Ayar.Oku("Oran", "0"), out or); oran = or / 100.0;
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; Text = b.Baslik + " - RDP-SEL"; Icon = Logo.Ikon(); BackColor = Color.Black; Padding = new Padding(Cizgi); MinimumSize = new Size(Ui.O(240), Ui.O(120)); Font = new Font("Segoe UI", 9.5f); StartPosition = FormStartPosition.Manual;
            var ca = Screen.FromPoint(Cursor.Position).WorkingArea; var b0 = new Size(Math.Min(ca.Width, Ui.O(720)), Math.Min(ca.Height, Ui.O(405))); Bounds = new Rectangle(new Point(ca.X + (ca.Width - b0.Width) / 2, ca.Y + (ca.Height - b0.Height) / 2), b0); normalEkran = EkranSec(ca); W = normalEkran.Width; H = normalEkran.Height;
            ortu.Dock = DockStyle.Fill; ortu.BackColor = Color.FromArgb(20, 24, 31); bilgi = new Label { TextAlign = ContentAlignment.MiddleCenter, ForeColor = Color.White, BackColor = ortu.BackColor, Font = new Font("Segoe UI", 13f) }; ortu.Controls.Add(bilgi);
            yeniden = Ui.Buton("Yeniden bağlan", 0, 0, 140, 36); vazgec = Ui.Buton("Kapat", 0, 0, 100, 36, false); vazgec.Zemin = Color.FromArgb(55, 62, 74); vazgec.Yazi = Color.White; yeniden.Click += (s, e) => Baslat(); vazgec.Click += (s, e) => Close(); ortu.Controls.Add(yeniden); ortu.Controls.Add(vazgec); ortu.Resize += (s, e) => OrtuYer();
            alan.Dock = DockStyle.Fill; alan.BackColor = Color.Black; Controls.Add(ortu); Controls.Add(alan); ortu.BringToFront(); rdp = yap(olay); rdp.Kutu.Bounds = new Rectangle(0, 0, 640, 360); alan.Controls.Add(rdp.Kutu);
            olay.Baglandi = () => Ui_(Baglandi); olay.Girildi = () => Ui_(Girildi); olay.Koptu = n => Ui_(() => Koptu(n)); olay.Hata = n => Ui_(() => Yaz("RDP hatası: " + n, true)); olay.Boyut = (w, h) => Ui_(() => { if (w < 1 || h < 1 || (w == W && h == H)) return; W = w; H = h; if (tam) Yerlestir(); else Boyutla(); });
            olay.TamEkran = () => Ui_(() => TamEkran(!tam)); olay.Kucult = () => Ui_(() => WindowState = FormWindowState.Minimized);
            AllowDrop = true; DragEventHandler ustu = (s, e) => e.Effect = girildi && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; DragEnter += ustu; DragOver += ustu; DragDrop += (s, e) => Birak(e.Data.GetData(DataFormats.FileDrop) as string[]);
            liste.Kapandi = () => { kutu.Acik = -1; if (sonAcik == Kutular.BAG && Pc.Baglar != eskiBag) { eskiBag = Pc.Baglar; Liste.Kaydet(Pc); if (rdp.Durum != 0) YenidenBaglan("Bağlantılar değişti, yeniden bağlanılıyor..."); } };
            Deactivate += (s, e) => { if (!liste.Bounds.Contains(Cursor.Position)) ListeKapa(); }; kutu.Basildi = Basildi; kutu.Tasindi = (x, y) => { if (!tam) Location = new Point(Left + x, Top + y); }; gost.Yerlestir = GostYer;
            serit.Basla = () => { Activate(); cekIlk = Bounds; ilkBoy = Size; }; serit.Cek = Cek; serit.Bitti = BoyutBitti;
            LocationChanged += (s, e) => { KutuYer(); SeritYer(); }; SizeChanged += (s, e) => { KutuYer(); Yerlestir(); SeritYer(); }; Activated += (s, e) => { Odak(); Ui_(kanca.Tak); }; Deactivate += (s, e) => kanca.Cikar(); kanca = new Kanca(() => !kapali && !kapaniyor && ActiveForm == this && !ortu.Visible && rdp.Durum == 1, Ui_);
            Shown += (s, e) => { KutuYer(); serit.Sar(Bounds); serit.Show(this); kutu.Show(this); BeginInvoke((Action)Baslat); saat.Start(); }; saat.Tick += (s, e) => Tik();
        }

        // ---- bağlantı ----
        void Ui_(Action a) { if (kapali) return; try { BeginInvoke((Action)(() => { if (!kapali) a(); })); } catch (InvalidOperationException) { } }
        Size EkranSec(Rectangle ca)
        {
            if (Pc.EkranW > 0 && Pc.EkranH > 0) return new Size(Pc.EkranW, Pc.EkranH);
            int w = ca.Width - Kutular.En - Ui.O(16) - 2 * Cizgi, h = ca.Height - 2 * Cizgi; w = (int)(w * 0.96); h = (int)(h * 0.94); if (w * 9 > h * 16) w = h * 16 / 9; else h = w * 9 / 16; return new Size(Math.Max(800, w) & ~3, Math.Max(600, h) & ~1); // ekrana bire bir sığar, yazılar net kalır
        }
        void Yaz(string s, bool dugme) { if (dugme) girildi = false; bilgi.Text = Pc.Baslik + "\n" + s; yeniden.Visible = vazgec.Visible = dugme; ortu.Visible = true; ortu.BringToFront(); OrtuYer(); }
        void OrtuYer()
        {
            int w = ortu.ClientSize.Width, h = ortu.ClientSize.Height, bh = yeniden.Visible ? Ui.O(60) : 0; bilgi.SetBounds(Ui.O(10), 0, Math.Max(1, w - Ui.O(20)), Math.Max(1, h - bh)); int x = (w - yeniden.Width - vazgec.Width - Ui.O(10)) / 2, y = h - bh; yeniden.Location = new Point(x, y); vazgec.Location = new Point(x + yeniden.Width + Ui.O(10), y);
        }
        void Baslat()
        {
            if (kapali || kapaniyor) return; if (rdp.Durum != 0) return; eskiBag = Pc.Baglar; Yaz("Bağlanıyor...", false);
            if (kul == "" || parola == "") if (!Sor("Kullanıcı adı ve parola")) { Close(); return; }
            Dene();
        }
        void Dene() { girildi = false; bekle = 0; try { rdp.Baglan(Pc, kul, parola, normalEkran, kalite, DpiOlcek); W = normalEkran.Width; H = normalEkran.Height; } catch (Exception e) { Program.HataYaz(e); Yaz("Bağlantı başlatılamadı: " + (e.InnerException ?? e).Message, true); } }
        bool Sor(string s) { using (var f = new GirisForm(Pc.Baslik, s, kul)) { if (f.ShowDialog(this) != DialogResult.OK) return false; kul = f.Kul.Text.Trim(); parola = f.Par.Text; sakla = f.Hatirla.Checked; return true; } }
        void Baglandi() { ortu.Visible = false; if (tam) { Yerlestir(); EkranUydur(); } else Boyutla(); Text = Pc.Baslik + " (" + Pc.Adres + ") - RDP-SEL"; Odak(); }
        void Girildi() { girildi = true; if (sakla) { Pc.Kullanici = kul; Pc.Parola = parola; sakla = false; } Pc.Son = DateTime.UtcNow; Liste.Kaydet(Pc); Odak(); }
        void Koptu(int n)
        {
            if (kapaniyor) { Bitir(); return; } bool icerdeydi = girildi; girildi = false; if (yenidenBaglan) { yenidenBaglan = false; Dene(); return; }
            int ek = rdp.EkNeden; if (icerdeydi && (ek == 2 || ek == 11 || ek == 12 || n == 1 || (n == 2 && ek == 0))) { Close(); return; } // karşıda oturum kapatıldı
            if (n == 2055 || n == 2567 || ek == 10) { Yaz("Kullanıcı adı veya parola yanlış.", false); parola = ""; if (Sor("Kullanıcı adı veya parola yanlış")) { Yaz("Bağlanıyor...", false); Dene(); } else Close(); return; }
            if (n == 1) { Close(); return; } // vazgeçildi
            string s = ek == 5 ? "Bu bilgisayara başka biri bağlandı." : ek == 3 ? "Uzun süre kullanılmadığı için karşı taraf kapattı." : n == 260 || n == 516 || n == 264 || n == 520 ? "Bağlanılamadı.\nBilgisayar açık mı, Uzak Masaüstü etkin mi?" : rdp.Aciklama(n); if (s == "") s = "Bağlantı kesildi (" + n + ")."; Yaz(s, true);
        }
        void YenidenBaglan(string s) { Yaz(s, false); yenidenBaglan = true; rdp.Kes(); }
        public void Odak() { if (!ortu.Visible && WindowState != FormWindowState.Minimized) try { rdp.Kutu.Focus(); } catch (Exception) { } }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {   // RDP bileşeni önce düzgün kopmalı, sonra pencere kapanır
            if (!kapali && rdp.Durum != 0) { e.Cancel = true; if (kapaniyor) return; kapaniyor = true; bekle = 0; ListeKapa(); gost.Kapa(); kutu.Hide(); serit.Hide(); Hide(); rdp.Kes(); return; }
            kapali = true; saat.Stop(); kanca.Cikar(); base.OnFormClosing(e);
        }
        void Bitir() { if (kapali) return; kapali = true; Close(); }
        void Tik()
        {
            if (kapaniyor) { if (rdp.Durum == 0 || ++bekle > 30) Bitir(); return; }
            if (yenidenBaglan) { if (rdp.Durum == 0 && ++bekle > 10) { yenidenBaglan = false; Dene(); } return; }
            if (++kancaSay >= 10) { kancaSay = 0; if (ActiveForm == this) kanca.Tak(); } // bileşen kendi kancasını yenilemiş olabilir
            bool u = rdp.Kutu.ClientRectangle.Contains(rdp.Kutu.PointToClient(Cursor.Position)); if (u && MouseButtons != MouseButtons.None && !ustunde) ListeKapa(); ustunde = u && MouseButtons != MouseButtons.None;
            if (tam && ActiveForm == this) KutuGoster(Cursor.Position);
        }

        // ---- dosya bırakma ----
        void Birak(string[] y)
        {
            if (y == null || y.Length == 0) return; if (!Pc.Var(Bag.Pano)) { gost.Goster(this, "Önce Bağlantılar'dan \"Pano ve dosya\"yı aç", -1, null, null, null, 5000); return; }
            try { var c = new StringCollection(); c.AddRange(y); if (Wv.Windows) Clipboard.SetFileDropList(c); } catch (Exception e) { gost.Goster(this, "Dosyalar alınamadı: " + e.Message, -1, null, null, null, 5000); return; }
            gost.Goster(this, y.Length + " öğe hazır" + ", konacağı klasörü aç", -1, "Yapıştır", () => { gost.Kapa(); Activate(); Odak(); Ui_(Tuslar.Yapistir); }, null, 30000);
        }

        // ---- kutular ----
        void ListeKapa() { liste.Kapa(); sonAcik = -1; }
        void Basildi(int i)
        {
            bool menu = i == Kutular.ORAN || i == Kutular.KALITE || i == Kutular.BAG; if (!menu) ListeKapa();
            if (i == Kutular.CAD) { if (rdp.Durum != 1) return; Activate(); Odak(); Ui_(Tuslar.CtrlAltDel); }
            else if (i == Kutular.KUCULT) WindowState = FormWindowState.Minimized; else if (i == Kutular.KAPAT) Close();
            else if (menu)
            {
                if (liste.Visible) { int es = sonAcik; ListeKapa(); if (es == i) return; } sonAcik = i; kutu.Acik = i; var yer = kutu.RectangleToScreen(Kutular.Yer(i));
                if (i == Kutular.KALITE) liste.Ac(this, new[] { "Hızlı", "Otomatik", "En iyi" }, kalite, yer, v => { if (v == kalite) return; kalite = v; Ayar.Yaz("Kalite", v.ToString()); if (rdp.Durum != 0) YenidenBaglan("Kalite değişti, yeniden bağlanılıyor..."); });
                else if (i == Kutular.BAG) { eskiBag = Pc.Baglar; liste.Ac(this, Bag.Ad, -1, yer, v => Pc.Baglar ^= 1 << v, Pc.Dizi()); }
                else liste.Ac(this, new[] { "Sığdır", "%100", "%75", "%50", "Tam ekran" }, tam ? 4 : Array.IndexOf(Oranlar, (int)Math.Round(oran * 100)), yer, v => { if (v == 4) { TamEkran(!tam); return; } oran = Oranlar[v] / 100.0; Ayar.Yaz("Oran", Oranlar[v].ToString()); if (tam) TamEkran(false); else Boyutla(); });
            }
        }
        void KutuYer()
        {
            if (WindowState == FormWindowState.Minimized || kapaniyor) return; ListeKapa(); int pay = UstForm.Pay, en = Kutular.En, by = Kutular.Boyu, y = Top + (Height - by) / 2, x = Right + Ui.O(8); var ek = Screen.FromControl(this).Bounds; y = Math.Max(ek.Top + Ui.O(4), Math.Min(y, ek.Bottom - by - Ui.O(4))); bool sigar = false;
            if (!tam) foreach (var s in Screen.AllScreens) { var k = Rectangle.Intersect(s.Bounds, new Rectangle(x, y, en, by)); if (k.Width >= en && k.Height >= by) sigar = true; }
            if (!sigar) x = Math.Min(Right, ek.Right) - en - Ui.O(8); kutu.Location = new Point(x - pay, y - pay); if (gost.Visible) GostYer(); // dışarıda yer yoksa kenarın içinde durur
        }
        void KutuGoster(Point s) { if (liste.Visible) return; bool dikey = s.Y >= kutu.Top - Ui.O(20) && s.Y <= kutu.Bottom + Ui.O(20); if (!kutu.Visible) { if (dikey && s.X >= Right - 2) { KutuYer(); kutu.Show(this); } } else if (s.X < kutu.Left - Ui.O(24) || !dikey) kutu.Hide(); }
        void GostYer() { gost.Location = new Point(Left + (Width - gost.Width) / 2, Bottom - gost.Height - Ui.O(10)); }

        // ---- boyutlandırma, oran sabit ----
        struct RECT { public int L, T, R, B; }
        void SeritYer() { if (kapali || !serit.IsHandleCreated) return; bool g = !tam && !kapaniyor && WindowState == FormWindowState.Normal; if (g) serit.Sar(Bounds); if (serit.Visible != g) { if (g) serit.Show(this); else serit.Hide(); } }
        void Cek(int k, int dx, int dy)
        {
            var b = cekIlk; var r = new RECT { L = b.Left, T = b.Top, R = b.Right, B = b.Bottom }; if (k == 1 || k == 4 || k == 7) r.L += dx; if (k == 2 || k == 5 || k == 8) r.R += dx; if (k >= 3 && k <= 5) r.T += dy; if (k >= 6) r.B += dy;
            OranKoru(ref r, k, W, H); Bounds = Rectangle.FromLTRB(r.L, r.T, r.R, r.B); Update();
        }
        void OranKoru(ref RECT r, int kenar, int rw, int rh)
        {
            int p = 2 * Cizgi, w = r.R - r.L - p, h = r.B - r.T - p; bool dik = kenar == 3 || kenar == 6; if (dik) w = (int)Math.Round((double)h * rw / rh);
            w = Math.Max(MinimumSize.Width, Math.Max(w, (int)Math.Ceiling((double)MinimumSize.Height * rw / rh))); h = (int)Math.Round((double)w * rh / rw);
            if (kenar == 1 || kenar == 4 || kenar == 7) r.L = r.R - w - p; else r.R = r.L + w + p; if (kenar == 3 || kenar == 4 || kenar == 5) r.T = r.B - h - p; else r.B = r.T + h + p;
        }
        void BoyutBitti() { if (!tam && Size != ilkBoy && !ortu.Visible) { olcek = 0; oran = (Width - 2.0 * Cizgi) / W; Ayar.Yaz("Oran", ((int)Math.Round(oran * 100)).ToString()); } Yerlestir(); KutuYer(); Odak(); }
        void Boyutla()
        {
            if (tam || ortu.Visible || WindowState == FormWindowState.Minimized) return; var ca = Screen.FromControl(this).WorkingArea; int cz = 2 * Cizgi, pay = Kutular.En + Ui.O(16), enW = ca.Width - pay - cz, enH = ca.Height - cz; double o = oran > 0 ? oran : Math.Min(1, Math.Min((double)enW / W, (double)enH / H)); if (oran > 0 && Array.IndexOf(Oranlar, (int)Math.Round(oran * 100)) < 0) o = Math.Min(o, Math.Min((double)enW / W, (double)enH / H)); // elle verilen boy ekrana sığdırılır
            int w = (int)Math.Round(W * o) + cz, h = (int)Math.Round(H * o) + cz; bool sigar = w <= ca.Width && h <= ca.Height; olcek = sigar ? 0 : o; w = Math.Min(w, ca.Width); h = Math.Min(h, ca.Height); int genis = w + pay <= ca.Width ? w + pay : w;
            Bounds = new Rectangle(ca.X + (ca.Width - genis) / 2, ca.Y + (ca.Height - h) / 2, w, h); Yerlestir(); KutuYer(); Odak();
        }
        void Yerlestir()
        {
            if (WindowState == FormWindowState.Minimized || W < 1 || H < 1) return; var k = rdp.Kutu;
            if (olcek > 0 && !tam) { alan.AutoScroll = true; int w = (int)Math.Round(W * olcek), h = (int)Math.Round(H * olcek); k.Bounds = new Rectangle(alan.AutoScrollPosition.X, alan.AutoScrollPosition.Y, w, h); return; }
            alan.AutoScroll = false; var a = alan.ClientSize; if (a.Width < 1 || a.Height < 1) return; if (!tam) { k.Bounds = new Rectangle(Point.Empty, a); return; }
            double o = Math.Min((double)a.Width / W, (double)a.Height / H); int tw = (int)Math.Round(W * o), th = (int)Math.Round(H * o); k.Bounds = new Rectangle((a.Width - tw) / 2, (a.Height - th) / 2, tw, th); // tam ekranda görüntü esnemez
        }
        void EkranUydur() { if (Pc.EkranW > 0 || rdp.Durum != 1) return; rdp.EkranBoyu(tam ? Screen.FromControl(this).Bounds.Size : normalEkran, DpiOlcek); }
        void TamEkran(bool ac)
        {
            if (ac == tam) return; if (ac) eskiYer = Bounds; tam = ac; Padding = new Padding(ac ? 0 : Cizgi); olcek = 0; ListeKapa();
            if (ac) { kutu.Hide(); Bounds = Screen.FromControl(this).Bounds; } else { Bounds = eskiYer; Boyutla(); if (!kutu.Visible) kutu.Show(this); }
            Yerlestir(); KutuYer(); SeritYer(); EkranUydur(); Odak();
        }
    }
}
