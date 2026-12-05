# Spec: Planeta

Estado: **Aprobado (implementado)**.

Código: `lib/features/planet/domain/{planet_config,terrain_sampler,biome,terrain_lod}.dart`,
`lib/features/planet/data/terrain_patch_builder.dart`,
`lib/features/planet/presentation/planet_renderer.dart` (`TerrainRenderer`).

## 1. Qué es

Un solo planeta procedural de fantasía: continentes verdes, playas,
lagos interiores, colinas, montañas con roca y nieve, mar. La gravedad
apunta al centro: se le puede dar la vuelta volando.

## 2. Configuración (`PlanetConfig`)

| Campo | Valor | Notas |
|---|---|---|
| `seed` | entero | Todo el planeta sale de aquí (determinista). |
| `radius` | 12 500 | Nivel del mar. El viajero mide ~0,2. (Antes 2500; el dueño lo pidió 5× más grande el 2026-12-03.) |
| `maxElevation` | 200 | Altura máxima sobre (y profundidad bajo) el mar. Las cordilleras llegan a ~120 y con riscos y aristas los picos a ~170 (unas 850 veces el viajero): pasan las nubes. Es un tope de seguridad: ningún pico debe tocarlo (se vería cortado plano). |
| `patchResolution` | 32 | Celdas por arista de cada parche de terreno. |
| `maxLevel` | 10 | Subdivisiones del árbol: parche fino ~19 u, celda ~0,6 u. |

Con radio 12 500, volando bajo el horizonte se ve recto; la curvatura
se nota al subir mucho.

## 3. Terreno (`TerrainSampler`)

Función pura: dirección unitaria → elevación normalizada en [-1, 1]
(0 = nivel del mar), humedad y color.

Generador multi-ruido: ver **`worldgen.md`** (continentalidad, erosión,
picos y valles, temperatura y humedad → curvas → altura y bioma; ríos,
islas y lagos). Todas las frecuencias están en unidades del mundo, así que
lo que mide el mundo no cambia con el radio.

`_broadElevation` es la forma grande (sin lomas, ríos ni lagos). Se usa
para saber si un agua es mar abierto o agua quieta (ver `water.md` §4).

## 4. Nivel de detalle (`TerrainLod`)

- Un árbol cuaternario por cara de un cubo inflado a esfera (`PatchKey`).
- Un parche se parte si la cámara está a menos de `2,2 × su tamaño`
  (`detail` 1 volando, 2,2 en órbita).
- **Horizonte**: un parche que queda entero detrás del horizonte (el del
  mar más lo que asoma una montaña de `maxElevation`) no se subdivide.
- Las hojas cubren la esfera entera, sin huecos ni encimados (test).
- Cada parche lleva un anillo de muestras extra (normales sin costuras) y
  una **falda** que tapa las rendijas entre niveles distintos.
- Se construyen en un isolate de a 24; lo visible se cambia de una vez
  cuando está todo listo (nunca hay huecos). Caché de 500 parches.

## 5. Criterios de aceptación

- Misma semilla → mismas alturas en cualquier máquina.
- Volando a ras del suelo, ~260–300 parches visibles y 60 FPS en release.
- Sin rendijas visibles entre parches.
- Tests: `test/features/planet/terrain_test.dart`.

## Planeta 5× más grande (2026-12-03)

Radio 12 500 y `maxLevel` 10 (parche fino ~19 u, celdas ~0,6). Como las
frecuencias del terreno están en unidades del mundo, salen más continentes
e islas del mismo tamaño, no más grandes. El casquete del mar lleva 220
anillos (antes 160) para no perder detalle cerca. Precisión: a 12 500 la
posición en float tiene ~0,001 u de paso; el terreno sigue usando la
posición relativa a la cámara. Con el viajero a ras se ven ~405 parches.

## Sin congelones al volar (2026-12-04)

El dueño: volando recto y dando la vuelta, el contador bajó a **1 FPS**.
Medido con el vuelo de prueba (`--prueba-vuelo`: tramos rectos de 25 s,
media vuelta, subida vertical hasta ~250 u y picada):
- **Causa**: el motor compilaba shaders la primera vez que algo salía en
  pantalla (en OpenGL lo hace en el hilo de dibujo). Al activarse la
  oclusión ambiental, cambiar la neblina, etc., un cuadro tardaba
  **1,2 s** (el cuadro solo pasaba 1,9 ms en la lógica del juego).
- **Arreglo**: al cargar el planeta se llama a `Scene.warmUp` con
  `includeOffscreen` y `allShadingTiers`, con la neblina normal y con la
  de bajo el agua. El primer cuadro bajó de 840 a 250 ms. La carga tarda
  algo más.
- **Caché del terreno**: el tope era 500 parches en total, pero lo
  visible ya son ~800. Cada revisión tiraba de golpe los ~400 de reserva
  (tirón de ~50 ms), y al dar la vuelta había que rehacerlos todos. Ahora
  se guardan hasta **700 de reserva** además de los visibles, y se
  sueltan de a 40 por revisión.
- Medido en release, 150 s: **59,9 FPS de media, ningún cuadro de más
  de 34 ms**.
- Mientras se confirma con el dueño: si un medio segundo baja de 30 FPS
  (o un cuadro pasa de 200 ms), se anota en `perf_log.txt` junto al
  juego qué estaba cargando (temporal).
