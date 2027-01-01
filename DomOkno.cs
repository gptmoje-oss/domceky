using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Priesvitne okno s vlastnym obrazom; nekradne fokus ani sa neukazuje v Alt+Tab.</summary>
    class VrstvaOkno : Form
    {
        readonly int extra;
        public VrstvaOkno(int extraStyle) { extra = extraStyle; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None; }
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW | Native.WS_EX_NOACTIVATE | extra; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }
        public void Obraz(Rectangle r, Action<Graphics> draw)
        {
            if (r.Width < 1 || r.Height < 1) return;
            using (var b = new Bitmap(r.Width, r.Height, PixelFormat.Format32bppPArgb))
            {
                using (Graphics g = Graphics.FromImage(b)) draw(g);
                Native.Present(Handle, b, r.Location);
            }
        }
    }

    /// <summary>Jeden domcek na ploche.</summary>
    class DomOkno : VrstvaOkno
    {
        enum Akcia { Nic, Posun, Velkost, Polozka, Vyber }
        public readonly Dom Dom;
        readonly Aplikacia app;
        readonly Dictionary<string, Bitmap> ikony = new Dictionary<string, Bitmap>();
        readonly Timer obnova = new Timer { Interval = 300 };
        FileSystemWatcher watch;
        string[] polozky = new string[0];
        readonly Dictionary<string, string> druhy = new Dictionary<string, string>();
        Rectangle miesto; float s = 1;
        Akcia akcia; Point start, smer; Rectangle startMiesto;
        readonly HashSet<string> vybrane = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        RectangleF ramik;
        Dictionary<string, Point> bunky = new Dictionary<string, Point>();
        static DomOkno zdroj; static string uchopena; // co sa prave taha a odkial
        Point ciel2 = new Point(-1, -1);
        int hover = -1, scroll; bool nadDomom, ciel;

        public DomOkno(Aplikacia app, Dom dom) : base(0)
        {
            this.app = app; Dom = dom; AllowDrop = true; Text = dom.Nazov;
            obnova.Tick += delegate { obnova.Stop(); Nacitaj(); };
        }

        public void Ukaz()
        {
            miesto = NaObrazovku(Dom.Miesto);
            IntPtr progman = Native.FindWindow("Progman", null);
            IntPtr h = Handle;
            if (progman != IntPtr.Zero) Native.SetOwner(h, progman); // vlastnene plochou: prezije Win+D a ostava pod oknami
            s = Native.Scale(h); Bounds = miesto; Show(); s = Native.Scale(h);
            Native.SetWindowPos(h, Native.HWND_BOTTOM, 0, 0, 0, 0, 0x13);
            Sleduj(); Nacitaj();
        }

        public void NaMiesto() { miesto = NaObrazovku(Dom.Miesto); strana = scroll = 0; }
        static Rectangle NaObrazovku(Rectangle r)
        {
            var head = new Rectangle(r.X + r.Width / 4, r.Y, r.Width / 2, 60);
            if (Screen.AllScreens.Any(x => x.WorkingArea.IntersectsWith(head))) return r;
            Rectangle w = Screen.PrimaryScreen.WorkingArea;
            return new Rectangle(w.X + 40, w.Y + 40, Math.Min(r.Width, w.Width - 80), Math.Min(r.Height, w.Height - 80));
        }

        public void Sleduj()
        {
            Nesleduj();
            try
            {
                watch = new FileSystemWatcher(Dom.Cesta) { SynchronizingObject = this, NotifyFilter = NotifyFilters.FileName | NotifyFilters.DirectoryName };
                FileSystemEventHandler h = delegate { Oneskorene(); };
                watch.Created += h; watch.Deleted += h; watch.Renamed += delegate { Oneskorene(); };
                watch.EnableRaisingEvents = true;
            }
            catch (ArgumentException) { }
        }
        public void Nesleduj() { if (watch != null) { watch.Dispose(); watch = null; } }
        void Oneskorene() { if (!IsDisposed) { obnova.Stop(); obnova.Start(); } }

        public void Nacitaj()
        {
            polozky = Store.Polozky(Dom);
            foreach (Bitmap b in ikony.Values) b.Dispose();
            ikony.Clear(); druhy.Clear();
            foreach (string p in polozky)
                if (Directory.Exists(p))
                    try { druhy[p] = ""; Farbenie.Zafarbi(p, Dom.Farba); druhy[p] = Farbenie.Druh(p); }
                    catch (UnauthorizedAccessException) { }
                    catch (IOException) { }
            vybrane.IntersectWith(polozky);
            hover = -1; Prekresli();
        }

        // ---- rozlozenie ----
        float Bunka { get { return 92 * s; } }
        Geometria Geo { get { return Geometria.Pre(Dom.Tvar, miesto.Size, s, Dom.Nazov); } }
        RectangleF Obsah { get { return Geo.Obsah; } }
        int strana;
        int Stran { get { return Geo.Stranky && bunky.Count > 0 ? bunky.Values.Max(b => b.Y) / Geo.Riadky.Count + 1 : 1; } }
        int VRiadku(int y) { Geometria g = Geo; return g.Stranky ? g.Riadky[y % g.Riadky.Count].Length : Stlpce; }
        RectangleF Policko(Point b)
        {
            Geometria g = Geo;
            if (g.Stranky) { int n = g.Riadky.Count; return b.Y / n == strana ? g.Riadky[b.Y % n][b.X] : new RectangleF(-9999, -9999, 1, 1); }
            float sirka = g.Obsah.Width / Stlpce; return new RectangleF(g.Obsah.X + b.X * sirka, g.Obsah.Y + b.Y * Bunka - scroll, sirka, Bunka);
        }
        // Bodky stran su v hlavicke pod nazvom.
        PointF Bodka(int i) { RectangleF t = Geo.Titulok; return new PointF(t.X + t.Width / 2 + (i - (Stran - 1) / 2f) * 12 * s, t.Bottom + 1 * s); }
        int BodkaNa(Point p) { int n = Stran; if (n > 1) for (int i = 0; i < n; i++) { PointF b = Bodka(i); if (Math.Abs(p.X - b.X) <= 6 * s && Math.Abs(p.Y - b.Y) <= 7 * s) return i; } return -1; }
        int Stlpce { get { return Math.Max(1, (int)(Obsah.Width / Bunka)); } }
        int MaxScroll { get { return Geo.Stranky ? 0 : Math.Max(0, (int)Math.Ceiling((bunky.Count == 0 ? 0 : bunky.Values.Max(b => b.Y) + 1) * Bunka - Obsah.Height)); } }
        RectangleF Miesto(int i)
        {
            return Policko(bunky[Path.GetFileName(polozky[i])]);
        }
        Point PolickoNa(Point p)
        {
            Geometria g = Geo; RectangleF o = g.Obsah;
            if (g.Stranky)
            {
                Point naj = Point.Empty; float d = float.MaxValue;
                for (int y = 0; y < g.Riadky.Count; y++) for (int x = 0; x < g.Riadky[y].Length; x++)
                    { RectangleF r = g.Riadky[y][x]; float dx = r.X + r.Width / 2 - p.X, dy = r.Y + r.Height / 2 - p.Y; if (dx * dx + dy * dy < d) { d = dx * dx + dy * dy; naj = new Point(x, strana * g.Riadky.Count + y); } }
                return naj;
            }
            return new Point(Math.Max(0, Math.Min(Stlpce - 1, (int)((p.X - o.X) / (o.Width / Stlpce)))), Math.Max(0, (int)((p.Y - o.Y + scroll) / Bunka)));
        }
        int PolozkaNa(Point p)
        {
            if (!Geo.Stranky && !Obsah.Contains(p)) return -1;
            for (int i = 0; i < polozky.Length; i++) if (Miesto(i).Contains(p)) return i;
            return -1;
        }
        // Okraj ma prednost pred ikonami: v malom domceku lezia aj pod uchytkou a inak by sa uz nedal zvacsit.
        Point Okraj(Point p) { return Tvary.Okraj(Dom.Tvar, miesto.Size, s, p); }
        static Cursor Kurzor(Point o) { return o.X == 0 ? Cursors.SizeNS : o.Y == 0 ? Cursors.SizeWE : o.X == o.Y ? Cursors.SizeNWSE : Cursors.SizeNESW; }

        public void Prekresli()
        {
            if (IsDisposed) return;
            bunky = Rozlozenie.Vypocitaj(polozky.Select(Path.GetFileName), Dom.Policka, VRiadku); strana = Math.Max(0, Math.Min(strana, Stran - 1));
            scroll = Math.Max(0, Math.Min(scroll, MaxScroll));
            Obraz(miesto, Kresli);
        }

        void Kresli(Graphics g)
        {
            Tvary.Kresli(g, Dom.Tvar, Dom.Nazov, Dom.Farba, miesto.Size, s, ciel, Store.Priehladnost);
            bool obrys = Store.Priehladnost > 0; RectangleF o = Obsah; Color text = Store.Priehladnost == 2 ? Color.White : Farby.Mix(Dom.Farba, Color.Black, .78f);
            using (var f = new Font("Segoe UI", 12 * s, GraphicsUnit.Pixel))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.LineLimit })
            {
                GraphicsState st = g.Save(); float k = Geo.K; if (!Geo.Stranky) g.SetClip(o);
                if (polozky.Length == 0) { sf.LineAlignment = StringAlignment.Center; Tvary.Text(g, Jazyk.T("Pretiahni sem priečinky"), f, sf, o, text, s, obrys); sf.LineAlignment = StringAlignment.Near; }
                if (ciel && ciel2.X >= 0)
                {
                    RectangleF cr = Policko(ciel2);
                    using (var cp = new Pen(Farby.Mix(Dom.Farba, Color.Black, .25f), 2 * s) { DashStyle = DashStyle.Dash })
                    using (GraphicsPath p = Tvary.Zaoblene(RectangleF.Inflate(cr, -3 * s, -2 * s), 6 * s)) g.DrawPath(cp, p);
                }
                for (int i = 0; i < polozky.Length; i++)
                {
                    RectangleF r = Miesto(i);
                    if (Geo.Stranky ? r.X < -9000 : r.Bottom < o.Y || r.Y > o.Bottom) continue;
                    bool vyb = vybrane.Contains(polozky[i]);
                    if (i == hover || vyb) using (var hb = new SolidBrush(Color.FromArgb(vyb ? 130 : 70, Dom.Farba))) using (GraphicsPath hp = Tvary.Zaoblene(RectangleF.Inflate(r, -2 * s, -1 * s), 6 * s)) g.FillPath(hb, hp);
                    float ik = 48 * s * k; var ir = new RectangleF(r.X + (r.Width - ik) / 2, r.Y + 3 * s, ik, ik);
                    string druh; if (druhy.TryGetValue(polozky[i], out druh)) Farbenie.KresliPriecinok(g, ir, Dom.Farba, druh);
                    else { g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.DrawImage(Ikona(polozky[i], (int)ik), ir); }
                    string n = Path.GetFileName(polozky[i]); if (n.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".url", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
                    Tvary.Text(g, n, f, sf, new RectangleF(r.X + 3 * s, r.Y + ik + 5 * s, r.Width - 6 * s, k < 1 ? r.Height - ik - 5 * s : 34 * s), text, s, obrys);
                }
                if (akcia == Akcia.Vyber)
                    using (var rb = new SolidBrush(Color.FromArgb(50, Dom.Farba))) using (var rp = new Pen(Farby.Mix(Dom.Farba, Color.Black, .25f), s))
                    { g.FillRectangle(rb, ramik); g.DrawRectangle(rp, ramik.X, ramik.Y, ramik.Width, ramik.Height); }
                g.Restore(st);
                if (Stran > 1)
                    for (int i = 0; i < Stran; i++) using (var b = new SolidBrush(Color.FromArgb(i == strana ? 255 : 110, Store.Priehladnost == 2 ? Color.White : Farby.TextNa(Dom.Farba))))
                        { PointF q = Bodka(i); float v = (i == strana ? 3.2f : 2.6f) * s; g.FillEllipse(b, q.X - v, q.Y - v, 2 * v, 2 * v); }
                if (MaxScroll > 0)
                {
                    float total = MaxScroll + o.Height, h = Math.Max(18 * s, o.Height * o.Height / total), y = o.Y + (o.Height - h) * scroll / MaxScroll;
                    using (var sb = new SolidBrush(Color.FromArgb(130, Dom.Farba))) using (GraphicsPath p = Tvary.Zaoblene(new RectangleF(o.Right + 2 * s, y, 4 * s, h), 2 * s)) g.FillPath(sb, p);
                }
            }
            if (nadDomom)
            {
                PointF u = Tvary.Uchytka(Dom.Tvar, miesto.Size, s);
                using (var b = new SolidBrush(Color.FromArgb(215, Farby.Mix(Dom.Farba, Color.White, .8f)))) g.FillEllipse(b, u.X - 10 * s, u.Y - 10 * s, 20 * s, 20 * s);
                using (var p = new Pen(Farby.Mix(Dom.Farba, Color.Black, .25f), 2 * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                { g.DrawLine(p, u.X - 6 * s, u.Y + 6 * s, u.X + 6 * s, u.Y - 6 * s); g.DrawLine(p, u.X, u.Y + 6 * s, u.X + 6 * s, u.Y); }
            }
        }

        Bitmap Ikona(string p, int px) { Bitmap b; if (!ikony.TryGetValue(p, out b)) ikony[p] = b = Native.ShellImage(p, px); return b; }

        // ---- mys ----
        protected override void OnMouseDown(MouseEventArgs e)
        {
            start = Cursor.Position; startMiesto = miesto;
            if (e.Button != MouseButtons.Left) return;
            int bodka = BodkaNa(e.Location); if (bodka >= 0) { strana = bodka; akcia = Akcia.Nic; Prekresli(); return; }
            smer = Okraj(e.Location); hover = smer.IsEmpty ? PolozkaNa(e.Location) : -1;
            akcia = !smer.IsEmpty ? Akcia.Velkost : hover >= 0 ? Akcia.Polozka : e.Y < Geo.Hlava ? Akcia.Posun : Akcia.Vyber;
            bool ctrl = Native.Ctrl;
            if (akcia == Akcia.Vyber) { if (!ctrl) vybrane.Clear(); ramik = RectangleF.Empty; }
            if (akcia == Akcia.Polozka)
            {
                string p = polozky[hover];
                if (ctrl) { if (!vybrane.Remove(p)) vybrane.Add(p); if (!vybrane.Contains(p)) akcia = Akcia.Nic; }
                else if (!vybrane.Contains(p)) { vybrane.Clear(); vybrane.Add(p); }
            }
            Prekresli();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point c = Cursor.Position; int dx = c.X - start.X, dy = c.Y - start.Y;
            if (akcia == Akcia.Posun) { miesto = new Rectangle(startMiesto.X + dx, startMiesto.Y + dy, startMiesto.Width, startMiesto.Height); Prekresli(); return; }
            if (akcia == Akcia.Velkost) { miesto = Tvary.Zmen(startMiesto, smer, dx, dy, Min(s)); Prekresli(); return; }
            if (akcia == Akcia.Vyber)
            {
                Point z = new Point(start.X - miesto.X, start.Y - miesto.Y); ramik = Kreslenie.Obdlznik(z, e.Location);
                if (!Native.Ctrl) vybrane.Clear();
                for (int i = 0; i < polozky.Length; i++) if (ramik.IntersectsWith(RectangleF.Inflate(Miesto(i), -14 * s, -6 * s))) vybrane.Add(polozky[i]);
                Prekresli(); return;
            }
            if (akcia == Akcia.Polozka)
            {
                if (Math.Abs(dx) < SystemInformation.DragSize.Width && Math.Abs(dy) < SystemInformation.DragSize.Height || hover < 0) return;
                akcia = Akcia.Nic; uchopena = Path.GetFileName(polozky[hover]); VytiahniVon(vybrane.ToArray()); return;
            }
            Point okraj = Okraj(e.Location); int h = okraj.IsEmpty ? PolozkaNa(e.Location) : -1;
            Cursor = !okraj.IsEmpty ? Kurzor(okraj) : h < 0 && e.Y < Geo.Hlava ? Cursors.SizeAll : Cursors.Default;
            if (h != hover || !nadDomom) { hover = h; nadDomom = true; Prekresli(); }
        }

        public static Size Min(float s) { return new Size((int)(170 * s), (int)(170 * s)); }

        void VytiahniVon(string[] paths)
        {
            var list = new StringCollection(); list.AddRange(paths);
            var data = new DataObject(); data.SetFileDropList(list);
            data.SetData("Preferred DropEffect", new MemoryStream(new byte[] { 2, 0, 0, 0 }));
            zdroj = this;
            try { DoDragDrop(data, DragDropEffects.Move | DragDropEffects.Copy); } finally { zdroj = null; }
            Oneskorene(); app.SkontrolujPlochu();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool zmena = akcia == Akcia.Posun || akcia == Akcia.Velkost, ramikoval = akcia == Akcia.Vyber, klik = akcia == Akcia.Polozka && hover >= 0 && !Native.Ctrl;
            akcia = Akcia.Nic;
            if (klik) { string p = polozky[hover]; vybrane.Clear(); vybrane.Add(p); }
            if (ramikoval || klik) Prekresli();
            if (zmena && miesto != startMiesto) { Dom.Miesto = miesto; Store.Save(); s = Native.Scale(Handle); Prekresli(); }
            if (e.Button == MouseButtons.Right) Ponuka(PolozkaNa(e.Location));
        }
        protected override void OnMouseLeave(EventArgs e) { if (akcia == Akcia.Nic) { hover = -1; nadDomom = false; Prekresli(); } }
        protected override void OnMouseWheel(MouseEventArgs e) {
            if (Geo.Stranky) { koliesko += e.Delta; if (Math.Abs(koliesko) < 120) return; strana -= Math.Sign(koliesko); koliesko = 0; }
            else scroll -= (int)(e.Delta / 120f * Bunka / 2);
            Prekresli();
        }
        int koliesko;
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            int i = PolozkaNa(e.Location); akcia = Akcia.Nic;
            if (i >= 0) Otvor(polozky[i]); else if (e.Y < Geo.Hlava) app.Uprav(this);
        }
        void Otvor(string p) { app.Skus(delegate { Process.Start(new ProcessStartInfo(p) { UseShellExecute = true }); }); }

        void Ponuka(int i)
        {
            var m = new ContextMenuStrip();
            if (i >= 0)
            {
                string p = polozky[i];
                if (!vybrane.Contains(p)) { vybrane.Clear(); vybrane.Add(p); Prekresli(); }
                string[] v = vybrane.ToArray();
                if (v.Length == 1) m.Items.Add(Jazyk.T("Otvoriť"), null, delegate { Otvor(p); });
                string[] foldre = v.Where(druhy.ContainsKey).ToArray();
                if (foldre.Length > 0)
                {
                    int px = (int)(20 * s); m.ImageScalingSize = new Size(px, px);
                    var oznac = new ToolStripMenuItem(Jazyk.T("Označiť ako")); oznac.DropDown.ImageScalingSize = m.ImageScalingSize;
                    for (int j = 0; j < Farbenie.Druhy.Length; j++)
                    {
                        string druh = Farbenie.Druhy[j]; var obr = new Bitmap(px, px, PixelFormat.Format32bppPArgb);
                        using (Graphics g = Graphics.FromImage(obr)) Farbenie.KresliPriecinok(g, new RectangleF(0, 0, px, px), Dom.Farba, druh);
                        oznac.DropDownItems.Add(Jazyk.T(Farbenie.NazvyDruhov[j]), obr, delegate { foreach (string q in foldre) app.Skus(delegate { Farbenie.Zafarbi(q, Dom.Farba, druh); }); Nacitaj(); });
                    }
                    m.Items.Add(oznac);
                }
                if (v.Length == 1) m.Items.Add(Jazyk.T("Premenovať…"), null, delegate { Premenuj(p); });
                if (v.Length == 1) m.Items.Add(Jazyk.T("Ukázať v Prieskumníkovi"), null, delegate { Process.Start("explorer.exe", "/select,\"" + p + "\""); });
                m.Items.Add(v.Length == 1 ? Jazyk.T("Vrátiť tam, kde bol") : Jazyk.T("Vrátiť označené ({0}) tam, kde boli", v.Length), null, delegate { foreach (string q in v) { string n = Path.GetFileName(q); app.Skus(delegate { Store.Vrat(Dom, n); }); } Nacitaj(); });
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(v.Length == 1 ? Jazyk.T("Odstrániť do Koša") : Jazyk.T("Odstrániť označené ({0}) do Koša", v.Length), null, delegate { app.Skus(delegate { Store.DoKosa(v); }); Nacitaj(); });
            }
            else
            {
                m.Items.Add(Jazyk.T("Upraviť názov, farbu a tvar…"), null, delegate { app.Uprav(this); });
                if (Dom.Policka.Count > 0) m.Items.Add(Jazyk.T("Zoradiť podľa názvu"), null, delegate { Dom.Policka.Clear(); Store.Save(); Prekresli(); });
                m.Items.Add(app.PonukaPriehladnosti());
                m.Items.Add(Jazyk.T("Otvoriť v Prieskumníkovi"), null, delegate { Otvor(Dom.Cesta); });
                m.Items.Add(new ToolStripSeparator());
                m.Items.Add(Jazyk.T("Zrušiť domček…"), null, delegate { app.Zrus(this); });
            }
            m.Closed += delegate { Native.SetWindowPos(Handle, Native.HWND_BOTTOM, 0, 0, 0, 0, 0x13); BeginInvoke((Action)m.Dispose); };
            Native.ForceForeground(Handle); // inak by sa menu nezavrelo kliknutim vedla
            m.Show(Cursor.Position);
        }

        // ---- vkladanie ----
        protected override void OnDragEnter(DragEventArgs e) { OnDragOver(e); if (e.Effect != DragDropEffects.None) { ciel = true; Prekresli(); } }
        protected override void OnDragOver(DragEventArgs e)
        {
            Povol(e); if (e.Effect == DragDropEffects.None) return;
            Point p = new Point(e.X - miesto.X, e.Y - miesto.Y); RectangleF o = Obsah; int stary = scroll;
            if (p.Y > o.Bottom - 14 * s) scroll += (int)(5 * s); else if (p.Y < o.Y + 10 * s) scroll -= (int)(5 * s);
            scroll = Math.Max(0, Math.Min(scroll, MaxScroll));
            int bodka = BodkaNa(p); if (bodka >= 0 && bodka != strana) { strana = bodka; ciel2 = new Point(-1, -1); } // tahanim nad bodku sa prejde na inu stranu
            Point b = PolickoNa(p); if (b != ciel2 || scroll != stary) { ciel2 = b; Prekresli(); }
        }
        static void Povol(DragEventArgs e) { e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) && (e.AllowedEffect & DragDropEffects.Move) != 0 ? DragDropEffects.Move : DragDropEffects.None; }
        protected override void OnDragLeave(EventArgs e) { ciel = false; ciel2 = new Point(-1, -1); Prekresli(); }
        protected override void OnDragDrop(DragEventArgs e)
        {
            var paths = e.Data.GetData(DataFormats.FileDrop) as string[];
            e.Effect = DragDropEffects.None; // presun robime sami; zdroj uz nesmie nic mazat
            Point kam = PolickoNa(new Point(e.X - miesto.X, e.Y - miesto.Y)); ciel = false; ciel2 = new Point(-1, -1);
            if (zdroj == this) { Usporiadaj(vybrane.Select(Path.GetFileName).ToArray(), uchopena, kam); return; }
            Prekresli();
            if (paths != null) BeginInvoke((Action)delegate { Prijmi(paths, kam); });
        }

        void Usporiadaj(string[] mena, string drzana, Point kam)
        {
            mena = mena.Where(bunky.ContainsKey).ToArray();
            if (mena.Length > 0 && bunky.ContainsKey(drzana)) { Dom.Policka = Rozlozenie.Presun(bunky, mena, drzana, kam, VRiadku); Store.Save(); }
            Prekresli();
        }

        /// <summary>Veci zvonka pristanu tam, kde ich clovek pustil; co uz v domceku je, sa nepohne.</summary>
        void Prijmi(string[] paths, Point kam)
        {
            var pred = new Dictionary<string, Point>(bunky, StringComparer.OrdinalIgnoreCase);
            app.Vloz(this, paths);
            string[] nove = polozky.Select(Path.GetFileName).Where(n => !pred.ContainsKey(n)).ToArray();
            if (nove.Length == 0) return;
            var plne = new HashSet<Point>(pred.Values);
            foreach (string n in nove) { Point p = Rozlozenie.Volne(plne, kam, VRiadku); plne.Add(p); pred[n] = p; }
            if (Geo.Stranky) strana = pred[nove[nove.Length - 1]].Y / Geo.Riadky.Count; // ukaz stranu, kam prave pribudli
            Dom.Policka = pred; Store.Save(); Prekresli();
        }

        void Premenuj(string path)
        {
            string n = Path.GetFileName(path), ext = Path.GetExtension(n); bool dir = Directory.Exists(path);
            bool skryta = !dir && (ext.Equals(".lnk", StringComparison.OrdinalIgnoreCase) || ext.Equals(".url", StringComparison.OrdinalIgnoreCase));
            string zobraz = skryta ? Path.GetFileNameWithoutExtension(n) : n;
            using (var f = new NoveMeno(zobraz, dir || skryta ? zobraz.Length : Path.GetFileNameWithoutExtension(n).Length, s))
            {
                f.Location = PanelDomceka.Vedla(new Rectangle(Cursor.Position, new Size(1, 1)), f.Size);
                if (f.ShowDialog() == DialogResult.OK) app.Skus(delegate { Store.Premenuj(Dom, n, skryta ? f.Meno + ext : f.Meno); });
            }
            Nacitaj();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == Native.WM_WINDOWPOSCHANGING)
            {
                var w = (Native.WINDOWPOS)Marshal.PtrToStructure(m.LParam, typeof(Native.WINDOWPOS));
                if ((w.flags & 4) == 0) { w.after = Native.HWND_BOTTOM; Marshal.StructureToPtr(w, m.LParam, false); }
            }
            else if (m.Msg == Native.WM_MOUSEACTIVATE) { m.Result = new IntPtr(3); return; }
            else if (m.Msg == Native.WM_DPICHANGED) { if (akcia == Akcia.Nic) { s = Native.Scale(Handle); Prekresli(); } return; }
            base.WndProc(ref m);
        }

        protected override void Dispose(bool d)
        {
            if (d) { Nesleduj(); obnova.Dispose(); foreach (Bitmap b in ikony.Values) b.Dispose(); ikony.Clear(); }
            base.Dispose(d);
        }
    }
}
