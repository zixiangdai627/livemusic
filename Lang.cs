using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LiveMusic
{
    // ============================ 多语言 ============================
    //
    // 设计：拿简体中文原文当 key。查不到就用中文原文兜底，永远不会显示空白或 key 名。
    // 表格式： 中文原文|繁體|English|Français|Deutsch|Español|Italiano
    //
    internal static class L
    {
        public const string Hans = "zh-Hans";
        public const string Hant = "zh-Hant";

        public static readonly string[] Codes =
            new string[] { "zh-Hans", "zh-Hant", "en", "fr", "de", "es", "it" };

        private static readonly string[] Names =
            new string[] { "简体中文", "繁體中文", "English", "Français", "Deutsch", "Español", "Italiano" };

        public static string Code = Hans;

        private static Dictionary<string, Dictionary<string, string>> sheets;

        public static bool IsCjk
        {
            get { return Code == Hans || Code == Hant; }
        }

        // 拉丁语系用 Segoe UI，中日韩用雅黑 / 正黑
        public static string FontFamily
        {
            get
            {
                if (Code == Hant) return "Microsoft JhengHei UI";
                if (Code == Hans) return "Microsoft YaHei UI";
                return "Segoe UI";
            }
        }

        public static string Name(string code)
        {
            for (int i = 0; i < Codes.Length; i++) if (Codes[i] == code) return Names[i];
            return Names[0];
        }

        public static int Index(string code)
        {
            for (int i = 0; i < Codes.Length; i++) if (Codes[i] == code) return i;
            return 0;
        }

        public static void Set(string code)
        {
            Code = Normalize(code);
        }

        // 命令行强制指定（--shot de / --layout de 之类）
        public static string Forced = null;

        // 启动时统一初始化：命令行 > 配置 > 系统
        public static void Init(string fromConfig)
        {
            if (!string.IsNullOrEmpty(Forced)) { Set(Forced); return; }
            Set(string.IsNullOrEmpty(fromConfig) ? Detect() : fromConfig);
        }

        public static string Normalize(string code)
        {
            if (string.IsNullOrEmpty(code)) return Detect();
            string c = code.Trim().ToLowerInvariant();
            if (c == "zh" || c == "zh-cn" || c == "zh-hans" || c == "chs" || c == "cn") return Hans;
            if (c == "zh-tw" || c == "zh-hk" || c == "zh-mo" || c == "zh-hant" || c == "cht") return Hant;
            for (int i = 0; i < Codes.Length; i++) if (Codes[i] == c) return Codes[i];
            return Detect();
        }

        public static string Detect()
        {
            try
            {
                CultureInfo ci = CultureInfo.CurrentUICulture;
                string two = ci.TwoLetterISOLanguageName.ToLowerInvariant();
                if (two == "zh")
                {
                    string n = ci.Name.ToLowerInvariant();
                    if (n.IndexOf("tw") >= 0 || n.IndexOf("hk") >= 0 || n.IndexOf("mo") >= 0
                        || n.IndexOf("hant") >= 0) return Hant;
                    return Hans;
                }
                if (two == "fr" || two == "de" || two == "es" || two == "it") return two;
                if (two == "en") return "en";
            }
            catch { }
            return "en";
        }

        private static void Ensure()
        {
            if (sheets != null) return;

            Dictionary<string, Dictionary<string, string>> m = new Dictionary<string, Dictionary<string, string>>();

            string[] lines = Table.Split('\n');
            foreach (string raw in lines)
            {
                string line = raw;
                if (line.Length > 0 && line[line.Length - 1] == '\r') line = line.Substring(0, line.Length - 1);
                line = line.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] c = line.Split('|');
                if (c.Length < 2) continue;

                string key = c[0].Trim();
                for (int i = 1; i < Codes.Length && i < c.Length; i++)
                {
                    string lang = Codes[i];
                    string val = c[i].Trim();
                    if (lang == "zh-Hant")
                    {
                        // 允许繁体的首列保留原样
                        if (val.Length == 0) continue;
                    }
                    Dictionary<string, string> d;
                    if (!m.TryGetValue(lang, out d)) { d = new Dictionary<string, string>(); m[lang] = d; }
                    d[key] = val;
                }
            }
            sheets = m;
        }

        public static string T(string zh)
        {
            if (string.IsNullOrEmpty(zh)) return zh;
            if (Code == Hans) return zh;
            Ensure();
            Dictionary<string, string> d;
            if (sheets.TryGetValue(Code, out d))
            {
                // 词条按「两端去空白」存，查的时候把首尾空格原样补回去
                string k = zh.Trim();
                string v;
                if (k.Length > 0 && d.TryGetValue(k, out v) && !string.IsNullOrEmpty(v))
                {
                    string pre = (zh.Length > 0 && zh[0] == ' ') ? " " : "";
                    string suf = (zh.Length > 0 && zh[zh.Length - 1] == ' ') ? " " : "";
                    return pre + v + suf;
                }
            }
            return zh;
        }

        public static string F(string zh, params object[] args)
        {
            try { return string.Format(T(zh), args); }
            catch { return T(zh); }
        }

        // ---------------------------------------------------------------
        private const string Table =
@"# 中文原文|繁體中文|English|Français|Deutsch|Español|Italiano
直播人数监控|直播人數監控|Live Viewer Monitor|Moniteur de spectateurs|Zuschauer-Monitor|Monitor de espectadores|Monitor spettatori
音乐自动播放|音樂自動播放|auto music playback|lecture auto de musique|Musik automatisch abspielen|música automática|musica automatica
就绪 · 平台 |就緒 · 平台 |Ready · Platform |Prêt · Plateforme |Bereit · Plattform |Listo · Plataforma |Pronto · Piattaforma 
 · 播放器 | · 播放器| · Player | · Lecteur | · Player | · Reproductor | · Lettore 
1.2万|1.2萬|12k|12 k|12k|12 mil|12 mil
人数达标自动播放音乐|人數達標自動播放音樂|Plays music when the count matches|Lance la musique au bon nombre|Spielt Musik bei passender Zahl|Reproduce música al alcanzar el número|Riproduce musica al raggiungere il numero
直播平台|直播平台|Platforms|Plateformes|Plattformen|Plataformas|Piattaforme
B站|B站|Bilibili|Bilibili|Bilibili|Bilibili|Bilibili
抖音|抖音|Douyin|Douyin|Douyin|Douyin|Douyin
房间号 / 频道名|房間號 / 頻道名|Room / Channel|Salon / Chaîne|Raum / Kanal|Sala / Canal|Stanza / Canale
SESSDATA（B站可选，弹幕取数不需要）|SESSDATA（B站可選，彈幕取數不需要）|SESSDATA (Bilibili, optional; not needed for danmaku)|SESSDATA (Bilibili, facultatif ; inutile pour le danmaku)|SESSDATA (Bilibili, optional; für Danmaku nicht nötig)|SESSDATA (Bilibili, opcional; no hace falta para el danmaku)|SESSDATA (Bilibili, facoltativo; non serve per i danmaku)
触发条件|觸發條件|Trigger|Déclencheur|Auslöser|Disparador|Attivazione
触发阈值|觸發閾值|Threshold|Seuil|Schwelle|Umbral|Soglia
比较|比較|Compare|Comparer|Vergleich|Comparar|Confronta
容差|容差|Tolerance|Tolérance|Toleranz|Tolerancia|Tolleranza
轮询间隔（秒）|輪詢間隔（秒）|Poll interval (s)|Intervalle (s)|Abfrage (s)|Intervalo (s)|Intervallo (s)
每次命中都重播|每次命中都重播|Replay on every hit|Rejouer à chaque fois|Bei jedem Treffer erneut|Repetir en cada coincidencia|Ripeti a ogni corrispondenza
B站取数方式|B站取數方式|Bilibili source|Source Bilibili|Bilibili-Quelle|Fuente Bilibili|Fonte Bilibili
auto = 优先真实在线人数|auto = 優先真實線上人數|auto = prefer real viewers|auto = privilégier les spectateurs réels|auto = echte Zuschauer bevorzugen|auto = preferir espectadores reales|auto = preferisci spettatori reali
播放|播放|Playback|Lecture|Wiedergabe|Reproducción|Riproduzione
播放器|播放器|Player|Lecteur|Player|Reproductor|Lettore
网易云音乐|網易雲音樂|NetEase Cloud Music|NetEase Cloud Music|NetEase Cloud Music|NetEase Cloud Music|NetEase Cloud Music
酷狗音乐|酷狗音樂|Kugou Music|Kugou Music|Kugou Music|Kugou Music|Kugou Music
QQ音乐|QQ音樂|QQ Music|QQ Music|QQ Music|QQ Music|QQ Music
自定义命令|自訂命令|Custom command|Commande personnalisée|Eigener Befehl|Comando propio|Comando personalizzato
程序路径（可留空）|程式路徑（可留空）|Program (optional)|Programme (facult.)|Programm (optional)|Programa (opcional)|Programma (facolt.)
歌曲 ID|歌曲 ID|Song ID|ID du morceau|Song-ID|ID de la canción|ID brano
歌曲链接|歌曲連結|Song URL|Lien du morceau|Song-URL|Enlace de la canción|Link del brano
自定义命令（可用 {song_id} {song_url} {exe} {player}）|自訂命令（可用 {song_id} {song_url} {exe} {player}）|Command ({song_id} {song_url} {exe})|Commande ({song_id} {song_url} {exe})|Befehl ({song_id} {song_url} {exe})|Comando ({song_id} {song_url} {exe})|Comando ({song_id} {song_url} {exe})
实时状态|即時狀態|Live status|État en direct|Live-Status|Estado en vivo|Stato in tempo reale
当前数值|目前數值|Current value|Valeur actuelle|Aktueller Wert|Valor actual|Valore attuale
未开始|未開始|Not started|Non démarré|Nicht gestartet|Sin iniciar|Non avviato
点「开始监控」后每轮数值会显示在这里。|點「開始監控」後每輪數值會顯示在這裡。|Click Start — values appear here.|Cliquez sur Démarrer — les valeurs s’affichent ici.|Auf Start klicken — Werte erscheinen hier.|Pulsa Iniciar — los valores aparecen aquí.|Premi Avvia — i valori compaiono qui.
运行日志|執行日誌|Log|Journal|Protokoll|Registro|Log
开始监控|開始監控|Start monitoring|Démarrer|Überwachung starten|Iniciar monitor|Avvia monitoraggio
停止|停止|Stop|Arrêter|Stopp|Detener|Ferma
立即检查|立即檢查|Check now|Vérifier|Jetzt prüfen|Comprobar|Verifica ora
保存设置|儲存設定|Save settings|Enregistrer|Speichern|Guardar|Salva
检查更新 · 当前 v|檢查更新 · 目前 v|Check for updates · v|Vérifier · v|Updates prüfen · v|Buscar actualizaciones · v|Aggiornamenti · v
提示：B站弹幕人数只在变化时推送，房间刚开播时首次取值可能等十几秒；同一房间不要同时开多个实例。|提示：B站彈幕人數只在變化時推送，房間剛開播時首次取值可能等十幾秒；同一房間不要同時開多個實例。|Hint: Bilibili pushes viewer counts only when they change; right after going live the first value may take ~15 s. Don’t run two instances on the same room.|Astuce : Bilibili ne pousse les spectateurs qu’en cas de changement ; juste après le début du direct, la première valeur peut prendre ~15 s. N’ouvrez pas deux instances sur le même salon.|Hinweis: Bilibili sendet Zuschauerzahlen nur bei Änderung; direkt nach Sendestart kann der erste Wert ~15 s brauchen. Nicht zwei Instanzen im selben Raum.|Aviso: Bilibili envía los espectadores solo al cambiar; justo tras iniciar el directo el primer valor puede tardar ~15 s. No uses dos instancias en la misma sala.|Nota: Bilibili invia gli spettatori solo quando cambiano; subito dopo l’inizio della diretta il primo valore può richiedere ~15 s. Non usare due istanze nella stessa stanza.
程序|程式|Program|Programme|Programm|Programa|Programma
所有文件|所有檔案|All files|Tous les fichiers|Alle Dateien|Todos los archivos|Tutti i file
语言|語言|Language|Langue|Sprache|Idioma|Lingua
频道名 / twitch.tv 链接|頻道名 / twitch.tv 連結|Channel / twitch.tv link|Chaîne / lien twitch.tv|Kanal / twitch.tv-Link|Canal / enlace twitch.tv|Canale / link twitch.tv
直播间号 / live.douyin.com 链接|直播間號 / live.douyin.com 連結|Room ID / live.douyin.com link|ID du direct / lien live.douyin.com|Raum-ID / live.douyin.com-Link|ID del directo / enlace live.douyin.com|ID diretta / link live.douyin.com
视频链接 / 11 位视频 ID / @频道|影片連結 / 11 位影片 ID / @頻道|Video URL / 11-char ID / @channel|Lien / ID 11 car. / @chaîne|Video-URL / 11-Zeichen-ID / @Kanal|Enlace / ID de 11 / @canal|Link / ID 11 caratteri / @canale
房间号 / 短号 / UID / 链接|房間號 / 短號 / UID / 連結|Room / short ID / UID / URL|Salon / ID court / UID / lien|Raum / Kurz-ID / UID / URL|Sala / ID corto / UID / enlace|Stanza / ID breve / UID / link
设置已保存。|設定已儲存。|Settings saved.|Réglages enregistrés.|Einstellungen gespeichert.|Ajustes guardados.|Impostazioni salvate.
保存失败: |儲存失敗: |Save failed: |Échec de l’enregistrement : |Speichern fehlgeschlagen: |Error al guardar: |Salvataggio non riuscito: 
监控已启动|監控已啟動|Monitoring started|Surveillance démarrée|Überwachung gestartet|Monitor iniciado|Monitoraggio avviato
开始监控 · |開始監控 · |Monitoring · |Surveillance · |Überwachung · |Monitor · |Monitoraggio · 
 · 每 | · 每| · every | · toutes les | · alle | · cada | · ogni 
 秒| 秒| s| s| s| s| s
已停止|已停止|Stopped|Arrêté|Gestoppt|Detenido|Fermato
已停止监控。|已停止監控。|Monitoring stopped.|Surveillance arrêtée.|Überwachung gestoppt.|Monitor detenido.|Monitoraggio fermato.
轮询异常: |輪詢異常: |Poll error: |Erreur de sondage : |Abfragefehler: |Error de sondeo: |Errore di polling: 
检查异常: |檢查異常: |Check error: |Erreur de vérification : |Prüffehler: |Error de comprobación: |Errore di verifica: 
查询失败: |查詢失敗: |Query failed: |Échec de la requête : |Abfrage fehlgeschlagen: |Error en la consulta: |Query non riuscita: 
频道无效|頻道無效|Invalid channel|Chaîne invalide|Ungültiger Kanal|Canal no válido|Canale non valido
直播间号无效|直播間號無效|Invalid room ID|ID du direct invalide|Ungültige Raum-ID|ID del directo no válido|ID diretta non valido
链接无效|連結無效|Invalid link|Lien invalide|Ungültiger Link|Enlace no válido|Link non valido
房间号无效|房間號無效|Invalid room|Salon invalide|Ungültiger Raum|Sala no válida|Stanza non valida
查询失败|查詢失敗|Query failed|Échec de la requête|Abfrage fehlgeschlagen|Error en la consulta|Query non riuscita
数值 |數值 |Value |Valeur |Wert |Valor |Valore 
 / 阈值 | / 閾值 | / threshold | / seuil | / Schwelle | / umbral | / soglia 
未开播，跳过|未開播，跳過|Offline — skipped|Hors ligne — ignoré|Offline — übersprungen|Sin emisión — omitido|Offline — saltato
命中条件|命中條件|Condition met|Condition remplie|Bedingung erfüllt|Condición cumplida|Condizione soddisfatta
监控中|監控中|Monitoring|Surveillance en cours|Überwache…|Monitorizando|In monitoraggio
命中条件（|命中條件（|Condition met (|Condition remplie (|Bedingung erfüllt (|Condición cumplida (|Condizione soddisfatta (
），开始播放。|），開始播放。|) — starting playback.|) — lecture lancée.|) — Wiedergabe startet.|) — iniciando reproducción.|) — avvio riproduzione.
播放触发成功: |播放觸發成功: |Playback started: |Lecture lancée : |Wiedergabe gestartet: |Reproducción iniciada: |Riproduzione avviata: 
播放触发失败: |播放觸發失敗: |Playback failed: |Échec de la lecture : |Wiedergabe fehlgeschlagen: |Error al reproducir: |Riproduzione non riuscita: 
播放失败|播放失敗|Playback failed|Échec de la lecture|Wiedergabe fehlgeschlagen|Error al reproducir|Riproduzione non riuscita
直播监控 · |直播監控 · |Live monitor · |Moniteur · |Monitor · |Monitor · |Monitor · 
正在检查更新…|正在檢查更新…|Checking for updates…|Vérification des mises à jour…|Suche nach Updates…|Buscando actualizaciones…|Ricerca aggiornamenti…
已是最新版本 v|已是最新版本 v|Up to date · v|À jour · v|Aktuell · v|Actualizado · v|Aggiornato · v
发现新版本 v|發現新版本 v|New version v|Nouvelle version v|Neue Version v|Nueva versión v|Nuova versione v
双击托盘图标，点「检查更新」即可升级。|連按兩下系統匣圖示，點「檢查更新」即可升級。|Double-click the tray icon, then click Check for updates.|Double-cliquez sur l’icône, puis Vérifier.|Tray-Symbol doppelklicken, dann Updates prüfen.|Doble clic en el icono y pulsa Buscar actualizaciones.|Doppio clic sull’icona, poi Aggiornamenti.
已启动更新程序，本程序退出|已啟動更新程式，本程式結束|Updater launched — exiting|Programme de mise à jour lancé — fermeture|Updater gestartet — wird beendet|Actualizador iniciado — cerrando|Updater avviato — chiusura
UI异常: |UI異常: |UI error: |Erreur UI : |UI-Fehler: |Error de UI: |Errore UI: 
崩溃: |崩潰: |Crash: |Plantage : |Absturz: |Fallo: |Crash: 
shot失败: |shot失敗: |shot failed: |échec capture : |Screenshot fehlgeschlagen: |fallo de captura: |capture fallita: 
shot调度失败: |shot排程失敗: |shot scheduling failed: |planification capture : |Screenshot-Planung fehlgeschlagen: |fallo al programar la captura: |pianificazione capture fallita: 
下载完成后会自动运行安装程序。|下載完成後會自動執行安裝程式。|The installer runs automatically once downloaded.|L’installateur se lance une fois téléchargé.|Nach dem Download startet das Setup automatisch.|El instalador se ejecuta al terminar la descarga.|L’installer parte al termine del download.
当前版本 v|目前版本 v|Current v|Version actuelle v|Aktuell v|Versión actual v|Versione attuale v
已是最新版本|已是最新版本|Up to date|À jour|Aktuell|Actualizado|Aggiornato
检查失败: |檢查失敗: |Check failed: |Échec de la vérification : |Prüfung fehlgeschlagen: |Error en la comprobación: |Verifica non riuscita: 
资产: |資產: |Asset: |Actif : |Asset: |Recurso: |Asset: 
地址: |位址: |URL: |URL : |URL: |URL: |URL: 
说明: |說明: |Notes: |Notes : |Hinweise: |Notas: |Note: 
下载成功 |下載成功 |Downloaded |Téléchargé |Heruntergeladen: |Descargado |Scaricato 
 字节 -> | 位元組 -> | bytes -> | octets -> | Bytes -> | bytes -> | byte -> 
包内版本 |封裝版本 |Package version |Version du paquet |Paketversion |Versión del paquete |Versione pacchetto 
 / 当前 | / 目前 | / current | / actuelle | / aktuell | / actual | / attuale 
接受，会安装|接受，會安裝|accepted — installing|acceptée — installation|akzeptiert — wird installiert|aceptada — se instalará|accettata — verrà installata
拒绝：不比当前新，可能发布时传错了安装包|拒絕：不比目前新，可能發佈時傳錯了安裝包|rejected — not newer; wrong installer likely uploaded|refusée — pas plus récente ; mauvais installateur|abgelehnt — nicht neuer; falsches Setup|rechazada — no es más nueva; instalador erróneo|rifiutata — non più recente; installer errato
下载失败: |下載失敗: |Download failed: |Échec du téléchargement : |Download fehlgeschlagen: |Error de descarga: |Download non riuscito: 
命中条件，开始播放。|命中條件，開始播放。|Condition met — starting playback.|Condition remplie — lecture lancée.|Bedingung erfüllt — Wiedergabe startet.|Condición cumplida — reproduciendo.|Condizione soddisfatta — riproduco.
未开播，跳过。|未開播，跳過。|Offline — skipped.|Hors ligne — ignoré.|Offline — übersprungen.|Sin emisión — omitido.|Offline — saltato.
安装目录必须是完整路径|安裝目錄必須是完整路徑|Install path must be absolute|Chemin d’installation complet requis|Installationspfad muss absolut sein|La ruta debe ser absoluta|Percorso di installazione assoluto
不能装到磁盘根目录|不能裝到磁碟根目錄|Cannot install to a drive root|Installation à la racine impossible|Nicht ins Laufwerksstammverzeichnis|No se puede instalar en la raíz|Impossibile installare nella radice
正在结束运行中的程序…|正在結束執行中的程式…|Closing running app…|Fermeture de l’application…|Laufende App wird beendet…|Cerrando la aplicación…|Chiusura dell’app…
正在创建目录…|正在建立目錄…|Creating folder…|Création du dossier…|Ordner wird erstellt…|Creando carpeta…|Creazione cartella…
正在释放主程序…|正在釋放主程式…|Extracting app…|Extraction de l’application…|App wird entpackt…|Extrayendo la aplicación…|Estrazione app…
安装包内部数据损坏|安裝包內部資料損壞|Installer payload is corrupt|Données de l’installateur corrompues|Setup-Daten beschädigt|Datos del instalador dañados|Dati dell’installer corrotti
正在写入默认配置…|正在寫入預設設定…|Writing default config…|Écriture de la config…|Standardkonfiguration…|Escribiendo config. por defecto…|Scrittura configurazione…
正在生成卸载程序…|正在產生卸載程式…|Creating uninstaller…|Création du désinstallateur…|Deinstaller wird erstellt…|Creando desinstalador…|Creazione disinstallatore…
无法写入卸载程序: |無法寫入卸載程式: |Cannot write uninstaller: |Impossible d’écrire le désinstallateur : |Deinstaller nicht schreibbar: |No se puede escribir el desinstalador: |Impossibile scrivere il disinstallatore: 
正在创建开始菜单快捷方式…|正在建立開始功能表捷徑…|Creating Start-menu shortcut…|Création du raccourci Menu Démarrer…|Startmenü-Verknüpfung…|Creando acceso del menú Inicio…|Creazione scorciatoia Start…
（开机启动）|（開機啟動）|(starts with Windows)|(au démarrage)|(mit Windows)|(con Windows)|(con Windows)
正在写入注册表…|正在寫入登錄檔…|Writing registry…|Écriture du registre…|Registry wird geschrieben…|Escribiendo el registro…|Scrittura registro…
正在校验…|正在校驗…|Verifying…|Vérification…|Prüfung…|Verificando…|Verifica…
主程序未能写入|主程式未能寫入|App could not be written|Application non écrite|App nicht geschrieben|No se pudo escribir la aplicación|App non scritta
安装完成|安裝完成|Installation complete|Installation terminée|Installation abgeschlossen|Instalación completada|Installazione completata
目标目录无效: |目標目錄無效: |Invalid target folder: |Dossier cible invalide : |Ungültiger Zielordner: |Carpeta destino no válida: |Cartella di destinazione non valida: 
目标目录不存在: |目標目錄不存在: |Target folder missing: |Dossier cible absent : |Zielordner fehlt: |Falta la carpeta destino: |Cartella di destinazione assente: 
正在替换主程序…|正在替換主程式…|Replacing app…|Remplacement de l’application…|App wird ersetzt…|Reemplazando la aplicación…|Sostituzione app…
正在更新卸载程序…|正在更新卸載程式…|Updating uninstaller…|Mise à jour du désinstallateur…|Deinstaller wird aktualisiert…|Actualizando desinstalador…|Aggiornamento disinstallatore…
更新完成|更新完成|Update complete|Mise à jour terminée|Update abgeschlossen|Actualización completada|Aggiornamento completato
正在删除快捷方式…|正在刪除捷徑…|Removing shortcuts…|Suppression des raccourcis…|Verknüpfungen werden entfernt…|Eliminando accesos…|Rimozione scorciatoie…
正在清理注册表…|正在清理登錄檔…|Cleaning registry…|Nettoyage du registre…|Registry wird bereinigt…|Limpiando el registro…|Pulizia registro…
正在删除安装目录…|正在刪除安裝目錄…|Removing install folder…|Suppression du dossier…|Installationsordner wird entfernt…|Eliminando la carpeta…|Rimozione cartella…
卸载完成|卸載完成|Uninstall complete|Désinstallation terminée|Deinstallation abgeschlossen|Desinstalación completada|Disinstallazione completata
卸载 |卸載 |Uninstall |Désinstaller |Deinstallieren |Desinstalar |Disinstalla 
安装 |安裝 |Install |Installer |Installieren |Instalar |Installa 
版本 |版本 |Version |Version |Version |Versión |Versione 
安装位置|安裝位置|Location|Emplacement|Speicherort|Ubicación|Percorso
安装目录|安裝目錄|Install folder|Dossier d’installation|Installationsordner|Carpeta de instalación|Cartella di installazione
浏览|瀏覽|Browse|Parcourir|Durchsuchen|Examinar|Sfoglia
装到当前用户目录，不需要管理员权限|裝到目前使用者目錄，不需要管理員權限|Installs per-user, no admin rights needed|Installation par utilisateur, sans droits admin|Pro-Benutzer, keine Adminrechte nötig|Se instala por usuario, sin permisos de admin|Installazione per utente, senza permessi admin
安装选项|安裝選項|Options|Options|Optionen|Opciones|Opzioni
创建桌面快捷方式|建立桌面捷徑|Create desktop shortcut|Raccourci sur le Bureau|Desktop-Verknüpfung erstellen|Crear acceso en el escritorio|Crea scorciatoia sul desktop
开机自动启动（启动后直接开始监控，最小化到任务栏）|開機自動啟動（啟動後直接開始監控，最小化到工作列）|Start with Windows (monitor at once, minimized to tray)|Lancer avec Windows (surveille, réduit dans la zone de notification)|Mit Windows starten (sofort überwachen, minimiert)|Iniciar con Windows (monitoriza, minimizado)|Avvia con Windows (monitora, ridotto)
安装完成后立即运行|安裝完成後立即執行|Run after install|Lancer après installation|Nach Installation starten|Ejecutar al terminar|Avvia dopo l’installazione
进度|進度|Progress|Progression|Fortschritt|Progreso|Avanzamento
准备就绪，点「开始安装」。|準備就緒，點「開始安裝」。|Ready — click Install.|Prêt — cliquez sur Installer.|Bereit — auf Installieren klicken.|Listo — pulsa Instalar.|Pronto — premi Installa.
开始安装|開始安裝|Install|Installer|Installieren|Instalar|Installa
取消|取消|Cancel|Annuler|Abbrechen|Cancelar|Annulla
确认卸载|確認卸載|Confirm uninstall|Confirmer la désinstallation|Deinstallation bestätigen|Confirmar desinstalación|Conferma disinstallazione
将从下面的目录中删除程序、快捷方式和注册表项。|將從下列目錄中刪除程式、捷徑和登錄項目。|The app, shortcuts and registry entries below will be removed.|L’application et ses raccourcis seront supprimés du dossier ci-dessous.|App, Verknüpfungen und Registry-Einträge werden entfernt.|Se eliminarán la app, los accesos y el registro.|App, scorciatoie e registro verranno rimossi.
注意：安装目录里的 config.ini 也会被删除，需要保留请先备份。|注意：安裝目錄裡的 config.ini 也會被刪除，需要保留請先備份。|Note: config.ini in that folder is deleted too — back it up first.|Attention : le config.ini du dossier sera aussi supprimé — sauvegardez-le.|Hinweis: config.ini im Ordner wird ebenfalls gelöscht — vorher sichern.|Aviso: el config.ini de esa carpeta también se borra — haz copia antes.|Nota: anche config.ini verrà eliminato — fai un backup.
准备就绪。|準備就緒。|Ready.|Prêt.|Bereit.|Listo.|Pronto.
卸载|卸載|Uninstall|Désinstaller|Deinstallieren|Desinstalar|Disinstalla
选择安装目录|選擇安裝目錄|Choose install folder|Choisir le dossier|Installationsordner wählen|Elegir carpeta|Scegli cartella
请填写安装目录。|請填寫安裝目錄。|Please enter an install folder.|Saisissez un dossier d’installation.|Bitte Installationsordner angeben.|Introduce una carpeta de instalación.|Inserisci una cartella.
正在安装…|正在安裝…|Installing…|Installation…|Installation läuft…|Instalando…|Installazione…
安装完成。|安裝完成。|Installed.|Installation terminée.|Installation abgeschlossen.|Instalación completada.|Installazione completata.
安装失败: |安裝失敗: |Install failed: |Échec de l’installation : |Installation fehlgeschlagen: |Error de instalación: |Installazione non riuscita: 
注册表里没有找到安装记录，可能已经卸载过了。|登錄檔裡沒有找到安裝記錄，可能已經卸載過了。|No install record found — probably already uninstalled.|Aucune trace d’installation — déjà désinstallé ?|Kein Installationseintrag — wohl schon deinstalliert.|No hay registro de instalación — quizá ya se desinstaló.|Nessuna traccia — forse già disinstallato.
正在卸载…|正在卸載…|Uninstalling…|Désinstallation…|Deinstallation läuft…|Desinstalando…|Disinstallazione…
卸载完成。|卸載完成。|Uninstalled.|Désinstallation terminée.|Deinstallation abgeschlossen.|Desinstalación completada.|Disinstallazione completata.
卸载失败: |卸載失敗: |Uninstall failed: |Échec de la désinstallation : |Deinstallation fehlgeschlagen: |Error de desinstalación: |Disinstallazione non riuscita: 
完成并运行|完成並執行|Finish and run|Terminer et lancer|Fertig & starten|Finalizar y ejecutar|Fine e avvia
完成|完成|Finish|Terminer|Fertig|Finalizar|Fine
关闭|關閉|Close|Fermer|Schließen|Cerrar|Chiudi
点完就闪退|點完就閃退|It closes right after|Il se ferme aussitôt|Schließt sofort|Se cierra al instante|Si chiude subito
正在更新 |正在更新 |Updating |Mise à jour |Aktualisiere |Actualizando |Aggiornamento 
正在更新到 v|正在更新到 v|Updating to v|Mise à jour vers v|Update auf v|Actualizando a v|Aggiornamento a v
准备中…|準備中…|Preparing…|Préparation…|Vorbereitung…|Preparando…|Preparazione…
更新完成，正在启动程序…|更新完成，正在啟動程式…|Update done — launching…|Mise à jour terminée — lancement…|Update fertig — starte…|Actualización lista — iniciando…|Aggiornamento ok — avvio…
更新失败: |更新失敗: |Update failed: |Échec de la mise à jour : |Update fehlgeschlagen: |Error de actualización: |Aggiornamento non riuscito: 
没有检测到已安装的 |沒有偵測到已安裝的 |No installed copy of |Aucune installation de |Keine Installation von |No se encontró instalado |Nessuna installazione di 
没有检测到已安装的 {0}。|沒有偵測到已安裝的 {0}。|No installed copy of {0}.|Aucune installation de {0} n’a été trouvée.|Keine Installation von {0} gefunden.|No se encontró ninguna instalación de {0}.|Nessuna installazione di {0} trovata. 
已重新启动程序|已重新啟動程式|The app was restarted|L’application a été relancée|App wurde neu gestartet|La aplicación se reinició|L’app è stata riavviata
仓库还没有发布 Release|儲存庫還沒有發佈 Release|The repository has no Release yet|Aucune Release dans le dépôt|Noch kein Release im Repo|El repositorio aún no tiene Release|Il repository non ha Release
GitHub 接口访问频率受限，稍后再试|GitHub 介面存取頻率受限，稍後再試|GitHub API rate limit — try later|Limite de l’API GitHub — réessayez|GitHub-API-Limit — später erneut|Límite de la API de GitHub — prueba luego|Limite API GitHub — riprova dopo
网络请求失败: |網路請求失敗: |Network request failed: |Échec de la requête réseau : |Netzwerkanfrage fehlgeschlagen: |Error de red: |Richiesta di rete non riuscita: 
响应里没有 tag_name（可能还没有发布版本）|回應裡沒有 tag_name（可能還沒有發佈版本）|No tag_name in the response (no release yet?)|Pas de tag_name (aucune version ?)|Kein tag_name (noch kein Release?)|No hay tag_name (¿sin versión?)|Nessun tag_name (nessuna versione?)
发现新版本|發現新版本|New version available|Nouvelle version disponible|Neue Version verfügbar|Nueva versión disponible|Nuova versione disponibile
来自 GitHub Releases|來自 GitHub Releases|From GitHub Releases|Depuis GitHub Releases|Von GitHub Releases|Desde GitHub Releases|Da GitHub Releases
版本 v|版本 v|Version v|Version v|Version v|Versión v|Versione v
（当前 v|（目前 v|(current v|(actuelle v|(aktuell v|(actual v|(attuale v
（该版本没有填写更新说明）|（該版本沒有填寫更新說明）|(no release notes)|(aucune note de version)|(keine Release-Notes)|(sin notas de la versión)|(nessuna nota)
下载后会自动运行安装程序完成更新。|下載後會自動執行安裝程式完成更新。|The installer runs automatically after download.|L’installateur se lance automatiquement après le téléchargement.|Das Setup startet nach dem Download automatisch.|El instalador se ejecuta tras la descarga.|L’installer parte dopo il download.
该 Release 没有提供 exe 资产，请到网页手动下载。|該 Release 沒有提供 exe 資產，請到網頁手動下載。|This Release has no exe asset — download it manually.|Cette Release n’a pas d’exe — téléchargez manuellement.|Dieses Release hat kein exe-Asset — manuell laden.|Esta Release no tiene exe — descárgalo manualmente.|Questa Release non ha exe — scarica manualmente.
下载并安装|下載並安裝|Download and install|Télécharger et installer|Herunterladen & installieren|Descargar e instalar|Scarica e installa
打开发布页|打開發佈頁|Open release page|Ouvrir la page|Release-Seite öffnen|Abrir la página|Apri la pagina
稍后|稍後|Later|Plus tard|Später|Más tarde|Dopo
正在下载 v|正在下載 v|Downloading v|Téléchargement v|Lade v|Descargando v|Download di v
更新包里是 v|更新包裡是 v|The package is v|Le paquet est en v|Das Paket ist v|El paquete es v|Il pacchetto è v
，不比当前 v|，不比目前 v|, not newer than current v|, pas plus récent que v|, nicht neuer als v|, no es más nueva que v|, non è più recente di v
 新 —— 发布时可能传错了安装包，已打开发布页。| 新 —— 發佈時可能傳錯了安裝包，已打開發佈頁。| — wrong installer likely uploaded; release page opened.| — mauvais installateur ; page ouverte.| — falsches Setup; Release-Seite geöffnet.| — instalador erróneo; página abierta.| — installer errato; pagina aperta.
无法启动安装程序: |無法啟動安裝程式: |Cannot launch installer: |Impossible de lancer l’installateur : |Setup nicht startbar: |No se puede iniciar el instalador: |Impossibile avviare l’installer: 
无法获取 WBI 密钥|無法取得 WBI 密鑰|Cannot get the WBI key|Clé WBI indisponible|WBI-Schlüssel nicht abrufbar|No se pudo obtener la clave WBI|Chiave WBI non disponibile
getDanmuInfo 失败: |getDanmuInfo 失敗: |getDanmuInfo failed: |Échec de getDanmuInfo : |getDanmuInfo fehlgeschlagen: |Fallo de getDanmuInfo: |getDanmuInfo non riuscito: 
TCP 连接超时|TCP 連線逾時|TCP connect timeout|Délai TCP dépassé|TCP-Verbindung Zeitüberschreitung|Tiempo de conexión TCP agotado|Timeout connessione TCP
握手期间连接被关闭|握手期間連線被關閉|Connection closed during handshake|Connexion fermée pendant le handshake|Verbindung beim Handshake geschlossen|Conexión cerrada durante el handshake|Connessione chiusa durante l’handshake
握手响应过长|握手回應過長|Handshake response too long|Réponse de handshake trop longue|Handshake-Antwort zu lang|Respuesta de handshake demasiado larga|Risposta handshake troppo lunga
握手失败: |握手失敗: |Handshake failed: |Échec du handshake : |Handshake fehlgeschlagen: |Fallo del handshake: |Handshake non riuscito: 
弹幕连接已关闭|彈幕連線已關閉|Danmaku connection closed|Connexion danmaku fermée|Danmaku-Verbindung geschlossen|Conexión de danmaku cerrada|Connessione danmaku chiusa
B站房间号未填写|B站房間號未填寫|Bilibili room is empty|Salon Bilibili vide|Bilibili-Raum fehlt|Falta la sala de Bilibili|Stanza Bilibili vuota
房间号必须是数字|房間號必須是數字|Room must be numeric|Le salon doit être numérique|Raum muss numerisch sein|La sala debe ser numérica|La stanza deve essere numerica
解析房间号失败: |解析房間號失敗: |Cannot resolve room: |Résolution du salon impossible : |Raum nicht auflösbar: |No se pudo resolver la sala: |Impossibile risolvere la stanza: 
找不到对应的直播间（短号 / 真实房间号 / UP主UID）|找不到對應的直播間（短號 / 真實房間號 / UP主UID）|No such room (short ID / room ID / UID)|Salon introuvable (ID court / salon / UID)|Kein solcher Raum (Kurz-ID / Raum / UID)|No existe la sala (ID corto / sala / UID)|Stanza non trovata (ID breve / stanza / UID)
请求失败: |請求失敗: |Request failed: |Échec de la requête : |Anfrage fehlgeschlagen: |Error de petición: |Richiesta non riuscita: 
房间不存在（room_id=|房間不存在（room_id=|Room does not exist (room_id=|Salon inexistant (room_id=|Raum existiert nicht (room_id=|La sala no existe (room_id=|Stanza inesistente (room_id=
被B站风控限制，请调大轮询间隔|被B站風控限制，請調大輪詢間隔|Rate-limited by Bilibili — increase the interval|Limitation Bilibili — augmentez l’intervalle|Von Bilibili gedrosselt — Intervall erhöhen|Bilibili limita — sube el intervalo|Limitato da Bilibili — aumenta l’intervallo
B站接口返回 code=|B站介面回傳 code=|Bilibili returned code=|Bilibili renvoie code=|Bilibili liefert code=|Bilibili devolvió code=|Bilibili ha restituito code=
响应中没有 online 字段|回應中沒有 online 欄位|No online field in the response|Pas de champ online|Kein online-Feld|No hay campo online|Nessun campo online
online 解析失败|online 解析失敗|Cannot parse online|Échec d’analyse de online|online nicht lesbar|No se pudo leer online|Impossibile leggere online
人气=|人氣=|Popularity=|Popularité=|Beliebtheit=|Popularidad=|Popolarità=
真实在线=|真實線上=|Real viewers=|Spectateurs réels=|Echte Zuschauer=|Espectadores reales=|Spettatori reali=
（人气 |（人氣 |(popularity |(popularité |(Beliebtheit |(popularidad |(popolarità 
弹幕通道还没收到在线人数|彈幕通道還沒收到線上人數|Danmaku channel has not sent a count yet|Le canal danmaku n’a pas encore envoyé de valeur|Danmaku-Kanal hat noch keine Zahl gesendet|El canal danmaku aún no envió cifras|Il canale danmaku non ha ancora inviato il conteggio
；请确认已开播|；請確認已開播|; make sure the stream is live|; vérifiez que le direct est en cours|; prüfe, ob der Stream läuft|; comprueba que el directo está activo|; verifica che la diretta sia attiva
Twitch 频道名未填写|Twitch 頻道名未填寫|Twitch channel is empty|Chaîne Twitch vide|Twitch-Kanal fehlt|Falta el canal de Twitch|Canale Twitch vuoto
频道名只能是字母数字下划线|頻道名只能是字母數字底線|Channel may only contain letters, digits, underscore|La chaîne ne peut contenir que lettres, chiffres, _|Kanal nur Buchstaben, Ziffern, Unterstrich|El canal solo admite letras, dígitos y _|Il canale ammette solo lettere, cifre e _
Twitch 接口报错: |Twitch 介面報錯: |Twitch API error: |Erreur API Twitch : |Twitch-API-Fehler: |Error de la API de Twitch: |Errore API Twitch: 
未开播|未開播|Offline|Hors ligne|Offline|Sin emisión|Offline
响应中没有 viewersCount|回應中沒有 viewersCount|No viewersCount in the response|Pas de viewersCount|Kein viewersCount|No hay viewersCount|Nessun viewersCount
viewersCount 解析失败|viewersCount 解析失敗|Cannot parse viewersCount|Échec d’analyse de viewersCount|viewersCount nicht lesbar|No se pudo leer viewersCount|Impossibile leggere viewersCount
观看人数=|觀看人數=|Viewers=|Spectateurs=|Zuschauer=|Espectadores=|Spettatori=
万|萬|0k|0k|0k|0k|0k
亿|億|00M|00M|00M|00M|00M
抖音直播间号未填写|抖音直播間號未填寫|Douyin room is empty|ID Douyin vide|Douyin-Raum fehlt|Falta la sala de Douyin|Stanza Douyin vuota
抖音直播间号应为 live.douyin.com/ 后面那串数字，或直接填数字|抖音直播間號應為 live.douyin.com/ 後面那串數字，或直接填數字|Use the number after live.douyin.com/, or just the digits|Utilisez le nombre après live.douyin.com/, ou les chiffres|Die Zahl nach live.douyin.com/ oder nur die Ziffern|El número tras live.douyin.com/ o solo los dígitos|Il numero dopo live.douyin.com/ o solo le cifre
访问抖音失败: |存取抖音失敗: |Cannot reach Douyin: |Douyin inaccessible : |Douyin nicht erreichbar: |No se pudo acceder a Douyin: |Douyin non raggiungibile: 
抖音没有返回房间数据（可能要过验证或房间号不对）: |抖音沒有回傳房間資料（可能要過驗證或房間號不對）: |Douyin returned no room data (verification or wrong room?): |Douyin n’a renvoyé aucune donnée (vérification ou mauvais salon ?) : |Douyin lieferte keine Raumdaten (Prüfung oder falscher Raum?): |Douyin no devolvió datos (¿verificación o sala errónea?): |Douyin non ha restituito dati (verifica o stanza errata?): 
响应里没有在线人数字段|回應裡沒有線上人數欄位|No viewer-count field in the response|Pas de champ spectateurs|Kein Zuschauerzahl-Feld|No hay campo de espectadores|Nessun campo spettatori
在线观众=|線上觀眾=|Live viewers=|Spectateurs en direct=|Live-Zuschauer=|Espectadores en directo=|Spettatori live=
YouTube 链接 / 频道未填写|YouTube 連結 / 頻道未填寫|YouTube link / channel is empty|Lien / chaîne YouTube vide|YouTube-Link / Kanal fehlt|Falta el enlace / canal de YouTube|Link / canale YouTube vuoto
不是 YouTube 链接|不是 YouTube 連結|Not a YouTube link|Ce n’est pas un lien YouTube|Kein YouTube-Link|No es un enlace de YouTube|Non è un link YouTube
看不懂这个输入：填视频链接、11 位视频 ID、@频道名 或 UC 开头的频道 ID|看不懂這個輸入：填影片連結、11 位影片 ID、@頻道名 或 UC 開頭的頻道 ID|Unrecognised input: video URL, 11-char ID, @channel or UC channel ID|Entrée non reconnue : lien, ID 11 car., @chaîne ou ID UC|Unbekannte Eingabe: Video-URL, 11-Zeichen-ID, @Kanal oder UC-ID|Entrada no reconocida: enlace, ID de 11, @canal o ID UC|Input non riconosciuto: link, ID 11 caratteri, @canale o ID UC
被 YouTube 的 Cookie 同意页拦住，请在浏览器里接受一次后再试|被 YouTube 的 Cookie 同意頁攔住，請在瀏覽器裡接受一次後再試|Blocked by YouTube’s consent page — accept it once in a browser|Bloqué par la page de consentement YouTube — acceptez-la une fois|Von YouTube-Consent blockiert — einmal im Browser akzeptieren|Bloqueado por el consentimiento de YouTube — acéptalo una vez|Bloccato dal consenso di YouTube — accettalo una volta
人数解析失败: |人數解析失敗: |Cannot parse the count: |Échec d’analyse du nombre : |Zahl nicht lesbar: |No se pudo leer la cifra: |Impossibile leggere il conteggio: 
正在观看=|正在觀看=|Watching now=|Spectateurs actuels=|Sehen gerade zu=|Viéndolo ahora=|In visione ora=
play_command 为空|play_command 為空|play_command is empty|play_command est vide|play_command ist leer|play_command está vacío|play_command è vuoto
YouTube Music 需要填歌曲 ID（视频 ID）或链接|YouTube Music 需要填歌曲 ID（影片 ID）或連結|YouTube Music needs a video ID or URL|YouTube Music requiert un ID ou un lien|YouTube Music braucht eine Video-ID oder URL|YouTube Music necesita un ID o enlace|YouTube Music richiede un ID o un link
已用 |已用 |Opened with |Ouvert avec |Geöffnet mit |Abierto con |Aperto con 
 打开: | 開啟: |: | : |: |: |: 
启动 |啟動 |Launching |Lancement |Starte |Iniciando |Avvio 
 失败: | 失敗: | failed: | a échoué : | fehlgeschlagen: | falló: | non riuscito: 
已在浏览器打开: |已在瀏覽器開啟: |Opened in the browser: |Ouvert dans le navigateur : |Im Browser geöffnet: |Abierto en el navegador: |Aperto nel browser: 
打开失败: |開啟失敗: |Cannot open: |Impossible d’ouvrir : |Öffnen fehlgeschlagen: |Error al abrir: |Apertura non riuscita: 
协议 |協定 |Protocol |Protocole |Protokoll |Protocolo |Protocollo 
 未注册| 未註冊| is not registered| n’est pas enregistré| ist nicht registriert| no está registrado| non è registrato
歌曲 ID/链接都没填|歌曲 ID/連結都沒填|Neither song ID nor URL is set|Ni ID ni lien renseigné|Weder ID noch URL gesetzt|Ni ID ni enlace indicados|Né ID né link impostati
已用协议打开: |已用協定開啟: |Opened via protocol: |Ouvert via protocole : |Über Protokoll geöffnet: |Abierto por protocolo: |Aperto tramite protocollo: 
 打开失败: | 開啟失敗: | cannot open: | impossible d’ouvrir : | Öffnen fehlgeschlagen: | no se pudo abrir: | apertura non riuscita: 
已启动 |已啟動 |Launched |Lancé |Gestartet |Iniciado |Avviato 
，参数 |，參數 |, args |, args |, Args |, args |, argomenti 
未找到 |未找到 |Not found: |Introuvable : |Nicht gefunden: |No se encontró: |Non trovato: 
请填写播放器路径|請填寫播放器路徑|— set the program path|— définissez le chemin|— Programmpfad angeben|— indica la ruta del programa|— imposta il percorso
已执行: |已執行: |Executed: |Exécuté : |Ausgeführt: |Ejecutado: |Eseguito: 
已执行命令: |已執行命令: |Command executed: |Commande exécutée : |Befehl ausgeführt: |Comando ejecutado: |Comando eseguito: 
执行命令失败: |執行命令失敗: |Command failed: |Échec de la commande : |Befehl fehlgeschlagen: |Error del comando: |Comando non riuscito: 
";
    }
}