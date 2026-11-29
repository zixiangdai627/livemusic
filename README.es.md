# Monitor de espectadores → Música automática

[简体中文](README.md) · [繁體中文](README.zh-Hant.md) · [English](README.en.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · **Español** · [Italiano](README.it.md)

Vigila el número de espectadores de tu directo y, cuando se cumple la condición que hayas fijado,
reproduce una canción concreta en la aplicación de música que ya tengas instalada.
Compatible con Bilibili, Twitch, Douyin y YouTube; reproductores: NetEase Cloud Music, Kugou, QQ Music, Spotify, YouTube Music.

Versión **v1.2.0** · solo Windows · sin permisos de administrador · nada que instalar salvo .NET (ya incluido)

---

## Qué hace

- Consulta a intervalos fijos el **número real de espectadores** (no la puntuación de popularidad)
- Reproduce tu canción cuando la condición se cumple; si no, no hace nada
- Condiciones: «reproducir con la sala casi vacía» (≤), «reproducir cuando despegue» (≥),
  «reproducir solo con exactamente N» (=)
- Plataforma, canción y umbral se cambian en la interfaz; después pulsa **Guardar ajustes**
- 7 idiomas de interfaz, conmutables desde la barra de título sin reiniciar

---

## Instalación

1. Descarga `LiveMusic-Setup.exe`
2. Haz doble clic. La ventana muestra dónde se instalará y qué hará
3. Marca lo que quieras:
   - **Acceso directo en el escritorio**
   - **Iniciar con Windows**
   - **Ejecutar al terminar la instalación**
4. Pulsa **Iniciar instalación** y luego **Finalizar**

La ubicación por defecto es `%LOCALAPPDATA%\Programs\LiveMusic` — tu carpeta de usuario, y por eso
no hacen falta permisos de administrador. Con **Examinar** eliges otra carpeta.

![Instalador](setup.png)

**También funciona sin instalador.** Copia `LiveMusic.exe` donde quieras y haz doble clic.
Los ajustes se guardan junto al exe, así que copiar la carpeta entera lo traslada todo.

---

## Puesta en marcha en cinco minutos

1. **Elige la plataforma** — cuatro botones arriba
2. **Indica la sala** — escribe el identificador o pega el enlace completo (ver la tabla más abajo)
3. **Elige el reproductor** — el desplegable de la derecha, el que tengas instalado
4. **Indica la canción** — su identificador (en NetEase es el número tras `id=` en la URL de la canción)
5. **Fija la condición** — umbral `1` y comparación `≤` significan «reproducir cuando haya como mucho 1 espectador»

Después pulsa **Iniciar monitorización**. El registro escribe una línea por ciclo:

```
Valor 0 / umbral 1 (lte ±0)  [espectadores reales=0 (popularidad 0)]  | 法兰西第一深情
Sin emisión — omitido.
```

Cuando la condición se cumple, anota «condición cumplida, iniciando reproducción» y a continuación
la respuesta del reproductor.

Cerrar la ventana no cierra la aplicación: se minimiza a la bandeja y sigue vigilando.
Para salir de verdad, clic derecho en el icono → **Salir**.

---

## La ventana

![Ventana principal](gui.png)

| Zona | Función |
| --- | --- |
| Barra de título | Arrastrar la ventana; a la derecha: idioma, minimizar, cerrar |
| Plataforma | Bilibili / Twitch / Douyin / YouTube — cada una recuerda su última entrada |
| Fuente | `auto`, `ws` (canal danmaku) u `online` (popularidad); solo tiene sentido en Bilibili |
| Sala / canal | Identificador o enlace; la etiqueta cambia según la plataforma |
| Reproductor / canción | Elegir reproductor, introducir identificador o URL |
| Disparador | Umbral, comparación, tolerancia, intervalo, repetir en cada acierto |
| Estado en vivo | Número grande a la derecha, verde al cumplirse; debajo el registro desplazable |
| Parte inferior | Guardar ajustes / Iniciar monitorización / Buscar actualizaciones |

---

## Plataformas compatibles y qué escribir

| Plataforma | Qué escribir | Ejemplos |
| --- | --- | --- |
| **Bilibili** | Número de sala, número corto, UID del autor o el enlace completo | `26976035`, `live.bilibili.com/26976035` |
| **Twitch** | Nombre del canal o enlace del canal | `kato_junichi0817`, `twitch.tv/kato_junichi0817` |
| **Douyin** | Los dígitos tras `live.douyin.com/`, o el enlace completo | `149955462062` |
| **YouTube** | Enlace del vídeo, ID de 11 caracteres, `@nombre` o ID de canal que empiece por `UC` | `@LofiGirl` |

**Sobre las cifras**

| Plataforma | Qué número se lee |
| --- | --- |
| Bilibili | **Espectadores reales** del canal danmaku; si falla, se usa la **puntuación de popularidad** (indicado en el registro) |
| Twitch | **Espectadores simultáneos** |
| Douyin | **Espectadores en directo** según la web |
| YouTube | **Personas viendo ahora**, tomado de la página del directo |

La cifra de la esquina superior izquierda de una sala de Bilibili es la **puntuación de popularidad**,
a menudo más de 100 veces el número real. Que no coincidan es normal. Con `auto` (por defecto) manda el
número real y la popularidad aparece solo entre paréntesis: `(popularidad 1234)`.

---

## Reproductores

| Reproductor | Debe estar instalado | Cómo se lanza |
| --- | --- | --- |
| NetEase Cloud Music | Sí | protocolo `cloudmusic://`, reproduce la pista |
| Kugou | Sí | protocolo `kugou://` |
| QQ Music | Sí | protocolo `qqmusic://` |
| Spotify | Sí | se convierte a `spotify:track:<ID>` y se abre |
| YouTube Music | No (navegador) | abre `music.youtube.com/watch?v=<ID>` |
| Comando propio | Lo que tú escribas | tu propia línea de comandos |

**Cómo encontrar el identificador**

- NetEase: URL de la canción `.../song?id=3442281398` → escribe `3442281398`
- Spotify: enlace para compartir `open.spotify.com/track/4uLU6hMCjMI...` → escribe `4uLU6hMCjMI`
- YouTube Music: URL `watch?v=xxxx` → escribe `xxxx`

**Si tu reproductor ignora el protocolo**

Comprueba primero que la aplicación está instalada y abre con normalidad. Si sigue fallando, sáltala:

1. Elige **Comando propio** como reproductor
2. Pon **Ruta del programa** apuntando al exe del reproductor
3. Escribe los argumentos en **Comando propio**, con estas variables:

| Variable | Se sustituye por |
| --- | --- |
| `{song_id}` | el identificador introducido |
| `{song_url}` | la URL introducida |
| `{exe}` | la ruta del programa |
| `{player}` | el nombre del reproductor actual |

Ejemplo: `{exe} /play "{song_url}"`

---

## Reglas de activación

| Ajuste | Significado |
| --- | --- |
| **Umbral** | el número con el que se compara la cifra de espectadores |
| **Comparación** | `≤` se activa mientras la cifra no supere el umbral (sala tranquila); `=` solo con igualdad exacta; `≥` en cuanto se alcanza el umbral |
| **Tolerancia** | cuántos espectadores de margen. `0` = exacto, `2` = a 2 de distancia |
| **Intervalo** | segundos entre consultas, 30 por defecto, mínimo 5 |
| **Repetir en cada acierto** | desmarcado: se activa una vez y para; marcado: vuelve a reproducir en cada ciclo que cumpla |

Configuraciones habituales:

- **Reproducir con la sala vacía**: umbral `1`, comparación `≤` → con 0–1 espectadores
- **Reproducir cuando despegue**: umbral `100`, comparación `≥`
- **Solo con exactamente una persona**: umbral `1`, comparación `=`, tolerancia `0`
- **En bucle**: marca «Repetir en cada acierto»

> Ojo: `≤` se activa cuando hay **poca** gente. Para «cuando hay mucha», usa `≥`.

---

## Idioma

Se elige en el desplegable de la barra de título. Se aplica al instante, sin reiniciar; los datos
introducidos y el estado de monitorización se conservan.

Disponibles: 简体中文, 繁體中文, English, Français, Deutsch, Español, Italiano.

Si nunca eliges uno, sigue el idioma del sistema: los sistemas chinos escogen simplificado o tradicional
según la región, los demás reciben su idioma y, si no hay coincidencia, inglés.
Tu elección se recuerda aunque luego cambies el idioma de Windows.

El instalador tiene el mismo desplegable en su barra de título.

---

## Actualizaciones automáticas

Cinco segundos después de arrancar busca una versión nueva.
**Solo una versión realmente nueva abre un diálogo** — sin red o con la conexión bloqueada no molesta.

En la parte inferior de la ventana principal está **Buscar actualizaciones · actual v1.2.0** para comprobar a mano.

![Actualización disponible](update_es.png)

**Descargar e instalar** → descarga → verificación → ejecuta el instalador automáticamente → la aplicación
se cierra → la nueva versión arranca sola. Una ventana de progreso muestra cada paso:

![Progreso de la actualización](update_progress_es.png)

**Actualizar nunca toca tus ajustes**: sala, canción, umbral, idioma, accesos directos e inicio automático
se conservan. Si el paquete publicado no es realmente más nuevo, la aplicación se niega a instalarlo y abre
la página de versiones — **nunca se degrada la instalación**.

---

## Archivo de configuración

**Guardar ajustes** escribe `config.ini` junto al exe. También puedes editarlo con el Bloc de notas y
reiniciar la aplicación.

```ini
platform=bili              # bili / twitch / douyin / youtube
bili_room=26976035         # número de sala / número corto / UID / enlace del directo
twitch_channel=            # nombre de canal / enlace
douyin_room=               # dígitos tras live.douyin.com / enlace completo
youtube_channel=           # enlace de vídeo / ID de 11 caracteres / @nombre / ID de canal UC
sessdata=                  # cookie de sesión de Bilibili, opcional, rara vez necesaria
metric=auto                # auto / ws / online, solo Bilibili
target_online=1            # umbral
compare=lte                # lte(≤) / eq(=) / gte(≥)
tolerance=0                # tolerancia
poll_interval_seconds=30   # intervalo en segundos, mínimo 5
trigger_each_poll=0        # 1 = repetir en cada acierto
player=netease             # netease / kugou / qq / spotify / ytmusic / command
player_path=               # solo hace falta con comando propio
song_id=3442281398
song_url=
play_command=
log_to_file=1              # 1 = escribir LiveMusic.log
language=zh-Hans           # zh-Hans / zh-Hant / en / fr / de / es / it
```

La aplicación nunca reescribe la configuración al arrancar: solo al guardar, al iniciar la monitorización
o al cambiar de idioma.

---

## Problemas frecuentes

**El antivirus lo marca**
Falso positivo. Es un exe único compilado al vuelo con el compilador del sistema, lee el registro para
localizar reproductores y se conecta a la red; esa combinación basta para que salte el aviso.
Solución: añadirlo a exclusiones (lo más práctico) o recompilarlo desde las fuentes de
[BUILDING.md](BUILDING.md)（中文） y comparar los hashes. No uses un certificado autofirmado: los antivirus
desconfían todavía más.

**Siempre dice «sin emisión»**
Comprueba primero que el directo está realmente activo. Luego, que esté seleccionada la plataforma correcta
y que el identificador sea válido. Douyin y YouTube necesitan conexión directa (YouTube puede requerir proxy
según tu red).

**Bilibili da una cifra muy distinta a la de la web**
Es normal. La web muestra la puntuación de popularidad; la aplicación usa el número real.
Si quieres la popularidad, pon la fuente en `online`.

**«El canal danmaku todavía no ha informado de espectadores»**
Limitación de frecuencia de Bilibili. Reconectar demasiado a menudo devuelve `-352`; se recupera en 3–5 minutos.
En uso normal se conecta cada 30 segundos y no llega a pasar.

**Se cumple la condición pero no suena nada**
El reproductor no está instalado o su protocolo no está registrado. Usa **Ruta del programa** y
**Comando propio** como se explica arriba.

**Ha desaparecido el icono de la bandeja**
La aplicación sigue en marcha: mira la zona de iconos ocultos de la barra de tareas.
Para salir: clic derecho en el icono → **Salir**.

**Cómo desactivo el inicio con Windows**
Desmarca la casilla durante la instalación, o borra el acceso directo «直播人数监控» de
`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`.

**¿Puede vigilar varias salas a la vez?**
No. Una sala cada vez: cambia el valor y vuelve a pulsar Iniciar monitorización.

---

## Desinstalación

Dos maneras, mismo resultado:

- **Configuración → Aplicaciones → Aplicaciones instaladas** de Windows → «直播人数监控» → Desinstalar
- O ejecuta `uninstall.exe` en la carpeta de instalación

Elimina el programa, los accesos directos, la entrada de inicio automático y la clave del registro.
`config.ini` también se borra: cópialo antes si quieres conservarlo.

---

## Privacidad

- Solo se consultan puntos públicos: las páginas de directo de Bilibili / Twitch / Douyin / YouTube
  y GitHub para las actualizaciones
- **No se sube nada** — sin estadísticas, sin cuenta, sin telemetría
- Bilibili funciona sin iniciar sesión; `sessdata` es una opción de reserva que normalmente se deja vacía
- El registro se queda en local, en `LiveMusic.log`, y puedes borrarlo cuando quieras

---

## Versión y verificación

Versión actual **v1.2.0**. Verifica tu descarga con los hashes de [BUILDING.md](BUILDING.md)（中文）:

```powershell
Get-FileHash LiveMusic-Setup.exe -Algorithm SHA256
```

**Aviso**: se apoya en los puntos web públicos de cada plataforma, así que un rediseño de la plataforma
puede dejarlo inservible; en ese caso saldrá una versión nueva. Solo para uso personal: respeta las
condiciones de servicio de cada plataforma.