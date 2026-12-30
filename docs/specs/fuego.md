# Spec: Fuego que se propaga y flechas de fuego

Estado: **Aprobado** (pedido del dueño, 2026-12-09, por el orquestador).

Pedido del dueño: «Si la flecha pasa por fuego, se quema. Si el fuego toca
pasto, se quema y se propaga un poco. El pasto seco arde más y se propaga
muchísimo más. Igual con la madera y con las hojas.»

Se apoya en:
- `combate.md` §5 y §18.30: el arco y la flecha con física.
- `recursos.md`: las fogatas colocadas.
- `clima.md`: la lluvia.
- `construccion.md`: las bases.
- `coop.md`: el estado se comparte por mensajes y se guarda como JSON.

## 1. Qué se ve

- **Flecha de fuego.** Una flecha que en vuelo pasa a menos de 0,35 u de
  una fogata encendida, o a menos de 0,5 u del centro de una celda que
  arde, **se prende**: lleva una llamita en la punta.
  - Si cae donde hay algo que arde, lo prende y la flecha se consume.
  - Si cae en algo que no arde, se apaga y queda como una flecha normal
    (se recoge).
- **Pasto que arde.** Llamas bajas por celdas que avanzan y dejan una
  mancha de suelo quemado. Cada tipo de combustible arde distinto:

  | Combustible | Arde (s) | Prob. por vecino cada 0,25 s | Saltos desde el origen |
  |---|---|---|---|
  | Pasto verde (praderas, bosque, tundra…) | 3 | 0,015 | 3 (después no prende) |
  | Pasto seco (bioma `dryGrass`, meseta) | 6 | 0,10 | sin tope |
  | Árbol (madera y hojas) | 14 | 0,06 | sin tope |

  En pasto verde se propaga poco y corto: se apaga a pocos pasos. En
  pasto seco avanza un frente que puede quemar una ladera. Un árbol arde
  largo, con llamas altas, y prende el pasto de alrededor.
- **No arden**:
  - el agua: el fuego no la cruza;
  - la arena de la playa, la roca, los acantilados y la nieve;
  - el pantano;
  - las construcciones (§4).
- **Se apaga solo.** Cada celda arde su tiempo y queda quemada.
  - Lo quemado no vuelve a prender hasta que se recupera, a los
    **240 s** (el pasto rebrota).
  - La mancha oscura se desvanece en ese tiempo.
- **Lluvia** (`clima.md`, lluvia `r` 0–1 en el lugar):
  - la probabilidad de prender un vecino se multiplica por
    `max(0, 1 − 2 r)`: la lluvia ligera frena el fuego y la fuerte
    (`r ≥ 0,5`) no deja que se propague;
  - el tiempo que arde, por `(1 − 0,7 r)`;
  - con `r ≥ 0,6` una flecha encendida se apaga al caer.

## 2. El modelo (`src/Features/Fire/Domain/FireField.cs`, Dart puro)

- **Celdas de 0,8 u.** Viven sobre el suelo. Su clave es el punto del
  suelo, cuantizado en una rejilla 3D de 0,8 u, y se empaqueta en un
  `int`.
- **Vecinos.** Son 8 direcciones en el plano tangente del centro de la
  celda, a 0,8 u, proyectadas al suelo. Para no pagar la proyección si
  no hace falta, primero se tira el dado y solo si sale se busca el
  vecino.
- **Paso fijo de 0,25 s** (`FireField.tick`), independiente de los
  cuadros.
- **Determinismo.** El dado es un hash de la semilla del mundo, la
  clave de la celda, el número de paso y la dirección. La misma semilla
  y los mismos encendidos dan el mismo fuego en cualquier PC.
- **Topes:**
  - **96 celdas ardiendo** (`maxActive`): con el tope lleno no se prende
    nada nuevo;
  - **512 celdas quemadas** recordadas; las más viejas se olvidan antes.
- **El combustible lo dice el mundo**, con `fuelAt(punto del suelo)`.
  Se guarda en caché por celda (hasta 4096; al llenarse, se vacía).
- **Serializable.** `toJson()` y `fromJson()` guardan el paso, las
  celdas que arden (clave, centro, combustible, tiempo restante, saltos)
  y las quemadas (clave, centro y paso en que se apagaron).

## 3. Rendimiento

- **Lógica:** < 0,1 ms por paso con 96 celdas, unas 300 proyecciones al
  suelo por segundo como mucho. Medido en `fire_field_test`, sin motor.
- **Vista:** 2 draws, instancias de llama (hasta 96 celdas + 48
  flechas) y de mancha quemada (hasta 256). Sin luces nuevas. Total
  < 0,5 ms con fuego activo.
- **Sin fuego:** los nodos se esconden y no se dibuja nada.

## 4. La base no se quema (v1)

- **Las construcciones no arden.** Las piezas de las bases, los pueblos
  y los santuarios son combustible `none`.
- **El fuego no entra en una base**: en el radio de la base más 2 u, todo
  es `none`. Así una flecha de fuego perdida o un incendio de pasto seco
  no borra la base de nadie.
- Más adelante, si el dueño lo pide: piezas de madera que se chamuscan
  sin romperse.

## 5. Fuentes de fuego

- **Fogatas colocadas** (`Items.fogata`), punto y radio 0,35.
- **Celdas que arden**, centro y radio 0,5.
- **Antorcha prendida** (2026-12-10): la llama de la mano cuenta como
  fuente (radio 0,25), así que prende flechas.
  - Clic mirando al pasto (mirada ≥ 0,45 hacia abajo): prende el pasto
    0,6 u delante.
  - Tenerla 0,6 s contra un tronco prende el árbol.
  - Las antorchas de pared no existen aún.

- **Arreglo (2026-12-11):** el combustible del pasto se busca con la
  dirección unitaria del punto (`sampler.sample(up)`), como el resto del
  juego. Antes se pasaba el punto entero, el bioma salía cualquiera y el
  pasto no prendía nunca; solo ardían los árboles. Lo mismo para el
  suelo donde cae la flecha (`_arrowGroundKind`).

### 5.1 Árboles quemados (2026-12-10)

- Cuando se apaga una celda de árbol, quien manda en el mundo quema el
  árbol de pie más cercano (≤ 0,9 u): pide `quemar`.
- El árbol queda como **tocón chamuscado** (30 % de su alto, oscuro) y
  suelta **carbón** (2–4, más si era alto). Rebrota como uno talado.
- Viaja en el coop (`quemado`) y se guarda con el mundo (clave `q`).
- `tree_burn_test`.
- **El árbol arde naranja (2026-12-11):** la llama grande sola se leía
  como un parche amarillo pálido. Ahora es naranja, con dos lenguas
  rojizas a los lados del tronco y 6 chispas que suben y se apagan. Va
  en el mismo draw de las llamas (tope `FireField.maxActive × 2 + 48`).

## 6. Coop (el dueño: «que se vea igual en coop», 2026-12-09)

**Manda el anfitrión.** No se usa la simulación determinista en cada
máquina: lo que arde depende de los árboles y las bases cargados cerca
de cada jugador y de la lluvia del lugar, y eso no es igual en todos.

- **El anfitrión (o el que juega solo) simula.**
  - Cada paso junta lo que cambió (`FireField.takeEvents`): celda que
    prende (clave, centro, combustible, tiempo que le queda, saltos) y
    celda que se apaga (clave y paso).
  - Lo manda en `f8fuego` con su paso.
  - Solo hay mensaje cuando algo cambia: unas pocas celdas por paso.
- **El invitado sigue** (`FireField.follower`):
  - no propaga ni apaga por su cuenta;
  - aplica los cambios (`applyEvents`) y toma el paso del anfitrión;
  - deja correr el reloj, para que lo quemado se recupere igual.
- **Prender desde el invitado:** su flecha encendida o su Bola de fuego
  piden `f8prende` con el punto. El anfitrión lo prende con sus reglas y
  lo manda como a todos.
- **Al entrar a la sala:** el fuego (`toJson`) viaja en `f3mundo` junto
  con el mundo (`CampController.worldExtra`).
- **Guardado:** se guarda con el mundo (`extra.fuego` en el JSON del
  mundo) y vuelve al cargarlo. Lo guarda solo quien manda en el mundo.
- **Límite:** el anfitrión decide qué arde con lo que tiene cargado. Lejos
  de él, un árbol que no cargó cuenta como el pasto de su bioma.

## 7. Tests

`fire_field_test` prueba:
- el pasto verde se apaga a pocos saltos;
- el pasto seco se propaga mucho más que el verde;
- el árbol arde más tiempo;
- no cruza el agua;
- la lluvia lo frena;
- el tope de celdas activas;
- lo quemado no vuelve a prender hasta recuperarse;
- el mismo resultado con la misma semilla;
- `toJson` y `fromJson` reproducen el mismo fuego;
- coop (`fire_coop_test`):
  - dos invitados que reciben los mismos `f8fuego` terminan iguales al
    anfitrión;
  - el invitado no propaga por su cuenta;
  - el guardado vuelve igual;
- el tiempo por paso.
