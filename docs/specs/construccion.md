# Spec: Construcción v2 — martillo, grilla 3D, materiales, caminos, escaleras y planos

Estado: **Aprobado** (2026-12-07). **Desde 2026-12-17 lo reemplaza en parte `construccion_v3.md`** (bloques, apoyo, paredes editables, zonas, modo construcción). Lo que pidió el dueño cuenta como
aprobado; las preguntas abiertas van en §14 con la recomendación, que es
lo que se implementa.

Reemplaza la parte de construcción de la fase 9 (antes §1–§6 y §11 de
este spec). **Siguen vigentes sin cambios** el viaje rápido, el equipo
de montura, el establo con compañeras y las macetas: quedaron en §11 tal
cual estaban. La granja (corral, tierra arada) sigue en §12 y manda
`granja.md`.

Código: `src/Features/Building/` (`domain`, `data`, `presentation`).
Pruebas: `pruebas/Features/Building/`.

---

## 0. Pedido del dueño (2026-12-07, «una parte muy importante»)

- Construir **como en Valheim** (martillo en la mano, fantasma que encaja,
  piezas lindas de madera y piedra), **pero sin sus reglas**: nada de
  soporte ni integridad; una pieza puede flotar. Libre **como Minecraft**.
- **Intuitiva y ágil**: que responda en el acto.
- **Grilla que se prende y se apaga**: con grilla encaja; sin grilla, se
  pone donde apuntas.
- Que se pueda hacer: casa del Hobbit, cabañas y casas, pavimentar con
  piedra, caminos de tierra, de piedra y (más tarde) de concreto, un
  pueblo entero con vallas, ventanas y escaleras; escaleras inclinadas y
  verticales (de mano).
- **Materiales**: se minan con el pico y se transforman (arcilla →
  ladrillos). Materiales distintos para construir.
- **Planos**: estructuras de ejemplo bonitas que trae el juego, y que el
  jugador pueda hacer las suyas.

## 1. Lo que cambia respecto de v1

| v1 | v2 |
|---|---|
| Modo B con cámara libre, solo junto a una fogata | **Martillo en la mano**, en 1.ª persona, caminando. La cámara libre (B) queda como «vista de obra» opcional, en cualquier lugar |
| Fundar una base con una fogata | La base nace sola con la **primera pieza** (la fogata ya no hace falta; fundar con fogata sigue valiendo) |
| Un solo nivel a ras del suelo | **Grilla 3D**: niveles de 0,42 u; pisos altos, techos planos, torres |
| Grilla siempre | **Grilla sí / no** (tecla G con el martillo) |
| No en agua ni en pendiente > 25° | Se puede en el agua y en cualquier pendiente (muelles, diques, puentes) |
| 17 piezas | **~45 piezas** en 8 categorías y 7 materiales |
| 5 bases, 400 piezas, radio ≤ 40 u | **24 bases**, **2 000 piezas** cada una, radio ≤ 64 u |
| No se camina sobre piezas | Pisos, bloques, escaleras y techos **se caminan**; las escaleras de mano **se trepan** |

## 2. El martillo y los controles

- **Martillo de obra** (`martillo`, herramienta): receta a mano, palo 2,
  piedra 2, fibra 1; se aprende al recoger piedra. Se elige en la barra
  como cualquier herramienta.
- Con el martillo en la mano (a pie, no montado), donde miras aparece el
  **fantasma** de la pieza elegida: verde si se puede, rojo si no (con el
  motivo abajo). Alcance: **4 u** desde los ojos (~6 celdas).

| Entrada | Qué hace |
|---|---|
| Clic izquierdo | Coloca. **Mantenido**, sigue colocando en cada lugar nuevo que miras (pintar caminos, suelos, bloques, vallas): hasta 10 por segundo |
| Clic derecho | Desarma lo apuntado (devuelve todo), uno por clic (desarmar arrastrando queda para después: es fácil borrar de más). Sobre un andamio quita **solo esa pendiente**; con un plano en la mano lo suelta; con la primera esquina de Ctrl + C la cancela |
| Q | Abre / cierra el **catálogo** (categorías y piezas; clic elige). En la vista de obra es **C** (ahí Q baja la cámara) |
| R / Mayús + R | Gira (de a 90° con grilla, de a 15° sin grilla; las de borde se dan vuelta) |
| Rueda | Gira, como R (Mayús + rueda sigue siendo el zoom) |
| G | **Grilla sí / no**. El estado se ve en el aviso («Grilla» / «Libre») y se recuerda |
| Ctrl + Z | Deshace (lo de la sala, 20 acciones, igual que v1) |
| F | Copiar la pieza apuntada (elige su tipo y su giro: «cuentagotas») |
| Enter | Construye de una todo lo que alcance del andamio que miras (§9.2) |
| Supr | Quita el andamio que miras entero (§9.2) |
| Mayús (mantenida) | El martillo atraviesa los andamios: pone la pieza elegida dentro de uno (§9.2) |
| Ctrl + C | Esquinas de un plano propio (§9.3) |
| B | Vista de obra: cámara libre (WASD, E/Q suben y bajan, rueda acerca) con los mismos clics, alcance 30 u |

- Respuesta: el fantasma se recalcula **cada cuadro** (no a 30 Hz como
  v1) y la pieza aparece en el acto en quien la pone (el anfitrión
  confirma; si rechaza, se va con su polvo). El sonido y el polvo salen
  al colocar.
- Con el catálogo abierto el mouse se suelta y el viajero se queda quieto;
  Q, Esc o elegir una pieza lo cierran.
- El martillo se ve en la mano (3.ª y 1.ª persona) como el pico; sus
  clics los toma la obra, no el tajo.
- Con el martillo, **E** sigue usando lo de delante (cofres, macetas).
- El fantasma va con alfa pareja (sin la marca de superficie del color
  de vértice, que lo dejaba casi invisible en madera) y con una **caja de
  selección** en alambre, verde o roja, del tamaño de la pieza y de al
  menos 0,3 u de alto: un suelo de 4 cm se ve aunque lo tape el pasto.

## 3. La grilla 3D

- Celda horizontal **0,7 u** y nivel vertical **0,735 u** (el alto de
  una pared). Los niveles se cuentan desde el centro de la base (nivel 0
  es el suelo de la fogata o de la primera pieza).

### 3.1 Escala de la obra (2026-12-08, «es muy pequeña»)

El viajero se dibuja ×1,8 (`primera_persona.md` §2): mide **~0,49 u** y
sus ojos van a **0,44 u** del suelo. La obra de v2 estaba hecha para el
viajero viejo (~0,27 u): la pared medía 0,42, el hueco de la puerta 0,32
y la puerta redonda 0,26; no se entraba y en 1.ª persona se veía por
encima de las paredes. Se escala **toda la obra ×1,75**
(`BaseRules.scale`):

| Qué | Antes | Ahora | Respecto del viajero (0,49) |
|---|---|---|---|
| Celda | 0,4 | **0,7** | ~2,5 m |
| Nivel (pared) | 0,42 | **0,735** | ~2,6 m (1,5× el viajero) |
| Hueco de la puerta | 0,32 | **0,56** | 1,14× (una puerta real: ~1,15×) |
| Puerta redonda (Hobbit) | 0,26 | **0,56** (radio de modelo 0,13 → 0,16) | igual que la puerta |
| Muebles (`Snap.free`) | — | **×1,5** | mesa de trabajo 0,24, cofre 0,18 |
| Formas sólidas, caja de apuntar, superficies (tapa del suelo, faldón, escalera de mano) | — | **×1,75** (muebles ×1,5) | — |

- El **medio bloque** (0,37) ya no es un escalón: lleva costados sólidos
  como el bloque y se sube por escalera.

- Las mallas se arman en **unidades de modelo** (las de antes: celda
  0,4, nivel 0,42; `BaseRules.modelCell`, `modelLevel`) y se agrandan al
  armarlas: ×1,75 las de grilla y ×1,5 los muebles (`PieceDef.scale`).
  `PieceDef.height` y `radius` ya devuelven el tamaño en el mundo; las
  formas sólidas y la caja de apuntar escalan igual.
- Lo que no cambia: el paso del viajero (**0,22 u**, es de la física), la
  velocidad de la escalera de mano (1,2 u/s), el radio de las obras, los
  topes de piezas y bases.
- Parcelas y corrales de la granja crecen solos (leen `BaseRules.cell`):
  un corral de 2 × 2 celdas mide 1,4 u.
- **Con grilla**, el fantasma cae en:
  - *celda* (suelos, bloques, escaleras, techos, caminos): el centro de
    una celda de un nivel;
  - *borde* (paredes, ventanas, puertas, vallas, barandas, escalera de
    mano): un lado de celda de un nivel;
  - *esquina* (postes, columnas, establo, corral): un vértice;
  - *libre* (muebles): cualquier punto a 0,1 u.
- **Qué nivel**: si apuntas a una pieza, el fantasma va al lado de la cara
  que miras (como Minecraft: mirar la cara de arriba de una pared pone la
  pared de encima; mirar el borde de un suelo pone el suelo vecino). Si
  apuntas al terreno, al nivel más cercano a ese suelo (redondeado un
  pelín hacia abajo: mejor que asome el pasto a que flote la casa; si el
  terreno asoma, se pica). Las piezas a ras de suelo llevan un **zócalo**
  de 0,15 u bajo tierra (como v1).
- **Ocupado → arriba**: si el lugar ya tiene una pared (o un bloque), el
  fantasma prueba un nivel más arriba: mirar una pared con otra pared la
  apila. Un bloque sobre un **suelo** no sube: va en su propia capa de
  la celda (§7.4).
- **Sin grilla**: la pieza va donde apuntas (sobre la cara que miras, o
  apoyada en el terreno), con su giro de a 15°; puede encimarse con otras.
- Los **caminos** siempre se pegan al terreno (§6), con grilla o sin ella.
- **Ocupado** (con grilla): dos piezas no comparten el mismo lugar (celda,
  borde o esquina del mismo nivel y la misma capa). Sin grilla solo se
  impide poner dos iguales en el mismo punto (< 0,03 u).
- **Sin reglas de soporte**: nada se cae, nada pide estar conectado.

## 4. Bases (anclas de obra)

- Una base es el **marco** de la grilla (centro y «arriba») y la unidad de
  guardado, de deshacer, de cofres y de radio.
- **Nace sola**: al colocar una pieza fuera de toda base, se funda una ahí
  mismo (centro = el suelo bajo la pieza). Sin fogata. Recibe un nombre
  de la lista y, como en v1, «la tierra trae semillas» (3) al que la
  funda.
- Una pieza a menos del **radio** de una base va a esa base (la más
  cercana). Radio: 16 u + 0,1 u por pieza, tope **64 u** (un pueblo).
- **24 bases** por mundo, **2 000 piezas** por base. Entre centros, al
  menos 16 u. Con 24, «Ya hay 24 obras en este mundo».
- Una base sin piezas ni fogata se borra sola (v1).

### 4.1 El borde de la base (2026-12-10, «delimita bien el área de la base»)

El dueño no sabía hasta dónde llegaba su base. El borde es el de la
regla de arriba: la esfera de radio `radio` (16 u + 0,1 u por pieza,
tope 64 u) alrededor del centro; sobre el suelo, en cada rumbo, donde
el suelo corta esa esfera (en una loma queda más cerca en planta).
Dart puro: `BaseBorder` y `BaseCrossing` (`base_border.dart`).

- **Cómo se crea y cómo crece** (sin cambios, ahora dicho en el juego):
  la base nace con su primera pieza fuera de toda base (o al fundarla
  junto a una fogata) y su radio crece solo con cada pieza. No hay
  estandarte ni tótem que mejorar: crecer es construir. (Si el dueño
  quiere un tótem mejorable, entra como pieza que sube el tope; queda en
  §14.)
- **Postes con banderín en el perímetro**, siempre visibles a menos de
  150 u del borde: un poste de madera de 0,85 u (un poco más alto que el
  viajero) cada ~6 u del perímetro (al menos 8; 67 con 64 u), con un
  banderín de tela del color de la base (6 tonos por id). Se arman en un
  isolate sobre el suelo natural y se rehacen cuando el radio cambia más
  de 0,2 u (mientras, se ven los de antes). Una malla por base. Las obras
  que viajan sobre un titán no tienen postes.
- **Anillo en el suelo con la herramienta de obra**: con el martillo en
  la mano (también con un plano elegido) o la azada, una cinta clara de
  0,12 u, levantada 0,07 u, sigue el borde (sin sombra, después de las
  nubes, como los fantasmas). Aparece y se va en el mismo cuadro que la
  herramienta.
- **Aviso al cruzar** (`ui.md` §12, arriba): «Entras a tu base: nombre»
  y «Sales de tu base», una vez por cruce, con 0,6 u de margen a cada
  lado de la línea (parado en el borde no se repite). Al cargar o
  reaparecer no avisa; si la base se borra estando adentro, tampoco.
- **Minimapa**: una línea del borde sobre el mapa la dibuja `mapa_y_marcas.md`
  (pedido a esa sesión) con `BuildState.bases` y `radiusOf`.
- **Pruebas** (`pruebas/Features/Building/base_border_test.dart`): postes
  por perímetro; el anillo solo con martillo o azada; el borde a la
  distancia del radio en un llano y en una loma, sin borde contra un
  acantilado; el aviso una vez, con margen y no al cargar; las mallas.

## 5. Piezas y materiales

### 5.1 Materiales de obra

| Material | De dónde sale | Se ve |
|---|---|---|
| Madera | talar (fase 3) | tablas y troncos |
| Piedra | picar o recoger | piedras irregulares con mortero |
| **Sillar** | mesa de cantero: 2 piedras → 1 sillar | piedra tallada, bloques parejos |
| **Ladrillo** | horno: 2 arcillas → 2 ladrillos | rojo terracota |
| **Teja** | horno: 2 arcillas → 3 tejas | tejado rojo ondulado |
| **Adobe** | a mano: 2 barros + 1 fibra → 2 adobes | ocre liso (paredes de tierra, casa del Hobbit) |
| Paja | fibra (fase 3) | techo de paja |
| **Vidrio** | horno: 2 arenas → 1 vidrio | ventanas con cristal |
| **Grava** | a mano: 1 piedra → 3 gravas | camino de grava |
| **Cemento** | horno: 2 piedras + 2 arenas → 2 cementos | (más tarde) concreto |

- **Arcilla** (`arcilla`) es un material nuevo del pico: dos capas bajo
  la arena de la playa (capas 6–7) y bajo el barro del pantano (capas
  4–5). Se pica de un golpe y también se pone como cubito. Código de
  cubito nuevo al final de `DigMaterial` (`clay`). Orillas de río y lago:
  cuando la rejilla sepa del agua dulce.
- **Estaciones** (piezas que enseñan recetas cerca, como la mesa de v1):
  - **Mesa de trabajo** (v1): lo de v1 (viaje, equipo).
  - **Mesa de cantero** (nueva, libre; piedra 6, madera 2): sillar,
    grava y las piezas de sillar.
  - **Horno** (nuevo, libre; piedra 8, arcilla 4): ladrillo, teja, vidrio,
    cemento. Echa humo y brilla de noche.
  - Las estaciones enseñan **recetas**; las **piezas** no piden estación
    (en v1 la piedra pedía la mesa de trabajo: en v2 ya no, el material
    tallado ya pasó por su estación).
  - «Cerca» es a menos de 3 u, dentro de la misma obra
    (`Crafting.nearStation`).
  - Cerca = a menos de 3 u. `Station.kiln` y `Station.mason` en
    `Recipes.cs`.
- Piezas de piedra y sillar ya **no** piden mesa en la base (eso era una
  regla de v1): las de sillar, ladrillo, teja y vidrio ya cuestan
  materiales que salen de una estación, y eso basta.

### 5.2 Catálogo

Las piezas viejas conservan su id y su índice (lo guardado sigue igual);
las nuevas van al final de `Pieces.all`. Cada pieza tiene **categoría**
(pestaña del catálogo) y **forma de pisar** (§7).

| Categoría | Piezas (material) | Encaje |
|---|---|---|
| Suelos | suelo (madera, piedra, sillar, ladrillo) | celda |
| Bloques | bloque (piedra, sillar, ladrillo, adobe, tierra con pasto), medio bloque (madera, sillar) | celda |
| Paredes | pared (madera, piedra, sillar, ladrillo, adobe), media pared (madera, sillar), hastial (madera, ladrillo) | borde |
| Aberturas | ventana (madera), ventana con vidrio (sillar, ladrillo), ventana redonda (adobe), puerta (madera), **puerta redonda** (madera, para el Hobbit), arco (sillar) | borde |
| Techos | techo de paja, techo de tejas, techo de tablas (inclinados), **loma de pasto** (curva de tierra con pasto: el techo del Hobbit), techo plano = un suelo arriba | celda |
| Escaleras | escalera (madera, sillar) inclinada de un nivel, **escalera de mano** (madera) | celda / borde |
| Vallas | cerca (v1), valla de tablas, baranda (madera), muro bajo (piedra), poste (madera), columna (sillar) | borde / esquina |
| Caminos | camino de tierra, de grava, adoquines (piedra), losas (sillar), ladrillo, **concreto** (cemento) | celda pegada al terreno |
| Muebles y otros | mesa de trabajo, mesa de cantero, horno, telar, yunque, cofre, maceta, farol, nido, altar, establo, corral, lecho de paja, banco, mesa | libre / esquina |

Costos: cada pieza en §15 (tabla de datos de `Pieces.cs`); como regla,
una pared o un suelo cuesta ~2 del material, un bloque ~3, un camino 1.

#### 5.2.1 «Estaciones», lo primero (2026-12-31, pedido del dueño)

- La primera pestaña de la Q es **Estaciones**: mesa de trabajo, cofre,
  horno, yunque, telar, mesa de cantero, leñera, establo, corral y nido,
  en ese orden, cada una con **para qué sirve** y lo que cuesta (en rojo
  lo que falta). Mientras no haya mesa de trabajo, la Q abre ahí.
- Los textos y el orden, en `PieceGuide`. El martillo en la mano dice
  siempre «Q  Piezas y estaciones», y su ficha, que con él se levantan
  la mesa y las demás.
- El ícono de una pieza sin dibujo propio es su malla proyectada.

### 5.3 Cómo se ven

- Mismas reglas que v1 (§15 viejo): facetadas, sin cubos planos, con las
  marcas del material `scenery.gdshader` (veta en la madera, piedra con
  musgo), cada pieza 40–450 triángulos.
- Ladrillo: hileras traslapadas, juntas hundidas, tonos de terracota.
  Sillar: bloques casi parejos y biselados. Adobe: superficie lisa
  apenas ondulada, esquinas redondeadas. Tejas: filas de canales.
- Casa del Hobbit: la **loma de pasto** es un cuarto de cilindro de tierra
  con la tapa verde del prado; cuatro juntas hacen un domo. La puerta y
  la ventana redondas van en una pared de adobe.

### 5.4 Piezas de cobre (2026-12-10, `estaciones.md` §2.2)

El cobre sale de fundir las menas (`picar.md` §14) en el horno. Dos
muebles libres (a 0,1 u, como el farol), sin cuerpo que choque:

| Pieza | Costo | Qué hace |
|---|---|---|
| Farol de cobre (`farol_cobre`) | lingote de cobre 1, vidrio 1, resina 1 | Alumbra como el farol de madera (`PieceUse.lantern`: se enciende de noche con la ayuda de la base). Poste con brazo y caja de vidrio con marco de cobre y techito con verdín. |
| Veleta de cobre (`veleta_cobre`) | lingote de cobre 2, palo 2 | Adorno: un mástil con la cruz de los rumbos y una flecha que apunta **de donde viene el viento** (`WindField.direction`) y se mece con las ráfagas (vaivén de 0,08 rad en calma a 0,43 rad en ráfaga plena). |

- La flecha es una pieza aparte de la veleta, como la hoja de una
  puerta (§7.3): mismo índice de prototipos (`PieceRecords.leafIds`) y la
  clave negativa. Se vuelve a poner 5 veces por segundo, solo en las bases
  a menos de 60 u, y solo si giró más de 0,01 rad.
- Pruebas (`pruebas/Features/Building/CobreTest.cs`): costo, uso, mallas,
  prototipos de hoja sin choques y la punta contra el viento con
  cualquier giro de la pieza.

## 6. Caminos y pavimento

- Son losetas de una celda que **siguen el terreno**: se apoyan en el
  suelo bajo su centro y se **inclinan** con la ladera (la normal del
  terreno), 0,05 u de alto, con un zócalo de 0,18 u. No usan niveles.
- Se pintan arrastrando el clic (§2): cada celda nueva bajo la mira se
  pavimenta y cobra 1 del material.
- Con grilla, en celdas; sin grilla, la loseta va al punto exacto y gira
  libre (para senderos curvos).
- Un camino sobre otro camino lo **reemplaza** (cambia el material sin
  desarmar a mano): devuelve el viejo y cobra el nuevo.
- No se pone sobre la huerta (`granja.md`: `placeGuard`).
- Esconder el pasto v2 bajo el camino (como los trozos de voxels,
  `GrassTilesRenderer.hiddenAt`) **queda pendiente**: el pasto es de otro
  sistema y su API de huecos es por trozo de voxels, no por celda. Por
  ahora la loseta va 3 cm sobre el terreno, inclinada con él (`n`).
- **Concreto**: el material existe ya (cemento del horno). «Más tarde»
  queda para piezas de concreto de obra (paredes lisas, losas grandes).

## 7. Caminar sobre lo construido y trepar

La física no conoce las piezas: pregunta `FlightWorld.surfaceRadius`. La
construcción pone **un piso por base cercana** en
`PlanetFlightWorld.floors` (como el pedestal de los santuarios):

- `WalkSurfaces` (dominio) arma, cuando cambia la base, una tabla por
  celda con las **superficies que se pisan**: tapa de suelos, bloques,
  medio bloques y techos planos; rampa de las escaleras (alto lineal a
  lo largo); faldón de los techos inclinados.
- La pregunta es: **la superficie más alta que no pase de los pies + 0,22
  u** (un escalón: alcanza para un suelo de 0,07, un camino o el borde de
  una escalera; no para un medio bloque de 0,37 ni un bloque de 0,735,
  que desde §3.1 se suben con escalera). Así, bajo un piso alto se camina por abajo; encima,
  por arriba; y la escalera te sube de a poco. Fuera de toda pieza, null
  (manda el terreno).
- La base pone su piso (`floors[('obra', 0)]`) solo con el viajero a pie
  dentro de ella (radio + 1 u); lo saca al alejarse o al montar. Los
  caminos no entran a la tabla (van pegados al terreno).
- **Escalera de mano**: mirándola y yendo hacia adelante, subes a
  **1,2 u/s**; hacia atrás, bajas; quieto, te quedas colgado. Arriba
  sales caminando al piso de encima. Choca de frente (no la atraviesas).
  El paso es fijo (120 Hz, `FixedStep`): sube `1,2/120` u por paso.
- Paredes, ventanas, puertas (los marcos), vallas, bloques, columnas y
  muebles sólidos **chocan** (cápsulas de `obstacles`, por base, como v1;
  los bloques con 4 cápsulas bajas de su contorno).

### 7.1 Escaleras y choques (2026-12-09, «revisa que se puedan poner escaleras»)

- **Todo suelo se pisa**: los de sillar y ladrillo no entraban a la tabla
  (`PieceDef.walk` solo conocía los de v1) y en un piso alto de esos se
  caía al de abajo. Ahora toda pieza de la pestaña Suelos es losa.
- **Las escaleras van en su propia capa de la celda**
  (`CellLayer.stair`): se ponen en el terreno, **encima de un suelo**
  (antes «Ya hay algo aquí», así que dentro de una casa con piso no
  entraban) y sobre el piso de arriba; contra una pared, en la celda de
  este lado. No comparten celda con un bloque, un medio bloque ni otra
  escalera (ni al colocar ni al proyectar un plano).
- **Escalera, de costado y por detrás**: en cada costado, dos varas
  horizontales (a 0,02 u y 0,2 u) desde donde la rampa pasa de un
  escalón hasta la punta, 0,075 u por fuera del borde; atrás, una baja
  (0,1 u) bajo la punta. El que sube no las toca, ni las patas de una
  montura más ancha que la escalera (§7.3); de costado o desde atrás ya
  no se atraviesa. (Varas inclinadas siguiendo la rampa empujaban hacia
  atrás a la montura; una trasera a 0,3 u la alcanzaban sus patas.)
- **Pisos altos y techos, desde abajo**: `WalkSurfaces.headroom` da
  hasta dónde pueden subir los pies sin meter la cabeza (0,45 u) en lo de
  arriba (la cara de abajo de un suelo, bloque o escalera; la del techo,
  0,16 u bajo el faldón). A pie y en el aire, `_updateFloors` baja al
  viajero a ese tope y corta la subida: saltando se da la cabeza y se
  vuelve a caer; antes el salto (~0,73 u) alcanzaba el piso de arriba y
  te subía encima. (Primero fueron varas sólidas bajo la losa, pero
  empujaban de costado a la montura que pasaba por debajo y la hacían
  cruzar la pared: la prueba de §7.2 lo encontró.)
- Montado, las patas chocan con lo bajo (cercas, muros, medias paredes:
  `granja.md` §6.1, c1ca6c3). Montado también se pisa la obra (§7.3).
- Las puertas no se cierran: el hueco siempre deja pasar y el marco no.
- Para ver las formas: `--choques` (`granja.md` §6.1) dibuja las
  cápsulas cercanas.
- Pruebas (`V2CollisionTest.cs`): el viajero de verdad
  (`FlightPhysics`, 120 Hz) camina y corre contra cada pieza: cada pared,
  ventana y valla en hilera (a pie, montado bajo y alto; de frente, de
  lado y en diagonal), muebles, postes, bloques; puertas y arco (pasa por
  el hueco, no por el marco ni la unión); salto bajo cada suelo y techo;
  escalera en los 4 giros, en el terreno, entre paredes y sobre un suelo
  (sube y baja caminando y corriendo, sin caerse ni trabarse); de
  costado; de la escalera a un bloque; resbalar por una pared de 5
  tramos, pasillo de piso alto, esquina y una casa con puerta.

### 7.2 Prueba de obra (2026-12-09)

- **Mayús+F12** con `--prueba`: arma delante del viajero la **obra de
  prueba** (`ObraProbe.blueprint`, 7 × 4 celdas): un suelo de 3 × 2 con
  una escalera encima que sube a un piso alto de 3 × 2, una pared de 4
  tramos con una puerta y una cerca de 4 tramos. Se proyecta como un
  plano (se asienta igual: cimiento en pendiente) y se construye entera
  con el kit.
- **`--prueba-obra [carpeta]`** (con `--prueba` implícito): a los 20 s,
  con el viajero parado, arma la obra de prueba y corre
  `ObraProbe.report` sobre el terreno de verdad (`floorRadius` y los
  choques del mundo, con la física del viajero y de una montura de
  tierra de tamaño 1,2, asiento 0,7 u): sube y baja la escalera
  caminando y corriendo, empuja contra la escalera de costado, salta
  bajo el piso alto, contra la pared y la cerca (de frente y en
  diagonal, a pie y montado), contra la puerta cerrada (a pie y
  montado), por la puerta abierta y contra su marco, resbala por la
  pared y, montado, sube y baja la escalera. Deja la puerta cerrada.
  Escribe
  **`prueba_obra.txt`** en la carpeta (o donde se abrió el juego): la
  primera línea «Prueba de obra: N bien, M fallas»; cada otra
  «BIEN», «FALLA» o «NOTA» con lo que midió.
- Después pasa por tres **vistas fijas** y escribe el nombre de cada
  una en `estado.txt` cuando está lista (un script de afuera saca la
  captura, como `--foto-titanes`): `escalera_costado`,
  `jugador_arriba` (el viajero en el piso alto) y `contra_pared` (pegado
  a la pared, del lado de la cerca). Al final, «fin».
- La misma prueba corre en `flutter test` (`ObraProbeTest.cs`),
  asentada con `PlanSeat` en un suelo liso, cinco lomas y dos terrenos
  con baches: ninguna «FALLA». La única nota: si la montura cabe por la
  puerta abierta (no: la puerta es para el viajero).
- En el juego la prueba choca solo con la obra (sobre el terreno de
  verdad): un árbol o una piedra que quedó adentro no cuenta como falla
  de la obra. La segunda corrida (849d1d5, 34 bien y 3 fallas) se trabó
  al pasar por la puerta abierta y una montura se metió en diagonal
  bajo una unión de la pared, donde el terreno bajaba más que en los
  tres puntos que se miraban.
- **Lo que encontró la primera corrida en el juego** (63d7eaa, 20 bien y
  9 fallas): en una loma la obra queda al nivel de su punto alto y la
  pared, la puerta y la cerca, sueltas (sin piso a ningún lado), flotan
  sobre el terreno: se pasaba por debajo, a pie y montado. Ahora
  `PieceRecords.solids` recibe el alto del terreno y, para una pieza de
  borde suelta hasta tres niveles por encima del suelo, repite su fila
  de cápsulas más baja cada 0,25 u hasta el punto más bajo del terreno
  a lo largo de todo el tramo (hasta las uniones) y a 0,4 u a cada
  lado (las patas de una montura). Con piso a un lado
  (una casa, un balcón) no: abajo hay cimiento, o se puede pasar. Las
  paredes y la puerta chocan además hasta arriba (0,40 de modelo, el
  dintel): una montura que cae de un piso no se las salta.
- **Corrida en `--release` (2026-12-11, sobre 916d3a2)**: 37 bien y 0
  fallas en una loma suave (la única nota sigue siendo que la montura
  no cabe por la puerta abierta); el fantasma del bloque, BIEN en sus
  dos vistas.
- **La casa de un plano** (2026-12-11, pendiente 1 de §16): al terminar
  las vistas de la obra, `--prueba-obra` lleva al viajero a 9 u de ella
  (del lado de la pared), proyecta delante el plano **Casa de
  ladrillo** con `BuildHammer.buildPlanAhead` (como con el plano en la
  mano) y la construye entera con el kit. Pasa a 3.ª persona, guarda el
  martillo y saca tres vistas: `casa_frente` (delante de la puerta, en
  diagonal y alto), `casa_lado` (desde la esquina de atrás) y
  `casa_adentro` (recién entrando por la puerta). En cada una mide los
  FPS los 2 s antes de la foto y escribe **`casa.txt`**: «BIEN casa: N
  piezas construidas» (o FALLA con lo que no se pudo) y, por vista,
  BIEN si la media es ≥ 58 FPS y el peor cuadro < 25 ms. Primera
  corrida: 62 piezas, 60 FPS y 17,5–18 ms de peor cuadro en las tres.
- **Lo que vio la casa**: a media altura de las paredes de ladrillo
  salía una franja gris ondulada. Era el faldón de las paredes del piso
  alto (baja 0,15 de modelo para tapar huecos en pendiente): bajaba
  dentro de la pared de abajo con ±0,03 de grosor, por fuera de su
  mortero (±0,027) y entre sus ladrillos, y peleaba con ellos. Ahora el
  faldón va de ±0,022, dentro del mortero (`_v2WallSkirt`; ladrillo y
  adobe): en el piso alto no se ve y en el suelo sigue tapando el hueco.

### 7.3 Puertas que se cierran y montura en la obra (2026-12-09)

- **Puertas** (`PieceUse.door`: la de madera y la redonda): **E** abre
  o cierra (`'puerta'` al que manda, `BuildState.openDoors`, se guarda
  en `puertas` y viaja en el coop). Nacen **cerradas**: la hoja tapa el
  hueco (cápsulas en `PieceRecords.solids`) y no se pasa, ni a pie ni
  montado; abierta, la hoja gira 1,45 rad hacia adentro y el hueco deja
  pasar como antes. La hoja es su propio prototipo
  (`PieceRecords.leafPrototype`, `PieceMeshes.doorLeaf` y `leafPose`),
  con la clave negativa de la pieza; el arco no tiene hoja.
- **Montado se pisa la obra**: `_updateFloors` usa los pies de la
  montura (su centro menos `groundOffset`) cuando vas montado, así que
  la montura de tierra, o el ave en el suelo, camina sobre pisos y
  sube y baja escaleras como a pie. Sin escalera de mano ni golpe de
  cabeza (eso, solo a pie).

### 7.4 Bloques sobre un suelo y el fantasma delante de las nubes (2026-12-09)

Lo que vio el dueño (47e3de0): con un piso de madera puesto, el bloque
de piedra no se podía poner encima; el fantasma verde salía en el aire,
detrás de una nube, y parecía un cubo gigante.

- **Por qué**: el bloque y el suelo iban en la misma capa de la celda.
  Al mirar la cara de arriba del piso, el lugar del nivel 0 estaba
  ocupado y el martillo subía el bloque un nivel (0,735 u): quedaba
  flotando a 0,67 u sobre las tablas. Y el fantasma, translúcido, no
  dejaba su profundidad: las nubes, que se pegan después de la escena
  según la profundidad, lo tapaban como si estuviera en el cielo.
- **Los bloques tienen su capa** (`CellLayer.block`, al final de la
  lista: el índice va en la clave del lugar). Un bloque o medio bloque
  entra en una celda con suelo de su nivel (apoyado: tapa el suelo, que
  sigue ahí) y no con otro bloque ni con una escalera (§7.1). Un suelo
  también entra donde hay un bloque. La huerta y los corrales miran las
  dos capas: un bloque en el nivel 0 tapa la tierra como un suelo.
- **Qué se apila**: mirando la cara de arriba de un suelo, el bloque
  va en esa celda y ese nivel; la de arriba de un bloque, el nivel de
  encima; la de un costado, la celda vecina (Minecraft). Contra una
  pared, en la celda de este lado.
- **El rayo** (`PieceRecords.rayHit`): choca con toda pieza de las
  bases cercanas, en el marco de la pieza (resta de vectores, sin
  invertir la matriz a radio 12 500). Sin pieza ni terreno a su
  alcance (4 u; 30 u en la vista de obra), **no hay fantasma**.
- **El fantasma deja su profundidad** a lo que se dibuja después
  (`ghost.gdshader`, `effects_depth`): las nubes y los rayos de sol van
  detrás de él, como del resto de la obra. Sigue translúcido (no tapa
  la profundidad de lo que está detrás dentro de la escena).
- Pruebas: `AimStackTest.cs` (un piso puesto; el rayo a su cara de
  arriba la toca con la normal hacia arriba a radio 12 500, y el bloque
  cae en esa celda, nivel 0, sin «Ya hay algo aquí»; sobre un bloque,
  nivel 1; contra una pared, la celda de este lado). En el juego, con
  `--prueba-obra`, dos vistas más: `bloque_sobre_piso` y
  `bloque_contra_pared`.

## 8. Agua (con la sesión de clima)

- Toda pieza dice si **retiene agua** (`PieceDef.watertight`): bloques,
  paredes de piedra, sillar, ladrillo y adobe, suelos de piedra, sillar y
  ladrillo, muro bajo. La madera también, salvo vallas, barandas,
  ventanas y puertas abiertas.
- API de dominio para el agua líquida: `BuildState.watertightAt(base,
  i, j, nivel)` y `WaterWalls.cellsOf(base)` (celdas y bordes estancos de
  cada nivel), en el marco de la base. El agua que corre la consulta
  para no pasar.
- Se puede construir en el agua (muelles, diques, canales de piedra).

## 9. Planos

### 9.1 Planos del juego

Generados por código (Dart puro, `Blueprints`), fijos y lindos, con
piezas de §5. Cada uno es una lista de piezas con (tipo, celda, nivel,
giro) relativa a su esquina:

| Plano | Tamaño (celdas de 0,7) | Lleva |
|---|---|---|
| Casa del Hobbit | 5 × 5 (3,5 u) | frente de adobe con **puerta redonda al medio** y dos ventanas redondas, paredes de adobe, suelo de madera; el **domo va encima** (lomas de pasto alrededor y tierra con pasto en el medio, en el nivel 1): adentro todo es piso libre. Farol, mesa, banco y cofre |
| Cabaña de troncos | 4 × 2 | suelo y paredes de madera, puerta, ventanas, techo de paja a dos aguas con hastiales, mesa de trabajo, cofre |
| Casa de ladrillo | 4 × 2, dos pisos | ladrillo, ventanas con vidrio, escalera interior (sube al este), piso alto, hastiales de ladrillo y techo de tejas, mesa, cofre |
| Torre de vigía | 2 × 2, cuatro niveles | sillar, arco, escalera de mano por nivel, baranda y farol arriba |
| Plaza del pozo | 5 × 5 | losas, pozo de muro bajo, cuatro columnas, faroles y bancos |
| Corral con establo | 6 × 8 | establo, valla de tablas con portón, postes, camino de grava, nido |

- **Las casas sirven de casa**: se entra por la puerta sin nada que la
  tape (ni adentro ni afuera), el techo queda a un nivel entero (0,735 u)
  y quedan al menos **3 celdas de piso libres** (sin muebles, escaleras
  ni bloques) para el lecho, la fogata y moverse; el cofre ya viene. Lo
  prueban las pruebas de `Blueprints`.
- Los techos a dos aguas son de **una celda por faldón** (sube 0,42 por
  celda): por eso la cabaña y la casa tienen fondo 2 (5 m humanos). Un
  faldón más largo queda para otra pieza.

### 9.2 Cómo se colocan (recomendación de §14)

- En el catálogo, pestaña **Planos**. Cada ficha dice su **costo total**
  (con íconos) y, en rojo, **lo que te falta** (inventario y cofres de
  la obra donde estás).
- Con el martillo se ve el plano entero como fantasma azul claro (una
  malla unida, `PlanMeshes`); R o la rueda giran de a 90°; clic lo
  **proyecta**; clic derecho suelta el plano. Fuera de toda obra,
  proyectar la funda (como la primera pieza).
- **Se ancla delante de ti** (2026-12-08, «el fantasma aparece con el
  jugador adentro»; `PlanAnchor`, Dart puro): a pie, el plano no sigue
  al rayo de la cámara sino al viajero. Va en la dirección horizontal en
  que miras, con su **borde cercano a 1,5 u** de tus pies (encajado a la
  celda, así queda entre ~1,15 y ~1,85 u), y se mueve contigo. Igual en
  1.ª y en 3.ª persona, así la casa entera queda a la vista y nunca
  apareces dentro. Si el centro cae en una obra (o a menos de su media
  diagonal), va en la grilla de esa obra; si no, funda una nueva ahí. En
  la vista de obra (B, cámara libre) sigue centrado en la celda que
  miras.
- Mientras proyectas se ve el **contorno del piso** pegado al suelo
  (cinta azul clara; roja si no va) y una **flecha** en el suelo, afuera
  de cada puerta (o arco) del nivel 0, que apunta hacia ella.
- **Si no va, dice por qué** en el aviso de abajo y al hacer clic: «Hay
  agua: busca tierra firme» (alguna celda de la huella sobre el agua),
  «Muy desnivelado…», «Muy cerca de…», «Choca con…», «Fuera de…».
  Sin suelo a la vista: «Mira hacia tierra firme».
- **Se ve claro**: la silueta y el andamio usan su propia opacidad
  (silueta 0,55, andamio 0,4), sin la marca de superficie del color de
  vértice (que los dejaba en ~0,1 en madera, igual que le pasaba al
  fantasma de una pieza, §2).
- **Se asienta en el terreno** (`PlanSeat`, Dart puro): se mira el suelo
  en el centro y las esquinas de cada celda de la huella. El plano va al
  nivel de grilla que deja el piso **a lo sumo 0,1 u bajo el punto más
  alto** (nada queda enterrado). Donde el suelo queda más de 0,12 u por
  debajo, bajo cada celda con pieza de celda a nivel 0 (suelo, bloque,
  loma) se agrega un **cimiento**: bloques de piedra hacia abajo hasta el
  terreno (entran en el costo y en el andamio). Los caminos del plano van
  pegados al suelo, como al ponerlos a mano (§6). Si el desnivel de la
  huella pide más de **2 bloques** de cimiento, el fantasma va rojo:
  «Muy desnivelado: busca un lugar más plano».
- **Preparar el suelo** (2026-12-09): en una loma, antes de proyectar se
  puede **aplanar con el pico** (Mayús + clic, `picar.md` §1.1): corta y
  rellena hasta un nivel fijo, y lo cortado da tierra y piedra. Para un
  piso más alto que el suelo, **terraplén** con Mayús + clic derecho
  (`picar.md` §1.2). Lo aplanado queda de tierra (también sirve para la
  huerta, `granja.md` §4.2); el cimiento automático sigue para lo que
  falte.
- **Escalón de entrada**: si una puerta (o arco) del nivel 0 queda más de
  0,15 u sobre el suelo de afuera, el plano agrega una **escalera** en la
  celda de afuera, del nivel de abajo hasta la puerta (con cimiento
  debajo si hace falta). Así, con el paso de 0,22 u, siempre se entra.
- **Casas de tierra** (2026-12-08, «se lee como una caja en pilotes»):
  un plano con lomas de pasto (la casa del Hobbit, o uno propio con
  lomas) no se levanta sobre piedra: su cimiento es de **bloques de
  tierra con pasto**, y en cada celda de afuera del borde (menos en el
  lado de la puerta, que queda a la vista con sus ventanas y su
  escalera) donde el suelo queda más de 0,12 u
  bajo el piso se arma un **terraplén**: bloques de tierra hasta el
  suelo (a lo sumo 2) y encima una **loma** que sube hasta la pared. En
  pendiente, la casa queda metida en un cerro de pasto. No se hunde en
  la ladera: el terreno entraría al piso de adentro.
- **Choques**: cada pieza se prueba contra lo construido y contra las
  pendientes de otros andamios (`BuildState.planClashes`, las mismas
  reglas que poner una pieza). Si alguna choca, el fantasma va rojo, las
  que chocan llevan una caja roja y el aviso dice con qué («Choca con
  pared (3)»); no se proyecta. El anfitrión lo vuelve a mirar.
- Después de proyectar **se suelta el plano** (2026-12-08: con el plano
  en la mano, su fantasma rojo tapaba el andamio recién puesto y el clic
  atravesaba las pendientes). Para poner otro igual, se vuelve a elegir
  en el catálogo. Clic derecho o elegir una pieza también lo suelta.
- La proyección es un **andamio**: queda en el mundo (y se guarda) como
  piezas pendientes, azules y transparentes (una malla unida por
  andamio, que se rearma al construir una), sin costo.
- Apuntar a una pieza pendiente y hacer clic la **construye** (cobra esa
  pieza). **Enter** construye de una todas las que alcancen, de abajo
  hacia arriba, y avisa cuántas y qué falta para el resto: «Construidas
  38 de 74 · Faltan: 16 tabla, 4 teja» (o «… · 3 no caben» si alguna
  choca con algo puesto). Las que no se construyeron quedan como
  andamio pendiente (azul translúcido). Si termina, «¡Casa del Hobbit
  construida!» o «¡Corral con establo construido!»: concuerda con el
  género del nombre (su primera palabra, `Blueprint.builtWord`). Clic derecho quita esa pendiente sola (cambio
  `pendiente_quitada`); **Supr** quita el andamio entero.
- Mirando un andamio, el aviso dice lo que falta para terminarlo
  («Faltan: 12 tablas, 4 sillares» o «Tienes todo: Enter»).
- **Mayús mantenida** atraviesa los andamios: se pone la pieza elegida
  dentro de uno sin construir sus pendientes.

### 9.3 Planos propios

- Con el martillo, **Ctrl + C** en una esquina y luego en la otra marca
  la huella (de celda a celda). Entre la primera esquina y donde miras se
  ve una **caja** dorada de alambre; su alto va del pie más bajo al tope
  más alto de las piezas dentro de la huella, y eso es lo que se guarda
  (todos los niveles, sin importar dónde apuntaste). Clic derecho cancela
  la esquina. Se guarda con nombre automático («Plano 3»). En la pestaña
  Planos, clic derecho sobre uno propio lo borra.
- Los planos propios son del **jugador** (`jugador_construccion.json`),
  no del mundo: viajan contigo a otro mundo y otra sala. Máximo 500
  piezas por plano, 40 planos.
- Se colocan igual que los del juego. En coop, al proyectar uno, el
  andamio viaja como cambio (`proyectado`), así todos lo ven.

## 10. Coop y guardado

- Igual que v1: el anfitrión decide, los demás piden, todos aplican.
  Mensajes `f9pedido`, `f9cambios`, `f9hola`, `f9mundo`.
- Cambios nuevos o ampliados:
  - `construida` lleva el nivel en `h` (ya existía) y opcionalmente la
    inclinación de un camino (`n`, la normal del terreno en el marco de
    la base) y si se puso libre (`l`). El pedido `construir` sin `b` y
    con `fb` (centro y arriba) funda la base: el anfitrión emite
    `fundada` y luego `construida`, validando contra la base que nacería
    (y sin pagar con cofres, que todavía no hay).
  - Un camino que reemplaza a otro: el pedido lleva `reemplaza` (id del
    viejo) y el anfitrión emite `desarmada` (devuelve) y `construida`.
  - `proyectado` (un plano: base, id del andamio, lista de piezas
    pendientes) y `andamio` (quitar un andamio). Construir una pendiente
    es un `construida` con `a` (andamio y su índice), que la saca.
    Pedidos: `proyectar` (`b` o `fb`, `nombre`, `p`), `quitar_andamio`
    (`i`), `construir` con `a` (la pendiente tiene que seguir ahí, la
    misma) y `construir_todo` (`i`, índices `x`, un solo pago: todas o
    ninguna; el pago va en el primer `construida`). Los andamios se
    guardan con el mundo (`andamios`).
- Todo estado es Dart puro (`BuildState`, `WalkSurfaces`, `Blueprints`) y
  se prueba solo. Lo guardado de v1 se lee igual (v1 → v2 sin pérdida:
  los niveles salen de `h`).
- Guardado: `mundos/<semilla>/bases.json` (con `"v":2` y los andamios) y
  `jugador_construccion.json` (los planos propios y lo de v1).
- **Migración de escala (§3.1)**: `bases.json` sin `"v"` o con `"v"` < 2
  se lee multiplicando **x, z y h** de cada pieza, pendiente de andamio y
  entrada de deshacer por 1,75 (están en el marco de su base: se agranda
  alrededor del centro, que no se mueve). Los índices de celda no
  cambian, así que parcelas, corrales y cofres (por id) siguen igual. Se
  escribe con `"v":2` y no se vuelve a aplicar. Los planos propios llevan
  `"v":2`; uno sin versión se agranda igual al leerlo. El anfitrión manda
  el mundo ya migrado.

## 11. Lo que sigue de v1 sin cambios

Viaje rápido, equipo de montura, establo con compañeras que ayudan y
plantas de Ecos en macetas siguen como en v1: su texto está en el
**Anexo A** (al final), sin cambios. El viaje sale de fogatas y
santuarios, la mesa de trabajo sigue enseñando sus recetas, y el establo
y las macetas se colocan con el martillo como cualquier pieza.

## 12. Granja

Manda `granja.md`. Lo de construcción: el **corral** es una pieza de
esquina (4 × 4 celdas, al final de la lista de v1); la tierra arada no es
pieza (vive en `FarmState`). La granja engancha `BuildState.placeGuard`
(no hay suelo ni camino sobre la huerta) y `dismantleGuard` (no se
desarma un corral con animales). Los cofres (pieza) guardan lo que dice
`inventario.md` (sesión de interfaz).

## 13. Rendimiento (60 FPS en una GTX 1060)

| Qué | Presupuesto |
|---|---|
| Dibujos de piezas | una `InstancedMesh` por **tipo en uso** (no por pieza); un pueblo típico usa 15–25 tipos → ≤ 25 dibujos + sombra |
| Triángulos | piezas de 40–400; **LOD**: a más de 70 u de la cámara la base pasa a la capa lejana con una **malla simple** por tipo (≤ 12 triángulos: caja o cuña con el color medio, `PieceMeshes.lod`) y sin sombra; vuelve a la cercana a menos de 60 u |
| Fundido | entra con dithering (0,5 s) y escala 0,85 → 1; se va achicándose (0,35 s); a lo lejos se desvanece entre 220 y 260 u; cambio de LOD con el dithering cruzado del material (sin salto) |
| Andamios | una malla unida por andamio (se rearma al cambiar, ≤ 2 ms por 200 piezas), sin sombra, sin LOD (solo a menos de 120 u) |
| Fantasma de un plano | el cuerpo (todo menos caminos y cimientos) se une **una vez por plano y giro** en el marco del plano y se mueve con la matriz del nodo; al cambiar de celda solo se rearma lo variable (caminos, cimientos, cajas de choque: decenas de piezas) y se miran ≤ 63 puntos de terreno. Prueba: el corral (6 × 8) moviéndose sobre una loma a 60 FPS en `--release` |
| CPU por cuadro | fantasma: un rayo contra las piezas de la base cercana (rejilla por celda, no la lista entera) y el terreno: ≤ 0,3 ms. Piso que se pisa: búsqueda en la tabla de celdas, O(1) |
| Al cambiar algo | la base cambiada rearma su tabla de pisos y sus cápsulas: ≤ 1 ms para 2 000 piezas |

Prueba: un pueblo de 1 500 piezas (el plano repetido) a la vista, 60 FPS
en `flutter build windows --release`.

## 14. Preguntas abiertas y la recomendación que se implementa

1. **¿Piezas o cubitos?** → **Piezas** para construir (lindas, con forma,
   baratas de dibujar instanciadas); los cubitos del pico siguen siendo
   el **terreno**. Los **bloques** (§5.2) dan la sensación de Minecraft
   dentro de la grilla de piezas. Se mezclan así: las piezas se apoyan en
   el terreno con cubitos (el rayo usa `surfaceRadius`, que ya incluye
   `voxelGround`); picar bajo una pieza no la mueve (no hay soporte).
   Convertir piezas en cubitos o al revés: no.
2. **¿Planos enteros o pieza por pieza?** → **Andamio** (§9.2): se
   proyecta entero gratis y se llena pieza por pieza o de una con Enter.
   Así un plano grande no exige juntar todo antes, y es tranquilo.
3. **¿Fogata para fundar?** → No: la primera pieza funda (§4).
4. **¿Cámara libre o martillo?** → **Martillo** en 1.ª persona como
   Valheim (lo principal); la cámara libre queda en B para obras grandes.
5. **¿Pendiente y agua?** → Se permite todo (libre). El zócalo de 0,15 u
   esconde los huecos en laderas suaves; en las fuertes conviene un
   bloque o una columna abajo (se ve como pilote).
6. **¿Concreto ya?** → El material (cemento) ya; las piezas de concreto
   de obra, en una pasada siguiente (la loseta de concreto ya está).
7. **¿Los muebles pisan la grilla?** → Libres, a 0,1 u, como v1.
8. **¿Estandarte o tótem que agranda la base?** (2026-12-10, §4.1) → No
   por ahora: el radio crece con las piezas y el borde ya se ve (postes,
   anillo, aviso). Si el dueño lo quiere, un tótem de tres niveles que
   sube el tope (64 → 96 → 128 u) sería una pieza más, sin cambiar la
   regla de las piezas.

## 15. Datos y pruebas

- Datos: `Pieces.cs` (catálogo con categoría, forma de pisar,
  estanqueidad, costo), `BuildMaterials.cs` (objetos y recetas
  nuevas), `Blueprints.cs` (planos del juego y captura de planos
  propios), `BuildGrid.cs` (encaje 3D), `WalkSurfaces.cs` (pisos).
- Pruebas (`pruebas/Features/Building/`):
  - encaje con grilla: celda, borde, esquina y nivel desde un golpe en el
    terreno y desde la cara de una pieza (arriba, al costado);
  - sin grilla: punto exacto, giro de a 15°, encimar;
  - lugar ocupado por nivel; dos iguales en el mismo punto;
  - la base nace con la primera pieza; radio y topes;
  - pisos: la más alta bajo los pies + escalón; bajo un piso alto se
    pasa por abajo; rampa de la escalera; escalera de mano sube y baja;
  - caminos: inclinación con el terreno, reemplazo de material;
  - recetas: estaciones, arcilla → ladrillo, teja, vidrio;
  - planos: cada plano del juego entra en su caja, sin dos piezas en el
    mismo lugar; proyectar, construir una, construir todas, quitar;
    capturar un plano propio y colocarlo girado da las mismas piezas;
  - guardado v1 → v2 y v2 ida y vuelta;
  - mallas: cada pieza nueva tiene triángulos, normales de 1, entra en su
    celda (+ alero) y su LOD tiene ≤ 12 triángulos.

## 16. Hecho y pendiente

- Hecho (2026-12-07): catálogo, materiales y recetas (e13b20f); martillo,
  grilla 3D, libre, fundar con la primera pieza, caminos, pisos y
  escalera de mano, LOD y fundido (d750767); planos, andamios y planos
  propios (9d86820).
- Escala ×1,75 de la obra y planos que sirven de casa (2026-12-08, §3.1,
  §9.1): mallas, formas sólidas, superficies, migración de guardados.
- Arreglos de planos (2026-12-08, «los esquemas no sirven»): se ven
  claros, avisan choques, se asientan con cimiento, costo y faltantes,
  plano en la mano tras proyectar, caja de Ctrl + C, quitar una
  pendiente, Mayús atraviesa el andamio, fantasma sin rearmar por celda.
- Plano anclado delante del viajero (2026-12-08, prueba en juego): se ve
  en 1.ª y 3.ª persona, contorno y flecha de la puerta, aviso de agua.
  El martillo en 1.ª persona ya no se ve negro (material no metálico).
- Segunda prueba (2026-12-08): Enter avisa qué falta, el plano se suelta
  al proyectar, casas de tierra con terraplén y el kit de `--prueba`
  alcanza para cualquier plano (`guia.md` §6).
- Escaleras y choques (2026-12-09, §7.1): todo suelo se pisa, escalera
  sobre un suelo, costados de la escalera y techos desde abajo.
- Prueba de obra (2026-12-09, §7.2): Mayús+F12, `--prueba-obra`,
  `prueba_obra.txt` y tres vistas; la cabeza da contra lo de arriba por
  `headroom` (ya no con varas sólidas).
- Paredes sueltas en lomas, puertas que se cierran con E y montura en
  la obra (2026-12-09, §7.2, §7.3): la prueba en el juego dio 9 fallas;
  en `flutter test`, en llano y cinco lomas, 0.
- Prueba en `--release` (2026-12-11, §7.2): la obra de prueba en una
  loma da 0 fallas (las 9 de las paredes sueltas quedaron arregladas);
  `--prueba-obra` además levanta la Casa de ladrillo de su plano (62
  piezas) y la mira por fuera y por dentro a 60 FPS (peor cuadro
  ≤ 18 ms); el faldón del piso alto ya no asoma a media pared.
- Pendiente, en este orden:
  1. Mirar a ojo los demás planos del juego (la plaza y la torre) y
     medir con la plaza a la vista.
  2. Esconder el pasto bajo los caminos (§6).
  3. Desarmar arrastrando el clic derecho (§2).
  4. Sonido al colocar y desarmar (hoy solo polvo y la sacudida de la
     cámara).
  5. Faldones de techo de más de una celda (casas de fondo 3 o más).

---

# Anexo A — v1 vigente (viaje, equipo, establo, macetas)

Texto de v1 sin cambios (sus números siguen mandando). Las referencias a
«§4» y «§12» de adentro apuntan ahora a §5 y §10 de arriba.

## A.7. Viaje rápido

- Se viaja **desde** una fogata (sentado en ella) o **desde** un
  santuario despierto (a menos de 6 u), con **Y**: un menú con los
  destinos.
- **Destinos**:
  - las fogatas del mundo (de cualquiera de la sala), con el nombre de
    su base si tienen;
  - los santuarios que despertaste.
- **A un santuario es gratis** (dueño, 2026-12-28).
- **Costo de ir a una fogata**: `max(1, ⌈distancia sobre la superficie / 10 000 u⌉)`
  cristales de viaje (`TravelRules.cost`).
- **No se puede**:
  - montado en una carrera;
  - en una zona de pelea (gancho `blocked` para la fase 6);
  - sin cristales («Necesitas N cristales de viaje»).
- **Llegada**:
  - fundido a negro de 0,6 s;
  - se aparece junto al destino con el ave (reaparición del juego con
    ese punto);
  - fundido de vuelta de 0,6 s.
- La compañera vuelve con el silbido de siempre (X).
- En coop cada uno viaja solo. Los demás ven al que llega aparecer con el
  fundido de los avatares.
- **Cristal de viaje**: se fabrica en la mesa de trabajo con cristal 1,
  pluma 2 y resina 1 (§9.8).
- **Fuentes nuevas de cristal y pluma** (hasta ahora no tenían): las
  traen las compañeras del establo (§9).

## A.8. Equipo de montura

| Objeto | Receta (mesa de trabajo) | Efecto |
|---|---|---|
| Silla | madera 3, cuerda 3, fibra 4 | Sprint −15 % de estamina |
| Alforjas | fibra 8, cuerda 4, hoja 6 | +10 casillas |
| Amuleto de saciedad | resina 2, cristal 1, bayas 5 | El hambre baja 25 % más lento |
| Amuleto de aliento | resina 2, cristal 1, pluma 2 | Estamina máxima +20 % |
| Amuleto de planeo | resina 2, cristal 1, hoja 6 | Cae 20 % más lento al planear |

- Se equipa en **Equipo → «Tus criaturas»** (`ui.md` §13.7.1).
- **Se ve puesto**:
  - la silla, sobre el lomo (en el punto de montar del ave);
  - las alforjas, a los lados;
  - el amuleto, colgado al pecho con su color.
  Son mallas chicas que siguen el cuerpo del ave cada cuadro (3 dibujos
  como mucho, sin sombra lejos).
- **Alforjas**: 10 casillas propias del ave. Se abren desde el panel del
  ave, como un cofre.
- El equipo es del **jugador** y de su ave (`jugador_construccion.json`),
  no del mundo. Cambiar de ave conserva el equipo.
- Los efectos sobre estamina, hambre y planeo quedan en `GearEffects`
  (ver §1) hasta que existan esos sistemas.

## A.9. Establo y compañeras que ayudan

- Las compañeras que tienes **guardadas** (las del establo de
  `CompanionParty.stable`, fase 5) viven en la base de tu establo:
  - por defecto, el primero que construiste;
  - **E** sobre otro establo: «Llevar a tus compañeras aquí».
- **Pasean por la base**:
  - hasta 4 a la vez, alrededor del establo (≤ 6 u);
  - con el cuerpo procedural de la fase 5;
  - solo a menos de 45 u de la cámara;
  - aparecen y se van con fundido.
- **Ayudan según su elemento**, cada 120 s del reloj del mundo, si la base
  tiene cofre:

  | Elemento | Ayuda | Va al primer cofre |
|---|---|---|
| Planta | Recoger bayas | bayas 3, a veces una semilla (1 de 3) |
| Agua | Regar | las macetas de la base crecen 1,5× por 10 min |
| Fuego, Luz | Dar luz | los faroles de la base brillan más de noche (sin costo) |
| Tierra, Piedra | Traer piedras | piedra 2, a veces un cristal (1 de 3) |
| Viento | Traer plumas | pluma 1 |
| Todas | Acicalarse | a veces una pluma (1 de 4) |

- Las ayudas las simula **quien tiene las compañeras** y las pide al que
  decide, como cualquier cambio (§12). Así en coop cada uno aporta las
  suyas. Con el cofre lleno, se pierde lo que no cabe.
- No ayudan si el dueño está a más de 2 000 u (la base «duerme» lejos de
  todos).

## A.10. Plantas de Ecos en macetas

Del catálogo de Ecos del Tiempo (`farming_catalog.dart`, solo lectura)
se portan los datos de **12 cultivos**: nombre, rareza y tiempo de
crecimiento. Los precios y la XP de Ecos no se usan.

| Planta | Rareza | Crece (s) | Color |
|---|---|---|---|
| Nabo del claro | común | 150 | crema |
| Trigo dorado | común | 200 | dorado |
| Papa de piedra | común | 240 | ocre |
| Calabaza del sendero | común | 300 | naranja |
| Helecho dulce | común | 260 | verde claro |
| Frutilla de rocío | rara | 420 | rojo |
| Cebolla de cobre | rara | 480 | cobre |
| Arándano de sombra | rara | 520 | azul |
| Flor de cristal | rara | 780 | celeste |
| Flor rúnica | épica | 840 | violeta |
| Seta del reloj | épica | 960 | ámbar |
| Rosa del Reloj Quieto | legendaria | 1650 | rosa |

- **Semilla** (`semilla_<id>`) y **cosecha** (`<id>`, comida) son objetos
  nuevos.
- **Plantar**: E sobre una maceta vacía con una semilla en la mano.
- **Crece**:
  - con el reloj del mundo, siempre, también lejos;
  - 1,5× más rápido regada (ayudantes de agua, o E con la maceta crecida
    a medias: «Regar»);
  - en 4 etapas que se ven (brote, hojas, botón, madura). La planta
    crece con escala suave, sin saltos.
- **Cosechar**: E sobre la maceta madura da 2 de la cosecha y 1–2
  semillas (por el id de la maceta y la hora). Las raras dan 1 semilla.
- La rareza solo cambia el tiempo y las semillas; la calidad de Ecos no
  se porta.
- Comer una cosecha cura un poco, como las bayas. La cocina (fase 8) las
  usará como ingrediente.

