# Monitor spettatori → Musica automatica

[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Español](README.es.md) · **Italiano**

Controlla il numero di spettatori della tua diretta e, quando la condizione che hai impostato è soddisfatta,
avvia un brano specifico nell'app musicale già installata sul PC.
Compatibile con Bilibili, Twitch, Douyin e YouTube; lettori: NetEase Cloud Music, Kugou, QQ Music, Spotify, YouTube Music.

Versione **v1.2.0** · solo Windows · nessun permesso di amministratore · niente da installare oltre a .NET (già presente)

---

## Cosa fa

- Interroga a intervalli regolari il **numero reale di spettatori** (non il punteggio di popolarità)
- Avvia il tuo brano quando la condizione è soddisfatta, altrimenti non fa nulla
- Condizioni: «riproduci con la stanza quasi vuota» (≤), «riproduci quando decolla» (≥),
  «riproduci solo con esattamente N» (=)
- Piattaforma, brano e soglia si cambiano dall'interfaccia; poi premi **Salva impostazioni**
- 7 lingue dell'interfaccia, cambiali dalla barra del titolo senza riavviare

---

## Installazione

1. Scarica `LiveMusic-Setup.exe`
2. Fai doppio clic. La finestra mostra dove verrà installato e cosa farà
3. Spunta ciò che ti serve:
   - **Collegamento sul desktop**
   - **Avvia con Windows**
   - **Esegui al termine dell'installazione**
4. Premi **Avvia installazione**, poi **Fine**

Il percorso predefinito è `%LOCALAPPDATA%\Programs\LiveMusic` — la tua cartella utente, ed è per questo
che non servono permessi di amministratore. Con **Sfoglia** scegli un'altra cartella.

![Programma di installazione](setup.png)

**Puoi anche fare a meno dell'installer.** Copia `LiveMusic.exe` dove vuoi e fai doppio clic.
Le impostazioni vengono scritte accanto all'exe, quindi copiare l'intera cartella porta via tutto.

---

## Primi passi in cinque minuti

1. **Scegli la piattaforma** — quattro pulsanti in alto
2. **Indica la stanza** — digita l'identificativo o incolla il link completo (vedi la tabella sotto)
3. **Scegli il lettore** — il menu a destra, quello che hai installato
4. **Indica il brano** — l'identificativo (su NetEase è il numero dopo `id=` nell'URL del brano)
5. **Imposta la condizione** — soglia `1` e confronto `≤` significano «riproduci quando ci sono al massimo 1 spettatore»

Poi premi **Avvia monitoraggio**. Il registro scrive una riga per ciclo:

```
Valore 0 / soglia 1 (lte ±0)  [spettatori reali=0 (popolarità 0)]  | 法兰西第一深情
Non in onda — saltato.
```

Quando la condizione è soddisfatta scrive «condizione soddisfatta, avvio riproduzione» e subito dopo
la risposta del lettore.

Chiudere la finestra non chiude l'app: si riduce nella barra delle applicazioni e continua a controllare.
Per uscire davvero: clic destro sull'icona → **Esci**.

---

## La finestra

![Finestra principale](gui.png)

| Zona | Funzione |
| --- | --- |
| Barra del titolo | Sposta la finestra; a destra lingua, riduci a icona, chiudi |
| Piattaforma | Bilibili / Twitch / Douyin / YouTube — ognuna ricorda l'ultimo valore inserito |
| Sorgente | `auto`, `ws` (canale danmaku) o `online` (popolarità); ha senso solo per Bilibili |
| Stanza / canale | Identificativo o link; l'etichetta segue la piattaforma scelta |
| Lettore / brano | Scegli il lettore, inserisci l'identificativo o l'URL del brano |
| Condizione | Soglia, confronto, tolleranza, intervallo, ripeti a ogni attivazione |
| Stato in tempo reale | Numero grande a destra, verde quando scatta; sotto il registro scorrevole |
| In basso | Salva impostazioni / Avvia monitoraggio / Cerca aggiornamenti |

---

## Piattaforme supportate e cosa inserire

| Piattaforma | Cosa inserire | Esempi |
| --- | --- | --- |
| **Bilibili** | Numero della stanza, numero breve, UID dell'autore o il link completo | `26976035`, `live.bilibili.com/26976035` |
| **Twitch** | Nome del canale o link del canale | `kato_junichi0817`, `twitch.tv/kato_junichi0817` |
| **Douyin** | Le cifre dopo `live.douyin.com/`, oppure il link completo | `149955462062` |
| **YouTube** | Link del video, ID di 11 caratteri, `@nome` o ID canale che inizia con `UC` | `@LofiGirl` |

**Sui numeri**

| Piattaforma | Quale numero viene letto |
| --- | --- |
| Bilibili | **Spettatori reali** dal canale danmaku; se manca, il **punteggio di popolarità** (indicato nel registro) |
| Twitch | **Spettatori simultanei** |
| Douyin | **Spettatori in diretta** mostrati dalla pagina web |
| YouTube | **Persone che stanno guardando**, preso dalla pagina della diretta |

La cifra in alto a sinistra in una stanza Bilibili è il **punteggio di popolarità**, spesso oltre 100 volte
il numero reale. Che non coincidano è normale. Con `auto` (predefinito) vale il numero reale e la popolarità
compare solo tra parentesi: `(popolarità 1234)`.

---

## Lettori

| Lettore | Da installare | Come parte |
| --- | --- | --- |
| NetEase Cloud Music | Sì | protocollo `cloudmusic://`, riproduce il brano |
| Kugou | Sì | protocollo `kugou://` |
| QQ Music | Sì | protocollo `qqmusic://` |
| Spotify | Sì | convertito in `spotify:track:<ID>` e aperto |
| YouTube Music | No (browser) | apre `music.youtube.com/watch?v=<ID>` |
| Comando personalizzato | Dipende da te | la tua riga di comando |

**Come trovare l'identificativo del brano**

- NetEase: URL del brano `.../song?id=3442281398` → inserisci `3442281398`
- Spotify: link di condivisione `open.spotify.com/track/4uLU6hMCjMI...` → inserisci `4uLU6hMCjMI`
- YouTube Music: URL `watch?v=xxxx` → inserisci `xxxx`

**Se il tuo lettore ignora il protocollo**

Verifica prima che l'app sia installata e si apra normalmente. Se continua a non funzionare, aggirala:

1. Scegli **Comando personalizzato** come lettore
2. Imposta **Percorso programma** sull'exe del lettore
3. Scrivi gli argomenti in **Comando personalizzato**, con questi segnaposto:

| Segnaposto | Viene sostituito da |
| --- | --- |
| `{song_id}` | l'identificativo inserito |
| `{song_url}` | l'URL inserito |
| `{exe}` | il percorso del programma |
| `{player}` | il nome del lettore corrente |

Esempio: `{exe} /play "{song_url}"`

---

## Regole di attivazione

| Impostazione | Significato |
| --- | --- |
| **Soglia** | il numero con cui viene confrontato il conteggio spettatori |
| **Confronto** | `≤` scatta finché il numero non supera la soglia (stanza vuota); `=` solo con uguaglianza esatta; `≥` appena si raggiunge la soglia |
| **Tolleranza** | quanti spettatori di margine. `0` = esatto, `2` = entro 2 |
| **Intervallo** | secondi tra un controllo e l'altro, 30 predefiniti, minimo 5 |
| **Ripeti a ogni attivazione** | spento: scatta una volta e si ferma; acceso: riproduce a ogni ciclo che soddisfa la condizione |

Configurazioni tipiche:

- **Riproduci con la stanza vuota**: soglia `1`, confronto `≤` → con 0–1 spettatori
- **Riproduci quando decolla**: soglia `100`, confronto `≥`
- **Solo con esattamente una persona**: soglia `1`, confronto `=`, tolleranza `0`
- **In loop**: spunta «Ripeti a ogni attivazione»

> Attenzione: `≤` scatta quando c'è **poca** gente. Per «quando c'è molta gente» usa `≥`.

---

## Lingua

Si sceglie dal menu nella barra del titolo. Ha effetto immediato, senza riavvio; i dati inseriti e lo stato
del monitoraggio restano.

Disponibili: 简体中文, 繁體中文, English, Français, Deutsch, Español, Italiano.

Se non scegli mai, segue la lingua di sistema: i sistemi cinesi scelgono semplificato o tradizionale in base
alla regione, gli altri ricevono la propria lingua e, se non c'è corrispondenza, l'inglese.
La tua scelta viene ricordata anche se poi cambi la lingua di Windows.

L'installer ha lo stesso menu nella sua barra del titolo.

---

## Aggiornamenti automatici

Cinque secondi dopo l'avvio cerca una nuova versione.
**Solo una versione davvero nuova apre una finestra** — senza rete o con connessione bloccata resta silenzioso.

In fondo alla finestra principale c'è **Cerca aggiornamenti · attuale v1.2.0** per un controllo manuale.

![Aggiornamento disponibile](update_it.png)

**Scarica e installa** → download → verifica → avvio automatico dell'installer → l'app si chiude →
la nuova versione parte da sola. Una finestra di avanzamento mostra ogni passo:

![Avanzamento aggiornamento](update_progress_it.png)

**L'aggiornamento non tocca mai le tue impostazioni**: stanza, brano, soglia, lingua, collegamenti e avvio
automatico restano tutti. Se il pacchetto pubblicato non è davvero più recente, l'app rifiuta di installarlo
e apre la pagina delle release — **non si torna mai a una versione precedente**.

---

## File di configurazione

**Salva impostazioni** scrive `config.ini` accanto all'exe. Puoi anche modificarlo con il Blocco note e
riavviare l'app.

```ini
platform=bili              # bili / twitch / douyin / youtube
bili_room=26976035         # numero stanza / numero breve / UID / link della diretta
twitch_channel=            # nome canale / link
douyin_room=               # cifre dopo live.douyin.com / link completo
youtube_channel=           # link video / ID di 11 caratteri / @nome / ID canale UC
sessdata=                  # cookie di sessione Bilibili, opzionale, raramente serve
metric=auto                # auto / ws / online, solo Bilibili
target_online=1            # soglia
compare=lte                # lte(≤) / eq(=) / gte(≥)
tolerance=0                # tolleranza
poll_interval_seconds=30   # intervallo in secondi, minimo 5
trigger_each_poll=0        # 1 = ripeti a ogni attivazione
player=netease             # netease / kugou / qq / spotify / ytmusic / command
player_path=               # serve solo con comando personalizzato
song_id=3442281398
song_url=
play_command=
log_to_file=1              # 1 = scrivi LiveMusic.log
language=zh-Hans           # zh-Hans / zh-Hant / en / fr / de / es / it
```

L'app non riscrive mai la configurazione all'avvio: solo al salvataggio, all'avvio del monitoraggio
o al cambio di lingua.

---

## Problemi frequenti

**L'antivirus lo segnala**
Falso positivo. È un exe singolo compilato al volo con il compilatore di sistema, legge il registro per
trovare i lettori e si collega alla rete; quella combinazione basta a far scattare l'avviso.
Rimedio: aggiungilo alle esclusioni (la soluzione più pratica) oppure ricompilalo dai sorgenti in
[BUILDING.md](BUILDING.md)（中文） e confronta gli hash. Non usare un certificato autofirmato: gli antivirus
si fidano ancora meno.

**Dice sempre «non in onda»**
Controlla prima che la diretta sia davvero attiva. Poi che sia selezionata la piattaforma giusta e che
l'identificativo sia corretto. Douyin e YouTube richiedono una connessione diretta (YouTube può richiedere
un proxy a seconda della rete).

**Bilibili mostra un numero molto diverso dalla pagina web**
È normale. La pagina mostra il punteggio di popolarità, l'app il numero reale di spettatori.
Se vuoi la popolarità, imposta la sorgente su `online`.

**«Il canale danmaku non ha ancora riportato spettatori»**
Limite di frequenza di Bilibili. Riconnettersi troppo spesso restituisce `-352`; si sistema in 3–5 minuti.
Nell'uso normale si connette ogni 30 secondi e non capita.

**La condizione scatta ma non si sente nulla**
Il lettore non è installato o il suo protocollo non è registrato. Usa **Percorso programma** e
**Comando personalizzato** come spiegato sopra.

**L'icona nella barra delle applicazioni è sparita**
L'app è ancora in esecuzione: guarda nell'area delle icone nascoste.
Per uscire: clic destro sull'icona → **Esci**.

**Come disattivo l'avvio con Windows**
Togli la spunta durante l'installazione, oppure elimina il collegamento «直播人数监控» da
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`.

**Può controllare più stanze insieme?**
No. Una stanza alla volta: cambia il valore e premi di nuovo Avvia monitoraggio.

---

## Disinstallazione

Due modi, stesso risultato:

- **Impostazioni → App → App installate** di Windows → «直播人数监控» → Disinstalla
- Oppure esegui `uninstall.exe` nella cartella di installazione

Rimuove programma, collegamenti, voce di avvio automatico e chiave di registro. Anche `config.ini` viene
cancellato: copialo prima se vuoi conservarlo.

---

## Privacy

- Vengono contattati solo endpoint pubblici: le pagine delle dirette di Bilibili / Twitch / Douyin / YouTube
  e GitHub per gli aggiornamenti
- **Non viene caricato nulla** — nessuna statistica, nessun account, nessuna telemetria
- Bilibili funziona senza login; `sessdata` è un'opzione di riserva che di norma si lascia vuota
- Il registro resta in locale in `LiveMusic.log` e puoi cancellarlo quando vuoi

---

## Versione e verifica

Versione attuale **v1.2.0**. Verifica il download con gli hash in [BUILDING.md](BUILDING.md)（中文）:

```powershell
Get-FileHash LiveMusic-Setup.exe -Algorithm SHA256
```

**Avvertenza**: si appoggia agli endpoint web pubblici di ogni piattaforma, quindi una modifica lato
piattaforma può renderlo inutilizzabile; in quel caso uscirà una nuova versione.
Solo per uso personale: rispetta i termini di servizio di ogni piattaforma.