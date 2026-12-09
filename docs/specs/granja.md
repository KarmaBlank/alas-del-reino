# Spec: Granja — huerta con azada, animales de granja, corral, crianza, productos y criaturas ayudantes

Estado: **Aprobado** (2026-12-07). Lo que pidió el dueño cuenta como
aprobado; lo que quedaba abierto está en §12 con la recomendación, que es
lo que se implementa.

Paraguas: `loop_criaturas.md` §9.1 (plantas de Ecos), §9.5 (establo y
compañeras que ayudan) y §19 (fases 8 y 9); `mundo_vivo.md` §5 (criaturas
que trabajan). Se apoya en `construccion.md` (bases, cofres, establo,
macetas: §16 nuevo, corral y tierra arada), `pesca_y_cocina.md` (fauna,
caza, trampas, cocina) y `criaturas.md` §17 (doma v2, nivel y vínculo).
Referencia de cultivo: `farming.md` de Ecos del Tiempo (solo lectura).

Código en `lib/features/farm/` (`domain`, `data`, `presentation`).
Los compartidos (`world_page.dart`, `combat_controller.dart`,
`building_controller.dart`, `animal_agent.dart`, `animal_rig.dart`)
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
   ayudan a **minar** y a **pescar**. Son las domadas del Códice; una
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
- No se ara: fuera de la base, en agua, con pendiente > 25°, donde hay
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
  terreno facetado y la hierba. Lo sembrado nace sobre el cantero.
  Los colores de vértice de `scenery.fmat` van como los de las piezas y
  la imagen sale sin corrección de gamma: el sol aclara ~×2,2 y la
  sombra deja ~×0,4. Por eso el color es el #5a3d26 ×0,6 (0,21/0,14/
  0,085): tal cual se veía tostado claro (~#c8a070) y pasado a lineal,
  negro (prueba del 2026-12-08).
- **Arena y nieve no se aran**: la azada se niega con «Arena: pon
  tierra para arar» / «Nieve: pon tierra para arar» y la celda sale en
  naranja en el recuadro. Se mira la capa de arriba del suelo en el
  centro de la celda (`DigController.topAt`): si con el pico se **suma
  tierra** encima (clic con tierra en la mano, `picar.md`), la celda se
  vuelve arable y la tierra se ve en el suelo. Pasto, tierra y barro se
  aran como siempre. En coop lo ven igual los dos: los cambios del pico
  ya se comparten, y la regla sale de ellos y de la semilla.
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
  < 3 u («Regadera llena»), o sola mientras llueve sobre ti.
- **Clic** riega un cuadro de **3 × 3** celdas alrededor de la apuntada
  (una carga). Arrastrar riega cada cuadro nuevo que pisa el centro.
  Con la regadera en la mano se marcan en verde solo las celdas aradas
  de ese cuadro (naranja si está vacía); sobre el pasto no se marca nada.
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
- Implementación: `farm/domain/pens.dart` (`PenRules`, `PenState`,
  `PenAnimal`, `PenWalker`, `FarmGuards`); la construcción pregunta con
  `BuildState.placeGuard` y `dismantleGuard`, que la granja engancha.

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

## 8. Productos

- Cada adulto **acumula** su producto: listo = ⌊(ahora − desde) / cada⌋,
  **hasta 3** guardados. Sale de la hora: nada avanza cuadro a cuadro.
- Una cría empieza a juntar al hacerse adulta (desde `max(desde,
  adulta)`), así que el tope de 3 no se llena mientras crece.
- **Recoger** (E dentro del corral, «Recoger (N): huevo, lana») da todo
  lo listo de ese corral y pone «desde» en ahora (cambio `recogido` con
  los ids). Implementación: `ProductRules` en `farm/domain/pens.dart`. La oveja se ve esquilada hasta que vuelve a tener
  lana; la gallina deja huevos en el heno (bolitas que se ven).
- Objetos: **huevo** (el de la fase 8, `huevo`), **lana** (material
  nuevo), **leche** (comida nueva, cura un poco), **trufa** (comida
  nueva). Los platos de la cocina los podrán usar (fase 8, `Dishes`).
- **Lana**: **cuerda de lana** (lana 1 → cuerda 2, a mano; rinde más
  que la fibra) y **alforjas de lana** (lana 4, cuerda 2, cuero 1, en la
  mesa de trabajo). Se aprenden al juntar la primera lana. Son recetas
  con id propio (`Recipe.key`: `cuerda_lana`, `alforjas_lana`) porque
  dan lo mismo que otra receta.

## 9. Criaturas ayudantes

### 9.1 Cómo encaja con la doma v2 (fase 5)

- Regla de siempre: **una sola compañera afuera** contigo
  (`CompanionParty.out`). Las del **establo** (`CompanionParty.stable`)
  viven en la base de tu establo (`construccion.md` §9) y **trabajan
  ahí**.
- Cada compañera tiene un **oficio** que sale de su especie
  (`HelperJobs.of(elementos, montura, acuática)`), sin elegirlo:

| Oficio | Quién | Qué hace en la base (cada 120 s del mundo) |
|---|---|---|
| **Regar** | elemento Agua | moja toda la huerta de la base (cada celda plantada queda mojada 240 s) y las macetas (§9 de construcción) |
| **Cultivar** | elemento Planta | cosecha lo maduro de la huerta y vuelve a sembrar con la semilla que dio; lo demás al cofre |
| **Cargar** | montables de tierra o anfibias (y las grandes, tamaño ≥ 0,7) | lleva los **productos de los corrales** de la base al cofre |
| **Minar** | elementos Tierra o Piedra | piedra 2–4, pedernal (1 de 2) y cristal (1 de 3) al cofre (antes «traer piedras») |
| **Pescar** | acuáticas o montura de agua | si hay agua a < 30 u del centro de la base, 1 pez del catálogo por vuelta al cofre |
| **Dar luz**, **traer plumas**, **recoger bayas** | Fuego/Luz, Viento, Planta | lo de `construccion.md` §9, sin cambios |

- Una compañera puede tener **dos oficios** (su elemento y su forma: una
  montura acuática de agua riega y pesca).
- **Progreso** (`criaturas.md` §17): la cantidad de cada vuelta crece con
  el **nivel** (×(1 + 0,02 · (nivel − 1)), redondeado por tirada) y con
  **4 o más corazones** de vínculo sale una tirada extra de lo «a veces».
  Trabajar en la base **no** da experiencia (la XP sigue siendo de las
  peleas) pero sí **vínculo**: +1 cada 10 vueltas (se suma al volver a
  sacarla; nunca baja).
- Tope **10** trabajando por base (`mundo_vivo.md` §5.3). Lejos del dueño
  (> 2 000 u) la base duerme, como hoy; al volver se cuentan las vueltas
  que faltan (como los ayudantes de Ecos).
- **Se ve**: hasta 4 pasean (lo de hoy, `StableWalkers`); la que tiene
  algo que hacer **camina a la huerta o al corral** (su punto de trabajo)
  y se queda ahí 4–8 s antes de volver a pasear (una vuelta trabaja, la
  siguiente pasea). Regar va a una celda sembrada; Cultivar, a una
  madura; Cargar, a la tranquera de un corral con animales (la celda o
  el corral cambian cada 20 s, por la semilla). Minar y Pescar no tienen
  punto: pasean. Si en 25 s no llega, lo deja. Gancho:
  `StableWalkers.workPoint` ← `BuildingController.helperWorkPoint` ←
  `FarmController.workPoint`.
- Implementación (`farm/domain/helper_jobs.dart`, `FarmController`):
  - cada 120 s del mundo, quien tiene el establo cuenta las vueltas (≤ 5
    de una vez) de sus compañeras del establo (≤ 10);
  - Minar y Pescar dan cosas que van directo al cofre de la base
    (`BuildingController.helpToChest`, el pedido `ayuda` de siempre);
  - Regar, Cultivar y Cargar son el pedido `ayudar` de la granja: el
    anfitrión decide el cambio `ayudado` (celdas mojadas, cosechadas y
    vueltas a sembrar, animales cuyo producto se llevó) y lo cosechado o
    cargado va al cofre. Cultivar y Cargar no trabajan si la base no
    tiene un cofre con lugar (lo maduro y lo listo esperan);
  - Pescar mira una vez por base si hay agua a ≤ 30 u (16 rumbos a 8,
    16, 24 y 30 u) y saca un pez de esa agua (`FishCatalog.roll`);
  - el vínculo ganado se suma a la compañera al momento y las vueltas se
    guardan en `jugador_granja.json`.
- «Traer piedras» del establo (`StableHelp`) ya no da piedras: ahora es
  Minar, aquí.

### 9.2 Afuera, contigo

- **Pescar**: si la compañera que llevas afuera tiene el oficio Pescar,
  la **ventana para clavar** del minijuego de pesca dura **25 % más**
  (el minijuego no tiene «zona buena»: es lo más parecido;
  `HelperJobs.fishingBonus`, `FishingMinigame.windowScale`).
- **Cargar**: la compañera de carga afuera suma **+4 casillas** a las
  alforjas del ave (con las alforjas puestas: 14 en vez de 10;
  `MountGear.carrier`, `helperSlots`). Si se va, lo que quedó en esas 4
  se ve y se puede sacar, pero no entra más (`bagRoom`, `putInBags`,
  `shownSlots`).
- **Minar**: con la compañera que mina afuera, **1 de cada 3** bloques
  que rompes con el pico (`picar.md`) da uno más de lo mismo
  (`HelperJobs.mineEvery`, `DigController.onDig` encadenado).
- El menú de criaturas (`menu_criaturas.md`) muestra el oficio con
  `HelperJobs.describe` (qué hace en la base y afuera).

## 10. Coop y guardado

- Igual que la fase 9: **el anfitrión decide**, los demás piden y todos
  aplican los cambios en orden (`FarmAuthority`, `FarmState.apply`).
  Mensajes con prefijo `gr`: `grpedido`, `grcambios`, `grmundo`, `grhola`.
- **Cambios**: `arada`, `desarada`, `sembrada`, `regada`, `cosechada`,
  `jaula` (armada, levantada, vaciada), `ida` (cazado o capturado:
  «ido hasta»), `entra` (al corral), `sale` (cargado a la mano),
  `limpia` (bases y corrales que la construcción ya borró),
  `comida` (enamorar, cría), `recogido`, `ayuda` (lo de los
  ayudantes en la huerta y los corrales).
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

- El material de la huerta (`scenery.fmat`) se engancha a la luz y la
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
6. **Oficio**: sale de la especie, no se elige (menos menús); el progreso
   de la doma v2 lo hace rendir más.
7. **Corral como pieza única** (y no cercas que encierran): siempre
   funciona, se ve bien y se guarda como cualquier pieza.

## 13. Pruebas (`test/features/farm/`)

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
  productos, minar, pescar con agua cerca, tope 10; afuera: alforjas de
  14 con la de carga, el bloque extra de la que mina, recetas de lana.
- Coop: los cambios aplicados en dos estados dan lo mismo; ida y vuelta
  por JSON.
