# Cuevas v2: queso, espagueti y fideos (estilo Caves & Cliffs)

**Estado:** Aprobado por el dueño el 2026-12-13 («dale con todo», por el
orquestador). Reemplaza la forma de las cuevas de `picar.md` §13 y §16; lo
demás de `picar.md` (picar, guardar, compartir, física) sigue igual.

## 1. Qué pidió el dueño

> Un sistema grande de verdad, como Minecraft 1.18: cavernas enormes, no
> solo túneles.

La red de §16 son ~700 esferas restadas por región, todas en una capa fina
(la roca dura estaba a 12 u del suelo), con cavernas de 3,5–6 u y roca
maciza entre medio: el carver viejo de Minecraft. La v2 hace las cuevas
**dentro de la densidad del suelo**, un campo 3D que se evalúa punto por
punto, como el generador de ruido de 1.18.

## 2. Escala

(La roca dura pasa de 12 a 80 u: `DigOps.maxDepth` = `CaveField.bottom`.
Las redes de túneles de `picar.md` §16 siguen con su piso de 12 u,
`DigCaves.networkFloor`: no cambian.)

El viajero mide ~0,4–0,5 u (≈ 1,7 m: 1 u ≈ 4 m) y una montura de tierra
pide túneles de ~2,4 u de alto. Con eso:

| Cosa | Minecraft | Aquí |
|---|---|---|
| Roca dura (fondo) | ~130 bloques bajo la superficie | **80 u** bajo el suelo natural |
| Techo de las cuevas de ruido | — | empiezan a **14 u** (fundido hasta 20 u) |
| Caverna «queso» | 30–80 bloques | 15–45 u de ancho, 6–20 u de alto, con pilares |
| Túnel «espagueti» | 3–6 bloques | 2,4–4 u de diámetro (entra una montura) |
| «Fideo» | 1–2 bloques | 0,9–1,3 u (a pie; agachado en lo angosto) |

Entre 14 y 80 u caben 3–4 pisos de cuevas.

## 3. La densidad

`CaveField` (`lib/features/digging/domain/cave_field.dart`, Dart puro,
igual en el hilo del juego y en los isolates; sale solo de la semilla):

```
densidad(p) = min(suelo(p) − |p|,  −aire(p))   ← luego las operaciones del jugador (§6)
aire(p)     = máscara(p) · max(queso(p), espagueti(p), fideos(p))   (> 0 = hueco, en u aprox.)
```

- **Queso.** Ruido 3D fbm (2 octavas) de longitud de onda 48 u, aplastado
  en lo vertical (×1,6 de frecuencia: más anchas que altas). Hueco donde
  pasa un umbral; el resto del ruido deja **pilares** naturales. Un ruido
  lento (300 u) cambia el umbral: hay zonas con cavernas grandes y zonas
  macizas.
- **Espagueti.** Dos ruidos 3D `a`, `b` (onda 40 u): túnel donde
  `√(a² + b²)` es casi 0 (la intersección de dos superficies = una curva).
  El grosor respira con un tercer ruido. Se conectan entre sí y con el
  queso solos.
- **Fideos.** Lo mismo con onda 14 u, más finos y más seguidos.
- **Máscara.**
  - Por hondura `h = suelo − |p|`: 0 hasta 14 u, sube suave hasta 20 u,
    1 hasta 74 u, baja a 0 en 80 u (la roca dura queda maciza).
  - Por costa: 0 donde el suelo está a menos de 2 u sobre el mar, 1 desde
    6 u. Nunca hay cuevas bajo el mar abierto (los acuíferos, §8, las
    llenan de agua donde corresponda).
- Todo se expresa en «u de distancia aproximada» (el gradiente de cada
  término se normaliza con su onda): la física y la búsqueda del suelo
  siguen usando la densidad como distancia (`picar.md` §6).

**Rejilla de muestras (como Minecraft).** El ruido no se evalúa en cada
punto: se evalúa en los vértices de una rejilla cartesiana global de
**0,6 u** y se mezcla con un **B-spline cuadrático** (27 vértices por
punto). La mezcla *es* la definición: la malla, la física y las pruebas
leen exactamente el mismo campo. Con la mezcla trilineal del primer
intento la superficie se quebraba en cada plano de la rejilla y un túnel
se leía con anillos cada 0,6 u; el B-spline es suave (C¹). En el isolate
se precalcula la rejilla de la caja de la sección (con un vértice de
margen) y en el hilo del juego hay un caché chico de vértices.

**Preparada para montañas v2.** `CaveField` no sabe de cuevas en
particular: es «densidad 3D por punto» con la superficie como un término
más (`suelo − |p|`). Montañas v2 podrá agregar sus términos (salientes,
arcos, acantilados) en la misma función, sin cambiar el mallado ni la
física.

## 4. Entradas

Las cuevas de ruido **no rompen la superficie** (la máscara es 0 arriba de
14 u): el pasto nunca queda agujereado. Se entra por:

- Las **bocas guiadas** de §16, con una **bajada**: desde la caverna del
  medio de la red sale un túnel más (radio 1,5 u, entra una montura) hacia
  el hueco del ruido más cercano en el plano (de 24 a 60 u, que se alcance
  bajando como mucho 0,35 u por u, con al menos 1,2 u de hueco), guiado
  como los demás túneles (`DigCaves.descentGoal`, `DigCave.descents`). Se
  arma al final de la red, así lo de antes no cambia. Con la semilla 42,
  ~60 % de las redes tienen bajada.
- Los **pozos** de §16 con su rayo de sol, a las cavernas de la red.
- La red de túneles de §16 queda como «cuevas de superficie» (lo que se ve
  cerca de las bocas).

## 5. Mallado: trozos 3D («secciones»)

Antes un trozo era una columna de 2,4 × 2,4 u desde lo más hondo picado
hasta el aire. Con 80 u de cuevas eso no alcanza. Ahora:

- **Sección** = trozo de 16 × 16 columnas (2,4 × 2,4 u) × **64 capas**
  (9,6 u), contadas desde el radio del planeta (fijas: no dependen del
  suelo). Clave entera estable: trozo + índice de sección.
- Cada sección emite solo sus aristas (como los trozos de al lado ya lo
  hacían): dos secciones vecinas, arriba o al costado, comparten los
  vértices de la costura y no dejan rendija.
- Una **columna picada** (con operaciones del jugador) pide las secciones
  de su rango como antes; el terreno de alturas se hunde debajo cuando
  está la sección de la superficie.
- Las **cuevas** piden secciones alrededor del viajero **cuando está a
  más de 3 u bajo el suelo**: un disco de **26 u** y de **−22 a +22 u** en
  la vertical (nunca arriba de 14 u bajo el suelo). La lista se rehace
  solo si el viajero se movió 1,5 u (cuesta unos ms). Las vacías (todo
  roca) se descartan en un isolate con la rejilla (muestras cada 1,2 u,
  margen 1,8 u) y se recuerdan.
- **Media resolución.** Una sección solo de cueva (sin lo picado ni al
  lado de lo picado) se malla con puntos cada 2 columnas y 2 capas
  (0,3 u): ~4 veces menos triángulos (la revisión del 2026-12-13 contó
  836 mil cargados en la caverna). Sus puntos caen en la misma rejilla
  que los de sus vecinas de media, así no hay rendija entre ellas. Al
  picar una sección, ella y sus 6 vecinas pasan a resolución entera (se
  re-mallan). Entre una de media y una entera sí quedaba rendija (la
  foto del espagueti mostraba agujeros negros): la de media se estira
  una celda (0,3 u) dentro de la vecina entera, un **faldón** que se
  superpone y la tapa. Para eso la de media lleva un punto más de cada
  lado, y se re-malla cuando aparece una vecina entera. Los puntos de hongos se buscan en una columna fina,
  aparte: son los mismos a cualquier resolución.
- Las secciones de cueva **no dan sombra** del sol (están bajo 14 u de
  roca): dibujarlas en cada cascada de sombra costaba la mitad del cuadro.
- De cada trabajo, las secciones de cueva se muestran de a **2 por
  cuadro** (subir 12 mallas juntas trababa ~45 ms); lo picado, enseguida.
- **Cáscara y neblina.** Hondo en la cueva (de 10 a 14 u bajo el suelo,
  `WorldGame.deepCave`), la neblina se vuelve casi negra (empieza a 9 u,
  tapa la mitad a 20 u: §7) y una esfera oscura de **24 u** alrededor de la
  cámara (sin luz, de las dos caras) tapa el cielo y la superficie: desde
  abajo el terreno de alturas no se dibuja, y más allá de lo cargado se
  veía el cielo.
- Cuando una sección con cueva toca un costado, se pide la vecina: las
  cuevas nunca quedan abiertas al vacío dentro del alcance.
- Todo en isolates, de cerca a lejos, hasta 2 trabajos a la vez.

**Fundido.** Una sección nueva entra disolviéndose en 0,5 s
(screen-door dither como `lod_fade.glsl`). Hay 8 materiales de
«cobertura» (`terrain.fmat` con `fade_cover` = 1/8 … 7/8) que copian el
estado del material compartido cada cuadro (`copyStateFrom`); una sección
que entra pasa por ellos y termina en el compartido. Al salir del alcance
se disuelve igual antes de soltarse.

## 6. Picar encima

Las operaciones del jugador (§4 de `picar.md`) se aplican sobre la nueva
densidad en el mismo orden; se guardan y se comparten igual. En coop solo
viajan la semilla y las operaciones. Picar dentro de una caverna re-malla
la sección (o las secciones) que toca. La roca dura (80 u) sigue sin poder
picarse.

**Lluvia** (`clima.md` §10.11): una caverna de ruido no tiene operaciones,
así que el techo de lluvia «solo lo picado» la dejaba al aire y llovía
adentro. Sin nada picado, el suelo natural cuenta como techo cuando la
cámara está más de 2 u debajo de él (`DigController.rainRoofFor`).

## 7. Lo que se ve

- **Roca más oscura y natural.** La piedra de la pared de cueva (de las
  redes y del ruido) se multiplica por `caveRockShade` (0,62; 0,64; 0,70):
  gris frío oscuro con el «tono de pared» de §15.3, en vez de lila clara.
- **Sin anillos.** Las paredes salen del ruido, no de esferas. Aun así,
  un espagueti era un tubo perfecto y con las caras planas de la malla se
  leía con anillos: el campo suma una **aspereza** (`roughWave` 3,5 u,
  `roughAmp` ±0,3 u, un noveno valor de la rejilla) que corre la pared.
  Con eso los anillos se seguían leyendo: la rejilla cortaba el tubo
  igual columna tras columna. Ahora el ruido de cada punto de la rejilla
  se muestrea en un lugar corrido al azar hasta ±`caveJitter` × 0,15 u
  (0,3: ±0,045 u) en las tres direcciones, con un hash del punto global:
  las secciones vecinas (y las de la otra resolución) ven lo mismo en la
  costura. Correr los vértices ya hechos volteaba el 8 % de los
  triángulos (se veían negros); así quedan 0,5–0,8 % (0,2–0,3 % sin
  nada), con ~2 % más de triángulos. (Los túneles de §16 siguen
  siendo esferas.)
- **Luz de cueva** (revisión del 2026-12-13: «un sueño blanco», no se
  veían ni el techo ni los pilares). El azul lavado venía del relleno del
  cielo sobre el piso y de los halos de los hongos sumados. Hondo en la
  cueva: el relleno del cielo baja a 0,07 (`caveSkyCut` 0,93: viene de arriba, aclaraba el piso y dejaba el techo negro), el bloom a
  0,55, el halo del hongo de cueva a la mitad, y la neblina casi negra
  (0,004; 0,005; 0,008) empieza a 9 u con densidad 0,07: a 20 u tapa la
  mitad. La roca la marcan los hongos y la antorcha.
  Pero el lavado principal venía de otros dos lados, que se vieron
  apagándolos de a uno en las fotos:
  - **las luces reales de los hongos**: hasta 12 grupos de intensidad
    3,5 × hasta 2,2, con alcance 6 u. `GlowLights.caveIntensity` bajó a
    **1,6** (un grupo es media antorcha);
  - **el relleno del cielo de `terrain.fmat`** (`fill_color` y
    `bounce_color`, que van como emisivo y no pasan por
    `environmentIntensity`): hondo en la cueva se cambian por un gris
    oscuro (`WorldGame.caveFill` 0,12; 0,13; 0,16 y `caveBounce` 0,07; 0,065; 0,06: el techo y los pilares se leen apenas).
- **Hongos y flores con luz real** (4/8/12 luces, como los de las redes):
  en los **puntos de piso** de cada sección. El isolate los busca en la
  densidad **sin lo picado** (no se mueven al picar): una columna al azar
  por celda de 8 × 8 columnas (1,2 u), cada piso que la cruza (roca abajo,
  ≥ 8 capas de hueco arriba, a más de 15 u bajo el suelo) con
  probabilidad 0,4; viajan en `DigChunkMesh.spots`. El pico arma con ellos
  la lista `CampController.noiseGlow` (1 de cada 5, flor de cueva), a lo
  sumo cada 0,5 s.
- **Rayo de sol** por los pozos, como §16.3.
- **Puntos de techo** (lugar para estalactitas, fuera de alcance por
  ahora): igual que los de piso (hueco abajo, probabilidad 0,35), en
  `DigChunkMesh.spots`; `DigController.ceilingSpots` da los de las
  secciones cargadas.

## 8. Acuíferos (parte 2)

Cada celda del subsuelo de 64 × 64 u (en el plano) y 24 u de alto tiene su
propio nivel de agua (de la semilla). Un hueco de ruido bajo ese nivel se
llena: lagos dentro de las cavernas con el agua de las pozas de §15.3.
Bajo el mar, el nivel es el del mar. Una celda puede no tener agua.

## 9. Menas (parte 2)

Las menas siguen siendo las vetas de `picar.md` §14 (no reaparecen: son
operaciones). En las paredes de las cuevas de ruido se leen mejor:
`wallSpeckRadius` sube de 0,14 a **0,24 u** y la celda de 0,9 a **1 u**,
con el punto en el 0,35–0,65 del medio (dos puntos a 0,7 u o más: entre
sus bordes queda más de una diagonal de la malla y nunca se juntan).
Manchas de 3–12 vértices, ~4 % del volumen. El cristal brilla un poco.

## 10. Rendimiento

- Meta: 60 FPS en GTX 1060 en release, sin tirones al moverse ni al saltar
  la cámara.
- Primera medida (4 090 secciones de 34 u, con sombra, fundido que
  cambiaba la malla cada cuadro): 15 FPS caminando, cuadros de 0,5–1,2 s
  al saltar. Con lo de §5 (26 u, sin sombra, de a 2 por cuadro, lista
  solo al moverse): ver §12.
- El hilo del juego nunca evalúa ruido para mallar; solo para la física
  (decenas de consultas por cuadro, con caché).
- Se mide en release con fotos (§12): media, peor cuadro y cuántos pasan
  de 17,2 ms; y el tiempo de mallado de una sección en el isolate.
- **Revisión del 2026-12-13** (pidió: caminando, menos del 2 % de cuadros
  sobre 17,2 ms y el peor bajo 25 ms). Lo que se encontró y se hizo:
  - El cuadro lento no era la GPU: a 0,7 de resolución y sin halos daba
    lo mismo, y el hilo de raster tarda ~1,5 ms. Era el hilo del juego
    (mediana 14 ms de 16,7), con ~9 ms de dibujo de 636 draws.
  - **Media resolución** (§5): de 836 mil a ~450 mil triángulos cargados.
  - **Recorte de la cáscara**: lo que queda entero más allá de la cáscara
    (24 u + 5,2 u de media sección) no se dibuja; de 636 a ~450 draws.
  - **Bordes de la media resolución**: las celdas de más afuera (enteras
    en la vecina) marcaban «toca el borde» y traían vecinas vacías.
  - La medida de caminar empieza cuando ya se cargó la caverna (antes
    empezaba justo después de la última foto, a 760 u: medía una recarga
    entera, que es el salto) y va corriendo a hasta 6,4 u/s (antes 12,6).
- Resultado (release, esta PC, no en una GTX 1060): caminando 10 s,
  **60,4 FPS, peor 26–35 ms, 2–4 cuadros sobre 25 ms y ~22 sobre 20 ms
  (~4 %)**; mediana 16,7 ms, p90 18 ms, p98 21 ms. Saltando de la
  superficie a la caverna: 60,1 FPS, peor 23–26 ms. Que ~25 % pase de
  17,2 ms es el reloj del juego bailando alrededor de 16,7 ms (la
  mediana es 16,7): por eso `foto_v2.txt` cuenta también sobre 20 y 25
  ms y da la mediana, el p90 y el p98. Los pocos picos caen cuando llega
  una malla del isolate.

## 11. Pruebas

- Determinista: la misma semilla da el mismo campo y las mismas mallas.
- Hay cavernas grandes: en una región de prueba, una componente de hueco
  de ≥ 15 u de ancho y volumen mínimo.
- Túneles conectados: el hueco grande de una zona es una sola componente
  (con los espaguetis), muestreado en rejilla.
- La superficie no se agujerea: a menos de 14 u del suelo el campo es
  macizo; las únicas aberturas son las bocas y los pozos. Nunca hay
  cueva bajo el mar abierto ni bajo la roca dura.
- La rejilla del isolate da lo mismo que el punto suelto.
- Lo que la ocupación descarta no tiene cueva.
- Las bocas bajan: más de 40 % de las redes tienen bajada, termina en un
  hueco del ruido bajo 14 u y la red sigue siendo una sola pieza.
- Acuíferos con nivel propio (parte 2).
- Dentro de una caverna sin picar no llueve (`lluvia_cueva_test.dart`).
- Picar sigue funcionando: una operación sobre una caverna cambia la
  densidad y re-malla.
- Las secciones vecinas comparten la costura (sin rendija), a resolución
  entera y a media; los puntos de hongos son los mismos a las dos.
- La media resolución tiene ~4 veces menos triángulos y la misma forma.
- Entre resoluciones, el faldón de la media llega a cada vértice de la
  costura de la entera.

## 12. Fotos: `ALAS_FOTO_V2=1` con `--foto-cueva <carpeta>`

Busca cerca la caverna queso más ancha (puntos con hueco ≥ 5,9 u entre
24 y 66 u de hondo; la más ancha de las 60 más cercanas) y deja al
viajero en su piso, así se cargan las secciones como al jugar. Fotos:
`caverna_queso` (vista amplia desde un costado), `caverna_techo` (desde
el piso, mirando hacia arriba: el techo y los pilares), `tunel_espagueti` (hueco
de espagueti con queso macizo, que no sea de una red de §16, mirando a lo
largo del eje), `mena_pared` (la pared de la caverna con más puntos de
mena), `entrada` (una boca con bajada, desde afuera) y, en la parte 2,
el lago. Después camina 10 s por la caverna y salta de la superficie a
la caverna; `foto_v2.txt` dice la media, el peor cuadro, el reparto
(sobre 17,2, 20 y 25 ms; mediana, p90 y p98), los cuadros lentos con lo
que tardó cada parte y el mallado en el isolate. Caminando, además: tick,
render y draws por cuadro, los hilos del motor (build y raster) y cuántas
mallas llegaron; y el mismo paseo a 0,7 de resolución y sin halos (si el
cuadro es de la GPU, ahí baja). `ALAS_SIN_LUZ_HONGOS=1` apaga las luces
de las plantas (para ver qué ilumina qué).
