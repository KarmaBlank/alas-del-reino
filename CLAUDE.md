# Worldloom en Godot — contexto para Claude Code

Lee primero, en este orden: este archivo, [docs/ESTADO.md](docs/ESTADO.md)
(dónde quedamos y qué sigue) y el spec de lo que vayas a tocar
([docs/specs/README.md](docs/specs/README.md)).

**Worldloom** («Telar de Mundos», antes «Alas del Reino») es un juego
cooperativo chill de exploración sobre un planeta procedural de fantasía:
criaturas que se doman, se montan y pelean contigo; talar, picar, construir,
pescar, cocinar, granja, aldeas, mazmorras, titanes, energía y máquinas.
Un generador de mundos de fantasía donde el jugador hace lo que quiera.
Todo original: nada copiado de otros juegos. Visión:
`docs/specs/loop_criaturas.md`.

Este proyecto es la migración del juego de Flutter a **Godot 4.8 con C#
(.NET 10)**. Plan y decisiones: `docs/specs/migracion_godot.md`. La regla de
la migración: **exactamente el mismo juego** en mecánica, jugabilidad y
aspecto. No se agrega, quita ni rediseña nada hasta terminarla.

## Cómo se trabaja: SDD (Spec Driven Development)

- **Cada sistema tiene su spec en `docs/specs/*.md` ANTES que el código.**
  El spec dice qué debe pasar (comportamiento, números, presupuesto); el
  código lo cumple.
- Si algo no está claro, **el spec manda**. Si está incompleto o la
  implementación descubre algo, **se actualiza en el mismo cambio**.
- Un spec nuevo empieza como **Borrador** y pasa a **Aprobado** cuando el
  dueño lo acepta. No se implementa un borrador sin preguntar.
- Los specs se copiaron del juego de Flutter el 2026-12-30. **Desde entonces
  los de aquí son los que valen para Godot.** Cómo leerlos: §«Specs viejos».
- `docs/ESTADO.md` se actualiza al terminar cada etapa.

## Arquitectura (la misma del juego de Flutter)

**Feature-first + Clean Architecture.**
`src/Features/<Feature>/{Domain,Data,Presentation}`.

- `Domain/`: C# puro, sin Godot. Toda regla del juego vive aquí y se prueba.
- `Data/`: construir datos (mallas como arreglos, guardado, adaptadores).
  Sin Godot, para correr en otros hilos y probarse.
- `Presentation/`: arma la escena y la interfaz.

| Carpeta | Qué hay |
|---|---|
| `src/Features`, `src/Core`, `src/App` | Lo escrito a mano en C# |
| `src/Gen/` | Lo traducido del Dart, con la misma estructura. **No se edita mientras dure la migración**: se vuelve a generar. Al terminar pasa a `src/` y ya es código normal |
| `src/Dart/` | Lo que C# no hace igual que Dart: azar, redondeos, mapas con orden |
| `src/Motor/` | Escena propia (nodos, mallas, materiales, cámara), sin Godot |
| `src/Interfaz/` | Interfaz propia (cajas, texto, gestos), sin Godot |
| `src/Godot/` | **Lo único que toca Godot**: ventana, teclas y dibujo de lo de arriba |
| `assets/materials/` | Shaders |
| `pruebas/` | Las pruebas, traducidas y a mano |
| `tools/` | El traductor (`dart2cs`), sus listas y los guiones |

- **La física es nuestra**, a paso fijo de 120 Hz con interpolación; no la de
  Godot. No conoce el mundo: pregunta por `IFlightWorld`/`FlightWorld`.
- **Determinismo por semilla**: la misma semilla da el mismo planeta en
  cualquier máquina, y el mismo que en Flutter. En coop solo se comparte la
  semilla y los cambios de los jugadores.
- Todo estado del mundo se puede guardar y mandar.
- **Primero la placa.** Lo que se dibuja vive en la placa y ella hace el
  trabajo; la CPU decide y avisa qué cambió (`docs/specs/rendimiento.md` §7.1).
- **Escala**: planeta de radio 12 500; el viajero mide ~0,2.

## Reglas del dueño

- **60 FPS firmes** medidos en release, en calidad media-alta en una GTX 1060
  con 8 GB de RAM; bien también a 30. Al optimizar, **se tiene que seguir
  viendo igual**.
- **Primera y tercera persona son lo mismo** (golpes, cajas, animaciones);
  solo cambia la posición de la cámara.
- **Nada atado al frame rate.** Todo cambio de detalle o aparición va con
  fundido. Toda animación es procedural.
- **Lo visual sale de matemática**, por etapas, con foto de cada una al lado
  de la referencia y costo medido. Sin arte de terceros, sin arte generado
  por IA y sin formas dibujadas a ojo; íconos e interfaz también. Referencia:
  Ghibli, Breath of the Wild, Europa; terreno facetado.
- **Cada actividad es física e inmersiva**, no un menú.
- **El juego no marca adónde ir**: tiene que llamar la atención a la vista.
- **Un solo tipo de agua** en todo el juego.
- **Construcción por piezas** (Valheim, Enshrouded), nunca cubos, en
  cualquier lado.
- Nada supone que el jugador tenga un ave. Peces y ganado no se doman.
- Fuera de alcance: carreras, liga de 8 maestros, minería compleja. Ante la
  duda, se recorta.
- Música: piano sutil, ambiental. Sin música de pelea.
- Al dueño solo se le entrega lo que ya se verificó abriéndolo.

## Al trabajar en esta PC

- Máximo **2 agentes** a la vez y **un solo juego abierto**.
- El juego de prueba se abre en el **monitor 2** y en silencio. El de Flutter
  no se abre salvo que el dueño lo pida.
- El código está en la rama `godot` del repo público `KarmaBlank/alas-del-reino`
  (permiso del dueño, 2026-12-30); `main` sigue siendo el de Flutter. Al ser
  público: nada personal, ni rutas de esta PC (van en `tools/local.sh`, que no
  se sube), ni imágenes de terceros.
- `docs/art/vegetacion` del repo de Flutter tiene imágenes de terceros: no se
  copia aquí.

## Comandos (Git Bash, desde la raíz)

- `. tools/env.sh`: pone el .NET 10 de `../dotnet-10` y `$GD`, el Godot de
  `../godot-4.8`.
- `bash tools/ciclo.sh`: traduce de nuevo desde `../wl-obra` y compila (~2 min).
- `dotnet build -c Release`: solo compila (~30 s).
- `bash tools/build_pruebas.sh` y después, desde `../wl-obra` (leen archivos
  de ahí): `../worldloom-godot/pruebas/bin/Release/net10.0/Pruebas.exe <filtro> -j N`.
- `python tools/docs_a_cs.py <spec.md>`: pasa a C# los nombres de archivos de
  un spec traído del repo de Flutter.

## Specs viejos: cómo leerlos

Los nombres de archivos ya están en C#. Lo demás se lee así:

| Dice | En Godot es |
|---|---|
| `mineAt`, `maxSegments` | `MineAt`, `MaxSegments` (mayúscula inicial) |
| `src/Features/...` | Ahí o, si es traducido, en `src/Gen/Features/...` |
| `flutter_scene`, `flutter_gpu` | `src/Motor` + `src/Godot` |
| widgets, Flutter | `src/Interfaz` |
| isolate | hilo |
| `.fmat` | `.gdshader` |
| `flutter test` | `Pruebas.exe` |
| `flutter analyze` | compilar sin errores |
| `flutter build windows --release` | exportar desde Godot en release |

Las medidas de FPS y ms de los specs son del juego de Flutter hasta que se
vuelvan a medir aquí. Un archivo que siga con `.dart` ya no existía en
Flutter o es una herramienta que no se tradujo.

## Idioma

Todo en español: nombres del código en inglés, comentarios en español;
specs, commits y respuestas al dueño en español.
