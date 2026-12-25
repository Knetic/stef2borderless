// Place EF2Borderless.exe alongside EF2.exe.
// Build with the .NET Framework compiler: csc /target:winexe /out:EF2Borderless.exe EF2Borderless.cs
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class EF2Borderless {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr w, int index, int value);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w, out RECT r);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr w, out RECT r);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr w);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr w, out uint process);
    delegate bool Visit(IntPtr w, IntPtr param);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit, IntPtr param);
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int l,t,r,b; }
    const int Style = -16, Frame = 0x00CF0000, Popup = unchecked((int)0x80000000);
    static readonly Regex Video = new Regex(@"^(?:seta|set)[ \t]+(?:r_fullscreen|r_mode|r_customwidth|r_customheight|r_customaspect|vid_xpos|vid_ypos)[ \t]+[^\r\n]*\r?\n?", RegexOptions.IgnoreCase | RegexOptions.Multiline);
    static readonly Encoding Bytes = Encoding.GetEncoding(28591);
    static readonly string Dir = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string Profile = Path.Combine(Dir, "base", Environment.UserName + ".cfg");

    // EF2 saves command-line display overrides to disk. Restore only the
    // previous display lines after exit, leaving controls and other changes intact.
    static void RestoreVideo(string prior) {
        string current = File.ReadAllText(Profile, Bytes);
        if (current == prior || !current.StartsWith("// generated") || !current.Contains("// Cvars")) return;
        StringBuilder original = new StringBuilder();
        foreach (Match m in Video.Matches(prior)) original.Append(m.Value);
        string rest = Video.Replace(current, "");
        int pos = rest.IndexOf("seta ", rest.IndexOf("// Cvars", StringComparison.Ordinal), StringComparison.Ordinal);
        if (pos < 0) return;
        string result = rest.Insert(pos, original.ToString());
        if (result == current) return;
        string tmp = Profile + "." + Guid.NewGuid().ToString("N") + ".tmp";
        File.WriteAllText(tmp, result, Bytes);
        File.Replace(tmp, Profile, null);
    }
    static bool Fit(IntPtr w, int pid, Rectangle bounds) {
        uint owner;
        RECT client, outer;
        if (GetWindowThreadProcessId(w,out owner)==0 || owner!=pid || IsIconic(w) ||
            !GetClientRect(w,out client) || !GetWindowRect(w,out outer)) return false;
        int style = GetWindowLong(w, Style);
        if (Math.Abs(client.r-bounds.Width)>50 || Math.Abs(client.b-bounds.Height)>100) return false;
        if ((style & Frame)!=0) {
            SetWindowLong(w,Style,(style & ~Frame) | Popup);
        }
        if ((style & Frame)!=0 || outer.l!=bounds.Left || outer.t!=bounds.Top ||
            outer.r!=bounds.Right || outer.b!=bounds.Bottom) {
            // FRAMECHANGED, NOACTIVATE, NOZORDER, NOOWNERZORDER
            SetWindowPos(w,IntPtr.Zero,bounds.X,bounds.Y,bounds.Width,bounds.Height,0x234);
        }
        return (GetWindowLong(w,Style) & Frame)==0 && GetWindowRect(w,out outer) &&
            outer.l==bounds.Left && outer.t==bounds.Top && outer.r==bounds.Right && outer.b==bounds.Bottom &&
            GetClientRect(w,out client) && client.r==bounds.Width && client.b==bounds.Height;
    }
    [STAThread] static int Main() {
        try {
            SetProcessDPIAware();
            if (Process.GetProcessesByName("EF2").Length > 0) throw new Exception("Close Elite Force II before starting another session.");
            string before = File.ReadAllText(Profile, Bytes);
            Rectangle b = Screen.PrimaryScreen.Bounds;
            string args = "+set r_fullscreen 0 +set r_mode -1 +set r_customwidth " + b.Width +
                " +set r_customheight " + b.Height + " +set r_customaspect 1 +set vid_xpos 0 +set vid_ypos 0";
            ProcessStartInfo info = new ProcessStartInfo(Path.Combine(Dir,"EF2.exe"),args);
            info.WorkingDirectory = Dir;
            info.UseShellExecute = false;
            using (Process p = Process.Start(info)) {
                bool fitted = false;
                while (!p.WaitForExit(fitted ? 750 : 100)) {
                    try {
                        bool matched = false;
                        EnumWindows(delegate(IntPtr w, IntPtr unused) {
                            matched = Fit(w,p.Id,b);
                            return !matched;
                        },IntPtr.Zero);
                        if (matched) {
                            fitted = true;
                        }
                    } catch (InvalidOperationException) { if (!p.HasExited) throw; }
                }
                RestoreVideo(before);
                return fitted ? 0 : 2;
            }
        } catch (Exception e) {
            MessageBox.Show(e.Message, "Elite Force II borderless", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
