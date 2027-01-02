# Spec: Colosales — mapa de costo, corredores y rutas

Estado: **Aprobado** (2026-12-06, tareas de la noche que dejó el dueño:
«mapa de costo… corredor ancho por continente… búsqueda de ruta barata»).
Detalla `mundo_vivo.md` §18.1 («Generación del planeta» e «Inteligencia
de colosal»). La caminata, el modelo y el pueblo en el lomo son de la
fase 5 (criaturas); este spec es solo el **suelo que piensa**: Dart puro en
`src/Features/Colossi/Domain/`, sin motor, probado con `flutter test`.

## 1. Mapa de costo (`TerrainCostMap`)

- **Rejilla cubo-esfera**: 6 caras de `N × N` celdas con la deformación
  `tan` (áreas casi iguales). Con `N = 96` hay 55 296 celdas de ~205 u
  de lado. Es baja resolución a propósito: el colosal mide decenas de u y
  la pisada fina la resuelve su cuerpo (`localGround`).
- **Se calcula una vez por semilla** (en un isolate: medido 0,3–0,5 s
  con las aldeas). Por celda
  guarda, en arreglos planos (baratos de copiar entre isolates):
  - la altura del suelo en el centro (`TerrainSampler.elevation`, con
    puntos de interés y relieve);
  - el tipo: tierra, agua baja (0 a −7 u), agua honda (< −7 u) o lago de
    montaña;
  - el continente (`Continents.continentAt`);
  - si está **protegida**.
- **Zonas protegidas** (costo infinito: el colosal se desvía y no pasa):
  círculos `ProtectedZone(dirección, radio)`. Del atlas salen santuarios,
  nidos y árboles gigantes (radio del sitio + 60 u). Los «asentamientos»
  del atlas no: son más de mil lugares *posibles*, y protegerlos todos
  partía cada llanura en pedazos (medido). De las aldeas (`VillageWorld`) salen las aldeas, la ciudad, los
  campamentos y los hogares de legendarios (radio + 60 u; legendarios
  150 u). Las bases del jugador cambian en el juego, así que van **al
  buscar**: se pasan como zonas extra y no rehacen el mapa.
- **Costo de un paso** entre celdas vecinas (8 vecinas por celda, también
  cruzando aristas del cubo): `distancia × (1 + 6·pendiente²)`, con
  `pendiente = |Δaltura| / distancia`. Es **infinito** si:
  - la pendiente pasa la máxima del colosal (`ColossusGait.maxSlope`,
    según su tamaño: chico 0,45, grande 0,3); rodea montañas y paredes;
  - el destino es agua para uno de tierra (los de tierra vadean el agua
    baja solo si `wades`; por defecto no) o no es agua honda para uno de
    mar;
  - el destino está protegido.

## 2. Corredores (uno ancho por continente)

- Una celda es **abierta** si es tierra, no está protegida y su pendiente
  con cada vecina es ≤ 0,25 (llanura o fondo de valle; el colosal más
  grande sube hasta 0,3). Es **núcleo** si es abierta y al menos 6 de
  sus 8 vecinas también: así el corredor tiene unas 2–3 celdas
  (400–600 u) de ancho. Con 0,15 y las 8 vecinas casi ningún continente
  pasaba de 900 u: el relieve fino da pendientes de 0,1–0,2 entre
  celdas de 205 u.
- Un **corredor** es un grupo conectado de celdas núcleo. Su largo es la
  distancia más grande entre dos de sus celdas (aproximada con dos
  barridos). El mapa guarda, por continente, el corredor más largo.
- **Garantía** (medida en 5 semillas, y probada en 7):
  - un continente grande (≥ 2000 celdas de tierra, ~84 km²) tiene un
    corredor de ≥ 1500 u (medido: ≥ 2300 u);
  - uno mediano (800–2000 celdas) tiene uno de ≥ 1000 u (medido: ≥ 1100 u);
  - los chicos (< 800 celdas: islas grandes) no lo garantizan, porque a
    veces no caben.

  Si algún día falla, el arreglo va en el generador (un modificador de
  valle en el atlas), no en el mapa. Hoy no hace falta tocar el terreno.

## 3. Búsqueda de ruta (`ColossusPathfinder`)

- **A\*** sobre la rejilla con la heurística de la distancia en la esfera
  (admisible: el costo nunca es menor que la distancia). Devuelve una
  `ColossusRoute` (direcciones unitarias de los centros de celda y largo
  acumulado en u) o `null` si no hay camino.
- **Un paso en diagonal** no corta la esquina de una celda prohibida:
  se miran los puntos a 0,45, 0,5 y 0,55 del paso.
- **Se alisa** quitando puntos intermedios (hasta 24 celdas por tramo)
  mientras el tramo directo no cruce una celda prohibida ni pase la
  pendiente máxima. Se muestrea cada ⅛ de celda y también a 0,15 de
  celda de cada lado, para que una celda que el tramo apenas roza no se
  escape. Así no camina en zigzag de rejilla.
- `ColossusRoute.at(distancia)` da el punto (dirección) a esa distancia
  del inicio, para moverlo a velocidad constante.
- Costo: una ruta de ~12 000 u por un corredor tarda < 30 ms (medido:
  6–10 ms).

## 4. Que se vea pronto (RNG dirigido)

`ColossusPathfinder.firstSighting(viewer, speed, ...)`, determinista por
semilla:

1. **Punto de paso W**: una celda de tierra caminable a 1–3 km del
   espectador (preferida a 2 km, y mejor si es de un corredor, porque se
   ve de lejos y es donde camina cómodo).
2. **Aparición S**: un Dijkstra desde W (los costos son simétricos) busca
   una celda a la que el camino mida `speed × 10–20 min` (lo más cerca de
   15 min) y que quede a ≥ 4 km del espectador: aparece bajo el
   horizonte y entra caminando (nada aparece de golpe).
3. **Salida X**: desde W sigue hasta una celda a 5–7 km del espectador,
   lo más lejos posible de S, para que se vaya en vez de volver.
4. Devuelve la ruta S → W → X y `sightingDistance`, el largo del camino
   hasta W. Con la velocidad por defecto (3 u/s; con 1 u ≈ 9 m, un
   gigante de ~300 m camina así) llega a W en 10–20 min.

Si el jugador viaja, fase 5 llama a `approach(desde, espectador, speed)`:
ruta desde donde está el colosal hasta un punto a 1–3 km del jugador.
Después de esa primera vez vuelve a su ruta normal, con `findPath`.

## 5. Rendimiento y coop

- Armar el mapa: ~1 s en un isolate, una vez por semilla; ~0,5 MB.
- Buscar: milisegundos y solo cuando cambia el plan, nunca por cuadro.
- Coop: todo sale de la semilla; solo se comparte la pose del colosal
  y las bases (zonas extra).

## 6. Criterios de aceptación (tests)

- Mismo mapa con la misma semilla (byte a byte).
- Ningún paso de una ruta cae en agua, en zona protegida ni pasa la
  pendiente máxima (muestreado cada media celda).
- Una zona extra (una base) desvía la ruta.
- Corredor por continente según §2 (5 semillas).
- `firstSighting` desde el inicio: W a 1–3 km, S a ≥ 4 km, llegada a W
  en 10–20 min a 3 u/s (5 semillas). Medido: aparece a 4,0–4,3 km,
  pasa a ~2 km entre los 14 y los 17 min, y se calcula en 3–18 ms.
  `approach` también da una ruta caminable.
- El colosal de mar solo pisa agua honda.

## 7. El colosal que camina: la tortuga del continente de inicio

Estado: **Aprobado** (2026-12-06, «ver los gigantes», `mundo_vivo.md`
§18.1). Es lo mínimo visible: uno por planeta, de tierra, en el
continente de inicio. El pueblo en el lomo y la base sobre él vienen
después (§8).

### 7.1 Tamaño y paso

- **Una tortuga de montaña**: caparazón de ~200 u de alto (desde §9.4,
  ×1,25: ~250 u) (el planeta
  tiene montañas de hasta 200 u), ~330 u de largo y ~240 u de ancho;
  patas de ~75 u; cuello y cabeza adelante, a ~95 u del suelo. A 2 km,
  la caída del horizonte es de ~160 u: desde el suelo asoma el lomo, como
  una loma que se mueve; desde una loma o volando se ve entera.
- Va a **3 u/s** (`colosales.md` §4) y su ruta es la de
  `firstSighting` desde donde está el jugador al cargar el mundo:
  aparece a ≥ 4 km, pasa a 1–3 km entre los 10 y los 20 min y se va a
  5–7 km. Al terminar la ruta sigue con `findPath` hasta un punto al azar
  (determinista) de un corredor de su continente, y así siempre.
- `ColossusGait.land(200)` (pendiente máxima 0,3).
- **Paso lento y pesado** (Dart puro, `ColossusWalker`): ciclo de 20 s
  con una pata a la vez (secuencia lateral: trasera izquierda, delantera
  izquierda, trasera derecha, delantera derecha). Cada pata vuela 1/4 del
  ciclo (5 s), sube ~12 u y avanza ~60 u. **El pie apoyado no se
  desliza**: queda clavado en el suelo hasta que le toca levantarse
  (IK de dos huesos, la rodilla hacia afuera, como una tortuga). Al
  apoyarse baja el cuerpo un poco (~1,5 u) con resorte y la cabeza se
  mece con el paso; la cola sigue con retraso.
- El cuerpo va a la altura del suelo bajo él (promedio de las cuatro
  pisadas) y se inclina con la pendiente (de las pisadas). Gira despacio
  hacia el rumbo de la ruta (≤ 0,04 rad/s), nunca de golpe.
- Todo a paso fijo de 1/30 s (un solo cuerpo: < 0,05 ms por paso).

### 7.2 Cómo se ve (≤ 6 llamadas de dibujo en total)

- **Cerca** (< 1000 u): una malla con *skinning* detallada (caparazón
  de placas facetadas con bordes, musgo y pasto arriba, piel con
  arrugas, garras), con sombra. Una llamada (y su pase de sombra).
- **Lejos** (1000–3800 u): la misma silueta de bajo detalle (~10 % de
  los triángulos), **sin sombra**, con las mismas articulaciones: sigue
  caminando de lejos. Una llamada.
- **Sin saltos**: entre 1000 y 1200 u se funden (las dos con alfa; dos
  llamadas solo mientras dura). Lejos se desvanece entre 3500 y 3800 u
  (antes del plano lejano de 4000 u) y aparece igual al acercarse.
- **Polvo al pisar**: cada pisada levanta una nube (14 bolas que crecen,
  suben y se desvanecen en ~4 s), una tanda instanciada (1 llamada). Solo
  si la pisada está a < 1500 u.
- Total: ≤ 2 mallas + 1 polvo = **≤ 3 llamadas** (la sombra del de
  cielo la dibujan los materiales del suelo, §12.3), y casi
  siempre 1 (de lejos). CPU: el paso del cuerpo, < 0,05 ms.
- Fuera del reflejo del agua (capa de las criaturas, como ellas).

### 7.3 La fauna se espanta

- Cada pisada asusta a la fauna de caza (`AnimalAgent.panic`) que esté a
  < 160 u: huye hacia el otro lado con un retraso de 0,1–0,6 s.
- Pendiente: que también tumbe árboles y espante a las criaturas del
  Códice (§18.1).

### 7.4 Coop y guardado

- Todo sale de la semilla y del punto de partida; hoy no se guarda (al
  volver a entrar, vuelve a pasar a la vista en 10–20 min). Pendiente
  con el pueblo: guardar la distancia recorrida y compartir la pose en el
  coop (solo el anfitrión la calcula).

### 7.5 Pruebas

- La ruta del colosal de 200 u desde el inicio existe y pasa a 1–3 km en
  10–20 min (las semillas de §6).
- Ningún pie apoyado se mueve mientras está apoyado (< 0,01 u).
- Hay una pisada por pata en cada ciclo de 20 s y nunca dos patas en el
  aire a la vez.
- El cuerpo avanza a 3 u/s por la ruta y no gira más rápido que su tope.
- Las mallas: cerca entre 4000 y 20 000 triángulos, lejos < 2000, las
  dos con las mismas articulaciones (≤ 16).

## 8. Lo que sigue (Borrador)

- ~~Un pueblo de NPCs en el lomo~~: hecho en §10.
- ~~**Base sobre él** al domarlo~~: hecho en §11.3 (la obra del lomo).
- Tumbar árboles y arbustos a su paso, huellas en los voxels.
- ~~Choque con el jugador~~: hecho en §9.1.
- Detenerse a beber y comer; colosal de mar por la ruta oceánica.

## 9. Choque, plaza, rumbo, más colosales y pisadas

Estado: **Aprobado** (2026-12-07, pedido del dueño: «la tortuga no tiene
colisión», «que se desvíe de lo importante», «faltan colosos», «un poco
más grandes», «que tiemble un poquito, no tanto»).

### 9.1 Choque y el lomo como suelo (`ColossusCollider`)

- **Sólido**: a ≤ 1500 u (× su escala) del viajero, el colosal pone sus
  formas en los obstáculos del mundo (`SceneryObstacles`, las mismas de
  rocas y árboles), cada cuadro con su pose:
  - el caparazón: tres elipsoides (medio, adelante y atrás) a la altura
    del borde, **más bajos que el lomo**: empujan de costado y nunca a
    quien camina arriba;
  - muslo y pierna de cada pata, cuello, cabeza y cola: cápsulas.
  Lejos se quitan. Unas 15 formas: el choque cuesta lo mismo que una
  roca más.
- **El lomo es suelo**: hasta el 92 % del radio del caparazón, la cúpula
  (0,3 u sobre lo dibujado) es piso. Más afuera es pared: se resbala y
  se cae.
  - `FlightWorld.surfaceRadius` le pregunta al lomo (`PlanetFlightWorld.
    deck`) **solo mientras el viajero va encima** (dentro del lomo y a
    no más de 4 u por debajo de él). Así, quien camina bajo la panza o
    al lado no «sube» de golpe.
  - Quien va parado en el lomo (≤ 3 u sobre él) **se mueve con el
    colosal** (avance y giro), sin resbalar.
  - Se llega volando (el ave aterriza en el lomo como en el suelo).
- **La cámara choca con el caparazón** (2026-12-13; el dueño: «al
  bajarme del lomo la cámara atraviesa el cuerpo y se ve por dentro»).
  El lomo solo es suelo mientras vas encima, y los elipsoides del
  choque quedan bajo el borde. Así, abajo, la cámara no veía nada
  sólido arriba del borde. Ahora, mientras el colosal es sólido (≤ 1500
  u), su caparazón está en `PlanetFlightWorld.cameraSolids`
  (`ColossusCollider.insideShell`: bajo el lomo dibujado y sobre 0,2 ×
  el borde). La cámara de 3.ª persona se acerca al viajero hasta el
  borde del caparazón, como con una roca. Test: `titan_camera_test`.
- **La plaza** (solo la tortuga): lo alto del caparazón queda **plano**
  hasta el 55 % de su radio, a 182 u (× 1,25 = 228 u). Es una elipse de
  ~84 × 116 u, con losas claras y un borde de piedras. Es donde nace el
  pueblo o la base (§8): cabe una base entera (radio ≤ 40 u,
  `construccion.md` §4).
- Sin cambiar la física: es la misma pregunta de suelo de siempre, con
  un piso más alto en ese lugar.

### 9.2 Rumbo: se desvía de lo importante (`ColossusSteer`)

- **Cada 6 s** mira 700 u de su ruta (cada 20 u). Si va a pasar a menos
  de (radio de la zona + su medio ancho + 40 u) de algo que hay que
  cuidar, arma un **desvío**:
  - qué se cuida: santuarios, nidos, árboles gigantes, aldeas y hogares
    de legendarios (los de §1, que la ruta ya evita), y además **lo que
    construyeron los jugadores**: cada base (con su radio) y cada cosa
    puesta (fogatas, cofres, …). Las minas, cuando existan, entran igual;
  - el desvío sale de donde está, se corre de costado lo justo con
    rampas suaves (≥ 200 u), pasa y vuelve a la misma ruta. Primero por
    el lado contrario a la zona; si no se puede pisar (el mapa de costo)
    o choca con otra zona, por el otro, y luego más lejos (× 1,4). Si no
    hay por dónde, sigue (y vuelve a mirar en 6 s);
  - el cuerpo gira despacio como siempre (≤ 0,04 rad/s): el desvío es
    una ruta nueva, no un salto.
- **Determinista**: lo mismo con la misma ruta, el mismo recorrido y las
  mismas zonas. Estado serializable (`ColossusSteer.toJson`: cuándo
  mira y cuántos desvíos lleva; la ruta y el recorrido son del
  caminante). En el coop lo calcula el anfitrión (§7.4).

### 9.3 Construir en la plaza (siguiente paso)

- La plaza es plana, caminable y del tamaño de una base. Para construir
  ahí falta una **base que viaja**: su `BaseFrame` en el marco del
  caparazón (`ColossusPose`) en vez de fijo en el mundo, y sus piezas
  colgando de un nodo que sigue al colosal. Hecho en §11.3.

### 9.4 Más colosales (y un poco más grandes)

Todos de tierra, con el esqueleto de cuatro patas de §7 a su escala
(medidas, paso, rebote y malla crecen igual):

| Especie | Escala | Alto | Caparazón | Encima | Dónde |
|---|---|---|---|---|---|
| **Tortuga de montaña** | 1,25 | ~250 u | cúpula de placas, musgo | pasto, rocas y la **plaza** | continente de inicio, pasa a la vista (§7) |
| **Guardaescarcha** | 1,15 | ~205 u | bajo y ancho, gris azulado | nieve y agujas de cristal de hielo | el corredor más largo de otro continente |
| **Arboleda andante** | 1,1 | ~230 u | alto, de corteza | un bosquecito de pinos | el siguiente corredor más largo, de otro continente |

- Uno por continente (el de inicio para la tortuga). Cada uno sale de
  una punta de su corredor hacia la otra y después sigue con rutas
  nuevas (§7.1). Semilla 42: Guardaescarcha (ruta de ~7,9 km) y
  Arboleda andante (~5,8 km).
- La marcha es la de su alto (`ColossusGait.land`, pendiente 0,3).
- Malla: 4100–4600 triángulos cerca y ~620 lejos cada uno. Se dibuja
  como §7.2 (LOD cerca y lejos con fundido, nada a > 3800 u), así que
  solo cuesta el que está a la vista.

### 9.5 Pisadas: temblor y sonido

- **Temblor de cámara** por cercanía, suave: a ≤ 120 u (× escala) de la
  pisada, hasta 0,006 rad de cabeceo y menos de giro; baja con el
  cuadrado de la distancia y es nada desde 900 u. Dura ~0,6 s y se
  apaga solo (la sacudida de la cámara, `cameraKick`). En 3.ª persona,
  la mitad.
- **Sonido**: el ¡pum! lo hace la música (`audio.md` §10.6,
  `GameSounds.colossusStep(distance, size)`). El controlador lo llama
  en cada pisada con la distancia al viajero y la escala (enganche
  `step`).
- El polvo y el susto de la fauna siguen como §7.2–7.3 (el radio del
  susto crece con la escala).

### 9.6 Presupuesto

- CPU: cada colosal da su paso fijo (< 0,05 ms) y, si está cerca,
  arma ~15 formas (< 0,02 ms). El rumbo mira cada 6 s (< 0,5 ms con
  cientos de cosas puestas). El lomo: una pregunta más al suelo solo
  con el viajero encima.
- GPU: igual que §7.2 por colosal a la vista; los lejanos (> 3800 u)
  no se dibujan.
- **El mapa de costo no se copia en cada tramo** (2026-12-08): copiarlo
  a un isolate cuesta ~0,7 ms en el hilo principal (medido: 661 µs, 10
  corredores). Un isolate de tramos (`ColossusPlanWorker`) vive mientras
  dure el mundo con su copia del mapa (se manda una vez, al cargar) y
  cada tramo nuevo pide solo de dónde sale, la semilla y el paso (unos
  bytes). Si el isolate no está listo, se arma como antes con
  `Isolate.run`. Prueba: arma los mismos tramos que `ColossusPlan.next`,
  responde cada pedido al suyo y, cerrado, devuelve null sin colgarse.

### 9.7 Pruebas

- La tortuga mide ~250 u; el lomo, en el mundo, sobre el suelo a la
  altura de la plaza.
- La plaza es plana, de ≥ 70 × 100 u; afuera el lomo baja, y más allá
  del 92 % no hay piso.
- Ninguna forma empuja a quien camina en el lomo; el costado del
  caparazón y las patas sí; lejos, nada.
- Quien va en el lomo se mueve con el colosal (sus coordenadas en el
  marco del cuerpo no cambian) y bajo la panza no cuenta como encima.
- Rumbo: sin nada adelante sigue; con una base en el camino, el desvío
  sale de donde está, llega adonde iba y nunca pasa más cerca que radio
  + medio ancho; determinista; si un lado no se puede pisar va por el
  otro, y encerrado no hay desvío; mira cada 6 s; JSON de ida y vuelta.
- Cada especie con su malla dentro del presupuesto; semilla 42: hay
  colosales en otros continentes, lejos uno del otro.

## 10. El pueblo del lomo (Aprobado, 2026-12-08)

Pedido del dueño: «terminar todo lo pendiente» (`mundo_vivo.md` §18.1:
«pueblos de NPCs en el lomo, su gremio y su tienda»). Solo la tortuga
tiene plaza, así que solo ella lleva pueblo.

### 10.1 Qué es

- Un **pueblo chico** en el centro de la plaza (§9.1), del tamaño de una
  aldea (~14 u de lado: las casas miden ~1 u, el viajero 0,2). Se
  llama «Lomo de …» con un nombre de su cultura. La cultura sale de la
  semilla del mundo.
- Las piezas son las de las aldeas (`VillageMeshBuilder`, `aldeas_y_liga.md`
  §10), con sus techos, ventanas que brillan de noche y la pieza de la
  plaza de su cultura en el medio:
  - **la tienda** (un puesto de trueque, con toldo) y **el gremio** (la
    casa del sabio), a 2,8 u del centro y enfrentados;
  - **8 casas** en dos anillos (4,2 y 5,6 u), mirando a la plaza.
- **Su gente** (5): el **tendero** (trueques de su cultura), la
  **maestra del gremio** (enseña las piezas y recetas de su cultura) y
  **3 vecinos** que van de su puerta a la plaza y vuelven (ciclo de 40
  s: 12 s en cada lado y 8 s caminando), cada uno corrido para que no
  vayan juntos. Quietos, se mecen y miran al viajero a < 3 u.
- **E** a ≤ 1,2 u de alguien: su panel de aldeano de siempre (1–6
  eligen, Esc cierra), con su charla, su amistad y sus trueques o
  enseñanzas. Lo que se hace con ellos se guarda en `aldeas.json` como
  con cualquier aldeano (sus ids son `lomo:tortuga:N`).

### 10.2 Técnica

- Todo vive en el **marco del cuerpo** (`ColossusPose`): el pueblo es un
  nodo cuya matriz es la pose de la tortuga en cada cuadro, así las
  casas y la gente se mueven con ella sin temblar, y quien va encima lo
  lleva el lomo (§9.1).
- La malla se arma una vez, en un isolate: se arma la aldea en un
  planeta de radio 12 500 con el centro en +Y y cada vértice se pasa al
  plano de la plaza (proyección gnomónica: x = R·px/py, z = R·pz/py,
  alto = |p| − R), con el centro de la plaza en el origen. Dos mallas
  (lo sólido y las ventanas) más dos instanciadas para la gente: **≤ 4
  dibujos**, sin sombra.
- Aparece con fundido a ≤ **400 u** del viajero y se va con fundido
  (nada aparece de golpe). La gente, a ≤ 120 u, como en las aldeas.
- **Choque**: cada casa es un elipsoide parado (radio ≈ media diagonal ×
  0,9, alto = el de la casa) y la pieza de la plaza uno chico. Van con
  las formas del colosal en `obstacles`, en la misma clave, solo
  cerca del viajero (§9.1).
- Coop: el pueblo es función de la semilla y la pose de la tortuga, que
  ya es la misma para todos (§7.4). Lo de cada aldeano va con
  `aldeas.json`, como en las aldeas.

### 10.3 Pruebas

- Mismo mundo, mismo pueblo; ninguna casa se pisa con otra ni con la
  pieza del centro, y todo cae dentro de la plaza plana.
- La malla queda sobre la plaza (el zócalo apenas bajo el piso) y dentro
  de un radio de 8 u del centro.
- La gente: tendero y maestra quietos en su puerta; los vecinos
  recorren su ciclo y vuelven al mismo lugar a los 40 s.
- Los choques: chocan contra una casa, no contra el medio de una calle.

### 10.4 El campamento del lomo (estilo aprobado con imágenes, 2026-12-27)

Reemplaza a las casas de caja de §10.1 y a sus mallas y choques de §10.2.
Es `TownHouses.titanCamp` (`campamento_lomo`, 11 × 5 celdas, 186 piezas):
plataformas de madera sobre pilotes a tres alturas, un puente, un refugio,
una casa de troncos y una vigía con techo de paja, hecho con piezas del
jugador (`aldeas_y_liga.md` §17).

- **En el centro de la plaza**, en el marco del cuerpo: se mueve con el
  titán sin temblar. Pocas mallas unidas (3 de lo sólido y 1 de los faroles,
  que de noche brillan) y 2 de la gente; lo sólido da sombra, si no parecía
  flotar. Mismo fundido de §10.2.
- **Se sube**: pisos, escaleras, golpe de cabeza y lluvia salen de las
  piezas (`WalkSurfaces`), como en las obras. En el campamento el titán
  lleva al viajero hasta 5,5 u sobre la plaza (afuera, 3).
- **Choques por pieza**, calculados una vez y llevados por la pose; los
  vanos de sus puertas no llevan hoja y quedan libres.
- **La gente**: el tendero en la plataforma baja, junto al refugio; la
  maestra en la alta; tres vecinos van y vienen por la plaza, al frente.
- La cámara no se mete en los techos.

### 10.5 El claro del lomo, vivo (pedido del dueño, 2026-12-31)

«Se ven como un descampado en medio; si hay algo en el titán, que sea con el
contexto del titán». El claro mide unas 80 × 115 u de radio y el campamento 8:
todo alrededor era piso liso. `ColossusYard` (`Data/`) arma, para **cada titán
con claro** y por semilla:

- **Piso**: las placas del caparazón a la vista, con sus juntas, y musgo que las
  va tapando. Verde de prado; nieve, arena o azul verdoso según la especie.
- **Cuernos del propio titán** que asoman de a pares y se arquean hacia adentro,
  con las placas levantadas donde salen. Son sólidos.
- **Monte**: los mismos árboles del mundo, los que le van a cada especie, en
  grupos; matas, flores y piedras (cristales en el de hielo, coral en los de mar).
- **Pasto** que se mece, y en el pueblo un sendero de la escalera a la piedra.
- **Con pueblo** (la tortuga): cinco carpas de cuero sobre costillas, tres huertas
  de verdad (`granja.md` §4.8), secaderos, el fuego del medio, bultos amarrados y sogas con faroles y
  banderines de cuerno a cuerno.

No crece nada a menos de 4 u de la piedra ni a 11 u del centro de la obra del
jugador (árboles, a 20). Lo sólido se suma a `Collider.Props`. Se arma en otro
hilo la primera vez que el titán está a menos de 1 400 u; el piso se ve desde
ahí, el monte desde 900 u y el pasto desde 230 u, y todo sale del suelo con
fundido. Tope: 300 000 triángulos sin pasto y 900 000 de pasto, repetidos en la
placa. `ClaroTest.cs`: misma semilla, mismo claro; todo dentro; la piedra libre.

## 11. Los titanes: verlos, domarlos, vivir encima y guiarlos (Aprobado, 2026-12-08)

Pedido del dueño (2026-12-08), que cuenta como aprobado: «los demás
titanes, que existan, caminen y se vean pronto», «un camino para hacerlo
tuyo, sin grindeo», «caminar y construir encima de cualquiera, la base
viaja con él, también en coop» y «dirigirlo (adónde va, parar) sin que
sea rápido ni rompa el terreno». «Titán» es como el juego los llama
ante el jugador; en el código siguen siendo `Colossus*`.

### 11.1 Los tres caminan, y se ven pronto

- **Siempre están los tres** de §9.4 (tortuga, Guardaescarcha y
  Arboleda andante). Los de otros continentes van como en §9.4; si no
  hay corredores suficientes en otros continentes, el que falta usa el
  siguiente corredor más largo de cualquier continente (también el de
  inicio) y, si ya se usó, lo camina al revés (de b hacia a). Si no hay
  ningún corredor, no hay más titanes (como antes).
- **A la vista pronto en cada continente**: cada 10 s se mira en qué
  continente está el viajero (la celda del mapa bajo él). Si ahí camina
  un titán salvaje que **todavía no vio** (nunca estuvo a ≤ 3800 u del
  viajero), su ruta pasa a ser `approach` desde donde está hacia el
  viajero: pasa a 1–3 km de él y después sigue su camino (`next`).
  - Mientras está a > 4500 u del viajero (fuera de la vista: no se
    dibuja desde 3800 u) camina al doble (6 u/s), así llega pronto sin
    que nadie lo vea apurarse. Cerca, 3 u/s como siempre.
  - Queda **visto** en cuanto está a ≤ 3800 u del viajero (se guarda,
    §11.5): un titán visto no vuelve a buscarlo.
  - La tortuga del continente de inicio sigue con `firstSighting` (§4).

### 11.2 Domarlo: el rito del lomo

- Cada titán lleva en el lomo una **piedra del lomo**: un menhir de ~3,5
  u con runas, adelante de su plaza (§11.3), mirando hacia la cabeza.
  Salvaje, las runas son de un azul tenue; domado, doradas.
- **E** a ≤ 2 u de la piedra (salvaje): empieza la **calma**, 8 s. El
  titán frena (§11.4: se para con las cuatro patas en el suelo) y baja la
  cabeza. Si el viajero se aleja a > 4 u de la piedra o baja del lomo, la
  calma se corta («Se te escapó la calma») y el titán sigue. Al llegar a
  8 s queda **domado** por la sala: «La Tortuga de montaña es tuya».
- **Sin grindeo** (`mundo_vivo.md` §9): no pide objetos, nivel ni
  repetir. Lo único que pide es **llegar ahí**: un lomo a ~200–250 u de
  alto que camina, o sea, una montura que vuele y aterrizar en él. Es
  una vez por titán y no se pierde nunca (ni al morir ni al salir).
- Domado, sigue parado hasta que alguien lo guíe (§11.4).

### 11.3 Vivir y construir encima

- **Los tres tienen plaza**: la tortuga la de §9.1 (55 %); la
  Guardaescarcha, un **claro de nieve** (45 %, losas claras azuladas); la
  Arboleda, un **claro del bosque** (45 %, losas de tierra). Las agujas
  de hielo y los pinos quedan fuera del claro. El pueblo del lomo (§10)
  sigue siendo solo de la tortuga.
- **Caminar encima** vale para los tres (es el lomo de §9.1: piso hasta
  el 92 % del radio, quien va parado se mueve con él).
- **La obra del lomo**: al domarlo nace una **obra que viaja** (una base
  de `construccion.md`, «Lomo de …»). Su marco es el del cuerpo del
  titán (`ColossusPose`): centro en la plaza, arriba el del cuerpo, x a
  la derecha y z hacia la cabeza. En la tortuga, el centro va 40 % de la
  plaza hacia atrás (detrás del pueblo); en los otros, al centro.
  - Se construye igual que en el suelo, con el titán parado o caminando
    (la grilla se mueve con él, como uno).
  - Solo dentro de la plaza (lo plano): «Fuera del claro del lomo». En la
    tortuga, nada a < 10 u del centro del pueblo; en todos, nada a < 3 u
    de la piedra.
  - No se borra al quedar vacía (es la plaza del titán).
  - Lo del campamento (fogata, cofre, cama…) **no** se pone sobre un
    titán: no viajaría con él. Ahí se construye con el martillo.
  - El rumbo (§9.2) no esquiva su propia obra.
- **Técnica**: el marco de la obra se recalcula cada cuadro con la pose
  del titán. Las piezas se dibujan en su propia capa colgada de un nodo
  cuya matriz es ese marco (se arman una vez en el marco local, nunca se
  reescriben al caminar); lo que choca se arma una vez en el marco local y
  se pasa al mundo cada cuadro; los pisos y la grilla del martillo ya
  preguntan al marco. Nada tiembla porque el lomo lleva al viajero
  (§9.1) con la misma pose.

### 11.4 Guiarlo (domado)

- **E** a ≤ 2 u de la piedra (domado): el panel del titán, con su estado
  («Parada», «Va hacia el noreste · 2,1 km», «Pasea a su aire»):
  1. **Ir hacia donde miras**: un punto a 2,5 km del titán en la
     dirección (horizontal) de la cámara; la celda caminable más cercana
     a ≤ 600 u de ahí; ruta por el mapa de costo (§3: pendiente, agua y
     zonas protegidas) y el rumbo de §9.2. Al llegar, se para. Si no hay
     camino: «No encuentra camino por ahí».
  2. **Parar / Seguir**: frena despacio (~15 s) y se para **al terminar
     el paso**, con las cuatro patas en el suelo. Seguir retoma la orden.
  3. **Pasear a su aire**: vuelve a sus rutas por su continente (§7.1).
  Esc o E cierran; el panel se cierra solo a > 6 u de la piedra.
- **Domados, por todo el planeta** (dueño, 2026-12-14: «los titanes
  pudieran atravesar todo el planeta, pero cuando ya están domesticados;
  si no, mantenerse adentro de un continente»):
  - **Tierra**: con «ir» usa `ColossusGait.tamed`, que además pisa el
    agua de mar honda, cara (×6 por u; bajíos ×1,5, sin mirar la
    pendiente del fondo): prefiere tierra y puentes de bajío y cruza el
    mar solo cuando hace falta. Al cruzar **nada medio hundido**, como un
    elefante: con más de 3 u de agua se va hundiendo (del todo a 18 u, nada desde
    10 u; las patas pasan por el lecho, bajo el agua) hasta el fondo virtual de
    `ColossusWalker.swimFloor`, con el
    agua al 85 % del alto del borde del lomo (las patas, bajo el agua; la
    cubierta y la aldea, por encima; quien va arriba no se moja), sin pisadas (ni polvo ni
    temblor) y **a la mitad del paso** (`swimPace` 0,5, entra y sale del
    agua en ~4 s). Pasear sigue siendo por su continente.
  - **Mar**: salvajes o domados van por cualquier mar; «ir» busca con
    una holgura de 4 × 600 u (entre la costa y el agua honda puede haber
    un bajío ancho): llega a cualquier costa del océano.
  - **Cielo**: va en línea recta a cualquier punto del planeta, a su
    altura (§12.3).
  - **Salvajes**: sin cambios, cada uno en su continente (sus rutas van
    entre celdas de su corredor, sin agua honda) o en su mar.
  - «Ir» corre un A* que termina en la primera celda pisable a la
    holgura del punto (`findPathNear`): un bolsón de agua encerrado
    junto al destino no lo engaña.
  - Foto: `--foto-titanes <dir> --foto-titan-cruza`: la tortuga, domada,
    a mitad del tramo de agua honda más largo de un «ir» a otro
    continente; en el lomo mirando la aldea, de lejos, entera, de perfil y
    desde el borde.
- **Nunca rápido**: domado va a 3 u/s y gira ≤ 0,04 rad/s como siempre.
  **No rompe el terreno**: no pica voxels ni deja surcos; esquiva lo que
  hay que cuidar (§9.2).
- `ColossusWalker.hold`: con la orden de parar, elige el primer cuarto
  de ciclo (fin de un paso, `stride·escala/4`) a ≥ 10 u y frena para
  llegar justo ahí; al llegar queda quieto (velocidad 0) y ningún pie
  queda en el aire.

- **Evolutivo futuro, no ahora** (idea del dueño, 2026-12-14): un
  titán **buceador**. Antes de sumergirse se forma de a poco sobre el
  lomo una burbuja de oxígeno, no sólida, que guarda a la aldea y a
  quien esté adentro; al salir a la superficie la burbuja se desvanece.
  Requiere océanos muy profundos.

### 11.5 Guardado y coop

- `mundos/<semilla>/titanes.json` (lo escribe quien juega solo o el
  anfitrión): por especie, `visto`, `domado`, la orden (`parado`, `ir`,
  `pasear`), el destino de `ir`, y si está domado, dónde está (dirección)
  y su rumbo. Al volver a entrar, un titán domado aparece donde quedó,
  parado o siguiendo su orden; los salvajes vuelven a planear (§7.4).
- La obra del lomo va en `bases.json` como cualquier obra, con `lomo`
  (la especie) y su marco en el cuerpo del titán.
- **Coop**: el anfitrión simula los titanes. Cuando un titán cambia de
  ruta manda la ruta (`t9ruta`: puntos, especie, de dónde arranca); cada
  2 s manda `t9pose` (recorrido, parado o no, domado). El invitado no
  planea: sigue las mismas rutas y corrige su recorrido sin saltos
  (hasta ±30 % de rapidez; si se desfasa > 300 u, salta solo si el titán
  está a > 3800 u, si no, sigue corrigiendo). Calmar y las órdenes de un
  invitado son pedidos al anfitrión (`t9pedido`); al entrar recibe todo
  (`t9mundo`). La obra del lomo va por los cambios de la construcción
  (§12 de `construccion.md`), así todos ven y construyen la misma.

### 11.6 Presupuesto

- La piedra: 2 dibujos por titán (piedra y runas) a ≤ 1500 u, sin
  sombra; lejos no se dibuja.
- La obra del lomo: las llamadas de su capa (una por tipo de pieza
  usado, como las bases), solo a ≤ 1500 u; mover el nodo no cuesta.
  Pasar lo que choca al mundo: < 0,05 ms con 300 piezas.
- Planear «ir» o `approach`: en el isolate de los tramos (§9.6), nunca
  en el hilo principal.

### 11.7 Pruebas

- Semilla 42 y 4 semillas más: siempre tres titanes con rutas; si faltan
  corredores, uno camina al revés.
- Visto y `approach`: un titán no visto en el continente del viajero
  recibe una ruta que pasa a 1–3 km de él; ya visto, no.
- `hold`: frena, se para en un fin de paso, ninguna pata en el aire y
  velocidad 0; seguir arranca de nuevo.
- La calma: llega a domado a los 8 s a ≤ 4 u; se corta al alejarse;
  JSON de ida y vuelta del estado de los titanes.
- «Ir hacia donde miras»: la ruta termina a ≤ 600 u del punto pedido,
  caminable.
- Plazas: las tres planas y caminables; ninguna aguja ni pino dentro.
- La obra del lomo: su marco sigue la pose (una pieza puesta queda en el
  mismo lugar del cuerpo tras caminar), los choques transformados
  coinciden con los armados en el mundo, y la guarda rechaza piezas
  fuera del claro, junto al pueblo y junto a la piedra.

### 11.8 Encontrarlos y probarlos (2026-12-08)

Pedido para probar en release: «volé un rato y no encontré ninguno».

- **Brújula**: cada titán a ≤ 3 km del viajero aparece en la brújula
  con su nombre (como el claro de práctica: más allá del borde del radar,
  pegado al borde en su dirección). Sirve también al dueño para
  encontrarlo.
- **F11, solo con `--prueba`**: lleva al viajero junto al titán más
  cercano, a ~60 u de su costado derecho, mirándolo:
  - montado, en el aire a la altura del lomo + 30 u (el ave sigue
    volando, girada hacia él);
  - a pie, en el suelo junto a él (como el viaje rápido: sin caída), con
    el ave al lado.
  Otra vez F11 pasa al siguiente (desde §12, por los tres reinos y sin
  repetir: §12.6, §12.6.1). Sin `--prueba` la tecla no hace nada.

#### 11.8.1 Pistas para encontrarlos jugando (dueño, v0.4.0)

«¿Y el titán acuático? No lo he visto, no sé qué tengo que hacer.» Sin
`--prueba` los de mar viven en mares hondos lejanos, la brújula solo
marcaba a ≤ 3 km y F11 no anda: no había cómo encontrarlos.

- **La brújula ya no los marca** (dueño, 2026-12-09, `mapa_y_marcas.md`
  §2: «que no se marque nada… vos marcas, no el juego»). Antes salían a
  ≤ 3 km (tierra) o ≤ 9 km (mar y cielo), y el conocido de cada reino a
  cualquier distancia. Ahora se descubren **mirando**: con el catalejo
  se ven de lejos y se marcan con un haz. `TitanHints.marked` queda sin
  uso.
- **Rumores en las aldeas**: al llegar a una aldea (a ≤ 600 u de su
  centro), los aldeanos hablan del titán más cercano **no visto** de cada
  reino que todavía no era rumor: queda rumoreado (se guarda con el libro
  de titanes, `rumor` en su JSON, y va por la sala como lo demás) y sale
  un aviso con la distancia en metros reales (1 u ≈ 8,5 m) y hacia
  dónde (el norte del mapa), p. ej. «En la aldea hablan de titanes: una
  Isla viva nada en el mar a unos 14 km al norte y una Manta de nubes
  vuela sobre las nubes a unos 9 km al sureste.». Una vez por titán.
  Hasta el 2026-12-09 el aviso pasaba unidades como si fueran metros
  (todo parecía 8,5 veces más cerca).
- **Primera pasada del de mar**: el primer titán de mar empieza en el
  mar hondo más cercano al inicio (antes: uno al azar). Si queda a
  ≤ 12 km, el «que lo vea pronto» (§12.4, cada 10 s) lo trae nadando
  hacia la costa más cercana al viajero, como el del cielo que pasa por
  encima del inicio. Los otros dos siguen lejos uno del otro.
- Pruebas: hacia dónde queda (norte = +Y), a quién toca el rumor (el
  más cercano no visto ni rumoreado de cada reino), el `rumor` del libro
  de ida y vuelta en JSON y que el primero de mar salga en el agua honda
  más cercana al inicio.
- Queda para después: una página de titanes en el Códice (la J) con
  todos los vistos y rumoreados; hoy el Códice es el libro de criaturas.

## 12. Titanes en todo el planeta: tierra, mar y cielo (Aprobado, 2026-12-08)

Corrección del dueño (2026-12-08), que cuenta como aprobada: «tienen que
salir en todo el mundo, uno por continente por decirte algo, y tienen
que ser tanto voladores, acuáticos como terrestres». Todo §11 vale para
todos: se ven pronto, se doman con el rito, se camina y se construye
encima y se guían.

### 12.1 Cuántos y dónde

- **Tierra**: uno por cada continente con corredor (§2; 10–11 por
  planeta). El del continente de inicio es la tortuga (§7); los demás
  rotan las especies de tierra según el continente.
- **Mar**: 3, en mares hondos lejos uno del otro (el punto más lejano de
  los ya puestos, determinista). Van por agua honda (`ColossusGait.ocean`).
- **Cielo**: 3, repartidos sobre el planeta (lejos uno del otro). Vuelan
  en línea por el gran círculo, por encima de todo: no esquivan nada
  porque no pisan nada.
- Cada titán tiene un **id** propio (`especie@n`; la tortuga de inicio,
  `tortuga`): guardado, coop, su obra del lomo y su choque van por id.

### 12.2 Las especies (originales, siluetas distintas)

| Reino | Especie | Silueta |
|---|---|---|
| Tierra | Tortuga de montaña | cúpula de placas con musgo (§7) |
| Tierra | Guardaescarcha | baja y ancha, agujas de hielo (§9.4) |
| Tierra | Arboleda andante | alta, bosquecito de pinos (§9.4) |
| Tierra | Cresta de piedra | larga y angosta, una fila de lajas de roca a lo largo del lomo |
| Tierra | Duna andante | muy baja y ancha, color arena, matas secas |
| Mar | Isla nadadora | caparazón ancho y chato que asoma como una isla: plaza de pasto (no losas grises), matas también en la plaza, rocas y un árbol de cada tres; aletas |
| Mar | Caracola errante | caparazón en cono alto que asoma como un peñón; aletas |
| Cielo | Manta de nubes | lomo angosto y bajo (plaza de ~110 × 145 u) entre aletas enormes que al batir suben por encima del lomo (se ven desde la plaza a los costados), cabeza adelante, cresta dorsal, placas oscuras con manchas claras y panza oscura (a contraluz se recorta) |
| Cielo | Ballena de viento | larga y alta, lomo central, aletas medianas, cola larga, el mismo dibujo |

- Todos usan el mismo esqueleto de 12 articulaciones (§7.2: una malla con
  *skinning*, cerca y lejos con fundido). Los de mar y cielo llevan
  **aletas** (paletas chatas) en vez de patas con pie.
- El caparazón puede ser cúpula o cono (`cone`, 0–1). Todos tienen plaza.

### 12.3 Cómo se mueven

- **Mar**: nadan a 3,9 u/s (1,3 × el paso de tierra: nítidamente más
  rápidos que uno de tierra nadando, que va a 1,5) por su ruta. El agua les llega justo bajo la
  plaza (5 u debajo): asoma el lomo como una isla, y quien llega nadando
  sube por la pendiente del lomo (el lomo es piso hasta 4 u bajo él,
  §9.1). Aletas que reman despacio (ciclo de 10 s) y un vaivén suave.
- **Cielo** (dueño, 2026-12-08: «tiene que estar bien arriba, por encima
  de la primera capa del mar de nubes; siempre arriba, y cuando pase, que
  haga una gran sombra»): vuelan a 3 u/s **siempre por encima de la capa
  de nubes**. La capa va de 50 a 170 u sobre el mar (`CloudField`; el
  40–70 de `clouds.md` §2 quedó viejo). El suelo del cuerpo va a 450 u
  sobre el mar (~280 u sobre las nubes: a 190 u se veía bajo y a través
  de las nubes, prueba 2026-12-08), o a ≥ 120 u sobre el suelo donde las
  montañas pasan de la capa. Sube antes de una loma (mira 300 u adelante). Aletas que baten
  (ciclo de 14 s). Al girar se inclina poco (≤ 3,4°) y despacio: con más
  el lomo se volcaba y el horizonte parecía saltar.
  - Desde el suelo se ve **sólido y oscuro** contra el cielo cuando no lo
    tapa una nube: la neblina baja con la altura y mirando hacia arriba
    (`lighting.md`, «Neblina que baja con la altura», 2026-12-09); antes
    la neblina pareja lo dejaba gris pálido a 500 u. El cambio de malla cercana a lejana no deja el cuerpo a medias:
    primero aparece la lejana sobre la cercana opaca y después se va la
    cercana.
  - Para llegar hay que subir con el ave por encima de las nubes (nivel de
    alas 5, sin techo, `flight.md` §4): le da sentido a subir de nivel.
  - La obra y el rito van igual ahí arriba. Quien cae del lomo, cae libre
    y el ave lo recoge (`mount.md` §6).
- **Gran sombra**: el del cielo más cercano a la cámara deja en el suelo
  una sombra **como la de una nube grande**, más grande que él (radio
  (ancho + 150) × escala × 1,2, 1,25 veces más larga por el rumbo;
  ~400–500 u).
  - **La dibujan los materiales del suelo** (terreno, pasto, piedras,
    árboles e impostores, y el agua: mar, ríos y lagos, `water.md` §18;
    `TitanGroundShadow` en sus `.fmat`), sumada a
    la sombra de las nubes (`max` de las dos): baja el sol igual que
    bajo una nube, con el tono frío del cel, y el pasto y las piedras
    también la reciben. Antes era una malla transparente 6 u sobre el
    terreno: desde los ojos del viajero (a ~1,8 u) quedaba siempre por
    encima y de espaldas, así que **a pie no se veía**. Lo que el dueño
    veía era la sombra del motor del cuerpo (abajo).
  - **Núcleo oscuro y borde suave, como la de una nube**: elipse con
    `smoothstep(0; 0,36; 1 − ρ²)` (ρ de 0 a 1): llena hasta el 80 % del
    radio y se funde en el último 20 %. Sin aletas ni escalones. Antes era
    `(1 − ρ²)^1,25`, sin núcleo ni borde (al 80 % ya solo 0,28): sobre
    ~950 u de degradé el ojo no la leía (2026-12-19, prueba en rojo: la
    mancha llegaba al material, pero el suelo quedaba solo ~9 % más
    oscuro).
  - **Tapa también el cielo**: un cuerpo de ese tamaño a ~500 u tapa buena
    parte del cielo, así que en la mancha baja además la luz de relleno
    del suelo (el `emissive` de cielo y rebote del terreno y el pasto,
    hasta 45 %). Solo con el sol directo, el relleno (que en la sombra
    hasta sube) dejaba el prado casi igual de claro.
  - `--sombra-titan-suave`: el perfil de antes, para fotos lado a lado.
  - `--sombra-titan-roja`: pinta la mancha de rojo puro en el suelo (sin
    depender de la luz), para ver si llega al material.
  - `--sombra-titan-vieja`: como antes (sombra del motor y sin la de los
    materiales), para comparar.
  - **Lenta y sin temblar**: su centro y su rumbo siguen al titán con
    un retardo suave de ~2 s: nada del aleteo ni del vaivén, y al girar
    rota despacio. Si el titán salta lejos (prueba, F11), se pone de una.
  - **Proyectada por el sol** (dueño, 2026-12-18: «el titán no genera
    sombra… es translúcido, deja pasar el sol»): antes iba justo debajo
    del cuerpo. Con el sol a 50° y el cuerpo a ~450 u, la mancha caía
    ~380 u más allá de donde estaba la sombra de verdad: quien veía el sol
    detrás del titán estaba al sol, con el pasto encendido. Ahora el
    centro es donde el rayo del sol que pasa por el centro del cuerpo toca
    el suelo (`TitanSunShadow.groundPoint`). El corrimiento se topa en 4 ×
    el alto del cuerpo sobre el suelo, y con el sol a menos de ~3° la
    mancha se funde (de noche no hay sol que tapar).
  - **Tapa el sol en el aire**: estando en su sombra, los rayos de sol en
    el aire (los del motor, `godRays`, y los de entre las nubes,
    `SunShaftPass`) bajan con lo que oscurece la mancha donde está la
    cámara (hasta 100 %; con 90 % quedaba una mancha de luz en el medio
    del cuerpo, donde está el sol). El cuerpo no está en el mapa de sombras del
    motor, así que sin esto el aire entre el viajero y el titán quedaba
    iluminado y su resplandor hacia el sol se veía encima del cuerpo,
    como si lo atravesara. El disco del sol no cambia: ya lo tapa la
    profundidad del cuerpo.
  - **Sin neblina encendida delante**: estando en su sombra, el brillo
    del sol en la neblina (`sunInScatter`, el aire dorado de contraluz,
    `iluminacion.md` §3) baja con la misma sombra (hasta 0). Ese aire
    está a la sombra del titán: sin esto, de lejos (≈ 600–1000 u) el
    cuerpo, que se ve por su lado oscuro, quedaba gris claro con el
    brillo del sol encima, como un fantasma translúcido. El color de la
    neblina también se oscurece con la sombra (hasta 35 %): el aire de
    cerca está a la sombra. La densidad no cambia: lo lejano sigue
    azulado. Con el sol tapado tampoco hay destello (`lensFlare`, a 0) y
    el resplandor (`bloom`) baja hasta 60 %: el aro de cielo brillante
    alrededor del cuerpo se corría hacia el medio y dejaba una mancha de
    luz donde está el sol. Tampoco toma el color del cielo
    (`skyColorInfluence`, a 0): en esa dirección el cielo es el sol
    tapado, y también dejaba la mancha. Costo: unos números por cuadro, sin pase ni
    material nuevo. `--neblina-titan N` elige la etapa para fotos lado a
    lado (0 como antes, 1 sin brillo, 2 además sin rayos, 3 además
    neblina oscura, 4 además sin destello y con menos resplandor, 5
    además sin el color del cielo).
  - **El cuerpo no proyecta la sombra del motor** en los del cielo
    (dueño, v0.4.0: «la sombra del titán se mueve demasiado… no está
    bien»): a 450 u sobre el suelo, la del mapa de sombras salía como una
    mancha verde muy oscura, recortada con las aletas, y con el sol
    inclinado cada aleteo y vaivén se multiplicaba en el suelo. Su lomo
    tampoco recibe la sombra de las aletas (el cel por caras sigue).
  - **Se funde de lejos**: de 2200 a 3800 u de la cámara (suave), así
    nunca aparece de golpe.
  - Costo: 0 dibujos (antes 1); ~20 operaciones por píxel en los
    materiales del suelo (dos veces donde se mira la sombra dos veces),
    y 2 uniformes que se pasan solo si cambian. No oscurece las nubes
    desde arriba (eso es §12.4).
- **Parar** (§11.4): los de mar y cielo frenan en ~15 s y quedan quietos
  flotando (con su vaivén).
- Rutas: mar, `next` y `toward` con `ColossusGait.ocean` (en el isolate);
  cielo, en línea a un punto a 2–8 km (sin mapa, al instante).

### 12.3.1 Ninguno atraviesa una montaña (2027-01-01, dueño)

- **Cielo** (`ColossusFloater`): mira el suelo bajo todo su ancho, aletas y cola incluidas, y empieza a
  subir con tiempo (0,5 u por u andada, 4 u/s como mucho). Si no le alcanza, frena. De seis
  rumbos elige el que menos montaña cruza.
- **Mar**: no entra donde haya tierra a menos de 320 u; antes iba pegado a la orilla y metía medio
  cuerpo.
- **Tierra**: pasar junto a una ladera que suba más de 20 u cuesta hasta 60 veces más, los atajos no
  la rozan y las puntas de su recorrido caen donde cabe. Además alza el cuerpo sobre la loma que pisa,
  hasta el 30 % de lo que miden sus patas.
- **Medido** en dos mundos con cordilleras, cada 60 u de ruta: menos del 1,5 % de los puntos con el
  cuerpo más de 25 u dentro del suelo. Antes, más o menos 1 de cada 4, y los de mar 1 de cada 2.
- Prueba: `TitanMontanaTest`.

### 12.4 Se ven pronto (como §11.1)

**Sombra en las nubes** (el dueño la aprobó el 2026-12-08 tras ver los
pares antes/después; `clouds.md` §11): el titán del cielo más cercano (a
≤ 4 km de la cámara) oscurece las nubes que tiene debajo: una elipse
suave con la forma de su cuerpo y aletas vista desde el sol, que apaga
el 72 % del sol de esas nubes y enfría su cielo (sombra azul, no gris; el
sol dorado sigue en las demás). Penumbra que se abre con la distancia
bajo él. Va en `clouds_raymarch.frag` y en `clouds.gdshader` (la misma
cuenta): ~20 operaciones por muestra de nube, sin rayos nuevos.

El primero del cielo empieza a 400 u del inicio y le pasa **por encima**
a los ~2 min (a los 5 min no se alcanzaba a ver) (su gran sombra cruza el lugar donde empezaste), y sigue
2 km más allá. Cuando uno del cielo viene a la vista, también pasa por
encima del viajero.


Cada 10 s, el más cercano no visto de cada reino a ≤ 12 km viene hacia
el viajero: tierra, si camina en su continente; mar, si hay agua honda a
1–3 km del viajero (`approach` con el paso de mar); cielo, siempre (en
línea a 1,5–2,5 km de él). Lejos de la vista, al doble.

### 12.5 Presupuesto: lo que no se ve va barato

- A > 4500 u del viajero (y sin nadie encima), cada titán **avanza
  barato**: una vez por segundo corre por su ruta (distancia, rumbo y
  altura), sin pies, sin marcos ni choque. Al volver a < 4500 u acomoda
  los pies donde está (sin que se vea: se dibuja desde 3800 u).
- Con ~17 titanes: < 0,05 ms por cuadro los lejanos; los cercanos como
  §9.6. GPU como §7.2 por titán a la vista (LOD cerca/lejos con
  fundido, nada a > 3800 u); la sombra del cielo, en los materiales
  del suelo (§12.3).
- La malla se arma una vez por especie (en un isolate) y sirve a todos
  los de esa especie.

### 12.6 F11 de prueba (§11.8) por los tres reinos

F11 recorre los titanes por reino: el más cercano de tierra, luego el
de cielo, luego el de mar, y sigue con los siguientes.

- Montado: en el aire a ~60 u de su costado, a la altura de su lomo,
  mirándolo.
- A pie, el de tierra: en el suelo a ~60 u de su costado, mirándolo, en
  el lugar más despejado de 12 alrededor (sin copas de árboles ni agua;
  primera prueba en release: caía en un bosque cerrado o bajo el cuerpo).
- A pie, el de mar o de cielo: en su plaza junto a la piedra (a pie no se
  llega de otro modo).

### 12.6.1 Arreglos de la primera prueba en release (2026-12-08)

- **El lomo entero es pisable**: el caparazón dibujado no tiene relieve
  donde se camina (u ≤ 0,95; antes las placas subían hasta 2,5 u sobre el
  suelo del lomo y se caminaba por dentro). Quien queda dentro del
  caparazón por encima del borde sube al lomo (`above`), y los elipsoides
  de choque cubren solo el vientre, bajo el borde (antes llegaban más
  arriba y sacaban de costado a quien quedaba adentro: así se caía).
- **Se leen como animales**: la piel (patas, cuello, cabeza, cola)
  contrasta con el caparazón en cada especie (la Guardaescarcha, azul
  profundo bajo el caparazón nevado), y ojos grandes con aro claro.
- **El ave sola va con el lomo**: posada en un titán, el lomo la lleva
  como al viajero (antes el titán se iba y el ave quedaba flotando: no se
  podía volver a montar). Al abrir el panel o empezar el rito, si el ave
  está a ≤ 6 u de la piedra, se aparta 8 u del otro lado.
- **El panel habla según el reino**: tierra «Ir hacia donde miras / Por
  los valles de su continente»; mar «Nadar hacia donde miras / Por los
  mares hondos»; cielo «Volar hacia donde miras / Sobre las nubes, por
  todo el cielo».
- **F11 no repite**: rota tierra → cielo → mar y en cada reino va al más
  cercano no visitado; vuelve a empezar al pasar por todos.
- **Pasto pegado al lomo** (hundido 1,5 u en su cara).
- **Borde del lomo**: caminando no se pasa del 85 % del radio del
  caparazón (antes se salía caminando de costado y caía a la nieve); ahí
  hay un anillo de piedras bajas que avisa. De un titán solo te baja el
  salto.
- **El ave sube a buscarte**: llamada desde lo alto (p. ej. el lomo de un
  titán del cielo) entra volando a tu altura, no a ras del suelo (subía
  700 u y no llegaba). Mientras vuela sobre el lomo donde estás, el lomo
  la lleva: se posa a tu lado como en tierra firme (antes perseguía un
  punto que se le iba y no se posaba nunca, y E no montaba).
- **Lomo de los del cielo que se lee**: sin musgo claro (tapaba el dibujo:
  el lomo era un plano gris), placas azul oscuro con manchas claras,
  losas en anillos claros y oscuros con rayos y una cresta dorsal de
  aletas que asoman sobre el horizonte del lomo, adelante y atrás.
- **Polvo de las pisadas más suave** (opacidad 0,32, crece hasta ×2,4):
  de cerca hacía una pared gris semitransparente junto al cuerpo.

### 12.6.2 Lo sólido del lomo (pedido del dueño, 2026-12-09)

«Revisa bien las colisiones encima de los titanes»: en la prueba en
release se atravesaban la cresta dorsal de la Manta y las piedras del
borde de la isla.

- **Bloquea** lo que es roca, madera o cuerpo:
  - las piedras del borde;
  - las rocas;
  - las agujas de hielo;
  - el tronco de los pinos (la copa queda alta: se pasa por debajo);
  - las aletas de la cresta dorsal;
  - la piedra del lomo;
  - las aletas que baten (varias cápsulas a lo ancho de cada aleta).
- **No bloquea**: el pasto y las nubecitas pegadas al lomo de los del
  cielo.
- **Cuello y cabeza**: donde asoman sobre el lomo (en la duna y la isla
  el cuello sale por encima del borde de adelante), caminando no se
  entra en ellos. El choque solo empuja de costado y, parado encima, se
  caminaba adentro. El borde del lomo (`keepIn`) también vuelve hacia el
  centro a quien quedaría dentro del tubo del cuello o de la cabeza, con
  los radios de la malla (+8 % y 0,8 u de margen), moviéndose con ellos.
- La malla anota dónde puso cada cosa sólida (en el marco de su
  articulación), y el choque la mueve con el cuerpo.
- **Mayús+F11** (con `--prueba`): a pie en el centro del lomo del titán
  más cercano, de cualquier reino.
- **`--prueba-lomo`** (con `--prueba`): al cargar, en cada especie pone
  al viajero en el centro del lomo, con el titán andando, y lo hace
  caminar en 8 rumbos hasta el borde. En cada paso anota:
  - si hay lomo debajo;
  - la altura sobre el lomo;
  - si cruzó alguna malla sólida (aleta, cabeza, caparazón, rocas,
    árboles, cresta, borde o la piedra).

  Escribe `prueba_lomo.txt`, una línea por especie: «tortuga: 8/8
  rumbos sin caer, 0 atravesadas…». La misma cuenta corre en
  `flutter test`, y ahí cada especie debe dar 8/8 sin caer y 0
  atravesadas.

### 12.6.3 Sin temblor encima del titán (dueño, v0.4.0)

«El personaje tiembla muchísimo al estar encima de un titán. Sobre todo
en el volador». Causa: el titán se movía y llevaba a quien iba en su lomo
en el gancho del cuadro que corre **después** de la física, la cámara y
el dibujo del viajero. El lomo se dibujaba en su pose nueva y el viajero
y la cámara en la del cuadro anterior: quedaban un paso del titán atrás,
y ese paso cambia de un cuadro a otro (el cuadro dura distinto, el vaivén
sube y baja), así que temblaban contra el lomo.

- **Orden del cuadro**: los titanes (`onColossusFrame`: andar, pose,
  llevar al de encima y al ave) corren **antes** de la física de paso
  fijo. La física, la interpolación del dibujo (`_simPrev`/`_sim` con el
  mismo alfa, los dos ya llevados por el lomo), la cámara y el viajero
  ven el lomo en la misma pose con la que se dibuja.
- `--temblor-viejo`: el orden de antes (para comparar).
- **Medida** (`--prueba-temblor`, escribe `prueba_temblor.txt`): a pie y
  quieto en el centro del lomo de la tortuga, la isla y la Manta, con el
  titán andando, 4 s para asentarse y 6 s midiendo al final de cada
  cuadro el viajero dibujado y la cámara en el marco del lomo dibujado.
  Pide: el viajero respecto del lomo cambia **< 1 mm por cuadro** (paso y
  segunda diferencia, p95).
- **Medido en release (2026-12-09)**, paso del viajero respecto del lomo
  por cuadro (la cámara da lo mismo):

  | Titán | Antes (media · p95) | Ahora (media · p95) |
  |---|---|---|
  | Tortuga | 78 · 137 mm | 0,63 · 1,5 mm |
  | Isla | 107 · 150 mm | 0,71 · 1,6 mm |
  | Manta | 121 · 137 mm | 0,63 · 1,5 mm |

  Antes la segunda diferencia era el doble del paso (240–270 mm en la
  Manta): el viajero iba y venía 12–24 cm cada cuadro sobre el lomo.
- Lo que queda es la precisión de `float` a radio ~12 950: el paso de los
  números de 32 bits es ~1 mm por eje (√3 ≈ 1,7 mm en diagonal). El
  estado del viajero y el dibujo son de 32 bits, así que la media queda
  bajo 1 mm y el p95 en ese escalón: menos de medio píxel a la distancia
  de la cámara (1 px ≈ 4 mm a 3 u). Bajarlo más pediría pasar el estado y
  el dibujo a coordenadas relativas al titán (no hace falta).

### 12.6.4 Criaturas y ave firmes en el lomo (dueño, 2026-12-13)

«Las criaturas y el ave, al subirse a un titán, tiemblan o resbalan
mucho. El jugador ya se queda firme». Causas:

- La compañera solo se movía con el **paso del viajero** (`onCarried`) y
  solo si él iba en el lomo. Ese paso es el movimiento del lomo en el
  punto del viajero: lejos de él, cuando el titán gira, el lomo se mueve
  distinto (r·Δθ) y ella resbalaba. Sin el viajero encima no la llevaba
  nadie: se quedaba atrás y se caía por el caparazón.
- El piso de las criaturas (`raised`) tenía el lomo solo mientras el
  viajero iba encima (`deck`): sin él, buscaban el terreno de abajo,
  dentro del titán, y temblaban entre los dos.
- El ave sin jinete iba con el lomo, pero su **ancla** (donde se posa o
  espera) no: al posarse perseguía un punto que el lomo dejaba atrás.

Arreglo:

- Cada paso de los titanes, `WorldGame.onDecksMoved` da a las criaturas
  `deckMotion(p)`: cuánto se movió el punto del lomo bajo `p` (null si `p`
  no va parado en un lomo, hasta 2 × su tamaño + 1 u encima). Cada
  criatura afuera (compañera o no, montada no) se corre con
  `CreatureBody.carryEach`: **cada eslabón y cada pie con el movimiento
  del lomo en su punto**, y su rumbo gira con el lomo. Vaya el viajero
  encima o no.
- `PlanetFlightWorld.decks`: los lomos de los titanes cercanos (los que
  tienen sus formas sólidas puestas) son piso para las criaturas
  (`raised`), estén o no el viajero encima.
- El ancla del ave se corre con el lomo si cae en él (hasta 150 u encima,
  porque se posa bajando).
- **Prueba** (`titan_deck_creature_test`): tres criaturas de tierra
  quietas en el lomo de la tortuga mientras dobla 70°, 118 s.

  | Regla | Cuánto se mueve sobre el lomo | Temblor (2.ª dif., máx.) |
  |---|---|---|
  | Antes, con el viajero encima | ~125 u | 137–160 mm |
  | Antes, sin el viajero | 430–450 u (se queda atrás) | — |
  | Ahora | 4–18 cm en 2 min (~1 mm/s) | 3–5 mm |
  | Titán quieto (referencia) | ≤ 1 mm | — |

  Lo que queda es la criatura reacomodándose en sus patas mientras el
  lomo se mece: a ~1 mm/s no se ve.

### 12.6.5 Cuerpo y nuca sin huecos (2026-12-25)

En los titanes con caparazón del planeta (la altura del lomo cambia por
especie) el cuerpo seguía fijo a 70 u y se veía el cielo de lado a lado
entre él y el borde. Ahora sigue al borde del caparazón: su parte de arriba
llega a la cara de abajo sin asomar por el lomo. La cabeza tiene anillos
dentro del cuello, que cierran la cuña que se abría en la nuca.

**Rodillas**: cada pata son dos tubos y una bola facetada en la rodilla.
Antes era un solo tubo doblado, que al flexionar se aplastaba en la curva y
la pata se veía plana.

### 12.6.6 Uniones de cuello, patas y cola (2026-12-30, pedido del dueño)

Cada parte nace dentro del cuerpo: una última pieza (`_joins`) cierra la raíz
de cuello, patas, aletas y cola contra el torso. Va al final para no mover el
azar de las piedras y árboles del lomo. `Pruebas.exe --titanes` lo mide: antes,
1 079 uniones abiertas en 202 titanes. En los que no tienen caparazón, el lomo
sobresale del torso y se veía el cielo como un aro: una cara va del borde hasta
dentro del torso (`UnderRim`). Prueba: `TitanUnionesTest`.

### 12.6.7 Titanes ancestrales (2026-12-30, pedido del dueño)

Lo que dijo, en orden: los titanes caían en el «valle inquietante», «la ballena
no parece ballena»; «místicos, como la princesa Mononoke»; «ojos como de anime…
no»; y con la primera versión hecha, «todavía muy tiernos… tiene que ser algo
más como princesa Mononoke, más **ancestral**». **Manda lo último**: dioses
viejos del bosque, no mascotas. La película es referencia de ánimo, no de
diseño: ninguna forma se copia.

**Una sola piel** (`ColossusSkin.cs`, técnica en `criaturas.md` §4.6.1):
torso, cuello, cabeza, cola y patas son volúmenes que se funden. 3 450 cuadros
de cerca, 360 de lejos (tope por titán: 20 000 triángulos). Aletas, cola de ballena y ala de raya son hojas con
grosor (`_blade`). El lomo caminable no cambia. Lo de antes se sigue calculando
callado (`_quietly`) para gastar el mismo azar: las rocas y árboles del lomo
quedan donde estaban en cada semilla.

**Viejos** (`ColossusCharm.cs`, `ColossusOld.cs`):
- Cabeza más chica y angosta, hocico largo que baja, quijada aparte, pómulos y
  un ceño de piedra que deja el ojo hundido en una cuenca oscura.
- La cara es una máscara de hueso gastado que se pierde hacia la nuca.
- Ojos: una almendra chica y oscura con el color del titán adentro. Sin pupila,
  sin blanco, sin brillos y sin luz propia (con luz, de día se quemaban a
  blanco).
- Melena de la nuca al pecho, más larga abajo, con mechones de musgo; barba que
  nace del mentón. Cada mechón (`_lock`) es una hoja doblada que cae por su peso.
- Cuernos de raíz y colmillos (`_horn`), curvos y gastados.
- Matas de musgo y raíces finas que cuelgan de los flancos, de largo disparejo.
  En los de tierra nada pasa del suelo.
- Surcos de corteza en patas, cuello y flancos, hundidos en la malla y más
  oscuros. Dedos como raíces.
- Colores gastados (`Aged`): lo rojizo y lo rosado se van a corteza; entre el
  canal más alto y el más bajo de la piel, 0,2 como mucho.

**Místicos:** una marca fina de luz en la frente y de 3 a 7 lucecitas junto a la
cabeza, claras y tenues (luna, luciérnaga). Los vértices que brillan usan la
segunda casilla de una paleta de luz de 8 × 1: no suma llamadas de dibujo. El
musgo crece en lo que mira al cielo, menos en la cara.

**Cada especie, una silueta:**

| Especie | Qué la distingue |
|---|---|
| Caparazón | tortuga con cuatro cuernos y barba, placas grandes con musgo |
| Carga un bosque | ciervo de cornamenta ramificada con musgo y luces, melena clara hasta el pecho, prado en el lomo. Camina erguido: la cadera va 17 % más alta |
| Serpiente de montaña | dragón de cuernos largos hacia atrás, bigotes y melena |
| Excavador | jabalí que cava: dos pares de colmillos, melena oscura, manos grandes, lomo de barro seco |
| Cangrejo isla | corona de púas, barba de algas y pinzas enormes. Ya no lleva una tortuga debajo |
| Caracola | caracol de mar de pie ancho, antenas con luz. Tampoco lleva tortuga |
| Ballena | frente enorme, garganta cenicienta con surcos, cuerpo que se afina, cola en dos lóbulos y una corriente de estrellas en el costado |
| Raya | cuernitos enrollados, lunares de luz, luz en la punta de la cola |

**Genes** (`_gene`, del nombre del titán, que sale de la semilla): tamaño,
separación y altura de los ojos, largo del hocico, orejas, marca de la frente
(gota y lunas, tres puntos, espiral, sol, helecho), pelaje (liso, lunares,
franjas), ramas, cuántas luces y su tono. La misma semilla da el mismo titán en
cualquier máquina.

Se miran sin abrir el juego con `CuerposMuestra` (`WL_CUALES=titan7`) y
`tools/cuerpos.py`.

### 12.7 Pruebas

`--foto-titanes <carpeta>` (con `--prueba`): a los 25 s pasa solo por
vistas fijas (Manta: lomo mirando adelante y atrás, borde, desde 300 u,
desde abajo y su sombra desde 120 u; tortuga: lomo, borde y desde 300 u;
isla: desde 300 u y lomo), con el titán quieto, y escribe el nombre de
cada una en `estado.txt` cuando está lista (un script de afuera saca la
captura); al final, «fin».

`--foto-titan-sol <carpeta>` (§12.3): lo mismo a las 9:30 con la Manta,
con el viajero a pie en su sombra (lejos de él el suelo es la malla
lejana, que no dibuja la sombra del titán):
desde su sombra en el suelo mirando al sol (de pie y a mitad de camino del
cuerpo; el titán tapa el sol, sin halo ni rayos a través) y su sombra
proyectada de cerca, desde 220 u de alto y 380 u de costado, y a pie
(2 u) desde afuera del borde, a 1,3 radios, mirándola; y agua dentro
de la sombra vista desde donde el sol se reflejaría en ella (`water.md`
§18); con el cielo despejado. `--neblina-titan N` elige la etapa de la neblina (lado
a lado). Anota en `medidas.txt`
la altura del sol, la del titán y la sombra en la cámara.

- Caminando hacia afuera (de costado, hacia atrás, en diagonal) en la
  tortuga, la Guardaescarcha y la Manta, con el titán andando: nunca pasa
  del borde y nunca deja de estar sobre el lomo.
- Llamar al ave desde 700 u de alto: entra más alta que el viajero.

- Semilla 42 y 4 más: un titán de tierra por corredor, 3 de mar en agua
  honda (lejos uno del otro) y 3 de cielo.
- Caminar por el lomo (tortuga y Guardaescarcha, con el titán andando):
  desde el borde, de un costado, en diagonal y desde adentro del
  caparazón, a pie hasta la plaza; nunca bajo el lomo.
- Nadar: el centro va a la altura del agua que pide §12.3; ningún paso de
  su ruta pisa tierra. Volar: siempre a ≥ 120 u sobre el suelo y sobre
  las nubes en el mar.
- Barato: avanzar barato 60 s y caminar normal 60 s dejan el titán en la
  misma distancia de su ruta (±1 u).
- Mallas: cada especie dentro de 4000–20 000 triángulos cerca (las de
  aletas, sin pies ni garras, desde 3000) y < 2000 lejos.
- Ids: JSON de ida y vuelta del libro de titanes por id; la guarda de la
  obra del lomo reconoce la especie por el id.

### 12.6.8 Sin huecos, sin trabas y sin temblor (2026-12-30, dueño)

- **La panza del caparazón se cierra**: se veía el cielo entre el lomo y el cuerpo
  en las seis variantes. La malla baja hasta meterse en el cuerpo.
- **Las placas del borde no atrapan**: entre dos había un lugar para caer y ninguno
  para salir. Ahora se pasa entre ellas: chocan del ancho que tienen a media altura
  (el pie, más ancho, se pisa) y lo caminable termina por fuera (`TitanBordeTest`).
- **La cámara viaja con el lomo**, no detrás: temblaban el viajero y el ave. Se
  mide con `--prueba-temblor`.

### 12.6.9 Sin avisos de avistamiento (2026-12-30, dueño)

Los titanes ya no se anuncian ni al verlos ni por rumores: se ven, se oyen y quedan
en el Códice. Reemplaza los avisos de §11.8.1.

### 12.6.10 La criatura se queda quieta en el lomo (2027-01-01, dueño)

«No se puede quedar quieta, se iba para atrás, cuando saltaba se iba volando más para
atrás.» No era el viento: el titán se llevaba al jinete y el cuerpo de la criatura quedaba
atrás y corría a alcanzarlo sin parar; al saltar, el titán la soltaba de golpe.

- Lo que el titán mueve al jinete también mueve el cuerpo entero de su criatura.
- Por encima del lomo el titán sigue llevando: entero cerca y cada vez menos, hasta 14 u
  más arriba (`DeckGrip`). Un salto cae donde empezó; quien se va volando no siente un tirón.
- La altura de la silla cuenta: se mide desde las patas de la criatura, no desde el jinete.

`--foto-lomo`: 12 s quieta sobre una tortuga que camina a 3 u/s, se corre a lo más 0,06 u.
Prueba: `Quejas0291Test`.

### 12.6.11 Ni tiembla ni se desliza (2027-01-01, dueño)

«Encima del titán sigo temblando y las criaturas se deslizan hacia atrás.» Cuatro causas:

- **Tu criatura, sin montar, no la llevaba nadie.** El titán movía a las demás; la tuya va aparte.
  Se quedaba hasta 14 u atrás y reaparecía al lado. Ahora va con el lomo; si vuela, también
  en el aire mientras tú vayas en él.
- **Los lugares a los que va** (su llegada, su camino, su sitio) estaban quietos en el mundo: también
  van con el lomo.
- **Entre dos cosas más juntas que el cuerpo** (los postes de una casa), una lo empujaba contra la
  otra y la otra de vuelta: montado, la vista saltaba 10 a 30 cm por cuadro. Si el empujón deja
  contra algo que empuja al revés, el cuerpo queda a medio camino (`FlightPhysics.Settled`). Vale en
  todo el mundo.
- **Cada paso del titán sacudía la cámara** también a quien iba encima. Encima, ya no.

Medido con `--foto-lomo-vivo` (tortuga a 3 u/s, lo que se corre la vista por cuadro):

| | Antes | Ahora |
|---|---|---|
| Montado, entre postes | 97 mm | 2,3 mm |
| Montado, en lo abierto | sin medir | 1,8 mm |
| Criatura de tierra a tu lado, 10 s | se iba 9 u | 0,21 u |

La mano temblaba aparte: `primera_persona.md` §12.3. Prueba: `FirmeEnElLomoTest`.
