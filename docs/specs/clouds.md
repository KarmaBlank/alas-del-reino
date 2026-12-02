# Spec: Nubes volumétricas

Estado: **Borrador** (pendiente de aprobación del dueño).

Código previsto: `lib/features/sky/{domain,presentation}/`,
`assets/materials/clouds.fmat`.

## 1. Objetivo

Nubes con volumen de verdad: se puede volar hacia ellas, **atravesarlas**
y verlas desde adentro. El jugador **las aparta** al pasar (deja un hueco
que se cierra solo). Hacen **sombra** en el suelo y el agua, y **se
reflejan** en el agua.

## 2. Forma

- Una capa de nubes entre 40 y 70 u sobre el mar (alcanzable desde el
  nivel 3 de alas, techo 36+, y con corrientes ascendentes).
- Densidad 3D determinista por semilla: ruido de formas grandes (cúmulos)
  menos ruido de detalle (bordes deshilachados), con un mapa de cobertura
  que se mueve despacio con el viento (~1 u/s).
- Facetado no: las nubes son suaves, contrastan con el terreno.

## 3. Cómo se dibujan

- **Raymarching** en un shader: por cada píxel se avanza por la capa de
  nubes acumulando densidad y luz (dispersión hacia el sol más
  brillante, *silver lining*).
- A **media o cuarta resolución** y luego escalado, con pasos limitados
  (≤ 48 por píxel) y ruido de inicio para evitar bandas.
- Respeta la profundidad de la escena: una montaña tapa la nube.
- Lejos se aplanan en una capa más barata.

## 4. Interacción con el jugador

- Al estar dentro: niebla blanca alrededor, sonido amortiguado (cuando
  haya audio) y gotitas en la cámara.
- **Apartar**: el shader recibe las últimas ~16 posiciones del jugador.
  Cerca de ellas la densidad se resta (un túnel con la forma del paso),
  y el hueco se cierra en ~6 s. Es solo visual: no se comparte en
  multijugador (cada uno ve sus propios huecos y los de los demás
  jugadores cercanos).
- Las nubes no frenan el vuelo. Por decidir: dar un poco de carga de
  aleteo al cruzarlas.

## 5. Sombras y reflejos

- **Sombra**: los materiales de terreno, agua y hierba preguntan "¿hay
  nube entre este punto y el sol?" con una versión barata de la misma
  densidad (una sola muestra en la capa). Sombras suaves que se mueven
  con el viento.
- **Reflejo en el agua**: la captura del reflejo plano incluye las nubes
  (o, si sale caro, el agua lee las nubes directo con un rayo reflejado
  de pocos pasos).

## 6. Rendimiento

Dentro de 3 ms de GPU. Si no se alcanza: bajar la resolución del
raymarching, los pasos, o dibujar las nubes lejanas como capa plana.
Primero un **prototipo medido** antes de pulir.

## 7. Preguntas para el dueño

1. ¿Altura de la capa (40–70) bien, o más bajas para que se toquen desde
   el inicio?
2. ¿Cuántas nubes: cielo medio cubierto, o pocas y grandes?
