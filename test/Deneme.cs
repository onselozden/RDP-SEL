using System; using System.Drawing; using System.Windows.Forms; using RdpSel;
class Sahte : Panel, IRdp
{
    RdpOlay o; int d; int W=1, H=1; System.Windows.Forms.Timer t = new System.Windows.Forms.Timer { Interval = 700 }; string par; public Sahte(RdpOlay x) { o = x; DoubleBuffered = true; SetStyle(ControlStyles.ResizeRedraw, true); t.Tick += (s, e) => { t.Stop(); if (par == "yanlis") { d = 0; o.Koptu(2055); return; } d = 1; o.Baglandi(); o.Girildi(); }; }
    public Control Kutu { get { return this; } } public int Durum { get { return d; } } public int EkNeden { get { return 0; } }
    public void Baglan(Bilgisayar b, string k, string p, Size e, int q, int ol) { Console.WriteLine("BAGLAN " + b.Sunucu + ":" + b.Kapi + " " + k + " " + e + " kalite " + q + " baglar " + b.Baglar); par = p; W = e.Width; H = e.Height; d = 2; t.Start(); }
    public void Kes() { if (d == 0) return; Console.WriteLine("KES"); d = 0; BeginInvoke((Action)(() => o.Koptu(1))); } public void EkranBoyu(Size s, int ol) { Console.WriteLine("BOYUT " + s); W = s.Width; H = s.Height; o.Boyut(W, H); } public string Aciklama(int n) { return ""; }
    protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.ScaleTransform((float)Width / W, (float)Height / H); g.Clear(Color.FromArgb(0, 99, 177)); g.FillRectangle(Brushes.White, 200, 100, W - 500, H - 300); g.FillRectangle(Brushes.Black, 0, H - 48, W, 48); g.DrawString("Uzak masaüstü " + W + "x" + H, new Font("Segoe UI", 26), Brushes.Black, 230, 130); g.DrawEllipse(Pens.Red, 300, 250, 200, 200); }
}
static class Deneme
{
    [STAThread] static void Main(string[] a)
    {
        Ui.Baslat(); if (a.Length > 0) Ayar.Yaz("Tema", a[0]); Tema.Simdi = Tema.Bul(); AnaForm.RdpYap = o => new Sahte(o); Application.ThreadException += (s, e) => Console.WriteLine("HATA " + e.Exception);
        var t = new System.Windows.Forms.Timer { Interval = 500 }; string es = ""; t.Tick += (s, e) => { foreach (Form f in Application.OpenForms) if (f is Oturum) { var y = f.Visible + " " + f.Left + " " + f.Top + " " + f.Width + " " + f.Height; if (y != es) Console.WriteLine("OTURUM " + (es = y)); } }; t.Start();
        if (a.Length > 1) { var k = new Bilgisayar(); Application.Run(a[1] == "ekle" ? (Form)new EkleForm(k, true) : a[1] == "ara" ? (Form)new AramaForm() : new GirisForm("Muhasebe", "Kullanıcı adı ve parola", "")); return; }
        Application.Run(new AnaForm());
    }
}
