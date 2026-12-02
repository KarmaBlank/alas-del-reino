# Spec: Hierba interactiva

Estado: **Borrador** (pendiente de aprobación del dueño).

Código previsto: `lib/features/vegetation/{domain,data,presentation}/`,
`assets/materials/grass.fmat`.

## 1. Objetivo

Hierba viva que se mueve con el viento y **reacciona**: se aparta al
caminar, se aplasta al aterrizar y se agita con el viento de las alas al
pasar volando bajo. La referencia del dueño es la hierba de los Zelda
recientes. La de este juego será propia, con el estilo facetado del
terreno.

## 2. Forma y reparto

- Briznas o matas de pocos triángulos (3–5), facetadas, con el color del
  bioma (más clara en la punta).
- Solo en prados y prados húmedos (no en playa, roca, nieve ni bajo el
  agua). Densidad según la humedad.
- Se dibujan **solo cerca** (≤ 40 u) con instancing por trozos de
  terreno; más lejos, el color del terreno simula la hierba. La densidad
  baja con la distancia, sin un corte visible.
- Determinista por semilla (la misma mata en el mismo lugar para todos).

## 3. Movimiento (en el shader de vértices)

- **Viento**: ondas que recorren el prado (ráfagas visibles a lo lejos)
  más un temblor fino.
- **Jugador**: el shader recibe la posición del viajero y su velocidad;
  la hierba se dobla alejándose de él y se recupera con resorte (~1 s).
- **Alas**: volando bajo (< 3 u), el aire de las alas aplasta la hierba
  bajo el viajero en un círculo y la hace ondear.
- Más adelante: rastro que tarda en levantarse (textura de "pisadas"
  alrededor del jugador).

## 4. Interacción futura

Cortar hierba y recolectar (supervivencia), flores y bichitos que salen
al pasar. Fuera de este spec.

## 5. Rendimiento

2,5 ms de GPU junto con los árboles. Instancing, sin sombras propias en
cada brizna (solo las recibe), y menos densidad si baja de 60 FPS.

## 6. Preguntas para el dueño

1. ¿Hierba alta (hasta la cintura del viajero, como en los Zelda) o baja
   y abundante?
2. ¿Flores mezcladas desde el inicio?
