# Spec: Mundo vivo — un planeta abierto, tres reinos, criaturas que trabajan, pueblos, gremios e historia procedural

Estado: **Aprobado** (2026-12-05, v2 con las regiones culturales y las
armas por región). El dueño dijo «de aquí en adelante, trabaja tú»; con
eso se toman **mis recomendaciones de §20**:
- dos tipos de pelea;
- postura en vez de estamina;
- tres casillas de equipo;
- ritmo de amenazas Vivo por defecto;
- tres pichones;
- las cinco razas;
- alquiler con gracia;
- tope de 10 criaturas trabajando por base;
- el orden de fases de §19;
- las 13 regiones y las diez clases de arma.

El dueño puede cambiar cualquiera de estas decisiones.

La v2 suma el séptimo mensaje del dueño:
- Combate de **acción tipo Sekiro** (§12).
- **Equipo** de tres casillas (§13).
- **Vidas enteras** dedicadas a un oficio, como la de arqueólogo (§14).
- **Sin final**, como Minecraft, con **amenazas procedurales** que avanzan
  por el mundo (§15).
- **Ser rey** de tu pueblo (§16).
- **Romance, matrimonio e hijos** (§17).
- **Hasta dónde llevar lo procedural**: la prehistoria del mundo (§18).

Y el octavo mensaje:
- **Regiones inspiradas en culturas reales**, con nombres inventados,
  como en el anime del héroe del escudo (§6.0).
- **Armas, herramientas y ropa de cada región**: occidentales,
  orientales, americanas…, siempre de fantasía medieval (§13.1).

Amplía `loop_criaturas.md` (el paraguas aprobado). Pedido del dueño
(resumido, mensajes 5 y 6):

- Eres un **aventurero** en un mundo de fantasía **sin final**. La
  historia no está escrita: se escribe sola, como en *Kenshi*.
- **Un solo planeta** (la sensación de *No Man's Sky*, sin ser eso).
- **Libertad para moverte por todo el mundo**: cielo, tierra y mar, como
  Pandora en *Avatar*. La primera película era de voladores; la segunda
  abrió un mundo enorme bajo el océano. Lo que todavía no sabes cómo
  pasar, lo pasas cuando consigues la criatura que puede.
- **Elegir una criatura al inicio**: una voladora de aguante y rapidez
  moderados.
- **Acuáticas** que cruzan lagos y ríos y **bucean contigo encima**.
  Cuevas acuáticas y océanos profundos.
- **Terrestres** súper rápidas, que escalan y te ayudan a cultivar y a
  cazar.
- **Criaturas que trabajan y automatizan**, como en *Palworld*.
- **NPCs y asentamientos procedurales**: razas, ciudades y gremios (de
  aventureros para domar, de cazadores para cazar y pescar).
- Puedes poner tu tienda, ser herrero, comprar una propiedad con pago
  mensual o **fundar tu propio pueblo**. Lo del pueblo y los NPCs de Ecos
  del Tiempo, pero en 3D y sin mazmorras.
- **Chill, sin grindeo ni farmeo.**
- **Todo procedural**, para no tardar en crear cada cosa nueva: la base
  procedural ya está y lo nuevo sale de ella.

---

## 1. La idea

Llegas como **aventurero** a un planeta enorme con un **pichón que
eliges**. No hay misión principal ni final. El mundo tiene sus razas,
sus ciudades, sus gremios y su historia, que sigue pasando aunque no
mires. Tú decides qué ser: domador que completa el Códice, herrero con
tienda en la ciudad, pescador de alta mar, fundador de un pueblo lleno
de amigos y criaturas que trabajan, o todo a la vez.

**No hay final**, como en Minecraft: el juego termina cuando tú quieras.
El mundo sigue generando situaciones (§15).

Lo que te hace avanzar no son niveles ni grindeo. Son tres cosas:

1. **A dónde puedes llegar**: cielo, tierra y mar se abren con las
   criaturas que domas (§3).
2. **A quién conoces**: amistades, gremios, tu pueblo (§6–§8).
3. **Qué tan cómoda es tu vida**: tus criaturas automatizan el trabajo
   pesado (§5).

## 2. El inicio: eliges tu pichón

- Al empezar eliges uno de **tres pichones**, cada uno de un linaje de
  aves distinto (sale del generador de aves, con la semilla del
  jugador). Los tres son **voladores medianos**: aguante medio y rapidez
  media-baja, para que el mundo se sienta grande y el pichón no sea la
  mejor montura del juego (§4.6 de `loop_criaturas.md`).
- Cada uno tiene una **habilidad distinta** para el inicio:
  - **Planeador**: más planeo y térmicas.
  - **Nadador**: se posa y se zambulle mejor.
  - **Cantor**: calma a las criaturas y ayuda a domar.

  La elección cambia el estilo del principio, no lo que puedes hacer.
- El pichón crece (§4.1 del paraguas) y siempre es tu compañero
  especial. Nunca se pierde y siempre viene cuando lo llamas.
- Esto reemplaza «linaje al azar» del §4.1 del paraguas.

## 3. Tres reinos: cielo, tierra y mar (como Pandora)

El planeta se piensa como **tres mundos encimados**. Cada uno tiene sus
criaturas, sus lugares y su forma de moverte. Ninguno está cerrado con
llave por la historia: lo que te detiene es **cómo llegar**, y eso se
resuelve **domando** (como en un metroidvania, pero abierto).

| Reino | Qué hay | Qué necesitas para llegar al fondo |
|---|---|---|
| **Cielo** | Picos-nido, islas altas, mares de nubes, corrientes que dan la vuelta al mundo, tormentas con criaturas de rayo | Un ave adulta (el techo de vuelo sube al crecer), aves de altura para las capas más altas |
| **Tierra** | Praderas, bosques, cañones, acantilados, cuevas, volcanes suaves | Terrestres **rápidas** para las llanuras, **escaladoras** para acantilados y paredes, **excavadoras o luminosas** para cuevas hondas |
| **Mar** | Lagos, ríos, arrecifes, bosques de algas, **cuevas submarinas**, fosas profundas con luz propia, ruinas hundidas | Acuáticas que **flotan** (cruzar lagos y ríos, pescar mar adentro) y que **bucean** contigo encima (sin límite de aliento, §4.4), para las fosas hondas |

### 3.1 El mar como mundo grande

- **Bajo el agua hay biomas propios**, generados como los de tierra:
  arrecifes de colores cerca de la costa, praderas de algas, cañones
  submarinos, cuevas con aire (bolsas donde respirar y descansar) y
  fosas oscuras con criaturas bioluminiscentes.
- La **luz baja con la profundidad** (azul y cada vez más oscuro). En lo
  hondo solo se ve lo que brilla, la luz de tu criatura y lo que ilumina
  tu antorcha de cristal.
- **Corrientes marinas** que se aprovechan como las térmicas del cielo:
  te llevan rápido sin gastar estamina.
- **Montar una acuática**: en la superficie es un bote vivo (cruzas
  ríos y lagos, pescas desde su lomo mar adentro, §5.2). Con Espacio
  bucea y te lleva; tú respiras mientras vas montado.
- Implementación: el océano ya tiene fondo (`floorRadius`). Se suman un
  ruido de cuevas bajo el agua, rocas, algas instanciadas y la luz por
  profundidad. El presupuesto está en §11.

### 3.2 La tierra como mundo grande

- **Terrestres rápidas**: las mejores en llanuras y caminos. Van más
  rápido que el pichón a ras del suelo, pero no vuelan.
- **Escaladoras**: suben paredes y acantilados (la criatura se pega a la
  pared con IK en las patas y la cámara se acomoda). Abren mesetas,
  cañones y nidos que desde el aire son difíciles de ver.
- **Excavadoras**: abren pasos en cuevas (rompen rocas marcadas) y
  encuentran minerales.

### 3.3 Por qué se siente libre

- Desde el inicio puedes ir **a cualquier lado del planeta** volando con
  tu pichón. Lo que no alcanzas todavía son lo más alto del cielo, lo
  más hondo del mar y las paredes y cuevas.
- **Siempre hay algo a la vista** que todavía no sabes cómo alcanzar:
  una cueva bajo el agua, una isla muy alta, una pared con un nido. Esa
  curiosidad es el motor del juego (el «¿cómo llego ahí?»).

## 4. Todo procedural: una sola base para todo

Regla de diseño pedida por el dueño: **nada se hace a mano uno por
uno**. Cada tipo de cosa tiene un **genoma** (datos que salen de una
semilla) y un **constructor** que lo vuelve malla, animación y reglas.
Agregar algo nuevo es agregar **datos**, no código.

| Cosa | Genoma (datos) | Constructor (código, una vez) |
|---|---|---|
| Criaturas (151) | Esqueleto (ave, cuadrúpedo, serpiente, pez/manta, insecto) + proporciones, colores, patrones de su cultura, elemento, aptitudes de trabajo (§5), stats | Malla de primitivas + animación procedural (IK, resortes, ondulación) + IA por estados |
| Fauna de caza y peces | Igual, más simple | El mismo constructor, con menos detalle |
| NPCs | Raza, cuerpo, ropa de su cultura, oficio, personalidad, rutina, nombre | Malla del viajero con variantes + rutina por horario |
| Nombres | Sílabas y reglas por cultura | Generador de nombres (como el de los aprendices de Ecos, pero por cultura) |
| Asentamientos | Raza, tamaño, terreno, oficios, gremios | Plano procedural (plaza, calles, edificios por función) con gramática de formas |
| Edificios | Función + estilo de la raza (paredes, techos, colores) | Piezas modulares (las mismas de la construcción del jugador) |
| Encargos | Plantilla (verbo + objeto + lugar + quién pide) | Generador de encargos que mira el mundo (qué hay cerca y qué falta) |
| Eventos del mundo | Catálogo con condiciones | Tirada determinista por día (`mulberry32(semilla, día)`, como Ecos) |
| Recetas, objetos | Filas de datos | Las reglas de crafteo y cocina (§21 del paraguas) |

Todo es **determinista por semilla** y **serializable**: en coop solo
viajan la semilla y los cambios (CLAUDE.md).

## 5. Criaturas que trabajan (como Palworld)

### 5.1 Aptitudes de trabajo

Cada criatura tiene **1 a 3 aptitudes**, con nivel de 1 a 4 (sale de su
familia y su genoma). Se ven en el Códice.

| Aptitud | Qué hace en la base | Qué hace contigo afuera |
|---|---|---|
| Cultivar | Planta y cosecha | — |
| Regar | Riega las huertas (las acuáticas y de agua) | — |
| Talar | Tala árboles marcados cerca | Tala más rápido contigo |
| Minar | Rompe rocas y minerales marcados | Abre pasos en cuevas |
| Pescar | Pesca en el lago de la base | Te lleva mar adentro y saca peces contigo |
| Cazar | — | Rastrea y trae caza |
| Recolectar | Junta bayas, fibras y lo que cae | Recoge lo que hay alrededor |
| Transportar | Lleva cosas a los cofres | Carga más (suma casillas) |
| Cocinar | Cocina en la cocina de la base | — |
| Encender | Mantiene fogatas y hornos, da luz | Ilumina cuevas y fosas |
| Construir | Ayuda a terminar piezas más rápido | — |

### 5.2 Afuera, contigo

La compañera que llevas fuera **te ayuda en lo que estás haciendo**,
según sus aptitudes:

- **Pescar**: con tu caña desde la orilla, como siempre. Si quieres ir
  mar adentro o al medio de un lago, te subes a tu acuática: flota
  quieta mientras pescas desde su lomo. Una pescadora además ayuda en la
  barra del minijuego (la zona verde es más grande).
- **Cazar**: una cazadora rastrea la presa (huellas que brillan) y la
  acorrala hacia ti.
- **Talar o minar**: la tuya golpea al lado tuyo.
- **Recolectar**: junta lo que tiras al talar y las bayas cerca.

### 5.3 En la base: automatizar sin grindeo

- Las criaturas que **descansan en el establo** de una base (las que no
  van en tu grupo) **trabajan solas** según sus aptitudes y lo que hay en
  la base: huertas, lago, árboles y rocas marcados, cocina, hornos. Lo
  que producen va a los **cofres**.
- Siguen trabajando **aunque no estés** (se calcula al volver, como los
  ayudantes de Ecos, `HelperRules`, que trabajaban sin nadie en el
  pueblo).
- Tope por base: **10 criaturas** trabajando (rendimiento y para que no
  sea una fábrica).
- **Bienestar** (simple y chill): necesitan una **cama** y un
  **comedero** con algo. Si falta, trabajan a la mitad y lo muestran
  (sentadas, tristes). **Nunca** se enferman, se van ni se mueren.
- **Se ve todo**: van caminando a la huerta, riegan con un chorro, cargan
  troncos. Todo con animación procedural. Lejos de la cámara se simula
  sin dibujarse (LOD).
- Objetivo: el trabajo repetitivo lo hacen ellas. **Tú decides qué
  construir y a dónde ir**.

## 6. Razas, asentamientos y NPCs procedurales

### 6.0 Regiones culturales (como en el anime del héroe del escudo)

El planeta se reparte en **regiones**, cada una un reino o una tierra
**inspirada en una cultura del mundo real**, en clave de fantasía
medieval.
- **Nunca se usa el nombre real**: no hay «Japón» ni «China». Cada
  región tiene un nombre inventado que sale del generador de nombres de
  su cultura (§4), distinto en cada mundo.
- Se toman ideas (arquitectura, ropa, armas, música, mitos), nunca
  diseños de una obra en particular.

| Inspiración | Ejemplo de nombre (lo genera la semilla) | Paisaje típico | Arquitectura | Criaturas (familias del §7.2 del paraguas) |
|---|---|---|---|---|
| Europa occidental medieval | Valdoria | Praderas, castillos, ríos | Castillos de piedra, aldeas con entramado de madera | Grifos y caballos (con Grecia), ciervos (con lo celta) |
| China antigua | Reino de Lianhe | Montañas con niebla, ríos anchos, arrozales en terrazas | Pagodas, murallas, puentes de arco | Aves míticas |
| Japón feudal | Islas de Hoshikawa | Islas, bosques de cedros, volcanes | Templos de madera, castillos blancos, torii | Zorros y espíritus, criaturas de río |
| Nórdica | Tierras de Skarnheim | Fiordos, nieve, bosques de pinos | Casas largas, runas | Lobos y renos de escarcha |
| Celta | Brumaglen | Colinas verdes, menhires, costas | Castros redondos, piedras talladas | Ciervos de musgo, selkies |
| Grecia antigua | Thalassos | Costas blancas, olivos, islas | Templos de columnas | Grifos, caballos alados, toros |
| Egipto antiguo | Kemeth | Desierto, oasis, un río grande | Pirámides, obeliscos, templos | Gatos, chacales, escarabajos |
| Persia | Zarvand | Mesetas, jardines, desiertos | Cúpulas, mosaicos, jardines | Leones alados, simurgh |
| India antigua | Varunesh | Selvas, ríos sagrados | Templos tallados, palacios | Elefantes, tigres, nāgas |
| Mesoamérica | Itzalán | Selva, cenotes, montañas | Pirámides escalonadas, ciudades de piedra | Serpientes emplumadas, jaguares |
| Andes | Wankara | Cordilleras, terrazas, lagos altos | Piedra encajada, caminos de montaña | Llamas, osos, vizcachas |
| África occidental | Malindé | Sabana, baobabs, ríos | Mezquitas de barro, mercados grandes | Tortugas, arañas, camaleones |
| Polinesia | Archipiélago de Moana-iti | Atolones, arrecifes, mar abierto | Casas sobre pilotes, canoas de doble casco | Mantas, ballenas, peces |

- Cada región define **datos de cultura** que usa todo lo procedural:
  - generador de nombres;
  - paleta de colores y motivos (patrones de tela, grabados);
  - estilo de edificios (piezas y techos);
  - ropa, armas y herramientas (§13.1);
  - escala musical e instrumentos;
  - comidas típicas;
  - familias de criaturas.

  **Agregar una región nueva es agregar una fila de datos de cultura**.
- Las **razas** (§6.1) viven repartidas entre regiones. Por ejemplo,
  hay Roqueños en las montañas de Skarnheim y en las de Wankara, cada
  grupo con la cultura de su región. Las ciudades grandes mezclan razas
  y culturas.
- La región de inicio es la de praderas suaves (estilo Europa
  occidental), o la que elijas al crear el mundo.

### 6.1 Razas (originales)

Cinco razas, una por zona del mundo, cada una con su cultura, su
arquitectura y su relación con las criaturas. Los nombres son una
propuesta:

| Raza | Dónde vive | Cultura y estilo | Relación con las criaturas |
|---|---|---|---|
| **Llaneros** (humanos) | Praderas y ríos del continente inicial | Aldeas de madera y paja, mercados, molinos | Granjeros y jinetes de terrestres |
| **Roqueños** | Montañas | Ciudades talladas en roca, forjas, minas | Herreros; trabajan con excavadoras |
| **Silvanos** | Bosques | Casas en árboles gigantes, puentes colgantes | Cuidadores y sanadores de criaturas |
| **Mareños** (anfibios) | Costas, arrecifes, ciudades medio hundidas | Palafitos, ciudades de coral y conchas | Pescadores y jinetes de acuáticas |
| **Celestes** (con plumas) | Islas altas y picos | Torres y nidos-casa en los picos | Jinetes de aves; guardan los santuarios del cielo |

Las razas también son **jugables como aspecto** del aventurero (opción
de cosmética al empezar, sin ventajas de stats).

### 6.2 Asentamientos

- Generados por semilla sobre el mapa de puntos de interés (§8 del
  paraguas): **campamentos**, **aldeas**, **pueblos** y **ciudades**
  (5–8 ciudades en el planeta, con la ciudad de la liga entre ellas).
- Cada uno tiene su raza (o mezcla en las ciudades grandes), oficios
  según el terreno (pesca en la costa, minería en la montaña), tiendas,
  posada, tablón de encargos y, en los grandes, **gremios** (§7).
- Se arman con la **gramática de formas** (§4): plaza en el centro,
  caminos que siguen el terreno, edificios por función con el estilo de
  la raza. Se dibujan con las **mismas piezas** que construye el
  jugador.
- **LOD**: de lejos, la silueta y las luces de noche; de cerca, la
  ciudad entera con NPCs.

### 6.3 NPCs

Lo de Ecos del Tiempo, generado en vez de escrito a mano (las reglas de
`game_engine` de Ecos son Dart puro y se portan):

- Cada NPC tiene **raza, aspecto, nombre, oficio, personalidad**
  (amable, gruñón, curioso, tímido…), **rutina** (trabaja de día, va a
  la posada al atardecer, duerme de noche), **casa** y, a veces,
  **criaturas** propias.
- **Amistad**, con regalos, encargos y charlas, e **hitos** con premios,
  como la pista de 9 hitos de Ecos (`resident_milestone_rules`).
- **Charlas** que dependen de la amistad, el lugar, la hora y lo que pasó
  en el mundo (`NpcTalkRules` de Ecos más plantillas con fichas como
  `{criatura}`, `{ciudad}` o `{evento}`).
- **Pedidos y órdenes** como los de Ecos (pescado, cosecha, objetos,
  ver una criatura), generados por lo que hay en su zona.
- **Simulación por niveles**: los NPCs cerca del jugador caminan y
  trabajan de verdad. Los lejanos solo avanzan su estado una vez por día
  del mundo (qué hicieron, a dónde fueron). Así cuestan casi nada.

## 7. Gremios, oficios y vida

### 7.1 Gremios

> **En pausa (dueño 2026-12-11).** Los gremios no se hacen por ahora.

En pueblos grandes y ciudades. Unirse es libre. Cada gremio tiene
**rangos** que suben con lo que haces (sin grindeo: cada rango pide
cosas distintas, no repetir lo mismo) y da acceso a encargos, recetas y
lugares.

| Gremio | Para quién | Qué ofrece |
|---|---|---|
| **Gremio de aventureros** | Domadores y exploradores | Encargos de domar, encontrar criaturas del Códice, explorar lugares, ayudar con criaturas que causan problemas. Pistas de legendarios |
| **Gremio de cazadores** | Caza y pesca | Pedidos de carne, pieles y peces; torneos de pesca; mapas de cardúmenes y presas |
| **Gremio de artesanos** | Herreros, carpinteros, cocineros | Recetas, bancos de trabajo mejores, pedidos de objetos y comidas |
| **Gremio de mercaderes** | Comercio | Puesto en el mercado, caravanas entre ciudades, rutas de comercio |
| **Gremio de constructores** | Tu pueblo | Planos de edificios, ayuda para que tu pueblo crezca |

### 7.2 Oficios

Herrero, cocinero, pescador, granjero, domador, mercader, carpintero.
No hay niveles de oficio (`vision.md`): de haberlo hecho vienen
recetas, contactos y fama, no números. Las criaturas con la aptitud
del oficio te ayudan (§5).

### 7.3 Tu vida en el mundo

- **Tu tienda**: el puesto de Ecos (`player_shop.md`, `stall_rules`) en
  una ciudad o en tu pueblo. Pones precios y llegan clientes NPC según
  la demanda; tus criaturas pueden atender (aptitud transportar).
- **Propiedad en una ciudad**: comprar o **alquilar** una casa o un
  local.
  - El alquiler se paga una vez por **mes del mundo** (28 días).
  - Si no pagas: tienes una semana de gracia y después la casa se
    cierra, pero **tus cosas van a un cofre del gremio** y no se pierde
    nada (chill).
  - Comprarla cuesta más, pero ya no se paga nunca.
  - Ecos no tenía alquileres: esto es nuevo.
- **Fundar tu pueblo**: tu base (§9.5 del paraguas) puede volverse
  pueblo.
  - Los NPCs que se hacen tus amigos **pueden mudarse** a tu pueblo
    (invitación como en Ecos, con relación alta): construyes su casa y
    traen su oficio y su tienda.
  - El pueblo crece de **caserío → aldea → pueblo → ciudad** con las
    reglas de renombre y ánimo de Ecos (`renown_town_growth.md`,
    `town_mood.md`).
  - Los vecinos piden mejoras (caminos, faroles, muelles) y **nunca se
    van enojados**: si están tristes, solo dejan de ayudar tanto.
- Todo esto es **opcional**. Nadie te obliga a pagar nada para jugar.

## 8. Historia que se escribe sola (como Kenshi, pero chill)

- **Facciones**: cada ciudad y cada raza tienen relaciones entre sí
  (aliadas, rivales, neutrales) que cambian con los eventos.
- **Bien y mal**: también hay facciones malas.
  - **Cazadores furtivos**: capturan criaturas a la fuerza y las venden.
  - **Bandidos de caminos**: asaltan caravanas.
  - **Saqueadores de ruinas**.

  Se enfrentan con combates por fases contra sus criaturas (el combate
  del paraguas). Al vencerlos, las criaturas que tenían quedan libres y
  confían en ti. No hay sangre ni muerte: los furtivos huyen o los lleva
  la guardia.
- **El mundo avanza solo**, una vez por día del mundo, con tiradas
  deterministas, como los eventos de Ecos pero más grandes:
  - Caravanas que viajan entre ciudades.
  - Ferias y festivales.
  - Migraciones de criaturas por estación.
  - Tormentas que traen criaturas de rayo.
  - Una aldea que crece o queda vacía.
  - Una rivalidad que se vuelve torneo.
  - Furtivos que se instalan en un bosque.
  - Un legendario que aparece.
- **Tus acciones cuentan**:
  - Si ayudas a una aldea, crece y te recuerda.
  - Si echas a los furtivos de un bosque, vuelven las criaturas.
  - Si tu tienda vende mucho hierro, los precios bajan.
- **Crónica del mundo**: un libro donde se anota lo que pasó, con
  fecha: «Día 34: la caravana de Roca Alta llegó a Puerto Coral.
  Día 36: furtivos en el Bosque Hondo». Es tu historia, escrita sola.
- **Sin final**: siempre hay algo nuevo, porque el mundo genera
  situaciones, no misiones fijas.

## 9. Sin grindeo ni farmeo: reglas de diseño

1. **Nada bloquea por nivel**: lo que te detiene es a dónde puedes
   llegar (§3), y eso se resuelve domando, no repitiendo.
2. **Lo repetitivo lo hacen las criaturas** (§5). Tú haces lo que es
   divertido hacer una vez: explorar, domar, construir, decidir.
3. **Nada se pierde**: ni al morir, ni al no pagar, ni si no juegas en
   días.
4. **Nada se te exige a diario**: los pedidos esperan, no hay rachas
   ni castigos por faltar.
5. **Premios variados**: lugares nuevos, criaturas, amigos, recetas,
   piezas bonitas. Nunca «+1 % de daño».
6. **El tiempo no se desperdicia**: viaje rápido con costo, buenas
   monturas y criaturas que traen cosas.

## 10. Coop

Todo sigue la tabla del §15 del paraguas:

- El anfitrión simula NPCs, asentamientos, eventos y el trabajo de las
  criaturas en las bases.
- La amistad con cada NPC es de cada jugador.
- El pueblo propio es de la sala y lo editan todos (§9.8 del paraguas).
- La crónica es una sola para el mundo.

## 11. Rendimiento

- **NPCs**: a lo sumo **20 animados en detalle** cerca; el resto en LOD
  (silueta, luego nada) y simulación diaria. IA ≤ 0,5 ms de CPU por
  cuadro.
- **Asentamientos**: piezas instanciadas; una ciudad lejana es una sola
  malla simple con luces.
- **Mar**: algas instanciadas y luz por profundidad en el shader del
  agua. Las cuevas submarinas usan los mismos voxels que las cuevas de
  tierra.
- **Criaturas trabajando**: ≤ 10 por base; las que no se ven se
  simulan a 2 Hz.
- Todo se mide en release en la GTX 1060 (meta 60 FPS).

## 12. Combate de acción (tipo Sekiro, simple y opcional)

> **2026-12-07 — `combate.md` v2 manda sobre esta sección.** El dueño
> pidió combo de ataque débil, fuerte y bloqueo con parry, y que **las
> criaturas del Códice también se peleen así, en tiempo real** (se
> cansan, no se hieren). Se conserva de aquí: postura en vez de
> estamina, las tres casillas y que nadie muere. La habilidad de la
> compañera se suelta con **Q** y se bloquea con **clic derecho**.


Pedido del dueño: ágil como Sekiro, con parry y esquiva, **sin combos**:
**ataque ligero, ataque fuerte y una habilidad**, como en los Souls. Lo
que te equipas cambia cómo se siente. Y **quien no quiera pelear, no
pelea**.

### 12.1 Dos tipos de pelea, cada uno en lo suyo

| | **Duelo de criaturas** (ya aprobado, §6 del paraguas) | **Combate de acción** (nuevo) |
|---|---|---|
| Quién pelea | Tus criaturas contra criaturas o entrenadores | **Tú**, en tiempo real (tu compañera ayuda sola) |
| Contra quién | Criaturas salvajes del Códice, entrenadores, maestros de la liga, guardianes | **Enemigos hostiles**: bandidos, furtivos, saqueadores, ejércitos de una amenaza (§15), monstruos que no son del Códice |
| Regla | Zona de pelea y «Por fases» de Ecos | Acción: ligero, fuerte, habilidad, parry, esquiva |
| Para qué | Domar, el Códice, la liga | Defender, explorar ruinas peligrosas, enfrentar amenazas |

Las criaturas del Códice nunca se pelean en acción (siguen la regla de
§9.2 del paraguas: no se las hiere). Ver pregunta 1 de §20.

### 12.2 Controles (sin combos)

- **Clic izquierdo**: ataque ligero. **Clic derecho**: ataque fuerte
  (mantener carga un poco más). **Q**: la habilidad del arma o del
  complemento (con recarga).
- **Bloquear y parry**: mantén **F** para bloquear. Si lo aprietas justo
  antes del golpe (ventana de 0,15 s), es **parry**: el golpe rebota con
  chispas, sonido y un instante de cámara lenta (0,1 s).
- **Esquiva** (Ctrl, ya hecha): con 0,2 s en que no te pegan.
- **Salto** (Espacio): también para esquivar barridos.
- En la barra de herramientas (§21.2 del paraguas), el arma en la mano
  es lo que se usa. Sin arma, la herramienta sirve de arma débil.
- **Teclas**: F, Q y R hoy tienen otros usos:
  - F: alimentar a la montura y el aletazo de las carreras.
  - Q: el poder de las carreras.
  - R: sacar o guardar la compañera.

  En la fase 11 se arma un **mapa de controles único**. Durante una
  pelea mandan las teclas de combate y fuera de ella, las de siempre.

### 12.3 Postura en vez de estamina (como Sekiro)

> **Cambiado el 2026-12-07** por pedido del dueño: el jugador **sí tiene
> estamina** (atacar, esquivar y bloquear la gastan), como Skyrim o
> Tainted Grail. La postura queda para los enemigos. Ver `combate.md`
> §4.1.

- El jugador **no tiene estamina** (decisión del paraguas). En su lugar,
  tú y cada enemigo tienen **postura**. Es la misma idea que la barra de
  quiebre de Ecos.
- Bloquear sube tu postura. Hacer parry sube **la del enemigo**. Golpear
  a un enemigo que bloquea también sube la suya.
- **Postura llena = quebrado**: queda abierto 2 s y un ataque fuerte es
  **golpe decisivo**. No hay sangre ni muerte en pantalla:
  - Los bandidos **se rinden** y huyen o los lleva la guardia.
  - Los monstruos de una amenaza **se deshacen en humo**.
- La postura baja sola cuando no la cargas. Tu vida (§14.1 del paraguas)
  es la de siempre: si llega a 0, reapareces sin perder nada.

### 12.4 Los enemigos

- Cada ataque enemigo **avisa** (una pose de carga clara y un destello),
  con su ritmo. Los fuertes tienen un ataque que no se puede bloquear
  (aviso rojo): ese se esquiva o se salta.
- Se arman con el mismo **genoma** que los NPC y las criaturas (§4):
  cuerpo, arma y estilo de ataque salen de datos. La animación de ataque
  es **procedural** (arcos de golpe por fórmula según el arma, IK en los
  pies), como todo.
- Sin dificultad artificial: la exigencia sale de leer y reaccionar. En
  opciones hay **asistencia** (ventana de parry más grande y avisos
  más largos) para quien quiera algo más tranquilo.

### 12.5 Tu compañera en la pelea de acción

- La criatura que llevas fuera **pelea sola** a tu lado con su IA:
  ataca y distrae.
- Con **R** le pides su **técnica** (recarga larga). Es tu
  «habilidad extra», no un combo.
- Montado: ataques desde la montura (ligero y fuerte); la esquiva es de
  la montura.

### 12.6 Quien no quiere pelear

- **Nunca es obligatorio**. Las amenazas (§15) se pueden enfrentar
  comerciando, construyendo defensas, hablando o mudándose.
- **Ningún contenido de vida** (oficios, pueblo, Códice, carreras,
  romance) pide combate de acción.
- En la creación del mundo se elige un **ritmo de amenazas**
  (§15.4); en «Tranquilo», casi no hay enemigos hostiles.

## 13. Equipo: solo tres casillas

Pedido del dueño: nada de una armadura por cada parte. **Tres
casillas**:

| Casilla | Qué va | Qué cambia |
|---|---|---|
| **Mano** | Un **arma** (de una de las clases de §13.1, en la versión de su región) **o una herramienta** (hacha, pico, caña, pala de arqueólogo) | Cómo atacas o en qué eres bueno trabajando. Cada clase de arma tiene su ligero, su fuerte y **su habilidad** |
| **Ropa** | **Una sola prenda** (ropa de viaje, armadura ligera, armadura pesada, traje de buzo, ropa de minero, ropa elegante) | **Ligera**: esquiva más larga y corres más. **Pesada**: aguantas más golpes, esquiva corta. **De oficio**: ayuda en lo suyo (bucear más, ver vetas, más amistad en charlas) |
| **Complemento** | Un amuleto, anillo, capa o bolso | Un efecto: más vida, parry más fácil, saciedad de montura, más casillas, una habilidad (Q) |

- **El «build» sale de combinar los tres**. Ejemplos:
  - Dagas + ropa ligera + capa del viento: un ninja ágil.
  - Maza + armadura pesada + amuleto de piedra: un tanque.
  - Pico + ropa de minero + lámpara: un minero.
- Se ven puestos en el personaje, cada uno con variantes procedurales
  de color y forma.
- En la barra de herramientas (§21.2 del paraguas) puedes tener varias
  armas y herramientas: la que está en la mano es la de la casilla
  «Mano».
- Cambiar la ropa o el complemento se hace con el inventario abierto
  (no en plena pelea).

### 13.1 Armas, herramientas y ropa de cada región

Ligero, fuerte y habilidad son **los botones**. Lo que hace cada botón
depende de la **clase de arma**, y cada clase existe **en la versión de
cada región**.

**Clases de arma** (cada una con su ritmo: rapidez, alcance, cuánto
rompe la postura, y una habilidad propia):

| Clase | Cómo se siente | Habilidad (Q) | Versiones por región (ejemplos) |
|---|---|---|---|
| Espada recta | Equilibrada, buena para parry | Estocada que atraviesa | Espada de cruz (Valdoria), jian (Lianhe), espada de hoja ancha (Brumaglen), espada vikinga (Skarnheim), xiphos (Thalassos) |
| Hoja curva a dos manos | Cortes rápidos y largos, la del samurái | Desenvainado: un corte instantáneo | Tipo katana (Hoshikawa), miao dao (Lianhe) |
| Sable curvo | Rápido, corta al pasar | Torbellino corto | Tipo shamshir (Zarvand), tipo khopesh (Kemeth), talwar (Varunesh) |
| Dagas dobles | Muy rápidas, poco alcance, la del ninja | Paso en sombra (te pones a la espalda) | Tipo kris (Varunesh), katar (Varunesh), cuchillos de obsidiana (Itzalán), dagas de bronce (Kemeth) |
| Asta (lanza o alabarda) | Mucho alcance, mantiene lejos | Barrido en círculo | Naginata y yari (Hoshikawa), guandao (Lianhe), alabarda (Valdoria), lanza con plumas (Itzalán), tridente (Moana-iti), dory (Thalassos) |
| Maza y martillo | Lenta, rompe postura y escudos | Golpe al suelo con onda | Tipo macuahuitl de obsidiana (Itzalán), garrote con dientes de tiburón (Moana-iti), martillo rúnico (Skarnheim), maza estrellada (Wankara) |
| Hacha | Fuerte y rápida a la vez; también tala | Hachazo giratorio | Hacha barbada (Skarnheim), hacha de guerra (Valdoria), hacha de bronce (Kemeth) |
| Bastón | Defensivo, golpes en cadena simples | Molino que desvía golpes | Bo (Hoshikawa), bastón de monje (Lianhe), bastón tallado (Malindé) |
| Arco | Distancia, se apunta en 1ª y 3ª persona y se tensa (§9.2 del paraguas) | Tiro cargado especial | Arco largo (Valdoria), yumi (Hoshikawa), arco compuesto (Zarvand), arco de caña (Itzalán) |
| Arrojadiza | Distancia corta, vuelve o enreda | Lanzamiento especial | Chakram (Varunesh), boleadoras (Wankara), atlatl con dardos (Itzalán), bumerán de madera (Malindé) |

**Reglas para que ninguna región sea «la mejor»**:
- La **clase** decide cómo se juega.
- La **versión regional** cambia la forma, los colores, el sonido y un
  **rasgo chico** (por ejemplo, la katana tiene la ventana de parry un
  poco más grande y la espada vikinga rompe un poco más la postura).
- La **calidad** sale de los materiales y del herrero, no de la región.

**Cómo se consiguen**:
- Se compran o se forjan **en su región**. Los herreros de cada región
  enseñan sus recetas. Es una razón más para viajar.
- Un herrero con oficio alto puede **mezclar**: forma de una cultura con
  material de otra (una espada recta de acero de Skarnheim con grabados
  de Lianhe).

**Herramientas y ropa** siguen la misma idea:
- Herramientas: el hacha, el pico, la caña y la pala tienen la forma de
  su región y funcionan igual.
- Ropa: cada región tiene ropa de viaje, armadura ligera, armadura
  pesada y trajes de oficio con su estilo:
  - Lamelar en Lianhe y Hoshikawa.
  - Cota de malla y placas en Valdoria.
  - Algodón acolchado en Itzalán.
  - Lino y bronce en Kemeth y Thalassos.
  - Pieles en Skarnheim.

**Todo procedural**:
- Un arma es **clase + cultura + material + calidad**.
- La **malla** se arma con una gramática de partes (hoja, guarda,
  empuñadura, pomo, adornos), con proporciones y motivos que da la
  cultura.
- La **animación** de ataque se calcula por fórmula según el largo y el
  peso del arma (§12.4).

  Sumar un arma nueva es sumar una fila de datos.

## 14. Una vida entera en un oficio

Cualquier oficio tiene que alcanzar para **toda una vida en el mundo**,
sin pelear si no quieres.

| Vida | Qué haces | Qué lo hace interesante |
|---|---|---|
| **Arqueólogo** | Buscar **ruinas** de las eras pasadas (§18), excavar con pala y pincel, restaurar artefactos | Cada ruina cuenta un pedazo de la **prehistoria real** del mundo. Los artefactos van a un **museo** (de una ciudad o el tuyo), se venden o tienen efectos (complementos únicos) |
| **Minero y espeleólogo** | Bajar a **cavernas** profundas, encontrar vetas, gemas y cristales, cartografiarlas | Cuevas procedurales enormes, con criaturas propias, lagos subterráneos y cristales que brillan |
| **Cartógrafo y explorador** | Llenar el mapa del planeta | Los mapas se venden al gremio; descubrir lugares tiene nombre en la Crónica |
| **Herrero y artesano** | Forjar armas, herramientas y ropa | Calidad según materiales y habilidad; encargos de NPCs y de ciudades en guerra (§15) |
| **Mercader** | Comprar barato y vender caro entre ciudades, caravanas, tu tienda | Los precios cambian con los eventos (una guerra sube el hierro) |
| **Granjero y cocinero** | Huertas, criaturas que trabajan, cocina | Plantas de Ecos, platos con efectos, ferias |
| **Pescador y buzo** | Pesca y buceo, el mar profundo | Peces raros por bioma y profundidad, torneos |
| **Domador** | El Códice, la liga | El objetivo largo del paraguas |
| **Gobernante** | Tu pueblo hasta reino (§16) | Estrategia |

En cada oficio avanzas por lo que conoces y quién te conoce (§7.2), no por nivel.
Ningún oficio es mejor que otro.

## 15. Sin final: amenazas y una historia que se genera

### 15.1 Arcos del mundo

Además de los eventos diarios (§8), cada mundo genera, con su semilla,
**arcos grandes** que duran semanas o meses del mundo. Ejemplos de
plantillas (se pueden sumar más como datos):

- **Invasión**: una raza de demonios (u otra raza generada) aparece en
  un continente y **se expande poco a poco**.
- **Guerra entre reinos**: dos ciudades o razas rivales (§8) entran en
  guerra.
- **Corrupción**: una plaga vuelve hostiles a las criaturas de una
  región; se cura con un legendario, una cura que se fabrica o un
  artefacto.
- **Edad de hielo o sequía**: cambia el clima de una zona; se mudan
  pueblos y criaturas.
- **Era de oro**: comercio y festivales; ciudades que crecen.

### 15.2 Cómo avanza

- El mundo se divide en **regiones** (las del mapa de puntos de
  interés). Cada región tiene un estado por arco (en calma, rumores,
  avanzada, frente, asediada o tomada), que cambia **una vez por día
  del mundo**, despacio (una región cada varios días).
- Antes de que llegue a ti, **te enteras**: rumores en la posada,
  refugiados que pasan, precios que suben, carteles del gremio. Nada te
  agarra sin aviso.
- Si una región **cae**, no se borra: queda ocupada o en ruinas, con
  otra música y otros colores, y **se puede recuperar** después.

### 15.3 Qué haces tú (según tu vida)

Llega la amenaza a donde estás. ¿Qué haces?

- **Te mudas**: llevas tus cosas y tus criaturas a otra base. Tus
  cofres quedan sellados: nada se pierde.
- **Peleas**: en el frente, en combate de acción (§12) o con duelos de
  criaturas contra las bestias de la amenaza.
- **Comercias**: vendes armas, comida y medicinas al ejército o al
  pueblo. Cada entrega **sube la defensa** de esa región.
- **Construyes**: murallas, torres y trampas (piezas de construcción)
  que suman defensa.
- **Hablas**: diplomacia con líderes, alianzas entre ciudades, convencer
  a una raza de no entrar en guerra (charlas con pruebas: regalos,
  pedidos, amistad).
- **Investigas**: el arqueólogo encuentra un artefacto que debilita a
  los demonios; el domador vincula al legendario que los ahuyenta.

La **defensa de cada región** es un número que suben todas estas formas.
Así **cualquier vida ayuda**, no solo la del guerrero.

### 15.4 Ritmo de amenazas (al crear el mundo)

- **Tranquilo**: solo eventos chicos, sin arcos de invasión ni guerra.
- **Vivo** (por defecto): un arco grande a la vez, lento.
- **Épico**: varios arcos, más rápidos.

Se puede cambiar después desde las opciones del mundo.

## 16. De fundador a rey: tu pueblo como estrategia

> **En pausa (dueño 2026-12-11).** Ser rey no se hace por ahora.

- Tu pueblo (§7.3) crece de caserío a ciudad. Según el tamaño eres
  **líder**, **alcalde**, **señor** y, con una ciudad y aliados,
  **rey o reina**.
- Al gobernar se abre un **mapa del reino**: vista desde arriba con las
  regiones, tus pueblos, caminos, aliados y amenazas. En él decides
  **con menús**, una vez por día del mundo; no es un RTS de clics
  rápidos:
  - **Roles de los vecinos**: guardias, granjeros, mineros, mercaderes
    y constructores (NPCs y criaturas).
  - **Leyes**: impuestos (bajos, normales o altos), festivales, apertura
    a refugiados y comercio libre o protegido. Cada una sube o baja el
    ánimo, el oro y la defensa.
  - **Diplomacia**: alianzas, comercio y tratados con otras ciudades y
    razas.
  - **Defensa**: murallas, torres y milicia (cuánto protege a cada
    región).
  - **Expansión**: fundar aldeas nuevas en regiones libres.
- Las reglas son de **Ecos del Tiempo** (renombre, ánimo, pedidos de
  vecinos) más una **simulación de economía** sencilla por día. Todo es
  Dart puro con tests.
- Se puede **delegar**: nombras a un NPC de confianza como regente y el
  pueblo se maneja solo mientras vas a explorar.
- Nadie te obliga: si no quieres gobernar, tu pueblo crece despacio y
  tranquilo igual.

## 17. Romance, matrimonio e hijos (procedural)

> **En pausa (dueño 2026-12-11).** Romance, matrimonio e hijos no se hacen por
> ahora.

- **Relación con NPCs**: la amistad (§6.3) puede volverse **cariño**
  si hay **afinidad**, que sale de las personalidades, los gustos y las
  cosas que hicieron juntos. Citas simples: un paseo, una comida, ver el
  atardecer en un lugar bonito, regalar lo que le gusta.
- **Pareja y matrimonio**: con cariño alto, una propuesta. La **boda** es
  un evento en tu pueblo o en el de tu pareja, con invitados NPC y
  música. Tu pareja se muda contigo, te acompaña si quieres, tiene su
  oficio y ayuda en la casa y el pueblo. Cualquier combinación de
  géneros.
- **Hijos**:
  - Nacen con un **genoma** mezcla de los dos (aspecto, personalidad,
    talentos); también se pueden adoptar.
  - **Crecen**: bebé, niño, joven y adulto, en un año del mundo (ajustable).
  - De adultos eligen un oficio (influido por lo que hacían contigo), se
    pueden ir de aventura o quedarse en el pueblo, y pueden ser tus
    **herederos** si eres rey o reina.
- **Los NPCs también**: se enamoran, se casan y tienen hijos entre ellos
  (simulación diaria). Hay **familias y linajes**, y la Crónica los
  anota. La población de cada asentamiento tiene un tope para cuidar el
  rendimiento.
- **Coop**: dos jugadores también pueden casarse entre ellos (opcional).
- Sin dramas forzados: nada de engaños ni divorcios automáticos. Si
  descuidas mucho a tu pareja, solo baja el cariño y te lo dice.

## 18. Hasta dónde llevar lo procedural: la prehistoria del mundo

La pieza más ambiciosa, al estilo *Dwarf Fortress*. **Al crear el
mundo**, antes de que llegues, se simulan en forma muy gruesa **varios
siglos de historia** (unos segundos de cálculo en un isolate):

- Nacen y caen **civilizaciones** de las razas.
- Hay **guerras**, alianzas, **héroes** con nombre, legendarios que
  aparecen y se esconden, y ciudades fundadas y abandonadas.
- Lo que queda en el mapa son **ruinas reales** de esa historia, con sus
  **artefactos**, inscripciones, tumbas de héroes y estatuas. El
  arqueólogo (§14) las encuentra y reconstruye la historia.
- Los **nombres** de lugares, razas, héroes y canciones salen de esa
  simulación (con los generadores por cultura de §4).
- Las **amenazas** del presente (§15) tienen raíces en ese pasado: los
  demonios vuelven de donde los encerró un héroe hace 300 años.
- La **Crónica** tiene dos partes: «Antes de tu llegada» (lo que vas
  descubriendo) y «Tu época» (lo que pasa mientras juegas).

**Alcance honesto**: esta simulación es grande. Se hace por partes:
primero nombres y ruinas con historia corta; después civilizaciones y
guerras; al final, legados que conectan con las amenazas. Todo
determinista por semilla y probado con tests.

### 18.0 Razas que se extinguieron (Borrador, pedido del 2026-12-05)

> **Primera parte hecha** (2026-12-08): razas vivas, raras y extintas por
> semilla, asentamientos al azar (caserío, pueblo, ciudad), ruinas con
> estelas que cuentan la historia y un sobreviviente. Ver
> `aldeas_y_liga.md` §14.

Pedido del dueño: «tiene que haber razas en cada zona. Puede que algún
mundo no genere una raza en alguna zona porque ya se extinguió, pero
tiene que quedar el lore de esa raza», como la ciudad blanca de una
epopeya de fantasía o la montaña de los enanos, de la que solo quedan
los restos.

- **Razas procedurales por zona**: además de las cinco base (§6.1),
  cada región puede generar razas propias (variantes o pueblos nuevos
  con su cuerpo, cultura y arquitectura, por la misma gramática de
  §4). Cada zona tiene al menos una raza viva o los restos de una.
- **Extinción en la prehistoria** (§18): al simular los siglos de
  historia, una raza o un reino puede **desaparecer** (guerra, plaga,
  el despertar de un colosal, el mar que subió). En ese mundo no hay
  NPCs de esa raza, pero quedan:
  - **la ciudad muerta**: muros, torres, puertas selladas, salones bajo
    la montaña. Es grande y está a la vista (una ciudad en terrazas en
    un risco, una fortaleza dentro de una montaña);
  - **lore para explorar**: inscripciones, murales que cuentan su caída,
    tumbas de sus reyes, diarios del último que quedó, mapas viejos que
    llevan a otras ruinas;
  - **su legado vivo**: las criaturas que domaban (salvajes o
    legendarias que siguen custodiando el lugar), sus recetas, oficios y
    canciones, que otras razas recuerdan a medias;
  - **descendientes o sobrevivientes raros** (opcional): un ermitaño,
    una caravana errante, un pueblo mezclado que conserva su sangre.
- **Cada mundo es distinto**: la misma semilla da siempre la misma
  historia. Otra semilla puede dejar viva a la raza que en tu mundo se
  extinguió, y muerta a otra.
- **La Crónica** (§18) suma una entrada por cada raza perdida que vas
  descubriendo («Antes de tu llegada»).
- Garantía del generador: hay como mucho **una o dos** razas extintas
  por mundo y nunca todas las de una zona sin ruinas que lo expliquen.

## 18.1 Bases que se mueven (Borrador, pedido del 2026-12-05)

> **Aprobado en parte (2026-12-06)**: el dueño dijo «sigue con todo lo que
> queda» y pidió «ver los gigantes». Pasa a Aprobado el **colosal
> terrestre del continente de inicio** que camina y se ve pronto
> (detalle en `colosales.md` §7–§8). El pueblo en el lomo pasó a
> Aprobado y está hecho el 2026-12-08 (`colosales.md` §10: tienda, gremio,
> casas y su gente sobre la plaza de la tortuga). La base sobre él pasó
> a Aprobado y está hecha el 2026-12-08 (`colosales.md` §11: los tres
> titanes se ven pronto, se doman con el rito del lomo, llevan una obra
> que viaja y se guían a 3 u/s). La base voladora y el colosal de mar
> siguen en Borrador.

Idea del dueño: una base que camina como un castillo vagabundo, una
base voladora sostenida por criaturas, y pueblos o ciudades que viven
sobre el lomo de una criatura gigante. Todo procedural.

- **Base sobre criatura** (la primera que se puede hacer): una criatura
  gigante domada (tortuga de tierra, ballena de mar o de nubes) lleva
  sobre el lomo una **parcela de construcción** con el mismo sistema de
  bases (§9 de `loop_criaturas.md`). Camina o nada por rutas que eliges
  en el mapa, despacio y sin manejarla a mano.
- **Base voladora**: una isla de roca que construyes y que se mantiene en
  el aire gracias a criaturas «de sustentación» (aves grandes, medusas de
  cielo). Cada una aporta empuje; si la base pesa más de lo que levantan,
  baja despacio hasta posarse (nunca cae ni se rompe: es chill). Comer y
  descansar en la base es su mantenimiento.
- **Vivir sobre las nubes**: una base voladora puede subir hasta el mar de
  nubes (`pulido_visual.md` §2.1) y quedarse ahí. Un jugador puede vivir
  toda su historia arriba, separado del mundo de abajo: cultiva en la
  isla, comercia con aves mercaderas, se cruza con otros pueblos del cielo
  (los Celestes, §6.1) y nunca baja si no quiere. El juego lo permite y
  la historia emergente lo trata como una vida válida.
- **Ciudades sobre gigantes**: la generación del mundo crea pocas
  criaturas colosales (1–3 por planeta), cada una con un pueblo de NPCs
  en el lomo, su gremio y su tienda. Recorren rutas fijas y aparecen en
  la historia emergente (§15: alguien las caza, alguien las protege).
- **Que se vea pronto (RNG dirigido)**: el colosal del continente donde
  empieza el jugador tiene una ruta que, en los primeros **10–20 min**,
  pasa **a la vista** del punto de inicio (a 1–3 km, en el horizonte),
  aunque el jugador no se mueva. Si el jugador viaja, la ruta se recalcula
  hacia donde está, sin forzarlo: basta con que lo vea moverse a lo lejos
  («¿qué es eso?»). Después de esa primera vez, el colosal vuelve a su
  ruta normal. Una silueta enorme y lenta en el horizonte es barata: un
  solo modelo de bajo detalle, sin sombra lejana.
- **Inteligencia de colosal** (también cuando lo llevas tú):
  - Busca su camino sobre un **mapa de costo** del terreno, de baja
    resolución y calculado una vez por semilla: pendiente, agua y zonas
    protegidas. No sube paredes ni montañas más altas que él: las rodea
    (pendiente máxima por tamaño). El colosal de mar solo va por agua
    profunda, entre continentes e islas.
  - **Zonas importantes** (aldeas, santuarios, tu base, nidos de
    legendarios) tienen costo infinito: se desvía y no pasa.
  - A su paso **destruye** lo chico: tumba árboles y arbustos (se cortan
    como al talar y reaparecen si queda la raíz, §10 de
    `loop_criaturas.md`), deforma voxels (huellas, surcos) y espanta a
    la fauna. Por eso guiarlo tiene consecuencias: la ruta que eliges
    puede abrir un claro en el bosque.
  - Reacciona al mundo: se detiene a beber y a comer, se aparta de una
    amenaza grande (§15) y se calma con su gente encima.
- **Generación del planeta**: los colosales necesitan **océanos,
  continentes e islas** con espacio para moverse. Esto se suma a la
  fase 4 (continentes y puntos de interés, `loop_criaturas.md` §8). El
  generador garantiza:
  - al menos un corredor de llanura o valle ancho por continente;
  - una ruta oceánica que una los continentes.
- **Técnica**: la base es una **rejilla local** pegada a un nodo que se
  mueve. La física del jugador sobre ella usa coordenadas locales (como
  ir parado en el ave), así nada tiembla a velocidad. Lo de encima se
  dibuja como un solo objeto instanciado (pocos draws). En coop solo se
  sincroniza la pose de la criatura y los cambios de la rejilla.
- **Fase**: después de las bases fijas (fase 9) y del Códice. La base
  sobre criatura va primero; la voladora y las ciudades sobre gigantes,
  después.

## 19. Dónde encaja en las fases

Las fases 0–7 del paraguas no cambian. Las de después se reordenan y se
suman:

| Fase | Contenido |
|---|---|
| 8 | Caza, pesca, buceo y cocina, **más el mar profundo** (§3.1) |
| 9 | Bases y construcción, **más criaturas que trabajan** (§5) |
| 10 | Resto del Códice, huevos y crías, **escaladoras y excavadoras** (§3.2) |
| 11 | **Combate de acción** (§12), **equipo de tres casillas** y **armas por clase y región** (§13, §13.1) |
| 12 | **Regiones culturales** (§6.0), **razas, asentamientos y NPCs procedurales** (§6), con las reglas de Ecos portadas |
| 13 | **Gremios, oficios y vidas** (§7, §14): arqueología, minería, cartografía, comercio, tienda, propiedad, tu pueblo |
| 14 | **Prehistoria del mundo** (§18), por partes |
| 15 | **Historia viva y amenazas** (§8, §15), con defensa por regiones |
| 16 | **Gobernar** (§16) y **romance, matrimonio e hijos** (§17) |
| 17 | Aldeas con liga y legendarios, carreras nuevas y arenas |
| 18 | Música sintetizada |

El inicio con tres pichones (§2) entra en la **fase 1**. Cada fase abre
su spec detallado como Borrador antes de programarse.

## 20. Preguntas al dueño (con mi recomendación)

1. **Dos tipos de pelea** (§12.1): duelos por fases para las criaturas
   (domar, Códice, liga) y combate de acción para ti contra enemigos
   hostiles. Recomiendo sí: cada uno tiene su lugar y no se pisan. ¿O
   quieres que **todo** sea de acción (también los duelos de
   criaturas)?
2. **Postura en vez de estamina** para el jugador, como Sekiro (§12.3).
   Recomiendo sí.
3. **Tres casillas de equipo**: mano, ropa y complemento (§13).
   Recomiendo sí.
4. **Ritmo de amenazas** al crear el mundo: Tranquilo, Vivo o Épico
   (§15.4). Recomiendo sí, con Vivo por defecto.
5. **Tres pichones a elegir** al inicio (§2). Recomiendo sí.
6. **Las cinco razas** y sus nombres (§6.1): ¿cambiarías alguna? Con la
   invasión, la raza de demonios sería una sexta raza, generada.
7. **Alquiler mensual** con gracia y sin perder nada (§7.3). Recomiendo
   sí.
8. **Facciones malas** (§8): ahora se enfrentan en combate de acción y
   también con duelos de criaturas.
9. **Tope de 10 criaturas trabajando por base** (§5.3). Recomiendo sí.
10. **Orden de fases** (§19): ¿bien así?
11. **Regiones culturales** (§6.0): 13 regiones inspiradas en culturas
    reales, con nombres inventados que genera la semilla. ¿Falta alguna
    cultura que quieras (por ejemplo, eslava, árabe, Mongolia o
    Norteamérica), o sobra alguna?
12. **Diez clases de arma** con versiones por región, donde la región
    solo da un rasgo chico (§13.1). Recomiendo sí.
