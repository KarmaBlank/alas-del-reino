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
| `maxElevation` | 28 | Altura máxima sobre (y profundidad bajo) el mar. |
| `patchResolution` | 32 | Celdas por arista de cada parche de terreno. |
| `maxLevel` | 8 | Subdivisiones del árbol: parche fino ~15 u, celda ~0,5 u. |
| `scale` | `radius / 500` | Ver §3. |

Con radio 2500, volando bajo el horizonte se ve casi recto; la curvatura
se nota al subir.

## 3. Terreno (`TerrainSampler`)

Función pura: dirección unitaria → elevación normalizada en [-1, 1]
(0 = nivel del mar), humedad y color.

Capas (todas con ruido de `flutter_scene/noise.dart`):

1. **Continentes** (fbm, frecuencia 1,1·√scale) deformados con *domain
   warp* (costas con bahías). Sesgo leve a tierra.
2. **Colinas** (fbm, 4,5·scale) ±0,16.
3. **Montañas** (ridged, 2,2·scale), solo en el corazón de los continentes.
4. Tierras bajas aplanadas (potencia 1,35).
5. **Lomas** a escala del viajero (fbm, 26·scale), apagadas en la costa.
6. **Lagos interiores** (3,5·scale): hunden llanuras bajo el mar.

Regla de escala: los rasgos **locales** (colinas, montañas, lomas, lagos)
se multiplican por `scale` para medir lo mismo en el mundo sin importar
el radio; los **continentes** por `√scale` (crecen algo y hay más).

`_broadElevation` es la forma grande (capas 1–4), sin lomas ni lagos. Se
usa para saber si un agua es mar abierto o lago (ver `water.md` §4).

Biomas por elevación y humedad: mar hondo, mar bajo, playa (hasta 0,005),
prado seco / prado / prado húmedo, bosque (bajo y húmedo), colinas, roca
(> 0,62), nieve (> 0,86). Los colores se mezclan sin bandas.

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
