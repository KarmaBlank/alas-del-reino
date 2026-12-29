# Spec: Progresión por tiers, hambre suave y automatización

**Estado:** Aprobado por el dueño (2026-12-14), con las 4 recomendaciones de §8.

## 1. La idea

El dueño, el 2026-12-14: «al final para mí es como un Minecraft».

El loop es: **explorar → conseguir materiales → subir de tier → automatizar → crear**.

- Las herramientas de mejor tier son mejores: pican, talan y aran más
  rápido, y riegan o cavan más área.
- Cada quien juega a su manera:
  - algunos juntan solo lo que necesitan;
  - otros juntan mucho para construir y montan granjas de madera, piedra
    y metal.
- **El tier más alto no se puede fabricar ni automatizar.** Como el
  diamante, solo se encuentra explorando.
- La automatización la hacen **criaturas y aldeanos que trabajan**, y la
  **urdimbre**, la energía mágica del mundo, que se comporta como la
  electricidad de Tears of the Kingdom y no como redstone.
- Sigue siendo chill:
  - no hay oleadas contra la base;
  - el hambre nunca mata;
  - nada se pierde.
- Complementa el Códice v2 (`codice-v2`): los hitos del Códice dan
  recetas y piezas de estos tiers.

## 2. Tiers de materiales (mía; los nombres tienen lore)

Worldloom es el Telar de Mundos: el planeta está tejido, y lo más hondo y
raro es el «hilo» del telar.

| Tier | Material | De dónde sale | ¿Se puede automatizar? |
|---|---|---|---|
| 0 | Madera y pedernal (lo que ya hay) | Árboles y suelo | Sí: granja de árboles con semillas de árbol |
| 1 | Piedra | Picando roca | Sí: cantera viva (§5) |
| 2 | Cobre | Vetas a >0,9 de hondura, laderas | Sí: veta viva |
| 3 | Hierro | Vetas a >4 de hondura | Sí: veta viva, solo las profundas |
| 4 | **Ámbar de albor** (cristal tibio que guarda luz) | Cavernas hondas, junto a lagos subterráneos | Solo a mano y poca cantidad: se puede refinar, pero no generar |
| 5 | **Hebra estelar** (hilo del telar caído del cielo) | Solo explorando: el corazón de las cavernas más hondas, nidos de titanes y sitios de legendarios. No reaparece | **No**, nunca |

Notas:

- Hoy ya existen cobre, hierro y cristal (`dig_ores.dart`). El cristal
  actual pasa a ser el ámbar de albor, o su mena.
- Cada tier **habilita el siguiente**: con pico de piedra no se pica
  hierro (sale «muy duro»), con pico de cobre sí. Así el jugador siempre
  sabe qué le falta.
- Para fundir se necesita **horno + combustible**. El combustible es
  agnóstico: madera, carbón vegetal, carbón mineral o lo que tenga valor
  de combustible.
  - El carbón vegetal sale de quemar madera en un horno de carbonera.
  - El carbón mineral sale de una veta en la roca.

### 2.1 Qué mejora cada tier

| Herramienta | Qué mejora por tier |
|---|---|
| Pico | Velocidad de picado y qué menas puede romper |
| Hacha | Golpes por árbol (madera 3, piedra 2,5, cobre 2, hierro 1,5, ámbar 1, hebra 1 con más madera) |
| Azada | Área de arado: 1, luego 1×3, luego 3×3 |
| Regadera y cubeta | Área que moja: 3×3 en el tier 1, 5×5 en el 3 y 7×7 en el 4 |
| Cubeta | Más cargas por llenado |
| Armas y arco | Daño y estamina por golpe. **Arco** (2026-12-15, `combate.md` §5.0.2): rústico (madera) → reforzado (cobre) → compuesto (hierro) → uno de material raro más adelante. La salida es tensión × tier (3→30, 6→40 y 12→52 u/s) y el daño ×0,8, ×1 y ×1,25. Se mejora en el banco: el arco de antes más 2 lingotes |

Las herramientas de aldeanos usan la misma tabla (§4.3).

### 2.2 Fase A: lo que quedó hecho (decisiones finas, 2026-12-14)

Fuente: `stations/domain/tool_tiers.dart`, `fuel.dart`, `metal_items.dart`.

**Herramientas por tier** (tiers 0–3; el 4 y el 5 llegan con el ámbar y la
hebra):

| Tier | Hacha | Pico | Azada | Regadera |
|---|---|---|---|---|
| 0 pedernal | `hacha_piedra` («Hacha de pedernal», la de siempre) | — | — | — |
| 1 piedra | `hacha_roca` (a mano: 2 palos, 3 piedras, 1 cuerda) | `pico_piedra` (el de siempre) | `azada` (la de siempre) | `regadera` (la de siempre) |
| 2 cobre | `hacha_cobre` (yunque) | `pico_cobre` (yunque) | `azada_cobre` (yunque) | `regadera_cobre` (yunque) |
| 3 hierro | `hacha_hierro` (la de siempre) | `pico_hierro` (el de siempre) | `azada_hierro` (yunque) | `regadera_hierro` (yunque) |

- Las recetas de cobre se aprenden al tener un lingote de cobre; las de
  hierro, al tener uno de hierro (como el hacha y el pico de hierro).
- **Hacha**: el poder es 3 ÷ golpes de la tabla de §2.1 (×1, ×1,2, ×1,5,
  ×2) y divide los golpes de `ChopTuning.hitsToFell` (4–8). Un árbol de 8
  golpes con pedernal cae en 4 con hierro.
- **Pico**: piedra ×1, cobre ×1,3, hierro ×1,6 (divide los golpes de cada
  celda de `DigRules.hits`). Qué rompe cada uno:
  - roca, cobre y carbón: desde el pico de piedra;
  - hierro: desde el de cobre;
  - cristal (la mena del futuro ámbar): solo el de hierro.
  - Con uno menor sale «Muy duro: necesitas un pico de …» y no se pica.
  - Tierra, arena y lo blando, con cualquier cosa.
- **Azada**: el clic solo ara 1 (piedra), 1×3 (cobre, a lo largo de las
  filas del huerto) o 3×3 (hierro). Arrastrar sigue arando un rectángulo,
  de lado máximo 3, 4 o 6 según el tier (antes 6 con cualquiera).
- **Regadera**: piedra 3×3 y 10 cargas; cobre 3×3 y 20 cargas; hierro 5×5
  y 20 cargas.
- **Cubeta**: queda de un solo tier en la fase A. Está atada a la
  simulación del agua (`water.md`) y se revisa con ella.

**Combustible agnóstico.**

- Toda receta del horno pide **1 de calor por unidad**, salvo el carbón
  vegetal, que pide 0 porque la madera se quema a sí misma.
- Calor de cada objeto, en maderas: carbón de piedra 4, carbón vegetal 2,
  madera 1, resina 0,5, palo 0,25.
- Se paga con el **mismo orden de siempre**: lo adelantado, y después los
  cofres de la base. Dentro de cada fuente, primero lo que solo sirve para
  quemar.
- Lo que sobra de un objeto **queda como calor en el horno**
  (`StationQueue.heat`, se guarda) para la unidad siguiente. Nada se
  pierde: un carbón vegetal funde dos lingotes.
- Al encargar, se adelanta de la mochila el combustible justo, además de
  los ingredientes.
- Cambios de recetas:
  - El lingote de hierro ya no lleva madera de ingrediente: ahora es
    combustible.
  - **Carbón vegetal** (`carbon`): 3 maderas → 2 en el horno, 10 s. Se
    aprende al tener mena de cobre, de hierro o carbón de piedra.
- **Carbón de piedra** (`carbon_mineral`):
  - Sale de la veta de carbón (`DigMaterial.coal`, negra, 3 golpes como
    la roca).
  - Las vetas son anchas y están por zonas, como el cobre, desde la
    hondura mínima de las menas.
  - Se calcula después del cobre, así las vetas que ya había no se
    mueven.
  - No se pone como bloque.

**Códice**: los hitos que quedaron sin premio **no** dan recetas de tier.
Las herramientas de cobre y hierro ya se aprenden al tener el lingote, y
atarlas al Códice las escondería detrás de domar criaturas, que es otro
camino.

### 2.3 Cada tier en las cuatro áreas (pedido del dueño, 2026-12-15)

Hoy los materiales casi solo dan herramientas. Cada tier tiene que dar
algo en **las cuatro áreas**: herramientas, combate, casa y criatura.

| Tier | Herramientas (§2.2) | Combate | Casa | Tu criatura |
|---|---|---|---|---|
| 0 madera y pedernal | hacha de pedernal | arco rústico, lanza de palo, peto de corteza | piezas de madera y paja | silla de viaje |
| 1 piedra | hacha, pico, azada, regadera | maza de piedra, flechas de punta de piedra | muros y pisos de sillar | protección de corteza y piedra |
| 2 cobre | las cuatro de cobre | arco reforzado, espada de cobre, cota de cobre | tejas, rejas y farol de cobre | silla y protección de cobre |
| 3 hierro | las cuatro de hierro | arco compuesto, espada de hierro, armadura de hierro | vigas, puertas y bisagras de hierro | silla y barda de hierro |
| 4 ámbar de albor | (fase C) | filos y puntas de ámbar que alumbran | lámparas y vitrales de ámbar | amuleto de ámbar |
| 5 hebra estelar | (fase C) | lo mejor; no se fabrica en serie | — | arnés de hebra |

- **Arco** (pedido aparte en `combate.md`): la velocidad de salida es
  tensión × tier y la gravedad siempre actúa. Rústico con poca tensión
  cae casi al frente; uno bueno con poca tensión ya llega lejos.
- **Armas y armadura**: el daño, la defensa y la estamina por golpe
  suben con el tier, en la misma escala que `ToolTiers.power`.
- **Casa**: las piezas de tier alto aguantan más y se ven distintas;
  así la base muestra lo que avanzaste.
- **Criatura**: el equipo de sus 3 casillas (silla, protección y
  amuleto) sale de estos materiales, no solo de escamas y lana.
- Recetas en el banco o el yunque según el tier, como las herramientas.

## 3. Hambre suave (reemplaza «sin hambre» de `loop_criaturas.md` §1)

- El jugador tiene una barra de **saciedad**, pequeña, junto a la vida.
  Baja despacio: llena dura ~2 días de juego si solo caminas, y baja más
  rápido si corres, nadas o peleas.
- Con hambre (barra en 0):
  - **no hay estamina**: no puede correr, esquivar ni hacer el impulso
    del ave a pie;
  - **la vida no se regenera**.
  - **Nunca mata.**
- La comida cocinada llena más y da efectos (lo que ya existe en
  `cooking/`). La comida cruda llena poco.
- En coop, cada quien tiene su barra.

### 3.1 Fase A: números (2026-12-14)

Fuente: `player/domain/hunger.dart`.

**La barra**
- Va de 0 a 100 y empieza llena.
- Baja 100 cada 2 días de juego (2 × 1 440 s) si caminas o estás quieto.
- Baja ×2 si corres o nadas, y ×2,5 si peleas.
- Baja con el tiempo real del juego, no con el reloj del mundo. Dormir
  salta la hora y **no** la baja (§8, decisión 2).

**En 0**
- La estamina no se usa:
  - no hay impulso a pie (Shift) ni esquiva;
  - la del combate (golpes y bloqueo) sigue, para que una pelea con
    hambre no sea injusta.
- Ninguna vida se regenera: ni la natural, ni la de la fogata, ni la de
  los platos.
- Nunca mata: el hambre no quita vida.

**Lo que llena**
- Lo crudo que se come con la mano: 8 (bayas, frutas, hongos, carne
  cruda…).
- Un plato cocinado: 35 × el factor de su calidad (`Dishes.factor`).
- Se guarda en `jugador.json` («saciedad»).

**HUD**
- Una barra chica, ocre, debajo de la vida y la estamina, en el mismo
  pintor (sin widgets nuevos por cuadro).
- Late suave por debajo del 15 %.

## 4. Automatización: trabajadores y logística agnóstica

### 4.1 Los trabajadores

**Criaturas.** Trabajan con su biología, sin herramientas, según su
elemento o tamaño:

| Tipo | Trabajo |
|---|---|
| Tierra o grandes | Picar y acarrear |
| Fuego | Atizar el horno; su llama cuenta como combustible lento |
| Agua | Regar |
| Viento | Llevar cosas lejos |
| Planta | Cultivar |
| Rayo | Generar urdimbre (§6) |

Cada especie tiene 1 o 2 trabajos y un **nivel por trabajo** (1–5), que
se ve en el Códice.

**Aldeanos reclutados** (ya existen en `recruit.dart`). Hacen cualquier
trabajo, pero **necesitan la herramienta**: un aldeano con pico de hierro
pica como el tier de hierro. Se le da en la mano y la herramienta se
gasta.

### 4.2 Logística agnóstica (la idea del dueño)

**Regla 1: cada trabajador tiene un puesto.** Es una estación o un
lugar: un horno, una veta viva, una huerta o un cofre, con un radio de
trabajo de ~8 u.

**Regla 2: un trabajador solo conoce su puesto y lo que tiene al
lado.** No sabe de dónde vino cada cosa.

- Si su puesto es un horno:
  - toma del contenedor más cercano dentro del radio lo que el horno
    necesita (mena o combustible);
  - deja el resultado en el contenedor más cercano que lo acepte.
- Si su puesto es una veta viva, extrae y deja en el contenedor más
  cercano.
- Si su puesto es un cofre de **acarreo**, lleva lo que tenga de un cofre
  A a un cofre B. Los dos los marca el jugador. Es el puente entre
  islas de trabajo.

**Regla 3: los contenedores pueden tener filtro opcional** («solo
combustible», «solo menas», «todo»). Sin filtro aceptan todo.

**Ejemplo (el que dio el dueño):**

- Veta de carbón → criatura A pica → cofre 1.
- Criatura B, puesto en el horno 2: toma carbón del cofre 1 (está a su
  lado) y mena de hierro del cofre 3, y deja lingotes en el cofre 4.
- Otra cadena: árboles → aldeano con hacha → cofre de madera → criatura
  de fuego en el horno de carbonera → carbón vegetal al cofre 1.

Nadie sabe de dónde viene el carbón; solo saben que está al lado.

### 4.3 Ritmos y balance (mía)

- Picar a mano en una veta viva rinde 1 por cada ~8 golpes.
- Una criatura con trabajo de nivel 3 rinde 1 cada ~20 s de mundo.
- Se puede tener tantos trabajadores como lugares tenga la base, y el
  número de lugares crece con su tamaño (`base_grid.dart`).
- Los trabajadores se cansan y descansan en el establo o en la cama. No
  hay castigo, solo pausas.

### 4.4 Rendimiento y coop (obligatorio)

**Simulación** (ver [[alas-del-reino-60fps]]):

- Es un paso fijo, de mundo, de 1 s, en Dart puro y serializable.
- Lejos de la base (más de `awakeReach`), la base se simula **por
  tasas**: al volver se calcula cuánto se produjo, como `StableHelp`
  hoy.
- Cerca, los trabajadores caminan de verdad, pero con un límite de
  8 animados a la vez; el resto se mueve «a saltos» detrás de cámara.

**Coop:** el anfitrión simula y los demás reciben el estado de los
cofres y los trabajadores.

### 4.5 Fase B1: lo que quedó hecho (corte mínimo jugable, 2026-12-14)

Se apoya en lo que ya existía: las colas de las estaciones, con pedidos
sueltos y permanentes (`estaciones.md` §4), y las ayudantes que van y
vienen con su bulto (`granja.md` §9.7). Cada estación pasa a ser un
**puesto**.

**Logística local** (`PostRules`, `station_state.dart`):

- La estación toma ingredientes y combustible solo de los cofres a
  **≤ 8 u** (`PostRules.reach`), del más cercano al más lejano.
- Deja el producto en el cofre de al lado más cercano que lo acepte y
  tenga lugar. «Acepta» lo dice el **tipo del cofre**
  (`inventario.md` §7), que ya existía y hace de filtro (regla 3); sin
  tipo acepta todo. Si ningún cofre lo acepta por su tipo, va al primero
  con lugar; lo que no cabe, a la bandeja.
- Un pedido permanente cuenta lo que hay en los cofres de al lado.
- Una estación **sin ningún cofre a ≤ 8 u** usa los de toda la base,
  como antes, para que las bases viejas sigan andando.

**La leñera** (pieza `lenera`, estación `Station.woodpile`):

- Es un tajo con el hacha clavada y troncos apilados. Cuesta 4 maderas,
  4 palos y 2 piedras.
- Su receta `lena` no pide nada y da 1 madera cada 15 s a ×1.
- Tarea nueva de las ayudantes: **Leñar** (`FarmJob.chop`).
  - La saben las criaturas de Tierra o Piedra y las grandes (≥ 0,7).
  - De la gente, el oficio campo y el de carpintería.
- Las ayudantes van directo al tajo, sin pasar por el cofre, y llevan
  la madera al cofre al terminar cada unidad.
- **La gente leña con hacha** (decisión 3 de §8):
  - La leñera toma el **mejor hacha** de los cofres de al lado (cambio
    `est_hacha`).
  - Sin hacha, la gente no avanza. Las criaturas no la necesitan.
  - El tier multiplica la velocidad de la gente con `ToolTiers.power`:
    ×1, ×1,2, ×1,5 y ×2.
  - El hacha dura **40 unidades** (`PostRules.axeUses`) y se gasta: al
    llegar a 0 desaparece y la leñera busca otra.
  - Se guarda con la cola (`ha`, `hu`). Si se desarma la leñera, vuelve
    a un cofre.
  - La gente se dibuja con el hacha en la mano derecha, con la cabeza
    del color de su tier. La lleva quieta de camino y la sube y baja
    sobre el tajo mientras leña.

**La llama de las criaturas de fuego** (§4.1):

- La criatura que funde atiende el horno con `est_atender` + `fuego`.
- Su llama da **1 madera de calor cada 30 s** (`PostRules.flameHeat`),
  hasta el calor de una unidad. Con ella sale un lingote sin combustible
  en los cofres, más despacio.
- Las llamas no se guardan; se mandan al atender, como `workers`.

**La cadena:** leñera → cofre → horno con «mantener N carbón vegetal» →
cofre → horno con lingotes, que quema ese carbón. Nadie lleva el
combustible: está al lado.

**Prueba en el juego:** `--prueba --prueba-puestos <carpeta>`.

- Arma un taller con leñera, dos hornos, un cofre y un establo.
- Pone en el establo una criatura de fuego con la tarea Fundir.
- Contrata a una leñadora (campo, Leñar) y a un herrero (Fundir).
- Saca tres vistas: `criatura_horno`, `aldeano_hacha` y `cadena`.
- Anota en `puestos.txt` el cofre y quién atiende cada 10 s.

**Queda para B2:**

- filtros propios del cofre («solo combustible», «solo menas»);
- el cofre de acarreo;
- la simulación por tasas lejos de la base, que reemplaza `StableHelp`;
- el nivel por trabajo en el Códice;
- el cansancio;
- el tope de 8 animados.

La mina espera a las vetas vivas (fase C).

## 5. Vetas vivas y canteras

- Son nodos que no se agotan: cobre, hierro, carbón, piedra, arcilla y
  arena.
- Están en las paredes de las cuevas y en las laderas, y brillan un poco
  (se ven con la luz horneada de `cuevas-v3`).
- A mano rinden muy poco. Su valor es poner un trabajador.
- El ámbar de albor no tiene veta viva. La hebra estelar tampoco.
- Las menas comunes que ya existen no reaparecen (decisión del dueño):
  las vetas vivas son aparte y escasas, de 1 a 3 por región.

## 6. La urdimbre: energía mágica (estilo TotK, no redstone)

> Aprobado el 2026-12-28 (§6.1 y la energía de §6.2). Los números y la
> primera etapa están en `energia_y_maquinas.md`, que manda sobre esto.
> §6.3 sigue sin aprobar.

**Qué es.** El hilo del telar que corre bajo el mundo. Se mueve como la
electricidad de TotK: **por contacto entre piezas conductoras**. Una
pieza encendida enciende a sus vecinas conductoras, sin puertas lógicas
ni relojes.

**Fuentes:**

- un cristal de ámbar cargado: se carga de día al sol o en un santuario
  despierto;
- una rueda de molino con criatura de rayo;
- una rueda hidráulica en un río;
- una aguja de cobre en tormenta, que da picos de energía.

**Conductores:**

- **tubos de urdimbre**: de cobre en el tier 2 y de ámbar en el tier 4,
  que llegan más lejos y pierden menos;
- bloques de metal;
- agua, solo cerca de la fuente.

La madera y la piedra no conducen.

**Mecanismos:**

| Mecanismo | Qué hace |
|---|---|
| Fuelle de horno | Funde ×2 más rápido |
| Aspersor | Riega 5×5 solo |
| Bomba | Sube agua |
| Puerta y compuerta | Se abren |
| Farol | Luz sin combustible |
| Cinta de urdimbre | Mueve objetos sueltos entre cofres cercanos, sin trabajador; la única logística sin criaturas |
| Ascensor y plataforma | Se mueven |
| Imán de cosecha | Junta lo cosechado en un radio |

**Control:** una palanca, una placa de presión y un sensor de luz o de
noche. Solo encienden y apagan; no hay lógica.

**Rendimiento:** la red se recalcula **solo al poner o quitar una
pieza**, con un flood fill por componentes conexos (como la luz de
`cuevas-v3`). Por frame solo se lee un bit por mecanismo.

### 6.1 Dos caminos (BORRADOR, 2026-12-28: falta el sí del dueño)

El dueño: «podrían haber dos tipos de jugadores. Unos muy técnicos, que
utilizarían energía, cables, tuberías, redes, distintas transportadoras
[…] tipo Satisfactory o Factorio […] y otros utilizarían las criaturas
tipo Palworld». La energía deja de ser un complemento y pasa a ser un
camino completo:

- **Técnico:** rápido y constante; cuesta metal, planear y energía.
  Taladro en la veta viva → cinta → separador → horno → cofre.
- **Criaturas:** barato y listo desde el inicio, más lento; comen y
  descansan.
- **Se mezclan:** los dos usan los mismos cofres y estaciones (§4.2).
- Lo que se transporta se ve encima de la cinta o de quien lo carga.
- Con poca energía todo va más lento, no se apaga de golpe.
- Los tiers 4 y 5 siguen sin automatizarse (§2).

- **Lógica simple** (propuesta): sensores (cofre lleno, noche, poca
  energía) unidos por cable a una máquina, para prenderla o apagarla.

Si se aprueba, reemplaza lo de §6 («sin puertas lógicas», «no hay
lógica», una sola cinta), que es lo aprobado el 2026-12-14. Falta
definir el tope de máquinas por base con su costo medido en ms.

Del crafteo, el mismo día: «algo bonito, no engorroso, intuitivo e
inmersivo […] como la construcción». Propuesta: la primera vez se hace
con las manos en la estación (meter, sacar, martillar) sin castigo por
fallar; después se encarga en serie.

### 6.2 De dónde sale y cómo llega (BORRADOR, 2026-12-28)

El dueño: «¿de dónde sale la energía? ¿De dónde están los recursos? […]
me gusta una zona y quiero vivir en esa zona, pero los recursos están muy
lejos. ¿Cómo transporto esas cosas […] de manera automática hacia mi base
[…]? O que se transporte a mi base en el titán. Y el titán se mueve».

- **Materiales**: las vetas vivas de §5, escasas y repartidas: ninguna
  zona las tiene todas.
- **Energía**: del lugar (río, sol, viento, tormenta, criatura de rayo),
  con un tope por fuente.
- **Puesto**: obra chica junto a una veta que saca, funde y guarda.
- **Transporte**: cinta o tubería (corto), riel con vagones (mucha carga
  por tierra), barco (mucha, lento), voladora con ruta (poca, cruza
  montañas). Entre bases, lo mismo.
- **Base en un titán domado** (`colosales.md`: 3 u/s, va adonde se le
  pide y se queda quieto al llegar): le marcas paradas junto a una torre
  de carga; o las voladoras lo alcanzan donde esté.
- Lejos se calcula por tasas (§4.4); cerca se ve la carga viajar.
- Si algo falla no se pierde nada: se frena y se ve dónde.
- Orden propuesto: una veta, un puesto y una voladora; después el titán.

### 6.3 Que el mundo reaccione (BORRADOR, 2026-12-28)

El dueño pregunta por «teletransportes que transporten objetos […] o
entidades», «barcos, balsas» y «la magia […] puede generar viento»: qué
creatividad puede tener un jugador. Propuesta: pocas reglas que valen para
todo, en vez de una función por idea.

- **Reglas**: el viento empuja lo liviano y las velas; el fuego quema y
  hace subir el aire; el agua moja, apaga y arrastra; el rayo da energía;
  el hielo congela el agua un rato. Da igual quién lo cause: clima,
  hechizo, criatura o máquina.
- **Balsa**: se arma con las piezas de construir sobre el agua; flota si
  la madera aguanta el peso. La mueven la vela o el remo. **Aprobada**:
  `balsa_y_viento.md`.
- Ya existe el **viaje rápido** (Y, `construccion.md` §A.7): entre fogatas
  y santuarios despiertos, gasta cristales de viaje y lleva solo al
  viajero. Lo que sigue es para llevar cosas y criaturas.
- **Telares de paso** (teletransporte): un par de marcos construidos y
  unidos. Pasan personas, criaturas y cosas. Gastan energía según peso y
  distancia, y hay que ir a pie a poner el segundo: acortan un camino que
  ya hiciste, no lo reemplazan.
- Las reglas se calculan solo cerca de los jugadores; lejos, por tasas.
- Orden: viento y vela con la balsa (en marcha); los marcos, sin decidir.

## 7. Fases

| Fase | Contenido | Depende de |
|---|---|---|
| **A** | Tiers 0–3: picos, hachas, azadas y regaderas por tier; qué pica cada pico; combustible agnóstico y carbón vegetal; hambre suave con su barra | — |
| **B** | Trabajadores con puesto, logística agnóstica con filtros, cofre de acarreo y simulación por tasas. Reemplaza `StableHelp`. **B1 hecha** (§4.5): puestos con cofres a ≤ 8 u, leñera, hacha de la gente y llama de fuego | A |
| **C** | Vetas vivas, ámbar de albor (tier 4) y hebra estelar (tier 5) en cavernas hondas | A, `cuevas-v3` |
| **D** | Urdimbre: fuentes, tubos, fuelle, aspersor, puerta, farol, palanca y placa | B |
| **E** | Cinta de urdimbre, ascensor, imán y sensores | D |

Cada fase deja:

- pruebas de dominio;
- `analyze` limpio;
- 60 FPS medidos en release;
- fotos;
- estado serializable para la sala.

## 8. Decisiones (aprobadas el 2026-12-14)

1. **Nombres de los tiers 4 y 5.** Recomiendo «ámbar de albor» y
   «hebra estelar», que salen del lore del telar.
2. **¿El hambre baja durmiendo?** Recomiendo que no.
3. **¿Los aldeanos gastan la herramienta?** Recomiendo que sí, despacio:
   da razón para seguir fabricando.
4. **¿La cinta de urdimbre existe o toda la logística es con
   criaturas?** Recomiendo que exista, pero tarde (fase E) y cara.
