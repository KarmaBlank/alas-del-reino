# Spec: Vida y economía — gente y criaturas como ecosistema, oficios, tiendas y dinero

Estado: **Aprobado** (dueño, 2026-12-31: «Sí, y dale con todo, pruebas de calidad, pero ir publicando de una»). Lo hecho se marca
en sus fases.

Pedido del dueño (2026-12-31, resumido):

- La gente y las criaturas son un **ecosistema**: tienen ciclos, evolucionan un
  poco y se mueven según cómo nacieron en ese mundo. «Que se sienta como vivo.»
- De ahí salen los **diálogos**, los asentamientos y la gente que **te da
  trabajo**.
- Puedes poner **una tienda, una herrería o un restaurante**, y llega a ti
  quien se interesa: por la comida, la magia, las armas o el botín que traes.
- El dinero **tiene que servir para algo**. Lo que recibes te abre otras cosas:
  materiales que no puedes sacar tú, piezas más ricas, equipo, alguien que haga
  lo que tú no. «Si lo vas a crear tú, que cueste. Y si no lo vas a crear tú,
  pues que te cueste dinero.»

Se apoya en `mundo_vivo.md` (§5–§8, §15), `aldeas_y_liga.md` (§6, §7, §14–§17),
`progresion_y_automatizacion.md` (§2) y `estaciones.md`.

## 1. Lo que hay hoy y por qué no se siente vivo

- El trueque es fijo: cada comerciante da siempre lo mismo por lo mismo.
- Los encargos salen del id del aldeano, no de algo que le falte.
- La rutina es de un día y se repite igual para siempre. Nadie nace, cambia de
  oficio ni se muda solo.
- No hay moneda (`granja.md` §9.4).

La causa es una sola: **nadie necesita nada**. Todo este spec sale de arreglar
eso.

## 2. La regla de la que sale todo: necesidades

Cada pueblo tiene un **almacén** (cuánto hay de cada cosa) y cada persona tiene
**necesidades**, un **oficio** y una **bolsa**.

- Necesidades: comida, herramienta, abrigo y techo. Encima, **un gusto** propio
  (magia, buena cocina, armas, criaturas, historias) que sale de su raza, su
  oficio y su carácter.
- Una vez por día del mundo, cada oficio **produce** según el terreno y lo que
  tiene a mano, y cada uno **consume**.
- Lo que falta se vuelve, sin escribirlo a mano:
  - **precio**: sube lo que falta y baja lo que sobra;
  - **trabajo para ti**: «el herrero no tiene hierro desde hace tres días»;
  - **charla**: hablan de lo que de verdad pasa;
  - **viaje**: alguien sale a buscarlo a otro pueblo.

Si resuelves la falta, se nota: el herrero vuelve a trabajar y el pedido
desaparece porque ya no hace falta.

## 3. La gente

- **Ciclo de vida**: niño, adulto y viejo, a lo largo de años del mundo. Llegan
  familias, se van otras y los hijos aprenden un oficio. (El romance y los hijos
  **del jugador** siguen en pausa, `mundo_vivo.md` §17.)
- **Oficio que cambia**: si falta comida, alguien deja su oficio y siembra.
- **El pueblo crece o se vacía** según le va: más casas y oficios con abundancia,
  casas cerradas con escasez.
- **Evolución suave**: cada pueblo se vuelve mejor en lo que más hace. Uno de
  costa que pesca mucho acaba con mejores cañas y platos propios.
- **Memoria**: recuerdan lo que hiciste (ayudaste, vendiste caro, salvaste a
  alguien) y lo dicen.
- **Diálogos**: se arman con **hechos** (qué falta, quién llegó, qué viste, qué
  hizo tu criatura) y la voz de su raza y su carácter. Si no hay un hecho nuevo,
  un saludo corto; no se inventa nada que no haya pasado.

## 4. Las criaturas

- Cada región lleva la cuenta de cada especie: cuántas hay, cuánta comida y quién
  se come a quién.
- Suben, bajan y se mudan. Si cazas mucho en un valle, se vacía; vuelve a llenarse
  desde el de al lado.
- **Evolución suave**: las crías heredan de los padres. Donde hay cazadores
  sobreviven más las rápidas; donde hace frío, las de más pelaje. Cambian rasgos
  (tamaño, color, velocidad), nunca la especie, para que el Códice siga valiendo.
- Se cruza con la gente: lobos sin presas se acercan al ganado, y el pueblo pide
  ayuda.
- Freno: ninguna especie se extingue por accidente. Queda siempre un mínimo.

## 5. El dinero

### 5.1 ¿Hace falta moneda?

Sí, pero **que nunca sea la meta**. Solo con trueque, si vendes pan y quieres un
yunque, tienes que encontrar a un herrero con hambre. La moneda guarda el valor
entre una venta y otra compra.

### 5.2 Cobre, plata y oro

- 10 de cobre = 1 de plata; 10 de plata = 1 de oro. Son **objetos**: se
  llevan, se guardan en un cofre y se ven en el mostrador.
- **Solo las acuñan las ciudades.** El oro y la plata se pican (§5.6), pero lo que
  sale es mena: la fundes y vendes el lingote, o la usas en adornos y joyas.
- Ni la plata ni el oro tienen veta viva: un taladro nunca los saca. Así una mina
  automática no rompe la economía.
- El **trueque sigue**: a mucha gente le sirve más lo que traes, y te da mejor
  trato si es justo lo que le falta.
- **La bolsa es real**: un caserío no puede pagarte una espada cara. Para vender
  bien hay que ir a una ciudad o hacer que ese pueblo prospere.

### 5.3 Para qué sirve (si no, no se pone)

| En qué se gasta | Por qué no lo tienes ya |
|---|---|
| **Lo de otra tierra**: seda, tintes, especias, mármol | Solo los hace o los tiene otra raza |
| **Diamante, plata y oro sin ir a buscarlos** | Se pican, pero hay que explorar y cada mena sale una vez (§5.6) |
| **Encargos a maestros**: arma, montura o joya con calidad de su raza | Tú puedes hacer una buena; la mejor de cada tipo la hace quien dedicó su vida a eso |
| **Aprender** una receta o una técnica | El maestro la enseña a quien le paga o le ayuda |
| **Obra rica**: vidrieras, mármol, dorados, estatuas | Piden materiales de otra región |
| **Gente**: guardias, ayudantes, un cocinero para tu local | Piden sueldo, y con sueldo rinden más |
| **Un local o terreno** en una ciudad | Es de alguien |

### 5.4 Hacerlo tú o pagarlo

La regla del dueño, para todo lo importante:

- **Hacerlo tú** cuesta materiales, estación, receta y tiempo. Sale más barato y
  es tuyo.
- **Encargarlo** cuesta dinero, y a veces un material que tú pones. Es más rápido
  o de mejor calidad, y está hecho al estilo de quien lo hizo.
- **Nada necesario para avanzar exige dinero.** Quien no quiera comerciar puede
  explorar y hacerlo todo, salvo los lujos y las obras de maestro.

### 5.5 Precios sin volverse un juego de números

- Precio = valor base × escasez, siempre entre la mitad y el doble.
- El valor base sale del trabajo: lo que cuestan sus materiales más hacerlo.
- Se lee en palabras: «aquí falta», «aquí sobra». Sin gráficas ni regateo.
- Vender mucho de lo mismo baja su precio **en ese pueblo** por unos días.
- Freno al dinero infinito: la bolsa del pueblo, y que comprar y vender en el
  mismo sitio siempre pierde un poco.

### 5.6 De dónde sale cada cosa

Pedido del dueño (2026-12-31): lo que se pica en cuevas y minas es una cosa, y la
veta con taladro es otra, un origen continuo. Se nombran distinto:

- **Mena**: la que está en la roca de cuevas y hoyos. Se pica a mano y **se acaba**:
  lo picado no vuelve (`picar.md` §15).
- **Veta viva**: el peñasco de la superficie. A mano no da nada; con taladro y
  energía **no se agota** (`energia_y_maquinas.md` §6).

| Origen | Hoy | Se propone |
|---|---|---|
| **Vuelve a crecer** | Madera, fibra, bayas, cosechas, peces, animales, lana, leche, huevos | Igual |
| **Veta viva** (continuo) | Cobre, hierro, carbón, piedra | Igual, y ninguna más |
| **Mena** (se acaba en cada sitio) | Cobre desde 0,9 u; carbón desde 0,9; cristal desde 2; hierro desde 4 | **Plata** desde 2,5 u, **oro** desde 4 (como el hierro, en menos sitios) y **diamante** desde 6, o a cualquier hondura en las cuevas de montaña |
| **Mazmorra** (una vez por cofre) | Cristal, carbón, lingotes, un huevo | Monedas antiguas y, a veces, un diamante |
| **Gente** | Trueque fijo, semillas raras, equipo de montura, recetas | Lo de otra tierra (§5.3), obras de maestro, y los metales de arriba a cambio de dinero |

- **Que no sea pesado** (dueño, 2026-12-31): «no hagas que sea tan hondo […] que
  estén en cuevas de ciertas montañas». El oro se encuentra con relativa facilidad;
  el diamante cuesta un poco más, pero no es una expedición.
- **Dónde está se ve**: algunas montañas son ricas. Sus cuevas muestran plata, oro y,
  a veces, diamante en la pared, y la roca de afuera brilla un poco. Quien aprende a
  reconocerlas sabe adónde ir; nada lo marca.
- Metas de partida, explorando cuevas de montaña con pico de hierro: el primer oro en
  ~10 min y el primer diamante en ~30. Se ajustan hondura y cantidad midiendo.
- El cristal **ya tiene hoy una fuente continua**: la criatura que trabaja en
  «picar» trae uno a veces. La plata, el oro y el diamante no salen así.
- La plata, el oro y el diamante piden **pico de hierro**.
- **Diamante y ámbar de albor**: `progresion_y_automatizacion.md` §2 aprobó el ámbar
  como nivel 4 y nunca se programó. Se propone que **el diamante ocupe su lugar**,
  para no tener dos materiales con el mismo papel. La hebra estelar (nivel 5) sigue
  igual: solo se encuentra explorando.

## 6. Tu negocio

Uno solo sirve para todos: un **mostrador**, pieza de construcción. Lo que pones
encima y lo que hay alrededor decide qué es.

| Pones | Es | Quién llega |
|---|---|---|
| Platos, mesas y cocina | Restaurante o posada | Vecinos con hambre, viajeros, golosos |
| Armas, armaduras y un yunque | Herrería | Guerreros, guardias, aventureros |
| Pociones, pergaminos y cristales | Tienda de magia | Magos, sabios, curiosos |
| Lo que traes de tus viajes | Tienda de aventurero | Coleccionistas, herreros, otros aventureros |

- **Nadie aparece de la nada.** Los clientes son gente del mundo: caminan hasta
  ahí porque les falta algo o les gusta lo que vendes. Se ven llegar, mirar,
  probar y decidir.
- **La fama corre**: un plato bueno hace que el viajero lo cuente en su pueblo, y
  de ahí vienen más. El lugar importa: junto a un camino pasa más gente.
- **Tu gracia es lo que haces tú**: cocinar con lo que cultivas, forjar lo que
  picas. Lo comprado para revender deja poco.
- **Profundidad por oficio, sin grindeo**: se avanza por **calidad y variedad**
  (ingredientes, herramienta, receta, maña), no por repetir lo mismo cien veces.
- **Se delega**: un aldeano o una criatura atienden mientras exploras. Sin nadie,
  el negocio cierra y no pasa nada malo.
- También **piden**: «para el festival necesito diez platos», «una espada que
  aguante a ese bicho».
- Con el tiempo, un local con fama hace que se instale gente alrededor. Es el
  camino natural a tu pueblo y, más adelante, a tu reino.

## 7. Aventureros

Gente del mundo que hace lo mismo que tú: explora, vuelve con botín, compra y
come. A veces vuelven heridos, a veces cuentan de una ruina que no conocías y a
veces no vuelven, y alguien pregunta por ellos.

## 8. Cómo se une con la amenaza (`mundo_vivo.md` §15)

Con esto la amenaza no necesita guion. Si corta un camino, falta hierro; si falta
hierro, sube el precio y te piden armas; los que huyen llegan a tu posada con la
noticia. Un pueblo que prosperó gracias a ti aguanta más.

## 9. Que corra bien

- **Cerca de ti**, cada persona camina, trabaja y compra de verdad.
- **Lejos**, el pueblo es una tabla de números que avanza **una vez por día del
  mundo**, repartida en varios cuadros y fuera del hilo principal.
- **Determinista** por semilla, día y lo que hicieron los jugadores: en coop manda
  el anfitrión y se guardan solo los cambios.
- Meta: menos de 0,2 ms por cuadro de promedio con unos 110 asentamientos. Se
  mide antes de darlo por hecho.

## 10. Lo que NO es

- No es una hoja de cálculo: sin gráficas, impuestos ni bolsa de valores.
- No castiga: nadie muere de hambre a la vista, tu tienda no quiebra y no hay
  alquiler que te persiga.
- No marca nada en el mapa (`mapa_y_marcas.md`): te enteras hablando y mirando.
- Los gremios siguen en pausa.

## 11. Fases (cada una se juega sola)

1. **Razas y pueblos que se distingan** a la vista. Sin esto lo demás no se nota.
2. **Un pueblo vivo** (§13): almacén, necesidades, oficios que producen, pedidos que
   salen de una falta real y diálogos con hechos.
3. **Dinero y mostrador**: monedas, plata, oro y diamante, encargos a maestros y tu
   primer negocio. Se empieza por el **restaurante**, porque la cocina y la huerta
   ya existen.
4. **El mundo entre pueblos**: caravanas, aventureros, fama y criaturas como
   ecosistema.
5. **La amenaza**, los bandos y los reinos, incluido el tuyo.

La fase 2 se prueba con números antes de verse: simular 50 años sin que ningún
pueblo se vacíe ni acumule sin fin, en tres semillas.

## 12. Por decidir (con mi recomendación)

1. **¿Moneda o solo trueque?** Moneda de cobre, plata y oro acuñada solo en
   ciudades, junto al trueque.
2. **¿La gente envejece y muere?** Sí, muy despacio y sin drama: de viejos y fuera
   de escena, y queda en la Crónica. Quien vive en tu base no muere.
3. **¿Primer negocio?** El restaurante.
4. **¿El diamante reemplaza al ámbar de albor?** Sí (§5.6).

## 13. Un pueblo vivo (fase 2, 2027-01-01)

Alcance: almacén, oficios, faltas de verdad, pedidos y charlas que salen de ellas, y un día
con vueltas. Nacer, envejecer y mudarse entre pueblos (§3) va con la fase 4.

### 13.1 El almacén y los oficios (`TownLife`, `src/Features/Villages/Domain/`)

- Seis bienes: **comida, madera, piedra, metal, tela y herramientas**.
- Siete oficios de vecino: quien **siembra, pesca, tala, corta piedra, saca metal, teje** o
  **forja**. Comerciante, sabio, entrenador y sereno siguen igual.
- Cuántos hay de cada uno sale de lo que ese pueblo gasta y de su terreno: en la costa se
  pesca, en la montaña se saca metal. Siempre hay quien haga comida.
- Una vez por día del mundo cada oficio produce y el pueblo gasta. El herrero gasta metal y
  madera: sin ellos no forja. Sin herramientas, todos rinden la mitad.
- **Lleno** es unos 8–10 días de gasto. Con menos de un cuarto **falta**; con más de una vez
  y media **sobra**. El almacén no pasa de dos veces y media: nada se acumula sin fin.
- **Cosas que pasan**, por semilla: mala cosecha, tormenta que se lleva techos, herramientas
  rotas, mina vacía, buena pesca, fiesta. Cada pueblo, una cada ~8 días.
- Cada 5 días alguien va a cambiar a otro pueblo y trae una parte de lo que más falta. Así
  ninguna falta dura para siempre, aunque no estés.
- Si la comida u otro bien falta varios días seguidos, **alguien cambia de oficio**.

### 13.2 El estado

- Lo de un pueblo es función de la semilla, el día y una **libreta**: lo que los jugadores
  dieron o se llevaron (pueblo, día, bien, cuánto). Solo la libreta se guarda
  (`pueblos.json`) y se manda en coop; el orden en que llega no cambia el resultado.
- Lejos no se calcula nada: al acercarte se avanza desde el último día que se sabía.

### 13.3 Que se vea (si no se ve, no cuenta)

- **El almacén** está al borde de la plaza, bajo un techo: troncos, piedras, sacos, metal,
  rollos de tela y herramientas. Hay tantos como de verdad quedan.
- **Cada oficio tiene su lugar**: el tajo del leñador, el banco del cantero, la fragua, el
  telar, el secadero de pescado, la carreta de mena. La fragua solo está encendida si se
  trabaja.
- **Cada uno lleva su herramienta** en la mano y, al ir al almacén, su carga a la espalda.
- **El día**: sale a trabajar, a media mañana lleva lo hecho, al mediodía come en la plaza,
  vuelve, lleva lo de la tarde y termina en la plaza. Según el día, antes de la plaza visita
  a otro. A quien le falta con qué trabajar no trabaja: espera junto a su puesto y lo dice.
- Caminan **rodeando** casas, vallas y puestos (búsqueda en cuadrícula), no a través.
- Las cosas de los oficios chocan: no se atraviesan.

### 13.4 Hablar y ayudar

- Lo que dicen sale de **hechos**: qué falta, qué pasó, quién cambió de oficio, qué trajo el
  que viajó, quién ayudó. Con su carácter. Sin hecho nuevo, un saludo.
- **Los pedidos de traer cosas salen de una falta real.** Quien la sufre te dice qué necesita
  y por qué. Se entrega ahí mismo, sin aceptar nada antes. Si otro la resolvió, ya no lo pide.
- Al entregar, el almacén sube a la vista, quien no podía trabajar vuelve a hacerlo y durante
  días te lo agradecen por lo que hiciste.
- Premio: algo de lo que a ese pueblo le sobra, y amistad.
- Los encargos viejos de traer algo que ya aceptaste se pueden entregar; no salen nuevos.
  Los de mostrar una criatura siguen.
- **El trueque** sigue la escasez: lo que falta vale hasta el doble y lo que sobra hasta la
  mitad. Se lee «aquí falta» o «aquí sobra». Lo que cambias entra y sale del almacén.

### 13.5 Pruebas

- 5000 días en tres semillas: ningún pueblo pasa más de 20 días seguidos sin comida, ningún
  bien pasa del tope, y faltas hay siempre en unos pueblos y no en todos.
- La libreta en cualquier orden da lo mismo.
- Los caminos no cruzan casas ni puestos.
- Costo: avanzar un pueblo 1000 días, menos de 10 ms; armar el día de una ciudad, en otro hilo.
- `--foto-vida <carpeta>`: un día entero de un pueblo, una falta, la entrega y lo que cambia.
