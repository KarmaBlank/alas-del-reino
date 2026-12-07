# Spec: Picar y rearmar — pico, cubitos de voxels y cambios del terreno

Estado: **Aprobado** (2026-12-07). Lo que pidió el dueño cuenta como
aprobado; lo que quedaba abierto está en §10 con la recomendación, que
es lo que se implementa.

Pedido del dueño: «Recuerda que todo es voxels: en teoría todo el mundo
debería poderse destruir y rearmar con voxels.» Este spec es el primer
paso: un pico que pica la roca y el suelo cubito a cubito, en primera
persona, con el feedback de la tala; con lo picado se rearma, y los
cambios se guardan y se comparten en coop (nunca la malla).

Se apoya en `terrain_voxels.md` (§8 dejaba «excavar y construir» para
después), `recursos.md` (tala, inventario, crafteo), `primera_persona`
de la tala (tajo, sacudida, lascas) y `coop.md` (mensajes de juego).
`micro_voxels.md` sigue en pausa: sus voxels chiquititos con física son
otra cosa (arena y agua que caen); la rejilla de aquí es la del suelo.

## 1. Qué se ve

- Con el **pico** en la mano, el clic da un tajo de arriba abajo. Pega
  en el cubito que miras (a tu alcance): tiembla, salen lascas de su
  color hacia ti y la cámara da un golpecito. La tierra, la arena, la
  nieve y el barro se rompen de un golpe; la piedra aguanta 3 (se va
  oscureciendo, la «grieta»).
- Al romperse saltan cubitos y polvo, el cubito desaparece y su
  material va a la mochila (tierra, arena, piedra, nieve, barro).
- Con un material en la mano se ve un **cubito fantasma** donde iría;
  el clic lo pone (gasta uno). No se pone dentro de ti ni en el agua.
- El suelo cambiado se ve como **cubitos facetados** de ~0,15 u, del
  color de su material (el de arriba, del verde del prado de ese lugar).
  Alrededor, el terreno de siempre sigue igual: se pasa de uno al otro
  sin costura visible.

## 2. La rejilla del planeta (`VoxelGrid`, dominio)

- La misma proyección de cubo a esfera que los parches del terreno
  (`cubeToSphere`, caras de `cubeFaces`). Cada cara se parte en
  2^17 × 2^17 **columnas** (~0,15 u de ancho a radio 12 500); el alto se
  parte en **capas** de 0,15 u desde el radio del planeta (capa 0 empieza
  en el radio; de −1024 a 3071).
- Claves enteras (estables, se guardan):
  - columna = cara·2^34 + i·2^17 + j;
  - cubito (celda) = columna·2^12 + (capa + 1024);
  - trozo = cara·2^26 + ci·2^13 + cj, con trozos de 16 × 16 columnas
    (~2,4 u).
- La capa de arriba natural de una columna es la que contiene la altura
  del terreno en su centro (`naturalTop`). Se puede picar hasta
  **14 capas** (2,1 u) bajo ella; más abajo es «roca dura».

## 3. Materiales (`DigMaterial`, `DigRules`, `DigItems`)

| Material | Golpes | Da | Color |
|---|---|---|---|
| sod (tierra con pasto) | 1 | tierra | el del bioma |
| soil (tierra) | 1 | tierra | marrón |
| sand (arena) | 1 | arena | arena |
| stone (piedra) | 3 | piedra | gris |
| snow (nieve) | 1 | nieve | blanco |
| mud (barro) | 1 | barro | marrón oscuro |

Perfil de cada bioma (de arriba hacia abajo, en capas):

| Bioma | Perfil |
|---|---|
| playa, mar | 6 de arena, luego piedra |
| pradera, bosque, pasto seco, meseta | 1 con pasto, 4 de tierra, piedra |
| bosque frío, tundra | 1 con pasto, 2 de tierra, piedra |
| pantano | 4 de barro, luego tierra |
| lomas | 1 con pasto, piedra |
| roca, acantilados | piedra |
| nieve | 2 de nieve, luego piedra |

El código de cada material es su índice (se guarda: no se reordena; se
agrega al final). Objetos nuevos: `pico_piedra` (herramienta; antes
reservado), `tierra`, `arena`, `nieve`, `barro` (materiales). La
`piedra` de siempre también se pone como cubito.

Receta del pico: a mano, 3 palos + 3 piedras + 2 fibras; se aprende al
recoger piedra (grupo herramientas).

## 4. Los cambios (`TerrainEdits`) — guardado y coop

- Solo se guardan los cubitos que **difieren** de lo natural (clave →
  código de material; aire = picado). Volver a poner lo que había borra
  el cambio.
- Guardado: `mundos/<semilla>/voxels.json`, `{"v":1,"c":[clave, mat,
  …]}`, cada ~10 s si hubo cambios y al salir. Guarda el anfitrión (o
  quien juega solo).
- Coop (mensajes de juego):
  - `{"k":"voxel","c":clave,"m":mat}` por cada cubito roto o puesto (lo
    manda quien lo cambia; los demás lo aplican igual).
  - `{"k":"vxhola"}`: el invitado lo pide al entrar; el anfitrión
    responde `{"k":"vxmundo","para":id,"w":{…}}` con todos los cambios.
- La malla nunca viaja: cada PC rearma los cubitos desde la semilla más
  los cambios.

## 5. Trozos de voxels y el terreno hundido

El planeta se dibuja con parches de alturas (vértices cada ~0,6 u), no
con voxels. Para no rehacer todo, solo **donde hay cambios** el suelo
pasa a cubitos:

- Un trozo con cambios, más los vecinos a los que llega un cambio a
  menos de **12 columnas** de su borde, se arma como malla de cubitos
  (`buildChunkMesh`): lo natural de cada columna (más un anillo de una
  columna) se muestrea en un **isolate**; la malla, solo con las caras
  que dan al aire, se arma en el hilo principal (~1–3 ms, hasta 2 por
  cuadro).
- Bajo esos trozos el parche de alturas se **hunde** `(14 + 2)·0,15 u`
  (`TerrainRenderer.setSinks`): un vértice se hunde si él y sus 8
  vecinos caen en trozos de voxels, así el borde hundido queda siempre
  bajo cubitos. Los parches afectados se rehacen en sus isolates (hasta
  2 a la vez).
- Las teselas de pasto v2 cuyo centro cae en un trozo de voxels se
  esconden (`GrassTilesRenderer.hiddenAt`).
- **Fundido** (nada aparece de golpe): un trozo nuevo sube 0,15 u en
  0,3 s; se arma a menos de 90 u, entre 100 y 120 u se hunde de a poco y
  a 120 u se suelta (y el terreno deja de estar hundido).
- **Física**: `PlanetFlightWorld.voxelGround` da, en las columnas de un
  trozo armado, el radio de la tapa sólida más alta (`topSolid`). v1:
  sin techos ni salientes (si picas por debajo de algo puesto, caminas
  arriba).

## 6. El pico y el feedback

- Es una `SwingTool` del campamento (el mismo tajo de la tala, con
  `overhead`: de arriba abajo). En 3.ª persona va en la mano derecha; en
  1.ª, en la vista de las manos.
- El golpe busca el cubito con un rayo desde la cámara (paso 0,03 u) a
  tu alcance (`TravelerBody.reach` + 0,35 u).
- Cada golpe: lascas del color del material hacia la cámara, el cubito
  tiembla (marca un pelín más grande y oscura) y `cameraKick`. Los
  golpes se olvidan a los 6 s.
- No se pica en el agua (columnas de mar o lago: «Aquí hay agua») ni
  más hondo que 14 capas («Roca dura»).
- Poner: el cubito va en la celda de aire justo antes del que miras;
  fantasma a 15 Hz. Hasta 60 capas sobre lo natural.

## 7. Rendimiento (60 FPS en GTX 1060)

- Por cuadro, sin cambios: recorrer los trozos (pocos) para el fundido;
  el rayo del fantasma a 15 Hz (~60 pasos).
- Tras un golpe: 1–3 trozos a rehacer (≤ 2 por cuadro, ~1–3 ms cada
  uno) y los parches hundidos en isolates.
- Un trozo armado: ≤ ~1 500 caras (lo normal: la tapa, 256 caras, más
  los bordes de lo picado). Sin sombras propias aparte de las del
  material.
- La física pregunta `voxelGround` solo cerca de un trozo (prueba de
  distancia barata) y guarda la tapa por columna hasta el próximo
  cambio.

## 8. API para otros sistemas (criaturas que pican)

`DigController`:

- `raycast(desde, dirección, alcance)` → cubito sólido y celda de aire
  antes;
- `hitCell(celda, power:, at:, toInventory:)` → el material si se rompió
  (lo suma a la mochila si `toInventory`);
- `placeCell(celda, material)`;
- `materialAt(celda)`;
- `onDig(material, seRompió)`: gancho para el sonido y las ayudantes.
- `cellListeners`: cada cubito que cambió (también los que llegan por
  coop); el agua de celdas despierta ahí (`water.md` §12);
- `wantChunks(trozos)`: arma esos trozos como voxels aunque no tengan
  cambios (el agua de celdas los pide para que el suelo calce).

Una criatura que mina (granja, oficio «minar») llama a `hitCell` con su
`power` y entrega lo que salga a su cofre o al jugador.

## 9. Limitaciones de v1 (se nombran para no cerrar puertas)

- Árboles, matas y piedras de la escenografía siguen donde están aunque
  se pique bajo ellos (no flotan solos: quedan como están).
- Un trozo en el borde de una cara del cubo usa solo las columnas de su
  cara (la costura entre caras puede verse en un cambio justo ahí).
- Las cuevas de densidad (`terrain_voxels.md` §3) no se pueden picar
  todavía: la rejilla es de columnas sobre la superficie.
- Sin derrumbes ni gravedad de los cubitos puestos.

## 10. Preguntas abiertas (con la recomendación que se implementa)

1. ¿Cuánto se puede cavar? → 14 capas (2,1 u) bajo la superficie, para
   que el terreno hundido no se vea y la física siga siendo una tapa.
   Más hondo, con cuevas de verdad, cuando el terreno sea de voxels.
2. ¿Pico de mejor material (más golpes por tajo)? → después; `power`
   ya está en la API.
3. ¿Los cubitos puestos cuentan para construir bases? → no en v1: son
   terreno, no piezas de `construccion.md`.
