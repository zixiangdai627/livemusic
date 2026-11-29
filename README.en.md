# Live Viewer Monitor → Auto Music

[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · **English** · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · [Italiano](README.it.md)

Watches the viewer count of your stream and, when it hits the condition you set, plays a chosen song
through the music app already installed on your PC.
Supports Bilibili, Twitch, Douyin and YouTube; players: NetEase Cloud Music, Kugou, QQ Music, Spotify, YouTube Music.

Version **v1.2.0** · Windows only · No admin rights needed · Nothing to install except .NET (already on Windows)

---

## What it does

- Polls the **real live viewer count** (not the popularity score) at a fixed interval
- Plays your song when the count matches the condition; does nothing otherwise
- Conditions: "play when almost empty" (≤), "play once it takes off" (≥), "play only at exactly N" (=)
- Switch platform, song or threshold on the UI, then hit **Save settings**
- 7 UI languages, switchable from the title bar without restarting

---

## Installation

1. Download `LiveMusic-Setup.exe`
2. Double-click it. The window shows where it will install and what it will do
3. Tick what you want:
   - **Desktop shortcut**
   - **Start with Windows**
   - **Run after installation**
4. Click **Start installation**, then **Finish**

Default location is `%LOCALAPPDATA%\Programs\LiveMusic` — your own user folder, which is why no admin
rights are required. Use **Browse** to pick another folder.

![Installer](setup.png)

**You can skip the installer.** Copy `LiveMusic.exe` anywhere and double-click it.
Settings are written next to the exe, so copying the whole folder moves everything with it.

---

## Quick start in five minutes

1. **Pick the platform** — four buttons at the top
2. **Enter the room** — type the ID or paste the full link (see the table below)
3. **Pick the player** — the dropdown on the right, whichever app you have installed
4. **Enter the song** — the track ID (on NetEase that is the number after `id=` in the song page URL)
5. **Set the condition** — threshold `1`, comparison `≤` means "play when at most 1 viewer is present"

Then click **Start monitoring**. The log writes one line per round:

```
Value 0 / threshold 1 (lte ±0)  [real viewers=0 (popularity 0)]  | 法兰西第一深情
Offline — skipped.
```

When the condition matches it logs "condition met, starting playback" followed by whatever the player returned.

Closing the window does not quit — it minimises to the tray and keeps monitoring.
To really quit, right-click the tray icon and choose **Exit**.

---

## The window

![Main window](gui.png)

| Area | Purpose |
| --- | --- |
| Title bar | Drag the window; language dropdown, minimise and close on the right |
| Platform switch | Bilibili / Twitch / Douyin / YouTube — each remembers its own last input |
| Metric | `auto`, `ws` (danmaku channel) or `online` (popularity); only meaningful for Bilibili |
| Room / channel | Room ID or link; the label follows the selected platform |
| Player / song | Choose the player, enter the track ID or URL |
| Trigger | Threshold, comparison, tolerance, poll interval, replay on every hit |
| Live status | Big number on the right, turns green on a hit; scrolling log underneath |
| Bottom | Save settings / Start monitoring / Check for updates |

---

## Supported platforms and what to enter

| Platform | Enter | Examples |
| --- | --- | --- |
| **Bilibili** | Room ID, short ID, uploader UID, or the full link | `26976035`, `live.bilibili.com/26976035` |
| **Twitch** | Channel name or channel link | `kato_junichi0817`, `twitch.tv/kato_junichi0817` |
| **Douyin** | The digits after `live.douyin.com/`, or the full link | `149955462062` |
| **YouTube** | Video link, 11-character video ID, `@handle`, or channel ID starting with `UC` | `@LofiGirl` |

**About the numbers**

| Platform | Which number it reads |
| --- | --- |
| Bilibili | **Real concurrent viewers** from the danmaku channel; falls back to the **popularity score** (stated in the log) |
| Twitch | **Concurrent viewers** |
| Douyin | **Live viewers** as shown on the web page |
| YouTube | **Watching now**, taken from the live page |

The figure at the top-left of a Bilibili room is the **popularity score**, often 100× the real viewer count.
They will never match — that is expected. With the default `auto`, the real count wins and the popularity
score appears only in brackets: `(popularity 1234)`.

---

## Players

| Player | Must be installed | How playback is triggered |
| --- | --- | --- |
| NetEase Cloud Music | Yes | `cloudmusic://` protocol, plays the track |
| Kugou | Yes | `kugou://` protocol |
| QQ Music | Yes | `qqmusic://` protocol |
| Spotify | Yes | converted to `spotify:track:<ID>` and opened |
| YouTube Music | No (browser) | opens `music.youtube.com/watch?v=<ID>` |
| Custom command | Up to you | your own command line |

**Finding the track ID**

- NetEase: song page URL `.../song?id=3442281398` → enter `3442281398`
- Spotify: share link `open.spotify.com/track/4uLU6hMCjMI...` → enter `4uLU6hMCjMI`
- YouTube Music: video URL `watch?v=xxxx` → enter `xxxx`

**If your player ignores the protocol**

First make sure the app is really installed and opens normally. If it still fails, bypass it:

1. Choose **Custom command** as the player
2. Set **Program path** to the player's exe
3. Write the arguments in **Custom command**, using these placeholders:

| Placeholder | Replaced with |
| --- | --- |
| `{song_id}` | the track ID you entered |
| `{song_url}` | the track URL you entered |
| `{exe}` | the program path |
| `{player}` | the current player name |

Example: `{exe} /play "{song_url}"`

---

## Trigger rules

| Setting | Meaning |
| --- | --- |
| **Threshold** | the number the viewer count is compared against |
| **Comparison** | `≤` fires when the count is at most the threshold (quiet room); `=` fires on an exact match; `≥` fires once the threshold is reached |
| **Tolerance** | how many viewers of slack. `0` = exact, `2` = within 2 |
| **Poll interval** | seconds between polls, default 30, minimum 5 |
| **Replay on every hit** | off: fires once and stops; on: replays on every matching poll |

Common setups:

- **Play when the room is quiet**: threshold `1`, comparison `≤` → fires at 0–1 viewers
- **Play once it grows**: threshold `100`, comparison `≥`
- **Play only when exactly one person is there**: threshold `1`, comparison `=`, tolerance `0`
- **Keep looping**: tick "replay on every hit"

> Note: `≤` means "fires when the room is quiet". If you want "fires when busy", use `≥`.

---

## Language

Pick it from the dropdown in the title bar. It takes effect immediately — no restart, and your inputs
and monitoring state are kept.

Available: 简体中文, 繁體中文, English, Français, Deutsch, Español, Italiano.

If you never picked one, it follows the system language: Chinese systems choose Simplified or Traditional
by region, other systems get their own language, anything unmatched falls back to English.
Your choice is remembered, even if you later change the Windows language.

The installer has the same dropdown in its title bar.

---

## Automatic updates

Five seconds after start it checks for a new version. **Only a real new version triggers a dialog** —
no internet or a blocked connection stays silent.

The bottom of the main window has **Check for updates · current v1.2.0** for a manual check.

![Update available](update_en.png)

**Download and install** → download → verify → run the installer automatically → this app exits →
the new version starts by itself. A progress window shows every step:

![Update progress](update_progress_en.png)

**Updating never touches your settings**: room, song, threshold, language, shortcuts and autostart all survive.
If the published package is not actually newer, the app refuses to install it and opens the release page —
**you are never downgraded**.

---

## Configuration file

**Save settings** writes `config.ini` next to the exe. You can also edit it in Notepad and restart the app.

```ini
platform=bili              # bili / twitch / douyin / youtube
bili_room=26976035         # room ID / short ID / uploader UID / live link
twitch_channel=            # channel name / link
douyin_room=               # digits after live.douyin.com / full link
youtube_channel=           # video link / 11-char ID / @handle / UC channel ID
sessdata=                  # Bilibili session cookie, optional, rarely needed
metric=auto                # auto / ws / online, Bilibili only
target_online=1            # threshold
compare=lte                # lte(≤) / eq(=) / gte(≥)
tolerance=0                # tolerance
poll_interval_seconds=30   # poll interval in seconds, minimum 5
trigger_each_poll=0        # 1 = replay on every hit
player=netease             # netease / kugou / qq / spotify / ytmusic / command
player_path=               # only needed for a custom command
song_id=3442281398
song_url=
play_command=
log_to_file=1              # 1 = write LiveMusic.log
language=zh-Hans           # zh-Hans / zh-Hant / en / fr / de / es / it
```

The app never rewrites the config on startup — only when you save, start monitoring, or switch language.

---

## Troubleshooting

**Antivirus flags it**
False positive. It is a single exe compiled on the fly with the built-in compiler, it reads the registry to
find players, and it talks to the network — that combination is what gets flagged.
Fix: whitelist it (the practical answer), or rebuild it from the sources in [BUILDING.md](BUILDING.md)（中文）
and compare hashes. Do not bother with a self-signed certificate — antivirus products distrust those even more.

**It keeps saying "offline"**
First confirm the stream is really live. Then check that the right platform button is selected and the room
ID is correct. Douyin and YouTube need a direct connection (YouTube may need a proxy depending on your network).

**Bilibili shows a very different number from the web page**
Expected. The page shows the popularity score; the app uses the real viewer count. Choose `online` as the
metric if you want the popularity score instead.

**"The danmaku channel hasn't reported viewers yet"**
Bilibili rate limiting. Reconnecting too often returns `-352`; it clears up in 3–5 minutes.
Normal use connects once every 30 seconds and never hits it.

**The condition matches but there is no sound**
The player is not installed, or its protocol is not registered. Use **Program path** and **Custom command**
as described above.

**The tray icon disappeared**
The app is still running — check the hidden-icons area of the taskbar. To quit, right-click the tray icon
and choose **Exit**.

**How do I turn off start with Windows**
Untick it during installation, or delete the "直播人数监控" shortcut from
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`.

**Can it monitor several rooms at once**
No. One room at a time — change the value and click Start monitoring again.

---

## Uninstalling

Two ways, same result:

- Windows **Settings → Apps → Installed apps** → "直播人数监控" → Uninstall
- Or run `uninstall.exe` in the install folder

It removes the program, shortcuts, the autostart entry and the registry key. `config.ini` is deleted too,
so copy it out first if you want to keep it.

---

## Privacy

- Only public endpoints are contacted: the live pages of Bilibili / Twitch / Douyin / YouTube, plus GitHub for updates
- **Nothing is uploaded** — no analytics, no account, no telemetry
- Bilibili works without logging in; `sessdata` is an optional escape hatch you normally leave empty
- The log stays local in `LiveMusic.log` and can be deleted at any time

---

## Version and verification

Current version **v1.2.0**. Verify your download with the hashes listed in [BUILDING.md](BUILDING.md)（中文）:

```powershell
Get-FileHash LiveMusic-Setup.exe -Algorithm SHA256
```

**Disclaimer**: it relies on the public web endpoints of each platform, so a platform redesign can break it;
a new release will follow. Personal use only — respect each platform's terms of service.