# Spec: Picar y rearmar — pico de densidad al estilo Astroneer

Estado: **Aprobado por el orquestador por encargo del dueño, 2026-12-08**.
Reemplaza la v1 de cubitos (2026-12-07). Lo que quedaba abierto está en
§11 con la recomendación, que es lo que se implementa.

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
  donde miras (a tu alcance) y **resta una esfera** de ~0,35 u: queda un
  **cráter redondeado, chico y facetado**, del mismo color del suelo de
  alrededor (y de lo que hay debajo a medida que se ahonda: tierra,
  piedra, arena…). Nunca una cuadrícula ni cubitos.
- Cada golpe: lascas del color del material hacia ti, sacudida de la
  cámara y el sonido de la tala. La piedra aguanta 3 golpes (las lascas y
  el sonido avisan; el cráter sale al tercero).
- **Mantener el clic** sigue picando cada ~0,35 s: así se hacen zanjas y
  túneles.
- **Mayús + clic** con el pico **aplana**: lleva el suelo de donde miras
  al plano de tus pies (sirve para preparar el suelo antes de construir).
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

## 2. La densidad

- El suelo natural es la superficie de alturas del planeta tal como se
  dibuja (§5): `base(dirección)` = el radio del terreno en esa dirección,
  interpolado en los triángulos del parche fino (así lo picado calza con
  lo que se ve). La densidad natural en un punto `p` es
  `base(p̂) − |p|`: positiva adentro (sólido), negativa afuera (aire).
- Cada operación cambia la densidad, **en orden**:
  - **Cavar** (pico): `f ← f − h·w(p)`;
  - **Sumar** (material en la mano): `f ← f + h·w(p)`;
  - **Aplanar** (Mayús): `f ← f + w(p)·((plano − |p|) − f)`;

  con `w(p) = (1 − (|p − c| / R)²)²` dentro de la esfera de centro `c` y
  radio `R` (0 afuera): suave, sin bordes. Pico: `R = 0,35`, `h = 0,35`
  (un cráter de ~0,7 u de ancho y ~0,35 de hondo). Aplanar: `R = 0,6`
  con meseta: `w = s²(3 − 2s)`, `s = clamp(2(1 − |p − c|/R), 0, 1)`
  (1 en la mitad de adentro: deja el plano exacto donde miras y se
  funde hacia afuera).
- **Cavar y sumar la misma esfera se anulan** (es una suma): rearmar un
  hoyo con lo que salió de él deja el suelo como estaba.
- Hondura máxima: **2,1 u** bajo la superficie natural (el terreno
  hundido, §5, está a 2,4 u). Más abajo es «roca dura». Hasta 3 u por
  encima para los montículos.
- No se cava ni se suma donde hay agua (mar o lago: «Aquí hay agua»).

## 3. Materiales

| Material | Golpes | Da | Color |
|---|---|---|---|
| sod (tierra con pasto) | 1 | tierra | el del bioma |
| soil (tierra) | 1 | tierra | marrón |
| sand (arena) | 1 | arena | arena |
| stone (piedra) | 3 | piedra | gris |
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
| lomas | 1 con pasto, piedra |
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
- **Sumar con otro radio** (`addAt`, `radius` y `amount`): la granja pone
  una capa ancha y baja de tierra (R 0,6, hasta 0,12 u) sobre una celda
  de arena o nieve.

- **Color**: a menos de 0,1 u de la superficie natural, el color del
  terreno (el mismo que el parche: no se nota dónde empieza lo picado);
  más hondo, el del material. **Lo que cavó una operación** (paredes y
  techo de un hoyo, aunque estén cerca de la superficie) toma el color
  de lo de adentro (sin el pasto de la capa de arriba) según su peso: el
  borde del hoyo se funde y la pared nunca queda verde.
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
- Se dibujan con **el mismo material del terreno** (`terrain.fmat`):
  mismas facetas, luz, niebla y cel. Sin operaciones cerca, la
  superficie de un trozo es exactamente la del parche (la base es su
  misma interpolación), así que el borde no se nota.
- Bajo esos trozos el parche se **hunde** 2,4 u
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

## 6. Física

- `PlanetFlightWorld.voxelGround` da el suelo en las direcciones de los
  trozos re-mallados con alguna operación cerca: la superficie de la
  densidad modificada. Así el viajero, las criaturas, los troncos y los
  objetos sueltos caen al fondo del cráter y no flotan sobre un hueco.
- Túneles: cerca del viajero, el suelo es la primera superficie **por
  debajo de sus pies** (hasta 0,35 u más arriba, para subir escalones);
  lejos de él, la de más arriba. (`FlightWorld` solo pregunta por
  dirección; un techo no se choca todavía, §10.)
- El agua de celdas (`water.md` §12) ve cada celda de 0,15 u como sólida
  si la densidad en su centro es > 0 (`materialAt`).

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

## 8. Rendimiento (60 FPS en GTX 1060)

- Re-mallar un trozo: ~18 × 18 × 30 puntos de densidad en un isolate
  (~2–5 ms fuera del hilo principal); como mucho 2 trozos a la vez.
  Hilo principal: subir la malla (< 0,3 ms).
- Un trozo: ≤ ~3 000 triángulos (lo normal: ~600, la superficie).
- La física pregunta `voxelGround` solo cerca de una operación (prueba
  de distancia barata); si no, el suelo de siempre.
- Densidad por punto: solo las operaciones del trozo (índice por trozo).

## 9. API para otros sistemas

`DigController`:

- `raycast(desde, dirección, alcance)` → punto de la superficie;
- `digAt(punto, power:, toInventory:)` → el material si cavó;
- `addAt(punto, material)` → si sumó;
- `flattenAt(punto, plano)`;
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
  saltar no pega en el techo).
- Árboles, matas y piedras de la escenografía siguen donde están aunque
  se cave bajo ellos.
- Un trozo en el borde de una cara del cubo usa solo su cara (puede
  verse la costura si se cava justo ahí).
- Las cuevas de `terrain_voxels.md` §3 (densidad del planeta) todavía no
  se dibujan en el juego; cuando entren, la base de §2 pasa a ser esa
  densidad y las operaciones siguen igual.
- Sin derrumbes.

## 11. Preguntas abiertas (con la recomendación que se implementa)

1. ¿Cuánto se puede cavar? → 2,1 u bajo la superficie (el terreno
   hundido no se ve); más hondo cuando el planeta entero sea densidad.
2. ¿Pico mejor? → después; `power` ya está en la API (más golpes de
   piedra por tajo).
3. ¿Aplanar cuesta o da material? → v1: ni cuesta ni da (es una
   herramienta de preparar el suelo).
