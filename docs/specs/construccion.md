# Spec: Bases, construcción, viaje rápido, establo, equipo de monturas y macetas (fase 9)

Estado: **Aprobado** (2026-12-06, «con las recomendaciones», por la orden
del dueño de seguir). Implementación en `main`.

Paraguas: `loop_criaturas.md` §9.2 (equipo de monturas), §9.5 (bases y
construcción), §9.8 (varias bases, todos editan, viaje rápido), §15
(coop) y §19 (fase 9). Este spec baja esas secciones a números, datos,
controles y presupuesto. Si algo choca, manda este spec para la fase 9.

Código nuevo en `lib/features/building/` (`domain`, `data`,
`presentation`). Lo que se gasta sale del inventario de la fase 3
(`lib/features/inventory`, `recursos.md`); los objetos y recetas nuevos
van en sus catálogos (`item_catalog.dart`, `recipes.dart`).
`world_game.dart`, `world_page.dart` y `follow_camera.dart` solo
reciben ganchos chicos.

---

## 1. Qué entra y qué no

**Entra**: fundar hasta 5 bases por mundo con una fogata, piezas en una
grilla suave (suelo, pared, ventana, puerta, techo de paja, cerca, de
madera y algunas de piedra), muebles (mesa de trabajo, cofre, maceta,
farol, establo, nido incubador, altar de carreras), modo construcción con
cámara libre y fantasma verde o rojo, desarmar con devolución total,
deshacer de la sala (20 acciones), radio de base que crece, cofres
compartidos de 24 casillas, mesa de trabajo como estación de crafteo,
viaje rápido con cristales de viaje, establo donde las compañeras
guardadas pasean y ayudan, equipo de montura (silla, alforjas, amuletos)
que se ve puesto, plantas de Ecos del Tiempo en macetas.

**No entra** (anotado para después):

- **Pisos altos y escaleras**: caminar sobre un piso elevado pide que
  `FlightWorld` sepa de plataformas a cierta altura; hoy solo sabe del
  radio del suelo. Todo se construye a ras del suelo (un solo nivel) y
  los techos van arriba de las paredes. Se reabre cuando haya una
  pregunta de plataformas en `FlightWorld`.
  - Ya hay una: el lomo de los colosales (`PlanetFlightWorld.deck`,
    `colosales.md` §9.1). La **plaza** plana de la tortuga es la primera
    superficie elevada caminable; construir ahí pide una base que viaja
    con el colosal (`colosales.md` §9.3).
- **Integridad estructural**: no hay (como dice §9.5).
- **Efectos de la silla y los amuletos sobre la estamina y el hambre**:
  la estamina y el hambre de montura (§4.2–4.3 del paraguas) aún no
  existen en el código. Los números quedan en `GearEffects` (§8) para
  que esa fase los lea; hoy el equipo se fabrica, se pone, se ve y las
  alforjas ya guardan cosas.
- **Huevos en el nido** (fase 10), **altar de carreras** (fase 12),
  **criaturas que atacan de noche** (fase 6): las piezas existen y se
  colocan; su uso llega con su fase. La regla «de noche no entran
  criaturas que atacan» queda lista como `BaseRules.inside` para la
  fase 6.

## 2. Escala

El viajero mide 0,2 u. Los números de §9.5 del paraguas (radio de 40 a
120 u) son enormes a esa escala (una casa mide ~1,5 u). Se ajustan:

| Cosa | Valor |
|---|---|
| Celda de la grilla | **0,4 u** (dos veces el alto del viajero) |
| Alto de pared | 0,42 u |
| Radio de una base nueva | **12 u** |
| Cada pieza suma | 0,2 u de radio |
| Radio máximo | **40 u** (se llega con 140 piezas) |
| Bases por mundo | **5** (§9.8) |
| Piezas por base | 400 (cuida guardado y memoria) |
| Distancia mínima entre centros de base | 2 × 12 u (no se pisan al nacer) |

## 3. Fundar una base

- Junto a una fogata (a menos de 3 u), fuera de toda base, **B** abre el
  modo construcción con el aviso «Clic: fundar una base aquí». Al
  fundarla, la fogata es su centro y su «arriba» es la vertical de ahí.
- La base no muere si se desarma su fogata: su centro queda. Se borra
  sola cuando no le quedan piezas ni fogata.
- Al fundarla la tierra «trae semillas»: 3 semillas al azar (por la
  semilla del mundo y el id de la base) al inventario de quien funda.
- Con 5 bases, «Ya hay 5 bases en este mundo».

## 4. Piezas

Cada pieza es una malla facetada pintada (el material `scenery.fmat` de
la escenografía, con su luz Ghibli, acuarela y fundido), una
**`InstancedMesh` por tipo** para todas las bases (§11).

| Pieza | Encaje | Costo |
|---|---|---|
| Suelo de madera | celda | madera 2 |
| Suelo de piedra | celda | piedra 3 |
| Pared de madera | borde | madera 2, palo 1 |
| Pared de piedra | borde | piedra 4 |
| Ventana | borde | madera 2, palo 2 |
| Puerta | borde (se pasa) | madera 3, cuerda 1 |
| Techo de paja | celda, gira de a 90° (dos enfrentados = techo a dos aguas) | fibra 3, palo 2 |
| Cerca | borde | palo 3, fibra 1 |
| Hastial de madera (§15) | borde | madera 2, palo 2 |
| Establo | 4×4 celdas (1,6 u: caben las criaturas, que miden hasta 1,4 u) | madera 12, fibra 8, cuerda 3 |
| Nido incubador | libre | hoja 6, fibra 4, palo 2 |
| Mesa de trabajo | libre | madera 6, piedra 2, cuerda 2 |
| Cofre | libre | madera 5, cuerda 1 |
| Maceta | libre | piedra 2, fibra 1 |
| Farol | libre | palo 2, resina 1, fibra 1 |
| Altar de carreras | libre | piedra 6, madera 2 |
| Corral (`granja.md` §6) | esquina, 4×4 celdas | madera 4, palo 12, fibra 4 |

- **Madera y paja al inicio, piedra después**: las de piedra piden haber
  hecho una mesa de trabajo en esa base (la mesa «enseña» la piedra).
- **Encaje**:
  - *celda*: el centro de una celda de la grilla de la base;
  - *esquina*: un vértice de la grilla (el establo), girando de a 90°;
  - *borde*: el lado de una celda más cercano a donde se apunta, con su
    giro (0° o 90°);
  - *libre*: cualquier punto, a 0,1 u, girando de a 15°.
- **Altura**: cada pieza se apoya en el suelo bajo su centro, alineada
  con el «arriba» de la base (no con la ladera). Suelos y paredes llevan
  un zócalo de 0,15 u bajo tierra para que no se vean huecos en
  pendientes suaves. Los techos van a la altura de la pared más alta de
  su celda (o 0,42 u sobre el suelo si no hay).
- **No se puede** (fantasma rojo):
  - fuera del radio de la base;
  - en agua;
  - con pendiente de más de 25° bajo la pieza;
  - donde ya hay una pieza del mismo lugar: misma celda para las de
    celda, mismo borde para las de borde, o a menos de 0,15 u para las
    libres;
  - sin los materiales.
- Las paredes, ventanas, cercas, cofres, mesas y el establo **chocan**
  con el viajero (cápsulas en `obstacles`, una entrada por base). La
  puerta se pasa: solo sus marcos chocan.

## 5. Modo construcción (B)

- **B** (o Esc) entra y sale. La cámara pasa de la del viajero a la
  **cámara libre** con un fundido de 0,4 s (se mezclan posición y
  mirada), y al salir vuelve igual.
- Cámara libre:
  - mouse mira;
  - WASD vuela;
  - **E** sube y **Q** baja;
  - Mayús va el doble de rápido;
  - la rueda acerca o aleja en la dirección de la mirada.
- La cámara no sale de la base (radio + 4 u), no baja del suelo + 0,2 u
  ni sube más de 12 u.
- Se apunta con el **centro de la pantalla** (un rayo contra las piezas y
  el suelo, hasta 30 u).
  - **Clic izquierdo** coloca.
  - **Clic derecho** desarma la pieza apuntada y devuelve todo.
  - **R** gira; Mayús + R gira al revés.
  - **1–9** eligen pieza de la página y **F** cambia de página.
  - **Ctrl + Z** deshace.
- Fantasma: verde (se puede) o rojo (no), semitransparente, sin sombra.
- La barra de piezas abajo, en el estilo cuaderno: ícono, nombre, costo
  en verde o gris y lo que hay en el inventario + cofres de la base.
- El viajero se queda quieto donde estaba (como con el inventario
  abierto).
- Con control: el stick derecho mira y RT coloca; mover la cámara libre
  y elegir pieza es con el teclado por ahora (decidido al implementar,
  regla 5: lo más simple; LB/RB y el stick izquierdo quedan para después).

## 6. Pagar, desarmar y deshacer

- **Se paga al colocar**, del inventario y, si falta, de los cofres de
  esa base (§21.3 del paraguas). Al desarmar se devuelve **todo** a quien
  desarma; lo que no cabe cae a sus pies.
- **Un cofre con cosas no se desarma** («Vacía el cofre primero»), ni se
  deshace su colocación: así nada se pierde ni hay que soltar cosas al
  suelo desde otro sistema.
- **Deshacer** (§9.8): la sala guarda las **últimas 20 acciones**
  (colocar y desarmar).
  - Deshacer un *colocar* desarma esa pieza y devuelve los materiales a
    quien deshace.
  - Deshacer un *desarmar* la vuelve a poner donde estaba y cobra a quien
    deshace. Si no le alcanza, «Te faltan materiales».
  - Si la pieza ya no está o el lugar se ocupó, esa acción se salta y se
    deshace la anterior.
- **Todos editan todo** (§9.8): cualquier jugador de la sala construye,
  desarma, deshace y usa los cofres de cualquier base. No hay dueños.

## 7. Viaje rápido

- Se viaja **desde** una fogata (sentado en ella) o **desde** un
  santuario despierto (a menos de 6 u), con **Y**: un menú con los
  destinos.
- **Destinos**:
  - las fogatas del mundo (de cualquiera de la sala), con el nombre de
    su base si tienen;
  - los santuarios que despertaste.
- **Costo**: `max(1, ⌈distancia sobre la superficie / 10 000 u⌉)`
  cristales de viaje (`TravelRules.cost`).
- **No se puede**:
  - montado en una carrera;
  - en una zona de pelea (gancho `blocked` para la fase 6);
  - sin cristales («Necesitas N cristales de viaje»).
- **Llegada**:
  - fundido a negro de 0,6 s;
  - se aparece junto al destino con el ave (reaparición del juego con
    ese punto);
  - fundido de vuelta de 0,6 s.
- La compañera vuelve con el silbido de siempre (X).
- En coop cada uno viaja solo. Los demás ven al que llega aparecer con el
  fundido de los avatares.
- **Cristal de viaje**: se fabrica en la mesa de trabajo con cristal 1,
  pluma 2 y resina 1 (§9.8).
- **Fuentes nuevas de cristal y pluma** (hasta ahora no tenían): las
  traen las compañeras del establo (§9).

## 8. Equipo de montura

| Objeto | Receta (mesa de trabajo) | Efecto |
|---|---|---|
| Silla | madera 3, cuerda 3, fibra 4 | Sprint −15 % de estamina |
| Alforjas | fibra 8, cuerda 4, hoja 6 | +10 casillas |
| Amuleto de saciedad | resina 2, cristal 1, bayas 5 | El hambre baja 25 % más lento |
| Amuleto de aliento | resina 2, cristal 1, pluma 2 | Estamina máxima +20 % |
| Amuleto de planeo | resina 2, cristal 1, hoja 6 | Cae 20 % más lento al planear |

- Se equipa al ave con **G** (a pie, a menos de 2 u del ave). Se abre el
  panel del ave con sus tres lugares; clic en un objeto del inventario
  lo pone y clic en el lugar lo saca. Solo un amuleto a la vez.
- **Se ve puesto**:
  - la silla, sobre el lomo (en el punto de montar del ave);
  - las alforjas, a los lados;
  - el amuleto, colgado al pecho con su color.
  Son mallas chicas que siguen el cuerpo del ave cada cuadro (3 dibujos
  como mucho, sin sombra lejos).
- **Alforjas**: 10 casillas propias del ave. Se abren desde el panel del
  ave, como un cofre.
- El equipo es del **jugador** y de su ave (`jugador_construccion.json`),
  no del mundo. Cambiar de ave conserva el equipo.
- Los efectos sobre estamina, hambre y planeo quedan en `GearEffects`
  (ver §1) hasta que existan esos sistemas.

## 9. Establo y compañeras que ayudan

- Las compañeras que tienes **guardadas** (las del establo de
  `CompanionParty.stable`, fase 5) viven en la base de tu establo:
  - por defecto, el primero que construiste;
  - **E** sobre otro establo: «Llevar a tus compañeras aquí».
- **Pasean por la base**:
  - hasta 4 a la vez, alrededor del establo (≤ 6 u);
  - con el cuerpo procedural de la fase 5;
  - solo a menos de 45 u de la cámara;
  - aparecen y se van con fundido.
- **Ayudan según su elemento**, cada 120 s del reloj del mundo, si la base
  tiene cofre:

  | Elemento | Ayuda | Va al primer cofre |
|---|---|---|
| Planta | Recoger bayas | bayas 3, a veces una semilla (1 de 3) |
| Agua | Regar | las macetas de la base crecen 1,5× por 10 min |
| Fuego, Luz | Dar luz | los faroles de la base brillan más de noche (sin costo) |
| Tierra, Piedra | Traer piedras | piedra 2, a veces un cristal (1 de 3) |
| Viento | Traer plumas | pluma 1 |
| Todas | Acicalarse | a veces una pluma (1 de 4) |

- Las ayudas las simula **quien tiene las compañeras** y las pide al que
  decide, como cualquier cambio (§12). Así en coop cada uno aporta las
  suyas. Con el cofre lleno, se pierde lo que no cabe.
- No ayudan si el dueño está a más de 2 000 u (la base «duerme» lejos de
  todos).

## 10. Plantas de Ecos en macetas

Del catálogo de Ecos del Tiempo (`farming_catalog.dart`, solo lectura)
se portan los datos de **12 cultivos**: nombre, rareza y tiempo de
crecimiento. Los precios y la XP de Ecos no se usan.

| Planta | Rareza | Crece (s) | Color |
|---|---|---|---|
| Nabo del claro | común | 150 | crema |
| Trigo dorado | común | 200 | dorado |
| Papa de piedra | común | 240 | ocre |
| Calabaza del sendero | común | 300 | naranja |
| Helecho dulce | común | 260 | verde claro |
| Frutilla de rocío | rara | 420 | rojo |
| Cebolla de cobre | rara | 480 | cobre |
| Arándano de sombra | rara | 520 | azul |
| Flor de cristal | rara | 780 | celeste |
| Flor rúnica | épica | 840 | violeta |
| Seta del reloj | épica | 960 | ámbar |
| Rosa del Reloj Quieto | legendaria | 1650 | rosa |

- **Semilla** (`semilla_<id>`) y **cosecha** (`<id>`, comida) son objetos
  nuevos.
- **Plantar**: E sobre una maceta vacía con una semilla en la mano.
- **Crece**:
  - con el reloj del mundo, siempre, también lejos;
  - 1,5× más rápido regada (ayudantes de agua, o E con la maceta crecida
    a medias: «Regar»);
  - en 4 etapas que se ven (brote, hojas, botón, madura). La planta
    crece con escala suave, sin saltos.
- **Cosechar**: E sobre la maceta madura da 2 de la cosecha y 1–2
  semillas (por el id de la maceta y la hora). Las raras dan 1 semilla.
- La rareza solo cambia el tiempo y las semillas; la calidad de Ecos no
  se porta.
- Comer una cosecha cura un poco, como las bayas. La cocina (fase 8) las
  usará como ingrediente.

## 11. Presupuesto de rendimiento

| Qué | Dibujos por pase |
|---|---|
| Piezas: 15 tipos, todas las bases | ≤ 15 |
| Plantas (hojas y fruto, todas las macetas) | 2 |
| Fantasma | 1 (solo construyendo) |
| **Total** (pedido: una base completa ≤ 20) | **≤ 18** |

- Una `InstancedMesh` por tipo con todas las piezas de todas las bases
  (la `InstanceLayer` de la escenografía, un solo nivel). Una malla sin
  instancias sale de la escena.
- **Sombra**: se decide **por base** (no por pieza): una base da sombra
  cuando su centro está a menos de **60 u** de la cámara y la deja pasadas
  las **70 u** (margen para no alternar). Sus piezas pasan de la capa
  cercana (con sombra) a la lejana (sin sombra) en ese momento; el cambio
  de capa no se nota porque la malla es la misma. Más lejos no dan sombra.
  No entran al reflejo del agua.
- **Fundido**: nada aparece ni se va de golpe.
  - Al colocar, la pieza entra con el dithering del material (0,5 s) y
    crece de 0,85 a 1.
  - Al desarmar, se achica a 0 en 0,35 s con polvo.
  - A lo lejos se desvanece entre 160 y 200 u.
  - Las plantas crecen con escala continua.
- **CPU**: la escena de piezas solo se toca cuando cambia algo (no cada
  cuadro), salvo las piezas que entran o se van, una por una. Las
  ayudantes simulan a 30 Hz, solo cerca. El rayo de apuntar es a 30 Hz.
- Guardado: los cambios no escriben al disco cada vez; se escriben como
  mucho cada 20 s y al salir, como en la fase 3.

## 12. Coop y guardado

- Igual que la fase 3 (`recursos.md` §10.2):
  - **el anfitrión decide**;
  - los demás piden;
  - todos aplican los cambios en orden.
  Los mensajes van con prefijo `f9`: `f9pedido`, `f9cambios`, `f9hola`,
  `f9mundo`.
- **Cambios**: `fundada`, `construida`, `desarmada`, `borrada` (la base
  sin piezas ni fogata), `cofre` (meter o sacar), `plantada`, `regada`,
  `cosechada` y `ayuda`. Deshacer no tiene cambio propio: es un
  `construida` o `desarmada` con `u` (y cuántas entradas salen de la
  lista). En qué base vive tu establo es del jugador (no de la sala).
- **Mundo** (lo escribe el anfitrión o quien juega solo):
  `mundos/<semilla>/bases.json`, con bases, piezas, cofres, macetas y la
  lista de deshacer.
- **Jugador**: `jugador_construccion.json`, con el equipo del ave, las
  alforjas y en qué base está su establo.
- El estado es Dart puro (`BuildState`) y se prueba solo. Todo se
  serializa y se reproduce (CLAUDE.md, coop).

## 13. Teclas nuevas

| Tecla | Qué hace |
|---|---|
| B | Modo construcción (entrar y salir) |
| Y | Viaje rápido (en una fogata o un santuario) |
| G | Equipo del ave (a pie, cerca de ella; lejos sigue siendo la prueba de la hierba v2) |
| E | Sobre cofre, maceta o establo: abrir, plantar, regar, cosechar, llevar compañeras |
| Construyendo | WASD, E/Q, Mayús, rueda, R, 1–9, F, Ctrl + Z, clic izquierdo y derecho (§5) |

## 14. Pruebas

- Grilla:
  - del mundo a la grilla y de vuelta;
  - celda y borde más cercanos con su giro;
  - encaje libre.
- Reglas:
  - radio que crece con las piezas y su tope;
  - 5 bases;
  - lugar ocupado;
  - fuera del radio;
  - piedra sin mesa.
- Pagar con inventario y cofre, y desarmar devolviendo todo.
- Deshacer: colocar, desarmar, saltar lo que ya no vale y tope de 20.
- Viaje: costo por distancia (mínimo 1), destinos y sin cristales.
- Macetas: etapas, regado, cosecha con semillas.
- Ayudantes: qué hace cada elemento y cuánto trae cada 120 s.
- Equipo: un amuleto a la vez y efectos.
- Guardado: el estado de ida y vuelta por JSON.
- Mallas: cada pieza tiene triángulos y entra en su celda.

## 15. Pulido para quien empieza (2026-12-06)

Pedido del dueño: «falta el tema de construcción». Se revisó la fase 9
como un jugador nuevo, con cuatro preguntas: ¿se entiende cómo fundar?
¿las piezas encajan solas con un fantasma claro? ¿hay piezas suficientes
y se ven bien? ¿sale una casita bonita en 5 minutos? Estos cambios mandan
sobre lo de arriba.

- **Fundar se entiende**: a pie, junto a una fogata (< 3 u) y fuera de
  toda base, el aviso de abajo dice «B  Fundar una base aquí». Antes había
  que adivinar la B. Al entrar, el aviso ya decía «Clic  Fundar una base
  aquí».
- **Encaje y fantasma**: ya encajaban solas (celda, borde, esquina) con
  el fantasma verde o rojo claro y el motivo en el aviso. Nuevo: **R da
  vuelta las piezas de borde** (giro de 180°). La puerta abre hacia el
  otro lado, la ventana pone los postigos afuera y el hastial cae hacia el
  otro lado. El lugar que ocupan es el mismo, así que nada cambia en lo
  guardado. Las piezas viejas (giro 0° o 90°) quedan igual.
- **Pieza nueva: Hastial de madera** (borde; madera 2, palo 2). Es la
  pared del costado bajo el techo: tablas hasta el alto de pared y un
  triángulo de tablas que sube 0,22 u siguiendo el faldón de paja, más
  una viga. Cierra los extremos del techo a dos aguas, que antes quedaban
  abiertos. Con R se elige hacia qué lado sube. Choca como una pared.
  Son 16 tipos de pieza: 16 + 2 de plantas = 18 mallas, el mismo tope de
  §11.
- **Se ven del mundo, nada de cubos planos**. Las mallas siguen siendo
  facetadas, con las marcas de `scenery.fmat`, y cada cara cae plana:
  - postes: troncos de 6 caras, un poco más finos arriba;
  - tablas: cada una apenas torcida, de ancho y tono distintos, con las
    juntas del suelo salteadas;
  - pared y suelo de piedra: piedras irregulares (cajas con las esquinas
    movidas hacia adentro, por semilla fija) sobre un fondo de mortero
    hundido;
  - techo de paja: un fleco de mechones colgando en el alero;
  - cerca: postes de tronco con punta.

  Cada pieza queda en 60–360 triángulos (medido), instanciada: el costo
  de GPU no cambia de forma visible. Tests (`piece_meshes_test.dart`):
  - cada malla de borde o celda entra en su celda (más 0,1 u de alero, y
    0,15 u hacia adentro para la hoja entreabierta de la puerta);
  - las normales miden 1;
  - el hastial queda bajo la cara de arriba del faldón que cierra;
  - R da vuelta una pieza de borde sin cambiar su lugar.
- **Una casita en 5 minutos**: una de 2 × 2 celdas lleva 4 suelos y
  4 techos (dos filas enfrentadas, caballete al medio). En los lados
  largos van 2 paredes, 1 ventana y 1 puerta; en los extremos,
  4 hastiales (dos por lado, uno dado vuelta). Son 16 clics y cuesta
  madera 25, palo 20, fibra 12 y cuerda 1. Se junta en unos minutos, con
  el hacha y recogiendo palos y fibra.

## 16. Granja: corral y tierra arada (2026-12-07)

Pedido del dueño (granja como en Ecos y Minecraft). El detalle manda en
**`granja.md`**; aquí, lo que toca a la construcción:

- **Pieza nueva: Corral** (al final de `Pieces.all`, así no cambian los
  índices de las demás). De **esquina**, 4 × 4 celdas (1,6 u) como el
  establo; madera 4, palo 12, fibra 4. Cerca de troncos con una tranquera
  abierta al frente, comedero y bebedero. Choca en sus cuatro lados salvo
  la tranquera. Uso `PieceUse.pen`. Dentro viven hasta 8 animales de
  granja (`granja.md` §6–§8). No se desarma con animales adentro.
  Son 17 tipos de pieza: el tope de §11 pasa a **≤ 19** dibujos
  (17 piezas + 2 de plantas de maceta); la granja suma los suyos aparte
  (`granja.md` §11).
- **Tierra arada**: no es una pieza. Vive en el estado de la granja
  (`FarmState`) por base y celda de esta grilla (0,4 u). Se ara con la
  azada en celdas libres: sin suelo (pieza de celda) ni pieza libre o de
  esquina encima. Colocar un suelo sobre tierra arada no se puede
  («Ahí hay huerta»); se desara con la azada primero.
- **Establo**: sus compañeras, además de lo de §9, tienen el **oficio**
  de `granja.md` §9 (regar la huerta, cultivar, cargar productos, minar,
  pescar). «Traer piedras» pasa a llamarse **Minar** y trae más con el
  nivel de la compañera.
- Borrar una base borra su huerta y los animales de sus corrales.
