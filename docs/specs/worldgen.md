# Spec: Generador de mundo (v2, estilo "multi-ruido")

Estado: **Borrador** (pendiente de aprobación del dueño).

Reemplaza a `TerrainSampler` (`planet.md` §3) y le da su volumen a
`terrain_voxels.md`. Código previsto: `lib/features/planet/domain/worldgen/`.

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
cordillera nevada, playa, acantilados costeros, islas, lagos de montaña,
valles con río, meseta seca, pantano bajo. La tabla se amplía después.

## 6. Rendimiento

La generación corre en isolates. Una muestra de altura ≤ 15 µs; un parche
de voxels ≤ 100 ms (`terrain_voxels.md` §7). Las curvas se precalculan
como tablas.

## 7. Criterios de aceptación

- Determinista por semilla.
- Desde el aire se reconocen cordilleras largas, valles con ríos que
  llegan al mar, costas variadas e islas. No "manchas" de ruido.
- Las curvas y la tabla de biomas se pueden ajustar sin tocar el
  algoritmo.

## 8. Preguntas para el dueño

1. ¿Hacemos el generador v2 **antes** que los voxels? Recomendado: sí,
   porque los voxels van a usar su volumen 3D; si no, se hacen dos veces.
2. ¿Ríos desde el inicio? Son la parte más difícil de que queden bien.
