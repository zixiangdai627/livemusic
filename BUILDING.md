# 编译 · 自检 · 发布

面向维护者。用户手册见 [README.md](README.md)。

当前版本 **v1.2.0**。

---

## 环境

C# 5.0 语法（不支持 `?.`、字符串插值、`out var`），用系统自带编译器直接编，不需要 VS / MSBuild。

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe
```

| 文件 | 内容 |
| --- | --- |
| `LiveMusic.cs` | 配置、HTTP、WBI 签名、弹幕 WebSocket、B站 / Twitch / 抖音 / YouTube 取数、播放器 |
| `Lang.cs` | 7 语言翻译表与查表逻辑 |
| `Theme.cs` | 深色主题与自绘控件（卡片、按钮、输入框、下拉、开关、分段选择） |
| `ModernUI.cs` | 主窗口、入口 |
| `Update.cs` | 检查 GitHub Release、下载、更新提示窗口 |
| `Setup.cs` | 安装 / 卸载逻辑与界面 |
| `AssemblyInfo.cs` / `AssemblyInfoSetup.cs` | 版本信息 |
| `app.manifest` / `app.ico` | 应用清单 / 图标 |

---

## 编译

**主程序**（产物约 237 KB，其中约 140 KB 是 7 语言翻译表）：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -target:winexe `
  -out:LiveMusic.exe -win32icon:app.ico -win32manifest:app.manifest `
  -r:System.dll -r:System.Core.dll `
  -r:System.Windows.Forms.dll -r:System.Drawing.dll `
  AssemblyInfo.cs Lang.cs Theme.cs LiveMusic.cs Update.cs ModernUI.cs
```

**安装程序**（把主程序当资源嵌进去，产物约 430 KB）：

```powershell
C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe -nologo -target:winexe `
  -out:LiveMusic-Setup.exe -win32icon:app.ico -win32manifest:app.manifest `
  -resource:LiveMusic.exe,payload.exe `
  -r:System.dll -r:System.Core.dll `
  -r:System.Windows.Forms.dll -r:System.Drawing.dll `
  AssemblyInfoSetup.cs Lang.cs Theme.cs Setup.cs
```

安装程序必须在主程序**编译之后**编，否则打包进去的是旧版本。

---

## 自检

改动界面或译文之后跑这几条，任何一条不为 0 就说明有控件越界、重叠或文字溢出。

```powershell
# 主界面：7 语言逐个检查布局，输出 layout_<语言>.txt（issues=0 才算过）
foreach($lg in @('zh-Hans','zh-Hant','en','fr','de','es','it')){ .\LiveMusic.exe --layout $lg }

# 安装 / 卸载 / 更新三个界面
foreach($lg in @('zh-Hans','zh-Hant','en','fr','de','es','it')){ .\LiveMusic-Setup.exe --layout --lang $lg }

# 逐语言切换界面，检查切换后控件状态与布局（langswitch.txt）
.\LiveMusic.exe --switchtest

# 渲染更新弹窗
.\LiveMusic.exe --updateshot de

# 渲染升级进度窗
.\LiveMusic-Setup.exe --progressshot --lang de

# 真取一次数（结果写 LiveMusic.log）
.\LiveMusic.exe --once
```

检查脚本会量三件事：控件是否超出父容器、同级控件是否互相重叠、**文字是否超出控件宽度**
（单行标签比宽度，多行标签按宽度折行后比高度）。

界面截图：

```powershell
.\LiveMusic.exe --shot zh-Hans    # → shot_zh-Hans.png
.\LiveMusic.exe --shot de         # → shot_de.png
```

其他隐藏参数：`--tray`（启动即监控并最小化）、`--checkupdate`（检查结果写日志，加 `--download` 连下载一起测）、`--demo`（强制判定命中，验证播放器那段）。

安装程序的静默参数：`--silent`、`--update --dir "<目录>"`、`--silent --uninstall`。

---

## 自动更新的三道保护

1. **下载后校验包内版本**：下载到的安装程序版本不比当前新（发布时传错包），直接拒绝并打开发布页，**不会降级**
2. **按「当前程序所在目录」升级**：`--dir` 传给安装程序，绿色版/拷到别处的副本也能就地更新
3. **目录和注册表不一致时只换文件**：不建快捷方式、不写注册表、不碰配置

| 升级时会不会动 | 说明 |
| --- | --- |
| `config.ini` | **不动**，房间号、歌曲、阈值、语言全部保留 |
| 安装目录 | 就是当前运行的那个目录 |
| 桌面快捷方式 | 有就保留，删了不会加回来 |
| 开机自启 | 同上，按现状保留 |
| 卸载信息 | 已安装的才更新版本号；绿色版不碰注册表 |

---

## 发新版本

1. 改大 `AssemblyInfo.cs` 和 `AssemblyInfoSetup.cs` 的版本号（`AssemblyVersion` / `AssemblyFileVersion` / `AssemblyInformationalVersion`），以及 `Installer.Version`
2. 编译主程序 → **再**编译安装程序（顺序反了会把旧 exe 打进去）
3. 刷本文件末尾的哈希（两条），并确认 `LiveMusic-Setup.exe` 的字节数变了
4. Release 的 tag 用 `v1.2.0` 这种格式，**资产必须叫 `LiveMusic-Setup.exe`**
5. 上传**刚编出来的那个**安装程序

> 判断资产对不对：安装程序「属性 → 详细信息」里的文件版本应该和 tag 一致。
> GitHub 匿名接口限 60 次/小时，正常用完全够；超了客户端会提示「访问频率受限，稍后再试」。

---

## 文件校验

```
LiveMusic.exe       SHA256 = 379051DDFFEF8DF8C3D318A52A9D30266A37CB5350871C5C9388359768555B40  (242,688)
LiveMusic-Setup.exe SHA256 = 0DE1FCCC6566BAB4A576E699F3FC16EA78AE8235ECD1571D8981FFD3EBDDF240  (441,344)
```

```powershell
Get-FileHash LiveMusic.exe -Algorithm SHA256
```

源码一样、编译器一样，产物就一致 —— 可以按上面的命令自己编一份对比，能反证文件没被植入过。

---

## 实现备忘

**B站真实人数** = 弹幕 WebSocket 的 `ONLINE_RANK_COUNT.data.online_count`；
`get_info.online` 是**人气值**（约 125 倍关系），`metric=auto` 时前者取不到才回退到它。

手写 WebSocket（`TcpClient` + `SslStream`），`protover 2` 是跳过 `0x78` 的 raw deflate。
WBI 签名用置换表前 32 位做 mixin。

Twitch 走 `https://gql.twitch.tv/gql`，`Client-Id: kimne78kx3ncx6brgo4mv6wki5h1ko`，
查询 `user(login:"x"){displayName stream{id viewersCount type}}`。

抖音先 GET `https://live.douyin.com/` 取 `ttwid` cookie（缓存 20 分钟），
再查 `webcast/room/web/enter/?...&web_rid=<rid>`；`data.data[0].status == 2` 为在播。

YouTube 抓页面（带 `SOCS=CAI; CONSENT=YES+cb.20210328-17-p0.en+FX+917` 跳过欧盟同意页），
正则取 `"originalViewCount":"(\d+)"` 与 `"isLive":true`。

.NET 4 没有 Happy Eyeballs，所以先解析 IPv4、用 IP 字面量重建 URI，再补 `req.Host`。

**多语言**：简体中文原文即词条 key，`Lang.cs` 的 `Table` 一张 7 列表格，
列序 `中文原文|繁體|English|Français|Deutsch|Español|Italiano`，一行一条。
词条两端去空白后存表，查表时把原文首尾的空格原样还原（拼接片段靠这个）。
表里不能出现 `|`（会切错列），也不能以 `#` 开头（会被当注释跳过）；
字面 `\n` 不会变成换行，所以带换行的文案不要进表。

切换语言 = 拆掉全部控件重新建（`RebuildUi()`），再 `LoadToUi()` 把输入填回去。