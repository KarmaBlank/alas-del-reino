# Spec: Terreno de voxels facetado

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `src/Features/Planet/Domain/density_field.dart` (ya
escrito, sin conectar), `src/Features/Planet/Data/voxel_patch_builder.dart`,
`assets/materials/terrain.gdshader`, cambios en `TerrainRenderer` y en
`FlightWorld` / `PlanetFlightWorld`.

## 1. Objetivo

Terreno de **volumen**, como *Astroneer* (no como *Valheim*, que es un
mapa de alturas): permite **cuevas, túneles y salientes**, y más adelante
**excavar y construir**. Look **facetado**: triángulos visibles y colores
planos.

## 2. Qué se ve

- **Todo el terreno facetado**, lejos y cerca. El sombreado sale de la
  normal de cada triángulo (calculada en el shader a partir de la
  posición, ver §6); los colores de bioma se mantienen.
- **Cerca del jugador** (los parches más finos a menos de ~45 u de la
  cámara) el terreno se arma con voxels: ahí aparecen las cuevas.
- **Lejos** se queda el terreno de parches con LOD (`planet.md` §4), ya
  facetado. La piel de los voxels es la misma superficie, así que el
  cambio de uno a otro no se nota. Las bocas de cueva aparecen al
  acercarse (como el detalle de cualquier juego).

## 3. El volumen (`DensityField`)

`density(p) > 0` es roca y `< 0` aire, en unidades aproximadas del mundo.

- **Piel** = suelo del mapa de alturas (también el fondo del mar).
- **Túneles** tipo gusano: aire donde dos ruidos 3D (frecuencia 0,018)
  valen casi cero a la vez. Ancho ≈ 5 u: el viajero cabe volando.
- Solo hay cuevas:
  - en tierra firme (piel > mar + 3);
  - sobre el nivel del mar (+1,5) y a ≤ 12 u bajo la piel;
  - en algunas regiones del planeta (ruido grande de frecuencia 0,004).

  Fuera de eso el túnel se cierra de forma suave.
- Determinista por semilla, como todo el planeta.

## 4. Malla de voxels (`voxel_patch_builder.dart`)

- Rejilla **curvilínea**: alineada a cada parche fino del LOD (u, v de la
  cara del cubo) por capas de radio (cada 0,5 u, alineadas en todo el
  planeta). Así cada columna calcula la piel una sola vez y los parches
  vecinos comparten exactamente sus bordes.
- Celdas de ~0,48 u (32 por parche) × 0,5 u de radio. Las capas cubren
  desde el fondo posible de las cuevas hasta la piel más alta + 1.
- **Surface Nets** (un vértice por celda que cruza la superficie, caras
  por cada arista que cruza). Más simple y estable que Marching Cubes;
  con sombreado facetado se ve como Astroneer.
- Colores: el del bioma en la piel, roca más oscura en las paredes de
  cueva.
- Se construye en isolates, como los parches. Un parche de voxels
  reemplaza al parche de alturas del mismo lugar.

## 5. Física (`FlightWorld`)

La interfaz pasa de "la superficie en esta dirección" a "el suelo **bajo
este punto**", porque dentro de una cueva hay dos suelos en la misma
dirección:

- `surfaceRadius(dir, {from})`: si `from` está dentro de una cueva,
  devuelve el piso de la cueva; si no, la piel (o el agua).
- `ceilingRadius(dir, from)`: el techo de roca sobre el punto (infinito
  al aire libre). Al volar contra un techo te frena, sin rebotar.
- Caminar contra un escalón de roca de hasta 1,5 u lo sube; más alto,
  frena.

## 6. Material facetado (`terrain.gdshader`)

Normal por triángulo `normalize(cross(dFdx(v), dFdy(v)))` usando el vector
a la cámara (pequeño cerca de ella: sin errores de precisión a radio
2500), orientada hacia la cámara. Color de vértice. Rugosidad 0,95.

Estado: **implementado para los parches de alturas** (2026-12-03). Los
voxels usarán el mismo material.

## 7. Rendimiento

- GPU: dentro de 3 ms junto con el LOD.
- Construir un parche de voxels: ≤ 100 ms en un isolate. Al volar a 15 u/s
  entran ~5 parches nuevos por segundo.
- Nunca se dibuja un hueco: si un parche de voxels no está listo, se ve
  el de alturas.

## 8. Fuera de este spec (después)

Excavar y construir: el primer paso está en `picar.md` (una rejilla de
columnas sobre la superficie, cambios guardados y compartidos en coop,
trozos de cubitos donde hay cambios). Desde 2026-12-10 las cuevas del
juego son operaciones de pico que salen de la semilla (`picar.md` §13),
no el `DensityField` de §3, y se pican como cualquier suelo. Cuevas
bajo el mar, salientes que sobresalgan de la piel (arcos, rocas
colgantes).

## 9. Decisiones del dueño

1. Las cuevas así (túneles anchos, solo en algunas regiones) sirven
   para empezar.
2. Facetado en todo el planeta, también lo lejano.

## Detalle lejano (2026-12-03)

Al volar, el terreno usa detalle 1,5 (los parches se parten 1,5× más
lejos) para que las montañas lejanas no se vean toscas. Las vetas de roca
son anchas (16 y 6,5 u): las finas, en parches lejanos con vértices cada
10–30 u, se mezclaban en manchas ("textura sin cargar").
