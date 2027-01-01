using System;
using System.Drawing;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Jednoriadkove okno na premenovanie polozky.</summary>
    class NoveMeno : Form
    {
        readonly TextBox t = new TextBox();
        public string Meno { get { return t.Text.Trim(); } }
        public NoveMeno(string meno, int oznacit, float s)
        {
            Func<float, int> I = v => (int)Math.Round(v * s);
            Text = Jazyk.T("Premenovať"); AutoScaleMode = AutoScaleMode.None; Font = new Font("Segoe UI", 13 * s, GraphicsUnit.Pixel); BackColor = Color.White;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; ShowInTaskbar = false; TopMost = true; StartPosition = FormStartPosition.Manual; ClientSize = new Size(I(320), I(96));
            t.SetBounds(I(14), I(14), I(292), I(26)); t.Text = meno; Controls.Add(t);
            var zrus = new Button { Text = Jazyk.T("Zrušiť"), DialogResult = DialogResult.Cancel }; zrus.SetBounds(I(92), I(54), I(92), I(30)); Controls.Add(zrus);
            var ok = new Button { Text = Jazyk.T("Premenovať"), DialogResult = DialogResult.OK }; ok.SetBounds(I(192), I(54), I(114), I(30)); Controls.Add(ok);
            AcceptButton = ok; CancelButton = zrus;
            Shown += delegate { Native.ForceForeground(Handle); t.Focus(); t.Select(0, oznacit); };
        }
    }
}
