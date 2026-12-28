# Spec: tráiler guionado (`--video-trailer`)

Estado: **Aprobado** (pedido del dueño, 2026-12-10, vía la sesión
orquestadora): «un video de ~30 s para mostrar a sus amigos». El dueño
graba con la barra de juegos de Windows (Win+Alt+R) en tiempo real; el
juego solo pone la escena.

## 1. Qué es

`alas_del_reino.exe --video-trailer [carpeta]` corre solo un recorrido
de ~30 s **sin cortes**, con las mecánicas reales del juego (montar,
soltarse en el aire, llamar al ave que te atrapa, la caña). El guion
solo da los controles y la cámara.

- **Sin HUD**: ni avisos, ni barra, ni mira, ni contador de FPS, ni
  guía, ni brújula, ni mapa. Sin cursor. Sin pantalla de inicio.
- **Calidad Alta**, clima **despejado** (las nubes de siempre, sin
  lluvia), con el guardado de prueba (`--prueba`: no toca la partida).
- **Fluido a 60 FPS** en tiempo real: nada se acelera salvo la hora del
  timelapse; el guion no hace trabajo pesado durante la toma (la búsqueda
  del lugar va antes de «grabar»).
- `estado.txt` en la carpeta (por defecto `%TEMP%\worldloom_trailer`):
  «preparando» al cargar, **«grabar»** cuando empieza la toma (con
  2,5 s de imagen quieta delante) y **«fin»** al terminar; el juego se
  cierra solo 1 s después. Con `--fotos` además escribe el nombre de cada
  momento clave (para sacar fotos de prueba con un script de afuera).
- `medidas.txt`: el lugar elegido, el titán, los FPS (mínimo y
  promedio) y cuánto duró cada parte.

## 2. El lugar

> **v1.** La v2 (§7, 2026-12-10) cambia el lugar, la subida, la caída
> y la bajada; esta sección y la §3 quedan como historia.

Antes de grabar, el guion busca **la orilla de un lago** entre los 12
lagos del atlas (`mountainLake`) más cercanos al inicio (hasta 12 km):

- el lago ocupa ≥ 60 % de un círculo de 25 u alrededor de un punto a
  12 u de la orilla (que se vea agua de verdad, no un charco);
- la orilla es baja (≤ 2,5 u sobre el agua) y plana (pendiente ≤ 0,3);
- puntaje: más lago y más plano, menos lejos; si hay un titán a menos
  de 3 km, mejor.

Con la semilla 42 queda a ~1 km del inicio, con el titán del cielo a
~1,1 km. El viajero aparece ahí, a 3 u de la orilla, mirando al lago. El
ave se invoca 22 u detrás (fuera de cuadro) y espera. Luego 6 s para
que cargue el terreno; en ellos se pone la noche un momento (lo que el
juego prepara al oscurecer daba un tirón de 250 ms en pleno timelapse)
y vuelve la tarde.

## 3. El guion (segundos desde «grabar»)

| s | Momento | Cómo |
|---|---|---|
| 0–2,5 | Imagen quieta | 1.ª persona sin manos, la orilla y el lago a las 16:50 (sol dorado). |
| 2,5–6,5 | Día | Giro lento de 22° y un poco hacia arriba, con easing. |
| 6,5–10,5 | Pasa la noche | La hora va de 16:50 a 7:25 del día siguiente (atardecer, noche con estrellas y la silueta del titán, amanecer) con easing; la cámara casi quieta. |
| 9,5–12 | El ave | Se llama (X) a los 3 s del timelapse; la vista la sigue mientras se posa; E la monta con la animación real (la cámara pasa sola a 3.ª). |
| 12–19 | Subida | Aleteando, hacia el titán más cercano. La cámara del guion va 9 u detrás del ave mirando hacia el titán (los dos en cuadro). La altura sigue una curva smoothstep hasta 560 u sobre el mar (pasa la capa baja, 40–70 u, y la alta, 360–510 u): la impone el guion, el ave sola no sube 550 u en 7 s. |
| 19 | Soltarse | E en pleno vuelo (la mecánica real). La vista a pie queda en 3.ª. |
| 19–23,5 | Caída en 3.ª | La cámara pasa sin salto a detrás y abajo del viajero y se aleja de 1,5 a 7 u. A los 0,7 s se abre (S, frena: en picada cae casi tan rápido como vuela el ave); a los 1,6 s se llama al ave (X): viene y **te atrapa en el aire** (la de verdad; ~4,5 s). |
| 23,5–28,5 | Bajada al lago | Curva (Bézier) planeando hacia la orilla del inicio, que el ave alcanza 4,5 u a un costado; posición con easing hasta 2 u sobre el suelo; el resto lo hace el ave (se posa). |
| 28,5–35 | Pesca | E baja del ave; vuelve la 1.ª persona (con manos); camina a la orilla con la caña, mirando al lago; clic mantenido 0,9 s y soltar: lanza con la mecánica real. 2,6 s del lago y «fin». |

Medido en release (1280×720, Alta): ~37 s de toma, 60 FPS de media, 5
cuadros de más de 20 ms (el peor, ~60 ms, al empezar la subida o en la
bajada, cuando carga terreno nuevo).

Los segundos son la meta; las partes que dependen del juego (el ave que
llega, la atrapada, el aterrizaje) esperan a que pase de verdad, con un
tope (si no pasa, se anota en `medidas.txt` y sigue: si el ave no
atrapa en 5 s se invoca debajo, la mecánica de V).

## 4. Código

- `lib/features/trailer/domain/trailer_plan.dart`: tiempos, easing, la
  hora del timelapse, las curvas de altura y la búsqueda de la orilla
  (Dart puro, con tests).
- `lib/features/trailer/presentation/trailer_director.dart`: el guion.
- Ganchos chicos en el juego: `WorldGame.scriptInput` (los controles del
  guion, como `birdDemo`) y `WorldGame.footFirstPerson` (la vista a pie
  al soltarse); `ColossusController.live` y `titanCenters`; en
  `world_page.dart`, sin inicio ni HUD ni cursor con el tráiler (solo
  queda la escena).
- `test/features/trailer/trailer_plan_test.dart`.

## 5. Probar

`--video-trailer <carpeta> --fotos`, con un script que saca una foto de
la ventana en cada nombre nuevo de `estado.txt` (como `foto_balde.ps1`):
unas 18 fotos clave. Mirarlas antes de dárselo al dueño. El script está
en las notas de la sesión orquestadora (`foto_trailer.ps1`).

## 6. Video por cuadros (`--video-cuadros <carpeta>`)

Para PCs que no pueden grabar en tiempo real (o van lentas): el mismo
guion, pero el mundo avanza **a paso fijo de 1/60 s por cuadro**, tarde
lo que tarde en dibujarse, y cada cuadro se guarda en la carpeta:

- `00001.png`, `00002.png`… a **1920×1080**: la escena se dibuja a ese
  tamaño en su propia capa (`RepaintBoundary`), sin importar la ventana,
  que la muestra achicada. Desde el cuadro de «grabar» hasta el último.
  Cada PNG pesa unos 2–4 MB (≈ 5–8 GB la toma entera).
- `audio.wav`: la mezcla final del juego (música, ambiente y efectos), a
  48 kHz estéreo y 16 bits, sincronizada con los cuadros. El isolate de
  la música no abre la placa: cada cuadro avanza 1/60 s (735 muestras a
  44,1 kHz, que se pasan a 48 kHz, 800 por cuadro, con interpolación
  lineal: `WavRecorder`) y solo se graba desde «grabar».
- La física sigue a su paso fijo de siempre. Mientras hay 3 PNG
  codificándose, el mundo espera (la ventana sigue dibujando el mismo
  cuadro).
- `estado.txt` y `medidas.txt` van a la misma carpeta (salvo que
  `--video-trailer` dé otra); «fin» se escribe cuando están todos los
  cuadros y el audio.

Para unirlos (ffmpeg):
`ffmpeg -framerate 60 -i %05d.png -i audio.wav -c:v libx264 -pix_fmt yuv420p -crf 16 -c:a aac -b:a 192k -shortest trailer.mp4`.

Suenan la música (día, noche, vuelo), el viento y las ráfagas, los pasos
y el roce de las hierbas y, desde el 2026-12-10, el aleteo, el planeo y
el grito del ave, los chapuzones y el lance y el corcho de la pesca
(`audio.md` §10.9).

### 6.1 El clip del vuelo (`--clip-vuelo`, 2026-12-25)

`--video-cuadros <carpeta> --clip-vuelo --codice planeta`: en vez del
tráiler, 25 s montado en un león alado (`FlightClip`), en el mismo lago con
montaña de §7.1 y a la misma hora. Vuela con la física de siempre: baja
hasta rozar el agua y sube girando hacia el lado con menos cerros. La cámara
empieza por delante y pasa detrás. Con `--video-trailer` en vez de
`--video-cuadros` corre en tiempo real, para ensayar. La montura va al centro del cuadro, para
poder recortarlo en vertical; con `--vertical` se graba a 1080×1920, con la
cámara más lejos y centrada en ella.

Antes de grabar espera al terreno completo (`terrainSettled`): tras saltar
3,3 km hasta el lago tarda ~29 s, y en la primera toma el relieve cambiaba
de golpe a los 12 s. Las tomas del 2026-12-25 se grabaron sin cuevas
dibujadas, porque en una pared se veían rotas; ya está arreglado en el juego
(`cuevas_v2.md` §13.11) y las próximas las llevan.

### 6.2 Las tomas de los titanes (`--toma <nombre>`, 2026-12-25)

Pedido del dueño para las redes: un video «que muestre más del juego, los
titanes», «más épico y chill». Tomas sueltas que se editan aparte, sin HUD,
texto ni música, con cámara lenta y pareja (`TitanClip`):

| Toma | s | Qué se ve |
|---|---|---|
| `suelo` | 8 | El titán de tierra camina; el viajero, chico, en primer plano. |
| `lomo` | 6 | De pie en el borde delantero del lomo, mirando el paisaje. |
| `cielo` | 7 | El titán del cielo sobre las nubes, al atardecer. |
| `amanecer` | 7 | La silueta del titán de tierra, de la noche estrellada al amanecer. |
| `caricia` | 5 | Una criatura se deja acariciar. |
| `pesca` | 5 | El viajero pesca en el lago quieto, con el sol bajo. |
| `prado` | 5 | Una manada pasta en el prado. |
| `cabeza` | 10 | El ave vuela junto al titán y le pasa al lado de la cabeza. |
| `cierre` | 7 | El ave vuela hacia el horizonte, con el titán al fondo. |

- **Lugares**: el titán de tierra se adelanta por su propia ruta hasta el
  tramo más abierto, y se queda quieto mientras carga el terreno; el lugar
  se busca a su alrededor (sin copas, cerros ni ruinas en medio, en seco) y
  vuelve a caminar unos segundos antes de grabar.
- **Luz**: la hora se elige por la altura del sol y su lado respecto de la
  cámara; en `suelo`, también sin nubes bajas delante del titán.
- **Vuelos**: por una curva del guion, como la subida del tráiler (§3): el
  ave aletea y planea con sus animaciones de siempre.
- **Grabar una**: `--video-cuadros <carpeta> --toma suelo [--vertical]`.
- **Imágenes fijas**: `--video-cuadros <carpeta> --tomas-fotos [--toma a,b]
  [--vertical]` guarda dos o tres cuadros de cada una (`suelo_1.png`…) sin
  grabar el resto, para revisar los encuadres antes.

### 6.2.1 Primera persona, otros titanes y construcción (2026-12-25)

Pedido del dueño al ver el primer video: «más de primera persona, diferentes
titanes, construcción, mostrar más del juego».

| Toma | s | Qué se ve |
|---|---|---|
| `mirar` | 7,5 | 1.ª persona: camina por el pasto y levanta la vista al titán. |
| `vuelo` | 6 | 1.ª persona sobre el ave, hasta el lomo del titán del cielo. |
| `tala` | 7 | 1.ª persona: hachazos, la muesca y el pino que cae. |
| `obra` | 6,5 | 1.ª persona con el martillo: la cabaña, pieza por pieza. |
| `aldea` | 7 | El ave llega volando a una ciudad. |
| `casa` | 5 | La cabaña terminada, el viajero y el titán detrás. |
| `mar` | 6 | El titán del mar; el ave vuela bajo sobre el agua. |

- **Primera persona**: la cámara, las manos y el paso son los del juego; el
  guion solo camina y mueve la mirada, con suavizado.
- **Construcción**: usa un plano del juego (`shotPlan`) con la puerta hacia
  la cámara, y pone sus piezas en orden: paredes primero, techo al final. El
  mundo de prueba tiene que empezar sin obras guardadas.
- **Otros titanes**: `--titanes-semilla 28` da las formas nuevas (caminante
  del bosque, raya, caracola); sin ella salen la tortuga y la ballena.
- En las tomas no se dibuja el aro del objetivo (`recursos.md` §5.1).
- **En vertical** (`--vertical`, 9:16) cada toma tiene su encuadre: el titán
  casi de frente y más lejos (entra entero, con la cabeza), el ave al centro,
  la cabaña y el titán apilados con el viajero delante, y la mano corrida al
  centro (`HandView.shotShift`). Lo importante deja libres el 15 % de abajo y
  la franja derecha, donde YouTube pone el título y los botones. Dura un
  segundo de más a cada lado.

## 7. v2: el lago con la montaña (2026-12-10, pedido del dueño)

El dueño: el lugar tiene que ser **un lago con una montaña al fondo** que
se refleje con los árboles; subir **más lejos**, atravesar las nubes y
ver el sol; soltarse en la cima, bajar la cámara a mirar el mundo abajo,
llamar al ave, bajar en picada hacia **ese mismo lago** y pescar pegado
a la orilla. 35–45 s, la noche corta pero que se note.

### 7.1 El lugar (`lake_view.dart`, `LakeViewFinder`)

- Agua **quieta que refleja**: río o lago al nivel del mar
  (`water.fmat`, con el espejo del mar; `swell < 0,05`, sin
  `lakeLevel`). Los lagos de montaña ahora también reflejan
  (`water.md` §14), pero el del v1 quedaba con el agua sobre la orilla
  (lo arregla Mundo, `worldgen.md`).
- Búsqueda en grilla (paso 70 u) alrededor del inicio, hasta 5 km: en
  cada orilla, 10 direcciones; el viajero a 1,6 u del agua, 0–3 u sobre
  ella, con la espalda plana. Para cada una, 5 rumbos de mirada.
- Puntaje: agua abierta delante (45–420 u), **la cumbre más alta** detrás
  de la otra orilla (el ángulo sobre los ojos, con la caída por la
  curvatura, hasta 7 km; ≥ 4°), bosque en la otra orilla, menos lejos.
- Con la semilla 42: a 3,3 km del inicio, montaña de 173 u a 333 u
  (26° sobre los ojos), 100 u de agua delante, 73 % de bosque enfrente.
- La hora: el sol **bajo (≈ 13°) y detrás o de costado** de la cámara, de
  mañana si se puede; la noche termina 1 h 15 min después de esa hora del
  día siguiente (misma luz).

### 7.2 El guion

| s | Momento | Cómo |
|---|---|---|
| 0–2,5 | Quieta | 1.ª persona, sin manos, mirando 14° a la izquierda de la montaña. |
| 2,5–6 | Día | Giro de 14° que centra la montaña y su reflejo. |
| 6–10,6 | Noche | Timelapse con curva monótona: el día pasa rápido y de 19:36 a 5:18 se queda casi la mitad del tiempo (estrellas). En plena noche el cielo se carga un poco (clima 0,32: más nubes, sin lluvia). X llama al ave a los 3 s. |
| 10,6–12 | Montar | La vista sigue al ave; E monta. |
| 12–23 | Subida | 11 s hasta **720 u** sobre el mar (encima de la capa alta, 350–600). Curva en el plano tierra adentro que da la vuelta y termina mirando al lago (`climb_path.dart`): entre 24 rumbos × 3 alcances × 2 giros, la que más nube cruza (las dos capas, con el viento a su hora) y más nube alta deja bajo la cima, algo a favor del sol. Cámara 9 u detrás; al final baja al horizonte (el mar de nubes) y se tuerce un poco hacia el sol. |
| 23 | Soltarse | E en la cima. Vista a pie en 3.ª. |
| 23–31 | Caída | La cámara sube detrás y arriba y se inclina a mirar abajo (el mundo bajo las nubes). Los primeros 3,6 s una picada del guion de 280 u con easing (la física sola, a 30 u/s, no cruza la nube a tiempo; el ave baja lo mismo); después S (se abre) y a los 2,4 s X: el ave lo atrapa (la de verdad; ~8 s). |
| 31–38 | Bajada | Bézier desde la atrapada pasando 150 u tierra adentro del lugar, a 60 u del suelo, hasta 3,5 u detrás de la orilla: la montaña queda **delante** en la picada. Cámara detrás y arriba del ave, mirando entre ella y la cumbre (como mucho ~8° hacia arriba); desde el 68 % baja a la orilla en arco por encima de las copas (en línea recta cruzaba un árbol), a 2 u del suelo, mirando el lago y la montaña, y ahí espera hasta que el viajero se baja (detrás del ave, entre los árboles de la orilla, solo se veían hojas). Al cielo vuelve el despejado. |
| 38–45 | Pesca | Se posa 3,5 u detrás de la orilla (quieta sobre el lugar; a un costado el viajero bajaba al agua), E baja, 1.ª persona con la caña; camina hasta el agua y frena con 2,5 u de margen (con menos, el impulso lo metía al agua), apunta abajo y lanza (0,9 s). Termina subiendo la vista a la montaña y su reflejo. |

### 7.3 Probado

Hoja de fotos en release (`foto_trailer.ps1`, ahora solo sigue a un
proceso con su carpeta en la línea de comandos: otra sesión abrió su
juego en medio y el script se le pegó): ~45 s, 60 FPS de media.
Pruebas: `trailer_plan_test.dart` (duración 35–45 s, la noche ≥ ¼ del
timelapse y nunca hacia atrás) y `climb_path_test.dart`.

### 7.4 Sonidos que faltan

Resuelto el 2026-12-10 (`audio.md` §10.9): el ave aletea al despegar y
al subir, el viento suena al planear, grita cuando la llamas, el agua
salpica al caer, al entrar y al salir, y la caña zumba al lanzar y el
corcho hace «plop». Pasan por el mezclador, así que salen en el
`audio.wav` de `--video-cuadros`.
