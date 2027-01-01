using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;

namespace Domceky
{
    class Dom
    {
        public string Nazov, Priecinok, Tvar = "dom";
        public Color Farba = Color.SteelBlue;
        public Rectangle Miesto;
        /// <summary>Nazov polozky -> odkial prisla, aby sa dala vratit.</summary>
        public Dictionary<string, string> Povod = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Policko polozky v mriezke; prazdne znamena zoradenie podla mena.</summary>
        public Dictionary<string, Point> Policka = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Nazov polozky -> cas vzniku na disku, podla ktoreho sa overi, ze zaznam o povode patri tomuto suboru. 0 = este nepotvrdene.</summary>
        public Dictionary<string, long> Vznik = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        public void Zabudni(string nazov) { Povod.Remove(nazov); Vznik.Remove(nazov); Policka.Remove(nazov); }
        public Dom Kopia() { var d = (Dom)MemberwiseClone(); d.Policka = new Dictionary<string, Point>(Policka, StringComparer.OrdinalIgnoreCase); return d; }
        public string Cesta { get { return Path.Combine(Store.Root, Priecinok); } }
    }

    class OdmietnuteException : Exception { public OdmietnuteException(string m) : base(m) { } }

    /// <summary>Domceky na disku: kazdy je obycajny priecinok v %USERPROFILE%\Domceky, rozlozenie je v domceky.xml.</summary>
    static class Store
    {
        public static readonly string Root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Domceky");
        public static readonly string Desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        static string Xml { get { return Path.Combine(Root, "domceky.xml"); } }
        public static List<Dom> Domy = new List<Dom>();
        public static bool KreslitNaPloche = true;
        /// <summary>Uz sme sa spytali, ci sa maju Domceky spustat s Windows.</summary>
        public static bool SpustanieSpytane;
        /// <summary>0 plne, 1 polopriesvitne, 2 sklo. Plati pre vsetky domceky.</summary>
        public static int Priehladnost;

        public static void Load()
        {
            Directory.CreateDirectory(Root);
            if (!Read(Xml)) { if (File.Exists(Xml)) File.Copy(Xml, Xml + ".poskodene", true); Read(Xml + ".zaloha"); }
            // Priecinok bez zaznamu (napr. po strate nastaveni) sa ukaze ako novy domcek, aby sa jeho obsah nestratil z oci.
            int n = 0;
            foreach (string d in Directory.GetDirectories(Root))
            {
                string name = Path.GetFileName(d);
                if (name.StartsWith(".") || Domy.Any(x => Same(x.Priecinok, name))) continue;
                Domy.Add(new Dom { Nazov = name, Priecinok = name, Miesto = new Rectangle(80 + 40 * n, 80 + 40 * n, 320, 280) }); n++;
            }
            bool doplnene = false;
            foreach (Dom d in Domy)
            {
                Directory.CreateDirectory(d.Cesta);
                // Zaznam bez casu vzniku je zo starsej verzie alebo z presunu, po ktorom sa uz nepodarilo zapisat nastavenia.
                foreach (string m in d.Povod.Keys.Where(k => CasZaznamu(d, k) == 0).ToArray())
                {
                    doplnene = true;
                    if (Exists(Path.Combine(d.Cesta, m))) d.Vznik[m] = CasVzniku(Path.Combine(d.Cesta, m)); else d.Zabudni(m);
                }
            }
            if (doplnene) SkusSave();
        }

        static bool Read(string file)
        {
            if (!File.Exists(file)) return false;
            try
            {
                var x = new XmlDocument(); x.Load(file);
                var list = new List<Dom>();
                foreach (XmlElement e in x.DocumentElement.SelectNodes("dom"))
                {
                    var d = new Dom { Nazov = e.GetAttribute("nazov"), Priecinok = e.GetAttribute("priecinok"), Tvar = e.GetAttribute("tvar"), Farba = ColorTranslator.FromHtml(e.GetAttribute("farba")) };
                    int[] r = e.GetAttribute("miesto").Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
                    d.Miesto = new Rectangle(r[0], r[1], r[2], r[3]);
                    if (d.Priecinok != CleanName(d.Priecinok)) throw new InvalidDataException("priecinok");
                    foreach (XmlElement p in e.SelectNodes("polozka")) {
                        string n = p.GetAttribute("nazov"); long v; long.TryParse(p.GetAttribute("vznik"), NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                        d.Povod[n] = p.GetAttribute("povod"); d.Vznik[n] = v;
                    }
                    foreach (XmlElement p in e.SelectNodes("policko")) d.Policka[p.GetAttribute("nazov")] = new Point(int.Parse(p.GetAttribute("x"), CultureInfo.InvariantCulture), int.Parse(p.GetAttribute("y"), CultureInfo.InvariantCulture));
                    if (!Tvary.Platny(d.Tvar)) d.Tvar = "dom";
                    list.Add(d);
                }
                KreslitNaPloche = x.DocumentElement.GetAttribute("kreslit") != "0"; Jazyk.Nastav(x.DocumentElement.HasAttribute("jazyk") ? x.DocumentElement.GetAttribute("jazyk") : "sk"); SpustanieSpytane = x.DocumentElement.GetAttribute("spustanieSpytane") == "1";
                int pr; Priehladnost = int.TryParse(x.DocumentElement.GetAttribute("priehladnost"), out pr) ? Math.Max(0, Math.Min(2, pr)) : 0;
                Domy = list; return true;
            }
            catch (Exception) { return false; }
        }

        public static void Save()
        {
            var x = new XmlDocument(); XmlElement root = x.CreateElement("domceky"); x.AppendChild(root);
            root.SetAttribute("kreslit", KreslitNaPloche ? "1" : "0"); root.SetAttribute("jazyk", Jazyk.Kod); if (SpustanieSpytane) root.SetAttribute("spustanieSpytane", "1"); root.SetAttribute("priehladnost", Priehladnost.ToString(CultureInfo.InvariantCulture));
            foreach (Dom d in Domy)
            {
                XmlElement e = x.CreateElement("dom"); root.AppendChild(e);
                e.SetAttribute("nazov", d.Nazov); e.SetAttribute("priecinok", d.Priecinok); e.SetAttribute("tvar", d.Tvar); e.SetAttribute("farba", Hex(d.Farba));
                e.SetAttribute("miesto", string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3}", d.Miesto.X, d.Miesto.Y, d.Miesto.Width, d.Miesto.Height));
                foreach (var p in d.Povod) { XmlElement q = x.CreateElement("polozka"); q.SetAttribute("nazov", p.Key); q.SetAttribute("povod", p.Value); long v; d.Vznik.TryGetValue(p.Key, out v); q.SetAttribute("vznik", v.ToString(CultureInfo.InvariantCulture)); e.AppendChild(q); }
                foreach (var p in d.Policka) { XmlElement q = x.CreateElement("policko"); q.SetAttribute("nazov", p.Key); q.SetAttribute("x", p.Value.X.ToString(CultureInfo.InvariantCulture)); q.SetAttribute("y", p.Value.Y.ToString(CultureInfo.InvariantCulture)); e.AppendChild(q); }
            }
            string tmp = Xml + ".tmp"; x.Save(tmp);
            if (File.Exists(Xml)) File.Replace(tmp, Xml, Xml + ".zaloha"); else File.Move(tmp, Xml);
        }

        public static string Hex(Color c) { return string.Format("#{0:X2}{1:X2}{2:X2}", c.R, c.G, c.B); }
        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
        static string Norm(string p) { return Path.GetFullPath(p).TrimEnd('\\', '/'); }
        static bool Within(string child, string parent) { return Same(child, parent) || child.StartsWith(parent + "\\", StringComparison.OrdinalIgnoreCase); }

        public static string CleanName(string s)
        {
            string r = new string(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim().Trim('.').Trim();
            string stem = r.Split('.')[0].ToUpperInvariant();
            bool reserved = new[] { "CON", "PRN", "AUX", "NUL" }.Contains(stem) || (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) && char.IsDigit(stem[3]));
            return r.Length == 0 ? "Domček" : reserved ? "_" + r : r;
        }

        public static string Free(string dir, string name)
        {
            string full = Path.Combine(dir, name);
            if (!Exists(full)) return full;
            bool isDir = Directory.Exists(full);
            string stem = isDir ? name : Path.GetFileNameWithoutExtension(name), ext = isDir ? "" : Path.GetExtension(name);
            for (int i = 2; ; i++) { full = Path.Combine(dir, stem + " (" + i + ")" + ext); if (!Exists(full)) return full; }
        }
        public static bool Exists(string p) { return File.Exists(p) || Directory.Exists(p); }

        static void Move(string from, string to)
        {
            if (Same(Path.GetPathRoot(from), Path.GetPathRoot(to)))
            {
                if (Directory.Exists(from)) Directory.Move(from, to); else File.Move(from, to);
            }
            else
            {
                var op = new Native.SHFILEOPSTRUCT { func = 1, from = from + "\0", to = to + "\0", flags = 0x10 | 0x200 }; // FO_MOVE, bez potvrdzovania
                if (Native.SHFileOperation(ref op) != 0 || op.aborted) throw new IOException(Jazyk.T("Presun sa nedokončil: {0}", from));
            }
            Native.SHChangeNotify(Directory.Exists(to) ? 0x10 : 0x4, 5, from, IntPtr.Zero); // RMDIR / DELETE: Prieskumnik hned prekresli
            Native.SHChangeNotify(Directory.Exists(to) ? 0x8 : 0x2, 5, to, IntPtr.Zero);    // MKDIR / CREATE
        }

        /// <summary>Priecinky, na ktorych stoji Windows alebo profil pouzivatela, sa nepresuvaju.</summary>
        public static void CheckMovable(string path)
        {
            string p = Norm(path), name = Path.GetFileName(p);
            if (name.Length == 0 || p.Length <= 3) throw new OdmietnuteException(Jazyk.T("Celý disk sa do domčeka uložiť nedá."));
            if (Within(Root, p) || Same(Path.GetDirectoryName(p), Root)) throw new OdmietnuteException(Jazyk.T("Domček sa nedá vložiť do domčeka."));
            foreach (Environment.SpecialFolder f in Enum.GetValues(typeof(Environment.SpecialFolder)))
            {
                string s = Environment.GetFolderPath(f);
                if (s.Length > 3 && Within(Norm(s), p)) throw new OdmietnuteException(Jazyk.T("„{0}“ je systémový priečinok Windows, preto ho nepresúvam. Vlož radšej priečinky, ktoré sú v ňom.", name));
            }
            foreach (var f in new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 })
            {
                string s = Environment.GetFolderPath(f);
                if (s.Length > 3 && Within(p, Norm(s))) throw new OdmietnuteException(Jazyk.T("„{0}“ patrí programom alebo Windows, preto ho nepresúvam.", name));
            }
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Same(p, downloads) || Same(p, Path.Combine(Path.GetDirectoryName(downloads), "OneDrive"))) throw new OdmietnuteException(Jazyk.T("„{0}“ je systémový priečinok Windows, preto ho nepresúvam.", name));
        }

        public static void Vloz(Dom d, string path)
        {
            path = Norm(path);
            if (!Exists(path)) throw new OdmietnuteException(Jazyk.T("„{0}“ sa nenašiel.", Path.GetFileName(path)));
            string parent = Path.GetDirectoryName(path);
            if (Same(parent, d.Cesta)) return;
            CheckMovable(path);
            Dom from = Domy.FirstOrDefault(x => Same(x.Cesta, parent)); string name = Path.GetFileName(path);
            string origin = from == null ? path : Povod(from, name) ?? Path.Combine(Desktop, name);
            string to = Free(d.Cesta, name), nove = Path.GetFileName(to);
            // Povod sa zapise este pred presunom: ked sa to nepodari, subor ostane, kde je, a nic sa nezabudne.
            d.Povod[nove] = origin; d.Vznik[nove] = 0;
            try { Save(); } catch { d.Zabudni(nove); throw; }
            try { Move(path, to); } catch { if (!Exists(to)) d.Zabudni(nove); SkusSave(); throw; }
            d.Vznik[nove] = CasVzniku(to); if (from != null) from.Zabudni(name);
            SkusSave();
            if (Directory.Exists(to)) Farbenie.Zafarbi(to, d.Farba);
        }

        static long CasZaznamu(Dom d, string name) { long v; return d.Vznik.TryGetValue(name, out v) ? v : 0; }
        /// <summary>Rozpozna, ci pod rovnakym menom nie je iny subor. Cas vzniku prezije presun aj ulozenie z programu.</summary>
        public static Func<string, long> CasVzniku = p => File.GetCreationTimeUtc(p).Ticks;

        /// <summary>Odkial polozka prisla, alebo null, ked to nevieme: pribudla cez Prieskumnik, pripadne nahradila inu s rovnakym menom.</summary>
        public static string Povod(Dom d, string name)
        {
            string origin, path = Path.Combine(d.Cesta, name);
            return d.Povod.TryGetValue(name, out origin) && Exists(path) && CasZaznamu(d, name) == CasVzniku(path) ? origin : null;
        }

        /// <summary>Zapis po hotovom presune. Ked zlyha, nic sa nestratilo: povod uz je na disku a dalsi zapis to dorovna.</summary>
        static void SkusSave() { try { Save(); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

        public static void Vrat(Dom d, string name)
        {
            string from = Path.Combine(d.Cesta, name), origin = Povod(d, name);
            if (origin == null || !Directory.Exists(Path.GetDirectoryName(origin))) origin = Path.Combine(Desktop, name);
            string to = Free(Path.GetDirectoryName(origin), Path.GetFileName(origin));
            Move(from, to);
            d.Zabudni(name); SkusSave();
            if (Directory.Exists(to)) Farbenie.Odfarbi(to);
        }

        public static void Premenuj(Dom d, string stare, string nove)
        {
            if (nove == stare) return;
            if (nove != CleanName(nove)) throw new OdmietnuteException(Jazyk.T("Názov „{0}“ Windows nedovolí. Nemôže obsahovať znaky \\ / : * ? \" < > | ani byť prázdny.", nove));
            string from = Path.Combine(d.Cesta, stare), to = Path.Combine(d.Cesta, nove);
            if (!Same(stare, nove) && Exists(to)) throw new OdmietnuteException(Jazyk.T("„{0}“ už v domčeku je.", nove));
            string povod = Povod(d, stare); bool inyKluc = !Same(stare, nove);
            if (povod != null && inyKluc)
            {
                d.Povod[nove] = Path.Combine(Path.GetDirectoryName(povod), nove); d.Vznik[nove] = 0;
                try { Save(); } catch { d.Zabudni(nove); throw; }
            }
            try { PremenujNaDisku(d, from, to, stare, nove); } catch { if (inyKluc) { d.Zabudni(nove); SkusSave(); } throw; }
            Point p; bool malo = d.Policka.TryGetValue(stare, out p); d.Zabudni(stare);
            if (povod != null) { d.Povod[nove] = Path.Combine(Path.GetDirectoryName(povod), nove); d.Vznik[nove] = CasVzniku(to); }
            if (malo) d.Policka[nove] = p;
            SkusSave();
        }

        static void PremenujNaDisku(Dom d, string from, string to, string stare, string nove)
        {
            if (Directory.Exists(from))
            {
                if (Same(stare, nove)) { string tmp = Free(d.Cesta, nove + ".tmp"); Directory.Move(from, tmp); from = tmp; } // zmena len velkosti pismen
                Directory.Move(from, to);
            }
            else File.Move(from, to);
        }

        /// <summary>Do Kosa, nie natrvalo; ak by sa do Kosa nezmestil, Windows sa opyta.</summary>
        public static void DoKosa(string[] cesty)
        {
            var op = new Native.SHFILEOPSTRUCT { func = 3, from = string.Join("\0", cesty) + "\0", flags = 0x40 | 0x10 | 0x4000 };
            int e = Native.SHFileOperation(ref op);
            if (e != 0 && !op.aborted) throw new IOException(Jazyk.T("Niečo z toho sa do Koša presunúť nedalo, asi je to otvorené v inom programe."));
        }

        public static string[] Polozky(Dom d)
        {
            if (!Directory.Exists(d.Cesta)) return new string[0];
            return Directory.GetFileSystemEntries(d.Cesta)
                .Where(p => { try { return (File.GetAttributes(p) & (FileAttributes.Hidden | FileAttributes.System)) == 0; } catch (IOException) { return false; } })
                .OrderBy(p => Directory.Exists(p) ? 0 : 1).ThenBy(p => Path.GetFileName(p), StringComparer.CurrentCultureIgnoreCase).ToArray();
        }

        public static Dom Novy(string nazov, Color farba, string tvar, Rectangle r)
        {
            string path = Free(Root, CleanName(nazov)); Directory.CreateDirectory(path);
            var d = new Dom { Nazov = nazov, Priecinok = Path.GetFileName(path), Farba = farba, Tvar = tvar, Miesto = r };
            Domy.Add(d); try { Save(); } catch { Domy.Remove(d); Directory.Delete(path); throw; }
            return d;
        }

        public static void Uprav(Dom d, string nazov, Color farba, string tvar, Rectangle miesto)
        {
            string clean = CleanName(nazov), cesta = d.Cesta; Dom stary = d.Kopia();
            if (nazov != d.Nazov && !Same(clean, d.Priecinok))
            {
                string to = Free(Root, clean);
                Directory.Move(cesta, to); d.Priecinok = Path.GetFileName(to);
            }
            if (tvar != d.Tvar && !(Tvary.Pravidelny(tvar) && Tvary.Pravidelny(d.Tvar))) d.Policka.Clear(); // ine policka, stare usporiadanie by v nich nedavalo zmysel
            d.Nazov = nazov; d.Farba = farba; d.Tvar = tvar; d.Miesto = miesto;
            try { Save(); }
            catch
            {
                // Priecinok s novym menom by po restarte nemal zaznam, tak sa vrati stare meno.
                if (d.Cesta != cesta) Directory.Move(d.Cesta, cesta);
                d.Priecinok = stary.Priecinok; d.Nazov = stary.Nazov; d.Farba = stary.Farba; d.Tvar = stary.Tvar; d.Miesto = stary.Miesto; d.Policka = stary.Policka; throw;
            }
        }

        // Subory, ktore si Windows vytvara o samotnom priecinku domceka. Nikam sa nevracaju, zmiznu s nim.
        static bool OPriecinku(Dom d, string path) { string n = Path.GetFileName(path); return (Same(n, "desktop.ini") || Same(n, "Thumbs.db")) && Povod(d, n) == null && File.Exists(path); }

        /// <summary>Vsetko, co je v domceku, aj skryte.</summary>
        public static string[] Obsah(Dom d) { return Directory.Exists(d.Cesta) ? Directory.GetFileSystemEntries(d.Cesta).Where(p => !OPriecinku(d, p)).ToArray() : new string[0]; }

        /// <summary>Vrati obsah a zrusi domcek. Priecinok sa maze len prazdny.</summary>
        public static void Zrus(Dom d)
        {
            foreach (string p in Obsah(d)) Vrat(d, Path.GetFileName(p));
            int i = Domy.IndexOf(d); Domy.Remove(d);
            try { Save(); } catch { Domy.Insert(i, d); throw; }
            if (!Directory.Exists(d.Cesta) || Obsah(d).Length > 0) return;
            foreach (string p in Directory.GetFiles(d.Cesta)) { File.SetAttributes(p, FileAttributes.Normal); File.Delete(p); }
            File.SetAttributes(d.Cesta, FileAttributes.Directory); Directory.Delete(d.Cesta);
        }
    }
}
