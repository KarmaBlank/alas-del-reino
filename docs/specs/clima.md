# Spec: Clima, lluvia, tormentas y un mar vivo

Estado: **Aprobado** (2026-12-07: el dueño pidió «empieza a ver el tema
climático»; borrador del 2026-12-05). En implementación, ver §10. Amplía `water.md`
(mar y olas), `clouds.md` (nubes y viento) y `pulido_visual.md` §2.

## 1. Qué se busca

- El agua se comporta como **líquido**: el mar tiene **olas que se forman
  y rompen en la orilla**. Con calma, el oleaje es sutil (como hoy); con
  tormenta, grande. Al entrar al mar montado en una criatura, se nota.
- Un **sistema climático**: las nubes ya se mueven con el viento; ahora
  además se cargan de agua, llueve y hay **tormentas** con rayos.
- La lluvia deja **charcos** donde el terreno junta agua, como en
  *Breath of the Wild*: no se ven llenarse en vivo, pero después de
  llover hay agua donde antes no había. Al rato se secan.
- Referencia de tono para el mar: *Horizon Forbidden West* o *Crimson
  Desert*, en versión estilizada y barata.

## 2. Clima (Dart puro, determinista)

- El estado del clima es una función de **(semilla, tiempo, lugar)**: en
  coop todos ven el mismo cielo sin mandar nada por la red.
- **Celdas de clima** grandes (~2 km), cada una con humedad, presión y
  temperatura. El viento (el que ya mueve las nubes) arrastra la
  humedad. Una celda pasa por: despejado → nublado → lluvia → tormenta
  → despejado. Cada etapa dura minutos y las transiciones son suaves.
- Depende de la región: el mar y las selvas son húmedos, los desiertos
  casi no tienen lluvia y en la montaña puede nevar (más adelante).
- El clima maneja estos parámetros (de 0 a 1):
  - densidad y base de las nubes (`clouds.md`);
  - lluvia y viento;
  - altura del oleaje;
  - mojado del suelo y charcos;
  - luz: más gris, con relámpagos.

## 3. El mar

- **Olas de Gerstner por suma de pocas ondas** (4–6) en el vértice, con
  la amplitud y la longitud de onda que pide el clima. Ya existe
  `SeaWaves` y un oleaje por vértice (`swell`, `seabed`): se le suma el
  parámetro de tormenta.
- **Olas que rompen en la orilla**: con la profundidad (`seabed`, que ya
  existe), la ola se acorta, se empina y, al llegar a poca profundidad,
  dibuja una cresta blanca (espuma) que avanza y se retira por la arena.
  Se resuelve en el shader con una fase que depende de la distancia a la
  costa: sin simulación.
- **El agua reacciona** a la criatura y al jugador: estela, salpicaduras
  y ondas. Es un anillo de ondas analítico por cada cosa que se mueve en
  el agua (pocas, con tope), sin simular fluidos en todo el mar.
- La simulación real de agua voxel (`micro_voxels.md`) queda solo para
  lo cercano y chico: cascadas, un río que se desvía, un charco que se
  vacía.

## 4. Lluvia y tormentas

- La lluvia son partículas solo alrededor de la cámara (un cilindro que
  la sigue) y se dibujan en una sola llamada instanciada. Las gotas
  salpican en el agua y en el suelo.
- Tormenta:
  - nubes oscuras y bajas;
  - ráfagas de viento que afectan al vuelo (`flight.md`, con tope);
  - rayos: un destello de luz y una línea emisiva; el trueno llega con
    retraso según la distancia;
  - olas grandes.
- Las criaturas y la fauna se refugian. Volar en tormenta es posible
  pero cansa más a la montura (`loop_criaturas.md` §4.2).

## 5. Charcos (como BotW)

- Por parche de terreno se calcula una sola vez, en el isolate que ya
  arma la malla, una **máscara de charcos**: los puntos cóncavos y
  planos (curvatura y pendiente del voxel), más el ruido de la semilla.
  Va como atributo de vértice, sin costo extra por cuadro.
- El clima lleva un nivel de **mojado** por celda: sube cuando llueve y
  baja despacio cuando para.
- El shader del terreno:
  - **oscurece y da brillo** al suelo mojado;
  - donde la máscara supera el mojado, dibuja un **charco**: superficie
    plana que refleja el cielo y con ondas mientras llueve.
- Si se deforma el terreno (voxels), la máscara se rehace junto con su
  parche.

## 6. Rendimiento

| Parte | GPU (1060, Media) | Draws |
|---|---|---|
| Olas y espuma de la orilla | dentro del agua (3 ms) | 0 extra |
| Lluvia | ≤ 0,5 ms | 1 |
| Charcos y suelo mojado | ≤ 0,3 ms (en el shader del terreno) | 0 extra |
| Rayos | puntual | 1 |

- La CPU del clima no pasa de 0,1 ms por cuadro (se actualiza cada 0,5 s).
- Nada de esto se calcula si no se ve: sin lluvia no hay partículas; sin
  mar a la vista no hay espuma.

## 7. Fases

Va después de la fase 4 (continentes), porque las regiones dan la
humedad.

1. Clima por celdas y nubes que se cargan.
1b. Nieve que se acumula y guarda huellas.
2. Lluvia.
3. Mar con tormenta y olas en la orilla.
4. Charcos.
5. Rayos y relámpagos.

Cada paso lleva su medición con `--medir`.

## 8. Nieve (decidido 2026-12-05: desde el principio)

- Nieva en la montaña alta y en las regiones frías (lo decide la
  temperatura de la celda y la altura). La nieve **se acumula** sobre el
  terreno con un espesor por zona (sube al nevar y baja al derretirse),
  dibujado en el shader del terreno como una capa blanca facetada.
- **Reacciona**: el jugador, las criaturas y lo que cae (troncos, rocas)
  **dejan huella y surco**. Se usa una textura de deformación alrededor
  de la cámara (un «mapa de huellas» que se dibuja donde pisa algo y se
  rellena despacio con la nieve que cae), y el shader baja la nieve ahí.
  Es el truco habitual en juegos, sin simular partículas.
- Lo que se mueve rápido levanta polvo de nieve (partículas, con tope).
  El ave al rozarla deja estela. Caminar en nieve profunda es más lento.
- Copos: como la lluvia, solo alrededor de la cámara y en una sola
  llamada.

## 9. Decisiones

- **Nieve desde el principio** (§8).
- **Tormentas bonitas y con poco riesgo**: los rayos solo son un peligro
  al volar muy alto en plena tormenta (aviso con relámpagos cercanos
  antes). En el suelo no hacen daño.

## 10. Implementación (2026-12-07)

Feature `src/Features/Weather/{domain,data,presentation}`. Lo que quedó
abierto en el borrador lo decidió la sesión del clima; cada decisión
lleva su porqué.

### 10.1 Celdas (fase 1, `weather/domain`)

- `WeatherField.sample(p, t)` es función pura de (semilla, tiempo,
  lugar). Celdas de **2000 u** en una rejilla 3D del mundo, arrastradas
  por el viento de las nubes ×0,6 (`CloudField.wind`). Se interpolan las
  8 esquinas con *smoothstep*: no hay bordes entre celdas.
- Cada celda tiene un ciclo propio de **22–40 min** reales: despejada
  hasta el 40 % del ciclo, se carga hasta el 70 % y se descarga hasta el
  95 %. Cuánto se carga en cada vuelta lo decide la semilla. No se usan
  presión ni temperatura por celda: una sola «carga» (intensidad 0..1)
  basta para el ciclo y es más fácil de afinar. La temperatura viene de
  la región.
- Etapas por intensidad: despejado < 0,2 ≤ nublado < 0,45 ≤ lluvia
  < 0,72 ≤ tormenta.
- La región (`WeatherRegion`, adaptador `PlanetWeatherRegion` sobre los
  ruidos climáticos del generador) pone un techo: humedad 0 (desierto)
  nunca pasa de nublado; mar abierto = 0,85. Reparto medido en 200 h
  (semilla 7): desierto 96 % despejado; humedad media 62/27/10/2 %;
  mar 54/27/14/6 % (despejado/nublado/lluvia/tormenta). Chill: casi
  siempre se puede volar con sol.
- Parámetros (0..1) de `WeatherSample`: `cloudCover` (0,45, la de
  siempre, → 0,86), `cloudLower`, `rain`, `snow` (la lluvia con
  temperatura < 0, más fría con la altura), `storm`, `wind`, `waves`,
  `gloom`, `wetness`.
- **Mojado sin estado**: es el máximo de la lluvia de los últimos ~24 min
  (17 muestras cada 90 s) atenuada por `exp(-edad / 8 min)`. Así también
  es función pura del tiempo y en coop todos ven los mismos charcos.
- `WeatherTracker` mide cada 0,5 s donde está la cámara y suaviza en
  1,5 s (CPU: 17 × 8 hashes por medida, muy por debajo de 0,1 ms).
- **Coop**: `WeatherState` = semilla + clima forzado opcional
  (`WeatherOverride`, con JSON). Lo demás sale del reloj compartido.
- **Para probar**: `WL_CLIMA=despejado|nublado|lluvia|tormenta` fuerza
  ese clima (entra con fundido de 20 s).

### 10.2 Nubes y luz (fase 2)

- El clima **solo mueve parámetros** de las nubes, nunca el shader:
  `CloudField.copyWith(coverage, bottom)` y `CloudRenderer.field = …`
  (pone `shell` en el pase y en el material de respaldo). La base baja
  hasta 18 u (de 50 a 32) con `cloudLower`: nubes de tormenta bajas y
  altas. La cobertura es la del clima **donde está la cámara** (una sola
  para el cielo; las celdas miden 2 km y las nubes se ven hasta 1,2 km,
  así que el cambio entre celdas se vive como nubes que crecen o se
  deshacen). Solo se reaplica cuando la cobertura cambia > 0,002 o la
  base > 0,2 u, en todos los materiales con sombra de nubes (terreno,
  pasto, árboles, mar, puntos de interés, piezas de las bases).
- Luz: `SkyRig.gloom` pasa el cielo a gris azulado parejo (arriba casi
  tan claro como el horizonte), baja el sol hasta −72 % y la luna −80 %,
  blanquea la luz y apaga la hora dorada (−80 %).
- Las nubes reciben menos sol con tormenta (`cloudLight`: −55 % por
  tormenta, −15 % por gris): por debajo se ven gris oscuro.
- Rayos de sol entre nubes: `CloudRenderer.shaftScale` = 1 − 0,95·gris.
  También bajan el destello de lente y los *god rays* del motor.
- Niebla: con lluvia sube la densidad (+0,0016) y el color del aire va
  a gris (70 % con tormenta); se apaga el contraluz dorado.
- **A medir** (`--medir` con `WL_CLIMA=tormenta`): la cobertura 0,86
  pone más píxeles de nube en el rayo. Si pasa de su presupuesto
  (2,6 ms), bajar `stormCover` antes de tocar el shader.

### 10.3 Lluvia y nieve (fase 3)

- `assets/materials/rain.gdshader` + `RainRenderer`: **una malla fija** de
  6000 rectángulos (uno por gota) en una caja de 7 u que sigue a la
  cámara; una sola llamada de dibujo y la CPU no toca las gotas. Es más
  barato que instanciar: el shader envuelve cada gota en la caja con
  `mod` usando un corrimiento que Dart lleva en doble precisión
  (`RainBox`), así la gota queda quieta en el mundo, cae y no tiembla
  tras horas de juego.
- Escala: el viajero mide ~0,36 u, una gota real caería ~1,8 u/s; se usa
  3,2 u/s (se lee mejor). Trazo de 0,1 u quieto y hasta 0,5 u volando
  (se estira con la velocidad relativa a la cámara). Ancho ~0,003 u, casi
  fijo en píxeles de lejos para que no parpadee.
- Cuánta: lluvia fina = 15 % de las gotas y tenues; tormenta = todas.
  Opacidad 0,22–0,42, color de la luz del cielo (de noche, oscuras).
- Nieve con la misma malla: copos redondos que miran a la cámara, caen a
  0,35 u/s con vaivén y el viento se los lleva más.
- Escribe profundidad (si no, el pase de nubes, que respeta la
  profundidad, tapaba las gotas al mirar arriba). Va en la capa de las
  nubes: el espejo del agua no la refleja.
- Se apaga bajo el agua y a más de 25 u sobre la base de las nubes.
  Se precompila en la carga (`warmUpExtras`): el motor salta lo oculto.
- Salpicaduras en el suelo y no llover en cuevas ni bajo techo: §10.10–10.11.

**Gotas finas (2026-12-30, dueño: «son muy gruesas y bajan los FPS»)**: el medio
ancho baja de 0,0032 a 0,0012 u, menos de 2 píxeles a 1080p, y la gota que no se ve
no llega a la placa como rectángulo.

### 10.4 Tormenta y rayos (fase 4)

- **Rayos deterministas** (`LightningField`): celdas de 800 u y turnos de
  2 s; en cada turno cada celda de la superficie tira un dado con
  probabilidad 0,008 × tormenta. Con tormenta plena cae ~1 rayo cada
  6–7 s a menos de 2,8 km. En coop todos ven el mismo rayo en el mismo
  lugar sin mandarlo.
- Dibujo (`lightning.gdshader`, aditivo, 1 draw): una cinta en zigzag con dos
  ramas, de 20 u sobre la base de las nubes al suelo, que mira a la
  cámara; ancho casi fijo en píxeles. Se arma una malla por rayo y se
  dibuja 0,55 s con 2–3 pulsos.
- **Destello**: `WeatherRig.flash` (0..1, cae con la distancia) enciende
  las nubes por dentro (se suma a sus colores de cielo) y sube la luz
  ambiental del cielo (+1,6). No se toca el shader de nubes.
- **Trueno**: llega con retraso a 150 u/s (más rápido que el real, que
  con 5 m/u haría esperar 40 s el de un rayo lejano). Fuerza 1/(1+(d/900)²).
- **Peligro** (§9, `StormHazard`, de cada jugador, local): solo volando
  sobre la base de las nubes con tormenta ≥ 0,75. A los 6 s y 11 s cae un
  rayo de aviso a 30–60 u (lo ve solo ese jugador); a los 16 s, uno le
  pega: −35 de vida (no mata con vida llena). Bajar calma el contador al
  doble de rápido. En el suelo los rayos nunca hacen daño.
- **Enganche para el audio** (lo programa la sesión de música en
  `src/Features/audio`; el clima no toca ese código):
  - `WorldGame.weather?.now.rain`, `.snow`, `.storm`, `.wind` (0..1):
    capas de lluvia y viento de tormenta. Sugerencia: sumar
    `rain`/`storm` a `AmbientContext` y que `AmbientDirector` los mezcle.
  - `WorldGame.weather?.takeThunder()` cada cuadro: lista de
    `ThunderCue(loudness 0..1, distance u, close)`; ya llegan con el
    retraso de la distancia. `close` (< 400 u): estallido seco; si no,
    retumbo grave y largo.
- Ráfagas en el vuelo y la montura que se cansa más: §10.9.
- **Pendiente** (sesión de la fauna, que tiene `wildlife/` abierto): las
  criaturas y la fauna se refugian con tormenta. Enganche: leer
  `game.weather?.now.storm` (0..1) y, desde ~0,6, que no aparezcan
  nuevas a la intemperie y las que hay busquen árboles o cuevas.

### 10.5 Mar con tormenta y olas en la orilla (fase 5)

- Se mantienen las **8 ondas** de `SeaWaves` (el borrador decía 4–6: ya
  existían 8 y bajar cambiaría el mar de calma que el dueño aprobó).
  `SeaWaves.storm` (0..1, el `waves` del clima) las crece: la más larga
  ×2,6 y la más corta ×1, como un mar de verdad (las largas crecen más).
  Altura máxima: 1,0 u en calma, 2,05 u con tormenta (~6 viajeros). En mar abierto, más: `water.md` §19.
  `OceanRenderer.setWeather` pone las mismas amplitudes en `wave_par`:
  lo que se ve y lo que flota coinciden. Las crestas blancas que ya
  había salen solas con las olas altas.
- **Olas que rompen** (`water.gdshader`, función `Breaker`): con fondo de
  0,3 a 2,6 u (atributo `seabed`, que ya existía) un frente cuya fase
  sigue la profundidad avanza hacia la costa, se empina (cresta al cubo)
  y se deshace en la arena; en el fragmento, la misma fase dibuja una
  franja de espuma. Calma: 0,08 u y espuma tenue (30 %); tormenta:
  0,58 u y franja ancha. Solo en el mar (`swell` > 0; en lagos y ríos
  es 0) y a menos de ~180 u de la cámara. Costo: unas pocas operaciones
  por vértice y por píxel, dentro del presupuesto del agua.
- La física de flotar no suma la ola que rompe (está en < 2,6 u de
  fondo, donde ya se camina).
- Estela, salpicaduras y anillos de ondas de lo que se mueve en el agua:
  hechos en §10.7 (`water.md` §11).

### 10.6 Charcos y suelo mojado (fase 6)

- **Máscara** (`Puddles.mask`, Dart puro): en el isolate que arma cada
  parche (`buildTerrainPatch`), por vértice: plano (pendiente < ~8°),
  hundido (cuánto más bajo que el promedio de sus 4 vecinos, relativo a
  la celda) y un ruido de la semilla en manchas de ~3,5 u. Nada bajo
  0,4 u sobre el mar. Semilla 42: ~5 % de los vértices de tierra.
- **Sin atributo nuevo**: viaja en el alfa del color de vértice, de 1 a
  0,85 (el shader ya distinguía terreno > 0,8, piedra 0,6 y corteza 0,3;
  los puntos de interés que comparten `terrain.gdshader` no cambian). Así
  no cambia el formato de la malla y no cuesta nada por cuadro. Si se
  deforma el terreno, la máscara se rehace con su parche.
- **Shader del terreno** (`weather_wet`: x mojado, y lluvia): el suelo
  mojado se oscurece 30 % y brilla un poco más (sin llegar al velo
  blanco que el dueño ya rechazó). Hay charco donde la máscara supera
  1,02 − 0,95·mojado, con borde de ruido: agua oscura y plana, espejo
  del cielo (rugosidad 0,05), destello del sol, y **ondas de gotas**
  (anillos analíticos por celdas de 0,35 u) mientras llueve, hasta 25 u.
  Se apagan de 60 a 120 u.
- **La máscara en el vértice compacto** (2026-12-30): `TerrainVertexPack`
  guardaba el alfa en 1 bit y la máscara se perdía: no se dibujaba ningún
  charco. Ahora va en 1 000 pasos dentro del mismo número (nada de memoria).
- **Reflejo** (2026-12-30): el degradé del cielo, sin el sol (mientras llueve
  está tapado; su destello vuelve al parar), con más fuerza de canto
  (22 % de frente, 90 % de canto), y el camino de luz de la fogata y la
  antorcha. Antes se leían como manchas oscuras. Toma:
  `--toma-corriendo charco` (`WL_CHARCO=lejos,alto`).
- El mojado es el del clima donde está la cámara (§10.1): sube en ~1 min
  de lluvia y se seca con `exp(−t / 8 min)`. Los charcos no se ven
  llenarse en vivo: aparecen con el mojado y se secan de a poco.
- Las mismas ondas de gotas van en el mar y los lagos del casquete
  (`water.gdshader`, hasta 30 u de la cámara).
- La nieve que se acumula y guarda huellas (§8, fase 1b): §10.8.

### 10.7 Agua que reacciona (2026-12-07)

Ondas de lo que toca el agua, estelas, rocío y chapuzones: ver
`water.md` §11 (`WaterRipples.touch`, `WakeEmitter`). Comparte con el
clima las gotas de lluvia en el agua (§10.6), que son otro efecto (en
celdas, sin `touch`).

### 10.8 Nieve que se acumula y guarda huellas (fase 1b, 2026-12-08)

- **Nieve fresca sin estado**, como el mojado: `WeatherSample.snowCover`
  (0..1) suma lo que cayó en las últimas 30 muestras (cada 90 s, 45 min)
  con `exp(−edad / 15 min)`; 4 min de nevada plena cubren del todo
  (`WeatherField.snowFrom`). Es función pura de (semilla, tiempo, lugar):
  en coop todos ven la misma nieve sin mandar nada.
- **Dónde**: `WeatherSample.snowLine`, la altura (u sobre el mar) desde
  la que nieva con la temperatura de la región (enfría 0,013/3 por u;
  nieva bajo −0,05). La nieve fresca se cuenta con lo que cae, haga frío
  o no; el shader solo la pone sobre la cota (±8 u de transición). Así
  una montaña blanquea arriba y abajo solo se moja.
- La nieve de siempre de las cimas (el blanco que el generador pinta en
  el color de vértice, `TerrainSampler.cs`) no cambia; también guarda
  huellas.
- **Shader del terreno** (`weather_snow`: x nieve, y cota, z radio del
  mar, w nieve que cae): cubre lo poco empinado (normal facetada; de
  ~35° a ~55° se va) con un blanco facetado de manchas de ruido (con
  poca nieve, parches; con mucha, todo). Apaga los charcos y el mojado
  debajo. Va antes de la sombra de nubes: la luz es la misma de todo.
- **Pasto** (`grass_tiles.gdshader`, `snow`): bajo la nieve las briznas se
  agachan (hasta 92 %) y se blanquean: no asoman briznas verdes.
- **Huellas** (`SnowTrails`, Dart puro): cada cosa que pisa nieve alarga
  su tramo (≤ 1,2 u; dobla > ~20° o salta > 1,5 u: tramo nuevo). Tope
  16 tramos y 60 u de la cámara. Se rellenan en 150 s (35 s nevando
  fuerte). En el shader: 16 pares de `vec4` (`trail_a/bN`, relativos a
  `pattern_origin`), con una caja (`trail_box`) para saltar todo lejos de
  las huellas; solo a < 45 u y donde hay nieve.
  - Angosto (medio ancho < 0,12 u, el viajero: 0,06): pisadas alternadas
    cada 0,075 u (elipses de 0,032 × 0,017 u).
  - Ancho (aves y criaturas: 0,15): surco.
  - Dibujo: sombra azulada adentro (nieve apretada), 75 % de fuerza.
- Quién pisa: el viajero, su ave, los demás jugadores (con las
  posiciones que ya llegan, `cloudMovers`) y lo que pongan otros
  controladores en `WorldGame.snowWalkers` (las criaturas). Es solo
  dibujo de cada PC: no viaja nada nuevo.
- **Caminar en nieve honda es más lento**: `FlightPhysics
  .groundSpeedScale` = 1 − 0,3 × honda (`SnowGround.walkScale`). La
  fresca cuenta entera; la de siempre, la mitad (es nieve apretada). El
  ave, la mitad del viajero.
- **Para probar**: `WL_CLIMA=nevada` (0,62 con −0,5 de temperatura:
  nieva hasta en la playa) o `WL_CLIMA=ventisca` (tormenta de nieve).
  Cubre en ~4 min.
- CPU: 30 × 8 hashes cada 0,5 s para la nieve. La nieve de siempre bajo
  cada caminante se mira en el color del terreno cada 0,5 u. Los
  uniformes se copian solo si cambian. GPU: en el terreno, un ruido 3D
  por píxel con nieve y, cerca de huellas, ≤ 16 tramos.
- **Pendiente** (§8): polvo de nieve al correr y estela del ave rozando
  la nieve (partículas con tope; hace falta un material de polvo, las
  gotas de `splash.gdshader` son de agua). Va después de medir la nieve en
  el juego.

### 10.9 Ráfagas de tormenta y montura cansada (2026-12-08)

- `StormGust.at(t, arriba, viento, tormenta)`, función pura del reloj:
  sopla con el viento de las nubes (`CloudField.wind`), a golpes (suma de
  senos, la parte positiva), con un vaivén de lado y bandazos de subida
  y bajada. Empieza con tormenta 0,15 y es plena a 0,85.
- **Topes**: 1,3 u/s de lado (el crucero del ave es 4,5: se nota y
  siempre se puede volar contra ella) y 0,45 u/s de subida o bajada.
- La física la suma a la posición en el aire, cayendo y planeando
  (`FlightPhysics.gust`); nunca en el suelo ni bajo el agua.
- **La montura se cansa más**: en tormenta plena volar cuesta 0,08
  aleteos por segundo de más (`FlightPhysics.airDrain`, uno cada ~12 s;
  el ave tiene 2–4).
- En coop todos sienten la misma ráfaga a la misma hora; cada PC mueve
  lo suyo.

### 10.10 Lluvia en el suelo y bajo techo (2026-12-08)

- **Salpicaduras en el suelo** (`terrain.gdshader`, `RainSplash`): en celdas
  de 0,22 u, una corona chica que se abre y se apaga en 0,14 s, más
  celdas con más lluvia. Solo en terreno y piedra, fuera de los charcos
  (ahí van los anillos) y a < 18 u.
- **Bajo techo no llueve**: ver §10.11 (reemplaza el «¿la cámara tiene
  algo encima?» de esta sección, que apagaba toda la lluvia de golpe y no
  veía los techos de las casas).

### 10.11 Techos de la lluvia por columna (2026-12-13, pedido del dueño)

Pedido: «la lluvia atraviesa los techos: dentro de un túnel o cueva y
adentro de las casas nuevas de los pueblos sigue cayendo agua».

**Diagnóstico.** La lluvia es una caja de 7 u de 6000 gotas que sigue a
la cámara (`rain.gdshader`, §10.3); el shader no sabe nada del mundo. Lo único
que la tapaba era §10.10: un sí/no por cámara, cada 0,25 s, que solo
registraba el agua de celdas (cubitos sólidos hasta 6 u arriba). Las casas
de los pueblos y las obras nunca se registraron (quedó «pendiente»), y
aun donde andaba no podía dejar la cortina afuera en la boca de un túnel:
apagaba todo o nada.

**Diseño: un mapa de techos chico alrededor de la cámara** (la «sombra
de lluvia» de los juegos).

- `RainShelter` (Dart puro): 16 × 16 columnas de 0,5 u (8 u de lado,
  cubre la caja de gotas de ±3,5 u y el fundido de 0,3 u), en un marco
  tangente con origen en la cámara. Cada columna guarda en **un byte** el
  alto de lo sólido más alto que tiene encima, relativo a la cámara, en
  ±4 u (~3 cm por paso; 0 = nada). Lo que pasa de +4 tapa toda la caja.
- Se arma **al paso de la cámara**: un mapa nuevo cada 0,4 u de andar, entre 0,05 y
  0,5 s; si la cámara salta más de 3 u, entero de una vez. (Hasta el 2026-12-31, 3
  filas por cuadro: a 200 FPS costaba 1,2 ms de cada cuadro; ahora, unos 0,2.)
  Solo mientras llueve o nieva. Al terminar, los techos que quedan **sobre
  la cámara** se ensanchan una columna: el fundido cae afuera del alero o
  de la boca, no adentro (el suelo no se ensancha: en una ladera taparía
  gotas).
- GPU (`ShelterUniforms`), solo cuando hay un mapa nuevo:
  - `rain.gdshader` (gotas y copos: la nieve también queda afuera): el mapa
    en **64 vec4 de uniformes** (`shelter_q0..63`, 4 columnas por vec4) y
    se mira **en el vértice**, por gota: cuatro muestras a 0,3 u
    alrededor del centro de la gota, cada una con un fundido vertical
    corto; la cortina de la boca del túnel y la del borde del techo se
    funden en ~0,8 u en vez de cortarse. Un árbol de comparaciones elige
    el vec4 (sin `switch`). **Con una textura (sampler) el material de la
    lluvia dejaba de dibujarse entero** (probado: ni con colores de
    depuración opacos); en uniformes anda.
  - `terrain.gdshader` (salpicaduras, `ShelterOpenGround`): una textura r8
    de 16 × 16 (ahí el sampler anda). Dentro del mapa no salpica donde
    el techo de la columna queda 0,12–0,4 u sobre el suelo; más allá del
    borde, lo que tenga encima la cámara (`shelter_cover`).
  - Marco: `shelter_axis1/2` (w de axis1 = lado del mapa),
    `shelter_origin`, `shelter_up`.
- Lo picado (`DigController.rainRoofFor`): donde se picó o se puso, la
  superficie de arriba. Sin nada picado, el suelo natural cuenta como
  techo solo si la cámara está más de 2 u debajo de él (en una caverna de
  ruido de `cuevas_v2.md`, que no tiene operaciones, llovía adentro); al
  aire libre no (el suelo interpolado en un valle taparía gotas).
- Árboles: todavía no tapan (era opcional y más leve). Se puede sumar
  como otra fuente que tape solo una parte de las gotas bajo la copa.
- Sonido: hoy no hay sonido de lluvia ni de trueno (`audio.md` no los
  tiene; `ThunderCue` no lo lee nadie). Cuando se haga, `shelter_cover`
  (`WeatherRig.shelterUniforms.cameraCover`, 0..1) dice cuánto apagarlo.

**Costo** (release, medido en las fotos de esta PC): armar
el mapa 42–100 µs por cuadro de media (peor 1–5 ms al saltar la cámara
de una foto a otra y rearmarlo entero); 60 FPS en todas las vistas con
lluvia (casa, túnel, aire libre). En la GPU: 16 lecturas de uniformes por
vértice de gota.

- `WorldGame.setHour` vuelve a aplicar `WL_CLIMA`: si el reloj iba para
  atrás, el clima forzado quedaba en el futuro y en las fotos no llovía.
- Medido en las fotos: con f834009 en `interior_1a_persona` llueve
  adentro de la casa; con esto, en `lluvia_casa_puerta` el cuarto queda
  sin gotas y afuera sigue lloviendo.

**Pruebas** (`RainShelterTest.cs`): en un túnel no hay gotas; en la
boca, afuera sí, y la cortina se funde (sube pareja, con valores
intermedios); adentro de una casa de piezas (losas con `WalkSurfaces`) no
llueve y encima del techo y afuera sí; el mapa se arma de a filas; un
byte guarda el alto con ~3 cm. `LluviaCuevaTest.cs`: dentro de una
caverna sin picar no hay gotas; al aire libre el suelo natural no tapa.

**Fotos** (`WL_CLIMA=tormenta ALAS_FOTO_LLUVIA=1`; `WL_SIN_TECHOS=1`
apaga el mapa para comparar y `WL_GOTAS_FUERTES=1` triplica la opacidad
de las gotas para verlas en una captura):
- `--foto-pueblo`: `lluvia_aire_libre` (al salir, mirando afuera), `lluvia_casa_puerta` (desde
  adentro mirando por la puerta) y `lluvia_casa_3a`.
- `--foto-cueva` con `ALAS_FOTO_RED=1`: `entrada_ladera` (afuera) y
  `lluvia_tunel_boca` (a ≥ 1 u adentro con roca encima, mirando afuera
  por la boca: más lejos la caja de gotas ya no llega afuera).

## 11. Viento de verdad (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

Pedido (v0.4.0): «el viento de acuerdo al clima que esté en ese momento,
en el lugar en el que esté; si pasa una ráfaga, unas líneas sutiles
blancas por encima del pasto, el pasto se mueve más, que reaccione todo».

### 11.1 Una sola fuente (`weather/domain/WindField.cs`)

`WindField` es Dart puro y sin estado: función de la semilla, la
posición, el reloj del mundo y el clima del lugar. En coop todos ven y
oyen las mismas ráfagas a la vez; no viaja nada nuevo por la red.

- **Rumbo**: el de las nubes (`CloudField.wind`), el mismo en todo el
  mundo. Así las nubes, el pasto y la lluvia van hacia el mismo lado.
- **Fondo** (`baseAt`, 0..1): el mayor entre el viento del clima
  (`WeatherSample.wind`, que sube con las nubes y la tormenta) y una mancha
  de viento lenta (celdas de ~3000 u que cambian en ~25 min). Con cielo
  limpio casi la mitad del tiempo hay calma, lo común es brisa y a veces
  sopla fuerte. Nombres: calma < 0,15 ≤ brisa < 0,45 ≤ ventoso < 0,8 ≤
  tormenta.
- **Ráfagas** (`gustAt`, 0..1): frentes planos, perpendiculares al
  viento, que barren el planeta a 8 u/s. Cada punto tiene su «tiempo de
  frente» `τ = t − p·rumbo / 8`: lo que pasa aquí pasa 80 u más adelante
  10 s después.
  - Un frente posible por tramo de 12 s de τ. Trae ráfaga con
    probabilidad `0,07 + 0,83·suave(0,1; 0,9; fondo)`: una cada ~3 min
    en calma y casi seguidas en tormenta.
  - En cada punto sube y baja como un seno al cuadrado (sin saltos) en
    3–7 s, más hasta 4 s con tormenta. Cumbre `(0,35 + 0,65·fondo)·(0,65
    a 1)`.
  - De costado cubre franjas de 40–115 u de medio ancho que se repiten
    cada 260 u: la ráfaga pasa por una zona, no por todo el mundo.
  - Medido en pruebas: con calma hay ráfaga menos del 5 % del tiempo; con
    tormenta, más del doble que con brisa.
- `WindSample.strength` = `0,6·fondo + ráfaga·(0,55 + 0,45·fondo)`: lo
  que inclina la lluvia y suena.

### 11.2 Quién lo lee

- **Sonido** (`audio.md` §9.5): `GameSounds.windAt(p, t)` devuelve
  `(gust, base)` de `WeatherRig.windGustAt` y `WeatherRig.wind.base`. Lo
  pone `WorldGame` cada cuadro. El reloj propio de brisas (`Breeze`)
  queda solo si no hay clima.
- `WeatherRig.wind`: el `WindSample` donde está la cámara, cada cuadro.
- **Hilos de viento** (`clouds.md` §9): reciben la ráfaga del clima
  (`breeze:`) y nacen con ella, así que las líneas blancas finas sobre el
  pasto salen solo cuando pasa una ráfaga.
- **Lluvia y nieve**: se inclinan con `max(viento del clima, strength)`.

### 11.3 En los shaders (`WindUniforms`)

- Cada cuadro se arman los frentes que tocan algo a menos de 90 u de la
  cámara (hasta 4), relativos a la cámara (la GPU no pierde precisión a
  12 500 u del centro). Son 8 `vec4`: `gust_axis`, `gust_side`,
  `gust_origin`, `gust_phase`, `gust_inv_length`, `gust_peak`,
  `gust_offset` y `gust_half_width`.
- `GustAt` (la misma cuenta que `gustAt`) va en:
  - **`grass_tiles.gdshader`**: el fondo mece el prado (×0,7 en calma a ×1,6
    en tormenta). La ráfaga agacha las briznas hasta 0,09 u a favor del
    viento, con una ola que corre con el frente. También aclara el pasto
    (el brillo de `sway`), así que la franja de la ráfaga se ve avanzar.
  - **`scenery.gdshader`** (árboles, arbustos, matas; las piedras y las
    piezas no se mecen): la copa se inclina a favor del viento,
    `0,5·fondo + 2,2·ráfaga` veces su vaivén, con cabeceo. Las hojas
    tiemblan más.
- Solo se escriben en los materiales que declaran `gust_axis` (escribir
  un parámetro que no existe lanza y congela el cuadro, ver `bab2621`).
- **Falta**: la sombra de las nubes y las nubes no aceleran con la
  ráfaga (se moverían de golpe). El humo de las fogatas, las banderas y
  las ondas del agua tampoco la sienten todavía; cuando lo hagan, que
  lean `WindUniforms` o `WeatherRig.windGustAt`. El empujón al vuelo
  sigue siendo el de tormenta (§10.9).

### 11.3.1 Más viento = más amplitud, nunca más frecuencia (2026-12-09)

El dueño: con viento fuerte las hojas «tiemblan muchísimo». Causa
(eaf5bf2): el temblor de hojas era `sin(time·(2,7 + 4·ráfaga))`. La
fase es `time × frecuencia`, y con el reloj del mundo en miles de
segundos, un cambio mínimo de la ráfaga corre la fase cientos de
radianes: la velocidad real de giro es `2,7 + 4g + 4·time·g'`, cientos o
miles de rad/s mientras la ráfaga sube o baja.

Regla para todo lo que se mece con el viento (pasto, copas, hojas,
banderas, humo): **la frecuencia es fija** (o, si alguna vez tiene que
cambiar, se integra una fase acumulada en Dart y se pasa como uniform).
El viento solo escala **amplitudes** e **inclinación**.

- Copas (`scenery.gdshader`): el vaivén lento de siempre (≈1,1 rad/s) crece
  ×(1 + 0,8·fondo + 1,2·ráfaga). La ráfaga dobla la copa a favor del
  viento al paso del frente (sube y baja en 3–11 s), con un cabeceo
  lento (≈0,8 rad/s, antes 4,7).
- Hojas: temblor a 2,7 rad/s fijos y amplitud ×(1 + 0,3·ráfaga) (antes
  ×2,5).
- Pasto (`grass_tiles.gdshader`): ya tenía las frecuencias fijas; el
  aleteo de costado sube ×(1 + 0,4·ráfaga) (antes ×2,5) y lo grande es
  la inclinación y la ola que corre con el frente.
- `--foto-rafaga` anota en `medidas.txt` cuánto giraba la fase antes
  para esa ráfaga y saca una secuencia de cuadros cada 0,6 s; con
  `WL_VIENTO=calma`, la secuencia en calma.

### 11.6 Hojas y briznas al viento (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

El dueño: «partículas de hojas volando, a veces pasto… que caigan al
suelo y queden ahí… y si caen al agua, que floten y tengan físicas».

**Dominio** (`weather/domain/LeafDrift.cs`, Dart puro):
- **Pool fijo**: 128 hojas (48 en calidad Baja), sin crear ni borrar
  mientras se juega. Es adorno: no se guarda ni viaja en el coop.
- **De dónde salen**: de los árboles y arbustos a menos de 9 u de la
  cámara. Son los 24 más cercanos, del mismo reparto que la escenografía
  (`SceneryTreeSource`), y se buscan una vez por segundo. Salen de la
  copa; los arbustos sueltan menos.
- **Cuántas por segundo**: `0,25 + 1,2·fondo² + 3·ráfaga` entre todas (§11.6.1).
  En calma, una cada 4 s; con ráfaga, una lluvia. Color: 72 % verdes y el
  resto amarillas o naranjas (no hay estaciones; si llegan, en otoño
  más amarillas).
- **Briznas de pasto**: solo con ráfaga > 0,25, `4·(ráfaga − 0,25)`
  por segundo. Saltan del suelo del lado de donde viene el viento, vuelan
  2,5–4,5 s y se apagan. No se quedan.
- **En el aire**:
  - siguen el viento (`0,06 + 0,3·fondo + 0,55·ráfaga` u/s) y caen a
    0,085 u/s;
  - el vaivén de lado va a **0,9 Hz fijos**: el viento solo sube la
    amplitud (§11.3.1);
  - la ráfaga las levanta un poco;
  - giran sobre un eje propio.
- **En el suelo**: se acuestan y quedan 150–260 s, y se desvanecen en
  6 s. Una ráfaga > 0,55 puede volver a levantarlas.
- **En el agua**: flotan pegadas a la superficie y se mecen al ritmo de
  todo lo que flota (`FloatRules.bobHz` 0,55 Hz) con el 15 % de su
  altura (±0,0018 u). Las lleva la corriente (`LeafWorld.currentAt`) y
  un poco el viento. Si la corriente las saca a la orilla, quedan en el suelo.
  Duran 120–200 s.
- **Tope de quietas**: 56 (24 en Baja) entre suelo y agua. Pasado el
  tope, la más vieja se va en 2 s.
- Se apagan las que quedan a más de 13,5 u de la cámara.
- **Suelo y agua**: los da `LeafWorld` (el planeta, con
  `surfaceRadius`/`isWater` del vuelo, que cuentan lagos y charcos). Una
  hoja en el aire mide el suelo cada 6 cuadros, que es lo caro.
- **Corriente**: la misma que lo que flota (`water.md` §12.11).
  `PlanetLeafWorld.current` apunta a `LiquidController.floatWater.current`:
  la de las celdas de agua y, si no, `naturalCurrent`, el gancho de los
  ríos, que hoy están quietos. Las hojas no usan `FloatRules.step` a
  10 Hz: son adorno y se integran por cuadro con esa corriente.

**Dibujo** (`LeafDriftRenderer`):
- Una malla instanciada sin luz: un rombo de dos caras, hoja de
  0,011 × 0,014 u y brizna de 0,0035 × 0,022.
- Color oscurecido de noche (luz 0,22 a 1) y un poco en el suelo o el
  agua.
- Sin sombra ni reflejo. Solo en la vista de vuelo y a pie; se oculta
  en órbita.

**Rendimiento**:
- CPU del pool lleno en la prueba: 0,04 ms por cuadro con un suelo
  falso (`leaf_drift_test`). En el juego se suman unas 20 muestras de
  suelo por cuadro.
- GPU: 128 instancias de 4 triángulos.
- Presupuesto: < 0,3 ms en total. **Sin medir en el juego todavía.**

**Fotos**:
- `--foto-rafaga` (con `WL_VIENTO=tormenta`) anota en cada vista
  cuántas hojas hay en el aire, en el suelo y en el agua.
- Al final saca `hojas_suelo`, mirando el suelo a favor del viento.
- `--sin-hojas` las apaga para comparar.

### 11.6.1 Nunca en bandada (2026-12-10, pedido del dueño)

Con tormenta salían ~12 hojas por segundo y el pool entero (120 de 128)
quedaba en el aire a la vez, todas llevadas igual por el viento: se veía
como un enjambre. Ahora, sutil y bonito:

- **Tope en el aire**: 28 hojas y 8 briznas a la vez (Baja: 16 y 4). Una
  ráfaga que levanta hojas del suelo también respeta el tope.
- **Menos por segundo**: `0,25 + 1,2·fondo² + 3·ráfaga` (tormenta ~4,5/s;
  calma igual que antes) y briznas `4·(ráfaga − 0,25)`.
- **Cada hoja con su peso**: `drag` 0,5–1,2 multiplica lo que la lleva el
  viento y `sink` 0,7–1,4 lo que cae (y divide lo que la levanta la
  ráfaga). Se abren en el aire en vez de ir juntas.
- Prueba (`leaf_drift_test`, 90 s de tormenta a 6 árboles): en el aire
  como mucho 28 (antes 120), a 0,25 u de una hoja como mucho 2 más (antes
  5) y separadas en promedio > 1,5 u del centro del grupo.

### 11.8 Manchas de viento (2026-12-30, pedido del dueño)

Manchas que cruzan el prado y tumban la hoja a su paso; la hoja tumbada
muestra el dorso, más claro. Pasto, suelo, árboles y sus dibujos de lejos usan
la misma cuenta (`viento.gdshaderinc`, igual a `WindWaves.ValueAt`): por donde
pasa se mueve todo junto. Miden 11 u a favor del viento y 17 de costado, y se
repiten cada 64. Prueba: `WindWavesTest`.

### 11.8.1 Las manchas también se ven desde adentro (2026-12-30, dueño)

Solo se notaban de lejos, en las lomas. Cada mancha mide ahora 4,5 × 13 u: a pie,
en un prado, pasa una por segundo. Fuera de ella el pasto baja un 30 % de brillo
en la punta y dentro sube: lo que se lee es el contraste. Debajo va un vaivén
ancho que las junta en olas. La misma cuenta en `viento.gdshaderinc` y
`WindWaves.ValueAt`.

### 11.8.2 Pocas y anchas (2026-12-31, dueño)

«Están demasiado juntas y muchas, compara con Ghost of Tsushima». El vaivén regular de
9 u hacía rayas. Ahora no hay vaivén: solo ruido, en casillas de 18 u a favor del viento y
46 de costado, a 9 u/s. Entre una ráfaga y otra el prado descansa. Adentro llevan hebras
finas, para que de cerca también se vean correr. Reemplaza las medidas de §11.8 y §11.8.1.

### 11.8.3 Más anchas, a la misma velocidad (2027-01-01, dueño)

«Se nota como que va pasando muy rápido porque son muy delgadas. Deberían ir a la misma
velocidad, pero la mancha debería ser más grande.» Casillas de 42 u a favor del viento y 70 de
costado (antes 18 y 46), a los mismos 9 u/s: cada mancha tarda más del doble en pasar.

### 11.4 Rendimiento

Por vértice de pasto y de planta: 4 frentes con un producto punto y un
seno cada uno, sin texturas. Presupuesto: ≤ 0,2 ms de GPU sobre lo de
antes en el prado (GTX 1060, Media). **Sin medir todavía.**

### 11.5 Pruebas y fotos

- `WL_VIENTO=calma|brisa|ventoso|tormenta|<número>` fija el fondo.
- `--foto-rafaga <carpeta>` (con `--prueba`): fija «ventoso», pone la
  cámara baja detrás del viajero mirando a favor del viento y espera la
  próxima ráfaga fuerte (≥ 0,35) que pase 4 u delante. Saca
  `rafaga_antes`, `rafaga_llega`, `rafaga_cumbre`, `rafaga_pasa` y
  `rafaga_despues`, y anota la ráfaga y los ms de raster en
  `medidas.txt`.
- Después (§11.7): `pradera_NN` (16 cuadros cada 0,5 s, el prado de
  costado al viento: las olas cruzan la foto), `arbol_NN` (12, el árbol
  de ≥ 5 u más cercano, de costado) e `hilos_NN` (16, junto al viajero).
  La cámara de las fotos sale de 1.ª persona sola y se vuelve a enganchar
  si otro sistema le cambia el gancho.

### 11.7 El viento que se ve (2026-12-13, TABLERO 17)

El dueño: «no veo ráfagas, el pasto y los árboles no se mecen; capaz
está roto». Pedido: el pasto en olas que corren con el viento, las copas
y ramas balanceándose suave, y de vez en cuando líneas de ráfaga sutiles
a favor del clima.

**Diagnóstico** (todo llegaba a los shaders; no había bandera apagada):
- **Las olas del pasto no corrían.** `grass_tiles.gdshader` medía la ola con
  `dot(wp, w)`, con `w` el viento hecho tangente en la misma brizna. En
  la esfera `wp` apunta hacia arriba ahí, así que daba ~0 en todo el
  prado: no había ola que viajara, todo se movía a la vez. (Lo mismo en
  `grass.gdshader`, el pasto viejo que solo sale con la tecla de prueba; no
  se toca.)
- **Todo era chico en valor fijo.** La brisa movía la punta de la brizna
  1–3 cm (briznas de 14–34 cm). La ráfaga, hasta 9 cm × la ráfaga: 2–3 cm
  en calma. Las copas: `h²·0,06` con `h = y/10`, 5–12 cm en la punta de
  un árbol de 9–14 u; las matas, < 1 mm.
- **Ráfagas raras.** En calma (casi la mitad del tiempo) venía una cada
  ~3 min (probabilidad 0,07 por tramo de 12 s).
- **Hilos de viento** casi invisibles: alfa 0,22 y solo hasta 6–10 u; en
  calma nacía uno cada ~4 s.
- Medido en el juego, antes (calma, `viento_v0_calma`): entre cuadros
  cambia el 12,5 % de los píxeles del pasto cercano y el 2,4 % del prado
  a media distancia.

**Las olas de la brisa** (`weather/domain/WindWaves.cs`, Dart puro):
- Bandas que corren a favor del viento a 5 u/s, cada ~21 u, que suben y
  bajan con una marejada de ~110 u y se tuercen de costado (cada ~80 u):
  no son rayas rectas. Valor 0..1 (`WindWaves.valueAt`; `BreezeWave` en
  los shaders, la misma cuenta).
- Siempre corren; con el viento de fondo se notan más:
  `0,45 + 0,55·suave(0; 0,6; fondo)`. La frecuencia es fija (§11.3.1).
- **Relativas a la cámara**: en el planeta el rumbo del suelo cambia de
  un lugar a otro y la GPU no tiene precisión para `dot(posición,
  rumbo)` a 12 500 u. Se miden sobre el rumbo del suelo de la cámara, y
  la fase de la cámara se acumula en Dart (doble) mientras se mueve:
  un punto fijo no salta al caminar (prueba).
- Viajan en `WindUniforms` (3 `vec4` más: `wave_axis` con la amplitud
  en w, `wave_side`, `wave_phase`) al pasto y a la escenografía.

**Pasto** (`grass_tiles.gdshader`):
- Se dobla en partes de su altura: `0,06 + 0,34·ola + 0,5·ráfaga`
  (× 0,85–1,25 por la altura del lugar y × 0,8–1,3 por el fondo). La
  punta baja `½·doblez²` para no estirarse.
- La ola aclara las puntas (×0,22, antes ×0,12): de lejos se ve la banda
  clara pasar por el prado, como en BotW.

**Árboles y matas** (`scenery.gdshader`):
- El vaivén crece con la planta: `y^1,5·0,0035 + 0,12·y²/(1+y²)` (y la
  altura en la planta). Un árbol de 12 u se mece ~0,15–0,3 u en la punta;
  una mata de 0,7 u, ~1–3 cm.
- La ola que pasa por su pie inclina la copa (`1,3·ola`, más la ráfaga
  como antes).
- Se apaga entre 60 y 100 u: las copas planas de lejos (desde 110 u) no
  se mecen y el relevo no salta (LOD con fundido).

**Ráfagas**: en calma, una de cada ~5 tramos (0,18; antes 0,07): una por
minuto más o menos donde estás. Con brisa y tormenta casi igual que
antes.

**Hilos de viento** (`clouds.md` §9): en calma nace uno cada ~3 s
(0,075; antes 0,06), un poco más visibles (alfa 0,32, ancho ×1,3) y
hasta 8–14 u. Con ráfaga, como antes. Van a favor del viento del clima.

**Rendimiento**: por vértice de pasto y de planta, unos senos más (sin
texturas). En `--foto-rafaga` (release): raster 1,2–1,9 ms, igual que
antes (1,3–1,9); HUD 60–62 FPS.

**Medido en el juego** (píxeles que cambian entre cuadros, 0,6 s):
- Calma, pasto cercano: 12,5 % antes → 25,7 %; prado a media distancia:
  2,4 % → 28,6 % (`viento_v0_calma`, `viento_v1_calma`).
- Ventoso con ráfaga: 36–40 % (`viento_v2`, `seq_NN`). La copa de un
  árbol de 7,6 u: 13 % (antes no se movía).

**Pruebas**: `WindWavesTest.cs` (corre a ~5 u/s a favor del viento;
cambia de un lugar a otro; caminando, un punto fijo no salta; en calma
también corre) y `WindFieldTest.cs` (pocas ráfagas en calma, entre 1
y 10 % del tiempo).
