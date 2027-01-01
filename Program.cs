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
                if (MessageBox.Show("Domčeky bežia. Ich ikonu nájdeš vpravo dole pri hodinách, niekedy je schovaná pod šípkou ^.\n\nNový domček nakreslíš potiahnutím myši po prázdnej ploche.\n\nChceš hneď teraz nakresliť prvý?", "Domčeky", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes) KresliNaPlatno();
            });

            plochaTimer.Tick += delegate { plochaTimer.Stop(); OdfarbiPlochu(); };
            restartTimer.Tick += delegate { restartTimer.Stop(); Obnov(); };
            plocha = new FileSystemWatcher(Store.Desktop) { SynchronizingObject = this, NotifyFilter = NotifyFilters.DirectoryName };
            plocha.Created += delegate { SkontrolujPlochu(); }; plocha.EnableRaisingEvents = true;
            SystemEvents.DisplaySettingsChanged += DisplejSaZmenil;
            SkontrolujPlochu();
        }

        protected override void SetVisibleCore(bool v) { base.SetVisibleCore(false); }

        ContextMenuStrip Ponuka()
        {
            var m = new ContextMenuStrip();
            m.Items.Add("Nakresliť nový domček", null, delegate { KresliNaPlatno(); });
            var k = new ToolStripMenuItem("Kresliť ťahaním po ploche") { CheckOnClick = true, Checked = Store.KreslitNaPloche };
            k.Click += delegate { Store.KreslitNaPloche = k.Checked; Store.Save(); }; m.Items.Add(k);
            m.Items.Add(PonukaPriehladnosti());
            var a = new ToolStripMenuItem("Spúšťať s Windows") { CheckOnClick = true };
            a.Click += delegate { using (RegistryKey r = Registry.CurrentUser.CreateSubKey(RunKey)) if (a.Checked) r.SetValue("Domceky", "\"" + Application.ExecutablePath + "\""); else r.DeleteValue("Domceky", false); };
            m.Opening += delegate { using (RegistryKey r = Registry.CurrentUser.OpenSubKey(RunKey)) a.Checked = r != null && r.GetValue("Domceky") != null; };
            m.Items.Add(a);
            m.Items.Add("Otvoriť priečinok s domčekmi", null, delegate { Process.Start(new ProcessStartInfo(Store.Root) { UseShellExecute = true }); });
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Ukončiť", null, delegate { tray.Visible = false; Application.Exit(); });
            return m;
        }

        /// <summary>Spolocna pre vsetky domceky; rovnaka ponuka je pri hodinach aj na domceku.</summary>
        public ToolStripMenuItem PonukaPriehladnosti()
        {
            var r = new ToolStripMenuItem("Priehľadnosť domčekov"); string[] n = { "Plné", "Polopriesvitné", "Sklo" };
            for (int i = 0; i < n.Length; i++)
            {
                int v = i; var p = new ToolStripMenuItem(n[i]) { Checked = Store.Priehladnost == v };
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
        void Nahlad(Rectangle r) { Nahlad(r, "Nový domček", poslednaFarba, poslednyTvar); }
        void Nahlad(Rectangle r, string nazov, Color c, string tvar)
        {
            if (nahlad == null) { nahlad = new VrstvaOkno(Native.WS_EX_TRANSPARENT) { TopMost = true }; IntPtr h = nahlad.Handle; nahlad.Show(); }
            float s = Native.Scale(nahlad.Handle);
            nahlad.Obraz(r, g => Tvary.Kresli(g, tvar, nazov, c, r.Size, s, true, Store.Priehladnost));
        }
        void SkryNahlad() { if (nahlad != null) { nahlad.Dispose(); nahlad = null; } }

        void KresliNaPlatno()
        {
            if (panel != null) { panel.Activate(); return; }
            var p = new Platno(); p.Tahanie += Nahlad; p.Hotovo += r => Vytvor(r, null); p.FormClosed += delegate { if (panel == null) SkryNahlad(); }; p.Show();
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
                    if (c.Length == 0) Sprava("Medzi označenými ikonami nie je nič, čo sa dá presunúť. Tento počítač, Kôš a samotné Domčeky ostávajú na ploche."); else co(c);
                });
            });
        }

        public void Vloz(DomOkno o, string[] cesty)
        {
            var chyby = new List<string>();
            foreach (string p in cesty)
                try { Store.Vloz(o.Dom, p); }
                catch (OdmietnuteException x) { chyby.Add(x.Message); }
                catch (UnauthorizedAccessException) { chyby.Add("„" + Path.GetFileName(p) + "“ sa nedá presunúť: chýbajú práva alebo ho používa iný program."); }
                catch (IOException) { chyby.Add("„" + Path.GetFileName(p) + "“ sa nedá presunúť: asi je v ňom niečo otvorené. Zavri to a skús znova."); }
            ObnovVsetky();
            if (chyby.Count > 8) { int viac = chyby.Count - 8; chyby.RemoveRange(8, viac); chyby.Add("…a ďalšie: " + viac); }
            if (chyby.Count > 0) Sprava((cesty.Length > 1 ? "Ostatné sú v domčeku, toto ostalo na mieste:\n\n" : "") + string.Join("\n\n", chyby.ToArray()));
        }

        void Vytvor(Rectangle r, string[] obsah)
        {
            if (panel != null) { panel.Close(); }
            Nahlad(r); float s = Native.Scale(nahlad.Handle); Size min = DomOkno.Min(s);
            r.Size = new Size(Math.Max(r.Width, min.Width), Math.Max(r.Height, min.Height));
            if (obsah != null) r = PreObsah(r, obsah.Length, s);
            Otvor(new PanelDomceka("Nový domček", "Vytvoriť", "", poslednaFarba, poslednyTvar, s, true), r, delegate(PanelDomceka p)
            {
                Dom d = Store.Novy(p.Nazov, p.Farba, p.Tvar, r); poslednaFarba = p.Farba; poslednyTvar = p.Tvar; Pridaj(d);
                if (obsah != null) Vloz(okna[okna.Count - 1], obsah);
            });
        }

        // Zvacsi domcek, aby sa doň zmestilo vsetko oznacene (kym staci obrazovka, potom sa roluje).
        static Rectangle PreObsah(Rectangle r, int n, float s)
        {
            Rectangle w = Screen.FromRectangle(r).WorkingArea; float b = 92 * s;
            for (int i = 0; i < 200; i++)
            {
                RectangleF o = Tvary.Obsah("oval", r.Size, s); // oval ma najmenej miesta, tak tvar mozno zmenit
                int st = Math.Max(1, (int)(o.Width / b)); if (Math.Ceiling(n / (double)st) * b <= o.Height) break;
                if (r.Width <= r.Height * 1.3f && r.Width < w.Width * .8f) r.Width += (int)(20 * s); else if (r.Height < w.Height * .8f) r.Height += (int)(20 * s); else break;
            }
            r.X = Math.Max(w.X, Math.Min(r.X, w.Right - r.Width)); r.Y = Math.Max(w.Y, Math.Min(r.Y, w.Bottom - r.Height));
            return r;
        }

        public void Uprav(DomOkno o)
        {
            if (panel != null) panel.Close();
            Dom d = o.Dom;
            Otvor(new PanelDomceka("Upraviť domček", "Uložiť", d.Nazov, d.Farba, d.Tvar, Native.Scale(o.Handle), false), d.Miesto, delegate(PanelDomceka p)
            {
                o.Nesleduj(); // otvorene sledovanie by zablokovalo premenovanie priecinka
                try { Store.Uprav(d, p.Nazov, p.Farba, p.Tvar); } finally { o.Sleduj(); o.Nacitaj(); }
            });
        }

        void Otvor(PanelDomceka p, Rectangle r, Action<PanelDomceka> hotovo)
        {
            panel = p; p.Location = PanelDomceka.Vedla(r, p.Size);
            Action ukaz = delegate { Nahlad(r, p.Nazov == "" ? "Nový domček" : p.Nazov, p.Farba, p.Tvar); };
            p.Zmena += ukaz;
            p.FormClosed += delegate
            {
                bool ok = p.DialogResult == DialogResult.OK; panel = null; SkryNahlad();
                if (ok) Skus(delegate { hotovo(p); });
                p.BeginInvoke((Action)p.Dispose);
            };
            ukaz(); p.Show();
        }

        public void Zrus(DomOkno o)
        {
            int n = Store.Polozky(o.Dom).Length;
            string t = "Zrušiť domček „" + o.Dom.Nazov + "“?" + (n > 0 ? "\n\nNič sa nevymaže. Obsah (" + n + ") sa vráti tam, kde bol, a priečinky dostanú pôvodný vzhľad." : "");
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

        public void Skus(Action a) { try { a(); } catch (Exception x) { Program.Log(x); Sprava("Nepodarilo sa to: " + x.Message); } }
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
                if (!prvy) { MessageBox.Show("Domčeky už bežia. Ich ikonu nájdeš vpravo dole pri hodinách.", "Domčeky"); return; }
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += (o, e) => { Log(e.Exception); MessageBox.Show("Niečo sa pokazilo: " + e.Exception.Message, "Domčeky"); };
                try { using (var a = new Aplikacia()) Application.Run(); }
                catch (Exception x) { Log(x); MessageBox.Show("Domčeky sa nepodarilo spustiť:\n\n" + x, "Domčeky", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }
}
