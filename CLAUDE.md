# Alas del Reino — contexto para Claude Code

Juego cooperativo chill de supervivencia y vuelo sobre un planeta
procedural de fantasía (prados verdes, lagos, islas, montañas). Sensación
inspirada en volar en *Sky: Children of the Light*, pero **original**: nada
de copiar personajes, arte ni niveles de otros juegos. Sin combate.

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
- **Rendimiento: 60 FPS firmes, medidos en `flutter build windows
  --release`** (debug en Windows va a ~40 y engaña). El contador de FPS
  está arriba a la derecha del HUD. Cada spec visual declara su
  presupuesto en milisegundos por cuadro; si un cambio baja de 60, se
  optimiza antes de seguir.
- **Estilo visual**: terreno **facetado** (triángulos visibles, estilo
  Astroneer), agua limpia y casi incolora con reflejos (estilo Nintendo),
  cielo y luz suaves. Ver specs.
- **Escala**: planeta de radio 2500; el viajero mide ~0,2. Todo lo que
  mida "en el mundo" (lomas, cuevas, olas) se expresa en unidades del
  mundo, no del planeta.

## Orden de trabajo acordado

1. Mundo bonito + vuelo (hecho en lo básico).
2. **Terreno de voxels facetado** (en curso) → cámara con mouse → nubes
   volumétricas → iluminación dinámica → hierba interactiva.
3. Después: supervivencia, construir casitas, pescar, multijugador.

El dueño pidió **terminar lo visual y las físicas antes de meter más
mecánicas**.

## Comandos

- Tests: `flutter test` · Análisis: `flutter analyze` (debe quedar limpio).
- Probar rendimiento: `flutter build windows --release` y abrir
  `build\windows\x64\runner\Release\alas_del_reino.exe`.
- Materiales `.fmat` en `assets/materials/` se compilan en el build hook
  (`hook/build.dart`). Notas del motor en el README.

## Idioma

Todo en español: código (nombres en inglés, comentarios en español),
specs, commits y respuestas al dueño.
