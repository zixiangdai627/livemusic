using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LiveMusic
{
    // ============================ 进度条 ============================
    internal class ProgressBarX : Control
    {
        private int val = 0;

        public ProgressBarX()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
                     | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
        }

        public int Value
        {
            get { return val; }
            set
            {
                if (value < 0) value = 0;
                if (value > 100) value = 100;
                if (val == value) return;
                val = value;
                Invalidate();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : T.Card);

            int r = Height / 2;
            Gfx.Fill(g, new Rectangle(0, 0, Width - 1, Height - 1), r, T.InputBg);
            if (val > 0)
            {
                int w = (int)((Width - 1) * val / 100.0);
                if (w < Height) w = Height;
                Gfx.Fill(g, new Rectangle(0, 0, w, Height - 1), r, T.Accent);
            }
        }
    }

    // ============================ 安装逻辑 ============================
    internal static class Installer
    {
        public const string AppName = "直播人数监控";   // 身份标识，别翻译
        public static string AppDisplay { get { return L.T("直播人数监控"); } }   // 界面显示用
        public const string AppExe = "LiveMusic.exe";
        public const string UninstExe = "uninstall.exe";
        public const string Version = "1.2.0";
        public const string RegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\LiveMusic";

        public static string DefaultDir()
        {
            return Path.Combine(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"), "LiveMusic");
        }

        public static string InstalledDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegKey))
                {
                    if (k != null)
                    {
                        string d = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(d)) return d;
                    }
                }
            }
            catch { }
            return DefaultDir();
        }

        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RegKey))
                {
                    if (k == null) return false;
                    string d = k.GetValue("InstallLocation") as string;
                    return !string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, AppExe));
                }
            }
            catch { return false; }
        }

        // ------------------------------ 安装 ------------------------------
        public static bool Install(string dir, bool desktop, bool startup,
                                   Action<int, string> report, out string error)
        {
            error = "";
            try
            {
                dir = dir.Trim().TrimEnd('\\');
                if (dir.Length == 0 || !Path.IsPathRooted(dir)) { error = L.T("安装目录必须是完整路径"); return false; }
                if (dir.Length <= 3) { error = L.T("不能装到磁盘根目录"); return false; }

                report(6, L.T("正在结束运行中的程序…"));
                KillApp(dir);

                report(15, L.T("正在创建目录…"));
                Directory.CreateDirectory(dir);

                report(30, L.T("正在释放主程序…"));
                string exePath = Path.Combine(dir, AppExe);
                using (Stream src = OpenPayload())
                {
                    if (src == null) { error = L.T("安装包内部数据损坏"); return false; }
                    using (FileStream fs = new FileStream(exePath, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buf = new byte[81920];
                        int n;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                    }
                }

                report(46, L.T("正在写入默认配置…"));
                string cfgPath = Path.Combine(dir, "config.ini");
                if (!File.Exists(cfgPath)) File.WriteAllText(cfgPath, DefaultConfig(), new UTF8Encoding(false));

                report(56, L.T("正在生成卸载程序…"));
                string uninstPath = Path.Combine(dir, UninstExe);
                try
                {
                    if (!string.Equals(Path.GetFullPath(Application.ExecutablePath),
                                       Path.GetFullPath(uninstPath), StringComparison.OrdinalIgnoreCase))
                        File.Copy(Application.ExecutablePath, uninstPath, true);
                }
                catch (Exception ex) { error = L.T("无法写入卸载程序: ") + ex.Message; return false; }

                report(66, L.T("正在创建开始菜单快捷方式…"));
                MakeShortcut(StartMenuLnk(), exePath, "", AppName, exePath);
                if (desktop) MakeShortcut(DesktopLnk(), exePath, "", AppName, exePath);
                else TryDelete(DesktopLnk());

                if (startup) MakeShortcut(StartupLnk(), exePath, "--tray", AppName + L.T("（开机启动）"), exePath);
                else TryDelete(StartupLnk());

                report(82, L.T("正在写入注册表…"));
                WriteRegistry(dir, exePath, uninstPath);

                report(94, L.T("正在校验…"));
                if (!File.Exists(exePath)) { error = L.T("主程序未能写入"); return false; }

                report(100, L.T("安装完成"));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // 由界面在「完成」时调用：先关安装程序再拉起，避免两个窗口打架
        public static void LaunchApp(string dir)
        {
            try
            {
                string exe = Path.Combine(dir, AppExe);
                if (!File.Exists(exe)) return;
                ProcessStartInfo psi = new ProcessStartInfo(exe);
                psi.WorkingDirectory = dir;
                Process.Start(psi);
            }
            catch { }
        }

        // ------------------------------ 升级 ------------------------------
        // dir 是「当前正在运行的程序所在的目录」。
        // 和注册表里的安装位置一致 → 走完整安装（保留原有快捷方式）；
        // 不一致（绿色版、手动拷到别处）→ 只就地替换文件，不碰快捷方式和注册表。
        public static bool UpdateTo(string dir, Action<int, string> report, out string error)
        {
            error = "";
            string norm = dir.Trim().TrimEnd('\\');
            string inst = InstalledDir().Trim().TrimEnd('\\');
            bool full = string.Equals(norm, inst, StringComparison.OrdinalIgnoreCase);

            if (full)
            {
                bool desktop = File.Exists(DesktopLnk());
                bool startup = File.Exists(StartupLnk());
                return Install(norm, desktop, startup, report, out error);
            }
            return InstallInPlace(norm, report, out error);
        }

        // 就地替换：只覆盖 exe（和已经存在的 uninstall.exe），其余一律不动
        public static bool InstallInPlace(string dir, Action<int, string> report, out string error)
        {
            error = "";
            try
            {
                if (dir.Length == 0 || !Path.IsPathRooted(dir)) { error = L.T("目标目录无效: ") + dir; return false; }
                if (!Directory.Exists(dir)) { error = L.T("目标目录不存在: ") + dir; return false; }

                report(15, L.T("正在结束运行中的程序…"));
                KillApp(dir);

                report(45, L.T("正在替换主程序…"));
                string exePath = Path.Combine(dir, AppExe);
                using (Stream src = OpenPayload())
                {
                    if (src == null) { error = L.T("安装包内部数据损坏"); return false; }
                    using (FileStream fs = new FileStream(exePath, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buf = new byte[81920];
                        int n;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                    }
                }

                // 只有本来就有卸载程序时才更新它
                string uninstPath = Path.Combine(dir, UninstExe);
                if (File.Exists(uninstPath))
                {
                    report(70, L.T("正在更新卸载程序…"));
                    try
                    {
                        if (!string.Equals(Path.GetFullPath(Application.ExecutablePath),
                                           Path.GetFullPath(uninstPath), StringComparison.OrdinalIgnoreCase))
                            File.Copy(Application.ExecutablePath, uninstPath, true);
                    }
                    catch { }
                }

                report(90, L.T("正在校验…"));
                if (!File.Exists(exePath)) { error = L.T("主程序未能写入"); return false; }

                report(100, L.T("更新完成"));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // ------------------------------ 卸载 ------------------------------
        public static bool Uninstall(Action<int, string> report, out string error)
        {
            error = "";
            try
            {
                string dir = InstalledDir();

                report(15, L.T("正在结束运行中的程序…"));
                KillApp(dir);

                report(35, L.T("正在删除快捷方式…"));
                TryDelete(StartMenuLnk());
                TryDelete(DesktopLnk());
                TryDelete(StartupLnk());

                report(55, L.T("正在清理注册表…"));
                try { Registry.CurrentUser.DeleteSubKeyTree(RegKey, false); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\LiveMusic", false); } catch { }

                report(75, L.T("正在删除安装目录…"));
                // 自己就在安装目录里，不能当场删自己：
                // 先清空除自身以外的所有内容，再让 cmd 等本进程退出后删自身 + 删空目录。
                // 这样不留 %TEMP% 副本，也不会剩下一个空文件夹。
                string self = Application.ExecutablePath;
                foreach (string f in Directory.GetFiles(dir))
                {
                    if (string.Equals(f, self, StringComparison.OrdinalIgnoreCase)) continue;
                    TryDelete(f);
                }
                foreach (string d in Directory.GetDirectories(dir))
                {
                    try { Directory.Delete(d, true); } catch { }
                }

                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe");
                    psi.Arguments = "/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + self + "\" & rmdir /s /q \"" + dir + "\"";
                    psi.UseShellExecute = false;
                    psi.CreateNoWindow = true;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    // 工作目录不能留在安装目录里，否则 rmdir 删不掉「当前目录」
                    psi.WorkingDirectory = Path.GetTempPath();
                    Process.Start(psi);
                }
                catch (Exception ex)
                {
                    error = ex.Message;
                    return false;
                }

                report(100, L.T("卸载完成"));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        // 由临时副本执行：等主进程退出，删干净目录，再删自己
        public static void RunCleanup(string dir, int pid)
        {
            try
            {
                try
                {
                    Process p = Process.GetProcessById(pid);
                    p.WaitForExit(8000);
                }
                catch { }
                Thread.Sleep(600);

                for (int i = 0; i < 12; i++)
                {
                    try
                    {
                        if (!Directory.Exists(dir)) break;
                        Directory.Delete(dir, true);
                        break;
                    }
                    catch { Thread.Sleep(400); }
                }
            }
            catch { }

            SelfDelete();
        }

        // ------------------------------ 内部工具 ------------------------------
        private static Stream OpenPayload()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            string[] names = asm.GetManifestResourceNames();
            for (int i = 0; i < names.Length; i++)
            {
                if (names[i] == "payload.exe") return asm.GetManifestResourceStream(names[i]);
            }
            return null;
        }

        private static void KillApp(string dir)
        {
            try
            {
                Process[] ps = Process.GetProcessesByName("LiveMusic");
                foreach (Process p in ps)
                {
                    bool ours = false;
                    try
                    {
                        string f = p.MainModule.FileName;
                        if (!string.IsNullOrEmpty(f) && f.StartsWith(dir, StringComparison.OrdinalIgnoreCase)) ours = true;
                    }
                    catch { ours = true; }
                    if (!ours) continue;
                    try { p.Kill(); p.WaitForExit(4000); } catch { }
                }
            }
            catch { }
        }

        public static string StartMenuLnk()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk");
        }

        public static string DesktopLnk()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk");
        }

        public static string StartupLnk()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), AppName + ".lnk");
        }

        public static void MakeShortcut(string lnkPath, string target, string args, string desc, string icon)
        {
            Type t = Type.GetTypeFromProgID("WScript.Shell");
            if (t == null) return;
            object sh = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnkPath });
            Type sct = sc.GetType();
            sct.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            sct.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { args == null ? "" : args });
            sct.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { desc == null ? "" : desc });
            sct.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc,
                             new object[] { Path.GetDirectoryName(target) });
            sct.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { icon + ",0" });
            sct.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        public static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }

        private static void WriteRegistry(string dir, string exePath, string uninstPath)
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RegKey))
            {
                k.SetValue("DisplayName", AppDisplay, RegistryValueKind.String);
                k.SetValue("DisplayVersion", Version, RegistryValueKind.String);
                k.SetValue("Publisher", "LiveMusic", RegistryValueKind.String);
                k.SetValue("DisplayIcon", exePath + ",0", RegistryValueKind.String);
                k.SetValue("InstallLocation", dir, RegistryValueKind.String);
                k.SetValue("UninstallString", "\"" + uninstPath + "\"", RegistryValueKind.String);
                k.SetValue("QuietUninstallString", "\"" + uninstPath + "\" --silent", RegistryValueKind.String);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                long size = 0;
                try
                {
                    foreach (string f in Directory.GetFiles(dir)) size += new FileInfo(f).Length;
                }
                catch { }
                k.SetValue("EstimatedSize", (int)(size / 1024) + 1, RegistryValueKind.DWord);
            }
            using (RegistryKey k2 = Registry.CurrentUser.CreateSubKey(@"Software\LiveMusic"))
            {
                k2.SetValue("InstallPath", dir, RegistryValueKind.String);
                k2.SetValue("Version", Version, RegistryValueKind.String);
            }
        }

        public static string DefaultConfig()
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("# " + L.T("直播人数监控") + " -> " + L.T("音乐自动播放"));
            s.AppendLine("platform=bili");
            s.AppendLine("bili_room=");
            s.AppendLine("twitch_channel=");
            s.AppendLine("douyin_room=");
            s.AppendLine("youtube_channel=");
            s.AppendLine("sessdata=");
            s.AppendLine("metric=auto");
            s.AppendLine("target_online=1");
            s.AppendLine("compare=lte");
            s.AppendLine("tolerance=0");
            s.AppendLine("poll_interval_seconds=30");
            s.AppendLine("trigger_each_poll=0");
            s.AppendLine("player=netease");
            s.AppendLine("player_path=");
            s.AppendLine("song_id=");
            s.AppendLine("song_url=");
            s.AppendLine("play_command=");
            s.AppendLine("log_to_file=1");
            s.AppendLine("language=" + L.Code);
            return s.ToString();
        }

        // ------------------------------ 自删除 ------------------------------
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CreateFileW(string name, int access, int share, IntPtr sec,
                                                 int disp, int flags, IntPtr tmpl);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileExW(string existing, string newName, int flags);

        private static void SelfDelete()
        {
            string self = Application.ExecutablePath;
            try
            {
                IntPtr h = CreateFileW(self, 0x00010000, 0x7, IntPtr.Zero, 3, 0x04000000, IntPtr.Zero);
                if (h != IntPtr.Zero && h.ToInt64() != -1) return; // 句柄留给进程退出时删除
            }
            catch { }
            try { MoveFileExW(self, null, 4); } catch { }
        }
    }

    // ============================ 安装界面 ============================
    internal sealed class SetupForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private readonly bool uninstall;
        private Input dirInput;
        private Toggle desktopTg, startupTg, autorunTg;
        private ProgressBarX bar;
        private Label statusLabel;
        private FlatBtn actionBtn, cancelBtn;
        private Dropdown langDd;
        private bool busy = false;
        private bool done = false;
        private bool runAfter = false;
        private string installedDir = null;

        public SetupForm(bool uninstallMode)
        {
            uninstall = uninstallMode;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            Text = uninstall ? L.T("卸载 ") + Installer.AppDisplay : L.T("安装 ") + Installer.AppDisplay;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(uninstall ? 560 : 720, uninstall ? 430 : 606);
            BackColor = T.Bg;
            Font = T.F(9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            if (uninstall) BuildUninstallUi();
            else BuildInstallUi();
        }

        // ------------------------------ 安装界面 ------------------------------
        private void BuildInstallUi()
        {
            BuildTitleBar(L.T("安装 ") + Installer.AppDisplay, L.T("版本 ") + Installer.Version);

            Card a = MakeCard(24, 78, 672, 140, L.T("安装位置"));
            MkLabel(a, 18, 42, 300, L.T("安装目录"), T.Muted, 8.5f);
            dirInput = new Input();
            dirInput.SetBounds(18, 66, 556, 34);
            dirInput.Value = Installer.IsInstalled() ? Installer.InstalledDir() : Installer.DefaultDir();
            a.Controls.Add(dirInput);

            FlatBtn browse = new FlatBtn();
            browse.Text = L.T("浏览");
            browse.FillColor = T.CardHi;
            browse.HoverColor = Color.FromArgb(44, 49, 62);
            browse.LineColor = T.Border;
            browse.ForeColorNormal = T.Text;
            browse.SetBounds(584, 66, 70, 34);
            browse.Click += delegate { PickDir(); };
            a.Controls.Add(browse);
            MkLabel(a, 18, 106, 636, L.T("装到当前用户目录，不需要管理员权限"), T.Dim, 8f);

            Card b = MakeCard(24, 230, 672, 170, L.T("安装选项"));
            MkLabel(b, 18, 46, 400, L.T("创建桌面快捷方式"), T.Text, 9.5f);
            desktopTg = AddToggle(b, 608, 42, true);
            MkLabel(b, 18, 84, 460, L.T("开机自动启动（启动后直接开始监控，最小化到任务栏）"), T.Text, 9.5f);
            startupTg = AddToggle(b, 608, 80, false);
            MkLabel(b, 18, 122, 400, L.T("安装完成后立即运行"), T.Text, 9.5f);
            autorunTg = AddToggle(b, 608, 118, true);

            Card c = MakeCard(24, 412, 672, 110, L.T("进度"));
            statusLabel = MkLabel(c, 18, 42, 636, L.T("准备就绪，点「开始安装」。"), T.Muted, 9f);
            bar = new ProgressBarX();
            bar.SetBounds(18, 72, 636, 10);
            c.Controls.Add(bar);

            actionBtn = new FlatBtn();
            actionBtn.Text = L.T("开始安装");
            actionBtn.FillColor = T.Accent;
            actionBtn.HoverColor = T.AccentHi;
            actionBtn.SetBounds(24, 536, 470, 46);
            actionBtn.Click += delegate { OnAction(); };
            Controls.Add(actionBtn);

            cancelBtn = new FlatBtn();
            cancelBtn.Text = L.T("取消");
            cancelBtn.FillColor = T.CardHi;
            cancelBtn.HoverColor = Color.FromArgb(44, 49, 62);
            cancelBtn.LineColor = T.Border;
            cancelBtn.ForeColorNormal = T.Text;
            cancelBtn.SetBounds(506, 536, 190, 46);
            cancelBtn.Click += delegate { Close(); };
            Controls.Add(cancelBtn);

            // 语言选择（标题栏右侧空位：460..650）
            langDd = new Dropdown();
            langDd.Keys = L.Codes;
            string[] names = new string[L.Codes.Length];
            for (int i = 0; i < L.Codes.Length; i++) names[i] = L.Name(L.Codes[i]);
            langDd.Items = names;
            langDd.Index = L.Index(L.Code);
            langDd.Font = T.F(8.5f, FontStyle.Regular);
            langDd.SetBounds(496, 16, 152, 28);
            langDd.Changed += delegate { SwitchLanguage(langDd.Keys[langDd.Index]); };
            Controls.Add(langDd);
        }

        private void SwitchLanguage(string code)
        {
            if (code == L.Code) return;
            string dir = dirInput != null ? dirInput.Value : null;
            bool d = desktopTg != null && desktopTg.Checked;
            bool s = startupTg != null && startupTg.Checked;
            bool r = autorunTg != null && autorunTg.Checked;

            L.Set(code);
            RebuildUi();

            if (dirInput != null && !string.IsNullOrEmpty(dir)) dirInput.Value = dir;
            if (desktopTg != null) desktopTg.Checked = d;
            if (startupTg != null) startupTg.Checked = s;
            if (autorunTg != null) autorunTg.Checked = r;
        }

        private void RebuildUi()
        {
            SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            foreach (Control c in old) { try { c.Dispose(); } catch { } }

            dirInput = null; desktopTg = null; startupTg = null; autorunTg = null;
            bar = null; statusLabel = null; actionBtn = null; cancelBtn = null; langDd = null;

            if (uninstall) BuildUninstallUi(); else BuildInstallUi();
            ResumeLayout();
            PerformLayout();
            Invalidate(true);
        }

        // ------------------------------ 卸载界面 ------------------------------
        private void BuildUninstallUi()
        {
            BuildTitleBar(L.T("卸载 ") + Installer.AppDisplay, "");

            Card a = MakeCard(24, 78, 512, 150, L.T("确认卸载"));
            string dir = Installer.InstalledDir();
            Label info = MkLabel(a, 18, 44, 476, L.T("将从下面的目录中删除程序、快捷方式和注册表项。"), T.Text, 9f);
            info.AutoSize = false;
            info.Height = 20;
            Label pathLabel = MkLabel(a, 18, 74, 476, dir, T.Muted, 8.5f);
            Label warn = MkLabel(a, 18, 108, 476, L.T("注意：安装目录里的 config.ini 也会被删除，需要保留请先备份。"), T.Warn, 8.5f);
            warn.AutoSize = false;
            warn.Height = 20;

            Card c = MakeCard(24, 240, 512, 92, L.T("进度"));
            statusLabel = MkLabel(c, 18, 42, 476, L.T("准备就绪。"), T.Muted, 9f);
            bar = new ProgressBarX();
            bar.SetBounds(18, 66, 476, 10);
            c.Controls.Add(bar);

            actionBtn = new FlatBtn();
            actionBtn.Text = L.T("卸载");
            actionBtn.FillColor = Color.FromArgb(185, 55, 62);
            actionBtn.HoverColor = Color.FromArgb(210, 70, 78);
            actionBtn.SetBounds(24, 346, 340, 42);
            actionBtn.Click += delegate { OnAction(); };
            Controls.Add(actionBtn);

            cancelBtn = new FlatBtn();
            cancelBtn.Text = L.T("取消");
            cancelBtn.FillColor = T.CardHi;
            cancelBtn.HoverColor = Color.FromArgb(44, 49, 62);
            cancelBtn.LineColor = T.Border;
            cancelBtn.ForeColorNormal = T.Text;
            cancelBtn.SetBounds(376, 346, 160, 42);
            cancelBtn.Click += delegate { Close(); };
            Controls.Add(cancelBtn);
        }

        // ------------------------------ 公共构件 ------------------------------
        private void BuildTitleBar(string title, string sub)
        {
            int w = ClientSize.Width;

            Label dot = new Label();
            dot.AutoSize = false;
            dot.SetBounds(22, 15, 26, 20);
            dot.Text = "●";
            dot.Font = T.F(12f, FontStyle.Regular);
            dot.ForeColor = T.Accent;
            dot.BackColor = T.Bg;
            dot.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(dot);

            Label t = new Label();
            t.AutoSize = false;
            t.SetBounds(52, sub.Length > 0 ? 12 : 20, 414, 26);
            t.Text = title;
            t.Font = T.F(11.5f, FontStyle.Bold);
            t.ForeColor = T.Text;
            t.BackColor = T.Bg;
            t.TextAlign = ContentAlignment.MiddleLeft;
            t.MouseDown += DragMove;
            Controls.Add(t);

            if (sub.Length > 0)
            {
                Label s = new Label();
                s.AutoSize = false;
                s.SetBounds(52, 36, 414, 18);
                s.Text = sub;
                s.Font = T.F(8.5f, FontStyle.Regular);
                s.ForeColor = T.Muted;
                s.BackColor = T.Bg;
                s.TextAlign = ContentAlignment.MiddleLeft;
                s.MouseDown += DragMove;
                Controls.Add(s);
            }

            FlatBtn close = new FlatBtn();
            close.Text = "✕";
            close.Font = T.F(10f, FontStyle.Regular);
            close.FillColor = T.Bg;
            close.HoverColor = Color.FromArgb(120, 40, 46);
            close.ForeColorNormal = T.Muted;
            close.SetBounds(w - 56, 16, 36, 28);
            close.Click += delegate { if (!busy) Close(); };
            Controls.Add(close);

            MouseDown += DragMove;
        }

        private void DragMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        private Card MakeCard(int x, int y, int w, int h, string title)
        {
            Card c = new Card();
            c.SetBounds(x, y, w, h);
            Controls.Add(c);
            Label l = new Label();
            l.AutoSize = false;
            l.SetBounds(18, 14, w - 36, 20);
            l.Text = title;
            l.Font = T.F(9.5f, FontStyle.Bold);
            l.ForeColor = T.Text;
            l.BackColor = T.Card;
            l.TextAlign = ContentAlignment.MiddleLeft;
            c.Controls.Add(l);
            return c;
        }

        private Label MkLabel(Control parent, int x, int y, int w, string text, Color c, float size)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.SetBounds(x, y, w, 18);
            l.Text = text;
            l.Font = T.F(size, FontStyle.Regular);
            l.ForeColor = c;
            l.BackColor = parent is Card ? T.Card : T.Bg;
            l.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(l);
            return l;
        }

        private Toggle AddToggle(Control parent, int x, int y, bool on)
        {
            Toggle t = new Toggle();
            t.SetBounds(x, y, 46, 26);
            t.Checked = on;
            parent.Controls.Add(t);
            return t;
        }

        private void PickDir()
        {
            FolderBrowserDialog d = new FolderBrowserDialog();
            d.Description = L.T("选择安装目录");
            d.SelectedPath = Installer.DefaultDir();
            if (d.ShowDialog(this) == DialogResult.OK && d.SelectedPath.Length > 0)
                dirInput.Value = Path.Combine(d.SelectedPath, "LiveMusic");
        }

        // ------------------------------ 动作 ------------------------------
        private void OnAction()
        {
            if (busy) return;
            if (done)
            {
                // 先关自己，再拉起主程序
                done = false;
                Close();
                Application.Exit();
                if (runAfter && installedDir != null) Installer.LaunchApp(installedDir);
                return;
            }

            if (uninstall) DoUninstall();
            else DoInstall();
        }

        private void DoInstall()
        {
            string dir = dirInput.Value.Trim();
            if (dir.Length == 0)
            {
                SetStatus(L.T("请填写安装目录。"), T.Err);
                return;
            }

            SetBusy(true);
            bar.Value = 0;
            SetStatus(L.T("正在安装…"), T.Muted);
            bool desktop = desktopTg.Checked, startup = startupTg.Checked;
            runAfter = autorunTg.Checked;
            installedDir = null;

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                bool ok = Installer.Install(dir, desktop, startup, Report, out err);
                if (ok) installedDir = dir;
                Finish(ok, ok ? L.T("安装完成。") : L.T("安装失败: ") + err, ok);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void DoUninstall()
        {
            if (!Installer.IsInstalled())
            {
                SetStatus(L.T("注册表里没有找到安装记录，可能已经卸载过了。"), T.Warn);
                return;
            }
            SetBusy(true);
            bar.Value = 0;
            SetStatus(L.T("正在卸载…"), T.Muted);

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                bool ok = Installer.Uninstall(Report, out err);
                Finish(ok, ok ? L.T("卸载完成。") : L.T("卸载失败: ") + err, ok);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void Report(int pct, string text)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<int, string>(Report), pct, text); } catch { }
                return;
            }
            if (bar != null) bar.Value = pct;
            SetStatus(text, T.Muted);
        }

        private void Finish(bool ok, string text, bool closeSoon)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<bool, string, bool>(Finish), ok, text, closeSoon); } catch { }
                return;
            }
            SetBusy(false);
            done = true;
            SetStatus(text, ok ? T.Ok : T.Err);
            if (ok)
            {
                bar.Value = 100;
                actionBtn.Text = (runAfter && !uninstall) ? L.T("完成并运行") : L.T("完成");
                actionBtn.FillColor = T.Ok;
                actionBtn.HoverColor = Color.FromArgb(80, 225, 175);
                if (uninstall) cancelBtn.Text = L.T("关闭");
            }
        }

        private void SetBusy(bool b)
        {
            busy = b;
            actionBtn.Enabled = !b;
            cancelBtn.Enabled = !b;
        }

        private void SetStatus(string text, Color color)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(SetStatus), text, color); } catch { }
                return;
            }
            if (statusLabel != null) { statusLabel.Text = text; statusLabel.ForeColor = color; }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            using (GraphicsPath p = Gfx.Round(new Rectangle(0, 0, Width, Height), 16)) Region = new Region(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.Stroke(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 16, Color.FromArgb(38, 43, 54));
        }
    }

    // ============================ 升级进度窗 ============================
    // 自动更新时用：小窗口、看得见进度、完事自己关掉，避免L.T("点完就闪退")的错觉
    internal sealed class UpdateProgressForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private readonly string dir;
        private readonly bool preview;
        private ProgressBarX bar;
        private Label statusLabel;
        private FlatBtn closeBtn;
        private bool finished = false;

        public UpdateProgressForm(string dir)
            : this(dir, false)
        {
        }

        // preview = true 时不真的执行更新，只用来截图/自检
        public UpdateProgressForm(string dir, bool preview)
        {
            this.dir = dir;
            this.preview = preview;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            Text = L.T("正在更新 ") + Installer.AppDisplay;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 176);
            BackColor = T.Bg;
            Font = T.F(9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUi();
        }

        private void BuildUi()
        {
            Label dot = new Label();
            dot.AutoSize = false;
            dot.SetBounds(18, 13, 26, 20);
            dot.Text = "●";
            dot.Font = T.F(12f, FontStyle.Regular);
            dot.ForeColor = T.Accent;
            dot.BackColor = T.Bg;
            dot.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(dot);

            Label t = new Label();
            t.AutoSize = false;
            t.SetBounds(48, 12, 294, 26);
            t.Text = L.T("正在更新到 v") + Installer.Version;
            t.Font = T.F(11f, FontStyle.Bold);
            t.ForeColor = T.Text;
            t.BackColor = T.Bg;
            t.TextAlign = ContentAlignment.MiddleLeft;
            t.MouseDown += DragMove;
            Controls.Add(t);

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.SetBounds(20, 56, 400, 22);
            statusLabel.Text = L.T("准备中…");
            statusLabel.Font = T.F(9f, FontStyle.Regular);
            statusLabel.ForeColor = T.Muted;
            statusLabel.BackColor = T.Bg;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(statusLabel);

            bar = new ProgressBarX();
            bar.SetBounds(20, 86, 400, 10);
            Controls.Add(bar);

            Label pathLabel = new Label();
            pathLabel.AutoSize = false;
            pathLabel.SetBounds(20, 104, 400, 20);
            pathLabel.Text = dir;
            pathLabel.Font = T.F(8f, FontStyle.Regular);
            pathLabel.ForeColor = T.Dim;
            pathLabel.BackColor = T.Bg;
            pathLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(pathLabel);

            closeBtn = new FlatBtn();
            closeBtn.Text = L.T("关闭");
            closeBtn.FillColor = T.CardHi;
            closeBtn.HoverColor = Color.FromArgb(44, 49, 62);
            closeBtn.LineColor = T.Border;
            closeBtn.ForeColorNormal = T.Text;
            closeBtn.SetBounds(300, 130, 120, 32);
            closeBtn.Visible = false;
            closeBtn.Click += delegate { Close(); };
            Controls.Add(closeBtn);

            MouseDown += DragMove;
        }

        private void DragMove(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            using (GraphicsPath p = Gfx.Round(new Rectangle(0, 0, Width, Height), 16)) Region = new Region(p);

            if (preview) return;

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                bool ok = Installer.UpdateTo(dir, Report, out err);
                Done(ok, err);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void Report(int pct, string text)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<int, string>(Report), pct, text); } catch { }
                return;
            }
            bar.Value = pct;
            statusLabel.Text = text;
        }

        internal void Preview(int pct, string text) { Report(pct, text); }

        private void Done(bool ok, string err)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<bool, string>(Done), ok, err); } catch { }
                return;
            }
            finished = true;
            if (ok)
            {
                bar.Value = 100;
                statusLabel.Text = L.T("更新完成，正在启动程序…");
                statusLabel.ForeColor = T.Ok;
                Installer.LaunchApp(dir);

                System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
                timer.Interval = 1200;
                timer.Tick += delegate { timer.Stop(); timer.Dispose(); Close(); };
                timer.Start();
            }
            else
            {
                statusLabel.Text = L.T("更新失败: ") + err;
                statusLabel.ForeColor = T.Err;
                closeBtn.Visible = true;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.Stroke(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 16, Color.FromArgb(38, 43, 54));
        }
    }

    // ============================ 入口 ============================
    internal static class SetupProgram
    {
        [STAThread]
        private static void Main(string[] args)
        {
            L.Init(StartupLang());
            if (HasArg(args, "--lang")) L.Set(ArgValue(args, "--lang", L.Code));

            string a0 = (args != null && args.Length > 0) ? args[0] : "";
            if (string.Equals(a0, "--cleanup", StringComparison.OrdinalIgnoreCase))
            {
                string dir = args.Length > 1 ? args[1] : Installer.DefaultDir();
                int pid = 0;
                if (args.Length > 2) int.TryParse(args[2], out pid);
                Installer.RunCleanup(dir, pid);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // 从注册表「卸载」启动时没有 --uninstall，靠文件名判断
            bool uninstallMode = HasArg(args, "--uninstall") || IsUninstaller();

            if (HasArg(args, "--layout"))
            {
                if (HasArg(args, "--lang")) L.Set(ArgValue(args, "--lang", L.Code));
                DumpLayout();
                return;
            }

            if (HasArg(args, "--progressshot"))
            {
                if (HasArg(args, "--lang")) L.Set(ArgValue(args, "--lang", L.Code));
                RunProgressShot();
                return;
            }

            // 自动更新：带界面跑，看得见进度
            if (HasArg(args, "--update") && !HasArg(args, "--silent") && !uninstallMode)
            {
                Application.Run(new UpdateProgressForm(ArgValue(args, "--dir", Installer.InstalledDir())));
                return;
            }

            if (HasArg(args, "--silent"))
            {
                RunSilent(args, uninstallMode);
                return;
            }

            if (uninstallMode)
            {
                if (!Installer.IsInstalled())
                {
                    MessageBox.Show(L.F("没有检测到已安装的 {0}。", Installer.AppDisplay), Installer.AppDisplay,
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.Run(new SetupForm(true));
                return;
            }

            Application.Run(new SetupForm(false));
        }

        // 安装程序的语言：优先读已安装目录里的 config.ini，其次跟随系统
        private static string StartupLang()
        {
            try
            {
                string dir = null;
                try { if (Installer.IsInstalled()) dir = Installer.InstalledDir(); } catch { }
                if (string.IsNullOrEmpty(dir)) return null;
                string p = Path.Combine(dir, "config.ini");
                if (!File.Exists(p)) return null;
                foreach (string raw in File.ReadAllLines(p, Encoding.UTF8))
                {
                    string s = raw.Trim();
                    int eq = s.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = s.Substring(0, eq).Trim().ToLowerInvariant();
                    if (k == "language" || k == "lang") return s.Substring(eq + 1).Trim();
                }
            }
            catch { }
            return null;
        }

        private static bool IsUninstaller()
        {
            try
            {
                string n = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
                if (n.IndexOf("uninstall", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (n.IndexOf("卸载", StringComparison.Ordinal) >= 0) return true;
            }
            catch { }
            return false;
        }

        private static void DumpLayout()
        {
            List<string> issues = new List<string>();
            SetupForm ins = new SetupForm(false);
            issues.Add("[install] client=" + ins.ClientSize.Width + "x" + ins.ClientSize.Height);
            Walk(ins, issues);
            CheckText(ins, issues);
            ins.Dispose();

            SetupForm uni = new SetupForm(true);
            issues.Add("[uninstall] client=" + uni.ClientSize.Width + "x" + uni.ClientSize.Height);
            Walk(uni, issues);
            CheckText(uni, issues);
            uni.Dispose();

            UpdateProgressForm up = new UpdateProgressForm(@"C:\Users\test\AppData\Local\Programs\LiveMusic");
            issues.Add("[update] client=" + up.ClientSize.Width + "x" + up.ClientSize.Height);
            Walk(up, issues);
            CheckText(up, issues);
            up.Dispose();

            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "setup_layout_" + L.Code + ".txt"),
                              "lang=" + L.Code + "\r\n" + string.Join("\r\n", issues.ToArray()), new UTF8Encoding(false));
        }

        private static void RunProgressShot()
        {
            UpdateProgressForm f = new UpdateProgressForm(@"C:\Users\你\AppData\Local\Programs\LiveMusic", true);
            f.Show();
            Application.DoEvents();
            f.Preview(46, L.T("正在解压程序…"));
            Application.DoEvents();

            List<string> issues = new List<string>();
            Walk(f, issues);
            CheckText(f, issues);

            Bitmap bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                  "update_progress_" + L.Code + ".png"),
                     System.Drawing.Imaging.ImageFormat.Png);
            bmp.Dispose();
            f.Close();
            f.Dispose();

            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                                           "update_progress_layout_" + L.Code + ".txt"),
                              "lang=" + L.Code + "\r\nissues=" + issues.Count + "\r\n"
                              + string.Join("\r\n", issues.ToArray()), new UTF8Encoding(false));
        }

        // 文字是否溢出控件（多行标签按宽度折行后查高度）
        private static void CheckText(Control parent, List<string> issues)
        {
            List<Control> kids = new List<Control>();
            foreach (Control c in parent.Controls) if (c.Width > 0 && c.Height > 0) kids.Add(c);

            foreach (Control c in kids)
            {
                string t = c.Text;
                if (string.IsNullOrEmpty(t)) continue;
                if (c is TextBox || c is FlatBtn || c is Dropdown || c is Segmented || c is Input || c is Card) continue;

                Size ms;
                try
                {
                    ms = TextRenderer.MeasureText(t, c.Font, new Size(int.MaxValue, int.MaxValue),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }
                catch { continue; }

                if (c.Height <= 26)
                {
                    if (ms.Width > c.Width + 1)
                        issues.Add("TXT " + Desc(parent) + " -> " + Desc(c) + " text=" + ms.Width + " box=" + c.Width);
                }
                else
                {
                    Size wrapped;
                    try
                    {
                        wrapped = TextRenderer.MeasureText(t, c.Font, new Size(c.Width, int.MaxValue),
                            TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
                    }
                    catch { wrapped = ms; }
                    if (wrapped.Height > c.Height + 2)
                        issues.Add("TXT-H " + Desc(c) + " lines=" + wrapped.Height + " box=" + c.Height + " w=" + c.Width);
                }
            }
            foreach (Control c in kids) CheckText(c, issues);
        }

        private static void Walk(Control parent, List<string> issues)
        {
            int pw = parent.ClientSize.Width;
            int ph = parent.ClientSize.Height;
            List<Control> kids = new List<Control>();
            foreach (Control c in parent.Controls) if (c.Width > 0 && c.Height > 0) kids.Add(c);

            foreach (Control c in kids)
            {
                Rectangle r = c.Bounds;
                if (r.Left < 0 || r.Top < 0 || r.Right > pw || r.Bottom > ph)
                    issues.Add("OUT " + Desc(parent) + " -> " + Desc(c) + " " + Fmt(r)
                               + " parent=" + pw + "x" + ph);
            }
            for (int i = 0; i < kids.Count; i++)
            {
                for (int j = i + 1; j < kids.Count; j++)
                {
                    Rectangle x = Rectangle.Intersect(kids[i].Bounds, kids[j].Bounds);
                    if (x.Width > 2 && x.Height > 2)
                        issues.Add("OVL " + Desc(kids[i]) + " " + Fmt(kids[i].Bounds)
                                   + " <-> " + Desc(kids[j]) + " " + Fmt(kids[j].Bounds));
                }
            }
            foreach (Control c in kids) Walk(c, issues);
        }

        private static string Desc(Control c)
        {
            string t = c.Text;
            if (t != null && t.Length > 16) t = t.Substring(0, 16);
            return c.GetType().Name + (string.IsNullOrEmpty(t) ? "" : "[" + t + "]");
        }

        private static string Fmt(Rectangle r)
        {
            return "(" + r.X + "," + r.Y + "," + r.Width + "," + r.Height + ")";
        }

        private static bool HasArg(string[] args, string name)
        {
            if (args == null) return false;
            for (int i = 0; i < args.Length; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static string ArgValue(string[] args, string name, string fallback)
        {
            if (args == null) return fallback;
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return fallback;
        }

        private static void LogLine(string text)
        {
            try
            {
                File.AppendAllText(Path.Combine(Path.GetTempPath(), "lmsetup.log"),
                                   DateTime.Now.ToString("HH:mm:ss") + "  " + text + "\r\n",
                                   new UTF8Encoding(false));
            }
            catch { }
        }

        private static void RunSilent(string[] args, bool uninstall)
        {
            Action<int, string> report = delegate(int pct, string text) { LogLine(pct + "% " + text); };

            string err;
            bool ok;
            if (uninstall)
            {
                ok = Installer.Uninstall(report, out err);
                LogLine(ok ? "SILENT-UNINSTALL-OK" : "SILENT-UNINSTALL-FAIL " + err);
                Environment.Exit(ok ? 0 : 1);
                return;
            }

            bool update = HasArg(args, "--update");
            string dir;
            if (update)
            {
                dir = ArgValue(args, "--dir", Installer.InstalledDir());
                ok = Installer.UpdateTo(dir, report, out err);
            }
            else
            {
                dir = ArgValue(args, "--dir", Installer.DefaultDir());
                ok = Installer.Install(dir, !HasArg(args, "--no-desktop"), HasArg(args, "--startup"), report, out err);
            }
            LogLine(ok ? (update ? "SILENT-UPDATE-OK " : "SILENT-INSTALL-OK ") + dir
                       : "SILENT-INSTALL-FAIL " + err);
            if (ok && update)
            {
                Installer.LaunchApp(dir);
                LogLine(L.T("已重新启动程序"));
            }
            Environment.Exit(ok ? 0 : 1);
        }
    }
}