# Spec: Picar y rearmar — pico de densidad al estilo Astroneer

Estado: **Aprobado por el orquestador por encargo del dueño, 2026-12-08**.
Reemplaza la v1 de cubitos (2026-12-07). Lo que quedaba abierto está en
§11 con la recomendación, que es lo que se implementa. **Revisión del
2026-12-09** (prueba del dueño en una loma: «solo le salieron hoyos»,
piedra casi blanca, manchas azules y triángulos verdes sueltos; no sabía
que Mayús aplana; «me meto en el hoyito que hice, empiezo a temblar
muchísimo»): la azada aplana al nivel, corta y rellena (§1.1), lo
aplanado de tierra que se ara, terraplén propio (§1.2), minería (§3.1),
colores de las paredes (§3), sin temblor en los hoyos (§6) y la prueba
`--prueba-aplanar` (§12).

Pedido del dueño (2026-12-07): «Recuerda que todo es voxels: en teoría
todo el mundo debería poderse destruir y rearmar con voxels.» Al probar
la v1 dijo: «no se puede picar, como que genera una cuadrícula de otras
cosas». Los cubitos de 0,15 u no se parecían a nada más del mundo
(Ghibli/BotW, terreno facetado). Decisión: **picar como Astroneer, no
como Minecraft**: el suelo es un campo de densidad y el pico le resta
esferas, nunca cubos.

Se apoya en `terrain_voxels.md` (el terreno como densidad facetada),
`recursos.md` (tala, inventario, feedback), `primera_persona.md` §5
(tajo, sacudida, lascas), `coop.md` (mensajes de juego) y `water.md` §12
(el agua de celdas usa lo picado).

## 1. Qué se ve

- Con el **pico** en la mano, el clic da un tajo de arriba abajo. Pega
  donde miras (a tu alcance) y **saca una esfera** de 0,25 u: queda un
  **cráter redondeado, chico y facetado**, del mismo color del suelo de
  alrededor (y de lo que hay debajo a medida que se ahonda: tierra,
  piedra, arena…). Nunca una cuadrícula ni cubitos.
- Cada golpe: lascas del color del material hacia ti, sacudida de la
  cámara y el sonido de la tala. La piedra aguanta 3 golpes (las lascas y
  el sonido avisan; el cráter sale al tercero).
- **Mantener el clic** sigue picando cada ~0,35 s: así se hacen zanjas y
  túneles.
- El pico **solo pica**: aplanar es de la azada (§1.1).
- **Rearmar**: con tierra, piedra, arena, nieve o barro en la mano, el
  clic **suma una esfera** igual: un montículo que se funde con el
  suelo. Un **fantasma** (esfera translúcida) muestra dónde.
- Lo picado va a la mochila: 1 del material por golpe que cava.
- **Sin hierba en lo tocado, y la hierba alta pegada al borde**: el
  shader de la hierba recorta **brizna a brizna** las 16 operaciones más
  cercanas al viajero (a menos de 20 u): sin briznas a menos de
  R + 0,12 u del centro y fundido hasta R + 0,27 u (la hierba vuelve
  entera ahí, no queda un disco cortado alrededor). Solo pagan esa
  cuenta las briznas dentro de una esfera que contiene esos hoyos.
  Las operaciones más lejanas (o pasadas las 16) esconden la tesela
  entera de hierba si su centro cae a menos de R + 0,9 u (media diagonal
  de una tesela); de lejos no se nota. Se vuelve a mirar al cambiar las
  operaciones o el grupo de las 16, no por cuadro. La tesela escondida se **entierra 6 u**
  (más que el hoyo más hondo y el parche hundido), con sus ejes intactos:
  aplastarla a cero dejaba pedazos de briznas flotando junto al hoyo.
- **Matas y piedras chicas** (≤ 0,5 u de alto) cuya base cae a menos de
  R + 0,1 u de una operación no se dibujan (si no, quedan flotando a la
  altura del suelo de antes). Los árboles y las piedras grandes no.
  Se rehacen solo los parches de escenografía cercanos (≤ 110 u).
- **Quién no deja picar**: otros sistemas registran un guardia
  (`DigController.guards`: esfera → aviso o null) que vale para picar,
  aplanar y sumar. La granja pone el suyo: no se toca el suelo a menos
  de ~0,3 u de una celda arada («Hay huerta aquí»).

- **Pista en pantalla** (2026-12-09: el dueño no sabía cómo aplanar):
  abajo al centro, donde la granja da las suyas. Con el pico: «Clic
  Picar  ·  Mantener  Zanja o túnel». Con la azada, fuera de la huerta:
  «Clic derecho  Aplanar a tus pies (mantener)»; dentro de la base la
  pista de la huerta lo dice junto a arar («Clic  Arar  ·  Clic derecho
  Aplanar  ·  Mayús + clic derecho  Estaca», o el problema de la celda
  más «Clic derecho  Aplanar»).

### 1.1 Aplanar con la azada

Pedido del dueño (2026-12-09): «Digamos, yo quiero en esta colina poner
cultivos. ¿Cómo le hago para aplanar?». Y después: «el pico se dedica a
picar y hacer hoyos, y la azada con el clic derecho aplana terreno».
**El pico ya no aplana** (Mayús + clic con el pico era la v1).

- **Clic derecho** con la **azada** aplana alrededor de donde miras
  hasta el **nivel**; **mantenerlo** sigue aplanando, un tajo cada
  0,36 s. El clic izquierdo de la azada sigue arando (`granja.md`
  §4.2); sobre una celda arada el clic derecho la devuelve a pasto, y la
  **estaca** de las ayudantes pasa a **Mayús + clic derecho**
  (`granja.md` §9.2). Cada tajo es un disco de **R = 1 u** (plano
  exacto en la mitad de adentro, §2): una huerta de 4 × 4 u en una loma
  de 15° se nivela en ~40 tajos (~15 s con el clic derecho apretado,
  caminando; `aplanar_test`: 40 tajos, desnivel final 0,04 u).
- **El nivel**: el de **tus pies** al empezar. Queda **fijo** mientras
  sigas aplanando cerca: se olvida a los 30 s sin aplanar o a más de
  12 u del último tajo. Así se baja por la loma rellenando sin que el
  nivel baje contigo.
- **Fantasma**: mientras se aplana, un disco translúcido de R = 1 u en el
  nivel, sobre donde miras (verde claro; rojo si ahí no se puede: agua,
  huerta).
- **Corta y rellena**. Lo que el tajo **corta** va a la mochila: **1
  objeto por cada 0,1 u³** del material que salió (tierra, piedra,
  arena…; lo que sobra se acumula para el próximo tajo). Lo que
  **rellena** se paga primero con lo cortado en el mismo tajo y lo que
  falta con **tierra** de la mochila (1 por 0,1 u³). Sin tierra
  suficiente el tajo **solo corta** (`flatCut`, §2) y avisa «Te falta
  tierra para rellenar». Una loma de 15° nivelada a media altura da y
  pide más o menos lo mismo (~5,9 u³ de cada para 4 × 4 u: ~60 objetos
  cortados que pagan el relleno).
- **Lo aplanado queda con la capa de arriba del lugar** (sin pasto):
  **tierra** en praderas, bosques, pasto seco, meseta, tundra y lomas;
  **arena** donde se ve arena (playa, dunas); **nieve** donde se ve
  nieve; **barro** en el pantano; **piedra** en la roca y los
  acantilados. Es una capa de **0,3 u** bajo la superficie aplanada (lo
  que se corta arrastra la tierra de arriba): por eso una loma de pasto
  aplanada se ve de tierra y **se ara** (`granja.md` §4.2), aunque bajo
  el pasto de las lomas haya piedra. Picar más hondo en lo aplanado
  vuelve a dar el perfil natural (§3).
- La granja vuelve a medir sus celdas cada vez que cambia el suelo
  (cualquier operación, también por coop): una celda aplanada deja de
  ser «Muy empinado».

### 1.2 Terraplén propio (subir el suelo)

Pedido del dueño: «¿Puedo crearme yo una plataforma y poner tierra y
hacerlo nivelado?». Decisión: **aplanar hacia arriba**, no un bloque de
construcción (los bloques siguen siendo el cimiento de las piezas,
`construccion.md`).

- Con tierra en la mano, clic: un **montón** (§1). Parado **sobre el
  montón**, el nivel es el de tus pies: aplanar alrededor con la azada
  **rellena** hasta ahí con tierra de la mochila (1 por 0,1 u³), y el
  nivel queda fijo al bajar del montón (§1.1). Un terraplén de 4 × 4 u
  y 0,5 u de alto pide ~80 de tierra: se saca aplanando o picando en
  otro lado.
- La cara de arriba queda plana y de tierra (§1.1); los costados bajan
  en talud (el borde suave del disco).
- Hasta **3 u** sobre el suelo natural (el tope de sumar, §2); más
  arriba se construye con piezas.

## 2. La densidad

- El suelo natural es la superficie de alturas del planeta tal como se
  dibuja (§5): `base(dirección)` = el radio del terreno en esa dirección,
  interpolado en los triángulos del parche fino (así lo picado calza con
  lo que se ve). La densidad natural en un punto `p` es
  `base(p̂) − |p|`: positiva adentro (sólido), negativa afuera (aire).
- Cada operación cambia la densidad, **en orden**:
  - **Picar** (pico, desde 2026-12-09): `f ← min(f, |p − c| − R)`, con
    `R = 0,25` (código 4, `carve`). Saca la esfera **entera**, así cada
    golpe ahonda lo mismo a cualquier hondura: ~0,33 u (apunta 0,08 u
    adentro de lo que miras). La prueba en juego del 2026-12-09 lo pidió:
    con la resta suave de abajo, cada golpe dejaba la densidad más
    empinada y el hoyo se estancaba (0,18 u el primero, 0,05 a 1,5 u de
    hondo; un túnel avanzaba 1,4 u en 60 golpes). `minar_test`;
  - **Cavar** (la v1 del pico; queda para los mundos guardados antes y
    para el agua de celdas): `f ← f − h·w(p)`;
  - **Sumar** (material en la mano): `f ← f + h·w(p)`;
  - **Aplanar** (azada, clic derecho): `f ← f + w(p)·((plano − |p|) − f)`;
  - **Solo cortar** (aplanar sin tierra para rellenar, §1.1):
    `f ← f + w(p)·min(0, (plano − |p|) − f)` (código 3, `flatCut`);

  con `w(p) = (1 − (|p − c| / R)²)²` dentro de la esfera de centro `c` y
  radio `R` (0 afuera): suave, sin bordes. Cavar: `R = 0,35`, `h = 0,35`
  (un cráter de ~0,7 u de ancho y ~0,2 de hondo). Aplanar: `R = 1,0`
  (antes 0,6: una huerta pedía ~60 tajos) con meseta: `w = s²(3 − 2s)`, `s = clamp(2(1 − |p − c|/R), 0, 1)`
  (1 en la mitad de adentro: deja el plano exacto donde miras y se
  funde hacia afuera).
- **Cavar y sumar la misma esfera se anulan** (es una suma). Un golpe de
  pico (`carve`) no se anula así: rearmar un hoyo es rellenarlo con
  montones o aplanarlo con la azada.
- Hondura máxima: **80 u** bajo la superficie natural desde las cuevas v2
  (`cuevas_v2.md` §2; antes 12 u, el fondo posible de las cuevas,
  `terrain_voxels.md` §3; hasta el 2026-12-09 era 2,1 u).
  El terreno hundido (§5) está a 12,3 u. Más abajo es «roca dura». Hasta 3 u por
  encima para los montículos.
- No se cava ni se suma donde hay agua (mar o lago: «Aquí hay agua»).

## 3. Materiales

| Material | Golpes | Da | Color |
|---|---|---|---|
| sod (tierra con pasto) | 1 | tierra | el del bioma |
| soil (tierra) | 1 | tierra | marrón |
| sand (arena) | 1 | arena | arena |
| stone (piedra) | 3 | piedra (y a veces pedernal, §3.1) | gris oscuro, el de la roca |
| snow (nieve) | 1 | nieve | blanco |
| mud (barro) | 1 | barro | marrón oscuro |

- **Qué hay en un punto**: si está por encima del suelo natural (más de
  0,03 u), el material de la última suma que lo cubre; si no, el perfil
  del bioma a esa hondura, en capas de 0,15 u:

| Bioma | Perfil |
|---|---|
| playa, mar | 6 de arena, luego piedra |
| pradera, bosque, pasto seco, meseta | 1 con pasto, 4 de tierra, piedra |
| bosque frío, tundra | 1 con pasto, 2 de tierra, piedra |
| pantano | 4 de barro, luego tierra |
| lomas | 1 con pasto, 2 de tierra, piedra |
| roca, acantilados | piedra |
| nieve | 2 de nieve, luego piedra |

- **Como se ve** (`DigRules.layer`, 2026-12-08): la tierra que se ve de
  arena (las dunas del interior son meseta pintada de arena) es **arena
  hasta la capa 6**, y la que se ve nevada (la nieve de las cimas se
  pinta por altura sobre cualquier bioma), **2 de nieve**; lo de abajo
  sigue la tabla. Se decide por el color de la superficie
  (`DigRules.top`, `granja.md` §4.2): el pico suelta arena donde ves
  arena, y las paredes de esos hoyos son de arena. Esa arena (y esa
  nieve) toma **el color de su suelo** (`DigRules.color`): la duna
  tostada no abre un hoyo amarillo claro ni suelta cubitos de otro tono.
- 2026-12-09: las lomas tenían 1 capa con pasto y luego piedra: el
  primer golpe ya sacaba piedra («enseguida una capa gris-blanca»). Ahora
  tienen 2 capas de tierra (0,3 u) antes de la piedra.
- **Lo cubierto** (en orden, la última gana): una suma cubre con su
  material lo que está por encima del suelo natural; un aplanado cubre
  con la capa de arriba del lugar (§1.1, `DigRules.flatTop`) lo que
  queda entre su superficie y 0,3 u más abajo (`DigOps.materialWith`).
- **Sumar con otro radio** (`addAt`, `radius` y `amount`): la granja pone
  una capa ancha y baja de tierra (R 0,6, hasta 0,12 u) sobre una celda
  de arena o nieve.

- **Colores** (lineales, 2026-12-09): la piedra era (0,46; 0,45; 0,43),
  ~2,7× la roca del terreno (0,17; 0,155; 0,14): al sol se veía casi
  blanca y, en las caras a la sombra, el relleno azul del cielo la volvía
  manchas azules. Ahora: piedra (0,20; 0,185; 0,165) (la roca del
  terreno, un poco más clara), tierra (0,26; 0,17; 0,10) (cerca del
  cantero arado), arcilla (0,42; 0,24; 0,15); arena, nieve y barro como
  estaban.
- **Sin pedazos sueltos**: picar de lado en una loma deja láminas finas
  de suelo colgando (el borde del cráter de arriba): de lejos, triángulos
  verdes sueltos. Al re-mallar un trozo, cada pedazo de malla **suelto**
  (sin arista compartida con el resto) de menos de 24 triángulos que no
  toca el borde del trozo **no se emite** (la física puede seguir
  pisándolo: es menos de un golpe de pico).
- **Color**: a menos de 0,1 u de la superficie natural, el color del
  terreno (el mismo que el parche: no se nota dónde empieza lo picado);
  más hondo, el del material. **Lo que cavó una operación** (paredes y
  techo de un hoyo, aunque estén cerca de la superficie) toma el color
  de lo de adentro (sin el pasto de la capa de arriba) según su peso: el
  borde del hoyo se funde y la pared nunca queda verde.
### 3.1 Minería: qué sale bajando

- Bajando con el pico sale el perfil del lugar (la tabla de arriba): en
  una pradera 0,15 u de tierra con pasto, 0,6 u de tierra y después
  piedra; en una loma, 0,45 u de tierra y piedra; en la playa, arena y
  arcilla; en el pantano, barro y arcilla.
- **Piedra**: cada esfera rota da 1 piedra; **1 de cada 8** (al azar de
  quien pica) da además 1 **pedernal** («Pedernal», el de las recetas).
  Desde 2026-12-10, en la piedra hay **menas** (§14): vetas de cobre y
  de hierro y racimos de cristal que se ven en la pared del hoyo. La
  ayudante que mina (`granja.md` §9) sigue siendo la otra forma de
  juntar pedernal y cristal.
- **Roca dura**: a **80 u** bajo el suelo natural no se cava más
  (`DigOps.maxDepth` = `CaveField.bottom`, `cuevas_v2.md` §2; antes 12 u,
  `VoxelGrid.maxDepth` capas: 80 × 0,15 u, que sigue siendo lo que se
  hunde el terreno). El
  último golpe sube su esfera lo justo para que el fondo quede en 80 u
  (`DigOps.carveAt`); con el fondo ahí, el
  golpe suena sordo (el «tock» grave de la piedra), saltan lascas grises
  y abajo dice «Roca dura: no se puede cavar más hondo». Aplanar tampoco
  baja más de ahí (el nivel se recorta).
- Objetos: `pico_piedra` (herramienta, receta a mano: 3 palos, 3
  piedras, 2 fibras; se aprende al recoger piedra), `tierra`, `arena`,
  `nieve`, `barro` y `piedra`. Ya no hay «cubos de voxel» para
  construir: el material sirve para montículos o se usa en recetas (las
  piezas de `construccion.md` siguen con su grilla y su cimiento
  automático).

## 4. Las operaciones — guardado y coop

- Se guardan y se mandan **las operaciones** (tipo, centro, radio,
  alto, material), **nunca la malla**, en el orden en que se aplicaron.
- Guardado: `mundos/<semilla>/terreno.json`,
  `{"v":2,"ops":[[tipo, x, y, z, R, h, material, plano], …]}`, cada
  ~10 s si hubo cambios y al salir. Guarda el anfitrión (o quien juega
  solo).
- **Migración**: si no hay `terreno.json` y sí `voxels.json` (la v1 de
  cubitos), cada cubito picado se vuelve una resta equivalente (esfera
  de R = 0,16 en su centro, con h = su hondura bajo el suelo natural +
  0,15: así el centro queda en aire aunque esté enterrado, y dos
  cubitos vecinos, a 0,15 u, quedan unidos) y cada cubito puesto una
  suma con su material (h = su altura sobre el suelo + 0,15). Se guarda en `terreno.json` (el viejo queda como estaba).
- **Coop, el orden lo pone el anfitrión** (así dos máquinas aplican lo
  mismo en el mismo orden):
  - quien pica aplica su operación al momento (pendiente) y la manda:
    el anfitrión a todos `{"k":"cavar","n":índice,"id":…,"op":[…]}`;
    el invitado se la pide al anfitrión `{"k":"cavarPide","id":…,
    "op":[…]}` y el anfitrión la numera y la reparte;
  - cada máquina aplica las operaciones numeradas en orden de índice;
    las pendientes propias van encima hasta que llega su número;
  - al entrar, el invitado manda `{"k":"vxhola"}` y el anfitrión
    responde `{"k":"vxmundo","para":id,"w":{…}}` con todas.
  - Un mensaje viejo de cubito (`{"k":"voxel"}`) se convierte como en
    la migración.

## 5. Una sola superficie: trozos re-mallados sin costura

El planeta se dibuja con parches de alturas (vértices cada ~0,6 u, 4
columnas de la rejilla de `VoxelGrid`). Donde hay operaciones, ese pedazo
se re-malla desde la densidad modificada:

- La rejilla de `VoxelGrid` (columnas de ~0,15 u, trozos de 16 × 16
  columnas ≈ 2,4 u) parte la cara. Un trozo con operaciones, y los
  vecinos a los que llega una operación a menos de 12 columnas de su
  borde, se mallan con **surface nets** sobre la densidad (puntos cada
  0,15 u de costado y de alto) en un **isolate**: el hilo principal solo
  sube la malla (0 tirones).
- **Cuántas columnas toca una esfera** (2026-12-11): radio / el ancho
  **de verdad** de la columna donde está su centro (el menor de sus dos
  lados, medido: `VoxelGrid.localColumnWidth`, −10 %), más 2. Antes se
  dividía por `columnWidth` (0,30 u), que pasa ~2 veces el ancho real
  (0,11–0,19 u, más angostas hacia las esquinas de la cara): una sala de
  cueva de 4 u dejaba trozos suyos sin re-mallar y sin vecino, y sus
  bordes, pegados al suelo natural, bajaban como **cortinas oscuras por
  el medio de la sala** (las «masas oscuras redondas» de la foto de la
  caverna). Lo mismo en las celdas que toca una operación
  (`DigController._cellsOf`). `columnWidth` queda para lo que solo
  necesita el orden de magnitud (el agua). Del cuadrado de trozos que
  alcanza, `DigOps.chunksNear` deja solo los que la esfera toca de
  verdad (su columna más cercana a menos de ese alcance: un círculo, no
  el cuadrado entero). **Costo medido** (`--foto-cueva`, misma caverna,
  reloj real; `ALAS_ALCANCE_VIEJO=1` vuelve al alcance de antes para
  comparar): al entrar, 59,1 FPS y peor 89 ms (antes 58,2 y 134 ms); al
  cavar un pozo a 3 golpes por cuadro, 56,3 FPS y peor 28 ms (antes 41,2
  y 52 ms): mallar los trozos que faltaban no pega. El tirón al entrar
  (80–130 ms con los dos alcances) es de llegar a una zona nueva y
  queda pendiente.
- Se dibujan con **el mismo material del terreno** (`terrain.gdshader`):
  mismas facetas, luz, niebla y cel. Sin operaciones cerca, la
  superficie de un trozo es exactamente la del parche (la base es su
  misma interpolación), así que el borde no se nota.
- Bajo esos trozos el parche se **hunde** 12,3 u (`VoxelGrid.sink`: la
  roca dura más 2 capas; antes 2,4 u, cuando se cavaba hasta 2,1). La
  hierba escondida sobre ellos se entierra 16 u (`grassBuryDepth`): más
  que el pozo más hondo. Cada trozo se malla desde el fondo de sus
  operaciones hasta arriba (como mucho la roca dura + 0,6 u)
  (`TerrainRenderer.setSinks`, la regla de antes: un vértice se hunde si
  él y sus 8 vecinos caen en trozos re-mallados). En el borde del
  conjunto, los vértices de la malla nueva se llevan **justo a la línea
  del borde** y a la altura de la base: la malla nueva y el parche se
  tocan en la misma arista. La malla nueva va 0,008 u por encima para
  que nunca peleen en profundidad, **salvo esos vértices del borde**, que
  quedan justo en el suelo: si subieran, entre la malla y el parche
  quedaría una rendija por donde se ve lo hundido (una línea negra en el
  pasto). Los cuadros que caen enteros sobre la línea del borde (sin
  área, con la normal al azar) no se emiten.
- En una pendiente (dunas) la superficie cruza varias capas en la misma
  columna del borde: al llevarlas todas a la línea y al suelo, algunos
  triángulos se doblan y miran hacia abajo (triángulos negros desde el
  hoyo). Los triángulos con un vértice del borde que miran hacia abajo o
  contra el aire no se emiten (el borde queda lejos de lo picado: ahí
  todo mira hacia arriba), y la **normal de los vértices del borde es la
  del suelo natural**, la misma del parche vecino.
- **Sin agujeros en las esquinas ni en el borde** (2026-12-17; el
  dueño veía agujeros en esquinas y vértices de lo picado). Por esas
  rendijas se veía el parche hundido 12 u, oscuro:
  - **Esquinas en L.** `shownFor` arma un círculo de trozos y en su
    borde queda a veces un trozo con sus dos vecinos de lado re-mallados
    y el de la diagonal no. En esa esquina ningún trozo lleva sus
    vértices a la línea del borde (cada uno tiene vecino de los dos
    lados) y quedaba una rendija. Ahora la diagonal también se re-malla
    (`DigController.fillCorners`, plana: igual al suelo). El relleno se
    calcula sobre lo que se queda (lo deseado y lo que la distancia
    todavía retiene, `keepChunks`) y nunca sostiene nada: la primera
    versión no soltaba un trozo que hiciera falta como diagonal, y un
    bloque de 2 × 2 se sostenía a sí mismo. Al volar se juntaban
    trozos sin fin (6,5 GB a los 30 min).
  - **Triángulos doblados del borde.** Los que miran hacia abajo al
    llevarlos a la línea del borde ya no se descartan: van dados vuelta,
    de cara al aire, y sin sumar a las normales. Sin ellos quedaba una
    rendija de ~0,03 u junto al borde, en las pendientes.
  - Prueba (`costura_picado_test`): un hoyo en el medio de un trozo,
    junto a su borde y en la esquina de cuatro trozos. Se mallan todos
    los trozos con las mismas reglas del controlador y se sueldan por
    posición. Ninguna arista suelta fuera del borde con el parche, y
    ninguno de 335 000–600 000 rayos radiales desde arriba baja 6 u sin
    tocar la malla. Con el mesher de antes: 4 aristas sueltas y 34 rayos
    que llegaban al parche hundido.
  - Quedan 1–3 aristas con 4 triángulos por hoyo: pellizcos de surface
    nets (dos vértices en la misma columna a 0,02–0,03 u de altura). No
    abren nada (los rayos no pasan). Para una 2-variedad estricta haría
    falta resolver esas celdas ambiguas (otro mallado); no se ven.
- El origen de cada trozo va en una rejilla de 64 u (exacta en float32):
  los vecinos comparten origen y la costura entre trozos no abre
  rendijas de redondeo.
- Lo hundido baja solo la posición: las **normales** (y los charcos) del
  parche salen del suelo natural. Si no, los vértices vecinos de lo
  hundido quedan con la normal torcida y alrededor del cráter se ven
  triángulos oscuros.
- Entre dos trozos re-mallados vecinos no hay costura: cada uno calcula
  también la fila de celdas del otro con la misma densidad.
- **Fundido**: un trozo nuevo entra sin cambiar lo que se ve (es igual
  a la base salvo lo picado, que es la respuesta al golpe). Se arma a
  menos de 90 u y se suelta a 120 u (el parche deja de estar hundido).
- El pasto v2 sobre los trozos re-mallados se esconde.

### 5.2 Que no se vea a través del hoyo (2026-12-28)

El dueño: «picas suelo […] en los vértices del hoyo, a veces hay un hueco
que es transparente y deja ver todo lo que hay por detrás».

- **La causa.** Hacia dónde miraba cada cuadro se decidía por la normal de
  su primer triángulo. En el borde de un hoyo el cuadro se dobla, esa
  normal salía al revés y sus dos caras quedaban de espaldas: el motor no
  las dibuja. Ahora sale de la rejilla: de qué lado está la roca y si
  (p, q, l) es derecha o zurda en esa cara del planeta.
- **Todo el golpe junto.** Las secciones de un golpe (sus trozos y los
  vecinos) se mallaban de a 2 y un trozo podía mostrar el hoyo antes que el
  de al lado. Ahora van en un solo trabajo y cambian en el mismo cuadro
  (`DigController._dugJob`).

| 120 hoyos de 1–14 golpes en ángulo, 3 semillas | Antes | Ahora |
|---|---|---|
| Aristas con una cara al revés | 1 262 | 0 |
| Rayos desde los ojos que atraviesan la roca (de 35 878) | 108 | 0 |

En el juego (`--foto-cueva` con `ALAS_FOTO_BOCAS=1 ALAS_FOTO_PICAR=1`, 16
golpes): un golpe se ve en 11 ms, el peor en 18 ms, a 60 FPS.

Prueba: `caras_picado_test`. Las de antes solo miraban que cada triángulo
existiera, no hacia dónde miraba. Queda un detalle de color: alguna cara
justo bajo el borde sale del verde del pasto.

## 6. Física

- `PlanetFlightWorld.voxelGround` da el suelo en las direcciones de los
  trozos re-mallados con alguna operación cerca: la superficie de la
  densidad modificada. Así el viajero, las criaturas, los troncos y los
  objetos sueltos caen al fondo del cráter y no flotan sobre un hueco.
- El suelo se busca bajando por la recta con pasos según la densidad
  (en el aire es casi la distancia a lo sólido: 0,4 de ella; mínimo
  0,05 u el primer metro y 0,15 u, una capa, más abajo), así un pozo de
  12 u cuesta ~100 consultas y no 240 (`minar_test`).
- Túneles: cerca del viajero, el suelo es la primera superficie **por
  debajo de sus pies** (hasta 0,35 u más arriba, para subir escalones);
  lejos de él, la de más arriba. (`FlightWorld` solo pregunta por
  dirección; un techo no se choca todavía, §10.)
- **Paredes del túnel** (2026-12-13; el dueño: «al pegarme al borde del
  túnel me teletransporta arriba»). Antes el túnel no tenía paredes: el
  piso curvo se subía de a poco y, al salir del alcance de sus esferas,
  el suelo era el de afuera (la superficie, 3–9 u arriba). Ahora, bajo
  tierra (los pies a más de 0,3 u bajo el suelo natural):
  - Al lado del viajero **nunca** vale el suelo de afuera: donde no hay
    picado, o el trozo aún no tiene malla, es roca y el suelo queda a la
    altura de sus pies.
  - Si ya hay roca a un escalón (0,35 u) sobre sus pies, es pared: el
    suelo no sube (`DigOps.tunnelGround`). Solo si su propio centro
    quedó en la roca se lo saca hacia arriba, como antes.
  - La pared empuja de costado (`DigOps.wallPush`, por
    `PlanetFlightWorld.voxelPush` en `obstaclePush`): el gradiente de la
    densidad, medido un radio sobre el centro. Así el piso (hasta ~56°)
    no empuja y quieto en la cuesta del túnel no se resbala.
  - Test: `tunel_pared_test` camina 5 s contra la pared (90°, 60°,
    30°) y queda dentro del tubo. Con la regla vieja sale arriba.
    Quieto en la cuesta, < 0,1 mm por paso.
- **Paredes irregulares** (2026-12-16; el dueño: «en paredes muy
  irregulares de cueva o roca el personaje se queda medio trabado»).
  - **Causa.** `wallPush` tomaba la densidad como distancia. En las
    esferas cavadas lo es, pero la de las cuevas de ruido no: su
    gradiente va de ~0,3 a ~5. Contra una pared empinada se metía casi un
    radio y después salía de un tirón (hasta 0,23 u hacia atrás en un
    cuadro); contra una tendida empujaba de más. En los rincones,
    una sola corrección con una sola normal lo dejaba dentro de la otra
    cara.
  - **Ahora.** La distancia es densidad / |gradiente|, y se corrige hasta
    3 veces (`DigOps.wallIterations`), cada una con la normal del punto
    nuevo, en total hasta 0,3 u por paso (`wallMaxPush`). Lejos, una
    sola muestra lo descarta (pendiente máxima `wallSteepest` = 6).
  - **Medido** (120 caminatas de 5 s en cuevas de ruido, semilla 42):
    cuadros empujado hacia atrás 246 → 113 y rebotes de altura 348 → 66;
    contra una pared ondulada 4 × empinada, tirón máximo 0,23 → 0,04 u y
    metido en la roca 0,13 → 0,04 u.
  - Lo que queda «trabado» son cuestas de más de ~60° (pozos y bajadas
    a las cuevas de ruido): son paredes de verdad. Escalar, después.
  - Test: `pared_irregular_test`.
- **Qué direcciones tienen suelo picado**: las que pasan a menos de
  R + 0,05 u del centro de alguna operación. La distancia al eje se
  saca restando vectores en `double` (`DigOps.offAxis`), no con
  `|c|² − (c·d)²`: a radio 12 500 y con vectores de 32 bits esa cuenta
  erraba hasta ~13 u² y decidía mal casi la mitad de las veces. La
  granja (y la física) veían entonces la loma natural sobre lo aplanado
  («Muy empinado», prueba del 2026-12-09: 3 de 16 celdas). `aplanar_test`
  ara las 16 celdas de una loma de 18° aplanada.
- El agua de celdas (`water.md` §12) ve cada celda de 0,15 u como sólida
  si la densidad en su centro es > 0 (`materialAt`).
- **Quieto en lo picado** (2026-12-09: «me meto en el hoyito que hice,
  empiezo a temblar muchísimo»). El temblor era de la **cámara**: en un
  hoyo, el suelo queda detrás del viajero y la cámara de 3.ª persona se
  acerca hasta lo primero que tapa (`primera_persona.md` §3.1). Guardaba
  el ojo ya recortado: al cuadro siguiente volvía a alejarse, chocaba y
  se recortaba de a 1/8 del brazo, cuadro tras cuadro. Ahora sigue al
  ojo sin recortar, el recorte es continuo (bisección del borde) y se
  acerca al instante pero se aleja suave (`CameraClearance.reachFine`,
  `follow`). La física del viajero parado en un cráter, un pozo hondo,
  una zanja, un montículo y lo aplanado queda quieta (< 0,1 mm por
  paso; `hoyo_quieto_test`), y la cámara contra la pared del hoyo
  también (`camera_clearance_test`). La prueba en juego lo mide (§12).
- **Salir del hoyo** (2026-12-17; «se traba en los hoyos»).
  - **Causa.** Junto a la pared de una zanja de 0,4 u (el doble del
    viajero), el salto no subía nunca. Una esfera picada más honda que
    su radio deja una tapa de roca al costado. La esfera del cuerpo
    (medida un radio más arriba) la tocaba al subir, y `wallPush`
    empujaba casi recto hacia abajo (−0,93): lo devolvía al fondo en el
    mismo paso, aunque sobre su cabeza había aire.
  - **Ahora.** `wallPush` empuja hacia abajo solo si hay roca justo
    sobre el cuerpo (2 radios arriba del centro): un techo de verdad. Si
    no, solo de lado.
  - Sube solo hasta 0,35 u sin saltar (el suelo se busca desde los pies
    + 0,35); más alto, con el salto (~0,5 u); más hondo, trepando (abajo).
  - Test (`SalirDelHoyoTest`): con los números del viajero a pie,
    cruza 20 hoyos al azar (pozos, zanjas, racimos y el hoyo propio,
    picado bajo sus pies) con W apretada, saltando si 0,2 s no avanza.
    Siempre sale y nunca pasa más de 0,3 s sin avanzar (el peor, 0,27
    s). La zanja que trababa va fija: sin el arreglo no sale en 12 s.
- **Trepar lo picado** (2026-12-29 al 2026-12-31): quitado; ver §6.3.
- **La cámara en un hoyo** (2026-12-17; «la cámara dentro del terreno»).
  - **Causa.** Las paredes de lo picado empujan solo con los pies a más
    de 0,3 u bajo el suelo natural. En un hoyo bajo, en 1.ª persona, los
    ojos llegaban a la pared sin que nada los apartara, y el plano
    cercano ancho (0,1 u) la cortaba: se veía dentro del terreno.
  - **Ahora.** La cámara usa el plano cercano ajustado (0,035 u) también
    cuando el ojo está a menos de 0,35 u de roca picada o de cueva
    (`solidAt`), no solo junto a rocas y lomos.
  - Foto: `--foto-cueva <carpeta>` con `ALAS_FOTO_HOYO=1` pica un pozo
    de ~0,9 u bajo el viajero, lo deja en el fondo y, con la cámara de
    siempre, saca `hoyo_1p_pared`, `hoyo_1p_costado` y `hoyo_3p`.

### 6.1 Trepar y ojos (2026-12-30, pedido del dueño)

- Trepar la pared de un hoyo: quitado (§6.3).
- Los ojos se quedan a 0,13 u de la roca (`EyeRoom`): más cerca, el plano
  cercano la cortaba y se veía a través.

### 6.2 El cuerpo siempre cabe (2026-12-31, pedido del dueño)

«Yo hago un hoyo y, como se hace más chico o de manera no uniforme, las colisiones
empiezan de repente a morirse.» El suelo de lo picado se leía en **un punto**
bajo el centro del cuerpo: en un hueco más angosto que él, el cuerpo se metía, y
en cada canto saltaba.

- **Apoyo ancho** (`DugFooting.Stand`): se apoya una bola del ancho del cuerpo
  (el viajero 0,15 u, los animales 0,3 u). Donde no cabe, queda sobre el borde. Lo
  que está a más de 0,35 u sobre los pies es pared, no apoyo.
- **Sin golpes** (`DugFooting.Ease`): sube a lo sumo a 5 u/s y baja a 8 u/s.
- **Las paredes ya no empujan hacia arriba** (`DigOps.WallPush`): en ciertos
  hoyos angostos sostenían el cuerpo en el aire para siempre, sin poder saltar.
- **Salir de un hoyo:** §6.3.

Pruebas: `HoyosAlAzarTest.cs` (40 excavaciones al azar, a pie y montado) y
`TreparHoyoTest.cs`.

### 6.3 Material bajo los pies (2026-12-31, pedido del dueño)

«En Minecraft es fácil poner bloques debajo de uno para elevarse.» Reemplaza a
trepar: subir pegado a la pared no se adivina, no costaba nada y se trababa.

- **Cómo.** Con tierra, piedra o arena en la mano, saltas mirando a tus pies y haces
  clic. El montón sube el suelo hasta tus pies y gasta 1 de material.
- El clic vale hasta 0,6 s antes de que el salto deje lugar. Sin saltar, dice
  «Salta y pon el material bajo tus pies».
- **Forma** (`DigOps.Pillar`): una suma de radio 0,7 u centrada en el suelo, con la
  fuerza justa para que la superficie quede en los pies (de 0,12 a 0,5 u por salto).
  No empuja el cuerpo ni lo entierra. Viaja por coop como cualquier operación.
- Mismos límites que poner tierra: ni en el agua, ni sobre algo protegido, ni a más
  de 3 u sobre el suelo natural.
- Los bordes bajos se siguen subiendo caminando (0,35 u) o de un salto.
- Prueba (`TreparHoyoTest`): pozos de 0,6 a 4 u, de tres anchos, a 30 y 120 FPS, y 24
  enredados al azar: se sale de todos. Empujar la pared saltando no trepa.

## 7. El pico y el feedback

- El pico es una `SwingTool` del campamento (el tajo de arriba abajo,
  `overhead`) a ~1,8× la velocidad del hacha: un golpe cada ~0,36 s al
  mantener el clic.
- El golpe busca la superficie con un rayo desde la cámara (paso 0,03 u
  y bisección) a tu alcance (`TravelerBody.reach` + 0,35 u).
- Lascas del color del material, sacudida y sonido de golpe («tock» de
  piedra más grave en la piedra). Los golpes a la piedra se acumulan por
  lugar (celdas de 0,2 u) y se olvidan a los 6 s.
- Poner: la esfera va centrada en la superficie que miras; no si te
  toca. Fantasma a 15 Hz.

### 7.1 Pega lo que toca la punta (2026-12-30, pedido del dueño)

`PickSwing.Touch`: primero lo que está en la mira; si ahí hay aire, lo primero
que roza la punta al bajar (de 0,7 rad sobre la mira a 0,6 bajo ella, 0,16 a
cada lado). Los golpes en el mismo lugar (0,32 u) se suman durante 8 s.

## 8. Rendimiento (60 FPS en GTX 1060)

- Re-mallar un trozo: ~18 × 18 × 30 puntos de densidad en un isolate
  (~2–5 ms fuera del hilo principal); como mucho 2 trozos a la vez.
  Hilo principal: subir la malla (< 0,3 ms).
- Un trozo: ≤ ~3 000 triángulos (lo normal: ~600, la superficie).
- La física pregunta `voxelGround` solo cerca de una operación (prueba
  de distancia barata); si no, el suelo de siempre.
- Densidad por punto: solo las operaciones del trozo (índice por trozo).
- Cuevas (§13): se arman en un isolate al cambiar las regiones cercanas
  (~1 vez cada 400 u de camino); las esferas enterradas se mallan a
  menos de 40 u y sin margen de vecinos (~100 trozos por cueva entera,
  menos de la mitad a la vez). La física y la hierba no miran las
  enterradas lejos (la hierba solo las de la boca).

## 9. API para otros sistemas

`DigController`:

- `raycast(desde, dirección, alcance)` → punto de la superficie;
- `digAt(punto, power:, toInventory:)` → el material si cavó;
- `addAt(punto, material)` → si sumó;
- `flattenAt(punto, plano)` → lo cortado y lo rellenado (u³), y si
  solo cortó;
- `level` y `levelAt(punto)` (el nivel de aplanar, §1.1);
- `levelTool` (lo que aplana con clic derecho: la azada), `rightHeld`
  (el clic derecho sigue apretado) y `otherHint` (la huerta ya da su
  pista); los engancha la página;
- `surfaceAt(dirección)` (la superficie de arriba de la densidad) y
  `topAt(dirección)` (la capa que queda a la vista);
- `hint`: la pista de la mano (§1);
- `groundListeners`: cada operación (propia o de coop) que cambió el
  suelo; la granja vuelve a medir sus celdas;
- `materialAt(celda)` y `edits.at(celda)` (celdas de 0,15 u: el agua de
  celdas);
- `onDig(material, cavó)`: gancho para el sonido y las ayudantes (la
  granja da un bloque más de cada 3 con la que mina);
- `cellListeners`: las celdas que cambió cada operación (también por
  coop); el agua despierta ahí (`water.md` §12);
- `wantChunks(trozos)`: re-malla esos trozos aunque no tengan cambios
  (el agua de celdas los pide).

## 10. Limitaciones (se nombran para no cerrar puertas)

- La física no choca con techos (un túnel se camina por adentro, pero
  saltar no pega en el techo). En un túnel la cámara de 3.ª persona se
  pega al viajero (lo de afuera del túnel la tapa); en 1.ª persona se
  ve normal.
- No se cava más hondo que 12 u bajo el suelo natural (§3.1): un túnel
  en una loma de 15° llega a ~45 u antes de la roca dura. Para salir de
  un pozo hondo: volar, o subir con montículos (material en la mano).
- Árboles, matas y piedras de la escenografía siguen donde están aunque
  se cave bajo ellos.
- Un trozo en el borde de una cara del cubo usa solo su cara (puede
  verse la costura si se cava justo ahí).
- Las cuevas de `terrain_voxels.md` §3 (densidad del planeta) no se
  dibujan; desde 2026-12-10 las cuevas son operaciones de pico que salen
  de la semilla (§13), con la base de §2 igual.
- Sin derrumbes.

## 11. Preguntas abiertas (con la recomendación que se implementa)

1. ¿Cuánto se puede cavar? → 12 u bajo la superficie (2026-12-09, «dale
   con todo» del dueño: pozos y túneles largos de verdad); el terreno
   hundido baja con eso. Más hondo cuando el planeta entero sea densidad.
2. ¿Pico mejor? → después; `power` ya está en la API (más golpes de
   piedra por tajo).
3. ¿Aplanar cuesta o da material? → **desde 2026-12-09, sí** (§1.1): lo
   cortado da material y el relleno cuesta tierra (antes ni costaba ni
   daba, y el relleno salía de la nada).

## 12. Prueba: `--prueba-aplanar [carpeta]`

Con `--prueba`, al cargar: busca cerca del inicio una ladera de pasto
(pradera o loma, 8–20° de caída, sin agua) y lleva ahí al viajero. Pasa
por seis vistas fijas y escribe en `estado.txt` el nombre de cada una
cuando está lista (un script de afuera saca la foto, como
`--prueba-obra`, `foto_aplanar.ps1`); al final, «fin». Las vistas son
de 3.ª persona y con la herramienta del paso en la mano (azada al
aplanar, pico al minar). El cuadro que se aplana va en los ejes de la
grilla de la base que se funda ahí, así coincide con las celdas de la
huerta:

1. `antes`: la ladera intacta, de costado.
2. `aplanado`: después de nivelar 4 × 4 u al nivel del centro con
   tajos de aplanar de verdad (`flattenAt`, con la mochila: lo cortado
   paga el relleno).
3. `huerta`: con una base fundada ahí y la huerta arada en lo
   aplanado.
4. `zanja`: 4 u más arriba, primero un **pozo** picado hasta la roca
   dura (se anota cada capa desde el pasto) y alrededor una zanja de
   1,5 u de largo y 1 u de hondo, con golpes de pico de verdad
   (`digAt`). El viajero al borde, con el pico en la mano.
5. `tunel`: un túnel de ~2,5 u hacia adentro de la loma desde la pared
   alta de la zanja, picado como un jugador (rayo desde el ojo, golpe,
   avanzar).
6. `hoyo_quieto`: el viajero parado en el fondo de la zanja, con la
   cámara de siempre (sin vista fija): se miden 2 s de su posición y de
   la cámara.

Escribe `prueba_aplanar.txt`: la caída antes, cuántos tajos, lo cortado y
rellenado (u³) y lo que entró y salió de la mochila, la diferencia de
alturas que queda en el cuadro (≤ 0,05 u), la capa de arriba en 9 puntos
(tierra), cuántas celdas de la huerta se pueden arar (todas las del
cuadro); lo que dio el pozo capa por capa (tierra arriba, piedra abajo,
pedernal) y a qué hondura llegó la roca dura (80 u ± 0,1); el largo
del túnel, aire en su eje y techo sólido encima; y lo que se movió el
viajero y la cámara parados en el hoyo (≤ 1 mm por cuadro), con «bien»
o «falla» en cada línea.

## 13. Cuevas (2026-12-10)

> **Reemplazada en la forma por §16 (2026-12-13):** cada región trae ahora
> una red de túneles, no un gusano suelto. Lo que sigue vale para cómo se
> dibujan, se chocan y se pican (operaciones naturales de la semilla, sin
> guardar ni mandar); «Dónde» y «Forma» quedan como historia.

El dueño: «cavar dentro de las cuevas voxel». Las cuevas son
**operaciones de pico que salen de la semilla** (`DigCaves`,
`DigCaves.cs`), no un campo de densidad aparte: un gusano de esferas
picadas ([DigOpKind.carve]) que entra por una ladera y baja hasta unos
metros bajo el suelo. Así se dibujan, se chocan y se pican con lo mismo
de §2–§6, y lo que el jugador pica adentro es una operación como
cualquiera.

- **Dónde.** Cada cara del cubo se parte en 48 × 48 regiones (~400 u). En
  cada una, con probabilidad 0,45, hay una cueva. La boca: la ladera más
  empinada de 10 puntos al azar de la región (pendiente > 0,25, ≈ 14°),
  a más de 3 u sobre el mar y sin agua (mar o lago cuentan como el nivel
  del mar).
- **Forma.** Túnel de radio 1,2–1,8 u (el viajero y una montura de
  tierra caben de pie), de 40–90 u de largo, con esferas cada 0,75 R
  (pared tallada, no lisa), rumbo horizontal con giros suaves, y bajada
  de a lo sumo 0,45 del paso (~24°) hasta una hondura de 3,5–9 u bajo el
  suelo natural. Al fondo, una sala de radio hasta 2,5 R (la caverna, §15.3; 1,7 R si no cabe más). A veces (0,45) una
  rama desde la mitad, de 0,4 del largo.
- **Límites.** Ninguna esfera baja de la roca dura (§3.1) medida en la
  columna más alta sobre ella (centro y 4 puntos a 0,7 R): en una ladera
  el fondo no se pasa. Ninguna baja a menos de 1,5 u sobre el mar. Pasada
  la boca, el techo queda a ≥ 1,5 R del suelo (no se abre). Si adelante
  hay costa o agua, da la vuelta.
- **Determinismo y coop.** Igual en todas las máquinas por (semilla,
  región) y el suelo natural de `DigBase`. **No se guardan ni se mandan**:
  cada máquina arma las de las regiones a menos de 200 u del viajero
  (`DigOps.setNatural`) y las aplica **antes** que las numeradas y las
  pendientes. `toJson` no las lleva.
- **Picar adentro.** Igual que afuera: la hondura se mide desde el suelo
  natural de esa columna, así que el piso de una cueva honda puede ya ser
  la roca dura («Roca dura: no se puede cavar más hondo»).
- **Hierba y escenografía.** Solo las esferas de la boca (las que llegan a
  menos de 0,9 u del suelo natural) quitan hierba, matas y piedras chicas
  y van al shader de la hierba. Las enterradas no tocan la superficie.
- **Dibujo.** Las esferas de la boca se mallan como un hoyo (a 90 u); las
  enterradas, a menos de 40 u, sin el margen de vecinos de §5 (las cuevas
  no cambian), y se sueltan a 55 u.
- **Oscuridad.** Bajo techo de roca (la cámara a más de 0,3 u bajo el
  suelo natural y con roca encima: no en un pozo abierto) el sol y la
  luna se apagan y el cielo rellena un 12 %: entre 0,3 y 2,8 u de
  hondura pasa suave de la luz de afuera a casi negro
  (`DigOps.roofCover`, cada 0,25 s, suavizado en `WorldGame`). La luz es
  la antorcha (`recursos.md` §9.2) y la boca de la cueva se ve clara
  desde adentro. Las plantas que brillan (`scenery_v2.md` §21) pueden ir
  en las salas después.
- **Pruebas** (`pruebas/Features/Digging/CuevasTest.cs`): determinismo;
  ninguna esfera bajo la roca dura ni el mar; boca abierta y túnel
  continuo; aire en el túnel, piso de roca y picable salvo en la roca
  dura; regiones cercanas en < 50 ms; el guardado sin cuevas, las cuevas
  antes que las numeradas, la hierba solo con las bocas; oscuro bajo
  techo y no en un pozo abierto.

## 14. Menas (2026-12-10)

El dueño: «vetas de metal (cobre, hierro) y cristal en la capa de
piedra, visibles en las paredes de los pozos y cuevas, que den su
material; más ricas hondo y en cuevas; deterministas por semilla».

- **Materiales nuevos** (al final de `DigMaterial`, códigos 8–10):
  `copper`, `iron`, `crystal`. Nunca son la capa natural de un bioma:
  donde el perfil (§3) da **piedra natural** (no la sumada), `DigOres`
  decide si ese punto es mena. Lo usan la malla (color de cada vértice)
  y el pico (lo que sale), así lo que se ve es lo que se saca.

| Mena | Desde (u bajo el suelo) | Forma | Parte de la piedra (a 2 u → 11 u) | Golpes | Da | Color lineal |
|---|---|---|---|---|---|---|
| Cobre | 0,9 | vetas anchas, en la mitad de las zonas | ~5 % → ~9 % | 4 | `mena_cobre` | (0,62, 0,30, 0,12) |
| Hierro | 4 | vetas finas, solo en algunas zonas | 0 → ~10 % | 5 | `mena_hierro` | (0,40, 0,14, 0,08) |
| Cristal | 2 | racimos sueltos | ~2 % → ~5 % | 3 | `cristal` | (0,55, 0,80, 0,95) |

- **Cómo.** Ruido de valores 3D con hash entero (igual en todas las
  máquinas) sobre la posición del mundo y la semilla del planeta. Las
  vetas son la franja cerca de la mitad de un ruido de ~3 u de período,
  abiertas por otro ruido de ~25 u (zonas con y sin). La riqueza sube con
  la hondura (0 a 0,9 u, 1 en la roca dura) y **+0,5 en los trozos con
  cueva** (§13): las paredes de una cueva tienen más vetas.
- **Lo que da.** Cada esfera rota da 1 de su mena (el pedernal sigue
  siendo solo de la piedra lisa). Los objetos `mena_cobre` y
  `mena_hierro` los declara `estaciones.md` §2 (se funden en el horno);
  `cristal` es el de la obra. Las menas suenan y se aran como piedra
  (`DigRules.isRock`).
- **Coop y guardado.** Nada nuevo: las menas salen de la semilla y del
  punto; las operaciones siguen igual.
- **Pruebas** (`pruebas/Features/Digging/MenasTest.cs`): códigos fijos;
  golpes, lo que da y color distinto de la piedra; determinismo por
  semilla; ninguna arriba de 0,9 u, hierro y cristal solo hondo, más
  ricas hondo, el cristal más raro que el metal; más junto a una cueva;
  solo la piedra natural; vetas en la pared de un pozo de 10 u.

## 15. Minería simple y cavernas (2026-12-11)

Estado: **Aprobado por pedido del dueño (2026-12-11)**. El dueño: «¿Puedo
minar? Aquí abajo. Pum. Estoy minando. Y ya está». Nada de minas por
niveles ni mineros contratados, y «no tener que andar minando 20 horas».

### 15.1 Cómo se mina

- **Donde sea.** El pico pica en cualquier lado, también **hacia abajo**,
  bajo los pies (§7). No hay entradas de mina, niveles, permisos ni
  oficios: bajas, ves el color de la mena en la pared y la picas.
- **No reaparecen.** Lo picado es una operación guardada (§4): una mena
  sacada no vuelve. Para más, te mueves a otro lado.

### 15.2 Cuántas hay: bolsas por trozo

Además de las vetas de §14, la piedra tiene **bolsas de mena**: manchas
redondas que salen de la semilla y se ven de golpe al abrir la pared.

- **La rejilla.** El mundo se parte en celdas de **6 u** de lado (en x, y,
  z del mundo). Cada celda tiene **3 bolsas**, cada una con su centro al
  azar en la celda y radio **0,45–0,9 u**. Todo sale de un hash de la
  semilla y la celda: igual en todas las máquinas, sin guardar nada.
- **Qué mena es.** Según la hondura de su centro bajo el suelo natural:

| Hondura del centro | Cobre | Hierro | Cristal | Nada |
|---|---|---|---|---|
| < 0,9 u | — | — | — | 100 % |
| 0,9–2 u | 70 % | — | — | 30 % |
| 2–4 u | 45 % | 30 % | 15 % | 10 % |
| ≥ 4 u | 35 % | 40 % | 20 % | 5 % |

- **Lo que da un trozo.** Un **trozo** es una parcela de **16 × 16 u** de
  suelo. Entre 0,9 y 6 u de hondura caben ~6 celdas: **~15 bolsas con
  mena** (medido en 40 parcelas: ~8 de cobre, ~5 de hierro, ~2 de
  cristal), y en ninguna menos de **8**. Una bolsa da **2–6 menas** (cada
  esfera rota da 1, §14). Con las vetas, un pozo de **2 u de ancho y 4 u
  de hondo** en cualquier lado da con mena en **2 de cada 3** lugares:
  para un lingote de cobre y uno de hierro alcanzan unos minutos.
- Solo en la **piedra natural** (no en la tierra de arriba, ni en lo
  sumado), como las vetas. Las vetas siguen igual.
- **Pruebas** (`pruebas/Features/Digging/BolsasTest.cs`): igual por
  semilla; ninguna arriba de 0,9 u; hierro y cristal solo desde 2 u; en
  40 parcelas al azar, todas con ≥ 8 bolsas de mena entre 0,9 y 6 u y un
  promedio de 12–18; un pozo de 2 u de ancho y 4 u de hondo da con mena
  en ≥ 65 % de 60 lugares al azar. `MenasTest.cs` sigue igual, salvo
  que el hierro y el cristal de las bolsas empiezan más arriba.

### 15.3 Cavernas: agua, cascada y flores

La sala del fondo de cada cueva (§13) es una **caverna**:

- **Amplia y aplanada** (2026-12-12; el orquestador, por el dueño:
  «más anchas que altas, sin bajar la roca dura ni gastar más
  memoria»). La sala es un **elipsoide aplanado**: hasta **6 u de
  ancho** (radio, `hallWant`) con un medio alto de 0,68 × el ancho
  entre 2,4 y **4 u** (`DigCaves.riseFor`; nunca más alto que ancho). Se
  prueba de 6 u hacia abajo de a 0,25 u (`hallStep`) y queda la primera
  que cabe: el techo a 0,6 × el radio del túnel bajo el suelo de encima
  y el fondo sobre la roca dura (12 u) y el mar, medidos en el centro y
  en 16 puntos alrededor (a 0,7 y 1 × el ancho, donde el elipsoide sube
  y baja √(1 − f²) × el medio alto). Si no cabe ni la de 1,7 × el
  túnel, queda la sala chica de antes (o ninguna). Es una op de pico
  más (`DigOp.carve(…, rise:)`): la proporción va en `plane` (0 =
  esfera, lo del jugador); la pared es la de un elipsoide
  (`DigOp.carveDistance`, exacta en la pared) y nada se guarda ni se
  manda distinto. Antes, una esfera de 2,5 × el túnel (3–4,5 u): una de
  5 u solo cabía bajo suelo casi llano. En las lomas de prueba hay
  salas de 5 u o más; la de la foto mide 5,25 × 3,57 u.
- **Irregular** (2026-12-12, una esfera sola se leía perfecta;
  `DigCaves.hallShape`): **4–6 lóbulos** que abren la pared hacia afuera
  (con R el ancho y H el medio alto: esferas de 0,4 H, hasta 1,9 u, a
  0,8 R del eje y de −0,05 a +0,25 H de alto: no tocan el piso de las
  flores), **2–3 cúpulas** que hacen el techo desigual (0,32 H hasta 1,9
  u, a 0,7–0,8 H de alto) y **1–2
  columnas** de roca (sumas de piedra de 0,9 u apiladas cada 0,6 u del
  piso al techo, a 0,8 R del eje: gruesas donde tocan la roca y finas al
  medio). Nada de eso tapa la cascada ni la grieta del techo, y las
  columnas no van delante de la entrada; las flores las esquivan. La
  pared de la cueva va **sin las bandas de estratos** de la piedra de
  afuera (`Stone(…, layers)` en `terrain.gdshader`): se leían como anillos
  concéntricos. Lo sumado de las columnas va con el mismo alfa 0,55.
- **Poza.** En el **70 %** de las salas, agua quieta en el fondo: un
  disco a **0,1 × el medio alto** sobre el piso de la sala (0,4 u de
  hondo al medio en una de 6 × 4 u), del ancho de la sala a esa altura
  (~0,44 × el ancho; el borde se funde con la roca). Con 0,22 llenaba
  dos tercios del piso y desde la orilla de la sala no se la veía
  entera. Agua clara y casi incolora como la del
  resto del juego. (Desde 2026-12-29 es la misma de los lagos,
  `water.md` §20; lo que sigue describe la anterior, con luz propia, sin
  iluminación: la de `liquid.gdshader` es lit y en la cueva sin sol se veía
  como un disco azul marino): turquesa suave al medio y clara en la
  orilla, transparente de frente y reflejo de la luz violeta de canto,
  ondas finas, cáusticas que tiemblan, destellos chicos, anillos que
  salen del pie de la cascada y su espuma.)
- **Cascada.** Toda sala con poza tiene una cascada que **cae a plomo
  desde una grieta del techo** (nace 0,3 u adentro de la roca) hasta la
  poza, a 0,36 × el ancho del eje (adentro de la poza, cerca de su
  orilla), **del
  lado de enfrente de la entrada del túnel** (±0,6 rad al azar;
  `CavernDecor.entranceOf`): al entrar se la ve de frente, con la sala
  por medio (antes caía donde tocara, a veces junto a la entrada): **~1,8 ×
  el medio alto de caída** (4,3–7,2 u, nunca menos de 2 u), **0,9–1,4 u** de ancho
  (`waterfall.gdshader`, el de las cascadas de los puntos de interés, a 0,7
  de luz; bajo techo de roca su luz es la de la cueva: azul tenue).
  **Tiene forma:** sale angosta de la grieta (0,5 × el ancho) y se abre
  al caer hasta 1,8 × abajo; dos láminas curvas de 5 columnas (la de
  atrás, 0,7 × más angosta y 0,14 u detrás, con las bandas corridas, le
  da cuerpo); cada borde se corre al azar hasta ±0,24 × el ancho por fila
  (suavizado); abajo la lámina se adelanta (el agua se abre). Al pie, 3
  tarjetas cruzadas de niebla del ancho de abajo y **7 salpicaduras**
  (puffs de 0,18–0,34 × el ancho en un anillo de 0,55–1 × el ancho, a
  distintas alturas); en la poza, espuma de 1,3 u alrededor del pie,
  rota en manchas que titilan, y los anillos.
- **Flores de cueva.** Una cuarta planta que brilla siempre
  (`GlowSpecies.caveFlower`, «Flor de cueva»), violeta: **6–10** en el
  piso de cada sala, alrededor de la poza (entre 1,1 × su radio y 0,84
  R), más **1 de cada 5** esferas del túnel. Se recogen como las otras
  (1 brote de luz). **La flor misma brilla** (pétalos anchos, 1,6 × el
  brillo de las otras plantas de luz) y su halo es apenas un resplandor:
  0,3 × el tamaño del de las otras y 0,6 × su opacidad; el charco de luz
  en el piso, 0,6 × (`GlowSpecies.halo` y `bright`). Con los hongos
  de cueva (`scenery_v2.md` §21.4), la sala se ve aunque no lleves
  antorcha.
- **La poza** es oscura y clara a la vez: turquesa hondo (0,04; 0,15;
  0,21) a (0,14; 0,32; 0,38) en la orilla, poco brillo propio y espuma
  de 1 u; antes se veía como una cúpula blanquecina.
- **Luz.** Cada sala con flores a menos de 25 u suma una luz puntual
  azul violácea (0,68; 0,62; 1) de intensidad 3,4 y alcance 2,2 R (al
  menos 5 u), 0,45 R sobre la poza (sin poza, 0,35 R bajo el centro).
  Bajo techo de roca el relleno del cielo queda en 26 % (antes 12 %) y
  la exposición sube 35 %: los ojos acostumbrados (solo con techo de
  roca: la foto compara la superficie de día y de noche antes y después
  de bajar y la exposición y el cielo quedan iguales). Con la luz de
  antes las paredes salían casi negras (pide su
  lugar entre las 4 luces locales, `camp.lightHooks`).
- **Lo picado manda.** Si el jugador picó dentro de la sala, la poza y
  la cascada se van (se encogen en 0,6 s) y no vuelven mientras la sala
  siga cargada; las flores en un hueco no salen.
- **Menas en la pared.** Dentro de las cuevas la mena asoma en **puntos
  aislados y escasos**: un punto posible por celda de 1 u (en 7 de cada
  10), en un lugar al azar del medio de la celda (0,35–0,65 de cada
  lado: dos puntos quedan a 0,7 u o más); se pinta la mena a menos de
  0,24 u de él (3–12 vértices; antes 0,14 u en celdas de 0,9 u, que de
  lejos no se leían, `cuevas_v2.md` §9) y el resto es piedra lisa
  (`DigOres.wallSpeck`). Antes se pintaba 1 de cada 3–10 vértices de la
  bolsa y el resto llevaba un dejo de su color: se leían franjas largas a
  lo largo de la veta y manchas celestes de cristal. **La piedra de la
  pared es piedra tallada**: sus vértices van con alfa 0,55 y
  `terrain.gdshader` la pinta como las rocas de la escenografía (alfa 0,6),
  con caras planas del todo, sin relieve ni grietas pintadas (con la luz
  de frente salían como gusanos oscuros) y cada faceta más clara u oscura
  según mira hacia el ojo (× 0,45–1,3, como una linterna): sin sol que
  marque las caras, con el color por vértice se veía lisa. **Además varía de
  tono** por celda de 0,3 u (× 0,75–1,25, apenas más tibia o más fría,
  `DigOres.wallShade`): se lee como roca y no como un gris liso. Antes una bolsa (§15.2) cortada por
  la pared era un parche plano de hasta 1,8 u, naranja, rojo o celeste.
  Solo cambia el color de la malla: al picar sale la misma mena.
- **Determinismo y coop.** Todo sale de la cueva (semilla y región): nada
  se guarda ni se manda.
- **El tirón de 1,8 s al cavar** (foto v19, 2026-12-11): la foto ahora
  mide cada parte del cuadro (cuevas, cavernas, techo, trozos, hoyos,
  pasto, resto y guardado) y anota los cuadros de más de 50 ms al cavar
  con el desglose (`ojo Cuadro de X ms al cavar …`). Con la misma
  semilla, la misma cueva y los mismos 261 golpes, v20 y v21 dieron
  peor cuadro de 26 y 28 ms. En v19 también hubo uno de 206 ms con el
  jugador quieto en la superficie, sin cavar: fue la máquina (otro
  proceso), no el picar. La medición queda puesta para atraparlo si
  vuelve.
- **La foto** (`--foto-cueva`): busca primero una sala de 5 u o más
  con poza (18 viajes) y mira desde el borde de la sala (o la boca del
  túnel): ~1000 puntos probados, con aire alrededor, vista a la poza y
  a la cascada, la cascada de frente (±50°) y a un costado del cuadro
  (6–36°), mirando 12–36° hacia abajo con la orilla cercana de la poza
  al pie del cuadro; anota cuántos descarta y por qué. En una sala de
  3,6 u de alto, con 50° de alto de cámara, arriba entra la pared de
  enfrente y no el techo. Aprobada así con `cueva_v26` (2026-12-12).
- **La orilla de la poza** (2026-12-12, tras v0.5.1: «se ve como un
  disco recortado»): el disco llega a 1,1 × donde el agua toca la roca
  (`CavernDecor.poolReach`) y `lake.gdshader` lo adelgaza hasta nada
  en una franja de 0,3 del radio que termina en 0,77–0,91 del radio,
  según una orilla torcida (tres senos de 3, 5 y 11 vueltas con fase por
  sala): el corte con la piedra queda casi transparente y lo poco hondo,
  más claro. Antes se fundía en el último 10 % y se leía el círculo.
- **El tirón al llegar a un lugar nuevo** (80–130 ms tras v0.5.1). La
  foto mide ahora también al entrar a la caverna, quieto en la
  superficie y en un recorrido de 40 s a 12 u/s: cada cuadro de más de
  33 ms con las partes de picar, las cuevas puestas, las plantas de
  cueva, los trozos mostrados y las del cuadro del juego
  (`WorldGame.lastLaps`: tick, render, compilaciones de pipeline), y por
  tramo el peor build y raster de Flutter, la criatura más cara de
  armar, el repoblado más caro y el cuadro de combate más caro. **Las
  cuevas no lo causan:** ponerlas tarda ≤ 1 ms, sus plantas ≤ 0,7 ms y
  los trozos mostrados < 1 ms. Lo causaban las criaturas: al llegar se
  armaban todas en un cuadro (ahora en cola, ≥ 1 por cuadro con 3 ms
  de presupuesto, `CreatureController._drainSpawns`) y el repoblado de
  cada 2 s preguntaba el hábitat de todas las ranuras cercanas (15–31
  ms; ahora con caché por dirección en `FlightCreatureWorld`).
- **El tirón tras un salto de cámara** (44–110 ms, 2026-12-12). Con
  un perfil en modo profile (timeline del VM y muestras de CPU) se
  repartió en tres causas:
  1. **El shader de la poza y la cascada** se compilaba al ver la
     primera caverna (~55 ms en un cuadro, dentro del pase de escena):
     solo salen bajo tierra y no estaban en el precalentado de la
     pantalla de carga. Ahora `CavernView.warmInto` pone un triángulo
     sin área de cada material en `WorldGame.warmUpExtras`.
  2. **Los impostores**: flutter_scene rehace las matrices de *todas*
     las instancias de una malla instanciada cuando cambia una, y los
     árboles lejanos eran una sola malla de ~55 000. Tras un salto
     cambiaba en ~60 cuadros seguidos (10–15 ms cada uno, fuera de los
     pases con nombre). Ahora van en 8 mallas por parche y los cambios
     llegan a una sola malla por cuadro (`scenery_v2.md` §23).
  3. **El repoblado de criaturas** (12–15 ms tras un salto): ya no mira
     el hábitat de las ranuras lejanas y no se arma ninguna criatura en
     su mismo cuadro (`criaturas.md` §10).

  Release, la misma prueba, peor cuadro (ms) antes (24f6980, 2
  corridas) → después: entrar a la caverna 82 / 111 → 36 / 42; quieto
  tras el salto 60 / 56 → 33 / 38; recorrido 22 / 22 → 21 / 23. Lo que
  queda pasa de 33 ms por un solo vsync perdido (build ≤ 28 ms quieto):
  el paso del escenario (hasta 8 ms al llenar), armar una criatura
  (4–9 ms, al menos una por cuadro) y alguna recolección de basura
  vieja (3–11 ms).
- **Rendimiento.** Se arma a menos de 60 u (una sala por medio
  segundo) y se suelta a 75 u: 2 draws por sala con poza (la poza y la
  cascada con su niebla), con 1–2 salas a la vez cerca. Las flores van
  en el mismo instanciado que las otras plantas de luz.
- **Código.** `digging/domain/CavernDecor.cs` (poza, cascada y
  flores de una sala), `digging/data/CavernMeshes.cs` (las mallas),
  `digging/presentation/CavernView.cs` (dibujo, fundido y luz),
  `assets/materials/lake.gdshader` (el agua, `CaveWater`), `resources/data/
  CaveGlow.cs` (las flores como plantas de luz) y `DigCaves._hallFit`
  (el tamaño de la sala).
- **Pruebas** (`pruebas/Features/Digging/CavernasTest.cs`): igual por
  sala; 60–80 % con poza; 6–10 flores, todas en el piso y adentro; la
  cascada nace en la roca del techo, baja a plomo por el aire de la sala
  (a lo sumo 1 punto más en la roca), cae más de máx(2 u, 1,4 R), mide
  0,9–1,4 u y termina adentro de la poza; 13–27 % de las esferas del
  túnel con flor; ids únicos; picar la sala la seca; la flor de cueva con
  halo < 0,5 y brillo > 1. En `CuevasTest.cs`: al menos 6 de cada 10
  cuevas con sala, más del 60 % de 3 u o más, alguna de 5 u o más,
  ninguna más de 6 u de ancho ni de 4 u de medio alto ni más alta que
  ancha, y el
  techo de las amplias a 0,6 × el radio del túnel bajo el suelo. La
  cascada: abajo más del doble de ancha que arriba, borde que no crece
  parejo, 3 nieblas y 7 salpicaduras; la mena de la pared, ~1 % del
  volumen y, en una pared plana con vértices cada 0,15 u, manchitas de 5
  vértices o menos y 0,08–0,5 por u²; el tono de la piedra, igual en todas las PCs y
  entre 0,75 y 1,25; la cascada cae enfrente de la entrada del túnel; la
  caverna no es una esfera (3 o más lóbulos y cúpulas, alguna cúpula
  sobre 1,02 × el medio alto, columnas en más de 100 de 120 salas que no cortan la
  cascada, su grieta ni las flores; las salas de las pruebas son
  elipsoides como los del juego, y las flores quedan pegadas a su pared
  y derechas sobre ella); el elipsoide tiene la pared exacta a 6 u de
  lado y 4 u arriba y abajo, va y vuelve igual por `toList`, y el golpe
  del jugador sigue siendo esfera. En `CavernaMallaTest.cs`, una caverna real
  (semilla 42) mallada como en el juego: desde 3 puntos de la sala, 112
  rayos cada uno, ninguno pasa por un hueco ni choca con una cara antes
  que la piedra de la densidad (sin el arreglo de §5 fallaban 4), y el
  ancho local de columna, 0,1–0,2 u en toda la cara.
- **Foto:** `--foto-cueva <carpeta>` primero saca la superficie de día
  (11 h) y de noche (23 h) desde el lugar de partida; va a la sala más
  cercana con poza (si no hay, viaja de a 150 u) y pone la cámara **en el
  túnel de entrada**: de sus esferas (hasta 40 antes de la sala; a 0,45,
  0,25 o 0,05 del radio sobre su centro, con 0,25 u libres alrededor),
  la que ve la cascada sin piedra por medio y queda más cerca de 7,5 u de
  ella. Con 50° de alto la sala de ~8 u no entra entera desde adentro:
  de cerca la cascada llenaba el cuadro (cueva_v7, a menos de 2 u; v14,
  a 5,7 u, la caída entera de alto); de 9 u el túnel la enmarca
  chiquita; como el túnel baja, desde ahí no entran a la vez el techo y
  la poza, y se prefiere la poza. Mira a 0,45 de la caída desde la poza,
  girado 16° para que la cascada quede en un tercio del cuadro, y anota
  cuánto del ancho ocupa (meta ≤ 26 %). Sin esfera que sirva, en la boca
  del túnel lo más atrás y alto que quepa (2–0,6 u sobre el piso); sin
  entrada, del otro lado de la cascada. Con `--calidad alta` fija (si la
  calidad automática baja la resolución, la foto engaña). Anota en el
  log cómo quedó la cámara, qué hay en el primer metro delante (y si algo
  tapa la vista hasta la cascada) y cuántos trozos de la sala ya tienen
  malla al sacar `caverna` (12 s después de llegar). Vuelve arriba,
  repite las de la superficie (`superficie_dia_despues`,
  `superficie_noche_despues`) y compara la exposición y el cielo con las
  de antes. Después de cada foto de día la vista queda quieta 1,2 s antes de
  pasar a las 23 h: la captura de afuera llega ~0,2 s tarde, y si la hora
  cambiaba en el mismo cuadro la foto de día salía con el cielo de noche
  (el cielo cambia de golpe; la luz del suelo, suavizada, seguía de día). Después, en la superficie, cava un pozo de 2 u de ancho hasta
  asomar una mena, 3 golpes por cuadro, y lo mira desde arriba
  (`picar_abajo`). Mide los cuadros con reloj real al entrar (12 s),
  quieto (3 s) y al cavar: media, peor y cuántos pasan 17,2 ms. Escribe lo
  medido en `foto_cueva.txt`.

## 16. Red de cuevas (2026-12-13)

El dueño (punto 8 de su lista): «una red de cuevas debajo del terreno:
túneles que serpentean, cámaras grandes, bifurcaciones, entradas
naturales en laderas y algún pozo vertical. Nada de cuevas sueltas
aisladas». Sigue siendo lo de §13: operaciones [DigOpKind.carve] que
salen de la semilla (`DigCaves.caveOf`, `DigCaves.cs`), armadas en un
isolate (`buildDigCaves`) para las regiones a menos de `caveRange` u, sin
guardar ni mandar. Cambia la forma.

### 16.1 La red de una región

En cada región (48 × 48 por cara), con probabilidad `networkChance` 0,9:

- **Centro.** La caverna principal va bajo el punto más alto de 8 cerca
  del medio de la región (suelo > mar + 9 u). Las cavernas se ajustan al
  lugar (`fitHall`): se prueba el ancho buscado y se achica hasta que el
  techo quede bajo roca y el piso sobre la roca dura; si no cabe ni la
  más chica, la sala vieja (1,7 R).
- **Bocas.** 1 o 2 (0,55 de dos): la ladera más empinada de 10 puntos a
  45–115 u del centro, con el suelo a mar + 1,35 R o más. De la boca sale
  un **gusano guiado** hasta la puerta de la caverna. Si no llega (la
  tierra baja del todo al mar), se borra entero: nada de cuevas sueltas.
- **Túneles laterales.** 2–3, de 45–90 u, a cavernas menores (3,5–5,5 u
  de ancho buscado). Salen desde adentro de la caverna principal (a 0,35
  del ancho de la puerta), así quedan unidos.
- **Bifurcaciones.** 0,65 de cada lateral abre un ramal desde su mitad:
  0,4 cierra un anillo hasta la caverna siguiente, el resto es un callejón
  (a veces con una salita de 3 u). Cada bifurcación queda anotada
  (`junctions`: dónde, rumbo del principal, rumbo del ramal).
- **Enlaces con las vecinas.** Con 0,4 por borde (simétrico, mismo
  punto de los dos lados, `linkPoint`; solo dentro de la misma cara) un
  túnel de radio 1,5 llega a un punto del borde a 5 u bajo el suelo: dos
  regiones vecinas que lo sacan se juntan ahí.
- **Pozo vertical.** 0,7 (y siempre, si ninguna boca llegó): desde una
  caverna sube un tiro de radio 1,0–1,3 u hasta asomar al aire. Por ahí
  entra **un rayo de sol** (§16.3).
- Sin bocas ni pozo, no hay red.

### 16.2 El gusano guiado

Pasos de 0,75 R. El rumbo gira hacia la meta (0,15 del ángulo) más un
vagar suave (ruido que se acumula, 0,8 de memoria), y el vagar se calma
al llegar (a menos de 25 u). El radio respira (0,85–1,0 R). La hondura va
hacia la de la meta, como mucho 0,45 del paso por paso. Nunca bajo la
piso de las redes (12 u bajo el suelo natural, `DigCaves.networkFloor`; la
roca dura de antes: con las cuevas v2 solo la bajada pasa de ahí,
`cuevas_v2.md` §4), ni bajo el mar + `seaGap`, ni con
el techo a menos de 1,5 R del suelo (salvo los primeros pasos de una
boca). Si salta más de 1,2 pasos se rellena el hueco. A 5 u de la meta va
derecho. Abandona tras `largo/paso × 2,5 + 30` pasos. En tierra baja
(suelo < mar + seaGap + 2,5 R) se corta: la red no se mete bajo el mar.

### 16.3 Lo que se ve

- **Hongos que alumbran en las cavernas.** `CaveGlow` pone en cada
  caverna 3–5 grupos de 3 hongos a 0,3–0,75 del ancho, fuera de la poza y
  de lo picado. `GlowLights` los vuelve luces reales (4, 8 o 12 según la
  calidad, con fundido, §15.3).
- **Charcos.** Las pozas de §15.3, en cada caverna aplanada.
- **Rayo de sol por el pozo** (`CavernView`): un cilindro cálido sin
  tapas (`beam.gdshader`, alfa 0,07: más se ve como una columna de niebla)
  del pie del pozo hasta arriba, y una luz cálida de 3,2 (alcance 6 u) en
  el pie, por la luz del día. Se arma a menos de 60 u y se suelta más
  lejos con fundido del ancho (nada aparece de golpe).
- **Menas en las paredes:** como §15.3 (puntos aislados); no reaparecen
  (son operaciones como cualquier otra).

### 16.4 Rendimiento

Una red son ~700 esferas (hasta ~1700). Para que el hilo del juego no
lo note:

- **El índice por trozo se arma en el isolate** (`DigOps.indexByChunk`,
  `DigCave.byChunk`) y `setNatural(…, parts:)` lo usa tal cual: poner las
  cuevas bajó de ~16 ms a ~1 ms.
- **`CaveGlow.plants` es incremental:** guarda las plantas por esfera
  (`_memo`) y solo calcula las nuevas, con una grilla de 4 u para los
  huecos (antes era N², 42 ms).
- **Trozos:** `DigOps.chunks` arma el conjunto entero, así que se pide una
  vez por pasada; y de los trozos pendientes se toman los 2 más cercanos
  sin ordenar todos (el centro de cada trozo se guarda). Esto sacaba
  50–80 ms por cuadro tras cada salto de cámara.
- Medido en release (calidad alta, fotos con saltos de cámara cada 7 s):
  59,4 FPS de media, peor build 50–57 ms en 4–7 de ~3000 cuadros (justo
  al saltar). Caminando no hay saltos.

### 16.5 Pruebas

`pruebas/Features/Digging/CuevasTest.cs`: hay redes en ~0,9 de las
regiones; cada red está **conectada** (unión de esferas que se tocan);
bocas y pozos **llegan a la superficie**; hay cavernas anchas,
bifurcaciones, pozos y túneles largos; dos vecinas se juntan en el mismo
punto del borde; es **determinista** (misma semilla, mismas esferas); en
terreno real (semilla 42) ninguna red partida, nada bajo la roca dura ni
bajo el mar. `CavernasTest.cs`: cada caverna tiene grupos de hongos que
alumbran.

### 16.6 Fotos: `ALAS_FOTO_RED=1` con `--foto-cueva <carpeta>`

`_NetworkPhotoRun` (`CaveNetworkPhotoRun.cs`) busca la red cargada
más cercana con bocas, bifurcación y una caverna de 4 u o más (si no,
viaja 150 u, hasta 25 veces) y saca `entrada_ladera`, `tunel`,
`caverna_hongos`, `mena_pared`, `bifurcacion` y `pozo_rayo`. Cada vista
se elige con la línea de mira despejada (muestreando la densidad cada
0,1 u). Escribe `foto_red.txt` con la red, lo medido y los cuadros lentos
desglosados.
