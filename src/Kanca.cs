using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace RdpSel
{
    // RDP bileşeni klavyeyi kendi kancasıyla alır. Bizimki onunkinden sonra takılıp önce çalışır; yalnızca sesle yazma tuşlarına karışır
    class Kanca
    {
        delegate IntPtr Is(int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")] static extern IntPtr SetWindowsHookEx(int id, Is k, IntPtr m, uint t);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string s);
        [StructLayout(LayoutKind.Sequential)] struct KB { public int vk, sc, f, t; public IntPtr e; }
        readonly Is is_; IntPtr h; readonly Func<bool> etkin; readonly Action<Action> sonra; readonly HashSet<int> basili = new HashSet<int>(); readonly Dictionary<int, int> yerel = new Dictionary<int, int>(); readonly TusSirasi sira;
        public Kanca(Func<bool> etkinMi, Action<Action> sonraYap) { is_ = Gel; etkin = etkinMi; sonra = sonraYap; sira = new TusSirasi((vk, bas) => { if (etkin()) YerelTus.Bas(vk, bas, 0); }); }
        public void Tak() { if (!Wv.Windows) return; var e = h; h = SetWindowsHookEx(13, is_, GetModuleHandle(null), 0); if (e != IntPtr.Zero) UnhookWindowsHookEx(e); }
        public void Cikar() { if (h != IntPtr.Zero) UnhookWindowsHookEx(h); h = IntPtr.Zero; basili.Clear(); yerel.Clear(); sira.Sil(); }
        bool B(int a, int b, int c) { return basili.Contains(a) || basili.Contains(b) || basili.Contains(c); }
        IntPtr Gel(int n, IntPtr w, IntPtr l)
        {
            if (n != 0 || !etkin()) return CallNextHookEx(h, n, w, l);
            var b = (KB)Marshal.PtrToStructure(l, typeof(KB)); int m = w.ToInt32(), y; bool bas = m == 0x100 || m == 0x104; if ((int)b.e.ToInt64() == YerelTus.Isaret) return IntPtr.Zero;
            if ((b.f & 0x10) != 0 && b.sc == 0 && b.vk != 0xE7) { sira.Ekle(b.vk, bas); return (IntPtr)1; }
            if (!bas) { basili.Remove(b.vk); if (yerel.TryGetValue(b.vk, out y)) { yerel.Remove(b.vk); return (IntPtr)(y - 1); } }
            else
            {
                if (yerel.TryGetValue(b.vk, out y)) return (IntPtr)(y - 1); // basılı tutuluyor
                bool ct = B(0x11, 0xA2, 0xA3), al = B(0x12, 0xA4, 0xA4), sh = B(0x10, 0xA0, 0xA1); int vk = b.vk;
                if (!basili.Contains(0xA5) && (y = YerelTus.Bak(vk, ct, al, sh, B(0x5B, 0x5C, 0x5C))) != 0) { yerel[vk] = y; if (y == 2) sonra(() => YerelTus.Birlikte(vk, ct, al, sh)); return (IntPtr)(y - 1); }
                basili.Add(vk);
            }
            return CallNextHookEx(h, n, w, l);
        }
    }
}
