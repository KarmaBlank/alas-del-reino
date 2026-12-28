# Spec: golpes reales (tala y combate)

**Estado:** Aprobado (dueño, 2026-12-28: «haz todo eso»). Hecho: la tala
(§2) y el combate (§3.7).

El dueño: «no se sabe en qué parte del árbol está tocando el hacha para
hacer bien la grieta […] en el combate igual eso no está, y probablemente
por eso se siente falso». Su referencia es *Sons of the Forest*: la grieta
sale donde entra el filo y se corta el árbol alrededor.

## 1. Qué pasa hoy (leído en el código)

### 1.1 Tala: el contacto es real, la grieta no lo respeta

(Así era antes de la etapa 1.)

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

### 2.1 Las reglas en números

`resources/domain/tree_chop.dart` (`ChopAround`, `ChopCut`, `TreeHits`).

- **Lo que quita un golpe:** todo su daño en su sector (22,5°) y algo en los
  vecinos, bajando como un coseno hasta nada a 56°.
- **Hondura** de un sector: `(daño / golpes que pide)^0,4`. La V se ensancha
  al entrar: así cada golpe saca la misma madera, y los primeros entran más.
- **Grietas:** la altura de una es la de su primer golpe. A menos de 0,12 u
  la ensancha; más lejos abre otra. **Tope: 4** (`maxCuts`), las que caben
  con esa separación entre 0,05 y 0,5 u; con las 4 abiertas, el golpe va a
  la más cercana.
- **Cae** cuando el daño de una grieta llega a los golpes del árbol
  (`hitsToFell`, 4–8), de un lado o dando la vuelta. Las otras grietas no
  suman: hay que terminar una.
- **Hacia dónde:** la suma de los golpes de esa grieta con su daño, ±10°
  fijos por árbol. Si se anulan (parejo alrededor), hacia el último golpe.
  Lo decide el anfitrión y viaja en `caida`. **Cambia lo de antes**: caía al
  lado opuesto; ahora cae hacia quien corta de un solo lado (empuja, no
  daña).
- **Se cierran** todas a los 60 s sin golpes, como antes.
- **Guardado:** `d`, `l`, `t`, `y` siguen (los de la grieta del último
  golpe) y se suma `g`: `[lado, daño, altura]` por golpe. Uno viejo sin `g`
  se lee como una grieta, con su daño repartido entre sus lados. El mensaje
  `golpe` no cambia.
- Piedras, tocones y troncos caídos siguen con `HitState`, sin cambios.

### 2.2 La talla

`scenery/data/tree_cut.dart` (`TreeTrunk`, `TreeNotch`).

- Cada golpe es una **cuña convexa**: cara de arriba a 45°, de abajo a ~31°,
  dos costados y un borde de afuera. La grieta es la suma de las cuñas. Dos
  golpes a menos de 4° y 0,015 u comparten cuña, que se ahonda.
- **Dónde entra:** del contacto derecho al centro del tronco que se ve, en
  la primera madera que encuentra. Si es una raíz, se corta la raíz. La boca
  se abre de frente a la corteza de ese punto (gira hasta 45°) y al ahondar
  vuelve hacia el centro.
- **Sin huecos:** la madera se suelta en tramos cerrados (tronco, raíces,
  ramas). De cada uno se quita la cuña y se tapa con el corte del tramo por
  cada cara. Las bocas abiertas llevan su tapa de corteza.
- **Sin astillas:** el pedacito cerrado que queda en el aire entre cuñas
  (menos de 0,8 radios, lejos del suelo) se quita.
- Nunca se corta del todo: quedan 0,15 radios hasta que cae.

### 2.3 Medido (pruebas, 2026-12-28)

`tree_groove_test` y `tree_chop_test`. Ángulo y altura: 192 golpes por
especie (6 semillas, escalas 0,6 y 1,3, alturas 0,06–0,49 u).

- **Donde entra el filo:** < 5° y < 0,02 u del contacto en todos los
  golpes de las 5 especies.
- **El medio de la boca que se ve** se corre más, porque la corteza de los
  lados no es pareja:

| Especie | Medio de la boca: mediana (p95) | Golpes en una raíz | µs con 7 cuñas: mediana |
|---|---|---|---|
| tallForest | 1,6° (6,5°) | 30 de 192 | 1 478 |
| roble | 1,0° (4,6°) | 21 | 1 819 |
| pino | 0,8° (2,1°) | 0 | 418 |
| abedul | 1,4° (5,7°) | 11 | 1 735 |
| sauce | 2,2° (9,0°) | 43 | 1 253 |

- **Huecos:** 0 de ~42 800 rayos. **Astillas:** lo más grande que quedó
  suelto, 3 cubitos de 0,04 radios (tallForest).
- **Costo:** el tiempo es de mordidas y talla, sin subir la malla a la GPU,
  en modo de prueba (sin compilar a release). Un golpe solo, 0,05–0,4 ms; el
  peor caso es dar la vuelta con 7 cuñas. Con la PC ocupada por otra
  medición, esa mediana subió a 2,5–3,1 ms en el peor caso (roble, abedul);
  por eso la prueba mira el mejor de 300.

### 2.4 Sin verificar

- Cómo se ve en el juego: grieta con varias cuñas, raíz cortada, cara del
  tocón, tonos a la sombra.
- FPS al talar y costo de subir la franja a la GPU.
- Dos PCs de verdad (la prueba compara dos mundos en el mismo proceso).
- La toma de tala del tráiler (`titan_clip_fp.dart`) supone que el árbol cae
  alejándose de la cámara.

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

### 3.7 Cómo quedó (2026-12-28)

- `RealBlade` (dominio) tiene el largo dibujado de cada arma, probado contra
  su malla, y barre ese segmento con 0,03 u de medio grosor y 6 posiciones
  intermedias por paso fijo contra las esferas del cuerpo. La trayectoria es
  una sola (`HandView.bladeInEye`), igual en 1.ª y 3.ª persona.
- `SwingStep`: desde que se levanta el arma hasta tocar, cada 4 pasos fijos se
  prueba lo que le queda por barrer a la hoja, cada vez 0,08 u más adelante,
  hasta que toca; eso es lo que se avanza. Se vuelve a mirar porque la
  criatura se mueve. Tope: 0,55 × el alcance del arma (espada 1 u, mandoble
  1,4 u). No hay paso si nada queda a mano, si hay un borde de más de 0,6 u,
  en el aire o montado.
- **Montado sigue la regla de antes** (hoja alargada): la criatura queda
  abajo y no hay paso que dar.
- La hoja clavada frena solo el arma (55–90 ms); el mundo sigue.
- **Reacción**: el eslabón de la columna más cercano al contacto sale
  empujado y la cabeza acusa la mitad; antes siempre se movía solo la cabeza.
  Queda un punto de luz pegado a la parte tocada, 2,5 s, sin sangre.
- **Las criaturas** (§3.6): al lanzarse frenan cuando lo que se ve de ellas
  llega a tu cuerpo, y el golpe cuenta si su parte más cercana queda a
  ≤ 0,4 u (garra u hocico). Antes pegaban con el cuerpo a 0,3–0,8 u del tuyo,
  medido en vivo. La técnica con marca en el suelo y el ritmo del tutorial
  siguen con su propia regla.
- **El choque** con una criatura usa su cuerpo, no la esfera gorda del
  centro, que dejaba medio metro de aire.
- Quedan las esferas (§3.4): no se pasó a cápsulas.
- Para medir: `--foto-golpe <carpeta>`.

- **El brazo se estira a mitad del tajo** (0,26 en la pose): sin eso la
  hoja que se ve no pasaba de 0,34 u del ojo y no alcanzaba ningún cuerpo.
  Vale igual en primera y en tercera persona.

## 4. Etapas

| Etapa | Qué | Se acepta si |
|---|---|---|
| 0 | Vista de depuración que dibuja hoja y cuerpos; medir hoy | fotos y tabla de distancia entre la hoja que se ve y el golpe |
| 1 (hecha, falta verla) | Tala alrededor (§2) | la grieta queda a ≤ 5° y ≤ 0,02 u del contacto en las 5 especies |
| 2 | Hoja única y paso corto (§3.1–3.2) | en el cuadro del golpe, la hoja que se ve toca el cuerpo (≤ 0,03 u) |
| 3 | Freno, marca y reacción (§3.3–3.5) | video para el dueño |
| 4 | Golpes de las criaturas, pico y animales | lo mismo que la 2 |

Presupuesto: ≤ 0,1 ms de CPU por cuadro y solo mientras dura un golpe;
tallar la grieta, ≤ 2 ms por golpe. A 30 y 60 FPS, el mismo resultado (paso
fijo).
