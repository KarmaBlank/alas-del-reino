# Mundos: varias partidas, cada una con su semilla

Estado: **Aprobado** (2026-12-15). Lo pidió el dueño por medio del
orquestador: «un mundo que empiece desde cero» sin perder el suyo.
Depende de `coop.md` §7 (pantalla de inicio), `fauna_por_planeta.md` §6
(Códice por semilla) y `colosales.md` (titanes por semilla).

## 1. Qué resuelve

Hasta ahora el juego siempre cargaba la semilla 42 con un único guardado
en `%APPDATA%\alas_del_reino\`. Para empezar de cero había que borrar la
partida. Ahora hay **mundos**: cada uno tiene su nombre, su semilla y su
propia carpeta.

## 2. Qué es un mundo

- Cada mundo tiene un **nombre**, una **semilla**, una **carpeta**, la fecha
  de creación y la de la última partida. El código está en
  `worlds/domain/WorldList.cs`.
- Todo lo de la partida va en la carpeta del mundo:
  - inventario y recetas (`jugador.json`);
  - equipo y vida (`combate.json`);
  - Códice y criaturas (`criaturas.json`);
  - progreso, aldeas, guía y carreras;
  - las carpetas `mundos\<semilla>\` (cambios, terreno, bases, granja,
    agua, fauna, titanes, mapa, estaciones).
- El identificador del mundo para el coop va en `identidad.json`
  (`coop.md` §9.2).
- Lo de la máquina queda en la raíz y es igual para todos los mundos:
  - `ajustes.json`;
  - `coop*.json`;
  - `notas.json`;
  - la lista `mundos.json`.

## 3. Guardado y migración

- Hay una sola ruta para todo, `SavePaths` (`core/save/SavePaths.cs`):
  - `SavePaths.world` es la carpeta del mundo de ahora;
  - `SavePaths.root` es la raíz.
- Antes, cada guardado armaba `%APPDATA%\alas_del_reino` por su cuenta.
- **«Mi primer mundo»** es la partida de antes de los mundos:
  - usa la raíz **tal cual**, con semilla 42;
  - su `criaturas.json` ya tiene la entrada vieja sin `modo`, así que sigue
    con el **Códice clásico** (`fauna_por_planeta.md` §6).
- Los mundos nuevos guardan en `partidas\<id>\`, con la misma forma por
  dentro.
- Lo que uno tiene en el mundo de un amigo va en `visitas\<identificador>\`,
  también con la misma forma (`coop.md` §9.2). No sale en la lista de mundos.
- **La migración no mueve, copia ni borra nada.** Si no existe
  `mundos.json`, lo crea con «Mi primer mundo» apuntando a la raíz.
  - Correrla otra vez no cambia nada: es idempotente.
  - Si la lista está ilegible, no se pisa y se juega en la raíz.
  - Si alguien borra a mano la entrada de la raíz, vuelve a aparecer.
- Prueba sobre una **copia** de la partida real, nunca sobre la real:
  - test `MigrationCopyTest.cs`, con `ALAS_MIGRACION_COPIA=1` y
    `APPDATA` apuntando a la copia;
  - comprueba que todos los archivos quedan byte a byte iguales y que la
    semilla 42 sigue con el Códice clásico.

## 4. Arranque y cambio de mundo

- `main` elige el mundo **antes de leer cualquier guardado**: el de
  `--mundo <id>` o, si no, el último jugado.
- El planeta se carga con la semilla de ese mundo; antes era
  `PlanetConfig(seed: 42)`.
- **Cambiar de mundo pasa dentro del proceso** (§8; antes relanzaba el
  juego con `--mundo <id>` y el dueño lo sentía pesado). `--mundo <id>`
  sigue sirviendo para arrancar directo en un mundo.
- **Un mundo nuevo** no tiene entrada en `criaturas.json`:
  - arranca con el Códice generado por la semilla (modo `planeta`) y con sus
    titanes;
  - las cuevas, el clima y todo lo demás salen de la semilla;
  - empieza la guía de nuevo.
- `--prueba` sigue igual: corre en su sandbox, donde se crea su propio
  «Mi primer mundo».

## 5. Pantalla «Mundos» (inicio)

**Desde el 2026-12-30** la lista de mundos se abre desde el menú principal
(`menu_principal.md`), no al arrancar.

- El inicio (`coop.md` §7) tiene:
  - **«Continuar · <nombre>»**, que sigue en el mundo de ahora (antes decía
    «Jugar solo»);
  - **«Mundos»**;
  - crear sala y unirse, como antes.
- La lista de mundos (`worlds/presentation/WorldsPanel.cs`):
  - muestra cada mundo con su nombre, «Semilla N» y la fecha y hora de la
    última partida, con el último jugado primero;
  - el mundo abierto dice «Abierto»; los demás tienen el botón «Jugar».
- **«Nuevo mundo»** pide:
  - el **nombre** (por defecto «Mundo N»);
  - la **semilla**, que viene al azar y se puede editar o cambiar con el
    dado.

  «Crear y jugar» lo crea y lo abre sin cerrar el juego (§8).

## 6. Coop

- El anfitrión manda la semilla y el identificador de **su** mundo.
- El invitado carga esa semilla con **su guardado de ese mundo**, no con el del
  mundo que tenía abierto (`coop.md` §9.2). `Worlds.Visiting` dice que se está
  de visita; `Worlds.Current` sigue siendo el mundo propio, al que se vuelve.

## 7. Fuera por ahora

- Borrar o renombrar mundos desde el juego. `Worlds.rename` existe, pero no
  tiene botón.
- Elegir Códice clásico en un mundo nuevo. Se puede con `--codice clasico`.

## 8. Cambiar de mundo sin cerrar el juego

Estado: **Aprobado** (2026-12-18, pedido del dueño por medio del
orquestador): relanzar el exe para abrir otro mundo se siente pesado.

### 8.1 Qué ve el jugador

- En «Mundos», «Jugar» (o «Crear y jugar») tapa todo **enseguida** con la
  pantalla de carga: la misma de cuando arranca el juego (cielo de noche,
  «Worldloom», el telar y la etapa), a todo el ancho (§8.4).
- La etapa dice «Guardando <mundo viejo>…», «Cerrando <mundo viejo>…»,
  «Despertando <mundo nuevo>…» y después las de la carga del planeta.
- Cuando el planeta nuevo carga y pasan los cuadros tranquilos (los mismos
  10 cuadros de menos de 40 ms de `rendimiento.md` §7.0.1), la carga se
  funde en 0,35 s, como la del runner.
- La ventana, el modo de pantalla, el audio y los ajustes de la máquina no
  cambian: es el mismo proceso.

### 8.2 Los pasos (`Worlds.open`)

1. **Tapar**: `NativeLoading.again` muestra la carga de Flutter y se
   esperan 2 cuadros para que ya se vea.
2. **Desmontar**: `Worlds.page` pasa a null y la página del juego
   (`WorldPage`) se suelta entera. Su `dispose` suelta cada sistema y
   **cada sistema guarda al soltarse** (inventario y obras, granja,
   criaturas, combate, aldeas, mapa, estaciones, agua, pico, titanes…) y
   desengancha lo que había puesto en el juego y en estáticos. El
   `WorldGame` también se suelta (§8.5).
3. **Esperar los guardados** que siguen escribiendo (`SaveFence`, §8.3).
4. **Soltar lo del mundo viejo que vive fuera de la página**: cada sistema
   que lo tiene anota su limpieza en `Worlds.resets` (§8.5).
5. **Cambiar de carpeta**: `SavePaths.useWorld(<carpeta nueva>)`; la lista
   anota la partida y se guarda.
6. **Montar otra vez**: `Worlds.page` toma un número nuevo, que es la
   clave de `WorldPage`: es una página nueva, con un `WorldGame` nuevo y
   todos los sistemas nuevos, que leen sus guardados de la carpeta nueva y
   cargan el planeta con la semilla nueva, igual que al arrancar.

Así no hay que enseñarle a cada sistema a recargarse: se reusa el camino
del arranque, que ya está probado. Un mundo abierto por segunda vez en el
mismo proceso no reusa nada del primero.

### 8.3 Guardados que escriben tarde

- Casi todos los guardados son sincrónicos y arman la ruta en el momento.
- El **mapa** espera a su hilo (`MapWorker.save`) y recién después escribe:
  si en medio se cambia la carpeta, el mapa viejo caería en el mundo nuevo.
- `SaveFence` (`core/save/SaveFence.cs`) anota esos guardados y el
  cambio de mundo espera a que terminen (hasta 10 s) **antes** del paso 5.
  Todo guardado nuevo que escriba después de un `await` se anota ahí.

### 8.4 La carga a todo el ancho

- El telar de la carga (los 7 hilos y la lanzadera) va **de borde a borde**
  de la ventana; antes ocupaba del 12 % al 88 % del ancho.
  - Largo de onda igual que antes: 2,1 ondas en el ancho entero (antes 1,6
    en el 76 %).
  - En los bordes los hilos **siguen ondulando**: la amplitud baja hasta
    el 35 % de la del medio, no a cero.
  - La lanzadera llega hasta el 3 % de cada borde.
- La fórmula vive en `src/App/LoomAnimation.cs` (Dart puro, con test) y
  el runner la repite en `loading_window.cpp` (`Paint`).
- La **carga del runner** sigue siendo la del arranque (su propio hilo,
  `rendimiento.md` §7.0.1).
- La **carga del cambio de mundo la dibuja Flutter** (`app/loading_screen.
  dart`), con los mismos colores, letras, medidas y fundido que la del
  runner. Va encima de la página del juego y no deja pasar clics ni teclas.
  - Por qué no la del runner: la ventana de carga nativa es otra ventana
    con su marco, y el juego puede estar en pantalla completa o
    maximizado; al terminar, el runner pone el juego donde estaba la de
    carga. Además, la segunda carga ya tiene los shaders compilados, así
    que el hilo de Flutter no se traba segundos seguidos como en frío.
  - Se mide (§8.6): si la animación de Flutter traba más de lo aceptable,
    se pasa a la nativa.

### 8.5 Lo que no puede quedar vivo del mundo viejo

Al soltarse la página, todo lo que cuelga de ella (escena, mallas,
sistemas) queda sin referencias y lo junta el recolector. Lo que **no**
cuelga de ella hay que soltarlo a mano:

- **Estáticos con datos del mundo** (Códice y titanes por semilla, ganchos
  de un sistema a otro, cachés por semilla): se reponen en el arranque de
  la página nueva o se limpian en `Worlds.resets`.
- **Ganchos estáticos a sistemas viejos** (`X.live`, `X.current`,
  callbacks): cada `dispose` suelta el suyo si todavía es el suyo.
- **Hilos fijos** (`DigWorkers`, `ObraFuseWorker` y los de pasto, piedras,
  mapa y titanes): o los suelta su dueño en `dispose`, o se reinician en
  `Worlds.resets`. Ninguno guarda datos del mundo viejo al montar el nuevo.
- La lista exacta, sistema por sistema, va en §8.7.

### 8.6 Prueba automática (`--prueba-mundos <carpeta>`)

En el sandbox de `--prueba`: crea dos mundos (semillas fijas), y desde el
de arranque abre A, después B, después vuelve al de arranque, y repite
hasta hacer **3 cambios ida y vuelta** (6 cambios en total). En cada uno:

- foto de la carga a mitad de camino y foto del mundo ya cargado
  (`estado.txt` con el nombre de la vista, para el script de afuera);
- cuánto tardó (desde «Jugar» hasta que la carga se funde);
- FPS media y peor cuadro de 5 s en el mundo cargado;
- el peor cuadro de la animación de carga;
- la **memoria privada** del proceso (`ProcessInfo.currentRss` y la
  privada de Windows) después de cada cambio, ya tranquilo.

Escribe `prueba_mundos.txt`. Pasa si:

- cada mundo carga con su semilla y su carpeta (`SavePaths.world`);
- **cada mundo comparado consigo mismo** (cada semilla pesa distinto): la
  memoria privada de su última visita no pasa en más de **150 MB** a la de
  su primera visita después de un cambio (la del arranque no cuenta,
  todavía no llenó cachés). Se mide 10 s después de que se funde la carga;
- 60 FPS en el mundo cargado, como siempre.

**Medido (2026-12-18, 83771c6, release, ventana de 1264×721 en el
monitor 2, sandbox de `--prueba`)**, dos corridas de 6 cambios:

- Cada mundo carga con su semilla y su carpeta: 12 de 12.
- El cambio tarda de 12 a 19 s, con la carga tapando todo. Las fotos
  muestran la carga igual a la nativa, con el telar de borde a borde.
- Los hilos del proceso no crecen: 90 → 85 y 86 → 81.
- La memoria privada no queda decidida:
  - corrida 1: A +31 MB, B +49 MB y el de arranque −91 MB entre visitas;
  - corrida 2: A +175 MB, B +197 MB y el de arranque +56 MB.
  Con dos visitas por mundo no se separa una fuga de la espera del
  recolector (las mallas de la GPU se sueltan recién cuando el GC
  finaliza sus objetos, `MemLog.cs`). Falta una corrida larga (12 o
  más cambios) que muestre si sube sin techo.
- FPS al llegar: de 38 a 60 de media, 10 s después de fundirse la carga.
  En el arranque daba 59–60. Alguna visita queda en 38–48 mientras
  terminan de acomodarse el pasto y las piedras.
- El peor cuadro de la animación de carga de Flutter va de 133 a 693 ms:
  se ve trabada en algún momento. Si molesta, se pasa a la ventana de
  carga nativa (§8.4).

### 8.7 Inventario de estado global

Auditoría del 2026-12-18 (≈490 estáticos mutables revisados). El orden de
§8.2 (desmontar en un cuadro, montar en otro) evita que un `dispose` viejo
borre lo que acaba de poner la página nueva; igual, todo `dispose` que
limpia un estático compara con `identical` antes.

**Se reponen solos al cargar el planeta** (por semilla): `PlanetCodex`
(y lo que cuelga de su generación: tareas del Códice, huevos, tabla de
aparición), `TitanForms`, `BuildState.carrierGuard`, `SceneryRenderer.
current` (lo pone el renderer nuevo), `WorldAtlas` (su última copia).

**Los suelta su dueño en `dispose`** (con `identical`):
- `CampController.live`, `BuildingController.live`, `CombatController.
  live`, `GuideController.live`, `WildAmbient.live` (antes nunca se
  soltaban y retenían el mundo viejo entero); `MapController`,
  `WildController`, `ColossusController` y `CreatureController` ya lo
  hacían.
- `BuildingOverlay.stationPanel`, `Crafting.nearStation`,
  `GameSounds.tallPlantsNear`.
- `WorldGame.dispose` (nuevo): hilos del pasto v1 (`GrassWorkers`, antes
  se perdían 2 hilos con la semilla vieja en cada carga de planeta, también
  en el coop), del pasto por teselas y del agua; `SceneryRenderer.current`,
  `GameSounds.windAt`, `PlanetLeafWorld.current`, la sombra del titán en
  las nubes y en el suelo (`CloudRenderer.titanShadow`,
  `TitanGroundShadow`).

**Hilos fijos**:
- `DigWorkers` (2 hilos de todo el proceso): guardan un solo `DigBase` y
  `CaveField` por semilla y se invalidan con el primer trabajo del mundo
  nuevo. Quedan vivos a propósito (arrancarlos cuesta).
- `ObraFuseWorker` (1 hilo): solo mallas de piezas, sin semilla. Queda.
- `SceneryPlaceWorker`: uno por planeta. Arreglo: si el de otra semilla
  todavía arrancaba, devolvía ese (piedras y árboles con la semilla
  vieja); ahora arranca el suyo y suelta el viejo al llegar.
- `ColossusPlanWorker`: arreglo: un arranque en vuelo después del
  `dispose` ya no se queda con un hilo perdido.
- `MapPainterWorker`: lo suelta el mapa después de guardar (§8.3).
- Música: el suyo se cierra en su `dispose`.

**Una sola vez por proceso** (línea de comandos): `--crear-sala`,
`--unirse`, `--prueba-carrera` y `--foto-dev` no se repiten en cada
cambio de mundo.

**Quedan a propósito**:
- Ajustes de la máquina (sensibilidad, FOV, calidad, tamaño de la
  interfaz) y las herramientas de desarrollo con sus trucos (invulnerable,
  volar, todo desbloqueado): son del jugador, no del mundo.
- Cachés por semilla chicas (Códice y titanes por semilla, nombres de
  animales de granja, sitio de práctica): crecen una entrada por mundo
  abierto, pocos KB cada una.
- Cachés sin semilla (íconos, mallas de piezas, sombreadores, formas de
  plantas y piedras).

## 9. Mundos nuevos para todos (v0.27.1)

Estado: **Aprobado** (dueño, 2026-12-31: «haz que a todos se les haga un reset», «Nuevos
mundos para todos!»).

- La primera vez que alguien abre esta versión, **sus partidas se apartan** y empieza en un
  mundo nuevo, con semilla al azar y el terreno más nuevo (`WorldReset`; hoy el 3,
  `worldgen.md` §22.7).
- Van a `mundos_viejos\<fecha>\`: los mundos, las visitas a amigos y la partida de la raíz,
  tal como estaban. **No se borra nada.** Se quedan los ajustes, el nombre del coop y las notas.
- **Todo o nada**: si algo no se puede mover, lo movido vuelve y se prueba al abrir de nuevo.
- **Una sola vez**: `reinicio.json` guarda cuál fue (`WorldReset.Round`). Subir ese número
  vuelve a empezar los mundos de todos; solo si lo pide el dueño.
- **Recuperar uno**: con el juego cerrado, devolver a la raíz lo que hay en esa carpeta de
  fecha, en lugar de lo nuevo, y dejar `reinicio.json`.
