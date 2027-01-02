# Spec: Rendimiento en PCs gama baja-media (medición y modelo)

Estado: **Aprobado** (2026-12-05: el dueño pidió «pruebas de
optimización para la mayoría de gente en Steam»; trabajo autónomo).

Código: `src/Features/World/Domain/PerfStats.cs`,
`src/Features/World/Domain/GpuModel.cs`, modo `--medir` en
`WorldGame.cs`, `tool/medir.ps1`, `tool/perf_report.dart`.

## 1. Hardware objetivo

Lo que tiene «la mayoría de Steam» (encuesta de hardware de Steam, 2025–26):
1080p, 4–6 núcleos, 16 GB de RAM, GPU de la gama 1060 / 1650 / RX 580 o
integrada moderna.

| Perfil | GPU | CPU | RAM | Meta |
|---|---|---|---|---|
| Mínimo | GTX 1050 Ti / RX 560 / Iris Xe | 4 núcleos (i5-4460, Ryzen 3 1200) | 8 GB | 60 FPS en **Baja** (escala 0,5) |
| Recomendado | GTX 1060 6 GB / GTX 1650 / RX 580 | Ryzen 5 2600 / i5-8400 | 16 GB | 60 FPS en **Media** (0,7) |
| Alto | RTX 2060 o mejor | 6 núcleos | 16 GB | 60 FPS en **Alta** (1,0) |

Resolución de referencia: **1920×1080**. Dato real: un amigo con GTX 1060 +
Ryzen 2600X jugaba a 10 FPS antes de `render_quality.md`.

## 2. Presupuesto

- Por cuadro: 16,6 ms. GPU según el reparto de `README.md`, **en la GPU
  del perfil**, no en la RTX 5070 del dueño.
- CPU (Dart, hilo principal): ≤ 4 ms en el perfil mínimo. La PC del dueño
  (Ryzen 5 5600) es ~1,7× más rápida por núcleo: allí el tope es
  **≤ 2,3 ms** de p95.
- Tirones: p99 del cuadro ≤ 25 ms y ningún cuadro > 50 ms fuera de la
  carga del planeta.
- RAM ≤ 2 GB del proceso; VRAM ≤ 1,5 GB (cabe en una 1050 Ti de 4 GB con
  Windows encima).

## 3. Cómo se mide (`tool/medir.ps1`)

1. Compila `flutter build windows --release`.
2. Lanza el juego con `--medir` (siempre **preguntando antes** al dueño si
   está usando la PC) y, en paralelo, muestrea `nvidia-smi` cada 100 ms
   (uso de GPU %, reloj gráfico, VRAM, potencia) a un CSV.
3. El juego, con `--medir`:
   - fija la calidad (por defecto **Alta**, `--calidad media|baja` para
     las otras), sin la automática. `--calidad` sin `--medir` solo elige
     la calidad de arranque: los botones de Esc la siguen cambiando;
   - hace el vuelo fijo del autopiloto: 8 s de calentamiento (no cuentan),
     un ciclo de 70 s de día y otro de 70 s de noche (`setHour(22)`);
   - etiqueta cada cuadro con su **escenario**: `vuelo bajo`, `giro`,
     `subida a nubes`, `picada`, con prefijo `día`/`noche`;
   - guarda por cuadro: hora de reloj (ms), duración, escenario, tiempo de
     la lógica (tick) y los tiempos de *build* y *raster* de Flutter
     (`SchedulerBinding.addTimingsCallback`, la herramienta de perfil de
     Flutter);
   - al terminar escribe `perf_medicion.json` y se cierra solo.
4. `dart run tool/perf_report.dart` junta las dos fuentes y escribe
   `docs/perf/AAAA-MM-DD-calidad.md` con la tabla por escenario.

## 4. Estadística (`PerfStats.cs`)

- Percentiles por interpolación lineal sobre la muestra ordenada (p50,
  p95, p99), media, máximo y «1 % low» (FPS del 1 % de cuadros más
  lentos, como los benchmarks de juegos).
- Los cuadros llegan con vsync a ~16,7 ms aunque sobre tiempo: por eso el
  tiempo de cuadro solo dice si **no** llegamos; el margen se mide con
  el tick de CPU y el uso de GPU.

### 4.4 Partes del cuadro y a quién culpar (2026-12-14, meta 60 FPS)

Meta del dueño: todo el juego a 60 FPS, `--medir` a 1080p con **p95 ≤
17,5 ms, p99 ≤ 20 ms y ningún cuadro > 33 ms** después de la carga.

- **El hueco va con el cuadro que lo causó.** `dt` es el tiempo que
  terminó al empezar el tick: lo llenó el cuadro anterior (su tick, su
  render y lo que corrió entre medio). Antes se anotaba con las partes
  del tick siguiente y los peores cuadros salían con «tick 2 ms» y 80 ms
  de total. Ahora cada cuadro medido lleva el tick y las partes del
  anterior; `render` ya era el del anterior (`renderStats.latest`).
- **`fuera`** = hueco − tick − render: otros eventos del hilo (lo que
  vuelve de un isolate, timers), GC y la espera del vsync. Solo dice
  algo en los cuadros lentos.
- **Sub-partes** (`core/perf/SubLaps.cs`, `SubLaps.mark`): un sistema
  marca sus tramos (`aldeas:subir`, `criaturas:salvajes`,
  `escenario:rehacer`…) y suman a las partes del cuadro. Sin `--medir`
  no hacen nada.
- En el JSON, además: `laps_p99` y `laps_max` de cada parte en todo el
  recorrido (un cuadro en el que la parte no corrió cuenta 0).
- El render en Windows (GLES) es **CPU del hilo principal**: a 1264×681
  cuesta lo mismo que a 1080p (medido el 2026-12-14), así que la
  resolución no explica la caída; la explican los tirones de partes y la
  cantidad de draws.
- **Escenografía**: rehacer un parche (otro nivel de detalle o cambió lo
  que queda en pie) va a una cola, el más cercano primero, con un tope
  de 600 instancias por cuadro (`_redo`). Antes se rehacían todos los
  parches a 300 u en un cuadro: 40–56 ms.

**Censo de mallas.** `--medir` guarda en `mallas`, por rama de la
escena, lo más que hubo de mallas visibles, de las que dan sombra y de
instancias (cada 5 s). Cada malla es un dibujo por pase: escena,
profundidad, reflejo y, si da sombra, uno por cascada en la que cae.
En Windows (GLES) cada dibujo cuesta ~20–30 µs del hilo principal.

**Sombras de los personajes.**
- El viajero (~0,2 u) da sombra solo con tronco, cabeza y piernas: 7
  mallas de 20.
- El ave montura da sombra solo con el cuerpo, sin el brillo ni las
  cintas: 10 de 26.
- Medido a 1080p con la máquina quieta:
  - dibujos de sombra (p95 del vuelo bajo de día): 481 → 255;
  - pase de sombras: 3,7 → 2,3 ms;
  - total: p95 21,8 → 18,2 y p99 29,4 → 23,8.
- Parte de esa mejora del total puede ser ruido: entre corridas con
  otra compilación en paralelo, el render varió ±3 ms.

**Lo que queda.** Los cuadros de más de 33 ms vienen de
`DigOps.bareAt`, que rehace su índice entero con cada `version` (al
sumarse las bocas de cueva en vuelo). Lo paga el primero que pregunta:
`recursos`, `escenario:cortes` o `escenario:bayas`. Lo arregla
Recursos.

### 4.5 Ronda 2: menos dibujos (2026-12-14)

El tick ya es chico, así que lo que sostiene el p95 es el render en CPU.
En Windows (GLES) cada dibujo cuesta ~25–30 µs del hilo principal por
pase, y un mismo objeto se dibuja hasta en 5 pases (sombras por cascada,
profundidad, escena, reflejo).

**Terreno en parches de 4³.** Antes cada parche dibujado juntaba 4² del
árbol (`mergeLevels = 2`); ahora junta 4³.
- ~~Es la misma malla con un cuarto de dibujos~~: no lo era. El LOD
  medía la distancia al centro del parche grande y el terreno se quedaba
  tosco; corregido en §4.8.
- Las mallas pasan a 257² vértices, con índices de 32 bits.
- La reserva de parches guardados se achica igual (700 → 175, de a 10),
  para no gastar 4× memoria.
- Medido con `--medir` a 1080p (base `m27` de main):

  | | p95 | p99 | máx. | low1 |
  |---|---|---|---|---|
  | base (m27) | 20,3 | 24,9 | 73 | 33,1 |
  | parches de 4³, corrida 1 | 19,8 | 24,3 | 54 | 36,9 |
  | parches de 4³, corrida 2 | 18,3 | 23,3 | 30,9 | 39,3 |

**Probado y descartado.**
- Sin recorte por instancia en el nivel 1 de la escenografía, para
  usar el búfer guardado en la GPU: p95 25,9. Entran dibujos que antes
  se recortaban enteros (622 → 714) y la GPU trabaja más.
- 3 cascadas en vez de 4: el pase de sombras no baja (2,3 → 2,4 ms).

**Pausas «fuera».** Los cuadros lentos con `fuera` grande y render
≈ 1 ms son cuadros que el motor *paced*: la GPU iba 2 cuadros
atrasada y se mostró la imagen anterior. No son GC:
- el GC del grupo de isolates da ~4.200 scavenges de ~2 ms en 156 s
  (los `compute` comparten el heap con el hilo principal);
- las recolecciones en tiempo ocioso son de 8–14 ms;
- ninguna llega a 30 ms.
No se compilan shaders después de la carga (`PendingProgram::Compile`
solo al inicio).

**Censo de lo que cae en la vista.** `--medir` guarda, además del
máximo, la media de mallas por raíz y cuántas caen en la vista de la
cámara (`mallas_media`, campo `vista`). Media en vista: casas de aldea
31, escenografía 29, ave 21,5, viajero 20, criatura 9,9, terreno 6,2,
aldeas 3,3, santuario 1,9, picado 0,8. Juntar aldeas y santuario
ahorraría ~5 dibujos por pase; las casas ya son instancias por pieza
(con su fundido de LOD). Por eso se fue primero a los personajes.

**Skinning del ave y del viajero.** La animación sigue siendo
procedural: cada parte del cuerpo es una articulación (el mismo nodo de
antes, que las fórmulas siguen moviendo) y la GPU solo deforma.
- Ave: todas las partes en una malla `SkinnedGeometry` (y otra para lo
  que brilla, si el ave tiene). Las cintas de la cola que se esconden
  por cercanía a la cámara se achican hasta casi nada (un nodo
  escondido ya no esconde su malla).
- Viajero: las piezas de cuerpo y ropa se hornean en una malla. Los
  colores planos van por vértice y su luz propia (12 % del color) en
  una paleta de 8 × 1 que lee la textura emisiva. Lo puesto (peto,
  hombreras, cinturón, capa, dije) cambia de color y sigue en mallas
  aparte.
- La malla entera da sombra (1 dibujo por cascada; antes, 8 piezas).
- Mismo look: fotos lado a lado con `--foto-ave` (ave posada, viajero
  en 3.ª y 1.ª persona, de día y de noche).
- Medido con `--medir` a 1080p, misma build salvo el skinning:

  | | p95 | p99 | máx. | low1 | dibujos (día, vuelo bajo) |
  |---|---|---|---|---|---|
  | sin skinning | 19,3 | 25,4 | 44,7 | 35,8 | 570 |
  | con skinning, corrida 1 | 17,7 | 20,8 | 38,0 | 41,6 | 399 |
  | con skinning, corrida 2 | 17,7 | 22,3 | 31,4 | 40,7 | 467 |
- Fotos del ave en vuelo (día y noche) de la corrida 2: se ven bien.

### 4.6 Ronda 3: picos fuera del cuadro y perfil de CPU (2026-12-14)

Perfil del hilo principal con el muestreador de la VM (build profile,
puerto fijo, una sola lectura al final para no pausar el isolate):

- **Paseo de la foto de cuevas** (superficie, boca, barranco): los
  cuadros lentos son de render (~15 ms contra ~4,8 de los livianos);
  aplicar las mallas del picado cuesta ~1 ms igual en todos. Cada
  `compute` (un `Isolate.spawn` en el hilo principal) son ~0,2–0,3 ms.
  Los laps de `foto_v2.txt` van corridos un cuadro (se clasifican con
  el dt del cuadro anterior).
- **El máx. de `--medir` (65,9 ms en m28; 73 en la ronda 2)**: «noche
  picada», con tick 3,7 y render 9,1 pero «fuera» 53 ms. Ese «fuera»
  era la hierba: cuando el hilo de la hierba devolvía los cambios, se
  aplicaban todos de una en un microtask, fuera del tick (miles de
  teselas al volar rápido; `InstancedMesh.removeInstanceAt`, los
  escondites de aldeas y cuevas por tesela). Reproducido con el
  muestreador: 37 ms de `GrassTilesRenderer._apply` en un cuadro.
- **Arreglo**: lo que llega se encola y se aplica en el tick, a lo sumo
  1,5 ms por cuadro, del anillo más cercano al más lejano (no se pide
  otro cálculo hasta vaciar la cola; al cargar se aplica todo). Al
  quitar una tesela, la que ocupa su casilla reusa su transformación
  guardada en vez de volver a calcularla.

  | `--medir` 1080p, una tras otra | p95 | p99 | máx. | low1 |
  |---|---|---|---|---|
  | main (59a0dce) | 19,3 | 23,3 | 40,5 | 39,6 |
  | hierba repartida | 18,2 | 22,3 | 32,5 | 41,4 |

- Probado y **no adoptado** (dentro del ruido entre corridas, ±0,6 ms
  de p95 con la misma build): `Scene.maxGpuFramesInFlight` 2 en Windows
  (p95 18,1 contra 18,2–18,8 base; suma un cuadro de latencia) y
  `shadowMaxDistance` 160 en vez de 220 (17,7 y 18,2). Para bajar el
  último medio ms hace falta otra medida, más corridas por variante o
  cortar dibujos de verdad (casas y escenario lejanos fuera de las
  cascadas lejanas, reflejo sin lo chico).

#### 4.6.1 Los cuadros pesados «alternados» (mismo día)

Con las partes de cada cuadro volcadas a un TSV (build de diagnóstico,
`--medir`) y un censo de mallas cada 0,25 s:

- **No hay nada periódico** (ninguna cascada ni reflejo que se
  actualice cada 2 cuadros). El patrón «pesado, liviano» es la GPU que
  no llega: con `maxGpuFramesInFlight` = 1, cuando el cuadro anterior
  sigue en la GPU, flutter_scene no dibuja y vuelve a presentar la
  imagen anterior. Esos cuadros «livianos» tienen 0 dibujos; el que sí
  dibuja cuesta 11–15 ms de CPU (la cola del driver se llena).
- Cuadros sin dibujar por escenario: día vuelo bajo 14–15 %, día
  picada 24 %, noche vuelo bajo 20 %, noche picada 2–30 % (cambia entre
  corridas), subidas y giros 0–3 %. **La métrica «cuadro» de `--medir`
  no lo ve** (el tick sigue a ~16,7 ms): en esos tramos lo presentado
  va a ~30 FPS. Pendiente: contarlo en `--medir` (dibujos = 0).
- **Qué los dispara: el picado.** Cuando el autopiloto pasa sobre lo
  picado, `picar` suma ~50 mallas con sombra (dinámicas: cada una en
  cada cascada, cada cuadro), 29–43 a la vista y 35–70 en el reflejo. El
  ShadowPass pasa de ~30 a 170–240 dibujos y el total de ~250 a ~520.
  Casas y escenario no cambian (31 y ~30 a la vista; las casas no dan
  sombra lejos ni entran en el reflejo; piedras, matas y criaturas
  tampoco).
- Hecho aquí: las plumas (y su destello) fuera del reflejo. Lo del
  picado (`shadowStatic` en los trozos, corte de sombra por distancia,
  fuera del reflejo bajo tierra) es de Recursos (`cuevas_v2.md`).
- Con lo de Recursos (`rend-picar3` b8da1d0: lotes de bocas y barrancos
  con `shadowStatic`, sin sombra a más de 50 u), mismo censo: dibujos de
  sombra p95 270 → 126 (día vuelo bajo) y 261 → 158 (día picada), total
  p95 −150. **Pero los cuadros sin dibujar casi no bajan** (15 → 13 %,
  24 → 21 %), y de noche, sin sombras, siguen en 16–21 % en vuelo bajo.
  Cerca del suelo la GPU no se queda corta solo por los dibujos: falta
  medir el costo por píxel (terreno, SSAO, nubes, agua) con un perfil
  de GPU.
- Medición pedida (3 corridas por variante, alternadas en la misma
  sesión, mediana):

  | `--medir` 1080p | p95 | p99 | máx. | low1 |
  |---|---|---|---|---|
  | main (59a0dce) | 18,8 | 22,8 | 34,0 | 40,4 |
  | rend-vuelo3 (hierba + plumas) | 18,7 | 22,8 | 33,0 | 40,2 |

  Las corridas de una misma build van de 18,2 a 20,3 de p95: el arreglo
  de la hierba saca los picos de 40–65 ms cuando se dan, pero no mueve
  las medianas.

### 4.7 Cuadros salteados: el ritmo de la GPU en Windows (ronda 4, 2026-12-14)

- **Qué medía mal `--medir`.** Con `Scene.maxGpuFramesInFlight` = 1 (lo
  que flutter_scene pone fuera de iOS, macOS y web), si el cuadro
  anterior sigue «en vuelo» no se dibuja: se vuelve a presentar la
  imagen de antes. El tick sigue a 16,7 ms, así que la métrica
  «cuadro» no lo veía (§4.6.1).
- **Ahora `--medir` lo cuenta**: `#salteado` por cuadro
  (`Scene.pacedFrameCount`) y, en el JSON, `presentado` con
  `salteados_pct` y `presentados_por_s` (total y por escenario). **Es
  parte de la meta: ≤ 1 % de cuadros salteados.**
- **La causa no era la GPU** (RTX 5070 a 1080p). En GLES el aviso de que
  un cuadro terminó llega como una tarea del hilo principal: si un
  cuadro pesado se pasa del vsync, el siguiente empieza antes de que
  llegue el aviso y se saltea, con la GPU libre. No hay lecturas a la
  CPU por cuadro (`toImage`, readback) ni subidas síncronas grandes (las
  texturas que se suben llevan versión).
- **Arreglo**: en Windows, 2 cuadros en vuelo (`WorldGame._newScene`;
  `WL_VUELO` lo cambia para medir). No cambia nada de lo que se dibuja,
  solo cuándo.
- Medido: 3 corridas alternadas por variante, mediana:

  | en vuelo | p95 | p99 | máx. | low1 | salteados | presentados/s |
  |---|---|---|---|---|---|---|
  | 1 (antes) | 17,7 | 21,3 | 30,5 | 43,3 | 7,6 % (5–14) | 55,8 |
  | **2** | 17,7 | 21,3 | 29,4 | 44,0 | **0 %** | **60,9** |
  | 0 (sin límite) | 18,8 | 22,3 | 30,4 | 41,3 | 0 % | 60,5 |

  Con 2 la cola nunca crece (0 % salteados en las 3 corridas): un
  cuadro de más en vuelo no suma latencia mientras la GPU llegue. La
  ablación de pases que se pensaba hacer no hizo falta: la GPU no era
  la que se atrasaba.

### 4.8 Regresión visual de los parches de 4³ (2026-12-14)

- **Qué se veía** (fotos de `cuevas_v2`, desde m28): el barranco tapado
  por terreno verde desde el aire, la boca grande con suelo adentro del
  arco y manchas oscuras en escalera en las laderas.
- **Causa**: `TerrainLod` parte un parche si la cámara está a menos de
  `splitFactor` × su tamaño de su **centro**. Con los parches juntados
  (`mergeLevels`), un parche grande hace de 4^m chicos, pero la distancia
  se medía al centro del grande. Encima de un borde, la cámara quedaba
  «lejos» y no se partía. Con 4³ el terreno se quedaba en ~12 parches de
  nivel 1–2 con vértices cada ~38 u (con 4² pasaba lo mismo, más suave).
  Lo hundido bajo lo picado necesita vértices finos (todo su alrededor
  dentro de los trozos), así que casi nada se hundía y la superficie
  original tapaba bocas y barrancos. Los escalones eran el borde de los
  trozos donde sí se hundía.
- **Arreglo**: `TerrainLod.merge`. Se parte si la cámara está cerca de
  **cualquiera** de los 4^m trozos que junta el parche, como el árbol sin
  juntar. Una prueba fija que bajo la cámara quede el nivel más fino con
  4² y 4³. También se cierra una carrera: un parche armado en un isolate
  mientras cambiaban los hundidos entraba con los viejos y nadie lo
  rehacía (`TerrainRenderer._checkSinks`).
- Fotos con `--foto-cueva` (`rend_vuelo/fix_final` contra `fix_m3`):
  barranco abierto como en m27, la boca grande con su túnel, la entrada
  sin escalones.
- Medido con `--medir`, 3 corridas alternadas, mediana:

  | | p95 | p99 | máx. | low1 | salteados | presentados/s | parches (a la vista) |
  |---|---|---|---|---|---|---|---|
  | main (1c31c43) | 18,2 | 22,3 | 30,5 | 41,4 | 0 % | 60,2 | 12 (6) |
  | arreglo | 18,8 | 22,8 | 34,4 | 40,2 | 0 % | 60,3 | 68 (24) |

  El terreno con su detalle de verdad cuesta ~0,5 ms de p95. Parte de
  lo que se le atribuyó a los parches de 4³ en §4.5 era terreno tosco.
  Pendiente si hace falta: menos parches sin perder detalle (p. ej.
  juntar solo los lejanos).

### 4.9 Bajones al volar: a quién culpar y qué se arregló (2026-12-25)

**Con qué se mide.** `--medir` guarda además, en `laps_medias`, la media
de cada parte en todos los cuadros y en el 5 % más lento: lo que más sube
entre las dos causa los bajones. Con `ALAS_RAMAS=<rama>[/<hijo>],…`:

- `BranchCost` esconde cada rama de la escena por turnos de 1 s y la
  compara con sus vecinos (`ramas`: ms y dibujos que ahorra).
- `InstanceChurn` deja `perf_cuadros.csv`: por cuadro, cuántas instancias
  rehízo el motor en cada capa. No depende de lo cargada que esté la PC.
- «Picar» se mide paso por paso (`picar:des-…`).

**Qué se encontró** (vuelo de 140 s, Alta, 1264 × 681):

- Las casas de las aldeas: 0 ms. El motor ya no las dibuja si no se ven.
- **Los trozos deseados** (`_updateDesired`): toda la cuenta junta cada
  0,5 s, un pico de varios ms.
- **Los impostores en la pasada de profundidad**: `depthBatchEnd` del
  motor junta las mallas con la misma geometría y material, aunque tengan
  atributos por instancia. Las 8 mallas de `ImpostorLayer` la compartían:
  copiaba y subía ~20 600 instancias en cada cuadro.
- **El pasto**: en ~25 % de los cuadros cambia algún anillo y el motor
  rehace todas sus instancias (~4000–4600); ahí cae ~45 % de los cuadros
  de más de 20 ms.

**Qué se hizo:**

1. `_desiredSteps`: la misma cuenta en pasos, 0,7 ms por cuadro a lo sumo;
   solo el último cambia algo. Si el jugador pica, entera en ese cuadro. El
   agua, que renueva sus trozos cada segundo, ya no la apura.
2. Una geometría por malla de impostores.
3. `TerrainRenderer.patchTouches` busca los trozos del parche en el
   conjunto, en vez de recorrerlos todos por cada parche.
4. `_RingMesh`: la caja del anillo de pasto va con el viajero y no se
   vuelve a sumar en cada cambio.

**Medido** (corridas alternadas, media / p95 / p99 en ms):

| | antes | después |
|---|---|---|
| 1.ª | 19,4 / 28,7 / 38,8 | 17,6 / 23,8 / 29,2 |
| 2.ª | 17,9 / 25,5 / 32,2 | 17,6 / 24,1 / 32,1 |

Presentados por segundo: 51,4 y 55,8 antes; 56,9 y 56,9 después. La PC del
dueño mete mucho ruido entre corridas; lo firme son las partes: la pasada
de profundidad baja de 2,3 a 1,5 ms de media, y los trozos deseados, en los
cuadros lentos, de 1,3 a 0,2–0,3 ms entre la versión solo con (1) y la que
también reparte las esquinas. **Todavía no son 60 FPS fijos.**

**Probado y descartado:**

- Aplicar un solo anillo de pasto por cuadro: 22,6–23,6 ms de media contra
  18,4–18,9. Toca menos por cuadro pero en más del doble de cuadros (54 %).
- Revisar el pasto cada 0,14 s al volar, adelantado a la velocidad: cada
  revisión trae más cambios y se aplica en varios cuadros. El pasto se
  rehace igual o más (26–32 % de los cuadros).

**Lo que sigue:** que un cambio de pocas teselas no rehaga el anillo entero,
y los dibujos del terreno y del picado.

### 4.10 El pasto cambia solo las teselas que cambian (2026-12-25)

Lo que quedaba de §4.9. Al cambiar una tesela, el motor rehacía los datos
de todo el anillo: ~0,4 ms por cada 1000 instancias fuera de los pases
(~2 ms con las 4000–5000 de siempre), más lo que costaba aplicarlo.

- `GrassRingStore` guarda cada anillo como lo pide la GPU (32 floats por
  tesela, más su caja). Poner, quitar o mover una escribe solo lo suyo.
- `GrassRingComponent` le da esos datos al motor en lugar del
  `InstancedMesh`. **Usa partes internas de flutter_scene 0.24.6**
  (`RenderItem`): al subir el motor de versión hay que revisarlo.
- El recorte por tesela se guarda: las pasadas de profundidad y de color
  miran desde la misma cámara y hacían la cuenta dos veces.
- Reemplaza a `_RingMesh` (punto 4 de §4.9).

**Medido** (corridas alternadas, mismo vuelo; ms):

| | media | p95 | p99 | presentados/s |
|---|---|---|---|---|
| §4.9, 1.ª | 16,6 | 20,8 | 24,9 | 60,2 |
| §4.9, 2.ª | 16,8 | 22,3 | 26,4 | 59,7 |
| pasto nuevo, 1.ª | 16,7 | 20,8 | 24,3 | 59,8 |
| pasto nuevo, 2.ª | 16,5 | 20,3 | 23,8 | 60,6 |

La PC estaba más libre que en §4.9: esos números no se comparan con estos.
La media llega a 60; en ~6 % de los cuadros todavía se pasa de 20 ms.
En ésos sube el dibujo (terreno, vegetación, espejo) y «picar».

## 5. Modelo de la GPU (`GpuModel.cs`)

Flutter GPU no da consultas de tiempo de la GPU; se estima:

1. **Trabajo en la GPU del dueño**: en cada muestra de `nvidia-smi`,
   `ms_ocupada = uso × duración_del_cuadro`. Se **normaliza al reloj
   máximo**: `ms_ref = ms_ocupada × reloj / reloj_max` (con poca carga la
   GPU baja el reloj y el uso sube; sin esto se sobreestima).
2. **Escalado a otra GPU**: el trabajo de un cuadro es una mezcla de
   cómputo (sombreado de píxeles, nubes) y memoria (texturas, pasto).
   Modelo *roofline* mezclado:

   `ms_destino = ms_ref × (α·F_ref/F_dst + (1−α)·B_ref/B_dst) × η`

   - F: TFLOPS FP32; B: ancho de banda GB/s; α = 0,5.
   - η = rendimiento relativo de la arquitectura por TFLOP; las
     arquitecturas nuevas con doble emisión FP32 (Ampere en adelante)
     rinden ~0,6 de sus TFLOPS de papel en juegos: su F se corrige con
     `F × η_arq` (Blackwell/Ada/Ampere 0,6; Turing/Pascal/GCN 1,0;
     Xe 0,8).
3. **Resolución**: el 75 % del costo escala con los píxeles dibujados y
   el 25 % es fijo (mapas de sombra, reflejo, vértices):
   `ms × (0,75 · píxeles_destino / píxeles_medidos + 0,25)`. Destino:
   1080p por la escala² de cada calidad.
4. Resultado: tabla de ms y FPS estimados por GPU objetivo y calidad, con
   **±25 %** de incertidumbre; vale para comparar cambios, no reemplaza
   medir en una 1060 de verdad (sigue pendiente con el amigo).

Tabla de GPUs (especificaciones públicas de fábrica):

| GPU | TFLOPS | GB/s | η arq |
|---|---|---|---|
| RTX 5070 | 30,9 | 672 | 0,6 |
| RTX 2060 | 6,5 | 336 | 1,0 |
| GTX 1660 | 5,0 | 192 | 1,0 |
| GTX 1650 | 3,0 | 128 | 1,0 |
| GTX 1060 6 GB | 4,4 | 192 | 1,0 |
| RX 580 | 6,2 | 256 | 0,85 |
| GTX 1050 Ti | 2,1 | 112 | 1,0 |
| Iris Xe 96 UE | 2,2 | 68 | 0,8 |

## 6. CPU

- Laps de la lógica por sistema (física, cámara, terreno, pasto, nubes…)
  ya existen; `--medir` reporta su p95.
- Escalado a CPU objetivo por rendimiento de un núcleo (PassMark
  single-thread): Ryzen 5 5600 3360, Ryzen 5 2600 2280, i5-8400 2370,
  i5-4460 1960.

## 7. Pruebas sin abrir el juego

- `flutter test` cubre percentiles, «1 % low», el agrupado por escenario
  y el modelo de GPU (casos calculados a mano).

## 7. Lo que encontró la primera medición y qué se hizo

Primera medición (2026-12-05, `docs/perf/antes/`): la lógica del juego
cuesta 0,6 ms, pero **armar el dibujo en Dart** (flutter_scene) cuesta
12–24 ms por cuadro en el Ryzen 5 5600. Ese es el cuello de botella, y
no depende de la resolución: por eso bajar la calidad no quitaba los
bajones. Hay ~1700 draw calls de día, porque cada parche de terreno
(~770) se dibuja en 4 pases: sombras, pre-pase de profundidad, escena y
reflejo del agua.

Arreglos (cada uno se mide por separado):

1. **Parches de terreno de a 4**: un nivel menos del árbol, la mitad de
   `splitFactor` y el doble de resolución. La malla cerca de la cámara es
   la misma (test) y hay ~3,4 veces menos draws.
2. **Sombra del terreno en caché** (`shadowStatic`). El sol gira a pasos
   de 0,25° (`SkyRig._stepped`): entre pasos la sombra no se rehace.
   Cuando se deforman voxels, el parche que cambia se vuelve a registrar
   y solo se rehace su sombra.
3. **Efectos por calidad**: la oclusión ambiental (que obliga al pre-pase
   de profundidad) solo en Alta; los god rays se apagan en Baja.

4. **Terreno de a 16** (`mergeLevels = 2`): 450 draws de día (eran
   1690), 7,8 ms de dibujo en la CPU (eran 21,6) y el 1 % más lento a 51
   FPS (eran 28).
5. **Reflejo solo con agua antes del horizonte** (`nearestWaterArc`).

### 7.0 La carga y el «No responde»

En Windows, Flutter GPU dibuja con **ANGLE sobre Direct3D 11**, sin
caché de shaders entre aperturas: cada vez que se abre el juego se
compila todo con el compilador de Direct3D. Medido con
`tool/medir_carga.ps1` (modo `--solo-carga`):

| Shader | ms |
|---|---|
| terreno | 4700 |
| hojas | 3700 |
| pasto (tiles) | 3400 |
| PBR (viajero y ave) | 2800 + 2500 + 1200 + 1200 |
| agua | 1900 |
| nubes | 700 |

Total ~22 s, o ~50 s la primera vez después de instalar o actualizar.
Cada material `lit` paga el sombreado completo del motor (~2,5 s).

- **Precalentamiento de a un shader por tanda**
  (`sliceBudget: 1 µs`). En OpenGL la compilación ocurre al enviar el
  cuadro y no al crear el pipeline, así que un tope en ms dejaba pasar
  varios juntos. Resultado: la ventana marcada «No responde» pasó de
  13–38 s seguidos a **0 s**.
- **Pasto v1 fuera de la carga** (solo entra si se pide con la tecla de
  prueba): −3,4 s.
- **Variante de noche precalentada** (sol sin sombra): el tirón de
  ~320 ms al anochecer desaparece; el peor cuadro del recorrido baja a
  37 ms.
- La pantalla de carga dice en qué etapa va.

Segunda ronda (v0.1.12):

- **Iluminación que el juego no usa, fuera de los shaders**
  (`lighting_features` en `pubspec.yaml`, para el motor y para nuestros
  `.fmat`): campo de irradiancia, luces de área, fundido de entornos,
  reflejo de caja y sombras de luces puntuales. El AO queda porque lo usa
  Alta. Shaders: de 22,8 s a 15,3 s.
- **La variante «completa» solo en Alta**: la única que la usa es la
  oclusión ambiental. Automática, Media y Baja precalientan solo la
  liviana. Si en plena partida se pasa a Alta, la completa se compila de
  a tandas y el AO se enciende al terminar. Media: 13,5–14,8 s; Alta:
  17,7–18,5 s.
- **Terreno en paralelo al cargar**: los parches se reparten entre hasta
  4 núcleos (antes, de a 2 en uno solo). De 5,3 s a 1,6–2,1 s.
- **Total** (`medir_carga.ps1 -Calidad media`): de ~30 s a **16–19 s**;
  en Alta, ~22 s. El vuelo de medición en Media no compiló ningún
  pipeline en vuelo (peor cuadro: 25 ms).
- Probado y **descartado**: que la luna también diera sombra, para no
  compilar la variante sin sombra. No bajó la carga y cambiaba lo
  visual.
- **Pendiente**:
  - el motor recorre el bucle de luces puntuales aunque no haya
    ninguna, y eso duplica `Light()` en cada shader. El `.fmat` no
    permite quitarlo;
  - material cel propio para el viajero y el ave, en lugar del PBR del
    motor;
  - pedir al motor un caché de programas de ANGLE (blob cache) entre
    aperturas.

### 7.0.1 La ventana de carga en su propio hilo (v0.5.2)

El dueño vio «(No responde)» al abrir la v0.5.1. En Windows, Flutter
corre Dart y el bucle de mensajes de la ventana en **el mismo hilo**, y
un solo shader no se puede partir: compilado en frío (primera vez
después de instalar o actualizar) el del terreno tarda varios segundos
seguidos. Pasados ~5 s sin atender mensajes, Windows reemplaza la
ventana por un fantasma «No responde». Medido en frío (`--solo-carga`,
carpeta nueva y cachés de atlas e impostores borrados), la ventana dejó
de responder 7,3 s, 6,7 s, 8,7 s y 10,8 s seguidos, y la animación de
carga quedaba congelada todo ese rato.

Lo que el dueño pidió: la animación de carga fluida **siempre**
(60 FPS, peor cuadro < 33 ms) y nunca «No responde». Como la
compilación no se puede sacar del hilo de Flutter, lo que sale es la
animación:

- **El runner abre una ventana de carga nativa** (`windows/runner/
  loading_window.cpp`) en **su propio hilo**, con su propio bucle de
  mensajes, dibujada con GDI+ al ritmo del monitor (`DwmFlush`) y con
  prioridad alta: el título y unos hilos de telar que ondulan con una
  lanzadera que los cruza. El fondo (cielo, título) se arma una vez por
  tamaño, y la etapa solo al cambiar; cada cuadro dibuja solo los hilos.
- **La ventana del juego queda oculta** mientras carga (una ventana
  oculta no se marca «No responde»). Flutter sigue dibujando en ella, así
  que el precalentamiento de shaders funciona igual.
- Dart habla con el runner por el canal `worldloom/carga`
  (`src/App/NativeLoading.cs`): `etapa` (el texto de `loadStage`) y
  `listo`. Antes de `listo` espera, todavía oculto, 10 cuadros seguidos
  de menos de 40 ms (hasta 6 s como mucho): los primeros cuadros de la
  escena compilan lo que faltaba.
- Con `listo`, la ventana del juego aparece justo debajo de la de carga
  y en su lugar (si la movieron), y la de carga se funde en 0,35 s.
  También avisa ante un error de carga, y enseguida con `--parcela`. Si
  el aviso nunca llega, el juego se muestra solo a los 5 min.
- Cerrar la ventana de carga cierra el juego (no hay nada que guardar
  todavía).
- `--sin-ventana-carga`: como antes, para comparar.
  `--tiempos-carga <archivo>`: anota el tiempo de cada cuadro de la
  animación (JSON) para medirla.

Medido en frío con la sonda (`SendMessageTimeout` a la ventana visible
cada pocos ms, `IsHungAppWindow` cada 0,1 s), en release:

| | antes (v0.5.1) | después |
|---|---|---|
| ventana «No responde» | 4 tramos, hasta 10,8 s | nunca |
| peor espera de la ventana visible | 10 767 ms | 31 ms |
| animación de carga | congelada en cada shader | 60,0 FPS, peor cuadro 25 ms |
| carga hasta jugar | ~58 s | ~59 s (igual: lo que cambia es que nunca se traba) |

Ojo al medir: capturar la pantalla mientras tanto (la sonda lo hacía cada 2 s) le cuesta
un cuadro al compositor y aparecen cuadros sueltos de ~35 ms; sin capturas, 0 cuadros
de más de 33 ms en 3427.

### 7.0.2 Caché de shaders en disco (v0.5.2)

Desglose de la carga en release (`--tiempos-carga`, que también anota
`<archivo>.etapas.json` con los ms de cada etapa y `.shaders.json` con
el caché). La tabla de la §7.0 (~15 s en cada arranque) era vieja: hoy
los shaders son ~50 s **en cada arranque**, no solo el primero.

| ms | antes, 1.º | antes, 2.º | después, 1.º | después, 2.º |
|---|---|---|---|---|
| atlas | 178 | 11 | 163 | 14 |
| terreno | 2614 | 2235 | 2240 | 2422 |
| pasto | 703 | 597 | 572 | 611 |
| escenografía (impostores) | 2772 | 1359 | 2448 | 1413 |
| **shaders** | **51 105** | **49 877** | 2558 | 2452 |
| calma (cuadros tranquilos antes de mostrar) | 1886 | 1909 | 732 | 457 |
| **hasta poder jugar** (desde que se abre el exe) | **61,3 s** | **57,6 s** | **10,6 s** | **9,0 s** |

«1.º»: carpeta nueva (caché del driver en frío) y cachés de atlas,
impostores y shaders borrados. «Después, 1.º» es con el caché que viene
con el juego; en una GPU donde no acierta, el 1.º sigue en ~61 s y el
2.º baja a ~9 s. La animación de carga siguió a 60 FPS sin cuadros de
más de 33 ms y sin «No responde» en todas.

El 95 % de los shaders era `D3DCompile` (HLSL → DXBC, en la CPU): ANGLE
traduce cada programa a HLSL y lo compila con d3dcompiler_47.dll cada vez.
El motor no guarda nada entre aperturas, y ANGLE viene dentro de
flutter_windows.dll sin exportar EGL (no se le puede dar un blob cache).

- **El runner pone un caché delante de `D3DCompile`**
  (`windows/runner/shader_cache.cpp`): ANGLE busca la función con
  `GetProcAddress`, y la importación de `GetProcAddress` de
  flutter_windows.dll se cambia por una que entrega una `D3DCompile` con
  caché. Clave: el HLSL entero, definiciones, punto de entrada, perfil y
  opciones (se comparan completos, no solo el hash): si cambia un shader,
  el motor o la GPU, simplemente no acierta y compila. Queda en
  `%LOCALAPPDATA%\alas_del_reino\shaders` (~4,5 MB, 165 archivos).
- **El juego trae su caché** (`data\shaders`, solo lectura): el paso 3b
  de `tool/release.ps1` abre el juego recién armado una vez
  (`--solo-carga --cache-shaders-en data\shaders`, ~1 min; con
  `-PantallaLock` espera el lock) y el instalador lo incluye. En una GPU
  que genera el mismo HLSL (medido en esta PC: 241 de 248 aciertos),
  el primer arranque tampoco compila. Las de otro fabricante pueden
  generar otro HLSL (ANGLE cambia el código según la GPU): ahí el primer
  arranque compila como antes y el segundo ya usa el caché del usuario.
- Opciones: `--sin-cache-shaders` (como antes, para comparar) y
  `--cache-shaders-en <carpeta>` (solo esa carpeta, sin otro caché).
- Lo que queda en los ~2,5 s de shaders es el driver (DXBC → GPU) y
  crear los pipelines. El resto de la carga (terreno, impostores, pasto)
  ya iba en isolates.
- Pendiente: en una GPU donde el caché del juego no acierta, el primer
  arranque sigue en ~1 min. Se podría compilar en paralelo (`D3DCompile`
  usa un solo núcleo y ANGLE pide de a uno), pero haría falta saber el
  HLSL de antemano.

## 7.1 Principios (pedido del dueño: «como Nintendo»)

- **Primero la placa** (el dueño, 2026-12-29: «que sea más GPU que CPU
  dependiente… una convención y un estándar»). Vale para lo nuevo y para lo
  que se toque:
  1. Los datos que no cambian se suben una vez y se quedan en la placa. En el
     cuadro solo viaja lo que cambió.
  2. Lo que se repite va instanciado; lo quieto con el mismo material, en una
     malla. Se cuentan los dibujos, no los triángulos.
  3. El movimiento que sale de una fórmula (viento, olas, fundidos, giros) va
     en el shader con el reloj, no escribiendo matrices.
  4. Descartar copia por copia lo hace la placa. La CPU descarta por capa o por
     zona; uno por uno solo cuando la capa pasa el tope de vértices.
  5. Lo que sí es de la CPU y no toca la placa va a otro núcleo (§10.18).
  6. **Con tope.** La placa tampoco sobra: todo cambio mide las dos, y en una
     GTX 1060 lo de más se paga. Mover trabajo que a la placa le cuesta más de
     lo que ahorra no cumple la norma.
  7. Límite de hoy: `flutter_gpu` no tiene cómputo ni dibujo indirecto, así
     que la placa no arma sola la lista de lo que dibuja.
- **No calcular lo que no se ve**: el reflejo plano solo cuando hay agua
  a la vista; nada de animar, simular ni dibujar fuera del frustum o tras
  el horizonte; las criaturas lejanas se simulan a baja frecuencia
  (1–4 Hz) y sin animación.
- **Trucos baratos en lugar de simulación**: god rays y haces de luz con
  pocas muestras y ruido azul; la luz dinámica con luces falsas
  (emisivo + bloom) en vez de luces reales con sombra; las nubes que
  reaccionan al paso con un campo de desplazamiento analítico (una esfera
  que empuja), no con fluidos.
- **El mundo es de voxels y se deforma**: todo lo que se cachea (sombras,
  mallas, LOD) se invalida por parche, nunca entero.
- **Presupuesto por draw call**: cada sistema nuevo dice cuántos draws
  agrega por pase; se prefiere instanciar (un draw para muchas cosas).

### 7.2 Memoria que solo sube y teclas atrasadas (2026-12-17)

- **Síntoma.** Tras 20–30 min de juego, la memoria privada llega a 5,2
  GB y el juego baja a ~40 FPS. El viajero ejecuta inputs de hace ~5 s.
  Pasa al picar, al talar y al cargar cuevas.
- **La memoria de GPU no se suelta sola.**
  - En Windows, flutter_scene 0.24.6 no puede soltar un `DeviceBuffer`:
    `releaseBuffer` no hace nada en Impeller.
  - Cada `MeshGeometry` rehecha deja su buffer nativo hasta que el GC
    de Dart finaliza su objeto. El GC no ve esa memoria, así que la
    privada sube aunque el heap de Dart quede quieto.
  - Regla: nada de mallas rehechas que nadie dibuja.
  - El terreno ya no rehace los parches ocultos que tocan un hundido:
    los suelta, y se arman de nuevo si vuelven a verse. Un parche
    desalojado no vuelve a la caché.
- **El pool de buffers** (`BufferPool`, `PooledGeometry`):
  - el picado (secciones y lotes) y el terreno arman sus mallas en
    buffers de un pool, con la ruta pública de flutter_scene para
    buffers del llamador (`setVertices` + `setIndices`): un stream
    intercalado de 72 B por vértice, el mismo de `packUnskinned` (test
    byte a byte), y los índices detrás (16 bits si caben);
  - capacidades por clases desde 64 KB: la potencia de 2 que alcanza,
    en pasos de 1/16 de ella (se desperdicia ≤ 12,5 %; con potencias
    justas, un parche de 6 MB ocupaba 8); lo soltado vuelve a
    darse tras 4 cuadros (la GPU puede estar leyéndolo); lo libre no
    pasa de 192 MB;
  - se suelta solo cuando el nodo sale para siempre (`_detach` del
    picado, `_discard` del terreno);
  - test: rehacer la misma malla 1000 veces crea 5 buffers;
  - `ALAS_SIN_POOL=1` vuelve a lo de antes, para comparar.
- **Picar ya no re-funde lotes en el hilo del juego.** Cuando una
  sección picada sale de su lote, el lote se deshace al momento (sale su
  nodo y vuelven los sueltos de sus secciones, que ya están en la GPU) y
  se rehace cuando ahí se deja de picar (`quietToBatch`, 4 s). Antes se
  re-fundía a cada golpe, sin presupuesto.
- **La raíz de la memoria (medida, 2026-12-17)**: 30 min de
  `--prueba-vuelo` con picado automático (`ALAS_PRUEBA_PICAR=1`), memoria
  privada por Windows cada 30 s:
  - antes del pool (03c2260): sube hasta 8,5 GB y se aplana desde el
    min 21; 0 cuadros > 50 ms después de la carga;
  - con el pool (flora con fc73963): 10,2 GB; el pool no bajó nada (las
    capacidades en potencias de 2 sumaban ~1,6 GB);
  - en las dos, la memoria sigue al caché de parches del terreno: llega
    a ~240 parches (~60 vistos + 175 de reserva) de ~6 MB cada uno, más
    las copias de GLES. No era el GC: era la reserva de parches ocultos.
  - Arreglo: reserva de 32 parches (`_maxSpare`), clases de capacidad
    del pool a ≤ 12,5 % de más y lotes asentados (abajo).
- **Los lotes se asientan antes de rehacerse** (`batchSettle`, 0,75 s).
  Volando, las secciones de cueva entran de a una y cada una re-fundía
  el lote entero: 2646 lotes subidos (1,3 GB) en 4 min de vuelo con
  picado automático. Ahora un lote que gana o pierde por lejos una
  sección espera 0,75 s sin cambios; mientras tanto se ven los sueltos.
  Lo re-mallado sale y se rehace como antes (el lote viejo taparía la
  malla nueva).
- **Teclas como estado** (`KeyLatch`, uno solo con la ventana sin foco de
  `ui.md` §13.8):
  - lo mantenido se lee del estado real cada cuadro;
  - un toque con la bajada y la subida en el mismo cuadro cuenta en
    ese cuadro;
  - lo que se arma con eventos (C, H, V, E, F) se suelta solo si la
    subida se pierde;
  - al perder el foco, nada queda apretado ni tocado (lo apretado pasa
    a viejo hasta su próximo evento).
  - El atraso de segundos no sale de ahí: Windows manda las teclas de a
    una y espera que el hilo de Dart responda cada una. Con el hilo
    saturado, las repeticiones de una tecla mantenida se encolan. El
    arreglo es que el hilo no se sature.
- **Medir** con `ALAS_MEMLOG=1` (`MemLog`, una línea por minuto a
  `memlog.txt`):
  - la memoria residente;
  - los cuadros de más de 50 ms y el peor;
  - las mallas subidas por sitio, con su total en MB (picado, lotes,
    lotes urgentes, cuevas, lago y parches);
  - el tamaño de las cachés del picado y del terreno.
  - Meta: memoria plana tras 10 min y cero cuadros de más de 50 ms en
    30 min.

### 7.3 El terreno por anillos de resolución (2026-12-17)

- **Por qué.** Medido por etapa de la carga (`MemLog.stage`), la
  geometría del terreno es ~1,7 GB del piso de memoria: cada parche
  (257 × 257 vértices de 72 B más los índices, ~6 MB) vive dos veces,
  la copia en CPU del `DeviceBuffer` y la del driver de GLES. Con media
  resolución en todos, la carga bajaba de 4,06 a 2,36 GB, pero se perdía
  facetado cerca. Meta: ≤ 2,7 GB volando, sin diferencia visible cerca;
  después el vértice compacto (≤ 2,2 GB).
- **Regla** (`TerrainLod.resolution`), por nivel del árbol:
  - los dos niveles más finos, enteros (al ras, hasta ~300 u de la
    cámara; volando hasta el techo de las monturas, 52 u, lo de abajo
    también);
  - el siguiente (~500–1300 u), la mitad;
  - los demás, un cuarto.
  - Al ras se ven ~45 parches: 13 enteros, 11 a la mitad y el resto a
    un cuarto, ~38 % de los vértices de antes (test: < 50 % a 2, 40 y
    150 u de altura, y entero lo de debajo).
  - La hierba y el picado se alinean con la rejilla del nivel más fino,
    que no cambia.
- **Sin rendijas.** La falda del borde cuelga max(0,6, 2,5 celdas): con
  celdas más grandes, más honda, y tapa la diferencia entre un parche
  entero y su vecino a la mitad, como ya tapaba la de niveles.
- **Nada cambia de golpe.** Antes el terreno cambiaba de parches de una
  vez. Ahora los que entran y los que salen se funden en 0,5 s
  (`fadeTime`) con dither complementario: `fade_cover` k/8 para el que
  entra y 1 + k/8 para el que sale (en `terrain.gdshader`, entre 1 y 2
  queda lo que el otro tira), así cada píxel es de uno o del otro, sin
  huecos. 8 escalones; la malla solo cambia de material al pasar de uno.
  Un parche que sale no se desaloja mientras se funde; si hay que
  soltarlo (un hundido), el fundido termina ahí.
- **Comparar**: `ALAS_TERRENO_ANILLOS=0` arma todos enteros.
- Pendiente: foto lado a lado (de cerca y en vuelo, la misma toma) y
  la memoria de 30 min.

### 7.4 El vértice compacto del terreno (2026-12-17)

- **Formato** (`TerrainVertexPack`): 32 B por vértice en vez de 72.
  - La posición, en float32 como siempre (precisión a radio 12 500).
  - Tres enteros de hasta 24 bits, exactos en un float32: la normal en
    octaedro (12 + 12 bits, error < 0,06°), el rojo y el verde (12 + 12)
    y el azul (12) con el alfa (1 bit: hundido bajo lo picado) y una
    marca de 2^20.
  - La uv de la alfombra de copas, tal cual.
- **Cómo llega al shader.** El parche declara su propio layout
  (`Geometry.setVertexLayout`, API pública de flutter_scene para
  «formatos empacados»): la posición, lo empacado en la entrada
  `normal` y la uv en `texture_coords`. El `vertex { }` de
  `terrain.gdshader` lo desarma con cuentas de float (sin enteros en el GLSL
  de GLES; dividir por 4096 es exacto). Lo reconoce por la marca: una
  normal de verdad mide 1 y lo empacado más de un millón, así que las
  rocas y lo picado, con el mismo material, no cambian. Las sombras y la
  profundidad leen solo la posición (`setDepthOnlyVertex`, stride 32).
  La ranura de instancia (matriz y color, 80 B) es copia de la del motor,
  que es interna; un test las compara.
- **Índices compartidos.** Sin vértices hundidos, los índices de un
  parche son los mismos para toda su resolución (`terrainPatchIndices`):
  van en un buffer por resolución que vive siempre. Solo los parches con
  hundidos (junto a lo picado) llevan los suyos.
- **Cuenta por parche entero** (257² vértices más la falda): antes
  4,8 MB de vértices y 1,6 de índices; ahora 2,1 MB. Con los anillos
  (§7.3), lo que se ve al ras pasa de ~290 MB a ~40 MB (cada uno vive dos
  veces: la copia en CPU y la del driver).
- El isolate empaca directo al formato compacto: el hilo principal ya no
  reempaca 72 B por vértice.
- Tests: `terrain_vertex_pack_test` (ida y vuelta con un parche de verdad
  y normales al azar, también hacia abajo; los índices compartidos
  iguales a los del builder; con un hundido, índices propios) y
  `pooled_geometry_pack_test` (la ranura de instancia).
- **Comparar**: `ALAS_TERRENO_COMPACTO=0` vuelve a los 72 B.
- **En la GPU** (2026-12-17, release, GTX de la PC de pruebas): GLES
  acepta las entradas del shader que el layout no describe (`color`,
  `tangent`, `texture_coords_1`; el `vertex { }` pisa el color). La foto
  lado a lado (actual | §7.3 + §7.4, misma toma: de pie, bocas a 200 y
  60 u, barranco a 30 u) sale igual: mismo color, facetas y sin grietas.
- **Medido** (memoria privada, misma toma, viejo → nuevo): de pie en el
  menú, 3,88 → 2,23 GB; fotos de bocas (cuevas cargadas), 5,4 → 3,1 GB;
  volando 3 min, 4,5 → 2,8 GB.
- **30 min volando** (`--prueba-vuelo` con `ALAS_PRUEBA_PICAR=1`, como la
  base de §7.2): plana entre 3,0 y 3,5 GB (3,3 GB al final), contra
  4,9–5,1 GB antes; los lotes del picado no se juntan. La meta de 2,5 GB
  todavía no se alcanza: lo que queda va con el resto de §8. Una
  medida anterior dio 6,5 GB por una fuga del picado (`picar.md` §5, ya
  arreglada).
- **Dónde están los 3,3 GB** (MemLog por etapa de carga y contadores a
  los 29 min, misma corrida):
  - Hasta los puntos de interés (atlas, terreno, mar, pasto,
    escenografía): 0,67 GB.
  - **Precalentamiento de shaders: +1,38 GB** (0,67 → 2,05). La otra
    sombra suma 0,62; la pasada 0, 0,42; la pasada 1, 0,34. Son los
    programas GL compilados y lo que el driver guarda de cada pipeline.
  - Terreno visible: ~98 parches × ~2,1 MB × 2 copias ≈ 0,4 GB.
  - Pool del picado: 113 MB vivos + 190 MB libres.
  - El resto, ~0,7 GB, crece volando (texturas y mallas de lo que se
    carga).
- **Mejor candidato para los 0,8 GB que faltan:** el precalentamiento.
  Primero contar los pipelines distintos por pasada y sacar las
  variantes que no se usan o se repiten (la otra sombra sola son 0,62
  GB). Segundo, recortar a 64 MB lo libre del pool (~0,13 GB).

### 7.5 Dónde están de verdad los 0,8 GB (2026-12-18)

El candidato de §7.4 era falso. Medidas con `--prueba-vuelo` y
`ALAS_PRUEBA_PICAR=1`, privada en MB:

- **Precalentamiento A/B (7 min):** normal 3021, sin la otra sombra
  3345, una sola pasada 3010, sin precalentar 3040. Los pipelines a los
  6 min: 62 / 58 / 62 / 53. Lo que el precalentamiento reserva lo
  reservan igual los primeros cuadros sin él (subidas GL perezosas,
  render targets). Sacarlo no ahorra nada y vuelve los tirones.
- **Reparto (build profile, minuto 5, privada 3091):**
  - El heap de Dart es solo ~280 MB: la arena de flutter_scene 31,
    las geometrías con huesos ~19, la rejilla de cuevas v2 11,6, el
    coloso 7,7, las matrices de instancias 5,5.
  - El heap de Windows (malloc del motor, Impeller y ANGLE):
    1221 MB reservados, 1046 ocupados (651 en bloques grandes, las
    copias de CPU de los buffers).
  - El resto, ~1,5 GB, es VirtualAlloc privado fuera de los heaps: el
    driver (copias de los buffers y texturas) y el heap de Dart.
  - Herramientas: `ALAS_HEAPSNAP=<min>` escribe `heap.dartheap` junto
    a memlog.txt (solo en profile) y el reparto de Windows (`MemLog`,
    `_Windows`).
- **Lo libre del pool del picado (`ALAS_POOL_LIBRE_MB`, 10 min):**

  | Tope libre | Privada media min 1–9 | Pico |
  |---|---|---|
  | 192 MB (hoy) | 2909 / 2998 (dos corridas) | 3229 |
  | 32 MB | 2575 | 2775 |

  Cada MB libre cuesta ~2 MB privados (copia de Impeller + driver):
  recortarlo ahorra **~0,35–0,4 GB** y deja la media en la meta
  (≤ 2,5 GB). **Pendiente antes de cambiar el valor por defecto:** una
  de las dos corridas con 32 MB se cerró sola a los 2 min sin dejar
  error en el memlog. Falta repetirla, ver si es el tope (más buffers
  nuevos al picar) o casualidad, y medir los tirones al picar.

## 8. Pendiente

- Medir en la PC del dueño (pregunta antes) y optimizar lo que no cumpla.
- Medir a pie y en el mar (el autopiloto solo vuela).
- Validar el modelo con la 1060 del amigo.

### 8.1 Fase 2: el costo fijo del cuadro (entrada, 2026-12-17)

Medido con `--foto-cueva` v3 (release, cuevas v3, partes finas de
`SubLaps` y CPU por pase; `cuevas_v3.md` §6.1), volando bajo tierra a
25 u/s contra caminando por la caverna:

- **Es CPU del hilo del juego.** Volando: build mediana 20–24 ms, p90
  29–35; raster 2–2,4 ms. 42–47 FPS (v2: 47). Caminando: 60 FPS.
- **Tick: 8–12 ms volando** (caminando, 3–5). En los cuadros de más de
  20 ms:
  - recursos 4,8–5,7 ms. Adentro va el picado, 3,8–4 ms:
    - trozos 2,1, de los que las secciones de cueva son 1,4 (la lista
      de secciones cada 0,5 s);
    - techo y cáscara, 1 ms.
    - El resto de recursos, ~1,5 ms: caza, granja y la vista de los
      recursos, que cargan lo nuevo al avanzar.
  - criaturas 1,1–1,3 ms (las salvajes, 0,9);
  - física 1,1 y cámara 1,0 ms.
- **Render: 11–15 ms volando** (caminando, 7–10). El pase principal
  ~5,2 ms y el de profundidad ~3,2 ms. Draws: principal 135–146 y
  profundidad 115–126; caminando, 72 y 54. Lo de más son secciones de
  cueva sueltas: los lotes se arman detrás del viajero.
- **Fijo en cualquier lado:** ~100 draws del mundo que no se ven bajo
  tierra pero se mandan igual (casas de aldea 31, escenografía 25,
  aldeas 14, plumas 12, santuarios 11).
- **Qué se haría:**
  - repartir en cuadros la carga de recursos y criaturas al avanzar;
  - la lista de secciones de cueva, incremental;
  - no mandar bajo tierra lo de la superficie que no se ve.
  - Las partes finas se atribuyen con un cuadro de atraso: sirven para
    comparar, no como suma exacta.

## 9. 60 FPS sostenidos tras una hora de juego (Borrador, 2026-12-18)

### 9.1 El problema

Medido por el dueño en release (obra-v3 77aef51):

- Recién abierto, el prado con el martillo y una torre de 8 piezas
  corre a 60 FPS, de día y de noche.
- Tras un rato de juego, la misma escena cae a 29–30 FPS, con cuadros
  de 53–68 ms.
- A la hora, el proceso ocupa 3,9 GB privados (~2,8 al arrancar) y usa
  ~1,6 núcleos.

30 FPS justos es la sincronía vertical partida a la mitad: basta que
el cuadro pase de 16,6 ms para que caiga a 33. No hace falta un
derrumbe, solo que algo crezca un par de ms con el tiempo.

**Meta:** 60 FPS firmes en calidad media-alta en una GTX 1060 con
8 GB, también después de una hora, y una memoria con techo.

### 9.2 Qué crece al jugar (lectura del código)

Ninguna lista gigante se recorre cada cuadro. Casi todo lo que carga
por distancia ya descarga, o tiene tope: parches, escenografía, pasto,
fauna, peces, huellas, partículas, voces y 200 objetos sueltos. Lo que
crece con lo que el jugador hizo es esto:

1. **Troncos talados** (`WorldChanges.logs`). Solo se van si se
   parten o se deshacen. `CampController` los recorre 3 veces por
   cuadro (`_updateLogs`), a 120 Hz al empujarlos (`_shoveLogs`) y en
   cada subpaso de la física (`_logPush`).
2. **Estado de árboles, rocas y bayas** (`hits`, `felled`, `chipped`,
   `berries`, `taken`, `planted`). El guardado salta lo ya curado o
   rebrotado, pero en memoria queda. `_updateBerries` y
   `PlantedTreesView` los recorren cada cuadro; `_scan`, hasta 10 veces
   por segundo.
3. **Un buffer de GPU nuevo por hachazo** (`TreeCutView._applyNotch`):
   memoria que espera al GC (§7.2).
4. **Las ops de picar** (`ops.placed`). Se recorren cada 0,5 s y se
   serializan cada 10 s, junto con cachés que solo se vacían al cambiar
   de planeta.
5. **Las piezas de todas las bases**: se recorren cada cuadro
   (`_syncView`, `_aimNow` con el martillo), aunque la base esté lejos.

Ninguna de estas, sola, explica 16 ms: hay que medirlas antes de tocar.

### 9.3 La prueba (`--prueba-rendimiento <carpeta> [--minutos N]`)

- Arranca en el arenero (`--prueba`) y juega sola:
  - **Fases de 40 s:** quieta, caminando en círculo, con el hacha, con
    el pico y con el martillo. Con cada herramienta camina lento,
    girando, y la usa: hacha cada 0,9 s, pico cada 0,5 s, martillo
    cada 1,5 s.
  - Cada vuelta suma 3 h al reloj, así pasa por el día y la noche.
- **Cada 30 s anota en `prueba_rendimiento.txt`:**
  - los FPS reales (entre vsyncs), el cuadro p95 y el peor;
  - la memoria privada;
  - las cachés de `MemLog`: nodos de la escena, draws, instancias, tick
    y render promedio, troncos, talados, golpes, bayas, piezas, bases,
    ops de picar y el pool.
- **Falla (código 1) si:**
  - el promedio, sin el primer minuto, baja de 58 FPS; o
  - la memoria del último tercio supera en más de 150 MB a la del
    tercio del medio (crece sin techo).
- `ALAS_MEMLOG_SEG=30` hace lo mismo en una partida a mano.

### 9.4 Qué se hace (dirección del dueño), por etapas medidas

Cada etapa se mide con §9.3 antes y después. No se baja la calidad.
Nada aparece ni desaparece de golpe: todo con fundido.

1. **Limpieza.** El loot, los troncos y las piezas sueltas en el
   suelo:
   - se funden y se borran a los ~2 min sin que nadie los toque;
   - liberan su memoria (nodos y buffers);
   - el estado curado o rebrotado (§9.2 punto 2) se poda también en
     memoria, no solo al guardar.
2. **Culling.** No se dibuja ni se actualiza lo que no se ve o está
   lejos:
   - bases, piezas y troncos solo cerca (por celda, no recorriendo
     todo);
   - criaturas y efectos fuera de la vista, a ritmo bajo.
3. **Chunks como Minecraft.** El mundo carga y descarga por trozos
   alrededor del jugador:
   - la distancia de dibujado (cantidad de chunks) es una opción;
   - más allá, solo montañas y titanes, con niebla tipo BotW;
   - lo de cada chunk (escenografía, recursos, construcciones,
     criaturas) vive y muere con él.

### 9.5 Medidas

Todas en esta PC (RTX 5070 12 GB), release, con los ajustes del dueño
(el arenero copia `ajustes.json`: calidad alta, FOV 100, herramientas
dev).

| Corrida | Qué hizo el bot | FPS prom. | p95 | Memoria privada |
|---|---|---|---|---|
| 12 min, obra-v3 9a0309c | casi nada (1 hachazo, 0 piezas) | 59,7 | 16,7 ms | 2335 → 2586 MB |
| 30 min, obra-v3 681eb54 | 10 árboles, pico, martillo sin piezas | 59,8 | 16,7 ms | 2,70–2,81 GB, plana |
| 45 min, obra-v3 681eb54 | 92 árboles (hasta 250 u), 63 piezas con huecos X, pico, día y noche | 59,3 | 16,7 ms | 2,47 → 3,3–3,5 GB desde el min 15 |

- En ninguna cae a 30 FPS. Tick 3–5 ms y render 7–11 ms sin tendencia;
  las ventanas peores (54–57 FPS) son al talar o picar, y un tirón de
  1,4 s talando (min 12).
- La memoria sube ~10 MB por árbol talado (troncos, tocón, muescas) y se
  estabiliza: lo mismo que vio el dueño (3,9 GB a la hora), sin bajar
  los FPS en esta PC.
- Falta: cámara libre (B), entrar a cuevas, criaturas y monturas, y la
  partida real del dueño con `ALAS_MEMLOG_SEG=30`.
- Prueba: `--prueba --entrar --prueba-rendimiento <carpeta> --minutos N`;
  el bot tala parado delante del árbol, pone pisos y paredes con el
  martillo (abre huecos con X) y pica mirando al suelo.

### 9.6 Etapa 1: la limpieza (2026-12-18)

Pedido del dueño: lo que queda tirado se va solo y libera su memoria.
Cambia `recursos.md` §6, donde los sueltos no desaparecían.

- **Qué se va:** los troncos talados (enteros y cortos) y los objetos
  sueltos.
  - No se van los tocones (rebrotan solos), ni las fogatas, lechos y
    trampas colocados, ni las piezas de obra.
- **Cuándo:** a los **120 s** de la última vez que alguien los tocó
  (`WorldChanges.expireAfter`). Tocar es:
  - para un tronco: nacer (caída o partido), un hachazo o un empujón
    que lo mueve (`tronco`);
  - para un suelto: caer, o que se le junte otro igual por el tope de
    200.
- **Fundido:** en sus últimos **1,5 s** se achica hasta desaparecer
  (`WorldChanges.fadeOf`, suave como el de entrada del campamento). Lo
  que vuela a la mano no se funde.
  - El tronco recién talado se dibuja con la malla del árbol cortado
    (`recursos.md` §5.11), así que se achica con ella (`TreeCutView.poseTop`,
    `fade`).
- **Coop:** lo decide el anfitrión.
  - Cada 2 s, si hay vencidos, pide `vencer`; la autoridad los calcula
    con su hora (no se cree al pedido) y emite `vencido` con los ids.
  - Todas las PCs lo aplican y su vista los quita, con lo que se libera
    su nodo, su instancia y su malla.
- **Guardado:** cada tronco y suelto guarda `v` (la hora del último
  toque). Lo guardado antes no lo tiene y cuenta desde la carga: los
  troncos acumulados de partidas viejas se van a los 2 min de entrar.
- **Poda del estado curado:** cada 10 s, cada PC quita de su memoria lo
  mismo que el guardado ya salteaba (`WorldChanges.prune`):
  - golpes curados;
  - bayas y tomados que rebrotaron;
  - árboles que volvieron a crecer.

  No cambia lo que se ve ni lo que se guarda, así que no necesita
  cambio del anfitrión. Así `_updateBerries`, `PlantedTreesView` y
  `_scan` (§9.2) dejan de recorrer lo viejo.
- **Medida** (§9.3, 45 min, el mismo guion: 92 árboles, 63–64 piezas):

  | | Antes | Después |
  |---|---|---|
  | Troncos en el mundo | crecen hasta 92 | 0–10 |
  | Memoria media, min 15–45 | 3335 MB | 3310 MB |
  | FPS promedio | 59,3 | 59,1 |
  | Tirones > 0,9 s | 4 | 3 |

  - Lo que se va está bien. La memoria casi no baja (−25 MB, dentro del
    ruido): los troncos no eran lo que pesa.
  - Los tirones caen en los mismos momentos en las dos corridas (min 5
    y 12 con el hacha, 12,5 y 15,5 con el pico; 0,9–1,8 s). Coinciden
    con el bot saltando a un árbol a hasta 250 u (carga de una zona
    nueva de golpe). Los del pico, falta ver si son cuevas.

### 9.6.1 De qué son los tirones (2026-12-19)

La prueba anota ahora cada cuadro de más de 250 ms en `tirones.txt`:
- sus partes del tick y su render;
- el reparto de Flutter: build (hilo de la UI), raster y espera.

En dos corridas de 16 min, los 6 tirones (0,6–1,9 s) son iguales:

- tick 18–64 ms, render 11–16 ms, raster 1–5 ms, 0 pipelines nuevos;
- el resto, 0,5–1,8 s, es **espera**: el hilo de Dart estuvo ocupado
  fuera del cuadro (otra tarea de la cola de eventos o el GC).
- Todos caen en la fase del hacha, justo después de que el bot salta a
  un árbol a hasta 250 u. Los «del pico» de §9.6 eran el final de esa
  misma ventana.

No son la tala, el dibujo ni la GPU: es lo que llega al cambiar de zona
(resultados de los isolates que se procesan al volver, o el GC con
~3 GB). Montado y rápido le puede pasar al jugador. Lo siguiente es
medir cada respuesta de isolate que vuelve y cada pausa del GC.

**Seguimiento (2026-12-19).** Se descartó, una por una:

- **Ninguna tarea de Dart dura eso.** La zona `ALAS_LENTOS`, que mide
  timers, futuros y mensajes, no encontró tareas largas en los tirones.
- **No es el GC.** `VmProbe`, en una build profile, da pausas de 15 ms
  como máximo, unos 100 ms en total en cada ventana de tirones.
- **El hilo de la UI está parado de verdad, pero sin gastar CPU.** El
  vigía `StallWatch` (`parado.txt`) midió paradas de 0,4–2,8 s con
  0–63 ms de CPU de la UI, mientras el proceso usaba ~4,7 núcleos.

La UI espera a otros hilos del proceso.

- **Sospecha:** el GC en ocio que el motor pide entre cuadros tiene que
  frenar a todos los isolates del grupo. Un worker metido en algo que no
  se interrumpe (copiar un mensaje enorme con `send`) lo hace esperar.
- **Siguiente:** `ALAS_ENVIOS` mide cada `send` de los workers
  (escenario, picado, obras, titanes).
- **Ojo:** las corridas del 19 a la madrugada (29–53 FPS de promedio)
  se hicieron con el dueño jugando otro juego pesado. Los promedios no
  valen; lo que se ve dentro del proceso, sí.

Además: en 16 min la memoria todavía sube (FALLA el tope de 150 MB). En
45 min se aplana desde el min 15. La prueba de memoria necesita 30 min
o más.

### 9.6.2 El culpable: crear isolates en pleno juego (2026-12-19)

- **Ni los `send` ni el GC.** `ALAS_ENVIOS` no encontró ningún `send`
  de más de 30 ms. Los 4 workers de esa sospecha (escenario, picado,
  obras y titanes) quedan descartados.
- **Se frena todo el grupo.** En los parones, el vigía (que corre en
  otro isolate) también se congela. Mientras, 8–10 hilos del pool de la
  VM de Dart (todos arrancan en `flutter_windows.dll+0xfa3f18`) queman
  ~7,7 núcleos. No son ANGLE ni el driver.
- **Reproducido fuera del juego** (un exe AOT suelto):
  - mientras el isolate principal asigna memoria, cada `Isolate.run` o
    `compute` lo congela ~80–110 ms;
  - 10 a la vez: 0,8–0,9 s. Escala con la cantidad, no con lo que hace
    cada uno;
  - mandarle el mismo trabajo a isolates ya creados: 0 ms;
  - sin asignar memoria no se congela.
- **En el juego**, al saltar de zona se pedía un `compute` por trozo:
  recursos, nenúfares, parches del terreno, la copia del árbol que cae,
  hitos, aldeas, criaturas y el mar. Eran decenas a la vez: el tirón
  de 0,5–1,5 s.

**Regla: en pleno juego no se crea ningún isolate.** Nada de `compute`
ni de `Isolate.run`. El trabajo va a `WorkerPool`
(`src/Core/Workers/WorkerPool.cs`), cuyos isolates se crean en la
carga y viven toda la partida. Solo se permiten donde corren una vez,
en la pantalla de carga (el atlas, el terreno visible, los planes de
aldeas, arenas y pistas, los recursos del escenario) o en herramientas
aparte. `pruebas/Gen/Test/Core/NoSpawnInGameTest.cs` revisa `src/` y falla con
cualquier otro archivo que no esté en su lista. Las pruebas corren desde la
carpeta de este proyecto y no leen nada del juego viejo (2026-12-31).

- **Dos pools,** para que lo lento no demore lo cercano:
  - `WorkerPool.shared` (4 isolates con 12 núcleos o más; si no, 2–3,
    nunca más que núcleos − 4):
    trozos alrededor del jugador (recursos, nenúfares, parches del
    terreno, la copia del árbol que cae).
  - `WorkerPool.heavy` (1–2): mallas de aldeas, leyendas, hitos y
    criaturas, el mar y las pistas.
- **Cada isolate hace un trabajo a la vez;** el resto espera en la cola
  del pool, por orden de llegada.
- **La prueba anota** los trabajos que esperaron más de 250 ms, la peor
  espera de cada pool y los cuadros de más de 16 ms según la fase (UI,
  raster o espera).

Primera medida (13 min, solo los recursos en el pool): el peor cuadro
bajó de 1467 ms a 67 ms y no hubo ningún parón de más de 300 ms. Quedó
una ventana de 30 s a 41 FPS (cuadros de 33 ms seguidos) justo después
de un salto: lo que antes llegaba de golpe ahora llega de a poco. Se
mide en la corrida con todo el juego en el pool.

Con todo el juego en el pool (13 min, release, 2026-12-19):

| | Antes (isolate por trozo) | Después (pool) |
|---|---|---|
| Parones de la UI de más de 300 ms | 4 (0,9–1,4 s) | 0 |
| Cuadros de más de 250 ms | 5 | 0 |
| Peor cuadro | 1467 ms | 83 ms |
| FPS promedio | 58,3 | 58,0 |
| Memoria, sube en el último tercio | 130 MB | 154 MB |

- La ventana de 41 FPS no volvió: lo peor fue 50–54 FPS en el pico,
  igual que antes.
- **Cola:** en `shared`, 120 trabajos esperaron más de 250 ms y el peor,
  512 ms. Pasa justo después de cada salto del bot, que pide de golpe
  toda una zona; a pie o montado llega de a poco. En `heavy`, la peor
  espera fue 956 ms (aldeas y criaturas, que entran con fundido).
- **Memoria:** 154 MB pasa el tope por 4. En 13–16 min la memoria
  todavía sube (§9.6.1); la prueba que vale es la de 45 min.

### 9.7 Etapa 2: el culling (diseño; Aprobado por el dueño 2026-12-19)

Pedido del dueño: no dibujar ni actualizar lo que no se ve o está
lejos. Lo que ya hay:

- La escena descarta lo que cae fuera de la vista (frustum):
  ~1100 descartados por cuadro.
- Las obras pasan a una malla fundida lejos (60/70 u con margen).
- Escenografía, pasto y fauna cargan y descargan por distancia.

Lo que falta lo dice el censo de la prueba (`censo.txt` cada 30 s:
mallas, en la vista y con sombra por rama de la escena). Diseño, por
partes medidas:

1. **Un radio por tipo, con margen y fundido.** Cada rama de la escena
   (aldeas, santuarios, plumas, casas, puntos de interés, criaturas,
   troncos y sueltos) tiene:
   - un radio de dibujo y otro, más corto, de sombra;
   - margen para no alternar (como las obras: entra a 60, sale a 70);
   - fundido de escala de 0,4 s al entrar y al salir (§9.6). Nada
     aparece ni desaparece de golpe.
2. **La distancia de dibujado es una opción** (Esc → Gráficos, como el
   límite de FPS): Corta, Media o Larga multiplican los radios por 0,7,
   1 o 1,4. Más allá, solo montañas y titanes, con la niebla tipo BotW
   (punto 3, chunks).
3. **Actualizar solo cerca.** Lo que se mueve o se anima lejos o fuera
   de la vista va a ritmo bajo o se congela:
   - criaturas, aldeanos y partículas a 1/4 del ritmo pasado el radio de
     dibujo;
   - nada fuera del radio.
   - La física no: sigue a paso fijo (`alas-del-reino-fisica-paso-fijo`).
4. **Recorrer por celdas, no todo.** Troncos, sueltos, bases y piezas
   se buscan en una grilla de celdas de 32 u alrededor del jugador. Hoy
   `_updateLogs`, `_shoveLogs`, `_logPush`, `_syncView` y `_aimNow`
   recorren todo (§9.2).
5. **Bajo tierra**, lo de la superficie que no se ve no se manda:
   - casas, aldeas, santuarios, plumas y escenografía, ~100 draws
     (`cuevas_v3.md` §6.1);
   - con el mismo fundido al entrar y salir de la cueva.

Cada parte se mide con §9.3 (draws, render, tick y FPS) antes y
después, y se queda solo si baja algo medido sin cambiar lo que se ve
de cerca.

#### 9.7.1 Medidas de partida (2026-12-19)

- **El build de la UI es el juego, no los widgets.** El build de
  Flutter promedia 18,5–21 ms por cuadro. El tick del juego más el
  render de flutter_scene suman 18–20 ms de eso, así que los widgets
  cuestan menos de 1 ms. Hay widgets que se reconstruyen cada cuadro
  sin necesidad (las marcas de nombres, el HUD de vuelo, el aviso de
  pesca), pero son baratos y van en cola. Lo que pesa es el render:
  12–19 ms de CPU para ~450–545 draws.
- **Censo por distancia** (`censo_lejos.txt`): draws en la vista por
  rama y por tramo (<100, <300, <800 u, más lejos, sin caja).
  - Más allá de 800 u: 19–27 parches del terreno, 8–9 de aldeas y 2–5
    de santuarios.
  - Siempre, sin caja: 60 de casas de aldea y 28–46 de escenografía
    (instanciadas), y 13–44 de criaturas. Las criaturas tienen
    esqueleto y flutter_scene no las descarta por la vista.
- **La prueba anota además** `buildMs10`, `rasterMs10`, `juegoMs10` y
  los cuadros lentos por fase (UI, raster o espera).

**Etapa 1, criaturas fuera de la vista: medida y descartada.**

- **Qué hacía:** no dibujar ni posar las criaturas fuera de la vista,
  con un margen de un cuerpo más 10°. Las que dan sombra se quedaban.
- **Cómo se midió:** 30 min, con la etapa prendida y apagada en vueltas
  alternas de la misma partida (`ALAS_AB`).
- **Resultado:**
  - draws: 432 → 424 (−2 %);
  - render: 12,8 → 12,6 ms, dentro del ruido;
  - tick: 5,4 → 5,0 ms;
  - FPS: 50,5 → 51,3, con la máquina cargada por otros programas.
- **Por qué no rinde:** casi todas las criaturas que se dibujan están
  cerca (radio de 110 u) y delante. Las de al lado dan sombra y se
  quedan.

No pasa la regla de arriba (no baja nada claro), así que no se queda.
Las siguientes etapas apuntan a lo que sí suma draws: las casas de
aldea instanciadas, el terreno y las aldeas lejanas. Usan la distancia
de dibujado.

**Distancia de dibujado:** ya es una opción de Esc → Gráficos (Corta,
Media o Larga: ×0,7, ×1 o ×1,4), guardada en los ajustes
(`DrawDistance`). La usan las etapas que vienen.

#### 9.7.2 Etapa 2: casas de aldea lejanas (2026-12-21), medida y descartada

- **Qué hacía:** recortaba por la vista las casas unidas de aldea y las
  sacaba de la escena pasado el fin de su fundido, con margen.
- **Cómo se midió:** 45 min, con la etapa prendida y apagada en vueltas
  alternas de la misma partida (`ALAS_AB`), y fotos iguales con y sin
  ella.
- **Resultado:**
  - draws: 447 → 442;
  - render: 10,4 → 10,2 ms;
  - FPS: 58,8 → 58,6.
  - Es ruido. Los 60 draws de `casas-aldea` del censo no cambiaron:
    son los nodos de la capa instanciada, no las casas unidas.
- **Se queda solo:** la distancia de dibujado escala el alcance de las
  aldeas (×0,7, ×1 o ×1,4, sin pasar de 1900 u). Vale para las aldeas
  que se cargan después del cambio.
- **La etapa 2b** (las mallas base de aldea) no se hace. Rendiría lo
  mismo (8–9 draws pasados los 800 u), y para fundirse tendrían que
  dejar su material PBR, lo que cambiaría cómo se ven de cerca.

**Memoria a 45 min (la misma corrida):** pasa. La privada arranca en
2,6 GB, llega a 3,77 GB y termina en 3,31 GB: el último tercio queda
152 MB por debajo del medio (tope: subir 150 MB).

**Conclusión de §9.7:** con 440–450 draws y 10–13 ms de render, el
recorte ya no rinde. flutter_scene descarta por la vista todo lo que
tiene caja, y las ramas sin caja (las criaturas y las casas de aldea)
se dibujan casi siempre cerca. El costo está repartido entre muchas
ramas cercanas, no en las lejanas.

### 9.8 Vegetación cercana y pasto: dónde se va el costo (Aprobado por el dueño, 2026-12-21: pidió la vegetación y el pasto, y la distancia de dibujado tipo Minecraft)

**Meta.** Más margen en una GTX 1060 sin cambiar cómo se ve. El pino y
los arbustos actuales no cambian de forma ni de look.

**Método:**

- `ALAS_DESGLOSE=1` en la prueba de rendimiento. Cada 30 s se captura
  el grafo de render (`Scene.captureRenderGraph`, sin imágenes) y se
  anota en `desglose.txt`:
  - el CPU de cada pase;
  - por rama, los draws y triángulos de color, sombra y profundidad
    previa;
  - los 12 draws más grandes.
- En cada fase quieta, la vegetación (`scenery`) y el pasto
  (`grass-v2`) se esconden 6 s cada uno, entre tramos de base. Cada
  tramo anota su hora en `tramos.txt`.
- Mientras tanto, nvidia-smi anota el uso y el reloj de la GPU cada
  250 ms. El costo de la GPU sale como en §5 (uso × cuadro ×
  reloj/reloj máximo) y se pasa a una 1060 con `GpuModel`
  (5070 → 1060: ×3,9).
- Dos corridas, de 20 y 10 min, con release y vsync, en la máquina del
  dueño (RTX 5070, Ryzen 5 5600).

**Dónde se va el tiempo de la CPU del render** (8,3 ms por cuadro, más
4,5 ms del tick):

| Pase | CPU (ms) |
|---|---|
| ScenePass (color) | 3,6 |
| DepthPrepass | 2,8 |
| PlanarReflectionCapturePass (agua) | 1,5 |
| ShadowPass | 1,4 |
| Bloom y rayos de sol | 0,25 |

En un Ryzen 5 2600 (1,47× más lento por núcleo, §5) el hilo de la UI
pasa de los 16,7 ms. **En la máquina recomendada manda la CPU, no la
GPU.**

**Por rama, en un cuadro típico** (draws/triángulos):

| Rama | Color (+ reflejo) | Sombra | Profundidad |
|---|---|---|---|
| Terreno | 63 / 4,1 M | — (estática) | 35 / 2,1 M |
| Pasto | 6 / 2,3 M | — (ya sin sombra) | 3 / 1,2 M |
| Vegetación (`scenery`) | 39 / 0,33 M | 37 / 0,10 M | 18 / 0,26 M |
| Casas de aldea | 50 / 28 k | — | 50 / 28 k |
| Criaturas | 28 / 54 k | 20 / 44 k | 28 / 54 k |

- **El terreno:** cada parche de los dos niveles más finos tiene 135 k
  triángulos (256 × 256 celdas). El siguiente tiene la mitad por lado
  y los demás, un cuarto (§7.3). Todos tienen caja, así que
  flutter_scene los recorta por la vista.
- **El pasto:**
  - ya no da sombra;
  - se dibuja en el color, en la profundidad previa y en el reflejo del
    agua (cada anillo aparece dos veces en el color);
  - tres anillos con fundido: denso hasta 16 u, medio hasta 36 y ralo
    hasta 52.

**Lo que cuesta esconder cada rama** (6 tramos, contra la base de al
lado):

| Rama | GPU 5070 | GPU 1060 (estimada) | CPU del hilo de la UI |
|---|---|---|---|
| Vegetación | 0,67–0,88 ms (de 2,8–3,4) | ~2,6–3,4 ms | 1,3–1,7 ms |
| Pasto | ~0 (ruido, ±0,4 ms) | ~0 | ~0 |

**Lectura:**

1. **El pasto casi no cuesta.** Sus 2,3 M de triángulos son vértices
   baratos para la GPU. Donde no hay pasto se pinta el suelo igual, y
   no tiene draws que pesen en la CPU. Recortarlo no rendiría.
2. **La vegetación es lo caro de esta parte**, sobre todo en la CPU.
   Son unos 94 draws instanciados, y cada uno recorre sus instancias
   contra la vista en cada pase (color, profundidad, sombra y reflejo).
   En la GPU es ~20 % del cuadro.
3. **La profundidad previa** cuesta casi tanto en la CPU como el color.
   El reflejo del agua cuesta 1,5 ms (en la prueba había un lago a la vista).

**Las etapas candidatas** se proponen al orquestador antes de
programarlas. Cada una se mide con A/B en la misma partida y fotos lado
a lado.

#### 9.8.1 Etapas A y B: medidas, sin objetivo

- **A (recorte por instancia de la vegetación):** no hay de dónde
  sacar.
  - Son pocas instancias: rocas ~1700, matas ~900, bayas ~300 y
    árboles 50–250.
  - El costo es por draw: unos 17 µs de CPU, contando los 474 draws
    del cuadro. La vegetación hace 66 draws (31 color, 22 sombra, 13
    profundidad).
  - Las sombras ya se recortan con el frustum de la luz, cascada por
    cascada.
- **B (sacar cosas de la profundidad previa):** cambia lo que se ve. Su
  textura la leen las nubes a media resolución, los rayos de sol y el
  SSAO.
- **Para después (anotado):**
  - Juntar parches vecinos del terreno del mismo nivel: ~60–70 draws
    menos, ~1,1 ms. Toca el streaming, los fundidos y el picado, y
    duplica la memoria del grupo.
  - Juntar las criaturas (un draw por criatura y pase): ~0,7 ms. Pide
    una textura de huesos compartida en flutter_scene.

#### 9.8.2 Etapa C: la distancia de dibujado estira la vegetación y el pasto (2026-12-21)

- **Pasto:** los anillos y el fundido del shader (`reach`) se
  multiplican por la distancia (×0,7, ×1 o ×1,4). Las briznas se
  siguen yendo antes del borde del anillo.
- **Matas y piedras chicas:** el fundido de salida (`out_scale` en
  `scenery.gdshader`) se multiplica por la distancia. Con Larga llegan a
  154 y 168 u, dentro de los parches cargados.
- **Peñones e impostores lejanos:** solo se acercan (Corta). Con Larga
  quedarían más allá de lo cargado.
- **Sin cambio en ninguna opción:** el paso del árbol al impostor (80–92
  u, medido con fotos) y los cambios de nivel de detalle.
- **Media no cambia:** todos los factores valen exactamente 1,0 y
  multiplicar por 1,0 es exacto. La foto no sirve de prueba: dos fotos
  de Media a 6 s distan entre sí lo mismo que Corta de Larga, por el
  viento del pasto y las nubes.
- **Costo** (A/B en la misma partida, fuera de las fases quietas):

  | Distancia | Render (ms) |
  |---|---|
  | Corta | 9,3 |
  | Media | 9,7 |
  | Larga | 10,7 |

#### 9.8.3 Etapa A': espejos solo a la vista (2026-12-21), medida y descartada

- **Qué hacía:** prendía el espejo del lago y el del mar solo si su agua
  entraba en la vista del cuadro. Para el mar se usaban esferas de agua
  armadas en el pool al recentrar el casquete.
- **Hallazgo:** el pase del reflejo (1,3–2,5 ms) es el del mar; el del
  lago no se prendió en ninguna corrida.
- **Por qué no rinde:** en la costa hay mar dentro del horizonte en casi
  todas las direcciones. Aunque una loma lo tape, entra en el frustum, y
  el recorte por la vista no sabe de lomas. En la corrida A/B el espejo
  quedó prendido el 100 % del tiempo con la etapa y sin ella (render
  10,2 contra 10,5 ms: ruido). Tierra adentro ya se apagaba (§7.1).
- **Resultado:** se descarta.

**Total de §9.8 en Media:** la CPU del render (9,7–10,4 ms) y los draws
(~440–475) quedan como estaban. De las etapas que no cambian la imagen,
ninguna tuvo de dónde sacar. El margen para la máquina recomendada
viene de la opción: con Corta el render baja ~0,4 ms. Lo próximo con
más ahorro es juntar parches del terreno (§9.8.1, ~1,1 ms).

### 9.9 Lo que sirve de nueve videos de técnicas (Borrador, 2026-12-26)

El dueño pasó nueve videos de cómo lo resuelven otros juegos. Se
contrastaron con el código. **Hoy el cuadro lo gasta la CPU armando
dibujos** (440–475 por cuadro, ~17 µs cada uno, §9.8), no la GPU: lo que
no baja dibujos ni cuentas por cuadro no sube los FPS, aunque embellezca.

| Video | Ya lo hacemos | Lo que falta |
|---|---|---|
| No Man's Sky, terreno | Niveles, fundido con punteado, trozos sin vecinos | Juntar parches vecinos en un dibujo (§9.8.1) |
| Minecraft, mundo | Semilla, trozos, temperatura y humedad | Nada |
| Factorio, cintas | Cultivos y estaciones por tiempo, no por cuadro | La base lejana pierde su producción |
| Rain World, criaturas | Lejos solo piensan, a 1 Hz, sin cuerpo | Nada: esconder las de atrás se midió y no rinde (§9.7.1) |
| Spore, animación | Patas con apoyo calculado, paso según el largo | Pasos por grupos con seis o más patas |
| Ghost of Tsushima, pasto | Viento en la GPU, ralo de lejos, recorte por tesela | Matas que comparten rumbo; brizna curva de cerca |
| Sea of Thieves, mar | Ocho olas con punta, dos colores, tormenta | Espuma donde el agua se junta |
| Teardown, romper | Huecos en el terreno, árboles que caen | Derrumbe de casas: decidido que no (`construccion_v3.md`) |
| Cajas de golpe | Arranque, golpe y recuperación | Cajas a favor del jugador; verlas en pantalla |

**Orden propuesto**

1. **FPS: juntar parches del terreno.** Hecho (§9.10): 37 dibujos y
   0,27 ms menos. La estimación de ~1,1 ms era alta: todo el terreno
   cuesta 0,73 ms.
2. **FPS: el mismo camino con los demás dibujos repetidos.** Contar primero
   cuáles son por tipo.
3. **Vista: el sol a través de las copas** (`vegetacion_matematica.md`
   §3.17). Sin dibujos nuevos.
4. **Vista: matas de pasto con rumbo propio** y brizna curva en el anillo
   de cerca. El pasto entero cuesta ~0 ms hoy; hay margen.
5. **Vista: espuma donde el agua se junta** (el jacobiano de las olas).
6. **Juego: cajas a favor del jugador** y `--choques` con las de combate.
7. **Juego: la base lejana produce** por tiempo transcurrido.

**Nubes (el texto de Tears of the Kingdom).** Las nuestras son un solo
volumen de verdad, que se atraviesa volando; allá son una capa lejana más
objetos cercanos. Los objetos ya se probaron y el dueño los descartó
(`clouds.md` §8.2). El clima por región, con temperatura, altura y hora,
también está (`clima.md`). Sirve una idea:

- **Preparar antes de llegar:** cargar lo de adelante según el rumbo del
  vuelo, no solo por distancia. Ayudaría con el terreno que tarda en
  afinarse tras un salto largo.

### 9.10 El terreno lejano en un dibujo (Implementado, 2026-12-26: el dueño eligió «primero los FPS»)

**De dónde sale.** Al ras hay ~50 parches y ~25 a la vista. De esos, 13
son de los cinco niveles toscos: todos con 64 celdas por lado, ~140 kB
cada uno.

- **Juntar de a cuatro hermanos no rinde** (simulado en 150 lugares): 25
  a la vista → 22. Alrededor de la cámara casi nunca quedan los cuatro
  hermanos en el mismo nivel.
- **Juntar todos los lejanos en uno**, sí: `FarTerrainGroup`.

**Cómo.**

- Los vértices empacados de los parches a tres niveles o más del más fino
  se copian seguidos en un buffer del pool, 6 parches por cuadro. Los
  índices se comparten: los de un parche, repetidos hasta 40.
- El grupo se dibuja en el color, la profundidad y el reflejo. Los sueltos
  quedan solo para la sombra (`primitive.visible = false`): las sombras
  guardadas no se rehacen.
- Si cambia algo lejano, el grupo se deshace, el cambio se funde suelto
  como siempre (§7.3) y al terminar se vuelve a juntar. Si cambia solo lo
  de cerca, el grupo sigue.
- En lo hondo de una cueva y con un parche hundido por el picado, van
  sueltos.
- **Memoria:** hasta ~6 MB del grupo, ~4,5 MB de índices y la copia de los
  vértices lejanos en la CPU (~140 kB por parche guardado).
- **Apagarlo:** `ALAS_TERRENO_JUNTO=0`, o el turno `terreno-junto` de
  `ALAS_RAMAS`.

**Medido** (`--medir --calidad media`, RTX 5070, turnos de 1 s con y sin en
el mismo vuelo):

| Qué | ms | Dibujos | Turnos |
|---|---|---|---|
| Todo el terreno, antes | 0,73 | 67 | 74 |
| Lo que ahorra el grupo | **0,27** | **37** | 74 |
| Escenografía | 1,47 | 43 | 13 |
| De ella, los árboles lejanos (8 mallas) | 0,66 | 27 | 37 |
| Mar | 0,43 | – | 12 |
| Casas de aldea | 0,28 | 16 | 13 |

- Los de 12–13 turnos son aproximados: en esa corrida las criaturas
  dieron −0,33 ms, así que el ruido es de ese tamaño. En ella el grupo dio
  0,03 ms; con 74 turnos, 0,27.
- **Fotos** del horizonte a 90 u y a 25 u, con y sin: se distinguen lo
  mismo que dos fotos con el grupo prendido (viento, agua y nubes).

**Probado y descartado: plantas sin recorte por instancia.** Así usan los
datos que ya están en la GPU en vez de copiar las visibles en cada pase.
Cuesta 0,12 ms **más** (37 turnos).

## 10. Optimización completa: cómo funciona por dentro y plan (etapas 0 a 3 hechas, 2026-12-27)

Pedido del dueño: entender todo por debajo antes de optimizar, y usar las
técnicas de los videos (§9.9). Aprobó las etapas 0, 1 y 2 el 2026-12-27:
resultado en §10.7. **La 5 pide su visto bueno con fotos.**

### 10.1 Cuánto falta

`--medir --calidad media` a 1080p, 70 s de día y 70 de noche, d3989d21,
Ryzen 5 5600 y RTX 5070. La 1060 y el Ryzen 2600 son **estimados** (§5 y
×1,47): no se midió en una PC así.

| | Esta PC, media | p95 | Recomendada, media | p95 | Tope |
|---|---|---|---|---|---|
| CPU (lógica + render) | 9,8 ms | 18,4 | 14,4 | 27,1 | 16,7 |
| GPU | 3,1 ms | 5,5 | 11,9 | 21,4 | 16,7 |

- En el procesador recomendado, ~32 % de los cuadros no llegaría a 60 FPS.
- **Fallan las dos partes en los picos, no el promedio.** §9.9 decía «la
  CPU, no la GPU»: vale para la RTX 5070, no para la 1060.
- **Meta en esta PC:** CPU p95 ≤ 11,3 ms (−39 %) y GPU p95 ≤ 4,3 ms
  (−22 %).

### 10.2 En qué se va la CPU

| Parte | Media (ms) | En el 5 % más lento |
|---|---|---|
| Pase de color | 1,82 | 4,34 |
| Pase de profundidad | 1,31 | 3,17 |
| Reflejo del agua | 1,03 | 1,91 |
| Sombras | 0,40 | 0,79 |
| Render fuera de todo pase | 1,74 | 3,27 |
| Lógica: recursos (picar, caza, granja) | 0,97 | 2,67 |
| Lógica: criaturas | 0,54 | 1,19 |
| Lógica: pasto | 0,26 | 0,78 |
| Dibujos por cuadro | 251 | 361 |

**Fuera de los pases**, el motor recorre todos los nodos (también los
escondidos), rehace los datos de instancias que cambiaron (~970 por
cuadro; `hojas`, `peleas`, `aldeas` y `bajo-el-agua` cambian en el 100 %
de los cuadros), sube huesos, ajusta el plano cercano y recorta la escena
dos veces porque el agua lee su color.

**Perfil por función** (build profile, muestreador de la VM, 40 s de día y
35 de noche, el mismo vuelo). 1 % ≈ 0,17 ms; el pase de color da lo mismo
que la medición de arriba (1,8 ms), así que la escala es buena.

| Función | Día (ms) |
|---|---|
| **`Node.scenePrePass`: recorrer todos los nodos** | **1,68** (2,1 de noche) |
| — de eso, solo caminar el árbol | 0,72 |
| — revisar mallas e instancias que no cambiaron | 0,66 |
| — volver a esconder lo ya escondido y ticks vacíos | 0,28 |
| Luces del cuadro (`_prepareFrameLighting`) | 0,33 |
| Criaturas | 0,66 |
| Caza y fauna (`WildController`) | 0,49 |
| Granja / picado | 0,27 / 0,17 |
| Teclas: `GetAsyncKeyState`, sondeado dos veces | 0,09 |

- **El recorrido explica casi todo lo de fuera de los pases** y cuesta casi
  lo mismo que el pase de color. No depende de lo que se ve ni de lo que
  cambia: es el caso trivial más grande que hay.
- Un fork ajeno de flutter_scene ya lo resolvió visitando solo los nodos
  que cambian (valentingrigorean/flutter_scene#41): sirve de referencia.
- El tiempo fuera del cuadro del perfil incluye la espera del hilo: no se
  usa para sacar conclusiones.

### 10.3 Lo que se comprobó en el código

1. **El fundido del terreno rehace las sombras guardadas.**
   `_stepFade` cambia el material del parche en hasta 7 escalones y al
   final. La firma de sombras fijas de flutter_scene incluye el material:
   cada cambio invalida las cuatro cascadas, aunque la sombra sea igual.
2. **Un espejo apagado sigue montado.** `_reflector.enabled = false` no lo
   saca de la escena, y con uno montado el motor no recorta las sombras
   por lo que se ve.
3. **La profundidad y las sombras suben datos del pase en cada dibujo.**
   El de color ya no. flutter_scene 0.25 lo corrige.
4. **Casas y obras:** una malla instanciada por trozo, con una sola
   instancia. Mismo material y otra geometría: nunca se juntan.
5. **Impostores:** ~20 000 instancias en 8 mallas siempre visibles, también
   las de detrás de la cámara.
6. **Terreno tras un salto largo:** un solo trabajo a la vez, de 2 parches,
   y no se muestra nada hasta tener todos. No explica por sí solo los 29 s.
7. **Trabajo sin uso:** el pasto v1 se arma en la carga; `elevation()` y
   `swell()` calculan temperatura y humedad que no usan.
8. **A 30 FPS** salen la mitad de algunos efectos de pelea
   (`_clock % X < 1/60`): va contra la regla del dueño.
9. **La calidad no toca** sombras, cascadas, nubes ni pasto: solo escala,
   SSAO, espejo y rayos.

### 10.4 Las técnicas de los videos, puestas donde duele

La idea común es el **caso trivial**: si nada cambió, no se hace nada.

| Técnica | Dónde se aplica aquí |
|---|---|
| Factorio: lo quieto duerme | Piezas de obra, estaciones, bayas y secciones de picado: solo lo activo, no todo cada cuadro |
| Minecraft: solo trozos cambiados | Sombras del terreno; instancias; mostrar cada región al llegar |
| No Man's Sky: juntar lo lejano | Casas por aldea; impostores por sector |
| Ghost of Tsushima: los datos viven en la GPU | No volver a subir lo que no cambió |
| Sea of Thieves: el mar paga lo justo | Desmontar el espejo sin mar; un solo recorte |
| Teardown: solo lo que se mueve | Troncos, sueltos y piezas quietas |
| TotK: preparar antes de llegar | Terreno según el rumbo de vuelo |
| Rain World, Spore | Ya aplicadas; sin costo que bajar |

### 10.5 Etapas

Cada una se mide con A/B en la misma partida y fotos lado a lado. Se queda
solo si baja algo medido. Todo cambio de detalle, con fundido.

| Etapa | Qué | Cambia lo que se ve | Esfuerzo |
|---|---|---|---|
| 0 | Medir lo ciego: pasos fuera de los pases, nodos, GPU por pase, a pie, cueva, base grande y a 30 FPS | No | Chico |
| 1 | Casos triviales: puntos 1, 2, 7 y 8 de §10.3; piezas, bayas y estaciones quietas | No (el 8 corrige) | Chico |
| 2 | Motor: copia propia de flutter_scene 0.24.6. Primero, no visitar nodos sin cambios (hasta ~1,7–2,1 ms); después, los datos del pase una vez y un solo recorte | No | Medio |
| 3 | Menos dibujos: casas y obras juntas, impostores por sector, la superficie no se manda bajo tierra | No, con fundido | Medio |
| 4 | Picos de lógica: picado, caza y terreno tras un salto | Aparece antes | Medio |
| 5 | GPU para la 1060: nubes más baratas y sombras según la calidad | Puede: pide su visto bueno con fotos | Medio |
| 6 | Memoria: 3–3,5 GB contra 2 de meta. El pool libre a 32 MB ahorra ~0,4 GB, pero una corrida se cerró sola: hay que saber por qué | No | Medio |

**Por qué una copia propia y no pasar ya a 0.25:** la 0.25 invierte un eje
del mundo. Hay ~780 productos cruz en `lib` (tope, no todos cambian), más
mallas, agua y nubes. La copia toca pocos
archivos del motor (nodos, profundidad y sombras). La 0.25 queda
para después, como trabajo aparte.

**Lo que no se promete:** la suma de las etapas no está medida. Tras la 0 se
pone un número a cada una y se reordenan.

### 10.6 Descartado

- **Vulkan en Windows:** sigue en borrador (flutter/flutter#189586).
- **Dibujos indirectos, cómputo y texturas en arreglo:** no están en esta
  versión sobre GLES.
- **Mundo cúbico:** el terreno entero cuesta 0,4–0,7 ms.
- Lo ya medido sin ganancia: §9.7.1, §9.7.2, §9.8.1, §9.8.3 y §9.10.

### 10.7 Etapas 0, 1 y 2: hechas (2026-12-27)

**En corto:** el dibujo baja ~7 % volando y 1–3 % a pie. Se ve igual. Es
**menos de lo previsto** (hasta 1,7–2,1 ms) y no alcanza la meta.

**Etapa 0, lo que no se sabía.**
- **A pie pesa más que volando:** 430–480 dibujos por cuadro contra 257, y
  lógica + render p95 de 19–20 ms al talar y picar, contra 16,7.
- De 5 081 nodos, 3 137 están escondidos y se mueven ~890 por cuadro. Las
  criaturas son 3 511 nodos, solo 132 con malla.
- A 30 FPS (`ALAS_FPS=30`) no pasa de 21 ms (tope 33,3).
- Sin medir: cueva, base grande, GPU por pase y una GTX 1060 real.

**Etapa 1.**
- La sombra guardada ya no se rehace al fundir el terreno, y un espejo
  apagado no quita el recorte de sombras.
- El pasto v1 no se arma en la carga: 1,4–1,6 s → 0,7 s.
- `elevation()` y `swell()` sin temperatura ni humedad: ~10 % más baratas
  e idénticas en 180 000 puntos de 3 semillas.
- Los efectos de pelea salen igual a 30 que a 144 FPS.
- Las piezas, bayas y estaciones quietas **no se tocaron**.

**Etapa 2.** Copia del motor en `third_party/flutter_scene` (ver su
`WORLDLOOM.md`). El recorrido entra a 726 nodos por cuadro en vez de 4 006.
El «solo recorte» de la escena no se hizo.

| Render, media (ms) | Antes | Ahora |
|---|---|---|
| Volando (2 corridas c/u) | 6,38 / 6,08 | 5,80 / 5,78 |
| — fuera de los pases | 1,65 / 1,56 | 1,23 / 1,25 |
| — 5 % más lento | 13,8 / 13,2 | 12,9 / 12,5 |
| Caminar\* | 8,34 / 8,29 | 8,12 / 8,05 |
| Talar\* | 8,82 / 8,90 | 8,58 / 8,74 |
| Picar\* | 9,32 / 9,35 | 9,12 / 9,09 |
| Martillo\* | 7,34 / 7,45 | 7,21 / 7,30 |
| Quieto\* | 6,48 / 6,52 | 6,29 / 6,41 |

\* El mismo juego con el motor original y con la copia. A pie, el p95 de
lógica + render no cambia de forma clara.

**Trampa de medición:** comparar dos versiones que cargan a distinta
velocidad compara mundos distintos (hora, titán). Así parecía que caminar
empeoraba 0,5 ms. Para medir el motor hay que cambiar solo el motor.

**Cómo se comprobó que no cambia nada.**
- `pruebas/Engine/PrePassDirtyTest.cs`: cambios al azar contra el
  recorrido entero. Falla si se quita un aviso a propósito.
- En el juego, `ALAS_AUDITA=archivo` repite el recorrido entero en cada
  cuadro: cero diferencias en ~21 000 cuadros, volando y a pie.
- Tomas a paso fijo: aldea, lago, prado, vuelo, tala y obra se ven igual.
  Las de titán cambian de lugar y hora con la carga: no sirven para
  comparar.
- Interruptores para A/B: `ALAS_RECORRIDO=1`, `ALAS_RECEPTORES=0` y
  `ALAS_FASE=caminar`.

**Qué sigue.** El 80 % del render está en los pases y crece con los
dibujos. La etapa 3 (menos dibujos) va primero, medida a pie; después la 4.

### 10.8 Cada cosa con su número y solo se revisa ella (2026-12-27)

Pedido del dueño: la lógica de los videos. 0 es nada, otro número es algo,
y cada cosa se revisa sola, sin mirar a sus vecinas.

**En corto:** la lógica baja 8–17 % a pie. El dibujo solo baja cerca de las
aldeas (0,2–1,4 ms). Se ve igual.

**Qué lleva número ahora.**
- **Terreno cavado** (`OpCells`): cada celda de 0,75 u guarda solo los
  golpes que la tocan; 0 es terreno intacto. Con 400 golpes, preguntar por
  un punto baja de 5,36 a 0,25 µs. Da lo mismo bit a bit.
- **Trozos cavados:** cada uno tiene su número de cambio y un golpe rehace
  solo los que toca.
- **Altura del terreno:** el mismo punto se calcula una vez, no una por
  pregunta (manos, cuerpo, cámara).
- **Luces** (motor): cada celda de la vista es un número con un bit por luz.
- **Cajas de lo que se dibuja** (motor): si algo se mueve se corrige su
  caja y las que la contienen, no todas.
- **Nivel de detalle** (`InstanceRange`): cada cosa mira su distancia; si
  el shader la pintaría en cero, no se manda.
- **Aldea lejana:** más allá de la banda de detalle (61 u desde la casa más
  cercana) y antes del fundido de salida, la aldea va en pocas mallas. La
  altura sobre el pie de cada casa va en la UV, para el mismo sombreado. Es
  un cambio en el mismo cuadro, sin fundido, porque pinta lo mismo.

| A pie, media (ms) | Lógica antes | Lógica ahora | Dibujo antes | Dibujo ahora |
|---|---|---|---|---|
| Caminar | 3,33 / 3,39 | 2,94 / 3,04 | 7,48 / 7,71 | 7,11 / 7,64 |
| Talar | 3,57 / 3,54 | 3,26 / 3,35 | 7,99 / 7,97 | 7,81 / 8,16 |
| Picar | 3,82 / 3,77 | 3,24 / 3,46 | 8,97 / 9,02 | 8,86 / 9,34 |
| Martillo | 2,97 / 3,05 | 2,51 / 2,60 | 7,22 / 7,35 | 6,78 / 7,38 |
| Quieto | 2,68 / 2,83 | 2,30 / 2,27 | 6,23 / 6,40 | 6,39 / 6,58 |

Dos corridas de cada versión, sin la aldea junta. El dibujo no cambia de
forma clara.

| Cámara a… de una aldea de 10 casas | Nada | Con distancia | Además junta |
|---|---|---|---|
| 12 u | 7,22 ms · 577 | 6,96 · 547 | 6,95 · 547 |
| 46 u | 6,99 · 542 | 6,80 · 515 | 6,77 · 516 |
| 110 u | 7,17 · 559 | 6,00 · 433 | 5,81 · 410 |
| 180 u | 5,76 · 422 | 5,65 · 416 | 5,53 · 393 |
| 300 u | 5,98 · 424 | 5,89 · 415 | 5,66 · 392 |

Medianas de render y dibujos, alternando los modos cada 20 cuadros en la
misma partida (`ALAS_ALDEA_AB=1` con `--foto-pueblo`).

| Volando, una corrida de cada una | Antes | Ahora |
|---|---|---|
| Lógica, media / p95 | 2,93 / 6,82 ms | 2,65 / 6,38 |
| Render, media / 5 % más lento | 5,96 / 12,40 ms | 5,55 / 11,50 |
| Dibujos | 263 | 243 |

**Cómo se comprobó.** `op_cells_test`, `far_town_test` y, en `pruebas/Engine/`,
`bvh_partial_refit_test`, `froxel_mask_test` e `instance_range_test`: todos
contra la cuenta entera. En las fotos de las cinco distancias, la diferencia
entre modos es menor que la de dos tomas del mismo modo.

**Qué sigue.** §10.9.

### 10.9 ¿Es la técnica más barata? Minecraft y No Man's Sky (análisis, 2026-12-27)

**En corto:** la técnica es la adecuada. Lo que sobra es dibujar la misma
escena varias veces.

- **Terreno:** No Man's Sky parte de voxels que se vuelven malla;
  Minecraft, de bloques en secciones de 16. Aquí, alturas donde nadie cavó
  y voxels solo en cuevas y picado. El terreno entero cuesta 0,6–0,7 ms:
  pasarlo a cubos no ahorra casi nada.
- **GTX 1060:** la de 3 GB es el mínimo de No Man's Sky en Steam. Aquí
  sigue siendo una estimación (§10.1).
- **Límite del motor:** `flutter_gpu` no manda varios dibujos distintos en
  una orden. Hay que juntar mallas a mano (§9.10, §10.8).

| Pasada, volando (§10.8, ahora) | Media | 5 % más lento |
|---|---|---|
| Color | 1,65 ms | 3,73 |
| Profundidad | 1,14 ms | 2,72 |
| Reflejo del agua | 0,89 ms | 1,46 |
| Sombras | 0,37 ms | 0,51 |

**Orden.** Cada paso se queda solo si baja algo medido:

1. Profundidad: que salga de la pasada de color (§10.10).
2. Reflejo: solo lo que se nota.
3. Vegetación por sector.
4. GPU (etapa 5), con fotos y el sí del dueño.

### 10.10 Una sola pasada: la profundidad sale del color (Aprobado por el dueño 2026-12-27; activo en obra)

**El problema.** La escena opaca se manda dos veces: a la profundidad y al
color. La primera cuesta 1,14 ms de media y 2,72 en el 5 % más lento.

**Quién la lee.** Las nubes, los rayos de sol y el agua, los tres
**después** de pintar lo opaco. Necesitan todo lo visible: sacar objetos
dejaría nubes pintadas encima de ellos. La sombra ambiental (SSAO) la
necesita **antes** del color, pero solo se usa en calidad Alta.

**La idea.** En Automática (cuando no es Alta), Media y Baja, la pasada de
color escribe también la distancia de cada píxel y la de profundidad no se
hace. En Alta sigue como hoy.

**Lo que hay que resolver primero.**
- Que `flutter_gpu` escriba dos imágenes en una pasada en GLES. Tiene la
  lista de imágenes de color; no se probó.
- Los bordes suavizados: la distancia no se puede promediar entre dos
  objetos, y hoy la profundidad va sin suavizar.
- El agua lee la profundidad en medio de la pasada de color: hay que
  cerrarla antes, como ya se hace con el color que refracta.
- Más datos por píxel en la GPU: medirlo, que la 1060 es la justa.

**Se queda si** baja el render medido y las fotos de nubes, agua y rayos
son iguales. Si no, se descarta y sigue el reflejo.

**La prueba (2026-12-27).** Escribir dos imágenes a la vez no se puede: el
backend GLES de Impeller solo adjunta `kColor0`. Pero la pasada de color ya
deja su profundidad en una textura, y con una muestra por píxel se puede
leer: un dibujo de pantalla completa la pasa a distancia
(`SceneDepthReuse`). Con MSAA no: queda en un renderbuffer que el
backend no resuelve. El juego usa MSAA hoy, así que pide pasar a FXAA.

| Cámara quieta, render · dibujos | Hoy (MSAA) | FXAA | FXAA y una pasada |
|---|---|---|---|
| 60 u (bajo el agua) | 4,69 ms · 353 | 4,75 · 354 | 3,72 · 255 |
| 100 u | 6,30 · 408 | 6,32 · 406 | 5,04 · 282 |
| 150 u (bajo el agua) | 3,98 · 235 | 4,10 · 237 | 3,15 · 154 |
| 210 u | 4,85 · 352 | 4,89 · 353 | 3,96 · 256 |
| 280 u | 7,57 · 331 | 7,40 · 331 | 5,91 · 237 |
| 360 u | 9,32 · 334 | 9,13 · 334 | 7,21 · 237 |
| 470 u | 5,19 · 304 | 5,44 · 305 | 4,10 · 221 |
| 600 u | 11,23 · 677 | 11,02 · 682 | 8,77 · 412 |

Es tiempo de CPU, en la PC del dueño, una corrida
(`ALAS_ALDEA_AB=una`). En las fotos, nubes, agua y rayos iguales.

**En movimiento (calidad Media).**

| | Dos pasadas | Una |
|---|---|---|
| Volando, render medio (2 corridas cada una) | 5,44 y 5,55 ms | 4,69 y 4,47 |
| Volando, cuadros lentos | 10,98 y 10,34 ms | 8,12 y 8,02 |
| Volando, dibujos | 225 | 160 |
| A pie, por turnos (149) | | −0,97 ms, −90 dibujos |

**Bordes.** Cuánto va y vuelve cada píxel de un cuadro al siguiente
(`|f(t−1) − 2f(t) + f(t+1)|`), 180 cuadros por toma. Las tomas no salen
calcadas (los animales caminan distinto).

| Píxeles que saltan | MSAA: algo / mucho | FXAA: algo / mucho |
|---|---|---|
| Prado, a ras del pasto | 3,51 % / 0,41 % | 4,39 % / 0,27 % |
| Aldea desde el aire | 10,96 % / 2,89 % | 9,32 % / 1,73 % |
| Vuelo alto | 1,67 % / 0,72 % | 1,66 % / 0,68 % |

Lo grueso queda bien. **Lo que mide menos de un píxel se corta en puntos**:
puntas del pasto, pasto lejano, rayas de los techos. FXAA no puede recuperar
lo que no se pintó. Arreglo (hecho en `grass_v2.md`, con sus números): que ninguna hoja se dibuje más angosta
que un píxel.

**Activo** en Automática (si no es Alta), Media y Baja; `ALAS_UNA=0` vuelve a
lo de antes. **Falta:** GPU y una GTX 1060.

### 10.11 No dibujar lo tapado (Aprobado por el dueño 2026-12-27; hecho afuera, cuevas pendiente)

Pedido del dueño: usar cómo dibujan Minecraft y No Man's Sky.

**El hueco.** La escena descarta lo que cae fuera de la cámara, pero dibuja
lo que está detrás de una loma o de la roca.

**Lo que hacen otros.**
- **Minecraft** (tomcc.github.io, 2014): cada trozo de 16³ guarda 15 bits,
  por qué pares de caras se ve a través. Se avanza desde la cámara solo por
  donde hay paso. Quita 50–99 % de la geometría. Sufre con barrancos y
  cuevas enormes.
- **Rayos contra la altura** (app.cinevva.com, 2026): si el terreno pasa por
  encima del rayo a un objeto, está tapado.
- **No Man's Sky** 5.0: malla con menos vértices y plantas en la GPU. No
  dice cómo descarta. `flutter_gpu` no tiene cómputo ni dibujo indirecto.

**Cuánto hay** (`ALAS_TAPADO=<archivo>`, cada 5 s, calidad media):

| A pie, 29 cuentas | En la vista | Tapados |
|---|---|---|
| Aldeas y sus casas | 18,8 | 15,7 |
| Escenografía | 32,2 | 6,6 |
| Terreno | 35,3 | 5,7 |
| Criaturas | 30,8 | 5,3 |
| Santuarios y plumas | 4,9 | 3,1 |
| **Total** | **165,3** | **37,3 (23 %)** |

- De las plantas sueltas en la vista, 59 % está tapado.
- Volando, ~8 % sin contar criaturas ni titanes (esa corrida las contaba
  mal).
- Se cuentan nodos, no pasadas: cada uno se manda a profundidad y a color.
- **Ganancia estimada, sin medir:** a ~17 µs por dibujo y dos pasadas,
  ~1,2 ms a pie.

**Diseño.**
1. **Afuera, un horizonte por cámara.** Alrededor de la cámara, por
   dirección, la pendiente más alta del terreno a cada distancia. Preguntar
   si algo está tapado es leer su casilla. Se rehace al moverse, repartido
   en cuadros.
2. **Siempre a favor de dibujar:** se compara la parte más alta y los
   costados del objeto, con margen. En duda, se dibuja.
3. **Solo color, profundidad y reflejo propio.** Las sombras no: algo tapado
   puede dar una sombra que se ve.
4. **Nada aparece de golpe:** se dibuja otra vez antes de asomar, con margen
   por la velocidad de la cámara.
5. **Con huecos no se confía:** donde alguien cavó o hay una boca de cueva,
   el terreno de la fórmula no tapa.
6. **Cuevas, después:** el algoritmo de Minecraft sobre las secciones de
   picado, y la superficie fuera cuando no se ve ninguna boca.

**Pruebas.** Contra el rayo entero en puntos al azar: jamás tapado algo que
el rayo ve. Fotos iguales al caminar por lomas. Se queda si baja el render.

**Hecho, afuera (2026-12-27).** El horizonte de un terreno de alturas es el
método publicado para este caso (BYU, «horizon occlusion culling»). El de la
GPU (Hi-Z) pide cómputo o dibujo indirecto, y la visibilidad precalculada no
sirve en un mundo de semilla que se cava.

- `TerrainHorizon.cs`: 256 direcciones × 37 distancias (8 a ~470 u); cada
  casilla, la pendiente que tapa hasta ahí. ~13 ms en un hilo propio (PC del
  dueño); preguntar por una caja, ~0,12 µs.
- Vale para todo ojo a menos de `slack` (0,6 u quieto, ~1,2 u al andar), y se
  pide otro a mitad de camino, adelantado hacia donde va la cámara. Con 4,5 u
  atrapaba 28 % de lo tapado en el estudio; con 1 u, ~50 %. Con 512
  direcciones, solo ~3 puntos más.
- El terreno dibujado baja de la fórmula: menos que el margen hasta ~470 u;
  más allá, junto a un acantilado, ~20 u. Por eso no tapa más lejos.
- Motor (`Occlusion`): cada dibujo o instancia pregunta una vez por horizonte
  y guarda la respuesta. Solo color y profundidad de la pantalla; sombras y
  reflejos no.
- No tapa: lo cavado y las cuevas, con la cámara bajo tierra o a más de 60 u,
  tras un salto largo hasta que el terreno se afina, ni lo que no tiene caja
  (las criaturas con huesos).
- `ALAS_TAPAR=0` lo apaga; `ALAS_RAMAS=tapado` lo compara por turnos;
  `ALAS_ALDEA_AB=tapado` con `--foto-pueblo`, fotos y tiempos en 8 lugares.

| Con la cámara quieta, a ras del suelo | Todo | Sin lo tapado |
|---|---|---|
| 60 u de la aldea (bajo el agua; 150 u también) | 5,60 ms · 471 dibujos | 4,64 ms · 352 |
| 100 u | 7,26 ms · 520 | 6,27 ms · 406 |
| 150 u | 4,93 ms · 347 | 4,04 ms · 236 |
| 210 a 600 u (sin loma delante) | igual | igual |

- **A pie** (89 turnos por corrida, mediana): −0,22 y −0,17 ms, −19 y −18
  dibujos. Mucho menos que los ~1,2 ms estimados: la estimación contaba las
  criaturas y suponía atrapar todo; atrapa ~35 % de los nodos tapados.
- Fotos: con y sin difieren lo mismo que dos fotos seguidas con el cambio.
- Prueba: 1720 de 3840 cajas al azar tapadas, ninguna a la vista de un rayo.

### 10.12 Bases grandes, automatización y urdimbre (1 a 3 hechos; 4, 5 y urdimbre en Borrador, 2026-12-27)

**La pregunta del dueño.** Qué más mejorar en el dibujo y la lógica, pensando
en construcciones, automatización y la urdimbre
([progresion_y_automatizacion.md](progresion_y_automatizacion.md) §6).

**Medido** (dominio compilado, PC del dueño, sin el juego abierto; µs):

| | 1 obra de 500 | 1 de 2000 | 5 de 2000 | 10 de 2000 |
|---|---|---|---|---|
| En qué obra estoy (`baseAt`) | 5 | 16 | 69 | 132 |
| Cofres de al lado (`chestsFor`) | 32 | 142 | 189 | 255 |
| Rearmar los suelos de una obra | 406 | 1392 | 1466 | 1516 |
| Huella de todas las obras | 5 | 20 | 341 | 1321 |
| Repaso de qué unir (cada 0,1 s) | 25 | 100 | 501 | 974 |

El límite es 2000 piezas por obra. Es solo el cálculo; el dibujo de una base
grande dentro del juego sigue sin medir.

**Lo que se encontró en el código.**

1. **Un solo contador para todo.** `BuildState.revision` sube al poner una
   pared y también cuando un cofre recibe un objeto (`est_empieza`,
   `est_hecho`, `ayuda`). Con cada subida se rearman los suelos y los techos
   de lluvia de la obra, y se repasan las piezas de todas. Una fábrica mueve
   objetos todo el tiempo: pagaría eso en cada uno.
2. **No hay lista de piezas por obra.** `piecesOf` recorre las piezas de todo
   el mundo, y `baseAt` se llama varias veces por cuadro.
3. **La estación que espera pregunta en cada cuadro.** Con alguien
   atendiendo y sin materiales, busca sus cofres por cada pedido. Con 20
   esperando en una obra de 2000, ~2,8 ms por cuadro (20 × 142 µs, calculado).
4. **La malla unida se corta por cantidad, no por lugar.** Cambiar una pieza
   vuelve a unir y subir la obra entera, y un trozo puede cruzar toda la
   base: casi nunca queda fuera de vista ni tapado.
5. **Lejos no se produce por tasas** (fase B2, pendiente).

**Propuesta, en orden.**

| | Cambio | Regla | Se ve distinto |
|---|---|---|---|
| 1 | Un número por obra para piezas, otro para puertas y otro por cofre | Solo se rearma lo que cambió | No |
| 2 | Lista de piezas y de usos por obra, al día al poner y quitar | Nadie recorre el mundo | No |
| 3 | La estación duerme hasta que cambie uno de sus cofres, pedidos o ayudantes | Lo quieto cuesta cero | No |
| 4 | Malla unida por celdas de la obra (~8 u) | Se rehace solo la celda tocada; las tapadas no se dibujan | No |
| 5 | Producción lejana por tasas | Al volver, una cuenta | Sí: la base rinde sin ti |

**La urdimbre, con las mismas reglas.**

- Cada tubo guarda el **número de su red**; la red guarda encendida o no.
  Encender cambia un dato, tenga 10 tubos o 10 000. Un prototipo numeró
  10 000 tubos en ~2 ms, y eso solo pasa al poner o quitar uno.
- Sin señales que avancen tubo por tubo, no hay relojes ni cascadas: es lo
  que hace pesada a una redstone grande.
- Un mecanismo no pregunta: su red le avisa al cambiar.
- Lo que se mueve (fuelle, puerta, cinta) va aparte de la malla unida, en
  instancias: la fase del giro la calcula la GPU con la hora.
- La cinta guarda la distancia entre objetos, no la posición de cada uno.
- En coop viaja «esta red se encendió», no el estado de cada tubo.

**Orden:** 1 a 3 antes de empezar la urdimbre; 4 antes de las bases grandes;
5 con la fase B2. Cada paso con prueba de resultado idéntico.

**Hecho: 1, 2 y 3** (aprobados por el dueño, 2026-12-27).

- `ChangeStamp`: número creciente que no se repite; igual número, nada cambió.
  `PieceMap` guarda las piezas de cada obra, sus usos y su número;
  `BuildState.layoutRev` y `solidRevOf` no se mueven con los cofres
  (`PieceMap.cs`, `BuildState.cs`).
- `BuildingController` rearma suelos, techos de lluvia y uniones solo de la
  obra que cambió; la interfaz sigue mirando `revision`.
- `StationQueue.asleep` / `sleep`: sin nada que hacer, la estación guarda los
  números de su cola, su obra y sus cofres, y no vuelve a preguntar hasta que
  uno cambie.

| µs (dominio compilado, sin el juego) | Antes | Ahora |
|---|---|---|
| 20 hornos esperando, 1 obra de 2000 (por cuadro) | 2863 | 2,2 |
| 20 hornos esperando, 10 obras de 2000 (por cuadro) | 5553 | 2,4 |
| `baseAt`, 1 obra de 2000 | 22,9 | 17,1 |
| `baseAt`, 10 obras de 2000 | 170 | 15,6 |
| `hasUse`, 1 / 10 obras | 39,5 / 172 | 0,0 |

Prueba de resultado idéntico: 4000 pasos al azar, durmiendo y preguntando
siempre, dan los mismos cambios (`PuestosTest.cs`; `PieceMapTest.cs`).
Falta medir una base grande dentro del juego.

**Encontrado y sin arreglar:** guardar el mundo lo convierte entero a texto en
el hilo principal: ~4 ms con 2000 piezas y ~43 ms con 10 obras de 2000, hasta
una vez cada 20 s si algo cambió.

### 10.13 Correr por el bosque denso (2026-12-28)

El dueño (RTX 5070, Ryzen 5 5600, Automática): «caminar y correr por el
bosque denso baja a 45 fps». Nunca se había medido: la prueba caminaba por
terreno abierto y `--toma-bosque` es quieta.

- **Medir:** `ALAS_FASE=bosque-quieto,bosque-caminar,bosque-correr` con
  `--prueba-rendimiento`: 40 s de cada una en el bosque más tupido.
  `fases.csv` separa lógica (tick), dibujo (render) y cantidad de dibujos.
- **Leer:** quieto lento = dibujo; solo lento al moverse = lo que se
  calcula al avanzar.
- **Meta:** p95 de lógica + dibujo ≤ 11,3 ms en esta PC (§10.1).
- **Qué era:** la basura de las cuevas que se arman al avanzar. Todos los
  isolates comparten memoria, así que la limpieza de los trabajadores frena
  también el dibujo; sin armar cuevas, correr bajaba a 15 ms.
- **Qué se hizo:** la luz de cueva por casillas (`LightCells`), el ruido y
  las caras sin listas nuevas por vóxel, una rejilla de obstáculos, carga
  por bloques y no dibujar el reflejo si no se ve agua (`WaterSight.cs`).
- **Medido (2026-12-29, RTX 5070, Media, release, tope 60):**

  | Bosque más tupido | lógica + dibujo p95, antes | ahora | FPS |
  |---|---|---|---|
  | quieto, recién llegado (noche) | — | 11,6 ms | 60,7 |
  | correr (día) | 22–25 ms | 19,5 ms | 62,0 |
  | quieto después de correr (día) | 14–16 ms | 18,4 ms | 60,1 |

  95 % de los cuadros en 16,7 ms; el peor, 50 ms. «Quieto» no se compara
  derecho: esta vez se midió apenas se deja de correr, con el mundo todavía
  cargando (679 cuadros).
- **Falta:** la meta de 11,3 ms de día. Pesa más el dibujo (9,1 ms de
  media) que la lógica (4,8).

### 10.14 Las caídas y el techo de FPS (2026-12-29)

El dueño: «que las cosas no hagan que hayan caídas de FPS» y «el juego debería
de ir a muchísimos mayores FPS». Las fases: `bosque-correr, hacha, pico,
martillo`, release, en esta PC (Ryzen 5 5600, RTX 5070, monitores de 60 Hz).

- **Umbral de tirones:** `ALAS_TIRON` (ms) dice desde cuándo se anota un cuadro
  en `tirones.txt`; con 20 salen las caídas de 60 a 40 FPS. Se guardan en
  memoria y se escriben al final: escribir en cada tirón creaba otro.
- **Falsa alarma:** el cuadro de ~14 s del arranque es la prueba buscando el
  bosque más tupido (`TomaFija._choose`). En una partida no existe.
- **Techo real.** Con el tope de 60 Hz los FPS no dicen nada; lo dice lógica +
  dibujo, que van uno detrás del otro en el mismo hilo:

  | Alta | lógica | dibujo | suma | techo |
  |---|---|---|---|---|
  | caminar (noche) | 2,6 ms | 8,0 | 10,6 | ~94 FPS |
  | correr por el bosque (noche) | 4,5 | 10,5 | 14,9 | ~67 |
  | picar (día) | 4,3 | 10,3 | 14,6 | ~68 |

  Es una cuenta: sin VSync no se midió.
- **La granja** medía con un rayo la parcela de delante aunque no hubiera base
  ni herramienta en la mano (hasta 5 ms). Ahora no.
- **Limpieza de memoria:** `DartPerformanceMode.latency` no la frena (sigue a
  ~4 por segundo, y los tiempos son iguales). Se probó y se quitó.
- **Mallas que se mandaban enteras cada cuadro** (`subidas.txt` de la prueba:
  cuántas veces y de quién): humo de aldeas (90), hojas al viento (128), motas
  (28), partículas (hasta 600) y animales. En `instanced_mesh.dart` y
  `render_scene.dart`:
  - escribir lo mismo en una instancia ya no la marca como cambiada (las
    apagadas se reescribían en cero);
  - las apagadas no estiran la caja de la malla hasta el centro del planeta;
  - la caja, los datos y el recorte por planos van en números sueltos, sin
    matrices ni vectores de paso. `pruebas/Engine/InstanceBoundsTest.cs` los
    compara con la cuenta directa.
- **Medido (Media, release, una corrida; antes = media de tres):**

  | Dibujo, media | antes | ahora |
  |---|---|---|
  | talar (noche) | 8,41 ms | 8,18 |
  | picar (noche) | 9,37 | 8,97 |
  | picar (día) | 10,11 | 9,85 |
  | martillo (día) | 9,84 | 9,59 |

  Un 3 % menos de dibujo en las cuatro. La lógica no cambia (3,8–4,6 ms,
  dentro de lo que varía sola) y los FPS con tope siguen en 60.
- **Conclusión:** los arreglos chicos ya rinden poco. Para pasar claramente de
  100 FPS hay que mandar menos dibujos por cuadro (260–450 hoy) y sacar la
  lógica del hilo que dibuja. Lo segundo es un cambio grande: spec aparte y el
  sí del dueño.
- **Falta:** picos al picar (`picar:trozos`, `picar:deseados`), sombras de los
  árboles (se redibujan cada cuadro) y el reflejo del mar.

### 10.15 Un cuadro sí y otro no: reflejo y sombras lejanas (2026-12-29)

El dueño: «necesito que de primero ataquemos el tema del rendimiento por
completo». En el perfil de §10.14 el reflejo del agua es el 17 % del dibujo y
las sombras el 19 %, y las dos se rehacían enteras en cada cuadro.

- **Reflejo.** La captura se hace en los cuadros pares. En los impares se usa la
  anterior: el agua busca cada punto con la cámara de esa captura
  (`PlanarUv`), así que el reflejo queda en su lugar aunque la vista gire.
- **Sombras lejanas.** Las cascadas 2 y 3 guardan su mosaico completo (lo quieto
  y lo que se mueve) y se rehacen cuadro por medio. Las dos cercanas, las que se
  ven de cerca, siguen en todos los cuadros.
- **Reparto.** Con reflejo: reflejo en los pares y cascadas 2 y 3 en los
  impares. Sin reflejo: la 2 en los pares y la 3 en los impares. Así ningún
  cuadro carga con todo.
- **Cuándo no se espera.** Se rehace en el mismo cuadro si la vista giró más de
  2° o se movió más de 1 u desde que se hizo, si cambió el espejo (otro lago,
  otra altura, otro tamaño) o si se rehizo lo quieto de esa cascada.
- **Memoria.** Dos texturas más de 2048² (32 MB de video).
- **Comparar:** `ALAS_ALTERNAR=0` lo apaga.
- **Lugar de las mazmorras.** Al entrar a una zona nueva se buscaba dónde cabe
  cada templo de una sola vez (salía como `aldeas`: 10 a 39 ms, varios cuadros
  seguidos). `DungeonField.search` lo hace en pasos, con 0,5 ms por cuadro, y da
  el mismo lugar.
- **Picar en un trozo nuevo.** Rehacía en ese cuadro la cuenta de todos los
  trozos (7–8 ms). Ahora agrega solo los que faltan (`_addChunks`) y la cuenta
  sigue en pasos. Tampoco se arma el conjunto de trozos con operaciones tras
  cada golpe (~6 ms): se pregunta por cada uno (`DigOps.hasOps`).
- **Animales que nadie ve.** Los huesos de los que quedan fuera de la pantalla,
  del reflejo y sin sombra no se mueven (`ViewCone`). Su cuerpo, su cabeza y sus
  cajas de golpe siguen igual. La compañera y la montura, siempre.
- **Huesos.** Se multiplican directo en los datos que van a la GPU, sin una
  matriz nueva por hueso.

- **Suelo que no aparecía** (lo vio el dueño en la prueba, que salta a un
  bosque lejano y sale corriendo). El terreno cambiaba solo cuando estaban
  *todos* los parches que faltaban; moviéndose siempre falta alguno y se seguía
  viendo el tosco de lejos, que queda bajo el agua. Además, rehacer lo picado
  tenía siempre el turno. Ahora cada zona cambia cuando la suya está lista
  (`readyCover`), y si el suelo que se pisa es 2 niveles o más tosco de lo que
  toca, sus parches van primero, de a 16 repartidos en 4 isolates, delante de los
  árboles y piedras que hacen cola y sin esperar los 0,2 s entre revisiones.

### 10.16 La lógica en otro hilo (Aprobado por el dueño, 2026-12-29)

El dueño: «tenemos que separar procesos, optimizar recursos, pero el juego se ve
bien, y así tiene que ver si no es exigente». Todo lo de esta sección y la
siguiente deja la imagen igual.

Hoy lógica y dibujo van uno detrás del otro en el hilo de Dart que dibuja:
~4–5 ms de lógica y ~8–10 ms de dibujo (§10.14). En otro hilo, la lógica
correría a la vez y el cuadro costaría lo que cueste el más largo.

- **El límite.** Los hilos de Dart (isolates) no comparten objetos: cada dato
  que cruza se copia. Jugador, criaturas, picado, bases y agua se leen entre sí
  en el mismo cuadro, así que partir todo a la vez es reescribir el juego.
- **Lo que se puede sacar por partes**, porque casi no lee nada ajeno: el agua
  de celdas, las cintas y la energía (una foto de números cada paso) y la
  cabeza de los animales lejanos.
- **Lo que gana.** Como mucho la lógica entera: de ~14 ms a ~10. El dibujo es el
  doble de caro, así que va primero.
- **Orden:** 1) bajar el dibujo (§10.15 y menos dibujos por cuadro); 2) agua,
  cintas y energía a un hilo cuando una base grande lo pida, midiendo antes;
  3) lo demás, solo si con eso no alcanza.

### 10.17 Alta a 120 FPS (en curso, 2026-12-29)

El dueño: «mi PC tendría que ir en alto a 120 FPS». Son 8,3 ms por cuadro en un
Ryzen 5 5600 y una RTX 5070, corriendo por el bosque denso de día, sin tocar
cómo se ve.

**Punto de partida** (release, 1080p): lógica 4,5 ms + dibujo 9,7 ms = 14,1 ms,
393 draws, GPU al 42 %. El límite es un solo núcleo, no la GPU. Media: 4,8 + 8,1
con 264 draws. La diferencia es la pasada de profundidad que piden la sombra de
contacto y el antialias de Alta (§10.10): repite lo opaco.

- **Un solo recorte por vista.** Profundidad y color miran desde la misma
  cámara, y cada una recorría todas las instancias y subía sus datos.
  `CullViews` numera las vistas del cuadro por sus planos; si dos pasadas tienen
  el mismo número, la segunda usa la lista de la primera (`InstanceCut`) y lo que
  ya se subió. Los bloques de instancias duran todo el cuadro
  (`TransientArena.holdForFrame`). Si algo se mueve en medio, se recorta de
  nuevo. El pasto ya lo hacía con el recorte; ahora también con la subida.
- **Secciones de cueva a la vista.** Arriba del suelo se recalculan cada 0,5 u o
  0,07 rad en vez de 0,2 u o 0,03: lo que puede entrar por el borde en ese rato
  sigue dentro del margen del cono. Y sin ninguna pendiente no se recorren todas
  para buscar cuál mallar.
- **Todas las criaturas en una malla** (`CreatureCrowd`). Cada cuerpo era un
  dibujo por pasada (39 en color, 39 en profundidad y 39 en sombra en el bosque),
  con un nodo por hueso y su textura de huesos. Ahora los vértices van seguidos
  en un buffer y los huesos en una sola tabla: un dibujo por pasada. Los mismos
  vértices, los mismos huesos y el mismo material: la imagen no cambia.
  - Cada una toma un tramo de vértices, índices y huesos (`SpanAllocator`) y lo
    devuelve al irse o tras 240 cuadros escondida. Un índice libre apunta al
    vértice 0: no dibuja.
  - La que no se ve tiene sus huesos en cero. La sombra usa otra tabla, con solo
    las que la dan.
  - Lo que brilla y la que tiene un tinte propio (el destello de un golpe, el
    relleno del agua) se dibujan aparte mientras dura.
  - Las luces locales se reparten por dibujo: la manada recibe las de todas. No
    se pierde ninguna: el juego enciende a lo sumo 12 (`LocalLightPicker`) y el
    motor admite 16 por malla; lejos de su alcance cada una vale 0.
- **Una sola búsqueda por cámara.** Profundidad, color y las dos que solo miran
  qué materiales hay recorrían el árbol de lo visible cada una. La primera guarda
  la lista en su `CullViews`; si el árbol cambia, no vale.
- **Recorte de cuevas al llegar trozos.** Corriendo llega uno casi en cada cuadro
  y se volvían a mirar todos. Arriba del suelo, a lo sumo cada 0,15 s: lo nuevo
  nace a la vista, así que esperar no esconde nada.
- **Santuario:** los pilares comparten geometría y el motor los junta.
- **Preparar los nodos:** los hijos que no cambiaron se saltan sin llamarlos.
- **Comparar:** `ALAS_COMPARTIR=0` deja cada pasada por su cuenta;
  `ALAS_MANADA=0`, cada criatura en su dibujo.

**Medido** (release, 30 s por tanda, dos de cada una, intercaladas): compartir el
recorte bajó el dibujo de 9,74 a 9,09 ms (−7 %). La manada, de 8,94 a 8,33 ms
(−7 %) y de 376 a 299 draws; la lógica no cambió fuera del ruido (4,73 y
4,92 ms). Mismas fotos con y sin manada, de día y de noche: iguales, con su
sombra. Con recorte y búsqueda compartidos, contra cada pasada por su cuenta: de
9,15 a 8,16 ms (−11 %). Lógica, 4,63 ms.

**Total ≈ 12,8 ms** (14,1 al empezar): ~78 cuadros por segundo de un solo núcleo.
Fotos con todos los ahorros y sin ninguno, de día y de noche con 12 luces de
fogata (`ALAS_FOTO_FUEGOS=1`): iguales.
Faltan ~4,5 ms para los 8,3.

### 10.18 El ayudante: otro núcleo dentro del mismo cuadro (2026-12-29)

§10.16 daba por hecho que todo lo que cruza de hilo se copia y llega tarde. Hay
otra forma: los dos hilos leen la misma memoria del sistema (`dart:ffi`). Medido
en exe suelto: avisar cuesta ~1 µs y la ida y vuelta, 71 µs (p99 138). Sirve
para adelantar cuentas del cuadro que se está armando, sin mover el juego de
hilo.

- **`SharedMemory`**: listas de números que se abren por dirección. Se liberan
  solas. Leerlas cuesta lo mismo que una lista común (medido). Solo Windows de
  64 bits; en otro lado son listas comunes y no se usa el ayudante.
- **`FrameHelper` y `FrameLane`**: un isolate que vive toda la partida y un
  trabajo repetido por cuadro, de a uno a la vez. `post` lo manda; `finish` lo
  recoge.
- **Nunca cambia la imagen.** El que dibuja usa lo adelantado solo si es para la
  misma vista (los costados iguales número por número) y los mismos datos
  (`version`). Si no está, espera a lo sumo 0,3 ms y si no llega hace él la misma
  cuenta.
- **Qué va ahí:** cuentas puras sobre números (qué se ve, juntar registros). Lo
  que toca la GPU o los objetos del juego se queda donde está.
- **Primera pieza, el pasto** (`GrassAhead`): qué teselas se ven y sus registros
  juntos para la GPU. Era ~6 % del dibujo mirar y otro tanto juntar. Se pide al
  conocerse la cámara (`Scene.onFrameView`), antes de los nodos, las luces y las
  sombras. El plano cercano se ajusta después: no va en la cuenta, y lo que solo
  él dejaría afuera no se ve.
- **Medido el pasto** (release, 30 s por tanda, dos de cada una, intercaladas):
  dibujo de 8,95 y 8,67 a 8,44 y 8,26 ms (−5 %). Mismas fotos.
- **Segunda pieza, los trozos de cueva y picado que se muestran.** Llenar las
  esquinas del conjunto era ~10 % de la lógica. No hace falta en el mismo
  cuadro: va a `WorkerPool` (`DigController.cornersFor`) y la cuenta sigue al
  volver. Si el conjunto es el de la vez pasada, no se hace. Lo que pide el
  jugador (picar) se resuelve en el momento, como antes. Medido, dos tandas:
  lógica de 5,31 y 5,15 a 4,99 y 5,08 ms (−4 %, cerca del ruido) y el pico de
  las esquinas de ~3,2 a 1,3 ms.
- **Comparar:** `ALAS_AYUDANTE=0`. En `partes.csv`, `#ayudante espera` (µs) y
  `#ayudante hechas` (solo con `ALAS_CUADROS=1`).

### 10.19 Cuánto cuesta un cuadro a 120 FPS

Las pantallas del dueño son de 60 Hz. Con `ALAS_CUADRO_HZ=120` cada cuadro
avanza 1/120 s: el juego se ve a media velocidad y cada cuadro cuesta lo que
costaría a 120.

| Corriendo por el bosque, Alta | a 60 | a 120 |
|---|---|---|
| Lógica (ms) | 5,2 | 3,0 |
| Dibujo (ms) | 8,5 | 7,5 |

Dos tandas de cada una. El tramo de bosque no es el mismo (a 120 se midió uno
más largo, 325 dibujos contra 298): la lógica se compara bien; el dibujo, solo
como orden de magnitud. No incluye el costo de la placa de video.

- **Animales, granja y aldeas a 60 por segundo:** ya era así. Cuerpos
  (`StepClock`), ganado (`FarmWild.step`) y criaturas dan pasos fijos y se
  dibujan interpolados; las aldeas cuestan 0,05 ms. Bajar los agentes de la
  caza ahorraría ~0,1 ms: no se hace.
- **Lo que falta para 8,3 ms** está en el dibujo.
- **Lo lejano que se mueve despacio** (`FarMotion`): el humo de las aldeas (90
  bocanadas) y las motas de las corrientes se reescribían en cada cuadro. Ahora
  solo si alguna columna queda frente a la cámara, y cuando avanzaría un quinto
  de píxel en 4K. Las luces lejanas, de día, se escriben una vez.
  `ALAS_LEJOS_SIEMPRE=1`: como antes. Medido a 120, dos tandas de cada una,
  intercaladas: humo de ~1780 a 107 veces; motas, casi igual (había una
  corriente cerca); lógica + dibujo de 9,27 y 9,57 a 9,01 y 8,83 ms. La
  diferencia entre tandas iguales es de ~0,3 ms: la mejora es chica y su
  tamaño exacto no se distingue. Las fotos del pueblo son iguales.

### 10.20 Menos trabajo por dibujo (2026-12-29)

El plan era pasar a otro núcleo qué se ve y el armado. El perfil a 120 lo
corrigió: decidir qué se ve es ~10 % del dibujo, repartido entre cámara, sombras
y reflejo. Lo que pesa son ~300 dibujos de 8 a 12 µs cada uno, lleven lo que
lleven. Y la norma del dueño (§7.1, «primero la placa») manda quitar ese trabajo,
no mudarlo.

- **Contador.** `ALAS_DIBUJOS=1` escribe `dibujos.csv`: por pasada y rama,
  dibujos, copias, vértices y microsegundos por cuadro. Armar los dibujos son
  ~3,4 ms; árboles, matas y rocas 1,1, terreno 0,45, cuevas y picado 0,4.
- **El material se ata una vez por tanda.** Profundidad y sombra volvían a mandar
  los datos del material y de la cámara en cada dibujo. Valen mientras no cambie
  el tipo de dibujo: el color ya lo hacía así. Además las luces ordenan antes que
  la geometría, porque cambiar de luces vuelve a atar todo.
- **Lo que no cambia se pregunta una vez:** tamaño y lugar de los datos de cada
  shader y la disposición de los vértices. Las listas de lo que se ve se escriben
  encima. Medido solo esto, cuatro tandas de cada una: 6,55 a 6,42 ms.
- **La capa quieta se dibuja entera desde la placa.** Si lleva 8 cuadros sin
  cambiar y no pasa 60 000 vértices, no se elige ni se sube nada: lo que cae
  afuera lo recorta la placa y lo que está fuera de su distancia ya se encoge a
  un punto en el shader. Corriendo no se distingue del ruido (6,33 y 6,04 contra
  6,07 y 6,14 ms): las capas cambian con cada parche que llega y la sombra de los
  árboles pasa el tope. La placa, 42–43 % contra 43–44 %. `ALAS_PLACA=0` la apaga.
- `BindingSet` se descartó acá porque atar texturas pesa un 0,8 %. Era la cuenta
  equivocada: lo caro es copiarlas en cada dibujo y borrarlas (§10.21).

**Medido todo junto** (release, Alta, a 120, dos tandas de cada una,
intercaladas, contra la versión de §10.19):

| ms | Antes | Ahora |
|---|---|---|
| Lógica | 2,39 y 2,48 | 2,37 y 2,41 |
| Dibujo | 6,24 y 6,41 | 5,87 y 5,88 |
| Percentil 95 de la suma | 13,3 y 13,5 | 12,7 y 12,4 |

El promedio llega a los 8,3 ms; los picos, no. La placa está al 43 % a 60 FPS:
a 120 serían ~86 %, por cuenta y no medido (pantallas de 60 Hz).

**Se ve igual.** Fotos con la versión anterior y la nueva desde los mismos
puntos: aldea (6), animales (10) y bosque en Alta (8). Cambian hojas, nubes,
animales y avisos en pantalla, que se mueven entre una toma y otra; sombras y
profundidad, no.

### 10.21 Los tirones: la basura de todos frena al que dibuja (2026-12-29)

Pedido del dueño: «Ataca los tirones». Casi todos los picos caían en partes
distintas cada vez, y eso no lo hace el código de esa parte: lo hace la limpieza
de memoria. Todos los hilos de Dart comparten la memoria, así que lo que ensucia
el que arma el terreno en otro núcleo también frena al que dibuja. Se arregla
ensuciando menos.

- **Terreno.** De ~5 KB a ~0,6 KB por punto del relieve
  (`TerrainSampler`, `WorldAtlas`, `Continents`, `Puddles`, `domainWarp3Into`).
- **Cuevas y suelo picado** (`DigChunkMesher.cs` y lo que lee). MB por
  sección:

| Sección | Antes | Ahora |
|---|---|---|
| Suelo | 1,01 | 0,34 |
| Cueva, detalle 1 y 2 | 10,82 y 8,92 | 1,33 y 0,57 |
| Boca de cueva, detalle 1 y 2 | 4,37 y 4,94 | 0,57 y 0,19 |
| Picado | 2,13 | 1,15 |

- **Qué ensucia en Dart compilado:** devolver registros u objetos, funciones
  dentro de funciones que usan lo de afuera, `clamp`, escribir en `List<double>`,
  `for (v in [a, b, c])`. No ensucia: `Float64List`, `if` en vez de `clamp`,
  escribir en una lista que pasa quien llama. **Una lista numérica sacada de un
  `Map` pierde su tipo exacto y cada número leído es un objeto** (de 0,8 a 3,2 MB
  por sección): se guarda en un campo.
- **Texturas en grupo** (`SharedBinds`, `EngineLightingUniforms`). Por cada
  recurso atado suelto, Flutter GPU copia su descripción en cada dibujo, y al
  limpiar borra todas las copias juntas. Las texturas de luz, sombra y reflejo
  van ahora en un `BindingSet`, que no copia. Tres pares intercalados: dibujo de
  5,42, 5,43 y 5,40 a 5,23, 5,30 y 5,32 ms. **Comparar:** `ALAS_GRUPO=0`.
- **Descartado: pedirle a Dart baja latencia** (`DartPerformanceMode.latency`).
  Flutter avisa en cada cuadro que hay un rato libre y Dart lo usa para limpiezas
  grandes. Sin ese aviso el promedio baja (8,03 a 7,83 ms), pero la memoria sube
  de 3,5 a 11 GB y los cuadros de más de 12 ms, de 235 a 560.
- **Descartado: agrandar de entrada la memoria joven.** Ya estaba en su tope.
- **El contador de FPS** mide tiempo real también con `ALAS_CUADRO_HZ`.

**Cómo comparar.** `ALAS_CUADROS=1` escribe `cuadros.csv` con cada cuadro. Se
comparan los primeros 1500: la versión nueva carga antes, su grabación llega a
una parte más pesada y los archivos enteros no son el mismo recorrido.

**Medido todo junto** (release, Alta, a 120, corriendo por el bosque, tres pares
intercalados, 4500 cuadros de cada una):

| | Antes | Ahora |
|---|---|---|
| Promedio (ms) | 9,71, 9,07 y 8,40 | 8,39, 7,76 y 8,12 |
| Percentil 95 (ms) | 14,7, 14,9 y 12,7 | 12,1, 11,5 y 12,4 |
| Cuadros de más de 12 ms | 573 | 225 |
| Cuadros de más de 16,6 ms | 73 | 27 |
| Cuadros con limpieza | 38 % | 24 % |

Los picos no desaparecen: queda un 5 % de cuadros sobre 12 ms. Lo que sigue es
la basura que queda (luz de lo picado, reparto de vegetación, música) y las
limpiezas grandes, que frenan ~6 ms cada una.

**Se ve igual.** La malla de cuevas y suelo picado y el relieve dan los mismos
números, bit por bit. Fotos desde los mismos puntos: aldea (6), animales (10) y
bosque en Alta (8). El interior de la casa cambia de brillo según el
instante de la toma, con la vista adaptándose: tres tomas de cada versión dan
86,0 a 89,8 y 86,9 a 89,8.

### 10.22 Godot: que mande la placa (2026-12-30)

El dueño: «no debería de ser un juego muy demandante ni de CPU ni de GPU» y «se
tienen que seguir viendo igual». Regla de trabajo: **medir quién gasta antes de
tocar**, y comparar fotos del mismo instante. El bosque quieto de la prueba sale
igual en dos corridas: la diferencia media entre fotos tiene que dar ~0,1 de 255.

**Con qué se mide** (todo por `tools/jugar.sh`, ver `Sonda.cs`):

- `WL_PARTES=10`: cada 10 s, FPS, percentiles, en qué se va el cuadro y cuántos
  triángulos pone cada material, a la vista y en sombra.
- `WL_TURNOS="22,3:nada;terrain;grass_tiles;sombra"`: en una misma partida apaga
  por turnos cada tipo de cosa y dice cuánto dura el cuadro sin ella.
- `WL_GODOT=--gpu-profile`: la placa por pasadas.

**Lo que se encontró y se arregló:**

1. **La interfaz se llevaba más de la mitad del cuadro** (5,1 de 9,2 ms). Al
   cambiar un número se volvía a armar la pantalla entera. Tres causas:
   - Una caja se daba por cambiada aunque su aspecto fuera el mismo. Ahora se
     compara lo que se ve (`BoxDecoration.SameAs`, `Shadow.Same`).
   - Lo que cambia más de 5 veces seguidas pasa a tener su propio dibujo
     (`RenderBox.Apart`): ya no arrastra a lo demás.
   - Los degradados y las sombras suaves se calculan una vez y se guardan
     (`Pluma.Shade`, tope 16 MB). Solo la sombra del minimapa eran 1,9 ms.
2. **Cada hoja de pasto iba dos veces**, una por lado, y la mitad se tiraba
   siempre. Era por el motor de antes. Ahora va una vez, a dos caras
   (`GrassRingComponent.OneSided`).
3. **Las matas que ya no se ven se calculaban igual.** Cada mata desaparece a una
   distancia según su rango; cada anillo se dibuja ahora en 5 partes con menos
   matas y a cada tesela le toca la suya (`RankAt`, la vuelta de `FadeLimit`).
   Con lo anterior: de 16,6 a 10,5 millones de triángulos por cuadro, foto igual.
4. **Las sombras de los árboles iban enteras a las cuatro capas**, también las de
   atrás. Van por parcelas de 64 u (`Copias.Parcela`): de 1,02 a 0,29 ms de placa,
   y el peor cuadro, de 30 a 21 millones de triángulos. Al caminar ya no se
   vuelven a enviar.
5. **Los efectos leían datos del juego mientras se dibujaba.** Reciben una copia
   por cuadro (`Efectos.Toma`).
6. **Las mallas del suelo quedaban dos veces en memoria**: en la placa y en la
   del juego. La del juego se suelta al subirlas (`PooledGeometry.DropData`).
7. Quince materiales tenían un `discard` que nunca se cumplía. Sin efecto
   medible en los FPS; se quitó igual.

**Descartado entonces (hoy va, §10.23):** el hilo de dibujo aparte de Godot
(`driver/threads/thread_model=2`). Es experimental, daba 5 % y lanzaba errores
internos. Tampoco vale simplificar el viento ni la luz del pasto: no se nota.

**Lo que manda ahora** es la cantidad de triángulos, no los píxeles: por eso
Media y Baja ganan poco. Para una GTX 1060 lo siguiente es ahí.

**Medido** (exportado, 1080p, mundo generado, corriendo por el bosque, tres
tramos de 5 s, RTX 5070 y Ryzen 5600):

| | 0.18.0, Alta | 0.18.1, Alta | 0.18.1, Media |
|---|---|---|---|
| Promedio (ms) | 10,9, 9,8 y 9,4 | 7,0, 6,6 y 6,2 | 5,2, 5,2 y 5,0 |
| Procesador (ms) | 8,7, 7,8 y 7,4 | 3,1, 3,3 y 2,9 | 2,6, 2,8 y 2,6 |
| Placa (ms) | 4,3, 4,1 y 3,9 | 4,1, 3,7 y 3,5 | 2,6, 2,5 y 2,5 |

Memoria en juego: 1,6 GB en uso, 2,5 GB reservados. **Sin medir en una GTX 1060.**

### 10.23 144 FPS en Alta a 1080p en la PC del dueño (2026-12-30)

Meta pedida por el dueño: 144 FPS a 1920 × 1080 en Alta, 6,9 ms por cuadro.

**Corrección:** «placa» de la Sonda dice menos de lo real, porque no cuenta todas
las pasadas. Para la placa valen el tiempo de cuadro y `WL_GODOT=--gpu-profile`.
Las cifras de placa de §10.22 son las de la Sonda.

**Qué sobraba:** triángulos del suelo que no se ven. A 960 × 540 el bosque
seguía costando 4,9 de los 7 ms: la mayor parte no son píxeles.

1. **La sombra del suelo se hace con otra malla** (`TerrainShade`): 1 triángulo de
   cada 16, nunca por encima del suelo de verdad y con los hoyos tal cual. Godot
   dibuja cuatro capas de sombra y el suelo entraba entero en las cuatro.
2. **Parches de 4 × 4 y no de 8 × 8** (`MergeLevels` 2): se descarta mejor lo que
   no se ve. La foto del suelo es idéntica.
3. **Rayos de sol en 4 capas y no 8** (`Rayos.Layers`): misma foto.
4. **El pasto se descarta en 12 partes y no 5** (`GrassRingComponent.Cuts`).

Bosque quieto, 1080p, Alta, mediana de la placa (`--gpu-profile`, ms):

| | Total | Profundidad | Sombras | Opaco | Rayos |
|---|---|---|---|---|---|
| Antes | 8,57 | 1,37 | 1,58 | 3,51 | 1,76 |
| Con 1 | 7,82 | 1,38 | 0,64 | 3,56 | 1,77 |
| Con 1, 3 y 4 | 7,00 | 1,30 | 0,63 | 3,32 | 1,00 |
| Con todo | 6,66 | 1,07 | 0,62 | 3,11 | 1,02 |

Triángulos por cuadro: de 27,8 a 14,4 millones.

Exportado, corriendo, tramos de 5 s entre los 15 y los 30 s (FPS):

| Bosque | Bosque, tormenta | Bosque, tarde | Prado | Prado, lluvia | Prado, noche |
|---|---|---|---|---|---|
| 142–144 | 138–143 | 139–140 | 161–183 | 155–174 | 191–211 |

Esa medida tenía un error: la cámara estaba quieta y a 1,7 u del suelo, y el
viajero mide 0,2. Corriendo de verdad (`--toma-corriendo bosque|prado`) daba
bastante menos. Lo que lo arregló:

5. **El dibujo va en su propio hilo** (`driver/threads/thread_model=2`): el juego
   ya no espera a Godot, de 3,6 ms a 0,1. En la migración se había descartado
   porque daba 5 % y lanzaba errores; eran nuestros. Una imagen recién mandada no
   se suelta hasta 8 cuadros después (`Sueltas`), y lo dibujado aparte (íconos)
   se lee cuando de verdad está. `--render-thread safe` vuelve al de antes.
6. **El pasto se elige también por lo tupido del suelo** (`GrassRingComponent.Thins`):
   en el bosque crece el 30 % de las matas y la placa calculaba todas. De 760 mil
   a 254 mil triángulos, con las mismas briznas.
7. **Los rayos de sol miran la sombra según cuánto brillan**: 4 veces donde son
   fuertes, 1 donde casi no se ven. De 0,99 a 0,52 ms, misma foto.

Exportado, 1080p, Alta, corriendo, tramos de 5 s entre los 15 y los 30 s:

| | Bosque | Prado | Bosque, tormenta |
|---|---|---|---|
| Antes de 5–7 | 110–136 FPS | 126–156 | 85–105 |
| Con todo | 165–171 | 220–235 | 167–172 |
| Peor 1 % de los cuadros | 6,7–9,7 ms | 5,0–6,9 | 6,9–7,6 |

**No sirvió:** quitar la pasada previa de profundidad (de 6,4 a 10,2 ms) ni
simplificar el color del pasto (no cambia nada: lo caro es armar las briznas).

Con el mundo quieto y a 1,7 u, el primer tramo, con el mundo todavía armándose, baja (118–155). Queda algún
cuadro suelto de 35 a 112 ms. **Sin medir en una GTX 1060.**

**Descartado:** ordenar los triángulos del suelo en franjas (no ganó nada) y
sombras con menos muestras (gana 0,8 ms, pero se ve grano: es la opción «Medias»
de [opciones_graficas.md](opciones_graficas.md)).

## 11. El reflejo del agua en Godot (2026-12-31)

El dueño: 144 FPS a 1080p en Alta, siempre. La ciudad de los Mareños iba a 96
(desde lo alto) y 110–115 (en la plaza). El dibujo principal costaba 6,2–7,2 ms de
placa y nadie había medido lo que faltaba: **el espejo del agua es otra vista
entera**, con sus propias sombras.

- **Dos soles.** Godot rehace los mapas de sombra por cada vista con sol. El
  reflejo tiene el suyo, con dos cortes en vez de cuatro, y cada uno se ve solo en
  su capa (`Dibujante._suns`).
- **Cuadro por medio** (lo de §10.15, que se había perdido al migrar). El agua lee la
  captura con la cámara de esa captura, así que no se corre. Se rehace en el mismo
  cuadro si la vista giró más de 2° o se movió 1 u, si cambió el espejo, o si
  pasaron 19 ms (por debajo de ~55 FPS no se alterna). `ALAS_ALTERNAR=0` lo apaga.
- **Solo donde hay agua.** `WaterSight` da las cajas del agua a la vista,
  acostadas sobre ella; el lago, la suya. Se dibuja el recuadro de pantalla que
  ocupan, desde la distancia del agua más cercana, y nada si ninguna se ve. Los
  píxeles son los mismos: la imagen va cortada, no más chica (`reflection_crop`).
- **El mar no refleja la hierba** (`RenderLayers.Grass`): entre las olas no se
  distingue y era la mitad de esa vista. Los lagos sí.

| Vista (1080p Alta, RTX 5070) | Antes | Ahora |
|---|---|---|
| Plaza de la ciudad | 110–115 FPS | ~142 |
| Ciudad desde lo alto | 96 | ~125 |
| Orilla de un lago | 130 | 168 |

Se comparó con la v0.24.0 la orilla de un lago y la costa: se ven igual.

**Medir:** `WL_PARTES` da la placa y el reflejo por separado; `WL_TURNOS` acepta
además `espejo`, `sombra-espejo`, `nubes`, `rayos`, `brillo` y `bordes`. Preguntarle
a Godot el tiempo de la placa desde el hilo del juego lo hace esperar en cada
cuadro (de 7,5 a 9,7 ms): se pregunta en el hilo que dibuja.

**Lo que queda en la plaza** (6,2 ms): hierba 1,5, nubes 1,45, sombras 1,3, árboles 1,25.

## 12. Qué frena en Alta y qué no sirvió (2026-12-31, v0.27.0)

1080p Alta, RTX 5070, juego exportado. Siempre limita la placa.

| Vista | FPS |
|---|---|
| Corriendo por el campo | 161–177 |
| Montado y volando | 157–176, con un tramo en 132 |
| Plaza de la ciudad | 149–154 |
| Primeros 5 s tras entrar | 114 (p99 41 ms) |
| Ciudad desde arriba con `--foto-gente` | 126–134 |

- **Esa última vista no es de juego.** La herramienta sube la cámara y deja al viajero en
  el suelo. La hierba sigue al viajero y se dibuja entera; volando de verdad se
  desvanece a 36 u. Sin ella son 5,7 ms por cuadro y no 7,3.
- **Los tirones de ~145 ms los hacía la foto.** `Sonda` guarda la imagen en el momento:
  sale uno por foto. Para medir tirones no se sacan fotos.
- En esa vista: hierba 1,7 ms, sombras 1,5, árboles y rocas 1,2, nubes 1,2, reflejo 0,8,
  terreno casi nada.
- **Probado y sacado:** unir los vértices repetidos de árboles y rocas para su sombra.
  6,97 contra 6,92 ms: los vértices de la sombra no frenan.

### 12.1 Cerca de una cueva, el doble de FPS (2027-01-01, v0.29.1)

Empezar junto a una cueva (`worldgen.md` §22.7) mostró que ahí frenaba la CPU: 130 FPS corriendo,
con 5 ms por cuadro en «recursos». Ahora 209 en el mismo tramo (1080p Alta, exportado).

- **El suelo de los animales**: sobre lo picado cada pregunta costaba 17, para que una bola del
  ancho del cuerpo no cayera en un hueco. Con cuatro puntos del borde se ve si el suelo es
  parejo, y entonces alcanza con el centro (`DugFooting.StandQuick`). De 2,3 a 0,2 ms.
- **Buscar qué trozos faltan** recorría todas las secciones en cada cuadro. Ahora 20 veces por
  segundo, y aparta los cuatro trabajos que siguen. De 1,9 a 0,3 ms.
- `WL_PARTES` muestra también las partes finas (`SubLaps`).

Los primeros 5 a 10 s tras entrar siguen más bajos (85–137): se están armando las cuevas. Ver §12.2.

### 12.2 Entrar a un mundo nuevo (2027-01-01, v0.29.2)

Al abrirse la carga, en un mundo nuevo el juego iba a 37 FPS cinco segundos: el suelo cercano se
armaba a la vista. Ahora se arma detrás de la pantalla de carga.

- `EarlyCaves`: las cuevas empiezan a calcularse en cuanto se sabe dónde está el jugador, mientras
  cargan el terreno y los árboles.
- `DigController.Hurry`: cargando se usan todos los hilos y el presupuesto por cuadro es 20 veces
  mayor. La carga no se abre hasta que está lo que hay a 24 u (`Settled`), con tope de 6 s.
- El primer cuadro de Godot tarda ~4 s y se comía ese tope: ya no cuenta.
- El suelo natural de cada trozo se mide en el hilo que calcula la cueva (`DigCave.Ground`), y los
  trozos cambiados se revisan por cercanía, sin recorrer los 8200 en cada vuelta.
- `Sonda` dice al lado de cada tirón qué lo causó.

### 12.3 Recién entrado, el código sin optimizar (2027-01-01, v0.29.2)

Durante unos 25 s al entrar, el mismo trabajo costaba el doble o el triple de CPU y después bajaba
solo. .NET empieza con una versión rápida de compilar y lenta de correr, y optimiza lo más usado
cuando pasan 100 ms sin que aparezca código nuevo. Entrando a un mundo siempre aparece algo nuevo:
la espera se reiniciaba una y otra vez.

- `CallCountingDelayMs = 0` (`Worldloom.csproj`): cuenta desde el principio.
- Mundo nuevo, corriendo, exportado, 1080p Alta, los primeros 10 s: de 48–64 FPS a 135–182.
- Apagar del todo la compilación por etapas también ayuda al entrar, pero pierde lo que .NET
  aprende jugando: más adelante iba más lento.
- **Para medir**: mirar a qué segundo dice «listo». Los primeros 5 s después no son lo de siempre.
- **Lo que queda**: corriendo por zonas nuevas baja por ratos a 80–140, y es CPU: la animación de los
  animales y el ganado cercanos (`caza:cuerpos`, `granja:cuerpos`), de 1 a 3 ms en un solo hilo. La placa
  va a 4,5–6 ms. Resuelto en §12.4.

### 12.4 Los animales junto a un hoyo o una boca (2027-01-01, v0.30.0)

Corriendo desde el inicio, en el mismo lugar del terreno 4, bajaba siempre a 70–96 FPS con tirones de
hasta 100 ms. No era la animación: era **preguntar dónde está el suelo**. Cada pata de un animal a menos
de ~1 u de algo picado pedía la roca exacta unas 6 veces, y cada una calculaba la cueva más de 20.
En la zona mala eran 125 000 preguntas cada 5 s: 1,6 a 1,9 s de CPU, en un solo hilo.

- Los animales de arriba usan la misma rejilla que los de las cuevas (`RockMemo`): la roca se calcula una
  vez por punto. Al lado del viajero (0,9 u) sigue lo exacto.
- `RockMemo.Below` baja de a 0,1 u y saca el cruce por regla de tres, sin partir el tramo doce veces.
  Prueba en `GuaridaTest`: a menos de 0,08 u de lo exacto, fuera y dentro de un hoyo.

Mismo recorrido, exportado, 1080p Alta, el tramo malo:

| | FPS | p99 | peor | `granja:cuerpos` + `caza:cuerpos` |
|---|---|---|---|---|
| Antes | 70 | 83 ms | 104 ms | 4,7 ms |
| Con la rejilla | 114 | 15 ms | 28 ms | 1,4 ms |
| Y con la regla de tres | 134 | 14 ms | 18 ms | 0,9 ms |
