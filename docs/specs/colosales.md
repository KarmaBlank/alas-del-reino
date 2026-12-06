# Spec: Colosales — mapa de costo, corredores y rutas

Estado: **Aprobado** (2026-12-06, tareas de la noche que dejó el dueño:
«mapa de costo… corredor ancho por continente… búsqueda de ruta barata»).
Detalla `mundo_vivo.md` §18.1 («Generación del planeta» e «Inteligencia
de colosal»). La caminata, el modelo y el pueblo en el lomo son de la
fase 5 (criaturas); este spec es solo el **suelo que piensa**: Dart puro en
`lib/features/colossi/domain/`, sin motor, probado con `flutter test`.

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

- **Una tortuga de montaña**: caparazón de ~200 u de alto (el planeta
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
- Total: ≤ 2 mallas + 1 polvo + 1 sombra = **≤ 4 llamadas**, y casi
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

- Un **pueblo de NPCs en el lomo** (gremio y tienda) sobre una rejilla
  local pegada al caparazón (`mundo_vivo.md` §18.1, Técnica).
- **Base sobre él** al domarlo.
- Tumbar árboles y arbustos a su paso, huellas en los voxels.
- Choque con el jugador (pararse en el lomo, no atravesarlo).
- Detenerse a beber y comer; colosal de mar por la ruta oceánica.
