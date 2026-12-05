# Spec: Pulido visual y stress test (observaciones del dueño)

Estado: **Borrador** (2026-12-05). Anotado mientras el dueño miraba el
vuelo de `--medir`. Cada punto pasa a su spec (`water.md`, `clouds.md`,
`grass_v2.md`, `scenery.md`, `mount.md`) cuando se trabaje.

## 1. Fallas que se ven hoy

| # | Qué se ve | Sospecha | Spec |
|---|---|---|---|
| 1 | Dentro de una nube, el agua del suelo (río, lago) **parpadea en negro** con su forma, como si se viera a través de la nube | La niebla de la nube no se aplica igual al agua (pase aparte / reflejo plano o su profundidad) | `clouds.md`, `water.md` |
| 2 | Árboles y piedras **aparecen de golpe** a alta velocidad | Falta el fundido de entrada al crear trozos de escenografía (regla «LOD con fundido») | `scenery.md` |
| 3 | Al bajar la calidad **siguen los bajones** aunque se vea peor | La medición lo confirma: el cuello es la **CPU** (armar el cuadro en Dart: p95 13 ms en un Ryzen 5 5600), no la GPU. Bajar la resolución no lo arregla | `rendimiento.md` |
| 4 | Al pasar de **día a noche** bajan los FPS | Pico de 66 ms en la medición al cambiar la hora: probable compilación de pipelines o recálculo de luz/sombras | `lighting.md` |
| 5 | El ave **se para en el agua** | El pichón no es acuático: no debe posarse en el agua (las criaturas acuáticas sí) | `mount.md`, `loop_criaturas.md` §4.4 |

## 2. Lo que falta

- **Nubes reactivas**: el jugador y el ave abren un hueco y dejan estela
  al cruzarlas.
- **Ave en el agua**: reflejo del ave (hoy no tiene) y estela / haz en el
  agua al pasar rasante.
- **Pasto**: grosores variados (hoy todo muy delgado) y un poco más bajo.
- **Agua como líquido**: reactiva (ondas al tocarla), **cascadas**.
- **Bosques frondosos con árboles altos** (los de hoy son pequeños): stress
  test de densidad.
- **Ecosistema**: animales procedurales por todas partes; presupuesto de
  criaturas en pantalla (`README.md`: 1 ms de GPU).

## 2.1 Montañas enormes, mar de nubes y un sol que sea un sol (2026-12-05)

- **Montañas muchísimo más grandes.** Hoy el relieve llega a 200
  unidades (`maxElevation`) y la capa de nubes va de 50 a 170: casi
  todas las montañas quedan dentro o bajo las nubes. Propuesta:
  - cordilleras de 600–1200 unidades, con picos que pasan las nubes;
  - mesetas altas (`worldgen.md`).

  El LOD del terreno ya sigue la altura máxima (`TerrainLod.maxElevation`),
  así que crece sin cambios de motor. Se mide con `--medir`, porque se
  verían más parches a lo lejos.
- **Mar de nubes**: en algunas regiones (valles húmedos entre montañas) la
  capa baja se vuelve una alfombra continua y plana arriba, como un
  mar. Se puede pasar por encima, por dentro y salir arriba. Lo decide el
  clima (`clima.md` §2): humedad alta con aire estable. Arriba es el
  lugar natural de las bases voladoras (`mundo_vivo.md` §18.1).
- **El sol tiene que verse como un sol**: un disco brillante con halo que
  se nota al mirarlo, con bloom y rayos (god rays) al asomar entre nubes
  y montañas, y su reflejo en el mar y en el mar de nubes. Hoy se lee
  como una luz sin forma.
- **El sol y la luna giran por fuera del planeta**, con mecánica de
  órbita simple (ángulo por tiempo, inclinación por estación) y no como
  una luz pegada al cielo. Desde el espacio u órbita se ven como cuerpos.
  Las fases de la luna salen de su posición respecto al sol. En coop es
  el mismo cálculo determinista con el reloj compartido.

## 2.2 Arcos, recovecos y un mundo por dentro (2026-12-05)

- **Montañas con huecos** para pasar volando por debajo: arcos de roca,
  puentes naturales, cornisas y gargantas. Sobre todo en las cordilleras
  grandes (§2.1), y que se vean **de lejos**.
- **Cuevas naturales** desde ya: bocas visibles en laderas y acantilados,
  cavernas grandes («queso»), túneles para volar y túneles finos para ir a
  pie (`worldgen.md` §3).
- **Por dentro del planeta hay ecosistema**: cavernas con lagos y
  cascadas subterráneas, vetas para la minería (`mundo_vivo.md` §14,
  oficio de minero), fauna de cueva, hongos y cristales que dan luz (luz
  falsa: emisivo y bloom, §7.1 de `rendimiento.md`) y ríos que entran y
  salen de la montaña.
- **Lo técnico que hay que resolver**: hoy las cuevas solo existen cerca
  (voxels a menos de ~45 u, `terrain_voxels.md` §2). Lejos, el terreno es
  un mapa de alturas y **no puede tener arcos**: un arco visto a 2 km
  desaparece. Hace falta que los parches lejanos también salgan del
  volumen (voxels con LOD, tipo Transvoxel o *surface nets* por nivel,
  con costuras resueltas por fundido), al menos en los parches donde el
  volumen tiene huecos. Es un spec propio
  (`terrain_voxels.md` v2) con su medición: los parches con huecos
  son pocos, así que el costo se limita a ellos.

## 3. Stress test (para `--medir`)

Escenarios que se suman al recorrido fijo cuando existan:

1. Bosque frondoso de árboles altos (vuelo bajo y a pie).
2. Cascada y río con agua reactiva.
3. Manada de 30–50 criaturas en pantalla.
4. Cambio de día a noche en vivo (sin pico > 33 ms).
5. Cruzar una nube rasante sobre un lago (sin parpadeo).
6. Volar por un arco de roca y entrar a una caverna con cascada.

## 4. Referencias de tono

- *Wild Wild Eden* (criaturas-familia, bases, granja automatizada).
- *Light No Fire* (Hello Games): un solo planeta de fantasía enorme y
  procedural. El nuestro es más chico y corre en PCs modestas.
