# Spec: Agua

Estado: **Aprobado (implementado)**. Ajustado con el dueño a partir de
capturas; los valores de abajo son los que le gustaron.

Código: `src/Features/Planet/Domain/SeaWaves.cs`,
`src/Features/Planet/Data/OceanBuilder.cs`,
`src/Features/Planet/Presentation/OceanRenderer.cs`,
`assets/materials/water.gdshader`, física en `FlightPhysics.cs` (`_dive`).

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

## 5. Shader (`water.gdshader`)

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
  olas**: niebla azul verdosa y sin reflector (§6.1).
- **A pie** (2026-12-09) el viajero nada hundido hasta el pecho y bucea
  libre en 3D con C y Espacio, con oxígeno: `pesca_y_cocina.md` §5.3 a
  §5.5. Lo de arriba sigue siendo el buceo del ave y de las monturas.

### 6.1 Que se sienta estar abajo (2026-12-09, fotos de `--foto-nado`)

Con solo la neblina (0,12) el fondo a 3–5 u se veía como arena pálida
bajo el sol, casi sin azul. Ahora, con el mismo fundido de entrada,
`UnderwaterLook` (`planet/domain/UnderwaterLook.cs`):

- Neblina más densa y más azul: densidad **0,2** (a 4 u tapa ~55 %),
  color (0,02; 0,17; 0,27).
- **El rojo se apaga primero**: ganancia por canal (0,7; 0,9; 1,0) en la
  gradación de color, así hasta lo cercano se ve verde azulado.
- Balance de blancos **−0,25** (más frío), viñeta **+0,25** y exposición
  **× 0,88**.
- Todo son números de la gradación que ya corría: no cuesta cuadros.

### 6.2 Bajo el agua bonito (2026-12-09, pedido del dueño)

El dueño: «debajo del agua debería haber algún tipo de filtro… los rayos
del sol, la iluminación tiene que verse bonito… sentirse que uno está
debajo del agua». En el estilo del juego (suave, acuarela), sin copiar.
Todo depende de que la **cámara** esté bajo el agua (con el fundido de
§6.1) y vale buceando a pie, en el ave o montado.

- **Niebla y tinte según la hondura** (`UnderwaterLook`): cerca de la
  superficie, densidad 0,17 y color (0,03; 0,2; 0,28); a **14 u** o más,
  0,3 y casi negro azulado (0,008; 0,06; 0,13), con paso suave. La
  exposición baja de × 0,88 a × 0,65 con la hondura. De noche la niebla
  se oscurece con la luz del día (× 0,15 a 1). Lo de §6.1 (rojo
  apagado, frío, viñeta) sigue.
- **Rayos del sol del motor** (`godRays`) encendidos bajo el agua,
  turquesa claros: 0,3 cerca de la superficie (antes 0,55: con la
  superficie hacían un disco blanco como un foco), × e^(−hondura/9), a la
  mitad en lo hondo; de día. Salen hacia el sol cuando se mira arriba.
- **Columnas de luz** (`UnderwaterFx`, `fishing/presentation/`): 14
  cintas verticales sin luz, con alfa, que bajan 6–13 u desde la
  superficie, de 0,5–1,6 u de ancho, inclinadas hacia donde va la luz
  del sol y de frente a la cámara. Se mecen con las olas (± 0,35 u),
  respiran (alfa × 0,1–1) y se apagan en los bordes, arriba y abajo, cerca
  de la cámara (< 2,3 u) y lejos (> 8,8 u; se reponen a ~11 u). Alfa
  máximo 0,13 × sol × bajo el agua: suaves, no linternas.
- **Cáusticas** (`terrain.gdshader`, parámetro `under_water`): sobre el fondo
  sumergido a < 25–45 u de la cámara, la luz del sol × (1 + 1,6 ·
  cáustica). La cáustica son líneas claras donde se cruzan cinco ondas
  animadas (largos ~1 u); sus vectores son enteros × 2π/64, así se
  repiten justo cada 64 u y no saltan cuando avanza el origen del
  moteado. Más fuertes en lo bajo (× e^(−0,18·hondura)) y donde el sol da
  de frente. Con la cámara bajo el agua, el fondo de un **lago** (sobre el
  nivel del mar) también va con la luz difusa de lo sumergido (antes
  solo el mar: el fondo de los lagos se veía como tierra seca al sol).
  **Pendiente**: sobre el viajero, las rocas y los árboles hundidos
  (`scenery.gdshader`, de otra sesión ahora; el viajero usa el material del
  motor).
- **La superficie desde abajo** (`water.gdshader`): **ventana de Snell**,
  ver §6.2.1 (la primera versión, un disco liso con anillo, se cambió).
  - Los **lagos de montaña** (`lake.gdshader`) hacen la misma cuenta que
    el mar (§6.2.1, tercera versión): rizos finos de abajo, cielo, nubes
    (`CloudReflection`, que el lago tiene desde su espejo, §14) y sol
    dentro de la ventana, y afuera reflexión total con el color del lago
    oscurecido. Casi opaco (0,97). La niebla, el tinte y las cáusticas
    ya valían en los lagos (`isWater` y `surfaceRadius` cuentan su
    nivel).
- **Sin nubes bajo el agua**: con la cámara sumergida (fundido > 0,5) la capa de
  nubes y sus rayos no se dibujan. Su pase va después del agua y sin la
  niebla submarina, y salían blancas delante del fondo (fotos de 939ad9f).
  Las nubes se ven por la ventana de Snell, deformadas (§6.2.1). Ahorra
  el pase de nubes abajo.
- **Motas en suspensión**: 70 puntitos claros en un cubo de 5 u que
  sigue a la cámara (lo que sale por un lado entra por el otro), con
  deriva lenta; se apagan cerca del ojo y en el borde del cubo.
- **Burbujas** del viajero buceando a pie (montado, la burbuja de la
  criatura): 14 al sumergirse, una estela según la rapidez (3,5 por u
  nadada) y una exhalación de 5 cada ~3 s. Suben bamboleándose a
  0,45–0,8 u/s (las grandes, más rápido) y se deshacen en la
  superficie. Hasta 48 a la vez.
- **Sonido**: el pasabajos del ambiente (el de la nube, `audio.md` §9.1)
  al máximo, el viento a 40 % y sin hojas. La música no cambia.
- **Al cruzar la superficie**: el ambiente pasa con la histéresis de
  §6 (entra a 0,12 u bajo la ola, sale a 0,1 u sobre ella) y el fundido
  de 0,2 s; nadando arriba los ojos nunca bajan de 0,24 u sobre el agua
  (`pesca_y_cocina.md` §5.4.1), así que la línea solo se ve al bucear o
  salir.
- **Rendimiento**: sin agua no se dibuja nada nuevo (el nodo se esconde
  y el shader del terreno salta la rama). Abajo: 3 mallas instanciadas
  (14 cintas de 40 triángulos, 70 octaedros, 48 esferas de 128) y una
  rama más en el terreno cercano. `--foto-nado` mide el raster a 3 u de
  hondo y flotando (`medidas.txt`); se mide en release antes de darlo por
  bueno (60 FPS en GTX 1060).
- **Fotos**: `--foto-nado` suma las vistas 7–15: a 1, 3 y 5 u de hondo
  al frente y mirando arriba (1.ª persona), a 3 u en 3.ª, la cámara
  cruzando la superficie y a 10 u mirando arriba (busca agua de ≥ 12 u;
  si no hay, la salta). Mirando arriba mide el raster a 3, 5 y 10 u.

### 6.2.1 La superficie vista desde abajo (2026-12-09, segunda versión)

El dueño, buceando y mirando arriba: «debería verse la superficie, pero
distorsionada con el agua. Se ve horrible. Salgo y de repente aparecen
las nubes». La primera versión mostraba la escena plana teñida dentro de
un cono: un disco blanco celeste liso, como un foco, con un anillo en U,
sin olas ni nubes. Las nubes reales se apagan bajo el agua, así que al
salir aparecían de golpe.

- **Refracción de verdad**: el rayo que sube se dobla al salir al aire
  (`refract`, índice 1,33) con la normal de las olas (`WaterNormal`, la
  misma de arriba, con la inclinación × 2,5 para que se note). Lo que
  sale se colorea con el **cielo analítico** del agua (`sky_horizon` a
  `sky_zenith` según lo alto), las **nubes** (`CloudReflection`, las
  mismas formas que se reflejan desde arriba) y el **sol**: un punto
  chico (pow 700 × 1,6) y un halo localizado (pow 40 × 0,18). Todo se
  deforma y se mueve con las olas. Teñido (0,62; 0,86; 0,88) y apagado
  de noche.
- **Ventana**: donde el rayo sí sale (sin reflexión total), con el borde
  suave según lo alto del rayo afuera (smoothstep 0–0,35): cerca del
  borde casi todo es reflejo, como en el agua de verdad. Sin anillo.
- **Afuera de la ventana**: reflexión total, el color hondo del agua
  × 0,7, apenas más claro en las crestas.
- **Al cruzar la superficie con la cámara**: un salpicón donde la cruza
  (`waterRipples.touch`, fuerza 0,45). Las nubes de verdad vuelven a
  la mitad del fundido de 0,2 s; como bajo el agua ya se veían por la
  ventana, no «aparecen».
- **Los lagos** (`lake.gdshader`): la misma cuenta (ver §6.2 y la tercera
  versión abajo).
- **Costo**: la rama de abajo solo corre mirando la cara de atrás del
  agua (bajo el agua). Una refracción y dos muestras de nube por píxel,
  sin leer la escena. Se mide con `--foto-nado` (vistas 8, 10 y 12 a 1,
  3 y 5 u mirando arriba; 14 cruzando).

#### 6.2.1.1 Tercera versión (2026-12-10, fotos de 7b04e9e)

En las fotos de release (`--foto-nado` 8, 10 y 12, mirando arriba a 1, 3
y 5 u) la ventana salía como una **lente azul gigante con borde liso**,
«horrible»: la ventana era la de verdad, pero (1) el picado de arriba es
largo (2,6–5,3 u) y a esa distancia la superficie es lisa, así que el
borde quedaba perfecto como el de una burbuja; (2) la niebla del motor
(exponencial, va después del shader) apagaba el cielo hasta el azul de
la niebla; (3) las nubes casi no se veían.

- **Rizos finos de abajo** (`UnderRipples`): cinco ondas cortas
  (0,61; 0,37; 0,23; 0,14 y 0,09 u; pendiente 0,13 → 0,08) con las
  crestas torcidas y la fuerza cambiando por zonas (si no, salía una
  grilla de manchas iguales), en
  coordenadas relativas a la cámara, cada una apagada entre 25 y 70
  veces su largo de distancia (antes de ser más chica que un píxel) y
  todo −45 % de 3 a 12 u. Se
  suman a la marejada (× 2,5). Rompen el borde de la ventana en ondas y
  hacen temblar el cielo de adentro, como el agua de verdad.
- **Borde corto**: smoothstep 0–0,12 de lo alto del rayo afuera (antes
  0,35): el borde lo dibujan los rizos, no un degradado ancho.
- **Cielo claro**: el cielo de la ventana se aclara hacia blanco
  (35 % en el cénit, 65 % en el borde; visto desde abajo es lo más claro
  que hay), tinte suave (0,78; 0,95; 0,97), nubes con su cobertura
  entera, sol más marcado (pow 700 × 2,5 + pow 60 × 0,35).
- **Contra la niebla**: lo que se ve por la ventana se multiplica por
  `exp(0,75 · densidad · distancia)` (tope × 8; la densidad es la de la
  niebla del motor, `fog.params1.x`): la niebla le quita solo un cuarto
  de lo que le quitaría y la ventana sigue siendo lo más claro mirando
  arriba también a 5 u.
- **Afuera**: el agua honda × 0,55, con crestas apenas más claras según
  los rizos.
- **Costo** (release, `--foto-nado`, raster medio del cuadro, RTX
  5070): mirando arriba 1,23 ms a 3 u, 1,13 a 5 u y 1,20 a 10 u, contra
  1,19 al frente a 3 u y 1,12 flotando: no se nota. La rama corre solo
  en la cara de atrás. Fotos a 1, 5 y 10 u: techo claro que ondula, sol y
  nubes en la ventana, borde roto, sin lente ni pared azul.

#### 6.2.1.2 La orilla, los árboles y el ave doblados (2026-12-11)

En la ventana de Snell se veían solo el cielo, las nubes y el sol
(calculados). Ahora también **lo que hay sobre el agua**: la orilla, los
árboles, el ave, el viajero de arriba. El rayo que sale al aire
(`rd_air`, ya doblado por la marejada y los rizos) se busca en la imagen
ya dibujada (`AboveWater`, como un reflejo de pantalla). Son 10 pasos
que crecen × 1,55 (de 1,2 a ~65 u). Hay choque si lo dibujado está justo
detrás del punto del rayo (grosor: 60 % de lo recorrido) y más allá de
la superficie. Con 7 pasos × 1,9 y grosor 40 %, la orilla salía en
manchas sueltas. Si no hay choque, queda el cielo calculado.

- **Sin la niebla del agua en el tramo de aire**: con la cámara abajo,
  el motor nubla lo dibujado con la niebla del agua (0,17/u) en todo el
  camino, también por el aire. Así la orilla a 15 u salía azul como el
  fondo y no se veía nada (primeras fotos). Se le quita esa niebla:
  `(c − color·(1 − e)) / e`, con `e = exp(−densidad · distancia)`. Si
  `e` < 0,04–0,12, se apaga (ya no queda qué recuperar). La del tramo
  bajo el agua la pone la superficie, como al cielo. Después se tiñe
  con el agua (0,8; 0,95; 0,97).
- Se apaga en los bordes de la pantalla (6 %): fuera de la imagen no
  hay nada que leer y el cielo calculado lo reemplaza.
- Corre solo dentro de la ventana (`window` > 0,01) y en la cara de
  atrás.
- Por ahora solo en el mar y los ríos (`water.gdshader`). Los lagos
  (`lake.gdshader`) no leen la imagen dibujada (solo el espejo plano):
  queda para después.
- Fotos: `--foto-nado` 16 (a 2,5 u de hondo, a 6 u de la tierra,
  mirando a la orilla) y 17 (lo mismo, más arriba).
- **Costo** (release, raster medio, RTX 5070): mirando arriba a 3 u
  1,20 ms (antes 1,09), a 5 u 1,09, a 10 u 1,11; la orilla 1,08;
  flotando 1,01. Fotos en `nado_v8`: la orilla verde doblada por los
  rizos en la ventana.

#### 6.2.1.3 Cuarta versión: casi transparente (2026-12-13, TABLERO 7)

El dueño: mirando hacia arriba, la superficie se veía «rara». Quiere verla
casi transparente: si miras un árbol desde abajo, que se vea el árbol con
poca distorsión. La versión 6.2.1.2 buscaba lo de arriba en la dirección
doblada. Con la ventana de Snell real (49°), la orilla salía aplastada
contra el borde y en manchas.

- **Se lee derecho**: dentro de la ventana se muestra la imagen que está
  detrás de la superficie (`ThroughSurface`), corrida solo por la
  inclinación chica de la superficie (× 0,5 u en pantalla). Ya no hay
  búsqueda por pasos.
- **Dobla poco**: la marejada pesa × 0,4 y los rizos × 0,45 (antes × 1 y
  × 1). Los rizos siguen rompiendo el borde de la ventana.
- **Ventana más abierta**: índice 1,1 en vez de 1,33. El borde queda a
  ~65° de la vertical (antes 49°), así una orilla o un árbol a media
  altura caen dentro. Decisión artística (lo pidió el dueño): menos
  física, más legible.
- **Sin la niebla del agua en el tramo de aire**: igual que en 6.2.1.2,
  con `e` desde 0,02 (fundido 0,02–0,06). Más lejos, o el cielo (que
  no tiene nada detrás), manda el cielo calculado de siempre: nubes y
  sol.
- Tinte más suave (0,86; 0,97; 0,98). Afuera de la ventana, la
  reflexión total de siempre.
- Fotos: `--foto-nado` 16 y 17 (la orilla desde abajo).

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

- **Terreno** (`TerrainSampler.cs`): los lagos se hunden hasta **−5**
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

### 11.1 Ondas (`planet/domain/WaterRipples.cs`, `WaterRipples`)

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

- `water.gdshader`: los 24 anillos tuercen la normal (pendiente de la misma
  onda que en Dart, con tope suave de 0,1 al sumarse varios: sin él, el
  agua quieta alrededor del jugador parecía un disco rayado, 2026-12-30) y
  blanquean sus crestas fuertes; el chapuzón deja un
  disco de espuma que se deshace. Solo a menos de 60 u de la cámara
  (bucle de 24 con salida temprana fuera del anillo).
- `splash.gdshader`: **gotas** de los anillos con gotas, 20 por anillo
  (480 rectángulos, una llamada): salen hacia afuera y arriba, caen con
  gravedad de juego (7 u/s²) y se apagan a los 0,9 s. Siempre visible
  (sin chapuzón las gotas tienen área cero), así se precompila al cargar.
- Los uniformes solo se reescriben si hay anillos (o se acaban de
  apagar). CPU: ~24 operaciones por consulta de altura.
- Los lagos de montaña (`lake.gdshader`) y el agua de celdas (`liquid.gdshader`,
  solo en la tapa) dibujan los mismos anillos: `RippleUniforms` los arma
  una vez por cuadro en `WorldGame.rippleUniforms` y los copia a cada
  material solo si cambiaron (2026-12-08).

## 12. Agua líquida por celdas: canales, baldes, cascadas y corriente (2026-12-07)

Estado: **Aprobado** (pedido del dueño del 2026-12-07; lo abierto va en
§12.10 con la recomendación, que es lo que se implementa).

Pedido: que el agua sea líquida de verdad y se moldee con los voxels de
`picar.md`.
- **Canales**: cavas un camino desde un lago o un río y el agua lo sigue
  (un riachito hasta tu pueblo, un laguito en el pueblo).
- **Balde**: tomas agua, la llevas, haces un hoyo, la echas y queda ahí.
- **Cascadas**: un hoyo arriba de una piedra con agua que le traes; el
  agua cae por el borde y sigue su curso abajo.
- **Corriente**: el agua que corre te arrastra a ti y a lo que tires
  (para armar automatizaciones).

Código: `src/Features/Liquid/` (dominio `LiquidSim.cs`, adaptador
`PlanetLiquidTerrain.cs`, malla `LiquidMesher.cs`, controlador
`LiquidController.cs`), `assets/materials/liquid.gdshader`.

### 12.1 Celdas y niveles

- Las celdas son los cubitos de `picar.md` §2 (`VoxelGrid`, 0,15 u de
  ancho y de alto, misma clave entera). Cada celda con agua guarda un
  **nivel entero de 1 a 64** (64 = llena). Entero: da lo mismo en todas
  las PCs.
- El mar, los ríos y los lagos de la semilla **no** son celdas: siguen
  siendo las superficies de siempre (§1–§11) y cuentan como **fuentes
  infinitas** (y desagües). En una columna con agua natural, toda celda
  hasta la capa de su superficie (`sourceTop`, la última capa que queda
  al menos a media altura bajo el agua) es fuente.
- Una celda de aire **al lado** de una columna con agua natural y en una
  capa ≤ su `sourceTop` se llena sola (64) cada paso que está despierta:
  así el canal se llena hasta el nivel del lago (vasos comunicantes). Se
  ignora el fondo de esa columna (la orilla no tapa el canal: el jugador
  no puede picar las columnas con agua).
- El agua que entra a una fuente desaparece (el mar se la traga).

### 12.2 Reglas de un paso (`LiquidSim.tick`)

Paso fijo de **10 Hz**. Solo se revisan las celdas **despiertas** (las
que cambiaron o tienen una vecina que cambió), en orden fijo: capa de
abajo primero y luego por clave. Cada celda con agua:

1. **Abajo**: si la de abajo no es sólida, le pasa todo lo que quepa (si
   es fuente, el agua se va).
2. **A los lados** (4 vecinas de la misma capa, no sólidas): si tiene
   ≥ 4, se reparte en partes iguales con las vecinas que tienen menos de
   lo suyo − 1 (lo que no se divide exacto queda en la celda). Una
   vecina con aire abajo recibe y en el paso siguiente lo deja caer: así
   sale la **cascada**.
3. **Charco** (2026-12-09): una celda con ≤ 16 sobre suelo sólido, sin
   agua encima y sin agua natural al lado que la llene, pierde 1 cada
   **10 pasos** (se evapora). Con niveles enteros el reparto se para en
   una loma de un nivel por celda; sin esto un balde en la piedra quedaba
   para siempre. Antes la película de ≤ 3 se secaba de golpe.
4. **Se escurre**: sobre la capa natural de arriba de una columna sin
   picar (tierra, pasto, arena, nieve o barro; la piedra no) pierde 1
   cada **8 pasos** (antes 2 por paso: un balde en el pasto duraba 1 s).
   Un arroyo que escapa de tus obras por el campo se acaba solo; en un
   hoyo picado, sobre cubitos puestos o sobre piedra, lo hondo se queda.
   Lo que pasa «cada N pasos» va desfasado por columna
   (`(paso + columna) % N`): igual en todas las PCs y los charcos no bajan
   todos a la vez. Una celda que se está secando se sigue mirando cada
   paso hasta que se acaba.
5. **Dentro de algo sólido** (pusiste un cubito encima): sube a la de
   arriba (o se pierde si está tapada).

- Las vecinas al otro lado de una arista de la cara del cubo cuentan como
  pared (como en `picar.md` §9).
- Tope por paso: **1 500 celdas**; si hay más despiertas, las que faltan
  van primero en el paso siguiente (una inundación grande se ve más
  lenta, el juego no se traba). Un paso se puede repartir en varios
  cuadros (≤ 300 celdas y ≤ 0,6 ms por cuadro): el resultado no depende
  de los FPS.
- **Presión**: con niveles enteros un canal quedaría en pendiente de un
  nivel por celda y el agua no llegaría a más de ~64 celdas (10 u). Una
  celda llena que se llena desde una fuente, tiene agua encima o recibió
  un empujón de una celda con presión empuja lo que no se divide exacto a
  sus vecinas (nunca de vuelta hacia de donde vino). Así un canal largo
  se llena entero hasta el nivel del lago y queda quieto.
- Tope total: **60 000 celdas** con agua por mundo; pasado eso, lo que
  echa el balde se derrama y se pierde (sin mensaje).

### 12.3 Corriente (`LiquidSim.currentAt`)

- Cada paso, lo que una celda pasa a una vecina de su capa suma a su
  **flujo** (i, j en la cara). El flujo se suaviza (× 0,7 por paso) y se
  vuelve velocidad: niveles por paso / 64 × ancho de la columna × 10 Hz,
  con tope **1,6 u/s**.
- `currentAt(posición)` da esa velocidad en el mundo (u/s, tangente al
  planeta), o cero fuera del agua de celdas. El mar y los lagos quietos no
  tienen corriente.
- **Arrastra**: al viajero que nada en agua de celdas (`WorldGame.carry`
  × 0,8) y a los objetos tirados que flotan (§12.11). Así un canal lleva
  lo que le tiras hasta donde termina: la base de las automatizaciones.
- **Se ve** (§12.6): vetas de espuma que corren con el agua.

### 12.4 Balde

- `balde` (madera 4 + cuerda 1, a mano; se aprende al recoger cuerda).
  Clic mirando agua (a tu alcance): se llena y pasa a `balde_agua`. Del
  mar, un río o un lago no se acaba nunca; de las celdas, saca hasta
  **512** (8 celdas llenas) de la celda que miras y sus vecinas
  conectadas (con menos de 64 no saca nada).
- `balde_agua`, clic: **se vacía en cualquier lado y nunca falla**
  (2026-12-09, el dueño: «el agua debería de poder tirar en cualquier
  lado… se tiene que comportar como un líquido»). Vuelve a ser `balde`.
  - Mirando el mar, un río o un lago, **aunque esté lejos** (hasta 8 u,
    desde la orilla): el agua vuelve al agua (salpica).
  - Mirando suelo o agua de celdas a tu alcance: echa 512 en la celda de
    aire de delante, llenando primero su capa (hasta 9 celdas de aire
    conectadas) y luego hacia arriba. Si la celda quedó dentro de algo
    sólido sube hasta el aire (`LiquidSim.pour`).
  - Mirando otra cosa (el cielo, lejos): a tus pies; parado en el agua
    natural, vuelve a ella.
  - Lo que no cabe se derrama y se pierde: nunca sale «no cabe».
- Como líquido (§12.2): sobre suelo plano se extiende en un charco, en
  pendiente escurre cuesta abajo y se va: en el pasto se escurre en
  ~4 s; en la piedra se evapora en ~7 s. En un hoyo picado lo llena y se
  queda (un balde llena uno de 3 × 3 cubitos, 0,45 u, y casi una capa
  más). Lo prueban `liquid_sim_test` («un balde volcado se porta como
  líquido»).
- **Se descubre solo** (2026-12-09, el dueño no supo usarlo): con el
  balde en la mano, el aviso de abajo dice qué hace el clic según lo que
  miras (`BucketRules.hint`, lo muestra el aviso de la granja):

  | Balde | Miras | Aviso |
  |---|---|---|
  | vacío | mar, río, lago o celdas con ≥ 64 | «Clic  Llenar el balde» |
  | vacío | otra cosa (tierra, cielo, agua lejos o con menos de 64) | (nada) |
  | lleno | huerta arada (`granja.md` §4.4) | «Clic  Regar la huerta con el balde» |
  | lleno | mar, río o lago (≤ 8 u) | «Clic  Vaciar el balde en el agua» |
  | lleno | otra cosa | «Clic  Vaciar el balde» |

  **Menos avisos** (2026-12-09, `ui.md` R11): bajo la mira va solo la
  acción que hace el clic ahora, con su tecla; el clic que no hace nada
  (llenar mirando tierra, agua lejos o celdas con menos de 64) va en
  silencio, sin aviso ni mensaje. Que alcanza se sabe antes de sacar
  (`LiquidSim.reachable`, mira sin tocar).
- **Lleno o vacío se ve**: el ícono de la barra tiene la boca oscura
  (vacío) o azul con gotas (lleno). En la mano (1.ª y 3.ª persona) el
  balde es **abierto** (2026-12-10, el dueño: «cuando se llena el balde…
  tiene que también verse que está lleno»): paredes de afuera en duelas,
  aro oscuro, paredes y fondo de adentro oscuros (vacío se lee de un
  vistazo) y, lleno, **el agua adentro**, 0,005 bajo el borde
  (`ResourceMeshes.bucketWaterAt`): un disco azul (borde 0,3 / 0,58 /
  0,86, centro claro 0,62 / 0,84 / 1,0), nodo aparte (`agua-balde`) que
  **chapotea un poco** (`BucketSlosh`): un péndulo amortiguado (1,7 Hz,
  amortiguación 0,16, se calma en ~1 s) que queda nivelado con el mundo
  y se ladea contra la aceleración de la mano (atan(a / g), tope 0,3
  rad); nunca se aparta más de 0,22 rad del eje del balde (no atraviesa
  las paredes al inclinarlo). Antes (2026-12-09) era un disco claro
  pegado sobre la tapa opaca del aro y se veía gris. Lo prueban
  `bucket_full_test` (caras hacia afuera y adentro, el agua cabe, el
  chapoteo se ladea hacia atrás, se mece y se calma).
- **En la mano** (`combate.md` §18.28, la mano es de Combate): colgado
  del asa, con la boca siempre hacia arriba en el mundo; al echar el agua
  (en el suelo o regando) se inclina hacia adelante
  (`CampController.pourHeld`).
- **Riega la huerta**: lleno, mirando huerta arada, moja 5 × 5 celdas de
  una vez y queda vacío (`granja.md` §4.4).
- El clic con el balde es del balde fuera de una pelea propia: el combate
  no lo toma por haber algo cerca (`CombatController`, `combate.md`
  §18.28).
- La regadera de la granja ya se llena en cualquier agua donde
  `FlightWorld.isWater` dé verdadero, incluidas las celdas hondas.

### 12.5 Física (nadar)

- `PlanetFlightWorld.liquidSurface` (lo pone el controlador): en una
  columna con agua de celdas de al menos **0,25 u** de hondo apoyada en
  el suelo, da el radio de su superficie. Con eso `surfaceRadius`,
  `isWater` y bucear funcionan igual que en un lago. Más bajito (un
  charco, el fondo de un canal) se camina.
- Los trozos con agua se piden como trozos de voxels
  (`DigController.wantChunks`): el suelo bajo el agua es el de los
  cubitos, no el de alturas, y el agua calza con él.

### 12.6 Dibujo (`liquid.gdshader`)

- Una malla por trozo con agua (16 × 16 columnas), solo a menos de
  **120 u**: tapa a la altura del nivel de cada celda (sin tapa si hay
  agua encima) y costados donde la vecina no tiene agua ni es sólida
  (hasta el nivel de la vecina). Las celdas que caen se dibujan como
  cortina (la cascada).
- Color de vértice: la corriente en el mundo (rgb = dirección × ½ + ½) y
  el tipo de cara (alfa: 1 tapa, 0,5 costado, 0 cascada). El shader
  mueve ondas finas en el sentido de la corriente, pone espuma en la
  cascada (rayas que bajan) y usa el mismo color limpio y casi incoloro
  de los lagos, con transparencia según el ángulo.
- **Vetas de corriente** (2026-12-09, el dueño: «que se vea que el agua
  si tiene inclinación genera corriente»): en la tapa, a menos de 50 u,
  rayas de espuma cortas en carriles a lo largo de la corriente que
  avanzan a su velocidad. Mapa de flujo de dos fases de 2 s que se funden
  (no se estiran con el tiempo); aparecen desde 0,06 u/s y son plenas
  desde ~0,5 u/s. Agua quieta: sin vetas. Reemplazan los puntos que
  parpadeaban en la corriente rápida.
- Se rehace una malla como mucho 4 veces por segundo y ≤ 2 por cuadro.
  El pie de una cascada toca `WaterRipples` con gotas cada 0,4 s (§11):
  salen las gotas y los anillos (§11.3, también en el agua de celdas).

### 12.7 Guardado y coop

- Guardado: `mundos/<semilla>/agua.json`, `{"v":1,"c":[clave, nivel,
  …]}`, cada ~10 s si cambió y al salir (el anfitrión o quien juega
  solo). Al cargar, todas las celdas despiertan.
- Coop: **el anfitrión manda**. Todas las PCs simulan igual (mismas
  reglas, mismo orden), pero las acciones llegan con retraso, así que el
  anfitrión manda cada 0,5 s los trozos que cambiaron:
  `{"k":"aguatrozo","t":trozo,"w":[clave, nivel, …]}` (reemplaza el agua
  de ese trozo). El invitado pide todo con `{"k":"aguahola"}` y el
  anfitrión responde `{"k":"aguamundo","para":id,"w":{…}}`.
- El balde se comparte: `{"k":"balde","c":clave,"n":±cantidad}` (echar o
  sacar), lo aplican todos. Picar y poner ya viajan con `voxel`
  (`picar.md` §4) y cada PC despierta el agua de al lado.
- La malla nunca viaja.

### 12.8 Rendimiento (60 FPS en GTX 1060, ≤ 1 ms de CPU)

- Simulación: ≤ 300 celdas y ≤ 0,6 ms por cuadro. Sin nada despierto, 0.
  Medido (AOT, 2026-12-07) inundando un hoyo de 40 × 40 × 4 desde un
  lago, lo peor que se espera: 0,4–0,75 ms por cuadro de media y ~1,1 ms
  el p99 (el cuadro en que arranca un paso ordena ~3 000 celdas). Un
  canal o un laguito normal: unas décimas de ms. Falta medirlo en el
  juego con `--medir`.
- Lo natural de cada columna (capa de arriba, `sourceTop`) se calcula
  una vez y se guarda (hasta 100 000 columnas; ~20 µs cada una nueva, ≤ 24
  nuevas por cuadro: si faltan, la celda espera al paso siguiente).
- Mallas: ≤ 2 por cuadro, ~0,2–1 ms cada una (solo celdas con agua).
- GPU: una llamada por trozo con agua a la vista (pocos), material
  transparente sencillo, sin sombras.
- Física: `liquidSurface` primero revisa si hay agua de celdas en ese
  trozo (un mapa); la columna se guarda hasta el próximo paso.

### 12.9 API para otras sesiones

`LiquidController` (y `LiquidSim` en su campo `sim`):
- `levelAt(celda)` → 0..64 (64 también en una fuente natural);
- `pour(celda, cantidad)` → lo que cupo; `take(celda, cantidad)` → lo
  que sacó (de la celda y sus vecinas con agua; de una fuente, todo);
- `currentAt(posición)` → velocidad del agua (u/s, mundo);
- `isWet(posición)` → si hay agua (de celdas o natural) en ese punto;
- `cellAt(posición)` → la clave de la celda.

Para la granja: regar desde un canal = `levelAt` > 0 en una celda vecina
a la parcela. Para la construcción: las piezas sólidas que tapan agua
deben avisar con `wake(celda)` (o ponerse como cubitos).

### 12.10 Decisiones (con la recomendación que se implementa)

1. ¿Volumen que se conserva o niveles que se apagan con la distancia? →
   **Se conserva** (como el agua de un balde de verdad), con fuentes
   infinitas en el agua natural. Para que no inunde el mundo: se escurre
   en el suelo natural sin picar y se seca la película.
2. ¿Agua del mar dentro de la simulación? → No: el mar y los lagos son
   fuentes fijas (costaría millones de celdas).
3. ¿Presión (agua que sube por un tubo en U)? → No en v1: el canal se
   llena hasta el nivel del lago por las fuentes; una U se llena desde
   arriba.
4. ¿Simular lejos? → Solo lo despierto, y a menos de 250 u de algún
   jugador de esta PC; lo demás espera dormido.
5. Pendiente: agua que cruza aristas de cara; que el agua arrastre
   criaturas; medir en el juego. (Los objetos tirados ya flotan y su
   posición viaja por coop: §12.11.)

### 12.11 Lo que flota (2026-12-09, pedido del dueño)

El dueño: «tirar objetos… y los objetos que caen en el agua siguen la
corriente». Dominio: `liquid/domain/FloatSim.cs` (`FloatRules`,
`FloatBody`, `FloatWater`); lo aplica `LiquidController`.

- **Qué flota**: todo menos piedra, pedernal, cristal, conchas, el hacha
  de piedra, las armas de metal y el catalejo (`FloatRules.sinkers`, y
  cualquier id con «piedra»): esos **se hunden** a 0,35 u/s hasta el
  fondo y ahí quedan (se sacan buceando), sin que los mueva la corriente.
- **Lo que flota** va en la superficie (1 cm hundido). Cada paso su
  velocidad se acerca un 30 % a la del agua (tope 1,6 u/s, tangente al
  planeta). En agua quieta se frena (× 0,75 por paso) y queda en su sitio
  **meciéndose** (±1,2 cm, 0,55 vueltas/s, fase según el id; solo se
  dibuja). Si el paso siguiente cae fuera del agua, la orilla lo frena.
- **El agua** (`FloatWater`): la superficie de las celdas (cualquier
  hondura, también un charco) y si no la natural (mar, lagos, ríos); el
  fondo es lo sólido bajo las celdas o `floorRadius`. Corriente: la de
  las celdas (§12.3) y, en el agua natural,
  `LiquidController.naturalCurrent`: los ríos corren (§12.13); el mar y
  los lagos están quietos y lo que cae ahí se mece.
- **Entra al agua** el suelto que toca la superficie (a ≤ 0,06 u),
  mirado donde se ve (`CampView.dropShownAt`), a menos de 60 u de ti;
  salpica un poco. **Sale** cuando el agua se seca bajo él (un charco que
  se evapora): vuelve a ser un suelto que cae (`DropFall`).
- **Paso fijo** de 10 Hz como `LiquidSim`, en orden de id: el mismo agua
  da lo mismo en todas las PCs. `DropRecord.position` sigue al cuerpo
  (recoger y guardar ven dónde está). Se dibuja interpolado entre pasos
  (`LiquidController.dropAfloat`, lo pregunta `CampView.dropAfloat`).
- **Coop**: todos simulan; el anfitrión manda cada 1 s dónde va lo que
  se mueve, `{"k":"flota","d":[id, x, y, z, …]}`, y los demás lo ponen
  ahí. Serializable: `FloatBody.toJson`/`fromJson`.
- **Rendimiento**: ≤ 0,3 ms por cuadro. Un paso por objeto en el agua
  son 2–3 lecturas de columna (~80 capas como mucho cada una); con 50
  objetos flotando, ~0,1 ms cada 0,1 s. Los de más de 60 u no entran.
- **Falta**: los troncos caídos (`recursos.md`, sesión de Recursos) y
  las flechas (`combate.md`) son de otras sesiones, y las hojas que caen
  al agua son de Clima; usan `FloatRules.step` con un `FloatBody` propio
  y `LiquidController.floatWater`.
  La corriente de los ríos: §12.13. Fotos del canal y del río en
  `--foto-balde`: §12.12.
- Pruebas: `FloatSimTest.cs` (la corriente lo lleva, en agua quieta
  se mece, la piedra se hunde, la orilla lo frena, determinista).


### 12.12 El chorro, el charco y la tierra mojada (2026-12-10, pedido del dueño)

El dueño, con las fotos de 7b04e9e: el balde se inclinaba pero no caía
agua ni quedaba charco. «El agua debería de poder tirar en cualquier
lado… comportar como un líquido».

- **Chorro** (`PourArc`, dominio; `PourStreams`, vista): al vaciar el
  balde lleno sale un tubo de agua de la **boca que se ve** (la del balde
  de la vista en 1.ª persona, la del cuerpo en 3.ª:
  `CampController.bucketMouth`) hasta donde se echa. Asoma 0,14 s
  después del clic (el balde ya pasó media inclinación), sale 0,6 s y
  cae en una parábola (de lado parejo, de arriba abajo con s², g = 9
  u/s²; tarda √(2 h / g) entre 0,12 y 0,6 s). La cola cae detrás: no se
  corta de golpe. Grueso como la boca (× 0,7) arriba, 0,03 u abajo,
  puntas afinadas. Material del agua de celdas como cascada (rayas de
  espuma que bajan). 72 vértices, rehechos solo mientras se ve (< 1,4 s).
- **Moja recién al llegar**: el agua entra a la simulación (o vuelve al
  mar o al lago) cuando la punta del chorro toca, no al clic. Mientras el
  chorro pega: gotas (`WaterRipples` con salpicón y 4 partículas azules
  cada 0,08 s). Sin boca a la vista (montado, nadando) moja enseguida.
- **Al mar, a un río o a un lago**: el chorro va al agua (hasta 8 u
  desde la orilla) y salpica; siempre funciona (§12.4).
- **En la huerta** (`granja.md` §4.4): el chorro va al cuadro que miras
  y lo riega (5 × 5).
- **El charco** es el de §12.2: se abre, escurre cuesta abajo y se seca
  o se escurre en segundos.
- **Tierra mojada** (`WetPatch`, `WetPatches`): donde cayó, el suelo
  queda oscuro (mancha pegada al terreno, `GroundDecalMesh`, alfa 0,42,
  tinte 0,1 / 0,12 / 0,13). Crece de 0,35 a 0,95 u en 2,5 s mientras el
  charco se abre, sigue oscura mientras haya agua encima y se aclara en
  25 s después (se absorbe). Entra con fundido de 0,2 s. Tope 24 manchas
  (la más vieja se va).
- **Coop**: el chorro y la mancha solo los ve quien echa (v1); el agua
  viaja como siempre (`{"k":"balde"}`, al llegar el chorro).
- **Rendimiento**: un chorro y unas manchas: < 0,05 ms de CPU, una
  llamada de dibujo cada uno.
- **Fotos** (`--foto-balde`): en los pasos «…echa» se echa de verdad
  mirando un poco abajo (0,42 rad) y el chorro queda entero a media
  caída para la foto; luego «charco» y «charco_3p» (0,6 rad abajo, con el
  balde vacío). **Canal**: «canal_cava» pica una zanja de 6 u delante
  (`DigController.carveAt`, 21 golpes, un pozo en la punta) y un
  manantial echa un balde cada 0,3 s en la punta; «canal» tira un palo y
  una madera al pozo; «canal_lleva», 3 s después, lo que flota se fue con
  la corriente. Luego el río (§12.13).
- Pruebas: `pour_arc_test` (de la boca al suelo, cae cada vez más
  parado, sale, cae entero y se corta por arriba, moja al llegar),
  `wet_patch_test`.

### 12.13 Los ríos corren (2026-12-10, pedido del dueño)

«Que los ríos naturales tengan corriente y lo que flota siga su curso».
Dominio: `planet/domain/RiverCurrent.cs` (`RiverCurrent`), que solo
lee `TerrainSampler.climate` (no cambia el terreno; acordado con la
sesión del mundo, `worldgen.md` §14).

- Los cauces van por el **cero de la rareza** (`_height`): el río corre
  a lo largo de esa línea, perpendicular a la pendiente de la rareza
  (medida con diferencias centradas a 6 u), y **hacia donde baja la
  continentalidad** (al mar).
- **Rapidez** 0,9 u/s al centro del cauce, que se apaga hacia la orilla
  (|rareza| / (ancho + 2/22), suave de 0,35 a 1). Cero en el mar y la
  plataforma (continentalidad < 0,02) y fuera del cauce (los lagos de
  llanura y de montaña quietos, salvo donde un río los cruza).
- Lo engancha `LiquidController` en `naturalCurrent` al cargar el
  planeta: **lo que flota sigue el río** (§12.11). El viajero no (nadar
  en un río no arrastra, v1).
- **Coste**: cinco `climate` por medida nueva (~0,1 ms); se guardan por
  cuadrito de 1,5 u (hasta 8 192). Solo se pregunta por lo que flota.
- **Falta**: la superficie del río todavía no muestra las vetas de la
  corriente (es `water.gdshader`, del mar); donde la continentalidad casi no
  cambia el sentido puede invertirse a tramos y lo que flota se queda
  quieto ahí.
- **Fotos** (`--foto-balde`): «rio_llega» busca el río más cerca del
  inicio y se para en su orilla mirando el agua (espera 10 s a que
  cargue); «rio» tira tres cosas río arriba; «rio_lleva», 3 s después,
  bajaron con el agua.
- Pruebas: `river_current_test` (a lo largo del cauce, hacia el mar,
  quieto en la orilla; en la semilla 42, siguiendo la corriente 30 u se
  sigue en el río más del 80 % de los pasos; el mar sin corriente).

## 13. Nenúfares (2026-12-09, pedido del dueño)

El dueño quiere «lily pads» en el agua: hojas redondas y planas, a veces
con flor, en lagos y aguas quietas de poca hondura cerca de la orilla,
que se mezan con las olas y se aparten al pasar nadando o con la montura.
Baratos y por semilla.

### 13.1 Dónde (`LilyPadField`, `LilyRules`)

- En la rejilla de lo chico del suelo (`SmallNodeField`, celdas de
  ~3,2 u, trozos de 16 × 16 en un isolate), capa de ids 30.
- Por celda, con su propia tirada de la semilla: 35 % de un **grupo**
  si el agua ahí tiene **0,05–1,4 u** de hondura y casi **sin oleaje**
  (`swell` ≤ 0,08: lagos, ríos, caletas; también los lagos de montaña,
  a su nivel). Lo bajo queda cerca de la orilla solo.
- Cada grupo: 4–9 hojas a menos de 0,7 u de su centro, cada una en agua
  de 0,05–1,4 u (las que caen en la orilla o en lo hondo no salen);
  radio 0,08–0,15 u, giro al azar y 20 % con flor.
- El nivel del agua quieta se guarda con la hoja al armarla: dibujarla
  no vuelve a muestrear el terreno.

### 13.2 Se mecen y se apartan (`LilyPush`)

- **Olas:** cada hoja suma el alto de las ondas (§11.1,
  `waterRipples.height`) donde está: se mecen con las estelas, los
  chapuzones y lo que pasa. Están en agua sin oleaje del mar, así que no
  hace falta más.
- **Empuje:** quien está a ras del agua (±0,6 u del nivel; el viajero
  nadando, o su montura) a menos de **0,55 u** la corre hacia afuera
  (hasta 0,7 u) y gira un poco; vuelve sola, como un resorte blando
  (~5 s). Sin física por hoja: un corrimiento y una velocidad, paso fijo
  de 1/60 s. Es solo visual y local (no viaja por red).

### 13.3 Dibujo (`LilyPadLayer`, `LilyPadMesh`)

- Hoja: disco facetado de 12 caras con su muesca, apenas abombado, borde
  más oscuro, por las dos caras (se ve desde abajo al bucear). Flor: 12
  pétalos blancos con punta rosa y centro amarillo.
- **Dos dibujos** instanciados (hojas, flores), sin sombra y fuera del
  reflejo. A menos de **40 u** de la cámara; entran y salen con un
  fundido de escala de 0,4 s (nada aparece de golpe).
- Solo se reescriben las instancias que se mueven: las de menos de 6 u
  de quien nada, las que vuelven a su sitio y las que se funden. El
  conjunto se revisa cada 0,5 s (si te moviste 2 u o llegó un trozo).
- **Presupuesto:** < 0,15 ms por cuadro (medir en release).
- Pruebas: `LilyPadsTest.cs` (solo en agua quieta y baja, iguales
  por semilla, pocas flores, se apartan y vuelven, igual a 30 y 60 FPS,
  mallas chicas).

## 14. Lagos que reflejan montes y árboles (2026-12-10, pedido del dueño)

El dueño, viendo el tráiler: «el agua no estaba reflejando nada». El mar
y los lagos al nivel del mar ya tenían el espejo plano (§5); los **lagos
de montaña** (`lake.gdshader`, `worldgen.md` §13.3) solo reflejaban el
degradado del cielo.

### 14.1 Técnica: espejo plano en el plano del lago

Se eligió el **reflejo plano** y no el SSR:

- El lago de montaña es un **disco plano** a su nivel: un espejo en ese
  plano es exacto (ni corrección por curvatura).
- El SSR solo refleja lo que está en pantalla: el monte cortado por el
  borde de arriba, los árboles de esta orilla y lo que hay detrás de la
  cámara no salen, y desde la orilla (la vista del tráiler y de la
  pesca) eso es buena parte del reflejo; en el mar ya se descartó por
  eso (`OceanRenderer`). Una marcha corta además se corta en los montes
  lejanos (el rayo casi rasante recorre cientos de u).
- El motor ya lo tiene probado en el mar (`PlanarReflectorComponent`).

Cómo:

- `LandmarkRenderer` cuelga las mallas de los lagos de un nodo
  **`lagos-espejo`** con un `PlanarReflectorComponent` a **½
  resolución** (`mirrorScale`). Su marco se pone en el centro del **lago
  cargado más cercano** a su nivel (+Y su arriba); las mallas llevan la
  transformada inversa, así siguen en coordenadas del mundo. Se elige
  cada 0,5 s.
- Una sola captura para todos los lagos: el shader solo la usa en el
  lago de su plano (`mirror_center`, `mirror_up`, a ±0,6 u); los demás
  (lejos) reflejan cielo y nubes como antes.
- La captura no lleva el mar ni las nubes (capas `ocean` y `clouds`, como
  el espejo del mar): las nubes se calculan en el agua (`CloudReflection`,
  la misma cuenta que `water.gdshader`).
- Se prende solo con un lago a ≤ **1500 u** de su orilla, la cámara sobre
  su agua (buceando no) y fuera de **Calidad Baja**. Lejos de los lagos
  no cuesta nada.
- `lake.gdshader` pasa a `lit` solo porque `planar_reflection` lo exige (va
  con las entradas de la luz); el color sale entero de `Composite()`.

### 14.2 Aspecto

- **Calma → espejo nítido; viento → roto.** Los rizos crecen con el
  viento del clima (`WeatherField.wind`, 0..1 → `lake_wind`): amplitud
  0,006 → 0,05 más un segundo juego cruzado y rápido, y el desvío del
  espejo de 0,6 a 9 u por unidad de inclinación.
- **Fresnel** (Schlick, 0,04 de base). Con espejo, piso de 0,35: el agua
  quieta de acuarela refleja también mirando hacia abajo cerca de la
  orilla.
- **Bordes de pantalla:** la captura sigue a la cámara; el espejo se
  funde al cielo y las nubes de respaldo en el 10 % del borde.
- **Nubes:** encima de lo que tapa el espejo solo por arriba de ~20° (los
  montes y árboles quedan debajo).
- El mar queda como estaba (§5): ya reflejaba orillas y montes, y su
  reflejo ya se rompe con el oleaje de tormenta (`sea_weather`, las
  olas crecen y tuercen el espejo).

### 14.3 Calidad Baja

Igual que antes: sin la captura de los lagos (`mirrorAllowed` falso),
solo cielo, nubes y sol.

### 14.4 Medir y probar

- `--video-trailer <carpeta> --fotos --espejo`: va al lago de montaña
  con monte al fondo mejor puesto entre los 12 más cercanos, en Alta, y
  mide 4 s cada uno: con espejo en calma, **sin espejo** y con espejo con
  viento (clima forzado a 0,8). Fotos `espejo_calma`, `sin_espejo` y
  `espejo_viento`; los ms de raster (media y p95) en `medidas.txt`.
- Presupuesto: la captura a ½ resolución, **≤ 2 ms** de raster más que
  sin espejo; 60 FPS firmes en GTX 1060.

### 14.5 El mar y los lagos al nivel del mar también (2026-12-10, pedido del dueño)

El dueño seguía viendo que «el agua no estaba reflejando nada» en el mar
y los lagos al nivel del mar (`water.gdshader`, que ya tenía su espejo plano,
§5). Dos causas:

- **Los árboles de la orilla no entraban en la captura**: solo el nivel
  simple (> 30 u) estaba en el reflejo (`scenery_v2.md` §13), así que los
  árboles cercanos, justo los que se ven reflejados desde la orilla,
  faltaban.
- **El Fresnel de verdad sin piso**: mirando el agua a ~20° desde la
  orilla, la reflexión era ~14 % y lo de abajo la tapaba.

Cambios (fuera de Calidad Baja; Baja queda como antes):

- **Árboles cercanos en el reflejo**: el nivel 0 de los árboles entra en
  la capa del espejo (`SceneryRenderer.reflectNearTrees`). Son hasta 7
  dibujos más en el pase de reflejo, solo con árboles a < 30 u de la
  cámara, a ½ resolución, sin sombra. Matas, piedras y criaturas siguen
  fuera («nada pequeño en el reflejo»).
- **Piso del Fresnel con espejo**, como en los lagos de montaña (§14.2):
  `max(fresnel, piso)` donde hay captura, con piso **35 %** en agua
  quieta (marejada < 0,05: lagos, bahías) y **15 %** con oleaje (la
  marejada ×(1 + 2 · tormenta) lo baja), y se apaga a 150–400 u. Lo de
  abajo (color y fondo) se ve con 1 − ese valor.
- **Olas**: el espejo sigue torcido por la normal de las olas y los rizos
  (`reflection_distortion`), así que con viento se rompe; el Fresnel con
  las olas de verdad decide el resto.
- `mirror_floor` (1/0) y `WorldGame.seaMirrorOld` apagan lo nuevo para
  comparar.

**Medir**: `--video-trailer <carpeta> --fotos --espejo-mar` va a la orilla
del tráiler v2 (agua quieta al nivel del mar con monte y bosque) y mide
4 s en calma con lo nuevo, el agua de antes y con viento. Fotos
`mar_espejo_calma`, `mar_antes`, `mar_espejo_viento`. Presupuesto:
**≤ 0,5 ms** de GPU en una GTX 1060 sobre el agua de antes.

## 15. Oleaje que se mueve como líquido (2026-12-13, TABLERO 13)

Pedido del dueño con una hoja de cuadros de referencia
(`referencia_agua_oleaje.png`, en las notas del orquestador): olas
largas que ruedan, espuma blanca en vetas sobre las crestas, estirada
con la ola, y la cresta turquesa translúcida al sol con el valle azul
hondo. **Los reflejos y el color de siempre no se tocan** (le encantan):
todo esto se suma solo en el mar y cerca de la cámara.

- **Olas más altas**: las cuatro marejadas largas suben de 0,22 / 0,18 /
  0,16 / 0,135 a 0,28 / 0,23 / 0,19 / 0,15 u (`SeaWaves.calm`). Son las
  mismas ondas Gerstner en Dart (flotar) y en el vértice. Con tormenta
  plena siguen bajo 2,5 u (test).
- **Dónde**: casi todo el mar cerca de la costa tiene poco oleaje
  (`swell` < 0,3; el 1 es solo el mar abierto). Con 0,12 el dibujo ya va
  entero: las olas son chicas, pero se ven igual. En lagos y ríos
  (`swell` 0) va la versión calma: pocas vetas finas al 30 % y sin
  cresta.
- **Cresta y valle**: la altura de la marejada en el punto, sobre la
  mitad de la suma de amplitudes, da 0 en el valle y 1 en la cresta. El
  agua de abajo va × 0,56 en el valle (ver Relieve) y × 1,06 en la cresta. En el
  último 40 % de la cresta se mezcla hasta un 40 % de turquesa
  (0,12; 0,62; 0,56) con luz: × 0,45 de lado y × 1 mirando hacia el
  sol (la luz que la atraviesa).
- **Espuma en vetas**: ruido de nubes estirado con la ola (dirección de
  la primera marejada). Corre con la
  ola (0,3 u/s), en el plano tangente bajo la cámara (uno por cuadro;
  con ejes fijos del mundo, en partes del planeta la ola apunta casi
  hacia arriba y salía una red de rulos). Segunda vuelta (2026-12-13,
  comparando la hoja con la referencia del dueño): **hilachas**, muchas
  vetas chicas y quebradas por todo el mar, no pocas anchas con lazos.
  - Ruido «en cresta» (1 donde el ruido cruza 0,5): líneas finas; con
    un umbral sobre el ruido salían manchas redondas.
  - Frecuencia alta (0,6 a lo largo de la ola, 5 a lo ancho): cortas y
    sin lazos grandes cerca de la cámara.
  - Otro ruido (1,6) las corta en pedazos.
  - Umbral 0,955 en el valle y 0,895 en la cresta, donde además pesan
    × 3: más en la cresta, se deshacen al bajar. Lejos (8–60 u) el
    umbral baja 0,03 y la línea se ensancha: más densas y sin titilar.
    Se apagan de 90 a 200 u. Tormenta, 0,03 menos.
  - En lagos y bahías, +0,025 y × 0,35: raras y finas. Espuma al 70 %.
- **Relieve**: el valle baja a × 0,56 (antes 0,8) y la cara de la ola
  que da la espalda al sol, hasta × 0,75 más: a contraluz se lee el
  volumen. La cresta sigue turquesa.
- **Olas que se leen**: aun en mar abierto (`swell` 1) las marejadas de
  23–61 u son muy suaves y el mar se veía liso. En el dibujo su
  pendiente pesa × 1,6 en el mar; la física sigue igual. Se apaga de 45 a 150 u (más lejos titilaría).
- **Lagos**: «lo mismo pero calmo». No tienen marejada (`swell` 0) y
  siguen como espejo, con el picado suave de siempre. Solo pocas vetas
  finas al 30 % y sin cresta. Los lagos de montaña (`lake.gdshader`) no
  cambian: su espejo es lo que más le gusta al dueño.
- **Sin barcos.**
- **Fotos**: `--foto-nado` 18_oleaje_1–6 (hoja de cuadros cada 0,5 s,
  desde 2,5 u sobre el mar hondo) y 19_oleaje_contra_el_sol.


## 16. Sin mar bajo tierra (2026-12-14, cuevas v3)

- **Problema**: el casquete del mar pasa también bajo la tierra firme (lo
  tapa el terreno). Por una boca de cueva o un barranco que bajan del
  nivel del mar se veía su superficie, celeste y con destellos, en el
  fondo del pozo (`cuevas_v2.md` §13.7).
- **Arreglo**: `oceanFloorDepth` ya no recorta a 0: en tierra da la altura
  negativa (hasta −60 u). `water.gdshader` la pasa en `land_depth` y descarta
  el agua donde baja de −10 u (tierra bien arriba del mar). Para el color,
  la ola que rompe y la espuma sigue `seabed_depth` recortado a 0 como
  antes: así en la costa el fondo interpolado va de 0 a lo del agua y la
  orilla queda igual. Bajo las cuevas, un núcleo oscuro a 90 u bajo el
  mar (`DigController._placeCore`, 1 draw) tapa el planeta hueco.
- **Medido** (release, `--espejo-mar`, mismas tomas antes/después; raster
  medio, ms): de día calma 0,40 → 0,43, agua de antes 0,43 → 0,46,
  viento 0,45 → 0,45; de noche 0,41 → 0,41, 0,44 → 0,41, 0,49 → 0,43
  (ruido). Nadando (`--foto-nado`, 3 corridas antes y 4 después, el lugar
  cambia por corrida): flotando 1,24–1,27 → 1,30–1,39 ms (una corrida
  2,19), orilla desde abajo 1,50–1,59 → 1,40–1,64, oleaje 1,36–2,07 →
  1,35–1,53. El descarte no cambia el costo: el agua es transparente y no
  escribe profundidad.
- **Fotos**: `cuevas_v3/mar/` (antes_* y despues_*: mar de día y de
  noche, costa, nado, tráiler con `--fotos`). Arriba del agua no cambia
  nada; las manchas blancas de la costa son la espuma de las crestas, que
  se mueve (están también antes).

## 17. Las olas no tapan las playas (2026-12-15, pedido del dueño)

Pasaba en las costas que dan al mar abierto (oleaje 1). La marejada sube
hasta ±1,17 u, o ±2,4 u con tormenta, y tapaba toda playa más baja que
eso: la arena a 0,15 u quedaba bajo el agua dibujada. La física, en
cambio, ponía al viajero sobre la arena, así que se lo veía parado sobre
el agua.

- **Se apaga con la hondura del lugar.** Es la misma cuenta en
  `water.gdshader`, con `seabed`, y en la física (`PlanetFlightWorld._natural`):
  - el oleaje se multiplica por `SeaWaves.shore(hondura)`, una curva
    suave de 0 a 3 u: ~0,03 a 0,3 u de hondura, 0,5 a 1,5 u y entera
    desde 3 u;
  - además, la marejada nunca pasa de la mitad de la hondura
    (`shoreCap`). En calma la curva ya lo cumple; con tormenta, el tope
    recorta la cresta en lo bajo.
- La ola que rompe (§15) tampoco pasa de media hondura.
- El fragmento usa el oleaje ya apagado (`swell_amount`): sobre lo bajo,
  el agua también se ve más calma.
- En tierra, con hondura ≤ 0, el mar queda a nivel. Ya nunca sube sobre
  una playa a ras del mar.
- **Prueba** (`TerrainTest.cs`): en 30 puntos de mar abierto con menos
  de 1,5 u de hondura, en calma y con tormenta, el agua de la física
  nunca sube más que media hondura.
- **Fotos** (`--foto-vadeo`, vista `1b_playa_con_oleaje`):
  - una playa con oleaje 1 y la arena a 0,15 u: el agua queda bajo la
    arena;
  - la marejada llega a ±0,02 u a 1 u de la orilla, a ±0,12 u a 2 u y
    a ±0,5 u a 4 u. Antes llegaba a ±1,17 u en todas partes.

## 18. Sombras de nubes y del titán en el agua (2026-12-19)

Desde 2027-01-01 la sombra y el reflejo de las nubes salen de `WlCloudShade` (`clouds.md` §19), igual que en el suelo.

El suelo ya recibía la sombra de las nubes y la del titán del cielo
(`CloudShadow` en sus `.fmat`, `colosales.md` §12.3); el agua no: bajo una
nube o bajo el titán, un lago o el mar seguían al sol, con el brillo del
sol encima.

- **Mar y ríos (`water.gdshader`) y lagos de montaña (`lake.gdshader`)** calculan
  la misma sombra que el terreno: `max(CloudLayerShadow, TitanGroundShadow)`
  (la capa de nubes por el rayo al sol, borde fijo 0,05; la elipse del
  titán con núcleo y borde suave). El titán los registra igual que al
  suelo (`TitanGroundShadow.register`).
- **Etapa 1, el color**: en la sombra baja la parte del sol de la luz del
  agua (mar: `light`, con la que se pinta el cuerpo y el brillo de
  contraluz, hasta 80 %; lago: el color propio, hasta 40 %). El reflejo
  del cielo no cambia: el agua a la sombra sigue reflejando un cielo
  iluminado.
- **Etapa 2, el brillo**: el destello del sol en las olas (`glint`), la
  luz que atraviesa las crestas (`sss`) y el brillo especular del lago
  se apagan con la sombra (hasta 0): sin sol no hay reflejo del sol.
  También el sol del espejo: el reflejo (espejo plano y cielo) cerca de
  la dirección del sol baja hasta 85 % (`pow(cos, 6)`), porque el rayo
  reflejado choca con lo que hace sombra. Sin esto quedaba una mancha
  blanca blanda donde estaba el brillo (el espejo no dibuja al titán).
- `water_shadow` (0 sin sombra, 1 color, 2 color y brillo) en los dos
  materiales; `--sombra-agua N` lo elige para fotos lado a lado. El juego
  usa 2.
- Costo: una o dos búsquedas de ruido por píxel de agua (como el
  terreno).

## 19. Olas de mar abierto (Aprobado e implementado, 2026-12-26)

Pedido del dueño: en mar abierto, olas como las de Sea of Thieves. El mar
abierto era casi plano; la costa y los lagos le gustan como están.

### 19.1 Qué pasaba (calculado, 30 lugares del planeta)

- **El corrimiento horizontal iba al revés.** Una ola de Gerstner junta el
  agua en la cresta (queda afilada) y la separa en el valle. El signo de
  `slide` en `water.gdshader` hacía lo contrario: en las crestas el agua se
  separaba × 1,19 y en los valles se juntaba × 0,82.
- Las olas cortas (7–17 u) medían 0,05 a 0,11 u. Pendiente media, 0,06.
- Las ocho iban en direcciones cruzadas: nunca se veía un frente que rueda.

### 19.2 Las olas

- **Ocho ondas**, como antes, en **dos familias** de cuatro alrededor de
  dos direcciones casi cruzadas (sobre una esfera, una sola se apaga donde
  apunta hacia arriba). Los largos no cambian (61 a 6,8 u).
- **Alturas en mar abierto**: 0,15 / 0,25 / 0,55 / 0,60 / 0,46 / 0,32 /
  0,19 / 0,11 u. El peso va en las de 13–31 u. La primera receta lo ponía
  en las de 43–61 u: con la misma altura, en las fotos eran lomas suaves
  (13° en las caras más empinadas, contra 19° ahora).
- **Tormenta**: × 3,2 las largas a × 1,2 las cortas.
- **Corrimiento** hacia la cresta repartido según la altura, con suma 1,3.
  Pasa de 1, pero al ir en direcciones distintas la ola no se dobla (el
  agua se junta como mucho hasta 0,23; doblarse sería 0).

| | Antes | Ahora | Antes, tormenta | Ahora, tormenta |
|---|---|---|---|---|
| Altura típica, valle a cresta | 1,3 u | 3,0 u | 3,1 u | 5,5 u |
| Lo más que sube | 1,2 u | 2,6 u | 2,4 u | 4,9 u |
| Pendiente media | 0,06 | 0,18 | 0,10 | 0,28 |

- **Dónde**: `SeaWaves.openAt`, de 5 a 14 u de hondura (casi la mitad del
  mar del planeta tiene más de 14). En lagos y ríos no cambia nada. La
  costa sigue con sus alturas, ahora con las crestas al derecho y en las
  dos familias: mezclar dos juegos de direcciones obligaba a calcular 16
  ondas. `shore` y `shoreCap` (§17) siguen igual.
- **Cálculo por píxel**: la ola se calcula donde nació el agua (`wave_at`),
  no donde quedó, y una vez en vez de dos (`Surface` se la deja a
  `Composite`).

### 19.3 Lo que se ve

- **Espuma** donde el agua se junta (jacobiano de 0,68 a 0,48), rota en
  encaje. Las vetas de §15, en mar abierto, casi solo en la cresta.
- **Cresta turquesa** hasta 62 % (antes 40 %).
- **Orden de dibujo**: el casquete va de afuera hacia adentro. El agua es
  transparente y no escribe profundidad; al revés, el horizonte se pintaba
  encima de las olas cercanas más altas que el ojo y salían como siluetas
  negras.
- **Nubes reflejadas**: el piso propio del espejo de nubes baja 85 % en mar
  abierto. Con olas salían manchas grises planas, y en tormenta el mar
  entero quedaba blanco. Lagos y costa, igual.

### 19.4 Flotar

- `SeaWaves.surface` busca de dónde vino el agua de cada punto en cinco
  vueltas: coincide con el dibujo a < 0,02 u, en calma y con tormenta
  (`StormSeaTest.cs`).
- **La ola lleva al que nada** (`FlightPhysics`): el resorte solo se
  atrasaba más de 0,4 u (más que la altura del viajero) y la cabeza
  quedaba bajo cada cresta. Ahora se mueve < 0,01 u respecto del agua, a
  60 y a 30 FPS, quieto o rápido (`OpenSeaFloatTest.cs`). Las monturas
  de agua ya iban pegadas a la superficie.

### 19.5 Costo y herramientas

- **Costo** (RTX 5070, calidad media, el mar llenando la pantalla, turnos
  de 3 s, 49 pares en 7 corridas): −0,02 ± 0,07 ms de GPU por cuadro. No
  se nota. Sin medir en una GTX 1060.
- `--olas N`: 0 el mar de antes, 1 crestas al derecho, 2 olas, 3 todo.
- `--foto-olas <carpeta>` (con `WL_CLIMA=tormenta`, el temporal).

### 19.6 Fuera de este trabajo

Barcos, olas que rompen en tubo y olas distintas según el viento del
momento.

## 20. Una sola agua en todo el juego (2026-12-29, pedido del dueño)

«Solo tiene que haber un agua en todo el juego.» La de las cuevas tenía
material propio (`cave_pool.gdshader`: turquesa, con luz violeta, cáusticas y
destellos) y se veía distinta de la de arriba.

- **Cuevas.** Las pozas y los lagos de cueva usan `lake.gdshader`, el
  material de los lagos: mismo color propio, rizos, anillos de lo que la
  toca y reflejo según el ángulo (`CaveWater`, uno para todas las
  cuevas). Lo único que cambia es lo que hay alrededor: roca en penumbra en
  lugar de cielo, sol y nubes. **Desde el 2026-12-31 también con el espejo de
  verdad de los lagos** (§14): refleja las paredes, los hongos y la antorcha. Lo
  lleva el lago a la vista más cercano (a menos de 45 u); hondo en la cueva el de
  los lagos de arriba se apaga, así que nunca hay uno más.
- **Refleja la cueva.** La roca, los hongos y sus halos iban en la capa que ningún
  espejo mira, para no pagarlos arriba: abajo el lago reflejaba al viajero sobre negro.
  Ahora tienen la suya (`RenderLayers.Caves`), que solo ve el espejo de la cueva, y el
  lago ya no se ve a sí mismo desde abajo (manchas en escalones).
- **Las mismas físicas** (2026-12-31: «las mismas físicas, mismo todo. Es la misma
  agua»). Hasta ahí el lago de una cueva era una lámina de 0,28 u que ni contaba como
  agua. `PlanetFlightWorld.CaveLake` da su nivel y su lecho cerca del viajero (10 u) si
  va en esa cueva, y con eso `IsWater`, `SurfaceRadius` y `FloorRadius` contestan lo de
  cualquier lago: se vadea, se nada, se bucea, salpica, mece lo que flota, los animales
  la ven, y al sumergirse el ambiente es el de bajo el agua (con la poca luz de la
  cueva). No se pica bajo ella («Aquí hay agua»). Desde la superficie o un túnel de más
  abajo no es agua de nadie. Prueba: `SalidaCaminableTest`, «el lago de una cueva es
  agua».
  `cave_pool.gdshader` se borró.
- **La que mueve el jugador** (`liquid.gdshader`: balde, canales, cascadas)
  era gris azulada y casi transparente: ahora lleva el turquesa de los
  lagos. Sigue siendo otro material porque lleva corriente y espuma.

## 21. El reflejo solo si se ve agua (2026-12-29)

El reflejo del mar dibuja la escena otra vez. `WaterSight` (Dart puro)
guarda dónde hay agua en bloques del casquete y, antes de cada cuadro, mira
si alguno queda a la vista y no tapado por una loma. Si no, el reflejo no se
dibuja (`rendimiento.md` §10.13). En duda, se ve. `ALAS_REFLEJO=1` lo deja
siempre, para comparar.

## 22. El agua de un lago termina en su lecho (2026-12-29)

El dueño: «¿qué pasa si la cueva pasa por debajo de un lago o río y pico hacia
arriba?». Medido en tres semillas: ~90 % de los lagos (372 de 414 en la 42)
tienen una cueva debajo, con unos 30 u de roca en medio. Bajo los ríos y la
orilla del mar no hay ninguna.

El lago contaba como agua en toda su vertical, sin mirar la roca de en medio:

- **Caminar por esa cueva** subía al viajero de golpe a la superficie del
  lago. `PlanetFlightWorld.underBed`: cerca del viajero (6 u) y con él bajo el
  lecho, ese lago no es agua para él.
- **Un hueco junto a esa vertical** se llenaba de agua salida de la roca.
  `LiquidTerrain.sourceBottom`: la fuente llega hasta el lecho y 1,5 u más
  (un canal en la orilla se llena igual).
- **No se podía picar nada** ahí («Aquí hay agua»). Ahora se pica como en
  cualquier cueva, salvo los últimos 2 u de techo (`lakeRoof`): «Arriba hay
  un lago: este techo no se pica». Bajo el mar y los ríos, como antes.

- **Por decidir (dueño):** que romper ese techo deje caer el lago a la cueva.
  El agua de celdas todavía no conoce las cuevas naturales.
- **Falta:** ~0,2 % de los puntos de lago tienen una entrada de cueva abierta
  en el lecho mismo.

## 23. Espuma y olas de orilla (2026-12-30, pedido del dueño)

Fuera las líneas blancas planas: la espuma se decide como **cantidad** (0 a 1)
y un solo encaje la dibuja.

- **Encaje** (`Lace`): paredes entre burbujas de dos tamaños. Con cantidad 1
  es una capa llena; al bajar se le abren agujeros hasta dejar hilos y se va.
  De lejos (25 a 90 u), donde un agujero no llega a un píxel, su promedio.
  En la orilla las burbujas son casi tres veces más chicas y tapan menos: a los
  pies del viajero, las de mar abierto parecían placas blancas.
- **Crestas**: hay espuma donde el agua se junta (el determinante de las ocho
  olas, `TightAt`) y donde se juntó hace un momento: queda detrás de la ola.
- **Orilla** (`ShorePhase`, `Breaker`, `Swash`): cada 4,5 s un frente camina
  hacia la arena, sube de golpe adelante y baja largo; viene en tandas de
  distinta fuerza. Una lámina sube a lo sumo 0,06 u por la arena (0,1 con
  tormenta) y vuelve. Reemplaza el frente de `clima.md` §10.5.
- En lagos y ríos, apenas un hilo contra lo que toca el agua.
- **Los rizos** (tres ondas de 2,6 a 5,3 u) van torcidos y con fuerza por zonas,
  y se apagan entre 8 y 26 largos: rectos, vistos desde lo alto, hacían una
  trama de cuadros en los lagos.

## 24. El mar no es plano (2026-12-30, pedido del dueño)

- **Otra capa de olas, cruzada** (`AddCross`): cuatro ondas de 9,3 a 3 u que van
  hacia otro lado que las ocho grandes, como en Sea of Thieves, y tres rizos de 1,9
  a 0,7 u para lo que está a los pies. Solo relieve: no mueven lo que flota. Se
  apagan con la distancia antes de medir menos de un píxel.
- La cara que mira al cielo se aclara y la otra se oscurece un poco: así la ola se
  lee aunque el sol esté alto o detrás de las nubes.
- **La tormenta no blanquea el mar**: el reflejo de las nubes se pintaba siempre
  claro y con lluvia tapaba el agua entera como nieve. Con tormenta se va, y lo que
  queda es oscuro como ellas.
- Los lagos quedan igual.

Fotos: `--foto-olas <carpeta>`, con `WL_ETAPA=3` solo las de ahora (sin medir) y
`WL_CLIMA=tormenta`.

## 25. Las olas no saltan al moverse (2027-01-01, dueño)

La malla del mar sigue al jugador y se vuelve a centrar cada 6 u. El fondo y el oleaje se miden
en sus vértices, así que al correrse cambiaban entre uno y otro, y las olas de cerca saltaban.

- Al recentrarse, cada vértice recuerda lo que la malla mostraba en ese lugar
  (`OceanBuilder.Carried`) y pasa de eso a lo nuevo en 0,7 s (`cap_blend`).
- Las olas más finas que la malla en ese lugar no mueven vértices: solo se ven en el brillo.

## 26. Agua que choca y se derrama (Borrador, 2027-01-01, dueño)

El dueño, con un video de *Waterfall Dreams* (Godot): «me encantaría que nuestra agua se comportara
así», y que un lago se vacíe por el hoyo que se le abre, desde arriba o desde el techo de una cueva.
**Condición suya: solo si se mantienen los 144 FPS en su PC.** Si no, no se hace.

**Lo que se ve ahí:** el agua choca con las rocas, las rodea, salpica, cae en chorro y se junta
abajo. Parecen partículas dibujadas juntas como un solo líquido (no lo explican). Ellos tienen
una maqueta chica; aquí hay un planeta.

**Lo que ya hay:** el agua por celdas (§12): baja, llena, tiene corriente, se guarda y se comparte
en línea. Se mueve a 10 pasos por segundo y se ve como bloques que suben y bajan.

**La idea: dos capas.**

1. **Las celdas siguen mandando**: cuánta agua hay y dónde. Nada cambia en guardado ni en línea.
2. **Donde el agua corre cerca del jugador** (una caída, un chorro, un hoyo recién abierto), la GPU
   mueve partículas que nacen del flujo de las celdas, caen, chocan con el relieve y salpican. Se
   dibujan juntas como una superficie lisa, con el mismo color y reflejo de siempre (§20).
   Al aquietarse, queda la celda.

**El lago que se vacía.**

- Se puede romper el último tramo de techo (hoy lo impide `LakeRoof`, §22).
- El agua sale por el hoyo según su tamaño, cae y llena la cueva. El lago baja su nivel lo que
  salió, y para cuando la cueva se llena hasta ahí o el lago queda en el fondo del hoyo.
- El nivel de cada lago tocado se guarda con el mundo y se manda en línea. El mar no baja.

**Primero, una prueba chica:** una sola caída sobre rocas y un hoyo bajo un lago, con fotos, video
y costo. Presupuesto: **1 ms de GPU y 0,5 ms de CPU** a 1080p Alta. Si lo pasa, queda apagada.
