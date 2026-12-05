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

## 3. Stress test (para `--medir`)

Escenarios que se suman al recorrido fijo cuando existan:

1. Bosque frondoso de árboles altos (vuelo bajo y a pie).
2. Cascada y río con agua reactiva.
3. Manada de 30–50 criaturas en pantalla.
4. Cambio de día a noche en vivo (sin pico > 33 ms).
5. Cruzar una nube rasante sobre un lago (sin parpadeo).

## 4. Referencias de tono

- *Wild Wild Eden* (criaturas-familia, bases, granja automatizada).
- *Light No Fire* (Hello Games): un solo planeta de fantasía enorme y
  procedural. El nuestro es más chico y corre en PCs modestas.
