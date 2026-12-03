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
