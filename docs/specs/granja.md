# Spec: Granja — huerta con azada, animales de granja, corral, crianza, productos y ayudantes (criaturas y gente contratada)

Estado: **Aprobado** (2026-12-07; §9 rehecho el 2026-12-08, pedido del
dueño: ayudantes que se ven, tareas y gente contratada; §9.7 el
2026-12-10: ayudantes que fabrican en las estaciones). Lo que pidió el dueño cuenta como
aprobado; lo que quedaba abierto está en §12 con la recomendación, que es
lo que se implementa.

Paraguas: `loop_criaturas.md` §9.1 (plantas de Ecos), §9.5 (establo y
compañeras que ayudan) y §19 (fases 8 y 9); `mundo_vivo.md` §5 (criaturas
que trabajan). Se apoya en `construccion.md` (bases, cofres, establo,
macetas: §16 nuevo, corral y tierra arada), `pesca_y_cocina.md` (fauna,
caza, trampas, cocina) y `criaturas.md` §17 (doma v2, nivel y vínculo).
Referencia de cultivo: `farming.md` de Ecos del Tiempo (solo lectura).

Código en `src/Features/Farm/` (`domain`, `data`, `presentation`).
Los compartidos (`WorldPage.cs`, `CombatController.cs`,
`BuildingController.cs`, `AnimalAgent.cs`, `AnimalRig.cs`)
reciben solo ganchos chicos.

---

## 1. Pedido del dueño (2026-12-07)

> Como en Ecos del Tiempo y en Minecraft, pero con lo nuestro.

1. **Animales de granja** que dan productos o alimentos. Se consiguen
   **cazándolos** (una flecha los mata al instante, desaparecen y dejan
   la comida) o **capturándolos**: durmiéndolos, con una trampa o
   atrayéndolos con comida. Capturados, se encierran en un **corral que
   se construye**, se **crían** (hay más, como en Minecraft) y dan
   **productos**: leche, huevos, lana o lo que corresponda.
2. **Cultivos como en Ecos**: con la **azada** delimitas un área y
   preparas la tierra; **plantas**, **riegas** y crece hasta la cosecha.
3. **Criaturas ayudantes que automatizan**: riegan, cargan cosas y
   ayudan a **pescar** (minar: **en pausa**, §9.1). Son las domadas del Códice; una
   sola va afuera contigo y las demás pueden quedarse trabajando en la
   base.

## 2. Qué entra y qué no

**Entra**: huerta en la base (azada, semillas, regadera, lluvia, cosecha);
4 animales de granja salvajes con su vida, caza y 3 formas de captura;
corral como pieza de construcción; crianza; productos; oficio de cada
compañera según su especie y su progreso (`criaturas.md` §17); estado
serializable y coop como la fase 9.

**No entra** (anotado para después):

- Abono y calidad de cosecha de Ecos (la calidad no se porta, igual que
  en las macetas, `construccion.md` §10).
- Las criaturas del Códice **no** son animales de granja: no se encierran
  ni dan productos; su lugar es el establo.

## 3. Escala y números de base

| Cosa | Valor |
|---|---|
| Celda de huerta | la celda de la grilla de la base, **0,7 u** (0,4 antes de la escala ×1,75 de la obra, `construccion.md` §3.1) |
| Huerta | solo **dentro de una base** (su radio), en celdas sin pieza de celda ni pieza libre encima |
| Celdas aradas por base | **96** |
| Rectángulo de la azada | hasta **6 × 6** celdas por arrastre |
| Corral | **4 × 4** celdas (2,8 u; la cerca a 1,35 u del centro, `PenRules.half`), pieza de esquina como el establo |
| Animales por corral | **8** (adultos y crías) |
| Corrales por base | 4 |

## 4. Huerta

### 4.1 Herramientas

| Objeto | Receta | Dónde |
|---|---|---|
| Azada | palo 2, piedra 2, cuerda 1 | a mano |
| Regadera | madera 3, resina 1, cuerda 1 | a mano |

Las dos van en la mano derecha (herramienta, de a 1).

### 4.2 Arar (la azada)

- Con la **azada** en la mano, dentro de una base: el **centro de la
  pantalla** apunta una celda (rayo contra el suelo, ≤ 6 u).
- **Clic y arrastrar**: la primera celda es una esquina y la apuntada es
  la otra; se ve el rectángulo con un borde de celdas **verdes** (se
  pueden arar) y **naranjas** (no). Al **soltar** se aran las verdes. Un
  clic sin arrastrar ara una sola celda.
- No se ara: fuera de la base, en agua, con pendiente > **15°** o en una
  celda **torcida** (sus cuatro esquinas a más de 0,03 u de un plano;
  `PlotRules.tooSteep`: «Muy empinado»), donde hay
  una pieza de celda (suelo) o libre/de esquina encima, ni pasado el
  tope de 96 por base («La huerta está llena»).
- Arar no cuesta materiales. El viajero hace el gesto de cavar (el tajo
  de la fase 3, hacia abajo) y salta tierra.
- **Clic derecho** con la azada sobre una celda arada **vacía** la
  devuelve a pasto (con lo plantado no: «Cosecha primero»).
- La tierra arada es un **cantero de tierra húmeda** (#5a3d26, el fondo
  de los surcos más oscuro, color liso sin vetas) **alzado 0,04 u** con
  tres lomos (hasta 0,064 u). Sus bordes **bajan en talud** al suelo
  (sin escalón de losa) y siguen 0,12 u bajo tierra. Al ras lo tapaban el
  terreno facetado y la hierba. **Sigue el suelo** (prueba del
  2026-12-09: en una loma era una bandeja inclinada que flotaba): el marco
  de la celda sale del suelo en sus **cuatro esquinas**, con ejes de
  esquina a esquina (con la caída) y arriba **vertical**; cada esquina
  queda a la altura del suelo salvo la torcedura (≤ 0,03 u), que tapa el
  faldón. Las plantas y los postes del borde quedan derechos. Lo sembrado nace sobre el cantero.
  Los colores de vértice de `scenery.gdshader` van como los de las piezas y
  la imagen sale sin corrección de gamma: el sol aclara ~×2,2 y la
  sombra deja ~×0,4. Por eso el color es el #5a3d26 ×0,6 (0,21/0,14/
  0,085): tal cual se veía tostado claro (~#c8a070) y pasado a lineal,
  negro (prueba del 2026-12-08).
- **Arena y nieve no se aran**: la azada se niega con «Arena: pon
  tierra para arar» / «Nieve: pon tierra para arar» y la celda sale en
  **rojo** en el recuadro (más opaco y con borde oscuro: el naranja
  translúcido no se leía sobre arena ni nieve; el «sí» es verde con borde
  verde oscuro). Se mira la capa de arriba del suelo en el
  centro de la celda (`DigController.topAt`) **como se ve**, por el color
  de la superficie (`DigRules.top`): casi blanco es nieve (también la
  nieve de las cimas de cualquier bioma) y amarillo o tostado claro es
  arena (la playa y las dunas del interior, que son meseta pintada de
  arena); la roca y los acantilados, más grises, no. **Poner tierra**: con
  tierra en la mano (la que da el pico) apuntando a esa celda (hasta 6
  u, el alcance de la huerta) se ve el recuadro verde y «Clic  Poner
  tierra para arar aquí»; el clic gasta **una** tierra y pone una capa
  ancha y baja (`PlotRules.soilRadius` 0,6, hasta 0,12 u) que cubre la
  celda: queda arable. Si estás parado encima (a menos de 0,6 u del
  centro), la celda sale en rojo con «Hazte a un lado para poner la
  tierra» antes del clic, y el clic no gasta nada. El
  guardia de la huerta no la frena. Si con el pico se **suma
  tierra** encima (clic con tierra en la mano, `picar.md`), la celda se
  vuelve arable y la tierra se ve en el suelo. Pasto, tierra y barro se
  aran como siempre. En coop lo ven igual los dos: los cambios del pico
  ya se comparten, y la regla sale de ellos y de la semilla.
- **Lo aplanado se ara** (2026-12-09, `picar.md` §1.1): aplanar deja
  0,3 u de la capa de arriba del lugar sin pasto (tierra en praderas,
  bosques y lomas, aunque debajo haya piedra). Las celdas se vuelven a
  medir cada vez que el pico cambia el suelo (también por coop): una
  ladera aplanada deja de ser «Muy empinado». El fondo de un hoyo en la
  piedra no se ara: «Piedra: pon tierra para arar» (`DigController.topAt`
  mira lo que de verdad queda arriba). **Aplanar es de la azada**: clic
  derecho (mantener) fuera de lo arado aplana a tus pies (decisión del
  dueño, 2026-12-09); sobre una celda arada vacía la sigue devolviendo a
  pasto.
- **Picar, aplanar y sumar** (`picar.md`) no tocan el suelo a menos de
  0,3 u de una celda arada (más el radio de la esfera): «Hay huerta
  aquí». Si no, el cantero quedaba colgando sobre el hoyo
  (`PlotRules.near`, guardia en `DigController.guards`).
- **Regada** se ve más oscura sin llegar a negro (`FarmMeshes.wetTint`,
  ×0,6–0,65).
- Sobre lo arado **no crece pasto**: se esconde la tesela de hierba
  (~1,2 u, 2×2 cuadros del terreno) que una celda arada pisa más de
  0,1 u (`PlotRules.coversTile`; el mismo escondite que usa el pico,
  `GrassTilesRenderer.hiddenAt`, encadenado). Aplasta un poco más que la
  celda: es el precio de esconder por teselas.
- La azada y la regadera **se ven en la mano** (vista y 3.ª persona,
  como el pico: `FarmToolMeshes`, registradas en `camp.swingTools`).
  Fuera de una base el clic las blande sin efecto.

### 4.3 Sembrar

- Con una **semilla** en la mano (`semilla_<id>` de `construccion.md`
  §10), **clic** o **arrastrar** sobre aradas vacías: siembra una semilla
  en cada una (hasta las que tengas). Así se siembra una fila entera.

### 4.4 Regar (como Ecos)

- La **regadera** tiene **10 cargas**. Se llena con clic mirando agua a
  < 3 u («Regadera llena», solo cuando de verdad se llenó), o sola
  mientras llueve sobre ti.
- **Avisos** (2026-12-09, `ui.md` R11): bajo la mira solo la acción
  posible con su tecla («Clic  Llenar la regadera», «Clic  Regar · n/10»,
  «Clic  Armar la jaula»). El clic que no hace nada (regadera vacía,
  llena mirando agua, jaula sin suelo cerca) va en silencio; ya no salen
  «Regadera vacía: llénala en el agua», «Aquí no hay huerta», «Ara
  dentro de una base» ni «Apunta al suelo cerca».
- **Clic** riega un cuadro de **3 × 3** celdas alrededor de la apuntada
  (una carga). Arrastrar riega cada cuadro nuevo que pisa el centro.
  Con la regadera en la mano se marcan en verde solo las celdas aradas
  de ese cuadro (naranja si está vacía); sobre el pasto no se marca nada.
- **El balde lleno también riega** (`water.md` §12.4): mirando la
  huerta a tu alcance, el aviso dice «Clic  Regar la huerta con el
  balde», se marcan en verde las celdas aradas del cuadro de **5 × 5**
  (`PlotRules.bucketSquare`) y el clic las moja todas de una vez; el balde
  queda vacío y la mano lo inclina al echar: el chorro cae al cuadro que
  miras (`water.md` §12.12). Sin huerta en ese cuadro, el
  clic es del balde (lo vacía en el suelo). Así el balde y la regadera
  sirven los dos: la regadera rinde más (10 cargas de 3 × 3), el balde es
  un solo golpe grande. La granja muestra en su aviso lo que dice el
  balde fuera de la huerta (`FarmController.bucketHint`).
- Una celda regada queda **mojada 240 s** (`PlotRules.wetSec`); se ve
  la tierra oscura y brillante.
- **Lluvia**: cada 30 s, quien decide moja todas las celdas de las bases
  donde llueve (`rain` del clima ≥ 0,3, `clima.md` §2).

### 4.5 Crecer

- Mismos 12 cultivos y tiempos que las macetas (`Plants`, portados de
  `farming_catalog.dart`).
- Como Ecos (`farming.md` §2.3): **regada crece a ritmo 1**, **seca a
  0,35**. Nunca se seca ni se muere (chill).
- El crecimiento sale de la hora de sembrar y de los ratos mojados
  (`PlotState.growth`): sin estado que avance cuadro a cuadro, igual en
  todas las PCs y también lejos.
- 4 etapas visibles (brote, hojas, botón, madura), con escala continua.

### 4.6 Cosechar

- **Clic o E** sobre una madura, con cualquier cosa en la mano: 2 de la
  cosecha y semillas como la maceta (comunes 1–2, las demás 1; por el id
  de la celda y la hora). La celda queda **arada y vacía**.
- Lo cosechado salta a la mano (como lo recogido, `recursos.md`).

### 4.7 Borde de la huerta (pedido del dueño, 2026-12-09)

«Que si hay una huerta, que no traspases la huerta.»

- Cada **grupo** de celdas aradas que se tocan por un lado tiene un borde
  bajo de tablas (0,16 u, postes en las esquinas, estilo del corral) en
  todos sus lados de afuera; si hay un hueco sin arar adentro, también
  lo rodea. Sale de las celdas (`BedBorder.of`): no se guarda, es igual
  en todas las PC y cambia solo al arar o al volver la tierra a pasto.
- **Una entrada por grupo**, en el costado más cercano a la casa (el
  centro de la base): dos lados de celda seguidos (**1,4 u**, pasa una
  montura grande); si el grupo no tiene dos seguidos (una celda sola),
  uno (0,7 u, a pie). Empate: la celda de menor clave.
- La tabla y los postes bajan **dentro del suelo** (0,08–0,1 u) como
  faldón: en una loma no queda hueco debajo; siguen el marco de la celda
  (§4.2), así que bajan con la loma.
- **Choca** (`BedBorder.solids`, cápsula de R 0,045 a 0,07 u del suelo
  por lado): a pie, montado (con la esfera de las patas de §6.1), el ave
  en el suelo y los animales de granja salvajes. Se puede saltar, como
  la cerca del corral.
- **Se siembra, riega y cosecha desde afuera y desde adentro**: la mira
  apunta al suelo y el borde no la corta (alcance de 6 u).
- Las cápsulas se cargan para las bases a ≤ 60 u y se rearman cuando
  cambia la huerta; el dibujo, una instancia por lado (prototipo 5 de
  `FarmView`, `FarmMeshes.border`).

### 4.8 Las huertas de los vecinos (pedido del dueño, 2027-01-01)

«Sí, hazlas de verdad.» «Tienen que ser las mismas que puede crear el jugador.»

- Las huertas de las aldeas y las tres del pueblo del titán son **la misma
  huerta**: celdas de 0,7 u, tierra, borde, plantas, crecimiento y cosecha
  (§4.1–§4.7). Las dibuja y las atiende la granja (`NeighborFields`).
- **Qué siembran**: cultivos comunes, uno por surco, según la semilla del mundo.
  Siembran, riegan hasta que madura, la dejan un rato y la cosechan ellos; todo
  sale del reloj (`NeighborGarden`), así que es igual en todas las PC.
- **Cosechar**: clic o E, lo mismo que en la tuya, y el aviso agrega «(de los
  vecinos)». Queda la tierra vacía y ellos la vuelven a sembrar a los 4–8 min.
- **Sembrar**: con una semilla en la mano, en una celda vacía. Lo que siembras es
  tuyo: ellos lo riegan y no lo tocan.
- **Lo notan**: cada planta que tomas deja menos comida en su almacén
  (`vida_y_economia.md` §13). Hasta 3 por día no les molesta; desde ahí te lo
  dicen y baja la amistad de todo el pueblo, que es la que da los cambios.
- **Dónde**: donde tú podrías arar (§4.2). Si el lugar que salió está en cuesta,
  el pueblo la pone en el mejor cercano, sin gastar azar (`GardenSpot`).
- En el titán van con su pose. No se pican ni les crece pasto encima.
- Se guarda solo lo que tocó un jugador (`huertas_vecinos.json`) y en coop se
  reparte al momento (`grvecino`; al entrar, con `grmundo`).
- Foto: `--foto-huerta <carpeta>`.

## 5. Animales de granja

### 5.1 Especies (originales; tamaño a la escala del viajero ×1,8)

| Especie | Id | Largo (u) | Hábitat | Grupo | Come (atraer y criar) | Producto | Cada (s) | Caza (botín) |
|---|---|---|---|---|---|---|---|---|
| Gallina de monte | `gallina` | 0,13 | pradera, borde | 2–4 | trigo dorado, cualquier semilla | huevo | 300 | carne 1, pluma 2 |
| Oveja de pradera | `oveja` | 0,34 | pradera | 2–4 | trigo dorado, helecho dulce | lana | 600 | carne 2, lana 2 |
| Cabra de risco | `cabra` | 0,3 | borde, bosque | 1–3 | helecho dulce, hoja | leche | 480 | carne 2, cuero 1 |
| Cerdo trufero | `cerdo` | 0,32 | bosque, borde | 1–3 | papa de piedra, calabaza, bayas | trufa | 900 | carne 3, cuero 1 |

- Cuerpos con el rig de la fauna (`AnimalRig`, partes elipsoides con
  animación por fórmula, `pesca_y_cocina.md` §13.5): gallina con cresta y
  cabeceo al caminar, oveja con vellón (que se ve esquilado tras dar
  lana), cabra con cuernos y barba, cerdo con hocico chato y cola rizada.
- **Mansos**: alerta corta (gallina 1,6 u, oveja 2, cabra 2,4, cerdo
  2), huyen poco (3,5 u/s) y vuelven pronto a pastar.
- No son fauna de caza: viven en su propia capa (`FarmWild`), así la
  fauna de `wildlife` no cambia.

### 5.2 Dónde salen

- Celdas de superficie de **16 u** (`SurfaceGrid` de la fauna), por la
  semilla del mundo y la celda (`FarmSpawner`, sal propia): **1 de cada
  4** celdas de pradera, borde o bosque tiene un grupo; la especie sale
  del hábitat.
- Hasta **12** animales de granja activos, desde los más cercanos, a
  ≤ 32 u del jugador. Cerca de una base (< 20 u) salen a la mitad.
- **Reaparecen** a los **900 s** de edad del mundo después de cazados o
  capturados (el estado guarda «ido hasta», como `WildState`).
- Duermen de noche (los cuatro son de día, `AnimalActivity.day`).

### 5.3 Cazar

- **Una flecha** (o un golpe de hacha o espada) **los mata al instante**:
  se tumban y se desvanecen en 0,6 s, y el botín de la tabla va al
  inventario con el aviso («Oveja: carne ×2, lana ×2»).
- Gancho del arco: `CombatController.extraArrowTargets` y
  `onExtraArrowHit` (§11).

### 5.4 Capturar (tres formas)

**a) Atraer con comida.**
- Con una de **sus comidas** en la mano, a < 4 u y yendo despacio
  (< 1,5 u/s): el animal te mira y **te sigue** 30 s (se renueva
  mientras sigas a < 6 u con la comida en la mano). Mientras sigue, no
  huye.
- Va detrás de ti a 0,5 u + su largo. Si corres lejos (> 10 u) o guardas
  la comida, deja de seguirte.
- Si entra en un **corral con lugar**, queda **capturado** en ese corral
  y se gasta 1 de la comida.

**b) Dormirlo.**
- **Dardo de sueño** (palo 1, pluma 1, bayas 2 → 3 dardos; a mano). Con
  dardos en la mano, **clic** lanza uno hacia el centro de la pantalla:
  vuela recto a 18 u/s, alcance 10 u, con paso fijo de 1/60 s.
- Un animal de granja tocado **se duerme 45 s** (se echa, «Zzz»). Los de
  caza y las criaturas no se duermen (el dardo cae).
- **E** sobre uno dormido: «Cargar» → va al inventario como
  **«Gallina (dormida)»** (`animal_gallina`, de a 1 por casilla).

**c) Jaula trampa.**
- **Jaula** (palo 8, cuerda 3; a mano). Con la jaula en la mano, **clic**
  la deja en el suelo (a < 3 u, fuera del agua). Tope 12 por mundo.
  Una flecha o un golpe sobre un animal de granja salvaje lo caza
  (los de granja son blancos extra del arco, `granja:<id>`).
- A los **360 s** de edad del mundo desde que se armó (720 s si está
  dentro de una base o a < 8 u de su borde), atrapa un animal de granja del hábitat del lugar
  (elegido por la semilla, la jaula y la hora). Se ve dentro.
- **E** sobre la jaula llena: «Sacar gallina», el animal va al
  inventario y la jaula se rearma. **E** sobre la jaula vacía: «Levantar
  la jaula» (vuelve al inventario). Lo atrapado se dibuja echado dentro
  (en la tanda de cuerpos, §11).
- En agua, playa o picos no atrapa nada («Aquí no pasan animales de
  granja»).

**Soltarlo en el corral**: con el animal en la mano, **clic** dentro de un
corral (o E sobre el corral) lo deja ahí. Fuera de un corral: «Suéltalo
dentro de un corral».

## 6. Corral (pieza de construcción)

- **Corral**: pieza de **esquina**, 4 × 4 celdas (2,8 u), como el
  establo. Costo: madera 4, palo 12, fibra 4. Se coloca con el modo
  construcción (`construccion.md` §16).
- Malla: cerca de troncos alrededor con una **tranquera** abierta al
  frente (+z, 0,7 u), un **comedero** en una esquina y un bebedero.
  Choca en sus cuatro lados salvo la tranquera.
- Adentro los animales **pasean** (un punto al azar a ≥ 0,15 u de la
  cerca, pastan 2–6 s, caminan) y duermen de noche echados. No salen.
- **E** sobre el corral (cerca de la tranquera o mirándolo):
  - «Recoger (N)» si hay productos listos;
  - «Dar de comer» con una de sus comidas en la mano;
  - «Soltar» con un animal en la mano.
- Desarmar un corral con animales: «Saca a los animales primero»
  (**E** sobre un animal del corral, a ≤ 2 u, lo carga a la mano, como
  dormido). Vale también para deshacer (Ctrl+Z).
- Soltar: estando dentro del corral o en su tranquera (a ≤ medio lado
  + 0,25 u de su centro). Un animal que te sigue con su comida queda
  encerrado apenas entra (se revisa cada 0,25 s).
- Hasta **4 corrales por base** («Ya hay 4 corrales en esta base»).
- Implementación: `farm/domain/Pens.cs` (`PenRules`, `PenState`,
  `PenAnimal`, `PenWalker`, `FarmGuards`); la construcción pregunta con
  `BuildState.placeGuard` y `dismantleGuard`, que la granja engancha.

### 6.1 Qué choca (pedido del dueño, 2026-12-09)

Nada de la granja se atraviesa, ni a pie ni montado (ave en el suelo o
criatura de tierra):

| Qué | Forma | Dónde |
|---|---|---|
| Cerca del corral | 4 lados de cápsulas; la tranquera (0,7 u) se pasa a pie | `PieceRecords.solids` |
| Comedero y bebedero del corral | una cápsula cada uno, al fondo | ídem |
| Establo | pared de atrás y lados; el comedero de adelante; el heno se pisa | ídem |
| Gente contratada | cápsula de pie (R 0,1, 0,36 u de alto) | `FarmSolids.standing`, cada cuadro a ≤ 12 u |
| Criaturas que ayudan | esfera de R 0,18·tamaño | ídem |
| Huerta | **borde bajo con una entrada** (§4.7); adentro se pisa el **bancal** (0,05 u sobre el suelo, `PlotRules.bedTop`), los pies no se hunden; las plantas no frenan | `flightWorld.floors`, solo a ≤ 1,5 u de una celda arada |

- **Montado alto**: la esfera del cuerpo de una montura de tierra (asiento
  de 0,7–1,1 u) y el ave en el suelo pasaban por encima de una cerca de
  0,35 u. Si la panza queda a más de 0,05 u del suelo (asiento − radio),
  la física de a pie prueba además una esfera de patas del radio del
  cuerpo, con el centro a 0,12 u del suelo (o menos): empuja de lado aun
  contra el borde de la huerta (`flight_physics._ground`). Vale para
  toda forma sólida (obra, rocas, gente).
- **Animales**: los salvajes de granja se resbalan por las formas
  sólidas como el viajero (cercas, piezas, rocas y árboles). El ganado ya
  no sale del corral y además rodea el comedero y el bebedero
  (`FarmSolids.outOfTroughs`).
- **`--choques`**: dibuja las formas sólidas a ≤ 10 u (cápsulas magenta
  translúcidas) y la esfera del viajero (cian), rearmadas 4 veces por
  segundo. Va con o sin `--prueba`.
- Pruebas: `FarmCollisionTest.cs` camina con la física del juego
  contra cada pieza (a pie y con dos monturas altas).

## 7. Crianza (como Minecraft)

- **Dar de comer** a un adulto de su comida (E sobre el corral con la
  comida en la mano alimenta al adulto **más cercano que no esté
  enamorado** y lo admita; una comida cada uno) lo deja **enamorado
  30 s** (corazones flotando).
- Dos **adultos de la misma especie enamorados a la vez en el mismo
  corral** tienen una **cría** al instante si el corral tiene lugar. Los
  dos quedan **600 s sin poder criar** (enfriamiento).
- La cría nace a 0,55 de tamaño y es **adulta a los 1 200 s**; darle de
  comer le resta 120 s. Las crías no dan productos.
- Lo decide el anfitrión (§10): el pedido `alimentar` nombra al animal
  más cercano en la PC de quien da; si ya no quiere, come el primero (por
  id) que quiera. Si hay pareja, el cambio `comida` trae la cría (`cr`:
  id, pareja y semilla de `mixRoll(corral, id, hora)`) y todas las PCs
  la agregan igual.
- Se ve: la cría más chica (crece con la hora), dos corazones rojos que
  suben sobre los enamorados y el aviso «¡Nació una cría!».

### 7.1 Que coman solos (2026-12-31, pedido del dueño)

- Quien tiene la tarea **«Cuidar animales»** (§9.1) da de comer además
  de recoger: en cada vuelta (120 s) busca un corral de su base con
  **lugar** y con **dos adultos de la misma especie que quieran**, saca
  de los cofres **dos comidas iguales** de las suyas y se las da. Nace la
  cría, como si las hubieras dado tú.
- Un corral por vuelta. Corral lleno, pareja descansando o menos de dos
  comidas: no saca nada, así que nunca gasta de más.
- Lo decide `PenFeeding.Pair`. El cofre lo paga con el pedido `ayuda`
  (`q`, todo o nada) y el corral con `alimentar` y `ay`, que no gasta de
  la mochila de nadie.
- Con una huerta de trigo, alguien que coseche y alguien que cuide, el
  corral se llena solo. Faenar sigue siendo cosa tuya.

### 7.2 Que se entienda mirando (2026-12-31, pedido del dueño)

Sin texto (`ui.md` §12.5): agachado, o con comida o un lazo en la mano, y a
≤ 3 u de un animal suelto o del corral, sale abajo el dibujo de lo que come.
- Cada comida dice en la mochila a qué animales les gusta
  (`ItemUse.EatenBy`), y el lazo, las riendas y el corral dicen para qué
  sirven: **lazo** = llevar ganado al corral; **riendas** = montar
  criaturas; **corral** = ganado; **establo** = tus criaturas.

## 8. Productos

- Cada adulto **acumula** su producto: listo = ⌊(ahora − desde) / cada⌋,
  **hasta 3** guardados. Sale de la hora: nada avanza cuadro a cuadro.
- Una cría empieza a juntar al hacerse adulta (desde `max(desde,
  adulta)`), así que el tope de 3 no se llena mientras crece.
- **Recoger** (E dentro del corral, «Recoger (N): huevo, lana») da todo
  lo listo de ese corral y pone «desde» en ahora (cambio `recogido` con
  los ids). Implementación: `ProductRules` en `farm/domain/Pens.cs`. La oveja se ve esquilada hasta que vuelve a tener
  lana; la gallina deja huevos en el heno (bolitas que se ven).
- Objetos: **huevo** (el de la fase 8, `huevo`), **lana** (material
  nuevo), **leche** (comida nueva, cura un poco), **trufa** (comida
  nueva). Los platos de la cocina los podrán usar (fase 8, `Dishes`).
- **Lana**: **cuerda de lana** (lana 1 → cuerda 2, a mano; rinde más
  que la fibra) y **alforjas de lana** (lana 4, cuerda 2, cuero 1, en la
  mesa de trabajo). Se aprenden al juntar la primera lana. Son recetas
  con id propio (`Recipe.key`: `cuerda_lana`, `alforjas_lana`) porque
  dan lo mismo que otra receta.

## 9. Ayudantes: criaturas y gente contratada

Pedido del dueño (2026-12-08, Aprobado): «ayudantes que automatizan la
granja, como en Ecos del Tiempo, con animales y también personas». Las
ayudantes **hacen solas** el trabajo de la base y **se ve** quién hace
qué. Asignarlas es claro: se mira a la ayudante y se aprieta E. Nada de
grindeo: no hay sueldo diario ni hambre de la gente.

### 9.1 Quién trabaja y qué sabe hacer (aptitud)

- **Criaturas del establo**: las de tu establo (`CompanionParty.stable`)
  trabajan en la base de tu establo (`construccion.md` §9). Una sola
  afuera contigo (`CompanionParty.out`), como siempre.
- **Gente contratada** (§9.4): trabaja en la base donde la contrataste.
- Tope **10** trabajando por base, entre criaturas y gente
  (`mundo_vivo.md` §5.3); gente, **3 por base**.
- La **aptitud** sale de la especie (criaturas) o es la de todo peón
  (gente):

| Tarea | Qué hace en la base | Criaturas | Gente |
|---|---|---|---|
| **Arar** | ara las celdas que marcaste con estacas (§9.2) | Tierra o Piedra | sí |
| **Sembrar** | siembra las celdas aradas vacías con lo que tenían (su «plan»), con semillas del **saco de semillas** de la base | Planta | sí |
| **Regar** | moja lo sembrado (240 s) y las macetas | Agua | sí |
| **Cosechar** | cosecha lo maduro y vuelve a sembrar con la semilla que dio; las semillas que sobran van al saco (hasta 30 de cada una), lo demás al cofre | Planta | sí |
| **Cuidar animales** | junta los productos de los corrales y los lleva al cofre (antes «Cargar»), y les da de comer con lo del cofre (§7.1) | montables de tierra o anfibias, o grandes (≥ 0,7) | sí |
| **Minar** — **En pausa (dueño 2026-12-11)** | piedra 2–4, pedernal (1 de 2) y cristal (1 de 3) al cofre | Tierra o Piedra | no |
| **Pescar** | un pez por vuelta si hay agua a ≤ 30 u | acuáticas o montura de agua | no |
| **Dar luz**, **traer plumas**, **recoger bayas** | lo de `construccion.md` §9 | Fuego/Luz, Viento, Planta | no |

- **Minar: En pausa (dueño 2026-12-11).** Nada de mineros contratados:
  la minería es simple, a lo Minecraft (`picar.md` §15), y la haces tú
  con el pico; las ayudantes solo viven y trabajan en la base. Ninguna
  criatura ofrece «Minar» (ni los viajes a la base ni el bloque de más
  afuera contigo): `FarmController.jobsOf` lo quita mientras
  `Paused.helperMining` siga en `true`. `FarmJob.mine`,
  `HelperJobs.mineTrip` y `mineBonus` quedan en el código y sus pruebas.
- **Progreso** (`criaturas.md` §17), igual que antes: rinde ×(1 + 0,02 ·
  (nivel − 1)); con 4 corazones, tirada extra de lo «a veces»; +1 de
  vínculo cada 10 vueltas. La gente trabaja como nivel 10.

### 9.2 Asignar (claro, sin menús)

- **De tu grupo a la base** (2026-12-31): en Criaturas, «Que se quede a
  trabajar en …» manda al establo a la elegida (antes solo llegaban las
  que no cabían en el grupo). Ahí mismo se ve qué sabe hacer y se elige
  la tarea.

- Cada ayudante tiene una **tarea**: **«Todo lo que sabe»** (de
  entrada), **una** de sus aptitudes, o **«Descansa»**.
- **E mirando a la ayudante** en la base (a ≤ 2,5 u): pasa a la tarea
  siguiente de la lista (Todo → cada aptitud → Descansa → Todo). El
  aviso dice «E  Lila: Regar · cambiar tarea» y, al cambiar, «Lila ahora:
  Regar». Las criaturas que no pasean (aves, peces) se asignan igual
  desde el menú de criaturas más adelante; mientras, hacen «Todo».
- La gente tiene además **«¿Despedir?»** después de «Descansa»: con E
  ahí se va (vuelve a su aldea; no devuelve el pago). Si te alejas, la
  pregunta se olvida y queda en «Todo».
- **Estacas** (para Arar): con la **azada**, **Mayús + clic derecho
  sobre el pasto** pone o quita una estaca en esa celda (2026-12-09: el
  clic derecho solo, fuera de lo arado, **aplana**, `picar.md` §1.1). Solo donde se podría
  arar (§4.2:
  base, sin agua, pendiente, arena o nieve). Tope: lo arado más lo
  marcado ≤ 96 por base. Una estaca es un palito con cinta.
- **Saco de semillas**: cada base tiene uno (no ocupa lugar). Lo llenan
  las cosechas de las ayudantes; también **clic con semillas en la mano
  sobre una celda ya sembrada** guarda 5 de esas semillas en el saco
  («Saco: nabo claro ×12»). El aviso al apuntar con semillas lo dice.
- **Plan de la celda**: lo último que se sembró ahí (lo cosechado a
  mano queda arado y vacío con su plan; Sembrar lo repone).

### 9.3 Que se vea

- Las que pasean (hasta 4 criaturas, `StableWalkers`, y toda la gente
  de la base) **caminan a su trabajo**: una celda para arar, sembrar,
  regar o cosechar, o la tranquera de un corral. Al llegar se quedan
  4–8 s (criaturas con la cabeza gacha; gente agachándose) y **en ese
  momento** pasa: la celda se ara (tierra que salta), se siembra, se
  moja (gotas azules) o se cosecha; el corral queda sin productos.
  Elige su trabajo entre todo lo que hay por hacer de sus tareas (cambia
  cada 20 s, por su semilla); si no hay nada, pasea. Es un pedido
  `ayudar` con **solo esa celda o ese corral**.
- Además, cada **120 s** del mundo, la base cuenta las vueltas de todas
  (lo de antes, para las que no se ven, las que trabajan lejos de la
  cámara y las que no pasean): Regar moja todo, Cosechar todo lo maduro,
  Sembrar todo lo vacío con plan y semilla en el saco, Arar **hasta 4**
  estacas por ayudante, Cuidar todos los corrales, Minar y Pescar al
  cofre. Lejos (> 2 000 u del dueño) la base duerme.
- Cosechar y Cuidar no trabajan si la base no tiene cofre con lugar.
- La gente se dibuja como los aldeanos (`PersonMesh`: cuerpo con el
  color de su ropa y cabeza), a su misma escala (× `VillageScale.k`,
  ~0,5 u, la altura del viajero; desde 2026-12-10, antes medía la
  mitad), camina a 0,5 u/s y de noche (22–6 h) se
  queda junto al establo o al centro de la base, quieta.

### 9.4 Contratar gente

- En una **aldea** o en el **pueblo de la tortuga**, hablando con un
  **vecino** (rol `neighbor`) con **amistad ≥ 30**, sale la opción
  «Contratar a un pariente para tu base». No hay monedas en el juego: se
  le **dan sus herramientas**, una **azada** y una **regadera** de tu
  mochila (una vez; no hay sueldo).
- Viene un **pariente** (no el vecino, que sigue en su aldea): nombre de
  la cultura de la aldea (`NameGen`, por la semilla), ropa del color del
  vecino. «Mira, mi sobrina Ilse busca trabajo. Va a tu base.» Cada
  vecino recomienda a **uno** solo. Viene con un **oficio** (§9.7).
- Va a **la base más cercana a ti** (a ≤ 2 000 u; si no, la del establo;
  en coop las bases son de todos). Si no hay base, esa base ya tiene 3,
  falta amistad o no llevas azada y regadera, la opción lo dice.
- Hace las tareas de la gente (§9.1) con la misma regla de asignar.
- **Aldeanas reclutadas** (`aldeas_y_liga.md` §15, desde el
  2026-12-10): en el panel del aldeano, «Invitar a vivir en tu base»
  (amistad, pago o misión). La granja responde con `recruitCheck` (sin
  base, base con 3, o **sin lecho libre**: lo dice y no cobra) y
  `recruitMove` (un pedido `contratar` con `of` oficio, `pi` piel, `al`
  y `an` alto y ancho de su raza, `ald` su aldea). Se muda **ella
  misma** (la aldea pregunta `isRecruited` y deja de dibujarla); si la
  despides, vuelve a su casa. Necesita **un lecho** (`Items.lecho`)
  puesto dentro de la base por cada reclutada; los parientes de antes,
  no. Se dibuja con el cuerpo y la piel de su raza. Su oficio sale de
  `RecruitCraft`: huerta → campo, herrería, telar → tejido, carpintería.

### 9.5 Afuera, contigo

- **Pescar**: la **ventana para clavar** dura **25 % más**
  (`HelperJobs.fishingBonus`, `FishingMinigame.windowScale`).
- **Cuidar animales** (antes Cargar): **+4 casillas** en las alforjas
  del ave (14 en vez de 10; `MountGear.carrier`, `helperSlots`). Si se
  va, lo que quedó se ve y se saca, pero no entra más.
- **Minar** (en pausa, §9.1): **1 de cada 3** bloques que rompes con el pico da uno más
  (`HelperJobs.mineEvery`, `DigController.onDig`).
- El menú de criaturas muestra la aptitud con `HelperJobs.describe`.

### 9.6 Implementación y coop

- Dominio (`farm/domain/HelperJobs.cs`, `FarmState.cs`,
  `FarmAuthority.cs`):
  - `FarmJob`: `till`, `sow`, `water`, `cultivate` (Cosechar), `carry`
    (Cuidar animales), `mine`, `fish`. `HelperJobs.of` (criaturas),
    `HelperJobs.people`, `HelperJobs.cycle` (la lista de tareas) y
    `HelperJobs.active` (qué hace con su tarea).
  - `FarmState`: `marks` (estacas por base), `sacks` (saco de semillas
    por base), `PlotState.plan`, `hands` (gente contratada: id, nombre,
    color, base, de quién vino, quién la contrató y su tarea).
  - Pedidos nuevos: `estacar` (poner o quitar), `saco` (guardar
    semillas), `contratar`, `tarea` (de la gente), `despedir`; `ayudar`
    lleva `arar` (cuántas estacas), `sembrar`, `regar`, `cultivar`
    (nivel), `cargar` y, para los viajes que se ven, `solo` (las celdas)
    o `pen` (el corral). Cambios: `estacada`, `ensacado`, `contratada`,
    `tareada`, `despedida`, `ayudado` (con `ar` aradas y `se` sembradas).
- **Coop**: todo lo de la base (estacas, saco, plan, gente y sus tareas)
  lo decide el anfitrión y lo ven todos igual. Las criaturas son de cada
  jugador: su tarea se guarda con su dueño (`jugador_granja.json`) y
  cada PC pide el trabajo de las suyas; la gente la hace trabajar la PC
  de quien la contrató (si no está, la base duerme). Los paseos se
  dibujan en cada PC (como los animales del corral); lo que hacen llega
  igual a todas.
- Presentación: `FarmController` (asignar, estacas, viajes),
  `FarmHands.cs` (la gente que camina), `StableWalkers.onWork` (la
  criatura llegó a su trabajo) y `StableWalkers.shown` (dónde está cada
  una, para la E), `VillageController.extraOptions` (la opción de
  contratar).

### 9.7 Fabricar en las estaciones (pedido del dueño, 2026-12-10)

Pedido del dueño (Aprobado): «que puedas automatizar la creación de
cosas, todo lo demás, que ya sea por criaturas o por NPCs». El crafteo a
mano en el Tab sigue igual; esto es **además**.

**Estaciones y cola** (`estaciones.md`, de Recursos). La mesa de
trabajo, el horno (fundición), el telar y el yunque de una base tienen
una **cola de pedidos**. Cada unidad toma sus materiales de los cofres
de la base y, al terminar, deja el producto en el primer cofre con
lugar. La unidad solo avanza mientras **alguien atiende** la estación:
un viajero ×1, una ayudante ×0,75, hasta ×2. Dos clases de pedido:

- **Suelto**: «haz 6 tablas». Sale de la cola al terminar.
- **Permanente**: «mantener 20 lingotes de hierro». Mientras en los
  cofres de la base haya menos de 20, la estación hace; al llegar,
  espera. Nunca se acaba (lo guarda la cola, `estaciones.md` §4).

**Quién sabe usar cada estación** (cuatro tareas nuevas en la lista de
§9.2, después de Pescar):

| Tarea | Estación | Criaturas | Gente |
|---|---|---|---|
| **Carpintería** | mesa de trabajo | Planta o Tierra | carpintera |
| **Fundir** | horno | Fuego | herrera |
| **Forjar** | yunque | Piedra, o Fuego y grande (≥ 0,7) | herrera |
| **Tejer** | telar | Planta o Viento (fibras y plumas) | tejedora |
| **Leñar** | leñera (`progresion_y_automatizacion.md` §4.5) | Tierra, Piedra o grande (≥ 0,7) | campo o carpintera, **con hacha** |

- La gente contratada tiene un **oficio** (`FarmHand.trade`): `campo`
  (la huerta y los animales, lo de §9.1), `herreria` (Fundir y Forjar),
  `tejido` (Tejer) o `carpinteria` (Carpintería). Lo de antes, sin
  oficio, es `campo`. El oficio sale del vecino que la recomienda
  (Pueblos lo decide al contratar).
- «Todo lo que sabe» incluye las estaciones; con E se elige una sola
  como cualquier tarea.

**Elegir estación.** Cada 2 s, la que no tiene trabajo mira las
estaciones de su base con un pedido que se puede hacer
(`StationState.openJobs`), que sepa usar y que no esperen materiales.
Va a la que nadie atiende; si todas tienen a alguien, a una con menos
de **2 ayudantes** (los viajeros no ocupan lugar); a igualdad, la que le
toca por su semilla, para que no vayan todas a la misma.

**Un viaje (que se vea quién hace qué).** Igual que la huerta (§9.3):

1. **Va al cofre** de la base que tiene los materiales (el más viejo,
   como la estación), se agacha 1 s y sale con un **bulto** (un cubito
   con el color del material) en el lomo o en los brazos.
2. **Va a la estación** y la **atiende** (`est_atender` con `on`):
   criaturas con la cabeza gacha meciéndose, gente agachada con el brazo
   arriba y abajo; chispas, humo o hilos los pone la estación. La barra
   de la unidad avanza ×0,75 por ella.
3. Cuando la estación **termina una unidad** y la deja en un cofre, la
   que atendía **lleva el bulto a ese cofre** (`est_atender` con `off`
   al irse), se agacha 1 s y vuelve a elegir.
4. Después de **40 s** seguidos atendiendo sin que salga nada, se estira
   y vuelve a elegir (el paseo se renueva).

- El bulto es solo lo que se ve: los materiales y el producto los mueve
  la estación, en sus cambios (`estaciones.md` §4). Cerrar el juego a
  medio viaje no pierde nada.
- Sobre la cabeza, a ≤ 10 u (tope 6), un cartelito: «Lila · Lingote de
  hierro» (y «· 12/20» si es permanente). Mirando a la ayudante, el
  aviso de E dice también qué está haciendo.
- **Las que no pasean** (aves, peces, las que están lejos de la cámara):
  atienden desde el establo mientras la base está despierta (≤ 2 000 u
  del dueño), sin paseo ni cartelito.

**API** (`estaciones.md` §4.1): `StationState.openJobs(base)` (las
estaciones con trabajo, quién atiende y si faltan materiales), el
pedido `est_atender` (`on` y `off`) y el cambio `est_hecho` (la
estación, lo que salió y a qué cofre fue). Granja:

- `HelperJobs` (aptitudes y oficios) y `farm/domain/CraftTrips.cs`
  (`CraftTrips.pick`, `CraftTrip` y sus tramos).
- `farm/domain/CraftCrew.cs` (`CraftCrew`): el viaje de cada una, la
  pieza adonde va (cofre o estación), `est_atender` al llegar y al
  irse, las que atienden sin pasear y soltar a los 30 s sin verse.
- `farm/presentation/FarmCrafting.cs`: la pieza como punto (delante
  de ella, del lado del centro de la base), el bulto y los cartelitos
  (`WorldGame.farmTags`).
- Ganchos de `FarmController` que pone la página con Recursos:
  `stationJobs` (de `openJobs`), `stationRequest` (manda el pedido) y
  `stationDone(estación, cofre)` (con `est_hecho`). Sin `stationJobs`
  las ayudantes hacen solo la huerta.
- Las criaturas que pasean (`StableWalkers`) dan una vuelta corta entre
  ronda y ronda de trabajo, como en la huerta; la estación sigue
  atendida mientras tanto (el viaje no se suelta).

**Coop y guardado.** La cola la decide el anfitrión y todos la ven
igual. Cada viaje lo hace la PC del dueño de la criatura o de quien
contrató a la persona (§9.6); esa PC manda `est_atender`. Los paseos se
dibujan en cada PC con lo que dice la cola (quién atiende qué). Quién
atiende no se guarda (al cargar, vuelven a elegir); el oficio de la
gente sí, en `granja.json` (`FarmHand`, clave `of`).

**Rendimiento.** Sin dibujos nuevos salvo el bulto (instancias de un
cubito) y los cartelitos (texto del HUD). Elegir: a lo más una vez cada
2 s por ayudante. ≤ 0,05 ms por cuadro.

## 10. Coop y guardado

- Igual que la fase 9: **el anfitrión decide**, los demás piden y todos
  aplican los cambios en orden (`FarmAuthority`, `FarmState.apply`).
  Mensajes con prefijo `gr`: `grpedido`, `grcambios`, `grmundo`, `grhola`.
- **Cambios**: `arada`, `desarada`, `sembrada`, `regada`, `cosechada`,
  `jaula` (armada, levantada, vaciada), `ida` (cazado o capturado:
  «ido hasta»), `entra` (al corral), `sale` (cargado a la mano),
  `limpia` (bases y corrales que la construcción ya borró),
  `comida` (enamorar, cría), `recogido`, `ayudado` (lo de los
  ayudantes en la huerta y los corrales), `estacada`, `ensacado`,
  `contratada`, `tareada`, `despedida` (§9.6).
- **Mundo** (lo escribe el anfitrión o quien juega solo):
  `mundos/<semilla>/granja.json`: huerta por base, corrales con sus
  animales, jaulas y los animales idos. A lo más cada 20 s y al salir.
- Los animales salvajes de granja se mueven en cada PC (como la fauna);
  solo «ido hasta» se comparte. Los del corral pasean distinto en cada PC
  (solo se comparte quién está y su hora de nacer).

## 11. Rendimiento (GTX 1060, 60 FPS)

| Qué | Dibujos por pase |
|---|---|
| Tierra arada (todas las bases) | 1 (`InstancedMesh`) |
| Cultivos (hojas y fruto) | 2 |
| Animales de granja (salvajes y del corral, partes) | 1 (`PartBatch`, con sombra cerca) |
| Jaulas, dardo y productos | 1 |
| **Total** | **≤ 5** |

- El material de la huerta (`scenery.gdshader`) se engancha a la luz y la
  cámara del mundo (`WorldGame.shareSceneryLook`, obligatorio en
  `FarmView.create`): su fundido mide la distancia a `camera`, y sin ella
  todo queda «a 12 500 u» y no se dibuja.
- **LOD con fundido**: la huerta y los corrales se dibujan a < 80 u y se
  desvanecen entre 60 y 80 u (escala y el dithering del material); los
  animales entran y salen con `fade` (0,6 s) y los salvajes lejos
  (> 18 u, sin seguirte) dan un paso doble cada dos, como la fauna
  (`FarmWild.halfRateRange`). Nada aparece de golpe: lo arado crece de 0
  a 1 en 0,3 s, lo sembrado brota con escala.
- **Paso fijo**: el paseo del corral, el seguir y el vuelo del dardo
  avanzan a **30 Hz** (dardo 60 Hz) con acumulador; el dibujo interpola.
- **CPU**: la huerta solo rearma sus instancias cuando cambia la
  revisión o cada 1 s (etapas); los corrales a > 45 u no se simulan (sus
  productos salen de la hora). ≤ 0,3 ms por cuadro en total.
- La sombra la acota el mapa de sombras del motor (como la fauna, que
  usa la misma `PartBatch` con sombra); nada de la granja entra al
  reflejo del agua.

## 12. Lo que quedaba abierto (con la recomendación, que se implementa)

1. **¿Huerta en cualquier lado o solo en bases?** Solo en bases: así la
   guardan, la cuidan las ayudantes y nadie siembra el mundo entero.
2. **¿Cómo se duerme a un animal?** Con **dardos de sueño** lanzados a
   mano (no con el arco: el arco sigue siendo para cazar).
3. **¿La trampa es la de la fase 8?** No: una **jaula** aparte que
   atrapa vivo; la trampa de caza sigue igual.
4. **Especies**: gallina, oveja, cabra y cerdo trufero (4, una por
   producto). Más después.
5. **¿Los animales tienen hambre?** No (chill): dan productos siempre;
   la comida es para atraer y criar.
6. **Oficio**: la aptitud sale de la especie; desde el 2026-12-08 se
   elige la **tarea** entre sus aptitudes con E mirándola (§9.2), sin
   menús. El progreso de la doma v2 lo hace rendir más.
7. **Corral como pieza única** (y no cercas que encierran): siempre
   funciona, se ve bien y se guarda como cualquier pieza.

## 13. Pruebas (`pruebas/Features/Farm/`)

- Huerta: rectángulo de la azada (tope 6 × 6), celdas que no se aran,
  tope por base, sembrar en fila, regar 3 × 3, crecer seca (0,35) y
  mojada (1), etapas, cosecha con semillas, lluvia.
- Animales: tabla de especies y comidas, aparición determinista por
  celda, reaparición a 900 s, botín de caza.
- Captura: atraer (distancia, velocidad, renovar, dejar de seguir),
  dormir 45 s, jaula (tiempos, base cerca, hábitat, rearmar).
- Corral: tope 8, entrar y salir, desarmar con animales.
- Crianza: dos enamorados → cría, enfriamiento 600 s, crecer a 1 200 s,
  comida a la cría.
- Productos: acumular hasta 3, recoger, crías sin productos.
- Ayudantes: oficios por especie (dos oficios), cantidad por nivel,
  tirada extra con 4 corazones, regar y cultivar la huerta, cargar
  productos, minar, pescar con agua cerca, tope 10; tareas (ciclo,
  activas), estacas que se aran, sembrar desde el saco, semillas que
  sobran al saco, contratar (amistad, pago, tope 3, un pariente por
  vecino), despedir, viajes con solo una celda; estaciones (§9.7):
  aptitud por especie y oficio, elegir estación (materiales, tope 2,
  reparto por semilla), tramos del viaje, `est_atender`, JSON; afuera: alforjas de
  14 con la de carga, el bloque extra de la que mina, recetas de lana.
- Coop: los cambios aplicados en dos estados dan lo mismo; ida y vuelta
  por JSON.
