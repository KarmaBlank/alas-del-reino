# Spec: Progresión por tiers, hambre suave y automatización

**Estado:** Borrador (2026-12-14). Lo pidió el dueño; las decisiones marcadas
«(mía)» son mis recomendaciones y el dueño puede cambiarlas.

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
| Armas y arco | Daño y estamina por golpe |

Las herramientas de aldeanos usan la misma tabla (§4.3).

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

## 7. Fases

| Fase | Contenido | Depende de |
|---|---|---|
| **A** | Tiers 0–3: picos, hachas, azadas y regaderas por tier; qué pica cada pico; combustible agnóstico y carbón vegetal; hambre suave con su barra | — |
| **B** | Trabajadores con puesto, logística agnóstica con filtros, cofre de acarreo y simulación por tasas. Reemplaza `StableHelp` | A |
| **C** | Vetas vivas, ámbar de albor (tier 4) y hebra estelar (tier 5) en cavernas hondas | A, `cuevas-v3` |
| **D** | Urdimbre: fuentes, tubos, fuelle, aspersor, puerta, farol, palanca y placa | B |
| **E** | Cinta de urdimbre, ascensor, imán y sensores | D |

Cada fase deja:

- pruebas de dominio;
- `analyze` limpio;
- 60 FPS medidos en release;
- fotos;
- estado serializable para la sala.

## 8. Preguntas al dueño (con mi recomendación)

1. **Nombres de los tiers 4 y 5.** Recomiendo «ámbar de albor» y
   «hebra estelar», que salen del lore del telar.
2. **¿El hambre baja durmiendo?** Recomiendo que no.
3. **¿Los aldeanos gastan la herramienta?** Recomiendo que sí, despacio:
   da razón para seguir fabricando.
4. **¿La cinta de urdimbre existe o toda la logística es con
   criaturas?** Recomiendo que exista, pero tarde (fase E) y cara.
