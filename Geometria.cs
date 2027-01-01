using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Domceky
{
    /// <summary>
    /// Kde je v utvare nazov a kde policka na ikony. Styri povodne tvary maju pravidelnu mriezku a rolovanie.
    /// Ostatne (trojuholnik, hviezda, srdce, vlastny) maju v kazdom riadku tolko policok, kolko sa dnu naozaj zmesti,
    /// a co sa nezmesti, je na dalsej strane. Ikona tak nikdy nevytrca cez obrys.
    /// </summary>
    class Geometria
    {
        public float Hlava, K = 1; public RectangleF Titulok, Obsah; public bool Stranky;
        public List<RectangleF[]> Riadky = new List<RectangleF[]>();
        public int NaStranu { get { return Riadky.Sum(r => r.Length); } }

        static readonly Dictionary<string, Geometria> pamat = new Dictionary<string, Geometria>();
        static readonly Graphics meradlo = Graphics.FromImage(new Bitmap(1, 1));

        public static Geometria Pre(string tvar, SizeF z, float s, string nazov)
        {
            string k = tvar + "|" + z.Width + "|" + z.Height + "|" + s + "|" + nazov; Geometria g;
            if (pamat.TryGetValue(k, out g)) return g;
            if (pamat.Count > 60) pamat.Clear();
            return pamat[k] = new Geometria(tvar, z, s, nazov);
        }

        Geometria(string tvar, SizeF z, float s, string nazov)
        {
            if (Tvary.Pravidelny(tvar))
            {
                Hlava = Tvary.Hlava(tvar, z, s); Obsah = Tvary.Obsah(tvar, z, s);
                float pad = tvar == "oval" ? z.Width * .2f : tvar == "sesthran" ? z.Width * .17f : 12 * s;
                Titulok = new RectangleF(pad, Hlava - 30 * s, z.Width - 2 * pad, 26 * s); return;
            }
            Stranky = true;
            PointF[] o; using (GraphicsPath p = Tvary.Obrys(tvar, z, s)) { p.Flatten(null, .4f); o = p.PathPoints; }
            NajdiTitulok(o, z, s, nazov);
            // Ked je utvar taky maly, ze sa dnu nezmesti ani jedna ikona v plnej velkosti, ikony sa zmensia.
            foreach (float k in new[] { 1f, .85f, .7f, .55f, .42f }) { K = k; Riadky = NajdiPolicka(o, z, s, 92 * s * k); if (Riadky.Count > 0) break; }
            if (Riadky.Count == 0)
            {
                RectangleF t = Najsirsi(o, Hlava, z.Height - 30 * s, 30 * s, s); float b = 92 * s * K;
                Riadky.Add(new[] { new RectangleF(t.X + t.Width / 2 - b / 2, Math.Min(t.Y, z.Height - b), b, b) });
            }
            RectangleF naj = Riadky.SelectMany(r => r).OrderByDescending(r => r.Width).First();
            foreach (RectangleF[] r in Riadky) { var u = RectangleF.FromLTRB(r[0].X, r[0].Y, r[r.Length - 1].Right, r[0].Bottom); if (u.Width > naj.Width && Vnutri(o, u.Y, u.Bottom, s).Any(i => i.X <= u.X + 1 && i.Y >= u.Right - 1)) naj = u; }
            Obsah = naj;
        }

        void NajdiTitulok(PointF[] o, SizeF z, float s, string nazov)
        {
            float vyska = 26 * s, chcem; using (var f = new Font("Segoe UI", 15 * s, FontStyle.Bold, GraphicsUnit.Pixel)) chcem = meradlo.MeasureString(nazov.Length == 0 ? "Domček" : nazov, f).Width + 18 * s;
            RectangleF naj = RectangleF.Empty; float najw = 0;
            for (float y = 4 * s; y < z.Height * .5f; y += 3 * s)
            {
                PointF[] u = Vnutri(o, y, y + vyska, s).OrderByDescending(v => v.Y - v.X).ToArray(); if (u.Length == 0) continue;
                PointF i = u[0]; float w = i.Y - i.X;
                bool dva = u.Length > 1 && u[1].Y - u[1].X > w * .7f; if (dva) w *= .4f; // dva rovnocenne vrcholy (srdce): nazov patri pod ne do stredu
                if (w > najw) { najw = w; naj = new RectangleF(i.X, y, i.Y - i.X, vyska); }
                if (w >= chcem && !dva) break;
            }
            if (naj.Width < 1) naj = new RectangleF(0, z.Height * .2f, z.Width, vyska);
            Titulok = RectangleF.Inflate(naj, -5 * s, 0); Hlava = naj.Bottom + 4 * s;
        }

        List<RectangleF[]> NajdiPolicka(PointF[] o, SizeF z, float s, float b)
        {
            var naj = new List<List<RectangleF[]>>(); int najPocet = 0;
            for (int posun = 0; posun < 6; posun++)
            {
                var riadky = new List<RectangleF[]>();
                for (float y = Hlava + 4 * s + posun * b / 6; y + b <= z.Height; y += b)
                {
                    var r = new List<RectangleF>();
                    foreach (PointF i in Vnutri(o, y + 2 * s, y + b - 6 * s, s))
                    {
                        float w = i.Y - i.X - 6 * s; int n = (int)(w / b); if (n == 0) continue;
                        float sirka = Math.Min(w / n, b * 1.15f), x = (i.X + i.Y) / 2 - n * sirka / 2;
                        for (int k = 0; k < n; k++) r.Add(new RectangleF(x + k * sirka, y, sirka, b));
                    }
                    if (r.Count > 0) riadky.Add(r.ToArray());
                }
                int pocet = riadky.Sum(r => r.Length); if (pocet > najPocet) { najPocet = pocet; naj.Clear(); }
                if (pocet > 0 && pocet == najPocet) naj.Add(riadky);
            }
            return naj.Count == 0 ? new List<RectangleF[]>() : naj[naj.Count / 2]; // z rovnako dobrych to stredne, aby bolo hore aj dole rovnako miesta
        }

        static RectangleF Najsirsi(PointF[] o, float od, float po, float v, float s)
        {
            var naj = new RectangleF(0, od, 1, v);
            for (float y = od; y < po; y += 4 * s) foreach (PointF i in Vnutri(o, y, y + v, s)) if (i.Y - i.X > naj.Width) naj = new RectangleF(i.X, y, i.Y - i.X, v);
            return naj;
        }

        /// <summary>Useky (X = zaciatok, Y = koniec), ktore su vnutri utvaru po celej vyske pasu.</summary>
        static List<PointF> Vnutri(PointF[] o, float y0, float y1, float s)
        {
            List<PointF> r = null; int n = Math.Max(2, (int)((y1 - y0) / (4 * s)) + 1);
            for (int k = 0; k <= n; k++)
            {
                List<PointF> u = Rez(o, y0 + (y1 - y0) * k / n + .013f);
                r = r == null ? u : (from a in r from b in u let x = Math.Max(a.X, b.X) let e = Math.Min(a.Y, b.Y) where e > x select new PointF(x, e)).ToList();
                if (r.Count == 0) break;
            }
            return r;
        }

        static List<PointF> Rez(PointF[] o, float y)
        {
            var x = new List<float>();
            for (int i = 0; i < o.Length; i++) { PointF a = o[i], b = o[(i + 1) % o.Length]; if (a.Y <= y != b.Y <= y) x.Add(a.X + (y - a.Y) * (b.X - a.X) / (b.Y - a.Y)); }
            x.Sort(); var r = new List<PointF>(); for (int i = 0; i + 1 < x.Count; i += 2) r.Add(new PointF(x[i], x[i + 1]));
            return r;
        }
    }

    /// <summary>Tvar nakresleny rukou: z rozklepaneho tahu spravi hladky uzavrety obrys. V nastaveniach je ako "vlastny:x,y;x,y..." v tisicinach rozmeru.</summary>
    static class VolnyTvar
    {
        public const string Predpona = "vlastny:"; const int Husto = 120, Ulozit = 60;

        /// <summary>Vrati null, ked z tahu utvar nevznikne (klik, rovna ciara).</summary>
        public static string ZTahu(IList<PointF> tah, out RectangleF r)
        {
            r = RectangleF.Empty; if (tah.Count < 6) return null;
            PointF[] b = Slucka(Rovnomerne(tah, 200, false)); if (b.Length < 4) return null;
            b = Vyhlad(Rovnomerne(b, Husto, true), 3); b = Rovnomerne(b, Ulozit, true);
            float x0 = b.Min(p => p.X), y0 = b.Min(p => p.Y), w = b.Max(p => p.X) - x0, h = b.Max(p => p.Y) - y0;
            if (w < 40 || h < 40 || Math.Abs(Plocha(b)) < w * h * .12f) return null;
            r = new RectangleF(x0, y0, w, h); var sb = new StringBuilder(Predpona);
            for (int i = 0; i < b.Length; i++) sb.AppendFormat(CultureInfo.InvariantCulture, "{0}{1:0},{2:0}", i == 0 ? "" : ";", (b[i].X - x0) / w * 1000, (b[i].Y - y0) / h * 1000);
            return sb.ToString();
        }

        public static PointF[] Body(string tvar)
        {
            if (!tvar.StartsWith(Predpona, StringComparison.Ordinal)) return null;
            var r = new List<PointF>();
            foreach (string d in tvar.Substring(Predpona.Length).Split(';'))
            {
                string[] c = d.Split(','); int x, y;
                if (c.Length != 2 || !int.TryParse(c[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out x) || !int.TryParse(c[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out y) || x < 0 || y < 0 || x > 1000 || y > 1000) return null;
                r.Add(new PointF(x / 1000f, y / 1000f));
            }
            return r.Count >= 4 && r.Count <= 200 ? r.ToArray() : null;
        }

        static float Dlzka(PointF a, PointF b) { return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }
        static float Plocha(IList<PointF> b) { float p = 0; for (int i = 0; i < b.Count; i++) { PointF a = b[i], c = b[(i + 1) % b.Count]; p += a.X * c.Y - c.X * a.Y; } return p / 2; }

        static PointF[] Rovnomerne(IList<PointF> b, int n, bool uzavrete)
        {
            int usekov = uzavrete ? b.Count : b.Count - 1; float celkom = 0; for (int i = 0; i < usekov; i++) celkom += Dlzka(b[i], b[(i + 1) % b.Count]);
            if (celkom <= 0) return new PointF[0];
            var r = new PointF[n]; float krok = celkom / (uzavrete ? n : n - 1), presiel = 0; int u = 0;
            for (int i = 0; i < n; i++)
            {
                float ciel = krok * i; float d = Dlzka(b[u], b[(u + 1) % b.Count]);
                while (u < usekov - 1 && presiel + d < ciel) { presiel += d; u++; d = Dlzka(b[u], b[(u + 1) % b.Count]); }
                float t = d <= 0 ? 0 : Math.Min(1, (ciel - presiel) / d); PointF p = b[u], q = b[(u + 1) % b.Count];
                r[i] = new PointF(p.X + (q.X - p.X) * t, p.Y + (q.Y - p.Y) * t);
            }
            return r;
        }

        static PointF[] Vyhlad(PointF[] b, int polomer)
        {
            var r = new PointF[b.Length];
            for (int i = 0; i < b.Length; i++)
            {
                float x = 0, y = 0, v = 0;
                for (int k = -polomer; k <= polomer; k++) { float w = (float)Math.Exp(-k * k / (polomer * polomer * .5f)); PointF p = b[(i + k + b.Length) % b.Length]; x += p.X * w; y += p.Y * w; v += w; }
                r[i] = new PointF(x / v, y / v);
            }
            return r;
        }

        /// <summary>Ked sa tah sam prekrizi (pretiahnuty koniec, osmicka), ostane len najvacsia slucka.</summary>
        static PointF[] Slucka(PointF[] b)
        {
            for (int pokus = 0; pokus < 20; pokus++)
            {
                int n = b.Length; bool kriz = false;
                for (int i = 0; i < n && !kriz; i++)
                    for (int j = i + 2; j < n && !kriz; j++)
                    {
                        if (i == 0 && j == n - 1) continue;
                        PointF x; if (!Priesecnik(b[i], b[i + 1], b[j], b[(j + 1) % n], out x)) continue;
                        var dnu = new List<PointF> { x }; for (int k = i + 1; k <= j; k++) dnu.Add(b[k]);
                        var von = new List<PointF> { x }; for (int k = j + 1; k < n; k++) von.Add(b[k]); for (int k = 0; k <= i; k++) von.Add(b[k]);
                        b = (Math.Abs(Plocha(dnu)) >= Math.Abs(Plocha(von)) ? dnu : von).ToArray(); kriz = true;
                    }
                if (!kriz) break;
            }
            return b;
        }

        static bool Priesecnik(PointF a, PointF b, PointF c, PointF d, out PointF x)
        {
            float rx = b.X - a.X, ry = b.Y - a.Y, sx = d.X - c.X, sy = d.Y - c.Y, m = rx * sy - ry * sx; x = PointF.Empty;
            if (Math.Abs(m) < 1e-6f) return false;
            float t = ((c.X - a.X) * sy - (c.Y - a.Y) * sx) / m, u = ((c.X - a.X) * ry - (c.Y - a.Y) * rx) / m;
            if (t <= 0 || t >= 1 || u <= 0 || u >= 1) return false;
            x = new PointF(a.X + t * rx, a.Y + t * ry); return true;
        }
    }
}
