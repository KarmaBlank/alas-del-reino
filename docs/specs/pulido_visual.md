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

## 2.3 Más acuarela en todo (Aprobado e implementado 2026-12-05)

Pedido del dueño: «que el cel shading se aplique más, que se vea como
pintado a acuarelas; y las nubes, más pintadas a acuarela».

Hoy el cel es de dos tonos con borde limpio (BotW) y las nubes son
volumétricas suaves (`clouds.md` §10). Lo que falta para que se lea
como una **acuarela pintada** sin perder la profundidad:

- **Borde de pigmento**: donde un tono cambia (luz a sombra, siluetas),
  el color se oscurece un poco en una franja delgada, como el agua que
  arrastra pigmento al borde de una pincelada. En pantalla: una
  diferencia de luminancia con la profundidad, en el pase de post.
- **Bandas que respiran**: el borde luz/sombra no es una línea perfecta.
  Lo corre un ruido de baja frecuencia fijo al mundo (no a la pantalla,
  para que no «nade» al mover la cámara).
- **Papel y granulado**: una textura de papel muy sutil, multiplicada,
  y un granulado de pigmento que se junta en las zonas oscuras. Se fija
  a la pantalla con poca fuerza (como Ōkami u *Okami-den*) o al mundo
  en las superficies grandes. Hay que probar las dos.
  Quedó fijo a la pantalla, con `WcNoise2`: un ruido 2D de 4 hashes en
  lugar del 3D de 8 (2026-12-06). El pasto lo paga en cada capa de
  briznas.
- **Color que sangra**: la sombra no solo es fría. Toma un poco del color
  de al lado (el lavado húmedo), con un desenfoque de color corto en la
  zona de sombra.
- **Nubes pintadas**:
  - bandas de luz más planas (3 tonos: cima, cuerpo, panza);
  - el borde del cúmulo con el contorno oscuro de pigmento;
  - el interior con un lavado casi plano;
  - siguen siendo volumétricas: se pueden atravesar y abrir (§4.1 de
    `clouds.md`).
- **Todo con sliders** en el panel de cel (fuerza de borde, papel,
  sangrado), para afinarlo mirando juntos.
- **Costo**: un pase de post a resolución completa (bordes y papel) más
  cambios de fórmula en los materiales. Presupuesto ≤ 0,8 ms de GPU en
  la 1060 y ningún draw nuevo. Las nubes no suben de costo: cambia la
  fórmula de luz, no los pasos.

### 2.3.1 Implementado (2026-12-05; manda sobre lo de arriba)

Sin pase de post nuevo: todo va dentro de los materiales que ya tienen
cel (`terrain`, `foliage`, `grass`, `grass_tiles`) y en `clouds.gdshader`.
Así no hay draws nuevos y el costo es casi nada. Parámetro `cel_wc`
(x bandas, y pigmento, z papel, w sangrado) y `paint` en las nubes; los
pone `CelStyle` desde el panel, sección **Acuarela**.

- **Bandas que respiran** (0,6): en `Light()`, `ndl` se corre ±0,17 con
  un ruido de valor fijo al mundo (escala 0,035 ≈ manchas de 30 u). Se
  calcula una vez por píxel (variable global), no una por luz: la
  primera versión costaba +0,9 ms de noche.
- **Borde de pigmento** (0,6): donde la luz cambia rápido en pantalla
  (`fwidth(lit)`), el color se oscurece hasta ×(0,6; 0,58; 0,72),
  lavanda. En el pasto, a la mitad (cada hoja cambia de tono y ensuciaba
  el manto). Las siluetas no llevan pigmento: eso sí pediría un pase de
  post con la profundidad (queda para después si hace falta).
- **Papel** (0,5): ruido fijo a la pantalla (granos de 2,5 px y manchas
  de 37 px, ±5 %) y granitos de pigmento en las sombras (hasta −12 %).
- **Color que sangra** (0,5): en la sombra el color se satura (×1,4) y
  toma un poco el color propio, **con el mismo brillo**. Sin desenfoque
  (un material no ve a sus vecinos). La primera versión también
  oscurecía: las sombras de nubes salían verde casi negro.

### 2.3.2 Nubes: suaves, no de pincel (2026-12-05, manda sobre §2.3)

Se probaron nubes en tres tonos planos, con contorno de pigmento,
papel y luego con trazos de pincel y cerdas. Al dueño **no le gustaron
para nada**. Su referencia: las nubes de Zelda *Tears of the Kingdom*
(masas grandes y blandas, lado al sol dorado, lado en sombra azul, sin
contornos). Quedó así (`paint` en `clouds.gdshader`):

- **Nubes blandas** (0,6): el detalle fino se apaga como si estuvieran a
  media distancia (`lod ≥ 0,36`): bultos grandes y suaves. El «powder»
  (orillas delgadas más oscuras) baja a la mitad.
- **Nubes cálidas** (0,7): el sol dentro de la nube × (1,08; 1; 0,84) y
  el cielo de abajo × (0,74; 0,84; 1,14): dorado contra azul.
- Nada de tonos planos, contornos, papel ni trazos en las nubes.
- **Medido** (Media, release, con la primera versión de las nubes):
  p95 17,5 ms igual que antes; ScenePass +0,05–0,1 ms.

### 2.3.3 Rayitas de velocidad que se cortaban (2026-12-05)

Las rayitas de viento (`wind_lines.gdshader`) pasaban por al lado de la
cámara y el plano cercano las cortaba de golpe. Ahora nacen 16 u
delante y se apagan antes de que la cola quede a 1–4 u de la cámara.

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
