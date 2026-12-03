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
| `radius` | 2500 | Nivel del mar. El viajero mide ~0,2. |
| `maxElevation` | 200 | Altura máxima sobre (y profundidad bajo) el mar. Las cordilleras llegan a ~120 y con riscos y aristas los picos a ~170 (unas 850 veces el viajero): pasan las nubes. Es un tope de seguridad: ningún pico debe tocarlo (se vería cortado plano). |
| `patchResolution` | 32 | Celdas por arista de cada parche de terreno. |
| `maxLevel` | 8 | Subdivisiones del árbol: parche fino ~15 u, celda ~0,5 u. |

Con radio 2500, volando bajo el horizonte se ve casi recto; la curvatura
se nota al subir.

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
