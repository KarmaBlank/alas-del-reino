# Spec: golpes reales (tala y combate)

**Estado:** Borrador (2026-12-28). No se programa sin el sí del dueño.

El dueño: «no se sabe en qué parte del árbol está tocando el hacha para
hacer bien la grieta […] en el combate igual eso no está, y probablemente
por eso se siente falso». Su referencia es *Sons of the Forest*: la grieta
sale donde entra el filo y se corta el árbol alrededor.

## 1. Qué pasa hoy (leído en el código)

### 1.1 Tala: el contacto es real, la grieta no lo respeta

- El filo que se ve sí toca la corteza (`recursos.md` §5.18): el punto de
  contacto existe y es bueno.
- **Un árbol tiene una sola grieta.** `HitState` guarda los lados de todos
  los golpes y dibuja una cuña en el **promedio** (`chopping.dart`). Pegarle
  por los dos lados no hace dos grietas.
- **La cuña se corre** al hueco libre entre raíces más cercano: 13–36° de
  distancia media con el contacto, en lo medido (§5.14).
- **Cambiar de altura borra lo hecho**: a más de 0,12 u, los golpes de antes
  dejan de contar.

### 1.2 Combate: la hoja que pega no es la que se ve

- La hoja que se ve mide 0,22 u y en guardia su punta queda a unas 0,6 u del
  ojo.
- La que pega es invisible: sale del ojo y llega al alcance del arma
  (espada 1,8 u, mandoble 2,6). El viajero mide 0,49 u: la espada pega a más
  de **tres veces su altura**.
- El arma no se frena en el cuerpo: se congela el mundo 55–90 ms y la hoja
  sigue su camino.
- El golpe no deja marca. Lo que sí hay: esferas por parte del cuerpo
  (cabeza, torso, patas, cola), chispas en el contacto y retroceso.
- El pico y el hacha contra animales usan otras reglas (§5.18.5).

## 2. Tala: cortar alrededor

1. **Cada golpe quita madera donde entró el filo.** El tronco, a la altura
   del corte, guarda 16 sectores alrededor con su hondura (0–1). Un golpe
   ahonda el sector que tocó y algo a los vecinos.
2. **La grieta se talla en ese sector**, a la altura del contacto. Si hay
   una raíz, se corta la raíz: la grieta no se corre.
3. **Golpes a otra altura no borran nada**: dentro de 0,12 u ensanchan la
   misma grieta; más lejos abren otra y las dos quedan.
4. **Cae cuando la madera que queda no lo sostiene**, hacia el lado más
   cortado. De un solo lado, los mismos golpes de hoy (4–8). Dando la
   vuelta, los mismos: eliges hacia dónde cae, no trabajas más.
5. Coop y guardado: los sectores salen de la lista de golpes (lado y
   altura), que ya viaja.

## 3. Combate: la hoja que ves

1. **Una sola hoja**, como se hizo con el hacha: el golpe se calcula con el
   arma dibujada, la misma en 1.ª y 3.ª persona.
2. **El alcance baja al que se ve.** Las armas crecen algo y un **paso
   corto** hacia lo que miras cubre lo que falta (tope por arma, no
   atraviesa cuerpos ni cae por bordes). Las distancias a las que atacan las
   salvajes se bajan en la misma medida.
3. **La hoja se frena donde toca**: queda clavada unas centésimas y sale;
   un golpe fuerte pasa de lado a lado. Reemplaza a congelar el mundo.
4. **Cápsulas del cuerpo real** en vez de esferas sueltas: entre dos esferas
   hoy hay huecos.
5. **El cuerpo reacciona en la parte tocada**: empuja ese hueso (el cuerpo
   ya es físico) y queda una marca de luz unos segundos. Sin sangre.
6. Los golpes de las criaturas, con la misma regla: pega la garra o la
   cabeza que se ve.

## 4. Etapas

| Etapa | Qué | Se acepta si |
|---|---|---|
| 0 | Vista de depuración que dibuja hoja y cuerpos; medir hoy | fotos y tabla de distancia entre la hoja que se ve y el golpe |
| 1 | Tala alrededor (§2) | la grieta queda a ≤ 5° y ≤ 0,02 u del contacto en las 5 especies |
| 2 | Hoja única y paso corto (§3.1–3.2) | en el cuadro del golpe, la hoja que se ve toca el cuerpo (≤ 0,03 u) |
| 3 | Freno, marca y reacción (§3.3–3.5) | video para el dueño |
| 4 | Golpes de las criaturas, pico y animales | lo mismo que la 2 |

Presupuesto: ≤ 0,1 ms de CPU por cuadro y solo mientras dura un golpe;
tallar la grieta, ≤ 2 ms por golpe. A 30 y 60 FPS, el mismo resultado (paso
fijo).
