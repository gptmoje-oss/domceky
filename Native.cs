using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Domceky
{
    static class Native
    {
        public const int WS_EX_TRANSPARENT = 0x20, WS_EX_TOOLWINDOW = 0x80, WS_EX_LAYERED = 0x80000, WS_EX_NOACTIVATE = 0x8000000;
        public const int WM_WINDOWPOSCHANGING = 0x46, WM_MOUSEACTIVATE = 0x21, WM_DPICHANGED = 0x2E0;
        public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; public POINT(int x, int y) { X = x; Y = y; } }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int W, H; public SIZE(int w, int h) { W = w; H = h; } }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] public struct BLENDFUNCTION { public byte Op, Flags, Alpha, Format; }
        [StructLayout(LayoutKind.Sequential)] public struct WINDOWPOS { public IntPtr hwnd, after; public int x, y, cx, cy, flags; }
        [StructLayout(LayoutKind.Sequential)] public struct MSLLHOOKSTRUCT { public POINT pt; public int mouseData, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)]
        public struct BITMAPINFOHEADER { public int size, w, h; public short planes, bits; public int comp, sizeImg, xppm, yppm, used, important; }
        [StructLayout(LayoutKind.Sequential)] public struct BITMAP { public int type, w, h, widthBytes; public short planes, bits; public IntPtr data; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct SHFILEOPSTRUCT
        {
            public IntPtr hwnd; public uint func;
            [MarshalAs(UnmanagedType.LPWStr)] public string from;
            [MarshalAs(UnmanagedType.LPWStr)] public string to;
            public ushort flags;
            [MarshalAs(UnmanagedType.Bool)] public bool aborted;
            public IntPtr mappings;
            [MarshalAs(UnmanagedType.LPWStr)] public string title;
        }
        public delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);

        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pos, ref SIZE size, IntPtr src, ref POINT srcPos, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
        [DllImport("gdi32.dll")] static extern int GetObject(IntPtr h, int size, out BITMAP b);
        [DllImport("gdi32.dll")] static extern int GetDIBits(IntPtr dc, IntPtr bmp, int start, int lines, [Out] int[] bits, ref BITMAPINFOHEADER bi, int usage);
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id, HookProc p, IntPtr mod, int thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, int f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string s);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr64(IntPtr h, int i, IntPtr v);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong32(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, int flags);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h, IntPtr pid);
        [DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool AttachThreadInput(int a, int b, bool on);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr h, int m, IntPtr w, IntPtr l, int flags, int ms, out IntPtr res);
        [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] static extern int GetDpiForWindow(IntPtr h);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHFileOperation(ref SHFILEOPSTRUCT op);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern void SHChangeNotify(int ev, int flags, string a, IntPtr b);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool WritePrivateProfileString(string s, string k, string v, string f);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetPrivateProfileString(string s, string k, string d, StringBuilder b, int n, string f);
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromPoint(POINT p, out Accessibility.IAccessible acc, [MarshalAs(UnmanagedType.Struct)] out object child);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string p, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory f);

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

        public static void EnableDpi()
        {
            try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (EntryPointNotFoundException) { }
            SetProcessDPIAware();
        }

        public static float Scale(IntPtr h)
        {
            try { int d = GetDpiForWindow(h); if (d > 0) return d / 96f; } catch (EntryPointNotFoundException) { }
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
        }

        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        /// <summary>Domcek nema fokus, preto sa na Control.ModifierKeys neda spolahnut.</summary>
        public static bool Ctrl { get { return GetAsyncKeyState(0x11) < 0; } }

        public static string ClassOf(IntPtr h)
        {
            var sb = new StringBuilder(64); GetClassName(h, sb, 64); return sb.ToString();
        }

        public static string IniGet(string file, string section, string key)
        {
            var sb = new StringBuilder(2048); GetPrivateProfileString(section, key, "", sb, sb.Capacity, file); return sb.ToString();
        }

        public static void SetOwner(IntPtr h, IntPtr owner)
        {
            if (IntPtr.Size == 8) SetWindowLongPtr64(h, -8, owner); else SetWindowLong32(h, -8, owner.ToInt32());
        }

        // Okno po kresleni na ploche nema fokus; Windows ho bez tohto pripojenia odmietne dat.
        public static void ForceForeground(IntPtr h)
        {
            int me = GetCurrentThreadId(), other = GetWindowThreadProcessId(GetForegroundWindow(), IntPtr.Zero);
            bool at = other != 0 && other != me && AttachThreadInput(me, other, true);
            SetForegroundWindow(h);
            if (at) AttachThreadInput(me, other, false);
        }

        public static void Present(IntPtr h, Bitmap bmp, Point at)
        {
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), hb = bmp.GetHbitmap(Color.FromArgb(0)), old = SelectObject(mem, hb);
            try
            {
                var pos = new POINT(at.X, at.Y); var size = new SIZE(bmp.Width, bmp.Height); var src = new POINT(0, 0);
                var bf = new BLENDFUNCTION { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
                UpdateLayeredWindow(h, screen, ref pos, ref size, mem, ref src, 0, ref bf, 2);
            }
            finally { SelectObject(mem, old); DeleteObject(hb); DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen); }
        }

        /// <summary>Je pod bodom konkretna ikona (a nie prazdna plocha)?</summary>
        public static bool IconAt(Point p)
        {
            try
            {
                Accessibility.IAccessible acc; object child;
                if (AccessibleObjectFromPoint(new POINT(p.X, p.Y), out acc, out child) != 0) return false;
                if (child is int && (int)child != 0) return true;
                object role = typeof(Accessibility.IAccessible).GetProperty("accRole").GetValue(acc, new object[] { 0 });
                return role is int && (int)role == 34; // ROLE_SYSTEM_LISTITEM
            }
            catch (Exception) { return false; }
        }

        public static Bitmap ShellImage(string path, int px)
        {
            try
            {
                Guid iid = typeof(IShellItemImageFactory).GUID; IShellItemImageFactory f; IntPtr hbm;
                if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out f) == 0 && f.GetImage(new SIZE(px, px), 0, out hbm) == 0)
                    try { return FromHbitmap(hbm); } finally { DeleteObject(hbm); }
            }
            catch (Exception) { }
            try { using (Icon i = Icon.ExtractAssociatedIcon(path)) return i.ToBitmap(); }
            catch (Exception) { return SystemIcons.Application.ToBitmap(); }
        }

        static Bitmap FromHbitmap(IntPtr hbm)
        {
            BITMAP b; GetObject(hbm, Marshal.SizeOf(typeof(BITMAP)), out b);
            var bi = new BITMAPINFOHEADER { size = 40, w = b.w, h = -b.h, planes = 1, bits = 32 };
            var px = new int[b.w * b.h];
            IntPtr dc = GetDC(IntPtr.Zero);
            GetDIBits(dc, hbm, 0, b.h, px, ref bi, 0);
            ReleaseDC(IntPtr.Zero, dc);
            bool alpha = false;
            foreach (int v in px) if ((v & unchecked((int)0xFF000000)) != 0) { alpha = true; break; }
            if (!alpha) for (int i = 0; i < px.Length; i++) px[i] |= unchecked((int)0xFF000000);
            var bmp = new Bitmap(b.w, b.h, PixelFormat.Format32bppPArgb);
            BitmapData d = bmp.LockBits(new Rectangle(0, 0, b.w, b.h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            Marshal.Copy(px, 0, d.Scan0, px.Length);
            bmp.UnlockBits(d);
            return bmp;
        }
    }
}
