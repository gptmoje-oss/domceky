using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Domčeky")]
[assembly: AssemblyVersion("1.0.0.0")]

namespace Domceky
{
    /// <summary>Skryte okno, ktore drzi vsetko pokope: ikonu pri hodinach, domceky a kreslenie.</summary>
    class Aplikacia : Form
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        readonly List<DomOkno> okna = new List<DomOkno>();
        readonly NotifyIcon tray = new NotifyIcon();
        readonly System.Windows.Forms.Timer plochaTimer = new System.Windows.Forms.Timer { Interval = 800 }, restartTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        readonly int taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        Kreslenie kreslenie; VrstvaOkno nahlad; FileSystemWatcher plocha; PanelDomceka panel; PonukaVyberu ponuka;
        Color poslednaFarba = ColorTranslator.FromHtml(Farby.Paleta[5]); string poslednyTvar = "dom";

        public Aplikacia()
        {
            ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.None; Text = "Domčeky";
            IntPtr h = Handle; // okno ostava skryte, ale potrebuje handle pre spravy
            Store.Load();
            foreach (Dom d in Store.Domy) Pridaj(d);
            kreslenie = new Kreslenie(this);
            kreslenie.Tahanie += Nahlad; kreslenie.Zrusene += SkryNahlad; kreslenie.Hotovo += r => Vytvor(r, null);
            kreslenie.Oznacene += PonukniVyber; kreslenie.Klik += p => { if (ponuka != null && !ponuka.Bounds.Contains(p)) ZavriPonuku(); };

            var bmp = new Bitmap(32, 32); using (Graphics g = Graphics.FromImage(bmp)) Tvary.Kresli(g, "dom", "", poslednaFarba, new SizeF(32, 32), .7f, false, 0);
            tray.Icon = Icon.FromHandle(bmp.GetHicon()); tray.Text = "Domčeky"; tray.ContextMenuStrip = Ponuka(); tray.Visible = true;
            tray.DoubleClick += delegate { KresliNaPlatno(); };
            if (Store.Domy.Count == 0) BeginInvoke((Action)delegate
            {
                // Appka nema hlavne okno; bez tejto spravy to pri prvom spusteni vyzera, ze sa nic nestalo.
                if (MessageBox.Show(Jazyk.T("Domčeky bežia. Ich ikonu nájdeš vpravo dole pri hodinách, niekedy je schovaná pod šípkou ^.\n\nNový domček nakreslíš potiahnutím myši po prázdnej ploche.\n\nChceš hneď teraz nakresliť prvý?"), "Domčeky", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) KresliNaPlatno();
            });

            plochaTimer.Tick += delegate { plochaTimer.Stop(); OdfarbiPlochu(); };
            restartTimer.Tick += delegate { restartTimer.Stop(); Obnov(); };
            plocha = new FileSystemWatcher(Store.Desktop) { SynchronizingObject = this, NotifyFilter = NotifyFilters.DirectoryName };
            plocha.Created += delegate { SkontrolujPlochu(); }; plocha.EnableRaisingEvents = true;
            SystemEvents.DisplaySettingsChanged += DisplejSaZmenil;
            SkontrolujPlochu();
            if (Store.Domy.Count > 0) BeginInvoke((Action)SpytajSaNaSpustanie);
        }

        static bool SpustatSWindows
        {
            get { using (RegistryKey r = Registry.CurrentUser.OpenSubKey(RunKey)) return r != null && r.GetValue("Domceky") != null; }
            set { using (RegistryKey r = Registry.CurrentUser.CreateSubKey(RunKey)) if (value) r.SetValue("Domceky", "\"" + Application.ExecutablePath + "\""); else r.DeleteValue("Domceky", false); }
        }

        /// <summary>Bez spustania s Windows domceky po restarte zmiznu z plochy a vyzera to ako strata dat. Preto sa na to raz spytame.</summary>
        void SpytajSaNaSpustanie()
        {
            if (Store.SpustanieSpytane || Store.Domy.Count == 0) return;
            if (SpustatSWindows) { Store.SpustanieSpytane = true; Store.Save(); return; }
            DialogResult d = MessageBox.Show(Jazyk.T("Majú sa Domčeky spúšťať spolu s Windows?\n\nAk nie, po reštarte domčeky na ploche neuvidíš, kým appku nespustíš. Ich obsah ostáva v priečinku {0}.\n\nZmeniť to môžeš v ponuke pri hodinách.", Store.Root), "Domčeky", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            Skus(delegate { if (d == DialogResult.Yes) SpustatSWindows = true; }); Store.SpustanieSpytane = true; Store.Save();
        }

        protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }

        ContextMenuStrip Ponuka()
        {
            var m = new ContextMenuStrip();
            m.Items.Add(Jazyk.T("Nakresliť nový domček"), null, delegate { KresliNaPlatno(); });
            m.Items.Add(Jazyk.T("Nakresliť vlastný tvar"), null, delegate { KresliVlastny(); });
            var k = new ToolStripMenuItem(Jazyk.T("Kresliť ťahaním po ploche")) { CheckOnClick = true, Checked = Store.KreslitNaPloche };
            k.Click += delegate { Store.KreslitNaPloche = k.Checked; Store.Save(); }; m.Items.Add(k);
            m.Items.Add(PonukaPriehladnosti());
            var a = new ToolStripMenuItem(Jazyk.T("Spúšťať s Windows")) { CheckOnClick = true };
            a.Click += delegate { Skus(delegate { SpustatSWindows = a.Checked; }); Store.SpustanieSpytane = true; Store.Save(); };
            m.Opening += delegate { a.Checked = SpustatSWindows; };
            m.Items.Add(a);
            var j = new ToolStripMenuItem(Jazyk.Kod == "en" ? "Language" : Jazyk.T("Jazyk") + " (Language)");
            for (int i = 0; i < Jazyk.Kody.Length; i++)
            {
                string kod = Jazyk.Kody[i];
                j.DropDownItems.Add(new ToolStripMenuItem(Jazyk.Mena[i], null, delegate { Jazyk.Nastav(kod); Store.Save(); BeginInvoke((Action)delegate { tray.ContextMenuStrip = Ponuka(); foreach (DomOkno o in okna) o.Prekresli(); }); }) { Checked = Jazyk.Kod == kod });
            }
            m.Items.Add(j);
            m.Items.Add(Jazyk.T("Otvoriť priečinok s domčekmi"), null, delegate { Process.Start(new ProcessStartInfo(Store.Root) { UseShellExecute = true }); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add(Jazyk.T("Ukončiť"), null, delegate { tray.Visible = false; Application.Exit(); });
            return m;
        }

        /// <summary>Spolocna pre vsetky domceky; rovnaka ponuka je pri hodinach aj na domceku.</summary>
        public ToolStripMenuItem PonukaPriehladnosti()
        {
            var r = new ToolStripMenuItem(Jazyk.T("Priehľadnosť domčekov")); string[] n = { "Plné", "Polopriesvitné", "Sklo" };
            for (int i = 0; i < n.Length; i++)
            {
                int v = i; var p = new ToolStripMenuItem(Jazyk.T(n[i])) { Checked = Store.Priehladnost == v };
                p.Click += delegate { Store.Priehladnost = v; Store.Save(); foreach (DomOkno o in okna) o.Prekresli(); }; r.DropDownItems.Add(p);
            }
            r.DropDownOpening += delegate { for (int i = 0; i < n.Length; i++) ((ToolStripMenuItem)r.DropDownItems[i]).Checked = Store.Priehladnost == i; };
            return r;
        }

        void Pridaj(Dom d) { var o = new DomOkno(this, d); okna.Add(o); o.Ukaz(); }
        public void ObnovVsetky() { foreach (DomOkno o in okna) o.Nacitaj(); }
        void Obnov() { foreach (DomOkno o in okna) o.Dispose(); okna.Clear(); foreach (Dom d in Store.Domy) Pridaj(d); }
        void DisplejSaZmenil(object o, EventArgs e) { BeginInvoke((Action)delegate { restartTimer.Stop(); restartTimer.Start(); }); }

        // ---- novy domcek ----
        void Nahlad(Rectangle r) { Nahlad(r, Jazyk.T("Nový domček"), poslednaFarba, poslednyTvar); }
        void Nahlad(Rectangle r, string nazov, Color c, string tvar)
        {
            Vrstva();
            float s = Native.Scale(nahlad.Handle);
            nahlad.Obraz(r, g => Tvary.Kresli(g, tvar, nazov, c, r.Size, s, true, Store.Priehladnost));
        }
        void Vrstva() { if (nahlad == null) { nahlad = new VrstvaOkno(Native.WS_EX_TRANSPARENT) { TopMost = true }; IntPtr h = nahlad.Handle; nahlad.Show(); } }
        void SkryNahlad() { if (nahlad != null) { nahlad.Dispose(); nahlad = null; } }

        void KresliNaPlatno()
        {
            if (panel != null) { panel.Activate(); return; }
            var p = new Platno(false); p.Tahanie += Nahlad; p.Hotovo += r => Vytvor(r, null); p.FormClosed += delegate { if (panel == null) SkryNahlad(); }; p.Show();
        }

        // ---- hromadne vkladanie oznacenych ikon ----
        void ZavriPonuku() { if (ponuka != null) { ponuka.Dispose(); ponuka = null; } }

        void PonukniVyber(Rectangle r, int pocet)
        {
            ZavriPonuku(); if (panel != null) return;
            var p = new PonukaVyberu(pocet, Store.Domy, Native.Scale(Handle));
            // Cesty sa citaju az pri volbe, aby platilo to, co je oznacene v tej chvili.
            p.Novy += delegate { ZOznacenych(c => Vytvor(r, c)); };
            p.DoDomu += d => ZOznacenych(c => Vloz(okna.First(o => o.Dom == d), c));
            Rectangle w = Screen.FromRectangle(r).WorkingArea; Point m = Cursor.Position;
            p.Location = new Point(Math.Max(w.X, Math.Min(m.X + 14, w.Right - p.Width)), Math.Max(w.Y, Math.Min(m.Y + 14, w.Bottom - p.Height)));
            ponuka = p; p.Show();
        }

        void ZOznacenych(Action<string[]> co)
        {
            BeginInvoke((Action)delegate
            {
                ZavriPonuku();
                Skus(delegate
                {
                    string[] c = VyberPlochy.Cesty().ToArray();
                    if (c.Length == 0) Sprava(Jazyk.T("Medzi označenými ikonami nie je nič, čo sa dá presunúť. Tento počítač, Kôš a samotné Domčeky ostávajú na ploche.")); else co(c);
                });
            });
        }

        public void Vloz(DomOkno o, string[] cesty)
        {
            var chyby = new List<string>();
            foreach (string p in cesty)
                try { Store.Vloz(o.Dom, p); }
                catch (OdmietnuteException x) { chyby.Add(x.Message); }
                catch (UnauthorizedAccessException) { chyby.Add(Jazyk.T("„{0}“ sa nedá presunúť: chýbajú práva alebo ho používa iný program.", Path.GetFileName(p))); }
                catch (IOException) { chyby.Add(Jazyk.T("„{0}“ sa nedá presunúť: asi je v ňom niečo otvorené. Zavri to a skús znova.", Path.GetFileName(p))); }
            ObnovVsetky();
            if (chyby.Count > 8) { int viac = chyby.Count - 8; chyby.RemoveRange(8, viac); chyby.Add(Jazyk.T("…a ďalšie: {0}", viac)); }
            if (chyby.Count > 0) Sprava((cesty.Length > 1 ? Jazyk.T("Ostatné sú v domčeku, toto ostalo na mieste:") + "\n\n" : "") + string.Join("\n\n", chyby.ToArray()));
        }

        void Vytvor(Rectangle r, string[] obsah) { Vytvor(r, obsah, poslednyTvar); }
        void Vytvor(Rectangle r, string[] obsah, string tvarNaZaciatok)
        {
            if (panel != null) { panel.Close(); }
            float s = Native.Scale(Handle); Size min = DomOkno.Min(s);
            r.Size = new Size(Math.Max(r.Width, min.Width), Math.Max(r.Height, min.Height));
            Otvor(new PanelDomceka(Jazyk.T("Nový domček"), Jazyk.T("Vytvoriť"), "", poslednaFarba, tvarNaZaciatok, s, true), r, obsah == null ? 0 : obsah.Length, delegate(PanelDomceka p)
            {
                Dom d = Store.Novy(p.Nazov, p.Farba, p.Tvar, p.Miesto); poslednaFarba = p.Farba; if (Tvary.Pravidelny(p.Tvar)) poslednyTvar = p.Tvar; Pridaj(d);
                if (obsah != null) Vloz(okna[okna.Count - 1], obsah);
                BeginInvoke((Action)SpytajSaNaSpustanie);
            });
        }

        // Zvacsi domcek, aby sa doň zmestilo n poloziek (kym staci obrazovka; potom sa roluje alebo listuje).
        static Rectangle PreObsah(Rectangle r, int n, float s, string tvar)
        {
            Rectangle w = Screen.FromRectangle(r).WorkingArea; float pomer = r.Width / (float)r.Height;
            for (int i = 0; i < 200 && Zmesti(tvar, r.Size, s) < n; i++)
            {
                int krok = (int)(20 * s); bool sirka = r.Width + krok <= w.Width * .85f, vyska = r.Height + krok <= w.Height * .85f;
                if (!sirka && !vyska) break;
                if (sirka && (!vyska || r.Width <= r.Height * Math.Max(.8f, Math.Min(1.6f, pomer)))) r.Width += krok; else r.Height += krok;
            }
            r.X = Math.Max(w.X, Math.Min(r.X, w.Right - r.Width)); r.Y = Math.Max(w.Y, Math.Min(r.Y, w.Bottom - r.Height));
            return r;
        }
        static int Zmesti(string tvar, Size z, float s)
        {
            Geometria g = Geometria.Pre(tvar, z, s, ""); if (g.Stranky) return g.K < 1 ? 0 : g.NaStranu;
            return Math.Max(1, (int)(g.Obsah.Width / (92 * s))) * (int)(g.Obsah.Height / (92 * s));
        }

        public void Uprav(DomOkno o)
        {
            if (panel != null) panel.Close();
            Dom d = o.Dom;
            Otvor(new PanelDomceka(Jazyk.T("Upraviť domček"), Jazyk.T("Uložiť"), d.Nazov, d.Farba, d.Tvar, Native.Scale(o.Handle), false), d.Miesto, Store.Polozky(d).Length, delegate(PanelDomceka p)
            {
                o.Nesleduj(); // otvorene sledovanie by zablokovalo premenovanie priecinka
                try { Store.Uprav(d, p.Nazov, p.Farba, p.Tvar, p.Miesto); } finally { o.Sleduj(); o.NaMiesto(); o.Nacitaj(); }
            });
        }

        /// <summary>n je pocet poloziek, ktore v domceku budu; po zmene tvaru sa domcek podla neho zvacsi, co hned vidno v nahlade.</summary>
        void Otvor(PanelDomceka p, Rectangle r, int n, Action<PanelDomceka> hotovo)
        {
            float s = Native.Scale(Handle); string tvar = p.Tvar;
            panel = p; p.Miesto = p.JeNovy ? PreObsah(r, n, s, tvar) : r; p.Location = PanelDomceka.Vedla(p.Miesto, p.Size);
            Action ukaz = delegate
            {
                if (p.Tvar != tvar) { tvar = p.Tvar; p.Miesto = PreObsah(r, n, s, tvar); }
                Nahlad(p.Miesto, p.Nazov == "" ? Jazyk.T("Nový domček") : p.Nazov, p.Farba, p.Tvar);
            };
            p.Zmena += ukaz;
            p.KreslitVlastny += delegate
            {
                p.Kresli = true; p.Hide(); SkryNahlad();
                VlastnyTvar(p.Farba, s, delegate(string t, Rectangle kde)
                {
                    p.Kresli = false;
                    if (t != null) { Size min = DomOkno.Min(s); kde.Size = new Size(Math.Max(kde.Width, min.Width), Math.Max(kde.Height, min.Height)); r = kde; tvar = null; p.Tvar = t; }
                    ukaz(); p.Location = PanelDomceka.Vedla(p.Miesto, p.Size); p.Show(); p.Nastav(p.Tvar); Native.ForceForeground(p.Handle);
                });
            };
            p.FormClosed += delegate
            {
                bool ok = p.DialogResult == DialogResult.OK; panel = null; SkryNahlad();
                if (ok) Skus(delegate { hotovo(p); });
                if (p.IsHandleCreated) p.BeginInvoke((Action)p.Dispose);
            };
            ukaz(); p.Show();
        }

        /// <summary>Kreslenie obrysu jednym tahom. Uz pocas tahu vidno vyhladeny a uzavrety utvar; null znamena zrusene.</summary>
        void VlastnyTvar(Color c, float s, Action<string, Rectangle> hotovo)
        {
            var p = new Platno(true); string vysledok = null; var kde = Rectangle.Empty;
            p.Zaciatok += SkryNahlad; // klik zdvihne platno nad nahlad, prvy pohyb ho vytvori znova navrchu
            p.Tah += b => NahladTahu(b, c, s);
            p.Obrys += delegate(IList<PointF> b)
            {
                RectangleF r; vysledok = VolnyTvar.ZTahu(b, out r);
                if (vysledok == null) { Napoveda(Jazyk.T("To bolo príliš malé. Obtiahni väčší tvar jedným ťahom."), s); return; }
                kde = Rectangle.Round(r); p.Close();
            };
            p.FormClosed += delegate { SkryNahlad(); BeginInvoke((Action)p.Dispose); hotovo(vysledok, kde); };
            p.Shown += delegate { BeginInvoke((Action)delegate { if (!p.IsDisposed && p.Visible) Napoveda(Jazyk.T("Nakresli obrys jedným ťahom, uzavrie sa sám. Esc zruší."), s); }); };
            p.Show();
        }

        void KresliVlastny()
        {
            if (panel != null) { panel.Activate(); return; }
            VlastnyTvar(poslednaFarba, Native.Scale(Handle), (t, r) => { if (t != null) Vytvor(r, null, t); });
        }

        void NahladTahu(IList<PointF> b, Color c, float s)
        {
            Vrstva(); float x0 = b.Min(q => q.X), y0 = b.Min(q => q.Y); int o = (int)(14 * s);
            var r = new Rectangle((int)x0 - o, (int)y0 - o, (int)(b.Max(q => q.X) - x0) + 2 * o, (int)(b.Max(q => q.Y) - y0) + 2 * o);
            RectangleF kde; string t = VolnyTvar.ZTahu(b, out kde); PointF[] ciara = b.Select(q => new PointF(q.X - r.X, q.Y - r.Y)).ToArray();
            nahlad.Obraz(r, delegate(Graphics g)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                if (t != null)
                    using (var p = Tvary.Obrys(t, kde.Size, s)) using (var vypln = new SolidBrush(Color.FromArgb(150, Farby.Mix(c, Color.White, .55f)))) using (var pero = new Pen(c, 3 * s))
                    { g.TranslateTransform(kde.X - r.X, kde.Y - r.Y); g.FillPath(vypln, p); g.DrawPath(pero, p); g.ResetTransform(); }
                if (ciara.Length > 1) using (var pero = new Pen(Color.FromArgb(t == null ? 255 : 90, Color.White), 2.5f * s)) g.DrawLines(pero, ciara);
            });
        }

        void Napoveda(string t, float s)
        {
            Vrstva(); Rectangle w = Screen.FromPoint(Cursor.Position).WorkingArea; var r = new Rectangle(0, 0, (int)(700 * s), (int)(52 * s)); r.X = w.X + (w.Width - r.Width) / 2; r.Y = w.Y + (int)(60 * s);
            nahlad.Obraz(r, delegate(Graphics g)
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using (var p = Tvary.Zaoblene(new RectangleF(1, 1, r.Width - 2, r.Height - 2), 14 * s)) using (var b = new SolidBrush(Color.FromArgb(235, 28, 32, 40))) g.FillPath(b, p);
                using (var f = new Font("Segoe UI", 17 * s, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(t, f, Brushes.White, new RectangleF(0, 0, r.Width, r.Height), sf);
            });
        }

        public void Zrus(DomOkno o)
        {
            int n = Store.Polozky(o.Dom).Length;
            string t = Jazyk.T("Zrušiť domček „{0}“?", o.Dom.Nazov) + (n > 0 ? "\n\n" + Jazyk.T("Nič sa nevymaže. Obsah ({0}) sa vráti tam, kde bol, a priečinky dostanú pôvodný vzhľad.", n) : "");
            if (MessageBox.Show(t, "Domčeky", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            o.Nesleduj(); Skus(delegate { Store.Zrus(o.Dom); });
            if (Store.Domy.Contains(o.Dom)) { o.Sleduj(); o.Nacitaj(); } else { okna.Remove(o); o.Dispose(); }
        }

        // ---- priecinky vytiahnute spat na plochu dostanu povodnu farbu ----
        public void SkontrolujPlochu() { plochaTimer.Stop(); plochaTimer.Start(); }
        void OdfarbiPlochu()
        {
            foreach (string d in Directory.GetDirectories(Store.Desktop))
                try { Farbenie.Odfarbi(d); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        public void Skus(Action a) { try { a(); } catch (Exception x) { Program.Log(x); Sprava(Jazyk.T("Nepodarilo sa to: {0}", x.Message)); } }
        public void Sprava(string t) { MessageBox.Show(t, "Domčeky", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == taskbarCreated && taskbarCreated != 0) { tray.Visible = false; tray.Visible = true; restartTimer.Start(); } // Prieskumnik sa restartoval a zobral okna so sebou
            base.WndProc(ref m);
        }

        protected override void Dispose(bool d)
        {
            if (d) { SystemEvents.DisplaySettingsChanged -= DisplejSaZmenil; if (kreslenie != null) kreslenie.Dispose(); if (plocha != null) plocha.Dispose(); tray.Dispose(); foreach (DomOkno o in okna) o.Dispose(); }
            base.Dispose(d);
        }
    }

    static class Program
    {
        public static void Log(Exception x) { try { File.AppendAllText(Path.Combine(Store.Root, "chyby.log"), DateTime.Now + " " + x + "\r\n\r\n"); } catch (IOException) { } }

        [STAThread]
        static void Main()
        {
            bool prvy;
            using (new Mutex(true, "Domceky-jedna-instancia", out prvy))
            {
                Native.EnableDpi(); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                if (!prvy) { Store.Load(); MessageBox.Show(Jazyk.T("Domčeky už bežia. Ich ikonu nájdeš vpravo dole pri hodinách."), "Domčeky"); return; }
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (o, e) => { Log(e.Exception); MessageBox.Show(Jazyk.T("Niečo sa pokazilo: {0}", e.Exception.Message), "Domčeky"); };
                try { using (var a = new Aplikacia()) Application.Run(); }
                catch (Exception x) { Log(x); MessageBox.Show(Jazyk.T("Domčeky sa nepodarilo spustiť:") + "\n\n" + x, "Domčeky", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }
}
