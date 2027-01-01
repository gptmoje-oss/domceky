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
        /// <summary>Panel je schovany, lebo sa prave kresli vlastny tvar.</summary>
        public bool Kresli; public Rectangle Miesto;
        public Color Farba; public string Tvar;
        public event Action Zmena, KreslitVlastny;
        readonly TextBox meno = new TextBox(); readonly Button ok = new Button();
        readonly float s; readonly bool novy;
        public bool JeNovy { get { return novy; } }

        public PanelDomceka(string nadpis, string tlacidlo, string nazov, Color farba, string tvar, float scale, bool novy)
        {
            s = scale; Farba = farba; Tvar = tvar; this.novy = novy;
            Text = nadpis; AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", 13 * s, GraphicsUnit.Pixel);
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; KeyPreview = true;
            BackColor = Color.White; ClientSize = Z(316, 344);

            Popis(Jazyk.T("Názov"), 12); meno.SetBounds(I(16), I(34), I(284), I(26)); meno.MaxLength = 60; meno.Text = nazov; Controls.Add(meno);
            Popis(Jazyk.T("Farba"), 70);
            Color[] farby = Farby.Paleta.Select(ColorTranslator.FromHtml).ToArray();
            for (int i = 0; i < farby.Length; i++)
            {
                Color c = farby[i]; var b = Dlazdica(16 + i % 6 * 48, 92 + i / 6 * 36, 42, 30);
                b.Paint += (o, e) => { Vypln(e.Graphics, b, c, Farba.ToArgb() == c.ToArgb()); };
                b.Click += delegate { Farba = c; Zmenene(); };
            }
            var ina = Dlazdica(16 + 4 * 48, 128, 90, 30); ina.Text = Jazyk.T("Iná…");
            ina.Click += delegate { using (var d = new ColorDialog { Color = Farba, FullOpen = true }) if (d.ShowDialog(this) == DialogResult.OK) { Farba = Color.FromArgb(255, d.Color); Zmenene(); } };
            Popis(Jazyk.T("Tvar"), 166);
            var bubliny = new ToolTip();
            for (int i = 0; i < Tvary.Vsetky.Length; i++)
            {
                string t = Tvary.Vsetky[i]; var b = Dlazdica(16 + i % 4 * 72, 188 + i / 4 * 52, 66, 46); b.AccessibleName = Jazyk.T(Tvary.Nazvy[i]); bubliny.SetToolTip(b, Jazyk.T(Tvary.Nazvy[i]));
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
            var vl = Dlazdica(16 + 3 * 72, 240, 66, 46); vl.AccessibleName = Jazyk.T("Vlastný tvar"); bubliny.SetToolTip(vl, Jazyk.T("Nakresliť vlastný tvar"));
            vl.Paint += (o, e) =>
            {
                Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; bool moj = VolnyTvar.Body(Tvar) != null; g.TranslateTransform((vl.Width - 38 * s) / 2, (vl.Height - 30 * s) / 2);
                if (moj) using (GraphicsPath p = Tvary.Obrys(Tvar, new SizeF(38 * s, 30 * s), s * .6f)) using (var br = new SolidBrush(Farba)) { g.FillPath(br, p); return; }
                // Ceruzka a kusok ciary.
                using (var p = new Pen(Color.FromArgb(150, 157, 168), 2.2f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawCurve(p, new[] { new PointF(3 * s, 25 * s), new PointF(9 * s, 20 * s), new PointF(14 * s, 27 * s), new PointF(20 * s, 24 * s) });
                using (var br = new SolidBrush(Color.FromArgb(90, 97, 110))) { g.FillPolygon(br, new[] { new PointF(20 * s, 24 * s), new PointF(21.5f * s, 17.5f * s), new PointF(26.5f * s, 22.5f * s) }); g.FillPolygon(br, new[] { new PointF(22.8f * s, 16.2f * s), new PointF(33 * s, 6 * s), new PointF(38 * s, 11 * s), new PointF(27.8f * s, 21.2f * s) }); }
            };
            vl.Click += delegate { if (KreslitVlastny != null) KreslitVlastny(); };
            var zrus = new Button { Text = Jazyk.T("Zrušiť"), DialogResult = DialogResult.Cancel }; zrus.SetBounds(I(108), I(302), I(90), I(30)); Controls.Add(zrus);
            ok.Text = tlacidlo; ok.SetBounds(I(206), I(302), I(94), I(30)); Controls.Add(ok);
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
        public void Nastav(string tvar) { Tvar = tvar; Zmenene(); meno.Focus(); meno.SelectAll(); }
        void Zmenene() { ok.Enabled = Nazov != ""; foreach (Control c in Controls) if (c is Button) c.Invalidate(); if (Zmena != null) Zmena(); }

        protected override void OnShown(EventArgs e) { base.OnShown(e); Native.ForceForeground(Handle); meno.Focus(); meno.SelectAll(); }
        // Obycajne oznacovanie ikon na ploche nema zacat otravovat: klik mimo prazdneho panela ho zavrie.
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (novy && !Kresli && Visible && Nazov == "" && OwnedForms.Length == 0 && CanFocus) Close(); }

        public static Point Vedla(Rectangle r, Size panel)
        {
            Rectangle w = Screen.FromRectangle(r).WorkingArea;
            int x = r.Right + 12; if (x + panel.Width > w.Right) x = r.X - panel.Width - 12; if (x < w.X) x = w.Right - panel.Width - 12;
            return new Point(x, Math.Max(w.Y, Math.Min(r.Y, w.Bottom - panel.Height)));
        }
    }
}
