using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace Domceky
{
    /// <summary>Farba skutocneho priecinka cez desktop.ini. Povodny vzhlad sa odlozi do sekcie [Domcek] a pri vyradeni sa obnovi.</summary>
    static class Farbenie
    {
        const string Shell = ".ShellClassInfo", Nase = "Domcek";
        public static readonly string[] Druhy = { "", "prioritny", "pracovny", "finalny" }, NazvyDruhov = { "Bežný", "Prioritný", "Pracovný", "Finálny" };
        static string IkonyDir { get { return Path.Combine(Store.Root, ".ikony"); } }

        public static string FarbaPriecinka(string dir) { return Native.IniGet(Path.Combine(dir, "desktop.ini"), Nase, "Farba"); }

        /// <summary>Druh je ulozeny pri priecinku, takze prezije premenovanie aj presun do ineho domceka.</summary>
        public static string Druh(string dir)
        {
            string d = Native.IniGet(Path.Combine(dir, "desktop.ini"), Nase, "Druh"); return Array.IndexOf(Druhy, d) < 0 ? "" : d;
        }

        /// <summary>druh = null necha doterajsi.</summary>
        public static void Zafarbi(string dir, Color c, string druh = null)
        {
            string ini = Path.Combine(dir, "desktop.ini"), hex = Store.Hex(c), stary = Druh(dir);
            if (druh == null) druh = stary;
            string ico = Ikona(c, druh);
            if (FarbaPriecinka(dir) == hex && stary == druh) return;
            bool existed = File.Exists(ini);
            if (existed) File.SetAttributes(ini, FileAttributes.Normal);
            else File.WriteAllText(ini, "[" + Shell + "]\r\n", Encoding.Unicode);
            if (FarbaPriecinka(dir) == "")
            {
                foreach (string k in new[] { "IconResource", "IconFile", "IconIndex" }) { string v = Native.IniGet(ini, Shell, k); if (v != "") Set(ini, Nase, k, v); }
                Set(ini, Nase, "Vytvorene", existed ? "0" : "1");
                Set(ini, Nase, "IbaNaCitanie", (File.GetAttributes(dir) & FileAttributes.ReadOnly) != 0 ? "1" : "0");
            }
            Set(ini, Nase, "Farba", hex); Set(ini, Nase, "Druh", druh == "" ? null : druh);
            Set(ini, Shell, "IconFile", null); Set(ini, Shell, "IconIndex", null);
            Set(ini, Shell, "IconResource", @"%USERPROFILE%\Domceky\.ikony\" + Path.GetFileName(ico) + ",0");
            Flush(ini);
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System | FileAttributes.Archive);
            File.SetAttributes(dir, File.GetAttributes(dir) | FileAttributes.ReadOnly); // bez tohto Prieskumnik desktop.ini ignoruje
            Native.SHChangeNotify(0x2000, 5, dir, IntPtr.Zero);
        }

        public static void Odfarbi(string dir)
        {
            string ini = Path.Combine(dir, "desktop.ini");
            if (FarbaPriecinka(dir) == "") return;
            File.SetAttributes(ini, FileAttributes.Normal);
            foreach (string k in new[] { "IconResource", "IconFile", "IconIndex" }) { string v = Native.IniGet(ini, Nase, k); Set(ini, Shell, k, v == "" ? null : v); }
            bool created = Native.IniGet(ini, Nase, "Vytvorene") == "1", ro = Native.IniGet(ini, Nase, "IbaNaCitanie") == "1";
            Set(ini, Nase, null, null); Flush(ini);
            if (created && File.ReadAllLines(ini).All(l => l.Trim() == "" || l.Trim() == "[" + Shell + "]")) File.Delete(ini);
            else File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System | FileAttributes.Archive);
            if (!ro) File.SetAttributes(dir, File.GetAttributes(dir) & ~FileAttributes.ReadOnly);
            Native.SHChangeNotify(0x2000, 5, dir, IntPtr.Zero);
        }

        static void Set(string ini, string s, string k, string v)
        {
            if (!Native.WritePrivateProfileString(s, k, v, ini) && v != null) throw new IOException(Jazyk.T("Farba sa nedala zapísať do {0}", ini));
        }
        static void Flush(string ini) { Native.WritePrivateProfileString(null, null, null, ini); }

        static string Ikona(Color c, string druh)
        {
            string file = Path.Combine(IkonyDir, (druh == "" ? "bezny" : druh) + "_" + Store.Hex(c).Substring(1) + ".ico");
            if (File.Exists(file)) return file;
            Directory.CreateDirectory(IkonyDir); File.SetAttributes(IkonyDir, FileAttributes.Directory | FileAttributes.Hidden);
            int[] sizes = { 16, 24, 32, 48, 64, 256 }; var png = new List<byte[]>();
            foreach (int s in sizes)
                using (var b = new Bitmap(s, s, PixelFormat.Format32bppArgb)) using (Graphics g = Graphics.FromImage(b)) using (var ms = new MemoryStream())
                { KresliPriecinok(g, new RectangleF(0, 0, s, s), c, druh); b.Save(ms, ImageFormat.Png); png.Add(ms.ToArray()); }
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int off = 6 + 16 * sizes.Length;
                for (int i = 0; i < sizes.Length; i++)
                { byte s = (byte)(sizes[i] % 256); w.Write(s); w.Write(s); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(png[i].Length); w.Write(off); off += png[i].Length; }
                foreach (byte[] p in png) w.Write(p);
            }
            return file;
        }

        /// <summary>Druhy priecinkov: "" bezny, "prioritny", "pracovny", "finalny". Vsetky drzia odtien domceka, lisia sa obrysom a znackou.</summary>
        public static void KresliPriecinok(Graphics g, RectangleF r, Color c, string druh = "")
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = r.Width / 48f; GraphicsState st = g.Save(); g.TranslateTransform(r.X, r.Y); g.ScaleTransform(u, u);
            Color plocha = druh == "pracovny" ? Farby.Mix(c, Color.White, .48f) : druh == "finalny" ? Farby.Mix(c, Color.Black, .30f) : c;
            Color obrys = Farby.Mix(c, Color.Black, druh == "" ? .35f : .62f); float hrubka = druh == "" ? 1f : 3f;
            using (var back = new GraphicsPath()) using (var front = Tvary.Zaoblene(new RectangleF(3, 15, 42, 26), 3.5f))
            {
                back.AddArc(3, 7, 6, 6, 180, 90); back.AddLine(18, 7, 22, 11); back.AddArc(39, 11, 6, 6, 270, 90); back.AddLine(45, 34, 3, 34); back.CloseFigure();
                using (var b = new SolidBrush(Farby.Mix(plocha, Color.Black, .28f))) g.FillPath(b, back);
                if (druh != "") using (var p = new Pen(obrys, hrubka) { LineJoin = LineJoin.Round }) g.DrawPath(p, back);
                using (var b = new LinearGradientBrush(new RectangleF(0, 14, 48, 28), Farby.Mix(plocha, Color.White, .22f), plocha, 90f)) g.FillPath(b, front);
                using (var p = new Pen(obrys, hrubka)) g.DrawPath(p, front);
            }
            if (druh != "") Znacka(g, druh, obrys);
            g.Restore(st);
        }

        static void Znacka(Graphics g, string druh, Color obrys)
        {
            var k = new RectangleF(27, 25, 20, 20);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, k);
            using (var p = new Pen(obrys, 2.4f)) g.DrawEllipse(p, k);
            using (var b = new SolidBrush(obrys)) using (var p = new Pen(obrys, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (druh == "prioritny") { g.DrawLine(p, 37, 30, 37, 35.5f); g.FillEllipse(b, 35.3f, 38, 3.4f, 3.4f); }
                else if (druh == "finalny") g.DrawLines(p, new[] { new PointF(32.5f, 35.5f), new PointF(35.8f, 38.8f), new PointF(41.5f, 31.8f) });
                else foreach (float x in new[] { 31f, 35.3f, 39.6f }) g.FillEllipse(b, x, 33.3f, 3.4f, 3.4f);
            }
        }
    }

    static class Farby
    {
        public static readonly string[] Paleta = { "#E5484D", "#F2811D", "#F2C230", "#5BB04B", "#1FA595", "#2F80ED", "#6A5AE0", "#C04BC4", "#8A6246", "#64748B" };
        public static Color Mix(Color a, Color b, float t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        public static Color TextNa(Color c) { return c.R * .299 + c.G * .587 + c.B * .114 > 165 ? Color.FromArgb(30, 30, 34) : Color.White; }
    }

    /// <summary>Geometria a kreslenie domceka; rovnaky kod pouziva okno aj zivy nahlad pri kresleni.</summary>
    static class Tvary
    {
        public static readonly string[] Vsetky = { "dom", "obdlznik", "oval", "sesthran", "trojuholnik", "hviezda", "srdce" };
        public static readonly string[] Nazvy = { "Domček", "Obdĺžnik", "Ovál", "Šesťuholník", "Trojuholník", "Hviezda", "Srdce" };
        /// <summary>Povodne tvary s pravidelnou mriezkou.</summary>
        public static bool Pravidelny(string t) { return t != "trojuholnik" && t != "hviezda" && t != "srdce" && !t.StartsWith(VolnyTvar.Predpona, StringComparison.Ordinal); }
        public static bool Platny(string t) { return Array.IndexOf(Vsetky, t) >= 0 || VolnyTvar.Body(t) != null; }

        /// <summary>Mnohouholnik s jemne zaoblenymi rohmi.</summary>
        static void Mnohouholnik(GraphicsPath p, PointF[] b, float a)
        {
            for (int i = 0; i < b.Length; i++)
            {
                PointF pred = b[(i + b.Length - 1) % b.Length], v = b[i], po = b[(i + 1) % b.Length];
                PointF k = Smerom(v, pred, a), l = Smerom(v, po, a);
                p.AddBezier(k, Smerom(v, k, a * .4f), Smerom(v, l, a * .4f), l);
            }
            p.CloseFigure();
        }
        static PointF Smerom(PointF z, PointF k, float d)
        {
            float dx = k.X - z.X, dy = k.Y - z.Y, l = (float)Math.Sqrt(dx * dx + dy * dy); if (l < .001f) return z;
            float t = Math.Min(d, l * .4f) / l; return new PointF(z.X + dx * t, z.Y + dy * t);
        }

        static PointF[] Hviezda()
        {
            var b = new PointF[10];
            for (int i = 0; i < 10; i++) { double u = -Math.PI / 2 + i * Math.PI / 5, r = i % 2 == 0 ? 1 : .56; b[i] = new PointF((float)(Math.Cos(u) * r), (float)(Math.Sin(u) * r)); }
            float x0 = b.Min(q => q.X), x1 = b.Max(q => q.X), y0 = b.Min(q => q.Y), y1 = b.Max(q => q.Y);
            return b.Select(q => new PointF((q.X - x0) / (x1 - x0), (q.Y - y0) / (y1 - y0))).ToArray();
        }

        public static GraphicsPath Zaoblene(RectangleF r, float a)
        {
            var p = new GraphicsPath(); float d = a * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        static float Strecha(SizeF z, float s) { return Math.Max(30 * s, Math.Min(z.Height * .22f, 90 * s)); }

        public static GraphicsPath Obrys(string tvar, SizeF z, float s)
        {
            float m = 2 * s, w = z.Width - m, h = z.Height - m; var p = new GraphicsPath();
            switch (tvar)
            {
                case "oval": p.AddEllipse(m, m, w - m, h - m); return p;
                case "sesthran": p.AddPolygon(new[] { new PointF(w * .18f, m), new PointF(w * .82f, m), new PointF(w, h / 2), new PointF(w * .82f, h), new PointF(w * .18f, h), new PointF(m, h / 2) }); return p;
                case "trojuholnik": Mnohouholnik(p, new[] { new PointF(z.Width / 2, m), new PointF(w, h), new PointF(m, h) }, Math.Min(16 * s, Math.Min(w, h) * .07f)); return p;
                case "hviezda": Mnohouholnik(p, Hviezda().Select(q => new PointF(m + q.X * (w - m), m + q.Y * (h - m))).ToArray(), Math.Min(10 * s, Math.Min(w, h) * .04f)); return p;
                case "srdce":
                    Func<float, float, PointF> B = (x, y) => new PointF(m + x * (w - m), m + y * (h - m));
                    p.AddBezier(B(.5f, .17f), B(.58f, -.04f), B(1.0f, -.08f), B(1, .33f)); p.AddBezier(B(1, .33f), B(1, .62f), B(.68f, .78f), B(.5f, 1));
                    p.AddBezier(B(.5f, 1), B(.32f, .78f), B(0, .62f), B(0, .33f)); p.AddBezier(B(0, .33f), B(0, -.08f), B(.42f, -.04f), B(.5f, .17f)); p.CloseFigure(); return p;
                case "obdlznik": p.Dispose(); return Zaoblene(new RectangleF(m, m, w - m, h - m), 10 * s);
                default:
                    PointF[] vlastne = VolnyTvar.Body(tvar);
                    if (vlastne != null) { p.FillMode = FillMode.Winding; p.AddClosedCurve(vlastne.Select(q => new PointF(m + q.X * (w - m), m + q.Y * (h - m))).ToArray(), .5f); return p; }
                    float r = Strecha(z, s); p.AddPolygon(new[] { new PointF(z.Width / 2, m), new PointF(w, r), new PointF(w, h), new PointF(m, h), new PointF(m, r) }); return p;
            }
        }

        /// <summary>Spodok farebnej hlavicky s nazvom.</summary>
        public static float Hlava(string tvar, SizeF z, float s)
        {
            switch (tvar)
            {
                case "oval": return Math.Max(46 * s, z.Height * .24f);
                case "sesthran": case "obdlznik": return 36 * s;
                default: return Strecha(z, s) + 28 * s;
            }
        }

        public static RectangleF Obsah(string tvar, SizeF z, float s)
        {
            float top = Hlava(tvar, z, s) + 6 * s, x = 10 * s, bottom = z.Height - 12 * s;
            if (tvar == "oval") { x = z.Width * .15f; bottom = z.Height * .87f; }
            if (tvar == "sesthran") x = z.Width * .18f; // sirka hornej a dolnej hrany, aby rohove polozky nepretiekli
            return new RectangleF(x, top, Math.Max(1, z.Width - 2 * x), Math.Max(1, bottom - top));
        }

        /// <summary>Ktorym smerom sa v bode p meni velkost (-1/0/1 v kazdej osi); prazdny bod znamena, ze tu nie. Chyta sa cely obrys aj uchytka.</summary>
        public static Point Okraj(string tvar, SizeF z, float s, PointF p)
        {
            PointF u = Uchytka(tvar, z, s);
            if (Math.Abs(p.X - u.X) < 11 * s && Math.Abs(p.Y - u.Y) < 11 * s) return new Point(1, 1);
            using (GraphicsPath o = Obrys(tvar, z, s)) using (var pen = new Pen(Color.Black, 13 * s)) if (!o.IsOutlineVisible(p, pen)) return Point.Empty;
            float x = p.X / z.Width * 2 - 1, y = p.Y / z.Height * 2 - 1, prah = tvar == "oval" ? .38f : Pravidelny(tvar) ? .85f : .6f;
            var r = new Point(Math.Abs(x) > prah ? Math.Sign(x) : 0, Math.Abs(y) > prah ? Math.Sign(y) : 0);
            if (r.IsEmpty) r = Math.Abs(x) > Math.Abs(y) ? new Point(Math.Sign(x), 0) : new Point(0, Math.Sign(y)); // sikme hrany
            return r;
        }

        /// <summary>Nova velkost; protilahla strana stoji na mieste aj pri najmensom rozmere.</summary>
        public static Rectangle Zmen(Rectangle r, Point smer, int dx, int dy, Size min)
        {
            int w = Math.Max(min.Width, r.Width + smer.X * dx), h = Math.Max(min.Height, r.Height + smer.Y * dy);
            return new Rectangle(smer.X < 0 ? r.Right - w : r.X, smer.Y < 0 ? r.Bottom - h : r.Y, w, h);
        }

        /// <summary>Stred uchytky na zmenu velkosti, vzdy vnutri utvaru.</summary>
        public static PointF Uchytka(string tvar, SizeF z, float s)
        {
            if (tvar == "oval") return new PointF(z.Width * .83f, z.Height * .83f);
            if (tvar == "sesthran") return new PointF(z.Width * .80f, z.Height - 13 * s);
            if (Pravidelny(tvar)) return new PointF(z.Width - 13 * s, z.Height - 13 * s);
            // Najpravejsi dolny bod obrysu, posunuty dovnutra.
            using (GraphicsPath o = Obrys(tvar, z, s))
            {
                o.Flatten(null, .5f); PointF k = o.PathPoints.OrderByDescending(q => q.X / z.Width + q.Y / z.Height).First();
                for (float d = 8 * s; d < 60 * s; d += 2 * s)
                {
                    PointF c = Smerom2(k, new PointF(z.Width / 2, z.Height / 2), d);
                    if (new[] { new PointF(6, 0), new PointF(-6, 0), new PointF(0, 6), new PointF(0, -6) }.All(q => o.IsVisible(c.X + q.X * s, c.Y + q.Y * s))) return c;
                }
                return Smerom2(k, new PointF(z.Width / 2, z.Height / 2), 14 * s);
            }
        }
        static PointF Smerom2(PointF z, PointF k, float d) { float dx = k.X - z.X, dy = k.Y - z.Y, l = Math.Max(1, (float)Math.Sqrt(dx * dx + dy * dy)); return new PointF(z.X + dx / l * d, z.Y + dy / l * d); }

        public static void Kresli(Graphics g, string tvar, string nazov, Color c, SizeF z, float s, bool zvyrazni, int priehladnost)
        {
            int telo = new[] { 238, 160, 50 }[priehladnost], hlava = new[] { 255, 150, 95 }[priehladnost], obrys = new[] { 255, 210, 170 }[priehladnost];
            if (zvyrazni) telo = Math.Min(248, telo + 70);
            g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Geometria geo = Geometria.Pre(tvar, z, s, nazov); float head = geo.Hlava;
            using (GraphicsPath p = Obrys(tvar, z, s))
            {
                using (var b = new SolidBrush(Color.FromArgb(telo, Farby.Mix(c, Color.White, priehladnost == 2 ? .25f : zvyrazni ? .66f : .80f)))) g.FillPath(b, p);
                // Hlavicka ako prienik oblasti, nie orez, aby mala vyhladene hrany.
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, z.Width, z.Height), c, c, 90f))
                {
                    Color plna = Color.FromArgb(hlava, c); float k = Math.Min(.999f, head / z.Height); Color off = Color.FromArgb(0, c);
                    b.InterpolationColors = new ColorBlend { Colors = new[] { plna, plna, off, off }, Positions = new[] { 0f, k, Math.Min(.9995f, k + .0004f), 1f } };
                    g.FillPath(b, p);
                }
                using (var pen = new Pen(Color.FromArgb(obrys, Farby.Mix(c, Color.Black, .25f)), (zvyrazni ? 3.5f : 2f) * s) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
            }
            using (var f = new Font("Segoe UI", 15 * s, FontStyle.Bold, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                Text(g, nazov, f, sf, geo.Titulok, priehladnost == 2 ? Color.White : Farby.TextNa(c), s, priehladnost > 0);
        }

        /// <summary>Cez priesvitny domcek vidno tapetu, preto text dostane makky obrys v opacnej farbe, aby ostal citatelny.</summary>
        public static void Text(Graphics g, string t, Font f, StringFormat sf, RectangleF r, Color c, float s, bool obrys)
        {
            if (obrys)
                using (var o = new SolidBrush(c.GetBrightness() > .5f ? Color.FromArgb(95, 0, 0, 0) : Color.FromArgb(95, 255, 255, 255)))
                    for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; g.DrawString(t, f, o, new RectangleF(r.X + (float)Math.Cos(a) * 1.3f * s, r.Y + (float)Math.Sin(a) * 1.3f * s, r.Width, r.Height), sf); }
            using (var b = new SolidBrush(c)) g.DrawString(t, f, b, r, sf);
        }
    }
}
