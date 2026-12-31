# Spec: Construcción v3 — piezas de obra, apoyo, paredes editables y modo construcción

Estado: **Aprobado por el orquestador por encargo del dueño (2026-12-17)**.
Lo que pidió el dueño cuenta como aprobado; las dudas van en §12 con la
recomendación, que es lo que se implementa. Se trabaja por etapas (§11),
cada una con foto en el juego, lado a lado con la anterior, y su costo
medido.

Reemplaza en `construccion.md` (v2) lo que este spec nombra: los
**bloques**, el **cimiento automático de bloques**, el encaje de §3 donde
cambia, el borde de §4.1 y el modo de obra de §2 y §9.3. Sigue vigente
de v2 lo que no se nombra aquí: el martillo, la grilla de 0,7 × 0,735 u
(§3, §3.1), los materiales y estaciones (§5.1), los caminos (§6),
caminar y trepar (§7), el agua (§8), los andamios de los planos (§9.2),
el coop (§10) y el anexo A.

Código: `src/Features/Building/`. Pruebas: `pruebas/Features/Building/`.

---

## 0. Pedido del dueño (2026-12-17)

Probó la obra y la de cubos le parece muy mala. Pide:

- **Piezas predefinidas** como Valheim, No Man's Sky o Enshrouded:
  paredes, pisos, escaleras, techos, marcos, puertas y vigas, en madera,
  piedra y otros materiales. Encastre en cuadrícula, se giran y se ponen
  en ángulo.
- **Paredes editables**: abrir una ventana o un hueco donde uno quiera.
- **Fuera los cubos de construcción.** Poner tierra o piedra sigue, pero
  como herramienta de terreno (el pico, `picar.md` §1.2).
- **Construir en cualquier lado.** La fogata es solo punto de
  reaparición; no define una zona.
- **Apoyo físico entre piezas.** Bug visto: un cubo de piedra sobre un
  piso de madera se estiró hasta el suelo porque no tomó el piso como
  apoyo.
- **Plantillas**: lo construido que ya trae el juego (casas, aldeas) se
  rehace con las piezas nuevas.
- **Modo construcción** con cámara libre: seleccionar partes o una casa
  entera, copiar y pegar, guardar como plano (siempre disponible),
  colocar el plano como fantasma y, con todos los materiales, construirlo
  de una.

Reglas del dueño para el trabajo:

- **Arte por matemática**: toda malla sale de código (prismas, biseles,
  SDF muestreado o perfiles extruidos), facetada como el resto del juego.
  Nada pintado ni importado.
- **Rendimiento**: 60 FPS en una GTX 1060 y memoria que no crece. **Una
  malla por tipo de pieza (y por variante de hueco, §5), instanciada**
  (`InstanceLayer`, como hoy). Nada de mallas por pieza colocada.
- **Inmersivo**: la obra es acción física con el martillo; nada de menús
  pesados.
- **Planos**: se guarda solo lo que puso el jugador (el delta), en el
  formato de guardado actual, compatible con el coop.

## 1. Lo que cambia respecto de v2

| v2 | v3 |
|---|---|
| Bloques y medio bloques (7 piezas, capa `block`) para cimientos, muros y la casa del Hobbit | **No hay bloques.** Cimientos: **pilares y zócalos de piedra** (§2.1). Lo guardado se migra (§9) |
| «Sin reglas de soporte: nada se cae» | Igual: entre 2026-12-17 y la v0.20.0 hubo apoyo; se quitó (§4) |
| Paredes y ventanas fijas (cada ventana es otra pieza) | **Paredes editables**: se abre un hueco en cualquier parte de una pared, en una rejilla de 4 × 4 (§5) |
| Piezas de una celda, techos de una pendiente | **Kit completo**: vigas (horizontal, vertical, diagonal), techos de 26° y 45° con cumbrera y esquinas, marcos de puerta y ventana, media pared y pared triangular, en cada material (§2) |
| Base con radio, tope de 24 obras, postes y anillo en el borde (§4.1) | **Sin zonas**: la obra sigue siendo el marco de la grilla, pero no limita dónde construir y no se marca en el mundo (§6) |
| Planos propios con Ctrl + C entre dos esquinas | **Modo construcción**: seleccionar (pieza, caja o casa entera), copiar, pegar, mover, guardar como plano y construir de una (§7) |
| Planos del juego y pueblos con bloques | Rehechos con el kit (§8) |

## 2. El kit de piezas

Cada pieza es una **forma** en un **material**. Las formas son las mismas
para todos los materiales en los que existen; la malla se arma con el
generador de la forma y la paleta y relieve del material (§2.3). El id
de una pieza nueva es `<forma>_<material>` (p. ej. `viga_madera`). Las
viejas conservan su id e índice (`Pieces.all` solo crece).

### 2.1 Formas

Medidas en celdas (0,7 u) y niveles (0,735 u).

| Categoría | Forma | Medida | Encaje |
|---|---|---|---|
| Pisos | piso | 1 × 1 celda, 0,06 u | celda |
| | piso grande | 2 × 2 celdas | esquina (centro en un vértice) |
| Paredes | pared | 1 celda × 1 nivel | borde |
| | media pared | 1 celda × ½ nivel (abajo o arriba) | borde |
| | pared triangular 26° y 45° | 1 celda, bajo un faldón (hastial) | borde |
| | pared diagonal | √2 celdas × 1 nivel, a 45° | diagonal (de esquina a esquina) |
| Marcos | marco de puerta + puerta | 1 celda × 1 nivel; la hoja abre como hoy (§7.3 v2) | borde |
| | marco de ventana | 1 celda × 1 nivel con hueco ½ × ½ | borde |
| | arco | 1 celda × 1 nivel | borde |
| Vigas | viga horizontal | 1 y 2 celdas, sección 0,09 u | borde (o libre) |
| | viga vertical (poste) | 1 nivel | esquina |
| | viga diagonal 26° y 45° | lo que sube un faldón | borde |
| Techos | faldón 26° y 45° | 1 celda | celda, girable de a 90° |
| | cumbrera | 1 celda | celda |
| | esquina de techo interior y exterior 26° y 45° | 1 celda | celda |
| | techo plano | = piso a la altura de un nivel | celda |
| Escaleras | escalera recta | 1 celda, sube 1 nivel | celda |
| | escalera de mano | 1 nivel | borde |
| Cimientos | pilar | 1 nivel; **se hunde en el terreno** hasta 2 niveles | esquina |
| | zócalo | 1 celda × 1 nivel, piedra; se hunde igual | borde |
| | piso de cimiento | 1 × 1, 0,3 u de grueso; sobre pilares o zócalos | celda |
| | cimiento de celda | 1 × 1 bajo el piso: 1 nivel y lo que falte hasta el terreno (como el pilar) | celda (capa de bloques) |
| Vallas, caminos, muebles | como v2 (§5.2) | | |

- **En ángulo**: con la grilla, R gira de a 90° y **Mayús + R de a 45°**
  (la pared diagonal y los techos de esquina cierran el ángulo). Sin
  grilla, de a 15° (como v2), también las paredes (hasta la v0.20.0 giraban de a 90°).
- El pilar y el zócalo de piedra se hunden en el terreno (hasta 2
  niveles, como el viejo zócalo de 0,15 u pero más hondo): en una ladera
  la casa queda sobre pilares que llegan al suelo. Son lo único que
  «toca el terreno» y apoya (§4).
- El pilar es **una sola pieza** (basa, fuste continuo y capitel), no
  una pila de bloques: baja **justo** lo que hay del pie al terreno
  (máscara de la pieza, de a 0,02 u, hasta 2 niveles + 0,2), con la basa
  medio hundida en el suelo. Lo mide quien lo pone (el martillo o el
  asiento del plano) y viaja con la pieza (coop y guardado).
- **Un poste mide un piso** (dueño, 2026-12-29: «es que está un poco raro»
  que se estirara solo). El pilar y el pilote puestos a mano o pegados son
  tramos fijos de un nivel: el último baja lo que le falte para tocar el
  suelo, y solo si es **menos de otro piso**; más arriba no se estira, va
  otro tramo debajo (`PillarDepth.maskAt`). Cada tramo se quita por
  separado. Una copia conserva el largo del original (`maskCopy`). Los ya
  puestos no cambian, ni los pilares que pone el asiento de los planos
  del juego.

### 2.2 Materiales del kit

| Material | Formas | Se ve | Voladizo (§4) |
|---|---|---|---|
| Madera | todas | marco de vigas con tablas, clavos, vetas | 3 celdas |
| Troncos | pared, media pared, triangular, poste, viga | troncos apilados con cruce en las esquinas | 3 |
| Piedra | pared, media, triangular, arco, marcos, pilar, zócalo, piso de cimiento, escalera | piedras irregulares con mortero | 1 |
| Sillar | lo de la piedra + columnas | bloques biselados parejos | 1 |
| Ladrillo | pared, media, triangular, marcos, arco, piso, escalera | hileras traslapadas | 1 |
| Adobe | pared, media, triangular, marcos (redondos también) | liso ondulado, esquinas redondeadas | 1 |
| Paja, tejas, tablas | faldones, cumbrera, esquinas | como v2 | 2 |
| Vidrio | panel que llena un hueco (§5) | cristal con brillo | — |

Costos: una pared o un piso cuestan 2 del material, media pared y viga
1, un faldón 2, un pilar 3 de piedra, un marco 2 + lo de la puerta.

### 2.3 Cómo se arman las mallas

- Cada forma es una función pura `(material, variante) → malla` en
  `data/` (sin motor), de 40 a 500 triángulos, facetada: biseles de
  0,01–0,02 u en todas las aristas, relieve por material (tablas con
  separación y vetas en el color de vértice, piedras con altura al azar
  fijo por pieza), sin texturas.
- **Una malla por (forma, material, variante de hueco)**, compartida por
  todas las piezas iguales e instanciada. El juego guarda en caché las
  mallas por clave y nunca arma una por pieza colocada.
- Las mallas de lejos (§13 de v2) se mantienen: caja o cuña por forma.

### 2.4 Paredes apiladas y sin faldón

Pedido del dueño (2026-12-18), aprobado por el orquestador:

- **Una pared sobre otra se ve como una sola pared continua.** Antes,
  entre las dos quedaba una franja más café: la viga de arriba de la de
  abajo, la solera de la de arriba y su faldón, que asomaba sobre las
  tablas de la de abajo. Ahora **el marco (solera abajo, viga arriba) va
  solo donde la pared termina**: sin pared justo arriba, viga; sin pared
  justo abajo, solera. Las tablas siguen hasta el borde que se une.
  - «Justo arriba / abajo» (`WallJoints`, Dart puro): una pieza de pared
    (pared, ventana, puerta, arco, marco o hastial de borde; no cercas
    ni vigas) en el mismo borde (x y z a menos de 0,03 u, paralela) cuyo
    pie está en el tope de la otra (un nivel, o medio en las medias
    paredes), a menos de 0,03 u.
  - Pierden el marco al apilarse: la pared y la media pared de madera,
    la ventana y la puerta de v1 (son las que tienen solera o viga). Las
    de piedra, sillar, ladrillo, adobe y troncos no tienen marco: ya se
    ven continuas.
  - Se arma al hornear la malla unida de la obra (§10): `FusePart.joints`
    elige la malla de la pared con su unión (otra clave de la caché,
    como un hueco). Poner o quitar la pared de arriba vuelve a hornear
    la obra, así que la de abajo cambia sola. Lo suelto por un momento
    (recién puesto, elegido) y la obra que viaja se dibujan con el marco
    entero.
- **Sin faldón automático.** Ninguna pared, ventana ni puerta baja bajo
  su pie: antes todas llevaban un faldón de 0,15 u de modelo (0,26 u)
  para tapar el hueco en pendientes suaves; sobre un piso de madera
  colgaba por debajo del piso. Si el jugador quiere una pared del piso al
  suelo, la pone él (aunque quede metida en el suelo): «que sea decisión
  mía». Los troncos de la pared de troncos arrancan en su pie.
  - Tampoco en el choque: una pared o ventana suelta ya no repite sus
    cápsulas hasta el suelo (`PieceRecords._skirt`); en una casa de dos
    pisos sin entrepiso, la pared alta sobre la puerta tapaba el hueco.
    Las cercas sueltas sí lo siguen haciendo (en una loma no se debe
    pasar por debajo), y las puertas sueltas también: a los lados y con
    la hoja cerrada; abierta, el vano queda libre hasta el suelo.
  - La obra de prueba (`ObraProbe.blueprint`) pone ahora zócalos de
    piedra bajo su pared suelta: en las lomas del test quedaba en el aire
    y, sin faldón, se pasaba por debajo (es lo que haría el jugador).
- **Hecho (2026-12-18):** `WallJoints` (`domain/WallJoints.cs`),
  `FusePart.joints`, `PieceMeshes.model(id, joints:)` y
  `WallHoleMeshes.build(…, joints:)`; sin `_v2WallSkirt` y los postes de
  pared desde su pie; `PieceRecords._skirt` solo para cercas y puertas.
  Tests en `pruebas/Features/Building/V3JointsTest.cs`. `--prueba-obra`
  agrega `v3_apiladas` (`ObraProbe.stackedWalls`: piso de madera sobre
  pilares con paredes de dos pisos encima y una puerta bajo una pared):
  falta la foto lado a lado, antes (c3a6dbe) y después, cuando
  el juego esté libre.
  - Los pisos y los bloques de relleno conservan el suyo (no es este
    pedido).

## 3. Encastre

- La grilla, los niveles y las capas de v2 siguen (celda, borde, esquina,
  libre). Se agrega **diagonal**: de un vértice al vértice opuesto de la
  celda, para la pared diagonal.
- **Capas de una celda**: piso, techo, escalera, cimiento (piso de
  cimiento). La capa `block` queda solo para leer lo guardado.
- **La viga tiene su lugar en el borde**, aparte del de la pared
  (2026-12-28): un plano puede llevar la faja de vigas entre dos pisos y
  la pared de arriba en el mismo borde. A mano, mirar una pared con la
  viga en la mano la sigue poniendo encima.
- **Ocupado → arriba** (v2 §3) sigue para paredes y vigas: mirar la cara
  de arriba de una pared pone la de encima.
- **Fantasma**: verde si se puede; rojo si no (ocupado, faltan materiales,
  agua), con el porqué. No hay otro color.

### 3.2 La caja es la de lo que se ve (dueño, 2026-12-31)

- La caja que se apunta empieza y termina donde el modelo. La cumbrera ocupa
  solo su lomo (la de 45° tenía 0,84 u vacías debajo) y el establo y el corral,
  que son abiertos, se apuntan por su malla: se mira y se construye a través.
- Al quitar un andamio (Supr, o su última pendiente), si su obra no tiene
  piezas ni otro andamio, la obra se va con él. Antes quedaba vacía y, a menos
  de 8 u, imponía su grilla a la pared siguiente. Las que ya quedaron en un
  mundo guardado se quitan al abrirlo.

## 4. Apoyo — quitado (dueño, 2026-12-30)

**No hay soportes como en Valheim** (dueño: «no soportes como valheim no eso
no»; los postes eran «solo para poder levantar postes del suelo y elevar»).

- Toda pieza se pone donde encaje, toque o no el suelo u otra pieza. Un
  voladizo llega hasta donde uno quiera.
- Toda pieza se quita, aunque haya otras encima; nada se cae. Siguen
  mandando el cofre con cosas, el cofre con otro encima y las reglas de la
  balsa (`balsa_y_viento.md`).
- Los planos y las copias también se proyectan en el aire.
- El poste sirve para elevar: baja hasta el terreno (§2.1).
- `BuildSupport` queda solo para saber qué piezas están unidas (doble clic,
  §7) y para que un plano elija a qué altura asentarse. No prohíbe nada.

Lo que sigue describe ese cálculo; las líneas **Poner** y **Quitar** ya no
valen.

Dart puro: `BuildSupport` (`domain/BuildSupport.cs`). Se calcula de
las piezas (no se guarda); el mismo resultado en todas las máquinas.

- **Vecinas**: dos piezas de grilla se tocan si comparten un lugar de la
  grilla. Una pared se apoya en: la pared, viga o zócalo del mismo borde
  un nivel abajo; un piso o techo plano de una de sus dos celdas en su
  nivel; un poste de una de sus dos esquinas. Un piso se apoya en: las
  paredes, vigas y zócalos de sus 4 bordes un nivel abajo; los postes y
  pilares de sus 4 esquinas; un piso vecino del mismo nivel. Un faldón en
  la pared o viga de su borde bajo y en el faldón o la cumbrera de al
  lado. Las escaleras y marcos como las paredes. Las piezas libres
  (muebles) se apoyan en lo que tienen debajo (pieza o terreno) y nunca
  sostienen.
- **Toca el terreno**: un pilar o zócalo que se hunde en el terreno, o
  cualquier pieza de grilla cuyo pie quede a menos de 0,2 u del suelo.
  Esas tienen apoyo **1**.
- **El apoyo baja** de una pieza a la que se apoya en ella: hacia arriba
  (de una pared a la de encima, de un poste a la viga) pierde poco; de
  costado (un piso que sale de otro piso) pierde 1/voladizo del material.
  Cada pieza tiene el mejor apoyo que le llega. Con la madera
  (voladizo 3) un balcón sale 3 celdas de su pared; con la piedra, 1.
- **Un poste cuelga** del poste o el piso de encima perdiendo 0,02, como
  hacia arriba: así se baja por un acantilado tramo a tramo. Un poste toca
  el terreno solo si lo que baja llega (§2.1).
- **Poner**: el fantasma calcula el apoyo que tendría; con 0, rojo
  («Sin apoyo: pon un pilar o una pared debajo»).
- **Quitar**: si al quitar una pieza alguna otra queda sin apoyo, no se
  quita y dice cuántas sostiene («Sostiene 6 piezas»). Para tirar algo
  entero se usa la selección (§7: quitar la selección quita de arriba
  hacia abajo). Nada se derrumba solo (en coop no hay piezas que caen).
- **El bug del cubo estirado** no puede pasar: ninguna pieza se estira
  hasta el terreno. Solo el pilar y el zócalo se hunden, y solo cuando
  su pie está en el terreno; sobre un piso se apoyan en el piso.
- **Cómo se cuenta** (`BuildSupport`): cada pieza de grilla toca puntos
  de la grilla (las esquinas de su celda o su borde, o su vértice) a la
  altura de su pie y, si es vertical, de su tope, en medios niveles. Los
  pisos, techos y vigas son planos (solo su pie); el pie de un faldón es
  el tope de su nivel (se dibuja sobre las paredes de su celda); el
  hastial tiene el tope de una pared; la loma de pasto sube un nivel
  entero. «Hacia arriba» es: algo vertical sobre el tope de otra
  pieza, un piso sobre el tope de algo vertical o un piso sobre una viga;
  pierde 0,02. Lo demás es de costado y pierde 1/voladizo (madera y
  tierra 3, techos 2, piedra, sillar, ladrillo y adobe 1). Toca el
  terreno: el pie a menos de 0,2 u sobre el suelo en el centro o una
  esquina (pilar y zócalo: a menos de 2 niveles + 0,2).
- Proyectar un plano no mira el apoyo; construir una pendiente con clic
  sí. Enter construye de abajo hacia arriba sin mirarlo (los planos del
  juego, en un llano, quedan todos apoyados: lo prueba
  `V3SupportTest.cs`).
- Rendimiento: **incremental**. Se arma entero una vez por obra (al
  cargar); después, poner una pieza solo sube el apoyo donde mejora, y
  quitarla solo recalcula las que tomaban su apoyo justo de ella (y de
  esas, en cadena), llenándolas desde sus vecinas que no dependían. El
  estado se pone al día comparando ids con lo que cambió. Medido en
  `flutter test`: **0,08 ms por cambio** en una obra de 2 000 piezas
  (meta < 2 ms); lo prueba también que poner y quitar 300 veces al azar
  da lo mismo que recalcular todo. El fantasma prueba solo su pieza
  contra el resultado guardado.

## 5. Paredes editables

- Toda pared, media pared y marco de piedra, ladrillo, adobe, sillar o
  madera lleva una **rejilla de huecos de 4 × 4** (cuadros de 0,175 ×
  0,184 u). El hueco se guarda en la pieza como una máscara de 16 bits
  (`m` en `construida`, 0 = sin huecos).
- **Abrir un hueco**: con el martillo, **clic medio** (o **X**) sobre una
  pared abre o cierra el cuadro de la rejilla que miras; mantenido, pinta
  (como colocar). La pared muestra la rejilla en alambre mientras la
  miras con X. Abrir es gratis; cerrar cuesta un cuarto del material.
- Lo que no se puede: un hueco que deja una columna o una fila de la
  pared sin material de lado a lado (la pared se partiría). Se avisa:
  «Así se cae la pared».
- **Cómo se ve**: el hueco lleva **marco** automático en sus bordes (del
  material: tablas en la madera, dintel de piedra arriba en la piedra) y
  los bordes internos van biselados. Un hueco puede llevar un **panel de
  vidrio** (pieza «vidrio»: clic con el vidrio sobre un hueco).
- **Mallas**: una por (forma, material, máscara), armada la primera vez
  que se ve (≤ 2 ms, fuera del cuadro si hace falta) y guardada en caché.
  En una partida normal hay pocas máscaras distintas; el caché tiene tope
  de 256 variantes (las menos usadas se sueltan).
- **Apoyo** (§4): una pared con huecos sostiene igual mientras tenga
  material en su fila de arriba o en sus columnas de los lados.
- Coop: el pedido `hueco` (pieza, máscara nueva) y el cambio `huecos`;
  el anfitrión valida la regla de arriba.
- **Cómo quedó (etapa 3, 2026-12-17):**
  - Rejilla: 4 columnas de 0,1 de modelo (0,175 u) por 4 filas de
    0,105 (0,184 u); la media pared, 2 filas. Se abren la pared de
    madera, piedra, sillar, ladrillo y adobe y las medias paredes de
    madera y sillar (`WallHoles.holeable`). Las paredes diagonales y
    los marcos v2 (ventana, puerta) no.
  - La máscara `m` lleva los huecos en los bits 0–15 (bit fila·4 +
    columna, la fila 0 abajo, la columna 0 a la −x) y el **vidrio** en
    los 16–31. El vidrio se pone con **Mayús + X** sobre un hueco (cuesta
    1 vidrio de la mochila o de los cofres) en lugar de una pieza aparte:
    no hace falta otra entrada en el catálogo. Cerrar un cuadro le quita
    el vidrio.
  - «Así se cae la pared» además si queda un pedazo suelto (cuadros con
    material que no se tocan de lado con el resto).
  - Cerrar cuesta, por cuadro, ⌈¼⌉ del primer material de la pared
    (piedra 4 → 1 piedra; madera 2 → 1 madera).
  - Mientras se mira una pared con el martillo, el cuadro que X abriría
    va marcado con una caja dorada (en vez de la rejilla en alambre), y
    la ayuda dice «X Hueco · Mayús+X Vidrio». X sin pared a la vista
    sigue siendo silbar.
  - Malla: la de la pieza recortada por cada rectángulo abierto
    (Sutherland–Hodgman en x e y, todo el grueso), más el marco (cajas
    a los lados, dintel arriba, alféizar abajo salvo en la fila del
    suelo) y el panel de vidrio. Medido: 1,3 ms por variante (con la
    máquina cargada). Cada variante es una `InstanceLayer` propia (una
    llamada de dibujo cerca y otra lejos) creada la primera vez; tope
    256, se sueltan las que no usa ninguna pieza, de la más vieja.
  - Choque: una cápsula por cada tramo con material de cada fila; por
    los huecos se pasa.
  - La obra que viaja sobre un titán dibuja sus paredes sin huecos
    (pendiente: capas de variantes en su marco).
  - **Sin parpadeo al abrir un hueco** (pedido del dueño, 2026-12-18):
    antes la pared con la máscara nueva salía suelta, sin el hueco,
    encima de la de antes, que seguía en la malla unida de la obra: dos
    paredes en el mismo lugar peleaban un instante. Ahora una pieza que
    está en la malla unida con otra máscara se queda ahí (la de antes)
    hasta que llega la malla nueva, y el cambio es de un cuadro al otro
    (`FuseSwap`). Si la pieza se elige o se va, sale de la malla como
    antes.

## 6. Sin zonas

- **Construir en cualquier lado**: no hay tope de obras por mundo (se
  sube a 256 por memoria) ni «Fuera de…». La obra (`BuildBase`) sigue
  siendo el **marco de la grilla** y la unidad de guardado: una pieza va
  a la obra cuya grilla tiene cerca (a menos de 8 u de alguna de sus
  piezas); si no, funda una nueva ahí mismo. Dos obras que se tocan no se
  funden (cada una su grilla).
- La **fogata** fija el punto de reaparición y, a 40 u, habilita el modo
  obra completo (§7.1); ya no funda obras.
- Se quitan el **borde** de §4.1 de v2: postes, anillo y el aviso al
  cruzar.
- **Hecho (etapa 6, 2026-12-17):**
  - «Dentro de una obra» (`BuildState.baseAt`) es estar a menos de
    `BaseRules.reach` (8 u) de una de sus piezas (una obra sin piezas, la
    de un lomo, cuenta su centro). `radiusOf` pasa a ser su pieza más
    lejana + 8 u, solo para lo que mira de lejos (veletas, rayos del
    martillo, zonas protegidas).
  - No hay radio que crezca ni distancia mínima entre obras: la
    colocación, los planos y la huerta solo piden quedar a menos de
    `BaseRules.maxSpan` (64 u) del centro de su obra, porque más allá el
    plano de la grilla se aparta del planeta. Si el martillo apunta al
    suelo más allá de eso, funda otra obra ahí.
  - Tope de 256 obras. El pedido `fundar` de la fogata se ignora; una
    obra se borra al quedarse sin piezas (la de un lomo, no).
  - Fuera el borde: `BaseBorder`, `BaseCrossing`, sus mallas, su vista y
    su test. El campo `f` (fogata) de una obra se sigue leyendo de los
    guardados viejos, solo para el nombre de la fogata en el viaje.

## 7. Modo construcción

Con **B** (como v2): cámara libre (WASD; Espacio sube, Ctrl o C bajan, Mayús más rápido; rueda; Q catálogo; desde 2026-12-18) con el martillo. El
modo agrega la **selección**. B, la selección, mover, copiar, pegar y
guardar planos piden una fogata a menos de 40 u (§7.1):

| Entrada | Qué hace |
|---|---|
| Clic (con la herramienta «seleccionar», tecla **V**) | Elige la pieza que miras |
| Ctrl + clic | Agrega o quita esa pieza |
| Doble clic | Elige la **construcción entera** (todas las piezas unidas por apoyo a esa) |
| Arrastrar | Elige lo que queda dentro de la caja (en pantalla) |
| Ctrl + C | Copia la selección (queda como plano en la mano) |
| Ctrl + V | Pega: el fantasma del plano copiado |
| M | Mueve: copia, quita lo seleccionado (devuelve todo) y deja el fantasma |
| Ctrl + S | Guarda la selección como **plano propio** (nombre automático, se renombra en el catálogo) |
| Supr | Desarma la selección (de arriba hacia abajo, todo devuelto) |
| Esc | Suelta la selección |

- La selección se ve con un **tinte claro y el contorno** de cada pieza
  (un parámetro de instancia; sin mallas nuevas).
- **El plano en la mano** (copiado, guardado o del juego) se coloca como
  en v2 §9.2: fantasma, giro, proyectar como andamio, **Enter** construye
  de una con lo que tengas (inventario y cofres de la obra), clic
  construye de a una. Guardar planos ya no pide nada (siempre está).
- **Fuera de B** el martillo sigue como en v2 (pieza por pieza); V y la
  selección también funcionan a pie, con alcance de 4 u, **cerca de una
  fogata** (§7.1).
- Planos: se guardan como **delta** (solo las piezas del jugador, con su
  forma, material, lugar, giro y máscara) en `jugador_construccion.json`
  con `"v":3`; los de v2 se leen igual.
- Coop: pegar o mover es proyectar un andamio (`proyectado`) y, si se
  quitó algo, `desarmada` por pieza, como hoy.
- **Cómo quedó (etapa 4, 2026-12-17):**
  - V cambia entre construir y seleccionar con el martillo en la mano
    (a pie o con B). Seleccionando no hay fantasma de pieza; la ayuda
    dice qué hace cada tecla y cuántas piezas hay elegidas.
  - Clic elige, Ctrl+clic agrega o quita, doble clic (< 0,4 s) elige la
    obra entera: `BuildSupport.connected`, las piezas que comparten un
    punto de apoyo, encadenadas. La selección es de una sola obra.
  - **Límite de la obra entera:** los bloques de relleno (piedra y
    tierra, el cimiento que pone el asiento de un plano) cuentan como
    terreno: entran con lo que está parado encima de su columna (la pila
    entera), pero no unen de costado, ni con otros bloques ni con piezas
    de otra columna. Dos casas cuyos cimientos se tocan son dos obras; dos
    que comparten una pared, un piso o una esquina de verdad, una sola.
    Desde un bloque, el doble clic elige lo que se apoya en su columna.
  - Lo elegido se ve con tinte claro y azulado (el color del registro de
    instancia, como las faroles) y una caja dorada por pieza (hasta 300).
  - **La copia es igual al original** (dueño, 2026-12-29: «que no
    rellene», «que tenga un soporte en algo y ya»): copiar, mover o
    guardar lleva todas las piezas elegidas (`Blueprint.exact`) y al pegar
    no se agrega ninguna (`PlanSeat.exact`). Va en el nivel que tomaría a
    mano su pieza más baja, o encima de la pieza que se mira. Se puede
    poner si alguna pieza suya toca el terreno u otra pieza
    (`PlanSeat.holds`) y no choca con lo que hay. Los pilares, pilotes y
    cimientos que ya traía bajan hasta el suelo nuevo, como puestos a
    mano. Antes el cimiento se quitaba al copiar y el asiento lo rehacía
    en piedra: una base sobre postes volvía rellena. Los planos del juego
    siguen con su asiento (§8).
  - Ctrl+C con selección deja la copia en la mano y la guarda para
    Ctrl+V; sin selección sigue el Ctrl+C por esquinas de v2. M copia y
    desarma lo elegido (de arriba hacia abajo, en hasta 6 vueltas por si
    una pieza sostiene a otra elegida; si algo no sale, no mueve). Supr
    desarma lo elegido; sin selección, el andamio como antes. Ctrl+S lo
    guarda como plano propio. Esc suelta.
  - **Arrastrar la caja**: con V, mantener el clic y mover la mira; la
    caja va de donde tocó la mira al apretar a donde toca ahora, vista
    desde arriba (todos los niveles, 3,5 u de alto en dorado mientras se
    arrastra). Al soltar elige lo que cae dentro (Ctrl: lo agrega). Si
    la mira se movió menos de 0,3 u, es un clic. (Con el ratón
    capturado no hay cursor: la caja la marca la mira, que desde la
    cámara libre en lo alto es lo natural.)
  - **Cámara libre (B)**: la de v2, ahora con alcance de la obra + 24 u
    a lo ancho y hasta 40 u de alto, para volar alrededor y por encima;
    el martillo apunta desde ella (30 u): elegir, arrastrar la caja y
    pegar el plano copiado funcionan desde ahí.
  - Los huecos viajan en el plano: `Blueprint.masks` (índice → máscara),
    la 6.ª columna de cada fila al guardar (`"v":3`) y en el pedido
    `proyectar`; `Scaffold.masks`; `construida` lleva `m` desde la
    pendiente. Una máscara que no vale se descarta al leer.
  - Arreglo de paso: la C (agacharse) y la V (compañera) se comían
    Ctrl+C y V antes de llegar al martillo; con el martillo en la mano
    ahora van primero a la obra.

### 7.1 El modo obra completo, solo cerca de una fogata

Pedido del dueño (2026-12-18), aprobado por el orquestador:

- **En cualquier lado, a mano:** con el martillo se ponen y quitan piezas
  (clic, clic derecho, R, G, F, X, la rueda, el catálogo con Q, los
  planos del catálogo y su Enter) en 1.ª o 3.ª persona, con la vista
  normal del personaje. Nada de esto pide fogata.
- **Dentro de 40 u de una fogata** (`BuildFire.reach`; una esfera: la
  distancia del viajero al centro de la fogata): el **modo obra
  completo**:
  - la cámara libre (**B**);
  - seleccionar con **V** (clic, doble clic, Ctrl+clic, la caja);
  - mover (**M**);
  - copiar y pegar (**Ctrl+C**, incluido el de esquinas de v2, y
    **Ctrl+V**);
  - guardar planos (**Ctrl+S**).
- Cuenta toda fogata puesta en el mundo (`PlacedRecord` de tipo
  `fogata`, de cualquier jugador). Prender una fogata en otro lado
  habilita ahí el modo obra. Una fogata se apaga solo si se quita.
- **Fuera del radio**, esas teclas no hacen nada más que un aviso corto:
  «Necesitas una fogata cerca para el modo obra». Las demás teclas del
  martillo siguen igual. M sin selección y Ctrl+C sin el martillo no son
  de la obra y siguen con lo suyo.
- **La cámara libre no sale de la esfera** de la fogata con la que se
  entró (la más cercana al apretar B): se recorta a 40 u de su centro,
  además del alcance de la obra de §7 (obra + 24 u a lo ancho, 40 u de
  alto). Al entrar, la cámara ya se recorta.
- **Salir del radio** (o quitar la fogata): se sale de B, se apaga V, se
  suelta la selección y se suelta de la mano lo copiado o movido (lo
  movido ya volvió a la mochila al desarmarse), con el mismo aviso. Los
  planos del catálogo en la mano quedan. Se revisa 4 veces por segundo.
- Coop: es una regla de quien construye; no cambia los pedidos. Cada PC
  la mira con las fogatas que ya comparte el mundo.
- Prueba: `--prueba-obra` agrega al final `fogata_fuera` (el viajero a
  más de 40 u de toda fogata: B y V dan el aviso) y `fogata_dentro`
  (pone una fogata a 3 u: B y V andan, y la cámara llevada a 80 u queda
  a ≤ 40 u de la fogata); escribe `fogata.txt` con BIEN o FALLA y una
  foto por vista.
- **Hecho (2026-12-18):** `BuildFire` en
  `src/Features/Building/Domain/BuildFire.cs` (la fogata más cercana
  dentro del radio y el recorte a la esfera) con su test
  (`pruebas/Features/Building/BuildFireTest.cs`); la regla en
  `BuildingController` (`fireNear`, `_needFire`, `_watchFire`) y las
  dos vistas de la prueba. Falta la corrida en el juego con foto (el
  juego estaba tomado).

**Qué materiales pide (2026-12-30, dueño: «¿qué materiales?»).** Con el martillo
en la mano, un cuadro al costado derecho muestra la pieza, el andamio o el plano que
se está por poner: ícono, nombre y cuánto tienes de cuánto pide (mochila y cofres de
la obra), en rojo lo que no alcanza. Y el aviso dice qué falta («Faltan: 2 tabla»),
no solo que falta.

**Aviso en pantalla (2026-12-18).** Con el martillo en la mano y nada
más que avisar, abajo dice `B  Cámara libre  ·  V  Seleccionar` cerca
de una fogata, y «Cerca de una fogata: B cámara libre y V seleccionar»
lejos. La lista de controles (guía) tiene V, M, Ctrl+C/V y Ctrl+S.

## 8. Plantillas (planos del juego y pueblos)

- **El asiento** (de un plano del juego o una casa de aldea): cimiento
  de celda hasta el terreno mientras no asome más de 1,0 u; más alto,
  **pilares de piedra con vigas** (§11, 5a). La entrada baja en
  **escalinata de sillar** hasta el suelo (las casas de tierra, escalera
  de madera y terraplén).

- Los **6 planos del juego** (v2 §9.1) se rehacen con el kit: cimiento
  de **pilares y zócalos** (en vez de bloques), paredes con huecos para
  las ventanas (máscaras), techos de 26° o 45° con cumbrera. La casa del
  Hobbit cambia su domo de bloques de tierra por **lomas de pasto** sobre
  un anillo de zócalos de adobe y un techo plano con tierra encima (la
  loma de pasto queda como pieza).
- Los **pueblos** (`pueblos.md` §16, casas de piezas) usan los mismos
  generadores: se cambian sus piezas por las del kit en el mismo cambio
  que los planos.
- Las pruebas de v2 de los planos siguen (se entra por la puerta, 3
  celdas libres, el techo a un nivel) y se agrega: **todas las piezas de
  un plano tienen apoyo** al asentarlo en un llano y en una ladera de 15°.

## 9. Migración y qué se borra

- **Bloques guardados** (`bloque_*`, `medio_*`): al cargar un mundo v2
  se quitan y su costo va a un **cofre de devolución** en el centro de
  la obra («Devolución de obra»: un cofre como los demás). Una casa que
  se apoyaba en bloques queda con un cimiento de piedra (una pieza hasta
  el terreno) donde había su columna de bloques (§8; hecho en 5b). Se
  escribe `"v":3`.
- Las piezas viejas que siguen (paredes, pisos, techos, escaleras,
  ventanas, puertas) conservan id y lugar; sus mallas pasan a las del
  kit. Las ventanas fijas siguen siendo piezas (no se convierten en
  paredes con hueco).
- **Se borra del código**: las 7 definiciones de bloque del catálogo
  (quedan solo para leer y devolver), `PlanSeat.foundation` y
  `earthFoundation` con sus bloques, la capa `block` para colocar, el
  borde de la base (`BaseBorder`, `BaseBorderView`, `BaseCrossing`) y
  el tope de 24 obras. Los cubitos del pico (`DigItems.blocks`) **no**
  se tocan: son terreno.
- El coop entre una versión v2 y una v3 no se mezcla (versión de obra en
  `f9hola`).

## 10. Rendimiento y memoria

- Draw calls: una por (malla distinta visible) y por capa de cerca o de
  lejos, como hoy (un tipo sin instancias sale de la escena). El tope del
  catálogo que vigila `RulesTest.cs` sube de 72 a 96 tipos (y a 128
  con la etapa 2b). Meta de una obra de 2 000 piezas: ≤ 60 mallas
  distintas, < 1 ms de CPU de la obra por cuadro.
- Memoria: el caché de mallas por clave tiene tope (§5); al cambiar de
  mundo se suelta. Ninguna malla se arma por pieza colocada. Se mide con
  el MemLog (5 s) antes y después de cada etapa: sin crecer al construir
  y desarmar 200 piezas.
- Apoyo: < 2 ms por cambio en una obra de 2 000 piezas (§4).
- **Obras unidas (corrida 15, 2026-12-17).** Una malla por *tipo* en
  todo el mundo hacía un dibujo por tipo y por pase (escena y cascadas de
  sombra), y cada profundidad de pilar o cimiento era otra capa: con el
  kit y ~12 obras en el mundo de prueba, v3_plano_hobbit dio 45 FPS y
  v3_plano_cabana 46,5. Ahora:
  - Las piezas **quietas** de cada obra (sin animación de entrada o de
    salida, sin elegir, que no sean faroles, de una obra que no viaja) se
    hornean en un isolate (`ObraMeshes.fuse`) en **una malla por obra**,
    partida en dos: piedra (con el musgo de instancia) y lo demás. Hay
    dos juegos: el completo, con sombra, de cerca, y el de las mallas
    simples, de lejos. Las variantes (huecos, pilares a la medida) entran
    con su malla propia. El tinte se hornea en el color.
  - Una obra pide horneado 0,3 s después de quedar quieta. Si una pieza
    horneada se va, se elige o cambia, lo pide enseguida; mientras tanto
    esa pieza se dibuja suelta. Las hojas de puerta, las flechas de
    veleta y las plantas de maceta siguen sueltas, con su propia clave.
  - Las casas de aldea, igual: una malla por casa (nivel 0 con sombra y
    nivel 1, con el fundido de la capa), horneadas de a dos a la vez. Los
    faroles (cambian de luz de noche) y el lecho quedan en la capa
    instanciada.
  - Dibujos: ~2 por obra o casa a la vista y por pase, en vez de uno por
    tipo de pieza. `--prueba-obra` anota en `v3.txt`, con los FPS de cada
    vista, las mallas en la escena (obras, unidas, variantes y aldeas),
    las obras, las piezas y lo que tardó el último horneado. Meta: con
    las 12 obras a la vista, ≥ 58 FPS en la GTX 1060.
  - **Sin tirones (corrida 16).** Con 11 obras las medias quedaron en
    58–60 FPS, pero al armar o terminar una obra había cuadros de 65 a
    196 ms. Lo que pagaba el hilo principal en ese cuadro, y cómo quedó:
    - **Subir la malla unida:** se sube en trozos de a lo más 24 000
      vértices (`ObraMeshes.chunkVertices`), uno por cuadro
      (`pumpFused`). La obra sigue con lo de antes (las piezas sueltas o
      la malla vieja) hasta que está todo lo de su distancia; recién
      entonces salen las sueltas. Al cambiar de cerca a lejos, si el otro
      juego no está subido, se sube igual de a un trozo. Las casas de
      aldea suben primero el nivel 1.
    - **Capas de variante:** cada profundidad de pilar o cimiento nueva
      armaba una capa (malla y subida) en el cuadro en que aparecía; un
      plano con 40 cimientos armaba 40. Ahora lo que se va a hornear en
      un momento va con la malla de siempre hasta entonces (un pilar se
      hunde de más, una pared sin huecos por menos de un segundo). Solo
      lo que queda suelto (elegido) arma su variante, de a una por cuadro.
    - **Choques:** se rearman solo los de las obras cuyas piezas cambiaron
      (una huella por obra), no los de todas en cada cambio.
    - **Volver a poner piezas:** solo las de las obras que cambiaron o que
      pasaron de cerca a lejos.
    - **Polvo:** como mucho 12 nubes por cambio.
    - Meta: peor cuadro < 33 ms en cada vista de `--prueba-obra`.
    - **Desglose del cuadro peor (corrida 17).** 10 de 12 vistas
      quedaron entre 17,7 y 27 ms, pero los planos grandes no: el
      Hobbit tuvo 278,5 ms y el de ladrillo 226 ms. Para saber qué cae en
      ese cuadro, `--prueba-obra` mide el hueco entre ticks desde 1 s
      después de armar. Del peor hueco escribe en `v3.txt`:
      - lo que sumaron las obras y aldeas (`ObraLaps`), por etapa:
        - piezas nuevas y polvo, huella, poner piezas, choques,
          revisión, crecer, variante;
        - subir trozo, con la malla aparte, y cambio a unida;
        - pedir el horneado, horneado llega (lo que corre en este hilo
          al recibirlo) y apoyo (terreno);
        - aldea pedir, aldea subir trozo y aldea cambio a unida;
      - el tick y el render del juego;
      - lo que queda fuera de los dos (GC, eventos, isolates);
      - las partes del juego de más de 2 ms en ese tick y en el
        siguiente.
    - **Corrida 18:** 11 de 12 vistas quedaron por debajo de 33 ms, y
      las obras y aldeas sumaron 0–0,4 ms en cada cuadro peor. La de
      ladrillo dio 249 ms, casi todos (~238 ms) fuera del tick y del
      render; la sospecha es la captura de afuera (PrintWindow). Ahora la
      prueba espera 1,5 s después de que llega la foto antes de pasar a
      la vista siguiente. El cuadro peor anota además cuánto después de
      la foto anterior cayó.
    - **Corrida 19:** 11 de 12 vistas quedaron en 18–25 ms, y ladrillo
      bajó a 19,5. Quedó un solo tirón de ~190 ms por corrida, que saltó
      al Hobbit: las obras sumaron 0 y casi todo cayó fuera del tick y
      del render, 5,9 s después de la foto anterior (no es la captura).
      Va justo después de los horneados grandes, así que se atribuye al
      GC y a los isolates de `compute`. Cambios:
      - **Hilo fijo de horneado** (`ObraFuseWorker`): un isolate para
        todo el juego, para obras y casas de aldea, en vez de un
        `compute` por obra.
      - **Sin copia ni basura al volver:** cada trozo vuelve empacado
        (`PackedChunk`) en un `TransferableTypedData`, con índices de 16
        bits y su caja ya calculada. Este hilo abre vistas sobre el
        búfer sin copiar y lo sube con `retainCpuData: false`: no queda
        copia en la CPU (no se le hacen rayos) y el motor no recorre las
        posiciones.
      - **RSS:** el cuadro peor anota la memoria del proceso antes y
        después del hueco. Si baja de golpe, el GC soltó páginas.
    - **Sin copia desde el isolate.** Con `compute`, el resultado volvía
      por `Isolate.exit` sin copiarse. Con el hilo fijo, un `send` sí
      copiaría, y por eso cada trozo va en un `TransferableTypedData`.

## 11. Etapas

Cada etapa: tests, analyze limpio, build de release, foto en el juego
(monitor 2, silenciado, con `pantalla.lock`) lado a lado con la anterior,
FPS y memoria medidos, commit en la rama `obra-v3`.

1. **Apoyo y cimientos.** `BuildSupport` (§4): el fantasma va rojo
   «Sin apoyo…» y no se quita lo que sostiene («Sostiene N piezas»); lo
   mira el martillo y lo vuelve a mirar el anfitrión (deshacer no). Los
   bloques salen del catálogo (pestaña oculta, se leen igual). Piezas
   nuevas: **pilar** y **zócalo de piedra** (se hunden 2 niveles) y
   **viga de madera** (cuelga bajo su pie; un piso encima sube sin
   perder). Los 6 planos del juego quedan apoyados en un llano (prueba).
   Foto: una casa en una ladera sobre pilares, y un balcón de madera de
   3 celdas con la 4.ª en rojo. La saca `--prueba-obra <carpeta>`:
   después de las vistas de v2 (§7.2 de `construccion.md`) arma a 13 u de
   la obra de prueba la **casa sobre pilares** (`ObraProbe.pillarHouse`,
   3 × 3 sobre 16 pilares, del lado opuesto a la casa de ladrillo) y el
   **balcón** (`ObraProbe.balcony`, de costado), escribe en `estado.txt`
   `v3_pilares` y `v3_balcon` cuando cada vista está lista, y en
   `v3.txt` lo medido: piezas sin apoyo, cuánto baja cada pilar hasta el
   terreno, el apoyo de la 3.ª celda, el motivo de la 4.ª y lo que dice
   el fantasma del martillo (rojo «Sin apoyo» en la 4.ª celda), con FPS
   y peor cuadro por vista (y los del HUD al anunciar la foto).
   - **Arreglos tras la 1.ª corrida (2026-12-17):** la cámara de cada
     vista prueba vueltas de a 45° alrededor de la obra y se queda con la
     primera sin terreno ni rocas en medio; `v3.txt` anota el
     **encuadre** (BIEN si el centro de la obra queda a menos de 15 u, a
     menos de 25° del centro de la vista y sin nada en medio). La vista
     no se mueve hasta que aparece `<vista>.png` nueva en la carpeta
     (hasta 20 s): la captura de `v3_pilares` llegó tarde, con la cámara
     ya suelta. El balcón va sobre un **zócalo** de piedra. Al asentar
     un plano, «Muy desnivelado» solo sale si una celda con piso a ras
     pide más de 2 bloques de cimiento (un plano sobre pilares o
     zócalos no lo pide); en cambio, el plano entero se prueba con el
     apoyo: si alguna pieza quedaría en el aire, va rojo «Sin apoyo: N
     piezas quedarían en el aire».
   - **Arreglos tras la 2.ª corrida (2026-12-17):** el apoyo del plano
     rechazaba la obra de prueba de v2 en una loma (la pared y la cerca
     sueltas, a ras del plano, quedan sobre el terreno). Ahora el apoyo
     del plano ve el piso del plano como suelo donde el asiento podría
     poner cimiento (hasta 2 bloques y 0,12 u bajo el piso,
     `PlanSeat.seatGround`); lo que sale en voladizo más arriba sigue
     sin apoyo. En la prueba, si delante no se puede, el plano prueba
     los otros 7 rumbos de a 45° (`buildPlanAhead(search: true)`) y
     `v3.txt` anota el rumbo usado. `probe_real_terrain_test` arma los 5
     planos de la prueba alrededor del inicio de la semilla 42 (la del
     dueño) y de la 7, mirando a 8 rumbos, con el terreno de
     `TerrainSampler`.
   - **3.ª corrida (2026-12-17), sigue «8 piezas» en el juego:**
     `--prueba-obra` corre aislado (APPDATA nuevo: primer mundo, semilla
     42, viajero en el inicio de `WorldGame.startPoint`), igual que el
     test; la diferencia que queda es el suelo: el juego lee el terreno
     de voxels (cuevas, bocas con rampas, lo picado) y el test el de
     `TerrainSampler`. Ahora: la cuenta del apoyo del plano es una sola
     (`PlanSeat.looseOf`, la usan el martillo y el test); si donde está
     el viajero no cabe en ningún rumbo, la prueba prueba 16 lugares
     alrededor (a 8 y 16 u) y se para en el primero que sirve; y
     `prueba_obra.txt` anota semilla, lugar del viajero (latitud,
     longitud), cada lugar y rumbo probado con su motivo y, de cada pieza
     en el aire, su tipo, lugar, pie, el suelo del juego y el suelo sin
     voxels (las v3 lo anotan igual en `v3.txt`).
   - **4.ª corrida (802633d, 2026-12-17):** la obra de prueba arma (37
     bien); v3_pilares arma pero se ve como pila de cubos con pilares
     cortos en el aire; las otras v3 fallan. Causas y arreglos:
     - La comprobación de la 4.ª celda del balcón corría en todas las
       vistas v3 y tiraba una excepción en v3_techo45 y v3_ventanas; la
       fase quedaba en 5 y la prueba volvía a armar encima, cuadro a
       cuadro (las líneas repetidas y «Choca con otro andamio»). Ahora
       solo corre en el balcón, `_v3Build` va una sola vez (una excepción
       se anota como FALLA y se sigue) y una vista que falla quita su
       andamio y sus piezas.
     - Faltaban materiales: el kit de `--prueba` no alcanzaba (balcón
       «sin piezas», techo con 2 y ventanas con 3). La prueba le da al
       viajero lo que pide cada plano antes de armarlo, y la línea de
       cada vista anota también cuántas pendientes quedaron sin construir.
     - El pilar (§2.1) era 6 bloques con rendijas y bajaba siempre 2
       niveles: ahora es **una pieza** (basa medio hundida, fuste
       continuo, capitel) que baja **justo hasta el terreno**: el asiento
       del plano y el martillo guardan lo que baja en la máscara de la
       pieza (`PillarDepth`, de a 0,02 u; 0 = pilares de antes, bajan el
       máximo), la vista lo dibuja como variante y choca entero. La casa
       sobre pilares lleva vigas de capitel a capitel bajo el piso (donde
       no hay pared) y la casa del techo a 45° pisos bajo las paredes
       diagonales.
   - **7.ª corrida (4010414, 2026-12-17):** v3_pilares (pilares de una
     pieza, erran 0,010 u), v3_balcon (20 piezas, fantasma rojo en la
     4.ª celda) y v3_techo45 (56 piezas, 0 sin apoyo) bien. Fallas y
     arreglos:
     - v3_techo45, v3_ventanas y v3_copia salían del mismo lugar y la
       casa de ventanas quedó pegada a la del techo por los cimientos: el
       doble clic eligió 74 piezas (las 18 y las 56) y la copia no cabía.
       Ahora cada vista sale de su lugar (pilares atrás, balcón a la
       izquierda, techo a la derecha, ventanas y copia en las diagonales
       de atrás a 16 u); la búsqueda de la prueba descarta el rumbo que
       cae a menos de 1,2 u de otra pieza de la obra («Pegado a otra
       obra»); el doble clic no cruza por los rellenos (§7); y la copia
       anota si el doble clic eligió justo la obra y copia sus 18 piezas.
     - La foto de v3_ventanas miraba el fantasma del suelo de madera (el
       martillo seguía en la mano desde el balcón): cada vista empieza con
       la mano vacía y solo el balcón toma el martillo.
   - **8.ª corrida (40b06e9, 2026-12-17):** pilares, balcón, techo45 y
     ventanas bien (la foto de ventanas muestra las 5 paredes); el doble
     clic y la caja eligen 17 de 17. v3_copia falla: lo copiado traía 2
     bloques de cimiento a alto fijo y en la loma nueva quedaban en el
     aire. Además, el cimiento eran cubos de voxel. Arreglo (una sola
     pieza resuelve las dos cosas): el **cimiento de celda**
     (`cimiento_piedra`) reemplaza la pila de bloques que ponía el asiento
     de un plano (las casas de tierra siguen con sus bloques y su
     terraplén). Va en la capa de bloques un nivel bajo el piso y baja
     justo hasta el terreno con su máscara, como el pilar (`PillarDepth`
     vale para los dos). Se ve como plataforma de sillar: basa tosca
     medio hundida, hiladas de todo el ancho (contadas desde arriba, con
     el mismo tono por hilada, así las celdas vecinas se leen como una
     sola plataforma) y una cornisa que asoma bajo el piso. Choca de su
     pie hasta el terreno, apoya como cimiento (se hunde) y al elegir es
     relleno. La copia no lleva cimientos: los vuelve a poner el asiento.
   - **9.ª corrida (daa782e, 2026-12-17): 5 de 5 bien**, a 60 FPS; el
     cimiento se lee como plataforma continua y la copia pega 15 piezas
     sin nada en el aire. Después: el escalón de entrada tampoco viaja,
     el Ctrl+C por esquinas no lleva cimientos, y la vista nueva
     **`v3_aldea`** se para junto a la casa de aldea cercana (de las 12
     aldeas más cerca) cuyo cimiento de celda asoma más y la mira de ese
     lado; `v3.txt` anota cuántos cimientos tiene, cuánto asoma el más
     alto y si alguno flota (las casas de aldea no guardan la máscara: se
     dibujan 2 niveles bajo su pie). El arco claro alrededor de la casa
     de `v3_techo45` es el anillo del borde de base de §4.1 v2 (crema,
     translúcido): se va en la etapa 6.
   - **10.ª corrida (689606b, 2026-12-17): 6 de 6 bien**, a ~60 FPS.
     `v3_aldea` (Morolrach) pasa en números; quedan para la etapa 5 (con
     las plantillas), de aspecto: (1) un cimiento que asoma 1,13 u se ve
     como pedestal blanco: por encima de ~0,6 u el asiento debería pasar
     a pilares con vigas o a terraza con muro y escalinata (o la aldea
     buscar un lugar más plano); (2) la escalera de entrada sube de
     costado pegada a la pared y deja una losa en el aire; (3) el
     cimiento se ve muy claro y plano contra el pasto: más tono y sombra
     de piedra.
   - **11.ª corrida (14725bc, 2026-12-17):** 7 de 7 bien en números, a
     ~60 FPS; pero en `v3_kit` la fila tapaba la cabaña, los troncos se
     leían como tablones y el adobe como pizarra. Arreglos: la vista se
     parte en dos (`v3_kit_fila`, `v3_kit_cabana`), troncos redondos con
     cabezas cruzadas y adobe ocre abombado (§2b arriba). El pedestal
     de ~1,5 u del cimiento en la loma sigue anotado para la etapa 5.
   - **12.ª corrida (f19c42d, 2026-12-17): 8 de 8 bien**, a ~60 FPS;
     `v3_kit_cabana` (troncos redondos trenzados, techo a cuatro aguas con
     sus limas, puerta con escalón y dos ventanas) pasa al dueño. Quedan
     para la etapa 5, con las tres de `v3_aldea`: la franja marrón lisa
     entre el cimiento y los troncos (el zócalo de la pared visto de
     frente), el adobe casi negro en la sombra y un larguero de la
     escalera suelto en el aire. Se arreglan en la etapa 5 (abajo).
2. **Kit de formas y materiales.**
   - **2a (hecho):** fantasma **ámbar** al borde del voladizo (con apoyo,
     sin estar sobre algo firme, y una celda más de costado ya no
     tendría: `BuildState.weakSupport`); **faldones de 45°** de tablas,
     tejas y paja (suben 0,47 de modelo: el doble que los de 26°, se
     pisan con `WalkShape.roof45`); **cumbreras** de 26° y 45° (tablas y
     tejas: la celda del medio de un techo de fondo impar, sigue al
     caballete del faldón vecino y sube hasta el centro); **hastial de
     45°** (madera, ladrillo) y **hastial de cumbrera** (madera, con el
     pico al medio); **pared diagonal** (madera, piedra): capa de celda
     propia (`CellLayer.diagonal`), girada 45° de esquina a esquina,
     apoya en sus dos esquinas y choca a lo largo. Foto: `v3_techo45` de
     `--prueba-obra` (casa de 3 × 3 con el techo de tejas a 45°, la
     cumbrera, los hastiales y dos paredes diagonales al lado).
   - **2b (hecho, 2026-12-17):**
     - **Esquinas de techo** exterior (limatesa) e interior (limahoya),
       a 26° y 45°, de tejas y de tablas (8 piezas, capa de techo).
       Son dos faldones que se cruzan en la diagonal de la celda, con la
       pendiente de los faldones (empalman con los vecinos) y una tira
       en la lima. La exterior tiene alero en −z y −x y sube hacia +x +z;
       la interior baja solo en la esquina −x −z. Se pisan con
       `WalkShape.roofOut`/`roofIn` (y sus de 45°): el alto del faldón
       por el lado que menos o más sube. R las gira como a un faldón.
     - **Vigas diagonales** de 26° y 45° (madera): van en el borde un
       nivel arriba de la pared (no chocan con ella en la casilla) y
       suben como el faldón de su celda, justo bajo sus tablas. No chocan
       con el viajero.
     - **Marcos de puerta y de ventana** de piedra, ladrillo, adobe,
       sillar y troncos (10 piezas, pestaña de puertas y ventanas): la
       pared de su material con el hueco (`WallHoleMeshes.doorMask`,
       columnas 1–2 y filas 0–2, o `windowMask`, ½ × ½ con vidrio) y
       un marco más grueso que el automático (jambas, dintel, alféizar).
       El de puerta abre y cierra con la hoja de madera de siempre (está
       en `PieceRecords.leafIds`), choca como la puerta y el asiento le
       pone escalón. Cuestan lo de la pared y 3 madera + 1 cuerda (la
       puerta), o 1 vidrio.
     - **Troncos:** pared, media pared, hastial, poste y viga (la viga
       sostiene un piso como la de madera). Cada tronco es **redondo**
       (prisma de 8 caras, más oscuro abajo: la panza en sombra), de
       grosor algo distinto, con las puntas asomando y cortes claros; en
       cada esquina, entre hilada e hilada, la cabeza cruzada de la pared
       de al lado (dos paredes que se juntan se trenzan), y barro claro
       entre los troncos. Cuestan madera. La pared
       y la media pared de troncos se abren (§5).
     - **Sillar y adobe:** hastial de sillar, media pared y hastial de
       adobe (la media de adobe se abre). El adobe (todas sus piezas) es
       tierra cruda ocre terracota (0,8 0,54 0,32; el tono de antes se
       veía gris azulado en sombra) y cada hilada va abombada, con los
       cantos blandos y la junta más oscura.
     - Fotos: `v3_kit_fila` y `v3_kit_cabana` de `--prueba-obra`
       (antes una sola, `v3_kit`, donde la fila tapaba la cabaña). Se
       arma un plano: adelante, una pared de cada material (madera,
       troncos, piedra, sillar, ladrillo, adobe) sobre pisos; atrás, una
       cabaña de troncos de 4 × 2 con techo de tejas a cuatro aguas y sus
       cuatro esquinas exteriores, la puerta y una ventana en la fachada
       de atrás y otra ventana en el costado −x. La fila se mira de
       frente; la cabaña, de 3/4 desde la bisectriz de esas dos fachadas
       y un poco arriba. `v3.txt` anota cuántas esquinas, marcos y
       materiales se armaron.
3. **Paredes editables.** Rejilla 4 × 4, clic medio / X, marcos
   automáticos, vidrio, caché de variantes. Foto: una pared con ventanas
   abiertas a mano. **Hecha (2026-12-17)**; ver «Cómo quedó» en §5.
   `--prueba-obra` agrega la vista `v3_ventanas`: una pared de cada
   material (piedra con puerta, ladrillo con ventana con vidrio, madera
   con dos ventanitas, adobe con puerta y ventana, sillar con ventana
   grande con vidrio). Los huecos se abren con el pedido `hueco` y
   `v3.txt` anota cuántas paredes quedaron abiertas, que una fila entera
   la rechaza el anfitrión y cuántas variantes hay en la vista.
4. **Modo construcción.** Selección (pieza, caja, construcción entera),
   copiar, pegar, mover, guardar, quitar la selección. Foto: una casa
   copiada y pegada. **Hecha (2026-12-17)**; ver «Cómo quedó» en §7. `--prueba-obra` agrega la vista `v3_copia`:
   elige con doble clic las paredes de `v3_ventanas` (la obra entera),
   las copia y las pega al lado con Enter; `v3.txt` anota cuántas
   piezas se eligieron y copiaron y cuántas paredes pegadas tienen los
   mismos huecos.
5. **Plantillas y migración.** Planos del juego y pueblos con el kit;
   migración de bloques al cofre de devolución. Foto: los 6 planos y una
   aldea.
   - **5a (hecho, 2026-12-17): asiento y aspecto** (lo que dejaron las
     corridas 10–12):
     - **Pilares en loma alta** (§8), **por celda**: cada celda con piso
       a ras lleva cimiento mientras asome hasta `PlanSeat.tallFooting`
       (1,0 u); las que asoman más van sobre vigas bajo cada borde que no
       tenga ya una pieza en el nivel del piso, y pilares solo donde
       hacen falta: en las esquinas de la orilla del piso, uno cada 2
       celdas a lo largo de ella y cada 2 × 2 adentro, y ninguno junto a
       una celda con cimiento (ya carga). En una loma queda un muro de
       cimiento del lado alto y unos pocos pilares del bajo (la 1.ª
       versión decidía por casa, un pilar por esquina de celda: un
       bosque de columnas, corrida 13). Los pilares toman el material de
       la casa: si sus paredes de abajo son más del doble de madera o
       troncos que de piedra, sillar, ladrillo o adobe, **pilotes de
       tronco** (`pilote_tronco`, pieza nueva: un tronco redondo parado
       sobre una piedra tosca, baja hasta el terreno como el pilar) con
       vigas de tronco; si no, pilares de piedra con vigas de madera. El
       piso va en la grilla de niveles (0,735), así que en cualquier loma
       el cimiento asoma hasta un nivel: por eso el corte está algo más
       arriba de uno. «Muy desnivelado» en una celda sobre pilares es un
       pilar que no llega (más de `PillarDepth.max`). Una copia no lleva
       ni los pilares bajo el piso más bajo ni, si los hay, las vigas de
       ese piso (`footingsOf`).
     - **Escalinata de entrada de sillar** (`escalera_sillar`, maciza,
       en vez de la de madera sobre un cimiento que dejaba la losa a la
       vista; las casas de tierra siguen con la de madera): tramos de un
       nivel que bajan derecho hacia afuera de la puerta mientras el
       tramo quede más de medio nivel sobre el suelo, a lo sumo 3; cada
       uno con su cimiento si le queda hueco debajo. La casa de aldea
       pone su punto de afuera pasada la escalinata entera. Sale de
       frente a la puerta, centrada en ella (lo prueba
       `V2ScaleTest.cs`; en la foto de la corrida 13 se veía de
       costado por el ángulo).
     - **Cimiento de piedra, no de yeso:** gris tibio más oscuro
       (0,62 0,58 0,52), sillares en traba corrida (dos por hilada, la
       junta corrida medio sillar), cada uno con su tono, y el mortero
       oscuro en las juntas. El pilar de piedra (sillares con juntas,
       basa tosca y una losa simple arriba, sin capitel de columna) y la
       escalera de sillar (escalones macizos algo más angostos que la
       celda) usan la misma piedra.
     - **Troncos hasta el cimiento:** la pared de troncos no lleva el
       zócalo liso de las demás paredes; su primera hilada baja hasta
       donde llegaba el zócalo.
     - **Adobe con marca de piedra:** en sombra conserva su color (con
       la marca lisa no recibía el relleno de la piedra y se veía casi
       negro); algo más claro (0,84 0,6 0,38).
     - **Escalera de madera cerrada:** costados escalonados de cada
       peldaño hasta el suelo y contrahuellas, sin los largueros finos en
       diagonal.
     - `v3_aldea` mira también los pilares (la casa cuyo cimiento o pilar
       asoma más) y anota cimientos, pilares y tramos de escalinata.
     - Rendimiento: la malla entera de cada pared que se abre se arma
       una vez por tipo (`WallHoleMeshes`); armar una variante con huecos
       pasa de ~2 ms a ~0,9 ms (los troncos redondos la habían subido).
   - **13.ª corrida (b950bd2):** casi todo iba a pilares (un pilar por
     esquina de celda, «un templo»), pilares y escalinata seguían
     blancos y la cabaña de troncos tenía columnas clásicas. Arreglos:
     por celda y pilares espaciados, pilote de tronco, piedra tibia en
     pilar y escalinata (5a arriba). **14.ª corrida (1850cfd): 8 de 8
     bien, aprobada.** Quedan menores: pilote más grueso y redondo
     (ahora 10 caras y radio 0,066) y la piedra algo más oscura a pleno
     sol (0,55 0,52 0,47).
   - **5b (hecho, 2026-12-17): planos, aldeas y migración.**
     - **Planos del juego** con el kit: la cabaña es de troncos (pared,
       marco de puerta y de ventana y hastial de troncos), la casa de
       ladrillo y la torre llevan marcos de ladrillo y de sillar en vez
       de las ventanas y puertas de v2, y el domo del Hobbit tiene en el
       medio un **techo de pasto** (`techo_pasto`, pieza nueva: tablas,
       tierra y pasto con mechones) en vez de bloques de tierra. La plaza
       y el corral no tenían bloques: siguen igual. Las ventanas son
       marcos (piezas del kit, 2b) y no paredes con máscara: así las
       aldeas, que no guardan máscaras, usan lo mismo.
     - **Casas de aldea** con el kit (`FolkHouses.kit`): la de madera es
       de troncos; ladrillo, sillar y adobe llevan sus marcos y su
       hastial (la de adobe conserva la puerta redonda).
     - **Las casas de tierra a cimiento de pieza:** el asiento ya no pone
       bloques de tierra; bajo las celdas y bajo cada loma del terraplén
       va un cimiento de piedra hasta el suelo.
     - **Migración** (§9): al cargar un guardado de antes de v3 los
       bloques se quitan y su costo va a cofres de devolución en el
       centro de su obra; donde una columna de bloques sostenía una pieza
       que no es bloque queda un cimiento de piedra en el lugar del de
       más arriba. Deshacer se olvida y los andamios pierden sus bloques
       pendientes. Se guarda `"v":3`, y `f9hola` lleva la versión de obra:
       el anfitrión no le manda el mundo a un cliente de otra versión.
     - El kit de `--prueba` sube a 150 de madera y de piedra (los
       troncos y los cimientos de las casas de tierra piden más).
     - Pruebas: los 6 planos en una ladera de 15° quedan apoyados, sin
       bloques y sin choques (`V3StiltsTest.cs`); la migración
       (`V3MigrationTest.cs`).
     - Fotos: `v3_plano_hobbit`, `v3_plano_cabana`, `v3_plano_ladrillo` y
       `v3_plano_torre` de `--prueba-obra` (después de `v3_aldea`, a 24 u
       en rumbos nuevos), de 3/4 desde el frente de la puerta; `v3.txt`
       anota marcos, troncos, techo de pasto, bloques (deben ser 0),
       cimientos, pilares y tramos de escalinata.
   - **15.ª corrida (88c56ec):** las 12 vistas arman, con 0 bloques y 0
     sin apoyo, pero v3_plano_hobbit dio 45 FPS y v3_plano_cabana 46,5
     (→ obras unidas, §10). El domo del Hobbit eran bóvedas verdes lisas,
     y el techo de la cabaña la paja de v1 (una plancha verde pálida). Una
     roca tapaba media casa de ladrillo. Arreglos:
     - La **loma** es un montículo de tierra con pasto: tapa facetada con
       relieve (cero en las uniones), alero caído e irregular con la
       tierra asomando, tablas abajo y mechones grandes de tres hojas. El
       techo de pasto del medio sube a 0,28, la cumbre de la loma, con un
       poco de domo. Pieza nueva, **`loma_esquina`**: baja hacia sus dos
       lados de afuera; va en las cuatro esquinas del Hobbit.
     - La cabaña y las casas de aldea de madera llevan **techo de
       tablas**.
     - El encuadre de los planos pide además que las esquinas de la
       huella del lado del ojo se vean.
   - **Corridas 17 a 20:** los tirones se cazaron con el desglose del
     cuadro peor (§10, «Sin tirones»). En la 20 (feb493d), las 12 vistas
     dieron el peor cuadro entre 18 y 25,5 ms y 60 FPS: construcción v3
     cerrada en el juego.
   - **Respaldo antes de migrar (§9):** `BuildingStore.loadWorld` copia
     un `bases.json` de antes de v3 (`v` < 3 o sin `v`) a
     `bases.json.pre_v3.bak`, junto al original y antes de que
     `loadJson` lo migre. No pisa un respaldo que ya esté.
   - **Pendiente (después de la versión de 308de08):**
     - **Esquina de paja:** las esquinas de techo, exterior e interior,
       solo existen de tejas y de tablas. Un techo de paja con vuelta
       queda sin cierre en la lima.
     - **Vigas diagonales a la vista:** no hay ninguna vista de
       `--prueba-obra` que las muestre. Falta una que las arme bajo un
       faldón de 26° y otro de 45° para ver que quedan justo bajo las
       tablas.
     - **Migración con un mundo real:** la de §9 solo se probó con
       tests y con mundos armados por la prueba. Falta abrir un mundo
       real de antes de v3 y revisar tres cosas: los bloques en los
       cofres «Devolución de obra», los cimientos de piedra en lugar de
       las columnas, y que quede `bases.json.pre_v3.bak`.
     - **Tests de tiempo tras el merge:** atlas, cave_network,
       cave_open y vadose_canyon fallaron con el juego abierto (código
       igual al de flora-raygeas d790822). Hay que volver a correrlos
       con la máquina libre.
   - **16.ª corrida (cf41d51):** 12 de 12 arman; 58–60 FPS de media con
     11 obras y 605 piezas, pero con tirones al armar (→ «Sin tirones»,
     §10). Hobbit y cabaña bien. La de ladrillo se vio de costado, del
     hastial: ahora los planos se miran desde 20° del frente de la puerta,
     y si algo tapa se corre hasta ±0,6 rad o se acerca o aleja, sin
     pasar a otra cara. El arco verde translúcido detrás de la roca era el
     brillo de borde del objetivo de la E (`recursos.md` §5.1) sobre la
     roca, no un anillo de zona.
6. **Sin zonas.** Fuera el borde y el tope de obras; la fogata solo
   reaparición.

## 13. Seguir construyendo con el clic mantenido

Dueño, 2026-12-29: «es eso de mantener el ir construyendo… 10 de 10».
`BuildDrag` (`domain/BuildDrag.cs`, Dart puro):

- La pieza puesta con el clic marca una línea o un plano; arrastrar la
  mirada sin soltar pone las siguientes, pegadas y sin saltos. Un poste
  sigue en su **vertical** (arriba o abajo); una pared, en su **plano**
  (a lo largo y en alto); una viga, a lo largo; un piso, techo o bloque,
  en su **nivel**, también sobre el vacío.
- Cuenta lo que se movió la mirada desde el clic: un clic corto pone una.
- Cada pieza paga lo suyo y cumple las reglas de siempre (apoyo, lugar,
  materiales). Donde no se puede, se detiene y la barra dice por qué; lo
  que ya hay se pasa de largo. Un poste que baja
  termina en el tramo que toca el suelo. Se corta bajo tierra y a 10 u de los ojos
  (30 u con la cámara libre). Hasta 10 piezas por segundo.
- Clic en una pieza igual ya puesta: se sigue desde ella.
- Con un poste en la mano, **R** lo pone debajo del piso que se mira (un
  poste no se gira).
- Vallas y caminos siguen pintándose sobre el terreno, como antes; las
  puertas, muebles y máquinas van de a una donde se mira.

## 12. Preguntas abiertas (con la recomendación que se implementa)

1. **¿Se derrumba lo que queda sin apoyo?** → No: no se deja quitar la
   pieza que sostiene a otras (§4). Derrumbes con física quedan para
   después (en coop piden sincronizar trozos que caen).
2. **¿El borde de la base que se pidió el 10/12?** → Se quita (§6): ya no
   hay zona que marcar. Si el dueño quiere ver la grilla de una obra, el
   modo construcción la dibuja.
3. **¿Huecos más finos que 4 × 4?** → No en esta versión: 4 × 4 da
   ventanas de ½ × ½ y puertas de ¼ × 1 y mantiene pocas variantes de
   malla.
4. **¿Rueda de piezas en vez del catálogo?** → El catálogo (Q) se queda;
   una rueda rápida de las 8 últimas piezas usadas entra en la etapa 4 si
   cabe.
