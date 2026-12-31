# Spec: Fase 8 — Fauna de caza, pesca, buceo con peces y cocina

**Estado: Aprobado** (2026-12-06, «con las recomendaciones», por la
orden del dueño de seguir). Paraguas: `loop_criaturas.md` §7.6, §9.7,
§11 y §19 (fase 8). Se apoya en `recursos.md` (inventario, recetas,
fogata, colocar, guardado y coop) y en `criaturas.md` (semillas,
`offerFood`, hábitats).

## 1. Qué trae

- **Fauna común** que huye: conejo, ciervo, jabalí, faisán y cangrejo.
  Se caza con el hacha (y con el arco y la espada de la fase 6 cuando
  lleguen, por la misma puerta, §3.4) o con **trampas**. Da carne,
  cuero, hueso, plumas, huevos y conchas.
- **Pesca** con caña: lance, el pez que se ve llegar, picada y una
  **pelea por lados** en primera persona (§4.2, rehecha el 2026-12-07),
  con boya que flota en las olas y sedal con tensión. Catálogo de 9 peces por agua (río y lago, bahía, mar, mar
  hondo), con rarezas.
- **Buceo con peces**: cardúmenes que nadan (boids) bajo el agua; se
  agarran con E si te acercas despacio. **Aliento** que, al acabarse, te
  sube solo. Sin daño.
- **Cocina** en la fogata: platos con calidad (normal o fino) y efectos
  para el jugador, las monturas y las compañeras.

## 2. Decisiones (las recomendaciones, ya tomadas)

1. **Cuerpos de la fauna: piezas instanciadas, no mallas con skinning.**
   La fase 5 dibuja cada criatura con su malla con skinning (1 draw por
   individuo y por pase) y cadenas de Verlet. Con 15 draws para toda la
   fase 8 eso no entra. La fauna usa lo mismo en espíritu (semilla por
   individuo con `mixSeed`, variación de tamaño y color, animación
   procedural por fórmula, fundido) pero cada animal se arma con
   **elipsoides facetados** (torso, cabeza, orejas o cuernos, patas,
   cola) que son instancias de **una sola** malla. Todos los animales
   de tierra son 1 draw; todos los peces, la boya y la línea son otro.
   Así también se ven distintos de las criaturas del Códice (§7.6:
   «sin brillo ni marcas míticas, más chicas»).
2. **Cada jugador simula su fauna** (salen igual en todas las máquinas
   por semilla y celda). Solo se sincroniza la **caza**: quien caza se
   lleva el botín y avisa a la sala (`f8caza`), y el animal desaparece
   en todos. Las posiciones pueden diferir un poco entre jugadores;
   en un juego chill no importa.
3. **Pesca local**: el minijuego es de cada jugador (como en Ecos). El
   pez lo tira la propia máquina con su azar; no hay nada que trampear en
   coop porque no hay economía. Los demás no ven tu boya en esta fase.
4. **Trampas sin simular el paso del animal**: una trampa colocada se
   llena sola pasado un tiempo (§3.5), con un animal chico del hábitat
   del lugar. Funciona aunque nadie esté cerca.
5. **Cocinar = recetas de estación «fogata»** en el mismo panel de
   crafteo (pestaña nueva **Cocina**). No hay olla aparte en esta fase.
6. **Calidad del plato**: «fino» si lleva un pez raro o mejor (o un
   huevo). Dura 1,5× más. Se guarda como otro objeto (`<plato>_fino`).
7. **Efectos de monturas y compañeras**: quedan como datos del plato
   (`MealEffect`) y se exponen al resto del juego (§5.3). La fase 1 aún
   no tiene hambre de montura en el código, y la fase 6 está haciendo el
   combate: ellas leen el efecto cuando lo necesiten. Lo del jugador
   (vida, aliento, ver de noche) funciona ya.
8. **Doma**: usar un pez crudo o bayas cerca de una criatura salvaje la
   alimenta (`CreatureController.offerFood`, fase 5) en vez de
   comértela tú.
9. **Setas** quedan para la fase 9 (no hay fuente aún); los huevos salen
   del faisán.

## 3. Fauna de caza

### 3.1 Especies

Tamaños a la escala del viajero (mide 0,2 u). **Subidos el
2026-12-06** a pedido del dueño («se ven demasiado chicos al lado del
viajero»): los grandes ×1,35 y los chicos de trampa ×1,15. El ciervo
queda con el lomo a ~0,28 u (1,4 veces el viajero) y la cabeza a ~0,37;
el uro, con el lomo a ~0,33. Del largo salen el alto del rig, el paso,
el alcance del golpe y la pose en la trampa, así que todo crece junto.

| Especie | Largo (u) | Hábitat | Grupo | Alerta (u) | Huye a (u/s; hoy, `fauna_por_planeta.md` §8.3) | Golpes | Botín |
|---|---|---|---|---|---|---|---|
| Conejo | 0,07 | bosque, pradera | 1–2 | 2,5 | 5,0 | 1 | carne 1, cuero 1 |
| Ciervo | 0,35 | bosque | 2–3 | 4,0 | 6,0 | 2 | carne 3, cuero 2, hueso 2 |
| Jabalí | 0,24 | bosque | 1–2 | 3,0 | 4,5 | 3 | carne 3, cuero 1, hueso 1 |
| Faisán | 0,08 | pradera | 1–3 | 2,5 | 4,0 | 1 | carne 1, pluma 3, huevo (50 %) |
| Cangrejo | 0,045 | playa (0–1,5 u sobre el mar) | 2–4 | 1,2 | 1,2 | 1 | carne 1, concha 1 |

- Si el jugador va despacio (< 1 u/s), la distancia de alerta es la
  mitad: acercarse caminando funciona.
- Cada individuo varía ±10 % de tamaño y un poco de tono por su semilla.

### 3.2 Dónde salen

- El mundo se parte en celdas cúbicas de **16 u**. Cada celda cerca del
  jugador (≤ 36 u) arma sus animales con `mixSeed(semilla, cx, cy, cz)`:
  0–2 grupos, especie según el hábitat del suelo en el centro de la
  celda. Fuera de 36 u la celda se olvida.
- **Cerca de una base** (fogata o lecho a < 20 u) la celda tiene 40 %
  de la probabilidad normal (§7.6: «cerca de tu base se acercan menos»).
- Tope: **24 animales activos**. Se cuentan desde los más cercanos.
- **Reaparecen**: un animal cazado vuelve a nacer en su celda a los
  **600 s** de edad del mundo (el reloj de la fase 3). Nunca se acaban.

### 3.3 Comportamiento (fórmulas, sin física)

- **Pasear**: camina hasta un punto cerca del sitio de su manada (o a ≤ 3 u
  de su casa si va solo), se detiene a comer (baja la cabeza) 6–14 s, y elige
  otro. Manada, beber, descanso y acecho: `fauna_por_planeta.md` §8.6.
- **Alerta**: si el jugador entra a la distancia de alerta, levanta la
  cabeza y lo mira 0,6 s; si sigue acercándose, **huye**.
- **Huir**: corre alejándose del jugador (con un zigzag en el conejo)
  hasta estar a 3× la distancia de alerta, y vuelve a pasear. Golpeado y
  vivo, huye siempre.
- El suelo se consulta a 5 Hz por animal (escalonado); entre consultas
  se interpola. Al agua no entran (salvo el cangrejo en la orilla).
- **Animación**: patas que siguen a su pie, quieto en el suelo mientras
  apoya (`fauna_por_planeta.md` §8.6); salto del conejo, cabeceo del faisán al caminar, pinzas del cangrejo y
  caminar de lado. Al morir se tumba y se encoge en 1,2 s.
- **Aparecer e irse**: escala de 0 a 1 en 0,8 s (nada de golpe).

### 3.4 Cazar

- **Hacha**: el golpe (mismo tajo de la fase 3) pega al animal más
  cercano delante del jugador, a ≤ 0,5 u del punto del golpe. Antes que
  a los árboles.
- **Puerta para la fase 6**: `WildlifeHits.hit(punto, radio, daño)`
  pega al animal más cercano a ese punto. El arco y la espada la llaman.
- Al morir, el botín va directo al inventario (lo que no cabe cae al
  suelo como objeto, igual que la fase 3) y sale un aviso: «Conejo:
  carne ×1, cuero ×1».

### 3.5 Trampas

- **Trampa**: palo 4, cuerda 2, piedra 2 (a mano). Se coloca como la
  fogata. Tope 30 por mundo.
- Pasados **240 s** de edad del mundo desde que se puso (480 s si hay
  una base a < 20 u), atrapa un animal chico (conejo, faisán o cangrejo
  según el lugar, elegido por semilla). Se ve el animal tumbado dentro.
- **E** sobre la trampa llena: recoges el botín y la trampa se rearma.
  Mantener E la desarma (como la fogata).

## 4. Pesca

### 4.1 Caña y lance

- **Caña de pesca**: palo 3, cuerda 2 (a mano). Se aprende al recoger
  cuerda. Herramienta en la mano.
- **Mantener clic** (o RT) carga el lance 1,2 s; **soltar** lanza. La
  boya vuela 0,5 s en arco hasta donde apunta la mira, con un alcance de
  **1,5 + 12,5 × carga** u (§4.2.7).
- Si cae en tierra: cartel «Cayó en tierra: apunta al agua» (§4.2.6). El
  lance sale hacia la mira de la cámara. Si cae en agua, flota en la
  superficie con un vaivén de olas (seno de 0,02 u, 1,3 Hz).

### 4.2 Minijuego: pelea por lados (`FishingMinigame.cs`)

**Rehecho el 2026-12-07** a pedido del dueño (aprobado en el pedido):
el minijuego de barra de Ecos se cambia por una **pelea por lados en
primera persona**, al estilo de los juegos de pesca de acción: ves al
pez, pica, tira hacia un lado y tú jalas al otro; cuando se cansa,
recoges; se recupera y vuelve a tirar, hasta sacarlo. No hay barra
abstracta: todo se lee en el agua (el pez, la boya, el sedal) y en una
guía chica junto a la mira.

**Fases**: lance → espera (el pez se ve llegar) → picada → pelea
(tirones y descansos que se repiten) → sacado o perdido.

#### 4.2.1 Ver al pez y la picada

| Número | Valor |
|---|---|
| Picada real | 2,5–7 s tras caer la boya (igual que antes). **Desde la pesca v3 (§4.2.15) la deciden los peces que se ven** |
| Señuelos antes de la picada | 0–3 (el pez toca la boya y la boya tiembla) |
| Ventana para clavar | 1,1 s |
| El pez aparece | 0,6 s tras caer la boya, con fundido de 0,8 s |
| Dónde nada | en círculos alrededor de la boya, de 1,2 u a 0,12 u de radio a lo largo de la espera, a 0,08 u bajo la superficie |
| Señuelo | el pez se lanza a la boya (radio 0,05 u) durante 0,25 s |

- La especie (y su tamaño) se tira **al caer la boya**, no al clavar:
  el pez que se ve es el que pica. Su largo en el agua es el del
  cardumen (`FishSchool.lengthOf`) × 2 esperando y × 2,75 peleando
  para que se lea desde la orilla (§4.2.5).
- Tirar durante un señuelo o antes de la picada pierde el pez
  («Tiraste antes de tiempo»). En la **picada** la boya se hunde, sale
  una salpicadura y el pez se sacude: clic para clavar.
- Los peces que saltan solos (§13.2) siguen siendo la señal de que hay
  peces cerca antes de lanzar.

#### 4.2.2 La pelea

Estado del pez: **tira** (nada hacia un lado, izquierda o derecha vista
desde ti) o **cansado** (quieto, se deja arrastrar). El pez tiene
**fuerza** (0–1) que baja mientras tira y, al llegar a 0, se cansa.

**Entrada** (un solo número, **jalar**, de −1 = izquierda a +1 =
derecha):

- **A / D** (o el stick izquierdo): −1 / +1 mientras se mantienen.
- **Mover el ratón** de lado: cada píxel suma 0,01 (100 px = jalar del
  todo) y vuelve solo a 0 con un ritmo de 2,5 por s; mientras peleas,
  el ratón no gira la cámara.
- Se suman y se recortan a ±1. Mientras peleas, el viajero no camina
  (A/D jalan, W/S no hacen nada).
- **Mantener clic** (o RT) = **recoger** el sedal.

Según **jalar × lado del pez** (el lado es +1 si nada a la derecha):

| Lo que haces | Condición | Fuerza del pez | El pez se aleja | Tensión objetivo |
|---|---|---|---|---|
| **Contrarrestar** (jalar al lado contrario) | ≤ −0,35 | baja 1 / *tirón* por s | 0,08·*d* u/s | 0,35 + 0,1·*d* |
| Nada (o poco) | entre −0,35 y 0,35 | no baja (§4.2.8) | 0,45·*d* u/s | 0,55 + 0,15·*d* |
| **Seguirlo** (jalar al mismo lado) | ≥ 0,35 | **sube** 0,25 / *tirón* por s | 0,9·*d* u/s | 0,15 |
| + **Recoger** mientras tira | clic mantenido | igual | igual; contrarrestando, **se acerca 0,5 u/s** (§4.2.8) | **+0,45** |
| Cansado, sin recoger | | — | 0 | 0,15 |
| Cansado, **recogiendo** | clic mantenido | — | **se acerca 2,0 u/s** (§4.2.8) | 0,35 |

- *d* es la dificultad por rareza: común 0,6 · raro 0,9 · épico 1,25 ·
  legendario 1,6 (los mismos de Ecos).
- *tirón* (s que dura una corrida contrarrestada a la perfección) =
  2,5 + 2,5·*d*: 4 s un común, 6,5 s el legendario.
- La **tensión** (0–1) va hacia su objetivo a 1,4 por s (no salta).
- **Cambio de lado**: mientras tira, el pez cambia de lado cada
  (2,2 − 0,6·*d*) a (3,4 − 0,8·*d*) s. **Avisa 0,45 s antes** (se
  sacude, salpica y la guía apunta ya al lado nuevo). Durante el aviso
  y **0,35 s después** del cambio, seguirlo cuenta como «nada»: puedes
  cambiar de lado con la guía, antes que el pez. Al clavar hay 0,6 s de
  gracia.
- **Cansado** dura 3,0 − 0,8·*d* s (2,5 s un común, 1,7 s el
  legendario) y el pez se queda quieto, de lado, arrastrado hacia ti.
- **Se recupera**: al acabar el descanso vuelve a tirar con fuerza
  0,8^*n* (*n* = descansos que lleva, nunca menos de 0,35) y un lado
  nuevo al azar. Cada tirón es más corto.
- **Nado de lado**: mientras tira se mueve hacia su lado a
  (0,5 + 0,3·*d*) u/s, sin pasar de ±(0,5 + 0,35·distancia) u; cansado
  vuelve despacio al centro (se alinea con el sedal).
- **Saltos**: mientras tira, salta cada 3–6 s (más seguido cuanto más
  raro: el intervalo se divide por 0,6 + 0,4·*d*). Salto de 0,6 s y
  0,15 + 0,1·*d* u de alto, con salpicadura al salir y al caer. Es solo
  para verlo (no cambia las reglas).

**Ganar y perder**:

- **Sacado**: el pez llega a **0,7 u** de ti. Va al inventario con su
  tamaño en el aviso.
- **Se rompe el sedal**: la tensión queda en 1 durante **0,4 s**
  seguidos («Se rompió el sedal»). Pasa si recoges mientras el pez tira
  sin contrarrestar, o si recoges contrarrestando un pez muy fuerte.
- **Se lleva el sedal**: el pez llega a la distancia del lance + 6 u
  (tope 20 u, §4.2.7) («Se llevó todo el sedal»). Pasa si lo sigues o no haces
  nada mucho rato.
- **Clic derecho** (o B) recoge la línea y suelta el pez en cualquier
  momento, sin aviso.

Cuentas de referencia: ver §4.2.8 (desde el 2026-12-08 la pelea es más
corta: común a 4 u ~6,5 s, legendario a 8 u ~35 s).

#### 4.2.3 Qué se ve (feedback de hacia dónde jalar)

- **En el agua**: el pez (las tres piezas del cardumen, con su color)
  nadando de lado bajo la superficie, con su sombra y su estela; el
  corcho pegado a su boca, medio hundido; el **sedal** de la punta de la
  caña al corcho, colgante cuando está flojo y recto cuando tira; un
  tramo bajo el agua del corcho al pez. Tamaños, sombra, estela y
  sedal: §4.2.5.
- **La caña** (1.ª persona) es la de la **mano derecha** de la vista de
  manos (`HandView`, la malla `held` de la caña): la mano la sigue
  sosteniendo y solo se gira el palo en el puño (`RodAim`, dominio, con
  resorte de 10/s). Con la línea afuera apunta al agua: **0,55 rad**
  sobre el adelante de la cámara y 0,12 rad hacia el centro de la
  pantalla; al cargar el lance sube hasta +0,5·carga (atrás, sin
  salirse de la vista); peleando sube +0,1 (+0,25 si
  recoges) y baja 0,3·tensión; se dobla **0,35 rad por unidad de
  jalar hacia ese lado** (jalar a la derecha = punta a la derecha) y
  tiembla ±0,03 rad con la tensión en rojo. Sin línea vuelve a la
  guardia de la mano (fundido de 8/s). El sedal sale de su punta.
- **Carrete**: un disco gris bajo el palo, junto al puño, con su
  manivela; gira al recoger (2 vueltas por u recogida; despacio si
  recoges con el pez tirando). La mano izquierda no se mueve (sigue con
  la antorcha o libre): girar el carrete con ella queda para cuando la
  vista de manos tenga una pose de «manivela» (§4.2.4, pregunta 6).
- Si las manos están escondidas (construyendo, menú de inicio), sale
  la caña suelta de antes frente a la cámara, con los mismos ángulos.
- **Guía junto a la mira** (`WildHudView`):
  - Flechas grandes al lado al que hay que jalar (« o »): **verdes** si
    ya contrarrestas, **naranjas** que laten si no. Durante el aviso del
    cambio de lado apuntan ya al lado nuevo y parpadean.
  - **Tensión**: arco bajo la mira, verde < 0,6, amarillo < 0,85, rojo
    después; en rojo tiembla.
  - **Distancia**: una línea fina con el pez entre ti (0,7 u) y el tope
    del sedal.
  - Pez **cansado**: «¡Recoge!» con el ícono del clic, latiendo.
- Aviso de abajo: tirando, «A/D o ratón: jala al otro lado»; cansado,
  «Mantén clic: recoge».
- Todo a **paso fijo** de 1/60 s en el dominio (`FishingMinigame.tick`
  acumula el tiempo); la vista solo interpola y dibuja.
- **Presupuesto**: sin draws nuevos (el pez, el sedal y las
  salpicaduras van en la tanda de peces, boya y línea de §10; las
  salpicaduras usan las 6 de los peces que saltan). Lógica: unos µs.

#### 4.2.5 Revisión tras la prueba del dueño (2026-12-08)

En la prueba se vio un hilo a la derecha y medio palo a la izquierda sin
conexión (la caña suelta vieja y la de la mano a la vez), el pez casi
no se veía y no se entendía lo de jalar al lado contrario. Se cambia:

1. **Una sola caña, la de la mano** (§4.2.3). En 1.ª persona la caña
   suelta solo sale si las manos están escondidas. Con la mano en
   (0,115; −0,124; 0,2) u de la cámara y la caña de 0,28 u, la punta
   queda dentro de la vista (a ~⅓ a la derecha del centro y un poco
   arriba) en todas las fases.
   - **Punta doblada**: de la punta de la caña salen 3 tramos de
     0,03 u (grosor 0,0025 → 0,0015 u) que se curvan hacia el sedal,
     en total **0,9·tensión** rad: se ve la caña doblarse hacia donde
     tira el pez. El sedal sale del final de la punta.
   - **Sedal**: curva colgante (catenaria aproximada con una parábola,
     14 tramos) que baja **0,025·largo·(1 − tensión)** en el medio
     (esperando, tensión 0). Grosor **máx(0,0012; 0,0009·distancia a
     la cámara)** u: se lee como una línea de ~1 px a cualquier
     distancia.
   - **Corcho**: abajo rojo (radio 0,022 u), arriba blanco (0,013 u) y
     un palito blanco de 0,02 u. A 5 u mide ~10 px.
2. **Lance animado**: al cargar la caña va atrás (sube); al soltar, un
   latigazo: la elevación baja a **reposo − 0,35** rad con la forma
   sen(π·t/0,45 s) y vuelve (el resorte va a 25/s al cargar y en el
   vuelo). El corcho vuela en parábola de alto **0,5 + 0,15·distancia**
   u en el tiempo de vuelo de siempre, con el sedal recto detrás.
   Suena un silbido al soltar (`whoosh`) y un «plop» al caer
   (`hitWet` suave).
3. **Picada clara**: el corcho se hunde **0,07 u** y tiembla, sale una
   salpicadura grande (1,0), suena un plop fuerte (`hitWet`, tono 1,4)
   y sobre la mira aparece **«¡Pica! ¡Clic!»** grande que parpadea
   (4 por s) mientras dura la ventana de 1,1 s. Cada señuelo suena un
   plop chico (ganancia 0,3).
4. **Pez visible al pelear**: el pez se dibuja **× 2,2** más grande que
   antes (largo = cardumen × 2,75) y con el lomo a 0,025 u bajo la
   superficie; encima, en el agua, una **sombra oscura** (elipse
   1,1 × 0,6 del largo, color #1d3440) que se lee aunque el agua
   refleje. Mientras tira deja una **estela en V**: dos líneas de
   espuma blanca desde la cabeza hacia atrás, abiertas ±25°, de
   0,35 + 0,1·*d* u, y una salpicadura chica cada 0,2 s. Cansado, sin
   estela. En la espera el pez se dibuja × 1,6 (cardumen × 2).
5. **Guía**: la barra de tensión bajo la mira se queda. Mientras tira,
   del lado al que hay que jalar van las flechas con la **tecla**
   («A» o «D») en una tecla dibujada; del otro lado, el pez chiquito
   con «tira». El aviso de abajo lo dice en palabras: «El pez tira a
   la derecha → jala a la izquierda (A)» (en el aviso de cambio, ya con
   el lado nuevo); cansado, «Se cansó: mantén clic para recoger».
6. **Al sacarlo**: el pez sale del agua y vuela en parábola (alto
   0,5 u) en **0,7 s** hasta **0,45 u delante de la cámara**, un poco
   abajo del centro (0,08 u), girando; se queda **1,3 s** coleteando
   y se desvanece en 0,3 s. Mientras se ve, un cartel bajo la mira:
   «¡Trucha! · 32 cm» (y la rareza si no es común). Suena el de
   recoger al llegar. Los tiempos y la curva están en
   `FishLanding` (dominio).
7. **3.ª persona**: la caña del cuerpo mide el doble (0,13 → 0,22 u
   del modelo) y, con la línea afuera, el brazo derecho se levanta
   adelante (hombro −1,0 − 0,4·(elevación − reposo) rad, codo
   −0,9 rad) y se abre al lado con el mismo `RodAim`: la caña apunta al
   agua y el sedal sale de su punta. El resto (corcho, pez, estela,
   guía, pez que vuela a la cámara) es igual.

Presupuesto: todo sigue en la tanda de peces, boya y línea (más piezas
en el mismo draw: ~40 en la pelea). Sin draws nuevos.

#### 4.2.6 Segunda prueba: apuntar el lance y avisos claros (2026-12-08)

En la segunda prueba (main bab2621) el lance salía hacia donde mira el
**cuerpo** (no la cámara): el sedal se iba a la izquierda, el corcho
caía fuera de la vista, la picada pasaba sin verse y volvía a «Mantén
clic» sin aviso; si caía en tierra el «Cayó en tierra» era un aviso chico
que no se notaba. Se cambia (`CastGuide`, dominio):

1. **El lance sale hacia la mira** (desde §4.2.7, hasta donde pega la
   mira): dirección = adelante de la
   **cámara** aplanado sobre el suelo (en 1.ª y 3.ª persona); si la
   cámara mira casi recto abajo (menos de 0,05 de largo aplanado), el
   adelante del cuerpo. Distancia igual que antes (1,5 + 4,5 × carga u
   desde el viajero).
2. **Marca de dónde caerá** (desde §4.2.7 se dibuja en el HUD, radio
   0,25 + 0,35·carga): mientras cargas, un **anillo** en la
   superficie en el punto donde caería el corcho con la carga de ahora.
   Radio **0,15 + 0,25·carga** u (crece al cargar), 24 tramos, grosor
   máx(0,004; 0,0015·distancia a la cámara) u y un punto al centro.
   **Celeste claro (#cfeefc) si cae en agua, rojo (#e04a3a) si cae en
   tierra.** Sobre el anillo, en el HUD, nada más: el color basta.
3. **Corcho grande**: rojo abajo y blanco arriba como antes, pero
   escalado **máx(1; 0,3·distancia a la cámara)**: a 6 u mide ~14 px.
   Al caer en agua sale un **anillo de agua** que se abre de 0,05 a
   0,6 u en 0,8 s y se desvanece; esperando, un anillo chico cada
   1,5 s (0,05 → 0,3 u) para encontrarlo.
4. **Avisos grandes sobre la mira** (cartel 2,5 s, el mismo de «¡Pica!»):
   - cae en tierra: **«Cayó en tierra: apunta al agua»** (rojo);
   - la picada pasa sin clavar: **«Se escapó… prueba otra vez»**;
   - si llegara a acabarse la espera sin picada (hoy siempre pica
     entre 2,5 y 7 s): **«Nada picó… prueba otra vez»**;
   - los demás finales (sedal roto, se lo llevó, tiraste antes) usan
     el mismo cartel con su texto.
5. **Picada**: el corcho se hunde, chapoteo grande, plop fuerte y el
   cartel **«¡Pica! ¡Clic!»** que parpadea. Durante la picada **los
   dos clics clavan** (el derecho, que en la espera recoge, en la
   picada también clava): no se pierde el pez por apretar el botón
   equivocado. El aviso de abajo: «¡Pica! Clic para clavar».

Presupuesto: anillos y corcho van en la misma tanda (≤ 50 piezas más en
la carga). Sin draws nuevos.

#### 4.2.7 Tercera prueba: lance a la mira, anillo en el HUD y orillas bajitas (2026-12-08)

En la prueba de 3c832e9 los avisos funcionaron, pero en un lago normal
no se podía pescar: el anillo no se veía (la hierba alta lo tapaba), el
lance a tope llegaba a 6 u y el agua estaba a ~6 u («Cayó en tierra»), y
al dar un paso en la orilla con agua por los tobillos ya decía «Pesca con
los pies en el suelo». Se cambia (`CastGuide`):

1. **El corcho cae donde apunta la mira.** Se lanza un rayo desde la
   cámara por su adelante (pasos de 0,25 u y 6 bisecciones contra la
   superficie). El **alcance** de la carga es **1,5 + 12,5·carga** u
   (tope 14 u, medidos en el suelo desde el viajero):
   - si el rayo pega dentro del alcance, cae ahí (nunca a menos de
     1,5 u: mirando a los pies, cae a 1,5 u en esa dirección);
   - si pega más lejos o no pega (mira al cielo o al horizonte), cae al
     alcance de la carga en la dirección de la mira aplanada.
   Así, mirando al lago y cargando, el anillo corre hacia la mira y se
   detiene en ella. La línea se recoge sola a más de 16 u (antes 9) y el
   tope del sedal en la pelea pasa de 12 a 20 u.
2. **Anillo en el HUD, encima de todo.** El anillo de §4.2.6 se dibuja
   en la pantalla (proyectado con la cámara, 24 puntos), no en el mundo:
   la hierba y el agua no lo tapan. Trazo de 4 px con borde oscuro de
   7 px, punto al centro; **celeste (#cfeefc) en agua, rojo (#e04a3a) en
   tierra**; radio en el mundo 0,25 + 0,35·carga u (se ve grande a 10 u).
3. **Pescar parado en agua bajita.** Se puede pescar a pie y tocando
   suelo aunque estés en el agua si la hondura (superficie − fondo bajo
   el viajero) es **≤ 0,12 u** (por debajo de la cintura). Más hondo
   (flotando) o nadando bajo el agua, no: «Pesca con los pies en el
   suelo».

#### 4.2.8 Cuarta prueba: pulido de la pelea y del HUD (2026-12-08)

La pesca anda de punta a punta (main 26b15b8, release). Quedaban:

1. **La barra de tensión tapaba el aviso de abajo.** El aviso
   (`PromptView`) va a 0,08 del alto de la pantalla bajo el centro; la
   barra de tensión va ahora **0,08·alto + 44 px·k** bajo el centro y
   el riel de distancia 22 px·k más abajo (k = escala del HUD). El
   aviso «El pez tira a la derecha → jala a la izquierda (A)» queda
   limpio encima.
2. **El pez que vuela a la cámara parecía piedra** (tres bultos casi
   redondos, color apagado). Ahora tiene una pose propia
   (`AnimalRig.trophyFishPose`, 13 piezas): cuerpo alto y delgado de
   perfil (0,09 × 0,19 × 0,42 del largo), cabeza, panza crema (color
   de la especie mezclado 60 % con #f4eedc), cola en horqueta que
   colea, aleta dorsal y pectorales más oscuras (30 % hacia #1a1c20),
   y ojos blancos con pupila. Cuerpo y panza con brillo **× 1,3**
   (`FishLanding.shade`).
3. **La pelea era larga** (un lenguado, que es **raro**, ~39 s
   contrarrestando bien). Se cambia:
   - **Recoger cansado: 2,0 u/s** (antes 1,0).
   - **Recoger mientras contrarrestas acerca 0,5 u/s** (antes no
     acercaba). La tensión sube +0,45 (queda en amarillo; con los
     raros y más, roza el rojo: es el riesgo).
   - **No hacer nada no cansa al pez** (antes bajaba 0,3 / *tirón* por
     s): sin contrarrestar el pez se aleja y se lleva el sedal en
     ~20–30 s, en vez de peleas sin fin (> 170 s con las teclas
     fallando).
   Cuentas medidas (contrarrestar perfecto y recoger cansado, sin
   recoger tirando): común a 4 u ~6,5 s, a 8 u ~12 s; raro a 8 u
   ~15 s; legendario a 8 u ~35 s. Con 0,35 s de reacción: raro a 8 u
   ~20 s. Recogiendo también mientras contrarrestas, ~15–30 % menos.
4. **El aviso «+1 Lenguado» tapaba los botones de abajo a la
   izquierda.** La pila de avisos de botín empieza 12 px encima de las
   barras y el equipo (`recursos.md` §8.2).

#### 4.2.9 Quinta prueba: «Muy lejos» y el aviso de abajo (2026-12-08)

Verificado en juego 7a9576c (barra, pelea de 26 s, botín, recetas).
Quedaba el lance desde una loma: la mira en medio del lago a más de
14 u, el anillo rojo en el pasto de la orilla y, al soltar, «Cayó en
tierra: apunta al agua» aunque sí apuntabas al agua.

1. **El rayo de la mira sigue más allá del alcance** (pasos de 1 u
   hasta 40 u en el suelo, 8 bisecciones) solo para saber **qué mira**.
   El corcho sigue cayendo al alcance de la carga (§4.2.7).
2. **Aviso mientras cargas**, en un cartel rojo sobre la mira (el
   anillo sigue rojo), y el mismo al soltar si cae en tierra:
   - la mira mira agua a **más de 14 u**: sin aviso (`ui.md` §12,
     2026-12-09: nada de «acércate»; antes, «Muy lejos: acércate al
     agua»);
   - la mira mira agua dentro de 14 u pero la carga no llega: **«Carga
     más para llegar al agua»**;
   - la mira mira tierra (o el cielo) y cae en tierra: «Cayó en tierra:
     apunta al agua».
   Si cae en agua, sin cartel.
3. **El aviso de abajo baja con la caña en la mano** (`ui.md` §6, zona
   D): de `Alignment(0, 0,16)` a `(0, 0,3)` con un deslizamiento corto,
   para no tapar el anillo de la mira. La barra de tensión y el riel de
   la pelea bajan con él (0,15·alto + 44 px·k bajo el centro).

#### 4.2.10 La tensión que se ve (2026-12-09, pedido del dueño)

«Cuando mueves la caña hacia un lado… se vea que hay tensión… cambias de
lado tú también… tu cámara.» Los controles no cambian; solo lo que se ve.
Números en `RodAim` (`RodAim.cs`), pruebas en `RodAimTest.cs`.

- **La caña cruza con peso**: peleando, el lado sigue un resorte con
  rebote (9 rad/s, amortiguación 0,45): al cambiar de lado pasa ~10–30 %
  de largo y vuelve. Inclinación a tope: 0,35 rad (como antes).
- **Arco y temblor**: la punta se dobla hacia el sedal 0,1 + 0,9 ×
  tensión (suavizada, 6/s); desde tensión 0,7 tiembla, hasta ±0,12 en el
  tope.
- **El sedal**: recto cuando el pez tira (corre: 0,45 + 0,55 × tensión) o
  cuando recoges (≥ 0,6; al pez cansado, 1); cuelga cuando descansa (0,5 ×
  tensión). Desde el 2026-12-13 es una cuerda (§4.2.14).
- **El cuerpo** (3.ª persona): el tronco gira hasta 0,35 rad e inclina
  hasta 0,12 rad hacia el lado al que jalas, × (0,4 + 0,6 × tensión), sin
  moverse del sitio.
- **La cámara** (1.ª y 3.ª): gira hasta ~4° (0,07 rad) e inclina ~3°
  (0,05 rad) hacia ese lado, con el mismo peso; la sigue en ~0,3 s y
  vuelve sola al centro al soltar. Canal propio (`FollowCamera.pullYaw`,
  `pullRoll`): no pisa la vista con peso del combate.
- **1.ª persona**: la caña de la mano usa el mismo resorte y el mismo
  doblez; los brazos la siguen como antes.
- **Montado**: lo mismo; la cámara y la caña no dependen de estar a pie.
  El tronco se gira igual sobre la silla.
- **Fotos** (las saca el orquestador): pelea con jalar a la izquierda, al
  centro y a la derecha, con tensión baja y alta.

#### 4.2.11 Pescar montado en una de agua (2026-12-09, pedido del dueño)

- **Cuándo**: montado en una criatura de agua (`MountKind.water`, la que
  bucea con el jinete), en la superficie, quieta o lenta (≤ 0,6 u/s): la
  caña sale y se lanza igual que a pie, con el mismo minijuego
  (`CastGuide.canFishMounted`).
- **La montura**: con la línea afuera sin tocar nada se queda (frena con
  su arrastre del agua) y se mece con su vaivén de siempre. Peleando, la
  entrada se la toma la pelea (no avanza).
- **Guardar**: avanzar (más de 0,9 u/s con la línea afuera; el margen es
  para el vaivén) o bucear (C) recoge la línea y guarda la caña, como
  salir del suelo a pie. Clic sin poder: «Quieta en la superficie para
  pescar».
- **La pose**: el brazo derecho y el tronco de la pesca (§4.2.10) se
  ponen sobre la pose a horcajadas de Criaturas (`criaturas.md` §7.3.7);
  las piernas no cambian.
- Las de tierra que vadean siguen con la regla de a pie (§4.2.7).

#### 4.2.12 La cámara de la pelea en las fotos de release (2026-12-10)

Fotos de `--foto-tension` en 7b04e9e: en 3.ª persona (1–6) la cámara
salía alta y lejos, sin el viajero ni la caña; en 1.ª (7–9) una losa
oscura tapaba la izquierda.

- **Qué era**: la orilla que eligía la foto estaba al pie de un
  barranco. Detrás del viajero (donde va la cámara de 3.ª) el terreno
  estaba más alto que la cámara, y `FollowCamera` la subía en vertical
  hasta el suelo de ahí: quedaba en la cima, lejos y alta, con el
  barranco tapando al viajero. La losa de 1.ª era la pared del barranco
  en sombra, con la espuma del agua en su pie (ni el ave ni el brazo).
- **La cámara** (sirve para todo el juego, no solo la pesca): si el ojo
  de 3.ª cae bajo el suelo, primero se acerca al viajero por la línea de
  vista (85 %, 70 %… hasta 25 % del camino) y solo si ni así hay lugar
  se sube como antes.
- **Sobre el hombro**: con la línea afuera en 3.ª persona la cámara se
  pone sobre el hombro derecho al 60 % (`FollowCamera.fishingShoulder`,
  el mismo de apuntar con el arco, §17.9 de `combate.md`): justo detrás,
  el cartel y la barra de la pelea tapaban el cuerpo y la caña.
- **La foto** busca una orilla suave: detrás (1–3 u) y a los lados
  (1,5 u) el suelo no pasa de 0,5 u sobre los pies; y deja la cámara
  con el acercamiento de siempre (antes alejaba al tope, × 2).

#### 4.2.4 Preguntas abiertas (con la recomendación tomada)

1. **¿Se puede caminar con la línea afuera?** Esperando sí (como
   antes: lejos de 9 u se recoge sola). **Peleando, no**: A/D jalan.
2. **¿La cámara sigue al pez?** No por ahora: el ratón jala y la
   cámara queda quieta mirando adonde lanzaste. Si en la prueba el pez
   se sale de la vista, se suma un giro suave de la cámara hacia él.
3. **¿Los saltos piden algo (bajar la caña)?** No: son para verlo.
   Una regla más es para después si la pelea se siente simple.
4. **¿Coop?** Sigue local (§2.3). El estado del minijuego es de cada
   máquina y no se guarda (se pierde al salir, como antes).
5. **¿Mando?** A/D = stick izquierdo, recoger = RT, soltar = B. El
   stick derecho no jala (mueve la cámara, que igual queda quieta).
6. **¿La mano izquierda gira el carrete?** Por ahora no: la manivela
   gira sola. Pide una pose nueva en `HandView` (la izquierda sobre el
   carrete mientras `reeling`); se suma con el próximo cambio de la
   vista de manos, sin tocar la pesca (la manivela ya está en
   `WildView.reel`).

#### 4.2.13 La caña que se lee peleando montado (2026-12-11)

En la foto de la pelea montada (`--foto-tension` 10) la caña casi no se
veía. La cámara de la criatura va más lejos y la caña, a la altura de a
pie, quedaba detrás del jinete visto desde atrás. El sedal, de un
píxel, no se leía sobre el agua.

- **La caña alta**: montado, el hombro sube
  `CastGuide.mountedLift` = 0,6 rad más. La caña queda sobre la cabeza.
- **Más gruesos**: sedal y punta doblada × `mountedLine` = 1,8.
- **La cámara sobre el hombro, entera**: `fishingShoulder` =
  `mountedShoulder` = 1,0 (a pie 0,6).
- Medido en `--foto-tension` 10 (`tension_v5`): hombro 1,60 rad (antes
  1,02), punta a 0,50 u del jinete. El sedal se lee de la mano al corcho,
  con el jinete a un lado del cuadro.

#### 4.2.14 El sedal como cuerda (2026-12-13, TABLERO 15)

«Que cuelgue flojo con su curva y se tense recto cuando el pez jala o
cuando lo recoges cansado. Que la tensión se note.» Antes era una parábola
de 0,04 × largo: casi no se veía. Ahora es una cuerda de verdad
(`FishingLine`, `FishingLine.cs`; pruebas en `FishingLineTest.cs`).

- **Cuerda**: 24 tramos con peso (Verlet a paso fijo de 1/120 s, nunca
  atado al cuadro), 8 vueltas para los largos, frenado 4 % por paso,
  gravedad 2,6 u/s² (liviana). Atada a la punta doblada de la caña y al
  corcho; mientras vuela el corcho va recta.
- **Largo**: la distancia × (1 + holgura); la holgura va de 0,1 (tenso
  0) a 0,002 (tenso 1) con (1 − tenso)². Por encima de 0,9 se endereza
  del todo (con pocas vueltas quedaba panza).
- **Flota**: lo que toca el agua (o la orilla) se queda 4 mm encima,
  sobre las olas de verdad (`surfaceRadius`, una vez por punto y cuadro).
  Con el radio del corcho para todo, el agua que sube la tapaba a
  pedazos y se veía quebrada. El suelo bajo la cuerda se alisa (2
  pasadas de 1-2-1): sobre la orilla facetada copiaba cada faceta en
  zigzag. Probé rigidez (cada punto hacia el medio de sus vecinos): no
  alisaba y le quitaba la curva; quedó afuera.
- **La tensión se nota**: desde tenso 0,75 vibra de lado, una onda que
  corre por la cuerda (hasta 6 mm, 0 en las puntas); sobre 0,85 de
  tensión se pone rojiza como antes. Recoger al pez cansado lo trae recto
  del todo (tenso 1).
- La caña, el cuerpo y la cámara no cambian (§4.2.10).
- **Fotos**: `--foto-tension` tiene la vista `0_sedal_flojo` (pez
  cansado, tensión 0,1) y anota cuánto cuelga en cada vista: 0,1–0,3 u
  con poca tensión y 3–5 mm a tope (sedal_v3, 2026-12-13).

#### 4.2.15 Pesca v3: hilo tenso, pican los que se ven y población por lugar (2026-12-15)

Prueba del dueño con la 0.5.4. Primero: «cuando el pez jala a izquierda
o derecha, el hilo no se ve tenso». Segundo: «me gusta que si hay viento
y sobra hilo se mueva con el viento», pero «un poco exagerado». Tercero:
«aparece una sombra de la nada que siempre pica. Siempre». Y si sacas
todos los peces de un laguito, que se acaben y vuelvan con el tiempo,
con los peces de ese lugar.

**Propuesta (números tomados).** El sedal va recto mientras el pez tira:
el pez corriendo pide tenso 0,92 + 0,08 × tensión (antes
0,45 + 0,55 × tensión, que con poca tensión colgaba ~0,4 u). Flojo, el
sedal es fino y pesado: una sola curva por gravedad con la flecha topada
(8 % de la distancia, a lo sumo 0,6 u). El carrete recoge lo que sobra
(nunca más del 10 %) y el viento apenas lo mece (a lo sumo 8 cm, lento).
El pez de la pelea solo nada por agua de verdad. Los peces son una
**población por celda de 16 u** (la grilla de la fauna): el tope es 4 en
agua dulce, 5 en bahía, 6 en mar y 3 en mar hondo, × la parte de la
celda que es agua (16 muestras), con mínimo 1 si hay agua. Cada pez es
fijo: especie, tamaño y casa salen de la semilla, la celda y su ranura,
con las especies del agua de ahí (§4.3). Un pez sacado vuelve a los
**480 s** de edad del mundo, ± 25 % por pez: un laguito de 4 se llena de
a uno en ~8–10 min. Picar: los peces que se ven a ≤ 4 u del corcho lo
notan, se acercan y uno pica. Sin peces cerca no pica nada.

- **Hilo tenso** (`RodAim.tautTarget`): con el pez corriendo (tire,
  contrarrestes o no hagas nada), tenso 0,92 + 0,08·tensión. Así entra
  siempre en el tramo que endereza (> 0,9, §4.2.14) y va recto de la punta
  al corcho. Cansado sin recoger, sigue flojo (0,5·tensión). Recoger, igual
  que antes. La vibración de lado sigue a la **tensión del minijuego**
  (desde 0,75), no a lo tenso. Si no, temblaría siempre que el pez tira.
- **Curva del sedal flojo** (`FishingLine`, segunda vuelta del 15/12 tras
  «está muy exagerado… parece papel volando»): ya no es una cadena de
  partículas que flamea. Es una parábola entre la punta y el corcho, hacia
  abajo de través a la recta, cuya flecha sale del hilo que sobra:
  *f* = √(3·*d*·sobra / 8) (largo de una parábola ≈ *d* + 8*f*²/3*d*).
  - Tope de la flecha: 8 % de la distancia y nunca más de 0,6 u. En reposo,
    el carrete deja el 60 % del tope (a 5 u, 0,24 u; lejos, 0,36 u).
  - Lo que sobra nunca pasa del 10 % de la distancia. Si el corcho se
    acerca, sobra hilo; si se aleja, se gasta lo que sobraba. El carrete
    recoge el sobrante con freno (1,2 /s): en ~2 s vuelve al reposo.
  - Viento: de lado a la recta, a lo sumo 0,08 u × fuerza × (1 − tenso)²
    en el medio (`windMax`). Sigue al viento despacio (0,8 /s) y va y viene
    un 30 % cada 2,4 s: una sola curva, sin ondas a lo largo. Con viento 1
    o en calma se ve casi igual (≤ 0,1 u de diferencia, prueba).
  - Lo que queda bajo el agua o el suelo se apoya encima. Tenso, la
    flecha es 0 y va recto. La vibración sigue a la tensión del minijuego
    (desde 0,75), no a lo tenso.
  - `--sedal-viejo` dibuja la cadena de antes (Verlet, 4 % de frenado,
    10 % de sobra), solo para comparar en fotos.
- **Olas** (`waveFollow`): lo que flota sigue a las olas con retraso
  (2 /s): en la bahía se mece la mitad que el agua y no copia cada ola
  mientras el corcho sigue quieto. Puede quedar unos cm bajo una cresta.
- **El pez de la pelea solo por agua** (`FishingMinigame.canSwim`): la
  vista dice si el pez cabe en (distancia, corrimiento), con agua y al
  menos su alto de hondo (máx(0,12; 0,3 × largo) u). Antes, cerca de la
  orilla, cuando el tirón apuntaba a tierra, nadaba a través del suelo.
  - Antes de ir de lado mira cuánta agua tiene hacia ese lado, de a
    0,25 u hasta 2 u. Si le quedan menos de 0,6 u, cambia al otro lado
    y tira largo hacia el agua abierta (+3 s); recién después vuelve a
    alternar. El cambio de lado programado solo ocurre si del otro lado
    hay agua: el ritmo se ajusta a la forma del agua.
  - Sin salida a ningún lado (poza chica o rincón: `cornered`), no va de
    lado ni se aleja: tira hacia el jugador (0,2 u/s).
  - Al final de cada paso, si quedó en tierra y venía del agua, vuelve.
    Acercarse al jugador siempre se puede: así se lo saca a la orilla.
  - Prueba: pegado a una orilla, 200 tirones con jalones al azar, nunca
    pisa tierra.
- **Población** (`FishStock`, `FishStock.cs`):
  - Celda de 16 u (`SurfaceGrid`). 16 muestras (4 × 4, cada ~4 u: un
    laguito de unas pocas u cae en alguna); cuentan las que son agua con
    ≥ 0,5 u de hondo.
  - Tope: agua dulce 4 · bahía 5 · mar 6 · mar hondo 3, × muestras de
    agua / 16, redondeado arriba (mínimo 1 si hay agua). El agua de la
    celda la da la muestra más honda.
  - Cada ranura es un pez fijo: id estable (bit 40 + celda + ranura, sin
    chocar con los animales), casa en una muestra de agua, especie y
    tamaño con `FishCatalog.roll` y la semilla. «Cada bioma tiene sus
    peces»: los del agua de ahí (río y lago, bahía, mar, mar hondo).
  - Los de noche (pez luna, pez farol) solo se ven y pican de noche; de
    día están en el fondo.
  - Sacado: `WildState.kill(id, edad + 480 × (0,75 + 0,5·azar del id))`,
    como la caza. Los otros peces de la celda siguen ahí.
  - El lance cargado ya no cambia la rareza (§4.3): pica uno de los que
    ves.
- **Peces a la vista** (`FishShadows`, reemplaza §13.2.1 en lo que
  choca): son los de la población a ≤ 20 u del jugador, los 10 más
  cerca. Entran con fundido y se van lejos de 26 u. Su largo es el del
  pez, como al esperar (`lengthOf(cm)` × 2,5, entre 0,12 y 0,5 u). Su
  color es la sombra oscura con un 25 % del color de la especie.
  Deambulan a ≤ 2,5 u de su casa como antes, ahora en toda agua (también
  mar). Si un pato «se come» uno, solo se esconde 60 s. El pato es de
  cada máquina, y la población es la misma para todos.
- **Picada** (`BaitWatch`, `BaitWatch.cs`):
  - Al caer el corcho, cada pez a la vista a ≤ **4 u** lo nota tras
    0,4 + 0,5·*d* + 0–1,5 s (*d* = distancia). Con 25 % no le interesa y
    lo vuelve a pensar a los 4 s.
  - El que lo nota va al corcho a 0,45 u/s. Al llegar a 0,35 u da vueltas
    y hace 0–3 señuelos (el corcho tiembla, cada 0,6–1,6 s) y pica. Uno a
    la vez: el primero que llega es el que pica. Los demás rondan a
    0,6–1,2 u, y si ese se va, se acerca el siguiente.
  - Sin peces a ≤ 4 u, no pica nada. Si en 12 s ninguno lo nota, sale el
    aviso «No hay peces cerca del corcho» (una vez por lance).
  - Si se pierde (antes de tiempo, tarde o en la pelea), el pez huye 2 u
    rápido y no vuelve a picar por 30 s. El que pica pasa a ser el de la
    pelea (`fishing.fish`). Si se saca, sale de la población.
  - El ritmo cambia solo: depende de dónde están, de cuántos hay, del
    25 % y de los señuelos. Nunca hay un tiempo fijo.
- **Coop**: la población sale de la semilla (igual en todas las
  máquinas). Lo sacado va a `fauna.json` (`muertos`) y por `f8caza`, como
  la caza. Al entrar, el anfitrión manda `f8mundo` y solo él guarda: el
  anfitrión decide. Quién se acerca y pica es de cada jugador (el
  minijuego es local, §2.3).
- **Fotos** (`--foto-tension`). El viajero, en una orilla con los pies en
  seco: al menos 0,15 u sobre el agua y con tierra detrás y a los lados.
  Antes salía una lengua de arena a ras del mar, con agua detrás; las
  olas la tapaban y parecía parado sobre el agua. Cada foto espera 0,6 s
  antes de la vista siguiente (la captura llega tarde). Las fotos:
  - `p3_tenso_de_lado`: el pez tira a la derecha con tensión 0,4; el
    sedal va recto.
  - `p3_flojo_con_viento`: el pez está cansado y hay viento 0,7.
  - `p3_pez_cerca_orilla`: el pez empieza a ≤ 0,75 u de la orilla (de
    lado o hacia atrás) y pelea solo. Se anota si en toda la pelea pisó
    tierra alguna vez.
  - `p3_flojo_corto` y `p3_flojo_largo_calma` / `_viento`: esperando,
    con un lance corto y uno largo; el largo, en calma y con viento 1.
  - `p3_pez_al_cebo`: un pez de la población va al corcho. Si a los 20 s
    no fue ninguno, acerca uno a 2,5 u y lo anota. Después lo deja picar
    solo.
  - `--sedal-viejo` dibuja el sedal de antes, para comparar.
- **Medido** (release, `--foto-tension`; carpeta `pesca_v3/`):
  - La orilla: los pies a 0,2 u sobre el agua, en tierra (antes, en una
    lengua de arena a ras del mar).
  - Peleando con poca tensión (0,25), el sedal colgaba 0,31 u (izquierda) y
    0,11 u (centro). Ahora cuelga ≤ 1 mm, también con el pez tirando de
    lado con tensión 0,4.
  - Esperando, la flecha es 0,08–0,12 u con un lance corto (2,3 u) y
    0,32 u con uno largo (6,9 u). Sobran 1–4 cm de hilo. Con viento 1,0 el
    medio del sedal se corre 1–2,6 cm de lado en 4 s; en calma no se
    mueve. Antes el sobrante esperando se mecía 20–30 cm.
  - Pelea: en 2304 cuadros, el pez nunca pisó tierra. Empezando a 2 u, al
    lado de la orilla del jugador, se fue nadando hacia el agua abierta.
  - Picada: con un pez a la vista cerca del corcho, lo notó, fue (a ~1 u a
    los 14–17 s) y picó solo 5–7 s después: una sardina de 13 cm de la
    población. Cuando no había peces a ≤ 4 u, no picó nada.

### 4.3 Peces (`FishCatalog.cs`)

| Pez | Agua | Rareza | cm | Nota |
|---|---|---|---|---|
| Trucha | río y lago | común | 20–45 | |
| Carpa dorada | río y lago | raro | 30–70 | |
| Pez luna de río | río y lago | épico | 15–30 | solo de noche |
| Sardina | bahía | común | 12–22 | |
| Lenguado | bahía | raro | 25–50 | |
| Caballa | mar | común | 25–45 | |
| Atún real | mar | raro | 80–200 | |
| Pez farol | mar hondo | épico | 30–60 | solo de noche |
| Pez dragón | mar hondo | legendario | 120–260 | |

- El agua sale del lugar de la boya: **río y lago** si la superficie
  está > 1 u sobre el mar; **bahía** si el fondo está a ≤ 6 u;
  **mar** ≤ 25 u; **mar hondo** más.
- Rareza: pesos 70 / 22 / 7 / 1 entre los peces de esa agua (y de esa
  hora); el lance cargado al máximo suma 30 % a los no comunes (como el
  `distanceBonus` de Ecos). Si el agua no tiene de esa rareza, baja a la
  siguiente que haya. Desde la pesca v3 (§4.2.15) esto arma la población
  de cada lugar y el lance ya no suma rareza: pica uno de los que se ven.
- Cada pez es un objeto propio (`pez_<id>`), apila 20. Crudo se puede
  comer (no hace nada) o dar a una criatura (§2.8).

## 5. Buceo con peces

### 5.1 Cardúmenes

- Bajo el agua (modo buceo del vuelo), las celdas de **16 u** con agua
  de ≥ 2 u de hondo tienen 0–2 cardúmenes de **6–10** peces de su agua
  (comunes y raros; los épicos y el legendario solo se pescan).
- **Boids** simples: separación, alineación, cohesión, volver a casa
  (≤ 4 u) y huir del jugador si nada rápido (> 2,5 u/s) a < 1,5 u. Se
  actualizan solo con el jugador bajo el agua y a < 30 u. Tope 40 peces.
- Cuerpo: tres piezas (cabeza, cuerpo, cola) que ondulan con un seno a
  lo largo (la cola más), más fuerte al nadar rápido.

### 5.2 Agarrar (2026-12-09, pedido del dueño)

El aviso «E  Agarrar un pez» salía con solo estar en modo buceo, aunque
no hubiera ningún cardumen cerca (el dueño lo vio sin ver ningún pez).
Ahora el aviso y la E piden lo mismo: **un pez a mano**.

- **Pez a mano**: el más cercano a **≤ 0,5 u** de un punto **0,25 u
  delante de los ojos** (la cámara, hacia donde miras), dentro de **50°**
  de la mirada y ya visible (su fundido ≥ 0,5).
- Con un pez a mano y nadando despacio (≤ 2,5 u/s): aviso
  **«E  Agarrar <nombre>»** (p. ej. «E  Agarrar trucha»). E lo agarra
  (va al inventario).
- Con un pez a mano pero yendo rápido: **«Nada despacio para
  agarrarlo»**. Si el cardumen está disperso (se asustó), no hay pez a
  mano.
- **Sin pez a mano: ningún aviso**, y la E no dice nada.
- Un pez agarrado reaparece en su cardumen a los 300 s.

### 5.3 Oxígeno (2026-12-09, reemplaza el aliento sin daño)

- **30 s** de oxígeno (60 s con la sopa del pescador). Baja **solo con
  la cabeza bajo el agua**, es decir, buceando (`MotionMode.diving`).
  Nadando en la superficie (§5.4) no baja.
- Fuera del buceo se **llena en 3 s**.
- **Montado no baja**: en el ave o en cualquier criatura
  (`WorldGame.onCreature`). La burbuja de aire de las buceadoras es cosa
  de `criaturas.md`; la barra de oxígeno queda llena y no se ve.
- **Al acabarse**: ya no te sube solo. Pierdes **4 de vida por segundo**
  (de 100: 25 s de llena a nada), sin sacudida ni pantalla roja, y la
  vida no se recupera mientras dure. Si llega a 0, reapareces como
  siempre (fogata o cama, sin perder nada, `loop_criaturas.md` §14.1).
  Al volver a tener oxígeno, deja de doler.
- **Barra** (estilo de las barras de vida, `combate.md` §4.1.1, que son
  las de `ui.md`):
  - 160 × 8 px × escala, redondeada, **centrada 46 px × escala sobre la
    mira**.
  - Pista oscura (45 %), borde oscuro de 1,2 px y relleno **celeste**
    `#7FD3F0`. Bajo 25 % late de celeste a teja `#E07A3A` (1,5 Hz).
  - A la izquierda, una burbujita (círculo celeste con brillo) como
    ícono.
  - Aparece con fundido al empezar a bajar y se va 1 s después de
    llenarse. Reemplaza el arco de burbujas.

### 5.4 Nadar a pie (2026-12-09, pedido del dueño)

Antes el viajero nadaba con el centro 0,12 u **sobre** el agua, como
parado en ella: se veía flotando encima, casi seco y con las piernas
arriba (la pose de nado lo echaba 63° adelante).

- **Hundido hasta el pecho**: en agua honda, los pies van **0,30 u bajo
  la superficie** (`FlightTuning.swimDepth`). La línea del agua queda a
  la altura del pecho; la cabeza y los hombros, fuera, con los ojos
  ~0,14 u sobre el agua.
- **Vadear**: si el agua tiene menos de 0,30 u de hondo, caminas por el
  fondo. Al hacerse honda, empiezas a flotar. Desde el 2026-12-15, con
  tres estados e histéresis (§5.4.2).
- **Sin saltos**: entre caminar por el fondo y flotar, la altura sigue
  un resorte de 8/s. Al caer al agua, baja suave desde la superficie.
- `FlightState.afloat`: flota (los pies no tocan el fondo). Viaja por
  red con `inWater` en el mismo byte (bit 2).
- **Pose** (solo con `afloat`): la de §5.4.1. Vadeando, la de caminar.
- Solo el viajero a pie: las monturas (sus `FlightTuning` de
  `MountTuning.cs`) y el ave siguen igual. Lo enciende
  `FlightTuning.traveler` (`swimDepth` 0,30 y `freeSwim`).

### 5.4.2 Caminar, vadear y nadar (2026-12-15, pedido del dueño)

Prueba del dueño: «en agua poco honda da saltitos y guarda el arma, pero
no nada». Había dos causas:

- Cualquier agua, aun a los tobillos, contaba como «en el agua». Con eso
  se apagaban la barra y las herramientas.
- Flotar o no lo decidía una sola muestra de hondura por cuadro. En una
  orilla despareja `afloat` cambiaba sin parar: el viajero subía y bajaba
  (los saltitos) y guardaba y sacaba el arma.

**Tres estados según la hondura bajo los pies** (`WaterStance`,
`WadeStance.cs`). El cuerpo mide ~0,49 u: la rodilla está a 0,10 u
del suelo y el pecho a 0,30 u.

| Estado | Hondura | Cómo va |
|---|---|---|
| Caminar | bajo la rodilla | como en seco (× 0,9) |
| Vadear | de la rodilla al pecho | por el fondo, × 0,7; arma en la mano, puede pelear |
| Nadar | sobre el pecho | flota (§5.4), × 0,55; recién ahí guarda el arma |

- **Histéresis**: se entra a vadear con más de 0,11 u y se sale con menos
  de 0,08 u; a nadar con más de 0,32 u y se sale con menos de 0,26 u.
- **Tiempo mínimo**: 0,5 s en cada estado antes de cambiar.
- **Hondura de verdad**: el promedio de cinco muestras del fondo (bajo
  los pies y a 0,08 u adelante, atrás y a los lados), suavizado a 3 /s.
- **Agua honda de golpe** (> 0,6 u, al caer o meterse): nada en el acto,
  sin esperar al suavizado. Si no, bajaba al fondo y volvía a subir.
- `afloat` es «nadar». Antes era «el agua pasa la altura de flotar» en
  cada cuadro. Al salir de un buceo a la superficie, nada.
- **De pie vadeando**: la barra, las herramientas, la espada y las
  interacciones siguen como en seco. Lo que se pone en el suelo (fogata,
  semillas, piezas) sigue pidiendo tierra seca.
- Brazadas (`audio.md` §10.11) solo nadando. El HUD de depuración dice
  «Vadeando».
- Solo el viajero a pie (`FlightTuning.freeSwim`). Las monturas
  siguen igual.
- **Pruebas** (`WadeStanceTest.cs`):
  - los tres estados y la histéresis;
  - el tiempo mínimo;
  - vadeando, por el fondo y × 0,7;
  - al caer en agua honda, nada sin tocar el fondo;
  - en un fondo en serrucho (± 6–8 cm cada 0,4 u) justo en el borde
    rodilla/vadeo y en el borde vadeo/nado, caminando 8 s no cambia de
    estado ni de flotar;
  - entrando por una rampa con serrucho, cambia una sola vez por borde.
- **Fotos** (`--foto-vadeo <carpeta>`): busca una costa de mar que baje de
  a poco y pone al viajero con la espada en la playa a ras del mar, con el
  agua al tobillo, a la rodilla, a la cintura y nadando. Las fotos son de
  costado, a la altura de las piernas. Después camina del seco al hondo y
  vuelve, anotando cada cambio de estado.

### 5.5 Bucear a pie (2026-12-09, pedido del dueño)

- **Sumergirse**: flotando (§5.4), en agua de al menos **0,9 u** de
  hondo (`diveMinDepth`, 0,6 u bajo los pies), **mantener C** (la tecla de agacharse, que en el agua no
  agacha; como montado, `mount.md` §18.4) te sumerge. Pasas a
  `MotionMode.diving` y bajas a 0,6 u/s.
- **Nado libre en 3D** (`FlightTuning.freeSwim`):
  - W/S/A/D en relación a la cámara, **incluida la mirada arriba o
    abajo**: W mirando al fondo baja, mirando arriba sube.
  - **C baja** y **Espacio sube** (1 u/s cada uno, sumados a lo demás).
  - Rapidez **1,4 u/s**, **2,2 u/s con Shift**. La velocidad sigue a la
    pedida con un resorte de **3/s** (inercia de agua).
  - Sin teclas, **subes despacio** (0,15 u/s): flotas.
  - El cuerpo gira hacia la parte horizontal de donde nadas (como al
    caminar). `pitchAngle` queda en 0, porque la cámara lo sigue fuera
    del suelo y nadar hacia donde miras se volvería un círculo. La pose
    (§5.4.1) va horizontal e inclinada según la velocidad.
- No atraviesa el fondo. **Al llegar a la superficie vuelves a flotar**
  (§5.4), aunque subas rápido: a pie no sales disparado del agua. Si
  llegas a una orilla que sale del agua, quedas de pie en ella.
- **Bajo el agua**: la niebla turquesa de `water.md` §6, cuando la
  cámara está bajo la superficie con olas. Ya existía. Al hundirse hasta
  el pecho, la cámara queda arriba; buceando, abajo.
- La pose de buceo está en §5.4.1.
- La física la prueba `SwimDiveTest.cs` (§11).

### 5.6 Bucear montado, que se entienda (2026-12-13, TABLERO 3)

Pedido: «que se pueda bucear montado en una criatura acuática y que eso
quede claro en el juego». Bucear ya funcionaba: con una de agua, mantener
C en la superficie bucea con el jinete encima (`criaturas.md` §18.1,
`mount.md` §18.4), con la burbuja de aire (§18.6) y sin gastar oxígeno.
Lo que faltaba es que se supiera. Ahora lo dice la pantalla, abajo, con
el mismo aviso de «E  Agarrar» (`DiveHint`, `DiveHint.cs`):

- **Flotando** montado en una de agua: «Mantén C  Bucear con tu
  criatura», hasta que buceas 3 veces en la partida.
- **Al hundirte**: los primeros 5 s de esos buceos, «Suelta C: sube sola
  · Espacio  Brazada».
- **La primera vez** que te hundes montado, un aviso arriba: «Tu
  criatura te envuelve en una burbuja: respiras bajo el agua».
- La pesca y el pez a mano van primero: si hay caña o pez, ese aviso.
- La ficha de la criatura ya decía «Te lleva nadando y buceando;
  respiras montado» (`CompanionSheet.cs`); no cambia.
- No toca `WorldPage.cs` (el cartel de controles del ave): el aviso
  va por `camp.prompt`, como los de la pesca.
- **Pruebas**: `DiveHintTest.cs` (flotando lo dice; a pie, en tierra
  o en una que no bucea, nada; el aire una sola vez; tras 3 buceos ya no).
  Foto: `--foto-tension` `12_montado_avanza` y `13_montado_buceando`.

### 5.4.1 La animación de nadar (2026-12-09, pedido del dueño)

El dueño: «se ve horrible nadar». Antes la pose era una brazada de pecho
quieta al frente y una patada que asomaba. Ahora es procedural, en
`SwimPose` (`src/Features/Player/Domain/SwimPose.cs`, Dart puro, probada
con cinemática directa). Referencia: el nado legible y tranquilo de los
juegos chill (aventura abierta, *Sky*), sin copiar ninguna animación.

- **Quieto en la superficie** (pataleo): casi derecho (~5°), piernas en
  bicicleta lenta, las manos remando abiertas **bajo el agua**. El agua
  al pecho, los hombros fuera.
- **Avanzando: crol.** El cuerpo se inclina hasta **0,7 rad (~40°)** a
  1,2 u/s (`SwimPose.surfaceLean`; la mezcla entre pataleo y crol
  va de 0,12 a 0,55 de la rapidez).
  - Cada brazo, media vuelta detrás del otro: **tira bajo el agua** de
    adelante a la cadera (codo apenas doblado) y **vuelve por fuera**: sale
    por el costado, alto, con el codo abierto hacia arriba, y recién al
    final va adelante (si avanzara antes, el cuerpo inclinado lo metería
    al agua). Las manos salen del agua ~¼ de la brazada, hasta ~8 cm.
  - El tronco **rueda** 0,32 rad hacia el brazo que tira (sube el hombro
    del que vuelve).
  - **Patada corta**, tres golpes por brazada; los pies quedan siempre a
    más de 0,03 u bajo el agua (a toda velocidad, a 0,14 u o más).
  - La cabeza se echa atrás 0,65 de lo que se inclina el cuerpo: mira
    adelante y queda fuera del agua.
  - Ritmo: 0,75 brazadas/s quieto, hasta 0,85 a toda velocidad.
  - **Salpicadura en cada mano que entra al agua**
    (`TravelerModel.handSplashes`, anillo con gotas de fuerza 0,22).
- **Bajo el agua: horizontal.** Quieto, ~11° con la cabeza arriba (antes,
  quieto y flotando hacia arriba, quedaba casi vertical). Avanzando,
  horizontal e inclinado hasta 0,7 rad hacia donde sube o baja.
  **Braza** con deslizamiento: abre los brazos, los lleva a la cadera,
  vuelve adelante pegados al cuerpo y desliza; la patada de rana recoge
  las piernas mientras los brazos vuelven y patea al deslizar. Quieto,
  rema suave con las piernas aleteando. Montado en una criatura que
  bucea, la pose de montar (brazos adelante), como antes.
- **Entrar y salir**: el chapuzón de `water.md` §11.2 también al
  sumergirse y al volver a la superficie (antes solo al entrar o salir
  del agua caminando o cayendo). Bajo el agua no hay estela arriba.
- **Manos libres**: nadando o buceando a pie no se lleva nada en la mano
  (herramienta, arma, balde ni antorcha), ni en 1.ª ni en 3.ª persona.
  En las fotos de `--foto-nado` el hacha iba estirada al frente buceando y
  en 1.ª tapaba la vista (y el pez a mano). Al salir del agua vuelve sola.
- **Cámara** (`FollowCamera`): nadando en la superficie, los ojos en
  1.ª persona quedan al menos **0,24 u sobre el agua**
  (`swimEyeClear`) y en 3.ª al menos 0,6 u. Antes, con la cabeza baja
  del crol, los ojos quedaban en la línea del agua: media vista
  adentro y, con olas, entraba y salía de la niebla turquesa.

## 6. Cocina (aprobado por el dueño el 2026-12-13)

Cocinar es una acción física, como pescar: nada de recetas en un menú.
Los platos **no se fabrican** en el panel de crafteo (solo la olla).
Todo pasa en la fogata, a pie y a < 0,42 u de ella. Cada fogata tiene
lugar para **una** cosa: un palo o la olla.

### 6.1 Platos

| Plato | Cómo | Ingredientes | Jugador | Criatura (montura o compañera) |
|---|---|---|---|---|
| Pescado asado | palo | pez ×1 | vida 2× más rápido, 180 s | estamina +25 %, 180 s |
| Brocheta de caza | palo | carne ×1 | vida 2× más rápido, 180 s | fuerza +15 %, 180 s |
| Sopa del pescador | olla | pez ×2, hoja ×2 | oxígeno ×2, 300 s | rapidez +10 %, estamina +15 %, 300 s |
| Guiso del cazador | olla | carne ×2, baya ×3 | vida 2× más rápido, 300 s | estamina +25 %, aguante +15 %, 300 s |
| Caldo de hueso | olla | hueso ×2, hoja ×2 | — | fuerza +15 %, aguante +10 %, 300 s |
| Tortilla silvestre | olla | huevo ×2, baya ×1 | ver de noche, 300 s | rapidez +15 %, 300 s |

- «pez» acepta cualquier pez.
- **Punto**:
  - **fino** (`_fino`): dura y rinde **1,5×**;
  - **normal**: rinde 1×;
  - **quemado** (`_quemado`): se come igual, pero rinde **0,5×** y dura la mitad.
  - Lo crudo no se puede sacar: vuelve al inventario.
- **Comer**: clic con el plato en la mano.
  - El mismo efecto no se suma: se renueva al mayor tiempo.
  - Hasta **4 efectos** a la vez por quien come; uno más reemplaza al más viejo.
- **Ver de noche**: un halo de luz suave alrededor del jugador (como el
  charco de la antorcha, más ancho y más tenue) mientras dura y es de noche.
- Bajo la barra de herramientas, la lista de efectos activos con su
  tiempo, con líneas «Montura: …» y «Compañera: …».

### 6.2 Olla

- Item `olla` («Olla de piedra», herramienta, apila 1): piedra ×5, en la
  mano, pestaña Cocina.
- Se aprende al tener carne, hueso, huevo o un pez.
- Con la olla en la mano, clic junto a la fogata la cuelga del trípode.
- Clic derecho con la olla vacía la descuelga.
- Si se apaga la fogata, la olla vuelve al inventario.

### 6.3 El palo (brocheta, 1.ª persona)

- **Clic** con un pez o carne en la mano: lo ensarta en un palo (gasta un
  `palo`) y lo pone sobre dos horquetas encima del fuego.
- **Girar**: la rueda del mouse gira π/4 por paso, y **E** gira un cuarto de vuelta.
  - El giro es suave, a 7 rad/s.
  - Se ve la manivela del palo.
- **Cocción por lado** (`Skewer`, dominio):
  - La pieza tiene 8 caras.
  - Cada cara se cocina a ritmo `0,18 + 0,82·max(0, cos θ)^1,5`, donde θ es lo que la cara se aparta del fuego.
  - A 1 por cara de frente, cada 8 s.
  - La cara de abajo se cocina más.
- **Color** por cara:
  - crudo (rosado o gris perla) → **dorándose** (desde 0,45) → **en su punto** (0,85–1,35, dorado) → **quemado** (desde 1,55, negro).
  - El aviso dice el estado de la pieza: el de la cara menos hecha, o «quemado» si alguna se quemó.
- **Punto al sacar** (clic):
  - quemado si alguna cara llegó a 1,55;
  - crudo si alguna está bajo 0,6 (no sale);
  - **fino** si todas están entre 0,85 y 1,35;
  - si no, normal.
  - Girando un cuarto cada ~1,2 s, el fino dura de ~19 a ~25 s y se quema a ~29 s. Hasta ~3,5 s sin girar al principio todavía deja sacarlo fino; 5 s, ya no.
- **Clic derecho**: lo saca del fuego. Si está crudo, devuelve la pieza.
- **Efectos** (solo a < 25 u):
  - **chisporroteo** que crece con la cocción;
  - **humo** suave (oscuro al quemarse);
  - **gotas de grasa** ámbar que caen y, al llegar a las brasas, dan una **chispa** con un siseo suave (el sonido del fuego, bajito).

### 6.4 La olla (sopas y guisos)

- **Clic** con un ingrediente en la mano (pez, hoja, carne, baya, hueso,
  huevo):
  - se echa **de a uno** y se lo ve caer a la olla (0,45 s, con «plop» y salpicadura);
  - cada uno enfría un poco (−0,15 de cocción);
  - entran hasta 8.
- **Revolver**: la rueda o la E. El cucharón gira y los trozos dan vueltas.
- **Cocción** (`StewPot`, dominio):
  - llega a 1 en ~18 s de fuego;
  - **en su punto** de 1 a 1,4;
  - **pasada** desde 1,9 (se quema).
- **Se pega**:
  - si pasan más de 7 s sin revolver, se va pegando a 0,08/s;
  - revolver lo despega un poco;
  - pegado ≥ 0,5 la quema.
- **Receta**: la mayor que los ingredientes completan.
  - Lo que sobra no la arruina, pero impide el fino.
  - El aviso dice qué falta.
- **Color y vapor**:
  - el agua pasa del gris del agua al color del plato;
  - se oscurece al pegarse o pasarse;
  - el vapor sube con la cocción.
- **Punto al servir** (clic con la mano vacía o sin ingrediente):
  - crudo antes de 1 (no sirve);
  - quemado si se pegó (≥ 0,5) o se pasó;
  - **fino** con cocción ≤ 1,4, pegado ≤ 0,12 y sin sobrantes;
  - si no, normal.

### 6.5 Darle de comer a las criaturas

- **Montado** (ave o criatura), clic con el plato: lo come la
  **montura**.
- **A pie**, con la compañera afuera a < 0,9 u y mirándola: lo come la
  **compañera** (hace el gesto de comer y mira al jugador).
- Si no, lo come el jugador.
  - Un plato sin efecto para el jugador avisa que es para las criaturas.
- Las monturas **no tienen hambre** (decisión del dueño).
- `CreatureMeals` (dominio) guarda los efectos de montura y de compañera aparte del jugador:
  - **Rapidez**:
    - escala la carrera a pie de la montura (`FlightPhysics.runScale`);
    - escala el impulso y la punta del ave (`boostScale`, `topSpeedScale`);
    - escala el nado con impulso;
    - solo mientras se va montado.
  - **Estamina**: `CreatureMeals.mountStaminaBonus` sube N % la máxima y la recarga del Shift de la montura (`MountStamina`, `loop_criaturas.md` §4.2).
    - Darle un plato a la montura también recarga 30 de golpe (bocado).
    - Sin estamina, la montura anda a la rapidez normal.
  - **Fuerza / aguante** en combate (`FightMeal`):
    - el golpe de la criatura × (1 + fuerza);
    - el daño que recibe × (1 − min(0,5, aguante));
    - la de la montura si está montada, la de la compañera si no.
- **Coop**:
  - Las fogatas con palo u olla son **locales**: no se sincronizan.
  - Los efectos de criatura para el combate viajan con `f6comida` {m: [montura fuerza, montura aguante, compañera fuerza, compañera aguante]}. El invitado los manda al cambiar o cada 10 s; el anfitrión los usa en la pelea.
- Guardado: `comidas.json` {version 2, activas, criaturas {montura, compania}}.

### 6.6 Trueque con los aldeanos

- Cada **comerciante** suma dos ofertas que salen de su id (siempre las mismas para él), con los usos por día de §7 de `aldeas_y_liga.md`:
  - **cosecha común** ×4–6 → una **semilla rara o épica**;
  - **pez común** ×3–5 → **equipo de montura** (silla, alforjas, amuleto de aliento o de planeo).
- Medio de los **vecinos y comerciantes** tienen además un **encargo de comida**:
  - «Tráeme N truchas» (3–6 de un pez común o de una cosecha común);
  - paga equipo de montura (pez) o una semilla rara (cosecha), más la amistad de un encargo.
  - No reemplaza su encargo de siempre.
- Las recetas siguen llegando de los sabios (§7 de `aldeas_y_liga.md`).

### 6.7 `--foto-cocina <carpeta>`

Con `--prueba`, en un llano pone una fogata y cocina con las mismas entradas del jugador:

1. **Trucha en el palo**:
   - sin girar (abajo dorada, arriba cruda);
   - media vuelta;
   - girando con la rueda hasta el punto;
   - la saca fina.
2. **Carne** que se deja quemar.
3. **Olla**: la cuelga, echa trucha, sardina y dos hojas, revuelve hasta el vapor y sirve.
4. **Montura**: monta una criatura de tierra, le da un guiso fino (el efecto queda en el HUD) y corre con impulso.

Cada vista va a `estado.txt`. Las caras de la pieza, el punto y los FPS van a `medidas.txt`.

### 6.9 Comer tiene su gesto (2026-12-30)

Tres mordiscos y se traga: `primera_persona.md` §13. El efecto llega al tragar.

## 7. Objetos nuevos

| Id | Nombre | Tipo | Apila |
|---|---|---|---|
| `cana` | Caña de pesca | herramienta | 1 |
| `trampa` | Trampa | colocable | 5 |
| `carne` | Carne cruda | comida | 50 |
| `cuero`, `hueso`, `pluma`, `concha` | | material | 50 |
| `huevo` | Huevo silvestre | comida | 20 |
| `pez_<id>` (9) | | comida | 20 |
| `pescado_asado`, `brocheta`, `sopa_pescador`, `guiso_cazador`, `caldo_hueso`, `tortilla` (+ `_fino`, `_quemado`) | | comida | 10 |
| `olla` | Olla de piedra | herramienta | 1 |

Recetas nuevas: caña y trampa (pestaña Herramientas, se aprenden con la
cuerda), la olla (pestaña **Cocina**, se aprende al tener pez, carne,
hueso o huevo). Los platos ya no son recetas: se cocinan en la fogata
(§6).

## 8. Controles

| Acción | Teclado y mouse | Control |
|---|---|---|
| Cargar y lanzar | mantener y soltar clic con la caña | mantener y soltar RT |
| Clavar | clic | RT |
| Jalar a un lado (peleando) | A / D o mover el ratón | stick izquierdo |
| Recoger el sedal (peleando) | mantener clic | mantener RT |
| Soltar la línea | clic derecho | B |
| Sumergirse / bajar buceando | mantener C | mantener el de agacharse |
| Subir buceando | mantener Espacio | mantener el de saltar |
| Agarrar un pez buceando (con uno a mano) | E | X |
| Revisar la trampa | E (mantener: desarmar) | X |
| Ensartar / echar a la olla / sacar o servir | clic junto a la fogata | RT |
| Girar el palo / revolver | rueda o E | X |
| Quitar el palo / descolgar la olla vacía | clic derecho | B |
| Comer o dar un plato | clic con el plato en la mano | RT |

## 9. Guardado y coop

- `jugador.json` (fase 3) suma `comidas`: efectos activos con el tiempo
  que les queda.
- `mundos/<semilla>/fauna.json`: animales cazados (id → edad en que
  reaparecen), peces agarrados (igual) y trampas (id → edad en que se
  pusieron o se vaciaron). Lo escribe quien juega solo o es anfitrión.
- Mensajes de juego (`CoopSession.sendGame`):
  - `f8caza` {id, hasta}: cazaste o agarraste algo; todos lo quitan.
    También un pez de la población sacado con la caña (§4.2.15).
  - `f8trampa` {id, desde}: vaciaste una trampa; todos la rearman.
  - `f8hola`: al entrar, el anfitrión manda `f8mundo` con todo
    `fauna.json`.

## 10. Rendimiento (`presupuesto_fps.md`)

Tope de la fase 8: **≤ 15 draws más en ScenePass**, instanciado, y
**≤ 0,3 ms** de lógica.

| Qué | Scene | Sombra | Reflejo |
|---|---|---|---|
| Animales de tierra y trampas llenas (piezas instanciadas) | 1 | 1 | 0 |
| Peces, boya y línea (piezas instanciadas) | 1 | 0 | 0 |
| Trampas colocadas (tanda de la fase 3) | 1 | 0 | 0 |
| Caña en la mano (como el hacha) | 1 | 0 | 0 |
| **Total** | **≤ 4** | **1** | **0** |

- Todo en la capa que el reflejo ya excluye.
- Lógica: ≤ 24 animales con suelo a 5 Hz escalonado; boids solo bajo el
  agua (≤ 40 peces, vecinos dentro del cardumen); celdas recalculadas
  solo al moverse 4 u. Sin `Vector3` nuevos por cuadro en los bucles
  calientes (escrituras con `setFrom` y matrices reutilizadas).
- Íconos nuevos en el mismo atlas (se dibujan una vez).

## 11. Pruebas

- Minijuego (§4.2): carga, señuelo pierde, picada a tiempo clava, sin
  reaccionar se va; contrarrestar cansa al pez y recoger cansado lo
  acerca; seguirlo lo aleja hasta llevarse el sedal; recoger mientras
  tira sin contrarrestar rompe el sedal; se recupera con menos fuerza;
  avisa antes de cambiar de lado; un jugador «perfecto» saca un común y
  un legendario en el tiempo de referencia; sin contrarrestar no se
  cansa y se lleva el sedal en < 40 s; recoger contrarrestando lo
  acerca sin romper (§4.2.8); el paso fijo da lo mismo con cuadros de
  1/30 y de 1/144.
- Caña en la mano (`RodAim`, §4.2.3 y §4.2.5): sube al cargar; al
  soltar da el latigazo y vuelve; jalar a la derecha la dobla a la
  derecha y al revés; la tensión baja la punta y recoger la sube; el
  resorte llega sin saltar; la punta queda dentro de la vista.
- Pez sacado (`FishLanding`, §4.2.5): sale del agua y llega a la cámara
  en 0,7 s con el arco en 0 en los extremos; se ve entero 1,3 s y se
  desvanece; su pose es larga, alta y delgada, con ojos y aletas
  (§4.2.8).
- Apuntar el lance (`CastGuide`, §4.2.6 y §4.2.7): el rayo de la mira
  pega en el lago y el corcho cae ahí si la carga alcanza; si no
  alcanza, cae al alcance; mirando al cielo, al alcance; mirando a los
  pies, a 1,5 u; se pesca con agua hasta 0,12 u y no más hondo; mirando
  agua a más de 14 u no avisa (`ui.md` §12), dentro de 14 u sin carga
  «Carga más» (§4.2.9).
- Apuntar el lance (`CastGuide`, §4.2.6): sale hacia el adelante de la
  cámara aplanado (y el del cuerpo si mira recto abajo); el anillo crece
  con la carga; el corcho nunca se achica de su tamaño base y crece con
  la distancia; los anillos de agua se abren y se desvanecen; cada
  final tiene su aviso.
- Catálogo: agua según hondura y altura, rareza con pesos, noche.
- Fauna: mismas celdas dan los mismos animales; cerca de base hay menos;
  reaparición a los 600 s; huir aleja; botín por especie.
- Trampas: se llenan a los 240 s (480 cerca de base), se rearman.
- Cocina (`CocinaInmersivaTest.cs`, §6): el palo cocina más la cara
  que mira al fuego; crudo → dorándose → en su punto → quemado; sin
  girar se quema abajo y queda crudo arriba; girando parejo sale fino
  entre 12 y 22 s y después se quema; la olla da su receta y lo que
  falta; revolver da fino y no revolver se pega y quema; color y vapor
  cambian; los efectos de montura y compañera van aparte, el fino rinde
  1,5× y el quemado 0,5×; la montura corre más rápido con el plato; la
  fuerza y el aguante cambian el golpe y el daño en la pelea; el
  trueque de cosecha y pesca y el encargo «tráeme N». Los platos no se
  fabrican; solo la olla.
- Oxígeno (§5.3): baja bajo el agua, se llena arriba en 3 s, doble con
  la sopa, no baja montado; vacío duele 4/s y no antes.
- Boids: el cardumen no se separa de su casa; huye del nadador rápido.
- Pez a mano (§5.2, `FishSchool.inReach`): agarra al que está delante a
  ≤ 0,5 u y dentro de 50°; no al de atrás ni al lejano; no si el
  cardumen está disperso.
- Pose de nado (§5.4.1, `SwimPoseTest.cs`, cinemática directa con
  las medidas del viajero): con crol, inclinado 30–45°, cada mano sale
  del agua (> 6 cm) entre el 20 y el 55 % de la brazada y se hunde
  > 12 cm al tirar; los pies nunca asoman (también a media rapidez); la
  cabeza siempre fuera. Quieto: casi derecho, manos y pies bajo el agua,
  hombros fuera. Bajo el agua: horizontal quieto y avanzando.
- Nadar y bucear a pie (§5.4 y §5.5, `SwimDiveTest.cs`): en agua
  honda flota con los pies 0,30 u bajo la superficie (no encima); en
  agua baja camina por el fondo; C se sumerge y baja; W mirando abajo
  baja y mirando arriba sube; Espacio sube; sin teclas sube despacio; al
  llegar a la superficie vuelve a flotar sin salir disparado; no
  atraviesa el fondo; las monturas (sin `freeSwim`) siguen igual.
- En juego, `--prueba --foto-nado <carpeta>` (`NadoPhoto`): va al agua
  honda (≥ 2,5 u) más cercana y deja que la física lo ponga a flotar.
  Vistas, cada una anunciada en `estado.txt` (y «fin» al terminar):
  `1_nadando_3a_persona` (de costado, cámara a ras del agua),
  `2_nadando_1a_persona`, `3_buceando_oxigeno_a_media` (C mantenida
  hasta el fondo), `4_oxigeno_en_cero` (2,5 s sin aire),
  `5_pez_al_alcance_agarrar` (otro buceo en 1.ª: salta a 3 u de un pez
  de cardumen, espera quieto y se acerca a ≤ 0,9 u/s hasta que sale
  «Agarrar») y `6_sin_pez_sin_aviso` (se aleja a > 3 u de los peces).
  En `medidas.txt`: coronilla, cabeza, hombros y pecho respecto al agua,
  los ojos en 1.ª, los segundos hasta media barra y hasta cero, la vida
  perdida por segundo sin aire, el oxígeno al salir y el aviso que había
  con y sin pez. Para volver arriba tras la vista 4 lo sube de un salto
  (no hay Espacio en la prueba).

## 12. Decisiones al implementar

- **Archivos propios para no chocar**: las recetas de la fase 8 viven en
  `cooking/domain/Fase8Recipes.cs`; `Recipes.cs` solo las suma
  (`...Fase8Recipes.all`), igual que la fase 9. El campamento expone
  **puertas** (`frameHooks`, `onUse`, `onUseUp`, `onCancel`,
  `onSwingImpact`, `onPlacedTap`, `onInteractFirst`, `nightSight`) y
  `WildController` (`wildlife/presentation/`) se engancha ahí.
- **Efectos de comida** se guardan en `comidas.json` (al lado de
  `jugador.json`), no dentro de él: así la fase 3 no cambia de forma.
- **Hábitat de la fauna**: por la altura del suelo sobre el mar (playa
  0–1,5 u; pradera o bosque más arriba, 35 % / 65 % por celda; nada sobre
  140 u). Cuando la fase 4 dé biomas, se cambia aquí.
- **Celdas**: caras del cubo proyectadas a la esfera (≈ 16 u). En las
  aristas del cubo puede faltar una franja de fauna; no se nota.
- **Trampa recién puesta**: cuenta desde que alguien la ve por primera
  vez a < 40 u (o al revisarla); al vaciarla se rearma con la edad actual.
- **Aliento vacío**: empuje hacia arriba de 1,8 u/s directo sobre la
  posición del jugador hasta salir; sin tocar la física del vuelo.
- **Ver de noche**: reutiliza el charco de luz de la antorcha (mismo
  radio), sin antorcha en la mano.
- **Caña**: en 3.ª persona cuelga del antebrazo derecho como el hacha;
  en 1.ª persona va delante de la cámara y sube al cargar.
- **Lógica**: dibujar 24 animales arma ~240 matrices por cuadro (sin
  `new`). Si la medición pasa de 0,3 ms, lo siguiente es animar a 30 Hz
  los que están a más de 15 u.

## 13. Fauna viva (ampliación)

**Estado: Aprobado** (2026-12-06, por el pedido del dueño: «ver más
fauna salvaje»). Más especies y más vida a la vista, que reaccionen a
ti y al ave, con horario de día y de noche, y animadas con el mismo
cuidado que el ave. Todo sigue siendo piezas instanciadas (§2.1).

### 13.1 Especies de caza nuevas y cambios

| Especie | Largo (u) | Hábitat | Grupo | Alerta (u) | Huye a (u/s; hoy, `fauna_por_planeta.md` §8.3) | Golpes | Botín | Horario |
|---|---|---|---|---|---|---|---|---|
| Uro (manada) | 0,43 | pradera | 4–7 | 5,0 | 4,5 | 4 | carne 4, cuero 3, hueso 2 | día |
| Zorro | 0,16 | bosque, borde | 1 | 3,0 | 5,5 | 2 | carne 1, cuero 2 | noche |
| Ciervo | igual | **borde** y bosque | 2–4 | igual | igual | igual | igual | día |
| Conejo | igual | bosque, pradera, borde | igual | igual | igual | igual | igual | siempre |
| Jabalí, cangrejo | igual | igual | igual | igual | igual | igual | igual | siempre |
| Faisán | igual | pradera, borde | igual | igual | igual | igual | igual | día |

- **Borde del bosque**: hábitat nuevo entre pradera y bosque. Por el
  número de la celda: pradera < 0,30, borde 0,30–0,45 y bosque desde ahí.
- Tope de animales de caza activos: **28** (antes 24).

### 13.2 Fauna de ambiente (no se caza, no se guarda)

Sale por semilla y celda como la de caza, pero no da botín ni se
sincroniza: cada máquina ve la suya.

- **Gorriones**: bandadas de 6–12 en pradera y borde (35 % de las
  celdas), de día. Picotean el suelo dando saltitos. Si el jugador pasa
  a < 3 u (a < 6 u el ave), **despegan juntos**: el más cercano
  primero y los demás en cadena (0–0,25 s), vuelan en un arco de
  8–14 u alejándose, dan una vuelta y se vuelven a posar cerca de su
  casa a los 6–12 s. Al anochecer se van volando y se desvanecen.
- **Patos**: grupos de 2–5 en agua dulce y bahía, cerca de la orilla.
  Nadan despacio, cabecean y a veces se zambullen con la cola arriba
  (~1,5 s). A < 3 u se alejan nadando; si el jugador corre o el ave
  pasa a < 2,5 u, **despegan** aleteando sobre el agua y vuelven a
  posarse a ~10 u. De noche duermen flotando con la cabeza bajo el ala.
  **Tamaño** (2026-12-09, «muy chiquitos»): escala **0,17**
  (`Duck.size`); el cuerpo que se ve mide ~0,17 u de pico a cola, un
  ánade real de ~58 cm junto al viajero de 0,49 u (~1,7 m). Antes 0,09
  (~28 cm): medio pato. Desde la 0.20, **0,27**: más grande que uno real,
  con la regla del resto de la fauna (`fauna_por_planeta.md` §8.7). Los gorriones (0,04 u ≈ 14 cm) y
  los peces que saltan (0,06–0,12 u ≈ 20–40 cm) ya iban a escala.
- **Peces que saltan**: en agua dulce y bahía a 6–25 u del jugador, un
  salto cada 2–6 s (más seguido al amanecer y al atardecer). Arco de
  0,45 s y 0,15–0,35 u de alto, con salpicadura (un anillo que crece y
  se hunde en 0,6 s) al salir y al caer.
- **Mariposas** (partículas): de día en pradera y borde, ≤ 14 a ≤ 14 u.
  Revolotean en curvas a 0,2–1 u del suelo y se posan 2–5 s abriendo y
  cerrando las alas despacio. Se apartan si pasas a < 0,8 u.
- **Luciérnagas** (partículas): de noche en bosque, borde y pradera,
  ≤ 40 a ≤ 16 u. Flotan lento a 0,1–1,2 u del suelo y parpadean (brillo
  que sube y baja en 1–3 s, con ratos apagadas). Brillan solas (bloom),
  sin luz real. Se apartan del jugador.
- Todo entra y sale con fundido (nada de golpe): aparecer, irse de
  rango, el amanecer y el anochecer.

#### 13.2.1 Peces a la vista antes de lanzar (2026-12-13, TABLERO 14)

> Desde la pesca v3 (§4.2.15) las sombras son los peces de la población
> del lugar (no salen de la nada) y la comida de un pato solo esconde al
> pez 60 s.

El dueño quiere ver peces antes de lanzar: sombras bajo el agua, ondas
en la superficie, alguno que salta, y que alguna criatura los cace. La
pelea del pez que salta ya le gusta: no se toca.

- **Sombras** (`FishShadows`): hasta 6 peces a 4–18 u del jugador, en
  agua dulce y bahía (las mismas aguas que los saltos), a 0,2–0,35 u
  bajo la superficie. Miden 0,14–0,24 u, más que de verdad, como el pez
  de la pelea: con 0,07–0,14 eran puntitos desde la orilla. Nadan a 0,25 u/s y deambulan a
  ≤ 2,5 u de su casa. Se dibujan como el pez del cardumen, oscuros
  (0x22303a): el agua los tiñe y los tuerce como al fondo. Entran y
  salen con fundido: aparecen cada 0,6–1,6 s, y lejos de 26 u se van.
- **Que se vean en agua honda**: el agua apagaba lo de abajo según la
  hondura del fondo. Ahora lo que está a ≥ 0,6 u por encima del fondo
  se apaga según su propia hondura (`water.gdshader`).
- **Ondas**: cada 5–13 s una sombra sube a picar y deja un anillo de
  verdad en el agua (`WaterRipples.touch`, fuerza 0,18).
- **Saltos**: los de §13.2; la mitad sale ahora de una sombra que se ve.
- **Cazadores**: los patos. Cada segundo, uno que nada tranquilo y ve
  una sombra a < 3 u va por ella (40 %). Nada más rápido (0,5 u/s), se
  zambulle encima y el pez se va con una salpicadura. No hace falta
  criatura nueva: los patos ya viven en las mismas aguas.
  Pendiente con Criaturas: alguna criatura del Códice que pesque.
- Fotos: `--foto-nado` 20_peces_a_la_vista y 21_peces_mas_tarde, con
  cuántas sombras, patos cazando, comidos, saltos y anillos.

### 13.3 Reacciones al jugador y al ave

- **Amenazas**: el viajero a pie y el ave. El ave asusta más: su alerta
  es **1,6×** la de la especie si vuela a > 4 u/s; montado, solo cuenta
  el ave. Ir despacio (< 1 u/s) sigue dando la mitad de alerta.
- **Mirar**: al entrar en alerta el animal gira primero la cabeza (hasta
  ~70°) y después el cuerpo hacia la amenaza; orejas paradas.
  - La cabeza va con `HeadAim` (`criaturas.md` §4.5.5). Con la amenaza
    justo detrás, la cabeza se queda de un lado; no salta de un lado al
    otro.
- **Huir o no**: huye si la amenaza se sigue acercando, corre (> 3 u/s)
  o está a < 0,6× la alerta (tras 0,6 s mirando). Si se queda quieta, mira hasta 4 s y vuelve a comer
  levantando la cabeza a ratos (ojeadas).
- **Volver**: pasado el susto (lejos 3× la alerta), **vuelve caminando a
  su casa** y retoma el paseo. Así la pradera se vuelve a llenar.
- **Manada**: cuando uno huye, los de su grupo a < 10 u huyen también
  0,1–0,4 s después, en la misma dirección aproximada.

#### 13.3.1 Esconderse (2026-12-07, pedido del dueño; `criaturas.md` §5.2.1)

- La línea de vista del animal al jugador (`SightLine`, la misma del
  Códice) se recalcula cada 0,25 s. Solo cuando estás a menos de 2× su
  alerta.
- Si algo la tapa (una loma, un árbol, una roca), **solo te oye**: su
  alerta queda en **0,4×** (`AnimalAgent.hiddenScale`).
  - Ejemplo: caminando a 0,8× su alerta detrás de un árbol, el ciervo
    sigue comiendo; a la vista, se alerta.
- El ave sigue contando como siempre.
- La fauna no ataca (huye), así que no tiene territorio de persecución.
- Prueba: `pruebas/Features/Wildlife/FaunaHideTest.cs`.

### 13.4 Horario de día y de noche

- Cada especie es de **día**, de **noche** o de **siempre**. El cambio
  usa la noche del campamento (`nightFactor`) con un umbral propio por
  individuo (0,35–0,65), para que no cambien todos a la vez.
- **Dormir** (los de día por la noche, los de noche por el día si ya
  estaban fuera): se echan (patas plegadas, cuerpo al suelo, cabeza
  baja) y respiran lento. Su alerta baja a **0,35×**; si los despiertas
  se levantan en 0,5 s y huyen.
- **Nocturnos de día** (zorro): no salen. Si ya estaban, caminan a su
  casa y se desvanecen. De noche aparecen con fundido.

### 13.5 Animación (el mismo cuidado que el ave)

Todo por fórmulas y resortes, suavizado (nada salta de un cuadro a
otro):

- **Andares**: paso de 4 tiempos al caminar; **galope** al huir (patas
  de delante juntas y de atrás juntas, el cuerpo cabecea y se estira);
  el conejo y el zorro saltan; el uro trota pesado. La mezcla entre
  andares sigue a la velocidad.
- **Peso**: el cuerpo sube y baja con cada paso, **se inclina en las
  curvas** y se agacha un poco antes de huir (anticipación).
- **Respirar**: el torso se ensancha un 2 % con un seno lento (más
  lento dormido).
- **Cabeza**: mira a la amenaza con giro propio (resorte), cabecea al
  caminar, baja a comer; **orejas** que se paran en alerta, van hacia
  atrás al huir y tiemblan a ratos. **Cola** que se mueve sola y se
  alza al huir (el ciervo enseña lo blanco).
- **Aves** (gorriones y patos): alas con resorte (como las del ave:
  aleteo con inercia y rebote al plegarse), cuerpo que sube con cada
  aletazo, se inclina en los giros y planea entre aletazos; al posarse,
  frenan con las alas abiertas. Saltitos y picoteo en el suelo.
- **Mariposas**: dos alas que baten rápido al volar y abren y cierran
  despacio posadas; el cuerpo sigue una curva con ruido.

### 13.6 Presupuesto

| Qué | Scene | Sombra | Reflejo |
|---|---|---|---|
| Animales de tierra, gorriones, patos y trampas llenas (piezas) | 1 | 1 | 0 |
| Peces, mariposas, salpicaduras, boya y línea (piezas) | 1 | 0 | 0 |
| Luciérnagas (piezas sin luz, brillan) | 1 | 0 | 0 |
| Trampas colocadas y caña (como antes) | 2 | 0 | 0 |
| **Total de la fase 8** | **≤ 5** | **1** | **0** |

- **Lógica ≤ 0,3 ms** para toda la fauna, y solo cerca: caza ≤ 36 u,
  gorriones y patos ≤ 30 u, peces que saltan ≤ 25 u, insectos ≤ 16 u.
- **Densidad** (2026-12-07, pedido del dueño: «más animales»): cada
  celda sale vacía el 30 % (antes 45 %), con un grupo el 50 % y con dos
  el 20 %: ~0,9 grupos por celda (antes ~0,7). La lógica sigue dentro
  del presupuesto porque solo se mueve lo cercano (≤ 36 u) y los de
  lejos van a medio ritmo; aparecen y se van con fundido.
- Topes: 34 de caza (antes 28), 3 bandadas (≤ 36 gorriones), 12 patos, 14
  mariposas, 40 luciérnagas, 3 saltos a la vez.
- Detalle por distancia: a > 18 u los gorriones y los patos no dibujan
  patas ni pico (piezas de detalle), con fundido de escala de 1 u.
- Sin `Vector3` ni matrices nuevas por cuadro en los bucles calientes.
- **Ritmo por distancia**: a > 18 u los animales de caza que no huyen
  dan un paso cada 3 cuadros, todos en el mismo cuadro (con el tiempo
  junto), y solo entonces rehacen la pose; los del todo visibles van a su
  propia tanda (`WildView.landFar`), que se toca solo ese cuadro: el
  motor re-empaca una tanda entera cuando cambia una pieza, y re-empacar
  todos los animales cada cuadro era ~9 % del hilo (rendimiento,
  2026-12-14). `PartBatch` tampoco toca las piezas que no se movieron; a > 15 u del jugador y del ave, las
  bandadas posadas y los patos que no vuelan, igual.
- **Consultas al suelo** (cada una es ruido completo, ~3–4 µs en JIT):
  animales a 5 Hz cerca o huyendo y 2,5 Hz lejos (> 12 u); patos a 5 Hz
  (agua adelante y superficie juntas); mariposas a 1 Hz. Las
  luciérnagas son partículas: su lugar es una fórmula alrededor de donde
  nacieron (deriva ≤ 0,9 u), sin velocidad ni suelo. Meta: ≤ 6
  consultas por cuadro en el peor caso.

### 13.7 Decisiones al implementar

- **Archivos**: `SparrowFlock.cs`, `PondLife.cs` (patos y peces
  que saltan), `Insects.cs`, `AmbientRig.cs` y
  `AmbientSpawner.cs` en `wildlife/domain/`; `WildAmbient`
  (`wildlife/presentation/WildAmbient.cs`) los corre y dibuja, y
  `WildController` lo llama en su cuadro.
- **Medición** (lógica y poses en el peor caso: 28 animales, 36
  gorriones, 12 patos, 40 luciérnagas; `flutter test`, JIT): ~0,08 ms
  por cuadro. Medido en el juego (release), la vuelta «recursos» (que
  incluye la fauna) pasó de 0,54 a 0,92–1,21 ms p95: el peso estaba en
  ~18 consultas al suelo por cuadro (patos mirando el agua en cada
  cuadro) y en recorrer todo para la E. Arreglo (2026-12-06): el ritmo y
  las consultas de §13.6 (banco en JIT: 18 → 6 consultas, lógica p50
  120 → 55 µs, p95 266 → 134 µs) y la rejilla de la E (`recursos.md`
  §5.1).
- **Ids**: la celda reserva 16 ids de caza (antes 8) para manadas de
  hasta 10; las muertes guardadas con los ids viejos vuelven a nacer
  antes, sin más efecto.
- **Alas de resorte**: `SmallSpring` en el dominio (paso fijo de 1/120 s,
  como `WingSpring` del ave), para no depender de la presentación.
- **Tamaños** (2026-12-06): la fauna de caza crece (grandes ×1,35,
  chicos ×1,15; tablas de §3.1 y §13.1). Las criaturas del Códice no
  cambian: ya miden 0,4–1,8 u (el lomo de un ciervo de cedro, ~1,5 u).
