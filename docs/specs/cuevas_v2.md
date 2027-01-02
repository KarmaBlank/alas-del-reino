# Cuevas v2: queso, espagueti y fideos (estilo Caves & Cliffs)

**Estado:** Aprobado por el dueño el 2026-12-13 («dale con todo», por el
orquestador). **v2.1** (2026-12-13, pedido del dueño: «son túneles y son
muy estrechos; mira cómo lo hace Minecraft»): bocas grandes, barrancos,
queso en pisos con pilares, espagueti ancho y domain warp (§3, §4, §13). Reemplaza la forma de las cuevas de `picar.md` §13 y §16; lo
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
| Caverna «queso» | 30–80 bloques | 15–45 u de ancho, hasta 25–40 u de alto, en pisos, con pilares |
| Túnel «espagueti» | 5–10 bloques | **3–6 u** de ancho (v2.1; antes 2,4–4) |
| Boca grande (v2.1) | entradas anchas en laderas | túnel de 4,8–7 u hasta una sala de 21–28 u |
| Barranco (v2.1) | grietas de los carvers | 4–10 u de ancho, 30–60 u de hondo, 45–130 u de largo |
| «Fideo» | 1–2 bloques | 0,9–1,3 u (a pie; agachado en lo angosto) |

Entre 14 y 80 u caben 3–4 pisos de cuevas.

## 3. La densidad

`CaveField` (`src/Features/Digging/Domain/CaveField.cs`, Dart puro,
igual en el hilo del juego y en los isolates; sale solo de la semilla):

```
densidad(p) = min(suelo(p) − |p|,  −aire(p))   ← luego las operaciones del jugador (§6)
aire(p)     = máscara(p) · max(queso(p), espagueti(p), fideos(p))   (> 0 = hueco, en u aprox.)
```

- **Queso.** Ruido 3D fbm (2 octavas) de longitud de onda 56 u, parejo en
  las tres direcciones (v2.1; antes ×1,6 en la vertical: no pasaban de
  ~20 u de alto). Hueco donde pasa `cheeseCut` 0,12 (antes 0,32) menos
  0,10 × un ruido lento de 300 u (zonas con más y con menos).
  - **Capas** (v2.1, el `cave_layer` de Minecraft): un ruido de 70 u en el
    plano y 17,5 u en la vertical (×4); el queso pierde `28 · capa²` u.
    Donde la capa pasa por 0 (hojas casi horizontales) el queso queda
    entero: salones anchos con piso y techo, en pisos, en vez de burbujas.
  - **Pilares** (v2.1): un ruido de 9 u en el plano y ~41 u en la
    vertical vuelve a poner roca donde pasa 0,42 (más arriba donde el
    ruido de zona de 110 u es bajo; nada donde es negativo).
- **Domain warp** (v2.1): el queso y el espagueti se muestrean en el punto
  corrido hasta 4,5 u por tres ruidos de 34 u: las formas dejan de leerse
  como «ruido».
- **Espagueti.** Dos ruidos 3D `a`, `b` (onda 40 u): túnel donde
  `√(a² + b²)` es casi 0 (la intersección de dos superficies = una curva).
  Grosor 0,165 (v2.1; antes 0,10) que respira ±30 % con un tercer ruido:
  **3–6 u de ancho**. Con la aspereza (±0,4 u) no es un tubo. Se conectan
  entre sí y con el queso solos.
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
14 u): el pasto nunca queda agujereado por el ruido. Lo que abre el suelo
son esferas de pico naturales (como §16): así el terreno de alturas se
hunde, el pasto se corta, la lluvia, la física y el guardado andan igual.

**v2.1: bocas grandes y barrancos** (`DigCaves.bigOf`, con otra serie de
números al azar que la red de §16, que así no cambia; van en el mismo
`DigCave` de la región):

- **Bocas grandes** (revisión v2.1 del dueño: «que se lea cueva de un
  vistazo», como la foto de referencia 06). La región (~400 u) se parte
  en 2 × 2 celdas; en cada una se buscan los puntos de **más de 25°**
  (`bigSlope` 0,47) entre 64 al azar (a más de 12 u sobre el mar) y se
  prueban los 12 más empinados en orden hasta que uno sirve:
  - **un umbral parejo**: el piso de la boca es un radio fijo (al pie de
    la cara, o hundido 1,5 o 3 u, `bigSink`, si así hay techo); entra
    **casi horizontal**;
  - **un arco de 6–8 u de alto** (`bigArchMin`–`bigArchMax` de medio
    alto) que en los últimos 8 u (`bigArchFan`) se cierra en abanico al
    túnel de 4,8–7 u de ancho; esferas de bóveda más un elipsoide chato
    que deja el piso plano;
  - **techo de roca**: en todo el abanico hay al menos 2,5 u de roca
    sobre el arco (`bigArchRoof`), sin hueco del ruido en el techo ni bajo
    el umbral, y sin otro túnel de la región (el barranco se arma antes)
    que pase por arriba o por debajo;
  - **de frente, despejada**: 3–15 u delante del umbral (`bigFront`) el
    suelo no sube más de 3 u sobre el piso: una ladera de verdad, no un
    escalón al fondo de un pozo.
  Si ninguno sirve, la celda no tiene boca. Del abanico, el túnel (el
  gusano de §16) baja a una **sala grande** a 12 u en el plano
  (`bigReach`): un elipsoide de 11–14 u de radio y ~6,5 u de medio alto,
  con el techo a 4 u bajo el suelo, su forma (lóbulos, cúpulas y 1–2
  columnas) y su adorno (poza, cascada, hongos); si el camino pasa de
  38 u (`bigPath`), no hay boca. Desde la sala, una bajada de 2,2 u de
  radio al hueco del ruido más cercano (`descentGoal`).
- **Sin láminas de pasto en el arco.** El terreno de alturas se hunde
  12 u bajo los trozos picados; en un acantilado el suelo de arriba,
  hundido, quedaba en el aire del arco, y los triángulos con alfa a
  medias asomaban como láminas verdes. Ahora el parche **no dibuja los
  triángulos que tocan un vértice hundido** (caen todos dentro de los
  trozos de voxels, que dibujan su suelo). Y el pasto se esconde también
  donde las operaciones de las cuevas (no solo las del pico) abren el
  suelo (`DigController._caveCutsGrass`, el centro de la tesela y 4
  puntos a 2,5 u).
- **Barrancos** (revisión v2.1: paredes de roca y una sola forma). Con
  0,6 por región, en el punto más alto de 6 del medio (a más de 25 u
  sobre el mar): una grieta de **8–16 u** de ancho arriba y **22–40 u** de
  hondo al medio (menos en las puntas y nunca a menos de 2 u del mar),
  45–90 u de largo; así **el fondo se ve desde el aire**. Es una sola
  forma, sin escalones: el ancho varía suave a lo largo (senos), cada
  estación (paso de 1,2–2,5 u) apila esferas más angostas abajo (65 %
  menos, `q^1,2`), con un vaivén suave a los costados (paredes con
  **voladizos**) y una **cornisa** de un lado al 35–55 % de la hondura.
  Se arma antes que las bocas de la región. Corta las cuevas de ruido:
  desde el aire se ve el queso en las paredes.
- **Roca por pendiente** (`dig_chunk_mesher`): en lo picado a más de 2 u
  bajo el suelo natural, la pared de más de ~50° (normal contra el
  «arriba» del lugar: 0,6–0,8) pasa al color de la piedra × su sombra de
  pared; el pasto queda solo en el borde de arriba. Por encima de 2 u no
  (un hoyo de arena de pico seguía siendo de arena).
- **Revisión v2.1 del orquestador (2026-12-13): no un caño.** La boca
  era un cilindro perfecto con anillos y un remolino, y el barranco desde
  el aire un tajo azul oscuro parejo. Ahora:
  - **Forma** (`_bigMouth`, con su propia tirada por dónde está la boca:
    no cambia qué bocas ni salas salen): el ancho ondula a lo largo (de
    0 a +10 %, así el techo sigue con su roca), el eje se mece ±0,5 u de
    costado, la bóveda se carga a un lado (12–22 % del radio) y el piso
    ancho al otro; 3–5 lóbulos a los costados (el fondo a 0,4 u sobre el
    piso), dos mordidas en el labio de arriba por fuera del umbral y 2–4
    piedras caídas (sumas de piedra de 0,5–1,1 u) contra las paredes,
    delante de la boca y al fondo del arco, con el paso del medio libre.
    El piso baja hacia adentro: escalones de 0,45 u cada 2,2 u desde
    4,5 u del umbral, hasta 1,35 u (los suaviza el elipsoide del piso:
    se lee como una bajada); el túnel sigue desde el último.
  - **Roca a cielo abierto** (`dig_chunk_mesher`): en un trozo de las
    cuevas generadas, una ventana de 9 × 9 columnas a 1 u dice hasta
    dónde baja el aire desde el cielo; el vértice que tiene una a menos
    de 3 u abierta hasta su altura (−1 u) ve el cielo. Esa pared no es
    roca de cueva (ni la de ruido aunque esté honda): gris tibia
    (`openRockWarm`) con estratos (bandas de 1,7 u de alto que ondulan
    con el tono de la pared) y alfa `openRockAlpha` 0,66.
  - **`terrain.gdshader`**: con alfa 0,66, la normal suave de la malla con
    relieve de piedra (más fuerte) y la luz del sol, sin la «linterna» de
    la cueva. Las caras chicas de las capas de 0,15 u, con la normal de
    cada faceta, se leían como anillos y un remolino.
  - Falta: pasto que cuelgue del borde.
- Las esferas de las bocas grandes y los barrancos son **de paso**
  (fuerza `DigCaves.passage` = 1): pasan de `CavernDecor.hallFrom` pero no
  son salas (sin poza ni cascada propias).
- **Ningún lugar a más de ~300 u de una boca grande**: en un bloque de
  6 × 6 regiones de la semilla 42, más del 97 % de la tierra (la prueba;
  con las bocas de antes, sin techo ni umbral exigidos, era el 99,7 %).
- La red de §16 pasa a ser lo menor: `networkChance` 0,9 → 0,5.
- En el fondo de un barranco la neblina oscura y la cáscara no se
  prenden (`deepCave` × el techo de roca de `coverAt`): se ve el cielo.

**Autómatas celulares y mapa global** (nota del dueño: «nuestro mundo no
es infinito: es un planeta finito»). Lo pensado, con números:

- *Mapa global:* ya lo es, en la práctica. Las regiones de §16 son una
  rejilla fija del planeta entero (6 × 48 × 48), y cada una arma sus
  bocas y su barranco solo con la semilla y el suelo natural. Eso
  garantiza la regla de las 300 u por construcción (medido: 99,7 %), sin
  precalcular nada al nacer el mundo: se arma por isolate cuando el
  viajero se acerca (~22 ms por región).
- *Autómatas para la forma:* no por ahora. La física, la búsqueda del
  suelo, la lluvia y el mallado leen la densidad en cualquier punto, al
  instante. Un autómata de k pasos pide k celdas de margen y tener la
  zona calculada antes de leerla: ~50 mil celdas × 5 pasos × 26 vecinos
  ≈ 6,5 M operaciones por sección, más un caché compartido entre los
  hilos. El umbral de ruido con capas, pilares y warp ya da las cifras
  pedidas (§13). Encajan mejor en lo que no choca: musgo y hongos que se
  extienden, charcos, estalactitas y coladas. Eso queda para la parte de
  decoración, después de los acuíferos.

Además (lo de antes):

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

### 4.1 Salida caminable (2026-12-16)

Pedido del dueño: **toda cueva tiene una salida caminable** (rampa o
galería a la superficie). Medido con la física del viajero subiendo
desde el fondo (semilla 42, 16 × 16 regiones,
`pruebas/Features/Digging/SalidaCaminableTest.cs`):

- **Redes sin boca caminable** (5 de 70: solo tenían el pozo vertical).
  El pozo lleva una **rampa en hélice** por su pared, del piso de la
  sala al pasto, al 0,4 (22°): esferas de 1,2 u (`rampRadius`) a un
  costado del pozo (`_Net.shaftRamp`). Se sube en las 5 (8–12 u).
- **La bajada a las cuevas de ruido**:
  - Iba por el valle a la hondura mínima y al final caía 18 u en 4 u.
    Ahora, a menos de 5 u de la meta, da vueltas en **hélice**
    (`_spiral`, radio ≥ 3,5 u) a la pendiente `rampGrade` (0,4) y
    termina en línea recta.
  - La meta era el punto con más hueco, a veces el techo o media pared
    de una caverna (5–37 u sobre su piso). Ahora baja hasta el **piso**
    de la caverna (`_toFloor`).
  - Si el suelo de arriba, el mar o la roca dura la obligan a ir más
    empinada que la rampa, se abandona: 46 → 29 bajadas.
  - Las esferas de una rampa van a **0,4 r** (los túneles, 0,75 r,
    `rampStep`). Con 0,75 r el piso era una fila de cuencos con bordes
    de 45–60° y el viajero se trababa en una bajada al 0,37.
- **Puentes de roca** (`DigCaves.bridgesOf`). Donde el piso de un túnel
  o rampa de la red cruza una caverna de ruido (hueco a 0,2, 0,6 o
  1,2 u bajo el piso, o en los costados de abajo), van esferas de
  piedra (`DigOpKind.add`, ×40) bajo el piso. Son más gruesas en los
  extremos de cada tramo (1,1 r en el medio, 1,8 r en los extremos):
  estribos de un **arco natural**, no una losa. Van **antes** que todo
  lo de la red, que las corta donde pasa el túnel; lo que pica el
  jugador va después y las rompe como cualquier roca. Son operaciones
  de siempre: se guardan y se mandan igual. Antes, en 15 de 27 bajadas
  una caverna se comía el piso y quien subía caía 5–50 u.
- **Resultado**: de 29 bajadas, **27 se suben caminando** hasta la sala
  del medio y nadie cae. En las otras 2, la bajada se junta con otro
  túnel de la red (cae 1–3 u en él), que también lleva a la sala.
- **Rampas de las entradas de ruido** (§13.7; `_rimRamps`). El hoyo
  tiene la forma que dé el ruido, a menudo un pozo:
  - En cada columna abierta al cielo (cada 2 u, a ≤ 8 u del centro) se
    busca el primer piso bajo el aire, que es donde cae quien cae.
  - Del piso más hondo sale una rampa; otra por cada piso que quede a
    más de 2 u de los que ya tienen, hasta 3 (`rimMost`). Ninguna para
    un hoyo de menos de 1 u.
  - Cada rampa va a nivel hasta 13 u del centro (`rimHelix`, por fuera
    del disco de la entrada) y sube en hélice al 0,4 por la roca hasta
    el pasto, junto al hoyo.
  - Lleva sus puentes como las de la red. Donde cruza un barranco, un
    arco aparte va después del barranco y antes de la rampa, y lo cruza
    cerca de arriba. Antes se caía 16 u.
  - Medido (418 entradas): 581 rampas, **572 se suben caminando**
    (98 %). El 83 % de las columnas abiertas caen al piso de alguna
    rampa (±1,5 u); con una sola rampa, la mitad. En 3 rampas el
    viajero todavía cae 2,6–11 u.
- **Queda sin resolver**: un bolsillo de ruido suelto, sin túnel ni
  entrada que llegue, se sale con «volver a la fogata» (P,
  `volver_a_la_fogata.md`) o picando; también el 17 % de los pisos de
  las entradas que no tienen rampa propia.
- Cambia los mundos ya generados (la misma semilla da cuevas algo
  distintas): aceptado, todavía no hay jugadores. Lo picado guardado se
  sigue aplicando encima.

### 4.2 Barrancos de roca (2027-01-01, dueño)

«Se ve como si solo hubiera pasado una esfera comiéndose eso.» Así era: una hilera de esferas. Ahora
cada tramo entre dos estaciones es un tajo (`Gully`) con sección propia: pared en estratos que salen y
entran, una repisa de un lado, fondo irregular y el labio siguiendo el suelo, sin dientes. Es una sola
operación de picar por tramo. El hueco queda en el mismo lugar y con la misma hondura que antes, así
que vale también en los mundos que ya existen. Prueba: `BarrancoFoto`.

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
  más de 3 u bajo el suelo**: un disco de **20 u** y de **−16 a +18 u** en
  la vertical (v2.1; antes 26 u y ±22 u) (nunca arriba de 14 u bajo el suelo). La lista se rehace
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
- **Cono de la vista** (v2.1): con más hueco hay muchas más secciones con
  malla (~2000 cargadas). Cada cuadro, una sección se dibuja solo si su
  esfera (5,2 u) toca el cono de la cámara (la diagonal de la pantalla
  16:9 más 0,2 rad de margen) o está a menos de 5,2 u. Hondo en la cueva
  vale para todas; afuera, solo para las de cueva (las picadas dan sombra
  a lo que se ve). Se rehace si la cámara se movió 0,2 u, giró más de
  ~1,8° o se mostró una sección nueva.
- **Lotes** (v2.1): una sección solo de cueva, cuando termina de entrar
  con el fundido, se junta con sus vecinas en un lote de 4 × 4 trozos ×
  2 secciones (~10 × 10 × 19 u): una malla (`mergeDigMeshes`), un draw.
  Su nodo suelto sale de la escena. Si se re-malla o se suelta, sale del
  lote y el lote se rehace (a lo sumo 2 por cuadro, el segundo solo si
  el primero costó menos de 1,5 ms). El cono y la cáscara se miran por
  lote (su centro y su alcance). Lo picado sigue suelto (cambia seguido
  y da sombra). Caminando por la caverna: de ~445 draws a ~240, de los
  que la cueva es ~30–40.
- **Oclusión por conectividad** (v2.1, como el recorte de cuevas de
  Minecraft): el isolate, al mallar, inunda el aire de la sección y
  guarda qué lados se unen por aire (`DigLinks`, 36 bits: lado a × lado
  b; sin mallar, todo). Hondo en la cueva, al rehacer el recorte, una
  búsqueda a lo ancho desde la sección de la cámara cruza a la vecina
  solo si el lado por el que entró se une con el de salida, nunca en
  contra de una dirección ya tomada y solo hacia secciones dentro del
  cono y la cáscara. Una sección sin datos es aire si toca el suelo o
  está encima, roca si no. Se dibuja lo alcanzado (un lote, si alcanzó
  alguna de las suyas). En el borde de una cara del cubo no hay vecinas:
  ahí no se aplica (queda el cono). Los hongos, flores y halos de las
  secciones no alcanzadas tampoco se arman (§7). Solo el dibujo: la
  física, el suelo y los hongos (para recoger) siguen igual. Caminando:
  ~240 alcanzadas de ~1800 secciones de cueva, 28 lotes dibujados de 117
  (37 sin la oclusión).
- Las secciones de cueva **no dan sombra** del sol (están bajo 14 u de
  roca): dibujarlas en cada cascada de sombra costaba la mitad del cuadro.
- De cada trabajo, las secciones de cueva se muestran de a **2 por
  cuadro** (subir 12 mallas juntas trababa ~45 ms); lo picado, enseguida.
- **Cáscara y neblina.** Hondo en la cueva (de 10 a 14 u bajo el suelo,
  `WorldGame.deepCave`), la neblina se vuelve casi negra (empieza a 9 u,
  tapa la mitad a 20 u: §7) y una esfera oscura de **18 u** (v2.1; antes
  24) alrededor de la
  cámara (sin luz, de las dos caras) tapa el cielo y la superficie: desde
  abajo el terreno de alturas no se dibuja, y más allá de lo cargado se
  veía el cielo.
- Cuando una sección con cueva toca un costado, se pide la vecina: las
  cuevas nunca quedan abiertas al vacío dentro del alcance.
- Todo en isolates, de cerca a lejos, hasta 2 trabajos a la vez.

**Fundido.** Una sección nueva entra disolviéndose en 0,5 s
(screen-door dither como `lod_fade.glsl`). Hay 8 materiales de
«cobertura» (`terrain.gdshader` con `fade_cover` = 1/8 … 7/8) que copian el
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

- **Sin el mar adentro** (v2.1): las cavernas bajan del nivel del mar
  tierra adentro (secas, como en Minecraft, hasta los acuíferos) y la
  superficie del mar se veía como un techo de agua. Hondo en la cueva
  (`WorldGame._deep` > 0,5) no se dibuja el mar.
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
  (0,004; 0,005; 0,008) empieza a 9 u con densidad 0,09 (v2.1; antes
  0,07, con la cáscara a 18 u): a ~17 u tapa la mitad. La roca la marcan los hongos y la antorcha.
  Pero el lavado principal venía de otros dos lados, que se vieron
  apagándolos de a uno en las fotos:
  - **las luces reales de los hongos**: hasta 12 grupos de intensidad
    3,5 × hasta 2,2, con alcance 6 u. `GlowLights.caveIntensity` bajó a
    **1,6** (un grupo es media antorcha);
  - **el relleno del cielo de `terrain.gdshader`** (`fill_color` y
    `bounce_color`, que van como emisivo y no pasan por
    `environmentIntensity`): hondo en la cueva se cambian por un gris
    oscuro (`WorldGame.caveFill` 0,12; 0,13; 0,16 y `caveBounce` 0,07; 0,065; 0,06: el techo y los pilares se leen apenas).
- **Luz de cueva, segunda vuelta** (v2.1: «oscura pero legible, como
  BotW»; con lo de arriba la caverna se veía casi negra a 20 u). Hondo en
  la cueva el relleno es frío y suave (`caveFill` 0,62; 0,68; 0,85 y
  `caveBounce` 0,3; 0,29; 0,28): paredes, techo y pilares se leen a
  30–40 u. La neblina queda pero no tapa: gris azulada (0,045; 0,058;
  0,085), desde 16 u con densidad 0,03 (a 40 u tapa la mitad). La
  cáscara pasa a 26 u y las secciones de cueva a 24 u en el plano (18
  abajo, 20 arriba). Los hongos alumbran la roca de alrededor: el
  alcance de un grupo de cueva es 6 + 1 por hongo (hasta 10 u; los de
  afuera, 3,5 + 0,8, hasta 6).
- **Sin borroso bajo tierra.** Lo borroso era la calidad automática: los
  cuadros pesados por CPU le bajaban la escala del render. Hondo en la
  cueva (`deepCave` > 0,5) la escala queda en 1; al salir vuelve la que
  tenía (`WorldGame._caveScaleHeld`).
- **La cámara no atraviesa la roca** (pedido del dueño, v2.1: «en un
  túnel podías ver a través del techo»). La causa: la altura mínima de
  la cámara de 3.ª era el suelo de afuera (`surfaceRadius`), que en las
  cuevas de ruido es la superficie; sin lugar, subía el ojo en vertical
  hasta arriba del techo. Ahora:
  - con el viajero bajo tierra (`WorldGame.cameraBuried`, lo pone el
    pico) no se aplican ni esa altura mínima ni el choque con el suelo de
    afuera;
  - el brazo jinete → cámara choca con la **densidad completa** (lo
    picado y las cuevas de ruido, la misma de la física):
    `DigController.cameraSolidAt`, en `FlightWorld.cameraSolids` (ahí
    ya estaban los caparazones de los titanes y los techos de las casas;
    rocas y troncos van por `obstaclePush`). Es sólido a menos de
    0,35 u de la roca (`cameraClearance`), así el plano cercano no corta
    un techo fino;
  - bajo tierra el brazo se mira cada 0,15 u (`FollowCamera.buriedStep`;
    con 8 muestras una pared fina cabía entre dos), se acerca al
    instante y se aleja suave, como antes;
  - con menos de la mitad del brazo libre (`crampedArm`), la vista pasa
    por encima del hombro, más cerca (la misma del arco, suavizada).
  - Prueba (`camara_cueva_test`): en túneles de ~3 u y en techos bajos de
    la semilla 42, 8 rumbos × 3 alturas, el brazo nunca cruza densidad
    > 0 (mirado cada 0,05 u).
- **Hongos y flores con luz real** (4/8/12 luces, como los de las redes):
  en los **puntos de piso** de cada sección. El isolate los busca en la
  densidad **sin lo picado** (no se mueven al picar): una columna al azar
  por celda de 8 × 8 columnas (1,2 u), cada piso que la cruza (roca abajo,
  ≥ 8 capas de hueco arriba y 2 de roca abajo, a más de 15 u bajo el
  suelo) con probabilidad 0,25 (los techos, 0,2; v2.1: con más piso,
  0,4 y 0,35 costaban ~9 ms del cuadro caminando); viajan en `DigChunkMesh.spots`. El pico arma con ellos
  la lista `CampController.noiseGlow` (1 de cada 5, flor de cueva), a lo
  sumo cada 0,5 s.
- **Rayo de sol** por los pozos, como §16.3.
- **Puntos de techo** (lugar para estalactitas, fuera de alcance por
  ahora): igual que los de piso (hueco abajo, probabilidad 0,35), en
  `DigChunkMesh.spots`; `DigController.ceilingSpots` da los de las
  secciones cargadas.

## 8. Acuíferos (parte 2)

> **Reemplazados el 2026-12-31 por los lagos de caverna (§15.3).** Las celdas con
> nivel y sus diques se borraron: los diques se veían como paredes rectas y el agua
> terminaba en un corte. Quedan el lecho y `DigWater`.

Lo pedido: celdas de 64 × 64 × 24 u con su nivel. **Lo hecho (desvío a
propósito):** una celda de **64 u en el plano** (`CaveField.aquiferCell`,
la cara del cubo partida en `round(π/2 · mar / 64)`), con **un nivel** de
la semilla: con 0,55 (`aquiferOdds`) tiene agua, a −40..+25 u del mar
(`aquiferLow`/`aquiferHigh`). Sin el alto de 24 u: un nivel por columna
alcanza para lagos y evita agua colgando entre dos capas.

- **Diques.** Donde dos celdas vecinas tienen niveles distintos, a menos
  de 1,5 u del borde (`damWidth`) hay roca hasta el más alto de los dos
  más 0,5 u (`CaveField.dammed`, en el campo y en la rejilla): el agua no
  se pasa de una celda a otra. Con niveles iguales no hace falta. La
  pared es una **distancia con signo** (por arriba o por el costado) y
  recorta el aire hasta 6 u afuera (`damReach`): sin escalón en la
  orilla (antes el aire saltaba de +1,4 a −44 en un punto, y la cámara
  que pasaba paralela la cruzaba). La celda vecina del otro lado de una
  arista del cubo se busca por la dirección 3D (antes, un índice fuera de
  la cara daba un nivel inventado y un dique de un solo lado).
- **Lecho** (2026-12-29; el dueño vio «agua en el techo»). El nivel es de
  toda la columna y el agua no llena nada: en un túnel que pasaba por
  debajo se veía la superficie del lago por encima de la cabeza. Ahora,
  bajo el nivel, el campo deja 0,35 u de agua (`lakeDepth`, se vadea) y
  2 u de roca (`lakeBed`), como distancia con signo; más abajo la cueva
  sigue, seca. Donde un túnel de las redes corta el lecho no hay agua.
- **La superficie** (`DigWater`, `_waterOf` en el isolate): un cuadro por
  celda de la sección cuyas 4 esquinas comparten nivel, con el nivel en
  las capas de la sección, más de 16 u (`aquiferDry`) bajo el suelo y
  aire en alguna esquina. Se dibuja con el agua de los lagos
  (`lake.gdshader`, `water.md` §20) en un nodo `lago-cueva` por
  sección, que se esconde con la sección (cono, alcance, oclusión).
- ~~**No se nada**~~: desde el 2026-12-31 son hondos y se nada (§15.3).

## 9. Menas (parte 2)

Las menas siguen siendo las vetas de `picar.md` §14 (no reaparecen: son
operaciones). En las paredes de las cuevas de ruido se leen mejor:
`wallSpeckRadius` sube de 0,14 a **0,24 u** y la celda de 0,9 a **1 u**,
con el punto en el 0,35–0,65 del medio (dos puntos a 0,7 u o más: entre
sus bordes queda más de una diagonal de la malla y nunca se juntan).
Manchas de 3–12 vértices. El cristal brilla un poco.

**En vetas (2026-12-31).** Repartidos parejo se leían como confeti: ahora un 28 %
de los cubos de 5 u los llevan juntos (0,85) y el resto casi ninguno (0,06), ~1,6 %
del volumen, con menos luz propia. Lo que da al picar no cambia.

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
- **v2.1** (pedido: caminando, p98 ≤ 22 ms y peor bajo 33 ms). Con
  ~25 % de hueco hay el doble de secciones con malla (~2000 cargadas, 1
  millón de triángulos). Medidas en release, esta PC, con la CPU libre
  de las otras sesiones salvo donde se dice:

  | Paso | Caminando | Draws | Notas |
  |---|---|---|---|
  | Antes (alcance 26 u, cáscara 24 u, cono) | 31 FPS, p98 60 ms, peor 193 ms | 445 | render 20 ms, tick 10 ms; raster 2,5 ms |
  | Alcance 20 u, cáscara 18 u, menos hongos | 53 FPS, mediana 17 ms, p98 37,6 ms, peor 95 ms | 380 | |
  | + lotes | **56,5 FPS, mediana 16,6, p90 26, p98 33,5 ms, peor 101 ms** | 240 | un `flutter_tester` ajeno corriendo |
  | + oclusión (y hongos por alcance) | 40 FPS, p98 68 ms (sin la oclusión, en la misma corrida: 37,5 FPS, p98 80 ms) | 235 | contaminada: otro `flutter_tester` y el isolate a 22 ms (14 limpio); el salto de la superficie, que no usa la oclusión, bajó de 57,7 a 47,9 FPS |

  Lo que queda: la cueva ya son ~30 draws de ~235; el resto es el
  paisaje, las criaturas y el campamento. Los picos vienen del tick
  (~11 ms en los cuadros lentos, «recursos» 4,5–6 ms) y de la llegada
  de mallas (la mayoría llega en cuadros lentos), no del dibujo. **No
  se llegó a p98 ≤ 22 ms**: a 0,7 de resolución da p98 27 ms y peor
  29 ms.
- **Revisión v2.1 del orquestador (2026-12-13)**: mirando una boca grande
  o un barranco desde la superficie, 15–21 FPS con 963 secciones sueltas
  (1,33 millones de triángulos) a la vista y 0 lotes. Lo que rompe la
  superficie iba por el camino del picado: sin lotes, sin cono, y la red
  entera (hasta los túneles hondos de la boca) dibujada a 90 u. Ahora:
  - Las secciones de picado de un trozo que solo tiene operaciones de
    las cuevas generadas (bocas, barrancos, redes) van **en lote** como
    las de cueva (`_Section.natural`); las que tocó el pico del jugador
    siguen sueltas (se rehacen golpe a golpe).
  - Las de picado **enterradas** (su techo a más de 3 u bajo el suelo
    natural) van en lotes aparte y, desde afuera, solo se dibujan a menos
    de 30 u (se ven por la boca); sin sombra. Las de la superficie dan
    sombra y no se recortan por el cono (su sombra cae en lo que se ve).
  - Meta: 60 FPS mirando una boca o un barranco desde la superficie y
    desde el aire (medida en §12).

- **Rendimiento 2026-12-14** (meta del dueño: todo a 60 FPS, ~17 ms;
  ningún cuadro de más de 33 ms después de la carga). Release, 1080p a
  pantalla completa, esta PC, con `v2.ps1`:
  - **Pasto** (`GrassTilesRenderer.refreshHidden`): volvía a mirar miles
    de teselas de una vez (20–80 ms). Ahora se reparte en cuadros, a lo
    sumo `hiddenBudgetUs` 1,2 ms por cuadro, del anillo cercano al
    lejano; y la lista de las operaciones de cada trozo que esconden pasto
    se arma una vez (`_grassCuts`).
  - **Trozos** (`_refreshDirtyChunks`): al llegar las cuevas de una
    región se rehacían cientos de trozos de una vez (82 ms). Ahora, los
    más cercanos primero (por la dirección, sin muestrear el suelo) hasta
    `chunkBudgetUs` 1,5 ms por cuadro.
  - **Cáscara** (oclusión al entrar): las secciones sin cargar miraban el
    suelo cada vez (20–26 ms); su centro y sus uniones quedan en caché
    (`_ghosts`).
  - **Recursos**: los halos de las plantas de luz a más de 10 u se rehacen
    1 de cada 3 cuadros; el barrido del campamento recorre las plantas de
    las cuevas una vez, sin copiarlas.
  - **LOD de bocas y barrancos**: las secciones de las cuevas generadas a
    más de 40 u van a media resolución (vuelven a entera a menos de 24 u;
    re-malladas en el lugar, las vecinas de media con faldón solo al
    volver a entera). Un barranco tenía 1,3 millones de triángulos.
  - **Volando** (datos de Criaturas, `--medir` y muestreo de CPU):
    - `DigOps.bareAt`: cada `version++` (cuevas que llegan) rehacía su
      índice entero sobre todas las operaciones (40–77 ms). Ahora se arma
      una vez y después solo entran o salen las operaciones que cambian
      (`_bareAdd`/`_bareRemove`; `setNatural` devuelve las bocas que
      cambiaron).
    - El pasto vuelve a mirar solo las teselas cerca de lo que cambió
      (`refreshHidden(near:)`: lo picado, las bocas nuevas, los hoyos que
      entran o salen del shader); todo, solo al cargar. Para cortar pasto
      solo cuentan las bocas de las cuevas, no las enterradas.
    - `PartBatch` (animales): una pieza que no se movió no se toca; si no
      se mueve ninguna, el motor no re-empaca la tanda.
    - `_ground`: mira solo las operaciones del trozo de la dirección (en
      caché), no todas las cercanas.
    - `_stepFades`: sacar un nodo que ya no colgaba de la escena tiraba
      «Child is not attached to this node» (`_detach`).
  - La foto suma p95 y p99 y un paseo por la superficie delante de la boca
    grande y por el borde del barranco (fase 5, 12 s cada uno).

  | Medida | Antes (main 2d7a3b1) | Después |
  |---|---|---|
  | Caminando en la caverna | p95 23,1, p99 26,0, peor 78,8 ms | p95 20,1–20,8, p99 23,8–25,1, peor 37–46 ms |
  | Peor cuadro picando (carga de región) | 189 ms (rangos 82 + pasto 78) | ≤ 26 ms de picar |
  | Saltar de la superficie a la cueva | p99 19,4, peor 23,4 ms | p99 18,5–18,7, peor 20–22 ms |
  | Superficie, boca y barranco | (no se medía) | p95 29, p99 34 ms |

  Lo que falta para la meta no es de picar: caminando en la caverna el
  hilo de la UI es tick 4,2 + render 7,0 ms (240 draws); por la superficie
  junto a la boca, tick 4,3 + render 9,0 ms (440 draws) con la mediana del
  hilo en 12,8 ms, y los picos que quedan son «escenario» (30–47 ms),
  «criaturas» (hasta 29 ms) y «pasto» (la colocación, 44 ms) en cuadros
  sueltos.

- **Rendimiento, ronda 2 (2026-12-14, rama `rend-picar2`)**, mismas
  condiciones; antes = main a75faed (m27 del orquestador):
  - El «congelón de 6 s» por la superficie era de la medición: [_Frames]
    mide el tiempo real entre cuadros y el hueco entre el primer paseo y
    el segundo (6 s de carga del salto) contaba como un cuadro. Ahora los
    primeros 6 s de cada paseo reinician la cuenta.
  - **Re-malladas sin picar**: al cambiar las regiones de cuevas se
    marcaban todos los trozos de todas las regiones, y cada trozo marcado
    re-mallaba todas sus secciones. Ahora solo los trozos de las regiones
    que entran o salen, y un trozo cuyas operaciones no cambiaron (su
    huella, `_Chunk.sig`) no re-malla sus secciones: 711 → 254 en 24 s.
  - **Llegada de mallas**: las secciones de las cuevas generadas (bocas y
    barrancos son de picado) se mostraban todas apenas llegaban del
    isolate, fuera del cuadro medido. Ahora van a la cola, las más
    cercanas primero, a lo sumo 3 y 30 000 triángulos por cuadro; lo
    picado por el jugador y las vacías, enseguida. Las regiones de cuevas
    que llegan se aplican dentro del cuadro (`_cavesReady`), no en el
    `then`.
  - `setNatural`: los conjuntos de las cuevas son por identidad (el hash
    de 8 campos de 25 000 operaciones costaba 8–12 ms); `DigOps.chunks`
    se arma una vez por versión; «deseados» recorre las cuevas región por
    región sin crear vectores; por trozo se guarda si es todo de cuevas.
  - `--medir` muestra las partes de «recursos» (`recursos:picar`,
    `recursos:caza`, `recursos:granja`, `recursos:barrido`…) y las de
    picar (`picar:trozos`…).
  - Animales: los lejanos, en su propia tanda cada 3 cuadros
    (`pesca_y_cocina.md`, ritmo por distancia).
  - **Lotes también para lo picado**: las secciones del jugador guardan
    su malla y entran a su lote cuando su trozo lleva `quietToBatch` 4 s
    sin picarse; al picar salen, y su lote se rehace primero (si no, el
    lote viejo tapa el hoyo). Volando bajo quedaban 104 mallas sueltas.
  - **Trabajadores de larga vida** (2 isolates con puertos en vez de un
    `compute` por trabajo): probado y quitado. Por la superficie daba lo
    mejor (p95 25,5, p99 29,6 ms), pero la caverna empeoraba en las dos
    corridas (p95 20 → 22–24 ms): probablemente porque las mallas vuelven
    copiadas por el puerto y no sin copia como con `Isolate.exit`. Para
    volver a intentarlo, con `TransferableTypedData`.
  - **LOD**: con 16–30 u (menos triángulos, por la GPU atrasada que vio
    Criaturas) el p95 por la superficie no mejoró y volvían ~530
    re-malladas: queda en 24–40 u.

  | Medida | Antes (m27) | Después |
  |---|---|---|
  | Superficie, boca y barranco | p95 27,5, p99 30,9, peor 6018 ms (medición), 711 re-malladas | p95 26,1–26,4, p99 28,9–29,6, peor 35 ms, 254 re-malladas |
  | Caverna caminando | p95 20,8, p99 23,2, peor 35 ms | p95 19,9–20,1, p99 22,3–22,5, peor 24–28 ms |
  | `--medir`, total | p95 20,3, p99 24,9, peor 73 ms | p95 19,8–20,3, p99 24,3–25,9, peor 33–34,5 ms |
  | `--medir`, «recursos» | picos de 22–34 ms | p99 4,1–4,4, peor 8,7–10,4 ms |

  Lo que falta por la superficie no es del tick: en los cuadros de más de
  20 ms el tick es 4 ms y el render 3,6, y el resto del hilo de la UI
  (p90 23,6 ms) queda fuera de lo medido («fuera» p99 15 ms en
  `--medir`). Hace falta un perfil de CPU de ese paseo para saber si es
  GC, crear isolates (`compute` crea uno por tarea) o el motor.

- **Rendimiento, ronda 3 (2026-12-14, rama `rend-picar3`)**:
  - **Medido**: aplicar las mallas que llegan (crear el nodo y subir los
    buffers) cuesta 0,1–0,9 ms por cuadro lento dentro del cuadro y
    ~0,3 ms fuera; rehacer parches del terreno por los hundidos, ~0,4 ms.
    No es eso: el perfil de CPU de Criaturas y la foto corregida dicen
    que los cuadros lentos por la superficie son el **render** (17 ms con
    ~460 draws contra 8,6 ms con 275 de media).
  - La foto anotaba cada hueco con el render del cuadro anterior: ahora
    cada hueco lleva su tick y el render que llega en la llamada
    siguiente. Suma una línea con lo de aplicar mallas (dentro y fuera
    del cuadro, MB, vacías, cambios de resolución) y los parches del
    terreno rehechos por los hundidos.
  - **Render de bocas y barrancos**: afuera sus lotes se dibujaban todos,
    también detrás de la cámara (por su sombra): ahora por el cono con
    12 u de margen; sin sombra a más de 50 u; fuera del reflejo del agua;
    su sombra es estática (`shadowStatic`: va al caché del motor; cada
    lote rehecho es un nodo nuevo). Las sueltas siguen dinámicas (su
    fundido cambia el material) y son pocas: lo quieto entra a su lote.
    Censo de Criaturas en --medir: draws de sombra p95 270 → 126 (vuelo
    bajo) y 261 → 158 (picada); cuadros sin dibujar casi igual (15 → 13 %,
    24 → 21 %): cerca del suelo la GPU se queda corta por píxel, no por
    draws (`rendimiento.md` §4.6.1).
    Sus lotes son de 8 × 8 columnas (4 veces menos draws); la clave del
    lote se guarda al entrar.
  - **Hundidos del terreno**: cada sección de cueva nueva cambiaba el
    conjunto y rehacía parches (714 cambios en 24 s): ahora lo de las
    cuevas se junta a lo sumo cada 0,5 s (57); lo del jugador, enseguida.
  - **Re-malladas**: al aparecer una sección de picado se re-mallaban sus
    6 vecinas siempre; ahora solo las que cambian de resolución. Un
    cambio de resolución por distancia tiene que pedirse 2 s seguidos.
  - Aplicar mallas de la cola: además, a lo sumo 1,5 ms por cuadro. Las
    vacías no limpian la caché del suelo si no había malla.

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
- **v2.1** (`CuevasV21Test.cs`), con el suelo parejo a 40 u sobre el
  mar y las semillas 42 y 7:
  - la fracción hueca entre 20 y 70 u queda entre 20 y 30 %;
  - los fideos son menos del 10 % del hueco y el queso más de la mitad;
  - la mediana del ancho de paso (la cuerda horizontal más corta de 4
    rumbos) es de 3 u o más;
  - la mediana del ancho del espagueti está entre 3 y 6,5 u;
  - hay corridas verticales de hueco de 25 u o más.
  Con la semilla 42, en 6 × 6 regiones:
  - las bocas grandes son deterministas;
  - desde cada boca hay una caverna de más de 20 u de ancho (medida con
    las esferas y el ruido) a menos de 40 u de camino, con techo de 4 u;
  - la boca abre la ladera, abocinada;
  - las esferas de paso no son salas;
  - más del 97 % de la tierra queda a menos de 300 u de una boca grande;
  - los barrancos miden 4–10 u de ancho, la mayoría llega a 30 u de
    hondo, y abren el suelo.
- Acuíferos con nivel propio (parte 2).
- Dentro de una caverna sin picar no llueve (`LluviaCuevaTest.cs`).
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
mallas llegaron; y el mismo paseo a 0,7 de resolución (si el cuadro es
de la GPU, ahí baja) y sin la oclusión por conectividad, con las
secciones alcanzadas y los lotes dibujados con y sin ella.

v2.1 suma: `caverna_pilares_1a` (primera persona en la caverna más
ancha, a 0,8 u del piso), `caverna_montura_3a` (tercera persona con el
ave al lado: se la llama si está descansando), `queso_amplio` (la
caverna de lejos, pisos y pilares), `espagueti_ancho` (el espagueti de
3–6 u, a lo largo), `boca_grande` (la boca grande de más pendiente a
menos de 500 u, desde afuera en la ladera) y `barranco_aire` (un
barranco desde 38 u sobre el suelo). Las lejanas esperan 16 s a que
cargue. Cada foto anota las secciones cargadas y las que se ven.
Fotos y números de v2.1: `cuevas_v2/v21d` a `v21g` en las notas de la
sesión. `ALAS_SIN_LUZ_HONGOS=1` apaga las luces
de las plantas (para ver qué ilumina qué).

## 13. v3: luz horneada (como Minecraft)

Pedido del dueño (2026-12-14): «repiensa cómo hacer de manera trivial el
arreglo sin que cueste nada… lo hizo Minecraft en Java… usemos
matemáticas, la mayor optimización posible». Plan del orquestador en las
notas (`cuevas_v3/PLAN.md`). Reemplaza lo de la rama `boca-look` salvo el
arreglo del alfa (§13.5).

### 13.1 La rejilla de luz

- Una rejilla de celdas cúbicas de **2 u** alineada al mundo (x, y, z
  del planeta): la misma celda para todas las secciones, así las
  costuras coinciden.
- Cada sección la hornea en su isolate al mallar, en una caja = la caja
  de la sección más un margen de **6 celdas** (12 u) de cada lado.
- La densidad natural de cada celda: el suelo y las cuevas de ruido con
  el vértice de la rejilla del campo más cercano (`CaveField.airCoarse`,
  sin el suavizado de 27 vértices ni su caché: con `air` cada celda de
  2 u calculaba 27 vértices nuevos y vaciaba el caché del mallado, y el
  juego mallaba 3 veces menos secciones). Se guarda por trabajo de
  mallado (`withLightCells`): las secciones de un trabajo están juntas.
  Lo picado se suma aparte en cada sección.
- Una celda es **aire** si la densidad en su centro (suelo, cuevas de
  ruido y operaciones) es ≤ 0; si no, roca.
- **Luz de cielo** (0–15): 15 en las celdas de aire sobre el suelo
  natural (a cielo abierto). La luz entera baja derecho sin perder (un
  pozo o un barranco abierto, iluminado hasta el fondo); a los costados
  se propaga por las 6 vecinas de aire bajando **3 por celda** (llega a
  ~10 u): un llenado por anchura (BFS), como el autómata de Minecraft.
  «Abajo» es el eje de la rejilla que más apunta al centro del planeta.
- **Luz de bloque** (0–15): los puntos de cueva (hongos, §13.3) emiten
  **12** y se propaga igual (4 celdas, ~8 u). La toma el máximo con la de cielo en el
  shader (es cálida).
- Las celdas de roca toman la mayor de sus vecinas de aire (para que la
  interpolación junto a la pared no oscurezca).
- **En cada vértice**: la luz interpolada (trilineal) en su posición; y
  el **AO**: la fracción de aire de la rejilla, interpolada en la
  posición corrida 0,75 u por la normal (rincones y grietas, oscuros).
- Fuera de la caja no se ve: una luz que llega desde más allá de 12 u
  por un camino que sale de la caja no cuenta (la diferencia en la
  costura es chica: la luz muere a ~10 u).
- Una operación del jugador en otro trozo no está en la lista de esta
  sección: un pozo picado a menos de 10 u ilumina esta sección recién
  cuando se re-malla.
- **Costo** (prueba, sin AOT, 36 secciones de cueva en trabajos de 6
  con un campo nuevo, como el juego): mallar 22,7 → 28,2 ms por sección
  con la luz (en el isolate, no en el cuadro).

### 13.2 El canal del vértice

- En la roca (alfa < 0,8) de las mallas picadas: `uv.x` = cielo × AO y
  `uv.y` = 2 + bloque × AO, de 0 a 1 (cielo y bloque / 15). Así se
  interpolan bien en el triángulo (empacados en un número, no).
- `uv.y` de 2 a 3 es la marca de roca horneada: la alfombra de copas va
  con 10 o más y las hojas de la escenografía de 0 a 1.
- AO: el aire de la rejilla 0,75 u afuera por la normal, de 0,45 en un
  rincón cerrado a 1 al aire.
- Picar re-hornea solo las secciones que se re-mallan (las que toca la
  operación y sus vecinas, ya marcadas); como la luz sale de la densidad,
  re-hornear da lo mismo que hornear de cero.

### 13.3 Puntos de cueva (hongos) en la rejilla de luz

- Un punto es una celda de aire de la rejilla con roca debajo (piso) o
  encima (techo) y aire del otro lado, a más de `CaveField.top` + 1 u
  bajo el suelo natural, con la densidad natural (picar no los mueve),
  por un hash de la celda: 0,69 de piso y 0,56 de techo por celda de
  4 u² (la misma cantidad por área que antes, 0,25 y 0,2 por 1,44 u²).
- Su lugar exacto: la superficie a lo largo de la vertical en esa celda
  (bisección de la densidad con el campo suavizado; si el centro no es
  hueco de verdad, no hay punto).
- Es de la sección que tiene el centro de la celda (sin repetir); las
  vecinas lo ven igual para su luz de bloque.
- Alumbra (luz de bloque) solo el 30 % (`spotGlowOdds`, otro hash de la
  celda): con todos, la cueva entera salía naranja pareja; así la luz
  queda en charcos alrededor de los hongos.

### 13.4 El shader de cueva

- Roca horneada (marca de §13.2): cuánto es cueva sale de la luz de
  cielo, `cave_amount` = 1 − smoothstep(0,55, 0,95, cielo). Afuera (cielo
  entero) todo sigue igual; adentro se funde a lo horneado.
- El color (en toda la roca horneada, también afuera: las vetas y
  grietas de `Stone()` se leían como remolinos): facetas grandes de roca
  low-poly. La celda de Voronoi de ~1,3 u del mundo (los 8 puntos
  vecinos) da a todo su pedazo un tono (±10 %) y una normal inclinada
  (0,55 × un hash); la cara según mira esa normal, como Minecraft:
  0,78 + 0,24 × arriba + 0,1 × un costado fijo. Los bordes son polígonos
  irregulares (la malla de 0,15 u sola se leía lisa, «de plastilina»).
- **Menas** (alfa 0,52, `oreAlpha`; la vuelta de la roca no las tapa):
  borde neto, su color vivo, un brillo de faceta hacia el ojo y algo de
  luz propia (`ore_glow`; antes el color del vértice se corría en rayas).
  Lo mismo servirá para las vetas que brillan de
  `progresion_y_automatizacion.md` (fase C).
- **El fondo** (la cáscara a 26 u y la neblina de la cueva,
  `WorldGame.caveFogColor`): roca oscura tibia (0,05, 0,042, 0,034); azul
  marino, más allá de las secciones cargadas (24 u) una caverna ancha
  mostraba un fondo plano que se leía como cielo.
- Luz: piso cálido (0,16, 0,145, 0,125) + cielo × blanco tibio × día +
  bloque × ámbar (1, 0,8, 0,56) × 0,95, cada uno con la curva de
  Minecraft x / (2 − x) (lo bajo, más oscuro). «Día»: el brillo del
  relleno del cielo (`fill_color`) contra el de mediodía, de 0,12 a 1,2.
- Va en `emissive` (en lugar del relleno azul del cielo y la «linterna»
  de cara). En `Light()` el sol se apaga por `cave_amount`; la antorcha y
  la fogata (luces locales) siguen alumbrando. Sin tinte de sombra del
  cel ni acuarela adentro.
- Roca de cueva más tibia: `caveRockShade` (0,7, 0,66, 0,6), antes fría
  (0,62, 0,64, 0,70).

### 13.5 El alfa (de `boca-look`)

La roca al aire de bocas y barrancos va con alfa **0,57** (antes 0,66) y
se funde con la de cueva (0,55): con 0,66, un triángulo entre las dos
pasaba por el alfa de la piedra de la escenografía (0,6), con grietas y
vetas onduladas (los «remolinos azules»).

### 13.6 Fuera de los pases caros

Ninguna malla picada proyecta sombra (cuevas, bocas, barrancos y los
hoyos del jugador): adentro el sol ya no entra (§13.4) y afuera la luz
de cielo horneada oscurece lo hondo. Ya no se dibujan con margen fuera
del cono para su sombra. Siguen fuera del reflejo del agua (capa
`clouds`).

### 13.7 Bocas sin caño

> Desde el 2026-12-31 lo que hay en cada sitio es una cueva entera (§15).

Sin el generador de tubo barrido (`_bigMouth`, su sala y su bajada: se
borraron, y `DigCave.bigMouths` pasó a `openings`): una boca es donde
las cuevas de ruido (queso o espagueti) cruzan la superficie, donde un
ruido de «entradas» lo permite (como Minecraft 1.18).

- **Sitios** (`CaveField.entranceSite`): celdas de 90 u del espacio, a
  lo sumo uno por celda: un punto al azar de la celda llevado a la esfera
  del mar (si cae fuera de su celda, no hay), y solo donde el ruido de
  entradas (onda 420 u) pasa 0,2. Deterministas y sin el suelo: la misma
  respuesta para el mallado, la física y la luz.
- **Techo bajo** (`CaveField.topAt`): en un disco de 11 u alrededor del
  sitio, el techo de las cuevas (14 u bajo el suelo) sube hasta −6 u
  (pleno hasta el 45 % del radio, después vuelve suave). El queso o el
  espagueti que pasa por debajo rompe el suelo con su propia forma: el
  borde es el del ruido, no un círculo. Si no pasa nada por debajo, no
  hay boca (el 75 % de los sitios en tierra abre el suelo).
- **La operación `window`** (`DigOpKind.window`, del centro sobre el suelo
  natural y 12 u de radio): no cambia la densidad; marca los trozos de la
  entrada, que se mallan desde el suelo con el terreno hundido (como las
  bocas de antes) y quitan la hierba. `DigCaves.bigOf` pone una por
  sitio de la región sobre tierra (no en la costa).
- **Mallado**: los trozos de una entrada se mallan hasta 36 u bajo el
  suelo (`windowReach`): desde afuera se ve hacia adentro (las secciones
  de cueva de siempre cargan solo alrededor del viajero ya bajo tierra;
  hasta 21 u, por el hueco se veía el fondo celeste). La operación pasa
  al isolate con radio hasta 16 u (`DigOp.fromList` cortaba en 8 y la
  entrada no llegaba). En una sección con una `window`, el campo entra
  hasta el techo de su columna; lo que queda bajo el suelo natural (> 0,4 u) es
  pared de roca (al cielo, roca al aire).
- **Física**: `DigOps.densityWith` mira el campo bajo el techo de
  `topAt` (cerca del suelo, solo si hay una entrada cerca).
- **Pruebas** (`cuevas_v21_test`): más de 10 entradas en 6 × 6 regiones;
  más del 60 % abre el suelo y de esas más del 60 % baja a las cuevas; el
  borde es irregular (el alcance en 16 rumbos varía más del 40 %); lejos
  de una entrada no hay hueco sobre 14 u; la física ve el hueco igual que
  el campo; la entrada se malla desde el suelo con roca.
- **Lo de abajo del pozo** (2026-12-14): por la boca y el barranco se
  veía el mar (su casquete pasa bajo la tierra) y, sin él, el cielo del
  otro lado del planeta hueco. Ahora el mar no se dibuja bajo tierra
  (`water.md` §16) y un núcleo oscuro a 90 u bajo el mar
  (`DigController._placeCore`, 1 draw) tapa el resto. Como el mar solo se
  descarta donde la tierra está a más de 10 u sobre él, las entradas abren
  solo con el suelo a `CaveField.entranceGround` (14 u) o más sobre el
  mar: `topAt` recibe el suelo natural (física, mallado y luz, iguales).
  Cobertura a 300 u de una entrada o un barranco: > 0,97 → > 0,95.

#### 13.7.1 La boca de lejos (Borrador, 2026-12-16)

Los trozos de una entrada se arman a menos de 90 u (`_drawRange`); más
lejos el terreno de alturas no sabía de las cuevas de ruido y la boca
aparecía de golpe a ~90 u (fotos a 60, 85 y 100 u: rajas oscuras en la
loma hasta 85, nada a 100). Regla de «nada aparece de golpe».

- **LOD barato en los parches** (`buildTerrainPatch(mouths: true)`, solo
  los parches del planeta): en cada vértice a menos de 11 u de un sitio de
  entrada (`CaveField.entrancesNear`) y con el suelo a 14 u o más sobre el
  mar, se mira el aire del campo 0,6 u bajo el suelo (como el corte del
  pasto). Donde hay hueco, el color va a `mouthColor` (roca en sombra,
  lineal 0,045 / 0,038 / 0,032) con un borde suave de ±0,3 de aire.
- Así la boca existe a toda distancia como una mancha oscura con la forma
  del hoyo; al entrar a 90 u el parche se hunde bajo los trozos de picado
  y queda la malla de verdad en el mismo lugar y del mismo tono.
- **Costo** (al armar parches, en el isolate; nada por cuadro): 24
  parches de 64² junto a 6 entradas, de 621–896 a 655–761 ms (+5 %
  dentro del ruido); 24 parches lejos de toda entrada, 459–469 → 471–472
  ms (+1–2 %).
- **Prueba de tono** (`--foto-cueva` con `ALAS_FOTO_SALIDAS=1`, la
  cámara 18 u sobre el viajero parado a 60, 85, 90, 95 y 100 u de la
  entrada): la boca se ve a todas esas distancias como la misma raja
  oscura en la loma, sin salto entre 85 y 100 u (antes, nada a 100 u).

### 13.8 Lotes grandes (paso 5, descartado)

Probado: lotes de cueva de 8 × 8 trozos y 4 secciones (antes 4 × 4 y 2),
juntados en otro hilo (`compute`). Lotes a la vista en la caverna 37–42 →
8–15, pero los draws del cuadro solo bajan 254 → 240 (lo demás no es
cueva) y cada lote rehecho es grande (copiar al hilo y subir la malla).
Medido con el mismo release, alternando (`ALAS_LOTE_CHICO=1`), dos veces:

| | caverna p95 / p99 | render | superficie p95 / p99 |
|---|---|---|---|
| lotes chicos | 20,2 / 23,0 · 19,2 / 21,2 | 9,0 · 8,2 ms | 22,0 / 26,5 · 21,6 / 26,6 |
| lotes grandes | 21,7 / 25,2 · 21,2 / 23,9 | 9,2 · 8,3 ms | 37,5 (corrida mala) · 23,1 / 28,4 |

Peor: se quedan los lotes chicos. Lo que pesa en la caverna no son los
lotes de cueva sino los ~200 draws de afuera (terreno, escenario, pasto)
que siguen tras la cáscara.

### 13.9 La superficie tras la cáscara (cuevas-cull)

Hondo en la cueva (cáscara puesta), lo de la superficie que queda entero
fuera de la cáscara (26 u) no se ve: los parches del terreno
(`TerrainRenderer.cullOutside`, llamado por `DigController._stepShell`
cada cuadro con la cáscara puesta) no se mandan a dibujar. Cerca de una
boca no hay cáscara (`deepCave` pide roca encima), así que nada de lo que
se ve por la abertura se corta. `ALAS_SIN_CULL=1` deja todo como antes,
para comparar.

Lo que se dibuja hondo, por raíz de la escena (`_drawsLine` en la foto):
el terreno eran 66 draws (64 enteros fuera); casas de la aldea (31) y el
escenario (~28) son conjuntos instanciados cuyo volumen incluye la cámara
(no se cortan enteros); aldeas, santuarios y plumas, ~30 más, fuera.

Medido con el mismo release, alternando, dos veces (caverna caminando):

| | draws | render | p95 / p99 |
|---|---|---|---|
| sin cortar | 255 · 253 | 8,3 · 11,7 ms | 19,5 / 22,1 · 25,7 / 28,8 (corrida mala) |
| cortando | 206 · 204 | 7,9 · 7,9 ms | 19,6 / 21,2 · 19,4 / 21,8 |

−50 draws y −0,4 ms de render, pero el p95 no se mueve: tick + render
(~11 ms) ya caben en el cuadro de 16,7 ms; los cuadros de 17–20 ms son el
vaivén del intervalo entre cuadros, no cuadros perdidos (sobre 25 ms: 1–3
de 600).

### 13.10 Bocas y barrancos a la vista (cuevas-visibles, 2026-12-15)

El dueño jugó la 0.5.4 en su mundo (semilla 42) y recorrió bastante sin
ver ni una boca ni un barranco. Lo medido, en el juego real con la
semilla 42 (`--foto-cueva` con `ALAS_FOTO_BOCAS=1`) y con una prueba
(`cuevas_inicio_test`):

- **Bocas hay de sobra, pero se veían solo de cerca.** A 2 km del inicio
  hay 50 sitios de entrada; 41 abren el suelo (13 a menos de 1 km, la más
  cercana a 245 u). Casi todas son hoyos chicos en lo llano: mediana
  ~25 u² abiertos a 1 u bajo el suelo; 8 de las de menos de 1 km pasan de
  90 u². Las bocas (`window`) se mallaban solo a 40 u y lo que llega al
  suelo de las cuevas (barrancos) a 90 u: de 120 u para allá no había
  nada, ni desde el ave.
- **Barrancos, casi ninguno cerca del inicio.** Piden el suelo a 25 u
  sobre el mar y el inicio está en lo bajo (18 u): 2 en 2 km (el más
  cercano a 1,4 km). Con las semillas 7 y 1234, 4.
- La partida guardada no pisa nada: las cuevas generadas no se guardan,
  salen de la semilla y del suelo natural; el guardado solo tiene lo
  picado por el jugador (`DigOps.toJson`).

Cambios:

- **Se mallan de lejos** (`DigController.openDrawRange`): las bocas y
  lo de las cuevas que llega al suelo, a menos de **220 u** (se sueltan a
  250 u); las cuevas de las regiones se arman a 280 u (antes 200). Lo
  enterrado sigue a 40 u y lo picado por el jugador a 90/120 u. De lejos
  van a media resolución (§10). `ALAS_BOCAS_CERCA=1` vuelve a 90/120 u,
  para comparar.
- **Barrancos también en lo bajo**: el punto más alto del medio de la
  región sirve desde **16 u** sobre el mar (antes 25); la hondura sigue
  sin bajar a menos de 2 u del mar y ninguno queda de menos de 10 u. A
  2 km del inicio: 6 barrancos con las semillas 42, 7 y 1234 (el más
  cercano a 76, 163 y 508 u).
- **El labio de roca**: en una boca o un barranco de las cuevas, la
  pared empinada es roca desde 0,3 u bajo el suelo natural
  (`rimFrom`; antes 2 u, que sigue para los hoyos del jugador): el borde
  se lee como roca, no como pasto que se hunde.

Fotos (semilla 42; carpeta de notas `bocas/`):

| | antes | después |
|---|---|---|
| barranco a 200 u | pasto liso | el tajo con su sombra |
| barranco a 120 u | pasto liso (0 trozos con malla) | el tajo entero (387 trozos) |
| boca a 120 u | nada (0 trozos) | la boca (485 trozos) |

- **Cuarta resolución de lejos**: las secciones de las cuevas generadas
  (bocas, barrancos) van a cuarta resolución (puntos cada 0,6 u, ~1/4 de
  los triángulos de la media) desde 90 u, y vuelven a media a 80 u
  (`DigController.lodFar4`/`lodNear4`); los faldones van donde la vecina
  es más fina. `ALAS_LOD4=0` lo apaga. Prueba: `cuevas_lod4_test`.
- Costo en vuelo (`--medir`, 2 tandas alternadas, de cerca =
  `ALAS_BOCAS_CERCA=1`; mediana 16,7 ms en todas):

  | | p95 (ms) | p99 (ms) |
  |---|---|---|
  | de cerca (como antes) | 20,3 / 20,8 | 24,9 / 25,9 |
  | 220 u con media resolución | 21,8 / 24,8 | 26,9 / 32,0 |
  | 220 u con cuarta desde 90 u | 21,3 / 21,8 | 25,8 / 26,4 |

  Lo que subía era la CPU del cuadro (`picar:trozos` y los lotes, p95 de
  0,8 a 2,2 ms en el giro de día): mallas más chicas, menos que subir.
- **La boca se oscurece hacia adentro**: en una entrada, la pared de cueva
  pierde color desde 2 u bajo el suelo natural hasta el 20 % a 12 u
  (`mouthDarkFrom`/`mouthDarkSpan`/`mouthDarkest`). Luz media de la pared
  bajo 1,5 u (prueba `cuevas_boca_oscura_test`): 0,124 → 0,026 (semilla
  42) y 0,126 → 0,028 (semilla 7).
- **En la nieve, roca**: en una entrada, lo que es nieve (material o
  pasto nevado) pasa a la roca de la boca desde 0,3 u bajo el suelo, aunque
  sea poco empinado; y la roca picada (alfa 0,55–0,585 en `terrain.gdshader`)
  no junta nieve fresca del clima: la boca de la semilla 7 se leía como un
  cuenco blanco.
- **El óvalo claro al pie del acantilado (semilla 42, a 628 u)** no es un
  hueco de la malla ni del suelo hundido: con las mallas de picado
  escondidas (`ALAS_FOTO_SIN=trozos`) el terreno de alturas está hundido
  en todo el acantilado, y sin hundir (`ALAS_FOTO_SIN=hundir`) la boca
  queda tapada; la malla cubre toda la superficie natural de los 105
  trozos de la boca. Es geometría de verdad: `CaveField.topAt` sube el
  techo hasta el suelo **de cada columna** en el disco de 11 u, y en un
  acantilado (el suelo sube de 22 a 50 u en ese disco) eso abre una
  chimenea por la pared hasta arriba: por la boca se ve el cielo. Arreglo
  propuesto (dominio y física, sin hacer): que el techo suba hasta el
  suelo del sitio de la entrada, no el de cada columna (o descartar los
  sitios con más de ~6 u de desnivel en el disco). Se probó cerrar la
  cueva de la boca vista de lejos (un tapón en el mallado) y no sirvió.
- Prueba: `cuevas_inicio_test` (semillas 42, 7 y 1234: 2 o más bocas de
  40 u² o más y un barranco a menos de 1 km del inicio). Con el umbral de
  25 u la semilla 42 falla (su barranco más cercano, a 1,4 km).

### 13.11 Cuevas en las paredes empinadas (2026-12-25)

En la toma de vuelo se veía de lejos una raja rota en un acantilado, con
trocitos blancos. Eran cuatro causas distintas, todas por medir en vertical
lo que en una pared pasa de costado:

- **Dientes blancos en el borde de las bocas**: en el bioma nevado, las 2
  capas de arriba eran nieve aunque la pared se viera de roca. Ahora hay
  nieve solo donde el suelo se ve nevado (`DigRules.layer`, como ya decía
  `picar.md`); si no, piedra. También cambia lo que da al picar ahí.
- **Túneles pegados a la cara** (la raja de la toma: ~50 esferas en 40 u de
  alto). El techo pedía 1,5 R hacia arriba, que en una pared son centímetros
  hacia el costado, y el piso de 12 u lo obligaba a trepar con el suelo.
  Ahora (`_Net.guide`): 1 u de roca también hacia los costados
  (`_lowGround`); bajo una pared el túnel queda más hondo que 12 u y sigue a
  su pendiente (hasta la roca dura de hoy); y si el suelo cae más rápido que
  2 pasos por paso, termina en un callejón.
- **Barrancos que cruzaban un cerro de lado a lado** (se veía el bosque del
  otro lado): se achican desde una pendiente de 1,0 y no cavan desde 1,6
  (`ravineSlopeFrom`/`ravineSlopeTo`). Un barranco descartado por corto ya
  no deja sus huecos sueltos.
- **Bocas que rajaban la pared de arriba abajo** (la «chimenea» de §13.10):
  una entrada abre solo las columnas a menos de 4–7 u de alto de su sitio
  (`CaveField.entranceBand`). Descartar los sitios con más de 6 u de
  desnivel quitaba ~73 % de las bocas. `ALAS_BOCAS_ALTAS=1` vuelve a lo de
  antes, para comparar.

Las cuevas generadas cambian de forma en las montañas también en los mundos
guardados (salen de la semilla); lo picado y construido no se toca.

Prueba: `cuevas_paredes_test`. Fotos: `--foto-cueva` con
`ALAS_FOTO_BOCAS=1 ALAS_FOTO_PARED=1` (el barranco y la boca más empinados).

### 13.12 Sin huecos entre la malla y el terreno (2026-12-28)

El dueño vio «algún vértice que queda como un hueco»: por ahí se veía a
través del suelo. Regla: **en todo momento, cada pedazo de suelo lo tapa el
terreno de alturas o la malla de voxels, o los dos; nunca ninguno.** Se
rompía de dos maneras:

- **En el relevo.** Al soltar un trozo su malla se iba enseguida, pero el
  terreno de abajo se cierra recién cuando un isolate rehace el parche (de a
  2). Y al llegar, el terreno se hundía con la malla nueva todavía calada
  por el fundido de 0,5 s. Ahora:
  - Un trozo soltado se sigue dibujando (`_closing`) hasta que ningún
    parche que lo toca espera ni se está armando
    (`TerrainRenderer.sinkApplied`). Si vuelve a hacer falta antes, sigue
    con lo que tenía.
  - El terreno se hunde cuando la malla nueva terminó de entrar. Lo ya
    hundido no se vuelve a levantar porque una sección se rehaga.
  - Lo recién picado (menos de 4 s) entra sin fundido: repite el suelo que
    había, y el hoyo tiene que verse ya.
- **En el borde, de costado.** El terreno es más grueso que la malla y entre
  sus puntos no pasan por la misma altura. Los dos bordes llevan una falda
  hacia abajo: la malla, de 0,4 u × resolución (`digHemDepth`); el terreno,
  alrededor de lo hundido, de 0,1 + 0,25 × celda, a lo sumo 3 u
  (`sinkRimDepth`).

Medido con rayos a 9° y 26° que cruzan el borde de un bloque de 3 × 3
trozos (semilla 42, ~10 000–18 000 por caso), los que no tocan ninguna cara
de frente:

| Malla / parche | Llano antes | Ladera antes | Ahora |
|---|---|---|---|
| Entera, nivel 7 | 0 | 0 | 0 |
| Media, nivel 7 | 1 | 14 | 0 |
| Cuarta, nivel 6 | 95 | 73 | 0 |

Queda una grieta de menos de 0,05 u en alguna esquina entre dos trozos en
cuarta resolución (2 de 3 283 rayos en otra muestra): esa malla se usa desde
80 u, donde es menos de un píxel. La prueba cuenta los huecos de 0,05 u o
más.

El relevo, medido en el juego (semilla 42, 4 idas y vueltas a 45 u/s frente
a una boca, ~3 355 cuadros, calidad media):

| | Antes | Ahora |
|---|---|---|
| Tiempo con algún trozo abierto y sin malla entera | 21,6 s | 0 s |
| Trozos así a la vez, a lo sumo | 728 | 0 |
| Secciones malladas | 6 008 | 6 082 |

De cerca (malla entera) la rendija del borde no existía: lo que se veía ahí
era el relevo.

Prueba: `costura_terreno_test`. En el juego, `--foto-cueva` con
`ALAS_FOTO_BOCAS=1 ALAS_FOTO_HUECOS=1` vuela un minuto ida y vuelta frente
a una boca y cuenta los trozos abiertos sin malla en `foto_bocas.txt`
(`ALAS_RELEVO_VIEJO=1`: sin el arreglo del relevo).

## 14. Paredes con forma de roca (2026-12-29)

El dueño: «parece que un gusano pasó por ahí… que parezcan cuevas». Visto
con el banco de fotos sin juego (`build/banco/foto_cueva.dart`, 1–5 s por
toma): los túneles de las redes son esferas en fila y se ven sus anillos, y
las cuevas de ruido tienen paredes lisas como de barro. Las cuevas v3 no
sirven de reemplazo: con `ALAS_CUEVAS_V3=1` la boca sale tapada y la bajada
muestra el vacío.

`RockShape` (`domain/RockShape.cs`, Dart puro). Solo **agrega** roca, así
que ningún índice, dique ni lecho cambia, y vale igual para la malla, la
física y todas las máquinas:

- **Bloques** (`at`): Voronoi con un punto al azar por casilla de 2,3 u de
  ancho y 1,3 de alto (aplastada en lo vertical). Cada bloque sobresale lo
  suyo, con la cara inclinada; la junta es de 0,14 casillas y se lee el
  canto. Con capas de ruido suave (primera vuelta) seguía pareciendo barro.
- **Cuevas de ruido**: hasta 0,75 u, entero en paredes y techo y un 10 % en
  el piso. El piso se reconoce porque el hueco crece hacia arriba: la
  derivada sale de los mismos 27 vértices del B-spline (`CaveField.slope`),
  sin tomar muestras nuevas.
- **Túneles**: bloques 1,9 veces más chicos, hasta 0,42 × el radio, desde
  media pared para arriba, con las esferas seguidas fundidas (0,45 u). El
  piso queda tal cual: las bajadas se suben caminando.
- **Salas**: en las paredes altas y el techo (abajo van la poza y las
  flores).
- **No la llevan** el pico del jugador, los barrancos ni las bocas a cielo
  abierto.

**Costo** (banco, 128 secciones): 649 ms con roca y 643 sin; misma basura
(~1,7 MB por sección). `ALAS_ROCA=0` la apaga para comparar.

En un mundo ya empezado las paredes cambian: algo puesto contra la pared
puede quedar con roca encima; se pica.

## 15. Cuevitas que se abren en cavernas (2026-12-31, pedido del dueño)

> «Las cuevas no tienen que ser todas túneles. De repente ahí son grandes, con
> espacio, como los de Minecraft actualmente: puede ser una cuevita, pero luego
> se abre una cueva muy grande.»

`Grotto` (`src/Features/Digging/Domain/Grotto.cs`, puro, sale de la semilla). En cada
sitio de entrada (§13.7) hay una, dentro del mismo campo de densidad que el ruido:
la malla, la física y la luz la ven igual, sin piezas aparte.

### 15.1 La forma

- **Boca** chica (1,7 u de radio) y **garganta** que baja serpenteando. Se prueban 8
  rumbos y se queda con el primero que deja roca sobre la caverna.
- **Caverna** de tamaño al azar, un elipsoide deformado por ruido suave para que no
  se lea redondo, con las paredes de roca de §14.
- **Unión suave** entre tramos y con las cuevas de ruido (`Grotto.Join`): no hay aro
  donde se tocan.
- **Dos cavernas nunca se pisan** (`Clashes`): de dos vecinas que se cruzan queda
  una.

### 15.2 Siempre se sale caminando

Bajo el camino hay una losa de roca de 4 u con la altura mezclada de los tramos
cercanos, y una rampa que entra a la caverna: ningún escalón pasa de lo que sube
un pie. `SalidaCaminableTest.cs` camina de la caverna a la boca con la física del
juego: al menos 9 de cada 10 cuevas (con la primera versión, ninguna de 16).

### 15.3 El lago del piso

El 65 % de las cavernas tiene un lago con orilla de entradas y puntas, en el mismo
piso: el lecho sube hasta pasar el agua, así que nunca termina en el aire. Es el agua
de los lagos de arriba, con su espejo y sus físicas (`water.md` §20): una hoya de 1,7 a
3,2 u en el medio, para nadar y bucear, que se vadea en la orilla. La rampa de bajada
entra al agua con taludes: se sale caminando desde el medio del lago.

### 15.4 La luz

- **Lo hondo es penumbra azulada, no negro ni café.** La neblina y la cáscara de
  §13.9 eran de un café más claro que las paredes: lo lejano se leía como un cartón
  plano. Ahora son más oscuras que la pared, y la pared tiene algo más de luz propia.
- **Los hilos de viento** no se dibujan bajo tierra, ni los anillos de lluvia en el piso.
- **La caverna se ve de punta a punta.** Las secciones de cueva se cargan a 24 u y la
  cáscara de §13.9 tapa desde 26 u: en una de 60 u, la pared del fondo era un corte
  negro. A menos de 24 u de una caverna grande se cargan todas las suyas
  (`_hallSections`), y a menos de 14 u la cáscara se aleja despacio hasta pasar la pared
  del fondo. Lo lejano va a media resolución y lo apaga la neblina, sin corte.

### 15.5 En mundos que ya existen

Las cuevas cambian de forma y de lugar. Lo picado, puesto y construido se conserva
donde estaba.

### 15.6 Fotos y pruebas

- `--foto-cueva <carpeta>` con `ALAS_FOTO_GRUTA=1` (o `=lago`): boca, garganta,
  caverna y lago con la luz del viajero. `ALAS_FOTO_SOLO=lago,boca` saca solo esas.
- `Pruebas.exe --cuevas archivo.ppm [semilla]`: cortes de seis cuevas sin abrir el juego.
- `AcuiferosTest`, `SalidaCaminableTest`, `CuevasInicioTest`.

### 15.7 Los cuadros en una caverna grande (2026-12-31)

Medido caminando de la boca al lago (`ALAS_FOTO_GRUTA=paseo` con `WL_PARTES=5`, 1080p
en Alta): la placa usaba 2,5 ms y el resto era el procesador.

- La búsqueda de lo que se alcanza por aire no terminaba en sus 3 ms y se repetía en
  cada cuadro. Ahora, si no alcanza, se intenta de nuevo a los 0,3 s.
- Recortar la superficie y las cuevas tras la cáscara: 6 veces por segundo y no en cada
  cuadro.
- Los animales de arriba, del otro lado de la roca (`WorldGame.BehindRock`), viven a paso
  lento y sin cuerpo de esqueleto. En la garganta, los que no pueden asomar por la boca.
- Un cuerpo fuera de la vista da sus pasos a 15 por segundo; bajo roca, sin sombra.
- El mapa de techos de la lluvia va al paso de la cámara (`clima.md` §10.11).
- El lago refleja la cueva (`water.md` §20): capa `RenderLayers.Caves`.

| 1080p Alta, RTX 5070 | antes | ahora |
|---|---|---|
| garganta | 88–97 FPS | 138–172 FPS |
| caverna y lago | 111–139 FPS | 206–306 FPS |

### 15.8 Los voxels en la placa: la prueba (2026-12-31)

`--prueba-voxeles` arma las secciones de una cueva con lago y calcula el mismo ruido en la
placa con un cálculo propio (`src/Godot/PruebaVoxeles.cs`). No cambia nada del juego.

En qué se va armar una sección con pared, en un hilo (21,2 ms de promedio):

| etapa | ms |
|---|---|
| densidad punto por punto | 12,57 |
| luz horneada | 5,99 |
| malla | 1,63 |
| ruido de la rejilla | 0,98 |
| suelo | 0,03 |

El ruido en la placa, con la vuelta a la memoria:

| secciones | procesador, un hilo | placa |
|---|---|---|
| 1 | 0,55 ms | 0,16 ms |
| 8 | 4,21 ms | 0,22 ms |
| 32 | 16,89 ms | 1,15 ms |
| 128 | 68,16 ms | 2,25 ms |

- La placa es unas 30 veces más rápida y da casi lo mismo: 0,0001 de diferencia media y
  0,008 la peor, sobre un ruido de −1 a 1.
- Pasar solo el ruido ahorra el 5 %: no vale la pena por sí solo. Lo caro es la densidad.
- El choque se calcula en el procesador con la densidad de allí: si la placa hiciera la
  malla, las dos cuentas tienen que dar la misma pared.
- Sigue, si se aprueba: primero no calcular la densidad de los puntos que están lejos de
  cualquier pared (misma malla, comprobable punto por punto) y después densidad y luz en
  la placa.

### 15.10 Cavar más rápido en el procesador (2026-12-31)

- Los 16 ruidos de cada punto salen **de a cuatro** (`SimplexLanes`,
  AVX2) y la mezcla de los 27 vértices también (`CaveLattice._blend`).
  Sin AVX2, el camino de antes.
- **Las paredes no cambian**: el resumen de la malla es idéntico, bit a
  bit, en los tres casos de `Pruebas.exe --voxeles gruta|picado|lejos`.
- Por sección con pared: **20,85 → 13,67 ms** (picado 15,11; lejos 7,66).

### 15.9 Lo negro en la pared de la caverna

En las fotos de la caverna hay manchas negras en la pared del fondo. Con
`ALAS_FOTO_RAYOS=1` la foto guarda además hasta dónde hay aire en cada dirección: la
pared está a unas 42 u y por esas manchas el aire sigue hasta 43–54 u. Son bocas de
pasillos; su interior se carga al acercarse, y hasta entonces se ven oscuras.

### 15.11 La entrada se ve: un peñasco (2027-01-01, dueño)

«No había entrada de cueva.» Tenía razón. En suelo casi llano la boca era una zanja que de frente no
se veía, las rocas de la corona la tapaban y el atajo de desarrollador dejaba mirando a otro lado.

- **`Crag`**: una roca en capas de unas 10 u de ancho y 3,4 de alto, con la entrada abierta en la cara
  que da ladera abajo. Va como una operación más de picar: se pica, se pisa y se sube como todo.
- **Por dentro** el techo baja menos que el piso y la pared se oscurece: de lejos se lee hueco.
- **El piso sigue la ladera** hacia afuera: no hay escalón en la puerta.
- **Solo donde se llega caminando**: una gruta cuya entrada caería en un despeñadero no se pone ahí.
- **Delante no crece nada** (`Grotto.Blocks`): ni rocas ni árboles en 14 u de frente.
- Solo en mundos de terreno 5 o más (`CaveField.Crags`): los que ya existen no cambian.
- Prueba: `IrACuevaTest`, 42 cuevas de tres mundos: la entrada se ve desde donde se llega y se camina
  hasta adentro. `WL_BOCAS` guarda fotos sin abrir el juego.
