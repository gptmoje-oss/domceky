using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Domceky
{
    /// <summary>Co je prave oznacene na ploche. Pyta sa priamo Prieskumnika, nic v nom nemeni.</summary>
    static class VyberPlochy
    {
        static object Get(object o, string n) { return o.GetType().InvokeMember(n, BindingFlags.GetProperty, null, o, null); }
        static object Call(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, BindingFlags.InvokeMethod, null, o, a); }

        public static List<string> Cesty()
        {
            object sw = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39"))); // ShellWindows
            var mod = new ParameterModifier(5); mod[3] = true;
            object browser = sw.GetType().InvokeMember("FindWindowSW", BindingFlags.InvokeMethod, null, sw, new object[] { 0, null, 8, 0, 1 }, new[] { mod }, null, null);
            object items = Call(Get(browser, "Document"), "SelectedItems");
            var r = new List<string>(); int n = (int)Get(items, "Count");
            for (int i = 0; i < n; i++)
            {
                object it = Call(items, "Item", i);
                if (!(bool)Get(it, "IsFileSystem")) continue; // Tento pocitac, Kos...
                string p = (string)Get(it, "Path");
                if (!string.IsNullOrEmpty(p) && Store.Exists(p) && !string.Equals(p, Application.ExecutablePath, StringComparison.OrdinalIgnoreCase)) r.Add(p);
            }
            return r;
        }
    }
}
