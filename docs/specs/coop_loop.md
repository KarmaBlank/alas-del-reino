# Spec: Loop jugable en coop (con carreras aéreas)

Estado: **Aprobado** (2026-12-05). El dueño aprobó todas las propuestas
de §8 («Sí, apruebo»). Pedido original: «genera un loop jugable para
jugar en coop» y «un modo de carreras aéreas».

> **Las carreras se quitaron del juego (2026-12-30, `textos_viejos.md`).** Todo lo
> que este spec dice de ellas (circuitos, aros, rayo dorado, podio, N) es
> historia. Sigue valiendo lo de santuarios, faroles y coop.

**Fase 1, retirada**:
- Hecho: circuito de 10 aros generado alrededor de donde estás (C),
  salida montada con cuenta regresiva y largada sincronizada en la sala
  (la da el anfitrión, con medio ping de corrección), aro siguiente
  dorado con su marca, impulso por aro (+2,5 al último), rebufo, tiempo,
  aro y lugar en pantalla, podio.
- Hecho después: flecha al próximo aro con distancia y ▲/▼; aletazo
  (F, cada 6 s, a menos de 5 u); plumas de poder entre aros (Q para usar
  la que llevas; ráfaga, neblina, remolino, escudo y viento a favor,
  repartidas según el lugar); carrera limpia con Mayús+C. El remolino va
  directo al que está justo adelante (no al aro) para hacerlo más simple.
- Circuito ×4 (óvalo de 600 × 350 u, ~150 u entre aros, pedido del
  dueño) y la salida apunta al primer aro.
- Arreglo: el aro dibujado estaba girado 90° respecto del que cuenta (el
  toro del motor va en el plano XZ) y casi no contaba los pasos. Ahora
  cuenta en los dos sentidos y con 30 % de margen.
- Hecho (v0.1.5): fundidos (aros, plumas, neblina, ráfagas y fantasma
  crecen y se encogen en 0,6 s, también al terminar); **revancha**: C en
  el podio repite el mismo circuito (en la sala la da el anfitrión);
  **fantasma** solo: se graba tu vuelta cada 0,1 s (`RaceGhost`) y en la
  revancha vuela tu mejor vuelta con la marca «Tu mejor vuelta»; el
  podio muestra tu récord en ese circuito.
- Arreglo (v0.1.5, «los poderes no se ven»): las plumas eran esferas de
  0,7 u a 5 u de la línea con ~150 u entre aros; casi no se veían ni se
  tomaban. Ahora son cristales de 1,5 u que giran y flotan, en **fila de
  tres** cruzando la ruta a mitad de camino (7 u entre ellas, se toman a
  4,5 u). Usar un poder o recibir un golpe muestra un soplo (bolitas
  blancas; violeta el remolino) y el escudo es un halo celeste alrededor
  del ave mientras dura.
  - 2026-12-05 (el dueño: «el escudo se ve súper mal»): ya no es un aro
    opaco flotando encima. Es una **burbuja de viento** (`shield.gdshader`,
    esfera de 1,8 u centrada en el ave): casi transparente de frente,
    borde celeste suave, tres rayitas blancas que giran acostadas y un
    pulso lento. No se dibuja por dentro (no tapa la primera persona) y
    se precompila al cargar (`WorldGame.warmUpExtras`).
- v0.1.6: las plumas se toman revisando todo el tramo de cada cuadro
  (a toda velocidad un cuadro salta metros), con radio 6 u. **Montaña
  rusa entre nubes** (pedido del dueño): el circuito sube a la capa de
  nubes (35 u sobre su base), la cruza en los aros 3–4 y 7–8 y baja en
  picada a los aros 5 y 10 (`RaceCourse.climb`). Sin nubes, el circuito
  bajo de siempre.
- v0.1.7: **N** (RB en el control) arma una carrera nueva en otro
  circuito, también desde el podio (C sigue siendo la revancha). Los
  poderes alcanzan más (pedido del dueño): ráfaga hasta 120 u en un cono
  de ±66° (antes 40 u y ±45°), aletazo a 9 u (antes 5) y el empujón
  corre ~8 u de lado (antes ~1,5 u, casi no se notaba).
- Aletazo («no hace nada», dueño): alcance 14 u (la posición del otro
  llega atrasada por el ping). Si no hay nadie al alcance igual se ve un
  soplo a tu lado y avisa por qué (no gasta la recarga); «F: aletazo»
  solo sale si hay otros corredores.
- Efectos para toda la sala (pedido del dueño): quien usa un poder manda
  `{'k': 'efecto', 'tipo', 'pos', 'a', 's'}` (soplo, remolino,
  escudo, escudo-roto) y todos dibujan el soplo; el golpeado (`a`) no lo
  repite porque ya lo ve al recibir el golpe. El halo del escudo de cada
  jugador lo ven todos y sigue a su ave; al romperse se va con un soplo
  celeste.
- Corte (pedido del dueño): 20 s después de que llega el primero
  (`RaceRules.cutoff`) la carrera se corta. Mientras tanto, los que
  siguen volando ven «Ya llegó alguien · quedan N s». Al cortar, quien no
  llegó deja de contar aros («¡Tiempo! Quedas N.º») y el podio pone a
  todos en orden (`RaceRules.standings`): los que llegaron por tiempo y
  detrás los demás por aros pasados y distancia al siguiente («sin
  llegar · aro 7/10»). El podio queda 12 s después del corte (8 s si
  llegaron todos). Cada uno corta con su reloj: con el ping puede variar
  unas décimas.

Encaja con la visión: RPG chill de fantasía, **sin combate**, el vuelo es
el centro y nunca debe ser un suplicio llegar a un lugar.

## 1. El loop en una frase

**Volar juntos hacia un lugar que llama la atención, despertarlo entre
todos y ganar algo que te deja volar más lejos.**

Una sesión típica (20–40 min, 2–4 jugadores):

1. Entran a la sala; el radar muestra dónde está cada uno.
2. A lo lejos se ve un **santuario dormido** (columna de luz tenue en una
   cima, isla o lago). Vuelan hacia allá juntando **plumas de luz** en el
   camino.
3. **Lo despiertan entre todos** (§4): un desafío corto que pide
   coordinarse, nunca reflejos de combate.
4. El santuario despierto abre su **circuito de carrera** (§3) y deja una
   recompensa para cada uno.
5. Corren el circuito (tantas veces como quieran); el mejor tiempo de la
   sala queda en el santuario.
6. Con las plumas mejoran el vuelo (§5): más techo y más cargas de
   impulso. Así llegan a santuarios más altos y lejanos, y el loop vuelve
   a empezar.

> **Cambiado el 2026-12-28** (`santuarios_y_mazmorras.md`): las plumas
> ya no aparecen; un santuario da poderes del viajero. Se quitaron el
> letrero «Santuario dormido», su marca en el radar y la explicación al
> acercarse. Lo de abajo sobre plumas queda como historia; siguen valiendo
> el guardado.
> Ya **no hay aros ni puertas**: llegar lo despierta
> (`santuarios_y_mazmorras.md` §2.1). De §4.1 y §4.3 solo siguen vigentes
> el pedestal y el fondo de los de agua.

## 2. Plumas de luz (lo que se junta)

- Motas brillantes que flotan en lugares lindos: cimas, bajo puentes de
  roca, entre las nubes, sobre lagos. Se ven de lejos (brillo suave, con
  fundido, nada aparece de golpe).
- Sus lugares salen de la **semilla del planeta**: todos ven las mismas.
- **Cada jugador junta las suyas** (propuesta): si tú la tomas, tu amigo
  la sigue viendo y también puede tomarla. Nadie le «roba» al otro.
- Se guardan por jugador en `%APPDATA%\alas_del_reino\progreso.json`
  (por planeta). En la sala solo se manda «tomé la pluma N» para un
  destello que ven todos.

**Implementado (2026-12-05)**, en `src/Features/Loop/`:

- Reparto (`FeatherField.cs`): el planeta se divide en celdas de
  170 u y cada celda tiene un 45 % de probabilidad de tener una pluma.
  Va en el suelo, en una cima (más de 25 u sobre el mar) o, si debajo
  el suelo queda por debajo de la capa de nubes, entre las nubes (22 %).
- Se ven hasta 420 u. Aparecen y se van creciendo y encogiendo (0,6 s).
  Son un rombo dorado que gira y sube y baja.
- Se toman pasando a menos de 4,5 u. Se mide todo el tramo recorrido en
  el cuadro, para que a toda velocidad no se salten.
- Archivo: `{"<semilla>": {"plumas": [...], "santuarios": [...], "premio": n}}`.

## 3. Carreras aéreas

> **En pausa (dueño 2026-12-11).** Las carreras aéreas (C, N, el rayo de
> un santuario) y el arco de vuelo de las pistas (§3.2) no se largan
> (`Paused.races`). Las plumas y los santuarios siguen.

- **Circuito**: 8–14 **aros de viento** (anillos de luz) entre puntos del
  terreno: entre montañas, por un cañón, rozando un lago, atravesando
  nubes. Generado por la semilla y el santuario, siempre volable con el
  ave (sin pasar por dentro de la roca, curvas que se pueden tomar a la
  rapidez de crucero).
- **Empezar**: cualquiera en la sala toca el santuario y elige
  **Carrera**. Los que estén cerca (≤ 150 u) entran; los demás ven un
  aviso «Carrera en el santuario de X» y pueden ir a mirar.
- **Salida**: todos aparecen montados en una línea de salida, con cuenta
  regresiva **3, 2, 1, ¡ya!** sincronizada con la hora de la sala (igual
  que el reloj del mundo, `coop.md` §5).
- **En carrera**: el siguiente aro brilla y una flecha en el borde de la
  pantalla lo señala si no se ve; el radar muestra a los rivales. Pasar un
  aro da un pequeño **impulso** (premia la línea limpia, no castiga el
  error). Saltarse un aro: hay que volver a él (sin descalificar).
- **Atajo amable**: quien va último recibe un poco más de impulso en cada
  aro (*rubber band* suave) para que la carrera sea divertida entre
  amigos de niveles distintos.
- **Meta**: tiempo de cada uno, podio de la sala y **mejor tiempo
  personal** guardado. Ganar no da más plumas que terminar (chill): da un
  adorno del santuario (p. ej. un color del ave).
- **Fantasma**: en las contrarreloj solo, el recorrido de tu mejor
  vuelta se ve como un ave translúcida.
- **Meterse con los demás** (pedido del dueño, 2026-12-05: «empujarse o
  tirar habilidades para frenar a los demás»). Siempre en broma: **nada
  te tira del ave ni te hace perder aros**, y lo peor que te pueden hacer
  es frenarte un poco (−30 % de rapidez, 1,5 s como máximo).
  - **Rebufo**: volar justo detrás de alguien te da impulso. Premia
    perseguir, sin botones.
  - **Aletazo** (sin recoger nada): pegado al costado de otro, un botón
    da un golpe de viento que lo desvía de su línea (lo corre de lado, no
    lo frena). Se recarga en 6 s.
  - **Plumas de poder**: flotan en fila de tres a mitad de camino entre aros. Al
    tomar una, te toca una al azar y la lanzas con otro botón:
    - **Ráfaga**: un soplo hacia adelante que empuja de lado al primero
      que alcanza.
    - **Neblina**: dejas una nube detrás; quien la cruza va más lento y
      ve borroso 1,5 s.
    - **Remolino**: una corriente en el siguiente aro del de adelante que
      lo hace girar un poco al pasar.
    - **Escudo de viento**: te protege del siguiente poder.
    - **Viento a favor**: un impulso para ti.
  - **Justo**: el que va primero saca más escudos y menos poderes de
    ataque; el último, más impulsos (se suma a la ayuda al último).
  - **Carrera limpia**: al empezar, el que la arma puede quitar los poderes
    (quedan solo el rebufo y el aletazo, o nada).
  - Todo se ve venir: cada poder tiene su color y su sonido, y una
    flechita avisa si algo viene por detrás.
- **Red**: eventos por el canal `eventos` (`carrera` con circuito y hora
  de salida, `aro` con índice y tiempo, `meta` con el total, `poder` con
  tipo, objetivo y hora). Cada uno mide su propio tiempo con la hora de
  la sala; el anfitrión arma el podio. El efecto de un poder lo aplica
  **quien lo recibe**, en su propia física: así el ping no produce saltos
  raros.

### 3.1 Dónde se corre (implementado 2026-12-05)

> **2026-12-07 (pedido del dueño): la C ahora agacha** (`primera_persona.md`
> §10). La carrera de un santuario despierto se larga **cruzando volando
> su rayo dorado** (`BeamGate`: 4 u del eje, de 3 a 140 u de alto); el
> rayo se rearma al alejarte 30 u. Desde el podio, cruzarlo es la
> revancha. N (o View en el mando) abandona la carrera en curso; sin
> carrera, N pide otro circuito. La carrera limpia (Mayús+C) queda para
> N con Mayús. Las pistas del atlas ya no largan carrera aérea con tecla
> (pendiente: su propia puerta, como el rayo).

El dueño pidió que la carrera sea un minijuego del mundo y no algo que
se lanza en cualquier parte. Por eso:

- Ya no hay C libre. C (o View) solo arma una carrera a menos de
  **120 u de un santuario despierto**. Lejos de uno, sale el aviso «Las
  carreras salen de los santuarios».
- Cada santuario tiene **su circuito**. La salida queda 14 u sobre el
  pedestal y el rumbo sale de su id (razón áurea). Así es siempre el
  mismo circuito, igual para todos, y el mejor tiempo sirve para la
  revancha.
- El invitado manda su salida junto con el pedido `pide`, y el anfitrión
  da la largada a todos desde ahí.
- Después vienen las **pistas de carreras** (punto de interés,
  `worldgen.md`) y el **altar de carreras** de la base
  (`loop_criaturas.md` §12.1). Hechos: el arco de vuelo de cada pista
  (§3.2) y el panel del altar (`carreras_tierra_agua.md` §5.1).

### 3.2 El arco de vuelo de las pistas (Aprobado, 2026-12-08)

Pedido del dueño: «terminar todo lo pendiente». Desde que la C agacha,
las pistas del atlas no tenían cómo largar la carrera aérea (quedó
«pendiente: su propia puerta, como el rayo»). Ahora cada sitio `track`
tiene un **arco de vuelo**:

- Un **aro dorado** de 6 u de radio, **de pie**, sobre el centro del
  sitio. Su eje es el rumbo de la carrera (el de siempre de la pista:
  razón áurea por su id). El borde de abajo queda **8 u** sobre lo más
  alto del suelo o del agua bajo él (se mira el centro y dos anillos de
  8 muestras, a 3 u y a 8 u). Un hilo de luz baja del aro al suelo, como
  en los aros de un santuario, para verlo de lejos.
- Aparece con fundido a ≤ **1500 u** y se va con fundido (se revisa
  cada 1 s). Es un solo aro y un hilo por pista: 2 dibujos, sin sombra.
- **Cruzarlo volando, montado en el ave**, larga la carrera aérea con
  salida en el centro del aro, hacia su eje. Desde el podio, cruzarlo es
  la revancha (igual que el rayo de un santuario). Caminando o en una
  compañera de tierra no cuenta. Se cruza como un aro de santuario (el
  plano, a ≤ radio + 1 u del centro), así no depende de la rapidez.
- Se rearma al alejarse **30 u** del borde del aro.
- Su nombre: «Arco de vuelo · N u» a ≤ 900 u; a ≤ 200 u, «Arco de vuelo
  · crúzalo volando en tu ave: carrera».
- **N** sin carrera, a ≤ 120 u de un arco, larga la misma carrera (como
  junto a un santuario despierto).
- En coop no cambia nada: la salida viaja en `pide` como la de un
  santuario, y el anfitrión da la largada a todos.
- Pruebas (`TrackAirGateTest.cs`): el aro está de pie sobre lo más
  alto del suelo, con su eje tangente; se cruza por el medio y no por al
  lado, en los dos sentidos y a 300 u/s; es el mismo cada vez; la salida
  es su centro hacia su eje.

## 4. Santuarios dormidos (lo cooperativo)

Uno por región (cada ~1,5 km), en un lugar destacado. Para despertarlo
hay que hacer **una** de estas cosas (cambia según el santuario):

- **Faroles**: 2–4 faroles alrededor; hay que encenderlos **casi al mismo
  tiempo** (ventana de 5 s). Solo se puede, pero con amigos es fácil.
- **Viento compartido**: subir en espiral por una corriente que solo se
  enciende mientras haya alguien en el centro.
- **Ofrenda**: llevar volando 3 luces sueltas desde lugares cercanos (cada
  jugador puede cargar una).

Al despertar: el santuario se ilumina (fundido de 3 s), el cielo de la
zona cambia un poco y queda marcado en el radar para siempre. Despierto
para todos los de la sala; el estado del mundo lo guarda el anfitrión
(`coop.md` §2: «cambios de los jugadores»).

**Implementado (2026-12-05), primera versión** (`ShrineField.cs`,
`LoopController.cs`):

- Solo están los **faroles**, que se ven como **aros de luz**:
  - El dueño no entendía qué hacer con los postes (2026-12-05), así que
    ahora son 3 aros de radio 4 que flotan 9 u sobre el suelo, en un
    anillo de 24 u.
  - Cada aro queda de canto hacia el santuario y tiene un hilo de luz
    que baja al suelo.
  - Apagados son celestes. Encendidos son dorados y se encogen mientras
    se les acaba el tiempo.
  - La ventana es de **8 s**, para que se pueda solo.
  - La primera vez que llegas a menos de 450 u sale el aviso «Vuela por
    sus 3 aros de luz…».
  - Mientras haya aros encendidos, el aviso cuenta cuántos van y cuánto
    le queda al primero que se apaga.
  - El pedestal y sus columnas **chocan**: van como obstáculos en
    `SceneryObstacles`. El viento compartido y la ofrenda quedan para
  después.
- Hay uno por celda de 1,5 km, puesto en el punto más alto de 14 muestras
  (a más de 6 u sobre el mar).
- Se ve un pedestal de piedra con 6 columnas y una columna de luz
  (`beam.gdshader`): azul pálida mientras duerme, dorada y más alta al
  despertar. Se ve desde 2,5 km.
- Se marcan en pantalla con una etiqueta: «Santuario dormido · N u»,
  «Faroles n/3», «Santuario despierto · C: carrera».
- Al despertar se ganan **5 plumas de premio**.
- Cada uno guarda en su archivo los santuarios que despertó.
- En la sala se mandan `farol` y `despierta`.
- Todavía falta que el estado lo guarde el anfitrión: hoy lo guarda cada
  jugador. La carrera ya es la del santuario (§3.1).

### 4.1 Arreglo y santuarios de tierra (Aprobado, 2026-12-07)

Pedido del dueño: «los santuarios no funcionan» (aros bajo tierra, a
veces no están los 3, pasar entre ellos no hace nada) y que haya
santuarios para monturas terrestres, porque ahora se empieza sin
criatura.

- **La causa**: en vector_math, `Quaternion.rotated` gira al revés que la
  matriz con la que el motor dibuja el nodo (`Matrix4.compose`). Los aros
  se dibujaban girados dos veces: en otro lugar (bajo tierra, lejos o
  dentro del cerro), y donde se veían no había nada que cruzar. Las
  columnas chocaban en otro lado por lo mismo. Ahora todo pasa por
  `ShrineFrame` (la matriz), con prueba de que lo dibujado coincide con
  lo que se detecta.
- **Paso real**: cada aro o puerta es un anillo (`ShrineGate`): cuenta
  cuando el tramo del cuadro **corta su plano** dentro del radio (+1 u
  volando, +0,6 u a pie). No depende de la rapidez ni de los cuadros.
- **Altura**: el aro de vuelo flota 10,5 u sobre **lo más alto del suelo
  debajo de todo su ancho** (centro y ±4 u), así que en una ladera no se
  mete en el cerro.
- **Dos clases** (`ShrineKind`), con el mismo pedestal y el mismo rayo:
  - **de vuelo**: como antes, en lo más alto de la celda; 3 aros de radio
    4 en un anillo de 24 u; **8 s**;
  - **de tierra**: en el lugar **más llano** de la celda (42 muestras),
    donde el círculo de 14 u alrededor es tierra firme (≥ 2 u sobre el
    mar) con pendiente ≤ 0,45. Tiene 3 **puertas de luz** de radio 2,5,
    paradas en el suelo (hundidas 0,4 u) y de frente al camino del
    círculo. Se pasan a pie o en montura terrestre en **24 s** (una vuelta
    de ~59 u: corriendo, ~10 s). Sin hilo de luz.
- **Cuáles son de tierra**: la mitad de las celdas, por semilla, y
  **todas** las que están a menos de 1,6 celdas (2,4 km) del inicio
  (`TerrainSampler.startDirection`): el primer santuario de la guía se
  despierta sin ave (`guia.md` paso 4). Si una celda no tiene un llano
  así, su santuario queda de vuelo.
- Los avisos dicen «puertas» o «aros» según la clase.
- La carrera sigue saliendo de **cruzar volando el rayo** de un
  santuario despierto (§3.1), de cualquiera de las dos clases.
- Mismo id por celda (lo guardado sigue valiendo); el de tierra puede
  estar en otro punto de la celda que antes.

### 4.2 El pedestal es suelo firme (Aprobado, 2026-12-07)

Pedido del dueño: «cuando te subes encima del santuario, empiezas a
deslizarte».

- **La causa**: el pedestal chocaba como un elipsoide achatado (techo
  redondo a 1,1 u). Para el suelo no existía: el suelo seguía siendo el
  terreno de abajo, y el empuje del elipsoide (solo de costado a pie) te
  sacaba por la curva.
- **Ahora**: arriba es un **disco plano** de radio 2,6 a 0,9 u del pie
  (lo dibujado), que se le da a la física como piso
  (`PlanetFlightWorld.floors`, `ShrinePedestal.floorAt`): un plano de
  verdad, sin pendiente falsa ni normal rara.
  - Cuenta solo mientras vas encima (dentro del disco y a no más de 0,35
    u por debajo del piso). Así, de costado no te sube de golpe; con un
    salto que llega al borde te paras.
  - El costado choca con un elipsoide **más bajo que el piso** (hasta 0,5
    u): empuja a quien llega de lado y nunca a quien está parado arriba.
    Las 6 columnas chocan como antes.
- `floors` es un mapa general de pisos chicos (cada controlador pone el
  suyo con su clave); el lomo de los colosales sigue en `deck`.

### 4.3 Santuarios de agua (Aprobado, 2026-12-07)

Pedido del dueño: aros en el agua o bajo ella, para pasar nadando o con
una montura acuática que bucea (fase5 hace el buceo).

- **Dónde**: en las celdas de costa **sin tierra alta** (donde no cabe uno
  de vuelo ni de tierra). Va en el primer lugar donde el fondo queda a
  6–60 u bajo el mar, bajo el pie y bajo los 3 aros. En el mar hondo no
  hay. Se usa el fondo (`FlightWorld.floorRadius`): no depende de las
  olas.
- **Cómo**: 3 **aros de agua** de radio 3 en un círculo de 12 u, con el
  centro 0,8 u bajo el mar. Asoman 2,2 u: se pasan **nadando por arriba**
  o **buceando por abajo**. El fondo queda al menos 1 u bajo el aro.
  - La ventana es de **32 s** (una vuelta nadando a ~2,3 u/s tarda ~22
    s); la holgura, 0,8 u.
  - El pedestal y el rayo están en el fondo: el rayo sale del agua y se ve
    de lejos.
  - La etiqueta y la salida de la carrera van sobre el agua.
- Los avisos dicen «Nada o bucea por sus 3 aros de agua…» y
  «Aros de agua n/3».
- La música y la construcción arman sus santuarios sin el fondo: para
  ellos no hay de agua. Hay que pasarles `seabed:` si deben verlos.

## 5. Progresión (usa la del vuelo, `flight.md`)

- **Decidido por el dueño (2026-12-05): «Impulso y estela».** El ave
  ya vuela libre (sin techo ni cargas). Cada nivel da:
  - **Impulso**: el impulso (Shift) acelera un +20 % más que el nivel
    anterior y deja pasar un +4 % de velocidad máxima mientras se usa
    (`FlightPhysics.boostScale` / `topSpeedScale`).
- **Sin estela (dueño, 2026-12-15).** Hubo una estela: una cinta de luz
  que salía de la cola del ave volando montada, de color según el nivel.
  Con la cámara detrás se leía como una caja celeste de bordes duros que
  tapaba el ave. El dueño dijo «la estela se ve como el culo» y, ante la
  propuesta de rehacerla como hilos en las puntas de ala, «la quitaría
  mejor». Se quitó entera (nodo, material `trail.gdshader` y su
  precompilado). Las plumas siguen dando solo el impulso, y los avisos
  dicen «El impulso (Shift) de tus voladoras rinde más».
- Umbrales propuestos: nivel 2 con 10 plumas, 3 con 30, 4 con 60, 5
  (libre) con 100. En una sesión de 30 min se juntan unas 15–25.
- Nunca se pierde nada. Sin inventario ni hambre por ahora (la
  supervivencia queda para después, como está acordado).

## 6. Qué se ve en pantalla

- Contador de plumas discreto arriba a la izquierda (sale 3 s al juntar
  una, luego se esconde, como el resto del HUD).
- Santuarios en el radar (ícono de luz; dormido apagado, despierto
  dorado).
  **Implementado (2026-12-06):** el santuario dormido más cercano entre
  los cargados (hasta 2,5 km) sale como punto dorado con su distancia.
  Lejos va pegado al borde. Se ve también jugando solo
  (`CoopController.extraBlips`).
- Carrera: tiempo grande arriba al centro, aro actual/total y posición.

## 7. Fases de entrega (cada una se juega sola)

1. **Carreras aéreas** (lo que pidió el dueño): un circuito de prueba
   cerca del inicio, aros, salida sincronizada, tiempos, podio,
   contrarreloj solo. Sin santuarios aún: se empieza desde un poste de
   salida.
2. **Plumas y progresión del vuelo**: juntar, guardar, subir de nivel.
3. **Santuarios**: despertarlos en coop, que abran su circuito.

## 8. Preguntas para el dueño

1. **Orden**: ¿empiezo por las carreras (fase 1) como propongo?
2. **Plumas**: ¿cada jugador junta las suyas (propuesta) o son
   compartidas (si uno la toma, desaparece para todos)?
3. **Recompensa**: ¿las plumas suben el vuelo (techo y cargas, propuesta)
   o solo dan adornos (colores del ave)?
4. **Carreras**: ¿solo montado en el ave (propuesta), o también una
   categoría a pie planeando?
5. **Rubber band**: ¿ayuda suave al que va último (propuesta) o carrera
   pura?
6. **Meterse con los demás** (§3): ¿rebufo + aletazo + plumas de poder
   como propongo, o algo más fuerte (p. ej. que un golpe sí te haga perder
   el aro)? ¿Qué poderes te gustan de la lista y cuál agregarías?
