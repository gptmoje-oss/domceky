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
    foreach (string t in Tvary.Vsetky) foreach (var z in new[] { new SizeF(170, 170), new SizeF(260, 190), new SizeF(600, 400) }) {
      PointF u = Tvary.Uchytka(t, z, 1); chyta &= Tvary.Okraj(t, z, 1, u) == new Point(1, 1) && Tvary.Okraj(t, z, 1, new PointF(4, z.Height / 2)).X == -1 && Tvary.Okraj(t, z, 1, new PointF(z.Width - 5, z.Height / 2)).X == 1 && Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, z.Height - 4)).Y == 1;
      mimo &= Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, z.Height / 2)).IsEmpty && Tvary.Okraj(t, z, 1, new PointF(z.Width / 2, Tvary.Hlava(t, z, 1) - 12)).IsEmpty; }
    T("velkost sa da chytit vo vsetkych tvaroch a rozmeroch", chyta); T("stred a hlavicka ostavaju volne", mimo);
    T("tahanie vlavo drzi pravu stranu", Tvary.Zmen(new Rectangle(100, 100, 300, 300), new Point(-1, 0), 500, 0, new Size(170, 170)) == new Rectangle(230, 100, 170, 300));
    var U = new System.Collections.Generic.Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase);
    var R = Rozlozenie.Vypocitaj(new[] { "a", "b", "c", "d" }, U, 3); T("bez ulozenych policok ide podla poradia", R["a"] == new Point(0, 0) && R["d"] == new Point(0, 1));
    R = Rozlozenie.Presun(R, new[] { "a" }, "a", new Point(2, 2), 3); T("na prazdne policko, ostatne stoja", R["a"] == new Point(2, 2) && R["b"] == new Point(1, 0));
    R = Rozlozenie.Presun(R, new[] { "b" }, "b", new Point(2, 2), 3); T("obsadene policko sa vymeni", R["b"] == new Point(2, 2) && R["a"] == new Point(1, 0));
    R = Rozlozenie.Presun(R, new[] { "a", "c" }, "a", new Point(0, 2), 3); T("skupina drzi tvar", R["a"] == new Point(0, 2) && R["c"] == new Point(1, 2));
    T("uzsi domcek: nic sa neprekryje", Rozlozenie.Vypocitaj(R.Keys, R, 1).Values.Distinct().Count() == 4);
    foto.Policka["a.b.txt"] = new Point(2, 5); Store.Premenuj(foto, "a.b.txt", "c.txt"); T("premenovanie drzi policko aj povod", foto.Policka["c.txt"] == new Point(2, 5) && foto.Povod["c.txt"] == Path.Combine(D, "c.txt") && File.Exists(Path.Combine(foto.Cesta, "c.txt")));
    bool odm = false; try { Store.Premenuj(foto, "c.txt", "x?y"); } catch (OdmietnuteException) { odm = true; } T("zle meno odmietnute", odm);
    Store.Premenuj(foto, "c.txt", "a.b.txt");
    Store.Uprav(foto, "Obrázky", Color.Green, "sesthran"); T("premenovany", Directory.Exists(Path.Combine(Store.Root, "Obrázky")) && Store.Polozky(foto).Length == 3);
    File.Delete(Path.Combine(D, "a.b.txt")); Store.Priehladnost = 2; Store.Save(); Store.Priehladnost = 0;
    Store.Load(); foto = Store.Domy.First(x => x.Nazov == "Obrázky"); T("nacitane z disku", Store.Priehladnost == 2 && foto.Policka["a.b.txt"] == new Point(2, 5) && foto.Povod.Count == 3 && foto.Tvar == "sesthran" && foto.Farba.ToArgb() == Color.Green.ToArgb());
    Store.Zrus(foto); T("zruseny, vsetko spat", !Directory.Exists(Path.Combine(Store.Root, "Obrázky")) && File.Exists(s1) && File.Exists(p1 + N + "x.txt") && Directory.Exists(p1 + " (2)") && !File.Exists(p1 + N + "desktop.ini"));
    File.WriteAllText(Path.Combine(Store.Root, "domceky.xml"), "pokazene"); Store.Load(); T("pokazene nastavenia: domcek neostane stratny", Store.Domy.Any(x => x.Priecinok == "Hudba"));
    Store.Zrus(Store.Domy.First(x => x.Priecinok == "Hudba")); Directory.Delete(p1, true); Directory.Delete(p1 + " (2)", true); Directory.Delete(p2, true); File.Delete(s1);
    Console.WriteLine(zle == 0 ? "VSETKO OK" : "CHYB: " + zle); return zle;
  } } }
