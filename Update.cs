using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace LiveMusic
{
    // ============================ 更新信息 ============================
    internal sealed class UpdateInfo
    {
        public string Version = "";
        public string Notes = "";
        public string AssetUrl = "";
        public string AssetName = "";
    }

    internal static class Updater
    {
        public const string Owner = "zixiangdai627";
        public const string Repo = "livemusic";

        public static string PageUrl
        {
            get { return "https://github.com/" + Owner + "/" + Repo; }
        }

        public static string CurrentVersion()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version;
            return v.Major + "." + v.Minor + "." + v.Build;
        }

        private static int[] Parts(string s)
        {
            s = (s == null ? "" : s.Trim());
            if (s.StartsWith("v", StringComparison.OrdinalIgnoreCase)) s = s.Substring(1);
            string[] raw = s.Split('.');
            int[] r = new int[3];
            for (int i = 0; i < 3; i++)
            {
                int v = 0;
                if (i < raw.Length)
                {
                    string t = raw[i];
                    StringBuilder d = new StringBuilder();
                    for (int k = 0; k < t.Length; k++)
                    {
                        if (char.IsDigit(t[k])) d.Append(t[k]);
                        else break;
                    }
                    int.TryParse(d.ToString(), out v);
                }
                r[i] = v;
            }
            return r;
        }

        // >0 表示 a 比 b 新
        public static int Compare(string a, string b)
        {
            int[] x = Parts(a), y = Parts(b);
            for (int i = 0; i < 3; i++)
            {
                if (x[i] != y[i]) return x[i] > y[i] ? 1 : -1;
            }
            return 0;
        }

        public static UpdateInfo Check(out string error)
        {
            error = "";
            string body;
            try
            {
                body = Http.Get("https://api.github.com/repos/" + Owner + "/" + Repo + "/releases/latest",
                                "https://github.com/", "");
            }
            catch (WebException we)
            {
                HttpWebResponse resp = we.Response as HttpWebResponse;
                if (resp != null && (int)resp.StatusCode == 404)
                {
                    error = L.T("仓库还没有发布 Release");
                    return null;
                }
                if (resp != null && (int)resp.StatusCode == 403)
                {
                    error = L.T("GitHub 接口访问频率受限，稍后再试");
                    return null;
                }
                error = L.T("网络请求失败: ") + we.Message;
                return null;
            }
            catch (Exception ex)
            {
                error = L.T("网络请求失败: ") + ex.Message;
                return null;
            }

            Match tag = Regex.Match(body, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"");
            if (!tag.Success) { error = L.T("响应里没有 tag_name（可能还没有发布版本）"); return null; }

            UpdateInfo info = new UpdateInfo();
            info.Version = tag.Groups[1].Value.TrimStart('v', 'V');

            Match notes = Regex.Match(body, "\"body\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (notes.Success) info.Notes = Unescape(notes.Groups[1].Value);

            // 资产：优先 Setup，其次任意 exe。只在 "assets" 区间里找，
            // 否则仓库名/发布名里的 "name" 会抢走匹配窗口
            string region = body;
            int ai = body.IndexOf("\"assets\"", StringComparison.Ordinal);
            if (ai >= 0)
            {
                int end = body.IndexOf("\"tarball_url\"", ai, StringComparison.Ordinal);
                region = (end > ai) ? body.Substring(ai, end - ai) : body.Substring(ai);
            }

            MatchCollection am = Regex.Matches(region,
                "\"name\"\\s*:\\s*\"([^\"]+)\"[\\s\\S]{0,4000}?\"browser_download_url\"\\s*:\\s*\"([^\"]+)\"");
            string fallbackUrl = "", fallbackName = "";
            foreach (Match m in am)
            {
                string nm = m.Groups[1].Value, url = m.Groups[2].Value;
                if (url.IndexOf("/releases/download/", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (nm.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    if (nm.IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        info.AssetName = nm;
                        info.AssetUrl = url;
                        break;
                    }
                    if (fallbackUrl.Length == 0) { fallbackUrl = url; fallbackName = nm; }
                }
            }
            if (info.AssetUrl.Length == 0) { info.AssetUrl = fallbackUrl; info.AssetName = fallbackName; }

            if (Compare(info.Version, CurrentVersion()) <= 0) return null;
            return info;
        }

        private static string Unescape(string s)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    char n = s[i + 1];
                    if (n == 'n') { sb.Append('\n'); i++; continue; }
                    if (n == 'r') { sb.Append('\r'); i++; continue; }
                    if (n == 't') { sb.Append('\t'); i++; continue; }
                    if (n == '"') { sb.Append('"'); i++; continue; }
                    if (n == '\\') { sb.Append('\\'); i++; continue; }
                    if (n == 'u' && i + 5 < s.Length)
                    {
                        int code;
                        if (int.TryParse(s.Substring(i + 2, 4),
                                         System.Globalization.NumberStyles.HexNumber, null, out code))
                        {
                            sb.Append((char)code); i += 5; continue;
                        }
                    }
                }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }

        public static bool Download(UpdateInfo info, string dest, out string error)
        {
            error = "";
            try
            {
                string dir = Path.GetDirectoryName(dest);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                if (File.Exists(dest)) File.Delete(dest);
                using (WebClient wc = new WebClient())
                {
                    wc.Headers["User-Agent"] = Http.UA;
                    wc.DownloadFile(info.AssetUrl, dest);
                }
                return File.Exists(dest);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }

    // ============================ 更新窗口 ============================
    internal sealed class UpdateForm : Form
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private readonly UpdateInfo info;
        private FlatBtn goBtn, laterBtn;
        private Label statusLabel;
        private bool busy = false;

        public UpdateForm(UpdateInfo info)
        {
            this.info = info;
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            Text = L.T("发现新版本");
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 386);
            BackColor = T.Bg;
            Font = T.F(9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            BuildUi();
        }

        private void BuildUi()
        {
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
            t.SetBounds(52, 12, 374, 26);
            t.Text = L.T("发现新版本");
            t.Font = T.F(11.5f, FontStyle.Bold);
            t.ForeColor = T.Text;
            t.BackColor = T.Bg;
            t.TextAlign = ContentAlignment.MiddleLeft;
            t.MouseDown += DragMove;
            Controls.Add(t);

            Label s = new Label();
            s.AutoSize = false;
            s.SetBounds(52, 36, 374, 18);
            s.Text = L.T("来自 GitHub Releases");
            s.Font = T.F(8.5f, FontStyle.Regular);
            s.ForeColor = T.Muted;
            s.BackColor = T.Bg;
            s.TextAlign = ContentAlignment.MiddleLeft;
            s.MouseDown += DragMove;
            Controls.Add(s);

            FlatBtn close = new FlatBtn();
            close.Text = "✕";
            close.Font = T.F(10f, FontStyle.Regular);
            close.FillColor = T.Bg;
            close.HoverColor = Color.FromArgb(120, 40, 46);
            close.ForeColorNormal = T.Muted;
            close.SetBounds(504, 16, 36, 28);
            close.Click += delegate { if (!busy) DialogResult = DialogResult.Cancel; };
            Controls.Add(close);

            Card c = new Card();
            c.SetBounds(24, 78, 512, 210);
            Controls.Add(c);

            Label title = new Label();
            title.AutoSize = false;
            title.SetBounds(18, 14, 476, 20);
            title.Text = L.T("版本 v") + info.Version + L.T("（当前 v") + Updater.CurrentVersion() + "）";
            title.Font = T.F(9.5f, FontStyle.Bold);
            title.ForeColor = T.Text;
            title.BackColor = T.Card;
            title.TextAlign = ContentAlignment.MiddleLeft;
            c.Controls.Add(title);

            TextBox notes = new TextBox();
            notes.SetBounds(18, 44, 476, 148);
            notes.Multiline = true;
            notes.ReadOnly = true;
            notes.ScrollBars = ScrollBars.Vertical;
            notes.BorderStyle = BorderStyle.None;
            notes.BackColor = T.InputBg;
            notes.ForeColor = Color.FromArgb(190, 198, 212);
            notes.Font = new Font("Consolas", 8.5f);
            notes.Text = (info.Notes == null || info.Notes.Trim().Length == 0) ? L.T("（该版本没有填写更新说明）") : info.Notes.Trim();
            c.Controls.Add(notes);

            statusLabel = new Label();
            statusLabel.AutoSize = false;
            statusLabel.SetBounds(24, 300, 512, 20);
            statusLabel.Font = T.F(8.5f, FontStyle.Regular);
            statusLabel.ForeColor = T.Muted;
            statusLabel.BackColor = T.Bg;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            statusLabel.Text = info.AssetUrl.Length > 0
                ? L.T("下载后会自动运行安装程序完成更新。")
                : L.T("该 Release 没有提供 exe 资产，请到网页手动下载。");
            Controls.Add(statusLabel);

            goBtn = new FlatBtn();
            goBtn.Text = info.AssetUrl.Length > 0 ? L.T("下载并安装") : L.T("打开发布页");
            goBtn.FillColor = T.Accent;
            goBtn.HoverColor = T.AccentHi;
            goBtn.SetBounds(24, 328, 300, 42);
            goBtn.Click += delegate { OnGo(); };
            Controls.Add(goBtn);

            laterBtn = new FlatBtn();
            laterBtn.Text = L.T("稍后");
            laterBtn.FillColor = T.CardHi;
            laterBtn.HoverColor = Color.FromArgb(44, 49, 62);
            laterBtn.LineColor = T.Border;
            laterBtn.ForeColorNormal = T.Text;
            laterBtn.SetBounds(336, 328, 200, 42);
            laterBtn.Click += delegate { if (!busy) DialogResult = DialogResult.Cancel; };
            Controls.Add(laterBtn);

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

        private void OnGo()
        {
            if (busy) return;

            if (info.AssetUrl.Length == 0)
            {
                try { Process.Start(Updater.PageUrl + "/releases"); } catch { }
                DialogResult = DialogResult.Cancel;
                return;
            }

            busy = true;
            goBtn.Enabled = false;
            laterBtn.Enabled = false;
            SetStatus(L.T("正在下载 v") + info.Version + " …", T.Muted);

            Thread t = new Thread(new ThreadStart(delegate
            {
                string name = string.IsNullOrEmpty(info.AssetName) ? "LiveMusic-Setup.exe" : info.AssetName;
                string dest = Path.Combine(Path.GetTempPath(), "lm_update_" + Guid.NewGuid().ToString("N").Substring(0, 6) + "_" + name);
                string err;
                bool ok = Updater.Download(info, dest, out err);
                if (!ok)
                {
                    Finish(L.T("下载失败: ") + err, T.Err);
                    return;
                }

                // 关键校验：确认下下来的包里真的是新版本，否则宁可不装
                // （防止 Release 上传了旧安装包，把用户降级）
                string pkg = "";
                try
                {
                    FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(dest);
                    pkg = fvi.FileVersion;
                }
                catch { }
                if (string.IsNullOrEmpty(pkg)) pkg = "0.0.0";
                if (Updater.Compare(pkg, Updater.CurrentVersion()) <= 0)
                {
                    Finish(L.T("更新包里是 v") + pkg + L.T("，不比当前 v") + Updater.CurrentVersion()
                           + L.T(" 新 —— 发布时可能传错了安装包，已打开发布页。"), T.Warn);
                    try { Process.Start(Updater.PageUrl + "/releases"); } catch { }
                    return;
                }

                Launch(dest);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void Launch(string setupPath)
        {
            try
            {
                // 把「当前程序所在的目录」交给安装程序：
                // 绿色版/手动拷到别处也能就地升级，不会另装一份到默认目录
                string appDir = Path.GetDirectoryName(Application.ExecutablePath);
                if (!string.IsNullOrEmpty(appDir)) appDir = appDir.TrimEnd('\\');

                ProcessStartInfo psi = new ProcessStartInfo(setupPath);
                psi.Arguments = "--update --dir \"" + appDir + "\"";
                psi.UseShellExecute = true;
                Process.Start(psi);
                if (InvokeRequired)
                {
                    try { BeginInvoke(new Action(delegate { DialogResult = DialogResult.OK; })); } catch { }
                }
                else DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                Finish(L.T("无法启动安装程序: ") + ex.Message, T.Err);
            }
        }

        private void Finish(string text, Color color)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(Finish), text, color); } catch { }
                return;
            }
            busy = false;
            goBtn.Enabled = true;
            laterBtn.Enabled = true;
            SetStatus(text, color);
        }

        private void SetStatus(string text, Color color)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(SetStatus), text, color); } catch { }
                return;
            }
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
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
}