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
  `worlds/domain/world_list.dart`.
- Todo lo de la partida va en la carpeta del mundo:
  - inventario y recetas (`jugador.json`);
  - equipo y vida (`combate.json`);
  - Códice y criaturas (`criaturas.json`);
  - progreso, aldeas, guía y carreras;
  - las carpetas `mundos\<semilla>\` (cambios, terreno, bases, granja,
    agua, fauna, titanes, mapa, estaciones).
- Lo de la máquina queda en la raíz y es igual para todos los mundos:
  - `ajustes.json`;
  - `coop*.json`;
  - `notas.json`;
  - la lista `mundos.json`.

## 3. Guardado y migración

- Hay una sola ruta para todo, `SavePaths` (`core/save/save_paths.dart`):
  - `SavePaths.world` es la carpeta del mundo de ahora;
  - `SavePaths.root` es la raíz.
- Antes, cada guardado armaba `%APPDATA%\alas_del_reino` por su cuenta.
- **«Mi primer mundo»** es la partida de antes de los mundos:
  - usa la raíz **tal cual**, con semilla 42;
  - su `criaturas.json` ya tiene la entrada vieja sin `modo`, así que sigue
    con el **Códice clásico** (`fauna_por_planeta.md` §6).
- Los mundos nuevos guardan en `partidas\<id>\`, con la misma forma por
  dentro.
- **La migración no mueve, copia ni borra nada.** Si no existe
  `mundos.json`, lo crea con «Mi primer mundo» apuntando a la raíz.
  - Correrla otra vez no cambia nada: es idempotente.
  - Si la lista está ilegible, no se pisa y se juega en la raíz.
  - Si alguien borra a mano la entrada de la raíz, vuelve a aparecer.
- Prueba sobre una **copia** de la partida real, nunca sobre la real:
  - test `migration_copy_test.dart`, con `ALAS_MIGRACION_COPIA=1` y
    `APPDATA` apuntando a la copia;
  - comprueba que todos los archivos quedan byte a byte iguales y que la
    semilla 42 sigue con el Códice clásico.

## 4. Arranque y cambio de mundo

- `main` elige el mundo **antes de leer cualquier guardado**: el de
  `--mundo <id>` o, si no, el último jugado.
- El planeta se carga con la semilla de ese mundo; antes era
  `PlanetConfig(seed: 42)`.
- **Cambiar de mundo relanza el juego** con `--mundo <id>` y cierra este
  proceso (`Worlds.open`). Cada sistema lee su guardado al arrancar, así que
  no queda nada a medias de un mundo y del otro. Se mantienen los demás
  argumentos del proceso.
- **Un mundo nuevo** no tiene entrada en `criaturas.json`:
  - arranca con el Códice generado por la semilla (modo `planeta`) y con sus
    titanes;
  - las cuevas, el clima y todo lo demás salen de la semilla;
  - empieza la guía de nuevo.
- `--prueba` sigue igual: corre en su sandbox, donde se crea su propio
  «Mi primer mundo».

## 5. Pantalla «Mundos» (inicio)

- El inicio (`coop.md` §7) tiene:
  - **«Continuar · <nombre>»**, que sigue en el mundo de ahora (antes decía
    «Jugar solo»);
  - **«Mundos»**;
  - crear sala y unirse, como antes.
- La lista de mundos (`worlds/presentation/worlds_panel.dart`):
  - muestra cada mundo con su nombre, «Semilla N» y la fecha y hora de la
    última partida, con el último jugado primero;
  - el mundo abierto dice «Abierto»; los demás tienen el botón «Jugar».
- **«Nuevo mundo»** pide:
  - el **nombre** (por defecto «Mundo N»);
  - la **semilla**, que viene al azar y se puede editar o cambiar con el
    dado.

  «Crear y jugar» lo crea y relanza el juego en él.

## 6. Coop

- El anfitrión manda la semilla de **su** mundo, como antes.
- El invitado carga esa semilla con su propio guardado del mundo en que
  esté. Las cosas por semilla no se mezclan: van en `mundos\<semilla>\` y
  las claves `"<semilla>"`.

## 7. Fuera por ahora

- Borrar o renombrar mundos desde el juego. `Worlds.rename` existe, pero no
  tiene botón.
- Elegir Códice clásico en un mundo nuevo. Se puede con `--codice clasico`.
