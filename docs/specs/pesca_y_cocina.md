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

Tamaños a la escala del viajero (mide 0,2 u).

| Especie | Largo (u) | Hábitat | Grupo | Alerta (u) | Huye a (u/s) | Golpes | Botín |
|---|---|---|---|---|---|---|---|
| Conejo | 0,06 | bosque, pradera | 1–2 | 2,5 | 5,0 | 1 | carne 1, cuero 1 |
| Ciervo | 0,26 | bosque | 2–3 | 4,0 | 6,0 | 2 | carne 3, cuero 2, hueso 2 |
| Jabalí | 0,18 | bosque | 1–2 | 3,0 | 4,5 | 3 | carne 3, cuero 1, hueso 1 |
| Faisán | 0,07 | pradera | 1–3 | 2,5 | 4,0 | 1 | carne 1, pluma 3, huevo (50 %) |
| Cangrejo | 0,04 | playa (0–1,5 u sobre el mar) | 2–4 | 1,2 | 1,2 | 1 | carne 1, concha 1 |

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
