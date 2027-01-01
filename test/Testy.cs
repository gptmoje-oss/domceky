using System; using System.Drawing; using System.IO; using System.Linq; using System.Text; using System.Windows.Forms; using System.Collections.Specialized;
namespace Domceky { 
  class Aplikacia { public ToolStripMenuItem PonukaPriehladnosti(){return null;} public void Vloz(DomOkno o,string[] c){} public void SkontrolujPlochu(){} public void Skus(Action a){} public void Sprava(string s){} public void ObnovVsetky(){} public void Uprav(DomOkno o){} public void Zrus(DomOkno o){} }
  static class Program {
  static int zle; static void T(string n, bool ok) { Console.WriteLine((ok ? "ok   " : "ZLE  ") + n); if (!ok) zle++; }
  static bool Odmietne(Dom d, string p) { try { Store.Vloz(d, p); return false; } catch (OdmietnuteException) { return true; } }
  [STAThread] static int Main(string[] a) {
    if (a.Length > 0) { // zdroj pretahovania pre test okna
      var f = new Form { Text = "zdroj", StartPosition = FormStartPosition.Manual, Bounds = new Rectangle(800, 100, 200, 150) };
      f.MouseDown += delegate { var c = new StringCollection(); foreach (var x in a) c.Add(x); var o = new DataObject(); o.SetFileDropList(c); Console.WriteLine("efekt " + f.DoDragDrop(o, DragDropEffects.Move | DragDropEffects.Copy)); };
      Application.Run(f); return 0; }
    Store.Load(); string D = Store.Desktop, N = Path.DirectorySeparatorChar.ToString();
    Dom foto = Store.Novy("Žlté: fotky?", Color.Gold, "oval", new Rectangle(0,0,300,300)), hud = Store.Novy("Hudba", Color.Red, "dom", new Rectangle(0,0,300,300));
    T("nazov priecinka ocisteny", foto.Priecinok == "Žlté_ fotky_");
    string p1 = Path.Combine(D, "Čučoriedky"); Directory.CreateDirectory(p1); File.WriteAllText(p1 + N + "x.txt", "obsah");
    Store.Vloz(foto, p1); string v = Path.Combine(foto.Cesta, "Čučoriedky");
    T("presunuty", File.ReadAllText(v + N + "x.txt") == "obsah" && !Directory.Exists(p1));
    T("zafarbeny", Farbenie.FarbaPriecinka(v) == "#FFD700" && Native.IniGet(v + N + "desktop.ini", ".ShellClassInfo", "IconResource").EndsWith("bezny_FFD700.ico,0"));
    T("ikona existuje", File.Exists(Environment.ExpandEnvironmentVariables(Native.IniGet(v + N + "desktop.ini", ".ShellClassInfo", "IconResource")).Split(',')[0]));
    Store.Vloz(hud, v); string h = Path.Combine(hud.Cesta, "Čučoriedky");
    T("iny domcek = ina farba, povod ostal", Farbenie.FarbaPriecinka(h) == "#FF0000" && hud.Povod["Čučoriedky"] == p1);
    Farbenie.Zafarbi(h, hud.Farba, "prioritny"); T("oznaceny prioritny", Farbenie.Druh(h) == "prioritny" && Native.IniGet(h + N + "desktop.ini", ".ShellClassInfo", "IconResource").EndsWith("prioritny_FF0000.ico,0"));
    Store.Vloz(foto, h); T("druh prezije presun do ineho domceka", Farbenie.Druh(v) == "prioritny" && Farbenie.FarbaPriecinka(v) == "#FFD700");
    Farbenie.Zafarbi(v, foto.Farba, ""); T("druh zruseny", Farbenie.Druh(v) == "" && Farbenie.FarbaPriecinka(v) == "#FFD700");
    Farbenie.Zafarbi(v, foto.Farba, "finalny"); Store.Vloz(hud, v);
    Store.Vrat(hud, "Čučoriedky");
    T("vrateny bez stopy", File.Exists(p1 + N + "x.txt") && !File.Exists(p1 + N + "desktop.ini") && (File.GetAttributes(p1) & FileAttributes.ReadOnly) == 0);
    string p2 = Path.Combine(D, "Vlastna"); Directory.CreateDirectory(p2); string ini = "[.ShellClassInfo]\r\nIconResource=C:\\moja.ico,3\r\nInfoTip=Ahoj\r\n"; File.WriteAllText(p2 + N + "desktop.ini", ini, Encoding.Unicode);
    Store.Vloz(foto, p2); Store.Vrat(foto, "Vlastna"); string i2 = p2 + N + "desktop.ini";
    T("vlastna ikona obnovena", Native.IniGet(i2, ".ShellClassInfo", "IconResource") == "C:\\moja.ico,3" && Native.IniGet(i2, ".ShellClassInfo", "InfoTip") == "Ahoj" && Farbenie.FarbaPriecinka(p2) == "");
    Store.Vloz(foto, p1); Directory.CreateDirectory(p1); File.WriteAllText(p1 + N + "novy.txt", "n"); Store.Vloz(foto, p1);
    T("rovnake meno sa neprepise", Store.Polozky(foto).Length == 2 && File.Exists(v + " (2)" + N + "novy.txt") && File.Exists(v + N + "x.txt"));
    string s1 = Path.Combine(D, "a.b.txt"); File.WriteAllText(s1, "s"); Store.Vloz(foto, s1); T("subor", File.Exists(Path.Combine(foto.Cesta, "a.b.txt")));
    string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), prof = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    T("odmietne Dokumenty, profil, disk, Windows, domcek", Odmietne(foto, docs) && Odmietne(foto, prof) && Odmietne(foto, "C:\\") && Odmietne(foto, "C:\\windows\\system32") && Odmietne(foto, hud.Cesta) && Odmietne(foto, Store.Root) && Odmietne(foto, prof + "\\Downloads"));
    bool chyta = true, mimo = true;
    foreach (string t in Tvary.Vsetky.Take(4)) foreach (var z in new[] { new SizeF(170, 170), new SizeF(260, 190), new SizeF(600, 400) }) {
      PointF u = Tvary.Uchytka(t, z, 1); chyta &= Tvary.Okraj(t, z, 1, u) == new Point(1, 1) && Tvary.Okraj(t, z, 1, new PointF(4, z.Height / 2)).X == -1 && Tvary.Okraj(t, z, 1, new PointF(z.Width - 5, z.Height / 2)).X == 1 && Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, z.Height - 4)).Y == 1;
      mimo &= Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, z.Height / 2)).IsEmpty && Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, Tvary.Hlava(t, z, 1) - 12)).IsEmpty; }
    T("velkost sa da chytit vo vsetkych tvaroch a rozmeroch", chyta); T("stred a hlavicka ostavaju volne", mimo);
    // ---- vlastne a nepravidelne tvary ----
    var nah = new Random(5); var tah = new System.Collections.Generic.List<PointF>(); for (int i = 0; i < 150; i++) { double u = i * 2 * Math.PI / 140 - 1; tah.Add(new PointF((float)(500 + Math.Cos(u) * (220 + 40 * Math.Sin(3 * u)) + nah.Next(-3, 4)), (float)(400 + Math.Sin(u) * 170 + nah.Next(-3, 4)))); }
    RectangleF kde; string vl = VolnyTvar.ZTahu(tah, out kde); T("tah rukou: tvar na mieste, kde bol nakresleny", vl != null && Math.Abs(kde.X + kde.Width / 2 - 500) < 40 && kde.Width > 380 && kde.Width < 540);
    PointF[] vb = VolnyTvar.Body(vl); double ostry = 0; for (int i = 0; i < vb.Length; i++) { PointF A = vb[i], B = vb[(i + 1) % vb.Length], C = vb[(i + 2) % vb.Length]; double d = Math.Abs(Math.Atan2(C.Y - B.Y, C.X - B.X) - Math.Atan2(B.Y - A.Y, B.X - A.X)); ostry = Math.Max(ostry, Math.Min(d, 2 * Math.PI - d)); }
    T("obrys je hladky a uzavrety (najvacsi zlom " + (int)(ostry * 57.3) + " st.)", ostry < .7);
    RectangleF x1; T("ciara ani klik nie su tvar", VolnyTvar.ZTahu(Enumerable.Range(0, 50).Select(i => new PointF(i * 8, i * 2)).ToArray(), out x1) == null && VolnyTvar.ZTahu(new[] { new PointF(5, 5) }, out x1) == null);
    string osm = VolnyTvar.ZTahu(Enumerable.Range(0, 200).Select(i => i * 2 * Math.PI / 200).Select(u => new PointF((float)(300 + 250 * Math.Cos(u)), (float)(300 + (Math.Cos(u) > 0 ? 180 : 60) * Math.Sin(2 * u)))).ToArray(), out x1); T("z osmicky ostane vacsia slucka", osm != null && x1.Width < 320 && x1.Height > 250);
    T("poskodeny tvar sa odmietne", !Tvary.Platny("vlastny:1,2;x") && !Tvary.Platny("vlastny:") && !Tvary.Platny("blbost") && Tvary.Platny(vl) && Tvary.Platny("hviezda"));
    foreach (string t in Tvary.Vsetky.Skip(4).Concat(new[] { vl, osm })) {
      string meno = t.Split(':')[0]; int vonku = 0, policok = 0, rohov = 0; bool uch = true, tit = true, hrana = true, prekryv = false; string rozm = "";
      foreach (float s in new[] { 1f, 1.5f }) foreach (var z0 in new[] { new SizeF(170, 170), new SizeF(260, 200), new SizeF(330, 420), new SizeF(600, 420), new SizeF(900, 800) }) {
        var z = new SizeF(z0.Width * s, z0.Height * s); Geometria g = Geometria.Pre(t, z, s, "Fotky"); rozm += g.NaStranu + (g.K < 1 ? "*" : "") + " ";
        using (var o = Tvary.Obrys(t, z, s)) {
          RectangleF[] vs = g.Riadky.SelectMany(q => q).ToArray(); policok += vs.Length;
          foreach (RectangleF q in vs) { foreach (var b in new[] { new PointF(q.X + 2, q.Y + 3 * s), new PointF(q.Right - 2, q.Y + 3 * s), new PointF(q.X + 2, q.Bottom - 7 * s), new PointF(q.Right - 2, q.Bottom - 7 * s), new PointF(q.X + 2, q.Y + q.Height / 2), new PointF(q.Right - 2, q.Y + q.Height / 2) }) { rohov++; if (!o.IsVisible(b)) vonku++; }
            prekryv |= vs.Any(w => w != q && RectangleF.Inflate(w, -1, -1).IntersectsWith(q)) || q.Y < g.Titulok.Bottom; }
          tit &= o.IsVisible(g.Titulok.X + 1, g.Titulok.Y + 2) && o.IsVisible(g.Titulok.Right - 1, g.Titulok.Y + 2) && o.IsVisible(g.Titulok.X + 1, g.Titulok.Bottom - 2) && o.IsVisible(g.Titulok.Right - 1, g.Titulok.Bottom - 2) && g.Titulok.Width > 40 * s;
          PointF u = Tvary.Uchytka(t, z, s); uch &= o.IsVisible(u) && Tvary.Okraj(t, z, s, u) == new Point(1, 1);
          o.Flatten(null, 1); hrana &= o.PathPoints.All(q => !Tvary.Okraj(t, z, s, q).IsEmpty);
        } }
      T(meno + ": ikony vnutri (" + vonku + "/" + rohov + " von; policok " + rozm + ")", vonku == 0); T(meno + ": bez prekrytia", !prekryv); T(meno + ": nazov, uchytka, cely obrys", tit && uch && hrana); if (!(tit && uch && hrana)) Console.WriteLine(" nazov " + tit + " uchytka " + uch + " hrana " + hrana);
    }
    { RectangleF ti = Geometria.Pre("srdce", new SizeF(430, 400), 1, "Rodina").Titulok; T("nazov v srdci je v strede", Math.Abs(ti.X + ti.Width / 2 - 215) < 4); }
    // ---- jazyky ----
    { var X = Jazyk.Texty; bool plne = true, hod = true; var dlhe = new System.Collections.Generic.List<string>(); var miesta = new System.Collections.Generic.Dictionary<string, int> { { "Zrušiť", 84 }, { "Uložiť", 88 }, { "Vytvoriť", 88 }, { "Premenovať", 108 }, { "Iná…", 84 }, { "Zavrieť do nového domčeka", 222 }, { "Presunúť do domčeka", 226 } };
      using (var gr = Graphics.FromImage(new Bitmap(1, 1))) using (var f13 = new Font("Segoe UI", 13, GraphicsUnit.Pixel)) using (var f17 = new Font("Segoe UI", 17, GraphicsUnit.Pixel))
      for (int i = 0; i < X.GetLength(0); i++) for (int j = 0; j < X.GetLength(1); j++) { string q = X[i, j]; int kolko; plne &= q.Trim().Length > 0; hod &= q.Contains("{0}") == X[i, 0].Contains("{0}") && !q.Contains("{1}");
        if (miesta.TryGetValue(X[i, 0], out kolko) && gr.MeasureString(q, f13).Width > kolko) dlhe.Add(q); if ((X[i, 0].StartsWith("To bolo") || X[i, 0].StartsWith("Nakresli obrys")) && gr.MeasureString(q, f17).Width > 680) dlhe.Add(q); }
      T("preklady su uplne", plne && hod); T("texty sa zmestia " + string.Join(" / ", dlhe.ToArray()), dlhe.Count == 0);
      T("jazyk Windows: cs, neznamy je anglictina", Jazyk.Kody[Jazyk.Predvoleny("cs")] == "cs" && Jazyk.Kody[Jazyk.Predvoleny("fr")] == "en");
      string jp = Path.Combine(D, "Jazyk"); Directory.CreateDirectory(jp); Jazyk.Nastav("sk"); Farbenie.Zafarbi(jp, Color.Red, "finalny"); Jazyk.Nastav("de"); T("zmena jazyka nestrati farbu ani druh", Farbenie.FarbaPriecinka(jp) == "#FF0000" && Farbenie.Druh(jp) == "finalny" && Jazyk.T("Uložiť") == "Speichern"); Farbenie.Odfarbi(jp); T("odfarbenie v inom jazyku", Farbenie.FarbaPriecinka(jp) == ""); Directory.Delete(jp, true);
      Store.Save(); Jazyk.Nastav("sk"); Store.Load(); T("jazyk sa pamata", Jazyk.Kod == "de"); string xm = Path.Combine(Store.Root, "domceky.xml"); File.WriteAllText(xm, File.ReadAllText(xm).Replace(" jazyk=\"de\"", "")); Store.Load(); T("starsie nastavenia ostanu slovenske", Jazyk.Kod == "sk"); foto = Store.Domy.First(q => q.Nazov == foto.Nazov); hud = Store.Domy.First(q => q.Nazov == hud.Nazov); }
    // ---- zlyhany zapis, skryte subory, stary zaznam o povode ----
    { string xm = Path.Combine(Store.Root, "domceky.xml"), X1 = Path.Combine(Path.GetDirectoryName(Store.Root), "domceky-praca") + "1", X2 = Path.Combine(Path.GetDirectoryName(Store.Root), "domceky-praca") + "2"; Directory.CreateDirectory(X1); Directory.CreateDirectory(X2); Func<string, Dom> najdi = q => Store.Domy.First(w => w.Priecinok == q); Action restart = delegate { Store.Domy.Clear(); Store.Load(); };
      Dom d = Store.Novy("Skuska", Color.Red, "dom", new Rectangle(0, 0, 300, 300)); string sub1 = Path.Combine(X1, "s.txt"), vd = Path.Combine(d.Cesta, "s.txt"); File.WriteAllText(sub1, "1"); bool zlyhal = false;
      using (File.Open(xm, FileMode.Open, FileAccess.Read, FileShare.None)) try { Store.Vloz(d, sub1); } catch (IOException) { zlyhal = true; }
      T("zlyhany zapis: subor ostane, kde bol", zlyhal && File.Exists(sub1) && !File.Exists(vd) && d.Povod.Count == 0);
      Store.Vloz(d, sub1); using (File.Open(xm, FileMode.Open, FileAccess.Read, FileShare.None)) { zlyhal = false; try { Store.Premenuj(d, "s.txt", "t.txt"); } catch (IOException) { zlyhal = true; } T("zlyhany zapis: premenovanie sa nestane", zlyhal && File.Exists(vd) && Store.Povod(d, "s.txt") == sub1);
        zlyhal = false; try { Store.Uprav(d, "Ina", Color.Blue, "oval", d.Miesto); } catch (IOException) { zlyhal = true; } T("zlyhany zapis: domcek si necha meno aj priecinok", zlyhal && d.Nazov == "Skuska" && File.Exists(vd));
        int pocet = Store.Domy.Count; zlyhal = false; try { Store.Novy("Duch", Color.Red, "dom", d.Miesto); } catch (IOException) { zlyhal = true; } T("zlyhany zapis: novy domcek nevznikne napoly", zlyhal && Store.Domy.Count == pocet && !Directory.Exists(Path.Combine(Store.Root, "Duch"))); }
      File.WriteAllText(xm, System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(xm), " vznik=\"\\d+\"", "")); restart(); d = najdi("Skuska"); T("nastavenia zo starsej verzie: povod ostal", Store.Povod(d, "s.txt") == sub1 && File.ReadAllText(xm).Contains("vznik=\""));
      Store.Premenuj(d, "s.txt", "S2.txt"); Store.Premenuj(d, "S2.txt", "s2.TXT"); restart(); d = najdi("Skuska"); T("premenovanie drzi povod", Store.Povod(d, "s2.TXT") == Path.Combine(X1, "s2.TXT"));
      string h1 = Path.Combine(X1, "skryty.txt"); File.WriteAllText(h1, "h"); File.SetAttributes(h1, FileAttributes.Hidden); Store.Vloz(d, h1); File.WriteAllText(Path.Combine(d.Cesta, "desktop.ini"), "x"); File.SetAttributes(Path.Combine(d.Cesta, "desktop.ini"), FileAttributes.Hidden | FileAttributes.System);
      string cesta = d.Cesta; Store.Zrus(d); restart(); T("zrusenie vrati aj skryte a domcek sa neobjavi znova", File.Exists(h1) && (File.GetAttributes(h1) & FileAttributes.Hidden) != 0 && File.Exists(Path.Combine(X1, "s2.TXT")) && !Directory.Exists(cesta) && !Store.Domy.Any(w => w.Priecinok == "Skuska") && !File.Exists(Path.Combine(D, "desktop.ini")));
      var skutocny = Store.CasVzniku; var casy = new System.Collections.Generic.Dictionary<string, long>(); Store.CasVzniku = q => casy[File.ReadAllText(q)]; casy["A"] = 10; casy["B"] = 20;
      d = Store.Novy("Skuska", Color.Red, "dom", new Rectangle(0, 0, 300, 300)); string a1 = Path.Combine(X1, "z.txt"), vz = Path.Combine(d.Cesta, "z.txt"); File.WriteAllText(a1, "A"); Store.Vloz(d, a1); File.Move(vz, Path.Combine(X2, "inam.txt")); File.WriteAllText(vz, "B"); restart(); d = najdi("Skuska");
      T("iny subor s rovnakym menom nedostane cudzi povod", Store.Povod(d, "z.txt") == null); Store.Vrat(d, "z.txt"); T("a vrati sa na plochu", File.Exists(Path.Combine(D, "z.txt")) && !File.Exists(a1)); File.Delete(Path.Combine(D, "z.txt"));
      File.Move(Path.Combine(X2, "inam.txt"), a1); Store.Vloz(d, a1); restart(); d = najdi("Skuska"); Store.Vrat(d, "z.txt"); T("ten isty subor sa vrati na svoje miesto", File.Exists(a1)); Store.CasVzniku = skutocny; Store.Zrus(d);
      Directory.Delete(X1, true); Directory.Delete(X2, true); foto = Store.Domy.First(q => q.Nazov == foto.Nazov); hud = Store.Domy.First(q => q.Nazov == hud.Nazov); }
    Func<int, int> ihlan = y => y % 3 + 1; var P7 = Rozlozenie.Vypocitaj("abcdefghijkl".Select(c => c.ToString()), new System.Collections.Generic.Dictionary<string, Point>(), ihlan); T("nerovnake riadky: vsetko ma vlastne policko", P7.Values.Distinct().Count() == 12 && P7.Values.All(p => p.X < ihlan(p.Y)));
    P7 = Rozlozenie.Presun(P7, new[] { "a", "b", "c" }, "a", new Point(0, 3), ihlan); T("nerovnake riadky: presun skupiny", P7.Values.Distinct().Count() == 12 && P7.Values.All(p => p.X < ihlan(p.Y)));
    T("tahanie vlavo drzi pravu stranu", Tvary.Zmen(new Rectangle(100, 100, 300, 300), new Point(-1, 0), 500, 0, new Size(170, 170)) == new Rectangle(230, 100, 170, 300));
    var U = new System.Collections.Generic.Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);
    var R = Rozlozenie.Vypocitaj(new[] { "a", "b", "c", "d" }, U, y => 3); T("bez ulozenych policok ide podla poradia", R["a"] == new Point(0, 0) && R["d"] == new Point(0, 1));
    R = Rozlozenie.Presun(R, new[] { "a" }, "a", new Point(2, 2), y => 3); T("na prazdne policko, ostatne stoja", R["a"] == new Point(2, 2) && R["b"] == new Point(1, 0));
    R = Rozlozenie.Presun(R, new[] { "b" }, "b", new Point(2, 2), y => 3); T("obsadene policko sa vymeni", R["b"] == new Point(2, 2) && R["a"] == new Point(1, 0));
    R = Rozlozenie.Presun(R, new[] { "a", "c" }, "a", new Point(0, 2), y => 3); T("skupina drzi tvar", R["a"] == new Point(0, 2) && R["c"] == new Point(1, 2));
    T("uzsi domcek: nic sa neprekryje", Rozlozenie.Vypocitaj(R.Keys, R, y => 1).Values.Distinct().Count() == 4);
    foto.Policka["a.b.txt"] = new Point(2, 5); Store.Premenuj(foto, "a.b.txt", "c.txt"); T("premenovanie drzi policko aj povod", foto.Policka["c.txt"] == new Point(2, 5) && foto.Povod["c.txt"] == Path.Combine(D, "c.txt") && File.Exists(Path.Combine(foto.Cesta, "c.txt")));
    bool odm = false; try { Store.Premenuj(foto, "c.txt", "x?y"); } catch (OdmietnuteException) { odm = true; } T("zle meno odmietnute", odm);
    Store.Premenuj(foto, "c.txt", "a.b.txt");
    Store.Uprav(foto, "Obrázky", Color.Green, "sesthran", foto.Miesto); T("premenovany", Directory.Exists(Path.Combine(Store.Root, "Obrázky")) && Store.Polozky(foto).Length == 3);
    File.Delete(Path.Combine(D, "a.b.txt")); Store.Priehladnost = 2; Store.Save(); Store.Priehladnost = 0;
    Store.Load(); foto = Store.Domy.First(x => x.Nazov == "Obrázky"); T("nacitane z disku", Store.Priehladnost == 2 && foto.Policka["a.b.txt"] == new Point(2, 5) && foto.Povod.Count == 3 && foto.Tvar == "sesthran" && foto.Farba.ToArgb() == Color.Green.ToArgb());
    Store.Uprav(foto, "Obrázky", foto.Farba, vl, new Rectangle(5, 6, 300, 310)); Store.Load(); foto = Store.Domy.First(x => x.Nazov == "Obrázky"); T("vlastny tvar prezije ulozenie", foto.Tvar == vl && foto.Policka.Count == 0 && foto.Miesto == new Rectangle(5, 6, 300, 310));
    Store.Zrus(foto); T("zruseny, vsetko spat", !Directory.Exists(Path.Combine(Store.Root, "Obrázky")) && File.Exists(s1) && File.Exists(p1 + N + "x.txt") && Directory.Exists(p1 + " (2)") && !File.Exists(p1 + N + "desktop.ini"));
    File.WriteAllText(Path.Combine(Store.Root, "domceky.xml"), "pokazene"); Store.Load(); T("pokazene nastavenia: domcek neostane stratny", Store.Domy.Any(x => x.Priecinok == "Hudba"));
    Store.Zrus(Store.Domy.First(x => x.Priecinok == "Hudba")); Directory.Delete(p1, true); Directory.Delete(p1 + " (2)", true); Directory.Delete(p2, true); File.Delete(s1);
    Console.WriteLine(zle == 0 ? "VSETKO OK" : "CHYB: " + zle); return zle;
  } } }
