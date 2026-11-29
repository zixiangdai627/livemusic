using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LiveMusic
{
    // ============================ 配置 ============================
    internal sealed class Config
    {
        public string Platform = "bili";     // bili / twitch / douyin / youtube
        public string BiliRoom = "";         // 房间号 / 短号 / UID / 链接
        public string TwitchChannel = "";    // 频道名 / 链接
        public string DouyinRoom = "";       // 直播间号（web_rid）/ 链接
        public string YoutubeChannel = "";   // 视频链接 / 视频 ID / @频道 / 频道 ID
        public string SessData = "";         // B站登录态
        public string Metric = "auto";       // auto / ws / online

        public int TargetOnline = 1;
        public string Compare = "lte";       // lte / eq / gte
        public int Tolerance = 0;
        public int PollInterval = 30;
        public bool TriggerEachPoll = false;

        public string Player = "netease";    // netease / kugou / qq / spotify / ytmusic / command
        public string PlayerPath = "";
        public string SongId = "";
        public string SongUrl = "";
        public string PlayCommand = "";

        public bool LogToFile = true;

        public string Language = "";         // zh-Hans / zh-Hant / en / fr / de / es / it

        public static string Dir = AppDomain.CurrentDomain.BaseDirectory;
        public static string ConfigFile { get { return Path.Combine(Dir, "config.ini"); } }

        public static Config Load()
        {
            Config c = new Config();
            if (!File.Exists(ConfigFile)) return c;
            string[] lines;
            try { lines = File.ReadAllLines(ConfigFile, Encoding.UTF8); }
            catch { return c; }

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq).Trim().ToLowerInvariant();
                string val = line.Substring(eq + 1).Trim();

                if (key == "platform") { string p = val.ToLowerInvariant(); if (p == "bili" || p == "twitch" || p == "douyin" || p == "youtube") c.Platform = p; }
                else if (key == "room_id" || key == "bili_room") c.BiliRoom = val;
                else if (key == "twitch_channel") c.TwitchChannel = val;
                else if (key == "douyin_room") c.DouyinRoom = val;
                else if (key == "youtube_channel" || key == "youtube_url") c.YoutubeChannel = val;
                else if (key == "sessdata") c.SessData = val;
                else if (key == "metric") { string m = val.ToLowerInvariant(); if (m == "auto" || m == "ws" || m == "online") c.Metric = m; }
                else if (key == "target_online") { int v; if (int.TryParse(val, out v)) c.TargetOnline = v; }
                else if (key == "compare") { string v2 = val.ToLowerInvariant(); if (v2 == "lte" || v2 == "eq" || v2 == "gte") c.Compare = v2; }
                else if (key == "tolerance") { int v; if (int.TryParse(val, out v) && v >= 0) c.Tolerance = v; }
                else if (key == "poll_interval_seconds") { int v; if (int.TryParse(val, out v) && v >= 5) c.PollInterval = v; }
                else if (key == "trigger_each_poll") c.TriggerEachPoll = (val == "1" || val.ToLower() == "true");
                else if (key == "player") { string p = val.ToLowerInvariant(); if (p == "netease" || p == "kugou" || p == "qq" || p == "spotify" || p == "ytmusic" || p == "command") c.Player = p; }
                else if (key == "netease_path" || key == "player_path") c.PlayerPath = val;
                else if (key == "song_id") c.SongId = val;
                else if (key == "song_url") c.SongUrl = val;
                else if (key == "play_command") c.PlayCommand = val;
                else if (key == "log_to_file") c.LogToFile = (val == "1" || val.ToLower() == "true");
                else if (key == "language" || key == "lang") c.Language = val;
            }
            return c;
        }

        public void Save()
        {
            StringBuilder s = new StringBuilder();
            s.AppendLine("# " + L.T("直播人数监控") + " -> " + L.T("音乐自动播放"));
            s.AppendLine("platform=" + Platform);
            s.AppendLine("bili_room=" + BiliRoom);
            s.AppendLine("twitch_channel=" + TwitchChannel);
            s.AppendLine("douyin_room=" + DouyinRoom);
            s.AppendLine("youtube_channel=" + YoutubeChannel);
            s.AppendLine("sessdata=" + SessData);
            s.AppendLine("metric=" + Metric);
            s.AppendLine("target_online=" + TargetOnline);
            s.AppendLine("compare=" + Compare);
            s.AppendLine("tolerance=" + Tolerance);
            s.AppendLine("poll_interval_seconds=" + PollInterval);
            s.AppendLine("trigger_each_poll=" + (TriggerEachPoll ? "1" : "0"));
            s.AppendLine("player=" + Player);
            s.AppendLine("player_path=" + PlayerPath);
            s.AppendLine("song_id=" + SongId);
            s.AppendLine("song_url=" + SongUrl);
            s.AppendLine("play_command=" + PlayCommand);
            s.AppendLine("log_to_file=" + (LogToFile ? "1" : "0"));
            s.AppendLine("language=" + Language);
            File.WriteAllText(ConfigFile, s.ToString(), Encoding.UTF8);
        }
    }

    // ============================ 结果 ============================
    internal sealed class LiveResult
    {
        public bool Ok = false;
        public int Value = 0;
        public string Title = "";
        public string Detail = "";
        public string Error = "";
        public bool Live = true;
    }

    // ============================ HTTP ============================
    internal static class Http
    {
        public const string UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36";

        static Http()
        {
            try
            {
                ServicePointManager.SecurityProtocol =
                    SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
                ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };
            }
            catch { }
        }

        public static string Get(string url, string referer, string cookie)
        {
            WebClient wc = new WebClient();
            wc.Headers["User-Agent"] = UA;
            if (!string.IsNullOrEmpty(referer)) wc.Headers["Referer"] = referer;
            if (!string.IsNullOrEmpty(cookie)) wc.Headers["Cookie"] = cookie;
            return Encoding.UTF8.GetString(wc.DownloadData(url));
        }

        // 带超时的 GET，避免网络抽风时卡住轮询（WebClient 默认要等 100 秒）
        public static string GetTimed(string url, string referer, string cookie, int timeoutMs)
        {
            Uri u = new Uri(url);

            // .NET 4 没有 Happy Eyeballs：域名同时有 AAAA 记录、而 IPv6 实际不通时，
            // 它会先连 IPv6 一直等到超时（实测卡 20 秒才回落）。这里先用 IPv4 连，Host 头照旧。
            HttpWebRequest req = Build(u, referer, cookie, timeoutMs);
            IPAddress v4 = FirstV4(u.Host);
            if (v4 != null)
            {
                UriBuilder b = new UriBuilder(u);
                b.Host = v4.ToString();
                HttpWebRequest r4 = Build(b.Uri, referer, cookie, timeoutMs);
                r4.Host = u.Host;
                try { return Read(r4); }
                catch { /* IPv4 也不通就退回正常写法 */ }
            }
            return Read(req);
        }

        // 取一次页面的 Set-Cookie（抖音要靠 ttwid）
        public static string GetCookiesOf(string url, int timeoutMs)
        {
            Uri u = new Uri(url);
            CookieContainer jar = new CookieContainer();

            HttpWebRequest req = Build(u, null, null, timeoutMs);
            req.CookieContainer = jar;

            IPAddress v4 = FirstV4(u.Host);
            if (v4 != null)
            {
                UriBuilder b = new UriBuilder(u);
                b.Host = v4.ToString();
                HttpWebRequest r4 = Build(b.Uri, null, null, timeoutMs);
                r4.Host = u.Host;
                r4.CookieContainer = jar;
                try { Read(r4); }
                catch { Read(req); }
            }
            else Read(req);

            StringBuilder sb = new StringBuilder();
            foreach (Cookie c in jar.GetCookies(u))
            {
                if (sb.Length > 0) sb.Append("; ");
                sb.Append(c.Name).Append('=').Append(c.Value);
            }
            return sb.ToString();
        }

        private static IPAddress FirstV4(string host)
        {
            try
            {
                foreach (IPAddress a in Dns.GetHostAddresses(host))
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a;
            }
            catch { }
            return null;
        }

        private static HttpWebRequest Build(Uri u, string referer, string cookie, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(u);
            req.UserAgent = UA;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.AllowAutoRedirect = true;
            req.KeepAlive = false;
            req.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
            req.Headers["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.8";
            if (!string.IsNullOrEmpty(referer)) req.Referer = referer;
            if (!string.IsNullOrEmpty(cookie)) req.Headers["Cookie"] = cookie;
            return req;
        }

        private static string Read(HttpWebRequest req)
        {
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        public static string PostJson(string url, string body, string clientId)
        {
            WebClient wc = new WebClient();
            wc.Headers["User-Agent"] = UA;
            wc.Headers["Content-Type"] = "application/json";
            if (!string.IsNullOrEmpty(clientId)) wc.Headers["Client-Id"] = clientId;
            byte[] data = Encoding.UTF8.GetBytes(body);
            byte[] resp = wc.UploadData(url, "POST", data);
            return Encoding.UTF8.GetString(resp);
        }
    }

    // ============================ WBI ============================
    internal static class Wbi
    {
        private static readonly int[] Table = new int[]
        {
            46,47,18,2,53,8,23,32,15,50,10,31,58,3,45,35,
            27,43,5,49,33,9,42,19,29,28,14,39,12,38,41,13
        };

        private static string mixin = "";
        private static DateTime at = DateTime.MinValue;

        public static string Key()
        {
            if (mixin.Length > 0 && (DateTime.Now - at).TotalMinutes < 30) return mixin;
            string body = Http.Get("https://api.bilibili.com/x/web-interface/nav",
                                   "https://www.bilibili.com/", "");
            Match img = Regex.Match(body, "\"img_url\"\\s*:\\s*\"([^\"]+)\"");
            Match sub = Regex.Match(body, "\"sub_url\"\\s*:\\s*\"([^\"]+)\"");
            if (!img.Success || !sub.Success) throw new Exception(L.T("无法获取 WBI 密钥"));
            string raw = Base(img.Groups[1].Value) + Base(sub.Groups[1].Value);
            StringBuilder sb = new StringBuilder();
            foreach (int i in Table) sb.Append(raw[i]);
            mixin = sb.ToString();
            at = DateTime.Now;
            return mixin;
        }

        private static string Base(string url)
        {
            int s = url.LastIndexOf('/');
            string n = s >= 0 ? url.Substring(s + 1) : url;
            int d = n.LastIndexOf('.');
            return d > 0 ? n.Substring(0, d) : n;
        }

        public static string Sign(string[][] pairs, string key)
        {
            SortedDictionary<string, string> d = new SortedDictionary<string, string>(StringComparer.Ordinal);
            foreach (string[] p in pairs) d[p[0]] = p[1];
            long secs = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
            d["wts"] = secs.ToString();
            StringBuilder q = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in d)
            {
                if (q.Length > 0) q.Append('&');
                q.Append(kv.Key).Append('=').Append(kv.Value);
            }
            string query = q.ToString();
            return query + "&w_rid=" + Md5(query + key);
        }

        public static string Md5(string s)
        {
            using (MD5 m = MD5.Create())
            {
                byte[] h = m.ComputeHash(Encoding.UTF8.GetBytes(s));
                StringBuilder sb = new StringBuilder();
                foreach (byte b in h) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }

    // ============================ B站弹幕 WS ============================
    internal static class BiliWs
    {
        public static volatile int OnlineCount = -1;
        public static volatile bool Connected = false;
        public static volatile string LastError = "";

        private static DateTime lastUpdate = DateTime.MinValue;
        private static string currentRoom = "";
        private static volatile bool running = false;
        private static volatile bool forceReconnect = false;
        private static readonly object gate = new object();

        public static bool IsFresh(int maxAgeSeconds)
        {
            return OnlineCount >= 0 && (DateTime.Now - lastUpdate).TotalSeconds <= maxAgeSeconds;
        }

        public static void Start(string roomId)
        {
            if (roomId == null) roomId = "";
            lock (gate)
            {
                if (currentRoom != roomId)
                {
                    currentRoom = roomId;
                    forceReconnect = true;
                    OnlineCount = -1;
                }
                if (running) return;
                running = true;
            }
            Thread t = new Thread(Work);
            t.IsBackground = true;
            t.Name = "BiliWs";
            t.Start();
        }

        public static void Stop() { running = false; }

        private static void Work()
        {
            while (running)
            {
                try
                {
                    forceReconnect = false;
                    RunSession();
                }
                catch (Exception ex)
                {
                    LastError = Unwrap(ex);
                }
                Connected = false;
                if (!running) break;
                for (int i = 0; i < 300 && running && !forceReconnect; i++) Thread.Sleep(100);
            }
        }

        private static string Unwrap(Exception ex)
        {
            AggregateException ag = ex as AggregateException;
            if (ag != null && ag.InnerExceptions.Count > 0) return Unwrap(ag.InnerExceptions[0]);
            if (ex.InnerException != null) return Unwrap(ex.InnerException);
            return ex.Message;
        }

        private static void RunSession()
        {
            string room = currentRoom;
            if (room.Length == 0) { Thread.Sleep(800); return; }

            // 注意：这里不能带 SESSDATA，否则 token 绑定登录态，匿名 WS 对不上
            string q = Wbi.Sign(new string[][]
            {
                new string[] { "id", room },
                new string[] { "type", "0" }
            }, Wbi.Key());

            string body = Http.Get("https://api.live.bilibili.com/xlive/web-room/v1/index/getDanmuInfo?" + q,
                                   "https://live.bilibili.com/", "");
            Match tk = Regex.Match(body, "\"token\"\\s*:\\s*\"([^\"]+)\"");
            Match hs = Regex.Match(body, "\"host\"\\s*:\\s*\"([^\"]+)\"");
            if (!tk.Success || !hs.Success)
            {
                LastError = L.T("getDanmuInfo 失败: ") + Clip(body, 100);
                return;
            }
            string host = hs.Groups[1].Value;
            int port = 443;
            Match pm = Regex.Match(body, "\"wss_port\"\\s*:\\s*(\\d+)");
            if (pm.Success) { int pp; if (int.TryParse(pm.Groups[1].Value, out pp)) port = pp; }
            LastError = "";

            TcpClient tcp = new TcpClient();
            SslStream ssl = null;
            try
            {
                IAsyncResult ar = tcp.BeginConnect(host, port, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(15000)) throw new Exception(L.T("TCP 连接超时"));
                tcp.EndConnect(ar);
                tcp.ReceiveTimeout = 90000;

                ssl = new SslStream(tcp.GetStream(), false,
                                    new RemoteCertificateValidationCallback(delegate { return true; }));
                ssl.AuthenticateAsClient(host, null,
                                         SslProtocols.Tls12 | SslProtocols.Tls11 | SslProtocols.Tls, false);

                Handshake(ssl, host, port);

                string auth = "{\"uid\":0,\"roomid\":" + room +
                              ",\"protover\":2,\"platform\":\"web\",\"type\":2,\"key\":\"" + tk.Groups[1].Value + "\"}";
                WsSend(ssl, Pack(7, Encoding.UTF8.GetBytes(auth)));
                Connected = true;

                DateTime nextHb = DateTime.Now.AddSeconds(25);
                DateTime deadline = DateTime.Now.AddMinutes(10);

                while (running && !forceReconnect && DateTime.Now < deadline)
                {
                    if (DateTime.Now >= nextHb)
                    {
                        WsSend(ssl, Pack(2, new byte[0]));
                        nextHb = DateTime.Now.AddSeconds(25);
                    }
                    int op;
                    byte[] msg = WsRecv(ssl, out op);
                    if (op == 8) break;
                    if (msg != null && msg.Length > 0) Handle(msg);
                }
            }
            finally
            {
                Connected = false;
                try { if (ssl != null) ssl.Dispose(); } catch { }
                try { tcp.Close(); } catch { }
            }
        }

        private static void Handshake(Stream s, string host, int port)
        {
            string key = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
            string req = "GET /sub HTTP/1.1\r\nHost: " + host + ":" + port +
                         "\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: " + key +
                         "\r\nSec-WebSocket-Version: 13\r\nOrigin: https://live.bilibili.com\r\nUser-Agent: " + Http.UA +
                         "\r\n\r\n";
            byte[] rb = Encoding.ASCII.GetBytes(req);
            s.Write(rb, 0, rb.Length);
            s.Flush();

            StringBuilder head = new StringBuilder();
            byte[] one = new byte[1];
            while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
            {
                int n = s.Read(one, 0, 1);
                if (n <= 0) throw new Exception(L.T("握手期间连接被关闭"));
                head.Append((char)one[0]);
                if (head.Length > 8192) throw new Exception(L.T("握手响应过长"));
            }
            string h = head.ToString();
            int nl = h.IndexOf("\r\n");
            string first = nl > 0 ? h.Substring(0, nl) : h;
            if (first.IndexOf(" 101 ") < 0) throw new Exception(L.T("握手失败: ") + first);
        }

        private static void WsSend(Stream s, byte[] payload)
        {
            WsSendRaw(s, 0x82, payload);
        }

        private static void WsSendRaw(Stream s, int firstByte, byte[] payload)
        {
            byte[] mask = new byte[4];
            new Random().NextBytes(mask);
            int n = payload.Length;
            MemoryStream ms = new MemoryStream();
            ms.WriteByte((byte)firstByte);
            if (n < 126) ms.WriteByte((byte)(0x80 | n));
            else if (n < 65536) { ms.WriteByte((byte)(0x80 | 126)); ms.WriteByte((byte)(n >> 8)); ms.WriteByte((byte)n); }
            else { ms.WriteByte((byte)(0x80 | 127)); for (int i = 7; i >= 0; i--) ms.WriteByte((byte)(((long)n >> (8 * i)) & 0xFF)); }
            ms.Write(mask, 0, 4);
            for (int i = 0; i < n; i++) ms.WriteByte((byte)(payload[i] ^ mask[i % 4]));
            byte[] b = ms.ToArray();
            s.Write(b, 0, b.Length);
            s.Flush();
        }

        private static byte[] WsRecv(Stream s, out int opcode)
        {
            MemoryStream acc = new MemoryStream();
            opcode = -1;
            while (true)
            {
                byte[] h = ReadN(s, 2);
                int op = h[0] & 0x0F;
                bool fin = (h[0] & 0x80) != 0;
                bool masked = (h[1] & 0x80) != 0;
                long len = h[1] & 0x7F;
                if (len == 126) { byte[] e = ReadN(s, 2); len = (e[0] << 8) | e[1]; }
                else if (len == 127)
                {
                    byte[] e = ReadN(s, 8);
                    len = 0;
                    for (int i = 0; i < 8; i++) len = (len << 8) | e[i];
                }
                byte[] mask = masked ? ReadN(s, 4) : null;
                byte[] data = ReadN(s, (int)len);
                if (masked) for (int i = 0; i < data.Length; i++) data[i] = (byte)(data[i] ^ mask[i % 4]);

                if (op == 9) { WsSendRaw(s, 0x8A, data); continue; }
                if (op == 10) continue;
                if (opcode < 0) opcode = op;
                if (data.Length > 0) acc.Write(data, 0, data.Length);
                if (fin) break;
            }
            return acc.ToArray();
        }

        private static byte[] ReadN(Stream s, int n)
        {
            if (n <= 0) return new byte[0];
            byte[] b = new byte[n];
            int off = 0;
            while (off < n)
            {
                int r = s.Read(b, off, n - off);
                if (r <= 0) throw new Exception(L.T("弹幕连接已关闭"));
                off += r;
            }
            return b;
        }

        private static byte[] Pack(int op, byte[] body)
        {
            int len = 16 + body.Length;
            byte[] p = new byte[len];
            p[0] = (byte)(len >> 24); p[1] = (byte)(len >> 16); p[2] = (byte)(len >> 8); p[3] = (byte)len;
            p[4] = 0; p[5] = 16;
            p[6] = 0; p[7] = 1;
            p[8] = 0; p[9] = 0; p[10] = 0; p[11] = (byte)op;
            p[12] = 0; p[13] = 0; p[14] = 0; p[15] = 1;
            Array.Copy(body, 0, p, 16, body.Length);
            return p;
        }

        private static int ReadBE32(byte[] b, int o)
        {
            return (b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3];
        }

        private static int ReadBE16(byte[] b, int o)
        {
            return (b[o] << 8) | b[o + 1];
        }

        private static void Handle(byte[] data)
        {
            int off = 0;
            while (off + 16 <= data.Length)
            {
                int plen = ReadBE32(data, off);
                int hlen = ReadBE16(data, off + 4);
                int proto = ReadBE16(data, off + 6);
                int op = ReadBE32(data, off + 8);
                if (plen < 16 || off + plen > data.Length) break;
                int blen = plen - hlen;
                if (op == 5 && blen > 0)
                {
                    byte[] body = new byte[blen];
                    Array.Copy(data, off + hlen, body, 0, blen);
                    if (proto == 2)
                    {
                        byte[] inf = Inflate(body);
                        if (inf != null) Handle(inf);
                    }
                    else
                    {
                        Scan(Encoding.UTF8.GetString(body));
                    }
                }
                off += plen;
            }
        }

        private static void Scan(string s)
        {
            int idx = s.IndexOf("ONLINE_RANK_COUNT", StringComparison.Ordinal);
            if (idx < 0) return;
            Match m = Regex.Match(s.Substring(idx), "\"online_count\"\\s*:\\s*(\\d+)");
            if (!m.Success) return;
            int v;
            if (!int.TryParse(m.Groups[1].Value, out v) || v < 0) return;
            OnlineCount = v;
            lastUpdate = DateTime.Now;
        }

        private static byte[] Inflate(byte[] data)
        {
            try
            {
                int off = 0;
                if (data.Length > 2 && data[0] == 0x78) off = 2;
                using (MemoryStream input = new MemoryStream(data, off, data.Length - off))
                using (DeflateStream ds = new DeflateStream(input, CompressionMode.Decompress))
                using (MemoryStream outp = new MemoryStream())
                {
                    byte[] b = new byte[8192];
                    int n;
                    while ((n = ds.Read(b, 0, b.Length)) > 0) outp.Write(b, 0, n);
                    return outp.ToArray();
                }
            }
            catch { return null; }
        }

        private static string Clip(string s, int n)
        {
            if (s == null) return "";
            return s.Length <= n ? s : s.Substring(0, n);
        }
    }

    // ============================ B站 ============================
    internal static class Bili
    {
        public static string ResolveRoom(string input, out string err)
        {
            err = "";
            string s = (input == null ? "" : input.Trim());
            if (s.Length == 0) { err = L.T("B站房间号未填写"); return ""; }

            Match u = Regex.Match(s, @"live\.bilibili\.com/(?:h5/)?(\d+)");
            if (u.Success) s = u.Groups[1].Value;
            s = s.TrimStart('#');

            if (!Regex.IsMatch(s, @"^\d+$")) { err = L.T("房间号必须是数字"); return ""; }

            try
            {
                string b1 = Http.Get("https://api.live.bilibili.com/room/v1/Room/room_init?id=" + s,
                                     "https://live.bilibili.com/", "");
                if (Regex.IsMatch(b1, "\"code\"\\s*:\\s*0"))
                {
                    Match rid = Regex.Match(b1, "\"room_id\"\\s*:\\s*(\\d+)");
                    if (rid.Success) return rid.Groups[1].Value;
                }
                string b2 = Http.Get("https://api.live.bilibili.com/room/v1/Room/getRoomInfoOld?mid=" + s,
                                     "https://live.bilibili.com/", "");
                Match r2 = Regex.Match(b2, "\"roomid\"\\s*:\\s*(\\d+)");
                if (r2.Success && r2.Groups[1].Value != "0") return r2.Groups[1].Value;
            }
            catch (Exception ex)
            {
                err = L.T("解析房间号失败: ") + ex.Message;
                return s;
            }

            err = L.T("找不到对应的直播间（短号 / 真实房间号 / UP主UID）");
            return s;
        }

        public static string Cookie(Config cfg)
        {
            string s = (cfg.SessData == null ? "" : cfg.SessData.Trim());
            if (s.Length == 0) return "";
            if (s.StartsWith("SESSDATA=", StringComparison.OrdinalIgnoreCase)) s = s.Substring(9).Trim();
            return "SESSDATA=" + s;
        }

        public static LiveResult Fetch(Config cfg, string room)
        {
            LiveResult r = new LiveResult();
            string body;
            try
            {
                body = Http.Get("https://api.live.bilibili.com/room/v1/Room/get_info?room_id=" +
                                Uri.EscapeDataString(room), "https://live.bilibili.com/", "");
            }
            catch (Exception ex)
            {
                r.Error = L.T("请求失败: ") + ex.Message;
                return r;
            }

            Match code = Regex.Match(body, "\"code\"\\s*:\\s*(-?\\d+)");
            if (code.Success)
            {
                int cv;
                if (int.TryParse(code.Groups[1].Value, out cv) && cv != 0)
                {
                    if (cv == 1 || cv == 60004) r.Error = L.T("房间不存在（room_id=") + room + "）";
                    else if (cv == -352 || cv == -412) r.Error = L.T("被B站风控限制，请调大轮询间隔");
                    else r.Error = L.T("B站接口返回 code=") + cv;
                    return r;
                }
            }

            Match t = Regex.Match(body, "\"title\"\\s*:\\s*\"(.*?)\"");
            if (t.Success) r.Title = t.Groups[1].Value;

            Match ls = Regex.Match(body, "\"live_status\"\\s*:\\s*(\\d+)");
            if (ls.Success)
            {
                int v;
                r.Live = int.TryParse(ls.Groups[1].Value, out v) && v == 1;
            }

            Match on = Regex.Match(body, "\"online\"\\s*:\\s*(\\d+)");
            if (!on.Success) { r.Error = L.T("响应中没有 online 字段"); return r; }

            int pop;
            if (!int.TryParse(on.Groups[1].Value, out pop)) { r.Error = L.T("online 解析失败"); return r; }

            r.Value = pop;
            r.Detail = L.T("人气=") + pop;
            r.Ok = true;

            // 弹幕通道给真实在线人数
            if (cfg.Metric == "ws" || cfg.Metric == "auto")
            {
                BiliWs.Start(room);
                if (BiliWs.IsFresh(300))
                {
                    r.Value = BiliWs.OnlineCount;
                    r.Detail = L.T("真实在线=") + r.Value + L.T("（人气 ") + pop + "）";
                }
                else if (cfg.Metric == "ws")
                {
                    r.Ok = false;
                    r.Error = L.T("弹幕通道还没收到在线人数")
                              + (BiliWs.LastError.Length > 0 ? "（" + BiliWs.LastError + "）" : "")
                              + L.T("；请确认已开播");
                }
            }
            return r;
        }
    }

    // ============================ Twitch ============================
    internal static class Twitch
    {
        private const string ClientId = "kimne78kx3ncx6brgo4mv6wki5h1ko";

        public static string ResolveChannel(string input, out string err)
        {
            err = "";
            string s = (input == null ? "" : input.Trim());
            if (s.Length == 0) { err = L.T("Twitch 频道名未填写"); return ""; }
            Match m = Regex.Match(s, @"twitch\.tv/([A-Za-z0-9_]+)");
            if (m.Success) s = m.Groups[1].Value;
            if (!Regex.IsMatch(s, @"^[A-Za-z0-9_]{1,64}$")) { err = L.T("频道名只能是字母数字下划线"); return ""; }
            return s.ToLowerInvariant();
        }

        public static LiveResult Fetch(Config cfg, string channel)
        {
            LiveResult r = new LiveResult();
            string body = "{\"query\":\"query{user(login:\\\"" + channel +
                          "\\\"){login displayName stream{id viewersCount type}}}\"}";
            string resp;
            try
            {
                resp = Http.PostJson("https://gql.twitch.tv/gql", body, ClientId);
            }
            catch (Exception ex)
            {
                r.Error = L.T("请求失败: ") + ex.Message;
                return r;
            }

            if (resp.IndexOf("\"errors\"", StringComparison.Ordinal) >= 0)
            {
                r.Error = L.T("Twitch 接口报错: ") + Clip(resp, 140);
                return r;
            }

            Match nm = Regex.Match(resp, "\"displayName\"\\s*:\\s*\"([^\"]*)\"");
            if (nm.Success) r.Title = nm.Groups[1].Value;

            if (Regex.IsMatch(resp, "\"stream\"\\s*:\\s*null"))
            {
                r.Ok = true;
                r.Live = false;
                r.Value = 0;
                r.Detail = L.T("未开播");
                return r;
            }

            Match vc = Regex.Match(resp, "\"viewersCount\"\\s*:\\s*(\\d+)");
            if (!vc.Success) { r.Error = L.T("响应中没有 viewersCount"); return r; }
            int v;
            if (!int.TryParse(vc.Groups[1].Value, out v)) { r.Error = L.T("viewersCount 解析失败"); return r; }

            r.Value = v;
            r.Detail = L.T("观看人数=") + v;
            r.Ok = true;
            r.Live = true;
            return r;
        }

        private static string Clip(string s, int n)
        {
            return s.Length <= n ? s : s.Substring(0, n);
        }
    }

    // ============================ JSON 小工具 ============================
    internal static class Json
    {
        public static string Unescape(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('\\') < 0) return s == null ? "" : s;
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
                    if (n == '/') { sb.Append('/'); i++; continue; }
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

        // L.T("1.2万") / "3.5w" / "1,234" -> 数字
        public static int ParseCount(string s)
        {
            if (string.IsNullOrEmpty(s)) return -1;
            string t = s.Trim().Replace(",", "").Replace(" ", "");
            if (t.Length == 0) return -1;
            double mul = 1;
            if (t.EndsWith(L.T("万")) || t.EndsWith("w") || t.EndsWith("W")) { mul = 10000; t = t.Substring(0, t.Length - 1); }
            else if (t.EndsWith(L.T("亿"))) { mul = 100000000; t = t.Substring(0, t.Length - 1); }
            else if (t.EndsWith("k") || t.EndsWith("K")) { mul = 1000; t = t.Substring(0, t.Length - 1); }
            double v;
            if (!double.TryParse(t, System.Globalization.NumberStyles.Float,
                                 System.Globalization.CultureInfo.InvariantCulture, out v)) return -1;
            return (int)Math.Round(v * mul);
        }
    }

    // ============================ 平台名称 ============================
    internal static class Platforms
    {
        public static string Label(string p)
        {
            if (p == "twitch") return "Twitch";
            if (p == "douyin") return L.T("抖音");
            if (p == "youtube") return "YouTube";
            return L.T("B站");
        }
    }

    // ============================ 抖音 ============================
    internal static class Douyin
    {
        private static string cookie = "";
        private static DateTime cookieAt = DateTime.MinValue;

        public static string ResolveRoom(string input, out string err)
        {
            err = "";
            string s = (input == null ? "" : input.Trim());
            if (s.Length == 0) { err = L.T("抖音直播间号未填写"); return ""; }

            Match m = Regex.Match(s, @"live\.douyin\.com/(\d{5,})");
            if (m.Success) return m.Groups[1].Value;

            m = Regex.Match(s, @"^\s*(\d{5,})\s*$");
            if (m.Success) return m.Groups[1].Value;

            err = L.T("抖音直播间号应为 live.douyin.com/ 后面那串数字，或直接填数字");
            return "";
        }

        // 抖音要求带 ttwid cookie，先访问一次首页拿
        private static string Cookie()
        {
            if (cookie.Length > 0 && (DateTime.Now - cookieAt).TotalMinutes < 20) return cookie;

            Exception last = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    cookie = Http.GetCookiesOf("https://live.douyin.com/", 25000);
                    cookieAt = DateTime.Now;
                    return cookie;
                }
                catch (Exception ex) { last = ex; }
            }
            throw last;
        }

        public static LiveResult Fetch(Config cfg, string rid)
        {
            LiveResult r = new LiveResult();
            string ck;
            try { ck = Cookie(); }
            catch (Exception ex) { r.Error = L.T("访问抖音失败: ") + ex.Message; return r; }

            string q = "aid=6383&app_name=douyin_web&live_id=1&device_platform=web&language=zh-CN"
                     + "&enter_from=web_live&cookie_enabled=true&screen_width=1920&screen_height=1080"
                     + "&browser_language=zh-CN&browser_platform=Win32&browser_name=Chrome"
                     + "&browser_version=120.0.0.0&web_rid=" + rid;

            string body = null;
            string lastErr = "";
            for (int attempt = 0; attempt < 2 && body == null; attempt++)
            {
                try
                {
                    body = Http.GetTimed("https://live.douyin.com/webcast/room/web/enter/?" + q,
                                         "https://live.douyin.com/" + rid, ck, 20000);
                }
                catch (Exception ex) { lastErr = ex.Message; }
            }
            if (body == null) { r.Error = L.T("请求失败: ") + lastErr; return r; }

            int st = body.IndexOf("\"data\":{\"data\":[", StringComparison.Ordinal);
            if (st < 0)
            {
                r.Error = L.T("抖音没有返回房间数据（可能要过验证或房间号不对）: ") + Clip(body, 100);
                return r;
            }

            // 只截第一间房，避免被推荐列表里的数字干扰
            int en = body.IndexOf("\"enter_room_id\"", st);
            string room = (en > st) ? body.Substring(st, en - st) : body.Substring(st);

            Match tm = Regex.Match(room, "\"title\"\\s*:\\s*\"([^\"]*)\"");
            if (tm.Success) r.Title = Json.Unescape(tm.Groups[1].Value);

            Match sm = Regex.Match(room, "\"status\"\\s*:\\s*(\\d+)");
            int status = 0;
            if (sm.Success) int.TryParse(sm.Groups[1].Value, out status);

            if (status != 2)
            {
                r.Ok = true;
                r.Live = false;
                r.Value = 0;
                r.Detail = L.T("未开播");
                return r;
            }

            int val = -1;
            Match dm = Regex.Match(room, "\"display_value\"\\s*:\\s*(\\d+)");
            if (dm.Success) int.TryParse(dm.Groups[1].Value, out val);
            if (val < 0)
            {
                Match um = Regex.Match(room, "\"user_count_str\"\\s*:\\s*\"([^\"]*)\"");
                if (um.Success) val = Json.ParseCount(um.Groups[1].Value);
            }
            if (val < 0) { r.Error = L.T("响应里没有在线人数字段"); return r; }

            r.Value = val;
            r.Detail = L.T("在线观众=") + val;
            r.Ok = true;
            r.Live = true;
            return r;
        }

        private static string Clip(string s, int n)
        {
            if (s == null) return "";
            return s.Length <= n ? s : s.Substring(0, n);
        }
    }

    // ============================ YouTube ============================
    internal static class YouTube
    {
        public static string Resolve(string input, out string err)
        {
            err = "";
            string s = (input == null ? "" : input.Trim());
            if (s.Length == 0) { err = L.T("YouTube 链接 / 频道未填写"); return ""; }

            if (s.StartsWith("@")) return "https://www.youtube.com/" + s + "/live";

            if (s.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                if (s.IndexOf("youtube.com", StringComparison.OrdinalIgnoreCase) < 0
                    && s.IndexOf("youtu.be", StringComparison.OrdinalIgnoreCase) < 0)
                { err = L.T("不是 YouTube 链接"); return ""; }
                Match yb = Regex.Match(s, @"youtu\.be/([A-Za-z0-9_-]{11})");
                if (yb.Success) return "https://www.youtube.com/watch?v=" + yb.Groups[1].Value;
                return s;
            }

            if (Regex.IsMatch(s, @"^[A-Za-z0-9_-]{11}$"))
                return "https://www.youtube.com/watch?v=" + s;

            if (Regex.IsMatch(s, @"^UC[A-Za-z0-9_-]{22}$"))
                return "https://www.youtube.com/channel/" + s + "/live";

            err = L.T("看不懂这个输入：填视频链接、11 位视频 ID、@频道名 或 UC 开头的频道 ID");
            return "";
        }

        public static LiveResult Fetch(Config cfg, string url)
        {
            LiveResult r = new LiveResult();
            string body = null;
            string lastErr = "";
            for (int attempt = 0; attempt < 2 && body == null; attempt++)
            {
                try
                {
                    // 没有这两个 cookie 的话，欧盟 IP 会跳到同意页，拿不到数据
                    body = Http.GetTimed(url, "https://www.youtube.com/",
                                         "SOCS=CAI; CONSENT=YES+cb.20210328-17-p0.en+FX+917", 20000);
                }
                catch (Exception ex) { lastErr = ex.Message; }
            }
            if (body == null) { r.Error = L.T("请求失败: ") + lastErr; return r; }

            if (body.IndexOf("consent.youtube.com", StringComparison.Ordinal) >= 0)
            {
                r.Error = L.T("被 YouTube 的 Cookie 同意页拦住，请在浏览器里接受一次后再试");
                return r;
            }

            Match vd = Regex.Match(body, "\"videoDetails\"\\s*:\\s*\\{[^}]*?\"title\"\\s*:\\s*\"([^\"]*)\"");
            if (vd.Success) r.Title = Json.Unescape(vd.Groups[1].Value);

            Match live = Regex.Match(body, "\"isLive\"\\s*:\\s*(true|false)");
            bool isLive = live.Success && live.Groups[1].Value == "true";

            Match cv = Regex.Match(body, "\"originalViewCount\"\\s*:\\s*\"(\\d+)\"");
            if (!cv.Success)
            {
                // 老版本页面用 runs/simpleText
                Match alt = Regex.Match(body,
                    "\"videoViewCountRenderer\"\\s*:\\s*\\{\\s*\"viewCount\"\\s*:\\s*\\{[\\s\\S]{0,400}?\"text\"\\s*:\\s*\"([\\d,]+)\"");
                if (alt.Success) cv = alt;
            }

            if (!isLive || !cv.Success)
            {
                r.Ok = true;
                r.Live = false;
                r.Value = 0;
                r.Detail = L.T("未开播");
                if (r.Title.Length == 0) r.Title = "";
                return r;
            }

            int val;
            if (!int.TryParse(cv.Groups[1].Value.Replace(",", ""), out val))
            {
                r.Error = L.T("人数解析失败: ") + cv.Groups[1].Value;
                return r;
            }

            r.Value = val;
            r.Detail = L.T("正在观看=") + val;
            r.Ok = true;
            r.Live = true;
            return r;
        }
    }

    // ============================ 播放器 ============================
    internal static class Players
    {
        public static string Label(string p)
        {
            if (p == "kugou") return L.T("酷狗音乐");
            if (p == "qq") return L.T("QQ音乐");
            if (p == "spotify") return "Spotify";
            if (p == "ytmusic") return "YouTube Music";
            if (p == "command") return L.T("自定义命令");
            return L.T("网易云音乐");
        }

        public static string Find(string player)
        {
            List<string> cands = new List<string>();
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string la = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string ap = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            if (player == "kugou")
            {
                cands.Add(Path.Combine(pf86, "KuGou", "KGMusic", "KuGou.exe"));
                cands.Add(Path.Combine(pf, "KuGou", "KGMusic", "KuGou.exe"));
                cands.Add(Path.Combine(pf86, "KuGou", "KuGou.exe"));
                cands.Add(Path.Combine(la, "KuGou", "KuGou.exe"));
            }
            else if (player == "qq")
            {
                cands.Add(Path.Combine(pf86, "Tencent", "QQMusic", "QQMusic.exe"));
                cands.Add(Path.Combine(pf, "Tencent", "QQMusic", "QQMusic.exe"));
                cands.Add(Path.Combine(pf86, "QQMusic", "QQMusic.exe"));
            }
            else if (player == "netease")
            {
                cands.Add(Path.Combine(pf86, "Netease", "CloudMusic", "cloudmusic.exe"));
                cands.Add(Path.Combine(pf, "Netease", "CloudMusic", "cloudmusic.exe"));
                cands.Add(Path.Combine(la, "Netease", "CloudMusic", "cloudmusic.exe"));
                cands.Add(Path.Combine(ap, "Netease", "CloudMusic", "cloudmusic.exe"));
            }
            else if (player == "spotify")
            {
                cands.Add(Path.Combine(ap, "Spotify", "Spotify.exe"));
                cands.Add(Path.Combine(la, "Microsoft", "WindowsApps", "Spotify.exe"));
                cands.Add(Path.Combine(la, "Spotify", "Spotify.exe"));
                cands.Add(Path.Combine(pf, "WindowsApps", "Spotify.exe"));
            }

            foreach (string p in cands) { try { if (File.Exists(p)) return p; } catch { } }

            // 注册表兜底
            try
            {
                string[] roots = new string[] {
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths",
                    @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\App Paths"
                };
                string exe = player == "kugou" ? "KuGou.exe"
                       : (player == "qq" ? "QQMusic.exe"
                       : (player == "spotify" ? "Spotify.exe" : "cloudmusic.exe"));
                foreach (string root in roots)
                {
                    object o = Registry.GetValue(root + "\\" + exe, "", null);
                    string s = o as string;
                    if (!string.IsNullOrEmpty(s) && File.Exists(s)) return s;
                }
            }
            catch { }

            return "";
        }

        public static bool SchemeRegistered(string scheme)
        {
            try
            {
                return Registry.GetValue(@"HKEY_CLASSES_ROOT\" + scheme, "", null) != null
                    || Registry.GetValue(@"HKEY_CURRENT_USER\SOFTWARE\Classes\" + scheme, "", null) != null;
            }
            catch { return false; }
        }

        public static bool Play(Config cfg, out string msg)
        {
            List<string> problems = new List<string>();
            msg = "";

            // 1) 自定义命令优先
            if (cfg.Player == "command" || (!string.IsNullOrEmpty(cfg.PlayCommand) && cfg.Player == "command"))
            {
                if (string.IsNullOrEmpty(cfg.PlayCommand)) { msg = L.T("play_command 为空"); return false; }
                return RunCommand(cfg.PlayCommand, cfg, out msg);
            }

            string exe = !string.IsNullOrEmpty(cfg.PlayerPath) ? cfg.PlayerPath : Find(cfg.Player);
            string songId = (cfg.SongId == null ? "" : cfg.SongId.Trim());
            string songUrl = (cfg.SongUrl == null ? "" : cfg.SongUrl.Trim());

            // 2) 有自定义命令且填了占位符，直接执行
            if (!string.IsNullOrEmpty(cfg.PlayCommand) && cfg.PlayCommand.IndexOf('{') >= 0)
            {
                return RunCommand(cfg.PlayCommand, cfg, out msg);
            }

            // 3) YouTube Music：没有官方桌面客户端
            if (cfg.Player == "ytmusic")
            {
                string u = songUrl;
                if (u.Length == 0 && songId.Length > 0)
                    u = "https://music.youtube.com/watch?v=" + Uri.EscapeDataString(songId);
                if (u.Length == 0) { msg = L.T("YouTube Music 需要填歌曲 ID（视频 ID）或链接"); return false; }

                // 填了程序路径（比如第三方 YouTube Music 客户端、或指定浏览器），就拉它并带链接
                if (cfg.PlayerPath != null && cfg.PlayerPath.Trim().Length > 0 && File.Exists(cfg.PlayerPath.Trim()))
                {
                    try
                    {
                        ProcessStartInfo ypsi = new ProcessStartInfo(cfg.PlayerPath.Trim());
                        ypsi.UseShellExecute = false;
                        ypsi.Arguments = "\"" + u.Replace("\"", "\\\"") + "\"";
                        Process.Start(ypsi);
                        msg = L.T("已用 ") + Path.GetFileName(cfg.PlayerPath.Trim()) + L.T(" 打开: ") + u;
                        return true;
                    }
                    catch (Exception ex) { msg = L.T("启动 ") + cfg.PlayerPath + L.T(" 失败: ") + ex.Message; return false; }
                }

                // 否则用默认浏览器
                try
                {
                    Process.Start(new ProcessStartInfo(u) { UseShellExecute = true });
                    msg = L.T("已在浏览器打开: ") + u;
                    return true;
                }
                catch (Exception ex) { msg = L.T("打开失败: ") + ex.Message; return false; }
            }

            // 4) 协议点播
            string[] schemes = new string[0];
            if (cfg.Player == "netease") schemes = new string[] { "cloudmusic", "orpheus" };
            else if (cfg.Player == "kugou") schemes = new string[] { "kugou" };
            else if (cfg.Player == "qq") schemes = new string[] { "qqmusic", "tencentmusic" };
            else if (cfg.Player == "spotify") schemes = new string[] { "spotify" };

            foreach (string sc in schemes)
            {
                if (!SchemeRegistered(sc)) { problems.Add(L.T("协议 ") + sc + L.T(" 未注册")); continue; }
                string target = "";
                if (sc == "spotify")
                {
                    // 支持直接粘 open.spotify.com 链接
                    Match sp = Regex.Match(songUrl, @"open\.spotify\.com/(?:intl-[a-z-]+/)?(track|album|playlist|artist|episode)/([A-Za-z0-9]+)");
                    if (sp.Success) target = "spotify:" + sp.Groups[1].Value + ":" + sp.Groups[2].Value;
                    else if (songUrl.StartsWith("spotify:", StringComparison.OrdinalIgnoreCase)) target = songUrl;
                    else if (songId.Length > 0) target = "spotify:track:" + Uri.EscapeDataString(songId);
                }
                else
                {
                    if (songId.Length > 0) target = sc + "://song/" + Uri.EscapeDataString(songId);
                    else if (songUrl.Length > 0) target = songUrl;
                }
                if (target.Length == 0) { problems.Add(L.T("歌曲 ID/链接都没填")); break; }

                try
                {
                    Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
                    msg = L.T("已用协议打开: ") + target;
                    return true;
                }
                catch (Exception ex) { problems.Add(sc + L.T(" 打开失败: ") + ex.Message); }
            }

            // 5) 直接拉起客户端
            if (exe.Length > 0 && File.Exists(exe))
            {
                List<string> args = new List<string>();
                if (songUrl.Length > 0) args.Add(songUrl);
                else if (songId.Length > 0) args.Add(songId);
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(exe);
                    psi.UseShellExecute = false;
                    StringBuilder ab = new StringBuilder();
                    foreach (string a in args)
                    {
                        if (ab.Length > 0) ab.Append(' ');
                        ab.Append('"').Append(a.Replace("\"", "\\\"")).Append('"');
                    }
                    psi.Arguments = ab.ToString();
                    Process.Start(psi);
                    msg = L.T("已启动 ") + Path.GetFileName(exe) + (args.Count > 0 ? L.T("，参数 ") + args[0] : "");
                    return true;
                }
                catch (Exception ex) { problems.Add(L.T("启动 ") + exe + L.T(" 失败: ") + ex.Message); }
            }
            else
            {
                problems.Add(L.T("未找到 ") + Label(cfg.Player) + " " + L.T("请填写播放器路径"));
            }

            msg = string.Join("; ", problems.ToArray());
            return false;
        }

        private static bool RunCommand(string cmd, Config cfg, out string msg)
        {
            string exe = !string.IsNullOrEmpty(cfg.PlayerPath) ? cfg.PlayerPath : Find(cfg.Player);
            string c = cmd.Replace("{song_id}", cfg.SongId == null ? "" : cfg.SongId)
                          .Replace("{song_url}", cfg.SongUrl == null ? "" : cfg.SongUrl)
                          .Replace("{exe}", exe)
                          .Replace("{player}", Label(cfg.Player));

            // 只有真正带 shell 语义时才走 cmd.exe；简单命令直接启动，
            // 减少「启动命令行」这类启发式特征
            char[] shellChars = new char[] { '|', '>', '<', '&', '^', '%' };
            if (c.IndexOfAny(shellChars) < 0)
            {
                string prog = c.Trim();
                string rest = "";
                if (prog.Length > 0 && prog[0] == '"')
                {
                    int q = prog.IndexOf('"', 1);
                    if (q > 0) { rest = prog.Substring(q + 1).Trim(); prog = prog.Substring(1, q - 1); }
                }
                else
                {
                    int sp = prog.IndexOf(' ');
                    if (sp > 0) { rest = prog.Substring(sp + 1).Trim(); prog = prog.Substring(0, sp); }
                }
                try
                {
                    ProcessStartInfo direct = new ProcessStartInfo(prog);
                    direct.Arguments = rest;
                    direct.UseShellExecute = false;
                    direct.CreateNoWindow = true;
                    Process.Start(direct);
                    msg = L.T("已执行: ") + c;
                    return true;
                }
                catch { }
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe");
                psi.Arguments = "/c " + c;
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
                msg = L.T("已执行命令: ") + c;
                return true;
            }
            catch (Exception ex)
            {
                msg = L.T("执行命令失败: ") + ex.Message;
                return false;
            }
        }
    }


}
