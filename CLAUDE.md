# Worldloom (antes «Alas del Reino») — contexto para Claude Code

El nombre del juego es **Worldloom** («Telar de Mundos»), decidido el
2026-12-05. El repo, el paquete Dart (`alas_del_reino`), el `.exe`, el
AppId y el archivo del instalador (`AlasDelReino-Setup-*`) conservan el
nombre viejo para no romper las actualizaciones de quienes ya lo tienen.
«Albor» se reserva para el momento en que nace cada mundo.

Juego cooperativo chill de exploración y vuelo sobre un planeta
procedural de fantasía. La meta es completar el **Códice**: 151
criaturas míticas (cada familia de una cultura) que se doman, te siguen,
te llevan volando, corriendo o nadando y pelean a tu lado en **zonas de
pelea por fases** (la regla de Ecos del Tiempo; nadie muere: se
cansan). Hay aldeas, entrenadores, una liga y legendarios, sin historia
lineal. Recolectas, talas, cazas, cocinas, construyes tu base, pescas,
buceas y corres carreras. Survival sin lo pesado: el jugador no tiene
hambre, sed ni enfermedades; tiene vida (caídas altas, ataques de noche)
y reaparece en su fogata o cama sin perder nada. Solo las monturas se
cansan y tienen hambre. Vuelo inspirado en *Sky: Children of the
Light*, estructura de juegos de criaturas, pero todo **original**: nada
de copiar personajes, arte ni niveles de otros juegos. Visión completa:
`docs/specs/loop_criaturas.md`.

Motor: Flutter + `flutter_scene` (Flutter GPU; en Windows corre sobre
OpenGL ES). SDK en `C:\tools\flutter`.

## Cómo se trabaja: SDD (Spec Driven Development)

- **Cada sistema tiene su spec en `docs/specs/*.md` ANTES que el código.**
  El spec dice qué debe pasar (comportamiento, números, presupuesto de
  rendimiento); el código lo cumple.
- Si algo no está claro, **el spec manda**. Si el spec está incompleto o
  la implementación descubre algo, **actualiza el spec en el mismo
  cambio** (nunca lo dejes desactualizado).
- Un spec nuevo empieza como **Borrador** y pasa a **Aprobado** cuando el
  dueño lo acepta. No se implementa un borrador sin preguntar.
- Índice y estado de cada spec: `docs/specs/README.md`.

## Decisiones de arquitectura (ya tomadas, no las reabras sin preguntar)

- **Feature-first + Clean Architecture.**
  `lib/features/<feature>/{domain,data,presentation}`.
  - `domain/`: Dart puro (sin Flutter ni `flutter_scene`, salvo el ruido
    `flutter_scene/noise.dart`, que es Dart puro). Toda regla del juego
    vive aquí y se prueba con `flutter test`.
  - `data/`: construir datos (mallas como arreglos planos, adaptadores
    entre features). Sin motor gráfico, para poder correr en isolates y
    probarse.
  - `presentation/`: lo único que toca `flutter_scene` y widgets.
- **La física no conoce el mundo**: pregunta a través de la interfaz
  `FlightWorld` (`features/flight/domain/flight_world.dart`). El planeta
  la implementa con un adaptador (`features/world/data/`). Cambiar el
  terreno (p. ej. a voxels) no debe tocar la física más allá de esa
  interfaz.
- **Determinismo por semilla**: la misma `PlanetConfig.seed` genera el
  mismo planeta en cualquier máquina. En multijugador solo se comparte la
  semilla (y los cambios de los jugadores), nunca la malla.
- **Multijugador P2P después** (como Ecos del Tiempo: WebRTC + Firestore
  solo para señalización). No se implementa aún, pero no se toman
  decisiones que lo impidan (todo estado del mundo debe poder
  serializarse y reproducirse).
- **Primero la placa.** Lo que se dibuja vive en la placa de video y ella
  hace el trabajo; la CPU solo decide y avisa qué cambió. Reglas y topes en
  `docs/specs/rendimiento.md` §7.1.
- **Rendimiento: 60 FPS firmes, medidos en `flutter build windows
  --release`** (debug en Windows va a ~40 y engaña). El contador de FPS
  está arriba a la derecha del HUD. Cada spec visual declara su
  presupuesto en milisegundos por cuadro; si un cambio baja de 60, se
  optimiza antes de seguir.
- **Estilo visual**: terreno **facetado** (triángulos visibles, estilo
  Astroneer), agua limpia y casi incolora con reflejos (estilo Nintendo),
  cielo y luz suaves. Ver specs.
- **Escala**: planeta de radio 12 500; el viajero mide ~0,2. Todo lo que
  mida "en el mundo" (lomas, cuevas, olas) se expresa en unidades del
  mundo, no del planeta.

## Orden de trabajo acordado

Desde el 2026-12-05 manda la tabla de fases de
`docs/specs/loop_criaturas.md` §19 (antes: mundo bonito y vuelo, voxels,
nubes, luz y hierba, que quedaron hechos o encaminados). Resumen:

0. Arreglos del jugador (cámara 1ª persona, caída, esquiva, vida).
1. Ave pequeña con estamina y hambre de montura.
2. Árboles, arbustos y piedras nuevos.
3. Recursos, talar, crafteo, fogata, noche y reaparición.
4. Puntos de interés y continentes.
5–7. Núcleo: Códice y doma, combate por fases en zona, su coop.
8–13. Caza y cocina, bases, resto del Códice, aldeas y liga, carreras
   nuevas, música.

Cada fase abre su spec detallado como Borrador antes de programarse y
deja su estado serializable para el coop.

## Comandos

- Tests: `flutter test` · Análisis: `flutter analyze` (debe quedar limpio).
- Probar rendimiento: `flutter build windows --release` y abrir
  `build\windows\x64\runner\Release\alas_del_reino.exe`.
- Materiales `.fmat` en `assets/materials/` se compilan en el build hook
  (`hook/build.dart`). Notas del motor en el README.

## Idioma

Todo en español: código (nombres en inglés, comentarios en español),
specs, commits y respuestas al dueño.
