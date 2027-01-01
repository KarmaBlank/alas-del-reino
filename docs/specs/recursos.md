# Spec: Recursos, inventario, crafteo, tala, fogata, antorcha, cama y noche (fase 3)

Estado: **Aprobado** (2026-12-05, «con las recomendaciones» de §14:
lecho sin base, matas de fibra, teclas nuevas, primera antorcha sin
resina, fogata sin leña, recursos que vuelven, objetos sueltos que no
desaparecen, guardado en archivos aparte, sin pausa con el inventario y
troncos que no hacen daño). Implementación en curso en `main`.

Paraguas: `loop_criaturas.md` §9.1–9.4, §9.6, §10, §14.1, §15, §17,
§19 (fase 3) y §21. Este spec baja esas secciones a números, datos,
controles y presupuesto. Si algo choca, manda este spec para la fase 3 y
se corrige el paraguas en el mismo cambio.

Código nuevo en tres features:

| Feature | Qué tiene |
|---|---|
| `src/Features/Inventory/` | Objetos, inventario, barra, recetas, crafteo, su UI y el atlas de íconos |
| `src/Features/Resources/` | Nodos de recurso (árboles, arbustos, guijarros, palos, matas), tala, recolección, objetos sueltos, cambios del mundo |
| `src/Features/Camp/` | Fogata, antorcha, cama, dormir, noche, punto de reaparición, luces locales |

`WorldGame.cs` y `WorldPage.cs` solo los conectan (como hoy con la
vida y la carrera).

---

## 1. Qué hay en la fase 3 y qué no

**Entra**: recursos de la tierra (madera, palos, hojas, fibra, piedra,
pedernal, resina, bayas), inventario de 40 + barra de 8, menú de
crafteo a mano, hacha de piedra, cuerda, antorcha, fogata, lecho
(cama), tala estilo Valheim con tocón y rebrote, objetos sueltos,
dormir, punto de reaparición, noche jugable con luces locales y
guardado de todo. Todo pensado para la sala (§10).

**No entra** (queda nombrado para no cerrar puertas): mesa de trabajo,
pico, espada y arco (fase 6), cofres, construcción y bases (fase 9),
cocina (fase 8), peces, plumas de criatura, escamas, conchas y cristal
(fases 4, 5 y 8), criaturas nocturnas que atacan (fases 5–6). Los ids
de esos objetos se reservan en el catálogo para que los guardados no
cambien de forma.

## 2. Recursos y de dónde salen

Todos los nodos se reparten **deterministas por semilla** (misma regla
que `scenery.md` §2): el mismo mundo tiene los mismos árboles, guijarros
y matas en cualquier PC. Lo que los jugadores cambian se guarda como
**cambios sobre la semilla** (§10).

| Recurso (id) | Pila | De dónde (fase 3) | Cómo |
|---|---|---|---|
| Madera (`madera`) | 50 | Troncos de árboles talados (§5) y tocones rotos | Hacha |
| Palo (`palo`) | 50 | **Ramas sueltas** al pie de los árboles; **cualquier arbusto al sacudirlo** (§5.7); copa de un árbol talado; arbustos talados | Mano (E) / hacha |
| Hoja (`hoja`) | 50 | Copa de un árbol talado; arbustos talados | Hacha |
| Fibra (`fibra`) | 50 | **Matas de pasto alto** en prados, pastizales y bordes de bosque | Mano (mantener E 0,5 s) o un golpe de hacha |
| Piedra (`piedra`) | 50 | **Guijarros** sueltos junto a las rocas, en orillas y lechos de río | Mano (E) |
| Pedernal (`pedernal`) | 50 | 1 de cada 4 guijarros es de pedernal (se ve más oscuro y con brillo) | Mano (E) |
| Resina (`resina`) | 50 | Tocones de **pino** al romperlos (1–2); 1 de cada 5 pinos la suelta al caer | Hacha |
| Bayas (`baya`) | 50 | Arbustos con bayas visibles (se coordinan con la fase 1: son las mismas que comen las monturas) | Mano (E) sacude el arbusto |

Densidades (por celda de la rejilla de 24 × 24 de la escenografía, o
sea ~3,2 u de lado):

- **Ramas sueltas**: 1–3 al pie de cada árbol, a 0,3–1,2 u del tronco.
- **Guijarros**: 2–5 alrededor de cada roca; en orillas y lechos, 0,15
  por celda. Nunca bajo el agua.
- **Matas de pasto alto**: prado 0,25 por celda (agrupadas con el mismo
  ruido de bosquecillos, al revés: donde no hay árboles), pastizal
  0,35, bosque 0,05, nada en tundra y roca.
- **Nada sobre el hueco de una cueva** (2026-12-28, el dueño vio matas
  colgando del borde): matas, guijarros, ramas y plantas de luz preguntan
  por las bocas y barrancos (`SurfaceOpenings`, `cuevas_v3.md` §5.2) en su
  centro y 8 puntos a 0,4 u. Eran lo único del suelo que no preguntaba.

**Reaparecen** (chill: el mundo no se agota):

| Nodo | Vuelve a los | Cómo vuelve |
|---|---|---|
| Rama, guijarro, mata | 1 día de juego (24 min) | Crece con fundido de tamaño en 3 s, solo si ningún jugador está a menos de 8 u |
| Bayas y ramas de un arbusto sacudido | 1 día | Las bayas reaparecen en el arbusto con fundido; hasta entonces no suelta nada al sacudirlo |
| Arbusto talado | 1 día | Igual que un árbol (brote → arbusto) |
| Árbol talado con tocón | Brote a los **2 días**, árbol completo al **3.º** | §5.6 |
| Tocón roto | **Nunca** | El árbol ya no reaparece |

El momento del regreso **se calcula** desde la hora en que se tomó (la
guarda el cambio), así que no hay que sincronizar nada más.

### 2.1 Presencia y estilo de lo que se recoge (2026-12-07, pedido del dueño)

- **Más cantidad**: la probabilidad por celda (3,2 u) sube ~1,5× en
  matas de pasto alto (pradera 0,4, pasto seco 0,5, pantano 0,25…),
  guijarros y ramas (`SmallNodeField.cs`, `_odds`).
- **Se leen mejor**: la mata de pasto alto ahora tiene 16 briznas de
  hasta 0,34 u (antes 9 de 0,21), a la escala del viajero ×1,8
  (`primera_persona.md` §2); guijarros, pedernal y ramas se dibujan ×1,5.
- **Como el prado**: la mata usa el estilo y la paleta del pasto
  (`grass_tiles.gdshader`): briznas en punta, base oscura del tono del suelo
  y punta clara y dorada. Se **mece con el mismo viento y reloj** que el
  prado: `GrassWind` es la fórmula del shader en Dart, y `CampView`
  inclina cada mata cercana con una cizalla (base quieta, punta corrida).
  Solo a menos de 25 u y a 30 Hz, sin reservas por cuadro; lejos quedan
  quietas (no se nota). Costo: ~50–150 matas cerca, < 0,05 ms.

## 3. Interfaz con la escenografía (para no depender de las mallas)

La fase 2 está rehaciendo árboles, arbustos y piedras. La tala y la
recolección **no tocan sus mallas**: hablan con una interfaz de Dart
puro en `resources/domain/ResourceNodes.cs`:

```dart
/// Un objeto del mundo que se puede talar o recoger. Su id es estable:
/// sale de la semilla y de su lugar en la rejilla, igual en todas las PCs.
class ResourceNode {
  final NodeId id;          // (parche, capa, celda) de scenery_v2 §2
  final NodeKind kind;      // tree, bush, branch, pebble, flint, tallGrass
  final int species;        // pino, roble, abedul… (lo define la fase 2)
  final Vector3 base;       // donde toca el suelo
  final Vector3 up;
  final double height;      // alto total
  final double trunkRadius; // radio del tronco a la altura del golpe
  final double scale;
  final bool hasBerries;
}

abstract interface class ResourceNodeSource {
  /// Los nodos cuyo pie está a menos de [radius] de [p] (solo parches
  /// cargados; no construye nada nuevo).
  Iterable<ResourceNode> near(Vector3 p, double radius);
}

/// Lo que la escenografía necesita saber para dibujar: si un nodo no
/// está, si quedó el tocón o si está creciendo (0..1).
abstract interface class NodeStateView {
  NodePresence presenceOf(NodeId id, double worldTime);
  int get revision; // sube con cada cambio: el renderer rearma solo entonces
}
```

- **La fase 2 implementa `ResourceNodeSource`** con un adaptador en
  `scenery/data/` a partir de lo que ya reparte (mismo `_seedFor` y
  celda), y **lee `NodeStateView`** para no dibujar los árboles
  talados, dibujar el tocón o escalar el que crece. Hasta que la fase 2
  lo haga, hay un adaptador mínimo sobre la escenografía actual
  (`scenery_builder.dart`), para poder probar. **Cómo quedó**: la fase 2
  da `sceneryObjects` y `SceneryPresence`, y el adaptador es de esta
  fase (§15).
- `scenery_v2.md` (Borrador de la fase 2) ya da a cada objeto un id
  `(parche, capa, celda)`: ese es el `NodeId`. Sus árboles miden 5–12 u
  y sus arbustos incluyen la mata de bayas de la fase 1; la tala escala
  todo con `height` y `trunkRadius`, no con números fijos.
- Las ramas sueltas y las matas de pasto alto son de esta fase
  (`resources/data/`): mallas propias chiquitas, instanciadas, con la
  misma rejilla y su propio `NodeKind`. Los **guijarros** los da la
  fase 2 (su piedra más chica) si los reparte cerca de las rocas y
  orillas como pide §2; si no, los reparte esta fase con la misma regla.
- **Visual de la tala**: para el tronco que cae y la copa que se
  deshace se pide a la escenografía, si la tiene, una malla separada de
  tronco y copa (`TreeParts? partsOf(ResourceNode)`). Si no la da, se
  usa un tronco genérico (cilindro facetado de 7 lados con el color de
  la especie) y la copa se deshace solo en partículas. Así la tala
  funciona con cualquier árbol.

## 4. Objetos, inventario y barra

### 4.1 Catálogo de objetos

Datos en `inventory/domain/ItemCatalog.cs`: id (texto estable, nunca
cambia: el guardado lo usa), nombre, categoría, pila, ícono, y si va en
la mano o se coloca.

| Categoría | Objetos fase 3 | Pila |
|---|---|---|
| Material | madera, palo, hoja, fibra, piedra, pedernal, resina, cuerda | 50 |
| Comida | baya | 50 |
| Herramienta | hacha de piedra | 1 |
| Luz | antorcha | 1 |
| Colocable | fogata, lecho | 5 |

Ids reservados (sin fuente aún): `pluma`, `escama`, `concha`,
`cristal`, `pez_*`, `espada_*`, `arco`, `flecha`,
`huevo_*`. Un id desconocido al cargar se conserva tal cual (no se
borra), para que un guardado de una versión más nueva no pierda nada.

### 4.2 Inventario

- **40 casillas** (8 × 5). **La fila de arriba es la barra** (como en
  Valheim): no son casillas aparte. Mochilas (fase 6) suben a 64; las
  alforjas de la montura suman una sección propia debajo (fase 9).
- Sin peso. Materiales de a 50; herramientas y antorcha de a 1.
- **Las herramientas no se gastan**.
- **Al recoger**: (1) se suma a pilas que ya existen, primero en la
  barra; (2) si es herramienta o luz, a la primera casilla libre de la
  barra; (3) a la primera libre de la mochila; (4) si no cabe, queda en
  el suelo como **objeto suelto** (§6) y aparece un aviso «Mochila
  llena».
- Reglas en `inventory/domain/Inventory.cs` (Dart puro): sumar,
  quitar, mover, partir, juntar, ordenar, contar. Inmutable por
  operación (devuelve el cambio) para poder probarlo y guardarlo fácil.
- **Ordenar** (botón o R en el inventario): por categoría y luego por
  id, juntando pilas. No toca la barra.

### 4.3 Barra de herramientas (en juego)

- 8 casillas abajo al centro. **1–8** eligen; **rueda del mouse** pasa
  a la siguiente o la anterior (solo a pie; volando la rueda sigue
  siendo de la cámara; **Mayús + rueda** hace zoom siempre, `guia.md`
  §4); en el control **LB / RB** (§8.3).
- La casilla elegida se resalta; si es una herramienta, aparece en la
  mano del viajero (§5.2); si es comida, **clic** come (bayas: hoy no
  hacen nada al jugador; montado, se las da a la montura, fase 1);
  si es colocable, entra el **modo colocar** (§7.4).
- **Clic izquierdo** usa lo de la mano. Montado o volando, la barra se
  ve más tenue y solo sirve para la antorcha y la comida.
- Con la casilla elegida vacía, clic con la mano recoge lo que mira
  (igual que E).

## 5. Tala estilo Valheim y recolección

### 5.1 Apuntar y avisar: un solo objetivo de interacción

**Aprobado por pedido del dueño (2026-12-06)**, a la manera de Ecos del
Tiempo (`nearestPickable`: un solo objeto elegible y la E actúa solo
sobre él). Reemplaza al rayo de 1ª persona y al cono de 70° de 3ª.

- **Uno por cuadro.** Cada sistema ofrece sus candidatos (punto, radio,
  alcance y acción). Un selector único (`InteractPicker`,
  `src/Features/Interaction/Domain/`) elige **uno solo**, en 1ª y en 3ª
  persona por igual:
  - Desde la cámara, el candidato debe caer en un **cono angosto de 15°**
    (7,5° a cada lado del centro de la vista). Al ángulo se le descuenta
    lo que mide el objeto visto desde la cámara: algo grande se toma por
    el borde.
  - Su punto debe estar a **≤ 3,5 u del viajero** y delante de la
    cámara.
  - **Gana el más centrado en pantalla.** Si dos tocan el centro, gana
    el más cercano a la cámara.
  - Para que no parpadee, el objetivo de antes sigue mientras esté a
    menos de 1° del mejor.
- **Entran todos**: nodos y objetos sueltos de recursos (§2, §6), lo
  colocado (fogata, lecho, trampas), muebles con uso (cofre, maceta,
  establo; `bases.md`), aldeanos y legendarios (`aldeas.md`), la
  compañera montable (`criaturas.md` §7.3) y el ave (`mount.md`).
- **Contorno**: el objetivo lleva un **brillo de borde suave**: un aro
  fino de luz cálida (alfa 0,42 como máximo), siempre de cara a la
  cámara, que rodea su silueta. Va **detrás** del objeto (a 0,9 × su
  radio, agrandado por la perspectiva): el objeto lo tapa donde se
  cruzan y solo se ve el borde, sin cubrir el cuerpo (antes, sobre el
  ave, era un aro blanco grueso que tapaba medio cuerpo). Entra
  con fundido (0,2 s) y sale con fundido (0,15 s). Al cambiar de
  objetivo, el viejo se apaga mientras el nuevo se enciende: nunca de
  golpe. Va en la capa sin reflejo.
  - Presupuesto: **2 draws como máximo** (el que entra y el que sale) y
    menos de 0,05 ms. No hay contornos por objeto: solo uno a la vez.
- **Aviso bajo la mira** con la acción del objetivo: «E  Recoger rama»,
  «E  Abrir cofre», «E  Hablar con Ana», «E  Montar». Si el objetivo
  está lejos para su acción (cada candidato trae su **alcance**, el de
  siempre: 0,35 u + radio para nodos, 1,2 u para hablar, el de montar
  para monturas), no hay aviso (`ui.md` §12, 2026-12-09; antes, «Rama
  ·  acércate») y la E no lo toca.
- **La E hace solo la acción del objetivo** (a su alcance). Sin
  objetivo a su alcance, la E solo llama al ave si está lejos (a > 16 u;
  `mount.md` §15.7). Montar el ave o la compañera es la acción de su
  objetivo: solo bajo el punto de mira y a ≤ 0,5 u de su cuerpo. La
  **X** en el control llama al ave. Montado, la E baja como siempre. Las invitaciones
  a duelo y los paneles abiertos siguen teniendo la E primero.
  - **Ave tímida (`mount.md` §15.4, Borrador 2026-12-07)**: el ave cede
    ante cualquier otro objetivo en el cono, salvo que la mires de
    frente y estés a su alcance de montar. Si hay algo delante pero
    lejos («acércate»), la E no hace nada (ya no monta ni llama al
    ave). La X del teclado llama al ave.
- Las acciones de mano (clic: talar, golpear) usan el mismo objetivo si
  es un nodo de recurso; si no, la mano actúa delante del viajero como
  antes.

### 5.1.1 Punto de mira (2026-12-09, pedido del dueño)

«Un puntero en medio de la pantalla que ayude a ver a dónde estás
apuntando y qué estás eligiendo […] un punto blanco y ya.»

- **Un punto blanco** de **4 px** con un **borde oscuro sutil** (se lee
  sobre cielo y nieve), en el **centro exacto** de la pantalla. Se ve a
  pie (1.ª y 3.ª persona detrás) y montado.
- **Lo que se elige sale del punto**: el selector de §5.1 ya mide desde
  la cámara por el centro de la vista (el rayo por el punto, con un
  margen de 7,5° alrededor para que no cueste atinar; gana el más
  centrado). Entre dos cosas cercanas gana la que está más cerca del
  punto. La etiqueta «E …» es siempre la de ese objetivo.
- **El golpe de la herramienta también**: el hacha le pega al objetivo
  elegido; si no hay, el golpe a animales y al corral cae **sobre el
  rayo del punto**, justo delante del viajero (no hacia donde mira el
  cuerpo). El pico, la azada, la regadera, las semillas y el arco ya
  usan el rayo del centro (`picar.md` §7, `granja.md` §4.2,
  `combate.md` §18.17). El golpe con arma barre la hoja hacia donde
  mira la cámara (`combate.md` §18.8). El golpe montado no cambia: es
  de área a propósito (`combate.md` §9.2).
- **Con acción, lo dice sin ruido**: si el objetivo bajo el punto está
  a tu alcance (la E haría algo), el punto **crece a 6 px y pasa a
  dorado suave**, con fundido corto (0,12 s). Sin objetivo vuelve a
  blanco.
- **Se esconde** (con fundido): con un menú o panel abierto
  (mochila, cofre, aldeas, libro), sin el ratón capturado, en la
  pantalla de inicio, en el mapa (vista de planeta), en la foto, en la
  vista de frente (F3: la cámara mira tu cara y el centro no apunta a
  nada) y mientras el arco tensado muestra su propia mira (no se
  duplican).
- Presupuesto: un `CustomPaint` de 12 × 12 px que se repinta solo
  cuando cambia de estado; < 0,01 ms.
- Código: reglas en `src/Features/Interaction/Domain/AimDot.cs`
  (`AimDot`), vista en `src/Features/Interaction/Presentation/AimDotView.cs`.

### 5.2 El golpe (animación procedural)

> 2026-12-07: el tajo ahora es horizontal, con manos en 1.ª persona,
> sacudida, hojas y franja de voxels: manda `primera_persona.md` §5.

El viajero ya tiene hombro y codo (`TravelerModel.cs`); el hacha se
cuelga de la mano derecha. Todo es fórmula, sin animaciones grabadas:

- **Golpe** = 0,65 s en tres tramos con resortes críticos:
  1. **Anticipación** (0–0,25 s): hombro atrás y arriba, torso gira 25°
     hacia el lado del hacha, peso al pie de atrás.
  2. **Golpe** (0,25–0,35 s): el brazo baja en arco (curva *ease-in*
     cúbica), el torso devuelve el giro, el peso pasa adelante. El
     **impacto** ocurre a los 0,33 s: ahí se aplica el golpe.
  3. **Rebote** (0,35–0,65 s): el hacha rebota un 15 % del arco (resorte
     con amortiguación 0,5) y vuelve a la guardia.
- Mantener clic encadena golpes. Caminar durante el golpe se permite a
  la mitad de la velocidad (no se queda clavado).
- **En 1ª persona** se dibuja el antebrazo derecho y el hacha como
  modelo de vista (cerca de la cámara, mismo movimiento) y la cámara
  hace una sacudida de 0,04 rad al impacto que se apaga en 0,15 s.
- **Fallar** (golpe sin nodo): el arco termina sin rebote y sin
  partículas.
- **Con la mano** (sin herramienta): recoger es agacharse (cadera y
  rodillas bajan 30 % en 0,2 s, la mano va al punto del nodo con IK de
  dos huesos, y sube en 0,25 s). Sacudir un arbusto: el arbusto se mece
  con un resorte (amplitud 8°, se apaga en 1 s) y caen las bayas.

### 5.3 Golpes por árbol

- **Golpes para derribar** = `clamp(round(4 + 25·(trunkRadius·scale −
  0,07)), 4, 8)`: un árbol chico 5, uno común 6, uno grande 8 (antes
  5–15: 11 golpes sin aviso parecían «no se puede talar», §5.10). Hacha
  de piedra = 1 de daño por golpe; hachas mejores (fase 6) quitarán 1,5
  y 2.
- Sin hacha, golpear un árbol con la mano no hace nada (aviso «Necesitas
  un hacha»). Las matas de fibra sí se toman a mano.
- **Grietas**: cada golpe quita madera por donde entró el filo, a su
  altura; hay hasta 4 por árbol y ninguna borra a otra
  (`golpes_reales.md` §2). Lejos, sin copia tallada, se dibuja una cuña
  oscura con la grieta del último golpe.
- **Astillas**: 6–10 partículas por golpe (§5.7), del color de la
  madera, salen del lado del golpe.
- **El árbol tiembla** con cada golpe: la copa se mece con un resorte
  (amplitud 1,5°, más en el último tercio) por encima del viento.
- Si nadie lo golpea en **60 s**, las grietas se cierran (vuelven a 0 con
  fundido), como en Valheim.

### 5.4 La caída (física a paso fijo)

- Al llegar a los golpes, el árbol se separa: queda el **tocón** (alto
  = altura del golpe) y el resto pasa a ser un **tronco con copa** que
  cae **hacia el lado más cortado** (`golpes_reales.md` §2; hasta el
  2026-12-28, al opuesto; con ±10° al azar por la
  semilla del árbol, el mismo en todas las PCs).
- **Fase 1, bisagra** (sin rebotes): gira alrededor del borde del tocón
  con `θ¨ = (3g / 2L)·sin θ` (barra que cae), empujón inicial de 0,15
  rad/s. Dura ~1,5–3 s según el alto.
- **Fase 2, cuerpo rígido**: cuando la punta toca el suelo, el tronco
  pasa a ser una **cápsula** con masa y giro, que choca con el terreno
  (`FlightWorld`), con las rocas (`SceneryObstacles`) y con otros
  troncos. Rebote 0,2, fricción 0,6; rueda en pendientes.
- **Se duerme** cuando su velocidad < 0,05 u/s durante 1 s, o si ningún
  jugador está a menos de 80 u (queda donde iba). Paso fijo de 1/60 s
  con el reloj que ya usa el juego, nunca atado al cuadro.
- **Empuja al jugador** si le cae encima, pero **no hace daño** (chill).
- La **copa** se deshace al tocar el suelo: 120–200 hojas (partículas)
  que vuelan con el viento y caen en 2–3 s, y la malla de la copa se
  achica a 0 en 0,4 s.
- **Sueltos de la copa**: hojas 3–6, palos 2–4 (y resina 1 en 1 de cada
  5 pinos) como **objetos sueltos** (§6) donde estaba la copa.

### 5.5 Partir el tronco

- El tronco caído se golpea con el hacha: **4 golpes** lo parten en
  **troncos cortos** de ~1 u de largo (2–4 según el alto del árbol).
  Cada corte se ve como una muesca que crece y luego se separan las dos
  partes (cada una sigue con su física).
- Un **tronco corto** se golpea **3 veces** y se deshace en madera:
  **4–6 madera** por tronco (con astillas y un «pop» de virutas).
- Total aproximado: árbol chico ≈ 10 madera, grande ≈ 25.
- Los troncos caídos **no se guardan con física** al cerrar: se guardan
  su forma y su pose final; al volver están donde quedaron, dormidos.

### 5.6 Tocón y rebrote

- Tocón = la base del tronco, de la altura del golpe, con la cara de
  arriba más clara (los anillos se insinúan con dos tonos).
- **Rebrote**: a los **2 días de juego** (48 min) del corte aparece un
  brote (0,05 del alto final, con fundido de 1 s). Crece hasta el árbol
  completo durante el **día siguiente** (escala = `smoothstep` del
  tiempo), y al terminar desaparece el tocón (fundido de 1 s). Mientras
  crece **no se puede talar** (es un brote) hasta pasar el 50 %.
- **Romper el tocón**: 5 golpes más de hacha. Suelta madera 2 (y resina
  1–2 si era pino) y el árbol **no vuelve nunca**. Queda un poco de
  tierra removida que se borra con fundido en 1 día.

### 5.7 Arbustos, ramas, guijarros y matas

- **Arbusto**: E lo sacude (bayas si tiene); 2 golpes de hacha lo
  cortan: palos 1–2, hojas 2–3, bayas que tuviera. Vuelve en 1 día.
- **Sacudir da ramas** (2026-12-09, pedido del dueño: «hay pocas
  ramas… si tienen bayas, me den bayas y ramas; si no tienen bayas, que
  me den ramas»): **cualquier arbusto** (redondo, de bayas, helecho o de
  rama seca) se sacude con **E** o con **un golpe que no lo corta**
  (el primero de los 2, con hacha o a mano). Suelta **1–2 palos**
  (**2–3** el de rama seca) y, si tiene bayas, **3 bayas**. Luego no
  suelta nada hasta **1 día de juego** después de la sacudida (sin
  aviso de estado: se ve, §5.7.1); bayas y
  ramas vuelven juntas. El número de palos sale del id y del día (igual
  en todas las PCs). Lo decide el anfitrión con el cambio `bayas`
  (§10.2), que guarda la hora de la sacudida; la clave en el guardado
  sigue siendo `bayas`, así que los mundos viejos cargan igual.
- **Arrancar el de rama seca**: los 2 golpes de hacha que cortan un
  arbusto, en el de rama seca lo **arrancan** y dan **palos 3–4 y hojas
  0–1** (en vez de 1–2 y 2–3). Vuelve a crecer en 1 día, como todo
  arbusto. Código: `Yields.shakeSticks` y `Yields.bush`
  (`resources/domain/Chopping.cs`), `WorldAuthority` y
  `WorldChanges.canShake`; el de rama seca es la especie
  `ResourceNode.drySpecies`.

**5.7.2 Se siente el golpe** (dueño, 2026-12-30: «no hay feedback a cortar un
arbusto», «parece que pegas al aire»). Código: `CampController._bushFx`,
`ChopTuning.BushSway` y `u_jolt_at` en `scenery.gdshader`.

- **Cada golpe**: el arbusto se inclina hacia donde va el tajo y vuelve como un
  resorte (8°, 3 vaivenes por segundo, 1 s), suelta 14 hojas de su color y suena
  a ramas con un golpe seco. La placa lo inclina: un arbusto a la vez.
- **El que lo corta**: se deshace en 34 hojas y 10 astillas, suena más grave y lo
  que da vuela a la mano (§5.9).
- **Sacudirlo con E**: el mismo vaivén, 9 hojas y solo el roce.

- **Rama suelta, guijarro**: E lo toma (agacharse §5.2) y entra directo
  al inventario.
- **Mata de pasto alto**: mantener E 0,5 s (la arranca) o un golpe de
  hacha: fibra 1–2. La hierba de `grass_v2` alrededor **no** se toca en
  esta fase (ver pregunta 2).

#### 5.7.1 La fruta se ve o no (2026-12-09, pedido del dueño)

«Si veo los arbustos, yo veo que no tienen nada, no lo voy a
sacudir… si ya lo sacudí y me dio bayas, que no salgan las bayas… y
que el día siguiente pues sí tenga los puntitos de que tiene bayas.»

- La fruta de la mata de bayas es una **malla aparte** de la mata
  (`PlantVariant.berryMesh`) y va en su **propia capa instanciada**
  (`berries` en `SceneryRenderer`), con el material de las matas (se
  mece con el mismo viento). Un prototipo por variante; las matas sin
  fruta no tienen malla en esa capa. Sin sombra, fuera del reflejo,
  como las matas: suma un dibujo por variante de mata de bayas con
  instancias cerca.
- **Al sacudirla, la fruta se va** con un fundido rápido de
  **0,35 s** (se achica hacia el pie de la mata) y la mata queda **sin
  puntitos**. **Vuelve** cuando se recarga (1 día de juego después de
  la sacudida, como sus ramas, §5.7) con un fundido de **1,2 s**.
  `ChopTuning.berryFadeOut` / `berryFadeIn`.
- El estado sale solo de la hora de la sacudida, que ya viaja en el
  cambio `bayas` y se guarda con la clave `bayas`:
  `WorldChanges.berriesShown(id, t)` da 0–1 igual en todas las PCs y
  tras cargar. El invitado con el reloj algo atrasado la ve entera hasta
  que le llega su hora.
- **Sin aviso de estado**: el arbusto ya sacudido no dice
  «(ya sacudido)» ni E avisa «mañana tendrá más». Sin hacha no se
  ofrece (no hay nada que hacerle); con el hacha ofrece «Clic Cortar
  arbusto» / «Arrancar». Que se pueda sacudir o no se lee en la mata.
- La capa de bayas se rehace solo en lo cercano (parches a ≤ 110 u):
  cada cuadro mientras alguna fruta se funde, al cambiar el mundo y
  cada 2 s (por si el reloj saltó al dormir).

### 5.8 Partículas

Un solo sistema de partículas instanciado (`resources/presentation/`)
para astillas, hojas, virutas, chispas y humo: **≤ 600 vivas**, un
draw call por material, simulado en CPU a paso fijo (posición,
velocidad, giro, gravedad, viento de `wind_wisps`). Si se pasa del
tope, las más viejas se desvanecen antes. Nada aparece ni desaparece de
golpe: toda partícula nace y muere con fundido de tamaño o alfa.

### 5.9 Lo que recoges vuela a la mano (2026-12-07, pedido del dueño)

El aviso de la izquierda no basta si no lo miras. Al llegar lo tomado
(eventos `tomado` y `recogido` tuyos):

- **Vuela a la mano**: el objeto (la malla de su objeto suelto) sale de
  donde estaba y vuela en arco (0,12 u sobre la recta) a la mano que
  agarra en 1.ª persona o al pecho en 3.ª, en **0,38 s**
  (`PickupFlight`): crece un poco al despegar y se achica al llegar.
  Hasta 6 a la vez.
- **Destello**: al llegar late un anillo de chispas cálidas
  (`ParticleSystem.glint`, 10 partículas, 0,3–0,5 s).
- **Gesto en 1.ª persona**: la mano libre (la izquierda si no llevas
  antorcha) se estira hacia adelante y abajo, abre la mano y la cierra
  justo cuando llega el objeto (`GrabGesture`, 0,6 s; cierra a los
  0,36 s); en 3.ª persona sigue el agacharse a recoger de siempre.
- **Sonido**: el de entrar a la mochila sigue en `receive`
  (`GameSounds.pickup`, `audio.md` §10.5). Para un sonido «en la mano»,
  la música engancha `CampController.onPickupInHand(item)`, que se llama
  cuando el objeto llega.

### 5.10 Arreglos de la prueba de e2e9469 (2026-12-08)

El dueño dijo «no se pueden talar árboles». Se podía, pero parecía que
no:

1. **Alcance del hacha.** Antes había que meterse entre las ramas bajas
   (0,55 u del pecho al borde del tronco). Ahora un árbol en pie se toma
   **por el tronco aunque mires la copa**: el punto apuntado es el del
   eje del tronco (de la base a 0,9 del alto) más cercano a la línea de
   la vista, y su alcance es **1 u del pecho al borde del tronco**,
   medido de costado (lo alto del punto no cuenta). Tocones y troncos
   caídos siguen con el alcance de siempre.
2. **Se ve el avance.** Además de las astillas, las hojas y la franja de
   cubitos (`primera_persona.md` §5): el aviso bajo la mira lleva una
   **barra de golpes** («Clic  Talar  ▰▰▰▱▱▱»), y cada golpe suena (un
   «tock» de madera: `hitHard` agudo más `thump`; el último, más grave).
   Menos golpes (§5.3).
3. **El hacha tiene perfil de hacha**: cabeza de piedra en cuña (gruesa
   atrás, fina en el filo), filo curvo que sobresale arriba y abajo, y
   una atadura de fibra donde se une al mango. Ya no es una paleta.
4. **Nada queda flotando.** Un tronco que cae solo choca con lo que está
   a ≤ 0,6 u del suelo (troncos de pie, rocas): antes se apoyaba en las
   copas invisibles de los árboles vecinos (la forma sólida de la copa
   de un pino es más ancha que el cono que se ve). Y no se duerme
   empinado: si queda quieto con el eje a más de 30° del suelo, se le da
   un empujón para que termine de caer. Un tronco guardado o recibido
   empinado (guardado a media caída) se carga despierto, para que caiga.
5. **Partida normal.** No se empieza con hacha: se arma a mano con 3
   palos, 2 pedernales y 2 fibras (se aprende al recoger pedernal, que
   sale de 1 de cada 4 guijarros). La guía tiene un paso «Haz un hacha»
   antes de juntar madera (`guia.md` §2), y el aviso de un árbol sin
   hacha dice «Necesitas un hacha (Tab: armarla)».

### 5.11 La tala en el mismo árbol (2026-12-09, pedido del dueño)

El dueño, tras la v0.4.0: «se ve horrible cuando voy talando». La
muesca era una cuña oscura pegada encima y una franja de cubitos; al
caer, el árbol se cambiaba por un tronco genérico; el botín flotaba; y
el arco blanco del tajo tapaba la vista de cerca. Ahora:

1. **La muesca se talla en la malla del árbol.** Al primer golpe, el
   árbol de la escenografía se esconde y en su lugar se dibuja una
   copia de la misma malla (mismo modelo, misma escala y giro, sin
   mecerse) a la que se le quita una cuña por golpe, donde entró el
   filo (`TreeTrunk.carve`, `scenery/data/TreeCut.cs`).
   La copia se ve igual que el árbol de pie (2026-12-17; el dueño lo vio
   «plano» al golpear). La matriz de la copia es el marco, sin escala:
   `uprightTree` pasa al marco la normal del plano que llevan en la UV
   las hojas sueltas y las frondas, y hornea en el ancho de las matas
   que miran a la cámara la escala que el shader sacaba de la matriz.
   Antes salían 13 % más chicas y con la luz del plano sin girar.
   La madera a la vista es clara y cálida (0,93; 0,72; 0,42: en la sombra
   azulada del sombreado sigue tibia), nunca roja ni negra, y solo se
   rehace con un golpe nuevo. La forma de la cuña, su hondura y cómo se
   cortan las raíces están en `golpes_reales.md` §2.2 (hasta el 2026-12-28
   había una sola cuña, solo en el fuste y corrida a un hueco entre
   raíces). Saltan astillas claras (partículas que se apagan solas).
   Curada (60 s sin golpes) vuelve el árbol de la escenografía.
2. **Cae el mismo árbol.** En el último golpe la copia se parte en el
   altura de la grieta (`TreeTrunk.fell`): el tocón queda en su lugar,
   con el corte tapado en madera clara y un anillo, y lo de arriba
   (tronco **y copa**) es la pieza que cae. Esa pieza sigue la pose del
   tronco que simula `FallingLog` (§5.4: bisagra en la base, cuerpo
   rígido, golpe contra el suelo, rueda un poco y se duerme). Al quedar
   tendida, la copa se encoge en 0,5 s (las hojas sueltas ya las tiró el
   golpe) y queda el tronco, que se parte como en §5.5. Nunca se cambia
   por otro modelo. Los troncos caídos de antes (guardados o lejanos) y
   los cortos siguen con la malla genérica.
3. **El clic con hacha mirando madera es talar.** Con hacha o pico,
   fuera de una pelea, apuntando a un árbol, tocón o tronco, el combate
   no toma el clic: no hay tajo ni estela blanca (el arco tapaba la vista
   de cerca).
4. **El botín cae** (§6.1).
5. `--foto-tala <carpeta>` (con `--prueba`): tala el árbol más grueso
   cerca del inicio con los mismos clics que el jugador y avisa en
   `estado.txt` las vistas golpe 2, golpe 5 (en 1.ª persona y de cerca a
   la muesca), cayendo, botín y tocón; los ms de raster de la caída van
   a `medidas.txt`.

Presupuesto: la copia es una malla de detalle con 1 o 2 dibujos (2 o 3
al caer); cortar cuesta < 2 ms en un golpe, nunca cada cuadro.

Arreglos del 2026-12-17 (lo encontró el dueño jugando):
- **La sombra de la copia la da un sustituto:** la misma malla, con la
  madera metida 0,025 hacia adentro por su normal (`shadowInset`), y
  solo en el mapa de sombras. Así es como la da el árbol de pie, con su
  nivel simple que queda adentro del tronco. Con la misma superficie que
  se ve, el tronco y las raíces se tapaban a sí mismos: rayas negras al
  hachar.
- **Al caer, las hojas se van enteras con la copa,** aunque cuelguen
  debajo del corte. Antes se partían por la altura del corte, como la
  madera, y el primer piso del pino quedaba flotando sobre el tocón.
- **Pruebas:** `TreeCutTest.cs` («la sombra de una pieza…» y «pino
  cortado arriba de su primer piso…»).

### 5.11.1 La copa estalla al tocar el suelo (2026-12-09, pedido del dueño)

«Cuando un árbol se cae, las hojas se siguen moviendo… cuando toquen el
suelo, pum, desaparezcan y queden las hojas ahí como loot. Y eso solo
quede el tronco.» Ahora, en cuanto la copa toca el suelo (su centro a
menos de 0,6 de su radio del suelo, o el tronco ya tendido a más de
~70°), la copa se quita **de una vez**: un estallido breve de lascas
verdes (24, ~0,6 s) y unas hojas sueltas que caen. Queda solo el
tronco, sin viento (lo de arriba nunca se mece) y sin copa que dibujar.
Las hojas recogibles son el botín `hoja` de la caída (§6.1), que cae
con física. Antes la copa se achicaba en 0,5 s ya tendida.

### 5.11.2 El tronco caído mide el fuste (2026-12-09, pedido del dueño)

«Cuando talo un árbol […] el largo del tronco es muchísimo más largo que
el tamaño real del árbol. Debe ser por lo menos algo proporcional.» El
tronco caído medía el árbol entero menos el corte (copa incluida), y
con el grosor del pie de punta a punta: un cilindro de 10 u en un
frondoso de 10 u con 3,4 u de tronco a la vista.

- **Largo:** del corte al fin del **fuste** (`ChopTuning.fallenLength`):
  en los de hoja, hasta donde empieza la copa (de 23 % del alto en el
  roble a 50 % en el sauce); en el pino, que tiene ramas desde abajo,
  hasta donde llega su tronco (0,8 del alto). El fuste de cada árbol
  (`stemTop`, u sobre su pie) sale de su prototipo
  (`plantStemShare`) y viaja en el pedido (`'st'`); un pedido sin él
  usa el alto, como antes.
- **Grosor:** el del tronco al pie (el mismo del tocón).
- **Al caer:** cae la copia del árbol (§5.11); cuando la copa toca el
  suelo y estalla (§5.11.1), la copia (ramas y copa) se quita y queda el
  tronco del largo del fuste, sobre el mismo cuerpo que cae. Así lo que
  se ve, lo que choca y lo que se troza miden lo mismo.
- **Prueba:** `FallenLogLengthTest.cs` arma cada especie y variante
  y compara el tronco caído con el fuste del árbol en pie (±10 %).
- **Trozado donde está el tronco** (2026-12-17): el golpe que parte el
  tronco lleva la pose que ve quien golpea (`'c'` y `'x'`), y los cortos
  salen repartidos a lo largo de ella, acostados. Antes, si la física no
  se dormía nunca (en pendiente, o despertada por el golpe), no se mandaba
  la pose final, el registro seguía con la del árbol de pie y los cortos
  salían parados y apilados en el tocón. Un pedido sin pose usa el
  registro, como antes. Prueba: `ResourcesTest.cs` («los cortos salen
  donde está el tronco caído…»).

### 5.11.3 Lo que cuesta cada golpe (2026-12-17)

El dueño perdía teclas y caía a ~40 FPS al talar. Antes, cada hachazo
rehacía **el árbol entero** en el hilo del juego: la cuña sobre toda la
malla, su sustituto de sombra y dos geometrías nuevas en la GPU. La
caída hacía lo mismo con tres piezas (seis geometrías).

Ahora (`TreeCutView`, `TreeCutter.split`):
- **Primer golpe:** la copia se reparte en un isolate (3–6 ms ahí) en
  cuatro partes:
  - madera de abajo;
  - madera de arriba;
  - hojas con las ramitas sueltas;
  - la **franja** del corte: los tramos de corteza que cruzan lo que
    alcanza el hacha (0,05–0,5 u, ±2 radios).
- **Hasta que llega el reparto** (uno o dos cuadros), la escenografía
  sigue dibujando el árbol.
- **Cada golpe:** se muerde y se corta **solo la franja**.
- **La caída:** se parte solo la franja. Las otras piezas no se rehacen:
  se mueven con su matriz.
- **Si se tala de un golpe** antes de que llegue el reparto, se hace ahí
  mismo (una vez).
- **Test** (`tree_cut_test`): la franja da los mismos triángulos que el
  árbol entero en la muesca, el tocón, la madera y las hojas.

Medido en la CPU (roble; pino entre paréntesis), en el hilo del juego.
Es lo del 2026-12-17, con una sola cuña; lo de hoy, en
`golpes_reales.md` §2.3:

| | Antes | Ahora |
|---|---|---|
| Cada golpe | 7,8 ms (1,4) | 0,54 ms (0,12) |
| La caída | 6,0 ms (1,6) | 0,61 ms (0,12) |

Las geometrías nuevas por golpe pasan del árbol entero ×2 a la franja
×2.

**Si el fuste no se deja morder** (2026-12-18, bug del dueño). El dueño
taló un pino y quedó en pie otro igual, en el mismo lugar, que no se
podía talar.
- **Causa:** `TreeCutter.bite` da null en algunos golpes: ~1 de cada 5
  golpes de pino a 0,10–0,15 u, y también en robles y abedules. La copia
  ya estaba repartida y tapaba al árbol de la escenografía, pero no tenía
  muesca. Entonces la caída no la partía: caía el tronco genérico y la
  copia quedaba en pie para siempre, sin nodo que talar.
- **Ahora:** sin mordida, la copia **se suelta**. El árbol vuelve a la
  escenografía con la cuña genérica, y al caer lo esconde la presencia
  (tocón), en todas sus capas y distancias.
- **Sin repetir el reparto:** se recuerda la altura que falló, y otro
  golpe a menos de 0,02 u de ella no vuelve a repartir el árbol.
- **El respaldo del eje** (ya no existe: `TreeTrunk` busca el tramo del
  tronco a cada altura): casi todas las fallas venían de `trunkAt`. La
  corteza de una rama baja le corría el centro 0,1–0,17 u del eje (pino),
  y la cuña no encontraba fuste. Si el fuste hallado no da corte, `bite`
  prueba en el eje del árbol con el radio nominal.
  - Medido en 2 940 golpes (5 especies, 30 semillas, 2 escalas, 7
    alturas): de ~5 % a **0,7 %** sin mordida.
  - Lo que queda son robles y abedules con una corteza soldada que llega
    casi al eje: se suelta la copia, como arriba.
- **Lo que veía el dueño** sin mordida:
  - el tramo del medio perdido (la copia sin su franja);
  - la copa flotando;
  - el tocón y el tronco genéricos, que se ven negros de noche
    (material PBR, no el de la escenografía; falta la foto).
- **Test:** `tree_cut_view_test`:
  - el fuste se muerde en ≥ 99 % de los golpes y la caída da tocón y
    madera;
  - sin mordida, la copia se suelta (en un caso hallado solo).

**La franja de cubitos en el pino** (2026-12-18, bug del dueño, obra-v3
77aef51). El dueño taló un pino de frondas. Alrededor de la base le salió
un «cilindro de cubitos» más ancho que el tronco, y el aviso quedó en
«Clic Talar ▰▰▱▱».
- **Qué se veía:** los cubitos son la franja genérica de la muesca
  (`NotchVoxels`). Se dibuja cuando la copia no muerde (`notch` da
  false), o sea, era otra vez «el fuste no se deja morder».
- **Causa 1, el pino:**
  - Su fuste va en tramos sueltos, y el tramo del primer piso cae dentro
    de la caja de sus frondas.
  - `_twigs` lo tomaba por ramita: se iba con la copa, la franja del
    corte quedaba sin fuste y no había mordida en ningún golpe a esa
    altura.
  - Pasaba en el 12,5 % de los golpes de pino, sobre todo en pinos chicos
    a 0,25–0,5 u.
  - **Ahora:** una pieza parada (alto > 1,2 × su ancho) que rodea el eje
    del árbol nunca es ramita.
- **Causa 2, los troncos de 4 lados algo inclinados** (tallForest, abedul,
  sauce, roble):
  - Su anillo deja huecos de ~110° alrededor del centro del corte.
  - `_roles` pedía huecos de ≤ 100° para «rodear el eje», así que el
    tramo era raíz y no había fuste.
  - **Ahora:** se aceptan huecos de ≤ 140° (una raíz de un lado deja más
    de 180°).
  - Además, en una pieza soldada a sus raíces, los triángulos que caen
    enteros en el anillo del fuste (0,3–1,8 radios) y lo rodean son
    fuste.
- **Medido** (5 especies, 12 semillas, todas las variantes, escalas 0,6,
  1 y 1,4, 10 alturas de `ChopTuning.cutAt`, 4 lados):

  | Especie | Antes sin mordida | Ahora sin mordida |
  |---|---|---|
  | pino | 12,5 % | 0 |
  | tallForest | 5,8 % | 0 |
  | roble | 6,8 % | 0 |
  | sauce | 5,6 % | 0,2 % |
  | abedul | 4,7 % | 0,3 % (un abedul muy inclinado a 0,5 u) |
- **Tests** (`tree_cut_view_test`):
  - todas las especies se dejan morder (≤ 0,5 %; el pino, siempre);
  - el pino de la foto (escala 0,6, a 0,35 u) se muesca 3 veces sin
    soltar la copia y cae con tocón y copa.

### 5.11.4 El árbol socavado cae (2026-12-17, pedido del dueño)

Si se pica bajo el pie de un árbol de pie, el árbol cae con la animación
de la tala y suelta lo suyo:
- **Cuándo:** cada vez que cambia lo picado, camp mira los árboles de
  pie a ≤ 8 u del viajero. Un árbol cuyo suelo, bajo el centro del
  tronco, bajó ≥ 0,25 u de su pie pide `socavado`.
- **Qué pasa:** la autoridad lo hace caer como en la tala: el tronco del
  fuste y los sueltos de la copa, con el corte a la altura de siempre.
  Cae hacia afuera de quien picó.
- **El tocón:** quedaría colgado sobre el hoyo, así que se rompe con su
  madera y su resina (`toconRoto`).
- **Coop:** si lo piden dos a la vez, el segundo no hace nada (el árbol
  ya no está de pie).
- **Test:** `resources_test` («socavado…»).

### 5.11.5 El tronco y el tocón genéricos, con la luz del árbol (2026-12-18)

Lo vio el dueño de noche: el tronco caído era una franja negra, sin
textura ni luz.
- **Qué es:** el tronco del suelo después de que la copa estalla
  (§5.11.2), en todas las especies, y el tocón cuando no hay copia de
  la tala.
- **Antes:** iban con un material PBR propio (`camp_view`). No recibían
  el relleno de noche de la escenografía.
- **Ahora** (`SceneryLogs`): van con `scenery.gdshader`, el material de las
  piezas de la tala, con la misma luz, sombra y relleno de noche que el
  árbol de pie.
  - La malla es un cilindro de 7 lados: corteza en los lados, madera
    clara lisa con su anillo en las tapas.
  - El tocón quemado tiñe la corteza con el tono del registro.
- **Sin escenografía** (pruebas), queda el PBR de antes.
- **Test:** `scenery_logs_test`.
- **Falta:** la foto de día y de noche.

### 5.11.6 La V de madera se lee también a la sombra (2026-12-18)

Prueba en el juego (las 5 especies, 9a0309c): la muesca a la sombra de la
copa se leía como un rombo plano gris verdoso, no como una V de madera.
- **Por qué:** las dos caras eran del mismo color liso (0,93/0,72/0,42).
  En la sombra solo las alumbra el relleno (`scenery.gdshader`): cielo azul
  arriba (0,35/0,45/0,75) y rebote oliva abajo (0,3/0,32/0,16). Eso las
  dejaba casi del mismo tono y grises.
- **Los tonos de la V** (color del vértice, `TreeNotch.tone`; los costados
  de la cuña, × 0,86):
  - Cada cara con su tono. La de arriba mira al suelo y va × **0,74**
    (`upperTone`). La de abajo mira al cielo y va entera.
  - Oclusión hacia la arista del fondo: `1 − 0,42·(1 − s)²`. `s` es la
    distancia a la arista sobre la del borde de la boca. Queda × 0,58
    en el fondo y nada en el borde (`creaseDark`).
  - La tapa va en abanico desde su centro, para que el degradé no
    dependa de qué vértice abre el abanico.
- **La madera tibia en la sombra:** marca nueva `SurfaceMark.cutWood`
  (0,985). En el shader sigue siendo color liso (> 0,97), pero suma al
  relleno `albedo × (0,30, 0,17, 0,04) × (1 − lit)`. Solo pesa donde no
  da el sol, y siempre tibio (R > G > B).
  - Cuenta a mano del relleno sobre la madera, sin velo:

    | cara | antes | ahora |
    |---|---|---|
    | de abajo (cielo) | (0,20, 0,20, 0,20): gris | (0,48, 0,32, 0,21): ocre |
    | de arriba (rebote) | (0,17, 0,14, 0,04) | (0,45, 0,27, 0,06) × 0,74 |
- **Dónde va la marca:** las dos caras de la V, la cara del tocón y la de
  la madera al partir (`TreeTrunk.fell`), y las tapas del tronco y del
  tocón genéricos (`SceneryLogs`, §5.11.5).
- **Costo:**
  - CPU: `notch` pasa de 0,88 a 0,94 ms por golpe (10 árboles, 30
    vueltas) y suma 2 vértices. Corre solo en el cuadro del golpe.
  - GPU: un `step` y una suma por píxel de color liso.
- **Tests** (`tree_cut_test`):
  - «la V se lee por sus tonos»: arriba/abajo = 0,74 ± 0,02, y borde/fondo
    > 1,4 sin el tono de la cara.
  - «la mordida…»: la madera a la vista es tibia, R > G > B y R > 0,38.
- **En el juego** (`--foto-tala`, release, mismo pino antes y después):
  - A la sombra de la copa, la V era un rombo plano gris verdoso. Ahora
    son dos caras: la de arriba castaña y la de abajo clara y tibia, con
    el fondo más oscuro.
  - Al sol, el tocón queda casi igual.
  - Raster en la caída: el pino pasa de 1,22 a 1,12 ms y el roble de
    1,14 a 1,18 ms. Es ruido de la medida: no cuesta nada que se vea.
  - Fotos: carpeta de notas `v_madera/`.

### 5.11.7 El tronco caído es el del árbol (2026-12-30, pedido del dueño)

Al talar cae el mismo tronco que estaba en pie, sin ramas ni hojas: su largo,
su grosor y su afinado (`TreeStem` lo mide de la malla; `LogShape`, por
especie). Un árbol chico da un tronco chico.

### 5.12 Picar las piedras del mundo (2026-12-09, pedido del dueño)

El dueño, tras 69beeb1: «no puedo picar las piedras que están en el
mundo […] Debería también poderlas picar». El modelo de las piedras
(`scenery_v2.md` §20) le gusta: **no se cambia**. Mismo criterio que la
tala (§5.11): se pica la misma piedra.

1. **Qué se pica.** Todas las piedras de la escenografía (redondas,
   peñones y losas, chicas y enormes) son nodos `NodeKind.rock`
   (`nodeFromScenery`): id estable, base, «arriba», alto (su cima sobre
   el suelo) y ancho (`scale`). Se apuntan como un árbol (§5.1): el punto
   del eje vertical de la piedra más cercano a la vista, con radio
   0,85 × ancho. La E dice «Necesitas un pico»; con el **pico** en la
   mano, «Clic  Picar  ▰▱▱», y la pista del suelo («Mantener  Zanja o
   túnel») se calla mientras apuntas a la piedra. **Alcance:** la cara
   de una piedra está a 0,8–1,2 anchos de su eje, así que el alcance es
   el del viajero (0,55 u) más 0,45 × ancho (`RockTuning.reachExtra`),
   medido desde la orilla del radio de apuntar. (La primera versión
   medía como una rama, desde el eje: parado junto a la cara no llegaba
   y el pico picaba el suelo.)
2. **El golpe.** Con el pico (el tajo de arriba abajo, `picar.md` §7)
   mirando una piedra a tu alcance, el golpe va a la piedra y no al
   suelo. Feedback en cada golpe: lascas grises del color de esa piedra
   (8, desde donde pegó, hacia ti), sacudida de la cámara y el «tock» de
   piedra (`hitHard` agudo 0,9; grave 0,75 en el último). Con el hacha
   no se pica: aviso «Con el pico».
3. **Golpes por tamaño.** `RockTuning.hitsToBreak(ancho)`:
   `3 + 2,5·ancho`, redondeado, entre 3 y 12 (una de 0,35 u: 4; de 1 u:
   6; una enorme de 3,5 u: 12, unos 4,5 s de pico). Las enormes **sí**
   se pican: dan mucho.
4. **Se va quebrando en el mismo modelo.** Como el árbol, al primer
   golpe la piedra de la escenografía se esconde y se dibuja una copia
   con el mismo registro (variante, giro, inclinación, ancho, tono y
   musgo), así el cambio no se nota. La piedra es un poliedro convexo
   (§20 de `scenery_v2.md`): cada **etapa** (al 25, 50 y 75 % de los
   golpes) le **saca una lasca**, un corte plano del lado del golpe que
   abrió esa etapa, inclinado 35° hacia arriba, que se lleva el 22 % del
   grosor de la piedra en esa dirección. La cara nueva es piedra fresca,
   más clara (×1,3). Así se achica por etapas, con caras netas como
   talladas a cincel. Las lascas no se curan: quedan hasta que se
   rompe (y se guardan).
5. **Se parte con física.** En el último golpe la piedra (ya lascada)
   se parte en 4 pedazos convexos con dos cortes verticales por su
   centro (giro según el id). Cada pedazo es un sólido rígido a paso
   fijo (1/120 s, `RockShard`): sale hacia afuera y un poco hacia arriba
   (más rápido cuanto más chico), gira, choca con el suelo por sus
   vértices, rebota, roza y se duerme. Dormido (o a los 4 s), se hunde y
   se achica en 1 s y se quita: nada desaparece de golpe. Polvo en el
   centro al partirse. La forma sólida de la piedra (para chocar) se va
   con el último golpe.
6. **Botín.** Cada lasca suelta 1 piedra donde pegó; al partirse, el
   resto de `Yields.rock(ancho)`: piedra `2 + 2,5·ancho` (entre 4 y 10;
   en total, contando las lascas) y pedernal (1 de cada 3 piedras de
   1 u o más; 2 en las enormes). Cae al suelo con física (§6.1).
7. **Guardado y coop.** Cambios nuevos (§10.2): `picar(nodo, lado)`
   (suma un golpe, no se cura) y `roca(nodo)` (rota; con su botín en
   `sueltos`). Se guardan en `picadas` (los golpes de cada piedra a
   medio picar) y `rotas` (id → hora). La etapa y el lado de cada lasca
   salen de esos golpes: todas las PCs ven la misma piedra. Los pedazos
   se simulan en cada PC (solo se ven). **Las piedras rotas no vuelven**
   (el mundo es grande; no hay rebrote de piedra).
8. Las piedras chicas que entierra el pico (`picar.md` §1) siguen igual.
9. `--foto-piedra <carpeta>` (con `--prueba`): pica la piedra mediana más
   cercana al inicio con los mismos clics que el jugador y deja en
   `estado.txt` las vistas antes, a medio picar, partiéndose y con el
   botín; los ms de raster de la rotura van a `medidas.txt`.
10. **El choque sigue a lo que queda** (2026-12-13, bug del dueño: «se
    va achicando, pero el choque no; no deja acercarse para seguir
    picando»). La piedra picada sigue siendo convexa: es la variante
    cortada por los planos del pico. `RockBreaker.chip` devuelve esos
    planos (en el marco de la variante, ancho 1) junto con la forma;
    `RockBreakView` los anota en `SceneryObstacles.rockCuts[id]` y
    `RockHull.push` los suma a los de la variante (vale para el viajero,
    la cámara y las flechas: todos pasan por `obstaclePush`). Al
    partirse, vacío: los pedazos no chocan y no queda choque fantasma;
    cuando la piedra ya no está, sale del choque con su presencia. Los
    parches guardan el id de cada forma para esto. Como la forma sale del
    estado de los golpes (el mismo en coop y en el guardado), al unirse o
    al cargar el choque es el de la piedra ya picada. Prueba
    (`piedra_choque_test`): 6 golpes de un lado en cada variante; tras
    cada uno el viajero (0,2 u) llega a 0,04 u de la cara nueva, la cara
    sigue chocando y nada empuja desde lo que se llevó el pico.

Presupuesto: una piedra picada es 1 dibujo (≤ 120 triángulos); al
partirse, 4 dibujos durante ~5 s. Cortar cuesta < 0,5 ms por golpe;
la física de los pedazos, < 0,05 ms por cuadro.

### 5.13 El golpe por física y la muesca donde pega (2026-12-09, pedido del dueño)

«…tengo que estar en una posición y un ángulo como para que pueda, por
ejemplo, talar… si yo estoy suficientemente cerca y el hacha pegó al
árbol, pues empiezo a talarlo… y el corte del árbol tiene que empezarse
a originar desde donde le está pegando el hacha.»

- **El clic siempre hace el tajo** con el hacha en la mano (como hasta
  ahora); lo que cambia es **a qué le pega**. Ya no hace falta que salga
  el aviso «Clic Talar»: en el impacto del tajo (`ChopSwing.impactAt`)
  se arma un **barrido de la hoja** (`resources/domain/ToolSweep.cs`,
  `ToolSweep`): un arco **horizontal de ±75°** alrededor del cuerpo,
  hacia donde mira la cámara (de frente, F3: hacia donde mira el
  cuerpo), del eje del cuerpo hasta **0,7 u** más el radio de lo que
  toca. Lo que la hoja cruza recibe el golpe.
- Le pega a: **árboles en pie** (el tronco como cilindro), **arbustos y
  matas** (si el tajo pasa por su alto, con margen), **tocones** y
  **troncos caídos** (lo bajo siempre se alcanza). Si toca varios, gana
  lo más centrado en el arco; a la par, lo más cerca.
- Primero va lo de los animales (fase 8), como antes. Si la hoja no
  toca nada, solo lo chico del suelo (rama, guijarro, pedernal) se
  golpea por la mira, como la E. El aviso de la E sigue como ayuda.
- **La altura del tajo la da la mira desde los ojos del viajero**
  (~0,44 u sobre los pies), no desde la cámara: donde la línea de la
  vista que sale de los ojos cruza el objeto, entre **0,05 u y 0,5 u**
  sobre los pies (un poco sobre la raíz hasta lo que alcanza el hacha en
  alto). Mirar arriba pega alto; de frente, a la altura de los ojos;
  mirar abajo, al pie. Igual en 1.ª y 3.ª persona (2026-12-09, segunda
  queja del dueño: «de donde pegue el hacha en el árbol, ahí se tiene
  que generar el quiebre del tronco»; en 3.ª persona el rayo de la
  cámara, atrás y arriba, caía casi siempre al pie del tronco y el corte
  quedaba donde siempre). Sin mira (F3), la cintura (0,2 u).
- **La grieta nace donde pegó la hoja**: su primer golpe fija su altura
  sobre la base del árbol, acotada a `ChopTuning.cutAt`: entre **0,05 u**
  (`cutMin`) y el menor de **0,5 u** (`cutMax`) y el **40 %** del árbol.
  Los golpes a menos de **0,12 u** (`ChopTuning.newNotchGap`) la
  ensanchan; más lejos abren **otra**, y las dos quedan
  (`golpes_reales.md` §2; antes la primera dejaba de contar). Si se curan
  (60 s sin golpes), la próxima nace donde pegue el nuevo golpe. En una pendiente
  el árbol de más abajo se corta más arriba de su base, a la altura del
  tajo.
- **El árbol se parte justo en la grieta que lo tira**: el tocón mide su altura y
  el tronco que cae va de la muesca hacia arriba (al fin del fuste,
  §5.11.2). Pegar alto deja un tocón alto y un tronco más corto; pegar
  bajo, al revés. El cambio `caida` lleva `ch` (altura del corte) y
  `Felled.cutHeight` la guarda.
- **Prueba**: `--foto-tala <carpeta> --foto-tala-altura 0.45` (o
  `0.08`) mira para pegar a esa altura y anota en `medidas.txt` a qué
  altura quedó la muesca y a cuál se partió.
- **Coop y guardado**: el pedido `golpe` lleva `y` (altura del golpe
  sobre la base); el anfitrión la acota y la manda en el cambio
  `golpe`; `TreeHits` guarda todos los golpes (`g` en el JSON) y `Felled`
  guarda `ch`. Un pedido o un mundo viejo sin `y` usa la altura de
  siempre (`ResourceNode.cutHeight`).
- **Registro**: cada tajo que conecta escribe en la consola
  `[tajo] <qué> <id> altura <u> fuera <°> a <u>`.
- El pico (`picar.md` §6) y la espada (`combate.md`) siguen con sus
  propias reglas de impacto.

### 5.14 La hoja del hacha como volumen (2026-12-13, Combate v2)

El tajo de §5.13 era un **área**: un arco horizontal de ±75° evaluado
una sola vez en el impacto. Ahora la hoja es un **volumen** que sigue la
animación y se barre a paso fijo (`ChopBlade`,
`resources/domain/ToolBlade.cs`; detalle en `combate.md` §19).

- Pega a lo primero que **toca de verdad**. Si un tronco queda a la
  derecha, la hoja lo encuentra antes de llegar al frente; si está fuera
  del alcance del filo (0,72 u del eje), no lo toca.
- La **muesca** nace a la altura de la hoja (la que pone la mira,
  §5.13) y **del lado del tronco donde entró el filo**.
- El tajo avanza a paso fijo (`CombatStep`, 1/60 s) y la mano se queda
  donde tocó.
- El arco de `ToolSweep` queda solo para el aviso «Clic Talar» (ayuda).
- **El lado** (corregido el 2026-12-13, pedido del dueño): el filo barre
  de derecha a izquierda y la derecha es `arriba × adelante`, como la
  cámara. La hoja la tenía espejada y la muesca salía del lado izquierdo.
- **La grieta, en el punto donde entró el filo**, aunque sea una raíz
  (`golpes_reales.md` §2.2). Hasta el 2026-12-28 se corría a un hueco entre
  raíces, a 13–36° de media del contacto.

### 5.15 El cuerpo contra los troncos caídos y la leña (2026-12-13, pedido del dueño)

«El tronco que cae y los trozos que se vuelven leña deben chocar con el
cuerpo del jugador… que se puedan empujar un poco al caminar contra
ellos.»

- **No se atraviesan.** Cada tronco y cada trozo de leña es una cápsula
  (su eje, su largo, su radio) y ataja la esfera del cuerpo (0,15 u)
  igual que una roca (`PlanetFlightWorld.movablePush`, en la misma
  cuenta que `obstaclePush`). Vale caído, rodando o cayendo: la cápsula
  usa la pose de su física si la tiene.
- **Se empujan un poco.** A paso fijo (1/120 s, el de los troncos), si
  el viajero a pie camina hacia un tronco que toca, le pasa la mitad de
  su velocidad hacia el tronco, de lado (en el plano del suelo) y con un
  tope de 1,2 u/s. Lo pesado se mueve menos: el empujón se escala por
  el cuadrado de la razón de «masas» (largo × radio²) frente a la de un
  trozo de leña del juego (0,9 × 0,3²). Un tronco entero se corre poco. El tronco se despierta, rueda y se
  vuelve a dormir quieto (`FallingLog.shove`).
- **Los troncos no se chocan a sí mismos**: su suelo sigue usando solo
  las rocas y los troncos en pie.
- **Coop:** quien lo empujó manda la pose nueva al quedar quieto (el
  pedido `tronco` de siempre).
- **Dormirse:** un trozo apoyado que solo se balancea (giro < 0,15 rad/s)
  ya cuenta como quieto. Si el giro casi se apaga, el roce lo frena del
  todo. Antes, los tres puntos de apoyo se pasaban el giro y la leña
  empujada no se dormía nunca.
- **Tests:** `pruebas/Features/Resources/LogBodyTest.cs`.
  - El cuerpo no lo atraviesa.
  - La leña se empuja (> 0,3 u en 1 s, más lento que el paso).
  - Un tronco entero se mueve < 0,3 u y menos de la mitad que la leña.
  - Si el cuerpo va para otro lado, no lo empuja.
  - Empujado, se vuelve a dormir en el suelo.
- **Medido en el juego** (`--foto-tala`: tras talar, el viajero camina
  2,4 s de costado contra el tronco; después lo parte y camina contra la
  leña; `combate_v20/tala_choque9`):

| Qué | Tamaño | Cuánto quedó el cuerpo de su superficie | Cuánto se movió |
|---|---|---|---|
| Tronco entero | 2,48 × r 0,33 | ≥ 0,149 u (cuerpo 0,15) | 0,30 u |
| Leña | 1,19 × r 0,33 | ≥ 0,156 u | 0,91 u |
| Tronco entero (otro árbol, antes del cuadrado) | 2,90 × r 0,36 | ≥ 0,144 u | 0,60 u |

  El cuerpo nunca entra: queda a un radio de la superficie y empuja.

### 5.16 Semillas de árbol y plantar (2026-12-13, pedido del dueño, punto 20)

Pedido: «al talar un árbol, o al juntar del suelo bajo la copa, a veces
te llevás semillas de su especie… se plantan; un brote que crece por
etapas (brote → arbolito → árbol) con fundido; el adulto se tala igual
y vuelve a dar madera y semillas».

- **Una semilla por especie de árbol** que ya existe (`scenery_v2.md`
  §2), objeto de material de 50 por casilla:

  | Árbol | Objeto (id) | Nombre |
  |---|---|---|
  | Árbol alto del bosque | `nuez_bosque` | Nuez del bosque |
  | Roble | `bellota` | Bellota |
  | Pino de pisos | `pina` | Piña |
  | Abedul | `samara_abedul` | Sámara de abedul |
  | Sauce | `amento_sauce` | Amento de sauce |

  No empiezan con `semilla_` (esas son de la huerta, `construccion.md`
  §10, y no se siembran en aradas).
- **De dónde salen** (las tira quien decide, §10.2):
  - **Al talar**: la mitad de las veces el árbol caído suelta **1–2**
    semillas de su especie entre las hojas de la copa (§5.4, sueltos).
  - **Bajo la copa**: al recoger una rama del suelo a menos de 3 u de un
    árbol en pie, 1 de cada 5 veces te llevas también 1 semilla de ese
    árbol (el más cercano).
- **Plantar**: con la semilla en la mano se ve el fantasma del brote
  como al colocar una fogata (§7.4); **clic** la planta (gasta una). No
  en agua, ni en pendiente fuerte, ni a menos de **1,5 u** de otro árbol
  plantado, de una pieza o de algo sólido. Tope: **200 por mundo**.
  Tampoco a menos de 1,5 u de un árbol del mundo, en pie o talado
  (2026-12-18). Antes solo se miraba no caer dentro del tronco, y una
  semilla sobre un tocón dejaba dos árboles en el mismo lugar al
  rebrotar.
- **Crece por etapas** (Dart puro, `resources/domain/PlantedTrees.cs`):
  - **Brote** (hasta el 25 %): dos hojitas, 0,12 u.
  - **Arbolito** (25 %–100 %): el mismo árbol de su especie al 25 %, que
    sube despacio al 55 %.
  - **Árbol** (100 %): tamaño entero, con la variedad de tamaño, tono y
    estirado de los del mundo (sale de su id).
  - **Sin cortes de golpe**: entre una etapa y otra la escala pasa en un
    tramo corto con suavizado (el brote se achica mientras el arbolito
    nace; el arbolito sube al árbol entero), como el rebrote (§5.6).
- **Tiempos**: hacen falta **1200 s «de crecer»** (20 min reales). Regado
  crece a ritmo 1; seco, a **0,4** (≈ 50 min, dos días de juego). Nunca
  se seca ni se muere (chill).
- **Regar**: con la **regadera** (`granja.md` §4.4) mirando un brote o
  arbolito a tu alcance, **clic** lo moja (una carga): queda mojado
  **240 s**, como una celda de la huerta. El aviso dice «Clic  Regar
  brote · n/10».
- **Crece aunque te vayas**: el crecimiento **sale de la hora de
  plantar y de los ratos regados** (como la huerta), no de un estado
  que avance cuadro a cuadro: al volver está donde debe, igual en todas
  las PCs, y dormir lo adelanta.
- **El adulto es un árbol más**: es un nodo de árbol (§3) con id propio
  (`PlantedIds`, fuera del rango de la escenografía), choca como los del
  mundo (tronco y copa), se dibuja con **la misma malla** (mismo vaivén
  del viento) y se tala igual: muesca, caída, tronco, madera, tocón,
  rebrote (§5.3–5.6) y vuelve a soltar semillas. Brote y arbolito **no**
  se talan.
- **Coop**: pedido `plantar` (objeto, punto, arriba, giro) y `regarArbol`
  (id) → cambios `plantado` y `arbolRegado`. Se guarda en `cambios.json`
  (`plantados`).
- **Fotos**: `--foto-semillas` (con `--prueba`): la semilla en la mano,
  el brote recién plantado, las etapas (el reloj del mundo adelantado)
  y el adulto talado.

### 5.17 El filo de verdad (2026-12-15, pedido del dueño)

«Todavía está por aproximación»: cerca del tronco, la animación hacía
como que pegaba y el árbol se rompía, pero el filo no tocaba el tronco.
La hoja de §5.14 era un segmento ideal alrededor del eje del cuerpo (de
0,3 a 0,72 u); el brazo que se ve gira en el hombro, con el hacha en la
mano, y llegaba menos.

- **El contacto sale del filo que se ve** (`CampController._filoAt`):
  en cada prueba del barrido se pone el brazo y el torso del modelo como
  los pone la animación (`ChopSwing.pose`) y se lee el borde de la
  cabeza del hacha en la mano (`ResourceMeshes.axe`, x = 0,035, de y =
  −0,05 a −0,094). `ChopBlade.sweepPath` busca el primer contacto de ese
  filo (medio grosor 0,02 u) con los troncos, como las flechas con el
  cuerpo de las criaturas.
- **Si no llega, pasa de largo**. Si lo que apuntas es un tronco en pie
  apenas fuera de alcance (hasta **0,45 u** más), el viajero **da un
  paso corto** hacia él durante la carga del tajo (`_planStepIn`) y el
  filo llega de verdad.
- **El árbol reacciona donde pega el filo**: la muesca, las astillas y
  el lado salen del punto de contacto (§5.13–5.14).
- Sin modelo (tests), la hoja ideal de §5.14.
- Prueba: `--foto-filo <carpeta>`. Se para 0,3 u fuera de alcance, da el
  paso y el tajo se congela en el cuadro del contacto para la foto
  (`CampController.photoHoldOnHit`). Después tira desde 1,4 u de más y el
  tajo pasa de largo. En `medidas.txt` queda el paso y a cuánto de la
  corteza quedó el filo: en la prueba, 0,37 u y 0,012 u.

### 5.17.1 Cada clic que el aviso ofrece pega (2026-12-18, bug del dueño)

El dueño taló un abedul y el aviso del tronco caído decía «Clic Partir
tronco ▱▱▱▱», pero los clics no sumaban: quedaba en 0 de 4. Lo resumió
así: «siento que el hacha simplemente está dibujada en la cámara, pero
no existe».

- **Causa:** desde §5.17, solo pegaba lo que la malla del filo de la mano
  atravesaba.
  - El brazo gira en el hombro a la altura de la mira, y contra un
    tronco tirado en el suelo (radio 0,05–0,2 u) el filo casi nunca lo
    cruzaba.
  - El aviso sí lo ofrecía, porque está a 0,55 u del pecho.
  - Para lo de talar no había respaldo por la mira (solo para ramas y
    guijarros).
- **Ahora:**
  - si la hoja no barrió nada, en el instante del impacto el tajo pega a
    lo que el aviso ofrece, si es de talar (`ChopTuning.axeByAim`): un
    árbol en pie, un tocón o un tronco caído;
  - el alcance es el del aviso;
  - si la hoja toca primero, manda la hoja (punto y altura de §5.13–5.14).
- **Se nota que pega:**
  - astillas, el «tock» y el golpe grave;
  - la cámara se sacude;
  - el hacha se frena en el cuadro del impacto (`ChopSwing.pose` con
    `hitAt`);
  - el tronco caído da un **sacudón** (`ChopTuning.jolt`): se corre
    hasta 0,35 radios del lado contrario al viajero, rebota y vuelve en
    0,28 s. Es solo de dibujo y no toca la física.
- **Se nota que no pega:** el tajo al aire suena el silbido del hacha
  (`SfxKind.swish`), sin astillas ni sacudida.
- **Tests** (`chop_every_species_test`):
  - las 5 especies, 4 semillas, 3 escalas, con y sin la altura de la
    hoja: cada golpe suma, el árbol cae, el tronco se parte en 4 y cada
    corto da su leña, sin que quede tronco;
  - el respaldo pega solo a lo de talar;
  - el sacudón se nota y vuelve.

### 5.18 El hacha que ves es la que pega (**Aprobado**, 2026-12-27)

Pedido del dueño: que se sienta «que le estoy pegando al árbol y no solo
por cercanía». Aprobado el mismo día («Hazla de una vez»).

#### 5.18.1 Qué pasa hoy (leído en el código)

- **Hay dos hachas.** En 1.ª persona se ve la de `HandView`, pegada a la
  cámara. El contacto se calcula con la del cuerpo (`_filoAt`, §5.17), que
  en esa vista no se ve.
- **Hay un golpe por cercanía** (`ChopTuning.axeByAim`, §5.17.1): si el
  filo no tocó nada, a los 0,33 s pega a lo que ofrece el aviso. Ese golpe
  no tiene punto de contacto: la muesca sale del lado del viajero.
- **El alcance no es el del filo.** El aviso ofrece un árbol hasta a 1,0 u
  del pecho y un tronco o tocón hasta a 0,55 u. El paso corto suma 0,45 u,
  y solo hacia árboles en pie.

#### 5.18.2 Reglas

1. **Una sola hacha.** El contacto sale del filo que se dibuja en 1.ª
   persona (`HandView.axeEdge`), una función pura del tiempo del tajo, el
   ojo y la mirada: la usan igual el dibujo y el golpe. En 3.ª persona el
   golpe es el mismo y el brazo del cuerpo solo lo acompaña.
2. **El tajo va a lo que apuntas.** Al hacer clic se fija el punto de la
   corteza que cruza la mira. Durante la carga (0–0,25 s), el giro y la
   altura del brazo se corrigen para que el filo pase por ese punto. Vale
   para árboles en pie, tocones y troncos caídos. A los caídos se les pega
   de arriba abajo: de lado, el filo los tocaba en el borde de la vista.
3. **Sin contacto no hay golpe.** Se quita `axeByAim` para el hacha.
4. **Cada clic que el aviso ofrece pega** (sigue la promesa de §5.17.1).
   El aviso y el tajo preguntan a la misma función si el filo llega, con
   el paso corto incluido, que ahora vale también para tocones y troncos.
   Si no llega, no hay aviso de talar. El paso es de hasta 0,5 u (y 0,15 u
   hacia atrás si estás pegado).
5. **Lo que está en medio recibe el golpe**: gana lo primero que toca. La
   hierba alta no cuenta si apuntas a un tronco.
6. **Si te alejas o giras** durante el tajo, el filo pasa de largo y suena
   al aire. Durante el corte la mano sigue al blanco hasta 0,3 u.
7. **Todo sale del punto de contacto**: muesca, astillas, sonido y el
   lugar donde el hacha se frena.
8. **Paso fijo de 1/60 s**, como hoy: el resultado es el mismo a 30 y a
   60 FPS.

#### 5.18.3 Lo que se siente

- El filo queda **clavado 0,05 s** en la corteza y rebota. Solo se detiene
  el hacha: ni el mundo, ni la cámara, ni los controles. El tajo sigue
  durando 0,65 s.
- El árbol entero **tiembla** 0,28 s, hacia el lado contrario del golpe:
  se inclina hasta ~1,2° desde la base. Es solo de dibujo y no rehace
  mallas (`TreeCutView.lean`).
- Al aire: el silbido, sin sacudida ni astillas (como hoy).

#### 5.18.4 Etapas, cada una con fotos de antes y ahora

| Etapa | Qué | Se acepta si |
|---|---|---|
| 0 | Medir hoy: a cuánto de la corteza queda el filo que se ve | tabla por especie, distancia y altura |
| 1 | Filo de la 1.ª persona como el que pega, y tajo dirigido | en el cuadro del contacto, filo a ≤ 0,02 u de la corteza |
| 2 | Quitar el golpe por cercanía; aviso y tajo con el mismo alcance | todo clic con aviso pega; sin aviso, ninguno a árbol, tocón o tronco |
| 3 | Pausa del filo y temblor del tronco | video corto para el dueño |

- **Pruebas**: las 5 especies, tocones y troncos caídos; de cerca, al
  límite y pasado el límite; mirando alto, medio y bajo; en pendiente; a
  30 y 60 FPS.
- **Costo**: ≤ 0,05 ms de CPU por cuadro, y solo mientras dura el tajo.
- **Coop**: el pedido `golpe` no cambia; ya lleva lado y altura.

- **Herramienta**: `--foto-hacha <carpeta>`. Medido en el juego
  (2026-12-27): 13 de 13 clics con aviso pegaron, de lejos ninguno, y el
  filo dibujado quedó entre 0,009 y 0,015 u de la corteza.

#### 5.18.5 Fuera de este trabajo

El pico (`picar.md`) y los golpes a animales con el hacha, que hoy usan
otras reglas. El pico se propone después, con lo aprendido aquí.

## 6. Objetos sueltos (en el suelo)

- Lo que suelta un árbol, lo que no cabe en la mochila y lo que tiras
  desde el inventario. Un objeto suelto = id, objeto, cantidad, posición
  y hora en que cayó.
- Se ven como una versión chica del ícono en 3D (troncos, piedras,
  hojas…) que gira lento y **brilla suave** (brillo en el color del
  objeto, sin luz real). Quieto no gira ni sube y baja: está apoyado
  (§6.1).
- **Imán**: ver §6.2 (los números de aquí eran del primer borrador; el
  juego usa los de §6.2). Montado no atrae (no se recoge sin querer al
  pasar volando).
- ~~No desaparecen~~ (pregunta 7). **Cambió el 2026-12-18** (pedido del
  dueño, `rendimiento.md` §9.6): sin tocarlos, a los **2 min** se funden
  y se borran, igual que los troncos talados. Se guardan al cerrar con
  la hora en que se tocaron por última vez.
- Tope de **200 objetos sueltos** en el mundo; al pasarse, los más
  viejos se juntan con el más cercano del mismo tipo (no se pierden).

### 6.1 Nada flota (2026-12-09, pedido del dueño)

«El loot… siempre debe caer, con físicas.» Cada objeto suelto que se ve
tiene su física (`resources/domain/DropFall.cs`, paso fijo de 1/120):

- **Recién soltado** sale con un impulso: hacia afuera de un lado (0,5 a
  1 u/s) y hacia arriba (1,1 a 1,6 u/s), con giro. El lado sale del id
  del objeto, así cae igual en todas las PCs.
- Cae con la gravedad (7 u/s²), **rebota** (35 %), roza (55 % de lo de
  lado por golpe) y se duerme quieto tras 0,25 s.
- El suelo es el de `surfaceRadius`: terreno, agua, el lomo de un titán
  o el piso de una obra. Se apoya con la parte de abajo de su malla.
- Lo que ya estaba (al cargar o al llegar de lejos) solo cae hasta el
  suelo, sin impulso. Lo enterrado sube.
- La posición guardada sigue siendo la que pone el anfitrión: la física
  es solo para dibujarlo.
- **Nunca nace bajo el terreno** (2026-12-10): el anfitrión sube cada
  suelto que quedaría enterrado a 0,05 u sobre el suelo real
  (`floorRadius`, con lo picado en voxels), en la misma dirección. Pasaba
  con la copa de un árbol que cae hacia la ladera: el botín nacía hasta
  1,3 u bajo tierra. Lo de arriba del suelo no se baja: cae al dibujarse.
- **El botín de la copa nace apoyado** (2026-12-18): las hojas, palos,
  resina y semillas del árbol que cae se ponen a 0,05 u del suelo real
  donde cae la copa, también si quedaban en el aire. En una ladera que
  baja, o con el abedul, nacían a 2,1–2,3 u y caían.
  `WorldAuthority.onFloor`.

### 6.2 Recoger siempre al pasar por encima (2026-12-09, pedido del dueño)

«Los objetos a veces no los puedo agarrar, como que quedan ahí, paso
por encima y no los puedo agarrar.»

- **La causa**: el imán medía contra la posición que puso el anfitrión
  (lo de la copa sale a ~0,7 del alto del árbol, en el aire), pero con
  §6.1 el objeto se ve donde **cayó**, a veces a más de 1 u. Parado
  encima de lo que se veía, la cuenta seguía lejos. Además pedía estar
  apoyado (un salto o una pendiente lo cortaban) y medía al centro del
  cuerpo.
- **Ahora** (`resources/domain/DropMagnet.cs`, `DropMagnet`): se mide
  desde **donde se ve** el objeto (`CampView.dropShownAt`, la física de
  §6.1; si no se dibuja, la del anfitrión) hasta el **cuerpo** del
  viajero, un segmento de los pies (4 cm bajo el suelo, por las
  pendientes) al pecho. A **0,6 u** empieza a volar hacia el pecho; a
  **0,3 u** se recoge. Basta estar a pie (en el aire, saltando o en una
  pendiente también), no dormido y con lugar en la mochila. Lo que
  rueda, lo que está en una pendiente y lo medio enterrado se recogen
  igual.
- La E y el contorno también apuntan a donde se ve el objeto.
- La posición guardada no cambia (la del anfitrión): el pedido
  `recoger` va por id y el anfitrión solo mira que exista.

**Lo que sueltas se queda** (2026-12-30, pedido del dueño): cae 0,35 u adelante y el imán no lo toca hasta
que te alejas 1 u de ahí (`OwnDrops`). Al volver, se recoge.

## 7. Crafteo, fogata, antorcha, lecho y colocar

### 7.1 Recetas de la fase 3

Datos en `inventory/domain/recipe_catalog.dart` (ingredientes, estación,
resultado, cantidad, cómo se aprende), probados con tests.

| Receta | Ingredientes | Dónde | Se aprende al recoger |
|---|---|---|---|
| Hacha de piedra | 3 palo · 2 pedernal · 2 fibra | A mano | pedernal |
| Cuerda | 3 fibra | A mano | fibra |
| Antorcha | 1 palo · 2 fibra | A mano | palo o fibra |
| Fogata | 5 piedra · 3 madera | A mano | madera o piedra |
| Lecho (cama) | 4 madera · 10 hoja · 2 cuerda | A mano o junto a una fogata | hoja |

Del combate (`combate.md` §5.1 y §6), también **a mano** y con lo que
hay en cualquier bosque: **flechas ×8** (1 palo · 1 pedernal), **peto
de corteza** (4 madera · 4 fibra), **colmillo** (2 hueso · 1 cuerda),
**pluma ligera** (3 pluma · 1 cuerda) y **brote** (6 hoja · 1 resina).

**Arranque** sin nada: ramas sueltas (palos) + guijarros (piedra y
pedernal) + matas (fibra) → hacha → talar → madera, hojas, resina →
fogata, antorcha, lecho. Unos 5–8 min de juego tranquilo.

La antorcha no pide resina (pregunta 4, aprobada): la primera noche no
depende de talar un pino. La resina sirve para prenderla sola al salir
del agua.

### 7.2 Cómo se craftea (UI en §8)

- Las recetas aparecen **solo cuando se conocen**. Se aprenden al
  recoger por primera vez cualquiera de los objetos de la columna; las
  aldeas y el Códice darán otras después.
- Cada receta muestra ingredientes con **tengo / necesito**, en tinta
  oscura si alcanza y gris si falta, y su estación. «A mano» siempre se
  puede; «junto a una fogata» pide una a menos de **4 u**.
- **Clic** fabrica 1 al instante; **mantener clic** fabrica una más
  cada 0,25 s mientras alcance. Lo fabricado entra con la regla de
  §4.2 (si no cabe, cae al suelo junto al jugador).
- Fabricar es **local**: no pasa por el anfitrión (el inventario es
  tuyo, §10).
- **Lo de estación no se fabrica en el Tab** (`estaciones.md` §2, desde
  el 2026-12-10). Lo de la mesa de trabajo, el horno, la mesa de
  cantero, el telar y el yunque se lista con «Se encarga en …» y se
  encarga con E en la estación, a su cola. El Tab hace al instante lo de
  a mano y lo de la fogata.

### 7.3 Antorcha

- Va en la **mano izquierda** y **no ocupa la barra para usarse**:
  **T** (control: **cruceta ↑**) la prende o la guarda si tienes al
  menos una en el inventario. La mano derecha sigue con lo de la barra.
- **También desde la barra** (pedido del dueño, 2026-12-06: «la elijo en
  la barra de herramientas y no hace nada»): con la antorcha elegida,
  **clic** (control: **RT**) la prende o la guarda, igual que la T.
  Al elegirla, **sobre la barra** sale un momento (2,2 s, con fundido)
  **«Antorcha · Clic / T: prender»** (o «guardar»). Nunca bajo la mira
  ni volando (revisión del 2026-12-07: quedaba fija en el centro todo el
  tiempo, también en vuelo). Lo mismo con cualquier casilla: su nombre
  sale un momento sobre la barra al elegirla, solo a pie.
- La **primera vez** que una antorcha entra a la mochila (fabricada o
  recogida), un aviso: **«Antorcha: T la prende; alumbra de noche»**.
  Se guarda que ya se avisó (`avisoAntorcha` en el jugador).
- Montado, la mano libre se agarra del cuello del ave (IK) y la
  antorcha va en la otra: con antorcha, montado no hay herramienta.
- **Pose** (arreglo del 2026-12-06: iba horizontal, hacia atrás, con el
  brazo estirado): codo doblado (hombro −0,35 rad adelante y 0,3 al
  costado, codo −1,6), la mano a la altura del pecho y al costado. La
  antorcha va **siempre derecha, con la llama arriba**: cada cuadro se
  orienta en el mundo (el arriba del planeta) y se pasa al espacio del
  codo, así no depende de la pose de caminar de `TravelerModel.cs`.
  La mano la toma a un cuarto del palo. Al caminar, hombro y codo se
  mecen con el paso (±0,1 rad) y la antorcha se inclina ±0,12 rad hacia
  adelante y atrás.
- **Sombra falsa del viajero** (pedido del dueño: «que mi personaje
  genere sombra»): una sombra de punto de verdad (mapa cúbico) no entra
  en el presupuesto. Se dibuja una **mancha oscura suave** pegada al
  terreno, desde los pies hacia el lado contrario a la llama; se estira
  cuanto más de lado y más baja está la llama (0,08–0,26 u de largo,
  0,055 de ancho). Solo **a pie, con la antorcha prendida y de noche**
  (su alfa es 0,5 × noche), con fundido. 1 draw, se rearma a lo sumo 30
  veces por segundo. Cuevas: cuando haya un dato de «está oscuro aquí»
  (hoy no existe), la misma regla.
- **Que se vea de día** (pedido del dueño, 2026-12-06: «la llama casi no
  se ve»): llama un 45 % más grande, 42 cartas por segundo, color más
  brillante que el blanco (×1,6 de noche, ×2,2 de día; el bloom la abre)
  y un **halo** suave de cara a la cámara (radio 0,11 u, alfa 0,38 de
  día y 0,55 de noche, titila), 1 draw.
- **Llama procedural**: 3 capas de cartas que miran a la cámara
  (núcleo amarillo blanco, cuerpo naranja, punta roja) deformadas con
  ruido que sube; se **inclinan** con `−velocidad + viento` (hasta 60°)
  y se estiran con la velocidad. 20 chispas vivas como máximo.
- **Luz local** (§9.2): una **luz puntual de verdad** en la llama,
  alcance 6 u, color (1,0; 0,62; 0,3), intensidad 5 de noche y 2,5 de
  día (el sol es 5,8), que titila con dos senos (±12 %, 6–9 Hz).
  Alumbra el terreno, el pasto, los árboles, al viajero y al ave.
- **Se apaga al bucear** (bocanada de vapor, 12 partículas) y se
  **vuelve a prender en una fogata** (acercarse a < 2 u con la antorcha
  guardada y apretar T) o sola al salir del agua si llevas resina
  (gasta 1). Sin durabilidad.
- El arco (fase 6) la guardará al tensar; se deja dicho.

### 7.4 Colocar (fogata y lecho)

- Elegir en la barra un colocable entra el **modo colocar**: una vista
  **fantasma** va 0,6 u delante del viajero (§15), apoyada en el terreno y
  alineada con su normal; **verde** si se puede, **roja** si no (pendiente
  > 0,45, agua, choca con un árbol, roca o jugador, o a menos de 2 u de
  otra pieza; ver §15).
- **Rueda** (o **LB/RB** con la cruceta ↓ apretada) gira de a 15°.
  **Clic** coloca (gasta 1, polvo y fundido de escala 0,3 s), **clic
  derecho / B** cancela.
- **Desarmar**: mirar la pieza y **mantener E 1 s** devuelve todos los
  materiales. Lo puede hacer cualquiera de la sala (todos editan,
  §9.8 del paraguas).
- Sin bases en esta fase: fogata y lecho se colocan **en cualquier
  lado**. Tope de **40 fogatas y 20 lechos por mundo** (memoria y
  guardado); al pasarse, el aviso lo dice y no deja colocar.

### 7.5 Fogata

- Siempre prendida (sin leña, pregunta 5). Fuego como la antorcha pero
  más grande (5 capas, 40 chispas), **humo** que sube y se tuerce con
  el viento (30 partículas grandes, alfa bajo), **brasas** que brillan
  en la base y piedras en círculo.
- **Luz local**: radio 10 u, más cálida y titilante.
- **Descansar**: mantener **E 1 s** junto a ella (< 2 u) sienta al
  viajero (piernas cruzadas, manos al fuego, procedural). Sentado:
  recupera vida 3× más rápido. Cualquier movimiento lo levanta. (Hasta
  el 2026-12-13, a los 3 s la fogata pasaba a ser tu punto de
  reaparición; ahora se fija con R, §9.4.)
- **Menú de la fogata** (E corto): «Descansar», «Fijar reaparición
  aquí», «Prender antorcha», «Desarmar». Cocinar e incubar llegan en
  otras fases.
- La fogata no es base todavía (§9.5 del paraguas, fase 9). Sus datos
  ya dejan lugar para el radio de base.

### 7.6 Lecho (cama)

- Un lecho de hojas sobre un marco de madera, bajito, colocable en
  cualquier lado (sin base, pregunta 1).
- **E** sobre él: el viajero se acuesta (procedural: se sienta y se
  recuesta en 0,8 s, brazos al pecho). Acostado, el lecho pasa a ser tu
  **punto de reaparición** y **pides dormir** (§9.3). E otra vez o
  moverte te levanta.
- De día se puede acostar (reaparición), pero no pasa la hora (aviso
  «Solo se puede dormir de noche»).

## 8. UI

### 8.1 Estilo

> Desde el 2026-12-06 el estilo de toda la UI lo manda [`ui.md`](ui.md)
> (tokens en `src/Core/Ui/`). Esta sección queda como origen.

Cuaderno de viaje (§21.4 del paraguas): papel crema (0,96; 0,92; 0,82)
con 92 % de opacidad, tinta marrón oscura (0,24; 0,18; 0,12), bordes
de línea suave dibujados con un trazo levemente irregular, letra grande
(16 px mínimo a 1080p, escalada con la resolución). Casillas como
recuadros de tinta con esquinas redondeadas; la elegida, con un halo
dorado. Nada de paneles oscuros, neón, sombras grandes ni desenfoques.

### 8.2 Pantallas

- **Jugando**: barra abajo al centro (8 casillas de 52 px a 1080p,
  cantidad abajo a la derecha de cada una), arco de vida junto a la mira
  (ya existe), aviso del objetivo bajo la mira (§5.1) y avisos cortos
  arriba al centro («Receta nueva: hacha de piedra», «Mochila llena»),
  que se apilan (máx 4) y se desvanecen en 2,5 s.
- **Avisos de botín** (aprobado por pedido del dueño, 2026-12-06: «tiene
  que salir alguna notificación de las cosas que voy looteando»): cada
  vez que algo **entra a la mochila** sale un aviso **abajo a la
  izquierda**, al estilo de los juegos de supervivencia. La pila empieza
  **12 px encima de las barras y el equipo** (medidos cada cuadro), sin
  encimarse con ellos:
  - Ícono del objeto, «**+N Nombre**» y, más tenue, **el total** que
    llevas («+3 Madera  ·  12»).
  - Entra con fundido y un deslizamiento corto (0,25 s), se queda
    **3 s** y se va con fundido (0,4 s). Nada aparece ni se va de golpe.
  - **El mismo objeto seguido se suma** al aviso que ya está («+3
    Madera» → «+5 Madera»), con un pulso corto, y reinicia sus 3 s; no
    se duplica.
  - **Máximo 5 a la vez**: si llega un sexto, el más viejo se va con un
    fundido rápido (0,2 s). Los nuevos se apilan abajo.
  - Cuenta todo lo que entra por `Inventory.add`: recoger, talar, cazar,
    pescar, trampas, cofres y alforjas, lo que deja una pelea y lo
    fabricado. No cuentan las plumas de los santuarios (no van a la
    mochila) ni mover cosas dentro de la mochila.
  - Antes iba como «+3 madera» entre los avisos de arriba al centro: se
    perdía entre los demás avisos, duraba 2,5 s y lo que salía de cofres,
    alforjas y peleas no avisaba.
- **Inventario + crafteo (Tab)**: a la izquierda la cuadrícula 8 × 5
  (fila de arriba marcada como barra); a la derecha el crafteo: pestañas
  por grupo (herramientas, luz y fuego, materiales, descanso; las de
  construcción, comida, monturas y viaje aparecen cuando tengan
  recetas), lista de recetas y el detalle de la elegida con botón
  «Fabricar». El mundo sigue dibujándose detrás, y **el juego no se
  pausa** (es coop): el viajero se queda quieto.
- **Menú de la fogata** y **del lecho**: un círculo de 2–4 opciones
  junto a la mira (rueda radial), no una ventana.

### 8.3 Controles

| Acción | Teclado y mouse | Control |
|---|---|---|
| Abrir / cerrar inventario | **Tab** (Esc también cierra) | **Y** fuera de carrera (ver §15) |
| Elegir casilla de la barra | **1–8**, rueda (a pie) | **Cruceta ← / →** (ver §15) |
| Usar lo de la mano | Clic izquierdo | **RT** |
| Recoger / interactuar (solo el objetivo, §5.1) | **E** (mantener: arrancar, desarmar, descansar) | **X** |
| Antorcha | **T** | **Cruceta ↑** |
| Comer lo de la mano | Clic izquierdo | RT |
| En el inventario: tomar / soltar pila | Clic izquierdo (arrastrar también) | **A** |
| … partir la pila a la mitad | Clic derecho | **X** |
| … mover rápido barra ↔ mochila | Mayús + clic | **Y** |
| … tirar al suelo | Arrastrar fuera / **Q** | **cruceta ↓** |
| … ordenar | **R** | **stick derecho (clic)** |
| … ir al crafteo y volver | Mouse | **LT / RT** cambian de panel |
| … fabricar (mantener: varias) | Clic en «Fabricar» | **A** (mantener) |
| Cerrar | Tab / Esc | **B** |

**E y X con un solo objetivo** (§5.1): actúan solo sobre lo que tiene el
brillo de borde y el aviso «E …» bajo la mira. Sin objetivo a su alcance,
montan el ave si está a ≤ 2 u o la llaman si está lejos.

Con el control, el foco se mueve por casillas y recetas con el stick
izquierdo o la cruceta (repetición a 0,18 s), y la casilla con foco se
resalta igual que con el mouse. Al abrir el inventario se **suelta el
mouse**; al cerrarlo vuelve a capturarse si estaba capturado.

**Teclas que cambian** (pregunta 3):

- **Tab** hoy alterna la vista del planeta: pasa a **M** (mapa).
- **T** hoy adelanta una hora (prueba): pasa a **Mayús + T**.
- **B** hoy cambia de ave (prueba): pasa a **Mayús + B** (la B queda
  para el menú de construcción de la fase 9).
- **LB / RB** hoy son palmada y carrera nueva: solo **durante una
  carrera** hacen eso; fuera de carrera recorren la barra. La carrera
  nueva pasa a **Back mantenido**.
- **R** hoy reaparece en el prado (prueba): pasa a **Mayús + R** (con el
  inventario abierto R ordena).

### 8.4 Íconos

Revisión del 2026-12-07: también pico, martillo, azada, regadera,
espada, lanza, maza, arco, flecha, dardo, jaula, balde (vacío y con
agua) y las semillas. Lo que no tenga dibujo propio sale como una mancha
de acuarela del color de su nombre con su inicial, nunca «?».

Dibujados **una vez** al iniciar, de forma procedural, en un atlas
`ui.Image` de 1024 × 1024 (casillas de 64 px): madera (tronco cortado
con anillos), palo, hoja, fibra (manojo), piedra, pedernal (con
brillo), resina (gota ámbar), cuerda, baya, hacha, antorcha, fogata,
lecho. Trazo de tinta + relleno de acuarela plana (2–3 tonos). Se dibujan
con `drawAtlas` / `drawImageRect` desde ese atlas: ninguna imagen se
carga de disco.

## 9. Noche, luces locales, dormir y reaparición

### 9.1 La noche

- Un día dura 24 min (`DayCycle`, `lighting.md`). **Noche** = el sol a
  menos de −3° del horizonte local (≈ 19:30 a 5:30, ~10 min reales).
  Ya está la luna y la noche legible de `lighting.md`; esta fase no
  cambia el cielo.
- Lo nuevo de noche en la fase 3: las **luces locales** (fogatas y
  antorchas) importan, se puede **dormir**, y el HUD muestra la hora
  como un pequeño sol / luna sobre la barra solo al abrir el inventario.
- Más criaturas y las que atacan llegan en las fases 5–6 (§9.6 del
  paraguas); `camp/domain/Night.cs` expone `isNight(up, t)` y
  `nightFactor` (0..1, con transición de 20 min de juego ≈ 20 s reales)
  para que lo usen.

### 9.2 Luces locales (fogatas y antorchas)

**Luces puntuales de verdad** (pedido del dueño, 2026-12-06: «la
antorcha no genera luz, tiene que generar luz»). Reemplazan a los
charcos de luz (discos pegados al suelo) de la antorcha y las fogatas.

- Son las `PointLight` del motor (`flutter_scene`), en vez de un bloque
  de uniformes propio: el motor ya las reparte por objeto (las descarta
  donde no llegan) y así alumbran también al **viajero, el ave y las
  criaturas** (materiales PBR) sin tocar sus materiales.
- Hasta **4 luces** a la vez en Baja, 8 en Media y 12 en Alta
  (`LocalLightPicker`, desde 2026-12-13 con las plantas de luz, los
  enjambres y las criaturas que brillan: `lighting.md`, «Luz de
  verdad»): las de mayor `peso / distancia²` a la cámara. Cuando una entra o sale del
  grupo, su intensidad hace **fundido** de 0,5 s; si se apaga (guardar
  la antorcha), se apaga con fundido en su lugar.
- En los materiales del mundo (terreno, pasto, pasto en losas, follaje,
  escenografía, impostores; las cuevas de voxels usan la luz del motor
  tal cual), el gancho `Light()` atiende las luces locales aparte: solo
  difusa, **envuelta** (alumbra suave también de costado: pasto 1,0,
  follaje 0,8, impostor 0,6, rocas 0,4, terreno 0,3), sin cel, sin
  sombra de nube y sin especular. Lo demás (acuarela, papel, `wet`,
  pasto de noche) queda igual y se aplica encima, en `Composite()`.
- **Caída**: la del motor, `ventana² / max(d, 0,35)^0,5` con
  `ventana = 1 − (d/alcance)⁴`: baja suave con la distancia (no es un
  foco parejo) y llega a 0 en el alcance sin escalón. El radio de la
  fuente (0,35 u) evita que pegado a la llama se queme.
- **Números**: antorcha alcance 6 u, intensidad 5 de noche y 2,5 de día;
  fogata alcance 8 u, 7 de noche y 3 de día (el sol de día es 5,8 y la
  luna 1,7). Entre día y noche se mezcla con el factor de noche.
  Cuevas: con techo de roca (`WorldGame.cover`) alumbran como de noche
  (`CampController.darkness`, 2026-12-13).
- Sin sombras de estas luces (mapa cúbico: fuera del presupuesto). La
  sombra del viajero con la antorcha es la falsa de §7.3.
- Presupuesto: ≤ 0,3 ms de GPU en Alta (lo mide el dueño en release).
- El charco pegado al suelo (`GroundDecalMesh`) queda solo para el plato
  de ver de noche (fase 8).
- Coop: las antorchas de los demás también alumbran (su estado viaja en
  el snapshot, §10).

### 9.3 Dormir

- Solo de noche, acostado en un lecho.
- **Solo**: apenas te acuestas empieza un fundido a negro suave de 1,5
  s, la hora avanza hasta las **6:00 locales** de tu lugar, y vuelve la
  imagen en 2,5 s (≈ 5 s en total, §9.6 del paraguas). El salto de hora
  se hace con la pantalla negra (el cielo no gira a la vista).
- **Coop**: cada uno avisa si está acostado. Si **todos** los de la sala
  lo están, el anfitrión adelanta la hora (a las 6:00 en el lugar del
  anfitrión) y la manda como hoy (`world_clock_sync`, con un salto
  marcado como «dormir» para que los invitados lo hagan también con el
  fundido y no con la corrección lenta). Si falta alguien, a los demás
  les aparece un aviso suave «Nico quiere dormir (1 de 2)», sin
  obligar a nadie.
- Despiertas con la vida llena.

### 9.4 Punto de reaparición

- Es **el último** de: el lecho donde te acostaste o la fogata que
  fijaste con «Fijar reaparición aquí».
- **Fijar** (2026-12-13, pedido del dueño): mirando una fogata (el
  aviso de la mira), **R** la fija. El aviso de la fogata dice
  «E  Descansar  ·  R  Fijar reaparición  ·  Mantén E  Desarmar»; si ya
  es tu punto, la R no sale (los avisos solo muestran acciones con tecla,
  `ui.md` §12). Al fijarla sale arriba la confirmación «Reaparecerás aquí
  · si te quedas sin vida vuelves a esta fogata». Descansar ya no la fija sola
  (antes, a los 3 s sentado): así manda la que elegiste.
- Si esa fogata o lecho se desarma (o lo desarma un amigo), vuelve al
  anterior que siga en pie; si no queda ninguno, al prado inicial.
  Se guarda la lista de los últimos 5.
- **Sin vida** (§14.1): el blanco que ya existe y **despiertas sentado
  junto a la fogata** (o acostado en el lecho), a 1,2 u, mirando al
  fuego, con tu ave al lado. No pierdes nada.
- **Al abrir el juego**: apareces en tu punto de reaparición del mundo
  (pregunta 9 del paraguas, ya aprobada).
- La lógica es Dart puro (`camp/domain/Respawn.cs`) y se prueba sola;
  `WorldGame.cs` solo cambia `_spawn()` para preguntarle.

## 10. Guardado y coop

### 10.1 Qué es de quién

| Estado | Quién manda | Dónde se guarda |
|---|---|---|
| Inventario, recetas conocidas, casilla elegida, antorcha prendida | Tú | Tu PC (archivo del jugador) |
| Punto de reaparición (por mundo) | Tú | Tu PC, por semilla de mundo |
| Árboles golpeados, caídos, troncos, tocones, rebrotes, nodos tomados, objetos sueltos, fogatas y lechos | **Anfitrión** | PC del anfitrión, por semilla |
| Hora del mundo (y el salto de dormir) | Anfitrión | Como hoy |
| Acostado, antorcha prendida, golpe en curso | Tú | Tu snapshot (para que los demás lo vean) |

### 10.2 Cambios del mundo

`resources/domain/WorldChanges.cs`: una lista de **cambios sobre la
semilla**, cada uno con número de orden del anfitrión (`seq`) y hora del
mundo:

- `golpe(nodo, lado, daño)` → el anfitrión suma; al llegar al tope
  emite `caida(nodo, dirección)`.
- `tronco(id, forma, pose)` (al dormirse) · `parte(id, …)` ·
  `madera(id)` (se deshizo).
- `tomado(nodo)` (rama, guijarro, mata, bayas, arbusto) — el regreso se
  calcula con la hora.
- `toconRoto(nodo)`.
- `picar(nodo, lado)` · `roca(nodo)` (las piedras del mundo, §5.12).
- `suelto(id, objeto, cantidad, pos, hora)` · `recogido(id, jugador)`.
- `colocado(id, tipo, pos, giro, autor)` · `desarmado(id)`.

Reglas:

- **Solo el anfitrión escribe** la lista. Los invitados mandan pedidos
  (`pedir golpe`, `pedir tomar`, `pedir colocar`…) y el anfitrión los
  valida (el nodo existe, no lo tomó otro, el lugar sirve) y emite el
  cambio a todos, incluido quien lo pidió. **El primero que llega,
  gana**; al segundo le llega «ya no está» y su animación termina sin
  premio (no se pierde nada).
- Para que no se sienta lento, el invitado **muestra al instante** la
  animación, las astillas y la muesca; el premio entra al inventario
  cuando llega la confirmación (~50–150 ms). Si el anfitrión lo
  rechaza, la muesca local se deshace con fundido.
- **La caída se simula en cada PC** desde los mismos datos (dirección,
  semilla, terreno igual), a paso fijo. Al dormirse, el anfitrión manda
  la pose final y cada PC lleva su tronco hacia ella en 0,5 s si
  difiere (casi nunca se nota).
- **Recoger un objeto suelto** pasa por el anfitrión (el imán lo atrae
  en todas las PCs; entra a quien confirmó).
- **Al entrar** a la sala, el anfitrión manda la lista entera comprimida
  (se compacta: un nodo con muchos cambios queda en su último estado;
  los tomados que ya volvieron se borran). Después, cambio por cambio.
- Mensajes nuevos de `CoopSession` dentro de `{'t': 'juego'}` con un
  campo `'k': 'mundo'`, sin tocar el protocolo actual.
- **Si el anfitrión se va**, cada uno sigue con su copia y la guarda
  como su propio mundo (como hoy, §15 del paraguas).
- Ancho de banda: un golpe ≈ 24 bytes; aun con 4 jugadores talando a la
  vez, < 1 KB/s.

### 10.3 Archivos

En `%APPDATA%\alas_del_reino\` (formato JSON con `version`, escritura
atómica: archivo temporal y renombrar; se guarda al cambiar algo, como
mucho cada 5 s, y al cerrar):

- `jugador.json`: inventario, recetas conocidas, casilla elegida.
  **Se coordina con `progreso.json`** de la sesión de plumas y
  santuarios (`src/Features/Loop/`): propuesta en la pregunta 8.
- `mundos/<semilla>/cambios.json`: los cambios del mundo (solo los
  escribe quien es anfitrión o juega solo).
- `mundos/<semilla>/reaparicion.json`: tus puntos de reaparición en ese
  mundo.

Tamaño esperado: < 200 KB después de horas de juego (los cambios se
compactan al guardar).

## 11. Rendimiento

Meta: 60 FPS en GTX 1060 medidos en release (`flutter build windows
--release`, modo `--medir` de `rendimiento.md`), en dos escenas: (a) de
día en un bosque talando con 3 árboles cayendo a la vez y 600
partículas; (b) de noche con 4 fogatas y la antorcha, con el inventario
abierto.

**CPU** (hilo principal, por cuadro):

| Parte | ms |
|---|---|
| Buscar el nodo apuntado (rejilla por parche, ≤ 60 nodos revisados) | 0,05 |
| Física de troncos (≤ 6 despiertos, cápsulas) | 0,3 |
| Partículas (≤ 600, un buffer instanciado) | 0,3 |
| Objetos sueltos (≤ 200, imán solo los cercanos) | 0,05 |
| Cambios del mundo y presencia de nodos (solo al cambiar `revision`) | 0,05 |
| HUD jugando / inventario abierto | 0,5 / 1,0 (§21.5 del paraguas) |

- **Cómo se cumple** (2026-12-06, tras medir la vuelta «recursos» en
  0,92–1,21 ms p95; meta ≤ 0,5 ms p95 con la fauna): la E mira solo las
  celdas de 4 u cerca del jugador (`PointGrid`, armada en `_scan`, no en
  cada cuadro) y los tocones cercanos de `_scan`; `_scan` se rehace al
  moverse a lo sumo 10 veces por segundo (volando rápido era en cada
  cuadro); las luces locales salen de una pasada (las mejores 4, sin
  ordenar listas) con pedidos reusados, y el brillo de borde no reserva
  memoria por cuadro.

**GPU**:

| Parte | ms | Sale de |
|---|---|---|
| Fuego, humo, partículas, troncos, objetos sueltos | 0,5 | «Criaturas, zona de pelea, efectos, fuego» (1,0) |
| Luces locales en los materiales (4 luces, solo difusa) | 0,3 | Margen (1,0 → 0,7) |
| Ramas, guijarros y matas (instanciados, con la escenografía) | 0,2 | «Hierba y árboles» (2,5) |
| HUD | ≤ 0,5 | Ya contado en §17 del paraguas |

- Ramas, guijarros y matas: se dibujan a < 60 u con **fundido por
  dithering** al entrar y salir (nada aparece de golpe), un draw call
  por tipo.
- Partículas: un draw call por material; sin luces ni sombras propias.
- La UI sigue §21.5 del paraguas: `ValueListenable` por pieza,
  `RepaintBoundary`, sin `BackdropFilter`, listas bajo demanda, íconos
  de un atlas. Hay una opción oculta (F10) para apagar el HUD y
  comparar.
- Si un caso baja de 60, primero se recortan partículas y hojas de la
  copa, después las luces (de 4 a 2).

## 12. Pruebas

`flutter test` (Dart puro, sin ventana):

- Inventario: apilar, partir, mover, ordenar, mochila llena (cae al
  suelo), herramientas de a 1, id desconocido se conserva.
- Recetas: ingredientes, conocer al recoger, fogata cerca o no,
  fabricar varias, lo que no cabe cae al suelo.
- Tala: golpes por tamaño, grietas y su madera quitada, las grietas se
  cierran a los 60 s, dirección de caída hacia el lado cortado, bisagra
  que termina en el suelo, cápsula que se duerme, partir en troncos y
  madera, rebrote a los 2 días y crecimiento, tocón roto no vuelve.
- Reaparición de nodos por tiempo.
- Cambios del mundo: el primero gana, compactar, serializar ida y
  vuelta, invitado que reproduce la lista llega al mismo estado.
- Dormir: solo y en sala (todos acostados; uno no), salto a las 6:00.
- Reaparición: último lugar, cae al anterior si se desarma, prado si no
  queda nada.
- Física: el tronco a paso fijo da lo mismo a 30, 60 y 144 FPS.
- UI: un test de widget por pantalla (abre, navega con teclas, fabrica).

`flutter analyze` limpio. Medición en release (§11), preguntando antes
al dueño si se puede abrir el juego.

## 13. Orden de trabajo (dentro de la fase)

1. Dominio puro: catálogo, inventario, recetas, nodos, cambios del
   mundo, tala, reaparición, noche, dormir (con tests).
2. Adaptador mínimo de nodos sobre la escenografía actual + ramas,
   guijarros y matas.
3. Barra, inventario y crafteo (UI) con teclado, mouse y control.
4. Tala con animación, muesca, caída, troncos, partículas.
5. Fogata, antorcha, lecho, luces locales, colocar.
6. Dormir, reaparición, guardado.
7. Coop (cambios del mundo por la sala).
8. Medición en release y notas.

## 14. Preguntas al dueño (con mi recomendación)

1. **Cama sin base**: el paraguas dice que la cama «se construye en tu
   base», pero las bases llegan en la fase 9. Propongo un **lecho de
   hojas** crafteable a mano y colocable donde quieras; en la fase 9
   se suman camas de base más bonitas. Recomiendo sí.
2. **Fibra**: de **matas de pasto alto** visibles (nodos propios) en
   vez de cortar la hierba instanciada de `grass_v2`. No ata esta fase
   a la hierba y se ve claro qué se puede tomar. Cortar la hierba común
   queda como efecto para después. Recomiendo matas.
3. **Teclas** (§8.3): Tab pasa a ser el inventario (la vista del
   planeta va a M), T la antorcha (la hora de prueba a Mayús+T), las
   teclas de prueba B y R con Mayús, y LB/RB recorren la barra fuera de
   las carreras. Recomiendo sí.
4. **Antorcha con resina** (hay que talar un pino antes de la primera
   noche) **o sin resina** (1 palo + 2 fibra, más fácil). Recomiendo
   **sin resina** para la primera; la resina queda para volver a
   prenderla sola al salir del agua.
5. **Fogata sin leña**: siempre prendida, sin combustible (chill).
   Recomiendo sí.
6. **Recursos que vuelven** (§2): ramas, guijarros, matas, bayas y
   arbustos en 1 día; árboles rebrotan del tocón en 2–3 días; el tocón
   roto no vuelve. Recomiendo sí.
7. **Objetos sueltos compartidos** en coop (los de un árbol los puede
   tomar cualquiera; el anfitrión decide quién llegó primero) y que
   duren 10 min como dice el paraguas. Alternativa más chill: que **no
   desaparezcan nunca** (con el tope de 200 que junta los viejos).
   Recomiendo **que no desaparezcan** (nadie pierde cosas por ir a
   buscar más).
8. **Guardado**: un archivo por sistema (`jugador.json` con
   inventario y recetas, y por mundo `cambios.json` y
   `reaparicion.json`), sin mezclar con `progreso.json` de plumas y
   santuarios, para que dos sistemas no se pisen al escribir. Si la
   sesión de plumas ya armó un formato común, me sumo a ese.
   Recomiendo archivos separados.
9. **Juego sin pausa con el inventario abierto** (es coop): el viajero
   queda quieto pero el mundo sigue. Recomiendo sí.
10. **Daño del tronco que cae**: ninguno (te empuja). Recomiendo
    ninguno (chill).

## 15. Decisiones al implementar (2026-12-05)

Lo que cambió al programar, por escala del viajero (0,2 u), por no tocar
archivos de otras fases o por la regla «si una duda bloquea, la opción
más simple». Manda sobre lo de arriba donde lo contradiga.

- **Escala**: colocar a 0,6 u delante (alcance 0,3–1,2 u), separación
  mínima entre piezas 0,5 u (`PlaceRules`). Charco de luz de la fogata
  2,5 u de radio y de la antorcha 1,4 u. El imán de sueltos atrae desde
  0,4 u y recoge a 0,25 u (solo a pie).
- **Golpes para derribar**: `5 + 75·(r − 0,07)`, entre 5 y 15, con `r`
  el radio del tronco en unidades del mundo.
- **Luces locales**: en vez de luces puntuales en el shader (archivos
  compartidos de la escena) se dibujan **charcos de luz**: discos sin
  luz con alfa, pegados al terreno (fogata) o planos bajo el jugador
  (antorcha), que titilan y se notan más de noche. **Reemplazado el
  2026-12-06** por luces puntuales de verdad (§9.2).
- **Antorchas de otros jugadores**: todavía no se ven prendidas (solo
  la propia). Pendiente para el coop de la fase 7.
- **Control**: Y abre el inventario fuera de carrera (en carrera sigue
  siendo el poder); la cruceta ← / → recorre la barra (LB / RB siguen
  siendo de la carrera); RT usa lo de la mano; cruceta ↑ antorcha; X
  recoge y, mantenida, arranca o desarma; B cancela colocar o cierra el
  inventario.
- **Menús radiales** de fogata y lecho: no se hicieron. E corto sobre la
  fogata **sienta** (a los 3 s fija la reaparición) y sobre el lecho
  **acuesta**; mantener E 1 s **desarma** (devuelve la pieza, no sus
  materiales sueltos).
- **Árboles y arbustos** salen de `sceneryObjects` de la escenografía
  v2 (`scenery_v2.md` §8), con el mismo id, parche a parche en un
  isolate (`SceneryTreeSource`). Lo talado se le avisa con
  `SceneryRenderer.presence` (`SceneryPresence.scaleOf`: 1 entero, 0
  talado o tocón, entre 0 y 1 rebrotando); la escenografía quita su
  dibujo y su choque, y el tocón lo pinta esta fase. La revisión sube con
  cada cambio del mundo y cada 5 s mientras algo rebrota (el choque del
  que rebrota queda entero; el tocón no tiene choque). Las piedras
  grandes no son recurso en esta fase.
- **Ramas, guijarros y matas** salen de una rejilla propia por bioma
  (celdas de 3,2 u, trozos de 16 × 16 armados en un isolate), no al pie
  de cada árbol.
- **Reloj del mundo**: la tala y el rebrote usan su propio reloj
  (`edad`, guardado en `cambios.json`), porque el del cielo vuelve a 0
  al abrir el juego. En coop manda el del anfitrión (`f3edad` cada
  10 s); dormir adelanta los dos relojes lo mismo.
- **Mensajes del coop** (por `sendGame`): `f3pedido` (invitado →
  anfitrión), `f3cambios` (anfitrión → todos), `f3hola` / `f3mundo`
  (estado completo al entrar), `f3cama` (acostado o no), `f3dormir`
  (pasa la noche) y `f3edad`. El invitado no guarda el mundo.
- **Inventario**: la clase es mutable (más simple para la UI y el
  guardado); las pruebas cubren sus reglas.
- **Comer** bayas no hace nada todavía (solo el aviso), como dice §4.3.
- **Presupuesto de FPS (2026-12-05, tras juntar las fases 2–5)**: tope
  de la fase 3 ≤ 15 draws en la escena, ≤ 8 en sombra, 0 en el reflejo
  y lógica ≤ 0,3 ms. Todo lo que se repite va instanciado: nodos chicos
  (4 tandas), troncos y tocones (1), muescas (1), sueltos (1 por tipo de
  objeto), fogatas (1), lechos (1), charcos de luz con la antorcha (1) y
  partículas (2); una tanda sin instancias se esconde. Solo troncos,
  tocones, fogatas y lechos hacen sombra (≤ 3). Nada entra al reflejo
  (capa `RenderLayers.clouds`, la que el reflejo ya excluye). Apuntar se
  recalcula a 20 Hz y las partículas no reservan memoria por cuadro.

### 5.22 La piedra que recoges es la que desaparece (2026-12-30, dueño)

Recogías una piedra, te la daba y seguía en el suelo. El id de lo suelto
(`NodeIds`) usa 62 bits y al aplicar un cambio pasaba por un decimal, que guarda 53:
quedaba marcada otra piedra, que no existe. **Un id nunca pasa por un decimal**:
se lee con `D.Whole`, y así en todos los cambios (ramas, matas, obras, granja,
criaturas, titanes).

### 5.23 La piedra partida no deja su choque (2026-12-30, dueño)

Picada, la piedra la dibuja `RockBreakView` y la escenografía la da por escondida.
Al partirse no cambiaba nada a la vista, el parche no se rehacía y, cuando los
pedazos se esfumaban, su choque volvía invisible. El parche recuerda ahora qué
formas quitó y las vuelve a poner cuando esa lista cambia. `--foto-piedra` escribe
cuántas quedan (0).

### 5.24 La herramienta se ve de su metal (2026-12-30, dueño)

La hoja del hacha y del pico, la azada y la regadera llevan en la mano el color de
su material, el mismo de su ícono (`ToolTiers.MetalOf`): cobre y hierro; las de
piedra y pedernal, como siempre. Fotos: `--foto-tiers` con
`WL_MANO=pico_cobre,hacha_hierro`.

### 5.25 Lo roto se va de verdad (2026-12-31, dueño)

«Que de verdad cuando algo se destruye, de verdad se destruye.» `--prueba-romper
<carpeta>` rompe o recoge lo más cercano de cada clase y escribe BIEN o MAL en
`romper.txt`: que no quede en el mundo, ni a la vista, ni como choque; que lo que
soltó se recoja; y que al irse lejos y volver no reaparezca.

**Golpeada no es rota** (2027-01-01, dueño: «le doy un golpe, ya no la puedo seguir
picando y la traspaso»). Entre el primer golpe y la primera lasca la piedra no tiene
cortes, y una lista de cortes vacía quería decir «partida»: perdía el choque, y el pico,
que mide su alcance contra él, ya no llegaba. Sin lascas no se anota nada
(`RockBreakView.NoteCuts`). `--prueba-romper` mira que siga chocando tras el primer golpe.

