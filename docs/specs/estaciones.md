# Spec: Estaciones de crafteo, metal y colas de trabajo

Estado: **Aprobado** (pedido del dueño, 2026-12-10, por el orquestador).

Pedido del dueño: «Sí, crea mesas, las mesas tienen que estar bien
hechas… Que puedas automatizar también el crafteo… el crafteo que haces
vos en el Tab, no hay pedo, pero que puedas automatizar la creación de
cosas, todo lo demás, que ya sea por criaturas o por NPCs.» El metal
(fundir menas, hacha y pico de hierro, cobre para faroles y adornos) lo
aprobó el mismo día.

Se apoya en:
- `recursos.md` §7: el crafteo del Tab y las recetas.
- `construccion.md` §5.1 y §7: el horno, la mesa de cantero, la mesa de
  trabajo y los muebles que se colocan con el martillo.
- `inventario.md`: los cofres de la base.
- `picar.md` §14: las menas de cobre y de hierro que da el pico.
- `granja.md` §9: las ayudantes, que usan la cola de cada estación.
- `ui.md`: el estilo de los paneles y la regla de avisos (R11 §12).
- `coop.md`: el estado se comparte por pedidos al anfitrión y se guarda
  como JSON.

## 1. Las estaciones

Una estación es un **mueble de la base** que se coloca con el martillo,
como cualquier pieza libre (`construccion.md` §7). Fuera de una base no
hay estaciones.

| Estación | Pieza | Costo | Para qué |
|---|---|---|---|
| Mesa de trabajo | `mesa` | madera 6, piedra 2, cuerda 2 | Carpintería: armas, armaduras, monturas, amuletos, catalejo, cristal de viaje |
| Horno y fundición | `horno` | piedra 8, arcilla 4 | Cerámica (ladrillo, teja, vidrio, cemento) y **lingotes** |
| Telar | `telar` | madera 6, palo 4, cuerda 3 | Lana y tela: tela, cuerda de lana, alforjas, manto de plumas |
| Yunque y forja | `yunque` | piedra 6, lingote de cobre 2, madera 2 | Herramientas de cobre y de hierro |
| Mesa de cantero | `mesa_cantero` | piedra 6, madera 2 | Sillar |
| Leñera | `lenera` | madera 4, palo 4, piedra 2 | Leña sin ingredientes: un puesto de trabajo (`progresion_y_automatizacion.md` §4.5) |
| Fogata (cocina) | la fogata de la fase 3 | — | Los platos (`pesca_y_cocina.md`): sin cambios |

- El yunque pide **cobre**, que se saca con el pico de piedra. Hasta el
  2026-12-27 pedía hierro: el hierro pide un pico de cobre, que se hace en
  el yunque, y sin comprar no se podía avanzar (`ProgressionTest.cs`).
- La fogata sigue como hoy: se cocina desde el Tab, al instante, junto
  al fuego. No tiene cola.

## 2. Qué se hace dónde

- **El Tab** (`recursos.md` §7) sigue haciendo al instante lo básico, a
  mano: hacha y pico de piedra, cuerda de fibra, antorcha, fogata, lecho,
  martillo, grava, adobe, azada, regadera, jaula, dardos y la caña.
  También cocina junto a la fogata.
- **Lo avanzado se hace en su estación.** El Tab lo sigue listando, con
  la estación que pide («En el horno»), pero no lo fabrica. Se encarga
  en la estación (§4).
- Cambios de lugar:
  - la cuerda de lana pasa de la mano al telar;
  - las alforjas (de fibra y de lana) pasan de la mesa de trabajo al
    telar;
  - el manto de plumas pasa de la mesa de trabajo al telar.
- Recetas nuevas:

| Receta | Estación | Ingredientes | Sale | Se aprende al recoger | s por unidad |
|---|---|---|---|---|---|
| Lingote de cobre | horno | mena de cobre 2 | 1 | mena de cobre | 10 |
| Lingote de hierro | horno | mena de hierro 2, madera 1 | 1 | mena de hierro | 12 |
| Tela | telar | lana 2 | 1 | lana | 6 |
| Hacha de hierro | yunque | lingote de hierro 2, palo 2, cuero 1 | 1 | lingote de hierro | 14 |
| Pico de hierro | yunque | lingote de hierro 3, palo 2, cuero 1 | 1 | lingote de hierro | 16 |

- **Tiempo por unidad.** Una receta sin tiempo propio tarda lo de su
  estación: mesa de trabajo 6 s, horno 8 s, telar 6 s, yunque 10 s,
  mesa de cantero 4 s.

### 2.1 El hierro rinde más

- **Hacha de hierro:** cada golpe vale **1,6** golpes de piedra.
  - Un árbol de 4–8 golpes cae en 3–5.
  - También rinde 1,6 contra tocones, troncos y arbustos.
- **Pico de hierro:** cada golpe vale 1,6 contra las piedras del mundo
  (`recursos.md` §5.12).
  - Al picar el suelo (`picar.md`), por ahora cava como el de piedra.
    Un cráter más ancho queda para `picar.md`.
- Se usan igual que las de piedra, con el mismo aviso y el mismo vaivén.
  En la mano se ven como las de piedra. En la mochila, el ícono tiene la
  hoja y la cabeza de metal gris azulado, con filo claro.

### 2.2 El cobre

- **Farol de cobre** (pieza libre, de luz como el farol):
  lingote de cobre 1, vidrio 1, resina 1.
- **Veleta de cobre** (pieza de adorno, gira con el viento):
  lingote de cobre 2, palo 2.
- Las dos se aprenden al recoger el primer lingote de cobre.
- Son piezas de la obra: las hace `construccion.md` (malla, luz y giro).
  Aquí queda solo el lingote que piden.

## 3. Que estén bien hechas

- **Modelos facetados con detalle**, del mismo estilo que el resto de
  la obra:
  - la mesa de trabajo, con un serrucho, un mazo y virutas encima;
  - el horno, de piedra con boca de arco, chimenea y carbón;
  - el telar, de madera, con su urdimbre y un ovillo;
  - el yunque, de hierro sobre un tocón, con tenazas y el fuelle de la
    forja al lado;
  - la mesa de cantero, con cincel y bloques a medio labrar.
- **Fuego vivo en el horno.** Cuando trabaja, salen llamas y chispas de
  la boca y humo de la chimenea, y la boca alumbra como luz local
  (`recursos.md` §6): naranja, alcance de 4 u.
  - Con pedidos y sin nadie que atienda, solo queda un rescoldo, a un
    cuarto de lo de trabajando.
  - Sin pedidos, está apagado.
- **Chispas en el yunque.** Cada martillazo suelta 6–10 chispas que
  saltan y caen con gravedad.
- **El viajero trabaja.** Con el panel abierto, a menos de 2,4 u, y una
  unidad avanzando:
  - sigue de cara a la estación, como cuando apretó E;
  - golpea, como el vaivén de las herramientas, cada 0,9 s en el yunque
    y en la mesa de cantero, y cada 1,4 s en la mesa y en el telar;
  - en el horno, aviva el fuego con el mismo gesto, cada 2 s;
  - en el yunque saltan chispas, en la mesa de cantero lascas y en la
    mesa de trabajo virutas, en el instante del golpe.
- **Se ve el progreso.** Sobre la estación hay una barra fina con el
  avance de la unidad actual. Solo aparece a menos de 6 u y con algo en
  la cola.

## 4. La cola de cada estación

- **Panel.** E junto a una estación (a menos de 1,6 u) abre su panel,
  con el estilo de `ui.md`. El aviso bajo la mira es solo «E  Usar
  horno» (`ui.md` R11); Esc lo cierra y el juego no se pausa (R10):
  - **izquierda:** las recetas conocidas de esa estación;
  - **derecha:** la cola. Cada pedido muestra cuántas faltan, la barra
    de la unidad actual y «Faltan materiales» si no alcanza;
  - **abajo:** la bandeja con lo hecho que no cupo en un cofre, y el
    botón Recoger.
- **Encargar.** Clic en una receta la elige y muestra a la derecha qué hace, para qué
  sirve (`ItemUse`, sacado de los datos) y qué pide. Se encarga con «Pedir» o «Pedir 5»;
  Mayús+clic en la receta sigue encargando 5 de una vez. (2026-12-30, dueño: «se hace
  el pedido, pero no puedes ver la descripción».)
  - A lo sumo 8 pedidos por estación, y 20 unidades por pedido.
  - Al encargar, lo que lleves en la mochila para ese pedido se pone de
    una vez (el «adelanto» del pedido).
  - Lo que falte se toma de los cofres de la base al empezar cada
    unidad.
  - Clic derecho en un pedido lo cancela: su adelanto y la unidad a
    medias vuelven a la bandeja. Nada se pierde.
- **Pedido permanente** (`granja.md` §9.7). Clic derecho en una receta
  pone «mantener 20».
  - La estación hace mientras en los cofres de la base haya menos de 20
    del resultado. Al llegar, espera sin «Faltan materiales».
  - Nunca se acaba y no lleva adelanto: todo sale de los cofres.
  - Se cancela como cualquier pedido.
- **Materiales.** Cada unidad, al empezar, toma primero del adelanto de
  su pedido y lo que falte, de los cofres de la base, del más viejo al
  más nuevo.
  - Si no alcanza, el pedido espera («Faltan materiales») y la estación
    pasa al siguiente que sí se puede hacer.
  - Se vuelve a probar cuando cambian los cofres.
- **Quién trabaja.** Una unidad solo avanza mientras alguien **atiende**
  la estación:
  - un viajero con el panel abierto vale ×1;
  - una ayudante de la granja, criatura (`c:<semilla>`) o gente
    (`h:<id>`), vale ×0,75 (`granja.md` §9.7);
  - varios juntos suman, hasta ×2.
  - Si nadie atiende, la unidad se queda donde iba.
- **Entregar.** Al terminar una unidad:
  - si la encargó un viajero que la está atendiendo, va a su mochila;
  - si no, va al primer cofre de la base con lugar, del más viejo al más
    nuevo;
  - si no cabe, queda en la bandeja.
- **Si se desarma la estación**, el adelanto, la unidad a medias y la
  bandeja van a los cofres de la base. Lo que no quepa va a la mochila
  de quien hizo el último pedido.

### 4.1 La API de las ayudantes (`granja.md` §9)

Dart puro, en `src/Features/Stations/Domain/`:

- **Ver trabajo:** `StationState.openJobs(build, base)` devuelve, por
  cada estación de esa base con algo por hacer:
  - el pedido de ahora: el de la unidad a medias, o el primero que se
    puede empezar;
  - si a ese le faltan materiales (`missing`);
  - si es permanente, cuánto mantener y cuánto hay (`keep`, `have`);
  - quién la atiende ya.

  Los permanentes ya cumplidos no salen. La página lo pasa a la granja
  como su `StationJob`, sin la mesa de cantero.
- **Tomar trabajo:** el pedido `{'k':'est_atender','i':<estación>,
  'w':'c:<id de criatura>','on':true}`. Con `on: false` se suelta.
- **Entregar:** lo hace el anfitrión solo (§4). Al aplicar cada
  `est_hecho`, en cada PC, se avisa a la granja con
  `stationDone(estación, cofre)`. La ayudante que atendía lleva el
  bulto, que es solo lo que se ve.
- **Pedir:** `{'k':'est_pedir','i':<estación>,'r':<receta>,'n':<cuántas>}`,
  con `'m':<mantener>` si es permanente.

### 4.2 Quién la atiende (2026-12-31, pedido del dueño)

- El panel de cada estación que se automatiza trae «Quién la atiende»:
  quién lo hace ahora, quién sabe hacerlo («Que la atienda» se lo da) y,
  si no hay nadie, qué falta (un establo, una criatura de tal clase o un
  aldeano). `Crew.cs`, `FarmCrew.cs`.
- La estación se usa con la E desde 1,2 u, también con el martillo en la
  mano: al mirarla se esconde la pieza fantasma si no cabe nada.

## 5. Coop y guardado

- **Autoridad.** Como `BuildAuthority`: el anfitrión recibe los pedidos
  y emite cambios numerados; todos los aplican en orden.
  - Los pedidos son `est_pedir`, `est_cancelar`, `est_atender` y
    `est_recoger`.
  - Los cambios son `est_orden`, `est_cancelada`, `est_atiende`,
    `est_empieza`, `est_hecho`, `est_recogida` y `est_borrada`.
  - Los mensajes de red empiezan con `est` (`estpedido`, `estcambios`,
    `esthola`, `estmundo`).
- **Progreso.** El anfitrión avanza las unidades en su reloj. Cada
  invitado lo imita con quién atiende, solo para la barra. Al terminar,
  manda el anfitrión (`est_hecho`).
- **Cofres.** Tomar y dejar en los cofres de la base va en esos mismos
  cambios: todos tocan los mismos cofres en el mismo orden.
- **Guardado.** Va en `mundos/<semilla>/estaciones.json`, junto a
  `bases.json`. Lo escribe quien es anfitrión o juega solo.
  - Se guardan los pedidos, sus adelantos, la unidad a medias con lo
    que le falta, y la bandeja.
  - Quién atiende no se guarda: al cargar, nadie atiende.

## 6. Pruebas

- **Dominio:**
  - qué receta va en qué estación;
  - encargar con adelanto;
  - tomar de los cofres;
  - esperar por materiales;
  - avanzar por quién atiende;
  - entregar a la mochila, al cofre y a la bandeja;
  - cancelar sin perder nada;
  - el pedido permanente, que espera al llegar y vuelve a hacer;
  - desarmar la estación;
  - guardar y cargar;
  - un invitado que aplica los mismos cambios queda igual.
- **El hierro:**
  - el hacha de hierro tumba un árbol de 8 golpes en 5;
  - el pico de hierro parte en menos golpes.
- **Fotos:** con `--foto-estaciones`, cada estación de cerca, el horno
  encendido y el yunque con chispas.

## 7. Presupuesto

- **Por cuadro:**
  - las colas son un recorrido de pocas estaciones a 10 Hz: menos de
    0,05 ms;
  - fuego, humo y chispas, solo de las estaciones a menos de 25 u:
    menos de 0,2 ms.
- **Mallas:** cada estación pesa menos de 1 500 triángulos, dentro de la
  malla de su base (sin llamadas de dibujo nuevas por estación).
