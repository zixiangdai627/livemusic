# Zuschauer-Monitor → Musik automatisch

[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Français](README.fr.md) · **Deutsch** · [Español](README.es.md) · [Italiano](README.it.md)

Beobachtet die Zuschauerzahl deines Livestreams und spielt, sobald die von dir gesetzte Bedingung erfüllt ist,
einen bestimmten Song über die bereits installierte Musik-App ab.
Unterstützt Bilibili, Twitch, Douyin und YouTube; Player: NetEase Cloud Music, Kugou, QQ Music, Spotify, YouTube Music.

Version **v1.2.0** · nur Windows · keine Administratorrechte · außer .NET (bereits vorhanden) nichts zu installieren

---

## Was es tut

- Fragt in festem Takt die **echte Zuschauerzahl** ab (nicht den Beliebtheitswert)
- Spielt deinen Song ab, wenn die Bedingung passt – sonst passiert nichts
- Bedingungen: „abspielen, wenn kaum jemand da ist“ (≤), „abspielen, wenn es losgeht“ (≥),
  „nur bei genau N abspielen“ (=)
- Plattform, Song und Schwelle werden in der Oberfläche eingestellt, dann **Einstellungen speichern**
- 7 Oberflächensprachen, umschaltbar in der Titelleiste ohne Neustart

---

## Installation

1. `LiveMusic-Setup.exe` herunterladen
2. Doppelklick. Das Fenster zeigt, wohin installiert wird und was passiert
3. Nach Bedarf anhaken:
   - **Desktop-Verknüpfung**
   - **Mit Windows starten**
   - **Nach der Installation starten**
4. **Installation starten**, danach **Fertig stellen**

Standardziel ist `%LOCALAPPDATA%\Programs\LiveMusic` – dein Benutzerordner, deshalb sind keine
Administratorrechte nötig. Über **Durchsuchen** wählst du einen anderen Ordner.

![Setup](setup.png)

**Ohne Installation geht es auch.** `LiveMusic.exe` irgendwohin kopieren und doppelklicken.
Die Einstellungen liegen neben der exe – den ganzen Ordner kopieren heißt also alles mitnehmen.

---

## In fünf Minuten startklar

1. **Plattform wählen** – vier Schaltflächen oben
2. **Raum eintragen** – ID eingeben oder den ganzen Link einfügen (siehe Tabelle unten)
3. **Player wählen** – Dropdown rechts, den du installiert hast
4. **Song eintragen** – die Track-ID (bei NetEase die Zahl nach `id=` in der Song-URL)
5. **Bedingung setzen** – Schwelle `1`, Vergleich `≤` heißt „abspielen, sobald höchstens 1 Zuschauer da ist“

Dann **Überwachung starten**. Das Protokoll schreibt pro Runde eine Zeile:

```
Wert 0 / Schwelle 1 (lte ±0)  [echte Zuschauer=0 (Beliebtheit 0)]  | 法兰西第一深情
Offline — übersprungen.
```

Passt die Bedingung, steht dort „Bedingung erfüllt, Wiedergabe startet“ und darunter die Antwort des Players.

Das Fenster zu schließen beendet nichts – die App wandert in den Infobereich und überwacht weiter.
Wirklich beenden: Rechtsklick auf das Symbol → **Beenden**.

---

## Das Fenster

![Hauptfenster](gui.png)

| Bereich | Zweck |
| --- | --- |
| Titelleiste | Fenster ziehen; rechts Sprache, Minimieren, Schließen |
| Plattform | Bilibili / Twitch / Douyin / YouTube – jede merkt sich ihre letzte Eingabe |
| Datenquelle | `auto`, `ws` (Danmaku-Kanal) oder `online` (Beliebtheit); nur für Bilibili relevant |
| Raum / Kanal | ID oder Link; die Beschriftung folgt der Plattform |
| Player / Song | Player wählen, Track-ID oder URL eintragen |
| Auslöser | Schwelle, Vergleich, Toleranz, Abfrageintervall, bei jedem Treffer erneut abspielen |
| Live-Status | Große Zahl rechts, bei Treffer grün; darunter das laufende Protokoll |
| Unten | Einstellungen speichern / Überwachung starten / Nach Updates suchen |

---

## Unterstützte Plattformen und Eingaben

| Plattform | Eingabe | Beispiele |
| --- | --- | --- |
| **Bilibili** | Raum-ID, Kurz-ID, UID des Uploaders oder der ganze Link | `26976035`, `live.bilibili.com/26976035` |
| **Twitch** | Kanalname oder Kanallink | `kato_junichi0817`, `twitch.tv/kato_junichi0817` |
| **Douyin** | Die Ziffern nach `live.douyin.com/` oder der ganze Link | `149955462062` |
| **YouTube** | Videolink, 11-stellige Video-ID, `@Name` oder Kanal-ID mit `UC` am Anfang | `@LofiGirl` |

**Zu den Zahlen**

| Plattform | Welche Zahl gelesen wird |
| --- | --- |
| Bilibili | **Echte gleichzeitige Zuschauer** aus dem Danmaku-Kanal; sonst Rückfall auf den **Beliebtheitswert** (im Protokoll vermerkt) |
| Twitch | **Gleichzeitige Zuschauer** |
| Douyin | **Live-Zuschauer** laut Webseite |
| YouTube | **Sehen gerade zu**, aus der Livestream-Seite |

Die Zahl oben links in einem Bilibili-Raum ist der **Beliebtheitswert**, oft über 100-mal so hoch wie die
echte Zuschauerzahl. Dass beide nicht übereinstimmen, ist normal. Mit dem Standard `auto` zählt die echte
Zahl, der Beliebtheitswert steht nur in Klammern: `(Beliebtheit 1234)`.

---

## Player

| Player | Muss installiert sein | Auslösung |
| --- | --- | --- |
| NetEase Cloud Music | Ja | Protokoll `cloudmusic://`, spielt den Track |
| Kugou | Ja | Protokoll `kugou://` |
| QQ Music | Ja | Protokoll `qqmusic://` |
| Spotify | Ja | wird zu `spotify:track:<ID>` umgebaut und geöffnet |
| YouTube Music | Nein (Browser) | öffnet `music.youtube.com/watch?v=<ID>` |
| Eigenes Kommando | Deine Sache | deine eigene Kommandozeile |

**Track-ID finden**

- NetEase: Song-URL `.../song?id=3442281398` → `3442281398` eintragen
- Spotify: Freigabelink `open.spotify.com/track/4uLU6hMCjMI...` → `4uLU6hMCjMI` eintragen
- YouTube Music: URL `watch?v=xxxx` → `xxxx` eintragen

**Wenn dein Player das Protokoll ignoriert**

Prüfe zuerst, ob die App wirklich installiert ist und normal startet. Sonst umgehe sie:

1. Als Player **Eigenes Kommando** wählen
2. **Programmpfad** auf die exe des Players setzen
3. In **Eigenes Kommando** die Argumente schreiben, mit diesen Platzhaltern:

| Platzhalter | Wird ersetzt durch |
| --- | --- |
| `{song_id}` | die eingetragene Track-ID |
| `{song_url}` | die eingetragene Track-URL |
| `{exe}` | den Programmpfad |
| `{player}` | den Namen des aktuellen Players |

Beispiel: `{exe} /play "{song_url}"`

---

## Auslöse-Regeln

| Einstellung | Bedeutung |
| --- | --- |
| **Schwelle** | die Zahl, mit der die Zuschauerzahl verglichen wird |
| **Vergleich** | `≤` löst aus, solange die Zahl die Schwelle nicht übersteigt (leerer Raum); `=` nur bei Gleichheit; `≥` sobald die Schwelle erreicht ist |
| **Toleranz** | wie viele Zuschauer Spielraum. `0` = exakt, `2` = bis 2 daneben |
| **Abfrageintervall** | Sekunden zwischen zwei Abfragen, Standard 30, Minimum 5 |
| **Bei jedem Treffer erneut abspielen** | aus: löst einmal aus und hört auf; an: spielt bei jeder passenden Runde erneut |

Häufige Konfigurationen:

- **Abspielen, wenn kaum jemand da ist**: Schwelle `1`, Vergleich `≤` → bei 0–1 Zuschauern
- **Abspielen, wenn es losgeht**: Schwelle `100`, Vergleich `≥`
- **Nur bei genau einer Person**: Schwelle `1`, Vergleich `=`, Toleranz `0`
- **Durchlaufen lassen**: „Bei jedem Treffer erneut abspielen“ anhaken

> Achtung: `≤` löst aus, wenn **wenige** Zuschauer da sind. Für „wenn viele da sind“ nimm `≥`.

---

## Sprache

In der Titelleiste im Dropdown wählen. Wirkt sofort, kein Neustart – Eingaben und Überwachungszustand
bleiben erhalten.

Verfügbar: 简体中文, 繁體中文, English, Français, Deutsch, Español, Italiano.

Ohne eigene Wahl folgt die App der Systemsprache: chinesische Systeme wählen je nach Region Kurz- oder
Langzeichen, andere Systeme ihre eigene Sprache, sonst Englisch.
Deine Wahl wird gemerkt, auch wenn du später die Windows-Sprache änderst.

Der Installer hat dasselbe Dropdown in seiner Titelleiste.

---

## Automatische Updates

Fünf Sekunden nach dem Start sucht die App nach einer neuen Version.
**Nur eine echte neue Version öffnet einen Dialog** – kein Netz oder blockierte Verbindung bleibt still.

Unten im Hauptfenster steht **Nach Updates suchen · aktuell v1.2.0** für eine manuelle Prüfung.

![Update verfügbar](update_de.png)

**Herunterladen und installieren** → Download → Prüfung → Installer startet automatisch → App beendet sich →
neue Version startet selbst. Ein Fortschrittsfenster zeigt jeden Schritt:

![Update-Fortschritt](update_progress_de.png)

**Das Update lässt deine Einstellungen unangetastet**: Raum, Song, Schwelle, Sprache, Verknüpfungen und
Autostart bleiben erhalten. Ist das veröffentlichte Paket nicht wirklich neuer, verweigert die App die
Installation und öffnet die Release-Seite – **ein Downgrade findet nie statt**.

---

## Konfigurationsdatei

**Einstellungen speichern** schreibt `config.ini` neben die exe. Du kannst sie auch im Editor ändern und die
App neu starten.

```ini
platform=bili              # bili / twitch / douyin / youtube
bili_room=26976035         # Raum-ID / Kurz-ID / UID / Live-Link
twitch_channel=            # Kanalname / Link
douyin_room=               # Ziffern nach live.douyin.com / ganzer Link
youtube_channel=           # Videolink / 11-stellige ID / @Name / UC-Kanal-ID
sessdata=                  # Bilibili-Session-Cookie, optional, selten nötig
metric=auto                # auto / ws / online, nur Bilibili
target_online=1            # Schwelle
compare=lte                # lte(≤) / eq(=) / gte(≥)
tolerance=0                # Toleranz
poll_interval_seconds=30   # Intervall in Sekunden, Minimum 5
trigger_each_poll=0        # 1 = bei jedem Treffer erneut abspielen
player=netease             # netease / kugou / qq / spotify / ytmusic / command
player_path=               # nur beim eigenen Kommando nötig
song_id=3442281398
song_url=
play_command=
log_to_file=1              # 1 = LiveMusic.log schreiben
language=zh-Hans           # zh-Hans / zh-Hant / en / fr / de / es / it
```

Die App schreibt die Konfiguration nie beim Start um – nur beim Speichern, beim Start der Überwachung
und beim Sprachwechsel.

---

## Probleme lösen

**Der Virenscanner schlägt an**
Fehlalarm. Es ist eine einzelne exe, gerade eben mit dem mitgelieferten Compiler gebaut, sie liest die
Registrierung, um Player zu finden, und spricht mit dem Netz – diese Kombination reicht für eine Meldung.
Abhilfe: Ausnahme eintragen (am praktischsten) oder aus den Quellen in [BUILDING.md](BUILDING.md)（中文） selbst
bauen und die Prüfsummen vergleichen. Kein selbstsigniertes Zertifikat verwenden – Scanner misstrauen
dem erst recht.

**Es steht dauerhaft „offline“**
Prüfe zuerst, ob der Stream wirklich läuft. Dann, ob die richtige Plattform gewählt und die Raum-ID korrekt ist.
Douyin und YouTube brauchen eine direkte Verbindung (YouTube je nach Netz auch einen Proxy).

**Bilibili zeigt eine ganz andere Zahl als die Webseite**
Normal. Die Seite zeigt den Beliebtheitswert, die App die echte Zuschauerzahl. Willst du den
Beliebtheitswert, stelle die Datenquelle auf `online`.

**„Der Danmaku-Kanal hat noch keine Zuschauer gemeldet“**
Rate-Limit von Bilibili. Zu häufiges Neuverbinden liefert `-352`; nach 3–5 Minuten geht es wieder.
Im Normalbetrieb wird alle 30 Sekunden verbunden, das passiert dann nicht.

**Bedingung erfüllt, aber kein Ton**
Player nicht installiert oder sein Protokoll nicht registriert. Nutze **Programmpfad** und
**Eigenes Kommando** wie oben beschrieben.

**Das Symbol im Infobereich ist weg**
Die App läuft noch – schau in den ausgeblendeten Bereich der Taskleiste.
Beenden: Rechtsklick auf das Symbol → **Beenden**.

**Wie schalte ich den Autostart ab**
Beim Installieren den Haken entfernen oder die Verknüpfung „直播人数监控“ aus
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup` löschen.

**Kann es mehrere Räume gleichzeitig überwachen**
Nein. Ein Raum zur Zeit – Wert ändern und erneut auf Überwachung starten klicken.

---

## Deinstallieren

Zwei Wege, gleiches Ergebnis:

- Windows **Einstellungen → Apps → Installierte Apps** → „直播人数监控“ → Deinstallieren
- Oder `uninstall.exe` im Installationsordner ausführen

Entfernt Programm, Verknüpfungen, Autostart-Eintrag und den Registry-Schlüssel. `config.ini` wird
mitgelöscht – vorher kopieren, wenn du sie behalten willst.

---

## Datenschutz

- Es werden nur öffentliche Endpunkte abgefragt: die Live-Seiten von Bilibili / Twitch / Douyin / YouTube
  sowie GitHub für Updates
- **Nichts wird hochgeladen** – keine Statistik, kein Konto, keine Telemetrie
- Bilibili funktioniert ohne Anmeldung; `sessdata` ist ein optionaler Notausgang, normalerweise leer
- Das Protokoll bleibt lokal in `LiveMusic.log` und kann jederzeit gelöscht werden

---

## Version und Prüfsumme

Aktuelle Version **v1.2.0**. Prüfe deinen Download mit den Werten aus [BUILDING.md](BUILDING.md)（中文）:

```powershell
Get-FileHash LiveMusic-Setup.exe -Algorithm SHA256
```

**Haftungsausschluss**: Die App nutzt die öffentlichen Web-Endpunkte der Plattformen; ein Umbau dort kann
sie unbrauchbar machen, dann folgt eine neue Version. Nur für den persönlichen Gebrauch – halte dich an die
Nutzungsbedingungen der jeweiligen Plattform.