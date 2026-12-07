# Spec: Agua

Estado: **Aprobado (implementado)**. Ajustado con el dueño a partir de
capturas; los valores de abajo son los que le gustaron.

Código: `lib/features/planet/domain/sea_waves.dart`,
`lib/features/planet/data/ocean_builder.dart`,
`lib/features/planet/presentation/ocean_renderer.dart`,
`assets/materials/water.fmat`, física en `flight_physics.dart` (`_dive`).

## 1. Look buscado

Estilo Nintendo: **agua limpia y casi incolora**. El azul sale sobre todo
del reflejo del cielo y de lo hondo; en la orilla se ve la arena a través.
Nada de bandas, cortes, escalones ni manchas que aparezcan de golpe.

## 2. Malla

Un **casquete** de la esfera centrado bajo la cámara: 160 anillos × 128
segmentos, el primer anillo a 0,3 u y abriéndose hasta 1,75 rad (cubre
todo lo que se ve, también desde órbita). Se recentra cuando la cámara se
aleja 6 u; en ese momento se calcula en un isolate el **oleaje** de cada
vértice (§4).

## 3. Olas (`SeaWaves`, compartidas por física y shader)

- 8 marejadas `h = Σ a·sin(k·(dir·p) − ωt + φ)`, largos 61, 43, 31,
  23,7, 17,3, 12,9, 9,4 y 6,8; amplitudes 0,22 … 0,05 (suma ≈ 1).
  `ω = √(9,8k)·0,55`. Direcciones cruzadas: el dibujo casi no se repite.
- En la malla, cada ola además corre el agua hacia la cresta (Gerstner,
  suma de inclinaciones 0,6): crestas afiladas, valles anchos.
- Detalle solo en el dibujo: 3 ondas cortas y suaves (5,3 / 3,7 / 2,6),
  que se apagan con la distancia antes de volverse más chicas que un
  píxel. **No más**: con muchas ondas finas el agua se veía cuadriculada.

## 4. Mar abierto y lagos (`TerrainSampler.swell`)

`swell = 1 − smoothstep(−0,08, −0,005, forma grande)`: 1 en mar abierto,
se apaga cerca de la costa y es 0 en lagos (agua rodeada de tierra). Lo
usan **igual** la física (`PlanetFlightWorld.surfaceRadius`) y el shader
(atributo `swell` por vértice): los lagos quedan quietos.

## 5. Shader (`water.fmat`)

- **Color**: depende de la profundidad **vertical** hasta el fondo (no del
  largo de la mirada, que hacía bandas al mover la cámara).
  `shallow_color (0,22, 0,42, 0,42)`, `deep_color (0,03, 0,11, 0,17)`,
  `depth_falloff 0,035`, `clarity 0,035` (se ve el fondo lejos). El fondo
  se tiñe muy poco.
- **Luz propia** (sol + cielo), sin las sombras del motor: sus bordes se
  veían como manchas sobre el agua.
- **Reflejo plano** (`PlanarReflectorComponent`, media resolución) bajo
  la cámara:
  - El mar se dibuja en su propia capa y **no entra** en su reflejo (las
    crestas sobre el plano salían como manchas en escalones).
  - Lejos, la lectura sigue la normal real de la esfera (curvatura): sin
    corte a ninguna distancia.
  - Las olas solo mueven el reflejo un poco en pantalla
    (`reflection_distortion 0,6`): lo cercano no se despega de lo que
    refleja.
  - Fuera de la captura, el reflejo del cielo del entorno.
  - Bajo el agua el reflector se apaga.
- **Refracción**: el fondo se ve doblado por las olas; el desvío se apaga
  en los bordes de la pantalla.
- **Brillo del sol** fino y fuerte con halo suave; las crestas a contraluz
  dejan pasar un poco de luz verdosa.
- **Espuma** dibujada, de bordes limpios:
  - una línea pegada a la arena;
  - líneas que llegan a la orilla y se deshacen;
  - manchas chicas y rápidas solo en la puntita de las crestas más altas
    del mar abierto; se apagan a más de 120–300 u (desde la órbita salían
    como puntitos).
- **Picado fino**: 3 ondas cortas (5,3 / 3,7 / 2,6 de largo, alturas
  0,045 / 0,03 / 0,02) para que el agua se mueva de cerca.
- **Transparencia**: el fondo se ve por el largo del rayo, pero además se
  apaga con la profundidad (×e^(−0,12·prof.)) y con la distancia (60–220 u),
  para que los montes hundidos no se vean como manchas.
- **Fondo**: arena clara en lo bajo y verde azulado en lo hondo, para que
  el agua se vea cristalina y no gris.

## 6. Bucear (`MotionMode.diving`)

- Tocar el agua bajando a ≥ 1,2 → zambullida; si no, nadas en la superficie.
- Bajo el agua: tiende a 2,0, freno 1,1, tope 9, brazada (Espacio) +2,2,
  empuje hacia arriba 1,4, inercia vertical 2,5. No atraviesa el fondo.
- Salir subiendo a ≥ 1,0 → sales volando con ese impulso como un aleteo
  grande. Si no, quedas flotando.
- La cámara está "bajo el agua" si está bajo la **superficie real con
  olas**: niebla turquesa (densidad 0,12) y sin reflector.

## 7. Rendimiento

Dentro de 3 ms de GPU (incluye volver a dibujar la escena para el
reflejo a media resolución). Verificado: 60 FPS en release.

## 8. Pendiente

- Interacción: salpicadura al entrar y salir, estela al nadar o rozar el
  agua, ondas en lagos, mecerse con la ola.
- Reflejo de las nubes cuando existan (`clouds.md`).

## Cielo reflejado fuera del espejo (2026-12-03)

Donde el espejo plano no llega, el agua refleja el degradado del cielo
visible (`sky_zenith`/`sky_horizon` de `SkyRig`, según cuánto sube el rayo
reflejado), no el reflejo del entorno del motor: ese depende de la
intensidad del entorno y, al bajarla a 0,38, no coincidía con el espejo y
se veía un disco claro con borde alrededor del viajero. El paso entre
espejo y cielo es más ancho (12 % del borde de la captura) y el espejo se
captura a 0,75 de la resolución (a 0,5 el reflejo de las alas salía en
escalones).

Además, la marejada (altura, corrimiento y normal) se aplana de 70 a 260 u
de la cámara: la malla lejana es tosca y con olas salía un borde dentado
y una franja oscura (olas de cara a la cámara reflejan menos). Las
manchas de espuma de las crestas usan ruido, no senos multiplicados (salía
una cuadrícula de cuadritos blancos).


## 6. Sin escalones ni aspecto aceitoso (2026-12-04)

El dueño veía el agua "muy aceitosa" y con "quiebres de niveles" entre
lagos y ríos, como una escalera. En capturas: lagos de apenas 1,1 u de
hondo (playas anchas y planas), anillos blancos de espuma paralelos a la
orilla cada ~0,3 u de profundidad (se leían como curvas de nivel o
terrazas) y un color lechoso por la arena que se veía a través.

- **Terreno** (`terrain_sampler.dart`): los lagos se hunden hasta **−5**
  (antes −1,1) y el fondo de los ríos va a **−2,5** (antes −0,84), con
  orillas algo más paradas (×48). Todo sigue al nivel del mar, así que
  ríos y lagos se juntan sin salto.
- **Espuma**: las "líneas que llegan a la orilla" solo en el mar
  (`× swell`); en lagos y ríos queda solo una línea fina y suave pegada
  a la arena (60 %).
- **Color**: `shallow_color (0,08, 0,40, 0,40)`, `deep_color (0,015,
  0,085, 0,15)`, `depth_falloff 0,22` (con lagos de 5 u el centro ya es
  hondo). El fondo se transparenta menos con la profundidad
  (×e^(−0,35·prof.)) y se tiñe más (×(0,32, 0,72, 0,7)).
- **Brillo del sol**: el halo ancho (pow 60) era una mancha blanda que
  parecía grasa; ahora pow 220 × 0,06.

### Orillas suaves (2026-12-04)

El dueño vio cortes raros en las orillas: con el agua ya transparente se
veía bajo ella la pared del río, tan parada que los triángulos del
terreno salían en sierra. Ahora: ríos a −2 con orillas ×22 (antes −2,5 y
×48), lagos a −4 con el borde del ruido más ancho (0,5–0,82): el fondo
baja de a poco.

## Color del agua sin manchas que parpadean (2026-12-04)

- Lo hondo del agua (turquesa → azul hondo) y cuánto se transparenta el
  fondo salen de la **profundidad real del fondo**: se calcula del terreno
  para cada vértice del casquete del mar (atributo `seabed`, en el mismo
  hilo que el oleaje, hasta 60 u). Antes salían del búfer de profundidad,
  que cambiaba de golpe cuando el terreno sumergido cambiaba de detalle:
  manchas azul oscuro se prendían y apagaban en los lagos.
- El búfer de profundidad queda solo para la espuma de la orilla (ahí el
  terreno siempre está fino) y como tope de lo que se ve a través.

## 11. Agua que reacciona: ondas, estelas y chapuzones (2026-12-07)

Pedido del dueño: estela y rocío al volar bajo, la V al nadar o pasar una
montura, ondas que se propagan al tocar el agua, salpicaduras al entrar y
salir y lo que flota se mece. Barato: anillos analíticos, sin simular.

### 11.1 Ondas (`planet/domain/water_ripples.dart`, `WaterRipples`)

- Hasta **24 anillos** vivos (el shader espera exactamente esos). Cada
  toque nace en un punto de la superficie, se abre a 1,1 u/s con largo
  de onda 0,3 u y vive 2,6 s (su energía cae al cuadrado). Si no cabe,
  reemplaza al más apagado; tocar casi el mismo punto en < 0,08 s no
  suma otro (se puede llamar en cada cuadro).
- **API para otras sesiones**: `WorldGame.waterRipples.touch(posición,
  fuerza, {splash})` (también `OceanRenderer.ripples` y
  `SeaWaves.ripples`). Posición = punto del mundo en la superficie;
  fuerza 0..1 (0,1 un pez, 0,4 una criatura que nada, 1 una caída en
  picada); `splash: true` levanta gotas. Para una estela, mejor un
  `WakeEmitter` por cuerpo: `step(dt, posición, altoSobreElAgua,
  enAgua, ripples, size:, surface:)` decide solo cuándo y cuánto tocar.
- Lo que flota se mece: `PlanetFlightWorld.surfaceRadius` suma
  `ripples.height` (0,05 u × energía; la misma forma que dibuja el
  shader), también en lagos y ríos del casquete.
- Es **local de cada PC** (como el polvo o los pasos): no viaja por red;
  cada PC toca el agua con lo que ve moverse, los demás jugadores
  incluidos.

### 11.2 Estelas (`WakeEmitter`)

- **Nadar o flotar moviéndose**: un toque cada 0,45 u (más separados
  cuanto más rápido), fuerza 0,15 + rapidez/6 (tope 0,6) × tamaño. Los
  anillos de un punto que avanza más rápido que ellos (1,1 u/s) arman
  solos la **V**.
- **Volar bajo** (< 2,5 u sobre el agua): rocío bajo el cuerpo, más
  fuerte cuanto más cerca y rápido (pleno a 14 u/s); levanta gotas si
  pasa de 0,35.
- **Entrar y salir**: chapuzón con gotas, más fuerte cuanto más rápido
  se cae.
- Quieto en el agua: una onda suave cada 1,4 s.
- `WorldGame` lo usa para el viajero (tamaño 1) y el ave (1,4; montada,
  2). Las monturas de agua y la fauna (fase5) usan su propio
  `WakeEmitter` o `touch` directo.

### 11.3 Dibujo

- `water.fmat`: los 24 anillos tuercen la normal (pendiente de la misma
  onda que en Dart) y blanquean sus crestas fuertes; el chapuzón deja un
  disco de espuma que se deshace. Solo a menos de 60 u de la cámara
  (bucle de 24 con salida temprana fuera del anillo).
- `splash.fmat`: **gotas** de los anillos con gotas, 20 por anillo
  (480 rectángulos, una llamada): salen hacia afuera y arriba, caen con
  gravedad de juego (7 u/s²) y se apagan a los 0,9 s. Siempre visible
  (sin chapuzón las gotas tienen área cero), así se precompila al cargar.
- Los uniformes solo se reescriben si hay anillos (o se acaban de
  apagar). CPU: ~24 operaciones por consulta de altura.
- **Pendiente**: los lagos de montaña (`lake.fmat`, otro material) no
  dibujan los anillos todavía (sí se mecen al flotar).
