# Spec: Escenografía v2 — bosques frondosos con impostores

Estado: **Aprobado** (2026-12-05, con las recomendaciones de §9). Pasos
1–7 de §8 implementados juntos (el dueño pidió la fase completa para
probarla de una vez): ver §10 y §11. Tras probarla, copas de racimos
pintados y sin popping: §12. Presupuesto de dibujos tras juntar fases: §13; de GPU: §14; puntitos lejanos: §15; árboles de la referencia, pinos, bosque y LOD: §16; la lámina del dueño y copas lejanas sin centelleo: §17; pisos y domos (lo que sí se nota en el juego): §18; cierre de la fase (alfombra, caché de impostores, copas más baratas): §19 de este spec. Los 8 pasos de §8 están hechos. Fase 2 de `loop_criaturas.md` §19
(detalla §16). Al aprobarse reemplaza §2–§5 y §8 de `scenery.md`; la
colisión (§6) se conserva.

Código: `lib/features/scenery/`, `assets/materials/scenery.fmat` e
`impostor.fmat` (nuevos). Pruebas: `test/features/scenery/`.

## 1. Objetivo

Bosques frondosos de árboles altos, arte nuevo hecho **uno por uno** (el
dueño ve cada uno antes del siguiente), **nada aparece de golpe** y
**60 FPS en una GTX 1060 en Media**. Técnica de la referencia del dueño
(el short de los «árboles de imagen»): cerca el árbol de verdad, a media
distancia una malla simple, lejos un **impostor** (imagen que mira a la
cámara). Estilo Ghibli/BotW: copas como masas facetadas con el cel y la
acuarela de `foliage.fmat`; corteza y piedra pintadas como hoy.

## 2. Contenido

| Árbol | Alto (u) | Biomas |
|---|---|---|
| Árbol alto del bosque | 9–14 | bosque (dosel), pantano |
| Roble | 5–8 | prado (arboledas), colinas |
| Pino de pisos | 7–12 (enano 3–5) | bosque frío, colinas, tundra |
| Abedul | 6–9 | prado, bosque frío |
| Sauce | 5–7 | pantano, orillas |
| Gigante | 40–60 | solo punto de interés (fase 4) |

- **Arbustos**: mata redonda, mata de bayas (las de la fase 1), helecho,
  mata seca.
- **Piedras**: low-poly talladas (desde §20: bloque con las esquinas
  cortadas por planos, pocas caras grandes, cel por cara, gris tibio u
  ocre, musgo neto arriba); redondas, peñón y losa.
- **Reparto** determinista por parche: dosel en rejilla de 4,8 u,
  sotobosque de 2,4 u. Un ruido de ~300 u da bosque cerrado (0,85),
  abierto (0,45) y claros. Sin árboles bajo el agua ni en pendiente
  > 0,55; sin piedras ni sotobosque en pendiente > 0,6 (2026-12-06: en una
  pared la malla del terreno no pasa por la altura exacta del punto y lo
  puesto ahí flotaba; el sotobosque usa la pendiente de su celda del
  dosel). Cada objeto tiene un id = (parche, capa, celda), para talar en
  la fase 3 y para el coop.

## 3. Generación (isolate, al cargar)

6 variantes por especie desde la semilla. **Ramas** por colonización de
espacio; **copa** = unión suave de esferas en las puntas, abollada con
ruido y pasada a malla facetada con marching cubes; color por cara
(oscuro abajo y adentro). Viento: la copa entera se mece con el tronco,
igual en todos los niveles. En el mundo, cada árbol es una **instancia**
de una variante (giro, escala ±20 %, tinte).

## 4. Niveles y fundidos

| Nivel | Árbol | Desde (Media) |
|---|---|---|
| LOD0 | ramas + copa fina, ≤ 2 500 tri, sombra | 0 |
| LOD1 | tronco + copa gruesa, ≤ 420 tri (§18; antes 250), sombra hasta 150 u | 45 u |
| Impostor | 2 tri | 160 u |
| Alfombra | color de copas pintado en `terrain.fmat` (§19) | 650–850 u |

Alta: × 1,4 las distancias; Baja: × 0,7 (no se hizo: ver §19). Arbustos y piedras chicas: LOD0,
LOD1 y desaparecen (90–120 u); los peñones llegan a 900 u.

- **Entre niveles**: en una banda los dos se dibujan y cada píxel elige
  uno con dithering (Bayer 4 × 4 + ruido por instancia). Depende solo de
  la distancia: sin estado, nunca hueco ni doble.
- **Parches nuevos** entran con el mismo dithering en 0,5 s (arregla
  `pulido_visual.md` §1.2). Un parche solo se borra ya fuera de alcance.

## 5. Impostores

- **Qué guardan**: cada variante vista desde N × N direcciones de la
  media esfera de arriba (mapa octaédrico): color sin luz + cobertura, y
  normal + profundidad. Se **iluminan en vivo** (sol, cel, nubes, noche).
  Media: 6 × 6 vistas de 64 px, 4 variantes por especie → dos atlas de
  2048² (~32 MB). Alta 8 × 8 de 96 px; Baja 48 px.
- **Captura**: rasterizador propio en Dart, en isolates (determinista y
  con tests). El `RenderTexture` del motor entrega la imagen ya
  iluminada; queda como plan B con `linearColor`. ~1–3 s la primera vez;
  caché en disco (`%APPDATA%`) para que luego cargue en < 0,3 s.
- **Dibujo**: un `InstancedMesh` de un cuadro por bloque de 4 × 4
  parches; atributos por instancia (variante, escala, tinte, fase de
  viento, nacimiento). El vertex shader lo orienta a la cámara y elige la
  vista; el fragment descarta sin cobertura (`alpha_to_coverage`) e
  ilumina como las copas. Alta mezcla 3 vistas; Media y Baja usan la más
  cercana. Sin sombras.

Cerca (< 200 u): un `InstancedMesh` por especie, variante y nivel, con
recorte por instancia. Las instancias se arman en el isolate y se suben
en tandas (≤ 1 ms por cuadro).

## 6. Presupuesto

- **GPU** (1060, Media): escenografía ≤ **1,15 ms** dentro de las 2,5 ms
  de «hierba y árboles» (LOD0/1 0,45 · sombras 0,25 · impostores 0,25 ·
  arbustos y piedras 0,15 · alfombra 0,05).
- **CPU** hilo principal: ≤ 0,3 ms por cuadro de media, ≤ 1 ms al subir
  instancias; dibujos de escenografía **≤ los de hoy** (columna `draws`
  de `--medir`).
- **Medición**: escenario nuevo «bosque frondoso» en `--medir` (vuelo
  bajo 40 s + 20 s a pie). p95 ≤ 17,5 ms y la 1060 estimada en 60 con
  Media.

## 7. Pruebas

Determinismo; densidad (bosque cerrado ≥ 0,03 árboles/u², claros 0);
nada bajo el agua; caras antihorarias; copa cerrada y bajo el tope de
triángulos; ramas conexas y que se afinan; impostor con cobertura en
todas las vistas y normales hacia la vista; pesos del fundido que suman
1; formas de colisión alrededor del tronco.

## 8. Orden

1. Base (instancias, fundidos) con las **piedras** nuevas → 2. **Roble**
→ 3. **Impostores** → 4. **Árbol alto** + bosque frondoso + medición →
5. Pino → 6. Abedul y sauce → 7. Arbustos → 8. Alfombra. Las especies aún
no rehechas siguen con el arte de hoy.

## 9. Preguntas al dueño (recomendación)

1. ¿Dosel de 9–14 u (hoy 2,2–6)? **Sí.**
2. ¿Borde de hojas sueltas en la copa de cerca? **Probar sin él primero.**
3. ¿Caché de impostores en disco (~30 MB)? **Sí.**
4. ¿Una vitrina (`--vitrina roble`) para mostrarte cada especie, abierta
   solo cuando me digas? **Sí.**

## 10. Paso 1 implementado (2026-12-05): base y piedras

- **Variantes** (`data/rock_variants.dart`): 8 piedras de la semilla del
  mundo: 4 redondeadas (LOD0 320 tri), 2 peñones y 2 losas (LOD0 1 280
  tri); LOD1 de 80 tri con la misma función de forma (la silueta
  coincide). Icosaedro subdividido + ruido + estratos inclinados + cima
  recortada; base hundida.
- **Instancias** (`data/rock_instances.dart`): el reparto de siempre
  (mismas celdas y números: los árboles no se mueven) arma un registro
  por piedra (matriz, fundido, tono, musgo por bioma, variante). Las dos
  versiones del parche traen las mismas piedras; las formas sólidas
  salen del alto de la variante.
- **Dibujo** (`presentation/rock_layer.dart`, `scenery.fmat`): 16
  `InstancedMesh` (8 variantes × 2 niveles) con recorte por instancia. El
  nivel 0 solo se carga en parches a < 120 u (se suelta a > 150 u).
  `scenery.fmat` es la luz de `terrain.fmat` más el fundido por
  instancia (misma cuenta que `domain/scenery_fade.dart`, con el
  dithering de `lod_fade.glsl` del motor) y el musgo arriba según la
  normal. Lo invisible se colapsa en el vertex shader (no se rasteriza).
- **Diferencias con §4** (hasta los pasos siguientes):
  - los peñones se van entre 480 y 560 u, porque los parches de
    escenografía llegan a 620 u; llegan a 900 u cuando el anillo lejano
    crezca con los impostores (paso 3);
  - las distancias son las de Media en todas las calidades; la calidad
    se conecta con los árboles;
  - el dithering es el patrón del motor, sin ruido por instancia.

## 11. Pasos 2–7 implementados (2026-12-05): árboles, arbustos e impostores

El dueño pidió la fase entera sin parar, para probarla y pedir cambios
después; por eso no hubo vitrina por especie (§9.4 queda para los
ajustes).

- **Plantas** (`data/plant_generator.dart`): 9 especies (árbol alto,
  roble, pino, abedul, sauce; mata redonda, de bayas, helecho y mata
  seca), **4 variantes** cada una (no 6: mitad de memoria y de dibujos).
  Ramas por colonización de espacio con la regla de Leonardo (exponente
  2,5); copa = unión suave de elipsoides en las puntas (`smin` con k
  proporcional al tamaño de la mancha) más ruido, pasada a malla con
  **surface nets** (no marching cubes: con el mismo tope salían 3 ×
  triángulos), con una rejilla que se agranda hasta entrar en el
  presupuesto. Sauce con cortinas; pino con pisos. Medidos (semilla 42):
  árboles 1 700–2 320 tri en LOD0 y 210–250 en LOD1; matas 216–368 / 32–64
  (las bayas son octaedros aparte). El alto de cada planta es el de su
  especie (`measurePlant`, sin armar la malla; la copa real queda a
  ≤ 20 %). Marcas de superficie en el alfa del color de vértice: 1 color
  liso (bayas), 0,9 hojas, 0,6 piedra, 0,3 corteza (`mesh_arrays.dart`).
- **Reparto** (`data/scenery_placement.dart`): dosel en rejilla de 16²
  por parche (~4,8 u) y sotobosque de 32² (~2,4 u; solo en parches
  cercanos). Las piedras comparten las celdas del dosel (con su propia
  tirada × 2,25 para quedar como antes). Densidad por ruido de ~300 u
  (+ uno de 90 u): claro, abierto y cerrado; en prados y colinas,
  arboledas. Sauces junto al agua (< 4 u de alto). Semillas por
  aritmética fija (no `Object.hash`). Registro común de 32 números por
  objeto (`scenery_records.dart`) e id estable = (parche, capa, celda).
  Formas sólidas: cápsula del tronco + elipsoide de la copa, cada una
  con el id de su objeto.
- **Fundidos** (`scenery.fmat`): bandas LOD0→LOD1 de 24–30 u (piedras),
  37–45 u (árboles) y 20–25 u (matas); árbol LOD1 → impostor a 140–160 u;
  matas fuera a 95–110 u; impostores fuera a 820–900 u. Mismo dithering
  complementario en todos los cambios. Hojas con manchas de follaje
  (dos escalas de ruido) y viento en el vertex shader: vaivén con fase
  por planta, cuadrático en la altura (helechos 0,6, matas 0,35).
- **Impostores** (`data/impostor_baker.dart`, `impostor.fmat`,
  `presentation/impostor_layer.dart`): 25 vistas por variante (8
  alrededor × 3 alturas de 0°, 30° y 60° + 1 desde arriba) en un cuadro
  de 5 × 5, en vez del mapa octaédrico N × N (más simple de elegir y
  sin vistas desde abajo). Rasterizador propio con z-buffer y 2 × 2
  muestras; vistas de 64 px; los 20 árboles en un atlas de 1 280 × 1 600
  (color = √albedo y cobertura; normal en la planta y marca), ~16 MB con
  mipmaps (4 niveles, para que las vistas no se mezclen). La vista más
  cercana, sin mezclar 3 (como Media). Bloques de 4 × 4 parches, sin
  recorte por instancia y sin sombras.
- **Dibujo** (`presentation/instance_layer.dart`,
  `scenery_renderer.dart`): un `InstancedMesh` por prototipo y nivel
  (piedras 8 × 2, árboles 20 × 2, matas 16 × 2) con recorte por
  instancia. Cada parche carga según su distancia: detalle (< 120 u,
  sale a 150), medio (< 240 u, sale a 270) o lejos (solo lo que se ve
  más allá de 240 u: los peñones). Parches de escenografía hasta 960 u.
  Las matas no dan sombra.
- **Tala** (fase 3): `domain/scenery_presence.dart` (`SceneryPresence`:
  `revision` y `scaleOf(id)`: 1 entero, 0 talado, entre medio rebrotando)
  se conecta con `SceneryRenderer.presence`; al cambiar la revisión se
  rearman los parches a < 300 u (instancias, impostores y formas
  sólidas). `data/scenery_objects.dart`: `sceneryObjects(sampler, key)`
  da los objetos de un parche (id, tipo, especie, pie, arriba, alto,
  radio del tronco, escala, bayas), función pura.
- **Pendiente** (se anota para no olvidarlo):
  - **alfombra** lejana (paso 8): pasados los 900 u no hay copas;
  - **caché en disco** del atlas (§9.3): hoy se arma al cargar (unos
    segundos, en un isolate);
  - **calidades**: todas usan las distancias de Media;
  - escenario «bosque frondoso» de `--medir` y la medición de la 1060:
    los hace la sesión principal (comparte `build/`);
  - `foliage.fmat` ya no lo usa nadie (se puede borrar);
  - el `scenery.md` viejo sigue describiendo las tarjetas de hojas.

## 12. Segunda vuelta (2026-12-05): racimos pintados y nada de golpe

El dueño probó §11: no le gustaron los árboles («los pinos siguen siendo
los mismos»), vio **popping** («aparecen de la nada») y los arbustos le
parecieron «más o menos igual». Su referencia: copa estilizada de muchos
racimos de hojas recortados, degradado de luz (arriba y al sol amarillo
verdoso, abajo verde azulado), sin contorno, tronco liso, torcido y
cálido con ramas que asoman, y la sombra de la silueta recortada.

- **Copas de racimos** (reemplaza la malla cerrada de surface nets de
  §11): cada racimo es una **tarjeta de doble cara** sobre la superficie
  de las masas de la copa, girada al azar, recortada en el shader con un
  borde de hojas (`leafKeeps` en `mesh_arrays.dart` y `LeafKeeps` en los
  `.fmat`, la misma cuenta). El uv de cada tarjeta lleva la esquina, la
  forma (racimo, agujas de pino, fronda de helecho) y una de 16
  variantes del borde. Todas las tarjetas llevan la **normal del
  elipsoide de la copa**: la luz pinta la masa entera con un degradado
  (`LeafTone`: al sol × (1,22; 1,12; 0,62), a la sombra × (0,78; 0,95;
  1,12)) y la banda del cel se ensancha (borde 0,3) solo en las hojas.
  Las sombras salen del mismo recorte (`alpha_to_coverage`): la silueta
  recortada en el suelo. Las hojas además tiemblan un poco por racimo.
- **Cantidades** (topes de §3 cumplidos): árboles de hoja ancha 300
  racimos de cerca (≈ 1 500–1 760 tri con las ramas) y 38 grandes en
  LOD1 (≈ 232 tri); matas 66 / 9; helecho 2 / 1 frondas por hoja.
- **Pinos nuevos**: 7–9 pisos de ramas que salen del tronco y caen
  (ramas de verdad en el esqueleto, con radios de Leonardo); cada rama
  lleva 3 tarjetas de agujas a lo largo más 2 cruzadas; relleno de
  tarjetas alrededor del tronco y una punta. Verde azulado oscuro,
  más claro arriba. ≈ 1 130 tri de cerca, 212 en LOD1.
- **Tronco**: liso y cálido (vetas suaves, sin rayado) y torcido con una
  onda senoidal por especie (`twist`: árbol alto 0,12, roble 0,2,
  sauce 0,15, abedul 0,06, pino 0,03).
- **Impostores**: pintan el mismo recorte; las hojas guardan la normal
  de la copa (sin voltear). Las **4 vistas vecinas** (dos alturas × dos
  giros) se **mezclan** con pesos bilineales (antes cada píxel sorteaba
  una con dithering: ver §15), y la esquina se reproyecta a cada vista:
  al girar alrededor de un árbol la imagen se funde en vez de saltar. La vista de arriba
  es la cuarta altura.
- **Sin popping** (regla fija del juego): nada entra ni sale dentro de lo
  que se ve.
  - Los parches se buscan bajando por el árbol de parches de cada cara
    (ya no con el LOD del terreno: al subir o bajar la cámara los
    parches cambiaban de nivel y los árboles se iban de golpe y volvían
    con fundido).
  - La distancia de un parche es a su centro **sobre el terreno** (con su
    altura); cada umbral deja todos sus objetos (a ≤ 95 u del centro)
    fuera de lo que se ve: entran a 1 040 u y se olvidan a 1 080 u
    (impostores hasta 900); detalle a 160 / 190 u (se ve hasta 45);
    nivel simple a 280 / 310 u (se ve hasta 160); sotobosque y formas
    sólidas a 220 u (matas hasta 110).
  - Al cargar se arma todo el anillo en tandas de 32 antes de mostrar
    el mundo. Lo que igual llegue tarde (un salto de la cámara) entra
    con el fundido de 0,5 s; las matas que llegan después que su
    parche nacen al llegar, no con el parche.
- **Pendiente** además de lo de §11: medir el costo de las tarjetas
  (más píxeles por árbol que la malla cerrada, también en las 4
  cascadas de sombra). Si no llega a 60, primero menos racimos de cerca
  (300 → 200) y la banda LOD0 → LOD1 más corta.

## 13. Presupuesto de dibujos (2026-12-05)

Al juntar las fases 2–5 el juego pasó de 429 a ~1 600 dibujos por cuadro
(sombra 820–950). En flutter_scene cada malla cuesta ~15 µs de CPU por
pase (escena, profundidad, sombra, reflejo): **lo que cuenta son las
mallas, no los triángulos**. Tope de la escenografía v2: **≤ 30 dibujos
en la escena, ≤ 30 en sombra, ≤ 8 en el reflejo del agua**.

- **Menos prototipos**: 2 variantes de árbol alto y de pino, 1 de cada
  otra especie (antes 3 de todo); la variedad la da un estirón de cada
  árbol en el alto (0,85–1,15, guardado en la matriz; el impostor lo
  deshace al elegir vista). Piedras: 4 variantes (2 redondas, 1 peñasco,
  1 laja).
- **Matas y piedras: un solo nivel** (la malla de cerca, con
  `lod_band` −2..−1: solo se desvanece a lo lejos), **sin sombra y fuera
  del reflejo**.
- **Árboles**: dan sombra el nivel 0 y el 1; al reflejo solo entra el
  nivel 1.
- **Impostores: una sola malla** para todos, que el motor nunca recorta
  (caja infinita), sin sombra y en el reflejo. Los parches se agregan y
  se quitan de a uno sin rearmarla. (Desde §23, 8 mallas.)
- **Una malla sin instancias sale de la escena** (no cuesta dibujos).
- Lo que queda fuera del reflejo usa la capa `RenderLayers.clouds` (la
  que el espejo no mira, como las criaturas).
- Esperado en bosque: escena ~8 de árboles + ~3 matas + ≤ 4 piedras + 1
  impostor ≈ 16; sombra ≈ 24 (nivel 0 ≤ 5 prototipos × ~2 cascadas +
  nivel 1 × 4 cascadas); reflejo ≤ 6. `debugStats` muestra `mallas=`.
- **Tarjetas**: se quedan en 300 por copa de cerca. El costo de sombra en
  píxeles no se pudo medir en esta sesión (no abre el juego); si la
  sombra sigue cara tras este cambio, la primera palanca es 300 → 200 y
  luego la banda LOD0 → LOD1 más corta.

## 14. Presupuesto de GPU (2026-12-05)

Con §13 los dibujos bajaron a 589, pero la GPU pasó de 2,5 a 9,3 ms p95
(RTX 5070 normalizada; 15 ms en el giro): el sobredibujo de las tarjetas
con recorte en la escena, la profundidad y las 4 cascadas de sombra.
Meta: ~3 ms en esa máquina sin perder el look de la referencia.

- **Sombra con sustituto**: los árboles ya no dan sombra con sus
  niveles 0 y 1. La da una tercera malla por prototipo, la del nivel
  simple (38 tarjetas grandes), en `ShadowCastingMode.shadowsOnly`
  (nivel 2 en `fade.w`): entera de cerca y se va con el nivel simple. Se
  carga en los parches de detalle y medios. Sombra ≈ prototipos de árbol
  × 4 cascadas (≤ 28 dibujos).
- **Menos tarjetas de cerca**: hoja ancha 300 → 150 racimos (× 1,2 de
  tamaño, más hacia la superficie de la copa: lo hondo no se ve), matas
  66 → 50; pino 2 tarjetas por tramo de rama (antes 3) y 3 de relleno
  por piso (antes 4).
- **Hojas más baratas en `scenery.fmat`**: la sombra de las nubes se
  calcula una vez por píxel (antes dos, en Surface y en Light); las hojas
  se saltan el ruido de la acuarela (respiración del borde, papel y
  grano), que se pagaba en cada tarjeta superpuesta. Piedra y corteza la
  conservan. (`foliage.fmat` no lo usa la escenografía v2.)
- **Distancias más cortas**: nivel 0 → 1 a 30–38 u (antes 37–45); el
  impostor entra a 80–92 u (antes 110–125 y 140–160; `treeOutStart/End`, y el
  `near_band` de `impostor.fmat` se pone desde Dart con lo mismo).
  Umbrales de parche: detalle 38 u, medio `treeOutEnd`.
- **CPU**: quitar un parche de una capa ya no recorre todas las
  instancias de la malla (cada capa guarda dónde está cada instancia de
  cada parche).
- **Sin cambiar**: las tarjetas siguen en el DepthPrepass (el motor no
  deja sacar un material opaco de él sin tocar `flutter_scene`; además
  evita sombrear lo tapado en la escena).
- **Pendiente** (medir en la sesión principal): si sigue alto, bajar a
  100 racimos y acercar más el impostor (con cuadros del atlas de 96 px
  en vez de 64, para que no se vea borroso tan cerca). Al cambiar un
  parche, el motor reempaqueta todas las instancias de la malla
  (impostores: decenas de miles): si eso pesa en la CPU, partir los
  impostores en pocas mallas por región.

## 15. Árboles lejanos sin puntitos (2026-12-06)

Observación del dueño (captura en Alta a 60 FPS): de lejos las copas se
veían «pixeladas», como manchas de puntitos o cuadros; de cerca bien.
Causas y arreglo, sin draws nuevos:

- **Vistas del impostor sorteadas por píxel**: cada píxel elegía una de
  las 4 vistas vecinas con dithering, casi siempre con pesos intermedios.
  En OpenGL (Windows, sin MSAA) eso es ruido de sal y pimienta en toda
  copa lejana. Ahora se **mezclan** las 4 (color y normal pesados por la
  cobertura; 8 lecturas de textura por píxel en vez de 2).
- **Silueta que se afina en los mips**: con el corte fijo en 0,5, el
  promedio de los mips chicos dejaba la copa llena de huecos a cuadros.
  El corte baja de 0,5 a 0,3 según el mip (de 1 a 8 px por vista).
- **Huecos de un píxel en el horneado**: entre tarjetas de hojas quedaban
  agujeritos que de lejos chispeaban. `impostor_baker.dart` los cierra
  (un hueco con 6 de 8 vecinas llenas toma su promedio, hasta que no
  quede ninguno) y suaviza el color de las hojas a medias con sus
  vecinas: la copa se lee como **masa pintada** (la referencia), con la
  luz cálida al sol y el lado azulado de `LeafTone`.
- **Hojas del árbol cercano (hasta 125 u)**: el recorte de cada tarjeta
  (`LeafKeeps` de `scenery.fmat`) engorda la hoja cuando un píxel ya
  ocupa mucho de la tarjeta (`fwidth` del uv, hasta 0,35): de lejos las
  hojas se juntan en masas en vez de chispear. De cerca no cambia.
- **Se queda igual**: el fundido entre niveles sigue siendo el dithering
  complementario del motor (patrón de 1 px, IGN), porque el árbol simple
  y el impostor tienen que repartirse los mismos píxeles. Si al medir
  todavía se nota la franja de 110–125 u, el siguiente paso es acortarla.
- Prueba: `plants_test.dart` («la copa es una masa»): ninguna vista
  horneada deja un hueco suelto rodeado de 7 u 8 píxeles llenos.


## 16. Tercera vuelta (2026-12-06): árboles de la referencia, pinos, bosque y LOD

Pedido del dueño (noche del 2026-12-06): «bosques frondosos, los pinos y
los árboles, los LODs todavía no me convencen. Acércate más los árboles a
la referencia que te di». Se aprueba con el pedido. Presupuesto igual que
§13–§14: **un solo prototipo nuevo** (tronco caído, +1 dibujo en la
escena, 0 en sombra y reflejo); escenografía ≤ 30 dibujos en ScenePass.

### 16.1 Árboles de hoja (roble, árbol alto, abedul, sauce)

La referencia es una copa hecha de **masas redondeadas que se agrupan**,
cada una con su propio degradado (arriba al sol cálida, abajo azul
verdosa), huecos entre masas por donde asoman ramas, silueta irregular
con matas sueltas en el borde y un tronco torcido que se abre en raíces.

- **Masas**: en vez de un elipsoide en cada punta de rama (decenas de
  manchas chicas que se fundían en una bola), la copa son **6–12 masas
  grandes** elegidas entre las puntas de las ramas por muestreo del más
  lejano (bien repartidas, en varias alturas: capas), más **2–5 matas
  sueltas** chicas en el borde (silueta irregular) y un núcleo chico
  (45 %, antes 60 %) que tapa el cielo en el centro pero deja huecos
  entre masas. Árbol alto 9–12 masas, roble 8–11, abedul 6–8, sauce 7–9.
- **Luz por masa**: la normal de cada tarjeta es 60 % la de su masa y
  40 % la de la copa entera: cada masa se ve redondeada con su lado al
  sol y su lado a la sombra (el `LeafTone` cálido/azulado ya existente),
  y el árbol sigue leyéndose como un todo.
- **Color**: claro arriba de cada masa y oscuro abajo; además, lo hondo
  dentro de la copa (campo de las masas muy negativo) se oscurece y se
  enfría (× (0,72; 0,84; 0,95)): la sombra azul verdosa de adentro.
- **Raíces**: 4–5 raíces que salen del pie y se hunden (tubos de 4 lados
  en 2 tramos, ≈ 64 tri); el tronco ya torcido de §12.
- Mismos topes: 150 tarjetas de cerca, 38 en el nivel simple (que caen
  sobre las mismas masas: la silueta del nivel simple y del impostor es
  la del árbol cercano).

### 16.2 Pinos nuevos

- **Pisos que se escalonan**: 6–9 pisos con separación irregular
  (± 25 %), cada uno una **falda** de 5–7 ramas que salen del tronco y
  **caen** (punta a −0,45 del radio del piso); de vez en cuando falta
  una rama (10 %): silueta irregular. Cada rama lleva 2 tarjetas de
  agujas a lo largo y una **franja colgante** en la punta, que dibuja el
  borde caído de cada piso.
- **Luz por piso**: normal = 55 % la del cono de la falda (arriba y
  afuera) + 45 % la de la copa: la cara de arriba de cada piso al sol y
  la franja de abajo a la sombra, como escalones de luz.
- **Punta irregular**: el líder se tuerce y lleva 2–3 mechones a
  distintas alturas, algo corridos.
- **Variedad**: la variante 0 es alta y derecha (8–12 u), la 1 más baja
  y **torcida** (6–9 u, tronco inclinado y ondulado). Con el estirón y
  la escala de cada instancia salen tamaños muy distintos.
- **Tono azulado**: oscuro (0,02; 0,07; 0,09), claro (0,12; 0,24; 0,2).
- Topes: ≤ 2 500 tri de cerca, ≤ 250 el nivel simple (4 tarjetas
  grandes por piso + la punta).

### 16.3 Bosque frondoso

- **Más dosel**: probabilidad de árbol por celda 0,85 → 0,93 (bosque) y
  0,8 → 0,9 (bosque frío); el bosque cerrado empieza antes (ruido > 0,5
  en vez de 0,55): desde el aire, masas continuas de copas.
- **Claros naturales**: los mismos del ruido de 300 u; en el borde de un
  claro y en el bosque abierto hay **más matas** (llega luz).
- **Sotobosque**: tirada máxima 0,2 → 0,32; en bosque helechos
  0,04 + 0,14 × densidad, matas 0,05 + 0,06 × (1 − densidad), bayas 0,03
  y **troncos caídos** 0,012 (bosque frío y pantano 0,015 y 0,01).
- **Tronco caído** (`PlantKind.log`, especie nueva de una variante, en la
  capa de matas): tronco acostado de 2,2–3,2 u, algo curvo, con muñones
  de ramas, el corte claro en las puntas y 3–4 matas de musgo encima.
  ≤ 400 tri de cerca, ≤ 70 el simple. Tiene forma sólida (cápsula a lo
  largo). No da recurso en esta fase.

### 16.4 LOD sin popping

- **Por escala, lo que se va sin sucesor**: matas, helechos y troncos
  caídos (capa de un solo nivel) además del dithering se **encogen**
  hasta el 35 % al irse (95–110 u) y crecen al nacer con su parche. Los
  impostores hacen lo mismo al irse a lo lejos (820–900 u). El cambio
  entre niveles de un árbol (cerca ↔ simple ↔ impostor) sigue con el
  dithering complementario: los dos niveles se reparten los píxeles
  (encoger uno abriría un hueco).
- **Impostor parecido al árbol cercano**: se hornea del nivel de cerca
  (con las normales por masa de §16.1, así lleva el mismo degradado) y
  el nivel simple se arma sobre las mismas masas: la silueta y el color
  se mantienen en los tres niveles.
- Piedras y piezas de construcción: sin cambio (solo dithering).

Pruebas (`plants_test.dart`): masas entre 6 y 12 en cada árbol de hoja;
el pino tiene ≥ 6 pisos y su variante 1 se inclina; el tronco caído
tiene corteza y musgo y no pasa los topes; el bosque cerrado sigue
≥ 0,03 árboles por u² y aparecen troncos caídos en un bosque.

### 16.5 Costo en el hilo principal (2026-12-06)

Con más sotobosque la vuelta `escenario` subió de 0,76–0,98 a
1,13–1,31 ms p95 (meta ≤ 0,7). El fundido por escala no cuesta CPU: va
en el vertex shader. Lo caro era poner un parche nuevo: todas sus capas
en el mismo cuadro y hasta 6 parches juntos, con dos reservas por
instancia.

- **Cola de puestas**: cada parche que llega (o cambia) se pone por
  capa (piedras, árboles, matas, impostores, formas sólidas) desde una
  cola, con un tope de **450 instancias por cuadro** (al menos una capa
  por cuadro). Al cargar el mundo se pone todo de una vez. El fundido de
  entrada sigue siendo el del parche.
- **Sin reservas por instancia**: la matriz se arma en una de paso
  (`sceneryScratch`; el motor la copia), y los impostores ya no guardan
  una matriz y una lista de atributos por instancia: al mover una se
  rearma desde su registro.

## 17. Cuarta vuelta (2026-12-06): la lámina del dueño y copas lejanas sin centelleo

El dueño revisó el build y mandó una lámina low-poly estilizada (fondo
lavanda): dos pinos altos de capas en abanico o pluma con bordes
dentados, un arbusto redondo de muchas hojitas dentadas y un árbol de
copa redonda, tronco rojizo delgado y algo curvo. Verde vivo y saturado
(como `#3fd46a`) con sombra propia en un verde algo más oscuro; troncos
marrón rojizo y lisos; hojas como tarjetas recortadas de silueta nítida
(no ruido); sombras lavanda o azuladas con la forma dentada del follaje.
No se copia tal cual: se acerca el look. Manda sobre los colores de
§12 y §16.1 (el degradado amarillo/azulado de la referencia anterior).

### 17.1 Hojas y colores

- **Racimo** (`LeafShape.cluster`): 7–10 hojas en punta alrededor
  (`|cos|^2,5`) con dientes chicos, en vez del borde festoneado redondo.
- **Abanico** (`LeafShape.fan`, nuevo): angosto en la base, ancho
  afuera, con dientes de sierra que apuntan a la punta. La misma cuenta
  en `leafKeeps` (Dart, para el impostor), `scenery.fmat` e
  `impostor.fmat`.
- **Colores** (lineales): hoja ancha de verde vivo (luz ≈ 0,07–0,14 /
  0,5–0,58 / 0,12–0,15; oscuro ≈ 0,015 / 0,15 / 0,05), pino algo más
  hondo y frío (0,04 / 0,34 / 0,14), troncos marrón rojizo (≈ 0,34 / 0,14
  / 0,08; el abedul sigue blanco). `LeafTone`: lo que mira al sol × (1,1;
  1,1; 0,82), la sombra propia × (0,7; 0,84; 0,95), un verde más oscuro y
  algo frío, no azul ni amarillo.
- **Roble**: copa redonda (radio 2,6–3,6, alto 0,37 h) sobre un tronco
  más delgado (0,19–0,25) y más curvo. **Árbol alto**: tronco 0,16–0,21.
- **Matas**: 70 racimos de 0,95 × la tarjeta (antes 50 de 1,15).

### 17.2 Pinos por capas

Cada rama lleva 2 abanicos que forman un techito (uno caído a cada
lado) y, en la punta, un abanico que baja hacia afuera (antes una franja
vertical de agujas, que de costado tapaba las capas). El cono de relleno
y los mechones de la punta siguen con agujas. Radio de copa 2,1–2,9.
Vista previa sin el juego (rasterizador propio): `fase2-plantas-lamina.png`
en la carpeta de notas.

### 17.3 Copas lejanas sin centelleo

Sin MSAA no hay alfa a cobertura, así que el recorte se ajusta al
tamaño del píxel en la tarjeta (`fwidth(leaf_uv)`):

- `detail` = 1 − smoothstep(0,04; 0,2; px): los dientes y puntas más
  chicos que un píxel se apagan hacia el contorno medio de cada forma.
  Antes el recorte cambiaba píxel a píxel al mecerse: puntitos.
- `grow` hasta 0,6 (antes 0,35): de lejos la hoja llena casi la tarjeta
  y la copa se lee como masa.
- Impostor: el corte de la silueta baja a 0,25 en los mips chicos (antes
  0,3), con los mips de siempre: copa llena, sin huecos a cuadros.

Costo: unas pocas operaciones más por píxel de hoja; el mismo número de
tarjetas en los árboles; +40 % de vértices por mata (siguen siendo
pocas: una capa instanciada). Sin medir en el juego.

## 18. Quinta vuelta (2026-12-07): pisos y domos, lo que sí se nota

El dueño probó §17 en el juego (release desde main con 19bae56) y lo vio
**igual que antes**. Por qué no se notaba:

- El bosque sí sale de `plant_generator` + `scenery.fmat` (no hay otro
  camino ni caché en disco). Pero lo que más se ve a pie y volando bajo
  es el **LOD1** (de 37–45 u hasta 110–125 u) y los impostores, y §17
  solo cambió formas de recorte y colores **dentro** de las mismas
  tarjetas.
- Muchas tarjetas quedaban **de canto** (giro al azar de ±0,9): astillas
  largas y ruido que tapaban la forma de cada hoja.
- La luz de las hojas usaba la normal de la copa entera con un borde de
  0,3: un degradé suave sobre toda la masa. Con el cel, la exposición y
  el ACES del juego, la copa quedaba como **una sola masa** verde oscura,
  sin capas.

Verificado con una vista previa fiel al juego (rasterizador sin
ventana: la luz de `scenery.fmat` —`LeafTone`, cel, relleno de cielo y
rebote, tinte `cel_shadow`, lavado—, sombra propia por mapa de sombras,
recorte con `grow`/`detail`, exposición 0,72, ACES, saturación 1,2,
contraste 1,08, 1080p, FOV 50°, sin antialias; filas a 25 u (LOD0),
50 u y 100 u (LOD1)). Capturas en la carpeta de notas:
`fase2-arboles-antes-5d0b112.png`, `fase2-arboles-19bae56.png`,
`fase2-arboles-despues.png`.

Cambios:

- **Pinos por pisos de geometría**: cada piso es una **falda** (paraguas
  bajo, combado, con 8–9 dientes: punta larga, muesca corta), doble
  cara con normales propias: arriba clara (al cielo y al sol), abajo
  hacia el suelo (sombra propia), y le hace sombra al piso de abajo. Sobre
  cada rama, una pluma en abanico acostada (textura). La punta: 3 faldas
  chicas y más caídas que terminan en pico. Se van el cono de relleno de
  agujas, el borde caído y los mechones. LOD1: faldas sin anillo medio
  (5 dientes) y 2 en la punta.
- **Hoja ancha y matas por grupos**: debajo de los racimos, un **domo
  facetado** por masa (elipsoide low-poly de 4 × 8 cerca, 3 × 6 en matas,
  2 anillos de 5 lados en LOD1: con uno solo se leía como rombos o platillos; 0,78 del radio de la masa, algo
  abollado), con la luz de su masa. Los racimos van en su borde (0,8–1,02
  del radio, antes 0,66–0,92), casi de frente hacia afuera (giro ±0,35)
  y más chicos (0,95 × la tarjeta cerca, 1,6 en LOD1; antes 1,2 y 2,1).
  La luz de cada racimo: 75 % la de su masa, 25 % la de la copa (antes
  60/40). LOD1: 16 tarjetas (antes 38) y sin domos de las matas sueltas.
- **Luz de hojas en dos tonos**: el borde luz/sombra de las hojas en
  `scenery.fmat` baja de 0,3 a 0,14. Verde del pino más vivo (luz
  0,05 / 0,46 / 0,15; oscuro 0,012 / 0,13 / 0,06).
- La geometría sólida de hojas lleva el uv en el centro del racimo: el
  recorte (`leafKeeps`, `LeafKeeps`) la deja entera, en el juego y al
  hornear los impostores (que salen de la malla nueva sin otro cambio).

Presupuesto: árboles 1 130–2 090 tri de cerca (antes 650–1 220; tope 2 500), LOD1
240–412 (antes 192–240; tope 420); matas ≤ 620 de cerca (con bayas);
las matas no usan LOD1 (capa de un nivel, §13), que queda chico. Los
triángulos suben, pero los píxeles de tarjeta con descarte bajan (LOD1
con tarjetas un 40 % más chicas en área y 58 % menos): es lo que pesaba
en la GPU (§14). **Sin medir en el juego**: hay que confirmar 60 FPS en
release en una GTX 1060.

Pruebas (`plants_test.dart`, «pisos y domos (§18)»): faldas con cara de
arriba y de abajo en los dos niveles, un domo por masa con más vértices
de racimo que de domo, y el recorte deja entera la geometría sólida.

## 19. Cierre de la fase 2 (2026-12-08)

Lo que faltaba de §4–§8 y de §14 para dar la fase por terminada.

### 19.1 Alfombra de copas (paso 8)

Los impostores se achican y se van a 820–900 u: desde el aire, más allá
el bosque desaparecía y quedaba el suelo pelado. Ahora el terreno lleva
en su uv (libre hasta hoy) **cuánto tapan las copas** y **qué parte son
pinos** en cada vértice, con la misma regla del reparto
(`canopyCover` en `scenery_placement.dart`: probabilidad del bioma ×
densidad del bosque, nada bajo el agua ni pegado a la orilla, sin
tiradas). Cobertura = probabilidad × 1,25 (una copa de ~3 u tapa más que
su celda de 4,8 u), tundra × 0,3 (pinos enanos); pinos: bosque frío
0,75, colinas 0,5, tundra 1.

- El planeta no conoce la escenografía: `buildTerrainPatch` recibe la
  regla como función (`canopy`) desde `planet_renderer.dart`. El uv.y
  lleva 10 + pinos: las piezas de los puntos de interés usan el mismo
  material con su propio uv (< 10) y no se pintan.
- `terrain.fmat`: entre 650 y 850 u se funde hacia el verde de las copas
  (hoja ancha 0,05 / 0,36 / 0,085; pino 0,025 / 0,24 / 0,09), en manchas
  de ~45 u (grupos de copas y claros, ruido de nubes). Entra debajo de
  los impostores: cuando se van, el bosque ya está pintado. Sin
  texturas, sin dibujos nuevos; unas 10 operaciones por píxel lejano.
- Costo de CPU: dos ruidos de valor por vértice al armar cada parche del
  terreno (en el isolate), poco frente al muestreo del terreno.

### 19.2 Caché de impostores en disco (§5, aprobada en §9.3)

Hornear el atlas cuesta ~1,1 s en cada carga (en el isolate). Ahora se
guarda en la carpeta temporal (`alas_impostores/`), con el patrón de
`atlas_loader.dart`. La clave es una **huella de las mallas** de cerca
de los árboles (posiciones, normales, colores, uv, índices) + el tamaño
de vista + `impostorBakerVersion`: si cambia un árbol cambia el archivo,
así nunca se ve un impostor viejo (lo que pasó con «lo veo igual»). Se
escribe a un temporal y se renombra; un archivo roto se vuelve a hornear.
Si cambia el **horneado** (rasterizador, relleno, formato) hay que subir
`impostorBakerVersion`.

### 19.3 Copas más baratas en la GPU (§14)

Con los domos de §18 debajo, las tarjetas de cerca ya no tienen que tapar
el cielo de adentro: **100 racimos** por árbol de hoja (antes 150) y
**50** por mata (antes 70), los dos de §14 «pendiente». En la vista
previa la copa sigue cerrada y con borde dentado. En LOD1, 16 tarjetas
(§18). La sombra la siguen dando los sustitutos (nivel simple), que ahora
son casi todo domo opaco: menos píxeles con descarte en las 4 cascadas.
**Sin medir en la 1060**: si en la medición del bosque frondoso la GPU
sigue arriba de lo presupuestado, el siguiente paso es acercar el
impostor (§14).

### 19.4 Lo que no se hace (decisiones)

- **Distancias por calidad** (Alta × 1,4, Baja × 0,7, §4): la calidad del
  juego cambia la resolución, no las distancias. Alargarlas en Alta
  cuesta justo la GPU que falta para los 60 FPS; quedan las de Media para
  todos. Se puede retomar después de medir.
- **Vitrina** (`--vitrina`, §9.4): el dueño no la pidió; las vistas previas
  sin ventana (carpeta de notas) cumplen ese papel.

Pruebas (`canopy_and_cache_test.dart`): el bosque tapa y la roca, el
agua y la orilla no; los pinares se marcan; el terreno lleva el uv con
la marca sin cambiar su forma; el atlas va y vuelve en bytes; la segunda
carga lee el disco y da lo mismo; la huella cambia con el árbol y la
vista.

### 19.5 Nunca negro (2026-12-08)

En una captura del build b180061 (juego sin foco, 0 FPS) se vieron
manchas **negras sólidas** con forma de copas en el horizonte, sin la
neblina que sí tiene todo lo demás lejano. El atlas horneado está sano
(ningún píxel cubierto oscuro, la ida y vuelta por la caché da lo
mismo), y un color negro de verdad se aclararía con la neblina: lo que la
atraviesa es un **NaN** en el sombreado. Sin poder abrir el juego, se
cierran todas las puertas a la vez:

- **Caché validada** (`impostor_cache.dart`, formato «IMP2»,
  `impostorBakerVersion` 2): cabecera con marca, versión, ancho, alto,
  vista, árboles, largo total y **suma de control** (FNV-1a de 32 bits)
  de las imágenes y los cuadros. Al leer se exige además la misma vista y
  la misma cantidad de árboles, y que el atlas **sirva**
  (`impostorAtlasLooksRight`: hay cobertura y ningún píxel cubierto es
  negro). Si algo falla, el archivo se borra y se vuelve a hornear.
- **Respaldo en `impostor.fmat`**: con cobertura pero sin color (atlas sin
  subir o vacío), el color medio de una copa; el tinte de la instancia
  nunca baja de 0,5 (un atributo sin subir lo dejaba en 0).
- **Normal segura** en `impostor.fmat`: si las vistas mezcladas se anulan
  (normal casi nula), la del arriba del suelo en vez de `normalize(0)`.
- **Guarda final** en `impostor.fmat` y `scenery.fmat`: si el color sale
  NaN o infinito, el color propio con algo de luz (y si aun así, un
  verde de copa). Cuesta una comparación por píxel.

Antes de la escena, el atlas siempre está listo: la capa de impostores
se crea después de hornear o leer la caché (no hay cuadros «sin
cargar»). Pruebas (`canopy_and_cache_test.dart`): caché a medias, vacía,
con un byte cambiado, con el color en negro y de otra versión: en todos
los casos se rehornea, el atlas sirve y queda una caché buena; no se usa
una de otra vista ni de otros árboles. **Falta confirmarlo en el juego**:
si las manchas siguen, no son impostores (mirar piedras lejanas y la
alfombra con `WL_SIN=arboles`).

## 20. Piedras low-poly talladas (2026-12-09)

Pedido del dueño: «ponles un diseño más bonito, cel shading, minimalista,
así como todo lo demás», o quitarlas. Antes se veían como manchas azul
marino, lisas y con brillo de plástico.

### 20.1 Por qué se veían así

- **Color**: gris azulado (0,25; 0,28; 0,32); con el tinte frío de la
  sombra cel salía azul marino.
- **Luz**: como el terreno, la banda cel usaba un 85 % el «arriba» del
  suelo: toda la piedra caía en un solo tono, sin caras. Con la malla
  suave (icosaedro de 320 a 1 280 caras) era un huevo liso.
- **Brillo**: el contorno de luz (emisivo y de composición) y el
  especular de 0,15 recorrían la silueta redonda: plástico.

### 20.2 La forma (`rock_variants.dart`)

- Un **poliedro convexo**: una caja de 2 × alto × 2·fondo, hundida un
  40 % del alto, cortada por planos:
  1. 7–9 **costados** casi verticales (algo hacia adentro): la planta es
     un polígono irregular, no un ladrillo;
  2. 4–7 **biseles** arriba que se llevan las aristas de la cara de
     arriba (en los peñones, un segundo piso);
  3. la **cara de arriba** algo inclinada.
- Cada cara con **sus propios vértices y su normal** (facetas netas), en
  abanico: 16 a 80 triángulos (antes 320 a 1 280). LOD0 y LOD1 son la
  misma malla: el fundido entre ellos no cambia nada.
- Siguen 4 variantes (2 redondas, 1 peñón, 1 losa): pocas bien hechas.
- Color de vértice: cada cara un pelín distinta (±6 %) y más oscuro
  hacia la base (hasta 0,72): se asienta.
- La inclinación de la instancia baja a ±0,17 rad (losas ±0,08): con la
  base hundida un 40 % ningún borde queda en el aire.

### 20.3 El color y la luz (`rock_instances.dart`, `scenery.fmat`)

- **Color propio** (`rockStoneColor`): entre gris tibio (0,44; 0,41;
  0,36) y ocre (0,52; 0,43; 0,30); en lo seco tira a ocre, en el frío a
  gris parejo. Tono ±12 %.
- **Cel por cara**: la banda usa la normal de la cara (solo un 17 % el
  «arriba»): cada cara cae en uno de los tres tonos (sol, medio, sombra).
  Sin relieve, vetas ni grietas: el color es casi liso (±5 % de mancha
  grande).
- **Musgo**: tono algo más oscuro que el del bioma, en las caras que
  miran arriba, con orilla neta e irregular (ruido de ~1 u); cuánto
  sube depende de la humedad del bioma (como antes).
- **Sombra** clara: el lado oscuro conserva el color de la piedra (un
  relleno de ~0,3 del color propio): gris tibio algo frío, no azul. Bajo
  una nube, ver §20.5.
- **Sin brillo**: especular 0 y sin contorno de luz emisivo; el contorno
  de composición queda al 30 %. El borde entre caras lo marca el
  pigmento de la acuarela (donde cambia la luz): un contorno suave.

### 20.4 Fotos y medida

`--foto-rocas <carpeta>` (con `--prueba`): pasa por cuatro vistas fijas
de las piedras cerca del inicio (de cerca, de lado, la pradera a la
altura de los ojos y de lejos desde arriba); escribe cada nombre en
`estado.txt` para que un script saque la captura y anota los ms de
raster de cada vista en `medidas.txt`.

### 20.5 Bajo una nube

Las nubes cubren ~45 % del cielo y su sombra le quita a todo el 80 % del
sol (`Light`, `Shade()`). Con eso las caras de la piedra quedaban del
mismo tono y teñidas de frío: lavanda (y con el color de antes, azul
marino; era buena parte de lo que se veía en las fotos). Para la piedra:

- pasa algo de luz difusa por la nube (35 % de lo que quita) **en las
  mismas bandas** que al sol: las caras se siguen leyendo;
- el tinte frío de la sombra cel, a la mitad.

Medido (release, `--prueba --hora 10`, mismas vistas): raster 2,0–2,1 ms
contra 2,5–3,2 ms con las piedras de antes; 60 FPS en todas.

### 20.6 El choque es la piedra misma (pedido del dueño, 2026-12-09)

Tras probar la v0.4.0: «La cámara sigue atravesando rocas». En su
captura, a pie en 1.ª persona en la pradera del inicio, una losa beige
cortaba la pantalla en diagonal: los ojos estaban dentro de la piedra.

Por qué: el choque de cada piedra era un **elipsoide** (centro a 0,4 del
alto, radio 0,9 del ancho). En la base medía 0,67 del ancho y la malla
llega a ~0,8–0,9: en una losa de 3,4 u sobraban **~0,6 u de piedra
afuera**, tres veces el viajero (0,2 u). Se caminaba hasta adentro y la
cámara, que solo probaba el elipsoide, también entraba.

- **El sólido es el poliedro de la variante** (`RockHull`): las
  variantes son convexas (un bloque cortado con planos, §20.2), así que
  sus mismos planos son el choque exacto, sin hueco ni sobrante. Va en
  el registro común de `Obstacle` (9 números): suelo, "arriba"
  inclinado, ancho, alcance (0,6 del ancho, para descartar rápido) y el
  achatado **negativo** `-(1 + variante + giro/2π)`. Los planos de las
  4 variantes de este mundo los pone la escenografía al crearse
  (`SceneryObstacles.rockHulls`).
- **Empuje**: una esfera toca si está a menos de su radio por dentro de
  todos los planos (en las aristas, un pelín más que la distancia real:
  del lado seguro) y sale por la cara más cercana, **nunca por la base**
  (eso la mandaría bajo tierra). Sirve igual al viajero, a las monturas,
  a las criaturas y a la cámara (todos usan `obstaclePush`).
- **La cámara**: la de 3.ª persona ya se acercaba hasta lo primero que
  tapa (`primera_persona.md` §3.1); ahora además los ojos (1.ª y 3.ª,
  a pie y montado) quedan a **0,14 u** de toda forma sólida: el plano
  cercano está a 0,1 u y sus esquinas a ~0,135, así pegado a una losa
  no se ve su interior.
- `--choques` dibuja cada piedra con su poliedro (magenta, un 1 % más
  grande que la malla).
- Prueba: cada vértice de cada piedra de un parche, y de una losa de
  3,5 u inclinada de cada variante, queda dentro del choque; un poco
  afuera de cada cara ya no toca.
### 20.7 Pasto encima de algunas (pedido del dueño, 2026-12-09)

«Encima una parte verde que se ve muy bonito. Haz que random en algunas
rocas, y es que el bioma lo permite, tenga pasto también. Poquito.»

- **Cuáles:** el 30 % de las piedras de pradera, bosque, lomas y bosque
  frío, con una tirada propia de su semilla (`hasGrassOnTop`): la misma
  para todos, y las demás piedras no cambian. Nada en desierto, nieve,
  playa, meseta ni roca.
- **Cómo:** va en el mismo canal del musgo (§20.3), sin malla ni dibujo
  nuevos: color del pasto del suelo de ese lugar, algo más claro y lima
  (`grassCapColor`). La cantidad 1 + k (k = 0,2) marca la piedra: el
  material pinta solo un **parche irregular** de la cara de arriba (casi
  plana, normal a menos de ~28° del arriba), con una mancha de ruido de
  ~0,8 u y orilla neta; no la tapa entera (la primera versión la cubría
  toda y el dueño pidió «poquito»). Costo: cero.
- **Al picar** (`recursos.md` §5.12) la copia y los pedazos llevan el
  mismo registro: el pasto sigue en la cara de arriba mientras quede, y
  se va con los pedazos. Las caras frescas (inclinadas) no lo llevan.


## 21. Lo que brilla de noche: plantas de luz y luciérnagas (pedido del dueño, 2026-12-09)

«Deberían de haber también tipos de plantas que brillen un poco. O
luciérnagas también estaría bonito. Que alumbren un poco.» La noche la
oscurece Clima (`clima.md`); esto le pone puntos de luz suaves.

### 21.1 Plantas de luz

- **Tres especies chicas** (`GlowSpecies`, `night_glow.dart`; mallas en
  `glow_meshes.dart`, facetadas, < 0,4 u):
  - **Hongo de luz:** racimo de 3, pie pálido, sombrero cian.
  - **Flor de luna:** tallo con dos hojas, corola de 5 pétalos verde agua.
  - **Helecho de luz:** 5 frondas arqueadas; brilla el último cuarto.
- **Dónde:** en la rejilla de los nodos chicos (`SmallNodeField`, celdas
  de ~3,2 u, `recursos.md` §2), en las celdas donde no salió mata,
  guijarro ni rama, con una tirada propia (las de antes no cambian):
  bosque 3,5 %, bosque frío 2 % (solo helechos), pantano 7 % (las tres)
  y orilla 3 % (solo flores). En el bosque, 60 % hongos y 40 % helechos.
  Por semilla, iguales en todas las PCs; la especie va en `species`.
- **De día** se ven normales (su color, luz del sol). **De noche** la
  parte que brilla sube su emisivo (`GlowPlants.strength`: rampa suave
  sobre el factor de noche, que ya trae el fundido del atardecer; nada
  con noche < 0,15, pleno a 0,85) con un pulso lento de ±7,5 %.
- **Alumbran un poco, barato:** sin luces dinámicas. Debajo de cada una,
  un **charco falso** sobre el pasto (el disco del charco de la fogata,
  radio 1,1 u, del color de su brillo, alfa 0,34 de noche). En calidad
  Baja, sin charco.
- **Se ven de lejos** (2026-12-10, fotos de `--foto-flora`: «un puntito
  blanco a 21 u»): emisivo ×2,2 y un **halo** por planta, el mismo disco
  suave puesto de frente a la cámara a 0,16 u del suelo, de radio
  0,5 + 0,035 × distancia (≈ 1,2 u a 20 u), alfa 0,7–0,95 según la
  distancia. Hasta **40 u** (las plantas enteras, hasta 25 u como lo
  chico).
- **Costo:** 3 especies × (tallo + parte que brilla) + charcos = 7
  dibujos instanciados; el brillo es un uniforme por especie, sin tocar
  instancias en cada cuadro.

### 21.2 Recogerlas

Con E, como una rama: dejan **1 brote de luz** (`brote_luz`, material) y
reaparecen como lo chico del suelo (`recursos.md` §3). Aviso: «E  Recoger
brote de luz»; nombre: el de su especie. Su uso (luz para la base,
tintes) queda para después.

### 21.3 Luciérnagas

- **Enjambres de 6 a 15** (tirada del id) alrededor del 12 % de las
  matas de pasto alto y del 60 % de las plantas de luz: eso los deja
  cerca del agua (las flores de luna son de orilla), del pasto alto y
  del bosque.
- **Vagan** a 0,08–0,6 u del suelo y a menos de ~1,3 u de su lugar,
  lentas (≤ 0,5 u/s), con un rumbo que gira despacio. **Destellan**:
  ~0,7 s encendidas cada 2,2–4,6 s, cada una a su ritmo. **Se apartan**
  del viajero a menos de 0,5 u (hasta 1,4 u/s). Paso fijo de 1/60 s
  (`FireflySwarm`, Dart puro, probado).
- Solo de noche (con la misma rampa) y solo los enjambres más cercanos
  a menos de 35 u: **9** en Alta/Automática, **5** en Media, **ninguno**
  en Baja (hasta 135 luciérnagas). Dos dibujos: el punto cálido (0,03 u)
  y su **halo** (disco suave de frente, radio 0,14 + 0,014 × distancia,
  alfa 0,9 del destello), que se lee a 20 u.
- **Presupuesto:** todo lo de esta sección < 0,3 ms por cuadro, con 60
  FPS firmes (medir en release).
- Prueba: `night_glow_test.dart` (rampa sin saltos, reparto por bioma y
  por semilla, vagar, destellar, apartarse e igual a 30 y 60 FPS).

### 21.4 Hongos de cueva (2026-12-10)

Para que la antorcha y la noche oscura tengan sentido también bajo
tierra: en las cuevas (`picar.md` §13) crece una cuarta especie.

- **Hongo de cueva** (`GlowSpecies.caveMushroom`): racimo de 5
  sombreritos azules; brilla **siempre** (en la cueva siempre es de
  noche), con su charco falso (alfa 0,28; sin charco en Baja).
- **Dónde** (`CaveGlow.plants`): en el 30 % de las esferas de cada cueva
  que no son de la boca, en su piso (corrido hasta 0,35 del radio del
  fondo), parado hacia el centro de la esfera. Si el punto queda dentro
  del hueco de otra esfera (flotaría) o de algo que se picó, no sale. La
  tirada sale del centro de la esfera (no del orden): igual en todas las
  PCs; ids en la capa 29.
- Se recogen igual (1 brote de luz) y reaparecen como lo chico. Las
  esferas llegan de `DigController.ops` (`CampController.caveOps`, lo
  conecta `world_page`); se recalculan cuando cambian.
- Pruebas en `night_glow_test.dart`: piso de verdad, nunca en la boca,
  ids únicos, iguales en otro orden, lo picado se los lleva.
- **Flor de cueva** (`GlowSpecies.caveFlower`, 2026-12-11): la quinta
  especie, violeta y siempre encendida, en el piso de las salas y en 1
  de cada 5 esferas del túnel (`picar.md` §15.3). Mismas reglas de
  piso, hueco e ids (celdas 1–7 de la capa; los hongos usan la 0). La
  flor misma brilla (1,6 ×) y su halo es apenas un resplandor (0,3 × el
  tamaño, 0,6 × la opacidad; `GlowSpecies.halo` y `bright`).

### 21.5 Fotos de prueba (`--foto-flora <carpeta>`)

- Con `--prueba --jugador N`: el sauce (de cerca, de lado, de lejos y
  junto a un roble o árbol alto), una planta de luz a las 22 h a **4 u**
  y a **20 u** con sus luciérnagas, y los nenúfares.
- En cada vista el viajero se para bajo la cámara (lo chico y el pasto
  se arman a su alrededor), en un lugar sin agua ni tronco a 1,5 u, y la
  vista de 1.ª persona gira hacia el objetivo como el mouse.
- `medidas.txt` anota lo encontrado y, por cada foto, la distancia real
  de la cámara al objetivo, el desvío de la mirada y dónde quedó el
  viajero: así se comprueba sin mirar la foto que el recorrido sirvió.

## 22. Sauce con volumen (pedido del dueño, 2026-12-09)

«Los demás árboles de puta madre. Ese árbol se ve súper mal.» / «Está
como las ramas y luego hay una gran separación, aire, y de repente están
las hojas que caen.» El sauce era el único árbol sin domos (§18): su copa
eran solo tarjetas, y las cortinas, tiras planas de agujas corridas un
8 % hacia afuera de la punta de su rama (de ahí el aire).

- **Masas con domo**, como los demás árboles (§18).
- **Cortinas = volúmenes:** cada una es una gota al revés facetada
  (6 lados, 3 anillos) que **nace en la punta de su rama** (arranca
  0,25 u más arriba y la envuelve), ancha arriba (0,5–0,7 u) y angosta
  abajo (35 %), hasta 0,5–0,8 de lo que hay hasta el 15 % del alto. Una
  por cada ~18 puntas, a más de 0,4 del radio de la copa.
- Sobre ellas, **racimos** (la hoja de las demás copas) de frente hacia
  afuera y algo largos hacia abajo; ya no tiras de agujas.
- **Lejos (LOD1):** una cortina de cada dos, de 4 lados y 35 % más
  ancha.
- **Triángulos:** cerca ~1 800–2 050 (tope 2 500), lejos ≤ 420.
- Todo es hoja (`SurfaceMark.leaves`): el viento, el estallido de la
  copa al talar (`recursos.md` §5.11.1), el fundido del LOD y la huella
  del impostor (que se rehornea solo) siguen igual.

## 23. Impostores en 8 mallas, de a una por cuadro (2026-12-12)

El tirón tras un salto de cámara (`picar.md` §15.3), medido con el
timeline y las muestras de CPU del modo profile: en los cuadros lentos,
un tercio del tiempo era `InstancedMeshComponent.refreshRenderItem`.
flutter_scene rehace la matriz y la caja de **todas** las instancias de
una malla instanciada cuando cambia una sola. Los impostores eran una
malla de ~55 000, y tras un salto entraban y salían parches en ~60
cuadros seguidos (10–15 ms cada uno, fuera de los pases con nombre).

- `ImpostorLayer` reparte los parches en **8 mallas** (`buckets`, por
  el hash de `PatchKey`): un parche que cambia rehace ~1/8.
- `put`, `remove` y `refresh` solo anotan; `flush()` lleva a su malla
  los cambios de **una sola** malla por cuadro, por turnos (lo llama
  `SceneryRenderer.update` tras `_pump`). Si no, varios parches en un
  cuadro tocaban las 8 y se rehacían igual todas. Al cargar,
  `flush(all: true)` lo lleva todo de una vez.
- Cada malla recuerda lo que tiene puesto (`shown`); al quitar un parche
  rearma desde ahí la instancia que se mueve al hueco, aunque la capa
  ya vaya adelantada.
- Costo: 7 dibujos más por pase en que salen (escena y reflejo, sin
  sombra). Un parche nuevo puede tardar hasta 8 cuadros (~0,13 s) en
  salir, con su fundido de siempre.

## 24. Árboles, arbustos y rocas tipo Raygeas (pedido del dueño, 2026-12-13)

El dueño mandó un video de Raygeas como referencia (cuadros en la
carpeta de notas, `referencias_raygeas/`) y, tras probar la 0.5.4 y la
0.5.5, dijo: «los árboles y arbustos los veo exactamente igual». En la
referencia: pinos **altos y angostos** de 8–10 pisos que caen, cada uno
grueso con su sombra debajo; arbustos que son **una sola cúpula
esponjosa** con luz que envuelve; piedras grises **redondeadas y medio
enterradas** en el pasto. Fotos de antes y después con `--foto-bosque`.

### 24.1 Viento con peso por altura (`scenery.fmat`, `impostor.fmat`)

Antes el vaivén era `y^1,5·0,0035 + 0,12·y²/(1 + y²)`: el segundo
término ya vale 0,1 a 2 u de altura, así que **todo el tronco** se
corría junto (se mecía entero), y el tocón talado también se movía.

- Cada planta lleva su **alto en el modelo** (sin escala) en el registro
  (`moss.x`, libre en las plantas: solo las piedras usan su color).
- **Peso** por vértice: `w = clamp((y/H − f0) / (1 − f0), 0, 1)²`, con
  `f0 = 0,3` en los árboles (H > 2 u: el 30 % de abajo del tronco no se
  mueve nada) y `f0 = 0` en matas y helechos (el pie quieto, la cima
  entera). El vaivén es el de antes **en la cima**
  (`H^1,5·0,0035 + 0,12·H²/(1 + H²)`) por `w`: arriba se mueve igual
  que antes, abajo nada, y el tronco se dobla en vez de correrse.
  Ráfaga, brisa y viento de fondo siguen como en `clima.md` §11.
- **Tocón**: usa el registro quieto (como lo de arriba al caer): no se
  mueve nada.
- **Impostor**: el mismo vaivén con la misma cuenta (fase por planta,
  ráfaga y brisa: declara los mismos parámetros de viento), aplicado a
  las esquinas del cuadro según su altura en la planta: el pie quieto y
  la copa que se mece. Por eso la malla ya **no apaga** el vaivén entre
  60 y 100 u: la malla y el impostor se mueven igual y el relevo no
  salta.
- Registros sin alto (0, p. ej. lo que se construye): la cuenta vieja.

### 24.2 Pinos en pisos (`plant_generator.dart`)

- **Más angostos**: radio de copa 1,4–1,9 (antes 2,1–2,9) para 8–12 u
  de alto; el torcido 1,1×.
- **Más pisos**: 9–12 (antes 6–9), de 0,14 a 0,86 del alto (el
  primero, nunca por debajo de 0,35 + 0,95·(radio del piso · 1,12 +
  0,2): la falda caída no tapa el pie del tronco, que es donde se tala),
  con radio
  que baja casi en línea recta hacia la punta (silueta de cono) ± 12 %.
- **Cada piso grueso y caído**: la falda cae más (0,55 del radio, antes
  0,42) y lleva un **labio**: un anillo más abajo y algo adentro del
  borde, de cara hacia afuera y abajo, oscuro. El piso se lee como una
  capa con su sombra debajo, no como un plato.
- Borde **desparejo**: 9–10 dientes (antes 8–9) con largo ± 20 %: la
  silueta deja de ser un polígono limpio.
- Las plumas de abanico, una rama de cada dos (por presupuesto).
- LOD1: todos los pisos (faldas simples de 5 dientes, sin labio), para
  que de lejos siga leyéndose escalonado.
- Topes de siempre: ≤ 2 500 tri de cerca, ≤ 420 el nivel simple.

### 24.3 Arbustos esponjosos

- **Una cúpula**: una masa central grande (0,62 × 0,5 × 0,62 del alto,
  centro a 0,42) y 4–6 lóbulos más chicos **sobre** ella, en la mitad de
  arriba: de lejos, una bola; de cerca, abollada.
- **Luz que envuelve**: la normal de los domos y racimos es un 70 % la
  de la cúpula entera (antes la de cada masa): toda la mata se sombrea
  como una nube, clara arriba y suave hacia abajo, sin bloques.
- Domos más redondos (4 anillos × 8 lados, antes 3 × 6) y más racimos
  chicos (70 de 0,7, antes 50 de 0,85): borde de hojas, no de cartón.
- Tope de matas: ≤ 700 tri (con bayas).

### 24.4 Rocas redondeadas y medio enterradas (`rock_variants.dart`)

- Siguen siendo un **poliedro convexo** (el choque y el pico usan sus
  caras exactas, §20.6), pero tallado con **muchos planos tangentes a un
  elipsoide** (26–34 direcciones repartidas, mitad de arriba más
  densa, cada una a 0,97–1,0 de la tangente): sale una piedra
  **redonda con facetas**, no un bloque con biseles.
- **Medio enterrada**: el centro del elipsoide queda casi a ras del
  suelo; asoma ~55 % del alto.
- **Bordes suaves**: la normal de cada vértice es 55 % la de su cara y
  45 % la del elipsoide: las facetas se ven, las aristas no cortan.
- Las losas: el mismo tallado, bajas y anchas. El musgo y el pasto de
  arriba (§20.3, §20.7) siguen por cara.
- Tope: ≤ 220 triángulos por piedra (antes ≤ 80): siguen siendo 4
  variantes instanciadas, el costo es de dibujos, no de triángulos
  (§13).

### 24.5 Rendimiento y fotos

- Medido con `tool/medir.ps1 -SinCompilar` antes y después (PC quieta).
- `--foto-bosque <carpeta>` (con `--prueba --jugador N`): bosque de
  pinos de lejos, un pino de cerca, arbustos de cerca, rocas y un árbol
  de hoja con viento fuerte (fondo 1,0) en dos cuadros a 0,6 s: el pie
  del tronco no se mueve entre uno y otro. Busca lugares sin agua, sin
  troncos ni rocas a la vista entre la cámara y lo fotografiado.
  Cierra el aviso de doma, deja la cámara a más de 3,2 u de cualquier
  tronco (y fuera de las copas) y elige un arbusto sin rocas a 6 u.

**Resultado (2026-12-15, rama `flora-raygeas`)**: `medir.ps1` igual
antes y después (p95 de todo 19,3 → 18,3 ms, render y draws dentro del
ruido, el estimado de la GTX 1060 sin cambio). Pinos v0 2 048 / 300 tri
LOD0/LOD1 (v1 1 824 / 300), rocas ~132 tri. Viento fuerte, dos cuadros a
0,6 s: píxeles que cambian en el pie del tronco 1,2 % → 0 %, en la parte
alta del tronco 19 % → 2 %; la copa sigue meciéndose (11 %).
El sombreado de la roca mezcla 0,6 de la normal suave sobre la de la
cara (`scenery.fmat`), así las facetas se ven pero las aristas no cortan.
Nota aparte: ya en `main`, ~8 % de los pinos y ~20 % de los robles no se
dejan morder al pie con `TreeCutter.bite` (el tronco real no coincide
con `trunkAt`); `tree_cut_test` toma la primera semilla talable.


## 26. Vegetación matemática, por etapas (Borrador, pedido del dueño, 2026-12-15)

El dueño rechazó el follaje de tarjetas recortadas («hojas en rombo, nada
que ver, ni arbustos ni árboles»; §24–§25 quedan como borrador en la rama
`flora-raygeas`, sin mezclar) y pidió: «Utilicemos la magia de la
matemática para generarlo. Rompamos por partes cómo se crea un árbol,
cómo se crea un arbusto. Y vamos a verlo haciéndolo».

Regla: nada de tarjetas con textura inventada ni recorte alfa; cada pieza
es geometría generada por fórmulas y algoritmos de crecimiento de plantas
reales, con semilla. Cada etapa se muestra aislada sobre fondo liso (como
la referencia lila) y el dueño la aprueba antes de la siguiente:

1. **La hoja** (§26.1).
2. **La ramita:** hojas por filotaxis (ángulo áureo 137,5°, alternas,
   opuestas o en verticilo para rosetas); tamaño que crece y achica.
3. **Las ramas:** colonización del espacio (Runions) o Weber–Penn; grosor
   por la regla de Leonardo (r^2,5 se conserva); base con raíces.
4. **El árbol de hoja:** ramitas en las puntas del esqueleto, en racimos
   separados (`arbol_hoja_ancha_referencia_dueño.webp`).
5. **El pino:** tronco monopodial, verticilos girados por el ángulo
   áureo, largo por la envolvente del cono, caída según el largo,
   ramillas con agujas por filotaxis; sin alma
   (`pino_referencia_dueño.png`).
6. **El arbusto:** varios tallos desde el suelo, colonización en un domo
   o esfera de Fibonacci, ramitas con rosetas.
7. **La luz:** normales mezcladas con las de la envolvente (esfera o
   cono) y oclusión por vértice según la profundidad en la copa.
8. **La roca:** superelipsoide con ruido de baja frecuencia.

Rendimiento: la geometría se genera una vez por especie y variante (4–8
por especie) con semilla, en un isolate, y se instancia; LOD de cerca a
medio (menos hojas, más grandes), impostor lejano y fundido entre LODs.
Cada etapa que entre al mundo se mide con `tool/medir.ps1`.

### 26.1 La hoja (`leaf_geometry.dart`)

Una hoja de largo 1 sobre +x, cara de arriba hacia +y. El medio ancho del
contorno a la fracción t del largo:

    w(t) = ancho · sen(π·t^a)^b · lóbulo(t)
    lóbulo(t) = (1 − d) + d · |cos(π·k·t)|^0,6

`a` corre lo más ancho hacia la base (a < 1) o la punta (a > 1); `b`
afila (b > 1) o redondea (b < 1) la punta; `k` lóbulos por lado con
hondura `d` (senos angostos, lóbulos redondos).

La superficie de cada mitad es P(t, q) = (t, q·w(t)·sen f − c·t²,
±q·w(t)·cos f), q de 0 (nervio) a 1 (borde): `f` es el pliegue del
nervio (las mitades suben en V) y `c` la caída hacia la punta. Normales
analíticas (∂P/∂t × ∂P/∂q): luz suave a lo largo y quiebre neto en el
nervio (cada mitad con sus vértices), así la luz dibuja la V sola.

Malla: el nervio con 4 puntos (se curva) y el borde cosidos como un
cierre; en las de lóbulos, 4 puntos por lóbulo con crestas y senos justo
en un punto. Pecíolo de 2 triángulos.

| Especie | ancho | a | b | k, d | f | c | Triángulos |
|---|---|---|---|---|---|---|---|
| Roble | 0,34 | 1,2 | 0,7 | 3, 0,3 | 0,2 | 0,12 | 28 |
| En punta | 0,22 | 0,75 | 1,7 | — | 0,42 | 0,18 | 20 |
| Aguja | 0,045 | 0,5 | 0,35 | — | 0,9 | 0,06 | 8 |

Una sola cara por ahora (el material descarta la de atrás): al entrar al
mundo hay que decidir entre duplicarla (×2 triángulos) o hojas de dos
caras en `scenery.fmat`. Costo: un árbol con ~300 hojas de roble son
~8 400 triángulos solo en hojas, más que el tope de §25 (2 500); de cerca
a medio el LOD baja a menos hojas y más grandes y a la hoja simple
(sin lóbulos).

Foto: `raygeas_arboles/etapas/etapa1_*.png` (render aislado fuera del
juego, con la malla de Dart).

### 26.2 Ramita, roseta y racimo (`cluster_geometry.dart`)

Criterio del dueño: «nadie se le va a quedar viendo a una sola hoja…
cuando se juntan hojas probablemente las podemos tratar como una sola
entidad». La unidad es el **racimo**, una malla fusionada que se instancia
con giro, escala y tinte por semilla (4–6 variantes por especie); hojas
sueltas solo para lo que cae (talar, viento fuerte, otoño).

- **Ramita:** tallo apenas curvo; hojas alternas que giran de a 137,5°
  (ángulo áureo), salen a ~50° del tallo, se abren casi en el plano
  (buscan la luz: la cara de arriba, lo más al cielo que deja su eje) y
  crecen y achican a lo largo: tamaño ∝ 0,45 + 0,55·sen(π·s). Más la hoja
  de la punta.
- **Roseta:** verticilos de 8, 6 y 5 hojas, cada anillo 20 % más chico,
  más parado (de 11° a 59°) y girado por el ángulo áureo.
- **Racimo:** 26 candidatas en espiral de Fibonacci sobre la esfera (sin
  la parte de abajo), como escamas: cara hacia afuera y punta cayendo por
  el meridiano. Optimización:
  1. Visibilidad: desde 2 puntos de cada hoja, rayos (Möller–Trumbore)
     hacia 48 direcciones de Fibonacci; la que no ve afuera se descarta.
  2. **Sin casco** (el dueño, 2026-12-15: «esa bola verde que está en
     medio… no»): todo el tope va en hojas que nacen cerca del centro y
     se tapan entre sí; el volumen lo da la luz.
  3. Se quedan las hojas más expuestas y repartidas (sin dos casi en la
     misma dirección) hasta el tope.
- **Luz de racimo:** normal = 65 % envolvente + 35 % hoja; color ×
  oclusión (0,58 + 0,42·profundidad) × (0,8 + 0,2·altura).
- **Dos caras** en el shader (no geometría duplicada), al entrar al mundo.

| LOD | Qué lleva | Tope | Real |
|---|---|---|---|
| 0 | 18 hojas de 8 triángulos (3 puntos por lado: con menos, la hoja sale rombo) | 150 | 144 |
| 1 | 10 hojas de 6 triángulos, 20 % más grandes | 60 | 60 |

Sin LOD2 (decidido 2026-12-15: con 3 hojas no daba la forma): más lejos
que el LOD1, el árbol pasa directo al impostor con fundido. El tope del
LOD0 queda abierto hasta la etapa 4: si con el racimo puesto el árbol se
ve ralo, sube a ~250–300 y van menos racimos por árbol.

En el racimo la hoja va sin lóbulos y más ancha (roble ×1,25, en punta
×1,6): con 150 triángulos entran ~9 hojas lobuladas y no tapan nada; los
lóbulos quedan para la hoja suelta y la ramita. Cuesta ~130 ms por racimo
(la visibilidad), una vez por variante en un isolate.

Fotos: `raygeas_arboles/etapas/etapa2_*.png` (render aislado fuera del
juego).

### 26.3 El esqueleto de ramas (`branch_skeleton.dart`)

Colonización del espacio (Runions et al., 2007), con semilla:

1. 450 atractores al azar dentro del elipsoide de la copa (roble: centro
   a 4,7, radios 3,1 × 2,3 × 3,1; copa desde 2,3).
2. El tronco sube derecho (leve desvío por semilla) hasta que un
   atractor queda a menos de la influencia (2,4).
3. Cada vuelta, cada atractor tira del nodo más cercano dentro de su
   influencia; el nodo crece un paso (0,32) hacia el promedio de esas
   direcciones más un tropismo hacia arriba (0,12); los atractores a
   menos de 0,7 de un nodo se borran. **Poda:** no crece una rama que
   forme más de ~100° con su tramo ni con la dirección de 4 pasos atrás
   (eso armaba rizos que vuelven hacia adentro).
4. Suavizado de Laplace (3 pasadas) de los tramos: sin él, zigzag.
   Después se sacan los nodos de tramos casi rectos (giro < 12°, hasta 4
   seguidos): menos anillos. Donde un tramo se dobla (> 18°) se agregan 1
   nodo (o 2 si > 40°) sobre un Catmull-Rom entre abuelo, padre, nodo e
   hijo principal: curvas suaves sin codos, y lo recto no gasta anillos.
5. Grosor por la regla de Leonardo da Vinci desde las puntas (0,034):
   r_padre^2,5 = Σ r_hijo^2,5. El pie se ensancha hasta ×1,9 en el último
   0,9 de alto, y la base se hunde a y = −0,25 con una tapa abajo.
6. Raíces (5) como **contrafuertes**: 4 puntos de control (adentro del
   tronco a 1,8 r de alto → afuera pegado al piso → hundido a 2,7–3,6 r),
   pasados por Catmull-Rom (7 anillos). Sección elíptica siempre parada:
   alta junto al tronco (alto = ancho × 2,6) y chata al final (× 0,6),
   como una aleta que baja y se aplana. El ancho se afina en curva
   (0,4 + 1,0·(1 − t)^1,6 de la parte de Leonardo) y la punta es corta y
   redondeada.

Malla: un tubo por tramo, 7 lados si r > 0,12, 5 si r > 0,05, 3 si no;
la rama que sigue al padre comparte su anillo, las laterales nacen con
anillo propio; puntas cerradas en pico. Roble: ~200–230 nodos, ~50
puntas (ahí van los racimos, §26.4), 2 000–2 200 triángulos (las curvas
suman ~800), ~15–45 ms. Si el tope del árbol aprieta, lo primero es
curvar solo las ramas gruesas.

Fotos: `raygeas_arboles/etapas/etapa3_*.png` (render aislado fuera del
juego).

### 26.4 El árbol de hoja (`tree_geometry.dart`) — en discusión

Meta del 5× (fijada 2026-12-15): ≤ 37 000 triángulos de árboles por
cuadro en el bosque denso de referencia (semilla 42, parche L8 192,226,
cámara a 1,7 u, FOV horizontal 92°). El viejo (main) da 185 144 con roble
de 1 496 / 372 triángulos, LOD0 hasta 37–45 u y LOD1 hasta 140–160 u.
Topes del nuevo: LOD0 ≤ 600 hasta 25–30 u, LOD1 ≤ 120 hasta 80–90 u,
impostor desde ~90 u.

Armado:

1. El esqueleto de §26.3.
2. **Copa de una sola malla:** matas de hojas (la forma de la
   referencia) en las puntas de afuera de la copa, elegidas por muestreo
   del punto más lejano (cobertura pareja; las de adentro no se dibujan).
   Cada mata es un domo de hojas de 8 triángulos (LOD1: de 6) que miran
   afuera y se pisan en el centro; luz de copa (normal de la envolvente
   65 % y AO por profundidad).
3. **Madera podada por grosor:** el radio de corte sube hasta el tope
   (LOD0 ~200, LOD1 ~30); 6 lados el tronco, 4 o 3 las ramas, 3 aletas de
   raíz de 4 lados; anillos solo donde dobla.
4. **Partes en orden** (rangos de índices): tocón (hasta 0,6 u), tronco
   (hasta la primera horqueta), ramas, raíces, copa. La tala las separa
   sin regenerar.

Resultado con 600: la copa se llena, pero se lee como hojas gigantes, no
como las matas de muchas hojas chicas de la referencia; con 1 200 y
2 000 tampoco (fotos `etapa4_*.png`). El tope queda en discusión con el
dueño.

### 26.5 Matas de hojitas en planos (`leaf_atlas.dart`) — en prueba

Elegido por el dueño (2026-12-15) para ver si se logra la copa de la
referencia: «Dale, muéstrame cómo quedaría. A ver si es cierto».

**Atlas** (2×2 matas por especie, 512², generado en ~250 ms):

- Cada mata: 15–20 hojas paramétricas (§26.1, con lóbulos y pliegue) en
  filotaxis de Vogel (radio ∝ √i, ángulo áureo). Las del centro, más
  altas y cruzando el centro (sin hueco); las del borde, más bajas y
  acostadas: un montoncito.
- Rasterizado con z-buffer en Dart (sobremuestreo 2×), vista desde
  arriba con un leve giro por variante. Color por Lambert con la normal
  real de la hoja (el pliegue parte cada hoja en clara y oscura), AO por
  altura, sombra de contacto (lo que hay más arriba hacia la luz oscurece
  ×0,68) y tinte por hoja entre verde azulado (0,17; 0,46; 0,33) y lima
  amarillento (0,58; 0,72; 0,2), al azar y hacia el lima las de arriba
  de la mata (como la referencia). El borde de cada hoja, hasta 22 % más
  claro que el nervio, y lóbulos 1,6× más hondos que la hoja suelta (se
  leen de lejos).
- **Alfa = distancia al borde de cada hoja** (SDF chico, chamfer 3-4):
  0,5 en el borde, sube a 1 a 7 px hacia adentro y baja a 0 a 3 px
  afuera. El borde con otra hoja también cuenta como borde. Alpha-test
  sin mezcla; el borde queda limpio con filtrado bilineal y no titila
  de lejos.
- **Contorno:** octógono convexo que encierra todas las hojas (semiplanos
  de apoyo en 8 direcciones parejas): el plano se recorta a él.

**Copa de planos** (`buildCardTree`, roble con `SkeletonParams.oakCards`:
copa más baja y ancha, puntas de 0,05 → tronco y ramas madre ~1,5× más
gruesos por Leonardo):

- **Masas separadas** (`crownMasses`, 5–7 por árbol): el esqueleto se
  parte desde el pie, siempre por el grupo con más puntas, hasta 7 ramas
  madre (8 como mucho); los grupos de < 3 puntas se suman a la masa más
  cercana. Cada masa: centro en sus puntas + 0,3 hacia afuera (afuera del
  tronco y arriba), radio 0,75 del alcance de sus puntas (1,1–2,0).
  Entre masas quedan huecos por donde se ven las ramas.
- **Cada rama madre se dibuja hasta entrar en su masa**, aunque sea más
  fina que el corte de la poda (solo LOD0).
- **Planos:** 6 triángulos (el octógono de la mata), repartidos por la
  mitad de afuera de cada masa (Fibonacci) a 0,7 de su radio, mirando
  afuera de la masa con tope de cielo; cantidad por masa según radio²
  (al menos 3).
- **Hojas en cada rama** (el dueño: «cada rama tiene algo de hojas»):
  puntos cada 0,5 u por todas las ramas de la copa desde 0,8 × su pie
  (no los pegados al tronco). Con el tope que queda se ponen matas un 22 %
  más chicas en el punto más lejano de todo plano ya puesto, una tras
  otra (los huecos más grandes primero), hasta el tope o hasta que el
  hueco mayor sea < 0,45 de una mata. Así ninguna rama queda pelada, las
  masas se pisan y salen masas chicas en el borde y abajo.
- **Madera más liviana** para dejarle tope a las hojas: ramas de 3 lados
  (4 solo si r > 0,16), anillos solo donde dobla > 22°, cada rama madre
  dibujada hasta el borde de su masa.
- **Color:** alto en la copa y afuera de la masa → lima amarillento
  (×1,14; 1,1; 0,78); abajo y adentro → verde azulado oscuro (×0,54;
  0,66; 0,78); tinte propio por masa (±8 %). Luz: normal de la masa
  60 % + de la copa 40 %.
- **Planos de canto: erosión, no trama** (el dueño vio rayas y puntitos
  con la trama de pantalla, 2026-12-15). El umbral del alpha-test sube
  con el ángulo: 0,5 + 0,5·(1 − smoothstep(0,08; 0,45; |n·v|)), con la
  normal de cara. De canto, cada hoja se achica desde su contorno hasta
  desaparecer (`erosionThreshold`). Gratis: es el mismo alpha-test.
- **Filtro de entrada:** un caminante mira horizontal ±15°, así que la
  normal de cada plano queda a ≤ 48° de la horizontal (ni al cielo ni al
  suelo: esos se ven de canto desde todos lados).
- **Huecos vistos de 4 lados:** se reservan 3–6 matas; en cada azimut
  las matas se proyectan a una grilla de la silueta y el hueco interior
  más grande se tapa con una mata que mira a ese lado.
- LOD0 **560–570** caras (copa + madera); LOD1 **114–120**. La cara de
  atrás de cada plano va por índices (mismos vértices, giro al revés: el
  material recorta caras de atrás) y no cuenta en el tope.
- Sobredibujo en la foto de frente (fragmentos de planos / píxeles de
  copa): 3,1× (LOD0) y 2,1× (LOD1). Tope acordado: avisar si pasa de 4×.
  Con alpha-test es costo de píxel (prepase de profundidad incluido).

#### En el juego (2026-12-15)

- `buildPlant(oak)` arma `buildCardTree` con el atlas de matas
  (`oakClumpAtlas`, uno por proceso). Medidas del esqueleto: alto 7, la
  copa de `SkeletonParams.oakCards` y el radio del tronco a ras del
  suelo (`trunkRadiusAt`, el ensanche de la base se apaga en ~0,25 u).
- Marca **0,85** (hojas de plano): `scenery.fmat` muestrea `clump_atlas`,
  recorta con su alfa y la erosión por ángulo; color = vértice × atlas.
  De lejos el mipmap promediaba hoja y hueco y la copa se vaciaba: se usa
  como mucho el nivel 1,5 y el borde baja de 0,5 a 0,3 con los texeles
  por píxel (las hojas engordan, como el `grow` del recorte viejo).
- El tinte bajo del roble va sin azul: `LeafTone` ya enfría la sombra y
  se iba a turquesa.
- Impostor: hornea los planos con el atlas y su erosión (versión 3).
- Tala: anillos a ras del suelo (0,12) y en el corte del tocón (0,6), que
  es donde muerde el hacha. Por ahora, **plan B**: la copa cae con el
  tronco, revienta en hojas y queda el tronco caído genérico de main.
  **Siguiente paso (meta ideal):** el tronco caído es el mismo del árbol,
  pelado (pierde ramas y hojas como partículas), partido en troncos por
  tramos del esqueleto (rangos de índices de `TreePart`).

#### Volumen, luz y costo en el juego (2026-12-15, segunda vuelta)

- **Normales:** cada vértice de un plano lleva la normal de la
  envolvente de su masa (65 %) mezclada con la de la copa (35 %), y una
  oclusión por hondura (0,55 adentro) y por debajo de la masa. Antes los
  8 vértices de un plano tenían la misma y cada mata era un cartón.
- **Luz de los planos:** degradé envuelto (no las dos bandas del cel):
  `0,22 + 1,15·wrap²`, sombra proyectada al 55 %, relleno ambiente −30 %
  y sombra verde (no el tinte frío). El lima va en la **cara al sol**
  (`smoothstep(0,5, 1, wrap)` sin sombra ni nube), no por altura.
- **Atlas lineal:** está en sRGB y se cargó como datos; el shader y el
  impostor lo pasan a lineal (cuadrado). Antes la copa salía ~2× más
  clara: de día pálida y de noche brillando.
- **Planos más chicos:** hexágono (4 triángulos, antes octágono de 6),
  ancho 1,45 (antes 1,85), hasta 54 planos en LOD0 y 20 en LOD1, con el
  mismo tope de caras (~600). Margen de la casilla 1,18 (el hexágono
  sobresale 15 % del círculo). Sobredibujo de la copa medido en el render
  aislado: 6,85× (8,0× con el mismo tope y planos de 1,85).
- **Erosión de canto en el juego:** en este motor `dFdx`/`fwidth` dan 0
  dentro del material (medido: 100 % de los píxeles). La erosión usaba la
  normal del plano sacada de derivadas: siempre «de frente», y los planos
  de canto quedaban como tiras estiradas arriba de la copa. Ahora la
  normal del plano va en la **parte entera de la UV** (octaédrica, 64
  pasos; `packCardUv`) y el vértice calcula cuánto mira de frente; el
  tope de la erosión pasa a 1,02 (de canto no queda ni el corazón de
  alfa 1). El nivel de mipmap sale de la distancia (~0,23 texeles por
  píxel por unidad), no de `fwidth`.
- **Impostor más cerca:** el árbol simple sale a 80–92 u (antes
  110–125, §4), que es lo que bajaba la GPU. Versión del impostor 5.
- Depuración: `--normales-copa` pinta la normal; con `--facing-copa`,
  cuánto mira de frente (rojo < 0,15, amarillo < 0,45, verde).
- **Pendiente fuera del roble:** las otras hojas (`grow`, `detail`), el
  borde del cel (`fwidth(lit)`) y la normal de faceta del terreno también
  usan derivadas y en el juego reciben 0.
