using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace LiveMusic
{
    // ============================ 主窗口 ============================
    internal sealed class MainForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;

        private Config cfg;
        private Thread loop;
        private volatile bool monitoring = false;
        private NotifyIcon tray;

        private Segmented platformSeg;
        private Input roomInput;
        private Input sessInput;
        private Input targetInput;
        private Dropdown compareDd;
        private Input tolInput;
        private Input intervalInput;
        private Toggle eachToggle;
        private Dropdown metricDd;

        private Dropdown playerDd;
        private Input pathInput;
        private Input songIdInput;
        private Input songUrlInput;
        private Input cmdInput;

        private Label bigLabel;
        private Label unitLabel;
        private Label roomLabel;
        private Label statusLabel;
        private Label detailLabel;
        private TextBox logBox;

        private FlatBtn startBtn;
        private FlatBtn stopBtn;
        private FlatBtn updateBtn;
        private Dropdown langDd;
        private bool updatePrompting = false;

        private int uiPlatform = 0;
        private string[] roomCache = new string[] { "", "", "", "" };

        private bool hitInit = false;
        private bool lastHit = false;

        public MainForm()
        {
            cfg = Config.Load();
            L.Init(cfg.Language);
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            Text = L.T("直播人数监控");
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(920, 842);
            BackColor = T.Bg;
            Font = T.F(9.5f, FontStyle.Regular);
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);

            BuildUi();
            LoadToUi();
            LogLine(L.T("就绪 · 平台 ") + Platforms.Label(cfg.Platform)
                    + L.T(" · 播放器 ") + Players.Label(cfg.Player));
        }

        // ------------------------------ 构建 ------------------------------
        private void BuildUi()
        {
            BuildTitleBar();

            // 左列
            Card cardA = MakeCard(24, 78, 440, 224, L.T("直播平台"));
            platformSeg = new Segmented();
            platformSeg.Keys = new string[] { "B站", "Twitch", "抖音", "YouTube" };
            platformSeg.Relocalize();
            platformSeg.SetBounds(18, 44, 404, 34);
            platformSeg.Changed += delegate { SwitchPlatform(); };
            cardA.Controls.Add(platformSeg);

            roomLabel = MkLabel(cardA, 18, 90, 404, L.T("房间号 / 频道名"), T.Muted, 8.5f, FontStyle.Regular);
            roomInput = MkInput(cardA, 18, 112, 404, 34);
            Label l2 = MkLabel(cardA, 18, 158, 404, L.T("SESSDATA（B站可选，弹幕取数不需要）"), T.Muted, 8.5f, FontStyle.Regular);
            sessInput = MkInput(cardA, 18, 180, 404, 34);

            Card cardB = MakeCard(24, 314, 440, 252, L.T("触发条件"));
            MkLabel(cardB, 18, 44, 120, L.T("触发阈值"), T.Muted, 8.5f, FontStyle.Regular);
            targetInput = MkInput(cardB, 18, 66, 120, 34);
            MkLabel(cardB, 152, 44, 60, L.T("比较"), T.Muted, 8.5f, FontStyle.Regular);
            compareDd = MkDropdown(cardB, 152, 66, 110, 34, new string[] { "lte", "eq", "gte" });
            MkLabel(cardB, 276, 44, 60, L.T("容差"), T.Muted, 8.5f, FontStyle.Regular);
            tolInput = MkInput(cardB, 276, 66, 146, 34);

            MkLabel(cardB, 18, 114, 120, L.T("轮询间隔（秒）"), T.Muted, 8.5f, FontStyle.Regular);
            intervalInput = MkInput(cardB, 18, 136, 120, 34);
            MkLabel(cardB, 152, 116, 160, L.T("每次命中都重播"), T.Muted, 8.5f, FontStyle.Regular);
            eachToggle = new Toggle();
            eachToggle.SetBounds(152, 138, 46, 26);
            cardB.Controls.Add(eachToggle);

            MkLabel(cardB, 18, 182, 180, L.T("B站取数方式"), T.Muted, 8.5f, FontStyle.Regular);
            metricDd = MkDropdown(cardB, 18, 204, 180, 34, new string[] { "auto", "ws", "online" });
            Label hint = MkLabel(cardB, 210, 208, 212, L.T("auto = 优先真实在线人数"), T.Dim, 8f, FontStyle.Regular);

            Card cardC = MakeCard(24, 578, 440, 240, L.T("播放"));
            MkLabel(cardC, 18, 44, 120, L.T("播放器"), T.Muted, 8.5f, FontStyle.Regular);
            playerDd = MkDropdown(cardC, 18, 66, 176, 34,
                new string[] { "网易云音乐", "酷狗音乐", "QQ音乐", "Spotify", "YouTube Music", "自定义命令" });
            MkLabel(cardC, 198, 44, 200, L.T("程序路径（可留空）"), T.Muted, 8.5f, FontStyle.Regular);
            pathInput = MkInput(cardC, 198, 66, 150, 34);
            FlatBtn browse = new FlatBtn();
            browse.Text = "…";
            browse.FillColor = T.CardHi;
            browse.HoverColor = Color.FromArgb(44, 49, 62);
            browse.LineColor = T.Border;
            browse.ForeColorNormal = T.Text;
            browse.SetBounds(352, 66, 70, 34);
            browse.Click += delegate { PickExe(); };
            cardC.Controls.Add(browse);

            MkLabel(cardC, 18, 114, 120, L.T("歌曲 ID"), T.Muted, 8.5f, FontStyle.Regular);
            songIdInput = MkInput(cardC, 18, 136, 180, 34);
            MkLabel(cardC, 212, 114, 120, L.T("歌曲链接"), T.Muted, 8.5f, FontStyle.Regular);
            songUrlInput = MkInput(cardC, 212, 136, 210, 34);

            MkLabel(cardC, 18, 182, 404, L.T("自定义命令（可用 {song_id} {song_url} {exe} {player}）"), T.Muted, 8.5f, FontStyle.Regular);
            cmdInput = MkInput(cardC, 18, 204, 404, 34);

            // 右列
            Card cardS = MakeCard(488, 78, 408, 212, L.T("实时状态"));
            bigLabel = new Label();
            bigLabel.AutoSize = false;
            bigLabel.SetBounds(18, 42, 340, 56);
            bigLabel.BackColor = T.Card;
            bigLabel.ForeColor = T.Text;
            bigLabel.Font = T.F(30f, FontStyle.Bold);
            bigLabel.Text = "—";
            bigLabel.TextAlign = ContentAlignment.MiddleLeft;
            cardS.Controls.Add(bigLabel);

            unitLabel = MkLabel(cardS, 18, 102, 360, L.T("当前数值"), T.Muted, 8.5f, FontStyle.Regular);
            statusLabel = MkLabel(cardS, 18, 124, 372, L.T("未开始"), T.Muted, 9.5f, FontStyle.Regular);
            detailLabel = MkLabel(cardS, 18, 150, 372, L.T("点「开始监控」后每轮数值会显示在这里。"), T.Dim, 8.5f, FontStyle.Regular);
            detailLabel.AutoSize = false;
            detailLabel.Height = 54;

            Card cardL = MakeCard(488, 302, 408, 320, L.T("运行日志"));
            logBox = new TextBox();
            logBox.SetBounds(14, 42, 380, 266);
            logBox.Multiline = true;
            logBox.ReadOnly = true;
            logBox.ScrollBars = ScrollBars.Vertical;
            logBox.BorderStyle = BorderStyle.None;
            logBox.BackColor = T.InputBg;
            logBox.ForeColor = Color.FromArgb(190, 198, 212);
            logBox.Font = new Font("Consolas", 8.5f);
            cardL.Controls.Add(logBox);

            startBtn = new FlatBtn();
            startBtn.Text = L.T("开始监控");
            startBtn.FillColor = T.Accent;
            startBtn.HoverColor = T.AccentHi;
            startBtn.SetBounds(488, 636, 264, 46);
            startBtn.Click += delegate { StartMonitor(); };
            Controls.Add(startBtn);

            stopBtn = new FlatBtn();
            stopBtn.Text = L.T("停止");
            stopBtn.FillColor = T.CardHi;
            stopBtn.HoverColor = Color.FromArgb(44, 49, 62);
            stopBtn.LineColor = T.Border;
            stopBtn.ForeColorNormal = T.Text;
            stopBtn.SetBounds(764, 636, 132, 46);
            stopBtn.Enabled = false;
            stopBtn.Click += delegate { StopMonitor(); };
            Controls.Add(stopBtn);

            FlatBtn once = new FlatBtn();
            once.Text = L.T("立即检查");
            once.FillColor = T.CardHi;
            once.HoverColor = Color.FromArgb(44, 49, 62);
            once.LineColor = T.Border;
            once.ForeColorNormal = T.Text;
            once.SetBounds(488, 694, 197, 40);
            once.Click += delegate { CheckOnceAsync(); };
            Controls.Add(once);

            FlatBtn save = new FlatBtn();
            save.Text = L.T("保存设置");
            save.FillColor = T.CardHi;
            save.HoverColor = Color.FromArgb(44, 49, 62);
            save.LineColor = T.Border;
            save.ForeColorNormal = T.Text;
            save.SetBounds(699, 694, 197, 40);
            save.Click += delegate { SaveUi(true); };
            Controls.Add(save);

            updateBtn = new FlatBtn();
            updateBtn.Text = L.T("检查更新 · 当前 v") + Updater.CurrentVersion();
            updateBtn.Font = T.F(8.5f, FontStyle.Regular);
            updateBtn.FillColor = T.Bg;
            updateBtn.HoverColor = T.CardHi;
            updateBtn.LineColor = T.Border;
            updateBtn.ForeColorNormal = T.Muted;
            updateBtn.SetBounds(488, 742, 408, 26);
            updateBtn.Click += delegate { CheckUpdate(false); };
            Controls.Add(updateBtn);

            Label foot = MkLabel(this, 488, 774, 408, L.T("提示：B站弹幕人数只在变化时推送，房间刚开播时首次取值可能等十几秒；同一房间不要同时开多个实例。"), T.Dim, 8f, FontStyle.Regular);
            foot.AutoSize = false;
            foot.Height = 44;
        }

        private void BuildTitleBar()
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

            Label title = new Label();
            title.AutoSize = false;
            title.SetBounds(52, 12, 334, 26);
            title.Text = L.T("直播人数监控");
            title.Font = T.F(11.5f, FontStyle.Bold);
            title.ForeColor = T.Text;
            title.BackColor = T.Bg;
            title.TextAlign = ContentAlignment.MiddleLeft;
            title.MouseDown += DragMove;
            Controls.Add(title);

            Label sub = new Label();
            sub.AutoSize = false;
            sub.SetBounds(52, 36, 334, 18);
            sub.Text = L.T("人数达标自动播放音乐");
            sub.Font = T.F(8.5f, FontStyle.Regular);
            sub.ForeColor = T.Muted;
            sub.BackColor = T.Bg;
            sub.TextAlign = ContentAlignment.MiddleLeft;
            sub.MouseDown += DragMove;
            Controls.Add(sub);

            FlatBtn close = new FlatBtn();
            close.Text = "✕";
            close.Font = T.F(10f, FontStyle.Regular);
            close.FillColor = T.Bg;
            close.HoverColor = Color.FromArgb(120, 40, 46);
            close.ForeColorNormal = T.Muted;
            close.SetBounds(864, 16, 36, 28);
            close.Click += delegate { Close(); };
            Controls.Add(close);

            FlatBtn min = new FlatBtn();
            min.Text = "—";
            min.Font = T.F(10f, FontStyle.Regular);
            min.FillColor = T.Bg;
            min.HoverColor = T.CardHi;
            min.ForeColorNormal = T.Muted;
            min.SetBounds(824, 16, 36, 28);
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            Controls.Add(min);

            MouseDown += DragMove;

            // 语言选择（标题栏右侧空位）
            langDd = new Dropdown();
            langDd.Keys = new string[L.Codes.Length];
            string[] names = new string[L.Codes.Length];
            for (int i = 0; i < L.Codes.Length; i++)
            {
                langDd.Keys[i] = L.Codes[i];
                names[i] = L.Name(L.Codes[i]);
            }
            langDd.Items = names;
            langDd.Index = L.Index(L.Code);
            langDd.Font = T.F(8.5f, FontStyle.Regular);
            langDd.SetBounds(700, 16, 118, 28);
            langDd.Changed += delegate { SwitchLanguage(langDd.Keys[langDd.Index]); };
            Controls.Add(langDd);
        }

        // ------------------------------ 语言 ------------------------------
        private void SwitchLanguage(string code)
        {
            if (code == L.Code) return;
            L.Set(code);
            cfg.Language = L.Code;
            try { cfg.Save(); } catch { }

            string log = logBox != null ? logBox.Text : "";
            bool wasMonitoring = monitoring;

            // 记住当前输入，重建后原样填回
            SaveUi(false);
            RebuildUi();
            LoadToUi();

            if (logBox != null) logBox.Text = log;
            if (wasMonitoring)
            {
                SetStatus(L.T("监控已启动"), T.Muted);
                startBtn.Enabled = false;
                stopBtn.Enabled = true;
            }
            LogLine(L.T("语言") + " → " + L.Name(L.Code));
        }

        // 自检用：切到指定语言，然后重新做一遍布局/文字检查
        internal string TestSwitchLanguage(string code)
        {
            SwitchLanguage(code);
            Application.DoEvents();
            List<string> issues = new List<string>();
            Program.WalkForTest(this, issues);
            Program.CheckTextForTest(this, issues);
            string head = L.Code + " controls=" + Controls.Count
                          + " seg=" + (platformSeg != null ? platformSeg.Items.Length : 0)
                          + " dd=" + (playerDd != null ? playerDd.Value : "?")
                          + " room=" + (roomInput != null ? roomInput.Value : "?");
            StringBuilder sb = new StringBuilder(head + " issues=" + issues.Count);
            foreach (string s in issues) sb.Append(" | " + s);
            return sb.ToString();
        }

        private void RebuildUi()
        {
            SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in Controls) old.Add(c);
            Controls.Clear();
            foreach (Control c in old) { try { c.Dispose(); } catch { } }

            bigLabel = null; unitLabel = null; roomLabel = null;
            statusLabel = null; detailLabel = null; logBox = null;
            platformSeg = null; roomInput = null; sessInput = null;
            targetInput = null; compareDd = null; tolInput = null;
            intervalInput = null; eachToggle = null; metricDd = null;
            playerDd = null; pathInput = null; songIdInput = null;
            songUrlInput = null; cmdInput = null;
            startBtn = null; stopBtn = null; updateBtn = null;
            langDd = null;

            BuildUi();
            ResumeLayout();
            PerformLayout();
            Invalidate(true);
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

        private Label MkLabel(Control parent, int x, int y, int w, string text, Color c, float size, FontStyle fs)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.SetBounds(x, y, w, 18);
            l.Text = text;
            l.Font = T.F(size, fs);
            l.ForeColor = c;
            l.BackColor = parent is Card ? T.Card : T.Bg;
            l.TextAlign = ContentAlignment.MiddleLeft;
            parent.Controls.Add(l);
            return l;
        }

        private Input MkInput(Control parent, int x, int y, int w, int h)
        {
            Input i = new Input();
            i.SetBounds(x, y, w, h);
            parent.Controls.Add(i);
            return i;
        }

        private Dropdown MkDropdown(Control parent, int x, int y, int w, int h, string[] keys)
        {
            Dropdown d = new Dropdown();
            d.Keys = keys;
            d.Relocalize();
            d.Index = 0;
            d.SetBounds(x, y, w, h);
            parent.Controls.Add(d);
            return d;
        }

        private void PickExe()
        {
            OpenFileDialog d = new OpenFileDialog();
            d.Filter = L.T("程序") + " (*.exe)|*.exe|" + L.T("所有文件") + " (*.*)|*.*";
            if (d.ShowDialog(this) == DialogResult.OK) pathInput.Value = d.FileName;
        }

        // ------------------------------ 数据 <-> 界面 ------------------------------
        private static readonly string[] PlatformKeys = new string[] { "bili", "twitch", "douyin", "youtube" };

        private static int PlatformIndex(string p)
        {
            for (int i = 0; i < PlatformKeys.Length; i++) if (PlatformKeys[i] == p) return i;
            return 0;
        }

        private static string PlatformKey(int i)
        {
            if (i < 0 || i >= PlatformKeys.Length) return "bili";
            return PlatformKeys[i];
        }

        private static string RoomOf(Config c, int i)
        {
            if (i == 1) return c.TwitchChannel;
            if (i == 2) return c.DouyinRoom;
            if (i == 3) return c.YoutubeChannel;
            return c.BiliRoom;
        }

        private static void SetRoom(Config c, int i, string v)
        {
            if (i == 1) c.TwitchChannel = v;
            else if (i == 2) c.DouyinRoom = v;
            else if (i == 3) c.YoutubeChannel = v;
            else c.BiliRoom = v;
        }

        private void LoadToUi()
        {
            uiPlatform = PlatformIndex(cfg.Platform);
            for (int i = 0; i < roomCache.Length; i++) roomCache[i] = RoomOf(cfg, i);
            platformSeg.Index = uiPlatform;

            roomInput.Value = roomCache[uiPlatform];
            sessInput.Value = cfg.SessData;

            targetInput.Value = cfg.TargetOnline.ToString();
            compareDd.Index = Idx(new string[] { "lte", "eq", "gte" }, cfg.Compare);
            tolInput.Value = cfg.Tolerance.ToString();
            intervalInput.Value = cfg.PollInterval.ToString();
            eachToggle.Checked = cfg.TriggerEachPoll;
            metricDd.Index = Idx(new string[] { "auto", "ws", "online" }, cfg.Metric);

            playerDd.Index = PlayerIndex(cfg.Player);
            pathInput.Value = cfg.PlayerPath;
            songIdInput.Value = cfg.SongId;
            songUrlInput.Value = cfg.SongUrl;
            cmdInput.Value = cfg.PlayCommand;

            ApplyPlatformEnabled();
        }

        private static int Idx(string[] arr, string v)
        {
            for (int i = 0; i < arr.Length; i++) if (arr[i] == v) return i;
            return 0;
        }

        private static int PlayerIndex(string p)
        {
            if (p == "kugou") return 1;
            if (p == "qq") return 2;
            if (p == "spotify") return 3;
            if (p == "ytmusic") return 4;
            if (p == "command") return 5;
            return 0;
        }

        private static string PlayerValue(int i)
        {
            if (i == 1) return "kugou";
            if (i == 2) return "qq";
            if (i == 3) return "spotify";
            if (i == 4) return "ytmusic";
            if (i == 5) return "command";
            return "netease";
        }

        private void SwitchPlatform()
        {
            int np = platformSeg.Index;
            if (np == uiPlatform) return;
            roomCache[uiPlatform] = roomInput.Value;
            uiPlatform = np;
            roomInput.Value = roomCache[np];
            ApplyPlatformEnabled();
        }

        private void ApplyPlatformEnabled()
        {
            bool bili = uiPlatform == 0;
            sessInput.Enabled = bili;
            metricDd.Enabled = bili;

            if (roomLabel != null)
            {
                if (uiPlatform == 1) roomLabel.Text = L.T("频道名 / twitch.tv 链接");
                else if (uiPlatform == 2) roomLabel.Text = L.T("直播间号 / live.douyin.com 链接");
                else if (uiPlatform == 3) roomLabel.Text = L.T("视频链接 / 11 位视频 ID / @频道");
                else roomLabel.Text = L.T("房间号 / 短号 / UID / 链接");
            }
        }

        private void SaveUi(bool notify)
        {
            cfg.Platform = PlatformKey(uiPlatform);
            roomCache[uiPlatform] = roomInput.Value.Trim();
            SetRoom(cfg, uiPlatform, roomCache[uiPlatform]);
            cfg.SessData = sessInput.Value.Trim();
            cfg.TargetOnline = ParseInt(targetInput.Value, cfg.TargetOnline, 0, 1000000);
            cfg.Compare = compareDd.Value;
            if (cfg.Compare.Length == 0) cfg.Compare = "lte";
            cfg.Tolerance = ParseInt(tolInput.Value, cfg.Tolerance, 0, 1000);
            cfg.PollInterval = ParseInt(intervalInput.Value, cfg.PollInterval, 5, 3600);
            cfg.TriggerEachPoll = eachToggle.Checked;
            cfg.Metric = metricDd.Value;
            if (cfg.Metric.Length == 0) cfg.Metric = "auto";
            cfg.Player = PlayerValue(playerDd.Index);
            cfg.PlayerPath = pathInput.Value.Trim();
            cfg.SongId = songIdInput.Value.Trim();
            cfg.SongUrl = songUrlInput.Value.Trim();
            cfg.PlayCommand = cmdInput.Value.Trim();

            try
            {
                cfg.Save();
                if (notify) LogLine(L.T("设置已保存。"));
            }
            catch (Exception ex) { LogLine(L.T("保存失败: ") + ex.Message); }
        }

        private static int ParseInt(string s, int fallback, int min, int max)
        {
            int v;
            if (!int.TryParse((s == null ? "" : s.Trim()), out v)) return fallback;
            if (v < min) v = min;
            if (v > max) v = max;
            return v;
        }

        // ------------------------------ 监控 ------------------------------
        private void StartMonitor()
        {
            if (monitoring) return;
            SaveUi(false);
            monitoring = true;
            startBtn.Enabled = false;
            stopBtn.Enabled = true;
            SetBig("—", T.Text);
            SetStatus(L.T("监控已启动"), T.Muted);
            loop = new Thread(MonitorLoop);
            loop.IsBackground = true;
            loop.Name = "Monitor";
            loop.Start();
            LogLine(L.T("开始监控 · ") + Platforms.Label(cfg.Platform)
                    + L.T(" · 每 ") + cfg.PollInterval + L.T(" 秒"));
        }

        private void StopMonitor()
        {
            if (!monitoring) return;
            monitoring = false;
            BiliWs.Stop();
            startBtn.Enabled = true;
            stopBtn.Enabled = false;
            SetStatus(L.T("已停止"), T.Muted);
            LogLine(L.T("已停止监控。"));
        }

        private void MonitorLoop()
        {
            while (monitoring)
            {
                try { Poll(); }
                catch (Exception ex) { UiLog(L.T("轮询异常: ") + ex.Message); }
                for (int i = 0; i < cfg.PollInterval && monitoring; i++) Thread.Sleep(1000);
            }
        }

        private void CheckOnceAsync()
        {
            SaveUi(false);
            Thread t = new Thread(new ThreadStart(delegate
            {
                try { Poll(); }
                catch (Exception ex) { UiLog(L.T("检查异常: ") + ex.Message); }
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void Poll()
        {
            LiveResult r;
            if (cfg.Platform == "twitch")
            {
                string err;
                string ch = Twitch.ResolveChannel(cfg.TwitchChannel, out err);
                if (ch.Length == 0) { UiLog(L.T("查询失败: ") + err); SetStatus(L.T("频道无效"), T.Err); return; }
                r = Twitch.Fetch(cfg, ch);
            }
            else if (cfg.Platform == "douyin")
            {
                string err;
                string rid = Douyin.ResolveRoom(cfg.DouyinRoom, out err);
                if (rid.Length == 0) { UiLog(L.T("查询失败: ") + err); SetStatus(L.T("直播间号无效"), T.Err); return; }
                r = Douyin.Fetch(cfg, rid);
            }
            else if (cfg.Platform == "youtube")
            {
                string err;
                string url = YouTube.Resolve(cfg.YoutubeChannel, out err);
                if (url.Length == 0) { UiLog(L.T("查询失败: ") + err); SetStatus(L.T("链接无效"), T.Err); return; }
                r = YouTube.Fetch(cfg, url);
            }
            else
            {
                string err;
                string room = Bili.ResolveRoom(cfg.BiliRoom, out err);
                if (room.Length == 0) { UiLog(L.T("查询失败: ") + err); SetStatus(L.T("房间号无效"), T.Err); return; }
                r = Bili.Fetch(cfg, room);
            }

            if (!r.Ok)
            {
                UiLog(L.T("查询失败: ") + r.Error);
                SetStatus(L.T("查询失败"), T.Err);
                SetBig("—", T.Err);
                SetDetail(r.Error);
                return;
            }

            SetBig(r.Value.ToString(), r.Live ? T.Text : T.Muted);
            SetDetail(r.Detail + (r.Title.Length > 0 ? " · " + r.Title : ""));

            string line = L.T("数值 ") + r.Value + L.T(" / 阈值 ") + cfg.TargetOnline + " (" + cfg.Compare
                          + " ±" + cfg.Tolerance + ")  [" + r.Detail + "]"
                          + (r.Title.Length > 0 ? "  | " + r.Title : "");
            UiLog(line);

            if (!r.Live)
            {
                SetStatus(L.T("未开播，跳过"), T.Muted);
                hitInit = true;
                lastHit = false;
                return;
            }

            bool hit = HitTest(r.Value);
            SetStatus(hit ? L.T("命中条件") : L.T("监控中"), hit ? T.Ok : T.Muted);
            if (hit) SetBig(r.Value.ToString(), T.Ok);

            if (hit && (!hitInit || !lastHit || cfg.TriggerEachPoll))
            {
                UiLog(L.T("命中条件（") + r.Value + L.T("），开始播放。"));
                string msg;
                bool ok = Players.Play(cfg, out msg);
                UiLog(ok ? L.T("播放触发成功: ") + msg : L.T("播放触发失败: ") + msg);
                if (!ok) SetStatus(L.T("播放失败"), T.Warn);
            }
            hitInit = true;
            lastHit = hit;
        }

        private bool HitTest(int v)
        {
            if (cfg.Compare == "eq") return Math.Abs(v - cfg.TargetOnline) <= cfg.Tolerance;
            if (cfg.Compare == "gte") return v >= cfg.TargetOnline - cfg.Tolerance;
            return v <= cfg.TargetOnline + cfg.Tolerance;
        }

        // ------------------------------ 界面更新 ------------------------------
        private void SetBig(string text, Color color)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string, Color>(SetBig), text, color); } catch { } return; }
            bigLabel.Text = text;
            bigLabel.ForeColor = color;
            if (tray != null) tray.Text = Clip(L.T("直播监控 · ") + text, 62);
        }

        private void SetStatus(string text, Color color)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string, Color>(SetStatus), text, color); } catch { } return; }
            statusLabel.Text = text;
            statusLabel.ForeColor = color;
        }

        private void SetDetail(string text)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(SetDetail), text); } catch { } return; }
            detailLabel.Text = text;
        }

        private void UiLog(string text)
        {
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(UiLog), text); } catch { } return; }
            LogLine(text);
        }

        private void LogLine(string text)
        {
            string line = DateTime.Now.ToString("HH:mm:ss") + "  " + text;
            if (logBox != null && logBox.TextLength < 40000) logBox.AppendText(line + "\r\n");
            if (cfg != null && cfg.LogToFile)
            {
                try { File.AppendAllText(Path.Combine(Config.Dir, "LiveMusic.log"), line + "\r\n", Encoding.UTF8); }
                catch { }
            }
        }

        private static string Clip(string s, int n)
        {
            if (s == null) return "";
            return s.Length <= n ? s : s.Substring(0, n);
        }

        // ------------------------------ 生命周期 ------------------------------
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            using (GraphicsPath p = Gfx.Round(new Rectangle(0, 0, Width, Height), 16)) Region = new Region(p);

            tray = new NotifyIcon();
            try { tray.Icon = SystemIcons.Application; } catch { }
            tray.Text = L.T("直播人数监控");
            tray.Visible = true;
            tray.DoubleClick += delegate { Show(); WindowState = FormWindowState.Normal; Activate(); };

            // 开机自启用：直接开始监控并最小化
            if (StartHidden())
            {
                WindowState = FormWindowState.Minimized;
                StartMonitor();
            }

            // 启动后静默查一次更新
            Thread ut = new Thread(new ThreadStart(delegate
            {
                Thread.Sleep(5000);
                CheckUpdate(true);
            }));
            ut.IsBackground = true;
            ut.Start();
        }

        // silent=true 时不打扰用户（只在真的有新版本时弹窗）
        private void CheckUpdate(bool silent)
        {
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<bool>(CheckUpdate), silent); } catch { }
                return;
            }
            if (updatePrompting) return;
            updatePrompting = true;
            if (updateBtn != null) updateBtn.Text = L.T("正在检查更新…");

            Thread t = new Thread(new ThreadStart(delegate
            {
                string err;
                UpdateInfo info = null;
                try { info = Updater.Check(out err); }
                catch (Exception ex) { err = ex.Message; }

                if (InvokeRequired)
                {
                    try { BeginInvoke(new Action<UpdateInfo, string, bool>(OnUpdateChecked), info, err, silent); }
                    catch { }
                }
                else OnUpdateChecked(info, err, silent);
            }));
            t.IsBackground = true;
            t.Start();
        }

        private void OnUpdateChecked(UpdateInfo info, string err, bool silent)
        {
            updatePrompting = false;
            if (updateBtn != null) updateBtn.Text = L.T("检查更新 · 当前 v") + Updater.CurrentVersion();

            if (info == null)
            {
                if (!silent)
                {
                    if (!string.IsNullOrEmpty(err)) SetStatus(err, T.Warn);
                    else SetStatus(L.T("已是最新版本 v") + Updater.CurrentVersion(), T.Ok);
                }
                return;
            }

            UiLog(L.T("发现新版本 v") + info.Version);

            // 最小化到托盘时不弹模态框（看不见还会卡住界面），只记日志
            if (silent && WindowState == FormWindowState.Minimized)
            {
                try
                {
                    if (tray != null)
                        tray.ShowBalloonTip(5000, L.T("发现新版本 v") + info.Version,
                                            L.T("双击托盘图标，点「检查更新」即可升级。"), ToolTipIcon.Info);
                }
                catch { }
                return;
            }

            using (UpdateForm f = new UpdateForm(info))
            {
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    UiLog(L.T("已启动更新程序，本程序退出"));
                    try { if (tray != null) tray.Visible = false; } catch { }
                    Application.Exit();
                }
            }
        }

        private static bool StartHidden()
        {
            string[] a = Environment.GetCommandLineArgs();
            for (int i = 1; i < a.Length; i++)
            {
                if (string.Equals(a[i], "--tray", StringComparison.OrdinalIgnoreCase)) return true;
                if (string.Equals(a[i], "--minimized", StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.Stroke(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), 16, Color.FromArgb(38, 43, 54));
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            monitoring = false;
            BiliWs.Stop();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
            base.OnFormClosing(e);
        }
    }

    // ============================ 入口 ============================
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Config.Dir = AppDomain.CurrentDomain.BaseDirectory;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { L.Init(Config.Load().Language); } catch { L.Init(null); }

            string a0 = (args != null && args.Length > 0) ? args[0] : "";
            if (a0 == "--once") { RunOnce(false); return; }
            if (a0 == "--demo") { RunOnce(true); return; }
            if (a0 == "--layout") { RunLayoutCheck(args.Length > 1 ? args[1] : null); return; }
            if (a0 == "--shot") { RunShot(args.Length > 1 ? args[1] : null); return; }
            if (a0 == "--switchtest") { RunSwitchTest(); return; }
            if (a0 == "--checkupdate") { RunUpdateCheck(); return; }
            if (a0 == "--updateshot") { RunUpdateShot(args.Length > 1 ? args[1] : null); return; }

            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs te)
            {
                WriteLog(L.T("UI异常: ") + te.Exception.ToString());
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs ue)
            {
                WriteLog(L.T("崩溃: ") + ue.ExceptionObject);
            };

            Application.Run(new MainForm());
        }

        // 语言切换自检：逐个切换，切换后重新做一遍布局检查
        private static void RunSwitchTest()
        {
            StringBuilder sb = new StringBuilder();
            MainForm g = new MainForm();
            for (int i = 0; i < L.Codes.Length; i++)
                sb.AppendLine(g.TestSwitchLanguage(L.Codes[i]));
            g.Close();
            File.WriteAllText(Path.Combine(Config.Dir, "langswitch.txt"), sb.ToString(), Encoding.UTF8);
        }

        private static void RunShot(string lang)
        {
            if (!string.IsNullOrEmpty(lang)) { L.Forced = lang; L.Set(lang); }
            MainForm f = new MainForm();
            string name = "shot_" + L.Code + ".png";
            f.Shown += delegate
            {
                ThreadPool.QueueUserWorkItem(delegate(object o)
                {
                    Thread.Sleep(1200);
                    try
                    {
                        f.BeginInvoke(new Action(delegate
                        {
                            try
                            {
                                int w = f.ClientSize.Width;
                                int h = f.ClientSize.Height;
                                using (Bitmap bmp = new Bitmap(w, h))
                                {
                                    f.DrawToBitmap(bmp, new Rectangle(0, 0, w, h));
                                    bmp.Save(Path.Combine(Config.Dir, name),
                                             System.Drawing.Imaging.ImageFormat.Png);
                                }
                                WriteLog("shot saved " + w + "x" + h
                                         + " backcolor=" + f.BackColor.R + "," + f.BackColor.G + "," + f.BackColor.B
                                         + " controls=" + f.Controls.Count);
                            }
                            catch (Exception ex) { WriteLog(L.T("shot失败: ") + ex); }
                            f.Close();
                        }));
                    }
                    catch (Exception ex) { WriteLog(L.T("shot调度失败: ") + ex.Message); }
                });
            };
            Application.Run(f);
        }

        private static void RunLayoutCheck(string lang)
        {
            if (!string.IsNullOrEmpty(lang)) { L.Forced = lang; L.Set(lang); }
            List<string> issues = new List<string>();
            MainForm f = new MainForm();
            Walk(f, issues);
            CheckText(f, issues);
            f.Dispose();
            string outPath = Path.Combine(Config.Dir, "layout_" + L.Code + ".txt");
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("lang=" + L.Code);
            sb.AppendLine("client=" + 920 + "x" + 842);
            sb.AppendLine("checked=" + textChecked);
            sb.AppendLine("issues=" + issues.Count);
            foreach (string s in issues) sb.AppendLine(s);
            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        }

        // 供 MainForm 自检调用
        internal static void WalkForTest(Control f, List<string> issues) { Walk(f, issues); }
        internal static void CheckTextForTest(Control f, List<string> issues) { CheckText(f, issues); }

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

        // 文字宽度检查：TextRenderer 测量，超宽就报 TXT
        private static int textChecked = 0;

        private static void CheckText(Control parent, List<string> issues)
        {
            List<Control> kids = new List<Control>();
            foreach (Control c in parent.Controls) if (c.Width > 0 && c.Height > 0) kids.Add(c);

            foreach (Control c in kids)
            {
                string t = c.Text;
                if (string.IsNullOrEmpty(t)) continue;
                if (c is TextBox) continue;
                if (c is FlatBtn) continue;          // 按钮自己会 EndEllipsis
                if (c is Dropdown) continue;         // 同上
                if (c is Segmented) continue;
                if (c is Input) continue;
                if (c is Card) continue;

                Size ms;
                try
                {
                    ms = TextRenderer.MeasureText(t, c.Font, new Size(int.MaxValue, int.MaxValue),
                        TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                }
                catch { continue; }

                if (ms.Width > c.Width + 1 && c.Height <= 26)
                    issues.Add("TXT " + Desc(parent) + " -> " + Desc(c) + " text=" + ms.Width
                               + " box=" + c.Width);
                if (c.Height > 26)
                {
                    // 多行：按宽度折行后查总高
                    Size wrapped;
                    try
                    {
                        wrapped = TextRenderer.MeasureText(t, c.Font, new Size(c.Width, int.MaxValue),
                            TextFormatFlags.NoPadding | TextFormatFlags.WordBreak);
                    }
                    catch { wrapped = ms; }
                    if (wrapped.Height > c.Height + 2)
                        issues.Add("TXT-H " + Desc(c) + " lines=" + wrapped.Height
                                   + " box=" + c.Height + " w=" + c.Width);
                }
                textChecked++;
            }
            foreach (Control c in kids) CheckText(c, issues);
        }

        private static string Desc(Control c)
        {
            string t = c.Text;
            if (t != null && t.Length > 18) t = t.Substring(0, 18);
            return c.GetType().Name + (string.IsNullOrEmpty(t) ? "" : "[" + t + "]");
        }

        private static string Fmt(Rectangle r)
        {
            return "(" + r.X + "," + r.Y + "," + r.Width + "," + r.Height + ")";
        }

        private static void RunUpdateShot(string lang)
        {
            if (!string.IsNullOrEmpty(lang)) { L.Forced = lang; L.Set(lang); }
            UpdateInfo info = new UpdateInfo();
            info.Version = "1.2.0";
            info.AssetName = "LiveMusic-Setup.exe";
            info.AssetUrl = "https://github.com/zixiangdai627/livemusic/releases/download/v1.2.0/LiveMusic-Setup.exe";
            info.Notes = "• 新增 GitHub 自动更新，启动时自动检查\n"
                       + "• 修复「完成」按钮不关闭安装程序的问题\n"
                       + "• 安装程序支持 --update，升级保留原配置和快捷方式\n\n"
                       + L.T("下载完成后会自动运行安装程序。");

            List<string> issues = new List<string>();
            UpdateForm f = new UpdateForm(info);
            f.Show();
            Application.DoEvents();
            Walk(f, issues);
            CheckText(f, issues);

            Bitmap bmp = new Bitmap(f.Width, f.Height);
            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
            bmp.Save(Path.Combine(Config.Dir, "update_" + L.Code + ".png"), System.Drawing.Imaging.ImageFormat.Png);
            bmp.Dispose();
            f.Close();
            f.Dispose();

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("client=560x386");
            sb.AppendLine("issues=" + issues.Count);
            foreach (string s in issues) sb.AppendLine(s);
            File.WriteAllText(Path.Combine(Config.Dir, "update_layout_" + L.Code + ".txt"), sb.ToString(), Encoding.UTF8);
        }

        private static void RunUpdateCheck()
        {
            WriteLog(L.T("当前版本 v") + Updater.CurrentVersion());
            string err;
            UpdateInfo info = Updater.Check(out err);
            if (info == null)
            {
                WriteLog(string.IsNullOrEmpty(err) ? L.T("已是最新版本") : (L.T("检查失败: ") + err));
                return;
            }
            WriteLog(L.T("发现新版本 v") + info.Version);
            WriteLog(L.T("资产: ") + info.AssetName);
            WriteLog(L.T("地址: ") + info.AssetUrl);
            WriteLog(L.T("说明: ") + (info.Notes == null ? "" : info.Notes.Trim().Replace("\r", "").Replace("\n", " / ")));

            bool dl = false;
            string[] ca = Environment.GetCommandLineArgs();
            for (int i = 1; i < ca.Length; i++)
                if (string.Equals(ca[i], "--download", StringComparison.OrdinalIgnoreCase)) dl = true;
            if (dl && info.AssetUrl.Length > 0)
            {
                string dest = Path.Combine(Path.GetTempPath(), "lm_dl_test_" + info.AssetName);
                string derr;
                bool ok = Updater.Download(info, dest, out derr);
                if (ok)
                {
                    WriteLog(L.T("下载成功 ") + new FileInfo(dest).Length + L.T(" 字节 -> ") + dest);
                    string pkg = "";
                    try { pkg = System.Diagnostics.FileVersionInfo.GetVersionInfo(dest).FileVersion; }
                    catch { }
                    if (string.IsNullOrEmpty(pkg)) pkg = "0.0.0";
                    bool accept = Updater.Compare(pkg, Updater.CurrentVersion()) > 0;
                    WriteLog(L.T("包内版本 ") + pkg + L.T(" / 当前 ") + Updater.CurrentVersion()
                             + " → " + (accept ? L.T("接受，会安装") : L.T("拒绝：不比当前新，可能发布时传错了安装包")));
                }
                else WriteLog(L.T("下载失败: ") + derr);
            }
        }

        private static void RunOnce(bool demo)
        {
            Config cfg = Config.Load();
            LiveResult r;
            if (demo)
            {
                r = new LiveResult();
                r.Ok = true;
                r.Value = cfg.TargetOnline;
                r.Live = true;
                r.Detail = "demo";
            }
            else if (cfg.Platform == "twitch")
            {
                string err;
                string ch = Twitch.ResolveChannel(cfg.TwitchChannel, out err);
                if (ch.Length == 0) { WriteLog(L.T("查询失败: ") + err); return; }
                r = Twitch.Fetch(cfg, ch);
            }
            else if (cfg.Platform == "douyin")
            {
                string err;
                string rid = Douyin.ResolveRoom(cfg.DouyinRoom, out err);
                if (rid.Length == 0) { WriteLog(L.T("查询失败: ") + err); return; }
                r = Douyin.Fetch(cfg, rid);
            }
            else if (cfg.Platform == "youtube")
            {
                string err;
                string url = YouTube.Resolve(cfg.YoutubeChannel, out err);
                if (url.Length == 0) { WriteLog(L.T("查询失败: ") + err); return; }
                r = YouTube.Fetch(cfg, url);
            }
            else
            {
                string err;
                string room = Bili.ResolveRoom(cfg.BiliRoom, out err);
                if (room.Length == 0) { WriteLog(L.T("查询失败: ") + err); return; }
                if (cfg.Metric != "online")
                {
                    BiliWs.Start(room);
                    for (int i = 0; i < 30 && !BiliWs.IsFresh(300); i++) Thread.Sleep(500);
                }
                r = Bili.Fetch(cfg, room);
            }

            StringBuilder sb = new StringBuilder();
            if (r.Ok)
            {
                sb.AppendLine(L.T("数值 ") + r.Value + L.T(" / 阈值 ") + cfg.TargetOnline + " (" + cfg.Compare
                              + " ±" + cfg.Tolerance + ")  [" + r.Detail + "]"
                              + (r.Title.Length > 0 ? "  | " + r.Title : ""));
                bool hit;
                if (cfg.Compare == "eq") hit = Math.Abs(r.Value - cfg.TargetOnline) <= cfg.Tolerance;
                else if (cfg.Compare == "gte") hit = r.Value >= cfg.TargetOnline - cfg.Tolerance;
                else hit = r.Value <= cfg.TargetOnline + cfg.Tolerance;

                if (r.Live && hit)
                {
                    sb.AppendLine(L.T("命中条件，开始播放。"));
                    string msg;
                    bool ok = Players.Play(cfg, out msg);
                    sb.AppendLine(ok ? L.T("播放触发成功: ") + msg : L.T("播放触发失败: ") + msg);
                }
                else if (!r.Live) sb.AppendLine(L.T("未开播，跳过。"));
            }
            else sb.AppendLine(L.T("查询失败: ") + r.Error);
            WriteLog(sb.ToString().TrimEnd());
        }

        private static void WriteLog(string text)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text;
            try { File.AppendAllText(Path.Combine(Config.Dir, "LiveMusic.log"), line + "\r\n", Encoding.UTF8); }
            catch { }
        }
    }
}
