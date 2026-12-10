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

## 2. El modelo (`features/fire/domain/fire_field.dart`, Dart puro)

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
- **Antorcha.** La de la mano no cuenta: con el arco la izquierda no
  la lleva. Las antorchas de pared no existen aún.

## 6. Coop

- **Lo que se manda:** el anfitrión recibe cada encendido (punto del
  suelo y paso), y el campo es determinista desde ahí.
- **Al entrar,** un invitado pide el `toJson()` completo.
- **Pendiente:** la mensajería de red no está conectada en v1; el estado
  ya se puede serializar y reproducir.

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
- el tiempo por paso.
