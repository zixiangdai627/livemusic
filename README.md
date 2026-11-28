# 直播人数监控 → 音乐自动播放

监控 B站 / Twitch 直播间的**真实在线人数**，达到设定条件时自动用网易云 / 酷狗 / QQ音乐播放指定歌曲。

单文件 exe，双击就是图形界面，不依赖 Python / 运行时安装包（用系统自带的 .NET Framework 4.x）。

---

## 安装

双击 `LiveMusic-Setup.exe`，选安装目录和选项，点「开始安装」。

![安装程序](setup.png)

| 项目 | 说明 |
| --- | --- |
| 默认位置 | `%LocalAppData%\Programs\LiveMusic` —— **不需要管理员权限**，不弹 UAC |
| 桌面快捷方式 | 可勾选 |
| 开机自动启动 | 可勾选；启动后直接开始监控并最小化到任务栏 |
| 安装后运行 | 可勾选；安装完成点「完成并运行」时，**先关掉安装程序再启动主程序** |
| 卸载 | 设置 → 应用 → 「直播人数监控」→ 卸载；或运行安装目录里的 `uninstall.exe` |

安装会做这些事：释放 `LiveMusic.exe`、写入默认 `config.ini`（**已存在则不覆盖**，升级不会丢配置）、
生成 `uninstall.exe`、创建快捷方式、写 `HKCU` 卸载项。
卸载会结束正在运行的程序，删掉快捷方式、注册表和整个安装目录（目录由临时副本在进程退出后清理）。

**静默安装 / 卸载**（无人值守或脚本用）：

```powershell
LiveMusic-Setup.exe --silent                        # 默认目录，建桌面快捷方式
LiveMusic-Setup.exe --silent --dir "D:\Apps\LiveMusic" --no-desktop --startup
LiveMusic-Setup.exe --silent --uninstall
```

静默模式的进度写在 `%TEMP%\lmsetup.log`。

> 安装程序和你手动解压 exe 一样是未签名的，360 可能照样报毒 —— 处理办法见下面「360 / 杀毒软件报毒」一节。
> 如果不想要安装程序，直接把 `LiveMusic.exe` 拷到任意目录运行也可以，它是纯绿色单文件。

---

## 界面

深色主题，自绘控件（无 WinForms 默认边框）：

- 圆角卡片分组，顶部自绘标题栏（可拖动，右上角最小化 / 关闭）
- 分段切换 B站 / Twitch，切换时自动记住各自上次填的房间号 / 频道
- 圆角输入框，聚焦时边框变靛蓝色
- 自绘下拉（`auto / ws / online`、播放器、比较方式）
- 开关式选项，扁平主次按钮
- 右侧「实时状态」大号数字，命中时变绿；下方滚动日志

![界面](gui.png)

---

## 两个平台的取数方式

| 平台 | 字段 | 说明 |
| --- | --- | --- |
| B站 | `ONLINE_RANK_COUNT.online_count` | 弹幕 WebSocket 下发，**真实在线人数** |
| B站 | `room/v1/Room/get_info.online` | **人气值**，不是人数，约 125 倍关系 |
| Twitch | `viewersCount` | GraphQL，**真实同时观看人数** |

B站默认 `metric=auto`：弹幕通道有值就用真实人数，取不到退回人气值（日志里标明来源）。

Twitch 用网页端公开的 Client-ID 查 `gql.twitch.tv/gql`，不需要自己申请应用。

实测数据：

```
B站    数值 18 / 阈值 20   [真实在线=18（人气 8880）]
Twitch 数值 65521 / 阈值 200000  [观看人数=65521] | 加藤純一うん〇ちゃん
```

---

## 播放器

| 值 | 播放器 | 点播方式 |
| --- | --- | --- |
| `netease` / 网易云音乐 | 网易云 | `cloudmusic://` / `orpheus://` 协议 |
| `kugou` / 酷狗音乐 | 酷狗 | `kugou://` 协议 |
| `qq` / QQ音乐 | QQ音乐 | `qqmusic://` 协议 |
| `command` / 自定义命令 | 自定义 | 执行 `play_command` |

程序会自动在常见安装目录和注册表 `App Paths` 里找 exe。找不到时点输入框右边的「…」手动指定，或改用「自定义命令」。

`play_command` 支持占位符：`{song_id}` `{song_url}` `{exe}` `{player}`。

> 协议点播需要客户端已登录、且注册了对应 scheme。
> 日志会写「协议 xxx 未注册」，这时用「程序路径」+「自定义命令」更稳。

---

## 触发逻辑

| compare | 命中条件 |
| --- | --- |
| `lte`（默认） | `人数 <= 阈值 + 容差` |
| `eq` | `|人数 - 阈值| <= 容差` |
| `gte` | `人数 >= 阈值 - 容差` |

- 只在**状态发生变化**时触发一次；打开「每次命中都重播」则每次命中都重播。
- **未开播时一律不触发**（否则人数为 0 会被判成「人少了」，一关播就开始放歌）。实测已验证：`数值 0 / 阈值 1` → `未开播，跳过`。
- 轮询间隔最小 5 秒。B站别设太小，容易触发风控（`-352`）。

典型用法：`lte` + 阈值 `1` + 容差 `0` —— 房间里只剩 1 人时播放。

---

## 配置文件

界面里点「保存设置」会写回同目录的 `config.ini`；也可以直接编辑后重开。

```ini
platform=bili              # bili / twitch
bili_room=26976035         # 房间号 / 短号 / UP主UID / 直播间链接
twitch_channel=            # 频道名 / 链接
sessdata=                  # B站登录态（可选，目前取 token 时故意不用）
metric=auto                # auto / ws / online
target_online=1
compare=lte                # lte / eq / gte
tolerance=0
poll_interval_seconds=30
trigger_each_poll=0
player=netease             # netease / kugou / qq / command
player_path=
song_id=3442281398
song_url=
play_command=
log_to_file=1
```

程序**不会**在启动时改配置，只有点「保存设置」或开始监控时才写入。

---

## 命令行自检

```powershell
LiveMusic.exe --once      # 查一次并按需要触发，结果写进 LiveMusic.log
LiveMusic.exe --demo      # 强制判定命中，用来验证播放器那一段
```

不带参数就是图形界面。

---

## 已知限制

1. **B站弹幕推送不是每秒的** —— `ONLINE_RANK_COUNT` 只在数值变化时推；长时间不变就沿用最近一次的值（5 分钟内有效）。房间刚开播或没人说话时，首次取值可能要等十几秒。
2. **B站会限流** —— 短时间内反复重连 `getDanmuInfo` 会返回 `-352`，表现为「弹幕通道还没收到在线人数」。等 3~5 分钟自愈；正常使用每轮只连一次，不会碰到。
3. **`sessdata` 对 `getInfoByRoom` 无效** —— 那个接口在这台机器上恒返回 `-352`，代码已不调用它。
4. **酷狗 / QQ音乐的点播协议未在本机验证** —— 这台机器没装这两个客户端。协议名取自常见注册值，若版本不认，用「程序路径 + 自定义命令」绕过。
5. 只支持 Windows；B站和 Twitch 同一时刻只监控一个房间。

---

## 360 / 杀毒软件报毒

**这是误报。**

这个 exe 是上面那份 C# 源码在本机用系统自带编译器直接编译出来的，没有加壳、没有混淆、没有联网下载任何东西。360 报毒的原因很明确：

1. **没有数字签名** —— 未签名程序天然拿不到信誉分；
2. **文件太"新"** —— 全网几乎没人有相同文件，云端信誉库查不到 → 走启发式判定；
3. **行为特征像** —— 会读注册表找程序路径、会启动别的进程、会建 TLS 连接收发数据。这些都是正常功能，但组合起来命中了 `HEUR/QVM` 这类统计模型。

### 已经做的处理

| 处理 | 作用 |
| --- | --- |
| 嵌入版本信息（产品名 / 版本 / 版权 / 描述） | 不再是一个"无描述的空 exe" |
| 嵌入应用清单（`asInvoker`，不请求管理员权限） | 明确不索要提权，降低风险评级 |
| 嵌入多尺寸图标（16~256） | 看起来是正常软件而不是生成物 |
| 简单命令不再经过 `cmd.exe` | 去掉"启动命令行"这一典型恶意行为特征 |
| 全程不写系统目录、不改注册表、不开机自启 | 无持久化行为 |

资源管理器 → 右键 `LiveMusic.exe` → 属性 → 详细信息，现在能看到完整的产品名和版本。

### 你这边怎么处理（按顺序）

1. **加白名单（最省事）**
   360 → 木马查杀 → 右上角「信任区」→ 添加目录 `live-music-all` → 确定。
   或者弹窗报毒时点「添加信任 / 恢复并信任」。

2. **提交误报（让 360 云端入库）**
   - 360 误报反馈：<https://open.360.cn/report.html>
   - 上传 `LiveMusic.exe`，说明写「自行编译的 C# 直播监控工具，未加壳未混淆，源码可提供」。
   - 一般几个小时到两天内会解除；解除后其他机器也不报了。

3. **自己签名（需要证书，一劳永逸）**
   有代码签名证书（`.pfx`）的话：

   ```powershell
   signtool sign /f cert.pfx /p 密码 /fd sha256 /tr http://timestamp.digicert.com /td sha256 LiveMusic.exe
   ```

   `signtool` 来自 Windows SDK。**自签名证书基本没用** —— 360 会把自签名直接标成不可信，效果不如不签。只有正规 CA（最好是 EV 代码签名）签发的证书才有用。

### 校验文件没被改过

```
LiveMusic.exe       SHA256 = 97E01E96977E0309A3A71A33D419C2B3474F7D43EBB3AD386E384136457EF4DB
LiveMusic-Setup.exe SHA256 = 15A4ACB94C1745CD2FD1138FA7E35B63D2E5B873F468BFD1EE91B5BCC633C5C4
```

```powershell
Get-FileHash LiveMusic.exe -Algorithm SHA256
```

你随时可以按下面的「源码与编译」重新编一份，和这个哈希对比 —— 只要源码一样、编译器一样，产物就一致，能反证它不是被植入过的文件。

> 想更彻底地避免报毒：杀软对「源码编译」这件事本身就有偏见。如果只是自己用，加白名单是最实际的解法。

---

## 源码与编译

C# 5.0 语法（不支持 `?.`、字符串插值、`out var`），用系统自带编译器直接编，无需 VS / MSBuild。

| 文件 | 内容 |
| --- | --- |
| `LiveMusic.cs` | 配置、HTTP、WBI 签名、弹幕 WebSocket、B站 / Twitch 取数、播放器 |
| `Theme.cs` | 深色主题与自绘控件（卡片、按钮、输入框、下拉、开关、分段选择） |
| `ModernUI.cs` | 主窗口、入口 |
| `Setup.cs` | 安装 / 卸载逻辑与界面 |
| `AssemblyInfo.cs` / `AssemblyInfoSetup.cs` | 版本信息 |
| `app.manifest` / `app.ico` | 应用清单 / 图标 |

**编译主程序**（产物约 76 KB）：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -target:winexe `
  -out:LiveMusic.exe -win32icon:app.ico -win32manifest:app.manifest `
  -r:System.dll -r:System.Core.dll `
  -r:System.Windows.Forms.dll -r:System.Drawing.dll `
  AssemblyInfo.cs Theme.cs LiveMusic.cs ModernUI.cs
```

**编译安装程序**（把主程序当资源嵌进去，产物约 126 KB）：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -target:winexe `
  -out:LiveMusic-Setup.exe -win32icon:app.ico -win32manifest:app.manifest `
  -resource:LiveMusic.exe,payload.exe `
  -r:System.dll -r:System.Core.dll `
  -r:System.Windows.Forms.dll -r:System.Drawing.dll `
  AssemblyInfoSetup.cs Theme.cs Setup.cs
```

安装程序必须在主程序**编译之后**编，否则打包进去的是旧版本。

开发用隐藏参数：

- 主程序：`--layout`（控件越界/重叠自检 → `layout.txt`）、`--shot`（离屏渲染 → `shot.png`）、`--tray`（启动即监控并最小化）
- 安装程序：`--layout`（安装/卸载两套界面自检 → `setup_layout.txt`）、`--silent`、`--uninstall`、`--cleanup`