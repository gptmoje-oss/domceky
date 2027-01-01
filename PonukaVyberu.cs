using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Mala ponuka pri oznacenych ikonach. Neberie fokus, takze oznacenie na ploche ostane.</summary>
    class PonukaVyberu : Form
    {
        public event Action Novy; public event Action<Dom> DoDomu;
        protected override CreateParams CreateParams { get { CreateParams p = base.CreateParams; p.ExStyle |= Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW | 8; return p; } }
        protected override bool ShowWithoutActivation { get { return true; } }

        public PonukaVyberu(int pocet, IEnumerable<Dom> domy, float s)
        {
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.White; Font = new Font("Segoe UI", 13 * s, GraphicsUnit.Pixel);
            Func<float, int> I = v => (int)Math.Round(v * s);
            int w = I(230), y = I(10), x = I(10);
            var l = new Label { Text = Jazyk.T("Označené: {0}", pocet), ForeColor = Color.FromArgb(90, 95, 105) }; l.SetBounds(x, y, w, I(20)); Controls.Add(l); y += I(24);
            var novy = Tlacidlo(Jazyk.T("Zavrieť do nového domčeka"), Color.White); novy.SetBounds(x, y, w, I(32)); novy.Click += delegate { Novy(); }; y += I(38);
            Dom[] d = domy.ToArray();
            if (d.Length > 0) { var l2 = new Label { Text = Jazyk.T("Presunúť do domčeka"), ForeColor = Color.FromArgb(90, 95, 105) }; l2.SetBounds(x, y, w, I(20)); Controls.Add(l2); y += I(22); }
            var panel = new Panel { AutoScroll = true }; int riadok = I(34), vyska = Math.Min(d.Length, 8) * riadok; panel.SetBounds(x, y, w, vyska); if (d.Length > 0) Controls.Add(panel);
            int bw = d.Length > 8 ? w - SystemInformation.VerticalScrollBarWidth : w;
            for (int i = 0; i < d.Length; i++) { Dom dom = d[i]; var b = Tlacidlo(dom.Nazov, dom.Farba); b.Parent = panel; b.SetBounds(0, i * riadok, bw, I(30)); b.Click += delegate { DoDomu(dom); }; }
            ClientSize = new Size(w + 2 * x, y + vyska + I(8));
        }

        Button Tlacidlo(string t, Color c)
        {
            var b = new Button { Text = t, UseMnemonic = false, AutoEllipsis = true, FlatStyle = FlatStyle.Flat, BackColor = c, ForeColor = Farby.TextNa(c), TextAlign = ContentAlignment.MiddleLeft };
            b.FlatAppearance.BorderColor = Farby.Mix(c, Color.Black, .18f); Controls.Add(b); return b;
        }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var p = new Pen(Color.FromArgb(190, 195, 205))) e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1); }
    }
}
