# Spec: Generador de mundo (v2, estilo "multi-ruido")

Estado: **Aprobado** (2026-12-02). Implementada la superficie (§2, §5);
el volumen 3D (§3) llega con los voxels.

Reemplaza las capas viejas de `TerrainSampler` (`planet.md` §3) y le da su
volumen a `terrain_voxels.md`. Código: `lib/features/planet/domain/terrain_sampler.dart`
(ruidos y montaje) y `lib/features/planet/domain/worldgen/` (curvas y tabla de
biomas). Mapa de revisión: `tool/planet_map_test.dart`.

## 1. Referencia

El dueño quiere mundos como los de los generadores famosos de mods de
Minecraft: *Tectonic* (cordilleras enormes, valles, ríos, islas) y
*Terralith* (biomas espectaculares). Ambos se apoyan en el generador
**multi-ruido** de Minecraft 1.18+. Aquí se toma la **idea del algoritmo**
(técnica conocida y documentada), no su código ni sus datos. Todo con
nombres, números y biomas propios, sobre una esfera y no un plano.

## 2. Idea: varios ruidos "climáticos" + curvas

En vez de sumar capas de ruido a ojo, cada punto del planeta tiene unos
pocos valores de ruido grandes y suaves, y **curvas (splines)** los
convierten en forma del terreno:

| Ruido | Qué decide |
|---|---|
| **Continentalidad** | Océano hondo → costa → tierra adentro. |
| **Erosión** | Terreno abrupto (montañas) ↔ llano y gastado (praderas). |
| **Picos y valles** (de la "rareza", `1 − |3|w| − 2|`) | Crestas, valles y cauces. |
| **Temperatura** | Biomas fríos ↔ cálidos (nieve, bosques, sabanas). |
| **Humedad** | Seco ↔ húmedo (pradera seca, bosque, pantano). |

- **Altura base** = spline(continentalidad, erosión, picos-valles). Las
  curvas son tablas editables: ahí se "diseña" el mundo (cuánto mar, qué
  tan altas las cordilleras, cuántas mesetas).
- **Factor y aspereza**: otras curvas dicen cuánto relieve 3D se permite.
  En montañas mucho (riscos, salientes); en llanos casi nada.
- **Biomas**: se eligen por cercanía en el espacio (temperatura, humedad,
  continentalidad, erosión, picos-valles), con una tabla de biomas
  propia.
- **Ríos**: en los valles (picos-valles cerca de 0) en tierra adentro se
  hunde un cauce hasta el nivel del mar. Corren hacia la costa porque la
  continentalidad baja hacia ella.

## 3. Volumen 3D (para los voxels)

`densidad(p) = (altura_base − r) × factor + ruido3D × aspereza`, más las
cuevas:

- **Cavernas "queso"**: huecos grandes donde un ruido 3D grande pasa de
  un umbral.
- **Túneles "espagueti"**: donde dos ruidos 3D valen casi cero a la vez
  (lo que ya hace `density_field.dart`).
- **Túneles finos "fideo"**: lo mismo, más delgados, para explorar a pie.
- **Acuíferos**: más adelante, agua dentro de cuevas bajo el mar.

## 4. Escala esférica

Los ruidos se evalúan en 3D sobre la esfera (sin costuras ni polos raros).
Las frecuencias se expresan en unidades del mundo, con la regla de
`planet.md` §3: el mundo mide igual aunque cambie el radio.

## 5. Biomas iniciales propuestos (nombres propios)

Pradera de viento, bosque de alas (árboles altos), colinas de piedra,
cordillera nevada, playa, acantilados costeros, islas,
valles con río, meseta seca, pantano bajo. La tabla se amplía después.

## 6. Rendimiento

La generación corre en isolates. Una muestra completa (altura, bioma y
color) ≤ 15 µs (medido: ~11 µs con la pendiente, test en `worldgen_test.dart`); un parche de
voxels ≤ 100 ms (`terrain_voxels.md` §7). Las curvas se evalúan directo:
son baratas y así se editan sin pasos extra.

## 7. Valores implementados

Longitudes de onda (unidades del mundo): continentalidad 2600 (con *domain
warp* de 260), erosión 1300, rareza 900, temperatura 2200, humedad 1500,
islas 320, ríos ("lluvia") 1400, lagos 140, colinas 110, riscos 70, lomas
19, grano de color 28.

Las curvas de `WorldShape` están en **unidades del mundo**: mar hondo −25,
plataforma −1,4, costa 0,3–12 (acantilados), llanuras 1–3, colinas hasta
14, mesetas 25, sierras hasta 55 y **cordilleras hasta 120**, más riscos
de hasta 25 en las crestas. Pendientes medias en cordillera ~30°.

- **Temperatura**: ruido + calor del ecuador − frío de los polos (casquetes
  de nieve) − 0,013 por unidad de altura (nieve desde ~70 en el ecuador).
- **Ríos**: en los ceros de la rareza, un cauce en "V" que baja a −0,84 u
  (bajo el mar, así que se llena de agua quieta). Más anchos cerca de la
  costa. Donde el ruido de lluvia es bajo queda un valle seco.
- **Roca en lo empinado**: la pendiente de la forma grande (medida a 4 u,
  igual de cerca y de lejos) pinta roca desde ~30° y del todo a ~45°.
- **Bordes irregulares**: la altura que "siente" el bioma se mueve ±14 u
  con un ruido de 90 u, para que la nieve y los biomas no salgan en
  franjas horizontales.
- **Look alpino** (referencia del dueño, 2026-12-03: montañas de roca con
  nieve y valles verdes, en facetado):
  - **Aristas**: sobre la forma grande de más de ~45 u se suma un ruido
    *ridged* de 45 u (hasta +22 u, del todo desde ~110): crestas filosas y
    picos piramidales en vez de lomas redondas.
  - **Nieve en las cimas**: además del bioma, desde ~78 u (que se mueve con
    el mismo ruido de los bordes irregulares y con la temperatura), la
    nieve se queda en lo **poco empinado** (hasta ~40°). En las paredes
    queda la roca: cimas blancas con caras grises.
  - **Roca con vetas**: el color de la roca cambia por capas de altura
    (estratos de ~7 u, más claros y más oscuros, un poco más cálidos o
    fríos), torcidas por el grano de color.
- **Islas**: en mar medio, un ruido de 320 u levanta montes.
- **Lagos**: solo en llanuras gastadas, hundidos bajo el nivel del mar.
- **Biomas**: elegidos por cercanía en (temperatura, humedad, altura) con
  los colores mezclados (sin bordes duros). Los acantilados se pintan donde
  la costa es alta y poco erosionada.

## 8. Criterios de aceptación

- Determinista por semilla.
- Desde el aire se reconocen cordilleras largas, valles con ríos que
  llegan al mar, costas variadas e islas. No "manchas" de ruido.
- Las curvas y la tabla de biomas se pueden ajustar sin tocar el
  algoritmo.

## 9. Decisiones del dueño

1. El generador v2 va **antes** que los voxels.
2. Ríos desde el inicio, en versión sencilla: cauces en los valles a
   nivel del mar (ver §2). Pulirlos queda para después.
3. Los lagos de montaña quedan pendientes: el agua es una sola esfera al
   nivel del mar, así que por ahora todo lago y río está a esa altura.
4. El terreno va **facetado** y con el look de la referencia (roca, nieve
   en las cimas, valles verdes), no realista liso (2026-12-03).

## Relieve de los prados (2026-12-03)

Antes las lomas eran de ±1 u cada ~110 u y los prados se veían planos.
Ahora el relieve chico tiene tres escalas, apagadas en la costa: colinas
suaves (±9 u, ~380 u), lomas (±3,2 u; hasta ±7,2 en terreno abrupto,
~110 u) y montículos (±1,3 u, ~19 u).
