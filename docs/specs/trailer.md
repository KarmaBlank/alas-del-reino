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

Sonidos que hoy no existen en el mezclador (y por eso no suenan): el
aleteo y el grito del ave, el chapoteo en el lago y el lanzamiento de la
caña. Los que sí: la música (día, noche, vuelo), el viento y las ráfagas,
los pasos y el roce de las hierbas.
