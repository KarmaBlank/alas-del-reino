# Spec: Generador de mundo (v2, estilo "multi-ruido")

Estado: **Aprobado** (2026-12-02) la parte 1 (§1–§9). Implementada la superficie (§2, §5);
el volumen 3D (§3) llega con los voxels. La parte 2 (§10–§21, continentes
y puntos de interés, fase 4) está **Aprobada** (2026-12-05) e implementada.

Reemplaza las capas viejas de `TerrainSampler` (`planet.md` §3) y le da su
volumen a `terrain_voxels.md`. Código: `src/Features/Planet/Domain/TerrainSampler.cs`
(ruidos y montaje) y `src/Features/Planet/Domain/Worldgen/` (curvas y tabla de
biomas). Mapa de revisión: `tool/planet_map_test.dart`.

## 1. Referencia

El dueño quiere mundos como los de los generadores famosos de mods de
Minecraft: *Tectonic* (cordilleras enormes, valles, ríos, islas) y
*Terralith* (biomas espectaculares). Ambos se apoyan en el generador
**multi-ruido** de Minecraft 1.18+. Aquí se toma la **idea del algoritmo**
(técnica conocida y documentada), no su código ni sus datos. Todo con
nombres, números y biomas propios, sobre una esfera y no un plano.

## 2. Idea: varios ruidos "climáticos" + curvas

En vez de sumar capas de ruido a ojo, cada punto del planeta tiene unos
pocos valores de ruido grandes y suaves, y **curvas (splines)** los
convierten en forma del terreno:

| Ruido | Qué decide |
|---|---|
| **Continentalidad** | Océano hondo → costa → tierra adentro. |
| **Erosión** | Terreno abrupto (montañas) ↔ llano y gastado (praderas). |
| **Picos y valles** (de la "rareza", `1 − |3|w| − 2|`) | Crestas, valles y cauces. |
| **Temperatura** | Biomas fríos ↔ cálidos (nieve, bosques, sabanas). |
| **Humedad** | Seco ↔ húmedo (pradera seca, bosque, pantano). |

- **Altura base** = spline(continentalidad, erosión, picos-valles). Las
  curvas son tablas editables: ahí se "diseña" el mundo (cuánto mar, qué
  tan altas las cordilleras, cuántas mesetas).
- **Factor y aspereza**: otras curvas dicen cuánto relieve 3D se permite.
  En montañas mucho (riscos, salientes); en llanos casi nada.
- **Biomas**: se eligen por cercanía en el espacio (temperatura, humedad,
  continentalidad, erosión, picos-valles), con una tabla de biomas
  propia.
- **Ríos**: en los valles (picos-valles cerca de 0) en tierra adentro se
  hunde un cauce hasta el nivel del mar. Corren hacia la costa porque la
  continentalidad baja hacia ella.

## 3. Volumen 3D (para los voxels)

`densidad(p) = (altura_base − r) × factor + ruido3D × aspereza`, más las
cuevas:

- **Cavernas "queso"**: huecos grandes donde un ruido 3D grande pasa de
  un umbral.
- **Túneles "espagueti"**: donde dos ruidos 3D valen casi cero a la vez
  (lo que ya hace `density_field.dart`).
- **Túneles finos "fideo"**: lo mismo, más delgados, para explorar a pie.
- **Acuíferos**: más adelante, agua dentro de cuevas bajo el mar.

## 4. Escala esférica

Los ruidos se evalúan en 3D sobre la esfera (sin costuras ni polos raros).
Las frecuencias se expresan en unidades del mundo, con la regla de
`planet.md` §3: el mundo mide igual aunque cambie el radio.

## 5. Biomas iniciales propuestos (nombres propios)

Pradera de viento, bosque de alas (árboles altos), colinas de piedra,
cordillera nevada, playa, acantilados costeros, islas,
valles con río, meseta seca, pantano bajo. La tabla se amplía después.

## 6. Rendimiento

La generación corre en isolates. Una muestra completa (altura, bioma y
color) ≤ 15 µs (medido: ~11 µs con la pendiente, test en `WorldgenTest.cs`); un parche de
voxels ≤ 100 ms (`terrain_voxels.md` §7). Las curvas se evalúan directo:
son baratas y así se editan sin pasos extra.

## 7. Valores implementados

Longitudes de onda (unidades del mundo): continentalidad 2600 (con *domain
warp* de 260), erosión 1300, rareza 900, temperatura 2200, humedad 1500,
islas 320, ríos ("lluvia") 1400, lagos 140, colinas 110, riscos 70, lomas
19, grano de color 28.

Las curvas de `WorldShape` están en **unidades del mundo**: mar hondo −25,
plataforma −1,4, costa 0,3–12 (acantilados), llanuras 1–3, colinas hasta
14, mesetas 25, sierras hasta 55 y **cordilleras hasta 120**, más riscos
de hasta 25 en las crestas. Pendientes medias en cordillera ~30°.

- **Temperatura**: ruido + calor del ecuador − frío de los polos (casquetes
  de nieve) − 0,013 por unidad de altura (nieve desde ~70 en el ecuador).
- **Ríos**: en los ceros de la rareza, un cauce en "V" que baja a −0,84 u
  (bajo el mar, así que se llena de agua quieta). Más anchos cerca de la
  costa. Donde el ruido de lluvia es bajo queda un valle seco.
- **Roca en lo empinado**: la pendiente de la forma grande (medida a 4 u,
  igual de cerca y de lejos) pinta roca desde ~30° y del todo a ~45°.
- **Bordes irregulares**: la altura que "siente" el bioma se mueve ±14 u
  con un ruido de 90 u, para que la nieve y los biomas no salgan en
  franjas horizontales.
- **Look alpino** (referencia del dueño, 2026-12-03: montañas de roca con
  nieve y valles verdes, en facetado):
  - **Aristas**: sobre la forma grande de más de ~45 u se suma un ruido
    *ridged* de 45 u (hasta +22 u, del todo desde ~110): crestas filosas y
    picos piramidales en vez de lomas redondas.
  - **Nieve en las cimas**: además del bioma, desde ~78 u (que se mueve con
    el mismo ruido de los bordes irregulares y con la temperatura), la
    nieve se queda en lo **poco empinado** (hasta ~40°). En las paredes
    queda la roca: cimas blancas con caras grises.
  - **Roca con vetas**: el color de la roca cambia por capas de altura
    (estratos de ~7 u, más claros y más oscuros, un poco más cálidos o
    fríos), torcidas por el grano de color.
- **Islas**: en mar medio, un ruido de 320 u levanta montes.
- **Lagos**: solo en llanuras gastadas, hundidos bajo el nivel del mar.
- **Biomas**: elegidos por cercanía en (temperatura, humedad, altura) con
  los colores mezclados (sin bordes duros). Los acantilados se pintan donde
  la costa es alta y poco erosionada.

## 8. Criterios de aceptación

- Determinista por semilla.
- Desde el aire se reconocen cordilleras largas, valles con ríos que
  llegan al mar, costas variadas e islas. No "manchas" de ruido.
- Las curvas y la tabla de biomas se pueden ajustar sin tocar el
  algoritmo.

## 9. Decisiones del dueño

1. El generador v2 va **antes** que los voxels.
2. Ríos desde el inicio, en versión sencilla: cauces en los valles a
   nivel del mar (ver §2). Pulirlos queda para después.
3. Los lagos de montaña quedan pendientes: el agua es una sola esfera al
   nivel del mar, así que por ahora todo lago y río está a esa altura.
4. El terreno va **facetado** y con el look de la referencia (roca, nieve
   en las cimas, valles verdes), no realista liso (2026-12-03).

## Relieve de los prados (2026-12-03)

Antes las lomas eran de ±1 u cada ~110 u y los prados se veían planos.
Ahora el relieve chico tiene tres escalas, apagadas en la costa: colinas
suaves (±9 u, ~380 u), lomas (±3,2 u; hasta ±7,2 en terreno abrupto,
~110 u) y montículos (±1,3 u, ~19 u).

---

# Parte 2: Continentes y puntos de interés (fase 4) — Borrador

Estado: **Aprobado** (2026-12-05, «con las recomendaciones» de §20),
implementado. Viene de
`loop_criaturas.md` §8 y §19 (fase 4). La parte 1 (§1–§9) sigue igual y
aprobada: esto va **encima** de ella.

Código: `src/Features/Planet/Domain/Worldgen/Continents.cs` (placas y
su carácter), `src/Features/Planet/Domain/Worldgen/AtlasBuilder.cs`
(colocación), `src/Features/Planet/Domain/WorldAtlas.cs` (la tabla, los
modificadores del terreno y la API de consulta),
`src/Features/Planet/Data/LandmarkMeshBuilder.cs` (arcos, cascadas y
lagos), `src/Features/Planet/Data/AtlasLoader.cs` (isolates y caché),
`src/Features/Planet/Presentation/LandmarkRenderer.cs`,
`assets/materials/{waterfall,lake}.fmat`. Tests:
`pruebas/Features/Planet/AtlasTest.cs`,
`pruebas/Features/Planet/LandmarkMaterialsTest.cs`. **No se toca**
`density_field.dart`.

## 10. Qué se busca

- Que el planeta tenga **continentes con carácter**: al cruzar el mar se
  nota que llegaste a otra tierra (otro relieve, otra paleta, otras
  criaturas después).
- Que **desde cualquier lugar alto se vea al menos un punto de interés**
  y que su silueta te invite a ir (el «¿qué es eso?» de BotW).
- Dejar **huecos marcados** para lo que viene: santuarios y plumas
  (`coop_loop.md`, sesión de `src/Features/Loop/`), nidos y legendarios
  (fase 5), aldeas, ciudades, ruinas de razas extintas
  (`mundo_vivo.md` §6.0, §6.2, §18.0), pistas y arenas (fase 12). Esta
  fase **no** dibuja ni aldeas ni ruinas: solo reserva dónde irían.
- Todo **determinista por semilla**: en el coop solo se comparte la
  semilla, como hoy.

## 11. Continentes: placas con carácter

Hoy la tierra sale de un solo ruido de continentalidad (2600 u) y da
~30 manchas parecidas. Se agrega una capa más grande encima:

- **Placas**: 10–11 puntos repartidos sobre la esfera (Fibonacci con
  sacudida por semilla). Cada dirección pertenece a la placa más cercana,
  con un borde **suave y ondulado** (Voronoi suave, pesos
  `exp(−k·(1−cos))`, dirección torcida con un *domain warp* de ~900 u).
  El borde mezcla dos caracteres en ~1500 u: no hay líneas rectas.
- Cada placa tiene un **carácter** que **empuja** los ruidos climáticos
  de §2 (no los reemplaza) y tiñe la paleta:

| Carácter | Cuántas | Empuje (contin., erosión, temp., humedad) | Paleta | Puntos de interés típicos |
|---|---|---|---|---|
| **Praderas del inicio** (praderas y bosques suaves) | 1 | +0,25 · +0,30 · +0,10 · +0,20 | Verdes cálidos (la de hoy) | Lagos, cascadas suaves, arcos chicos, islas cerca de la costa |
| **Cordillera alta** (picos-nido y niebla) | 2 | +0,20 · −0,55 · −0,10 · +0,10 | Roca azul grisácea, nieve | Agujas, lagos de montaña, cascadas altas, cañones glaciares |
| **Archipiélago** (arcos, lagunas, arrecifes) | 2 | −0,45 · +0,10 · +0,20 · +0,30 | Arena clara, agua turquesa | Islas insignia, farallones, arcos marinos |
| **Tierras volcánicas suaves** | 1 | +0,10 · −0,20 · +0,30 · −0,30 | Roca oscura, ocre, pasto amarillento | Volcanes con lago cráter, arcos de basalto |
| **Mesetas y cañones** (seco) | 1 | +0,15 · → 0,5 · +0,20 · −0,55 | Estratos rojos y ocres | Cañones, arcos de roca, agujas de arenisca |
| **Fiordos fríos** (hacia un polo) | 1–2 | +0,05 · −0,35 · −0,35 · +0,15 | Pinos oscuros, roca gris, nieve | Cascadas al mar, farallones, lagos de montaña |
| **Mar abierto** | 2 | −0,80 · 0 · 0 · 0 | Azul hondo | Islotes sueltos (y, en la fase 5, criaturas grandes) |

- **Reparto** (determinista): la placa que contiene la dirección
  preferida de aparición (`_morning` en `WorldGame.cs`) es la de
  **inicio**. Sus vecinas inmediatas no son mar abierto (al primer vuelo
  se ve otra tierra al otro lado del agua). Los fiordos van a la placa
  más cercana a un polo. El resto se reparte con la semilla.
- **Aparición**: `findSpawnDirection` además exige que el punto esté en
  la placa de inicio.
- Cada continente se guarda con: id, centro, carácter, nombre por semilla
  (placeholder hasta el generador de nombres de `mundo_vivo.md` §4) y
  **1–3 regiones culturales libres** (`mundo_vivo.md` §6.0 las llenará).
- **Costo por muestra**: 9–11 productos punto + el warp: ≤ 0,5 µs. No
  necesita tablas.
- Nota: esto **cambia todos los mundos** (la misma semilla da otro
  planeta). No hay partidas guardadas que dependan del terreno; los
  cambios de los jugadores (voxels, bases) aún no se guardan.

## 12. Puntos de interés

Dos clases:

- **Mayores** (se ven de lejos, cambian el terreno o tienen malla
  propia): los de la tabla siguiente.
- **Sitios reservados** (no se dibujan en esta fase): lugares con buenas
  condiciones para que otras features pongan algo encima (§14).

| Tipo | Cómo se hace | Tamaño | Dónde | Cómo se ve de lejos |
|---|---|---|---|---|
| **Aguja / pico-nido** | Modificador de altura: cono facetado (ruido *ridged* para las aristas) sumado sobre un máximo local de la forma grande | +40–80 u sobre el pico, radio 120–220 u (tope 195 u, bajo `maxElevation`) | Cordillera, fiordos; en mesetas, agujas de arenisca más bajas | Silueta que sobresale de la cordillera; nieve en la punta |
| **Arco de roca** | Malla propia (§13): sección irregular barrida por media elipse, facetada, con estratos; patas metidas en el terreno | Luz 30–90 u, alto 25–70 u | Costa (arco marino), mesetas, archipiélago, volcánico | Hueco recortado contra el cielo o el mar; se puede volar por debajo |
| **Cascada** | Malla propia: cinta de agua blanca que baja por una canaleta siguiendo la pendiente + niebla al pie + poza | Caída 18–90 u, ancho 4–14 u | Siempre sale de un lago de montaña (necesita de dónde salir): el borde del lago baja hasta el agua en la salida | Franja blanca brillante sobre roca oscura y una nube de niebla |
| **Isla insignia** | Modificador: meseta-isla de paredes empinadas (o farallón alto con talud, siempre rodeado de mar; §13.5) en mar medio | Isla 150–400 u de ancho, 30–70 u de alto; farallón 60–100 u de ancho y 25–55 u de alto (≤ 1,1 radios) | Archipiélago, mar abierto, costas | Bloque alto solo en el mar, visible desde la costa |
| **Cañón** | Modificador: tallar a lo largo de una polilínea (5–8 tramos que giran por semilla), paredes en terrazas (escalones de ~7 u que coinciden con los estratos) | 800–2000 u de largo, 30–90 u de ancho, 25–45 u de hondo | Mesetas, cordillera (glaciar), volcánico | Tajo oscuro con estratos de colores; se vuela por dentro |
| **Lago de montaña** | Modificador: cuenca (circo o cráter) en una ladera alta + **disco de agua a su propia altura** (§13.3) | Radio 40–160 u, a 30–150 u sobre el mar | Cordillera, fiordos; en un volcán, lago cráter | Espejo turquesa entre roca y nieve |
| **Volcán suave** | Modificador: cono ancho con cráter (y lago cráter) | Alto 60–110 u, base 500–900 u | Volcánico | Cono solitario; humo suave más adelante |

- **Combinaciones**: un lago de montaña puede tener una cascada que sale
  de su borde (la mitad de las veces si el borde da a una pared de más de
  20 u). Un arco puede quedar sobre un cañón. Una aguja puede ser
  **pico-nido** (marca para la fase 5).
- Los modificadores se suman **después** de la forma grande y **antes**
  de las lomas, ríos y lagos de §7. Así el color (roca en lo empinado,
  nieve, estratos) les queda igual que al resto del terreno, sin reglas
  nuevas.
- Los arcos y cascadas son mallas aparte (el terreno es una altura por
  punto: no puede tener huecos debajo).

### 12.1 Cuántos y cómo se reparten

- **Rejilla sobre el cubo-esfera**: cada cara del cubo se parte en
  28 × 28 celdas (~700 u de lado, 4704 celdas en total). Cada celda tira
  su semilla (`hash(seed, cara, i, j)`).
- En cada celda se buscan **candidatos** con una rejilla de 5 × 5
  muestras del **suelo sin relieve chico** (forma grande + ríos y lagos
  de llanura; los modificadores se aplican sobre ese mismo suelo, así un
  lago nunca queda en un pedestal): el punto más alto, el borde
  más empinado, el agua más honda, lo más llano. Cada tipo tiene su
  prueba (p. ej., aguja: máximo local > 60 u; isla: mar entre −8 y −20 u
  y nada de tierra a 250 u; lago de montaña: ladera a 30–150 u con
  pendiente < 0,5).
- La celda se queda con **un mayor como mucho**. La probabilidad depende
  del carácter del continente (tabla de §11) y de que el candidato pase
  su prueba.
- **Distancia mínima** entre mayores: 600 u (900 u entre dos del mismo
  tipo). Se resuelve en orden de celda (determinista), descartando el que
  llega después.
- **Plumas y santuarios** (`src/Features/Loop/`) siguen saliendo de la
  semilla con sus ids de siempre; como preguntan por
  `FlightWorld.surfaceRadius`, quedan sobre el suelo con los puntos de
  interés (un santuario puede quedar en la punta de una aguja, que es su
  lugar más alto). Los arcos no cuentan como suelo.
- **Monolito de reserva**: toda celda con tierra tiene además un
  candidato de aguja chica (+28–45 u), para la garantía de vista.
- **Garantía de vista**: después de colocar, se revisan 2000 puntos de
  tierra al azar (por semilla) a 60 u sobre el suelo; si alguno no ve
  ningún mayor a ≤ 1500 u (contando su altura sobre el horizonte), se
  fuerza el mejor candidato de su celda. Meta: **≥ 98 %** de los puntos
  ven uno (test).
- **Cifras** (medidas, semilla 42): 2070 puntos de interés (490 agujas,
  550 arcos, 410 lagos, 150 cascadas, 110 islas, 290 farallones, 24
  cañones, 40 volcanes); 2780 sitios reservados. Vista garantizada en el
  100 % de 1500 puntos de prueba.

## 13. Cómo se ven y se dibujan

### 13.1 Modificadores de terreno (agujas, islas, cañones, lagos, volcanes)

- Los dibuja el terreno de siempre: sin costo extra de GPU.
- Cada modificador se registra en las celdas que toca su caja; una
  muestra mira solo los de su celda (lista corta).
- Lejos, la malla gruesa del terreno (vértices cada 30–80 u) muestrea la
  aguja con pocos puntos: se ve como un pico más tosco, pero se ve. Al
  acercarse, el LOD del terreno ya tiene fundido.
- **Fondo del cañón**: queda seco a ≥ 4 u (los cañones se trazan solo
  sobre tierra de más de 10 u). Un río por dentro queda para después.
- **Nada liso como mesa** (corregido el 2026-12-05, el dueño vio llanos
  «de repente super planos»): los modificadores cambian solo la forma
  grande; el relieve fino (ondulación, lomas de 1–3 u, granito) se suma
  **después**, apagado solo por `calm` (que nunca pasa de 0,8 en cañones
  y vale 1 solo bajo el agua de un lago). Las islas nacidas del mar
  reciben relieve propio. Los lagos se funden con el terreno en una
  franja de `2 × radio` (40–300 u) con curva suave, sin terraza ni borde.
  Test: la desviación de altura (quitando la pendiente) en una ventana de
  100 u no baja de 0,25 u en tierra común, cimas de isla, laderas de
  volcán, fondos de cañón, orillas de lago y agujas (medido: ≥ 0,67 u).

### 13.2 Arcos y cascadas (mallas propias)

- Se arman en un isolate (`data/`), facetados, con el material del
  terreno (arco) y uno nuevo de agua que cae (cascada: bandas blancas y
  turquesa que corren hacia abajo, `waterfall.gdshader`).
- **Una sola versión, sin LOD**: son de pocos triángulos (~360 el arco,
  ~100 la cascada, 40 el lago). Se cargan a ≤ 4500 u y se sueltan pasado
  5200 u: a esa distancia ya están bajo el horizonte (desde 300 u de
  altura el horizonte queda a ~2700 u, más ~1400 u por la altura del
  arco), así que entran y salen sin verse. Cumple «nada aparece de golpe»
  sin fundido.
- **Fusionadas por material** (presupuesto de FPS del 2026-12-05: ≤ 15
  draws en escena, ≤ 10 en sombra, ≤ 5 en reflejo): todo lo cargado se
  junta en a lo sumo 4 mallas (arcos a < 1500 u con sombra, arcos lejanos
  sin sombra, cascadas, lagos), es decir ≤ 4 draws por pase y 1 de
  sombra. Solo se rehace la fusionada del tipo que cambió, cada 0,5 s
  como mucho.
- **Choques**: cada arco aporta 8–14 cápsulas a `SceneryObstacles`
  cuando está a < 500 u del jugador (no cambia `FlightWorld`).
- **Niebla de la cascada**: 6–10 discos suaves que se abren y suben
  despacio, con el tono de las nubes (`nubes estilo TotK`: luz dorada,
  sombra azul, nada plano).

### 13.3 Lagos de montaña

- Hoy toda el agua está a nivel del mar (§9, decisión 3). Esta fase
  agrega **discos de agua planos** a la altura de cada lago (malla de
  abanico de radio 0,995 r).
- **El agua nunca flota** (corregido el 2026-12-10; el dueño vio en el
  tráiler un lago «flotando», como una losa con canto):
  - La cuenca llega a **nivel + labio** justo en el radio r del agua.
    El labio mide 0,8 u, y 0,4 u del lado de la salida de la cascada,
    donde antes el borde bajaba hasta el nivel y el disco quedaba a
    0,3 u sobre el suelo.
  - De r a 1,05 r la orilla sube hasta nivel + reborde y después se
    funde con el terreno como antes.
  - Después de todos los modificadores, una pasada de **guarda** levanta
    a nivel + labio lo que otro punto de interés haya hundido entre r y
    1,05 r. Más afuera, una pendiente de 4:1.
  - La causa de los −55 u era la poza al pie de una cascada corta, que
    quedaba pegada al lago de arriba: su cuenca pisaba el borde del lago
    con su propio fondo.
  - Test (`AtlasTest.cs`) sobre los ~410 lagos de la semilla 42: en
    120 rumbos, el suelo en el borde del disco (0,995 r) y hasta 1,3 r
    nunca queda bajo el nivel del agua.
- **Sin hoyos en el fondo** (corregido el 2026-12-13; el dueño: «hay
  lagos con hoyos; al nadar encima la criatura medio cae, se levanta en
  vertical o explota en polígonos»):
  - El fondo de un lago nunca baja de **0,3 u sobre el mar**
    (`WorldAtlas.lakeDepth`: la hondura `b`, recortada). En la semilla
    42, 22 pozas al pie de cascadas junto a la costa bajaban hasta
    −1,3 u. Bajo cero el terreno y la física las tomaban por **mar**: el
    agua de la física quedaba 1–2 u bajo el disco dibujado (el «hoyo»,
    donde además se veía el agua del mar), y con oleaje.
  - La física pone el lago **antes** que el mar y que lo picado
    (`PlanetFlightWorld._natural` e `isWater`): sobre cualquier fondo más
    bajo que su nivel manda el agua. Antes, cerca de un túnel o de un hoyo
    junto a la orilla (`voxelGround`), el agua desaparecía.
  - Donde se tocan dos discos (la poza y el lago de arriba),
    `lakeLevel` da el **más alto**: es el agua que se ve encima. Antes
    mandaba el primero de la lista.
  - Test (`AtlasTest.cs`): en todos los lagos, cada 1 u del disco, la
    superficie de la física coincide con el nivel donde hay agua, el
    fondo queda sobre el mar y entre dos puntos de agua vecinos la
    superficie no salta.
- **Sin escalones en la franja de fundido**: el relieve chico que vuelve
  encima de un modificador se mezcla según cuánto levantó el atlas el
  suelo. Mezcla entre el de la altura original y el de la altura nueva,
  en 14 u.
  - Antes saltaba de golpe donde la base cruzaba el nivel del mar: un
    lecho de río o un bajo dentro de la franja de un lago recibía todo el
    relieve, y su vecino casi nada.
  - Eso dejaba paredes de 3–7 u, coloreadas de roca beige por la
    pendiente.
  - Test: dentro de la franja de cada lago, el suelo no sube ni baja más
    de 2,5 u por cada u.
- Se ven con el material del agua pero **sin la captura del reflejo
  plano** (solo cielo y fresnel): un segundo reflejo costaría otra
  captura. Desde lejos se ven como espejos turquesa.
- `PlanetFlightWorld` (`world/data/`) pregunta al atlas: si el punto
  cae dentro de un lago y el fondo queda bajo su nivel, `isWater` es
  verdadero y `surfaceRadius` es el nivel del lago. La física no cambia.

### 13.4 El atlas viaja barato a los isolates

`PlanetConfig` lleva el atlas, y cada `Isolate.run`/`compute` que captura
la config lo copia en el hilo principal. Por eso `WorldAtlas` guarda solo
arreglos planos: los números de `encode()` (~600 KB), dónde empieza cada
registro y el índice de celdas en formato CSR. Copiarlo es un memcpy:
**< 0,2 ms** (medido: 0,12 ms; antes, con miles de objetos, ~1,3 ms y
2+ ms en el juego). Los `Landmark`, `Site` y las rejillas de búsqueda se
arman a pedido en cada isolate (solo los que se tocan) y viven en un
caché estático fuera del objeto, así que no viajan. Test: copiar la
config con `SendPort.send` cuesta < 0,2 ms y el atlas copiado da el mismo
terreno.

### 13.5 Farallones e islas: roca natural, nunca un cilindro

Corregido el 2026-12-06 (el dueño: «BUG DE GENERACIÓN DE MUNDO», una
columna gigante con vetas verticales estiradas, sin transición en la
base, con una roca y matas flotando pegadas a la pared, junto al pasto).

**Qué era**: un farallón (`seaStack`). Medía 18–34 u de radio y 30–80 u
de alto, y su pared ocupaba solo el 12 % del radio (2–4 u). En la
semilla 42 su pendiente llegaba a 66 (casi vertical). El terreno es una
rejilla de alturas: una pared así son triángulos de 60 u de alto y 2 u
de ancho, con los colores de cada vértice estirados de arriba abajo (las
vetas) y normales casi horizontales. Además, el farallón se elegía mirando
solo su centro (mar de −12 a −2 u), así que 25 de 291 quedaban casi
rodeados de tierra, en medio del pasto.

**Regla nueva**:

- **Dónde**: el centro a −12…−4 u y la tierra cerca (< 220 u), pero los 8
  puntos a 75 u alrededor (1,5 veces el radio más grande) también bajo el
  mar (< −1 u), medidos sin relieve fino. Si alguno
  es tierra, se prueba el siguiente candidato. Un farallón sale siempre
  del agua.
- **Forma**: 30–50 u de radio; alto sorteado en 30–80 u, pero nunca
  más que su radio (25–50 u). El perfil es un núcleo de roca (75 % del
  alto, entre 0,25 y 0,75 del contorno) más un **talud** (25 %, de 0,6
  al borde): la base se ensancha y se une al fondo sin escalón. El
  contorno sigue irregular (senos de 3 y 5 lóbulos) y el terreno lo
  dibuja facetado, con los estratos de roca que ya pinta en lo empinado
  (`strataRock`).
- **Islas insignia**: la pared ocupa al menos la mitad del alto en
  horizontal (antes, el 20 % del radio, 15–38 u, para 30–70 u de alto).
- **El relieve fino sobre lo que el atlas levanta del mar** entra de a
  poco en los primeros 14 u de altura. Antes entraba entero en 0,84 u
  (la rampa de la costa), y al pie de un farallón o una isla se volvía
  un escalón de hasta 17 u justo en la línea del agua.
- **Test** (semilla 42): se mide cada 1 u, con el relieve fino incluido,
  por 16 rayos desde el centro hasta 1,5 radios. Para cada punto se toma
  la pendiente más alta. En los farallones la mediana queda bajo 4,5 y
  la máxima bajo 8; en las islas, bajo 6 y bajo 9. Medido: farallones 3,7
  y 6,5 (antes 34 y 67); islas 5,2 y 7,8 (antes 8,6 y 15). Ningún
  farallón tiene más de 4 de los 16 rayos acabando en tierra (antes, 25
  tenían más). El alto nunca pasa del radio.

La escenografía tampoco flota en paredes: ver `scenery_v2.md` §2.

## 14. API de consulta (para que otras features pongan cosas encima)

```dart
// src/Features/Planet/Domain/WorldAtlas.cs (Dart puro)
enum LandmarkKind { spire, arch, waterfall, flagshipIsland, seaStack,
  canyon, mountainLake, volcano }
enum SiteKind { settlement, ruin, sanctuary, nest, track, arena, giantTree }

class Landmark {            // un punto de interés mayor
  final int id;             // estable para la misma semilla y versión
  final LandmarkKind kind;
  final Vector3 direction;  // centro, dirección unitaria
  final double radius;      // alcance en unidades del mundo
  final double topHeight;   // altura de lo más alto sobre el mar
  final int continentId;
  final List<Anchor> anchors; // cima, ojo del arco, pie de la cascada,
                              // orilla del lago, mirador…
}
class Site { final int id; final SiteKind kind; final Vector3 direction;
  final double radius; final double flatness; final int? landmarkId; }

class WorldAtlas {
  Continent continentAt(Vector3 dir);
  List<Landmark> landmarksNear(Vector3 dir, double radius,
      {Set<LandmarkKind>? kinds});
  List<Site> sitesNear(Vector3 dir, double radius, {Set<SiteKind>? kinds});
  Landmark? nearestLandmark(Vector3 dir, {Set<LandmarkKind>? kinds});
  Landmark landmark(int id); Site site(int id);
  Iterable<Continent> get continents;
}
```

- **Sitios reservados** (`SiteKind`), elegidos con las mismas celdas:
  - `settlement`: llano (pendiente < 0,15 en el radio), cerca de agua
    dulce o costa, con tres tamaños por radio (campamento/aldea 60 u,
    pueblo 120 u, ciudad 200 u). Garantía: **5–8 sitios de ciudad** en el
    planeta, al menos uno en el continente de inicio (`mundo_vivo.md`
    §6.2).
  - `ruin`: lugares dramáticos para ciudades muertas (`mundo_vivo.md`
    §18.0): terraza en un risco, falda de una aguja (la «fortaleza en la
    montaña»), isla insignia, borde de cañón. Al menos 2 por continente
    con tierra.
  - `sanctuary`, `nest`: anclas en cimas de agujas, ojos de arco e islas
    (para la sesión de plumas y santuarios y para la fase 5).
  - `track`, `arena`, `giantTree`: llanos largos, hoyas y valles
    húmedos (fases 2, 11 y 12).
  - **Pistas jugables**: cada sitio `track` tiene su **arco de vuelo**
    (un aro dorado que larga la carrera aérea al cruzarlo volando,
    `coop_loop.md` §3.2) y su poste de tierra y, si hay agua honda cerca,
    su muelle (`carreras_tierra_agua.md` §3).
- **Nadie pinta encima de un mayor sin pedirlo**: un sitio guarda el
  `landmarkId` si está pegado a uno; la feature que lo use decide.
- **Estado**: el atlas es función pura de la semilla y de
  `WorldAtlas.version`; no tiene estado que guardar. Lo que los jugadores
  hagan en un punto (descubrirlo, construir) lo guarda la feature que lo
  hace, con el `id`. En el coop todos tienen el mismo atlas; la versión
  entra en el saludo de la sala para no mezclar mundos distintos.
- **Corriente de los ríos** (2026-12-10): `RiverCurrent` (`water.md`
  §12.13) la saca de `climate` sin tocar el terreno: a lo largo del cero
  de la rareza, hacia donde baja la continentalidad. Si los cauces
  cambian (§21, ríos que bajan de lagos), `RiverCurrent` debe seguirlos.

## 15. Cómo se construye y se reparte entre isolates

- El atlas se arma **una vez** al cargar el mundo, en isolates (las 6
  caras del cubo en paralelo), y se empaqueta en `Float32List` (~200 KB).
- Viaja dentro de `PlanetConfig` (campo opcional `atlas`): así cada
  `compute` que ya crea un `TerrainSampler(config)` (terreno, océano,
  escenografía, pasto) lo recibe sin tocar esas features.
- Se guarda en disco por semilla y versión
  (`%TEMP%/alas_atlas/s<semilla>_r<radio>_v<versión>.bin`): la segunda
  carga del mismo mundo no lo recalcula. **Cualquier cambio del algoritmo
  sube `WorldAtlas.version`** (si no, se leería un atlas viejo).
- Las consultas usan una rejilla 3D de cubos de 2500 u (las celdas del
  cubo-esfera se angostan en las esquinas y se saltaban vecinos); el
  terreno usa las celdas del cubo-esfera, registradas con paso de 110 u.

## 16. Rendimiento

| Qué | Presupuesto |
|---|---|
| Armar el atlas (primera vez, 6 isolates) | ≤ 0,4 s de reloj sobre la carga de hoy (`medir_carga.ps1`); ≤ 1,2 s de CPU sumada (medido: 0,7–1,0 s en un hilo) |
| Armar el atlas (con caché en disco) | ≤ 30 ms |
| Muestra de terreno con placas y modificadores | ≤ 15 µs (igual que §6; medido 5–7 µs con la PC ocupada por otros tests) |
| `landmarksNear` / `sitesNear` (radio ≤ 3000 u) | ≤ 20 µs (medido ~7 µs a 3000 u, ~1,4 µs a 1000 u) |
| CPU del hilo principal por cuadro (LOD de arcos y cascadas, choques) | ≤ 0,15 ms |
| GPU: arcos (con sombra) | ≤ 0,2 ms, dentro de «Terreno» (3,0) |
| GPU: cascadas, niebla y lagos de montaña | ≤ 0,3 ms, dentro de «Agua» (3,0) |
| Memoria | ≤ 1 MB el atlas; mallas de arcos y cascadas solo a < 3000 u |

Se mide en release en la PC del dueño (preguntando antes) y se escala a
la GTX 1060 con el modelo de `rendimiento.md`: volando sobre la
cordillera con 2 cascadas y un lago a la vista, y en el archipiélago
pasando por un arco. Si no da 60 FPS, se recorta antes de seguir.

## 17. Mapa de revisión

`tool/planet_map_test.dart` agrega una vista con los continentes
coloreados por carácter y los puntos de interés como íconos, para que el
dueño revise el reparto **sin abrir el juego**.

## 18. Criterios de aceptación

- Misma semilla → mismo atlas, byte a byte (test con dos construcciones
  en isolates distintos).
- Cada carácter de §11 aparece en el planeta en la cantidad de la tabla;
  el inicio no tiene mar abierto al lado (test).
- ≥ 98 % de los puntos altos de tierra ven un mayor a ≤ 1500 u (test).
- Distancias mínimas respetadas (test).
- 5–8 sitios de ciudad; ≥ 2 de ruina por continente con tierra (test).
- Muestra de terreno ≤ 15 µs y consultas ≤ 20 µs (test de tiempo, como
  `WorldgenTest.cs`).
- En el juego: se vuela por debajo de un arco, se ve una cascada caer a
  una poza, se aterriza en un lago de montaña (agua) y se recorre un
  cañón; 60 FPS medidos y la carga dentro de §16.

## 19. Fuera de esta fase

Marcas visibles de las pistas, aldeas, ciudades y ruinas dibujadas (`mundo_vivo.md`), nombres de
verdad, criaturas propias de cada continente (fase 5), ríos que bajan
de los lagos de montaña, árbol gigante (fase 2), humo de volcanes,
cuevas luminosas (con los voxels), arrecifes bajo el agua.

## 20. Preguntas al dueño (con mi recomendación)

1. **Placas con carácter** (§11) en vez de dejar los continentes como
   salen del ruido. Cambia todos los mundos actuales. Recomiendo sí.
2. **Los siete caracteres y cuántos** de la tabla de §11. ¿Agregarías o
   quitarías alguno (p. ej., selva, desierto de dunas)?
3. **Lagos de montaña con agua a su altura pero sin reflejo plano**
   (§13.3): se ven bien de lejos; de cerca no reflejan los árboles.
   Recomiendo sí (el reflejo completo costaría ~1 ms más).
4. **Densidad**: un punto mayor cada ~700–900 u y la garantía de ver uno
   desde lo alto. ¿Más juntos o más espaciados?
5. **Sitios reservados** para ciudades y ruinas (§14), sin dibujarlos
   todavía. Recomiendo sí: así `mundo_vivo.md` §18.0 tiene dónde caer.

## 21. Hallazgo al implementar (para el dueño)

Los **ríos de la parte 1 (§7) recortan las cumbres** donde llueve: el
cauce en «V» sube solo `22 × |rareza|` u, y en las crestas la rareza vale
~0,66, así que en la mitad lluviosa del planeta las montañas quedan a
≤ ~12–45 u aunque la forma grande pida 190 (medido: un pico de 190 u
queda en 12,7 u). Esta fase no lo cambia (cambiaría todos los valles);
los puntos de interés se colocan sobre el suelo ya recortado, así que se
ven bien igual. Arreglarlo (que el cauce solo talle cerca del valle) es
una tarea aparte de la parte 1.

## 22. Montañas con erosión, columnas gigantes y hoyas (Aprobado, 2026-12-31)

Pedido del dueño, con un video de un mundo de Minecraft con otro generador de
terreno: «¿crees que el ruido de generación de mundo se puede parecer a esto?».

**Lo que se ve ahí:** laderas con surcos de agua que bajan de la cresta, estratos de
color, valles muy anchos entre pocas montañas grandes, y columnas de roca de pared
recta, altísimas, que asoman desde lejos.

**Lo que ya hay:** crestas filosas, estratos en lo empinado, cañones en terrazas,
agujas y continentes de mesetas (§2, §11 y §12). **Falta:**

1. **Surcos de erosión.** Ruido de rayas orientadas por la pendiente, en tres
   tamaños que se suman: cada surco baja por donde bajaría el agua y se junta con
   otro. Es una fórmula por punto, sin simular nada, así que sigue saliendo de la
   semilla y sirve para el suelo, la placa y los choques. Solo en montaña.
2. **Columnas gigantes** (punto de interés nuevo): grupos de 3 a 9, de 60 a 180 u,
   pared casi recta con grietas verticales y pie de derrumbe. En mesetas y costa.
3. **Valles más anchos** entre macizos, para que lo grande se vea.
4. **Que el cauce no recorte la montaña** (§21: un pico de 190 u queda en 12,7). Que
   talle solo cerca del valle: es lo que más altura devuelve.
5. **Hoyas con cascada** (de un segundo video): un hundimiento de 40–90 u de ancho, de
   paredes a pique, donde un río se precipita y sigue por una caverna. Se ve desde
   arriba y es una entrada natural a lo hondo. Es la misma agua de siempre.

- **Solo en mundos nuevos:** en uno empezado movería el suelo bajo las obras.
- **Presupuesto:** ≤ 0,3 µs más por muestra en montaña y nada en llano; mismos FPS.
- **Se hace junto con el primer macizo** (`vida_en_el_cielo.md`): una montaña, con
  fotos antes y después al lado del video y costo medido, para que el dueño decida.

El dueño vio las fotos y los FPS de una montaña de prueba y aprobó todo lo de arriba
(«Sí, ponlas», 2026-12-31). Está en los mundos nuevos desde la v0.26.0.

### 22.1. Surcos en las montañas de siempre (`Gullies`)

- Dos tamaños (74 y 33 u, hondura 15 y 6), en el espacio y no en un plano: sin costuras.
- La dirección sale de la rareza, el ruido que hace las crestas, con dos muestras más. La
  fuerza, de lo empinada que es la ladera en la curva de alturas: 0 por debajo de 0,34 de
  pendiente, entera en 0,85. Una loma suave queda como estaba.
- La pendiente que agregan se suma a la que decide el color: la pared del surco es roca.

### 22.2. Montañas grandes y columnas (`Massif`, `MassifPlace`)

- De 2 a 4 por mundo, a más de 5 500 u una de otra. La primera, entre 2 000 y 9 000 u del
  inicio. Cumbre de 430 a 490 u; valle ancho hasta 1 350 u del centro.
- Siete columnas cada una, de 62 a 175 u, hacia el lado más bajo de la falda.
- Se eligen **antes** que los puntos de interés, que se acomodan alrededor: ninguno pisa la
  falda (950 u) ni las columnas. En el valle sí puede haber aldeas.
- Tres tamaños de surco (165, 74 y 33 u), más chicos en las crestas y la cumbre: ahí la caída
  cambia de lado de golpe y salían aletas de roca. De cerca, roca quebrada de 19 y 7 u.

### 22.3. El río no aplasta la montaña

El cauce talla solo su valle: desde 0,07 de rareza más allá de la orilla, la ribera se empina
(900 × distancia²) y deja de mandar. Antes subía derecho y una cordillera quedaba en un llano
gris con un borde en arco.

### 22.4. Hoyas con cascada (`Sinkhole`)

- Nueve por mundo, entre 48 y 88 u de ancho y hasta 64 de hondo. La primera, en el mejor
  sitio a menos de 8 000 u del inicio, si lo hay.
- Un manantial en el borde cae en cascada a la poza del fondo. Es la misma agua de los lagos.
- **Una repisa baja en espiral** por la pared, 300° de la vuelta: se entra y se sale a pie.
- El fondo queda sobre el nivel del mar. Por ahora **no sigue por una caverna**: bajo el agua
  no se abren cuevas (`cuevas_v2.md` §15).

### 22.5. Cada mundo guarda su terreno

`PlanetConfig.Terrain`: 1, el de antes de la 0.26.0; 2, este. Va en `mundos.json` («terreno»);
si falta, es 1. Nunca cambia en un mundo empezado. En coop lo manda el anfitrión
(protocolo 4). Un cambio de relieve futuro es un terreno 3, no un retoque del 2.

**Terreno 3 (v0.29.1)**: el mismo relieve, pero la primera montaña grande se busca desde
1 150 u del inicio (antes 2 000) y el mundo empieza donde se ve (§22.7).

### 22.6. Costo

- Muestra de suelo: 2,5 µs en el inicio, igual que antes; 3,5 en la montaña grande; en las
  montañas de siempre, 0,5 a 0,9 más que antes. Elegir los sitios, 0,05 s al cargar.
- Solo los parches de una montaña grande se detallan más allá del horizonte de siempre
  (`TerrainLod`); el resto del mundo usa el de antes.
- Vistas: `--terreno 2 --foto-macizo <carpeta>`. Pruebas: `MacizoTest` (sube a pie a la cumbre,
  baja y vuelve a subir por la espiral).

### 22.7. Empezar donde se ve el mundo (2027-01-01, dueño)

«No encontré ninguna montaña alta ni ninguna cueva. No vi la nueva generación de mundo.» Se
midió en su mundo: la montaña estaba a 2 219 u, detrás de las nubes, y las bocas de cueva a
127 u o más, tapadas por el pasto. Estaba todo, pero no a la vista. Solo en mundos nuevos
(terreno 3):

- **El lugar** (`StartPlace`): a menos de 900 u del de siempre se busca una boca de cueva a la
  que se entre caminando y, cerca, un punto desde donde se vea la montaña grande y también la
  boca. Se empieza mirando hacia allá, con un claro hacia la cueva y otro hacia la montaña, para que los árboles no tapen. En 16
  semillas, la montaña queda de frente en 12. Se prefieren las praderas: en un bosque no se ve lejos.
- **Las bocas se ven**: llevan una corona de rocas grandes, con huecos para pasar
  (`SceneryPlacementLib.RimRock`). En suelo llano eran un hoyo escondido en el pasto.
- **Las nubes se abren** alrededor de la montaña (`clouds.md` §17.3).
- No se marca nada. Cargar un mundo nuevo tarda 1 a 3 s más.

Prueba: `Quejas0291Test`, cuatro semillas: montaña entre 500 y 2 000 u y de frente, y una cueva
a menos de 70 u.

## 23. Paredes de roca (2027-01-01, dueño)

«Las caras de las montañas se ven muy raras: como cortadas, como que las capas muy…». Eran tres
cosas, con tres causas:

- **Rayas verticales, como una cortina.** El color de la roca se guardaba en los vértices y una
  pared de 60 u tiene uno o dos de alto: cada columna de la malla estiraba el suyo.
- **Anillos en las cumbres.** Las capas de 6,5 y 16 u, pintadas en vértices más separados que eso.
- **Columnas cortadas planas**, como tocones.

Ahora:

- **La roca se calcula en cada píxel** (`Cliff`, `terrain.gdshader`): bloques de 2,6, 13 y 55 u,
  cada uno con su inclinación y su tono, y capas anchas torcidas. Cada tamaño se apaga antes de
  medir pocos píxeles. El vértice solo lleva el color liso de la roca del lugar. Vale para todos
  los mundos: no mueve el suelo.
- **Columnas quebradas** (`Massif.Crown`, terreno 4, solo mundos nuevos): cada bloque llega a otra
  altura, más bajos hacia el borde. Protocolo 8 en línea.
- La nieve fresca mira la normal suave: con la de cada cara salía un mosaico de triángulos.
- Costo en Debug, 1080p Alta: en la hoya de 293 a 270 FPS; frente a las columnas, de 213 a 199.
- **Paredes con manchas** (corregido, 2027-01-01): cerca del viajero la pared se hace por trozos, y todo lo
  que se decidía por «cuánto bajo el suelo» se medía en vertical. En una pared, correrse medio paso al
  costado son diez unidades «de hondo»: la cara salía a manchas de tierra y de interior de cueva, que de
  lejos parecían agujeros. Si el suelo natural pasa por esa celda y nadie la picó, es superficie.
  - Por lo mismo: las alturas de cada trozo (25 medidas) dejan de margen el desnivel entre dos vecinas si
    pasa de 2 u, y un trozo solo se da por enterrado si lo está bajo su suelo más bajo, no bajo el del centro.

## 24. Cordilleras por todo el mundo (terreno 5, 2027-01-01, pedido del dueño)

«La montaña que vi era muy chica. Tendría que ser a escala, como si viera la cordillera de Chile.»
«Como los mods de generación de terreno de Minecraft.» Y al ver la primera prueba, con una sola:
«No es [una] cordillera, sino que la generación de mundo sea como los mods de Minecraft que generan
montañas de esa envergadura.»

**Qué hace grande a una cordillera** no es solo la altura: es un muro que cruza el horizonte de
lado a lado, con un valle delante, cerros bajos al pie y nieve arriba. La montaña del §22.2 es un
cono suelto de 950 u de radio, y había de 2 a 4 en todo el planeta.

**Terreno 5** es el de los mundos nuevos (`PlanetConfig.LatestTerrain`). Los mundos ya creados
conservan el suyo. Las cordilleras reemplazan a las montañas grandes del §22.2.

- **Reparto** (`MassifPlace.Systems`): hasta 20 sistemas en tierra firme, cada uno con hasta 3
  ramales, separados entre sí y lejos del inicio. Más una cordillera entera junto al inicio
  (`MassifPlace.Chain`), de costado, a 1 900–3 000 u.
- **Cuánto cambia el mundo** (semillas 1, 42 y 2026): 41, 33 y 33 cordilleras y ramales; del 14 al 16 %
  de la tierra queda sobre 150 u, del 2,4 al 3,7 % sobre 500 u, y lo más alto pasa de 1 200 a 1 400 u
  (antes, unas 490). La tierra sigue siendo el 47–48 % del planeta.
- **Forma** (`Massif.Chain`): una espina que serpentea, se angosta hacia las puntas y cambia de ancho,
  con cumbres y portezuelos. Donde dos se cruzan se funden sin canto (`Massif.Join`).
- **Contrafuertes**: cuatro tamaños de surco (400, 176, 77 y 34 u). El grande baja por la forma lisa,
  sin crestas: con la ladera entera su rumbo giraba de golpe y salían aletas de 50 u.
- **Precordillera**: una fila de cerros de hasta 105 u a unas 990 u de la espina.
- **Valle**: hasta 3 100 u de la espina las lomas quedan a un cuarto de su alto. Sin él, la tapaban.
  Ríos, lagos y costas del valle se conservan (`Massif.Over`).
- **Nieve** en la mitad de arriba. Cuelga de la pendiente sin los surcos chicos (`At.Broad`): con la
  de cada cara salía a manchas.
- **Inicio** (`StartPlace.Wall`): de 11 rumbos hacia ella, cuántos terminan en una cumbre y no en una
  loma de cerca. Pesa más que lo demás, y se prefiere a 1 600–1 900 u.
- **Cielo**: se abre también sobre el valle (`MountainSky.Valley`).
- **A pie**: se sube a la cumbre y se cruza al otro lado sin gancho ni montura, por donde iría alguien
  que mira el cerro: unos 22 minutos al paso para subir y otros tantos para bajar (`MacizoTest`, tres semillas).
- **Costo**: colocarlas todas, 116–139 ms al cargar; muestra de suelo, 3,3–5 µs.
- **FPS** (exportado, 1080p Alta, RTX 5070, un recorrido): quieto en el inicio, 177 y 193; corriendo desde
  ahí, 150, 195, 210 y 287 por tramos de 5 s. El primer tramo es el de recién entrado (`rendimiento.md` §12.3).
- Vistas: `--terreno 5 --foto-macizo <carpeta>`. Mapa de relieve de un planeta entero, para comparar
  terrenos: `MapaDelMundoTest` con `WL_MAPA=<carpeta>`.

**El campo de visión manda en el tamaño.** En 100° (el máximo) lo lejano se ve 2,5 veces más chico
que en 50° (el de fábrica). Las vistas se revisan en los dos.

**Después**: el mar de nubes a media altura (`vida_en_el_cielo.md`).
