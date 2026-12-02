# Spec: Iluminación dinámica

Estado: **Borrador** (pendiente de aprobación del dueño).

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

## 6. Preguntas para el dueño

1. ¿Ciclo de día y noche sí? ¿Cuánto debería durar un día?
2. Los árboles todavía no existen: ¿los metemos en el spec de hierba
   (vegetación) o aparte?
