# Spec: Fauna por planeta, ganado y equipo para cualquier criatura

**Estado:** Aprobado en lo grande por el dueño (2026-12-14). Las cifras finas
que se marcan como «(mía)» son mías y el dueño puede ajustarlas.

## 1. Lo que pidió el dueño (2026-12-14)

1. **Nada asume que tienes ave.** Puede que nunca tengas una y vueles con
   otra criatura. El equipo se fabrica para **cualquier** criatura; puede
   haber piezas de una especie concreta, pero la base es agnóstica.
2. **Cada planeta tiene sus especies.** El cuerpo, el aspecto y el **nombre**
   salen de la semilla y del planeta, como en No Man's Sky. Nada de
   «caballo» en algo que se ve como otra cosa.
3. **Los titanes también salen del planeta.** No todos son tortugas.
4. **Las criaturas que no son aves tienen que verse y moverse al nivel de
   las aves.** Hoy se ven poco naturales.
5. **Peces y ganado no se doman ni se montan.**
   - Los peces se pescan.
   - Las criaturas acuáticas del Códice sí se doman.
   - El ganado se caza o se captura, y se cría.
6. **Ganado con producción, vivo o muerto.** Puede tener un nombre propio
   del planeta, pero cumple su rol (§3).
7. **Bugs del dueño:**
   - los venados se ven muy chicos;
   - los animales chicos atraviesan el suelo y desaparecen.
8. **Cultivos para cocinar** (trigo, zanahoria, etc.).

## 2. Cómo está hoy (origin/main bec767b)

**Especies y nombres.** Las 151 especies y sus nombres son **fijos**
(`CreatureFamily.cs:1-2`, `CodexPhase10.cs`).
- La silueta sale de 17 arquetipos fijos.
- La semilla solo cambia ±8 % el tamaño y el color.
- La semilla de cada individuo sí depende del planeta (`SpawnTable.cs:143`).

**Tres canales de cuerpo distintos:**

| Para qué | Cómo se arma | Dónde |
|---|---|---|
| Aves | Partes rígidas y alas con resortes | `bird_genome`, `bird_mesh`, `bird_model` |
| Criaturas | Columna, IK de patas y verlet | `creature_body`, `creature_mesh` |
| Fauna | Rig de partes | `wildlife/data/part_mesh`, `animal_rig` |

**Titanes.** Son 9 especies fijas, todas con esqueleto de tortuga de 4 patas
y caparazón. Se reparten en rotación `kinds[i % n]` (`ColossusPlan.cs`).

**Peces.** Los 9 de pesca no se doman. Pero unas 10 especies del Códice
tienen forma `_fish` o manta y sí se doman. «Carpa dorada» está repetida:
es pez y es especie.

**Ganado.** Gallina, oveja, cabra y cerdo:
- Se capturan con cebo, dardo o jaula, y se crían en corrales de 8
  animales (4 corrales por base).
- Vivos dan huevo, lana, leche (la cabra) y trufa.

Lo que falta:
- El **uro** (la vaca) solo se caza.
- No hay lazo.
- No se puede faenar en el corral.
- La gallina viva no da plumas.

**Suelo de la fauna.** Hoy funciona así (`AnimalAgent.cs:347-378`):
- Consulta la altura cada 0,2–0,4 s y entre medio se mueve recto. Con la
  huida (4–6 u/s) se entierra.
- `voxelGround` depende de la posición del **viajero**
  (`DigController.cs:2968`), así que cerca de las cuevas el animal toma
  la altura equivocada.

**Cultivos.** Hay 12 plantas y **ninguna** receta de cocina las usa.

**Equipo.** Hay dos sistemas:
- `MountGear`, solo para el ave: G «Equipo del ave», las alforjas y 3
  amuletos;
- `CreatureGear`, aparte.

Las plumas (`FlightProgress`) solo suben el vuelo del ave.

## 3. Ganado: roles y producción (mía, salvo lo que pidió el dueño)

| Rol | Hoy | Vivo da | Faenado da | Come |
|---|---|---|---|---|
| Vaca | Uro (0,75) | **Leche** | Carne 4, cuero 3, hueso | Trigo, hierba |
| Oveja | Oveja | **Lana** | Carne, cuero | Trigo, hierba |
| Gallina | Gallina | **Huevos y plumas** | Carne, plumas | Semillas |
| Cerdo | Cerdo | Trufa (si busca; opcional) | Carne, cuero | Papas, zanahorias |
| Cabra | Cabra | Leche | Carne, cuero | Hojas |
| Venado | Ciervo | — (se cría por carne y cuero) | Carne, cuero, hueso, cuerna | Hojas, bayas |

**Cómo se llevan al corral**, por cualquiera de estas vías:
- **Cebo**: con su comida en la mano te siguen (ya existe para 4 especies;
  se extiende al uro y al ciervo).
- **Lazo** (nuevo): cuerda + fibra. Atas a un animal y lo llevas
  caminando; también lo puede llevar tu montura.
- Dardo de sueño y jaula, como hoy.

**Cría.** Dos adultos con su comida en el mismo corral dan una cría. Las
reglas `BreedRules` se mantienen.

**Faenar.** En el corral, «mantén F: faenar» suelta su botín. Es una
acción tranquila: no hay sangre, el animal se desvanece como al cazarlo.

### 3.1 F1: lo que quedó hecho (2026-12-14)

**Especies de granja:**
- `FarmAnimals.all` suma el **uro** (`uro`) y el **ciervo** (`ciervo`),
  al final de la lista para no romper los guardados.
- También salen en el campo como manada capturable, por el
  `FarmSpawner`, que reparte su cuota entre más especies. Los de caza
  (`WildController`) siguen aparte.

**Producción viva:**
- El uro da leche cada 420 s.
- El ciervo no da nada vivo: su producto es «vacío».
- La gallina suma **plumas** cada 450 s como segundo producto
  (`FarmSpecies.extra`); se recogen junto con los huevos
  (`ProductRules.lootOf`).

**Comida.** «Hierba» es la fibra del pasto:
- Uro: trigo y fibra.
- Oveja: trigo, helecho dulce y fibra.
- Cerdo: papa, nabo (la zanahoria del mundo), calabaza y baya.
- Ciervo: hoja y baya.

**Lazo** (`lazo_ganado`; el id `lazo` ya era el «Lazo de vínculo» del
combate):
- Se hace **a mano** con 1 cuerda y 2 de fibra.
- Con el lazo en la mano, **E** junto a un animal (≤ 1,4 u) lo ata o lo
  suelta.
- Atado, te sigue sin comida y sin límite de tiempo, también si vas
  montado, hasta su velocidad de huida.
- Se suelta solo si queda a más de 14 u.
- Al entrar a un corral, entra como con cebo (`encerrar`, `f` = lazo),
  sin gastar nada y aunque no coma lo que llevas.

**Faenar:**
- Junto a un adulto del corral (≤ 1,2 u), **mantener F 1,2 s** pide
  `faenar`.
- La autoridad emite `faenado` con el botín de caza de la especie.
- El animal sale del corral y se desvanece; el botín cae donde estaba y
  solo lo recibe quien faenó.
- La cría no se faena.
- Si no hay animal cerca, F hace lo de siempre.
- La etiqueta de E lo anuncia: «E  Cargar X  ·  Mantén F  Faenar».

**Nombres por planeta.** Cada planeta llama a sus animales con un nombre
propio, pero siempre con la pista del rol: «Ombra (vaca)». El rol manda
sobre el icono, la comida y la producción.

## 4. Cultivos que cocinan (mía)

Los 12 cultivos de `Plants.cs` se ordenan así:

**Básicos** (de huerta, comunes):

| Cultivo | Base |
|---|---|
| Trigo dorado | Trigo |
| Nabo claro | La zanahoria del mundo |
| Papa piedra | Papa |
| Calabaza sendero | Calabaza |
| Cebolla cobre | Cebolla |

**Frutas:** frutilla rocío y arándano sombra.

**Raras:** las flores y setas de reloj, que van a pociones y amuletos.

**Recetas nuevas, por estación:**

| Estación | Recetas |
|---|---|
| Fogata | Pan (trigo + agua), papa asada, calabaza asada |
| Olla | Guiso de verduras (papa + nabo + cebolla), estofado (carne + papa + nabo), sopa de calabaza, pastel de frutilla (trigo + huevo + leche + frutilla) |
| Molino o mesa | Harina (trigo) |

**Hambre.** Con el hambre suave (`progresion_y_automatizacion.md` §3),
los platos con cultivos llenan más que la carne sola. La comida de
granja da los mejores efectos.

### 4.1 F1: lo que quedó hecho (2026-12-14)

**Harina:** 2 de trigo en la mesa (`workbench`).

**Al palo**, se gira como la carne; crudo, cada uno tiene su color:
- **Pan de palo**: harina. El agua se omite: no hay un «agua» que se
  pueda echar sin balde, y el pan de palo es masa al fuego.
- **Papa asada**: papa.
- **Calabaza asada**: calabaza.

**En la olla:**

| Plato | Ingredientes |
|---|---|
| Guiso de verduras | papa + nabo + cebolla |
| Estofado | carne + papa + nabo |
| Sopa de calabaza | 2 calabazas |
| Pastel de frutilla | harina + huevo + leche + 2 frutillas |

- A la olla se puede echar todo lo que pida alguna receta de olla.
- El aviso de «lo que falta» busca la receta más cercana; con una carne
  sola, ahora es el estofado.

**Saciedad.** Un plato con algún cultivo (o harina) llena **×1,5**
(`Dishes.fill`), además del factor de cómo salió.


## 5. Equipo para cualquier criatura

- Un solo sistema `Gear` por criatura, sea montura o compañera, con 4
  ranuras:
  - silla;
  - alforjas;
  - 2 amuletos.
  `MountGear` y `CreatureGear` se funden en él.
- Hay piezas **genéricas**, por **tipo de cuerpo** y por **especie**:
  - genéricas: silla de cuero y alforjas;
  - por tipo de cuerpo: arnés de vuelo para cualquier voladora, aletas
    para las acuáticas;
  - por especie: equipos raros del Códice.
- Se pone y se saca en **Equipo → «Tus criaturas»** (`ui.md` §13.7.1), a
  cualquier distancia. La tecla G y su aviso se quitaron (dueño,
  2026-12-30: «quítalo; tendría que ser un menú aparte, equipamiento tuyo
  y equipamiento de las criaturas que tienes»).
- **Plumas → «brisa».** Las plumas doradas suben el **vuelo de cualquier
  montura voladora**, no solo del ave: nivel 1–5, impulso y velocidad.
  - Si no tienes voladora, se guardan.
  - Los premios del Códice dicen «para tus voladoras».

### 5.1 Cómo quedó (F2, hecho)

- **Código.** `creatures/domain/Gear.cs`:
  - `Gear` (silla, alforjas, `amulets[2]`, el inventario de las alforjas);
  - `GearPiece` con `GearFit` (`any`, `flyer`, `swimmer`, `species`);
  - `GearBody.of(especie)` y `GearBody.bird`;
  - `GearEffects`, que se multiplican pieza a pieza.
- **Dónde vive.** El ave lo guarda en `jugador_construccion.json`
  (`equipo`); cada compañera, en su `gear`.
- **Reglas.**
  - El amuleto va al primer hueco libre; con los dos llenos, cambia el
    primero.
  - Dos amuletos iguales no se ponen (no suman).
  - La silla solo va en las que se montan.
  - Las alforjas con cosas no se sacan.
- **Partidas viejas.** `Gear.loadJson` lee los dos formatos de antes:
  - el del ave (`puesto.amulet`) pasa al amuleto 1;
  - el de compañera (`saddle`, `armor`, `charm`) pasa a la silla, el
    amuleto 1 y el amuleto 2.
- **Catálogo (mía).**

| Pieza | Ranura | Para | Efecto | Dónde |
|---|---|---|---|---|
| Silla de montura | silla | las que se montan | impulso −15 % estamina | mesa |
| Silla de cuero | silla | las que se montan | estamina +15 % | mesa |
| Silla de viaje | silla | las que se montan | rapidez montada +8 % | telar |
| Silla de juncos | silla | las que se montan | recarga +25 % | telar |
| Arnés de vuelo | silla | voladoras (vuelan o planean) | impulso −10 %, cae 15 % menos planeando | mesa |
| Alforjas | alforjas | cualquiera | 10 casillas (+4 con la de carga) | telar |
| Amuleto de brío / aliento | amuleto | cualquiera | recarga +25 % / estamina +20 % | mesa |
| Amuleto de planeo | amuleto | voladoras | cae 20 % menos planeando | mesa |
| Aletas | amuleto | acuáticas y anfibias | nada +15 % | mesa |
| Testera de corteza / Peto de escamas | amuleto | cualquiera | daño −10 % / daño −20 % y rapidez −5 % | mesa |
| Cascabel / Cinta roja / Semilla viva | amuleto | cualquiera | habilidad +20 % / técnicas +10 % / aguante ×2 | mesa o telar |
| Yugo de bronce | silla | solo Toro de bronce (72) | daño −15 %, estamina +10 % | al estudiarla |
| Bridas de nube | silla | solo Caballo alado (68) | impulso −20 %, cae 30 % menos | al estudiarla |
| Velo de marea | amuleto | solo Manta del velo (25) | nada +25 % | al estudiarla |

- **Piezas de compañera.** Las de `criaturas.md` §17.7 ya existían en
  código, pero no como objetos. Ahora son objetos y tienen receta.
- **Las raras.** Se dan una vez, al estudiar la especie en el Códice
  (★).
- **Alforjas.** Se abren desde esa pantalla, como un cofre, y dicen de
  quién son.
- **Brisa.** `FlightProgress` sigue con los mismos umbrales (10, 30, 60,
  100 plumas). Cada nivel:
  - sube el impulso y su tope en el ave;
  - sube la rapidez planeando en cualquier montura con alas
    (`topSpeedScale` en `glideSpeed`).
  - Los avisos dicen «¡Brisa N!» y «para tus voladoras».
  - Sin voladora: «Se guarda para cuando tengas una voladora».
- **Equipo que antes no hacía nada.** El amuleto de planeo y las
  aletas ahora actúan en la física:
  - `FlightPhysics.glideScale`, sobre lo que cae planeando en vuelo y
    en las que planean;
  - `swimScale`, sobre el nado de la montada.
- **HUD.** El rótulo de la equipada es igual para todas (`criaturas.md`
  §7.1).
- **Pendiente (fuera de F2).** Hoy ninguna voladora del Códice se monta
  (`MountKind.air` no tiene física de montura), así que «cualquier
  voladora» es el ave y las de tierra con alas que planean. Cuando se
  monten las aéreas, la brisa ya les llega por `creatureFlies`.

## 6. Especies por planeta (el cambio grande)

**Generador de especie.** Una especie del planeta sale de:
- la semilla;
- su nicho, que es el bioma, el reino (tierra, agua o aire) y su rol
  (montura, compañera o fauna);
- la cultura de la región, que da los nombres y los adornos.

**El cuerpo** sale de un **espacio continuo de planes**, no de 17 moldes
fijos. Esos planes son:
- cuadrúpedo;
- bípedo;
- hexápodo;
- serpentiforme;
- volador con alas;
- planeador con membranas;
- nadador de aletas.

Los parámetros (largo, cuello, patas, cola, cabeza, apéndices,
cobertura) dependen del bioma:
- en el frío, pelaje y cuerpo grueso;
- en el desierto, patas largas y orejas grandes;
- en el agua, aletas.

Así un planeta frío tiene otra fauna que uno selvático.

**Las aves se suman al mismo generador.** Su calidad (alas con resorte,
partes que se mueven) es la vara: todas las criaturas reciben el mismo
cuidado de animación.
- **Andar procedural** con fases por plan de cuerpo: trote, galope,
  serpenteo, salto.
- **Movimiento secundario**: cola, orejas y respiración.
- **Peso**: el cuerpo baja al apoyar.
- La física va a paso fijo y la animación es procedural (ver memoria).

**Nombres.**
- Cada región tiene una **fonotáctica**: el set de sílabas de su
  cultura.
- El nombre de la especie sale de la semilla («Velkari», «Tomboa»).
- Debajo va un descriptor por bioma, rasgo y rol: «de pradera, pelaje
  denso · se monta» (o «· te acompaña», «· fauna»; 2026-12-15). Dice «se
  monta» toda la que se monta, sea cual sea su rol (`criaturas.md` §19.4).
- Nunca se usa el nombre de un animal real para una especie inventada.

**El Códice por planeta.**
- Las **151 ranuras** son de cada planeta: el número 042 en otra semilla
  es otra criatura.
- Las tareas y los hitos del Códice v2 se generan igual, con los datos
  de la especie.
- Los legendarios: 8 por planeta, generados con reglas más estrictas
  (tamaño, aura, condición).

**Peces.** Ninguna especie del Códice es un «pez» de pesca. Las
acuáticas domables son de planes nadadores grandes: manta, serpiente de
mar, nadador de aletas con patas. Se quita el duplicado «Carpa dorada».

**Partidas guardadas.**
- Una partida vieja sigue con su Códice fijo, en «modo clásico».
- Los planetas nuevos usan el generador.
- Las compañeras ya vinculadas conservan su especie.

### 6.1 F3a: cuerpos y animación (en curso, 2026-12-14)

**Un solo generador:** el de las criaturas (`CreatureBody` +
`CreatureMesh` + `CreatureModel`, con skinning), extendido. La fauna y el
ganado pasan a usarlo con un perfil de parámetros propio.

**(a) Pata de pezuña y silueta:**
- `SpeciesDef.foot`: `paw` (como antes) o `hoof`. Van con pezuña los
  arquetipos cérvido, bovino, equino y camélido.
- La pata de pezuña tiene tres huesos: muslo 0,40, pierna 0,34 y caña
  0,26 del largo.
  - La caña va casi vertical apoyada (0,12 rad hacia atrás) y se pliega
    hasta 1,2 rad a mitad del paso: la pezuña se da vuelta.
  - La IK de dos huesos resuelve la cadera → corvejón.
  - La rodilla trasera dobla hacia adelante y el corvejón queda atrás.
  - La articulación nueva es `JointKind.cannon`, después de la pierna.
- Malla de la pata: muslo ancho que nace del anca o la paleta, pierna que
  se afina al corvejón, caña fina, menudillo y pezuña partida (dos
  troncos de 6 caras, oscuros).
- Silueta del torso (solo pezuña):
  - el cuello sale alto del pecho;
  - pecho hondo y angosto, con quilla;
  - cruz marcada;
  - vientre recogido al flanco;
  - grupa.

**(a2) Silueta que se lee en negro plano** (prueba: `--silueta` pinta las
criaturas en negro; la foto de lado va a la altura del lomo):
- Proporciones de pezuña (`BodyFit`): la pata mide al menos 4 radios del
  torso. La corrección va 30 % a alargar la pata y 70 % a afinar el
  torso: nada de barriles.
- La columna de los de pezuña es 1,35 veces más larga: lleva cuello y
  cabeza, y el torso queda tan largo como alta la cruz.
- La grupa queda llena, a 0,85 del radio del pecho: la cola nace de ella.
- El cuello sube en arco desde la cruz:
  - `neckLift` = tramo del cuello × sen(0,35 + 0,9 × cuello);
  - es solo de lo dibujado (silla, saltos y giros no cambian);
  - al pastar baja a 0 y la cabeza llega al suelo;
  - echada o sentada, a la mitad.
- Cuello fino (0,6 del ancho), pecho hondo y angosto.
- Pelo corto: sin lascas en los de pezuña. Mechones solo donde un animal
  real los tiene.
- Cabeza de herbívoro: cráneo chico y hocico largo y cuadrado que baja,
  un tono más oscuro.
- Color por zonas, en tonos planos:
  - lomo, 0,86 del color base;
  - flancos, del color base;
  - vientre y garganta, claros;
  - patas que oscurecen hacia la pezuña.

**(a3) Postura y masa:**
- De pie, el lomo va a 0,97 del largo de pata y sin bajar hacia la grupa:
  patas casi rectas, en columna bajo el cuerpo, y lomo horizontal.
- La cabeza es una cuña:
  - el hocico nace del ancho del cráneo y se afina;
  - la frente sigue en línea;
  - va un poco gacha (`hoofNod` 0,25), así la unión con el cuello queda
    en ángulo.
- Torso con curva: dos anillos intermedios por eslabón, con la silueta
  evaluada en su lugar. El vientre sube a la ingle y el pecho baja entre
  las manos.
- Pesadez (`BodyFit.heaviness`, de 0 a 1, sale del cuello corto). Es
  continua, para que sirva también a las especies por semilla:
  - pata ≥ (4 − 2,2 × pesadez) radios del torso, y la pata se alarga
    poco;
  - giba en la cruz, papada y pecho ancho;
  - patas hasta 1,6 veces más gruesas;
  - los cuernos curvos salen de lado y se curvan hacia arriba y adelante
    (toro).
- La crin de pezuña es una cresta continua de la nuca a la cruz. La cola
  es lisa: solo lleva la borla si la tiene.
- La borla de pezuña es un mechón macizo y facetado que cae. La giba y la
  papada del pesado son volumen del anillo: el cuello del pesado no se
  afina, así que no quedan láminas. Los anillos de pezuña tienen 16
  lados.

**(b) La fauna sobre este cuerpo:**
- `FaunaSpecies` (`wildlife/domain`) da un `SpeciesDef` fuera del Códice
  (número ≥ 900) para cada animal de pezuña:
  - ciervo, uro, oveja, cabra, cerdo y jabalí;
  - lleva plan, perfil del lomo, largo, cuello, patas, cola, cabeza,
    cuernos y paleta;
  - el tamaño sale de la altura a la cruz real junto al viajero (0,486 u
    = 1,75 m): ciervo 0,33, uro 0,44, oveja 0,21, cabra 0,20, cerdo 0,22
    y jabalí 0,25 u.
- El cangrejo sigue con el dibujo simple (el conejo y el zorro, hasta
  §8.3). Las aves de corral
  van en el paso (d).
- El cerebro no cambia: `AnimalAgent` en la caza y la fauna de granja, y
  el caminante en los corrales.
- `FaunaInput` es lo que el cuerpo lee cada cuadro: posición, rumbo,
  rapidez, gesto, fundido y muerte.
- `FaunaBridge.drive` pasa eso al `CreatureBody`:
  - velocidad = rumbo × rapidez, más 3/s × lo que se atrasa;
  - si se atrasa más de 1,5 u, se corre de golpe;
  - gestos: comer (quieto con la cabeza gacha), echado (duerme o murió) y
    de pie.
- `FaunaBodies` (presentación):
  - da cuerpo a los 20 más cercanos dentro de 30 u (los suelta a 34 u);
  - una malla por especie, armada en un isolate (F3b la varía por
    semilla);
  - paso fijo de 60 Hz a menos de 12 u, 30 Hz a menos de 22 u y 15 Hz
    más lejos;
  - sombra solo a menos de 12 u, a lo más 6;
  - el dibujo simple y el cuerpo se cruzan con un fundido de 0,5 s.
- Hay una instancia para la fauna salvaje y otra para el ganado (la
  fauna de granja y los corrales).

**(b2) Arquetipos del ganado** (revisión de las fotos de b):
- **Muslo:** a lo más la mitad del radio del torso; si no, de lado es una
  plancha que tapa el vientre.
- **Lana** (`CoatStyle.wool`, la oveja): un volumen redondo (+35 %) que
  cubre el torso y el cuello, de un solo tono; la cara y las patas son
  finas y oscuras.
- **Barril** (cerdo y jabalí, pesadez > 0,7): la pata mide más o menos
  el radio del torso (`BodyFit`: k baja 0,8 más), el torso es corto y no
  hay cuello.
  - Cerdo: el hocico termina en un disco chato rosado
    (`SnoutTip.disc`) y las orejas caen hacia adelante
    (`EarStyle.flop`).
  - Jabalí: giba en la cruz (`hump`), la línea del lomo oscura y
    colmillos (`tusks`).
  - La giba y la papada se declaran por especie (`hump`); si no, salen
    de la pesadez.
- **Medición del rebaño** (`--rebano <carpeta>`; con `--sin-cuerpos`, la
  comparación): 20 animales sueltos a 3–9 u del viajero, 25 s.
  - 2026-12-14, release, Alta: p95 de 17,24 y 17,74 ms sin cuerpos, y de
    17,47 y 17,73 ms con los 20 cuerpos.
  - El p95 no sube: los cuadros quedan en el vsync (16,7 ms).
  - Instanciar los lejanos no hace falta por ahora.

**(d) Aves de corral** (gallina y faisán) sobre el mismo cuerpo:
- `FootStyle.talon`: bípeda con la pata de tres huesos de los de pezuña.
  - El muslo y la pierna llevan plumas.
  - La caña es amarilla y escamosa y termina en cuatro dedos: tres
    adelante, abiertos, y uno atrás.
- **Cuerpo:** las caderas van en el centro de masa. Lo de adelante sube
  con el cuello (`neckLift`, como en los de pezuña): el cuerpo se
  inclina y la cabeza queda sobre el pecho.
- **Cabeza:** pico en lugar de hocico.
  - La gallina tiene cresta de tres lóbulos y barbilla roja
    (`SpeciesDef.comb`).
  - El faisán tiene la cabeza y el cuello oscuros.
- **Plumas** (`_Cover.feathers`): el cuerpo es liso, con las alas
  plegadas como un óvalo chato a cada lado.
  - Cola de abanico (`TailTip.fan`): siete plumas planas que salen del
    final del lomo.
  - Si la cola es corta (gallina), se para; si es larga (faisán), sigue
    el lomo.
- **Altura del lomo:** gallina 0,085 u, faisán 0,075 u.
- **Pruebas:**
  - dos patas con caña;
  - el lomo a ±20 % de su altura;
  - los pies apoyados no patinan;
  - al caminar nunca están los dos pies en el aire.

**Antes de mezclar F3a** (revisión del orquestador):
- **Caja de golpe** (`FaunaHitbox`): sale del cuerpo tal como se dibuja,
  no del dibujo simple.
  - Una esfera por eslabón del lomo y otra entre cada par: cuello
    levantado y cabeza incluidos, con su radio.
  - Dos esferas por hueso de cada pata, con un mínimo del 12 % del largo
    de pata (también se le pega a la caña).
  - Todo con un 15 % de margen.
  - Valen para la flecha (caza y granja) y para el hacha. Sin cuerpo a la
    vista, vale la del dibujo simple (`AnimalHitbox`).
  - Prueba: cubren cabeza, cruz, grupa y pezuñas, y no el aire sobre el
    lomo.
- **Jaula:** lo atrapado que cabe (largo ≤ 0,2: la gallina) va echado
  con su cuerpo. Lo grande sigue achicado con el dibujo simple.
- **Muerte** (`BodyGesture.die`): se echa como al dormir, y el dibujo
  entero, patas incluidas, gira 1,4 rad en 0,8 s sobre una línea en el
  suelo al costado.
  - Queda de lado, junto al suelo y sin nada bajo tierra.
  - No se levanta. La física queda echada.
- **Oveja esquilada:** el mismo esqueleto y la malla sin lana
  (`FaunaSpecies.shornOf`, `FaunaInput.shorn`).
  - Al esquilarla o al crecerle la lana cambia solo la malla, sin
    fundido.
- **(e) Fotos en movimiento** (`--trote`, junto con `--foto-fauna` o
  `--foto-cuerpos`):
  - al trote, a 1,3 largos de pata por segundo;
  - cámara de lado que lo sigue;
  - 4 cuadros separados 0,35 s;
  - ciervo, uro, oveja, cerdo y gallina, y las criaturas que se pidan.

### 6.2 F3b: especies, nombres y Códice por planeta (hecho, 2026-12-14)

**Generador** (`PlanetSpecies.make(semilla, ranura, nicho)`, Dart puro):
- El nicho es bioma × reino (tierra, agua, aire) × rol (montura,
  compañera, fauna). El rol da el tamaño y la forma; **quién se monta lo decide
  el cuerpo** que sale (`criaturas.md` §19.4).
- El **gusto del planeta** (`PlanetFaunaStyle`, solo de la semilla) es lo
  que comparten todas sus especies:
  - 2–3 tonos base armónicos (análogos, a veces uno opuesto suave);
  - saturación de acuarela (de 0,12 a 0,68: Ghibli/BotW, nunca neón);
  - las tendencias de cuernos, cuello, patas, masa, cola, dibujos,
    orejas, crin, bigotes y bípedas.
  - El bioma solo tira un 30 % del tono y da la luz.
- Reglas del bioma:
  - frío: más masa, lana y orejas chicas;
  - desierto: patas largas y orejas de 1,6 a 2,2;
  - pradera, cumbres y roca: más pezuña y cuernos;
  - agua: planes nadadores (manta, serpiente de mar, cuadrúpedo de
    aletas), siempre de tamaño ≥ 0,9.
- **Aladas**: cuadrúpedas con alas de envergadura 1,55 × tamaño.
  - Plegadas: hacia atrás, apoyadas en el flanco, el borde de atrás
    caído 0,4 hacia el cuerpo, así se leen de lado.
  - Abiertas al planear.
  - Las primarias son anchas y solapadas: el ala se lee llena, no como
    varillas.
- **Pelo corto en todas**: sin lascas en púas (el jaguar de jade también).
  La crin de los cuadrúpedos es la cresta continua; la lana también va
  sin pezuña.

**Nombres** (`Phonotactics`):
- Cada región (frío y cumbres, seco y roca, bosque y pantano, pradera,
  mar) tiene sus sílabas, sacadas de la semilla.
- Filtro de pronunciación (`Phonotactics.pronounceable`):
  - 2 o 3 sílabas;
  - nunca 3 consonantes ni 3 vocales seguidas, ni una vocal doble;
  - a lo más un par de consonantes juntas;
  - nada de diptongo seguido de dos consonantes («Theithdei» no pasa).
- Nunca el de un animal real (`RealAnimals`, listas en español e inglés).
- Debajo, el descriptor por bioma, rasgo y rol: «de tundra, pelaje
  denso · se monta». Para el jugador no hay «montura» ni «compañera»:
  todas son **tus criaturas** (2026-12-15, dueño, `loop_criaturas.md`
  §5.1).

**El Códice del planeta** (`PlanetCodex`):
- 143 especies (#001–#143), ordenadas por bioma:
  - pradera 20, bosque 20, meseta seca 18, tundra 18, pantano 16,
    roquedal 16, cumbres 17 (la mitad vuela), bahía y mar 18;
  - en cada bioma, ~20 % monturas, ~30 % compañeras y el resto fauna.
- 8 legendarios (#144–#151), con reglas más estrictas:
  - tamaño de 2,6 a 3,2;
  - un aura suave (oro, jade, cielo o rosa);
  - la condición de su ranura es la del modo clásico (luna llena,
    melodía…), así las aldeas y los sabios no cambian.
- `codexSpecies`, `legends` y `speciesByNumber` leen el Códice activo:
  la aparición, el Códice v2 (tareas e hitos, que salen de los datos de
  la especie), los huevos, las arenas y el Diario lo usan sin cambios.
- Los cachés (candidatos de aparición, tareas, huevos) se rehacen cuando
  cambia el Códice (`PlanetCodex.generation`).
- En un planeta generado la familia no pesa por continente: el bioma ya
  decide dónde vive, y la cultura solo pone los nombres.
- **Peces fuera**: ninguna especie generada es un pez, así que tampoco
  aparece la «Carpa dorada». El modo clásico queda como estaba.

**Modo clásico**:
- `criaturas.json` guarda `"modo"` por semilla.
- Una partida que ya existía sin modo sigue con el Códice fijo, con sus
  compañeras y números. Una semilla sin partida genera el suyo.
- `--codice clasico|planeta` lo fuerza. En la caja de prueba
  (`WORLDLOOM_PRUEBA`) va el clásico por defecto, así las fotos de
  especies por número siguen igual.
- Coop: el anfitrión manda `"codice"` en la bienvenida y el invitado
  carga ese modo. Un anfitrión de antes no lo manda, y entonces vale el
  clásico.

**Ganado** (`FarmSpecies.name`): en un planeta generado lleva el nombre
de la semilla y el rol entre paréntesis («Tavua (vaca)»). El id, el
ícono, la comida y lo que da no cambian. El animal cargado en el
inventario también: «Tavua (gallina) dormida» (`Items.of`; el cerdo y el
venado, «dormido»). En modo clásico, los nombres de siempre.

**Libro del Códice** (`PlanetCodex.sections`): nunca muestra una sección
vacía.
- En modo clásico, por familia y cultura, como siempre.
- En un planeta generado, primero por rol y después por bioma
  (2026-12-15, dueño): «Se monta · Pradera», «Se monta · Bahía y mar»…
  «No se monta · Pradera»… «Fauna · Bahía y mar». En «Se monta» van todas
  las que se montan, también las que lo son por su cuerpo.

**Relleno del agua**: las acuáticas y las de patas que nadan suben el
emisivo del cuerpo (0,03 → ~0,10, frío) con fundido de ~0,5 s.
- El agua devuelve luz desde abajo, así el lado en sombra de una manta ya
  no queda negro.
- Es un uniforme del material: no muestrea el suelo ni agrega pases.

**Arreglo**: la comida de la montura (§6.5 de cocina) ahora también
acelera a las monturas de tierra y agua (`runScale` del caminante);
antes solo llegaba al ave.

**Fotos**: `--foto-cuerpos <dir> --foto-planetas s1,s2`.
- Por cada planeta, una fila de lado con su muestra (sin las acuáticas).
- Cada especie de cerca, más las alas abiertas de las aladas.
- Las acuáticas van en el agua, con la cámara sobre la superficie.

## 7. Titanes por planeta

- Se generan con el mismo generador de §6, en escala titán, con 4 a 6
  esqueletos posibles:
  - tortuga o caparazón;
  - cuadrúpedo alto que carga un bosque;
  - serpiente de montaña;
  - ballena de nubes;
  - raya del cielo;
  - cangrejo isla.
- La semilla y el bioma deciden cuáles hay en cada planeta y con qué
  forma.
- Al menos uno lleva pueblo, y no tiene que ser la tortuga.

### 7.1 F4: cómo quedó (2026-12-14, en curso)

- **Ranuras fijas, formas por planeta.** El enum `ColossusKind` sigue
  siendo la ranura (guardado, red, ids `escarcha@3`), para no romper
  partidas ni el coop. Cada ranura del planeta lleva una `TitanForm`
  (`colossi/domain/TitanForms.cs`): esqueleto, nombre, medidas del
  caparazón, medidas del cuerpo (`ColossusDims`: cadera, patas, cuello,
  cabeza, cola), tono y saturación de la paleta y velocidad.
- **Modo clásico**: `TitanForms.active = null` y todo lee los valores de
  siempre (`base*` del enum, `ColossusDims.classic`). Las partidas viejas
  no cambian.
- **De 4 a 6 por planeta, con los 4 roles**:
  - *caminante* (ranura del inicio, la del pueblo): caparazón, cuadrúpedo
    alto que carga un bosque o serpiente de montaña, a la suerte; puede
    haber un segundo caminante en otro continente;
  - *excavador*: bajo y ancho, cabeza grande, cuello corto;
  - *nadador*: cangrejo isla o caracola (a veces los dos);
  - *volador lento*: raya del cielo o ballena de nubes.
- El pueblo va en el titán del inicio, sea cual sea su esqueleto.
- **Silueta**: el andar (`ColossusWalker`) y el choque toman las medidas
  de la forma; el paso crece con el largo de la pata (`legScale`) y la
  velocidad baja (`speedScale` 0,5–1): los de patas largas dan zancadas
  largas y lentas. La paleta base sale del esqueleto (`look`), con el
  tono del planeta girado ±0,12.
- **El lomo depende del esqueleto** (revisión 2026-12-14: «casi todo se
  leía como tortuga»). Solo el caparazón lleva la cúpula de placas con
  borde dentado; en los otros el cuerpo llena hasta el borde del lomo y
  se lee el torso:
  - *carga un bosque*: lomo largo y chato (`backPower` 5: `(1 − u^p)^½`)
    con terrazas de roca y pelaje abajo; patas de columna bajo la cadera
    (rodilla hacia adelante, `kneeOut`), cuello alto (`neckPitch` ~49°),
    hocico de piel y astas de rama;
  - *serpiente de montaña*: **sin patas**, larga y baja (largo/ancho >
    2,5): ancha solo en la **meseta** del medio, donde va la aldea, y
    angostada a un tubo (40 %) hacia las puntas (`widthAt`); once
    segmentos con bandas y surcos, crestas por el lomo, el cuello y la
    cola. Al andar **ondula en S**: las 8 articulaciones de las patas son
    vértebras (`spineL`, `spineZ`, `spineJoint`), corridas de costado y
    giradas por una onda que corre hacia atrás (`waveAt`: amplitud 0,16
    del medio largo en las puntas); el cuello y la cola nacen con la onda.
    La meseta (`waveStill`) no se mueve y solo ahí se camina
    (`TitanForm.walkable`/`edge` ≈ plaza + 0,1): lo que ondula no es suelo.
    El choque no lleva cápsulas de patas;
  - *excavador*: bajo y largo, placas en hilera que se montan (pangolín),
    cabeza baja con hocico de pala y cuerno, garras enormes adelante;
  - *cangrejo isla*: la isla va alta (la plaza a 48 u del agua) sobre un
    **caparazón ancho y chato** (1,8 × 1,5 la plaza, rojizo, borde dentado
    y falda que entra al agua), que se lee de lejos y de perfil; tres patas
    por lado salen del borde del caparazón en arco y bajan al agua, dos
    pinzas al frente y ojos en tallo;
  - *caracola*: la plaza más ancha (0,55) y, atrás, una espiral en hélice
    de ~1,2 alturas del lomo fuera del agua; labio carnoso, cabeza con
    ojos en tallo y ocho tentáculos sobre el agua;
  - *ballena de nubes*: cuerpo hondo, fusiforme, cabeza roma, aletas
    pectorales largas casi rectas, barridas hacia atrás (`finSweep` 0,6) y
    que baten poco (`finFlap` 0,28): **nunca bajan de −30°** (hay prueba);
    aleta de cola horizontal; sin patas de atrás;
  - *raya del cielo*: un ala en rombo de cada lado, rígida con el cuerpo
    (planea; el cuerpo se mece e inclina al girar), cola de látigo, sin
    patas.
- La altura del lomo es la misma función para el choque y la malla
  (`profile`, `radial`, `domeAt`); hay prueba de que coinciden.
- **Los voladores** del planeta vuelan a ~200 u sobre el mar (bajo la
  capa alta; los de siempre siguen a 450) con la panza clara y un relleno
  de cielo (emisivo azulado): no se ven negros a contraluz.
- **Nombre**: con la fonotáctica del planeta (§6), filtro de
  pronunciación incluido.
- **Rendimiento**: una malla por forma, armada en un isolate como antes
  (las formas viajan al isolate con el trabajo); los LOD y el fundido no
  cambian.
- **El bioma pesa** (`ColossusPlan.lands`): en un planeta generado la
  serpiente de montaña va al continente cuyo corredor va más alto y el
  excavador al más seco y caliente (temperatura − humedad del clima, 5
  muestras por corredor); los demás rotan como antes. (La de la aldea es
  la del inicio, donde sea.)
- **Pendiente**: que la raya bata las alas (hoy planea).
- Fotos: `--foto-titanes <dir> --foto-titanes-planeta [--titanes-semilla
  N]`: cada titán del planeta de lejos, entero (de tres cuartos, a ~1,6
  alturas) y de perfil a 560 u (la misma distancia para todos: la hoja
  de perfiles compara siluetas a escala). Sin paneles ni manos, a las 11
  donde está, nubes bajas casi despejadas y sin capa alta; la cámara
  busca un rumbo sin terreno en medio.

## 8. Bugs de la fauna (primero, son rápidos)

**1. Suelo.** El animal toma la altura del suelo **en cada paso de
física** donde se dibuja, con una cache por celda de 0,5 u. Además:
- `voxelGround` deja de depender del viajero y consulta la sección del
  propio animal;
- si la sección no está mallada, el animal no entra ahí y da la vuelta;
- se agrega una prueba: un animal huyendo por una loma nunca queda por
  debajo del suelo más de 0,01 u.

**2. Tamaños.** Medir contra el viajero (0,2 u = 1,75 m) y ajustar:
- el ciervo a ~1,2 m a la cruz (0,14 u de alto);
- el uro, la oveja y el cerdo a su proporción real.

Va con foto de lado junto al viajero.

### 8.1 F1: lo que quedó hecho (2026-12-14)

**Suelo** (`AnimalAgent.cs`):
- El animal pregunta el suelo **en cada paso** en que se mueve. La caché
  es por animal: si se movió menos de 0,01 u desde la última consulta, no
  pregunta. Así, quieto o durmiendo, casi no cuesta (una cada 1,5 s,
  §8.5).
- Se probó la caché por celda de 0,5 u, interpolando las esquinas. En
  lomas empinadas dejaba al animal 0,017 u bajo el suelo, así que se
  descartó.
- Al subir, la altura sigue al suelo al instante; al bajar, se suaviza
  apenas. Puede quedar un pelo por encima del suelo, nunca por debajo.
- Si el suelo devuelve NaN (sección sin mallar), el animal no avanza:
  vuelve a donde estaba y da la vuelta.
- El agua se sigue mirando a 5 Hz (2,5 Hz si está lejos y tranquilo).
- **Lo picado, por animal.** `dig_controller._groundFor(d, feet)` va
  enganchado como `PlanetFlightWorld.voxelGroundFor`. Mira la sección de
  los pies del animal, no la del viajero (`_ground` sigue igual).
  - Si esa sección no tiene malla, devuelve NaN y el animal da la vuelta.
  - Caché de celdas de 0,5 u con «hay algo picado cerca», que se rehace
    al cambiar las operaciones: lo común no recorre las operaciones.
  - El resultado fino se comparte con la caché de `_ground` (misma clave
    y mismo cálculo).
  - Los animales lo usan por `AnimalGroundAt`, con sus pies a su altura
    actual.
- Prueba (`FaunaSueloTest.cs`): conejo, ciervo y uro huyendo 20 s
  por lomas de 3 u, a 30, 60 y 144 Hz. Nunca quedan más de 0,01 u bajo
  el suelo.

**Tamaños.** Se miden contra el viajero **dibujado**:
- El viajero mide 0,27 u del modelo × 1,8 = 0,486 u = 1,75 m, así que
  1 m son 0,278 u.
- La cifra de 0,14 u de §8 suponía el viajero sin agrandar.
- La cruz es lo alto del lomo del rig por el largo.

| Animal | Antes | Ahora | Largo |
|---|---|---|---|
| Ciervo | 1,0 m | **1,2 m** | 0,35 → 0,42 |
| Uro | 2,2 m | **1,6 m** | 0,75 → 0,55 |
| Oveja | 0,97 m | **0,8 m** | 0,34 → 0,28 |
| Cerdo | 0,66 m | **0,85 m** | 0,32 → 0,41 |

- La cabra (0,77 m), la gallina, el jabalí y el zorro quedan como
  estaban.
- Lo prueba `FaunaTamanosTest.cs`.

### 8.3 Huir a su medida y sin desaparecer (2026-12-24, dueño)

«Sus partes se despegan, salen corriendo demasiado rápido y
desaparecen».

**Rapidez.** Huían a 3,5–6 u/s sin relación con su tamaño (el viajero
corre a 4,2 y camina a 2,2): una gallina iba a 45 km/h. Ahora parten de la
rapidez real de cada animal (1 m = 0,278 u), con los lentos un poco más
rápidos para que haya que perseguirlos:

| Animal | Antes (u/s) | Ahora (u/s) |
|---|---|---|
| Ciervo | 6 | 3,8 |
| Zorro | 5,5 | 3,2 |
| Uro | 4,5 | 3,0 |
| Conejo | 5 | 2,8 |
| Jabalí | 4,5 | 2,8 |
| Cabra | 3,5 | 2,2 |
| Oveja | 3,5 | 1,9 |
| Faisán | 4 | 1,8 |
| Cerdo | 3,5 | 1,7 |
| Gallina | 3,5 | 1,4 |
| Cangrejo | 1,2 | 0,5 |

Corriendo se alcanza a todos; caminando, a los mansos y a los chicos.

**Desaparecer.** Un animal se quitaba cuando la celda donde *nació* salía
del alcance: perseguido lejos de su casa, se esfumaba al lado del jugador.
Ahora cuenta dónde está el animal (`WildSpawner.leaves`): se quita a más
de 6 u por fuera del alcance (18 u si su casa sigue cerca). Vale para la
caza y para la fauna de granja.

**Partes sueltas.**
- Las patas de los que tienen cuerpo: `criaturas.md` §5.2.5.
- El zorro y el conejo pasan a cuerpo de esqueleto, de almohadilla; el
  conejo anda a saltos. Solo el cangrejo sigue con el dibujo simple.
- En el dibujo simple (de lejos), al saltar el cuerpo subía sin las patas.
  Ahora suben con él.
- En el dibujo simple el ritmo de patas crece con la potencia 0,32 de la
  rapidez (`AnimalAgent.StrideAt`; desde el 2026-12-30, con el largo de la
  pata: §8.6); antes un conejo daba 30 ciclos/s.

### 8.5 Nadie camina en el aire (2026-12-29, dueño)

«Están flotando animales y caminan en el aire». El cerebro
(`AnimalAgent`) sabe su suelo; el cuerpo (`CreatureBody`) lo sigue por
`FaunaBridge.drive`. Había tres maneras de quedar en el aire:

1. **El cuerpo solo se corregía de lado.** Si se atrasaba, saltaba hasta
   su animal *sin cambiar de altura*: en una ladera quedaba arriba (hasta
   1,7 u) o dentro de la loma. Ahora salta a pararse donde está el animal
   (`CreatureBody.standAt`: cuerpo, pies y suelo medidos ahí). Y si su
   altura difiere de la del animal más de `heightRoom` + su altura de pie
   + `slopeRoom` × lo que los separa de lado, por más de `astrayTime`
   (0,25 s), también.
2. **Quieto, nada lo bajaba.** Ninguna pata da un paso, y el lomo se
   sostiene sobre los pies apoyados en el aire. Ahora los quietos
   asientan las patas cada `settlePeriod` (0,5 s), como ya hacían las
   criaturas del Códice.
3. **Quieto no volvía a preguntar el suelo** (§8.1): si se lo picaban, o
   si la boca de una cueva llegaba después que él, seguía parado donde
   estaba el suelo viejo. Ahora pregunta cada `groundRecheck` (1,5 s).

**Bordes.** Huyendo cruzaba un barranco o subía la pared de un pozo en un
paso. Un cambio de suelo de más de 0,6 u y más empinado que 3 a 1 es un
borde: se queda de su lado y sigue por él. El que llevas atado baja
contigo.

Prueba: `FaunaEnElAireTest.cs`.

### 8.6 Animales v2: pies, quietud y vida (Aprobado, 2026-12-30, dueño)

Sale de la revisión de `despues_de_migrar.md` §1. Se mide sin ventana con
`Pruebas --animales`; lo prueba `pruebas/AnimalesV2Test.cs`.

**Dibujo simple (`AnimalRig.Pose`).** El pie manda y la pata lo sigue:
- Zancada, ritmo y parte apoyada salen de la rapidez y del largo de la pata
  con las mismas fórmulas que el cuerpo de esqueleto (`StepPlanner.StrideAt`,
  `CyclesAt`, `DutyAt`; `criaturas.md` §4.3.0), así de lejos y de cerca llevan
  el mismo ritmo. Reemplaza a la zancada fija de 1,4 largos.
- **Apoyado**, el pie retrocede bajo la cadera lo mismo que avanza el
  animal: no resbala (meta < 5 % de la zancada). **En el aire** va hacia
  adelante, levantado.
- La pata se orienta y se acorta de la cadera al pie, y nunca pasa de su
  largo: el cuerpo baja lo justo mientras apoya y sube cuando ninguna la
  retiene. El cabeceo del galope no mueve el pie apoyado.
- Al frenar, las patas vuelven a quedar derechas de a poco.
- El cangrejo hace lo mismo de costado. Los del corral avanzan su paso con lo
  que caminan (antes no movían las patas).

**Quieto es quieto (`FaunaBridge.Drive`).** El cuerpo se compara con su animal
por el punto del suelo que tiene debajo **siguiendo la normal**, no por la
vertical: en una ladera la vertical daba siempre una diferencia y caminaba sin
llegar nunca. Con el animal parado, lo que se mueve el lomo al bajar la cabeza
no es una orden de caminar: vuelve a su sitio solo si se aleja más de medio
largo, y para al llegar. Meta: < 5° de giro en 20 s, comiendo o de pie, en
llano y en laderas de hasta 27°, en las diez especies.

**Vida (`AnimalAgent`, `FaunaLife`).** Todo por semilla, sin azar nuevo por
cuadro y sin mirar a los vecinos uno por uno:
- **Estados que duran.** Come 6–14 s en un lugar y camina hasta llegar al
  siguiente (tope 14 s).
- **Manada.** Los de un grupo (`Group`) comparten un sitio de pasto que cambia
  cada 50 s: un corrimiento sacado del grupo y de la hora del mundo, hasta 6 u
  de su casa (menos si camina despacio). Cada uno busca a ≤ 1,2 u de su lugar
  en él, así van juntos y sueltos. Sin grupo, a ≤ 3 u de su casa.
- **Beber.** Cada 90–180 s busca la orilla: un sondeo de agua cada 0,2 s hasta
  24, a 3, 6 y 9 u de su casa, una sola vez en su vida. Si hay, camina hasta
  ella, baja la cabeza 5–9 s y vuelve. Sin agua a mano, no bebe. No entra al
  agua.
- **Noche.** Los de día vuelven a su casa si están lejos y se echan. Los de
  siempre (conejo, jabalí) descansan echados a ratos de 20–40 s.
- **Acecho.** De noche el zorro, cada 60–120 s, elige un conejo o faisán vivo a
  ≤ 8 u. Se acerca agachado y lento; a 1,6 u la presa huye **de él** y la corre
  hasta 3 s, siempre más lento que ella. Se cansa y vuelve. Nunca la alcanza,
  no mata ni quita a nadie. Si ve a un jugador, lo deja y se pone alerta.
- Parado no se da vuelta por tener agua adelante; caminando, sí.
- Es de cada PC, como toda la fauna: en la sala solo viaja quién fue cazado.

## 9. Fases

| Fase | Contenido | Tamaño |
|---|---|---|
| **F1** | Bugs del suelo y tamaños (§8); ganado completo (§3); cultivos en la cocina (§4) | Medio |
| **F2** | Equipo para cualquier criatura y plumas → brisa para cualquier voladora (§5) | Medio |
| **F3** | Generador de especies por planeta, nombres y animación al nivel de las aves (§6) | **Grande**; se divide en F3a cuerpos y animación, F3b nombres y Códice por planeta, F3c legendarios |
| **F4** | Titanes por planeta (§7) | Medio, depende de F3a |

Cada fase deja:
- pruebas de dominio;
- `analyze` limpio;
- 60 FPS medidos en release;
- fotos junto al viajero.

Las partidas viejas tienen que seguir cargando.

### 8.7 Tamaños de los animales (2026-12-30, pedido del dueño)

El dueño: «los patos son muy chiquitos, hay animales que son muy chiquitos para
lo que deben de ser». El viajero mide 0,486 u (1,75 m). Alzada nueva, en u:
uro 0,54, ciervo 0,40, jabalí 0,31, oveja 0,265, cerdo 0,26, cabra 0,25, zorro
0,15, gallina 0,125, faisán 0,115, conejo 0,092. El pato mide 0,27 de largo. Los
chicos van algo más grandes que en la realidad: así se ven entre el pasto.
Las especies generadas también suben su mínimo: compañeras de 0,5 a 1,0 y fauna
de 0,4 a 1,1. Prueba: `FaunaTamanosTest`.

### 8.10 No atraviesan rocas ni troncos (2026-12-30, dueño)

Cada animal mira el pecho y la cadera contra lo sólido del lugar (las mismas formas
que frenan al jugador), sale de lo que toca sin levantarse del suelo y dobla para
rodearlo. Trabado un segundo, va a otro lado. Prueba: 40 piedras y todas las
especies, tres minutos cada una.

### 8.11 Mojada no es gris (2026-12-30, dueño)

De noche, una criatura en el agua se veía gris clara: el relleno de luz de lo
mojado era el del día. Ahora baja con la luz del momento (`WetFill`).

### 8.12 Junto a una pared, en el suelo (2027-01-01, dueño)

Los animales flotaban al lado de una pared empinada: el pie la tocaba de costado y la tomaba por piso.
Ahora una pared empuja y no sostiene, también al compañero, al de la granja y al salvaje. Prueba:
`FaunaEnElAireTest`.
