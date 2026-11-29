# Moniteur de spectateurs → Musique automatique

[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · **Français** · [Deutsch](README.de.md) · [Español](README.es.md) · [Italiano](README.it.md)

Surveille le nombre de spectateurs de votre live et, dès que la condition que vous avez choisie est remplie,
lance un morceau précis dans l'application musicale déjà installée sur votre PC.
Compatible Bilibili, Twitch, Douyin et YouTube ; lecteurs : NetEase Cloud Music, Kugou, QQ Music, Spotify, YouTube Music.

Version **v1.2.0** · Windows uniquement · Aucun droit administrateur · Rien à installer hormis .NET (déjà présent)

---

## Ce qu'il fait

- Interroge à intervalle régulier le **nombre réel de spectateurs** (pas le score de popularité)
- Lance votre morceau quand la condition est remplie, ne fait rien sinon
- Conditions possibles : « lancer quand la salle est vide » (≤), « lancer quand ça décolle » (≥),
  « lancer seulement à exactement N » (=)
- Plateforme, morceau et seuil se règlent dans l'interface ; cliquez sur **Enregistrer les réglages**
- 7 langues d'interface, changeables depuis la barre de titre sans redémarrer

---

## Installation

1. Téléchargez `LiveMusic-Setup.exe`
2. Double-cliquez. La fenêtre indique où l'application sera installée et ce qu'elle fera
3. Cochez ce qui vous intéresse :
   - **Raccourci sur le Bureau**
   - **Lancer au démarrage de Windows**
   - **Lancer après l'installation**
4. Cliquez sur **Démarrer l'installation**, puis sur **Terminer**

L'emplacement par défaut est `%LOCALAPPDATA%\Programs\LiveMusic` — votre dossier utilisateur, d'où
l'absence de droits administrateur. Utilisez **Parcourir** pour choisir un autre dossier.

![Programme d'installation](setup.png)

**Vous pouvez vous passer de l'installateur.** Copiez `LiveMusic.exe` où vous voulez et double-cliquez :
les réglages sont écrits à côté de l'exe, donc copier le dossier entier suffit à tout emporter.

---

## Prise en main en cinq minutes

1. **Choisissez la plateforme** — quatre boutons en haut
2. **Entrez la salle** — tapez l'identifiant ou collez le lien complet (voir le tableau plus bas)
3. **Choisissez le lecteur** — menu déroulant à droite, celui que vous avez installé
4. **Entrez le morceau** — son identifiant (sur NetEase, c'est le nombre après `id=` dans l'URL du morceau)
5. **Réglez la condition** — seuil `1`, comparaison `≤` signifie « lancer dès qu'il y a au plus 1 spectateur »

Cliquez ensuite sur **Démarrer la surveillance**. Le journal écrit une ligne par cycle :

```
Valeur 0 / seuil 1 (lte ±0)  [spectateurs réels=0 (popularité 0)]  | 法兰西第一深情
Hors ligne — ignoré.
```

Quand la condition est remplie, le journal indique « condition remplie, lancement de la lecture » suivi
de la réponse du lecteur.

Fermer la fenêtre ne quitte pas — l'application passe dans la zone de notification et continue.
Pour quitter vraiment : clic droit sur l'icône → **Quitter**.

---

## La fenêtre

![Fenêtre principale](gui.png)

| Zone | Rôle |
| --- | --- |
| Barre de titre | Déplacer la fenêtre ; à droite : langue, réduire, fermer |
| Plateforme | Bilibili / Twitch / Douyin / YouTube — chacune retient sa dernière saisie |
| Source | `auto`, `ws` (canal danmaku) ou `online` (popularité) ; pertinent pour Bilibili seulement |
| Salle / chaîne | Identifiant ou lien ; le libellé suit la plateforme choisie |
| Lecteur / morceau | Choisir le lecteur, saisir l'identifiant ou l'URL du morceau |
| Déclencheur | Seuil, comparaison, tolérance, intervalle, rejouer à chaque déclenchement |
| État en direct | Grand chiffre à droite, vert quand la condition est remplie ; journal défilant dessous |
| Bas de fenêtre | Enregistrer / Démarrer la surveillance / Vérifier les mises à jour |

---

## Plateformes prises en charge et saisie

| Plateforme | À saisir | Exemples |
| --- | --- | --- |
| **Bilibili** | Numéro de salle, numéro court, UID de l'uploadeur ou lien complet | `26976035`, `live.bilibili.com/26976035` |
| **Twitch** | Nom de la chaîne ou lien de la chaîne | `kato_junichi0817`, `twitch.tv/kato_junichi0817` |
| **Douyin** | Les chiffres après `live.douyin.com/`, ou le lien complet | `149955462062` |
| **YouTube** | Lien de vidéo, identifiant de 11 caractères, `@pseudo`, ou identifiant de chaîne commençant par `UC` | `@LofiGirl` |

**À propos des chiffres**

| Plateforme | Quel nombre est lu |
| --- | --- |
| Bilibili | **Spectateurs réels** via le canal danmaku ; repli sur le **score de popularité** (indiqué dans le journal) |
| Twitch | **Spectateurs simultanés** |
| Douyin | **Spectateurs en direct** affichés sur la page web |
| YouTube | **Personnes regardant** sur la page du live |

Le chiffre en haut à gauche d'une salle Bilibili est le **score de popularité**, souvent plus de 100 fois
le nombre réel. Les deux ne coïncideront jamais, c'est normal. En `auto` (par défaut), c'est le nombre réel
qui compte et la popularité n'apparaît qu'entre parenthèses : `(popularité 1234)`.

---

## Lecteurs

| Lecteur | Doit être installé | Déclenchement |
| --- | --- | --- |
| NetEase Cloud Music | Oui | protocole `cloudmusic://`, lecture du morceau |
| Kugou | Oui | protocole `kugou://` |
| QQ Music | Oui | protocole `qqmusic://` |
| Spotify | Oui | converti en `spotify:track:<ID>` puis ouvert |
| YouTube Music | Non (navigateur) | ouvre `music.youtube.com/watch?v=<ID>` |
| Commande personnalisée | À vous de voir | votre propre ligne de commande |

**Trouver l'identifiant du morceau**

- NetEase : URL du morceau `.../song?id=3442281398` → saisissez `3442281398`
- Spotify : lien de partage `open.spotify.com/track/4uLU6hMCjMI...` → saisissez `4uLU6hMCjMI`
- YouTube Music : URL `watch?v=xxxx` → saisissez `xxxx`

**Si votre lecteur ignore le protocole**

Vérifiez d'abord que l'application est bien installée et s'ouvre normalement. Sinon, contournez-la :

1. Choisissez **Commande personnalisée** comme lecteur
2. Renseignez **Chemin du programme** avec l'exe du lecteur
3. Écrivez les arguments dans **Commande personnalisée**, avec ces variables :

| Variable | Remplacée par |
| --- | --- |
| `{song_id}` | l'identifiant du morceau saisi |
| `{song_url}` | l'URL du morceau saisie |
| `{exe}` | le chemin du programme |
| `{player}` | le nom du lecteur courant |

Exemple : `{exe} /play "{song_url}"`

---

## Règles de déclenchement

| Réglage | Signification |
| --- | --- |
| **Seuil** | le nombre auquel le nombre de spectateurs est comparé |
| **Comparaison** | `≤` déclenche tant que le nombre ne dépasse pas le seuil (salle calme) ; `=` seulement à l'égalité ; `≥` dès que le seuil est atteint |
| **Tolérance** | marge en nombre de spectateurs. `0` = exact, `2` = à 2 près |
| **Intervalle** | secondes entre deux interrogations, 30 par défaut, minimum 5 |
| **Rejouer à chaque fois** | décoché : déclenche une fois puis s'arrête ; coché : rejoue à chaque cycle qui remplit la condition |

Configurations courantes :

- **Lancer quand la salle est vide** : seuil `1`, comparaison `≤` → de 0 à 1 spectateur
- **Lancer quand ça décolle** : seuil `100`, comparaison `≥`
- **Lancer seulement avec exactement une personne** : seuil `1`, comparaison `=`, tolérance `0`
- **En boucle** : cochez « Rejouer à chaque fois »

> Attention : `≤` déclenche quand il y a **peu** de monde. Pour « quand il y a du monde », utilisez `≥`.

---

## Langue

Choisissez-la dans le menu de la barre de titre. Prise en compte immédiate, sans redémarrage ;
vos saisies et l'état de surveillance sont conservés.

Disponibles : 简体中文, 繁體中文, English, Français, Deutsch, Español, Italiano.

Sans choix explicite, l'application suit la langue du système : les systèmes chinois choisissent le
simplifié ou le traditionnel selon la région, les autres obtiennent leur langue, et à défaut l'anglais.
Votre choix est mémorisé, même si vous changez ensuite la langue de Windows.

L'installateur propose le même menu dans sa barre de titre.

---

## Mises à jour automatiques

Cinq secondes après le démarrage, l'application cherche une nouvelle version.
**Seule une vraie nouvelle version ouvre une fenêtre** — pas de réseau ou connexion bloquée reste silencieux.

Le bas de la fenêtre principale propose **Vérifier les mises à jour · actuel v1.2.0** pour une recherche manuelle.

![Mise à jour disponible](update_fr.png)

**Télécharger et installer** → téléchargement → vérification → lancement automatique de l'installateur →
fermeture de l'application → redémarrage automatique. Une fenêtre de progression montre chaque étape :

![Progression de la mise à jour](update_progress_fr.png)

**La mise à jour ne touche jamais à vos réglages** : salle, morceau, seuil, langue, raccourcis et démarrage
automatique sont conservés. Si le paquet publié n'est pas réellement plus récent, l'application refuse de
l'installer et ouvre la page des versions — **aucun retour en arrière possible**.

---

## Fichier de configuration

**Enregistrer les réglages** écrit `config.ini` à côté de l'exe. Vous pouvez aussi le modifier dans le
Bloc-notes puis relancer l'application.

```ini
platform=bili              # bili / twitch / douyin / youtube
bili_room=26976035         # numéro de salle / numéro court / UID / lien du live
twitch_channel=            # nom de chaîne / lien
douyin_room=               # chiffres après live.douyin.com / lien complet
youtube_channel=           # lien vidéo / ID 11 caractères / @pseudo / ID de chaîne UC
sessdata=                  # cookie de session Bilibili, facultatif, rarement utile
metric=auto                # auto / ws / online, Bilibili uniquement
target_online=1            # seuil
compare=lte                # lte(≤) / eq(=) / gte(≥)
tolerance=0                # tolérance
poll_interval_seconds=30   # intervalle en secondes, minimum 5
trigger_each_poll=0        # 1 = rejouer à chaque déclenchement
player=netease             # netease / kugou / qq / spotify / ytmusic / command
player_path=               # utile seulement en commande personnalisée
song_id=3442281398
song_url=
play_command=
log_to_file=1              # 1 = écrire LiveMusic.log
language=zh-Hans           # zh-Hans / zh-Hant / en / fr / de / es / it
```

L'application ne réécrit jamais la configuration au démarrage — seulement lors d'un enregistrement,
du démarrage de la surveillance ou d'un changement de langue.

---

## Dépannage

**L'antivirus le signale**
Faux positif. C'est un exe unique compilé à la volée avec le compilateur intégré, il lit le registre pour
trouver les lecteurs et communique sur le réseau — cette combinaison suffit à déclencher une alerte.
Solution : l'ajouter aux exclusions (le plus efficace), ou le recompiler depuis les sources de
[BUILDING.md](BUILDING.md)（中文） et comparer les empreintes. N'utilisez pas de certificat auto-signé :
les antivirus le détestent encore plus.

**Il affiche toujours « hors ligne »**
Vérifiez d'abord que le live est réellement en cours. Puis que le bon bouton de plateforme est sélectionné
et que l'identifiant de salle est correct. Douyin et YouTube nécessitent une connexion directe
(YouTube peut demander un proxy selon votre réseau).

**Bilibili affiche un nombre très différent de la page web**
Normal. La page affiche le score de popularité, l'application le nombre réel de spectateurs.
Choisissez `online` comme source si vous voulez la popularité.

**« Le canal danmaku n'a pas encore transmis les spectateurs »**
Limitation de débit de Bilibili. Des reconnexions trop fréquentes renvoient `-352` ; cela se rétablit en
3 à 5 minutes. En usage normal, une connexion toutes les 30 secondes ne le déclenche jamais.

**La condition est remplie mais aucun son**
Le lecteur n'est pas installé, ou son protocole n'est pas enregistré. Utilisez **Chemin du programme** et
**Commande personnalisée** comme expliqué plus haut.

**L'icône de notification a disparu**
L'application tourne encore — regardez la zone des icônes masquées de la barre des tâches.
Pour quitter : clic droit sur l'icône → **Quitter**.

**Comment désactiver le lancement au démarrage**
Décochez l'option pendant l'installation, ou supprimez le raccourci « 直播人数监控 » de
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`.

**Peut-il surveiller plusieurs salles à la fois**
Non. Une salle à la fois — changez la valeur et cliquez de nouveau sur Démarrer la surveillance.

---

## Désinstallation

Deux méthodes, même résultat :

- **Paramètres → Applications → Applications installées** de Windows → « 直播人数监控 » → Désinstaller
- Ou lancez `uninstall.exe` dans le dossier d'installation

Cela supprime le programme, les raccourcis, l'entrée de démarrage automatique et la clé de registre.
`config.ini` est supprimé aussi : copiez-le d'abord si vous voulez le garder.

---

## Confidentialité

- Seuls des points d'accès publics sont contactés : les pages live de Bilibili / Twitch / Douyin / YouTube,
  plus GitHub pour les mises à jour
- **Rien n'est envoyé** — pas de statistiques, pas de compte, pas de télémétrie
- Bilibili fonctionne sans connexion ; `sessdata` est une option de secours que l'on laisse vide en général
- Le journal reste local dans `LiveMusic.log` et peut être supprimé à tout moment

---

## Version et vérification

Version actuelle **v1.2.0**. Vérifiez votre téléchargement avec les empreintes de
[BUILDING.md](BUILDING.md)（中文） :

```powershell
Get-FileHash LiveMusic-Setup.exe -Algorithm SHA256
```

**Avertissement** : l'application s'appuie sur les points d'accès web publics de chaque plateforme ;
une refonte côté plateforme peut la casser, une nouvelle version suivra.
Usage personnel uniquement — respectez les conditions d'utilisation de chaque plateforme.