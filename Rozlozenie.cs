using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace Domceky
{
    /// <summary>Mriezka v domceku. Policka mozu ostat prazdne, rovnako ako na ploche. Cista logika bez okien.</summary>
    static class Rozlozenie
    {
        /// <summary>Ulozene policka maju prednost; co ulozene nie je alebo sa nezmesti na sirku, ide na prve volne.</summary>
        public static Dictionary<string, Point> Vypocitaj(IEnumerable<string> mena, IDictionary<string, Point> ulozene, int stlpce)
        {
            var r = new Dictionary<string, Point>(StringComparer.OrdinalIgnoreCase); var plne = new HashSet<Point>(); var zvysok = new List<string>();
            foreach (string m in mena)
            {
                Point p;
                if (ulozene.TryGetValue(m, out p) && p.X >= 0 && p.Y >= 0 && p.X < stlpce && plne.Add(p)) r[m] = p; else zvysok.Add(m);
            }
            int i = 0;
            foreach (string m in zvysok)
            {
                while (!plne.Add(new Point(i % stlpce, i / stlpce))) i++;
                r[m] = new Point(i % stlpce, i / stlpce);
            }
            return r;
        }

        /// <summary>Presunie mena tak, ze uchopena polozka skonci na cieli a ostatne si drzia vzajomnu polohu. Jedna polozka sa s obsadenym polickom vymeni.</summary>
        public static Dictionary<string, Point> Presun(Dictionary<string, Point> teraz, string[] mena, string uchopena, Point ciel, int stlpce)
        {
            var r = new Dictionary<string, Point>(teraz, StringComparer.OrdinalIgnoreCase); ciel = Orez(ciel, stlpce);
            Point odkial = teraz[uchopena];
            if (mena.Length == 1)
            {
                string tam = teraz.Where(x => x.Value == ciel).Select(x => x.Key).FirstOrDefault();
                if (tam != null) r[tam] = odkial;
                r[uchopena] = ciel; return r;
            }
            foreach (string m in mena) r.Remove(m);
            var plne = new HashSet<Point>(r.Values);
            foreach (string m in mena.OrderBy(x => string.Equals(x, uchopena, StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(x => teraz[x].Y).ThenBy(x => teraz[x].X))
            {
                Point p = Volne(plne, Orez(new Point(teraz[m].X + ciel.X - odkial.X, teraz[m].Y + ciel.Y - odkial.Y), stlpce), stlpce);
                plne.Add(p); r[m] = p;
            }
            return r;
        }

        static Point Orez(Point p, int stlpce) { return new Point(Math.Max(0, Math.Min(stlpce - 1, p.X)), Math.Max(0, p.Y)); }

        /// <summary>Najblizsie volne policko k p.</summary>
        public static Point Volne(ICollection<Point> plne, Point p, int stlpce)
        {
            Point naj = p; int d = int.MaxValue;
            for (int y = Math.Max(0, p.Y - plne.Count); y <= p.Y + plne.Count + 1; y++)
                for (int x = 0; x < stlpce; x++)
                {
                    int k = (x - p.X) * (x - p.X) + (y - p.Y) * (y - p.Y);
                    if (k < d && !plne.Contains(new Point(x, y))) { d = k; naj = new Point(x, y); }
                }
            return naj;
        }
    }
}
