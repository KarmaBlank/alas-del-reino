# Spec: Rediseño del loop — criaturas, doma, combate por fases en zona y vida en el mundo

Estado: **Aprobado** (2026-12-05, v3, con las recomendaciones de §20:
Códice, doma por vínculo, Pulso/quiebre/elementos de Ecos, no se pierde
nada al morir, orden de fases de §19). **v4 aprobada** el mismo día
(«dale, aprueba»), con las preguntas abiertas de §22.

**Fase 0 hecha en código (2026-12-05), falta probarla jugando**:
- Cámara de 1ª persona a la altura de los ojos (`FlightTuning.eyeHeight`).
- Caída normal o paracaídas según la altura (`FallPose`).
- Esquiva (`FlightPhysics`, Ctrl o LT).
- Vida, daño por caída alta y reaparición con blanco
  (`src/Features/Player/Domain/Health.cs`; arco de vida junto a la mira).

En coop todavía no se ve la rodada de los demás: va con la fase 7. Las
habilidades del ave (§4.5) se mueven a la fase 5 y la esquiva montado,
a la fase 6. La ampliación de `mundo_vivo.md` está en Borrador.

Pedido del dueño (resumido): rediseñar el loop desde el inicio. Mundo
tipo *Cómo entrenar a tu dragón* con la estructura de *Palworld* /
*Pokémon Leyendas Arceus*: criaturas míticas que se doman, te siguen, se
montan y pelean. Juego **chill**: no es survival de arco (nada de comer,
beber ni enfermarse). El dueño pidió que yo decida cómo se doma (§5).

Cambios de la v2 (segundo mensaje del dueño):
- El combate usa **exactamente la regla «Por fases» de Ecos del Tiempo**
  y ocurre en una **zona de pelea** que se genera en el mundo, al estilo
  *Baldur's Gate 3*: dentro todo afecta, fuera nada (§6).
- Cómo funciona todo en **coop** (§6.6, §15).
- ~~El hambre es de las monturas~~: quitada el 2026-12-13; la estamina
  solo mueve el boost (§4.2–4.3).
- **Criaturas acuáticas**, monturas que nadan, monturas terrestres que
  casi no avanzan en el agua y peleas en el agua (§4.4, §6.4, §7).
- **Bestiario de 151 criaturas** procedurales, cada familia de una
  cultura distinta (§7).
- **Carreras aéreas, terrestres y acuáticas**, con cristales de
  habilidad, en zonas del mundo o con un altar que construyes. También
  eventos de peleas (§12).

Cambios de la v3 (tercer mensaje del dueño):
- **Objetivo**: completar el bestiario de 151, que no se llama Pokédex:
  propongo **Códice** (§7.0). Sin historia lineal.
- **Aldeas, entrenadores, una ciudad con liga y legendarios** (§12.3,
  §7.5).
- **Noche**: se duerme para pasarla; de noche salen más criaturas y
  algunas atacan (§9.6).
- **Vida, daño por caída alta y reaparición** en la última fogata o cama
  donde descansaste, o en la fogata que elijas (§14.1, §9.6).
- La base **crece** a medida que construyes (§9.5).
- **Fauna de caza** comestible, aparte de las criaturas domables, y
  **cocina** como la de Ecos del Tiempo (§7.6, §9.7).

Cambios de la v4 (cuarto mensaje del dueño):
- **Lo básico**: inventario, barra de herramientas, cómo se craftea y
  una UI buena que **no baje los FPS** (§21).
- **Todos pueden editar** las bases en coop, se pueden tener **varias
  bases** y hay **viaje rápido que cuesta** (§9.8).
- **Stats de monturas al azar**, como los caballos de *Breath of the
  Wild*: todas sirven, las buenas se notan, y una al máximo nunca tiene
  hambre ni se cansa. Cruzar el planeta toma de 1 h (la mejor) a 1 h 15
  (la peor) en el aire (§4.6).

Este spec es el **paraguas**: dice qué es el juego, cómo encaja todo y en
qué orden se hace. Las fases 0 y 1 traen el detalle suficiente para
implementarse con este spec. Cada fase siguiente abre (o actualiza) su
spec detallado como Borrador antes de programarse (p. ej.
`criaturas.md`, `combate.md`, `construccion.md`), con una aprobación
corta del dueño.

Este spec **cambia la visión** del `CLAUDE.md` («sin combate»). Al
aprobarlo se actualiza el `CLAUDE.md` (texto propuesto en §18).

---

## 1. La idea en una frase

Llegas a un mundo de islas y continentes con tu **ave pequeña**, lo
exploras libremente y te haces amigo de sus **criaturas míticas**:
algunas te llevan volando, corriendo o nadando, otras pelean a tu lado
**por fases** en zonas de pelea, todas te acompañan. Con lo que recoges
construyes una base bonita, tipo Ghibli, con tu fogatita; pescas,
buceas, talas y corres carreras con tus amigos.

**El objetivo**: completar el **Códice**, las 151 criaturas (§7.0). No
hay historia lineal ni misiones obligatorias: apareces, ya tienes tu
ave, ya puedes volar, y haces lo que te llame la atención: talar,
construir tu casita, pescar, domar, ir a una aldea, retar a la liga o
buscar un legendario. Todo el planeta tiene algo de interés.

**Survival sin lo pesado**: recoges, talas, cazas, construyes, pescas y
cocinas, pero **el jugador no tiene sed ni enfermedades**, y su hambre
es suave: con la barra en 0 no hay impulso, esquiva ni regeneración, y
nunca mata (desde el 2026-12-14, `progresion_y_automatizacion.md` §3). Sí
tiene **vida**: la pierde con una caída alta o si lo atacan de noche, se
recupera sola y, si llega a 0, reaparece en su fogata o cama sin perder
nada (§14.1). Las monturas se cansan y tienen hambre (§4.2–4.3), y eso
solo quita el sprint. No hay oleadas que ataquen tu base y ninguna
criatura del Códice muere: en combate **se cansan**.

## 2. Qué se conserva

- Vuelo, caída libre, cámara, agua, nubes, hierba, ciclo de día.
- El **generador de aves míticas** (`mount/domain/BirdGenome.cs`):
  pasa a ser la familia de aves del bestiario (§7).
- El ave montura actual (`mount.md`) pasa a ser una de las **aves
  grandes** que se pueden domar.
- **Carreras aéreas** (`coop_loop.md`): quedan como minijuego y se
  amplían a terrestres y acuáticas (§12). Las plumas de poder pasan a
  ser **cristales de habilidad**.
- **Coop** (`coop.md`): todo lo nuevo se diseña para la sala (§15).

## 3. El inicio

1. Apareces de pie, **sin criatura** (2026-12-07, pedido del dueño), en
   una loma con vista a un punto de interés llamativo. El bioma (y por
   eso tu primera criatura) depende de dónde apareces, al azar. Cerca
   hay un ave grande salvaje que se puede domar (`combate.md` §14,
   pregunta 2; `mount.md` §16).
2. Un único mensaje, suave y sin tutorial forzado:
   **«Este mundo es tuyo. Explora libremente.»** Debajo, en pequeño, las
   teclas básicas; se desvanecen solas a los 12 s o al moverte.
3. No hay misiones obligatorias. Lo que guía es la vista: siempre se ve
   al menos un punto de interés desde donde estás (§8).
4. En coop todos empiezan igual, juntos y sin criatura.

## 4. Monturas (el ave y las demás)

Todo lo de esta sección vale para **cualquier montura**: aves
(vuelan), terrestres (corren) y acuáticas (nadan). Cada montura tiene
**su propia** estamina y su propia saciedad.

### 4.1 Ave inicial y crecimiento

- **Pichón** (inicial): ~1,4 u de punta a punta (el ave grande actual
  mide 2,5). Montable. Linaje al azar según la semilla del jugador.
- Crece con el cuidado (comer, volar, descansar): **pichón → joven →
  adulta**, en unas 2 h y 5 h de juego. Al crecer sube su tamaño, su
  estamina máxima y gana habilidades (§4.5). El crecimiento es un
  fundido del tamaño de ~10 s, nunca un salto.
- Reemplaza la progresión de alas actual (`FlightAbilities`): los niveles
  pasan a ser las etapas del ave.

### 4.2 Estamina (v2, 2026-12-13, pedido y aprobado por el dueño)

Reemplaza la versión de la fase 1 (crucero al 80 %, aleteo que gasta,
recuperación distinta posada o en térmica), que nunca se programó.

- La estamina **solo mueve el boost de Shift** de la montura: impulso
  al volar, galope al correr, nado rápido al nadar. Vale igual para el
  ave y para las criaturas de tierra, agua y anfibias.
- **Sin estamina la montura avanza a su velocidad normal**, solo que sin
  boost. Nunca se frena por debajo de lo normal, nunca se cae ni se
  pierde.
- Números (`MountStamina`, dominio, a paso fijo):
  - máxima **100** × equipo × (1 + comida);
  - el boost gasta **25/s** × equipo, solo mientras de verdad avanza
    (volando siempre; en tierra o agua, con dirección puesta);
  - se recarga sola a **14/s** × equipo × (1 + comida), **0,6 s** después
    de soltar Shift;
  - al vaciarse, el boost vuelve recién con **20** (sin tartamudeo de
    Shift a medio llenar).
  - Equipo: el amuleto de aliento da máxima ×1,2 y la silla del ave
    gasta ×0,85; la silla de cuero de la criatura, máxima ×1,15, y su
    stat de vida la sube como dice `criaturas.md` §17.6; la silla de
    juncos y el amuleto de brío recargan ×1,25.
- **Comida** (`pesca_y_cocina.md` §6.5): con el efecto «estamina +N %»
  de un plato, la máxima y la recarga suben N % mientras dure. Un
  **bocado** (cualquier comida que la montura come: bayas, pez, cosecha
  o plato) recarga de golpe **30**. Al terminar el efecto la máxima
  vuelve sola; si sobraba, baja con un fundido de 1 s.
- **Barra**: arco a la **derecha de la mira** (la vida va a la
  izquierda), visible **mientras montas** (con fundido al montar y al
  bajar). Algo más ancho que el de la vida (84 px, con borde oscuro
  suave): montado, la cabeza de la montura queda detrás de la mira. Verde salvia; con el efecto de comida se dibuja dorado y el
  arco se alarga en proporción a la máxima (hasta +50 %). Vacía y
  recargando, parpadea suave hasta llegar a 20.
- La estamina es de quien monta (cada jugador la suya, local): no viaja
  en el coop.

### 4.3 Hambre de las monturas: **quitada** (2026-12-13)

- Las monturas **no tienen hambre** ni saciedad (decisión del dueño). La
  comida sirve para la estamina (§4.2), para domar (`criaturas.md`
  §17.12) y para pelear.
- El amuleto de saciedad pasa a ser el **amuleto de brío** (mismo
  objeto guardado): la estamina se recarga 25 % más rápido. La silla de
  juncos de las criaturas, igual.
- Las partidas viejas que guardaban la saciedad la ignoran al cargar.

### 4.4 Agua

- **Aves**: se posan en el agua, flotan y reman despacio. **Zambullida
  corta** (estilo alcatraz) en picada: entra ~3 u y sale sola; sirve
  para atrapar peces cerca de la superficie. Espacio despega con
  salpicadura (15 de estamina). Al salir se sacude las gotas; plumas
  mojadas 5 s: planea un poco peor.
- **Terrestres**: al entrar al agua van **cada vez más lento** según la
  profundidad relativa a su altura: a la altura de las patas, 70 %; al
  pecho, 35 %; al lomo, 10 % (casi no avanza). Aviso suave: «Tu montura
  no nada bien», con la sugerencia de bajarte o cambiar de montura. Unas
  pocas especies terrestres nadan bien (lo dice el bestiario).
- **Acuáticas**: nadan en la superficie y **bucean** con el jugador
  encima (el jugador respira mientras va montado). En tierra se arrastran
  muy lento, igual que las terrestres en el agua.
- Bajarse en el agua deja al jugador nadando (`water.md`).
- **Cómo se consigue una acuática** (pedido del dueño, 2026-12-08: «no
  sé cómo conseguir una montura acuática»): en cualquier costa. La
  ranura de la orilla de cada celda (`criaturas.md` §5.1.1) pone en
  pantanos, playas, orillas de lago y bahías una montura de agua o
  anfibia que se doma con **peces** (caña: 3 palos y 2 cuerdas). El
  Códice (J) dice de cada montable, aun sin verla, qué montura es y
  dónde vive (`criaturas.md` §8.2.1); el panel F1 lo resume
  (`guia.md` §4).

### 4.5 Habilidades del ave

Cada linaje tiene **una habilidad propia** (de joven) y una segunda de
adulta. Regla general: **cada habilidad tiene un efecto claro en la
física, un efecto visual procedural y un sonido**; nada es solo un
número. Las demás monturas siguen la misma regla (sus habilidades salen
de `criaturas.md`).

| Linaje | Joven | Adulta |
|---|---|---|
| Fénix | **Estela ígnea**: impulso que deja una estela de chispas que calienta el aire (crea una térmica corta detrás). | **Renacer**: a 0 de estamina, una vez cada 3 min, recupera 50 con un estallido de luz. |
| Garuda | **Picada sónica**: en picada > 20 u/s rompe un anillo de aire (onda visible) que espanta peces y aves pequeñas y da +30 % de velocidad 2 s. | **Garras**: agarra objetos y troncos y los lleva (transportar madera a la base). |
| Hamsa | **Surcar**: vuela rasante sobre el agua sin gastar estamina (deja una estela en V en el agua). | **Velo de agua**: bucea más hondo y más tiempo. |
| Adarna | **Canto**: una melodía corta que calma a las criaturas cerca (ayuda a domar, §5); notas visibles que flotan. | **Arcoíris**: el canto deja un arco de luz que da impulso gratis a quien vuela a través (coop). |

El jugador también tiene **pocas habilidades propias** sin montura:
saltar, **esquivar** (§14), planear corto con las alas de luz, agacharse
(sigilo), silbar (llamar a una criatura) y bucear.

### 4.6 Stats de las monturas (al azar, como los caballos de BotW)

Regla del dueño: **todas las monturas sirven**; las buenas se notan,
pero la peor nunca castiga. Mejor montura = llegar antes, nada más.

- Cada criatura montable nace con **cuatro stats al azar** (de su
  semilla individual), que se ven como estrellas (1–5) en el Códice y al
  montarla:
  - **Rapidez**: crucero y tope del sprint.
  - **Aguante**: estamina máxima y cuánto gasta el sprint.
  - **Apetito**: cuánto le dura la saciedad.
  - **Brío**: qué tan rápido recupera la estamina.
- Cada stat tiene un **potencial** (el techo, al azar) y un **valor
  actual** que sube hacia el potencial al subir de nivel y con el
  vínculo. El potencial no se cambia: por eso vale la pena buscar una
  buena (o criar una de huevo de padres buenos, §7.4).
- **Al máximo** (5 estrellas de potencial y nivel máximo): **nunca tiene
  hambre**, **la estamina no baja** y va al tope de su especie.
- **Meta de tiempos en el aire** (planeta de radio 12 500, vuelta
  completa ≈ 78 500 u): **dar la vuelta al planeta** volando derecho
  toma **~1 h** con la mejor ave (sprint sostenido ≈ 22 u/s, sin
  paradas) y **~1 h 15** con la peor (promedio ≈ 17,5 u/s contando
  crucero, sprints y paradas para comer o recuperar). El tope de
  rapidez de la especie y el rango de las stats se ajustan para que
  esos dos tiempos se cumplan; hay un test que simula el viaje con la
  peor y la mejor montura y los mide.
- **Terrestres y acuáticas**: el mensaje del dueño quedó cortado aquí.
  Propuesta: misma regla (la peor llega un 25 % más tarde que la
  mejor), con topes más bajos que las aves (terrestres ≈ 65 % y
  acuáticas ≈ 55 % de la rapidez del aire), porque no vuelan derecho:
  rodean montañas y mares. Ver pregunta 1 de §22.
- El pichón inicial (§4.1) también tiene stats al azar; al crecer suben
  hacia su potencial.

## 5. Cómo se doma (mi decisión)

**Doma por vínculo**, inspirada en ganarse la confianza (como en *Cómo
entrenar a tu dragón*), sin bolas de captura.

Cada criatura salvaje tiene un **temperamento** (tímida, curiosa,
territorial o dormilona) y un **medidor de confianza** (0–100) que se ve
como un círculo suave sobre su cabeza solo cuando estás cerca y
agachado.

Tres caminos que se combinan; ninguno es obligatorio:

1. **Acercarse con calma**: agachado, sin correr ni volar, de frente o
   de lado (no a sus espaldas: la asusta). Cada segundo cerca y tranquilo
   suma. Si te mueves brusco, la tímida se aleja, la territorial te
   desafía (abre una zona de pelea, §6) y la dormilona ni se entera.
2. **Ofrecer su comida favorita**: se la lanzas o se la das en la mano.
   La favorita suma mucho; otra comida suma poco. El bestiario anota la
   favorita cuando la descubres (la ves comiendo en el mundo).
3. **Ganarle un combate** (§6): una criatura vencida no queda herida;
   queda **cansada y en calma** 30 s, y en ese tiempo la confianza sube
   cuatro veces más rápido. Es el camino de las territoriales.

**Cierre**: al llegar a 100 aparece el gesto final: **extiendes la mano**
(mantén E) y la criatura apoya la cabeza en ella. Animación procedural
de las dos partes (brazo con IK, cuello de la criatura que se acerca).
Desde ahí es tu compañera, con un nombre que puedes cambiar.

Además, el **Canto** de la adarna (§4.5) y algunas melodías (§13) calman:
suman confianza a todas las criaturas cerca.

Si te alejas, la confianza baja despacio (no de golpe). Una criatura
que estuvo a punto te recuerda: la próxima vez empieza en 30.

En coop: la confianza es **de cada jugador** (dos jugadores pueden
domar cada uno su criatura); si dos intentan la misma, la doma quien
llegue primero a 100 y la criatura sigue existiendo para el otro como
salvaje de la misma especie más adelante (no se pierde nada).

**Doma v2 (2026-12-07, pedido del dueño; detalle en `criaturas.md`
§17).** Se empieza sin criatura y se doma por **dos caminos**:

- **Por comida**: le das de comer, **te sigue** y le sube el
  **corazoncito** (5 corazones; la favorita da uno). Con **3 corazones**
  la domas con «Mantén H».
- **Por pelea** (hostiles): la derrotas, queda **cansada y rendida
  30 s** (no muere), le apoyas la mano con «Mantén H» y se levanta a tu lado.

Cada compañera tiene **nivel** (1–30), **vínculo** (5 corazones),
**3 casillas de equipo** (silla, protección y amuleto, como las 3 del
jugador), **mejoras** (vida, fuerza, defensa y rapidez, con tope por
corazones) y su **ficha** de habilidades (a pie, montado y la que tú
sueltas). El menú lo lee de `CompanionSheet`.

### 5.1 Tus criaturas

- **Un solo nombre (2026-12-15, dueño, 0.5.4).** «Compañera» y
  «montura» confundían: para el jugador son **tus criaturas**.
  - Todo texto dice «tu criatura» (el establo, los avisos, los
    controles, las aldeas).
  - El Códice agrupa primero por **Se monta / No se monta / Fauna** y
    después por bioma («Se monta · Pradera»).
  - El rótulo de la esquina dice el nombre de la equipada y qué hace la V
    (`criaturas.md` §7.1).
  - La ficha dice qué hace: «Se monta: te lleva y pelea contigo montada»
    o «Te acompaña: te sigue, pelea a tu lado y ayuda con su habilidad».
    Sus habilidades dicen «Se monta: tierra / agua / aire / agua y
    tierra».
  - Las estrellas de la ficha se llaman «Potencial» (no «Montura»).
  - Debajo del nombre: «de pradera, pelaje denso · se monta».
  - En el código siguen `companion` y `mount`.

- **Grupo**: llevas hasta **4** compañeras además de tu ave; el resto
  descansa en el **establo** de tu base (§9). Una sola **fuera** a la
  vez.
- **Sacar**: R saca o guarda la última; **mantener R** abre una rueda
  con las 4 del grupo (las teclas 1–8 son de la barra de herramientas,
  §21.2). Aparece con un fundido de luz y te **sigue** a una distancia
  según su tamaño.
- **Llamar** (silbido, G): viene corriendo, volando o nadando hacia ti.
- **Montar** (E cerca) si es grande.
- **Cambiar de montura** sin bajarte: la misma rueda (mantener R)
  estando montado guarda la actual y saca la otra debajo de ti (fundido
  de 0,4 s). En el agua
  sirve para pasar de una terrestre a una acuática sin hundirte.
- Las chicas no se montan, pero pelean y algunas ayudan (recogen bayas,
  iluminan, encuentran huevos).
- Cada criatura tiene **una habilidad fuera de combate** (romper rocas,
  nadar con el jugador encima, trepar paredes, dar luz, cavar…) y sus
  **técnicas** de combate (§6.5).

## 6. Combate de acción en tiempo real (v2, 2026-12-07)

El detalle manda en **`combate.md`** (v2). Resumen:

- **Tiempo real y en primera persona** (también en tercera), con el
  *feeling* de un juego de acción en primera persona y nada de su
  complejidad. Reemplaza la regla «Por fases» de Ecos (v1).
- **Tú peleas** con lo que lleves en la mano: combo débil (3 golpes),
  fuerte (mantener) y bloqueo con **parry** si es justo a tiempo. Arco
  que se tensa y dispara flechas con física. **Postura** en vez de
  estamina (`mundo_vivo.md` §12.3).
- **Equipo de 3 casillas**: armadura, mano (la barra) y complemento.
- **Una sola criatura afuera.** A pie pelea sola y **carga una
  habilidad que tú sueltas (Q)** para hacer combos con ella. Montado,
  tus clics son las técnicas de la montura.
- **Empieza solo si un golpe conecta**: el tuyo o el tajo de la
  salvaje. La zona de luz queda como arena (quién está dentro, cuándo
  termina). **Nadie muere: se cansan.**

## 7. Criaturas: el Códice de 151

### 7.0 El Códice (el objetivo del juego)

- Nombre propuesto: **Códice** (alternativas: «Libro de Vínculos»,
  «Atlas de Criaturas»). Es un libro de cuero que el viajero lleva, con
  dibujos que se completan solos.
- Cada entrada tiene tres niveles: **vista** (silueta y dónde la viste),
  **conocida** (te acercaste o peleaste: elemento, comida favorita,
  temperamento, hora en que sale) y **vinculada** (la domaste: dibujo a
  color, técnicas, cómo crece).
- **Completar el Códice** = vincularte con las 151. Es la meta larga;
  no hay final obligatorio.
- Premios por hitos (10, 25, 50, 100, 151 vinculadas): recetas,
  piezas de construcción bonitas, amuletos, colores para tus monturas y,
  al final, una pista del último legendario.
- En coop, cada jugador tiene su Códice. Ver una criatura cerca de un
  amigo también te la marca como «vista».

### 7.1 La idea

- **151 criaturas**, numeradas del #001 al #151, como el primer
  bestiario clásico. La lista es **fija** (igual en todos los mundos):
  cada una sale de una **familia** y una **semilla de especie**.
  Cuentan como entradas separadas las etapas que cambian de forma (cría →
  adulta, cuando el cuerpo cambia de verdad).
- Cada **familia** se inspira en los **mitos de una cultura** (ideas de
  los mitos, nunca diseños de otros juegos). Las aves ya existen y son de
  Asia oriental.
- **Repartidas por el mundo** según bioma y punto de interés: cada
  continente tiene sus familias, así que hay que viajar para completar el
  bestiario.

### 7.2 Familias (propuesta)

| # | Familia | Cultura | Tipo | Ejemplos de ideas | Monturas |
|---|---|---|---|---|---|
| 1 | Aves míticas | China / Asia oriental (ya hecha) | Ave | fénix, garuda, hamsa, adarna | Las grandes vuelan |
| 2 | Zorros y espíritus del bosque | Japón | Terrestre | zorros de varias colas, tanuki, kodama | Los zorros grandes |
| 3 | Criaturas de río | Japón / China | Acuática | kappa, carpas-dragón, tortugas de río | Carpa-dragón adulta |
| 4 | Lobos y renos de escarcha | Nórdica | Terrestre | lobos de viento, renos, cabras de trueno | Lobos, renos |
| 5 | Serpientes emplumadas y jaguares | Mesoamérica | Terrestre / voladora | serpientes con plumas, jaguares de jade | Jaguar, serpiente grande (vuela) |
| 6 | Gatos, chacales y escarabajos | Egipto | Terrestre | gatos del sol, chacales, escarabajos solares | Chacal grande |
| 7 | Grifos, caballos y toros | Grecia | Terrestre / voladora | caballos alados, grifos, toros de bronce | Caballo alado (vuela), toro |
| 8 | Ciervos de musgo y focas | Celta | Terrestre / acuática | ciervos de musgo, selkies, perros de las colinas | Ciervo, selkie (nada) |
| 9 | Llamas, cóndores de piedra y osos | Andina | Terrestre | llamas, osos de anteojos, vizcachas | Llama, oso |
| 10 | Tortugas, arañas y camaleones | África occidental | Terrestre | tortuga astuta, arañas tejedoras, camaleones | Tortuga gigante |
| 11 | Elefantes, tigres y nāgas | India | Terrestre / acuática | elefantes blancos, tigres, serpientes de agua | Elefante, tigre, nāga (nada) |
| 12 | Mantas, ballenas y peces | Polinesia | Acuática | mantas, ballenas guardianas, peces de arrecife | Manta, ballena (nadan y bucean) |
| 13 | Leones alados y simurgh | Persia | Terrestre / voladora | leones alados, toros alados | León alado (vuela) |

13 familias de unas 11 especies cada una (con sus etapas) = 143, más
8 legendarios (§7.5) = 151. La
lista final, con números, elementos y quién se monta, sale en
`criaturas.md` (fase 5) y se presenta al dueño.

### 7.3 Cómo se hacen

- **Generadas por genoma**, como las aves: cada familia tiene un
  esqueleto base (cuadrúpedo, ave, serpiente, pez/manta, insecto) y su
  genoma varía proporciones, colores, patrones de su cultura y rasgos.
  Además, dos individuos de la misma especie varían un poco (como dos
  lobos distintos), y existe una variante rara de color.
- **Toda la animación es procedural**: patas con IK sobre el terreno
  (marcha según la velocidad), columna y cola con resortes, cabeza que
  mira, respiración; las acuáticas ondulan el cuerpo con fórmula y las
  serpientes avanzan en S.
- **IA simple y barata**: estados (pastar, pasear, dormir, huir,
  curiosear, seguir, nadar en cardumen). Decide a 10 Hz en escalones; se
  mueve con la física a paso fijo (120 Hz) solo cerca de un jugador.
- **LOD con fundido**: cerca, cuerpo completo y animación entera; lejos,
  menos huesos y animación a menor frecuencia; muy lejos, silueta
  instanciada; aparecen y desaparecen con fundido.

### 7.4 Huevos y crías

- **Nidos** cerca de los puntos de interés (en picos, huecos de árboles,
  orillas, arrecifes). A veces hay un huevo; algunas compañeras ayudan a
  encontrarlos.
- Se lleva a la base y se pone junto a la **fogata** o en un **nido
  incubador** (§9). Eclosiona tras ~15 min de juego (sigue contando si
  estás lejos; en coop cuenta en el anfitrión).
- La **cría** nace con confianza 100 (te ve primero) y crece: cría →
  joven → adulta. Puede salir la variante rara de color.

### 7.5 Legendarios

- Unos **8** de los 151 (los últimos números del Códice): uno por
  continente y algunos del mar y del cielo.
- No están siempre: aparecen con **condiciones** (una noche de luna
  llena en su santuario, una tormenta sobre el mar, tocar su melodía en
  unas ruinas, haber vencido a la liga, tener ciertas criaturas en el
  grupo). El Códice da pistas cuando los ves como «vistos».
- Se ven enormes y especiales: tamaño, luz propia, música propia y un
  efecto en el clima a su alrededor.
- Para vincularte: una pelea de guardián (§12.2) que se puede hacer en
  coop y, después, la doma por vínculo con su ofrenda propia.
- Uno solo por mundo y por jugador: en coop, cada jugador puede
  vincularse con el suyo (vuelve a aparecer para el siguiente).

### 7.6 Fauna de caza (no está en el Códice)

- Aparte de las criaturas del Códice hay **fauna común**: conejos,
  ciervos, jabalíes, faisanes, cangrejos, peces. No se doman ni pelean
  por fases: huyen.
- Se cazan con **arco**, espada o trampas, y dan **carne**, cuero,
  plumas y huesos para cocinar y fabricar. Con su genoma propio,
  animación procedural y LOD con fundido, como las demás.
- Reaparecen con el tiempo por zona (nunca se acaban). Cerca de tu base
  se acercan menos.
- Se ven distintas de las criaturas del Códice: sin brillo ni marcas
  míticas, más chicas y comunes, así nunca se confunden.

## 8. Mundo con puntos de interés

- Sobre el generador actual (`worldgen.md`), una capa de **puntos de
  interés** deterministas por semilla. Cada **continente** tiene un
  carácter propio (paleta, familias de criaturas, forma del relieve):
  - Continente de praderas y bosques suaves (inicio).
  - Continente de montañas altas, con picos-nido y niebla.
  - Archipiélago de islas con arcos de roca, lagunas y arrecifes.
  - Tierras volcánicas suaves (fuego, sin peligro).
  - Mares abiertos con criaturas grandes que se ven desde el aire.
- **Puntos de interés** (ejemplos): pico-nido, árbol gigante, arco de
  roca sobre el mar, lago cráter, cascada alta, ruinas con santuario,
  isla con faro, arrecife, **pista de carreras** (§12), **arena de
  duelos** (§12), cueva luminosa, santuario de un legendario (§7.5),
  **aldeas** y la **ciudad de la liga** (§12.3).
- Regla de diseño: **desde cualquier lugar alto se ve al menos uno**. Se
  colocan con una distancia mínima entre ellos (≈600–900 u) y siluetas
  que destacan en el horizonte.
- Implementación: se agregan **encima** del campo de densidad como
  modificadores aparte. **No se toca ni se commitea**
  `src/Features/Planet/Domain/density_field.dart`.

## 9. Recursos, crafteo y construcción

### 9.1 Recursos

| Recurso | De dónde |
|---|---|
| Madera, palos, hojas | Talar árboles (§10) y arbustos |
| Hilo de pasto | Cortar hierba alta con la espada o la mano (la hierba de `grass_v2` se aplasta y vuelve a crecer) |
| Piedra, pedernal | Piedras sueltas, rocas (con criaturas que rompen) |
| Bayas, frutas, semillas | Arbustos, árboles, plantas |
| Plantas | Las especies de Ecos del Tiempo (`farming_catalog.dart`, se portan los datos), silvestres y cultivables en la base |
| Peces | Pesca y buceo (§11) |
| Plumas, escamas | Las sueltan las criaturas al acicalarse o tras un combate |
| Resina, conchas, cristal | Árboles viejos, costas, cuevas |

Inventario, barra de herramientas y cómo se craftea: §21. Las alforjas
de las monturas suman casillas.

### 9.2 Crafteo

- **A mano** (menú Tab): hacha de piedra, antorcha, fogata, cuerda.
- **Mesa de trabajo** (se construye): arco, flechas, espada, pico,
  caña de pescar, equipo de monturas, piezas de construcción mejores,
  altar de carreras.
- **Arco** = palos + hilo de pasto. **Espada** = madera + pedernal al
  inicio; mejores con piedra y cristal. **Cazan fauna** (§7.6), pero
  **no hieren a las criaturas del Códice**: contra ellas la espada solo
  las ahuyenta (las empuja y se asustan) y el arco distrae en combate
  (§6.6).
- **Equipar al ave** (y a las demás monturas): silla (sprint −15 % de
  estamina), alforjas (+10 casillas), amuletos (uno a la vez: más
  saciedad, más estamina, planeo mejor). Se ven puestos.

### 9.3 Fogata

Cocina (§9.7), incuba huevos, da luz de noche y aleja a las criaturas
que atacan, se puede elegir como **punto de reaparición** (§9.6) y sirve
de **viaje rápido** entre tus fogatas. Fuego procedural (partículas, luz que titila, humo que sigue al
viento).

### 9.4 Antorcha

- En **una mano**; la otra queda libre (espada, o agarrada a la montura
  **montado**: la mano libre se agarra del cuello con IK).
- Luz dinámica que se mueve con la mano, llama que se inclina con la
  velocidad y el viento. Se apaga al bucear (vapor) y se vuelve a
  prender en una fogata.
- El arco necesita dos manos: al tensarlo la antorcha se guarda (o se
  clava en el suelo si estás a pie).

### 9.5 Bases y construcción

- Una base se funda con una **fogata**: marca un radio de 40 u donde se
  construye. Meta visual: **bonita tipo Ghibli** (techos de paja,
  madera cálida, macetas, faroles, humo de la chimenea).
- **Menú de construcción** (B): la cámara pasa a **cámara libre**
  (volar con WASD, Q/E sube y baja, la rueda acerca) con fundido; se
  eligen piezas y se colocan con encaje a una grilla suave (suelo, pared,
  techo, escalera, puerta, ventana, cerca, establo, nido incubador, mesa
  de trabajo, cofre, macetas, **altar de carreras**). Vista fantasma
  verde o roja.
- Materiales: madera y paja al inicio; piedra después.
- Sin integridad estructural al principio (fase posterior si se quiere).
- Todo lo construido se guarda como cambios del mundo (§15).
- **La base crece contigo**: su radio sube con lo que construyes (cada
  pieza suma, hasta 120 u). Dentro de la base, de noche no entran
  criaturas que atacan, las plantas crecen en las macetas y las
  compañeras que descansan en el establo **pasean por la base** y
  ayudan con cosas simples según su habilidad (recoger bayas, regar,
  dar luz, traer piedras).

### 9.6 Noche, dormir y reaparición

- **De noche salen más criaturas**: algunas especies del Códice solo
  aparecen de noche, y las nocturnas territoriales **atacan**: te
  buscan y abren una zona de pelea en emboscada (§6.1). Si no tienes
  compañera ni montura, atacan **al jugador** en tiempo real (zarpazo
  avisado con una marca, como en §6.6): esquivas, te alejas o usas la
  espada para ahuyentarlas. La luz de una fogata o una antorcha las
  mantiene a distancia.
- **Dormir** en una **cama** (se construye en tu base) pasa la noche con
  un fundido de ~5 s hasta el amanecer. En coop la noche pasa cuando
  **todos** los de la sala están en una cama; a los demás les aparece
  un aviso suave («Tu amigo quiere dormir»), sin obligar a nadie.
- **Punto de reaparición** = lo **último** de esto:
  - la cama donde dormiste, o
  - la fogata donde **descansaste** (sentarte junto a ella unos
    segundos), o
  - una fogata que marques con **«Fijar reaparición aquí»** (en una
    fogata suelta no se puede dormir, pero sí reaparecer).
- Al **cerrar el juego** y volver, apareces en tu punto de reaparición
  (o donde estabas, si lo prefieres: ver pregunta 9 de §20). Al quedarte
  sin vida, también (§14.1).

### 9.7 Cocina (la de Ecos del Tiempo, en otro contexto)

- Se cocina en la fogata o en una **cocina** de la base. Se portan del
  catálogo de Ecos (`cooking_catalog.dart`, `meal_buff.dart`, solo
  lectura) la idea de recetas con ingredientes, calidad del plato y
  efectos, con ingredientes nuevos: plantas de Ecos, peces, **carne de
  caza** (§7.6), bayas, setas, huevos de gallina silvestre.
- Para qué sirve (el viajero también llena su saciedad, más con lo
  cocinado: `progresion_y_automatizacion.md` §3.1):
  - **Monturas**: llenan la saciedad y algunos platos dan estamina
    máxima extra por un rato.
  - **Compañeras**: un plato da un efecto para los próximos combates
    (más aguante, más fuerza o resistencia a un elemento), como los
    efectos de comida de Ecos.
  - **Doma**: el plato favorito de una especie sube mucho su confianza.
  - **Jugador**: recuperar vida más rápido, aguantar más la respiración
    bajo el agua, o ver mejor de noche.

### 9.8 Varias bases, todos editan y viaje rápido

- **Varias bases**: cada fogata de base (§9.5) funda una. Hasta **5
  bases por mundo** (el límite cuida la memoria y el guardado; se puede
  subir si el rendimiento lo permite). Las fogatas sueltas (sin base)
  no cuentan.
- **Todos editan todo** en coop: cualquier jugador de la sala puede
  construir, mover, desarmar y usar los cofres de cualquier base. No hay
  dueños ni permisos (juego entre amigos). Para los errores hay
  **deshacer**: las últimas 20 acciones de construcción de la sala se
  pueden deshacer desde el menú de construcción, y desarmar devuelve
  todos los materiales.
- **Viaje rápido**: desde una fogata o un santuario activado, a otra
  fogata tuya (o de la sala) o a un santuario que ya activaste.
  - **Cuesta**: un **cristal de viaje** por cada ~10 000 u de distancia
    (mínimo 1). Se fabrica en la mesa de trabajo con cristal, plumas y
    resina: ni gratis ni caro. Así las buenas monturas siguen valiendo
    la pena y el viaje rápido es un atajo, no la forma normal de moverse.
  - Viajas con tu ave y tu compañera fuera; las demás del grupo te
    esperan en el establo o te acompañan (como hoy).
  - No se puede en una zona de pelea ni durante una carrera.
  - En coop cada uno viaja solo; el que llega aparece con un fundido.

## 10. Talar estilo Valheim

- Árbol con **tronco y raíz** (tocón). Golpes con el hacha (5 para uno
  chico, 10–15 grande). El hacha saca astillas y el tronco muestra una
  muesca que crece del lado del golpe.
- Al romperse, el árbol **se parte y cae con física** (cuerpo rígido a
  paso fijo, cae hacia el lado más cortado, rebota y rueda). La
  copa se deshace en hojas que caen y vuelan con el viento.
- El tronco caído se golpea y se parte en **troncos** → **madera**. De la
  copa salen **hojas** y **palos**.
- **Raíz**: si queda el tocón, en ~2 días de juego crece un brote que se
  vuelve árbol (crecimiento con fundido de tamaño). Si destruyes el
  tocón (pico o más golpes con hacha), **ya no reaparece**.
- La física del árbol caído solo corre cerca de un jugador; lejos se
  «duerme».

## 11. Pesca y buceo

- **Pesca**: el mismo minijuego de Ecos del Tiempo (cargar el lance, la
  boya vuela, señuelos falsos, picada con ventana de reacción, barra
  para mantener al pez en la zona). Se **porta el dominio**
  (`game_engine/rules/FishingMinigame.cs` y sus datos) desde
  `echos-release` (solo lectura) a `src/Features/Fishing/domain`, y se
  hace en 3D: caña, línea con curva, boya que flota en las olas.
  Catálogo de peces por bioma.
- **Buceo**: bajo el agua los **peces nadan** en cardúmenes (boids,
  cuerpo que ondula con fórmula). Te acercas y los **agarras** (E en el
  momento justo; si nadas rápido, huyen). **Aliento**: al acabarse,
  subes solo a la superficie. Sin daño. Bajo el agua también viven
  criaturas acuáticas domables (§7).
- Montado en una acuática buceas sin límite de aliento.

## 12. Minijuegos: carreras y peleas

### 12.1 Carreras

- **Tres tipos**: **aéreas** (las de hoy), **terrestres** (con monturas
  que corren: postes y arcos de piedra por el terreno) y **acuáticas**
  (boyas y aros en la superficie y bajo el agua, con monturas que
  nadan). Cada una se corre con una montura de su tipo.
- **Cristales de habilidad**: las plumas de poder actuales pasan a ser
  **rombos de cristal** facetados que giran y flotan. Dan los mismos
  poderes (ráfaga, neblina, remolino, escudo, viento a favor), con su
  versión para tierra y agua (p. ej. la neblina en el agua es espuma).
- **Dónde**: en **pistas** del mundo (puntos de interés con su circuito
  ya marcado), o con un **altar de carreras** que construyes en tu base:
  al activarlo genera un circuito alrededor (aéreo, terrestre o
  acuático según dónde está y lo que elijas) para jugar con tus amigos.
- Se mantiene lo que ya funciona: cuenta regresiva sincronizada,
  rebufo, aletazo, fantasma, revancha, podio.

### 12.2 Peleas como evento

- **Arenas de duelos** (punto de interés): un guardián (criatura grande,
  más fuerte) que se puede retar en coop; ganarle da un material raro y
  a veces un huevo. Usa la misma zona y la misma regla (§6).
- **Duelos amistosos** entre jugadores (opcional, más adelante): uno
  reta al otro, se abre una zona y pelean sus compañeras. Sin premio
  más que la gloria.

### 12.3 Aldeas, entrenadores y la liga

- **Aldeas** generadas por semilla, una o dos por continente, cada una
  con la arquitectura y la cultura de las familias de ese continente
  (§7.2). Viven aldeanos con su rutina (animación procedural, caminan,
  trabajan, duermen de noche), cada uno con sus criaturas.
- En las aldeas hay: **trueque** (cambiar materiales, semillas,
  recetas y huevos), quien **enseña recetas** y piezas de construcción,
  y aldeanos que dan **encargos opcionales** (traer algo, mostrar una
  criatura). Nada es obligatorio.
- **Entrenadores** por los caminos y en las aldeas: si te ven, te
  **invitan** a un duelo (puedes decir que no). Pelean con la misma zona
  y regla (§6). Ganarles da experiencia, materiales y, a veces, una
  pista del Códice.
- **La ciudad de la liga**: una ciudad grande en el continente central.
  La **liga** tiene **8 maestros** repartidos por el mundo, cada uno en
  su aldea o punto de interés y con criaturas de un elemento o familia.
  Se retan en **cualquier orden** (no lineal); cada maestro muestra el
  nivel de sus criaturas para que elijas cuándo ir. Con las 8
  **insignias** se reta en la ciudad al **consejo** y al **campeón**.
  Ganar la liga abre la condición de un legendario (§7.5) y una pieza de
  base especial.
- En coop, el duelo de un maestro se puede hacer **juntos**: los que
  entran a la zona pelean contra él (regla de §6), y la insignia es para
  todos los que estaban dentro al ganar.

## 13. Música

- Las **mismas melodías** de Ecos del Tiempo (las partituras del DSL de
  `core/audio/music/`), **pero no en 8 bits**: instrumentos de verdad
  **sintetizados**:
  - Ocarina y flauta: soplo con ruido filtrado + modelo de tubo.
  - Arpa, laúd: Karplus-Strong (cuerda pulsada).
  - Cuerdas: aditiva con vibrato y ataque lento.
  - Piano suave: FM / modal.
  - Reverb de sala grande y de espacio abierto.
- Se sintetiza **una vez** en un isolate a PCM y se guarda en caché; en
  juego solo se reproduce (CPU ≈ 0).
- Fiel al mood de `audio.md`: casi sin música, aparece en momentos (al
  amanecer, al domar, en la base, al pescar). En la zona de pelea, un
  tema de combate suave; en carreras, uno animado.
- Más adelante, el jugador puede **tocar** una ocarina: algunas melodías
  calman criaturas o abren santuarios.

## 14. Jugador y cámara (arreglos)

- **Primera persona muy baja**: la cámara va a la altura real de los
  ojos del viajero (hoy queda baja respecto del cuerpo). Hecho: los
  ojos van a 0,125 sobre el centro del cuerpo (~0,25 del suelo, antes
  0,21), a la altura real de la cabeza del modelo; y, si aún se siente
  bajo frente a hierba y arbustos, subir la altura del viajero de 0,2 a
  0,26 (todo lo demás escala con constantes).
- **Salto vs. caída**: la pose de paracaídas solo aparece cuando ya
  cayó **más de 3 u** desde lo más alto de la caída (un salto llega a
  ~0,7 u y dura ~0,9 s, así que contar tiempo lo confundía); por debajo, una **caída normal**
  (piernas que se preparan, brazos un poco abiertos, aterrizaje con
  flexión de rodillas). Mezcla procedural, sin cortes.
- **Esquiva** (Ctrl; **LT** en el control, porque B ya es correr):
  con dirección, gira y rueda hacia allá; sin dirección, paso atrás.
  Dura 0,35 s y avanza 2 u, con 0,2 s en que no le
  pegan las técnicas (§6.6). Recarga 0,6 s. Sin costo (el jugador no
  tiene estamina).

### 14.1 Vida, daño por caída y reaparición

- El jugador tiene **vida** (100), que se ve solo cuando baja (un arco
  suave junto a la mira). Se recupera sola: tras 5 s sin daño sube
  10 por segundo. Algunos platos aceleran la recuperación.
- **Daño por caída: 1 % de la vida máxima por metro** (revisado el
  2026-12-16, pedido del dueño: «tiene que ser unos 100 metros… un
  metro, un porcentaje de vida»; reemplaza los 20–30 m del 2026-12-13
  y el «sano deja 1» de la mañana del 16). Se mide la **altura que
  caíste a pie**: desde el punto más alto de la caída hasta donde
  aterrizas (en u, × 8,5 m por u, la escala del viajero de `coop.md`):
  - hasta **3,5 m** (0,41 u): nada. Es la franja de los escalones;
  - **saltar no duele**: lo que subes con tu propio salto no cuenta, la
    altura se mide desde donde despegaste (`FallMeter`, hasta 2 u). El
    salto sube ~0,73 u (6 m) y cada uno quitaba 6 de vida (dueño,
    2026-12-28: «al saltar me baja la vida»). Saltar desde un acantilado
    duele lo que mide el acantilado;
  - más alto: cada metro quita **1 %** de la vida máxima (25 m quitan
    25; 60 m, 60). No hay escalón: a 4 m ya quita 4;
  - **100 m** (11,8 u) o más quitan el 100 %: matan aunque estuvieras
    sano. De menos altura, una caída solo mata si ya estabas herido
    (con 50 de vida, 50 m te matan).
  - **El arco se ve bajar**: aparece en 0,12 s y el valor baja en
    ~0,45 s (`_HealthArc`); el fundido de una caída que mata dura
    0,6 s, así que se alcanza a ver vaciarse.
  - Antes se medía la rapidez al aterrizar (14–30 u/s), pero la caída
    libre a pie llega a 12 u/s como mucho: casi nunca dolía.
  - **No duele**: caer al agua (amortigua: cualquier agua, también la
    baja), montado en el ave o en una criatura, en vuelo o planeando
    con las alas de luz. Abrir las alas o montar a medio caer **vuelve
    a empezar la cuenta** desde ahí.
  - Lo cuenta `FallMeter` (`player/domain/Health.cs`), Dart puro, un
    paso fijo de la física a la vez (`_stepHealth`): no depende de los
    FPS.
- **Otras fuentes de daño**: técnicas que te alcanzan en una zona de
  pelea (§6.6) y criaturas nocturnas que te atacan sin compañera
  (§9.6). Nada más (sin fuego que queme, sin ahogarse: al acabarse el
  aliento subes solo).
- **Sin vida**: fundido a blanco suave y **despiertas en tu punto de
  reaparición** (§9.6, `recursos.md` §9.4: la última fogata fijada o
  el último lecho; si no hay, el prado inicial) con tu ave al lado. **No pierdes nada**: ni
  inventario ni criaturas (recomendación chill; ver pregunta 9 de §20).
  Si estabas en una pelea, sales de ella y tu compañera vuelve contigo.
- **Se explica al empezar**: el primer paso de «Primeros pasos»
  (`guia.md`, «Camina y mira») dice que las caídas altas lastiman y que
  las fogatas fijan dónde vuelves (R junto a una).

**Saltar sobre un titán no duele** (2026-12-30, pedido del dueño): lo que sube o baja el lomo no cuenta
como caída (`FallMeter.Carried`). Prueba: `SaltoTitanTest`.

## 15. Coop: cómo se maneja todo

La regla de hoy (`coop.md` §5: cada uno manda en lo suyo) se mantiene
para **mover a tu personaje y tu montura**. Para lo nuevo, que es
compartido, manda el **anfitrión**, como en Ecos del Tiempo:

| Qué | Quién manda | Cómo viaja |
|---|---|---|
| Tu cuerpo, tu montura, tu compañera que te sigue | Tú | En tu snapshot (como hoy), con el id de la compañera fuera |
| Criaturas salvajes (dónde están, qué hacen, confianza de cada jugador) | Anfitrión | Estado compacto de las criaturas cerca de algún jugador, 5 Hz; la animación la calcula cada PC sola con la misma fórmula |
| Zonas de pelea y su combate | Anfitrión | Al abrir: centro, radio, forma, combatientes. Durante: el estado de la batalla (como el snapshot de batalla de Ecos) en cada cambio. Los invitados mandan comandos; el anfitrión valida «el primero que elige» y descarta el segundo |
| Entrar y salir de una zona | Anfitrión | El invitado avisa al cruzar la pared; el anfitrión lo suma a la línea de tiempo (actúa desde la próxima fase de jugadores) |
| Árboles talados, tocones, recursos tomados, bases y piezas | Anfitrión | Lista de cambios sobre la semilla (se manda entera al entrar y después por cambio) |
| Huevos incubando, crecimiento, hora del mundo | Anfitrión | Con los cambios del mundo |
| Aldeanos, entrenadores, maestros, fauna de caza | Anfitrión | Como las criaturas salvajes (estado compacto a 5 Hz cerca de algún jugador) |
| Dormir y pasar la noche | Anfitrión | Cada uno avisa si está en una cama; con todos, el anfitrión adelanta la hora |
| Tu vida, tu punto de reaparición, tus insignias | Tú | En tu snapshot (vida) y en tu partida guardada |
| Tu inventario, tus compañeras, tu Códice | Tú | Se guarda en tu PC; viaja solo lo que otros tienen que ver |
| Carreras | Anfitrión de la carrera | Como hoy (`coop_loop.md`) |

- **Sin trampas de precisión**: las peleas son por fases y no necesitan
  predicción ni reconciliación. La esquiva del jugador sí es en tiempo
  real: la decide la PC del jugador (si esquivó dentro de la ventana, no
  le pegó) y la informa; el anfitrión la acepta (juego entre amigos).
- **Lo que se lanza desde fuera de una zona** se dibuja en todas las PCs
  como efecto, pero el anfitrión no lo aplica a nadie.
- Si el anfitrión se va, como hoy: los demás siguen solos; las peleas
  abiertas terminan (las compañeras vuelven) y el mundo de cada uno
  queda con los últimos cambios recibidos.
- Ancho de banda: las criaturas (≤ 40 cerca de los jugadores × 16 bytes
  × 5 Hz ≈ 3 KB/s) caben en lo que ya se usa.

## 16. Arte: árboles, arbustos y piedras

Se rehacen **uno por uno**, mostrando cada uno al dueño antes de seguir.

- **Árboles**: ramas generadas con **colonización de espacio** (o
  L-system) a partir de la semilla; la **copa es una superficie
  continua** (no hojas sueltas): una unión de volúmenes alrededor de las
  puntas de las ramas, convertida en malla facetada (marching cubes
  sobre un campo suave, o casco convexo desplazado con ruido), con
  colores por cara según la luz. Especies: roble redondo, pino de pisos,
  abedul esbelto, sauce de copa caída, árbol gigante (punto de interés).
  Viento: la copa entera se mece con el tronco.
- **Arbustos**: la misma técnica en pequeño; algunos con bayas visibles.
- **Piedras**: icosaedro subdividido, desplazado con ruido y con capas
  (estratos), musgo arriba según la normal; de guijarro a peñón.
- **LOD con fundido**: malla completa → malla simple → impostor; cada
  cambio con fundido de dithering.
- Todo se construye en isolates (`data/`) y se instancia en la GPU.

## 17. Rendimiento

Meta fija: **60 FPS en GTX 1060 + 8 GB**, medidos en release.

Presupuesto de GPU propuesto (cambia la tabla de `README.md`):

| Parte | ms (hoy → nuevo) |
|---|---|
| Nubes | 3,0 → 2,6 |
| Hierba y árboles | 2,5 → 2,5 |
| Criaturas, zona de pelea, efectos, fuego | — → 1,0 |
| Margen | 1,6 → 1,0 |

CPU: IA de criaturas ≤ 0,6 ms por cuadro (decisiones a 10 Hz
repartidas); física de árboles caídos y criaturas cercanas ≤ 0,5 ms; el
motor de combate solo trabaja cuando alguien actúa. Máximo **12
criaturas animadas en detalle** a la vez; el resto en LOD.

**UI** (§21.5): ≤ 0,5 ms de CPU y GPU por cuadro jugando con el HUD,
≤ 1 ms con el inventario abierto. Se mide en release con el HUD
encendido y apagado.

## 18. Cambio propuesto al CLAUDE.md

Reemplazar la primera sección por:

> Juego cooperativo chill de exploración y vuelo sobre un planeta
> procedural de fantasía. La meta es completar el **Códice**: 151
> criaturas míticas (cada familia de una cultura) que se doman, te
> siguen, te llevan volando, corriendo o nadando y pelean a tu lado en
> **zonas de pelea por fases** (la regla de Ecos del Tiempo; nadie
> muere: se cansan). Hay aldeas, entrenadores, una liga y legendarios,
> sin historia lineal. Recolectas, talas, cazas, cocinas, construyes tu
> base, pescas, buceas y corres carreras. Survival sin lo pesado: el
> jugador no tiene hambre, sed ni enfermedades; tiene vida (caídas
> altas, ataques de noche) y reaparece en su fogata o cama sin perder
> nada. Solo las monturas se cansan y tienen hambre. Vuelo inspirado en
> *Sky*, estructura de juegos de criaturas. Todo **original**.

Y el «Orden de trabajo acordado» pasa a ser las fases de §19.

## 19. Fases y prioridades

Cada fase termina con tests, `flutter analyze` limpio y 60 FPS medidos
en release (preguntando antes si se puede abrir el juego). Sin commits
salvo que el dueño lo pida. **Cada fase deja su estado serializable y
pensado para la sala** (§15).

| Fase | Contenido | Prioridad | Spec detallado |
|---|---|---|---|
| **0** | Arreglos del jugador: cámara de 1ª persona, salto vs. paracaídas, esquiva, vida y daño por caída alta (§14) | Alta, rápida | Este spec + `mount.md` |
| **1** | Inicio y monturas: pichón montable, estamina, hambre de montura (bayas en arbustos), stats al azar con la meta de tiempos (§4.6), agua para el ave, mensaje de inicio (§3, §4.1–4.4) | Alta | Este spec + `flight.md` |
| **2** | Arte nuevo: árboles, arbustos, piedras uno por uno, con LOD con fundido (§16) | Alta | `scenery.md` v2 |
| **3** | Recursos, inventario, barra de herramientas, menú de crafteo y la UI base (§21), talar estilo Valheim, crafteo a mano, fogata, antorcha, reaparición, cama y dormir, noche (§9.1–9.4, §9.6, §10) | Alta | `recursos.md` |
| **4** | Mundo con puntos de interés y continentes (§8) | Alta | `worldgen.md` |
| **5** | Códice y criaturas salvajes (primeras 2–3 familias), doma por vínculo, compañeras: seguir, llamar, montar, cambiar de montura, terrestres y acuáticas en el agua (§4.4, §5, §7.0–7.3), habilidades del ave (§4.5) | **Núcleo** | `criaturas.md` |
| **6** | Combate de acción en tiempo real (v2, 2026-12-07): armas, combo, fuerte, bloqueo y parry, arco con física, 3 casillas de equipo, compañera con habilidad comandada, montura con habilidades, una sola criatura afuera, sin criatura al empezar (§6) | **Núcleo** | `combate.md` |
| **7** | Coop de criaturas y peleas: el anfitrión manda, entrar y salir de zonas en la sala, dormir juntos (§15) | **Núcleo** | `coop.md` |
| **8** | Fauna de caza, pesca, buceo con peces y cocina (§7.6, §9.7, §11) | Media | `pesca_y_cocina.md` |
| **9** | Bases que crecen, varias bases, todos editan con deshacer, viaje rápido con cristales, construcción con cámara libre, establo con compañeras que ayudan, equipo de monturas, plantas de Ecos en macetas (§9.5, §9.8, §9.2) | Media | `construccion.md` |
| **10** | Resto del Códice hasta 151, huevos y crías (§7.2, §7.4) | Media (continua) | `criaturas.md` |
| **11** | Aldeas, entrenadores, liga y legendarios (§12.3, §7.5) | Media | `aldeas_y_liga.md` |
| **12** | Carreras terrestres y acuáticas, cristales de habilidad, altar de carreras, arenas de duelos (§12.1–12.2) | Media | `coop_loop.md` |
| **13** | Música sintetizada con las melodías de Ecos (§13) | Media | `audio.md` |

Orden razonado: primero lo que se siente en cada minuto (jugador,
monturas, arte); luego lo que da materiales, lugares y la noche; luego
el corazón (Códice, criaturas, combate y su coop); después lo que hace
vivir ahí (comida, base, más criaturas) y lo que da metas grandes
(aldeas, liga, legendarios); al final carreras nuevas y música. El
dueño puede reordenar.

## 20. Preguntas al dueño (con mi recomendación)

1. **Doma por vínculo** (§5): ¿te gusta así? Recomiendo sí.
2. **Además de la regla «Por fases», traer de Ecos el Pulso, la barra de
   quiebre y los elementos con reacciones** (§6.3). Recomiendo sí: ya
   están probados y dan profundidad sin trabajo de diseño nuevo.
3. **Nombre del bestiario**: **Códice** (o «Libro de Vínculos», «Atlas
   de Criaturas») (§7.0). Recomiendo Códice.
4. **Arco y espada**: cazan fauna, pero no hieren a las criaturas del
   Códice (la espada las ahuyenta, el arco distrae en combate) (§9.2).
   Recomiendo sí.
5. **El pichón crece** con el cuidado y reemplaza la progresión de alas
   (§4.1). Recomiendo sí.
6. **Altura en 1ª persona**: primero subir los ojos; si no basta,
   agrandar al viajero a 0,26 (§14). Recomiendo empezar por los ojos.
7. **Familias y culturas del Códice** (§7.2): ¿cambiarías alguna?
8. **Orden de fases** (§19): ¿lo apruebas o quieres las criaturas antes
   que el arte?
9. **Al quedarte sin vida o cerrar el juego**: reapareces en tu fogata o
   cama **sin perder nada**, y al volver a abrir apareces en tu punto de
   reaparición (§9.6, §14.1). Recomiendo sí (chill).
10. **Presupuesto** (§17): quitar 0,4 ms a las nubes y 0,6 al margen para
    criaturas y zonas. Recomiendo sí.

## 21. Lo básico: inventario, barra de herramientas, crafteo y UI

### 21.1 Inventario

- **40 casillas** al inicio; sube con mochilas (mesa de trabajo) hasta
  64. Las alforjas de la montura que llevas suman las suyas.
- Sin peso. Los materiales se **apilan de a 50**; herramientas, armas y
  huevos van de a uno.
- **Las herramientas no se gastan** (sin durabilidad, chill).
- Al recoger algo entra solo (primero a una pila que ya existe, después
  a la barra si es herramienta, después a la mochila). Con la mochila
  llena, lo que no cabe queda en el suelo brillando 10 min.
- **Cofres** en las bases (24 casillas, compartidos en coop). Desde el
  inventario se puede «dejar todo lo que ya hay en el cofre» con un
  botón.

### 21.2 Barra de herramientas

- **8 casillas** abajo al centro, teclas **1–8** (en el control, LB/RB
  la recorren). Lo que está en la mano se ve en el personaje.
- Herramientas: hacha, pico, espada, arco, caña, antorcha, comida,
  piezas de construcción, ocarina. **Clic izquierdo** usa lo de la mano
  (talar, golpear, tensar el arco, lanzar la caña, comer).
- La antorcha va en la mano izquierda (§9.4) y no ocupa la mano de la
  herramienta: se prende y apaga con **T** aparte de la barra.
- En una zona de pelea, en tu turno, la barra cambia sola a las **4
  técnicas** de tu criatura (1–4), cambiar y terminar turno; al salir de
  la zona vuelve.

### 21.3 Cómo se craftea

- **Tab** abre el inventario con el **crafteo** al lado: la lista de
  recetas que **conoces**, agrupadas (herramientas, construcción,
  comida, monturas, viaje).
- **Se aprenden recetas** al recoger por primera vez uno de sus
  ingredientes (como en Valheim), en las aldeas y con los premios del
  Códice.
- Cada receta muestra sus ingredientes con lo que tienes y lo que falta
  (verde o gris) y **dónde se hace**: a mano, en la mesa de trabajo, la
  fogata o la cocina. Si estás a menos de 4 u de esa estación, se puede
  hacer; si no, dice cuál falta.
- Se fabrica al instante (1 clic) o **mantén clic** para hacer varias.
  Toma los materiales del inventario **y de los cofres de la base** si
  estás dentro de ella.
- Las recetas son datos en `domain/` (lista de ingredientes, estación,
  resultado), probadas con tests. La UI solo las muestra.

### 21.4 Cómo se ve la UI

- Estilo **cuaderno de viaje Ghibli**: papel crema, bordes de tinta
  suave, íconos dibujados, letra grande y legible. Nada de neón ni de
  paneles oscuros de MMO.
- Pantalla limpia jugando: solo la barra, y los arcos de vida y estamina
  junto a la mira cuando cambian (se desvanecen llenos).
- Todo se maneja con mouse, teclado y control (navegación con el stick
  y A/B).

### 21.5 Rendimiento de la UI (no debe bajar los FPS)

- El HUD no se reconstruye cada cuadro: cada pieza escucha **solo su
  valor** (`ValueListenable`) y se actualiza cuando cambia (barras a 10
  Hz como mucho), cada una dentro de su propio `RepaintBoundary`.
- **Sin desenfoques ni sombras caras** (`BackdropFilter`, sombras
  grandes): con fondos semitransparentes basta.
- **Íconos**: se dibujan una vez de forma procedural en un atlas
  (`ui.Image`) al iniciar y se reutilizan. No se cargan cientos de
  imágenes.
- Las listas largas (inventario, Códice, recetas) se construyen bajo
  demanda (`ListView.builder` o `GridView.builder`).
- Con el inventario abierto el mundo sigue dibujándose, pero el
  inventario es estático hasta que algo cambie.
- Presupuesto: §17. Hay una opción oculta para apagar el HUD y comparar
  los FPS.

## 22. Preguntas nuevas (v4)

1. **Terrestres y acuáticas** (§4.6): tu mensaje quedó cortado en «a
   nivel terrestre, pues…». ¿Cuánto debería tardar una terrestre? Mi
   propuesta: topes al 65 % del aire (acuáticas al 55 %), con la misma
   diferencia de 25 % entre la peor y la mejor.
2. **«Cruzar el planeta»** lo tomé como **darle la vuelta completa**
   (~78 500 u). Con eso, la mejor ave va a ~22 u/s, parecido al tope de
   hoy (26). Si querías decir ir al otro lado (la mitad), las aves
   tendrían que ir a la mitad de rapidez que hoy. Recomiendo la vuelta
   completa.
3. **Viaje rápido**: un cristal de viaje por cada ~10 000 u. ¿Te parece
   bien el costo?
