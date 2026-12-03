# Spec: Iluminación dinámica

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `lib/features/sky/` (sol, hora del día),
`lib/features/world/presentation/sky_rig.dart`, materiales `.fmat`.

## 1. Objetivo

Luz que cambia y se mueve: el sol cruza el cielo, las nubes dejan pasar
la luz a ratos, hay sombras de hojas bajo los árboles y rayos de luz
entre las nubes.

## 2. Sol y hora del día

- Ciclo día/noche determinista (mismo reloj para todos en multijugador).
  Duración por decidir (propuesta: 24 min el día completo).
- Color del sol y del cielo según la altura del sol: amanecer cálido,
  mediodía blanco, atardecer naranja, noche azul con luna.
- El agua, la hierba y las nubes leen la misma dirección del sol.

## 3. Sombras

- Sombras en cascada del motor (`DirectionalLight`, 4 cascadas,
  distancia 150): del viajero, el terreno, los árboles y las rocas.
- **Nubes**: sombra suave que se mueve (ver `clouds.md` §5).
- **Hojas**: los árboles proyectan sombra con sus hojas recortadas; las
  copas dejan pasar luz moteada que se mueve con el viento.
- El agua **no recibe** las sombras del motor directamente (se veían como
  manchas, ver `water.md` §5); solo la sombra de nubes, suave.

## 4. Rayos de luz

Rayos entre las nubes y entre las hojas (`godRays` del motor) solo si
caben en el presupuesto; si no, se descartan primero.

## 5. Rendimiento

2 ms de GPU para sombras y luz. Las sombras estáticas se cachean
(`cacheStaticShadows`).

## 6. Decisiones del dueño

1. Ciclo de día y noche: sí, un día completo dura 24 min.
2. Los árboles van con la vegetación (spec de hierba, se amplía cuando
   lleguemos).

## 7. Implementado (2026-12-03; manda sobre los números de arriba)

Estilo: **Ghibli / Breath of the Wild / Europa** (decisión del dueño):
sol cálido y fuerte, sombras azuladas, colores saturados, neblina azul a
lo lejos.

- **Ciclo de día** (`DayCycle`): 24 min por día, empieza a las 8:30 en el
  meridiano de referencia, eje inclinado 0,35. Determinista (mismo reloj
  para todos en multijugador). El viajero aparece de mañana, con el sol de
  costado.
- **Cielo** (`SkyRig`): paletas de día, dorado y noche mezcladas por la
  altura del sol; el cielo se rota para que su "arriba" sea el tuyo. De
  noche alumbra la luna (del lado contrario, 0,45, sin sombras).
- **Sol**: intensidad 4,6 de día; sombras a 220 u, 4 cascadas, mapa de
  2048. El cielo rellena con intensidad 0,6 (si no, la luz queda plana).
- **Imagen**: ACES, exposición 0,62 (más alta quemaba el pasto a un verde
  blanquecino), saturación 1,2, contraste 1,12, bloom suave, viñeta.
- **Neblina**: poca en el aire (0,0009, color del horizonte: lo
  lejano se pierde en azul). Dentro de una nube, un velo blanco suave.
- **Carácter del estilo**:
  - Sombras de color: en el terreno, el lado sin sol se rellena con el
    azul del cielo (35 % del albedo); nunca gris ni negro.
  - Borde de luz en los contornos (fresnel⁴, color del horizonte, más
    fuerte del lado del sol).
  - Sol dorado aun a mediodía; bloom suave (umbral 0,9, 0,32).
  - Perspectiva aérea: neblina azul 0,0009 (a 1000 u, ~60 %).
  - Color "pintado": el grano del terreno mueve el tono entre cálido y
    frío, no solo el brillo.
- **Terreno**: material facetado con brillo especular 0,15 (pasto y roca
  casi no brillan; con más, de canto reflejaba el cielo como un velo).

