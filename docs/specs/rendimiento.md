# Spec: Rendimiento en PCs gama baja-media (medición y modelo)

Estado: **Aprobado** (2026-12-05: el dueño pidió «pruebas de
optimización para la mayoría de gente en Steam»; trabajo autónomo).

Código: `lib/features/world/domain/perf_stats.dart`,
`lib/features/world/domain/gpu_model.dart`, modo `--medir` en
`world_game.dart`, `tool/medir.ps1`, `tool/perf_report.dart`.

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

## 4. Estadística (`perf_stats.dart`)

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
- **Sub-partes** (`core/perf/sub_laps.dart`, `SubLaps.mark`): un sistema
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

### 4.9 Ritmo de los cuadros: de dónde sale el vaivén (ronda 5, 2026-12-14)

Meta nueva, para todo el juego (vuelo, caverna, superficie): intervalo
p95 ≤ 17,5 ms y p99 ≤ 20 ms, y ningún cuadro de más de 25 ms en 600.
Reemplaza la meta de la caverna de `cuevas_v2.md` §13.

- **Cómo se mide** (`FrameCadence`, `frame_cadence.dart`): con los
  `FrameTiming` del motor. Se comparan el intervalo del tick (reloj de
  pared, lo que se medía hasta ahora), el intervalo entre vsyncs, el
  intervalo entre fines de raster (lo más cerca de la presentación que
  da Flutter) y la espera del vsync al build. También cuánto duran el
  build (el hilo del juego: tick y lo que flutter_scene graba de cada
  pase) y el raster. Cada uno sale con histograma (cortes 15, 17,2,
  17,5, 20, 25 y 34 ms). Salen en `--foto-cueva` (caverna y superficie)
  y en `perf_medicion.json` (`cadencia`).
- **Primera medición** (rama `ritmo-cuadros`, desde 3c89764, calidad alta,
  RTX 5070 + Ryzen 5 5600):

  | | vsync p95 | fin de raster p95/p99 | vsync→build p50/p99 | build p50/p95/p99 | raster p50 |
  |---|---|---|---|---|---|
  | caverna (600) | 16,7 (0 sobre 25) | 24,3 / 28,7 | 0,7 / 8,6 | 11,7 / 18,1 / 21,8 | 1,5 |
  | superficie | 16,7 (34 de 33,3) | 24,8 / 31,1 | 1,6 / 18,6 | 14,5 / 22,0 / 26,7 | 1,4 |
  | vuelo (`--medir`) | 33,3 (958 de 8385) | 29,6 / 37,3 | 1,4 / 29,8 | 14,0 / 28,1 / 35,4 | 2,0 |

- **Conclusión**: no es el ritmo. El vsync llega parejo desde DWM (en
  la caverna los 607 intervalos dan 16,7). El build arranca enseguida
  (0,7 ms de mediana; la cola es el build anterior que se pasó). La GPU
  sobra (raster de 1,5–2 ms con 2 en vuelo, §4.7). Lo que se pasa de
  16,7 es el **hilo del juego**: tick + grabar los pases. En la caverna
  su mediana entra (11,7), pero el 22 % de los cuadros pasa de 14 ms y
  el p95 es 18,1. Por eso se alternan intervalos cortos y largos. Con
  esto, arrancar justo después del vsync, marcar el paso con el reloj
  del vsync o cambiar los cuadros en vuelo no pueden bajar el p95. Lo
  que queda es achicar y emparejar el build (§4.9.1).
- **Ojo con la fila de vuelo de la tabla**: se midió con la CPU ocupada
  por otra sesión. En una ventana tranquila (`--medir`, 8385 cuadros)
  dio intervalo p50 16,7 / p95 18,8 / p99 23,3, 44 cuadros sobre 25 ms
  y build p50 10,2 / p95 18,5 / p99 22,5. Es lo mismo que el 06-12
  (`docs/perf/2026-12-06-alta.md`: p95 18,9 / p99 23,3, build p95
  16,4). Lo peor es «día giro» (p95 21,8 / p99 29,5) y «día vuelo
  bajo» (20,8 / 26,4). El lap `fuera` de `--medir` (`dt − tick −
  render`) incluye la espera del vsync: un `fuera` alto con cuadros de
  16,7 ms es hilo ocioso, no un costo.

#### 4.9.1 Achicar el build: GC y basura por cuadro (en curso, 2026-12-15)

Estado: a medias. Lo medido hasta ahora, con el build de perfil
(`enable-dart-profiling` y el servicio de la VM), en vuelo estable:

- **GC en el hilo de UI**: unos 83 ms por segundo, ≈1,4 ms por cuadro,
  con picos de 2–4 ms. En 11 s hubo 194 `CollectNewGeneration` (p50
  2,0 ms, p99 4,0) y 120 `CollectOldGeneration` (p50 1,4).
  `IncrementalMark` suma unos 30 ms/s. Además, el marcado concurrente
  ocupa unos 2 hilos de fondo todo el tiempo.
- **Asignación**: 42 MB/s, de los que 28 MB/s son `Float32List` y
  9,5 MB/s `Uint32List`. Los workers de mallas (`Isolate.run`) están
  en el mismo grupo de isolates, así que sus recolecciones de la
  generación joven también frenan el hilo de UI.
- **Dónde se asigna en el isolate principal**:
  - flutter_scene: Map literales en cada draw
    (`EngineLightingUniforms.bindViewInfo`/`bindFog`/
    `bindEngineTextures`, pases SunShaft, Cloud y GodRays);
    `InstancedMesh._computeAggregateBounds`;
    `RenderItem.cullVisibleInstances`.
  - `LilyPadLayer.update`/`_place`: un Vector3 y Quaternions por cada
    hoja visible, más un `removeWhere`.
  - Obstáculos del coloso: `ColossusController._solid` →
    `SceneryObstacles.put`, `ColossusCollider` y
    `Obstacle.writeTo`, que arma listas por cada `Vector3.x`.
  - `TerrainLod`: `visit`, `PatchKey.direction`/`children`,
    `cubeToSphere`.
  - `CreatureBody.center`, `Skin.getJointsTexture` y
    `DigController._baseAtDir`.
  - Los Map de laps de `--medir`; estos solo pesan al medir.
- **Pendiente**:
  1. A/B con una generación joven más grande
     (`dart-flags=--new_gen_semi_max_size=64`, en el perfil) para
     saber cuánto del vaivén es GC.
  2. Cambiar las asignaciones por cuadro de los sitios del juego por
     objetos temporales reusados, y medir A/B.
  3. Medir A/B el cull de aldeas, santuarios y plumas fuera de la
     cáscara (`DigController._cullAbove`, se apaga con
     `ALAS_SIN_CULL=arriba`). Está commiteado sin medir ni probar en
     el juego.

## 5. Modelo de la GPU (`gpu_model.dart`)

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
  (`lib/app/native_loading.dart`): `etapa` (el texto de `loadStage`) y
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

## 8. Pendiente

- Medir en la PC del dueño (pregunta antes) y optimizar lo que no cumpla.
- Medir a pie y en el mar (el autopiloto solo vuela).
- Validar el modelo con la 1060 del amigo.
