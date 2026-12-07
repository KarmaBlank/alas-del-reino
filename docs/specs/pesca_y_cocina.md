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
- **Pesca** con caña: el minijuego de Ecos portado (cargar, lance,
  señuelos, picada, barra) en 3D, con boya que flota en las olas y línea
  con curva. Catálogo de 9 peces por agua (río y lago, bahía, mar, mar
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

| Especie | Largo (u) | Hábitat | Grupo | Alerta (u) | Huye a (u/s) | Golpes | Botín |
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

- **Pasear**: camina hacia un punto al azar a ≤ 3 u de su casa, se
  detiene a comer (baja la cabeza) 2–6 s, y elige otro.
- **Alerta**: si el jugador entra a la distancia de alerta, levanta la
  cabeza y lo mira 0,6 s; si sigue acercándose, **huye**.
- **Huir**: corre alejándose del jugador (con un zigzag en el conejo)
  hasta estar a 3× la distancia de alerta, y vuelve a pasear. Golpeado y
  vivo, huye siempre.
- El suelo se consulta a 5 Hz por animal (escalonado); entre consultas
  se interpola. Al agua no entran (salvo el cangrejo en la orilla).
- **Animación**: patas que giran en la cadera con un seno según el paso,
  salto del conejo, cabeceo del faisán al caminar, pinzas del cangrejo y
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
  boya vuela 0,5 s en arco hasta **1,5 + 4,5 × carga** u delante.
- Si cae en tierra: «Cayó en tierra». Si cae en agua, flota en la
  superficie con un vaivén de olas (seno de 0,02 u, 1,3 Hz).

### 4.2 Minijuego (portado de Ecos, `fishing_minigame.dart`)

Números de Ecos, iguales:

| Número | Valor |
|---|---|
| Picada real | 2,5–7 s tras caer la boya |
| Señuelos antes de la picada | 0–3 (la boya tiembla) |
| Ventana para reaccionar | 1,1 s |
| Zona de la barra | 0,24 del alto |
| Progreso inicial / sube / baja | 0,25 / 0,10 por s / 0,12 por s |
| Dificultad por rareza | común 0,6 · raro 0,9 · épico 1,25 · legendario 1,6 |

- Tirar durante un señuelo pierde el pez («Tiraste antes de tiempo»).
- En la **picada** la boya se hunde y salpica; clic para clavar.
- En la **barra** (abajo al centro, estilo cuaderno): mantener clic sube
  la zona, soltar la deja caer; el pez salta. Lleno: pez al inventario
  con su tamaño en el aviso. Vacío: se suelta.
- **Cancelar**: clic derecho recoge la línea en cualquier momento.

### 4.3 Peces (`fish_catalog.dart`)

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
  siguiente que haya.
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

### 5.2 Agarrar

- **E** con un pez a < 0,3 u de la cabeza del jugador y yendo despacio
  (≤ 2,5 u/s): lo agarras (va al inventario). Si vas rápido, el
  cardumen se dispersa y no hay nada que agarrar.
- Un pez agarrado reaparece en su cardumen a los 300 s.

### 5.3 Aliento

- **30 s** de aliento (60 s con la sopa del pescador). Se ve como un
  arco de burbujas junto a la mira, solo mientras baja o no está lleno.
- Al acabarse, **subes solo** a la superficie (empuje hacia arriba),
  sin daño. En la superficie o fuera del agua se llena en 3 s.
- Montado en una criatura acuática no se gasta (§11); hoy: si vas
  montado, no se gasta.

## 6. Cocina

### 6.1 Platos (estación: fogata, a < 2 u)

| Plato | Ingredientes | Jugador | Montura | Compañera |
|---|---|---|---|---|
| Pescado asado | pez ×1 | vida 2× más rápido, 180 s | saciedad +30 | — |
| Brocheta de caza | carne ×1, palo ×1 | vida 2× más rápido, 180 s | saciedad +30 | — |
| Sopa del pescador | pez ×2, hoja ×2 | aliento ×2, 300 s | — | — |
| Guiso del cazador | carne ×2, baya ×3 | vida 2× más rápido, 300 s | estamina máx. +20 %, 300 s | aguante +15 % |
| Caldo de hueso | hueso ×2, hoja ×2 | — | — | fuerza +15 % |
| Tortilla silvestre | huevo ×2, baya ×1 | ver de noche, 300 s | — | — |

- «pez» acepta cualquier pez; se gastan primero los más comunes.
- **Fino** (§2.6): si se usó un pez raro o mejor, o la tortilla (lleva
  huevo). Dura 1,5× más y los números de montura y compañera suben 1,5×.
- **Comer**: clic con el plato en la mano. El mismo efecto no se suma:
  se renueva al mayor tiempo. Hasta **3 efectos** a la vez; un cuarto
  reemplaza al más viejo.
- **Ver de noche**: un halo de luz suave alrededor del jugador (como el
  charco de la antorcha, más ancho y más tenue) mientras dura y es de
  noche.
- Lista de efectos activos con su tiempo bajo la barra de herramientas.

### 6.2 Para el resto del juego

`MealBuffs` (dominio) guarda los efectos activos del jugador y expone
`mountSatiety` (lo que da al comer montado), `mountStaminaBonus`,
`companionEndurance` y `companionStrength`. Las fases 1 y 6 los leen.
Comer un plato **montado** aplica la parte de montura a la montura (se
anota en `MealBuffs.pendingMountSatiety` hasta que la fase 1 la lea).

## 7. Objetos nuevos

| Id | Nombre | Tipo | Apila |
|---|---|---|---|
| `cana` | Caña de pesca | herramienta | 1 |
| `trampa` | Trampa | colocable | 5 |
| `carne` | Carne cruda | comida | 50 |
| `cuero`, `hueso`, `pluma`, `concha` | | material | 50 |
| `huevo` | Huevo silvestre | comida | 20 |
| `pez_<id>` (9) | | comida | 20 |
| `pescado_asado`, `brocheta`, `sopa_pescador`, `guiso_cazador`, `caldo_hueso`, `tortilla` (+ `_fino`) | | comida | 10 |

Recetas nuevas: caña y trampa (pestaña Herramientas, se aprenden con la
cuerda), platos (pestaña **Cocina**, se aprenden al tener su
ingrediente principal: pez, carne, hueso o huevo).

## 8. Controles

| Acción | Teclado y mouse | Control |
|---|---|---|
| Cargar y lanzar | mantener y soltar clic con la caña | mantener y soltar RT |
| Clavar / subir la zona | clic / mantener clic | RT |
| Recoger la línea | clic derecho | B |
| Agarrar un pez buceando | E | X |
| Revisar la trampa | E (mantener: desarmar) | X |
| Comer un plato | clic con el plato en la mano | RT |

## 9. Guardado y coop

- `jugador.json` (fase 3) suma `comidas`: efectos activos con el tiempo
  que les queda.
- `mundos/<semilla>/fauna.json`: animales cazados (id → edad en que
  reaparecen), peces agarrados (igual) y trampas (id → edad en que se
  pusieron o se vaciaron). Lo escribe quien juega solo o es anfitrión.
- Mensajes de juego (`CoopSession.sendGame`):
  - `f8caza` {id, hasta}: cazaste o agarraste algo; todos lo quitan.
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

- Minijuego: carga, señuelo pierde, picada a tiempo clava, barra gana y
  pierde (portadas de Ecos).
- Catálogo: agua según hondura y altura, rareza con pesos, noche.
- Fauna: mismas celdas dan los mismos animales; cerca de base hay menos;
  reaparición a los 600 s; huir aleja; botín por especie.
- Trampas: se llenan a los 240 s (480 cerca de base), se rearman.
- Cocina: recetas con «pez» gastan primero los comunes; fino con pez
  raro; efectos se renuevan sin sumarse; tope de 3; guardado ida y
  vuelta.
- Aliento: baja bajo el agua, se llena arriba, doble con la sopa.
- Boids: el cardumen no se separa de su casa; huye del nadador rápido.

## 12. Decisiones al implementar

- **Archivos propios para no chocar**: las recetas de la fase 8 viven en
  `cooking/domain/fase8_recipes.dart`; `recipes.dart` solo las suma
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

| Especie | Largo (u) | Hábitat | Grupo | Alerta (u) | Huye a (u/s) | Golpes | Botín | Horario |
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

### 13.3 Reacciones al jugador y al ave

- **Amenazas**: el viajero a pie y el ave. El ave asusta más: su alerta
  es **1,6×** la de la especie si vuela a > 4 u/s; montado, solo cuenta
  el ave. Ir despacio (< 1 u/s) sigue dando la mitad de alerta.
- **Mirar**: al entrar en alerta el animal gira primero la cabeza (hasta
  ~70°) y después el cuerpo hacia la amenaza; orejas paradas.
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
- Prueba: `test/features/wildlife/fauna_hide_test.dart`.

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
- Topes: 28 de caza, 3 bandadas (≤ 36 gorriones), 12 patos, 14
  mariposas, 40 luciérnagas, 3 saltos a la vez.
- Detalle por distancia: a > 18 u los gorriones y los patos no dibujan
  patas ni pico (piezas de detalle), con fundido de escala de 1 u.
- Sin `Vector3` ni matrices nuevas por cuadro en los bucles calientes.
- **Ritmo por distancia**: a > 18 u los animales de caza que no huyen
  dan un paso cada 2 cuadros (con el tiempo junto, escalonados por id) y
  solo entonces rehacen la pose; a > 15 u del jugador y del ave, las
  bandadas posadas y los patos que no vuelan, igual.
- **Consultas al suelo** (cada una es ruido completo, ~3–4 µs en JIT):
  animales a 5 Hz cerca o huyendo y 2,5 Hz lejos (> 12 u); patos a 5 Hz
  (agua adelante y superficie juntas); mariposas a 1 Hz. Las
  luciérnagas son partículas: su lugar es una fórmula alrededor de donde
  nacieron (deriva ≤ 0,9 u), sin velocidad ni suelo. Meta: ≤ 6
  consultas por cuadro en el peor caso.

### 13.7 Decisiones al implementar

- **Archivos**: `sparrow_flock.dart`, `pond_life.dart` (patos y peces
  que saltan), `insects.dart`, `ambient_rig.dart` y
  `ambient_spawner.dart` en `wildlife/domain/`; `WildAmbient`
  (`wildlife/presentation/wild_ambient.dart`) los corre y dibuja, y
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
