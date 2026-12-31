# Códice v2: algo chico que perseguir

Estado: **Aprobado** (encargo del dueño vía el orquestador, 2026-12-14).
Amplía `criaturas.md` §8 (Códice) y `loop_criaturas.md` §7.0 (hitos).
Referencia de mecánica: las tareas de investigación de los juegos de
criaturas (nada de su contenido).

## 0. Problema (v0.5.3)

- La guía (`guia.md`) termina en «¡Listo!» y después nada jala al
  jugador.
- Los hitos del Códice (10/25/50/100/151 vinculadas) solo muestran un
  aviso; no dan nada.
- La semilla del planeta nunca se siente propia.

Es un juego chill: nada es obligatorio, no hay misiones ni historia.
Todo lo de aquí es una sugerencia que se puede ignorar.

## 1. Tareas por especie

Cada especie del Códice (no los legendarios, que tienen su condición,
`loop_criaturas.md` §7.5) tiene de **3 a 5 tareas cortas**, siempre las
mismas para esa especie (salen de `SpeciesDef`, no del azar ni de la
semilla). Orden fijo, se cortan en 5:

| # | Tarea | Cuándo hay | Se cumple |
|---|---|---|---|
| 1 | **Verla en su hábitat** («en el bosque») o **de noche / al atardecer** si es de noche o de atardecer | siempre | marcada como vista (§8.1 de `criaturas.md`) estando ella en uno de sus `habitats`; si es nocturna, de noche (`nightness ≥ 0,5`); si es de atardecer, con la luz baja (`0,2–0,8`) |
| 2 | **Darle su comida favorita** («bayas») | siempre | ofrecerle su `favorite` (salvaje o tuya) y que la acepte |
| 3 | **Vincularla** | siempre | domarla o criarla (lo de siempre) |
| 4 | **Montarla** | si es montable (`rideable`) | subirse a una de esa especie |
| 5 | **Ver un huevo o una cría** | si pone huevos (`EggNests.hatchable`) o tiene etapa de cría | ver un nido con su huevo a < 20 u, o tener o ver una cría |
| 6 | **Ganar una pelea con ella a tu lado** | siempre | victoria con una de esa especie como compañera |

- Con 6 posibles (montable y con huevo) se queda afuera la de pelear.
- Cada tarea cumplida es **1 punto de investigación**.
- Las tareas se pueden cumplir en cualquier orden y sin haberla visto
  antes (vincularla también la marca vista, como hoy).
- Hay ~143 especies × ~4,3 tareas ≈ 600 puntos en total.

### 1.1 Niveles de la página

Lo que muestra cada página del Códice, de menos a más:

- **Vista** y **conocida**: como hoy (`criaturas.md` §8.1).
- **Estudiada**: todas sus tareas hechas (una estrella en la celda).
- **Vinculada**: como hoy (tarea 3).

«Estudiada» se deriva de las tareas; no cambia `CodexLevel` (el JSON
viejo sigue valiendo).

### 1.2 Aviso

**Sin aviso desde el 2026-12-30** (`ui.md` §12.1): ver o conocer una especie se
anota en silencio; solo se avisa lo que se gana.

Al cumplir una tarea: «Códice · Zorrillo: le diste su favorita (+1)».
Si con eso queda estudiada: «Zorrillo estudiada ★».

## 2. Hitos con premio

Se cuentan **puntos de investigación** (§1), no especies, para que los
premios lleguen seguido al principio. Los hitos de especies vinculadas
de `criaturas.md` §8.1 se quedan como aviso.

| Puntos | Premio |
|---|---|
| 5 | **Un pico de cobre** ya hecho: pica hierro antes de fundir (`progresion_y_automatizacion.md` §2.2) |
| 20 | **Recetas de los 3 amuletos** de montura (brío, aliento, planeo), sin tener que encontrar cristal |
| 45 | **Pelaje raro**: tus criaturas pueden lucir el color raro de su especie (se cambia en «Tus criaturas» con la tecla T; vuelve con T) |
| 80 | **Azada y regadera de hierro** ya hechas (3×3 y 5×5) |
| 130 | **Pista de los legendarios**: el Diario (§4) muestra dónde vive cada uno y las Pistas (§3) apuntan al más cercano |

- Todos se pueden conseguir: 130 de ~600 puntos.
- **Ninguno supone que tienes ave** (dueño, 2026-12-14): puedes no
  tenerla nunca y volar con otra criatura. Los de 5 y 80 eran plumas para
  el ave; desde tiers-a son herramientas de tier. Quien ya los cobró se
  queda con sus plumas.
- Un hito se cobra una sola vez y queda anotado (aunque se pierda algo
  después). Si al cargar faltan hitos cobrados (partida de antes), se
  cobran a los 4 s de cargar (cuando el ave y la mochila ya cargaron).
- Partida de antes: las especies ya vinculadas cuentan la tarea
  «vincularla» al cargar.
- El pelaje raro no cambia la variante de verdad (el Códice y el coop
  siguen viendo la real); la que ya es rara no cambia.
- Fuera (sin sistema donde engancharlos todavía): piezas de casa (el
  catálogo no tiene piezas bloqueadas) y tintes por color. Quedan para
  cuando existan.

En el libro (página Códice): arriba los puntos, las estudiadas y el
próximo hito con su premio; en cada ficha vista, sus tareas con ✓ / ○ y
«★ Estudiada».

## 3. Pistas cercanas

> **Quitadas el 2026-12-31** (dueño: sin tarjetas a la derecha). Lo que falta de
> cada especie se ve en el Códice (J). Lo que sigue queda como historia.

Cuando terminan los tres pasos del inicio (`guia.md` §2; o si ya lo
estaban) y no hay un aviso de primera vez a la vista, la tarjeta de arriba
a la derecha pasa a ser **«Pistas»**: hasta **3 objetivos suaves** cerca
del jugador. Nada obligatorio, no se cumplen ni se tachan: se renuevan.

- **No señalan lugares** (dueño, 2026-12-28): ni pueblos sin visitar, ni
  rumbo ni distancia de una especie, ni rombo en el minimapa. La excepción
  es el legendario, que es el premio del hito de 130 puntos.
- **Especie sin ver**: «Te falta ver una especie que vive en el pantano».
  Se buscan puntos alrededor (8 rumbos × 3 distancias,
  400–1500 u) con un hábitat y un continente donde
  `SpawnTable.candidates` tenga alguna especie que no viste; la más
  cercana.
- **Tarea pendiente**: de una especie ya vista o tuya, la tarea más
  fácil que falte («Dale pescado a la Nutria»; «Mira al Búho de
  noche»).
- Con el hito de 130 puntos, una de las 3 es el legendario más cercano.
- Se recalculan cada 5 s fuera del cuadro (un `Timer` de 1 s, como la
  guía), o enseguida al cumplir una tarea, y solo cambia el
  `ValueNotifier` si cambia el texto. **Nada se rearma por cuadro.**
- Legendarios: los no vencidos, en todo el planeta.
- Tareas: de las tuyas (grupo) primero, en este orden: favorita,
  montarla, pelear, verla; si no, de las vistas sin estudiar, la que
  viste por primera vez más cerca: verla, favorita, vincularla.
- Rumbos (solo del legendario): 8 (norte = +Y del planeta, como el mapa);
  distancias redondeadas a la centena.
- **F2** las oculta, igual que la guía (el mismo «oculta» guardado).

## 4. Diario del planeta

Tercera página del libro de la J (Q/E: «Tus criaturas», «Códice»,
«Diario»):

- **Nombre del planeta**: de la semilla (dos sílabas inventadas, siempre
  el mismo para la misma semilla) y la semilla.
- **Especies de este planeta**: vistas / posibles. «Posibles» son las que
  `SpawnTable.candidates` puede dar con los hábitats y continentes de
  esta semilla, sus etapas (cría y adulta) y las aves de esos hábitats.
  Los hábitats se muestrean con 1024 puntos (espiral de Fibonacci), 24
  por segundo fuera del cuadro (~43 s); mientras, dice «calculando…».
- **Explorado**: % del mapa pintado (`MapController.explored` sobre
  6 × 512² celdas; con dos decimales mientras es poco).
- **Santuarios** despertados, **aldeas** visitadas / total, y los
  **legendarios** vistos / vencidos (con su morada solo tras el hito de
  130).
- **Investigación**: puntos, especies estudiadas, próximo hito y su
  premio.

## 5. Estado, guardado y coop

- Por especie: `t` (las tareas hechas, un entero con un bit por tarea
  de §1) en la entrada del Códice. En el Códice: `h` (los hitos
  cobrados). En la compañera: `p` (lleva el pelaje raro). Todo opcional
  en el JSON: lo de antes carga igual.
- El Códice sigue siendo **de cada jugador** (`criaturas.md` §9). En
  coop cada uno cumple sus tareas con lo que hace y ve él (el invitado ve
  las salvajes del anfitrión y las marca con su cámara, como hoy).
- Determinista: las tareas salen de la especie; las pistas, de la
  semilla, la posición y lo hecho.

## 5b. Mensaje de inicio

En una partida nueva (guía en el paso 1, sin ocultar), la tarjeta de la
guía dice primero «Este mundo es tuyo. Explora libremente.» con las
teclas básicas (`loop_criaturas.md` §3), 12 s o hasta caminar 2 u; luego
sigue la guía.

## 6. Rendimiento

- Tareas: unas comparaciones en eventos que ya existen (ver, dar de
  comer, domar, montar, ganar); ver de noche o en el hábitat va en el
  mismo paso de `_codexTick` (1 vez por criatura visible).
- Pistas: ≤ 1 ms cada 5 s, fuera del cuadro.
- Diario: se arma solo con el libro abierto en esa página (una foto al
  abrirla; no se refresca mientras está abierta).
- El muestreo del Diario: 24 puntos por segundo (~1 ms) hasta terminar.
- Se mide con `--medir` y el lock: sin cambio de p95 ni de cuadros
  salteados.

Medido (2026-12-14, release, `--medir` con la guía terminada para que
las pistas estén encendidas; 3 corridas alternadas, mediana):

| | p95 | p99 | máx. | low1 | salteados | presentados/s |
|---|---|---|---|---|---|---|
| main (fec9749) | 21,8 | 27,0 | 65,7 | 28,6 | 0 % | 59,1 |
| codice-v2 | 19,0 | 23,0 | 35,9 | 39,3 | 0 % | 60,1 |

Las corridas de main salieron ruidosas (dos de tres con la PC más
cargada); lo que importa es que con las pistas y el muestreo del Diario
no empeora nada.

## 7. Pruebas

- Tareas: 3–5 por especie, en el orden de §1, sin legendarios; las
  mismas siempre; cumplir, contar puntos, «estudiada».
- Hitos: se cobran una vez, en orden, al cruzar el umbral y al cargar.
- JSON: ida y vuelta con `t`, `h` y `p`; el JSON viejo carga.
- Pistas: con un mundo de prueba, 3 pistas; la especie sin ver apunta al
  hábitat correcto; la tarea más fácil; sin repetir.
- Diario: nombre del planeta estable por semilla; especies posibles ⊂
  Códice.
