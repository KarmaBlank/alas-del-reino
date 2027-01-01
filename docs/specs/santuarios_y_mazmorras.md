# Santuarios y mazmorras: razones para explorar

Estado: **fase A aprobada y hecha** (2026-12-28, pedido directo del dueño:
«que termines todo lo primero, que se pueda jugar, publicar y todo»). Las
demás fases (§5) siguen en **Borrador**: no se programan sin su sí.

## 1. Qué resuelve

Pedido del dueño (2026-12-28): «reevaluemos su propósito. ¿Plumas para
qué? Eso es de cuando el juego solo tenía aves […] pudieran ser un punto de
interés de exploración o de alguna mejora permanente para el jugador, pero
que se note […] como las torres del Breath of the Wild, o algún tipo de
poder. Aparte faltan las dungeons […] Si no, me quedo donde salí y hago
todo donde salí y nunca me muevo».

Lo que da hoy un santuario (`LoopController.cs`): 5 plumas, y el primer
nivel pide 10; solo mejoran a las voladoras; un punto de viaje que con el
primero no lleva a ningún lado; y un aviso de carrera, con las carreras en
pausa. Nada de eso se nota.

Regla nueva: **cada lugar al que vale la pena ir da algo que no se consigue
en casa y que cambia lo que puedes hacer.**

**Nada se marca** (dueño, 2026-12-28): «nada me lo tiene que marcar el
juego. Tiene que ser algo visual, algo que porque el jugador iba por ahí y
digo, oh, me interesa esto». Sin ◇, sin metros, sin etiquetas flotantes,
sin tarea en la guía. La misma idea de `mapa_y_marcas.md` §1.

### 1.1 Cómo llama la atención cada lugar

- **De lejos (> 800 u), la silueta**: algo que la naturaleza no hace,
  recortado contra el cielo. Santuario: anillos de piedra que flotan y
  giran despacio. Mazmorra: una puerta enorme en una ladera, un árbol
  hueco, una torre hundida.
- **A media distancia (200–800 u), algo que se mueve o cambia**: luz que
  sale de una grieta, aves que dan vueltas, de noche un brillo.
- **De cerca (< 200 u), un rastro**: piedras talladas en el pasto, un
  camino roto, un sonido que crece.
- **Desde cada lugar se alcanza a ver otro**: al salir, lo que queda
  enfrente es la próxima curiosidad.
- **El inicio**: apareces mirando hacia el primer santuario, a ~1 min, y
  nadie te dice que vayas.

Se comprueba con fotos sin interfaz desde 200, 800 y 1 500 u: si no se
nota sin que nadie lo señale, no está listo.

Qué se quita de lo actual: el paso 3 de la guía y su ◇ (`guia.md` §2), y
el letrero «Santuario dormido · N u · pasa por sus 3 puertas». Desde el
2026-12-28 (dueño: «Sí, quítalos»), tampoco hay letreros sobre los pueblos
(«caserío · 950 u») ni rombo del armero.

El mapa de la región que da un santuario menor muestra el **terreno**, no
íconos de lugares.

## 2. Los tres lugares

| Lugar | Qué haces | Qué te llevas |
|---|---|---|
| Santuario | llegar (§2.1) | un **poder** permanente o su mejora (§3.3) |
| Mazmorra chica (cada ~3 000 u, ~90 por mundo) | 2–4 salas, 5–10 min | equipo, material raro o un huevo |
| Mazmorra grande (una por continente) | 5–8 salas, usar tus poderes, vencer al guardián | un objeto o una criatura que no sale en otra parte |

**Cuántas (corregido el 2026-12-28).** El borrador decía 3 mazmorras por
mundo; el dueño: «¿no crees que es muy poco para un mundo completo?». Lo
es. El planeta mide 78 540 u de vuelta (5,2 h corriendo a 4,2 u/s, ~1 h
volando a 22 u/s) y tiene ~830 millones de u² de tierra (41–43 % en las
semillas 42, 7 y 1234). Con 3 quedaban a ~16 600 u una de otra: más de una
hora corriendo. Regla: **se reparten por distancia, no por cuenta**, a
~3 000 u (~12 min corriendo, ~2 volando).

Que no se repitan es la condición: salen de la semilla combinando salas,
tema según el bioma y qué poder piden. Si dos seguidas se sienten iguales,
faltan salas, no mazmorras.

Las plumas se quitan: ya no aparecen ni se cuentan. Las que alguien juntó
siguen guardadas y su efecto en las voladoras se queda. El viaje rápido
sigue en todos.

### 2.1 Llegar y ya (hecho, 2026-12-28)

El dueño: «que simplemente los santuarios aparezcan en lugares de interés
[…] cuando llegamos obtenemos la recompensa», y del tope: «ya alcanzaste tu
máximo poder, ahora cada santuario solo te desbloqueará un punto de viaje
rápido». Se descartó un reto por santuario: repetido en ~850 lugares cansa.

- **Sin aros, tiempo ni contador.** Llegar a 5,5 u del pedestal lo
  despierta (`Shrine.reached`), a pie, montado o volando. Los de agua, desde
  arriba: basta nadar hasta su luz. En coop basta que llegue uno y vale para
  todos los conectados.
- **Dónde** (`ShrineField`): de 42 lugares por celda se juzgan 16 y gana el
  que más llama la atención: **cima**, **orilla** o isla, **borde** de una
  bajada, o **llano** si no hay nada de eso. La semilla dice qué prefiere
  cada celda. Bajo el pedestal, pendiente ≤ 0,45. El del inicio no se mueve y
  no tiene otro a menos de 500 u.
- **Los primeros 12 dan poder**: 7 de planear y gancho (§3.3) y 5 de +10 de
  vida. Tope +50; antes no había, y con todos pasaba de 8 000.
- **Al llegar al 12** el juego lo dice una vez. Del 13 en adelante cada uno
  es un punto de viaje.
- **Viajar a un santuario es gratis**; a una fogata cuesta cristales
  (`construccion.md` §A.7). El teletransporte que construya el jugador
  (borrador, `progresion_y_automatizacion.md` §6.3) cuesta recursos y
  energía, pero va donde uno quiera.
- Los mundos de antes conservan cuántos despertaste; los santuarios pueden
  estar en otro punto de su celda.

Medido (semillas 42, 7 y 1234): 988, 993 y 988 santuarios sin los de agua;
un tercio en cimas, 30 % en orillas, un cuarto en bordes y 10 % en llanos.
Yendo siempre al más cercano que falta, en línea recta, el 7.º queda a
5 013–6 052 u (20–24 min corriendo) y el 12.º a 9 210–10 763 (37–43).
Elegir el lugar cuesta 0,6–0,8 ms por celda, una sola vez.

## 3. Los poderes: hilos del telar

No están en un lugar fijo: el santuario al que llegues te da el siguiente
que te falta, vayas para donde vayas.

Son del viajero, sirven con cualquier criatura y sin ella, y cada uno abre
lugares que antes no se alcanzaban.

| # | Hilo | Qué hace | Qué abre |
|---|---|---|---|
| 1 | Viento | **planeas tú**, sin criatura: en el aire, mantén Espacio y se teje una tela de luz entre tus manos | cruzar valles y barrancos, islas |
| 2 | Amarre | lanzas un hilo a una roca o un árbol y **te jala** | paredes, bocas de cueva, copas |
| 3 | Marea | buceas sin que se acabe el aire | fondo del mar, cuevas inundadas |
| 4 | Eco | un pulso que muestra criaturas, menas y cofres cerca | lo escondido |
| 5 | Lazo | tu criatura llega adonde estés, también en el aire | caer y montar al vuelo |

El de Viento es siempre el primero, en el santuario del inicio
(`HomeShrine`): uno más, a 150–315 u de donde apareces, en llano, sin
cerros que tapen sus anillos y con la escenografía despejada alrededor.
Medido: 165, 195, 285, 165 y 181 u en las semillas 42, 7, 1234, 99 y 2026
(39–68 s corriendo). Antes el más cercano quedaba a 3–4 min.

- **Se quitó «romper roca»** (dueño: «con el pico puedo destruir todo,
  básicamente»): el pico ya lo hace.
- **Planear no reemplaza a una voladora**: solo baja, no sube ni acelera.
  Sirve desde el primer minuto, cuando no tienes criatura, y después para
  saltar de la montura en el aire. No cansa a nadie y evita el daño por
  caída.

### 3.1 Planear (hilo de Viento)

Fuente: `flight/domain/Grapple.cs` (`FootGlide`), `threads/`.

- En el aire, a ≥ 0,6 u del suelo, **apretar y mantener Espacio** abre la
  tela; soltarlo la cierra.
- Solo baja. W acelera, S frena (3 u/s) sin darse vuelta, y se gira hacia
  donde miras a 2,2 rad/s. Si vienes más rápido (del gancho o de la
  montura), lo que sobra se pierde despacio (0,35 1/s).
- Una térmica sube, al 80 % de lo que sube a un ave.
- Con la tela no hay daño por caída. Sirve al bajarse de la montura en el
  aire.
- **Cómo se ve**: 19 hilos de adelante atrás y 8 de lado a lado
  (`WindCloth`) sobre un arco parabólico; el aire la infla y una onda la
  recorre. Se teje en ~0,35 s. Está en el mundo, encima y un poco adelante
  del viajero: la misma en 1.ª y 3.ª persona, y cuatro hilos la amarran a
  cada mano.

### 3.2 Gancho (hilo de Amarre)

El dueño: «una forma de movimiento en base al momentum […] que sea
smooth» y «te puedas tirar el gancho hacia la criatura y de una vez
montarte […] tanto en el aire como en el suelo».

- **Mantener Z** (o un botón del costado del ratón, o LB en el control)
  lo tira hacia donde miras; la punta va a 90 u/s. Soltar la tecla lo
  suelta. Sin blanco, el hilo sale y vuelve.
- Se prende del suelo, roca, árboles y obras; al agua, no.
- **El impulso se respeta**: jala con 34 u/s² hasta la rapidez de su
  nivel, nunca frena a quien ya va más rápido y entra en 0,16 s para no
  dar un golpe seco. Se siente el 55 % de la gravedad y WASD empuja de
  lado (11 u/s²), así que se columpia. Tope 26 u/s.
- El hilo no se estira: lo que te aleja se vuelve columpio. A menos de
  12 u se come la velocidad de lado (de 0,6 a 2,4 1/s); sin eso daba
  vueltas al ancla sin llegar.
- A 0,9 u del ancla suelta y da un saltito (3,6 u/s) para quedar encima
  del borde. Espacio suelta sumando 3 u/s hacia arriba.
- **Al soltarlo sales volando**: 0,06 1/s de arrastre y algo de control.
  Se junta con planear. De la caída se perdonan 4 u.
- **A tu criatura** (o tu ave): si se monta, el gancho te lleva y la
  montas de una, desde el suelo o el aire. Apuntarle tiene ayuda, más de
  lejos. Si está en la mira y se le ve alguna parte, manda ella aunque el rayo
  toque el pasto justo antes.
- **Costo**: el rayo se mide solo al tirar, no cada cuadro. El hilo y la
  tela son un solo dibujo (`PartBatch`).

**A las criaturas** se las agarra de cualquier parte que se vea (`criaturas.md` §17.10.11).

### 3.3 El orden y las mejoras

Lo que tienes sale de **cuántos santuarios despertaste** (`ThreadPowers`),
no de cuáles: no hay nada nuevo que guardar y los mundos de antes ya lo
traen.

| Santuario | Da |
|---|---|
| 1 | planear: baja 1,3 u/s, hasta 7,5 u/s |
| 2 | gancho: 45 u, jala a 15 u/s |
| 3 | tela 2: baja 1,0, hasta 9 |
| 4 | gancho 2: 60 u, 17 u/s |
| 5 | tela 3: baja 0,75, hasta 10,5 |
| 6 | gancho 3: 80 u, 19 u/s |
| 7 | gancho 4: 100 u, 21 u/s |
| 8 al 12 | +10 de vida cada uno |
| 13 en adelante | punto de viaje rápido |

Al ganarlo, el juego dice qué es y con qué tecla. Con `--prueba` están
todos. En coop, el despertar vale para todos los de la sala, como antes, y
planeando o colgado viaja en dos bits de la foto del jugador.

### 3.4 La silueta

Dos anillos de bloques de piedra (radios 24 y 15 u, a 40 u del pie; con la mitad se
veían como un punto desde el inicio) que
giran cruzados y despacio; al despertar se acuestan y giran más rápido.
Bloques, huecos y tonos salen de fórmulas (`ShrineRingMesh`). Son dos
mallas compartidas entre todos los santuarios.

## 4. Mazmorras

- **El pico no se la salta.** Sus paredes, puertas y pisos son de piedra
  antigua: el pico rebota, con chispa y sonido propios. La tierra de
  alrededor sí se pica, así que puedes llegar cavando hasta la pared, pero
  no atravesarla.

- Bajo tierra, con la boca visible de lejos. Aprovechan las cavernas
  (`cuevas_v3.md`) y las piezas de construcción, no otro sistema.
- Salas armadas por la semilla: entrada, 3–5 salas (una usa un poder, una
  es de pelea, una de camino) y el guardián.
- Tienen que ser físicas: abrir, empujar, prender, planear. Sin menús.
- En coop entran todos y el botín es para cada uno.

## 5. Fases

- **A (hecha)**: la silueta que se ve de lejos y sin marcas, el santuario
  del inicio, planear, el gancho y sus mejoras, y se quitan las plumas.
  Queda pendiente que un santuario revele el terreno en el mapa.
- **B**: una mazmorra chica bien pulida; cuando guste, las salas para
  repartirlas por el mundo.
- **C**: los otros tres hilos (Marea, Eco, Lazo), de a uno.
- **D**: las mazmorras grandes, una por continente.

Cada fase abre su detalle (números, presupuesto en ms, guardado y coop)
antes de programarse.

## 7. Que cada santuario valga la pena (Aprobado, 2026-12-31)

El dueño: los dos primeros se sienten increíbles; después «se pierde un poco como esa
sensación de que los santuarios me dan cosas buenas». Y nada de niveles.

**Por qué pasa**: del 3 al 7 son los mismos dos poderes con números mayores, del 8 al
12 son +10 de vida, y del 13 en adelante solo un punto de viaje. Son niveles
disfrazados. Además, el 12.º llega a ~40 min corriendo y quedan más de 970.

**Regla nueva: un santuario mayor te da algo que antes no podías hacer. Nunca un
número.**

### 7.1 Mayores y menores

- **Mayor** (~1 de cada 6): la silueta de los anillos, más grande y con el color de lo
  que guarda. Se sabe de lejos que ahí hay un poder. Quedan a ~2 200 u uno de otro.
- **Menor**: más chico. Punto de viaje gratis, cura a ti y a tu criatura, muestra el
  terreno de la zona en el mapa y a veces deja un **color de hilo** para tu tela y tu
  gancho.
- El del inicio y el siguiente que encuentres son mayores siempre: planear y gancho.

### 7.2 Los hilos (movimiento, con cualquier arma)

| Hilo | Qué puedes hacer | Se junta con |
|---|---|---|
| **Viento** | Planear | Todo |
| **Amarre** | Gancho | Planear, montar |
| **Impulso** | En el aire, un empujón hacia donde miras. Uno por salto; engancharte lo devuelve | Gancho → impulso → gancho |
| **Tirón** | El gancho trae cosas y enemigos livianos, y mueve palancas | Pelea, mazmorras |
| **Picada** | Caer a plomo y golpear el suelo sin daño | Desde la montura o un pilar |
| **Corriente** | Levantar una columna de aire donde estás | Planear con amigos, fuego |
| **Marea** | Respirar bajo el agua, nadar rápido y salir de un salto | Templos hundidos |
| **Eco** | Un pulso que deja ver lo escondido un momento | Cuevas, secretos |

- Con los **siete elementos** de la magia (`combate_v3.md` §6) son **15 cosas nuevas**.
- El lugar anuncia lo que da: la orilla, Marea; la cima, Corriente; el borde, Picada.
  Si ya lo tienes, da otro que te falte.
- **Junto al santuario hay dónde probarlo** de inmediato: un hueco, una corriente, una
  poza. Ninguna prueba obligatoria: se llega y ya (§2.1).
- Se quita el **Lazo**: tu criatura ya te atrapa en el aire (`combate.md` §17.10).

### 7.3 Lo que se va

- Las mejoras de tela y gancho: los dos salen **buenos desde el principio** (gancho de
  80 u a 19 u/s; tela que baja 1,0 u/s, hasta 9). Quien ya tenga más, lo conserva.
- El +10 de vida. Quien lo tenga, lo conserva.
- Se guarda **qué** poderes tienes, no cuántos santuarios: los mundos de antes se pasan
  solos al abrirlos.

### 7.4 Después del último

Nunca hace falta tenerlos todos. Desde ahí los mayores que queden dan colores únicos y
una visión de lo que pasa lejos: una ciudad, un titán, dónde estuvo la amenaza.

## Teclas del 2026-12-30

El gancho es la **Q** (`ui.md` §12.3).
