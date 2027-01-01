using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Maly panel: meno, farba, tvar. Kazda zmena sa hned ukaze v nahlade.</summary>
    class PanelDomceka : Form
    {
        public string Nazov { get { return meno.Text.Trim(); } }
        public Color Farba; public string Tvar;
        public event Action Zmena;
        readonly TextBox meno = new TextBox(); readonly Button ok = new Button();
        readonly float s; readonly bool novy;

        public PanelDomceka(string nadpis, string tlacidlo, string nazov, Color farba, string tvar, float scale, bool novy)
        {
            s = scale; Farba = farba; Tvar = tvar; this.novy = novy;
            Text = nadpis; AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", 13 * s, GraphicsUnit.Pixel);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; KeyPreview = true;
            BackColor = Color.White; ClientSize = Z(316, 292);

            Popis("Názov", 12); meno.SetBounds(I(16), I(34), I(284), I(26)); meno.MaxLength = 60; meno.Text = nazov; Controls.Add(meno);
            Popis("Farba", 70);
            Color[] farby = Farby.Paleta.Select(ColorTranslator.FromHtml).ToArray();
            for (int i = 0; i < farby.Length; i++)
            {
                Color c = farby[i]; var b = Dlazdica(16 + i % 6 * 48, 92 + i / 6 * 36, 42, 30);
                b.Paint += (o, e) => { Vypln(e.Graphics, b, c, Farba.ToArgb() == c.ToArgb()); };
                b.Click += delegate { Farba = c; Zmenene(); };
            }
            var ina = Dlazdica(16 + 4 * 48, 128, 90, 30); ina.Text = "Iná…";
            ina.Click += delegate { using (var d = new ColorDialog { Color = Farba, FullOpen = true }) if (d.ShowDialog(this) == DialogResult.OK) { Farba = Color.FromArgb(255, d.Color); Zmenene(); } };
            Popis("Tvar", 166);
            for (int i = 0; i < Tvary.Vsetky.Length; i++)
            {
                string t = Tvary.Vsetky[i]; var b = Dlazdica(16 + i * 72, 188, 66, 46); b.AccessibleName = Tvary.Nazvy[i];
                b.Paint += (o, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (GraphicsPath p = Tvary.Obrys(t, new SizeF(38 * s, 30 * s), s * .6f))
                    {
                        e.Graphics.TranslateTransform((b.Width - 38 * s) / 2, (b.Height - 30 * s) / 2);
                        using (var br = new SolidBrush(Tvar == t ? Farba : Color.FromArgb(205, 210, 218))) e.Graphics.FillPath(br, p);
                    }
                };
                b.Click += delegate { Tvar = t; Zmenene(); };
            }
            var zrus = new Button { Text = "Zrušiť", DialogResult = DialogResult.Cancel }; zrus.SetBounds(I(108), I(250), I(90), I(30)); Controls.Add(zrus);
            ok.Text = tlacidlo; ok.SetBounds(I(206), I(250), I(94), I(30)); Controls.Add(ok);
            ok.Click += delegate { DialogResult = DialogResult.OK; Close(); }; zrus.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = zrus;
            meno.TextChanged += delegate { Zmenene(); }; ok.Enabled = Nazov != "";
        }

        int I(float v) { return (int)Math.Round(v * s); }
        Size Z(float w, float h) { return new Size(I(w), I(h)); }
        void Popis(string t, int y) { var l = new Label { Text = t, ForeColor = Color.FromArgb(90, 95, 105) }; l.SetBounds(I(14), I(y), I(200), I(20)); Controls.Add(l); }
        Button Dlazdica(int x, int y, int w, int h)
        {
            var b = new Button { FlatStyle = FlatStyle.Flat, TabStop = true }; b.FlatAppearance.BorderColor = Color.FromArgb(215, 218, 224); b.SetBounds(I(x), I(y), I(w), I(h)); Controls.Add(b); return b;
        }
        void Vypln(Graphics g, Control b, Color c, bool vybrana)
        {
            using (var br = new SolidBrush(c)) g.FillRectangle(br, b.ClientRectangle);
            if (!vybrana) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = new Pen(Farby.TextNa(c), 2.5f * s)) g.DrawLines(p, new[] { new PointF(14 * s, 15 * s), new PointF(19 * s, 21 * s), new PointF(29 * s, 9 * s) });
        }
        void Zmenene() { ok.Enabled = Nazov != ""; foreach (Control c in Controls) if (c is Button) c.Invalidate(); if (Zmena != null) Zmena(); }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Native.ForceForeground(Handle); meno.Focus(); meno.SelectAll(); }
        // Obycajne oznacovanie ikon na ploche nema zacat otravovat: klik mimo prazdneho panela ho zavrie.
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (novy && Visible && Nazov == "" && OwnedForms.Length == 0 && CanFocus) Close(); }

        public static Point Vedla(Rectangle r, Size panel)
        {
            Rectangle w = Screen.FromRectangle(r).WorkingArea;
            int x = r.Right + 12; if (x + panel.Width > w.Right) x = r.X - panel.Width - 12; if (x < w.X) x = w.Right - panel.Width - 12;
            return new Point(x, Math.Max(w.Y, Math.Min(r.Y, w.Bottom - panel.Height)));
        }
    }
}
