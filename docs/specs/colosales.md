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
