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
        public const string AppName = "直播人数监控";
        public const string AppExe = "LiveMusic.exe";
        public const string UninstExe = "uninstall.exe";
        public const string Version = "1.0.0";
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
                if (dir.Length == 0 || !Path.IsPathRooted(dir)) { error = "安装目录必须是完整路径"; return false; }
                if (dir.Length <= 3) { error = "不能装到磁盘根目录"; return false; }

                report(6, "正在结束运行中的程序…");
                KillApp(dir);

                report(15, "正在创建目录…");
                Directory.CreateDirectory(dir);

                report(30, "正在释放主程序…");
                string exePath = Path.Combine(dir, AppExe);
                using (Stream src = OpenPayload())
                {
                    if (src == null) { error = "安装包内部数据损坏"; return false; }
                    using (FileStream fs = new FileStream(exePath, FileMode.Create, FileAccess.Write))
                    {
                        byte[] buf = new byte[81920];
                        int n;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                    }
                }

                report(46, "正在写入默认配置…");
                string cfgPath = Path.Combine(dir, "config.ini");
                if (!File.Exists(cfgPath)) File.WriteAllText(cfgPath, DefaultConfig(), new UTF8Encoding(false));

                report(56, "正在生成卸载程序…");
                string uninstPath = Path.Combine(dir, UninstExe);
                try
                {
                    if (!string.Equals(Path.GetFullPath(Application.ExecutablePath),
                                       Path.GetFullPath(uninstPath), StringComparison.OrdinalIgnoreCase))
                        File.Copy(Application.ExecutablePath, uninstPath, true);
                }
                catch (Exception ex) { error = "无法写入卸载程序: " + ex.Message; return false; }

                report(66, "正在创建开始菜单快捷方式…");
                MakeShortcut(StartMenuLnk(), exePath, "", AppName, exePath);
                if (desktop) MakeShortcut(DesktopLnk(), exePath, "", AppName, exePath);
                else TryDelete(DesktopLnk());

                if (startup) MakeShortcut(StartupLnk(), exePath, "--tray", AppName + "（开机启动）", exePath);
                else TryDelete(StartupLnk());

                report(82, "正在写入注册表…");
                WriteRegistry(dir, exePath, uninstPath);

                report(94, "正在校验…");
                if (!File.Exists(exePath)) { error = "主程序未能写入"; return false; }

                report(100, "安装完成");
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

        // ------------------------------ 卸载 ------------------------------
        public static bool Uninstall(Action<int, string> report, out string error)
        {
            error = "";
            try
            {
                string dir = InstalledDir();

                report(15, "正在结束运行中的程序…");
                KillApp(dir);

                report(35, "正在删除快捷方式…");
                TryDelete(StartMenuLnk());
                TryDelete(DesktopLnk());
                TryDelete(StartupLnk());

                report(55, "正在清理注册表…");
                try { Registry.CurrentUser.DeleteSubKeyTree(RegKey, false); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(@"Software\LiveMusic", false); } catch { }

                report(75, "正在删除安装目录…");
                string temp = Path.Combine(Path.GetTempPath(),
                                           "lm_clean_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
                File.Copy(Application.ExecutablePath, temp, true);
                ProcessStartInfo psi = new ProcessStartInfo(temp);
                psi.Arguments = "--cleanup \"" + dir + "\" " + Process.GetCurrentProcess().Id;
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                Process.Start(psi);

                report(100, "卸载完成");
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
                k.SetValue("DisplayName", AppName, RegistryValueKind.String);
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
            s.AppendLine("# 直播人数监控 -> 音乐自动播放");
            s.AppendLine("platform=bili");
            s.AppendLine("bili_room=");
            s.AppendLine("twitch_channel=");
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
        private bool busy = false;
        private bool done = false;
        private bool runAfter = false;
        private string installedDir = null;

        public SetupForm(bool uninstallMode)
        {
            uninstall = uninstallMode;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            Text = uninstall ? "卸载 " + Installer.AppName : "安装 " + Installer.AppName;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(uninstall ? 560 : 720, uninstall ? 330 : 606);
            BackColor = T.Bg;
            Font = T.F(9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            if (uninstall) BuildUninstallUi();
            else BuildInstallUi();
        }

        // ------------------------------ 安装界面 ------------------------------
        private void BuildInstallUi()
        {
            BuildTitleBar("安装 " + Installer.AppName, "版本 " + Installer.Version);

            Card a = MakeCard(24, 78, 672, 140, "安装位置");
            MkLabel(a, 18, 42, 300, "安装目录", T.Muted, 8.5f);
            dirInput = new Input();
            dirInput.SetBounds(18, 66, 556, 34);
            dirInput.Value = Installer.IsInstalled() ? Installer.InstalledDir() : Installer.DefaultDir();
            a.Controls.Add(dirInput);

            FlatBtn browse = new FlatBtn();
            browse.Text = "浏览";
            browse.FillColor = T.CardHi;
            browse.HoverColor = Color.FromArgb(44, 49, 62);
            browse.LineColor = T.Border;
            browse.ForeColorNormal = T.Text;
            browse.SetBounds(584, 66, 70, 34);
            browse.Click += delegate { PickDir(); };
            a.Controls.Add(browse);
            MkLabel(a, 18, 106, 636, "装到当前用户目录，不需要管理员权限", T.Dim, 8f);

            Card b = MakeCard(24, 230, 672, 170, "安装选项");
            MkLabel(b, 18, 46, 400, "创建桌面快捷方式", T.Text, 9.5f);
            desktopTg = AddToggle(b, 608, 42, true);
            MkLabel(b, 18, 84, 460, "开机自动启动（启动后直接开始监控，最小化到任务栏）", T.Text, 9.5f);
            startupTg = AddToggle(b, 608, 80, false);
            MkLabel(b, 18, 122, 400, "安装完成后立即运行", T.Text, 9.5f);
            autorunTg = AddToggle(b, 608, 118, true);

            Card c = MakeCard(24, 412, 672, 110, "进度");
            statusLabel = MkLabel(c, 18, 42, 636, "准备就绪，点「开始安装」。", T.Muted, 9f);
            bar = new ProgressBarX();
            bar.SetBounds(18, 72, 636, 10);
            c.Controls.Add(bar);

            actionBtn = new FlatBtn();
            actionBtn.Text = "开始安装";
            actionBtn.FillColor = T.Accent;
            actionBtn.HoverColor = T.AccentHi;
            actionBtn.SetBounds(24, 536, 470, 46);
            actionBtn.Click += delegate { OnAction(); };
            Controls.Add(actionBtn);

            cancelBtn = new FlatBtn();
            cancelBtn.Text = "取消";
            cancelBtn.FillColor = T.CardHi;
            cancelBtn.HoverColor = Color.FromArgb(44, 49, 62);
            cancelBtn.LineColor = T.Border;
            cancelBtn.ForeColorNormal = T.Text;
            cancelBtn.SetBounds(506, 536, 190, 46);
            cancelBtn.Click += delegate { Close(); };
            Controls.Add(cancelBtn);
        }

        // ------------------------------ 卸载界面 ------------------------------
        private void BuildUninstallUi()
        {
            BuildTitleBar("卸载 " + Installer.AppName, "");

            Card a = MakeCard(24, 78, 512, 170, "确认卸载");
            string dir = Installer.InstalledDir();
            Label info = MkLabel(a, 18, 44, 476, "将从下面的目录中删除程序、快捷方式和注册表项。", T.Text, 9f);
            info.AutoSize = false;
            info.Height = 20;
            Label pathLabel = MkLabel(a, 18, 74, 476, dir, T.Muted, 8.5f);
            Label warn = MkLabel(a, 18, 108, 476, "注意：安装目录里的 config.ini 也会被删除，需要保留请先备份。", T.Warn, 8.5f);
            warn.AutoSize = false;
            warn.Height = 20;

            Card c = MakeCard(24, 264, 512, 90, "进度");
            statusLabel = MkLabel(c, 18, 42, 476, "准备就绪。", T.Muted, 9f);
            bar = new ProgressBarX();
            bar.SetBounds(18, 66, 476, 10);
            c.Controls.Add(bar);

            actionBtn = new FlatBtn();
            actionBtn.Text = "卸载";
            actionBtn.FillColor = Color.FromArgb(185, 55, 62);
            actionBtn.HoverColor = Color.FromArgb(210, 70, 78);
            actionBtn.SetBounds(24, 268, 340, 42);
            actionBtn.Click += delegate { OnAction(); };
            Controls.Add(actionBtn);

            cancelBtn = new FlatBtn();
            cancelBtn.Text = "取消";
            cancelBtn.FillColor = T.CardHi;
            cancelBtn.HoverColor = Color.FromArgb(44, 49, 62);
            cancelBtn.LineColor = T.Border;
            cancelBtn.ForeColorNormal = T.Text;
            cancelBtn.SetBounds(376, 268, 160, 42);
            cancelBtn.Click += delegate { Close(); };
            Controls.Add(cancelBtn);
        }

        // ------------------------------ 公共构件 ------------------------------
        private void BuildTitleBar(string title, string sub)
        {
            int w = ClientSize.Width;

            Label dot = new Label();
            dot.AutoSize = false;
            dot.SetBounds(24, 16, 18, 18);
            dot.Text = "●";
            dot.Font = T.F(12f, FontStyle.Regular);
            dot.ForeColor = T.Accent;
            dot.BackColor = T.Bg;
            dot.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(dot);

            Label t = new Label();
            t.AutoSize = false;
            t.SetBounds(46, sub.Length > 0 ? 12 : 20, 420, 26);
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
                s.SetBounds(46, 36, 420, 18);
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
            d.Description = "选择安装目录";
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
                SetStatus("请填写安装目录。", T.Err);
                return;
            }

            SetBusy(true);
            bar.Value = 0;
            SetStatus("正在安装…", T.Muted);
            bool desktop = desktopTg.Checked, startup = startupTg.Checked;
            runAfter = autorunTg.Checked;
            installedDir = null;

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                bool ok = Installer.Install(dir, desktop, startup, Report, out err);
                if (ok) installedDir = dir;
                Finish(ok, ok ? "安装完成。" : "安装失败: " + err, ok);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void DoUninstall()
        {
            if (!Installer.IsInstalled())
            {
                SetStatus("注册表里没有找到安装记录，可能已经卸载过了。", T.Warn);
                return;
            }
            SetBusy(true);
            bar.Value = 0;
            SetStatus("正在卸载…", T.Muted);

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                bool ok = Installer.Uninstall(Report, out err);
                Finish(ok, ok ? "卸载完成。" : "卸载失败: " + err, ok);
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
                actionBtn.Text = (runAfter && !uninstall) ? "完成并运行" : "完成";
                actionBtn.FillColor = T.Ok;
                actionBtn.HoverColor = Color.FromArgb(80, 225, 175);
                if (uninstall) cancelBtn.Text = "关闭";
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

    // ============================ 入口 ============================
    internal static class SetupProgram
    {
        [STAThread]
        private static void Main(string[] args)
        {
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
                DumpLayout();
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
                    MessageBox.Show("没有检测到已安装的 " + Installer.AppName + "。", Installer.AppName,
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.Run(new SetupForm(true));
                return;
            }

            Application.Run(new SetupForm(false));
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
            ins.Dispose();

            SetupForm uni = new SetupForm(true);
            issues.Add("[uninstall] client=" + uni.ClientSize.Width + "x" + uni.ClientSize.Height);
            Walk(uni, issues);
            uni.Dispose();

            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "setup_layout.txt"),
                              string.Join("\r\n", issues.ToArray()), new UTF8Encoding(false));
        }

        private static void Walk(Control parent, List<string> issues)
        {
            int pw = parent.ClientSize.Width;
            int ph = parent.ClientSize.Height;
            List<Control> kids = new List<Control>();
            foreach (Control c in parent.Controls) if (c.Visible) kids.Add(c);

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

            string dir = ArgValue(args, "--dir", Installer.DefaultDir());
            bool desktop = !HasArg(args, "--no-desktop");
            bool startup = HasArg(args, "--startup");
            ok = Installer.Install(dir, desktop, startup, report, out err);
            LogLine(ok ? "SILENT-INSTALL-OK " + dir : "SILENT-INSTALL-FAIL " + err);
            Environment.Exit(ok ? 0 : 1);
        }
    }
}