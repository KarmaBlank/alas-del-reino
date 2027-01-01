# Spec: Vegetación matemática (árboles, arbustos, rocas y flores por etapas)

Estado por parte (el dueño aprueba cada etapa con foto):

| Parte | Estado |
|---|---|
| §3.1 Hoja paramétrica | Aprobado (2026-12-15) |
| §3.2 Ramita, roseta y racimo | Aprobado (2026-12-15) |
| §3.3 Esqueleto (colonización, Leonardo, raíces) | Aprobado («el tronco está de puta madre») |
| §3.4–§3.8 Roble con matas de atlas y su integración al juego | Aprobado (2026-12-15) |
| §3.9 Hojas sueltas en LOD0, fijas en el mundo | **Borrador** (2026-12-15) |
| §3.10 Matas que miran a la cámara | **Borrador** (en implementación) |
| §4 Presupuesto por calidad (Media / Alta) | **Borrador** |
| §3.13 De cerca se suma, no se cambia (LOD) | **Borrador** (foto offline, falta el juego) |
| §3.12 Ramitas: las hojas nacen de las ramas | **Aprobado** (2026-12-17, el dueño) |
| §3.11 Pino, etapa 1: aguja y fronda | **Borrador** (foto pendiente de aprobación) |
| §3.14 Arbusto de rosetas | **Borrador** (etapas 1–3; en pausa tras un interruptor) |
| §3.15 Estilo Wind Waker | Descartado (código quitado el 2026-12-23; queda el texto) |
| §3.16 Copas facetadas (roble, pino, abedul, tallForest, sauce) | **Aprobado** (2026-12-18) · en el juego desde el 2026-12-23 |
| Rocas, flores (§8) | **Borrador** (sin empezar) |

Esta spec reemplaza a `scenery_v2.md` §26, que quedó como puntero.
Regla de trabajo (dueño, 2026-12-15; memoria `alas-del-reino-metodo-vegetacion`):
todo lo nuevo se hace con matemática propia y por etapas. Cada etapa lleva:
- su foto aislada;
- la referencia del dueño al lado;
- una meta de costo medida contra lo viejo (main);
- los artefactos arreglados de raíz, no disimulados.

Esta spec va **por delante** del código (SDD): cada cambio se escribe
aquí primero y va en el mismo commit que el código.

## 1. Fuente de verdad

Todo vive en `src/Features/Scenery/` y se prueba con `flutter test`. Cada
pieza tiene **una sola** función o clase que la arma:

| Pieza | Archivo | La ÚNICA que la arma |
|---|---|---|
| Hoja (contorno, pliegue, lóbulos) | `data/LeafGeometry.cs` | `buildLeaf(LeafParams)` (`LeafKind` → parámetros) |
| Ramita, roseta, racimo | `data/ClusterGeometry.cs` | `twigLeaves`, `rosetteLeaves` (+ `appendLeaf`), `buildCluster` |
| Esqueleto de ramas y raíces | `data/BranchSkeleton.cs` | `growSkeleton(SkeletonParams, seed)` (malla suelta: `buildSkeletonMesh`); masas: `crownMasses` (`TreeGeometry.cs`) |
| Atlas de matas y hojas (SDF) | `data/LeafAtlas.cs` | `buildClumpAtlas(LeafKind)` → `ClumpAtlas`; `erosionThreshold`; `packCardUv` / `unpackCardNormal` |
| Árbol (madera + copa, LODs, partes) | `data/TreeGeometry.cs` | `buildCardTree(seed, atlas)` → `TreeMesh` (`TreeLod`, `TreePart`); `trunkRadiusAt` |
| Roble como planta del mundo | `data/PlantGenerator.cs` | `buildPlant(PlantKind.oak, …)` → `_cardOak`; `oakClumpAtlas` (uno por proceso) |
| Marcas de superficie | `data/MeshArrays.cs` | `SurfaceMark` (`leaves` 0,9; `cardLeaves` 0,85; `singleLeaf` 0,83) |
| Impostor | `data/ImpostorBaker.cs`, `data/ImpostorCache.cs` | `bakeImpostors`; `impostorBakerVersion` |
| Distancias de fundido | `data/SceneryPlacement.cs` | `treeOutStart/End`; `presentation/SceneryRenderer.cs`: `lod_band`, `leaf_band` |
| Dibujo | `assets/materials/scenery.gdshader` | rama `card` de `Surface` (atlas, erosión) y de `Light` (luz envuelta) |
| Tala | `data/TreeCut.cs` | `TreeCutter` (por marcas y rangos de `TreePart`) |

Tests que la cubren:
- `pruebas/Features/Scenery/LeafGeometryTest.cs`
- `pruebas/Features/Scenery/ClusterGeometryTest.cs`
- `pruebas/Features/Scenery/BranchSkeletonTest.cs`
- `pruebas/Features/Scenery/LeafAtlasTest.cs`: SDF, contorno, llenado, erosión.
- `pruebas/Features/Scenery/TreeGeometryTest.cs`: topes, planos, UV y normal empacada, partes.
- `pruebas/Features/Scenery/PlantsTest.cs`: color del roble e impostor sin huecos.
- `pruebas/Features/Scenery/TreeCutTest.cs` (la tala).

Herramientas de foto y medición:
- `--roble` (`camp/presentation/BosquePhoto.cs`): secuencia de distancias, de cerca, claro y 12 u con sol de costado.
  - Con `--pino`, la misma secuencia sobre un pino.
  - `--distancias 6,10,14,20,34,40` cambia las distancias (por defecto 20, 30, 60, 90 y 120).
- `--normales-copa` y `--facing-copa`: vistas de depuración.
- `--toma-bosque` con `--medir` (`world/presentation/TomaFija.cs`): cámara quieta en el bosque más tupido, la misma toma en main y en la rama.

## 2. Referencias del dueño

| Referencia | Para |
|---|---|
| ![](../art/vegetacion/referencia_arbol_hoja_ancha.png) | Árbol de hoja: matas de muchas hojas chicas, masas separadas, lima arriba y verde azulado abajo |
| ![](../art/vegetacion/referencia_pino.png) | Pino (§8) |
| ![](../art/vegetacion/referencia_arbusto_rosetas.png) | Arbusto de rosetas (§8) |
| ![](../art/vegetacion/referencia_arbusto_roca_flores.png) | Arbusto, roca y flores (§8) |
| ![](../art/vegetacion/referencia_claro_bosque_rocas.png) | El claro con rocas |

## 3. El método, etapa por etapa

### 3.1 La hoja (`LeafGeometry.cs`) — Aprobado

Una hoja de largo 1 sobre +x, con la cara de arriba hacia +y. El medio
ancho del contorno a la fracción t del largo es:

    w(t) = ancho · sen(π·t^a)^b · lóbulo(t)
    lóbulo(t) = (1 − d) + d · |cos(π·k·t)|^0,6

- `a` corre lo más ancho hacia la base (a < 1) o hacia la punta (a > 1).
- `b` afila la punta (b > 1) o la redondea (b < 1).
- `k` es la cantidad de lóbulos por lado y `d`, su hondura.

La superficie es P(t, q) = (t, q·w(t)·sen f − c·t², ±q·w(t)·cos f), con q
de 0 (nervio) a 1 (borde). `f` es el pliegue del nervio y `c`, la caída
hacia la punta. Las normales son analíticas (∂P/∂t × ∂P/∂q): la luz
dibuja sola la V del nervio.

| Especie | ancho | a | b | k, d | f | c | Triángulos |
|---|---|---|---|---|---|---|---|
| Roble | 0,34 | 1,2 | 0,7 | 3, 0,3 | 0,2 | 0,12 | 28 |
| En punta | 0,22 | 0,75 | 1,7 | — | 0,42 | 0,18 | 20 |
| Aguja | 0,045 | 0,5 | 0,35 | — | 0,9 | 0,06 | 8 |

![](../art/vegetacion/etapa1_hoja_roble.png)
![](../art/vegetacion/etapa1_tres_especies.png)

### 3.2 Ramita, roseta y racimo (`ClusterGeometry.cs`) — Aprobado

- **Ramita:** hojas alternas giradas por el ángulo áureo (137,5°), que
  salen a ~50° del tallo y se abren hacia la luz. Tamaño ∝ 0,45 + 0,55·sen(π·s).
- **Roseta:** verticilos de 8, 6 y 5 hojas. Cada anillo es 20 % más
  chico, más parado (de 11° a 59°) y va girado por el ángulo áureo.
- **Racimo:** 26 candidatas en espiral de Fibonacci sobre la esfera.
  Se quitan las que no ven afuera: rayos de Möller–Trumbore hacia 48
  direcciones. Va **sin casco** y se quedan las más expuestas y repartidas.
- **Luz:** normal = 65 % envolvente + 35 % hoja; oclusión
  0,58 + 0,42·profundidad.

![](../art/vegetacion/etapa2_ramita_roseta.png)
![](../art/vegetacion/etapa2_racimo_lods.png)

### 3.3 El esqueleto (`BranchSkeleton.cs`) — Aprobado

**Colonización del espacio** (Runions 2007):
- 450 atractores en el elipsoide de la copa.
- Influencia 2,4, paso 0,32, tropismo 0,12, muerte a 0,7.
- Poda de giros > ~100° (si no, salen rizos).
- Suavizado de Laplace en 3 pasadas.
- Se sacan los nodos de tramos rectos (giro < 12°) y se agregan nodos
  Catmull-Rom donde dobla (> 18°).

**Grosor y pie:**
- Grosor por la **regla de Leonardo**: r_padre^2,5 = Σ r_hijo^2,5, desde
  las puntas (0,034; 0,05 en `oakCards`).
- El pie se ensancha ×1,9 en el último 0,9 de alto.

**Raíces:** 5 contrafuertes por Catmull-Rom, en sección elíptica alta
junto al tronco (×2,6) y chata al final (×0,6).

**Masas de la copa** (`crownMasses`, 5–7):
- El árbol se parte por la rama madre con más puntas.
- Centro de cada masa: sus puntas + 0,3 hacia afuera.
- Radio: 0,75 del alcance de sus puntas.

![](../art/vegetacion/etapa3_esqueleto.png)
![](../art/vegetacion/etapa3_pie.png)

### 3.4 Copa en masas y llenado por huecos (`buildCardTree`) — Aprobado

- **Planos por masa:** se reparten en la mitad de afuera de cada masa
  (Fibonacci) a 0,7 del radio. La cantidad va por radio², con mínimo 3.
- **Hojas en cada rama** (el dueño: «cada rama tiene algo de hojas»):
  1. Hay un punto cada 0,5 u por las ramas de la copa.
  2. En el punto más lejano de todo plano ya puesto va una mata chica
     (×0,78).
  3. Se repite hasta el tope, o hasta que el hueco mayor sea menor que
     0,45 de una mata.
- **Huecos vistos de 4 lados:** se reservan 3–6 matas. En cada azimut se
  tapa el hueco interior más grande de la silueta (grilla de 24).
- **Filtro de entrada:** la normal de cada plano queda a ≤ 48° de la
  horizontal (|n.y| ≤ 0,75). Un caminante mira horizontal.
- **Madera liviana:**
  - tronco de 6 lados;
  - ramas de 3 lados (4 si r > 0,16);
  - anillos solo donde la rama dobla > 22°;
  - cada rama madre se dibuja hasta entrar en su masa.
- **Partes en orden** (rangos de índices, `TreePart`): tocón (hasta 0,6
  u), tronco, ramas, raíces y copa. El tocón y el suelo llevan anillo
  forzado (0,6 y 0,12).
- **Cara de atrás:** va por índices (los mismos vértices con el giro al
  revés) y no cuenta en el tope.

### 3.5 Atlas rasterizado, SDF y erosión (`LeafAtlas.cs`) — Aprobado

**Atlas:** 2×2 matas, 512².
- Cada mata lleva 15–20 hojas de §3.1 en **filotaxis de Vogel** (radio ∝
  √i, ángulo áureo): las del centro más altas, las del borde acostadas.
- Se rasteriza con z-buffer en Dart (sobremuestreo 2×).
- Luz: Lambert con la normal de la hoja, AO por altura y sombra de
  contacto (×0,68).
- Tinte por hoja entre verde azulado (0,17; 0,46; 0,33) y lima
  (0,58; 0,72; 0,2).
- Borde de cada hoja hasta 22 % más claro. Lóbulos ×1,6 más hondos.

**Alfa = distancia con signo al borde de cada hoja** (chamfer 3-4):
- vale 0,5 en el borde, 1 a 7 px hacia adentro y 0 a 3 px hacia afuera;
- el borde con otra hoja también cuenta como borde;
- alpha-test sin mezcla.

**Contorno:** el hexágono convexo que encierra la mata. El margen de la
casilla es 1,18 (el hexágono sobresale hasta 1/cos 30° del círculo).

**Erosión por ángulo** (reemplaza la trama: el dueño vio «rayas y
puntitos»):

    umbral = borde + (1,02 − borde) · (1 − smoothstep(0,08; 0,45; |n·v|))

- De canto, cada hoja se achica desde su contorno hasta desaparecer.
- El tope es 1,02 para que no quede ni el corazón de alfa 1.
- `borde` va de 0,5 a 0,3 con los texeles por píxel.
- Con matas que miran a la cámara (§3.10) la erosión queda como respaldo.

![](../art/vegetacion/etapa5_atlas_oak.png)
![](../art/vegetacion/etapa5_canto_antes_despues_1.png)

### 3.6 Luz de copa — Aprobado

- **Normal por vértice:** envolvente de su masa (65 %) + copa (35 %).
  Varía dentro de cada plano, así la masa se lee en degradé.
- **AO por hondura en la copa:**
  `(0,55 + 0,45·s²(3−2s)) · (0,78 + 0,22·(n.y·0,5+0,5))`,
  con s = (e − 0,35)/0,65 y e la distancia elipsoidal al centro de la
  copa.
- **En el shader** (`Light`, rama `g_card`):
  - luz envuelta `0,22 + 1,15·wrap²` con wrap = (n·l + 0,45)/1,45;
  - sombra proyectada al 55 %;
  - lima (1,25; 1,17; 0,6) en la cara al sol (`smoothstep(0,5, 1, wrap)`,
    sin sombra ni nube);
  - relleno ambiente −30 %;
  - sombra verde (0,86; 0,97; 0,8), no el tinte frío del cel.
- **Atlas en sRGB → lineal** (cuadrado), en el shader y en el impostor.

### 3.7 LOD e impostor — Aprobado (distancias: ver §4)

| Nivel | Qué lleva | Caras (roble) | Hasta |
|---|---|---|---|
| LOD0 | madera 6/3 lados + hasta 54 matas hexagonales de 1,45 (+ hojas sueltas, §3.9) | ~600 + hojas | 24–30 u (`lod_band`, `treeLodStart/End`) |
| LOD1 | madera 4 lados + hasta 20 matas de 2,6 | ~120 | `treeOutStart/End` |
| Impostor | atlas de vistas horneado desde los planos (con erosión y atlas lineal) | 2 | 820–900 u |

- Todo cambio de nivel va con **fundido por trama** (nada aparece de
  golpe).
- Lo que se va por completo se colapsa en el vértice: no pinta ni un
  píxel.
- El impostor cierra los huecos de un píxel rodeados de hojas, en hasta
  8 pasadas (versión 5).

### 3.8 Tala (`TreeCut.cs`) — Aprobado (plan B)

- El hacha muerde en el anillo del tocón (0,6).
- La copa cae con el tronco, revienta en hojas y queda el tronco caído
  genérico de main.
- **Meta ideal (pendiente §9):** el tronco caído es el mismo del árbol,
  pelado y partido por rangos de `TreePart`.

### 3.9 Hojas sueltas en LOD0, fijas en el mundo — Borrador

El dueño: «cada hoja no debe ser algo en 3D, las hojas son planas. Pero
si se ponen en ángulos distintos desde su origen, que es la rama, genera
luz. Lush».

1. **Una hoja = un quad de 2 triángulos** con el recorte alfa de UNA hoja
   de §3.1.
   - Va en las casillas 4–11 del atlas (que pasa a 1024², 4×4: las
     casillas 0–3 son las matas, a la misma resolución que antes).
   - Son 8 variantes por especie. Llevan los lóbulos, el nervio más
     oscuro y el borde claro (+22 %), y el mismo SDF.
   - El plano es un **hexágono** (4 triángulos) ajustado a la hoja más
     el borde del SDF, orientado por el eje de la hoja. Con el rectángulo
     (2 triángulos) la hoja cubría ~45 % y el sobredibujo era ~1/3 más
     alto: manda el sobredibujo, no el triángulo. Test: la hoja cubre
     ≥ 50 % del hexágono y nada queda afuera.
2. **Cada hoja nace en su ramita:**
   - Va por las puntas del esqueleto (el último 1,2 u de cada rama
     terminal), una cada 0,14 u, y gira de a 137,5° alrededor de la
     ramita.
   - Y por una **ramita por mata**: donde va cada mata de §3.4 sale una
     ramita hacia afuera de su masa (largo 0,7 del ancho de la mata) con
     8 hojas (en una mata de 1,45; escala con su área) en filotaxis de
     Vogel. Sin esto, con solo las puntas del
     esqueleto, la copa quedaba rala (foto de la etapa 6, primera
     versión): las puntas son pocas.
   - El pecíolo sale a ~50° y la lámina se abre hacia afuera de la masa
     y hacia arriba (afuera 0,5, arriba 0,3).
   - Caída y giro al azar por semilla (±20°, ±25°).
   - Largo 0,40–0,52 u (con 0,30–0,40 se veía rala y con huecos). Fija
     en el mundo: **no mira a la cámara**.
3. **Sin hojas internas:** se descarta la hoja que queda a menos de
   0,55 del radio de su masa, o adentro de otra masa (< 0,65 de su
   radio).
4. **Luz «lush»:**
   - La normal es 45 % la de la hoja y 55 % la de la envolvente de su
     masa. Cada hoja agarra el sol distinto y la copa no pierde volumen.
   - AO como §3.6.
   - Dos caras: el reverso (visto de atrás) es ×1,15 más claro y suma
     translucidez a contraluz:
     `0,35 · max(0, v·sol) · sombra`.
5. **Marca `SurfaceMark.singleLeaf` (0,83).** Usa la rama `card` del
   shader: atlas, erosión con la normal empacada en la UV y luz envuelta.
6. **Fundido hojas ↔ matas por distancia** (reemplazado por §3.13: de cerca
   las matas se quedan y las hojas se suman) (`leaf_band`, por calidad,
   §4). Las hojas y las matas van en la misma malla LOD0:
   - las hojas se quedan con cobertura w;
   - las matas, con la trama complementaria −(1 − w);
   - lo que llega a 0 se colapsa en el vértice y no cuesta píxeles.
   - **Matas de fondo** (`SurfaceMark.cardBacking`, 0,86): el 30 % de
     las matas (al azar por semilla) no se funde y queda detrás de las
     hojas. Tapa los huecos entre hojas con verde de hondura sin pagar
     una hoja por cada hueco. De lejos se ven igual que las demás matas.

   Los pinos, el LOD1 y el impostor no cambian: el horneado del
   impostor salta las hojas sueltas (versión 7).
   La foto del «antes» se saca con `--sin-hojas-sueltas` (banda bajo 0:
   solo matas).
7. **Cantidad:** la manda el sobredibujo, no el triángulo.
   - Tope `maxSingleLeaves` = 600 por roble: 2 400 triángulos, más la
     cara de atrás por índices. No cuentan en el tope de caras del LOD0;
     el test de plantas le da al roble 2 500 + 8·600.
   - Cuidado: esos vértices corren el shader en todo roble LOD0 (< 38 u)
     aunque estén colapsados lejos de la banda.
   - La meta es **≤ 2,5×** de sobredibujo de la copa a 12 u, medido en
     el render aislado. Se cuentan los fragmentos de UNA cara por plano
     (la GPU descarta la de atrás) sobre los píxeles de copa, promedio
     de 0°, 90° y 180°.

   **Barrido (2026-12-15, semillas 1 y 2):**

   | Variante | Cerca (hojas + fondo) | Silueta cerca / matas |
   |---|---|---|
   | 1 100 hojas, cuadrado, sin fondo | 3,5× | 1,0 |
   | 800 hojas, hexágono, 25 % fondo | 2,7–2,9× | 1,0–1,06 |
   | **600 hojas, hexágono, 30 % fondo (elegido)** | **2,55–2,65×** | 0,92–0,95 |
   | 500 hojas, hexágono, 25 % fondo | 2,3–2,5× | 0,82–0,89 |

   - Las matas solas (media distancia) dan **2,9–3,0×**: no cumplen.
   - Bajar las matas del LOD0 a 80 baja a 2,75–2,85×, pero pierde 5 %
     de silueta. El sobredibujo por píxel casi no cambia: viene del
     encime que da el volumen.
   - Matas más tupidas en el atlas (22–27 hojas en vez de 15–20) bajan
     solo 0,1× y cambian el look aprobado: descartado.
   - Lo que decide es el ms de GPU de la toma del bosque contra main
     (§4). Sin medir todavía: la pantalla estaba ocupada.

### 3.10 Matas que miran a la cámara — Borrador (en implementación, 2026-12-15)

El dueño: «como una foto en 2D se ven bien, pero giras el árbol y se ve
como el culo». Un plano fijo se ve de canto desde algún lado; la erosión
lo borra, pero la copa se ralea y las matas se estiran en tiras (foto del
giro, §6). Si cada mata mira a quien la ve, nunca está de canto.

1. **Todas las matas** del roble (LOD0, matas de fondo y LOD1) giran
   alrededor de su centro hacia la cámara, en el vértice. Las hojas
   sueltas (§3.9) no: esas son fijas en el mundo.
2. **Datos por vértice:**
   - posición = el centro de la mata (cada mata queda en su lugar 3D: la
     copa conserva el paralaje);
   - UV fraccionaria = el atlas, como siempre; la esquina de la casilla
     sale de ella (`fract(uv·4)`);
   - UV entera = el ancho (x: `w·16`, hasta 3,9 u) y un giro propio en
     pantalla (y: 64 pasos en ±0,45 rad, por semilla);
   - normal = la de la envolvente en el centro de la mata. En el vértice
     se le suma un abombado de pelota: hacia la esquina (×0,7) y hacia
     quien mira (×0,4). Así la mata se ve redonda y no un cartón de un
     tono. `expandBillboards` hace lo mismo, así el impostor sale con la
     misma luz (sin el término hacia quien mira, las normales del
     impostor miraban de costado: falló el test de las vistas);
   - AO = la del centro, algo más oscura en el borde de abajo.
3. **En el vértice:** derecha = arriba × hacia la cámara, arriba' =
   hacia la cámara × derecha (arriba = el eje y del árbol). La esquina
   va a `centro + derecha·x + arriba'·y`, con (x, y) girados por el
   giro propio. El mismo cálculo en Dart (`expandBillboards`) para el
   impostor y el render aislado.
4. **Sombra:** la sombra del árbol la da el sustituto (el LOD1 que solo
   se dibuja en el mapa de sombras, `instance_fade.w > 1,5`). Ahí la mata
   mira **al sol** (`sun_dir`), no a la cámara: la sombra no cambia al
   girar la cámara. El motor no dice en qué pase está; el sustituto sí.
5. **Sin erosión de canto** en las matas (siempre de frente). La
   erosión queda para las hojas sueltas.
6. **Costo:** una mata siempre de frente pinta su área entera (antes,
   las de canto se borraban). Con el tamaño viejo (1,45) los fragmentos
   de las matas casi se duplicaban (4,0×). Por eso van más chicas y con
   tope:
   - LOD0: matas de 1,0 (antes 1,45), hasta 70;
   - LOD1: matas de 1,8 (antes 2,6);
   - las hojas por ramita se cuentan contra una mata de 1,0 (si no,
     quedaban 3–4 por ramita).

   Barrido (render aislado, 270×310, promedio de 0°, 90° y 180°,
   semillas 1 y 2; fragmentos de una cara por plano):

   | Variante | Matas: fragmentos | Matas: silueta (px) | Sobredibujo |
   |---|---|---|---|
   | Planos fijos (d79c6cc) | 22 600–23 000 | 7 400–7 900 | 2,9–3,05× |
   | Siempre de frente, 1,45, sin tope | 47 500–47 900 | 11 900 | 4,0× |
   | 1,15, hasta 70 | 23 600–25 300 | 8 700–9 300 | 2,7× |
   | **1,0, hasta 70 (elegido)** | **17 800–19 300** | **7 400–8 000** | **2,4×** |
   | 0,9, hasta 70 | 14 600–15 200 | 6 700–6 900 | 2,2× |

   | LOD1 | Fragmentos | Silueta (px) |
   |---|---|---|
   | Planos fijos de 2,6 | 21 200–24 300 | 8 600–9 900 |
   | Siempre de frente, 2,6 | 44 200–48 700 | 13 500–15 400 |
   | 1,9 | 23 800–24 500 | 9 600–10 500 |
   | **1,8 (elegido)** | ≈ el viejo | ≈ el viejo |

   Con 1,0 la silueta es la de antes, con ~18 % menos fragmentos y
   sobredibujo 2,4× (cumple ≤ 2,5×). De cerca (hojas sueltas + fondo):
   2,4–2,6×.

   Se ve parejo desde todos los lados, sin tiras. El costo: la copa a
   media distancia tiene algún hueco entre matas, y a 0° asoma la punta
   de la guía arriba de la copa (con 1,45 la tapaba).

   Las imágenes: `etapa7_giro_matas_camara.png` (giro 0–180°, solo
   matas) y `etapa6_hojas_sueltas_vs_matas.png`.
7. Pendiente: el adelanto hacia la cámara según la profundidad (para que
   las matas no se corten en líneas duras entre sí) no entra en esta
   vuelta: el centro de la mata no es un vértice del hexágono.

### 3.13 De cerca se suma, no se cambia — Borrador (2026-12-17)

Lo que dijo el dueño: «está siendo un poco demasiado disruptivo el que te
acerques y cambie el árbol de una… el LOD se ve bien, pero cambia a lo
otro y el otro se ve más pelado». Con §3.9, a 7–9 u (Media) las matas se
cambiaban por las hojas sueltas: el cambio se notaba y la copa de cerca
quedaba más rala. Además, a 30–38 u el LOD1 (20 matas de 1,8, sin ramas)
se veía más oscuro y con matas flotando.

1. **De cerca las matas se quedan.** Las hojas sueltas se suman encima,
   como detalle de borde y silueta. El shader ya no funde las matas
   (marca 0,85) con la banda; solo las hojas sueltas (0,83) entran con
   ella.
2. **Fundido largo:** `leaf_band` Media 6–12 u (antes 7–9) y Alta
   10–18 u (antes 13–16).
3. **Menos hojas sueltas:** 400 por roble (antes 600). Con las matas
   debajo se ven igual y cuestan menos a 6 u.
4. **LOD1 parecido al LOD0:**
   - 38 matas de 1,3 (antes 20 de 1,8); el tope de 220 caras deja ~40;
   - ramas (madera 60, antes 30);
   - 14 % más claro (`tint1`).

   Medido a la misma resolución: el verde medio del LOD1 era 78,7 contra
   95,4 del LOD0 (−17 %), y con 1,14 queda a ±3 %. Los fragmentos no
   cambian (20 841 contra 20 359). Triángulos: 216 → 382.
5. **Cómo se mide:** render aislado de la semilla 1 a la resolución real
   de cada distancia (Media: 655/d px por u, 0,70 de 1080p con ~60° de
   campo), mostrado al mismo alto. El fundido con trama se aproxima
   mezclando las dos imágenes por su cobertura, así que el fantasma a 10
   y a 34 u es de la aproximación.

   | Distancia | Fragmentos antes | Fragmentos después |
   |---|---|---|
   | 6 u | 343 163 | 495 632 (1,44×) |
   | 10 u | 118 379 | 138 303 (1,17×) |
   | 14 u | 60 264 | 60 264 |
   | 20 u | 29 476 | 29 476 |
   | 34 u | 11 215 | 11 368 |
   | 40 u | 8 720 | 8 941 |

   - A 6 u el árbol es 1 o 2 en pantalla. Con 600 hojas era 1,66× y con
     250, 1,25×; se bajaron hojas antes que matas.
   - Triángulos del LOD0: 6 538 → 5 170.
6. **Foto:** `etapa9_lod.png`, antes y después a 6, 10, 14, 20, 34 y
   40 u.

![](../art/vegetacion/etapa9_lod.png)

### 3.12 Ramitas: las hojas nacen de las ramas — Aprobado (2026-12-17)

Lo que dijo el dueño (jugando 94e0dd0): «que las hojas estén más pegadas
a las ramas, parece que están flotando, que no nacen de las ramas». En
su foto, desde abajo, las ramas son palos gruesos y pelados que terminan
de golpe, y las hojas forman una nube alrededor sin nada que las una.

La causa: la madera se poda por grosor hasta entrar en 170 triángulos.
Cada rama termina en el primer nodo más fino que el corte, con una tapa
gruesa, y las ramitas del esqueleto nunca se dibujan. Las matas y sus
ramitas de hojas se ponen sin madera.

1. **Ramitas visibles (LOD0):** todo tramo del esqueleto que la poda no
   dibujó (2.º y 3.er orden, radio por Leonardo, r^2,5) se dibuja como
   prisma de 3 lados:
   - cadenas por el hijo más grueso;
   - anillos solo donde dobla > 22°;
   - punta en cono;
   - radio = el del esqueleto × 0,75;
   - se cortan en el 0,92 de la copa: afuera no hay hojas y quedaban
     palos pelados asomando;
   - solo donde llevan follaje (2026-12-17, el dueño aprobó las ramitas y
     pidió recortar las puntas peladas del borde): las hojas se ponen
     primero, y un nodo se dibuja si tiene una hoja o una mata a
     ≤ 0,5 u, o si lleva a otro que la tiene. Toda punta termina en
     follaje y ninguna ramita queda suelta. Saca ~80–110 triángulos por
     roble.

   Van aparte de la madera y del tope de matas (la parte `ramitas`). El
   LOD1 no las lleva: a esa distancia no se leen.
2. **Las ramas mayores no terminan en muñón:** la rama podada sigue en
   sus ramitas, con su propio radio, que se afina hasta la punta.
3. **Cada mata nace de una ramita:**
   - se busca el punto más cercano del esqueleto (fuera del tronco) al
     arranque de la mata;
   - de ahí sale una ramita de un tramo (0,028 → 0,014) hasta pasar el
     centro de la mata en 0,2 de su ancho; si la mata está a ≤ 0,3 del
     esqueleto, no hace falta;
   - las hojas sueltas de esa mata se ponen a lo largo de esa ramita, a
     ≤ 0,2 de su eje (antes 0,32 de un eje en el aire).
4. **Hojas en grupos en las puntas:** las hojas de las puntas del
   esqueleto van en el último 0,9 u (antes 1,2), una cada 0,11. Con el
   tope de 600 se reparten primero las puntas de todas las ramitas
   (ordenadas por su número desde la punta y, dentro de cada número, al
   azar). Antes iban todas al azar, y la mitad de las ramitas quedaba
   pelada hasta la punta.
5. **Corteza:** más oscura (0,27/0,17/0,11, antes 0,36/0,22/0,13) y con
   una variación de ±12 % por nodo (con ruido), para que no sea un beige
   plano.
6. **Costo** (render aislado, de cerca, 270×310, a 6° de altura):

   | Semilla | Triángulos LOD0 antes → después | Ramitas | Fragmentos de cerca |
   |---|---|---|---|
   | 1 | 5 132 → 6 538 (+27 %) | 1 206 | 26 214 → 26 228 |
   | 2 | 5 590 → 6 784 (+21 %) | 1 194 | 29 139 → 29 305 |

   - Las ramitas tienen tope propio: `maxTwigFaces` = 1 400, fuera del
     de madera y matas.
   - Los fragmentos casi no cambian: las ramitas son finas y tapan hojas
     que ya estaban.
   - El LOD1 y la sombra del LOD1 no cambian. El impostor sí las hornea
     (v9).
7. **Fotos de la etapa:** `etapa8_ramitas.png`. Arriba, desde abajo como
   la foto del dueño, antes y después; abajo, el giro.
   - Desde abajo se ve cómo cada grupo de hojas sale de una ramita y las
     ramas mayores se abren en ramitas que se afinan.
   - Quedan unas pocas ramas madre peladas en el borde: se dibujan hasta
     entrar en su masa a propósito, porque la referencia deja ver las
     ramas.

![](../art/vegetacion/etapa8_ramitas.png)

### 3.11 Pino de frondas — etapa 1 Aprobada (2026-12-17); etapas 2 y 3 Borrador

La referencia del dueño (`referencia_pino.png`) es un abeto estilizado:
pisos de ramas que cuelgan en capas, cada rama una placa en «V» (un
chevrón), clara en las puntas y arriba, oscura adentro. La unidad que se
repite es la **fronda**: una ramilla con agujas en espina de pescado.

1. **Aguja:** la de §3.1 (`LeafParams.needle`), sin cambios: ancho
   0,045, pliegue 0,9, curva 0,06.
2. **Fronda** (`buildFrond`, `ConiferGeometry.cs`), de largo 1. Es
   una placa maciza de borde aserrado, no un helecho (revisión del
   2026-12-17: la primera versión, con agujas finas y mucho aire, se leía
   como helecho).
   - **Tallo** a lo largo de +x que cae hacia la punta: `y = −caída·s²`
     (caída 0,22).
   - **Agujas cortas y densas en dos filas:** una a cada lado cada 0,009,
     a 43° hacia adelante, de largo
     `0,12·(0,55 + 0,45·sen(π·(0,15 + 0,85·s)))`. Se tocan; sus puntas
     son los dientes del borde.
   - **La «V»:** cada lado baja 0,45 rad.
   - **Ramillas en pares enfrentados:** 10 pares entre el 4 % y el 80 %
     del tallo, a ~52°, de largo `0,7·(1 − 0,7·s)`. Enfrentadas se tocan
     y la placa queda maciza; alternadas dejaban dedos con huecos.
     Juntas dan el triángulo ancho de la referencia.
   - **Capa de abajo:** bajo cada eje, una tira maciza (0,012 abajo,
     hasta el 80 % del alcance de las agujas, con la «V») de verde
     azulado muy oscuro (0,05/0,16/0,13). Tapa los huecos y es la cara
     oscura de abajo.
3. **Color y contraste:**
   - del verde base (0,2/0,46/0,32) al claro (0,6/0,86/0,36) hacia la
     punta de cada ramilla, con variación chica por semilla;
   - cada aguja, ×(0,55 + 0,6·(n·arriba·½ + ½)): la cara que mira
     arriba, clara; la de abajo, oscura.
4. **Foto de la etapa:** la fronda aislada de arriba y de 3/4, al lado
   de un recorte de la referencia. El dueño la aprueba antes de la etapa
   2 (atlas de frondas con SDF, como §3.5).
5. Costo: no va al juego en esta etapa (solo se rasteriza al atlas).

![](../art/vegetacion/pino_etapa1_fronda.png)

El tallo va oliva oscuro y de 0,004 (en la referencia no se ve). Una
fronda: ~25 000 triángulos; solo se rasteriza al atlas, nunca va así al
juego. El dueño la aprobó el 2026-12-17 («que lo arme completo»).

#### Etapa 2: atlas de frondas (`LeafAtlas.cs`)

Las frondas van en las 4 casillas libres del atlas del roble (12–15,
después de las matas y las hojas sueltas): una sola textura para los
dos árboles.

1. **Horneado:** cada casilla es una fronda vista de arriba, **plana**
   (caída 0 y sin «V»: las pone la tarjeta), con variación por casilla:
   9–11 pares de ramillas, agujas de 0,11–0,13, ramillas de 0,66–0,74.
2. **Sin costillas:** con la capa de abajo oscura, vista de arriba se
   asomaba entre ramillas y las marcaba como costillas. En el atlas esa
   capa es verde medio (0,2/0,44/0,28) y el relieve es suave:
   color × (0,82/0,9/1) × (0,66 + 0,26·Lambert). Algo más hondo y frío
   que la fronda suelta: en el árbol entero el lima lo volvía amarillo.
3. **Color de la referencia** (revisión del 2026-12-17: salía verde
   claro parejo). El tono se rehace en el horneado:
   - verde azulado hondo (0,14/0,34/0,26) × el relieve de las agujas
     (0,75–1,15);
   - menta (0,4/0,66/0,46) solo en el borde de afuera de la placa:
     `m = 0,7 · borde² · afuera`, con `borde = 1 − (SDF − 1)/18 px` y
     `afuera` de 0 a 1 entre x = 0,2 y 0,7. Un borde fino (9 px) se leía
     como un trazo de neón.
4. **Alfa:** el SDF del contorno entero (§3.5, 7 px adentro y 3 afuera):
   de canto la fronda se achica desde los dientes.
5. **Contorno** (`FrondFrame`), para que la tarjeta pinte poco hueco:
   - **LOD0:** cada mitad (z > 0 y z < 0) es el polígono de 4 rectas de
     apoyo de 0° (la punta) a 180° (la base), cerrado por el tallo. Son
     5 vértices y 6 triángulos por mitad. La primera versión tomaba en
     cada estación lo más ancho de sus vecinas: casi un rectángulo, con
     el 44 % de la tarjeta transparente.
   - **LOD1:** un hexágono que abraza la fronda entera (§3.9).

![](../art/vegetacion/pino_etapa2_atlas.png)

#### Etapa 3: el pino de pisos (`_pineFronds`, `PlantGenerator.cs`)

El esqueleto, el tronco y las medidas son los de siempre (§16.2 y §25 de
`scenery_v2.md`; la tala y la colisión no cambian). Cambian los pisos y
lo que cuelga de cada rama.

1. **Pisos:** ≤ 13 (antes 16), con 6 frondas cada uno; 4 en el 35 % de
   arriba. Pocas frondas anchas: placas que se enciman. Con 16 pisos y
   11 frondas se fundían en una masa.
2. **Tarjeta de fronda** (marca 0,842, `SurfaceMark.frondCard`). Es un
   plano fijo con atlas: va por el camino de la hoja suelta del shader,
   pero sin el fundido de cerca (≥ 0,84) y sin mirar a la cámara
   (< 0,845). No hizo falta tocar el shader.
   - **Forma:** largo 1,1 × la rama del esqueleto. Cae 0,75 × lo que caía
     la rama, en parábola. Ancho 0,85 × el de la fronda. La «V» baja
     0,35 rad por lado.
   - **Normal del plano** (la de la erosión): una por mitad.
   - **Luz:** normal = cono × 0,5 + plano × 0,3 + arriba × 0,2, como §25.
3. **Dos caras gemelas** (la GPU descarta la de atrás):
   - arriba, gris × (0,55 + 0,35·x) × tono (±8 % por fronda, más claro
     arriba en el árbol), × el atlas;
   - abajo, verde azulado oscuro (0,36/0,5/0,52) × (0,75 + 0,25·ao), con
     la normal hacia el suelo.
   - El impostor también descarta la cara que no mira a la vista.
4. **Punta:** 2 pisos chicos (4 frondas cada uno) y un pico de 2 frondas
   paradas y cruzadas, de 0,1 del alto, claras de los dos lados.
5. **LOD1:** las mismas frondas, pisos y punta que el LOD0: misma
   silueta y masa. Con la mitad de las frondas se veía ralo, con huecos
   y el tronco entre pisos (revisión del 2026-12-17). Cada fronda es el
   hexágono con las orillas caídas como la «V» (8 triángulos contra
   ~17). La luz del pliegue la imita la normal, inclinada 0,35 hacia su
   lado. Tope propio: 700 triángulos (§3 de `scenery_v2.md` pide 420 a
   los demás). El costo a 40 u se acepta mientras el impostor entre a
   80–92 u.
6. **Fundido de LOD:** el de siempre (`lod_band` 24–30 u desde el
   2026-12-16, §4).
7. **Costillas** (revisión del orquestador): con el atlas suave (etapa
   2) y los pisos encimados, de 3/4 ya no se marcan.
8. **Tala:** el piso más bajo cae con la copa (`tree_cut_test`: sin hoja
   en el tocón).

**Costo contra el pino viejo** (variante 0, semilla 1; fragmentos de
hoja medidos con el render aislado):

| | Viejo | Nuevo |
|---|---|---|
| Triángulos LOD0 | 2 581 | 1 328 (0,51×) |
| Triángulos LOD1 | 312 | 656 (tope 700) |
| Fragmentos a 6–20 u (LOD0) | 1 | 1,11× |
| Fragmentos a 34 u (fundido) | 1 | 1,33× |
| Fragmentos a 40 u (LOD1) | 1 | 1,82× |

El LOD1 viejo era barato porque era otro árbol: faldas peladas con un
fantasma en el cambio. El nuevo se ve como el LOD0.

![](../art/vegetacion/pino_etapa3_pino.png)
![](../art/vegetacion/pino_etapa3_costo.png)

**Revisión de la tanda del 2026-12-16** (pedido del dueño: en 4K no
puede salir a 30 FPS; el pino en el juego se veía con una línea oscura
de tronco hasta arriba, un palito en la punta, techo oscuro por abajo y
corteza gris azulada como piedra):

1. **Tronco que se afina:** `r = max(R·(1 − y/0,95H)^1,1; rama mínima)`
   en vez de Leonardo (que lo dejaba grueso hasta arriba).
2. **Sin palito:** la corteza termina a 0,8 del alto (`pineStemShare`,
   lo mismo que la tala llama fuste), dentro de los pisos de arriba.
3. **Corteza castaña** (0,4/0,26/0,16, rojo/verde ≈ 1,54) con ±15 % de
   tono por tramo (antes ±7 %): vetas como el roble.
4. **Cara de abajo que deja pasar luz:** (0,44/0,58/0,52) y su normal
   `−plano·0,6 + arriba·0,1` (antes `−plano·0,7 − arriba·0,3`, que la
   apagaba del todo).
5. **5 frondas por piso** abajo (antes 6; 4 arriba igual).
6. **LOD1 ajustado:** el contorno de dos mitades del LOD0 (el hexágono
   dejaba 44 % vacío y se pintaba igual), una fronda de cada dos por
   piso, ×1,47 de ancha y ×1,05 de larga. Tope 760 triángulos.

| | 617e7cf | Revisión |
|---|---|---|
| Triángulos LOD0 / LOD1 | 1 328 / 656 | 1 184 / 736 |
| Fragmentos a 6–20 u, contra el viejo | 1,11× | 0,95× |
| Fragmentos a 40 u | 1,82× | 1,81× |
| Fragmentos a 60–80 u | 2,06× | 1,81× |

Los pinos inclinados de la tanda no son del esqueleto (≤ 3°): lo mide
la foto en el juego.


### 3.14 Arbusto de rosetas — etapa 1 Borrador (2026-12-16)

Referencia: `referencia_arbusto_rosetas.png` (una bola de rosetas lima,
más oscuras y verde azuladas abajo). Mismo camino que el roble: atlas
de matas (§3.9) y matas que miran a la cámara (§3.10), instanciado y
con LOD desde el principio.

1. **Roseta del atlas** (`buildClumpAtlas(LeafKind.pointed, rosettes:
   true)`): cada casilla de mata es una roseta de §3.2 (verticilos de
   7–9, 6–7 y 4–5 hojas, girados por el ángulo áureo) vista desde
   arriba. Las hojas son las `pointed` con ancho ×1,45 y `b` ×0,75:
   con las finas, en el juego se leía un cactus. El tinte va de
   (0,3/0,58/0,3) a lima pálido (0,86/0,97/0,44) según lo parada que
   esté la hoja (`0,1 + 0,25·azar + 0,9·eje.y`). Luz y oclusión como el
   atlas del roble.
   El lima lo pone el atlas, no el vértice: el shader eleva el atlas al
   cuadrado (sRGB → lineal) y deja el rojo casi en cero, así que
   multiplicar el vértice no lo aclara (probado en el juego con 3× de
   rojo: sin cambio visible).
2. **Arbusto** (`BushGeometry.cs`, `buildRosetteBush`): cúpula de
   centro 0,46·H y radios (0,5; 0,48; 0,5)·H. Las matas-roseta miran a
   la cámara (§3.10, `rosetteClumpAtlas`) y van en espiral de
   Fibonacci a 0,82–0,90 del radio:
   - LOD0: 56 chicas de ancho 0,34·H, sin las de abajo (y < −0,3);
   - LOD1: 18 de 0,58·H, 14 % más claras, sin las de y < −0,12 (la base
     se lee redonda, sin punta).
   - Las de abajo, hasta 30 % más chicas.
   Debajo hay un núcleo verde medio (0,16/0,36/0,17; octaedro de 8
   triángulos) que tapa el hueco del medio. Uno casi negro asomaba entre
   las rosetas y oscurecía todo el arbusto en el juego.
   Color del vértice: `bajo (0,3/0,52/0,36) → alto (1,25/1,2/0,95)` por
   `0,85·suave(altura) + 0,25·sol − 0,08`, con oclusión 0,6 → 1 hacia
   arriba: la base, verde hondo; las puntas, lima pálido.
   Triángulos: 432 / 128 (topes 480 / 160). Visto de frente es redondo,
   ancho/alto 1,0–1,45 (`bush_geometry_test`).
3. **En el juego** (`PlantKind.roundBush` → `_rosetteBush` en
   `PlantGenerator.cs`): capa propia `rosettes` en `scenery_renderer`
   con dos niveles. Su material lleva el atlas de rosetas en la ranura
   `clump_atlas`. Banda de LOD `bushLodStart/End` = 12–16 u
   (`SceneryPlacement.cs`). Las demás matas siguen en la capa de un
   solo nivel. No da sombra, igual que las matas de antes.
   **En pausa** (2026-12-16): `rosetteBushInGame = false` mientras el
   dueño compara con el look de Wind Waker (§3.15). Apagado, la mata
   redonda es la de antes y la capa `rosettes` queda vacía.
4. **Presupuesto** (regla del 2026-12-16): todo el bosque con arbustos,
   flores y pasto ≤ main + 1,5 ms de GPU a ×1 en la toma del bosque; los
   árboles ya usan ~1,1. Medido en la toma del bosque (Media, ×1, tres
   tandas, con 34 rosetas): main 4,32 ms, el arbusto viejo 6,02 y el de
   rosetas 5,82. Con 56 rosetas (dos tandas): 5,83 contra 5,85 del
   viejo. Cuesta lo mismo que el viejo, dentro del ruido (±0,2).

![](../art/vegetacion/arbusto_etapa1_roseta.png)
![](../art/vegetacion/arbusto_etapa2.png)
![](../art/vegetacion/arbusto_etapa3_juego.png)
### 3.15 Estilo Wind Waker HD — Borrador (2026-12-16)

Pedido del dueño: «Wind Waker HD tal cual» (menos el agua). Se busca
vegetación de pocos cientos de triángulos, sin hojas sueltas, con el
detalle en la silueta y en un corte de luz duro. Código: `ww_flora.dart`.

**Decisión del dueño (2026-12-16):** pinos estilo Wind Waker y el roble
actual simplificado hacia ese lenguaje. Quedaron afuera el roble y el
arbusto WW del prototipo y el interruptor `ALAS_ESTILO_WW` (siguen en
la historia, c0a971c).

- **Cuchillas** (`wwBladeSdf`, `paintWwBlades`; SDF analítico, sin
  pintar). Cada cuchilla tiene:
  - un nervio curvo (`bend·t²` a un costado);
  - un ancho que sube rápido desde la raíz (40 % → 100 % en el primer
    22 %) y baja a la punta (`(1−t)^0,85`).
  Tres tonos de corte duro: claro (0,62/0,8/0,34) del lado del nervio
  que mira al sol, medio (0,33/0,56/0,26) del otro lado, y una sombra fría
  (0,11/0,25/0,28) que cada cuchilla tira, corrida, sobre las de atrás.
  El alfa es el SDF (0,5 en el borde), como §3.9.
- **Frondas del atlas** (`bakeWwFrondTile`, en las casillas de fronda
  12–15 del atlas del roble, en lugar de las de §3.11). Cada fronda tiene
  dos capas de pares de cuchillas, todas barridas hacia la punta:
  - abajo, 8 pares a 38° → 25°;
  - encima, 6 pares a 20° → 13°, curvadas hacia el tallo;
  - una cuchilla en la punta.
  Nada sale para atrás ni de costado. El contorno de 8 lados recorta la
  tarjeta.
- **Pino del juego** (`buildWwPine`, desde `PlantKind.pine`):
  - 7 pisos entre 0,4 y 0,9·H, de 8 → 5 frondas repartidas parejo (±3°
    de azar), de ancho 1,25 × su largo; el LOD1 lleva la mitad, más
    anchas. Medido offline (fragmentos de hoja que rasteriza un pino, 10
    vistas): la primera versión (8 pisos de 9 → 6 frondas de 1,4)
    pintaba 3× los del pino de §3.11. Con 7 → 4 de 1,1 bajaba 46 %, pero
    se veía ralo y desgreñado; este punto medio baja 29 % y se lee lleno;
  - cada fronda es un abanico desde el tallo sobre su contorno (no un
    cuadrado), en carpa (los costados 18 % del ancho más abajo), y cae
    hacia afuera y abajo; la caída crece hacia arriba (×1 → ×1,9: cono
    empinado, sin frondas horizontales a la altura de la cámara);
  - color de vértice: frío junto al tronco y claro en la punta, así cada
    piso se lee aparte; la cara de abajo, fría y oscura;
  - punta: 4 frondas cortas muy caídas (un cono cerrado, sin puntas
    paradas);
  - tronco y raíces: los del pino de §3.11 (`_Grower(trunkOnly)`,
    castaño y afinado), así la tala sigue igual;
  - triángulos: 944 / 512 con el tronco (antes 1152 / 624). Tope del
    test: 1200.
- **Luz** (`scenery.gdshader`):
  - las frondas (marca 0,842, `g_frond`) van siempre en tres bandas de
    corte duro (borde de 0,03) en lugar del degradé de las hojas de
    plano; su sombra va 60 % hacia el tinte frío del cel;
  - `toon_bands` lo extiende a todas las hojas de plano (encendido: el
    roble simplificado).
- **Corteza** (raíz del tronco gris): el tronco vive a la sombra de su
  copa, y el paso final del cel teñía toda la sombra de `cel_shadow`
  (azul frío): castaño × azul = gris. Ahora la corteza (`g_bark`) lleva
  un cuarto de ese tinte, igual que la piedra lleva la mitad.

![](../art/vegetacion/ww_pino_juego.png)

Medido en el juego (Media, toma del bosque, ×1, dos tandas): el pino WW
6,49 ms contra 6,57 del pino de §3.11. Cuesta lo mismo. Las tandas
salieron con ruido (main 5,87, cuando suele dar 4,3–4,7); vale la
comparación entre los dos, no el número suelto.

- **Roble simplificado** (`_cardOak`): la misma estructura y forma que
  §3.10–3.13, con 90 hojas sueltas (antes 400), tope de 44 matas en el
  LOD0 (antes 70) y matas de 1,35 (antes 1,0). Lleva las bandas toon
  (`toon_bands` = 1). LOD0 2375 triángulos (antes 5300); LOD1 igual.
  Medido (Media, ×1, dos tandas): 6,18 ms contra 6,52 del roble anterior
  (main 4,89 en la misma tanda).

![](../art/vegetacion/ww_roble_simple.png)

- **Mata redonda en el lenguaje del roble** (`_rosetteBush(oakStyle:
  true)`, la forma de §3.14): una cúpula como la de WW, 1,35× la mata de
  la ficha, con el núcleo oscuro y 34 matas del atlas del roble (12 en el
  LOD1) que miran a la cámara, de 0,42·H. Más y más chicas que en la
  primera prueba (22 de 0,52·H): el borde se lee redondo, no pinchudo.
  Colores del roble más claros, con lima al sol arriba: en el juego la
  primera salió casi negra. 264 triángulos (antes ~80 rosetas de
  hojitas en domos). Va en la capa de las matas, con las bandas toon.
  **Fuera del juego (2026-12-17, `wwDomeBush = false`).** El dueño ve la
  cúpula de otro estilo que el pino WW y prefiere la mata de antes. La
  mata redonda y la de bayas vuelven a la de `_Grower`, con sus bayas.
  La cúpula queda en el código por si se lleva al lenguaje del pino.
  Sus tests se saltan mientras esté apagada.

  **Asentada (2026-12-17):** flotaba con un hueco oscuro debajo. El
  núcleo terminaba a 0,15·H y las matas, a −0,3 de la cúpula. Ahora el
  núcleo tiene el centro a 0,22·H (punta a ~0,01·H), las matas bajan
  hasta −0,7 (LOD1, −0,55) y el reparto la hunde 0,17·H más lo que baja
  el suelo en su huella (scenery_v2.md §2). Son 36 matas y 11 en el
  LOD1, para quedar en el presupuesto de triángulos: 296 y 96.
  La mata de bayas es la misma cúpula, con su fruta encima
  (`buildDomeBerries`): 6–8 racimos de 3 bayas chicas (0,022·H) rojas o
  moradas, asomadas a 0,97 del radio en la mitad de arriba y los
  costados. Cada baya, oscura con la punta de arriba clara; 144–192
  triángulos en la capa de la fruta.

  ![](../art/vegetacion/ww_bayas_cupula.png)
- **Tala entre anillos** (`TreeCutter.trunkAt`, `recursos.md` §5.11): el
  tronco del pino tiene anillos cada 0,5 u (0,65 a escala 1,3) y la
  banda de búsqueda es ±1,2·r; un corte entre dos anillos no encontraba
  el fuste. Ahora, si hay menos de 3 vértices en la banda, usa los bordes
  de la corteza que cruzan la altura del corte.

![](../art/vegetacion/ww_pino_liviano_mata.png)

Medido con el pino del punto medio y la cúpula (Media, ×1, 5 corridas
del nuevo intercaladas con 3 de main): 5,90 ms contra 5,91 de main.
Antes, con el pino ralo: 6,53 contra 6,07 de main y 6,68 de la rama
antes del estilo WW. Hubo mucho ruido (main da 5,0–6,6 entre corridas,
cuando suele dar 4,3–4,7): vale el orden, no el número suelto. Las
5 corridas terminaron solas (176–220 s): el cierre a los 55 s de la
tanda anterior no se repitió, y no dejó ni evento de Windows ni volcado.

Historia del prototipo (etapas y primera medición):

![](../art/vegetacion/ww_etapa1_cuchillas.png)
![](../art/vegetacion/ww_etapa2_pino.png)
![](../art/vegetacion/ww_etapa3_roble_arbusto.png)
![](../art/vegetacion/ww_etapa5_juego.png)

**En el juego** (2026-12-16, Media, toma del bosque, ×1): main 4,77 ms,
el actual 6,03 y WW 6,42. La segunda tanda salió con ruido (main 6,92)
y no cuenta. WW tiene menos triángulos pero cuesta ~0,4 ms más que el
actual: el gasto está en el relleno (tarjetas grandes con alfa
superpuestas), no en la geometría. Si el dueño elige WW, lo siguiente es:
- recortar las tarjetas al contorno de las cuchillas;
- menos capas por fronda;
- impostor y LOD1 más tempranos.
Pendiente: los troncos salen grises oscuros (el `Bark()` del shader
apaga el castaño).

**Roble WW — prototipo (2026-12-17, `wwOakInGame = false`).** El dueño
deja el pino WW como está y pide el roble en su lenguaje.

La primera versión ponía frondas del pino, colgando, en cada masa: se
leía como palmera o sauce. El orquestador la rechazó. El roble de WW es
una copa ancha y **redonda** de 3–5 nubes gordas, apretadas, con el
borde en dientes y la panza oscura y fresca.

Segunda versión (`buildWwOakDomes`, `ww_flora.dart`):
- **Lóbulos:** las 7 masas del esqueleto se juntan en 4 (`mergeMasses`)
  y se agrandan 1,3: se pisan y no queda cielo en el medio.
- **Núcleo:** cada lóbulo tiene uno, que es la masa de hojas: un
  icosaedro partido una vez y llevado a la esfera (80 triángulos), de
  0,85·R, con la panza achatada. Las 3 bandas toon duras del pino, por
  cara y sin degradé de color: lima arriba, verde al medio, panza fría
  casi azul. Normal suave por vértice: se ve redonda, sin facetas.
- **Tejas:** 66 frondas cortas de cuchillas por lóbulo, de una sola cara
  (el revés da al núcleo y no se ve: cuestan la mitad). Van en puntos de
  Fibonacci de la cúpula, sin la panza; nacen a 0,88·R, casi echadas
  (~7° hacia afuera) y apuntan hacia abajo. La masa se lee como hojas, el
  borde sale en dientes y la esfera asoma solo en la panza.
- **Madera:** la del roble de planos, menos lo que queda entero dentro
  de las cúpulas. Se ve el tronco y alguna rama que asoma.
- **LOD1:** las mismas cúpulas, con 13 tejas más grandes. Nunca frondas
  sueltas.

La segunda versión tenía 30 tejas de dos caras levantadas 25° y el
núcleo en degradé. El orquestador la vio como «pelotas de goma con
calcomanías».

Costo medido en el render aparte (mismo encuadre):

| | Pino WW | Roble actual | Roble WW en cúpulas |
|---|---|---|---|
| Triángulos LOD0 | 944 | 2357 | 2616 (≤ 3000) |
| Triángulos LOD1 | 512 | 399 | 762 |
| Fragmentos de hoja LOD0 | 102k–144k | 100k | 64k–70k |
| Fragmentos de hoja LOD1 | 79k | 88k | 33k |

![](../art/vegetacion/ww_roble_prototipo.png)

**Cancelado (2026-12-17).** El dueño vio las dos versiones del roble WW
(frondas y cúpulas): «son peores que los que teníamos». Queda el roble de
planos del juego tal cual; `wwOakInGame` queda en false y no se trabaja
más en el roble WW.

**Pino WW contra el pino de frondas de antes (2026-12-17).** El dueño
pidió comparar con el pino de antes.
- **Interruptor:** `ALAS_PINO_WW=1` pone el pino WW; sin la variable va
  el de frondas §3.11 (6068132), con su malla y sus frondas de agujas en
  el atlas. El shader es el mismo para los dos (bandas toon del roble).
- **Medición:** toma `--medir --toma-bosque`, calidad Media, RTX 5070, 3
  corridas alternadas de cada uno en la misma tanda:

  | | WW | antes |
  |---|---|---|
  | GPU media (8 escenarios) | 6,90 / 6,56 / 6,64 ms | 6,55 / 6,86 / 6,82 ms |
  | Cuadro p95 | 19,8* / 17,7 / 17,7 ms | 17,7 / 17,7 / 17,7 ms |
  | Build p95 | 19,2* / 15,8 / 15,7 ms | 15,8 / 16,0 / 15,6 ms |

  \* la primera corrida, en frío. Es un empate dentro del ruido (6,70
  contra 6,74 ms de media). Triángulos: WW 928/512, el de antes 1200/736.
- **Elegido (2026-12-17):** el dueño eligió el pino de frondas §3.11,
  «más oscuro y más de pino real», como pino del juego. El WW queda
  apagado tras `ALAS_PINO_WW=1`, como el roble WW.
- `TreeCutter.trunkAt` ya no cuenta la corteza de las ramitas sueltas:
  la ramita baja del pino torcido corría el centro del fuste en la malla
  entera, y la franja de la tala no la lleva.

**Gorro de musgo y pasto WW (2026-12-17).**
- **Musgo (prendido):** las piedras llevan su alto en la w del color del
  musgo (negativo). Con él, `scenery.gdshader` pinta un gorro que cubre la
  coronilla y baja por los lados, por la altura sobre la base (65 %) y la
  normal redonda (35 %), no por cara: por cara salía un polígono suelto.
  - La orilla es ondulada y neta, con un labio oscuro debajo (la sombra
    del musgo) y el centro más claro.
  - Las piedras rotas (sin alto) siguen con el musgo por cara.
- **Pasto WW (apagado, `ALAS_PASTO_WW=1`):** briznas en abanico, más
  cortas (0,8) y anchas (2,4), punta lima y base verde honda.
  - Flores: la malla trae el doble (`grassFlowerShare` 0,1). El pasto de
    siempre usa la mitad; el WW las muestra todas, en manchones donde la
    mata es tupida.
  - **Elegido (2026-12-17):** el dueño se queda con el pasto actual. El
    WW sigue apagado tras la variable.

### 3.16 Copas facetadas, sin dibujos — Aprobado (2026-12-18), en el juego (2026-12-23)

El dueño, sobre los árboles de hoja ancha (roble, abedul, tallForest,
sauce): formas simples y facetadas, sin texturas dibujadas ni tarjetas
con recorte alfa; muchas piezas, cada una con su vaivén; que se lea
siempre como árbol y nunca como una bola verde. Los arbustos actuales
quedan como están y son la referencia de la familia (luz que envuelve,
facetas a la vista). El pino pasa después al mismo lenguaje, con la
silueta, la densidad y el color oscuro del pino de frondas (§3.11).

**Orden:** roble etapa 1 → pino etapa 1, cada uno con foto, antes del
abedul, el tallForest y el sauce.

**Etapa 1 del roble (`buildFacetTree`, `TreeGeometry.cs`; todavía
fuera del juego):**

- **Madera:** la del roble de planos, con el mismo esqueleto
  (`oakCards`). La tala corta el mismo tronco. Cada rama madre se dibuja
  hasta entrar en su masa, también en el LOD1.
- **Copa:** en cada masa de `crownMasses` (5–8) va un racimo de
  **piezas facetadas**: icosaedros de 20 caras, aplanados (×0,72 en
  alto), abollados (radio ×0,86–1,14 por vértice) y girados.
  - 9 piezas por masa sobre su mitad de afuera, a 0,5–0,62 del radio,
    de radio 0,4–0,6 del de la masa.
  - Una pieza oscura adentro (alma) tapa el cielo por los huecos.
  - Entre masa y masa quedan huecos: se ven el tronco y las ramas.
- **Luz:** la normal de cada cara se mezcla con la de su masa y la de
  la copa (0,4 / 0,4 / 0,2). Las facetas se ven y la luz envuelve, como
  en la mata.
- **Color:** liso por pieza, de `dark` a `light` según la altura y
  cuánto da afuera. Es más oscuro abajo de la pieza y hacia adentro de
  la masa.
- **Marca de hojas, uv en el centro:** el shader no recorta nada y la
  mece como hojas. El vaivén propio de cada pieza queda para la etapa 2.
- **LOD1:** una pieza grande por masa, más la madera de lejos.

**Costo de la etapa 1, contra el roble de planos (semillas 1 y 3):**

| | Roble de planos | Facetado e1 |
|---|---|---|
| LOD0, triángulos | 2236–2357 | 1416–1674 |
| LOD0, memoria | 102–107 KB | 192–224 KB |
| LOD1, triángulos | 399 | 252–317 |
| LOD1, memoria | 18 KB | 24–28 KB |
| Fragmentos a 12 u (render offline) | 100–117 k | 113–172 k |
| Fragmentos a 45 u (render offline) | 5,0–7,7 k | 2,8–4,3 k |

- Cada cara lleva sus 3 vértices (normal propia), y por eso la memoria
  sube. La etapa 2 la baja compartiendo vértices por pieza.
- Sin recorte alfa, cada fragmento es más barato (no hay `discard` ni
  lectura del atlas). Aun así las piezas se tapan entre sí de cerca.
- Los ms en el juego se miden cuando la pantalla esté libre.

**Etapa 1 aprobada (2026-12-18).** El dueño: «me gusta, solo que haya
un poco más de huecos entre hojas».

**Etapa 2 del roble:**

- **Huecos dentro de cada masa:** 12 piezas más chicas (0,27–0,41 del
  radio de la masa), más afuera (0,62–0,78) y sin alma oscura. Entre
  pieza y pieza se ve cielo y rama.
- **Color:** de `dark` (0,09; 0,27; 0,08) a `light` (0,46; 0,78; 0,22)
  y más claro que la etapa 1.
  - Tinte propio por pieza, hacia el amarillo o hacia el azul: la
    variación de verdes del roble de planos.
  - La sombra abajo y adentro, suave (×0,86 y ×0,85 como mucho), sin
    manchas negras.
- **Marca nueva `SurfaceMark.facetLeaves` (0,92):** hoja sin recorte
  ni atlas (`LeafKeeps` no la toca).
  - Vértices compartidos por pieza (12 en vez de 60).
  - La faceta la pone el shader: la normal de la hoja es mitad la del
    vértice (pieza, masa y copa: 0,35 / 0,45 / 0,2) y mitad la de la
    cara.
- **Vaivén por pieza (shader, marca 0,92):**
  - cada pieza se mece entera, sin deformarse ni abrir grietas;
  - su fase va en uv.x y su peso en uv.y (más las de afuera y arriba);
  - la amplitud es 0,07 × escala × peso × vaivén de la planta, con el
    mismo viento y ráfaga que las hojas;
  - dos frecuencias fijas (1,7 y 2,9 rad/s).
- **LOD1:** las mismas piezas, en el mismo lugar.
  - Queda la mitad más grande de las piezas, cada una como antiprisma
    triangular (8 caras, tapas planas, contorno de hexágono, ×1,18).
  - El octaedro de punta se leía como rombos.
  - No hay bolas gruesas: el salto desde el LOD0 es suave.

**Costo de la etapa 2 (semillas 1 y 3):**

| | Roble de planos | Facetado e2 |
|---|---|---|
| LOD0, triángulos | 2236–2357 | 1656–1954 |
| LOD0, memoria | 102–107 KB | 66–78 KB |
| LOD1, triángulos | 399 | 420–513 |
| LOD1, memoria | 18 KB | 19–23 KB |
| Fragmentos a 12 u (render offline) | 100–117 k | 60–98 k |
| Fragmentos a 45 u (render offline) | 5,0–7,7 k | 3,1–5,2 k |

Test: `FacetTreeTest.cs` (marca, uv del vaivén, vértices
compartidos, más barato que el de planos, el mismo tocón).

**Pino facetado, etapa 1 — Borrador (`buildFacetPine`,
`PlantGenerator.cs`; todavía fuera del juego):**

- **Lo mismo que el pino de frondas (§3.11):** el tronco, los pisos y
  las ramas de cada piso (`_pineSkeleton`), y la misma caída de cada
  fronda (parábola, ×0,75 de la rama). La silueta, la densidad y los
  pisos encimados no cambian, y la tala corta el mismo fuste.
- **Cada fronda, 2 placas facetadas:** bipirámides hexagonales (12
  caras) estiradas a lo largo de la rama, anchas y finas: una hoja con
  nervio.
  - Van a 0,34 y 0,74 del largo, con medio largo de 0,36 y 0,3.
  - La de adentro es más ancha (0,4 × ancho) que la de la punta (0,3).
  - El grosor es 0,07 del largo.
- **La punta:** los dos pisos chicos de §3.11 y un pico parado.
- **Color:** verde hondo, de (0,04; 0,13; 0,07) a (0,17; 0,4; 0,16), más
  claro hacia arriba.
  - Tinte propio por placa.
  - La cara de abajo, ×0,72.
  - La luz es la del cono (afuera y arriba) al 60 %.
  - En el juego la fronda de §3.11 eleva el atlas al cuadrado y se ve
    oscura. En la foto offline sale lima porque el render no lo hace.
- **Vaivén y marca:** los del roble (marca 0,92); el peso sube con la
  altura.
- **LOD1:** una placa ancha por fronda (antiprisma), una fronda de cada
  dos por piso más grande, como el LOD1 de frondas.

**Costo del pino facetado (semillas 1/v0 y 3/v1):**

| | Pino de frondas | Facetado e1 |
|---|---|---|
| LOD0, triángulos | 1176–1216 | 1684–1724 |
| LOD0, memoria | 145–148 KB | 74–76 KB |
| LOD1, triángulos | 720–736 | 344–360 |
| LOD1, memoria | 89–90 KB | 17–18 KB |
| Fragmentos a 12 u (render offline) | 29–36 k | 14–17 k |
| Fragmentos a 45 u (render offline) | 2,2–2,3 k | 0,9–1,0 k |

**Abedul, tallForest y sauce, etapa 1 — Borrador (`buildFacetPlant`,
`PlantGenerator.cs`; todavía fuera del juego):**

- **Lo mismo que el árbol de tarjetas:** el esqueleto, las ramas y las
  masas de siempre (`_masses`, `_curtains`). La silueta y la tala no
  cambian.
- **Masas:** cada una es un racimo de icosaedros (0,36 del radio
  medio de la masa, ×0,75 en alto) sobre su mitad de afuera, como el
  roble e2. No hay núcleo: entre pieza y pieza se ve cielo y rama.
  - **Abedul:** 7 piezas de 0,33, alto y ralo, con el tronco blanco
    de siempre.
  - **tallForest:** 8 piezas.
  - **Sauce:** 5 piezas (copa baja; lo que se lee son las cortinas).
  - Las matas sueltas del borde llevan 3 piezas.
- **Sauce colgante:**
  - Cada cortina es una fila de 5 husos (bipirámides paradas de 12
    caras) que se angostan al caer.
  - Además, del borde de la copa cuelgan hebras de 3 husos (la mitad
    de las piezas de abajo de cada masa), así cae por todos lados y no
    solo donde hay cortina.
- **Color:** los verdes de la especie, más claros (de dark + 0,3 ×
  (light − dark) a light × 1,3), con tinte propio por pieza.
- **LOD1:**
  - de las masas, la mitad más grande de las piezas (el 80 % en el
    abedul, que de lejos quedaba pelado), como antiprismas;
  - cada cortina o hebra, un solo huso largo (×2,6), bajado para que
    cuelgue de la copa. El antiprisma estirado se leía como caja.

**Costo (semillas 1/v0 y 3/v1):**

| | Tarjetas LOD0 | Facetado LOD0 | Tarjetas LOD1 | Facetado LOD1 |
|---|---|---|---|---|
| Abedul, triángulos | 1576–1792 | 1372–1600 | 292 | 400–416 |
| Abedul, memoria | 73–87 KB | 61–76 KB | 14 KB | 20–21 KB |
| tallForest, triángulos | 2216–2320 | 2268–2372 | 372 | 544 |
| tallForest, memoria | 98–104 KB | 97–103 KB | 18 KB | 27 KB |
| Sauce, triángulos | 2208–2560 | 2740–3040 | 384–424 | 656–660 |
| Sauce, memoria | 98–117 KB | 121–137 KB | 19–20 KB | 30–31 KB |

Fragmentos (render offline, de tarjetas a facetado):

- a 12 u: abedul 25–29 k → 4–5 k, tallForest 89–117 k → 30–40 k,
  sauce 127–164 k → 64–81 k;
- a 45 u: abedul 1,8–2,1 k → 0,3–0,4 k, tallForest 5,5–9,3 k →
  2,1–2,6 k, sauce 5,5–8,7 k → 4,0–5,1 k.

El LOD1 facetado tiene más triángulos que el de tarjetas, pero dibuja
menos píxeles y sin recorte. Es el próximo punto a recortar si los ms
en el juego lo piden.

**Aprobadas las cinco especies (2026-12-18), con dos ajustes del
dueño (etapa 2):**

- **Abedul:** «algunas semillas quedan demasiado peladas».
  - Ahora 9 piezas por masa (antes 7) y 4 en las matas sueltas.
  - Sigue alto y ralo, con el tronco blanco.
  - De lejos queda el 65 % de las piezas.
- **Sauce:** «las hebras parecen rombos ensartados». Cortinas y hebras
  son ahora **tiras facetadas continuas**, sin cintura.
  - Cada tira es un tubo chato (0,55 de fondo) de 4 lados y 4 tramos,
    que cae con algo de panza hacia afuera y se angosta hasta la punta.
  - Cada cortina, dos tiras lado a lado.
  - Del borde de la copa cuelga una tira desde el 60 % de las piezas
    de abajo de cada masa: cae por todo el borde.
  - El peso del vaivén crece hacia abajo (0,25 → 1, en uv.y por
    vértice). La tira se dobla como cortina en vez de moverse entera.
  - LOD1: una tira de cada dos, de 3 lados y 2 tramos, ×1,5 de ancho.

| Etapa 2 (semillas 1/v0 y 3/v1) | Tarjetas | Facetado e2 |
|---|---|---|
| Abedul LOD0 | 1576–1792 tri, 73–87 KB | 1672–1880 tri, 73–87 KB |
| Abedul LOD1 | 292 tri | 416–432 tri |
| Sauce LOD0 | 2208–2560 tri, 98–117 KB | 2854–3258 tri, 120–141 KB |
| Sauce LOD1 | 384–424 tri | 619–648 tri |
| Sauce, fragmentos a 12 u / 45 u | 127–164 k / 5,5–8,7 k | 68–79 k / 3,5–4,4 k |

**En el juego (2026-12-23).** El dueño, con la foto del roble de
tarjetas junto al abedul de bolas: «¿no íbamos a unificar el estilo?».
- **`buildPlant`:** el roble es `_facetOak`, que llama a `buildFacetTree`
  con la semilla del roble de planos (`_oakSeed`). Así el esqueleto, la
  madera, el tronco que corta la tala y `measurePlant` no cambian. El
  pino, el abedul, el tallForest y el sauce (`facetKinds`) son
  `buildFacetPlant`.
- **Lo demás sale de la misma variante:**
  - LOD0 y LOD1 de la escenografía y el fundido entre los dos;
  - el impostor: la huella de la caché cambia sola con la malla. El
    horneado toma la marca 0,92 como hoja: no se recorta, y lleva la
    normal de la copa;
  - plantados y arbolitos (`PlantedTreesView`, la misma malla);
  - la tala: muesca, caída, partir, tocón y botín sobre la malla
    facetada (`tree_cut_test`, `tree_cut_view_test`,
    `chop_every_species_test`);
  - choque y reparto: medidas de la especie, sin cambios;
  - sombra: la misma malla, sin recorte.
- **Quitado (sin uso):** el roble de planos en el juego (`_cardOak`),
  el pino y el roble WW (`_wwPine`, `_wwOak`, `wwOakVariant`,
  `ww_flora.dart` entero, con sus frondas de cuchillas), el interruptor
  `ALAS_PINO_WW` y las constantes del roble simplificado.
- **Queda, aunque los árboles ya no lo usan** (lo usan tests o puede
  servir a las matas; se decide aparte):
  - `buildCardTree`, que tiene sus tests en `tree_geometry_test`;
  - el atlas de matas con sus frondas (`oakClumpAtlas`,
    `_bakeFrondTile`). Lo cargan el renderer y el horneado;
  - el camino de tarjetas de `_Grower` para pino, abedul, tallForest y
    sauce (`_pineFronds` y las masas de tarjetas), detrás de
    `facets: false`.
- **Normal de la placa (arreglo en el juego, 2026-12-23):** la cara se
  orienta del lado de la normal de la copa antes de mezclarlas. Mirando
  la copa desde abajo, la cara volteada hacia la cámara y la normal de
  la copa se anulaban: `normalize(0)` daba NaN y las placas salían
  negras con puntos verdes (31 000 píxeles negros en la toma de bosque;
  0 con el arreglo).
- **Fotos:** `--foto-pareja <carpeta>` busca un roble y un abedul juntos
  en la pradera y los saca de día y de noche. `--foto-bosque --roble
  --especie birch` hace la secuencia de distancias sobre otra especie.
- **Presupuesto en los tests:** LOD0 ≤ 3 300 triángulos (el sauce es el
  que más lleva). LOD1 ≤ 700, y el pino ≤ 400.
- **Falta:** el build, los ms antes y después en el mismo punto de
  bosque (`--medir --toma-bosque`) y las fotos lado a lado (cerca, media
  distancia, lejos, de noche, y la tala de las cinco).

**Color del pino (2026-12-24).** Al sol del juego las placas salían más claras
que en el render aislado con el que se aprobó el pino oscuro. El color base baja
a cerca de la mitad: oscuro (0,028, 0,09, 0,05), claro (0,085, 0,215, 0,095).

### 3.17 El sol a través de las copas — Implementado (2026-12-26, aprobado por el dueño)

Es la etapa 1 de `bajo_el_arbol.md`. La placa facetada (marca 0,92) era
opaca: mirada desde abajo solo mostraba su lado en sombra.

- **Cuándo se enciende:** la cara que se ve le da la espalda al sol. Se usa
  la normal de la faceta, no la de la copa.
- **Cuánto:** más si se mira hacia el sol (`LcThrough`, la misma cuenta del
  pasto) y más en las piezas de afuera y arriba (el peso del vaivén,
  uv.y). Las de adentro quedan oscuras delante de las encendidas.
- **Color:** el de la pieza por la luz lima (`LcLime`).
- **Sombra:** la placa se da sombra a sí misma, así que su sombra quita
  como mucho el 40 %. La nube y el titán la apagan entera.
- **Interruptor:** `leaf_glow`, encendido (1). `--sin-sol-hojas` lo apaga.
- **Foto:** `--foto-copa <carpeta>`, cada vista sin y con.
- **De lejos:** `impostor.gdshader` hace la misma cuenta, solo en las copas
  facetadas. Su imagen guarda la normal de la copa y no la de cada placa,
  así que lleva un peso fijo (`kThrough` 0,6). Medido a contraluz en las
  hojas en sombra del mismo árbol: el verde sube ×1,30 tanto en plena
  mezcla como ya casi solo con la imagen.
- **Costo:** sin diferencia medible. Con la copa llenando la pantalla
  (1264×681, RTX 5070), prendida y apagada 7 veces cada una: 1,31 ± 0,17 ms
  de GPU con la luz y 1,34 ± 0,20 sin ella (uso × reloj, llevado a
  2500 MHz). Sin dibujos nuevos. No se midió en una GTX 1060.

### 3.18 Hojas de cerca — En el juego (2026-12-30, pedido del dueño)

El dueño: los árboles estaban «muy por debajo» del terreno, el cielo y la luz.
De cerca cada pieza de la copa (§3.16) era un icosaedro grande y liso.

- **Qué cambia** (`src/Features/Scenery/Data/LeafyPiece.cs`): cada pieza queda
  como bulto más oscuro, un 16 % más chica, vestida con 34 hojas repartidas por
  la esfera (ángulo áureo). La hoja nace de la piel, mira afuera, se dobla por
  el nervio y su punta cae; raíz oscura, punta clara y tono propio. No se ponen
  las que miran hacia adentro de la masa.
- **Sauce**: cada tira ancha pasa a ser cuatro varas finas que caen con panza,
  con nueve hojas largas cada una. El vaivén crece hacia abajo.
- **No cambia**: esqueleto, tronco, tala, choque, huecos entre masas, colores,
  pino, matas, el árbol de lejos ni el impostor. El cambio de detalle sigue con
  fundido.
- **Azar**: sale de la fase de la pieza; no gasta tiradas del generador, así que
  cada árbol es el mismo de antes.
- **Presupuesto de cerca**: ≤ 9 000 triángulos y ≤ 760 KB por variante.

## 4. Presupuesto y parámetros por calidad — Borrador

**Piso del dueño:** GTX 1060, 8 GB, 1080p, calidad **Media**, 60 FPS. La
Media es la visión visual: nítida, sin borrones y sin popping. La Alta
es mucho mejor, para PCs más potentes.

La máquina de medición tiene una **RTX 5070** (~4–5× una 1060): lo que
cuesta allá ~8 ms de GPU serían ~30 ms en una 1060. **No hay margen de
GPU.**

**Meta:** en la toma del bosque (`--toma-bosque`), la rama cuesta **menos
GPU que main** y no más CPU (p95 y p99 del cuadro).
- Se mide a 1080p y con el proxy de 4K de render interno (4× los
  píxeles: el costo de píxel, como una 1060).
- Las corridas van alternadas: main, rama, main, rama.

| Parámetro | Media | Alta |
|---|---|---|
| Hojas sueltas (§3.13): fundido de las hojas encima de las matas (`leaf_band`) | 6–12 u | 10–18 u |
| LOD0 → LOD1 (`lod_band`, todos los árboles) | 24–30 u | 24–30 u |
| LOD1 → impostor (`treeOutStart/End`) | 80–92 u | 80–92 u |
| Sobredibujo de la copa a 12 u (LOD0; medido: cerca 2,6×, matas 3,0×) | ≤ 2,5× | ≤ 2,5× |
| Hojas sueltas por roble (§3.13: encima de las matas) | 400 | 400 |
| Matas que miran a la cámara (§3.10): tamaño LOD0 / LOD1, tope LOD0 | 1,0 / 1,8, 70 | 1,0 / 1,8, 70 |
| Pino (§3.11): pisos, frondas por piso LOD0 / LOD1 | 13, 5 / 3 | 13, 5 / 3 |

**Medición por piezas (2026-12-16, toma del bosque, Media, GPU media,
3 corridas a ×1).** Main da 4,1–4,7 según la tanda (±0,4 ms de ruido
entre tandas), así que cada pieza se mide contra su propia base:

| Experimento (banderas de entorno, sin commitear) | Base 5,72 → | ¿Se nota? |
|---|---|---|
| Sin sombra de los árboles | 5,87 (nada: la sombra ya es el sustituto LOD1) | — |
| Sin hojas sueltas | 5,18 (−0,54) | sí (§3.13) |
| Tope de matas 55 (antes 70) | 5,39 (−0,33) | — |
| 200 hojas sueltas + 55 matas | 5,50 (−0,22, dentro del ruido) | sí: copa rala a 6 u |
| Lo fundido (c = 0) colapsado en el vértice | 5,93 (nada) | no |
| Impostor a 62–72 u + `lod_band` 24–30 | 5,69 (−0,23) | el impostor sí |

Sacar los árboles del DepthPrepass no se puede sin tocar `flutter_scene`
(`depthPrepassParticipates` es interno) y les quitaría el GTAO. Queda
la banda 24–30 u (no se nota). El resto del costo del roble (~1 ms a ×1
sobre main) es el de su detalle de cerca: bajarlo cambia el look.

- **Pendiente:** el impostor a 70–82 u en Media pide distancias por
  calidad en `SceneryPlacement.cs`, que hoy son constantes.
- **Pasto:** sin cambios.

## 5. Números

**Triángulos del roble** (`buildCardTree`, semillas 1–3):
- LOD0: ~600 caras (madera ~200 + matas ~400); ~1 000 índices contando
  la cara de atrás.
- LOD1: ~110 caras.

**Sobredibujo** en el render aislado (fragmentos de planos / píxeles de
copa), con planos de 1,45:
- LOD0: 6,85× (8,0× con planos de 1,85 y el mismo tope);
- LOD1: 5,06×.

**Medición main contra rama:** 2026-12-15, RTX 5070, 1080p, calidad Alta.
Toma `--toma-bosque` (a pie, a 25 u del parche más tupido), corridas
alternadas. Rama 292d389, antes del impostor a 80–92 u:

| | main | rama |
|---|---|---|
| Cuadro p95 | 21,0–21,4 ms | 17,9–18,3 ms (−15 %) |
| Cuadro p99 | 26,1–26,5 ms | 21,0–23,0 ms (−16 %) |
| Lógica p95 | 7,5 ms | 5,5–6,0 ms |
| GPU media (8 escenarios) | ~7,5 ms | ~8,3 ms (**+10 %**) |
| Draws | 487 | 458 |

Quedan pendientes las mediciones con el impostor a 80–92 u y con las
hojas sueltas, en Media y con el proxy de 4K.

**Medición contra main (2026-12-15, 23:00–23:40, RTX 5070, calidad
Media, toma del bosque, corridas alternadas main/rama/main/rama).**
Rama en b6f11cd (§3.9 con 600 hojas y 30 % de fondo); main en d3e9b45.
GPU = ms ocupada por cuadro normalizada al reloj máximo, promedio de los
escenarios del informe.

| Resolución interna | p95 main → rama | p99 main → rama | GPU media main → rama | GPU p95 main → rama |
|---|---|---|---|---|
| 1080p × 0,70 (Media) | 24,1 → 18,1 ms | 30,0 → 23,4 ms | 5,54 → 5,89 ms (**×1,06**) | 6,87 → 6,90 ms (×1,01) |
| × 1,4 (2× los píxeles) | 21,9 → 18,1 ms | 27,3 → 21,4 ms | 10,91 → 13,07 ms (**×1,20**) | 12,21 → 14,25 ms (×1,17) |

- La CPU cumple: el cuadro p95/p99 de la rama es más bajo que el de
  main en las dos resoluciones.
- **La GPU no cumple** la meta («menos que main»): igual a 1080p y +17–20 %
  con el doble de píxeles. Eso es costo de píxel (sobredibujo de la
  copa), justo lo que pesa en una 1060.
- Ruido: las dos corridas de main a ×1,4 dieron 8,9 y 12,9 ms de GPU. Con
  dos corridas por lado el ±20 % no es concluyente; hace falta repetir.
- `--escala-render 2` sobre Media (0,70) da 1,4, no 2: el «proxy de 4K»
  de verdad (4× los píxeles de 1080p) es `--escala-render 2.86`.
- Siguiente palanca de GPU: §3.10 (matas a media distancia con menos
  encime, hoy 3,0×) y el sobredibujo del LOD1.

## 6. En el juego, cómo se ve

Giro de 0° a 180° a ~12 u en Alta (banda de hojas a 13–16 u). Arriba,
solo matas; abajo, hojas sueltas más matas de fondo. Antes, a 0–90° las
matas de canto se estiraban en tiras; después, cada hoja se ve de todos
lados. Pendiente: algunas hojas sueltas flotan arriba de la copa (0°).
La cámara queda a ~12 u del roble, pero a 135–180° encuadra los robles
de atrás.

![](../art/vegetacion/juego_giro_12u_antes_despues.png)

![](../art/vegetacion/juego_roble_12u_antes_despues.png)
![](../art/vegetacion/juego_roble_secuencia.png)
![](../art/vegetacion/juego_noche_antes_despues.png)
![](../art/vegetacion/etapa5_roble_vs_referencia.png)

## 7. Lo que se probó y se descartó, y por qué

| Intento | Por qué no |
|---|---|
| Tarjetas recortadas de follaje (§24–§25 de `scenery_v2.md`) | «hojas en rombo, nada que ver, ni arbustos ni árboles» |
| Frondas tipo lechuga (racimos grandes de hojas 3D) | Se leían como lechuga, no como matas de hojitas |
| El «alma» verde dentro de la copa o del pino | Una masa sólida que se ve por los huecos |
| Casco-bola en el racimo | «esa bola verde que está en medio… no» |
| Hojas 3D con tope de 600 triángulos (etapa 4) | La copa se llena, pero con hojas gigantes; tampoco con 1 200 ni 2 000 (`etapa4_roble_vs_referencia.png`) |
| Trama de pantalla por ángulo para los planos de canto | «rayas y puntitos» → erosión por SDF («reemplazalo, no lo suavices») |
| Planos fijos que se ven de canto | «desde otro ángulo se ven muy planas… como una foto en 2D se ven bien, pero giras el árbol y se ve como el culo» → hojas sueltas de cerca (§3.9) y matas que miran a la cámara (§3.10) |
| Derivadas en el material (`dFdx`, `fwidth`) para el ángulo del plano | Se calculaban después del `discard` del fundido y este driver da 0 ahí (medido: 100 % de los píxeles; la causa la encontró Recursos midiendo el terreno, donde sí andan). La erosión nunca actuaba en el juego. La normal del plano va empacada en la UV, que no depende del orden |

![](../art/vegetacion/etapa4_roble_vs_referencia.png)

## 8. Cómo agregar una especie nueva

1. **Hoja:** parámetros en `LeafKind` (§3.1), con foto aislada al lado
   de la referencia del dueño (`tool/` o un test en `pruebas/_tmp` que
   vuelque la malla, y un render aparte).
2. **Unidad** (ramita, roseta o verticilo, §3.2), con foto.
3. **Esqueleto:** `SkeletonParams` propios (envolvente, influencia,
   tropismo; para el pino: tronco monopodial y verticilos por el ángulo
   áureo), con foto.
4. **Atlas:** `buildClumpAtlas(kind)` con su mata y sus hojas sueltas,
   con foto del atlas.
5. **Árbol:** una función tipo `buildCardTree` con topes por LOD y
   `TreePart` en orden (tocón, tronco, ramas, raíces, copa).
6. **Planta del mundo:** `buildPlant` y `measurePlant` en
   `PlantGenerator.cs`, la marca de superficie que corresponda y la
   versión del impostor + 1.
7. **Medición:** costo contra main con `--toma-bosque` (§4) y secuencia
   de distancias y de giro en el juego. Todo va a esta spec antes del
   código.

## 9. Pendientes

- Tronco propio para la leña (§3.8).
- §3.9 hojas sueltas y §3.10 matas que miran a la cámara (Borrador).
- Distancias por calidad para el impostor (§4).
- Derivadas después del `discard`: en `scenery.gdshader` (`fwidth(leaf_uv)`
  y la normal de faceta) y en `impostor.gdshader` (el mip) ya se calculan
  al empezar `Surface`, antes del `discard` (2026-12-15). Falta:
  - ver en el juego si `grow`/`detail` de las hojas viejas cambian;
  - el borde del cel (`fwidth(lit)`), que Recursos reemplaza por una
    cuenta directa (`LcTerminator`) en `luz-botw`;
  - `Bump` del impostor, que deriva una altura calculada después.
- Pino (§3.11): etapas 2 y 3 hechas. Falta verlo en el juego y medir
  el costo real del LOD1. Después vienen el arbusto (boj y rosetas),
  las rocas y las flores, con el mismo método.

### 3.19 Copas de hojas puntudas (2026-12-30, dueño)

«No me gustan esas hojas.» Cada ramita del roble y los suyos lleva hojas de verdad:
cuerpo de dos caras con punta y nervio, giradas alrededor de la rama, con aire entre
ellas. De lejos cada una es **un solo triángulo** puntudo, cinco por ramita, dentro
del presupuesto de siempre. Los granos de luz a lo lejos se van: el brillo por hoja
se promedia cuando mide menos de un píxel. Pino, arbustos y rocas no cambian.

**El cambio de detalle, lejos y largo** (2027-01-01, dueño: «el árbol enfrente mío está cambiando
ahí las hojas»). De hojas enteras a simples, entre 14 y 34 u en Alta (antes 10–18) y entre 8 y 20
en las demás. El árbol entero, entre 34 y 62 u (`scenery_v2.md` §26.6).
