using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Sleduje tahanie lavym tlacidlom po prazdnej ploche. Nic neblokuje, plocha sa sprava ako doteraz.</summary>
    class Kreslenie : IDisposable
    {
        public event Action<Rectangle> Tahanie, Hotovo;
        public event Action Zrusene;
        public event Action<Rectangle, int> Oznacene;
        public event Action<Point> Klik;
        readonly Control ui; readonly Native.HookProc proc; readonly IntPtr hook;
        bool drzi, overene, ukazane, posunCaka; Point start, teraz; IntPtr zoznam;

        public Kreslenie(Control ui)
        {
            this.ui = ui; proc = Hook;
            hook = Native.SetWindowsHookEx(14, proc, Native.GetModuleHandle(null), 0);
            if (hook == IntPtr.Zero) throw new InvalidOperationException(Jazyk.T("Sledovanie myši sa nedalo zapnúť."));
        }

        static bool JePlocha(IntPtr h)
        {
            if (h == Native.GetDesktopWindow()) return true;
            string c = Native.ClassOf(h);
            if (c == "Progman" || c == "WorkerW") return true;
            if (c != "SysListView32" && c != "SHELLDLL_DefView") return false;
            string root = Native.ClassOf(Native.GetAncestor(h, 2));
            return root == "Progman" || root == "WorkerW";
        }

        IntPtr Hook(int code, IntPtr w, IntPtr l)
        {
            if (code >= 0)
            {
                var d = (Native.MSLLHOOKSTRUCT)Marshal.PtrToStructure(l, typeof(Native.MSLLHOOKSTRUCT));
                var p = new Point(d.pt.X, d.pt.Y); int m = w.ToInt32();
                if (m == 0x201 || m == 0x204) ui.BeginInvoke(Klik, p);
                if (m == 0x201 && Store.KreslitNaPloche)
                {
                    IntPtr h = Native.WindowFromPoint(d.pt);
                    if (JePlocha(h)) { drzi = true; overene = ukazane = false; start = teraz = p; zoznam = h; ui.BeginInvoke((Action)Over); }
                }
                else if (m == 0x200 && drzi) { teraz = p; if (overene && !posunCaka) { posunCaka = true; ui.BeginInvoke((Action)Posun); } }
                else if (m == 0x202 && drzi) { drzi = false; teraz = p; ui.BeginInvoke((Action)Pusti); }
            }
            return Native.CallNextHookEx(hook, code, w, l);
        }

        // Dotaz na ikonu ide do Prieskumnika, preto nesmie bezat priamo v hooku.
        void Over() { if (Native.IconAt(start)) drzi = false; else overene = true; }

        public static Rectangle Obdlznik(Point a, Point b) { return Rectangle.FromLTRB(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)); }
        static bool Dost(Rectangle r) { return r.Width >= 90 && r.Height >= 70; }

        void Posun()
        {
            posunCaka = false;
            if (!drzi) return;
            Rectangle r = Obdlznik(start, teraz);
            if (Dost(r) && OznacenychIkon() == 0) { ukazane = true; Tahanie(r); } else if (ukazane) { ukazane = false; Zrusene(); }
        }

        void Pusti()
        {
            if (!overene) return;
            overene = false; Rectangle r = Obdlznik(start, teraz);
            int n = OznacenychIkon();
            if (n > 0) { if (ukazane) Zrusene(); if (Math.Max(r.Width, r.Height) > 8) Oznacene(r, n); }
            else if (Dost(r)) Hotovo(r); else if (ukazane) Zrusene();
            ukazane = false;
        }

        // Ak tahanie oznacilo ikony, clovek oznacoval a nekreslil: namiesto nahladu dostane ponuku, co s nimi.
        int OznacenychIkon()
        {
            if (Native.ClassOf(zoznam) != "SysListView32") return 0;
            IntPtr n; Native.SendMessageTimeout(zoznam, 0x1032, IntPtr.Zero, IntPtr.Zero, 2, 150, out n); return n.ToInt32();
        }

        public void Dispose() { Native.UnhookWindowsHookEx(hook); }
    }

    /// <summary>Zatmi obrazovku, aby sa dalo kreslit aj cez ikony: bud pravidelny domcek tahanim, alebo vlastny obrys jednym tahom.</summary>
    class Platno : Form
    {
        public event Action<Rectangle> Tahanie, Hotovo; public event Action<IList<PointF>> Tah, Obrys; public event Action Zaciatok;
        readonly bool volne; readonly List<PointF> body = new List<PointF>();
        Point start; bool drzi; int posledne;
        public Platno(bool volne)
        {
            this.volne = volne;
            FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true; BackColor = Color.Black; Opacity = .35; Cursor = Cursors.Cross; KeyPreview = true; AutoScaleMode = AutoScaleMode.None;
            Bounds = SystemInformation.VirtualScreen;
        }
        protected override void OnShown(EventArgs e) { base.OnShown(e); Bounds = SystemInformation.VirtualScreen; Native.ForceForeground(Handle); }
        protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) { Close(); return; }
            start = Cursor.Position; drzi = true; body.Clear(); body.Add(start);
            if (Zaciatok != null) Zaciatok();
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!drzi) return;
            if (!volne) { Tahanie(Kreslenie.Obdlznik(start, Cursor.Position)); return; }
            Point p = Cursor.Position; PointF q = body[body.Count - 1];
            if (Math.Abs(p.X - q.X) + Math.Abs(p.Y - q.Y) < 3) return;
            body.Add(p);
            if (Environment.TickCount - posledne > 15) { Tah(body); posledne = Environment.TickCount; }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (!drzi) return; drzi = false;
            if (volne) { Obrys(body); return; }
            Rectangle r = Kreslenie.Obdlznik(start, Cursor.Position);
            if (r.Width > 20 && r.Height > 20) { Hide(); Hotovo(r); Close(); }
        }
    }
}
