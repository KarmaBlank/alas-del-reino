# Spec: Mundo de voxels chiquititos (tierra, arena y agua con física)

Estado: **En pausa** (2026-12-03). El dueño probó la parcela y pidió volver al planeta ("capaz no funque, volvamos a lo que teníamos"). El código queda en `lib/features/voxels/` y se abre con L o `--parcela`.

Reemplazaría a `terrain_voxels.md` (voxels "gordos" de ~0,5 u con
superficie suave) y cambiaría la base de `water.md`, `grass.md` y
`scenery.md`.

## 1. Qué pidió el dueño

- Voxels **chiquititos**, "casi hasta granos de arena", con **física**:
  excavar, que la arena y la tierra suelta se derrumben.
- **Agua de verdad**: si abres paso en la tierra, el agua corre por ahí
  como fluido. Los lagos pueden estar a distintas alturas (hoy toda el
  agua está al nivel del mar y por eso se ven escalones raros en las
  orillas, ríos y lagos).
- Es la prioridad: antes de seguir con árboles, pasto o mecánicas.

## 2. El límite real: escala

El viajero mide 0,2 u y el planeta tiene radio 12 500. Lo que cuesta es
**cuántos voxels caben a la vista**, no su tamaño en sí.

| Voxel | Voxels por alto del viajero | Se parece a | Voxels en 1 u³ |
|---|---|---|---|
| 0,1 u | 2 | Minecraft | 1 000 |
| 0,05 u | 4 | — | 8 000 |
| **0,025 u** | **8** | Teardown (más grueso) | 64 000 |
| 0,0125 u | 16 | Teardown | 512 000 |
| 0,005 u | 40 | arena de verdad | 8 000 000 |

Un grano de arena de verdad (0,005 u o menos) no se puede en todo un
planeta con este motor: cada metro cúbico serían millones de voxels, y
Flutter GPU no tiene *compute shaders* (todo se calcula en Dart, en la
CPU). Lo que sí se puede es **detalle fino solo cerca del viajero** y
más grueso a medida que se aleja (como hace cualquier juego de voxels
grande).

## 3. Propuesta: burbuja fina + anillos más gruesos

- **Cerca** (radio ~12 u alrededor del viajero): voxels de **0,025 u**
  (8 por alto del viajero). Ahí se excava, cae la arena y corre el agua.
- **Anillos** cada vez más lejos con voxels del doble de tamaño
  (0,05 → 0,1 → 0,2 → 0,4 u…), como un *clipmap*: desde lejos no se nota
  la diferencia.
- **Muy lejos** (montañas, planeta desde arriba): el terreno de parches
  de hoy, que ya funciona.
- Trozos de **32³ voxels**, cada uno se arma en un isolate con mallado
  *greedy* (une las caras iguales en rectángulos).
- **Look**: cubitos chicos con color por material (pasto, tierra, arena,
  piedra, nieve), luz y sombras como ahora. Ver §8.1.
- El mundo sigue saliendo de la semilla. Solo se guardan (y en
  multijugador se mandan) **los cambios** que hacen los jugadores.

## 4. Materiales y física

| Material | Comportamiento |
|---|---|
| Piedra | Fija. Se puede picar. |
| Tierra | Fija mientras tenga apoyo; si queda colgando, cae. |
| Arena, grava | Suelta: cae y se apila en talud (~35°). |
| Pasto | Tierra con pasto encima (el pasto de briznas se queda, sobre los cubitos de pasto). |
| Agua | Fluido (§5). |
| Nieve | Como arena, más liviana. |

La física de arena y tierra es un **autómata de celdas** (como Noita o
*falling sand*, en 3D): solo se simulan las celdas "despiertas" cerca de
donde algo cambió, nunca el mundo entero.

## 5. Agua como fluido

- Cada celda de agua guarda cuánta agua tiene (0 a 1). En cada paso
  baja si puede; si no, se reparte con las vecinas de los lados. Así se
  llenan pozos, corre por zanjas y se nivela sola.
- Solo se simula **cerca** del viajero (burbuja de ~32 u) y donde algo
  se movió. Lo demás queda quieto en su nivel.
- El **mar** es una fuente infinita: nunca se vacía.
- Los **lagos** pueden quedar a cualquier altura (los decide el
  generador al llenar las cuencas), ya no todos a nivel del mar.
- La superficie se dibuja lisa (altura interpolada entre celdas), con el
  shader de agua de hoy ajustado: menos reflejo "aceitoso", más
  transparencia y color.

## 6. Números medidos (prototipo en Dart, esta PC)

Prueba aparte (`voxel_bench.dart` en el scratchpad, no en el juego):

- Llenar y mallar un trozo de 32³ con mallado *greedy*: **1,4 ms** en un
  núcleo (~600 rectángulos en terreno ondulado). Para la burbuja fina
  (~900 trozos en la superficie) son ~1,2 s en un núcleo; con 4 isolates,
  ~0,3 s. Volando a 15 u/s entran ~20 trozos finos por segundo: alcanza.
- Agua por celdas en una región de 64×32×64 (131 000 celdas, un lago que
  sale por un canal excavado): **0,33 ms por paso**. A 20 pasos por
  segundo, en un isolate, sobra.

Conclusión: **es factible** con la burbuja fina de 0,025 u. Con
0,0125 u la burbuja tendría que ser de ~6 u de radio.

## 7. Plan por etapas (cada una se prueba a 60 FPS antes de seguir)

1. **Parcela de prueba**: un terreno chico (64×64 u), aparte del
   planeta, con voxels de 0,025 u. Excavar con el mouse, arena que cae,
   agua que corre por la zanja. Medir FPS y memoria. Aquí se decide el
   look (§8.1) viéndolo, no en papel.
2. **Anillos de detalle** (LOD) y unión con el terreno lejano de hoy.
3. **Generador de mundo en voxels**: biomas, cuevas, lagos a distintas
   alturas.
4. **Agua del planeta** con fluido cerca y niveles quietos lejos.
5. Pasto, árboles y rocas sobre el mundo nuevo.
6. Guardar los cambios (y, después, mandarlos en multijugador).

## 8. Decisiones del dueño (2026-12-03)

1. **Look de los voxels**: **cubitos visibles** (tipo Teardown, cada
   voxel se ve). Decidido por el dueño el 2026-12-03.
2. **Tamaño**: primero 0,025 u; al verlo, el dueño los quiso "20 veces más chicos". Quedó: física a **0,0125 u** (16 por alto del viajero) y **granos de 0,00125 u dibujados en el shader** (opción recomendada, aceptada con "dale").
3. **Árboles y rocas**: **también de voxels** (todo del mismo estilo;
   se pueden talar o romper).
4. **Empezar por la parcela de prueba** (§7.1) antes de tocar el
   planeta: sí.

## 9. Riesgos

- **Triángulos**: en terreno muy irregular el mallado *greedy* une poco;
  la parcela de prueba lo medirá.
- **Memoria**: 32³ = 32 KB por trozo. Se guardan solo los cercanos y los
  editados.
- **Multijugador**: la física de arena y agua tiene que dar lo mismo en
  todos. Lo más simple: la simula quien hospeda y manda los cambios.
- **Arranque lento** (aparte de esto, medido hoy): ~4 s el terreno y
  **~17 s compilando los shaders del motor** antes del primer cuadro.
  Flutter en Windows dibuja con ANGLE y vuelve a compilar los shaders en
  cada arranque. Hay que investigar cómo guardarlos entre arranques. Un
  mundo de voxels usa menos materiales distintos, y eso también ayuda.

## 10. Parcela de prueba: estado (2026-12-03)

Implementada en `lib/features/voxels/` y abierta con **L** desde el
planeta o con `alas_del_reino.exe --parcela`:

- `domain/`: `voxel_world.dart` (trozos de 32³; los uniformes sin
  arreglo), `voxel_generator.dart` (lomas, lago alto en cuenca cerrada,
  hondonada seca, rocas, árboles y briznas de cubitos),
  `voxel_sim.dart` (arena en talud, tierra que cae, agua por celdas,
  herramientas) y `voxel_ray.dart` (a qué cubito apuntas).
- `data/voxel_mesher.dart`: mallado *greedy* por trozo en isolates (4 a
  la vez al cargar, tandas de 12 al cambiar, lo cercano primero).
- `assets/materials/voxel.fmat` (tono por cubito, borde fino, granos con
  relieve que se funden cuando miden menos de un píxel) y
  `voxel_water.fmat`.
- Controles: clic captura el mouse; clic izquierdo usa la herramienta
  (1 excavar, 2 arena, 3 agua, 4 tierra, 5 piedra), derecho excava,
  rueda cambia el radio; WASD, Espacio, C, Shift.

Medido (release):

- Voxels de 0,025 u, parcela de 16 u: carga ~6 s, **60 FPS**, 820 mil
  rectángulos.
- Voxels de 0,0125 u, parcela de 8 u: carga ~11 s, **54 FPS**, 630 mil
  rectángulos. Hay que recuperar los 60.

Aprendido: achicar voxels y paisaje juntos **no cambia la imagen** (todo
escala igual). Para que los cubitos se vean más chicos, el mismo paisaje
necesita más voxels, y eso pide los **anillos de detalle** (§7.2): finos
cerca de la cámara y más gruesos lejos.

Pendiente: probar a mano la física dentro del juego (las pruebas de
`test/features/voxels/` la cubren), volver a 60 FPS y los anillos de
detalle.

## 11. En pausa (2026-12-03)

Al probarla, el dueño vio: el radio del pincel no se veía (se agregó una
esfera que lo muestra), y al echar agua la simulación se trababa y
bajaban mucho los FPS (se echaba una esfera entera cada 0,08 s y la
física no tenía tope de tiempo; ahora sale como chorro y la física se
corta a los 4 ms). Pidió volver al planeta y mejorar pasto, agua,
árboles y rocas. Para retomar: anillos de detalle, física en un isolate
y volver a 60 FPS.
