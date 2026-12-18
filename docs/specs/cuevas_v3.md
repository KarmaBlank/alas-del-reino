# Cuevas v3: naturales, pregeneradas y con distancia real

**Estado: Borrador** (2026-12-16). No se implementa sin el OK del dueño.
Diagnóstico y referencias: notas `cuevas_naturales/fase0_diagnostico.md`
y `referencias.md`.

## 1. Lo que pide el dueño

- «Todo el mundo se ve increíble… y luego ves una cueva que parece que un
  gusano pasó por ahí… todas las entradas desde una montaña son un
  círculo, un óvalo… tiene que verse natural.»
- «Deberían estar pregeneradas por la semilla; lo único que se guarda es
  lo que el jugador modifica con el pico o la construcción.»
- Las colisiones tienen que ser estables.

## 2. Qué cambia respecto de v2

| v2 (hoy) | v3 |
|---|---|
| Túneles = cadenas de esferas `carve` y espagueti `√(a²+b²)`: sección redonda y ancho fijo. | Galerías con **perfil**: sección de cerradura, cañón o meandro, techo plano por estrato y ancho variable. |
| Bocas = un tubo cortado por la ladera (óvalo). | **Bocas por geología**: cornisa de estrato, grieta de fractura, dolina de colapso. |
| Densidad compuesta (ruido escalado, uniones, `add` de amount 40): no es distancia. | **Campo de distancia con signo (SDF)** con gradiente de 1 (±10 %) en toda la cueva. |
| Mallas a demanda en un anillo de 24 u; 20 s para cargar una caverna. | **Precalculado por región** de la semilla (campo y malla); el mallado va por delante del viajero, con fundido. |
| Física: densidad analítica, distinta de la malla, y depende de que haya malla. | La física consulta **el mismo campo muestreado** con el que se malla, siempre disponible para la región. |

Las operaciones del jugador (picar, sumar, aplanar) no cambian: se aplican
encima del campo de la región, se guardan y se sincronizan como hoy.

## 3. La geología (etapa 1, `CaveGeology`)

Determinista por semilla y **continua en todo el planeta**. Planos fijos
por región dejaban costuras en el borde de cada región, así que la región
solo se usa para la red (§4).

- **Estratos:** rebanadas de la «altura estratigráfica»
  `h = (|p| − mar) + 32·pliegue(p)`, donde el pliegue es un ruido de onda
  900 u.
  - El borde del estrato *k* está en `4k ± 0,8` u, así que el espesor va
    de 2,4 a 5,6 u.
  - La inclinación medida queda en ≤ 12°, y en promedio es > 1,5°.
  - La dureza alterna (duro con *k* impar) y repite uno de cada ~5.
- **Fracturas:** 2–3 familias, cada una con un polo al azar y una
  separación de 8–30 u.
  - Sus planos son los círculos de ángulo constante alrededor del polo,
    que contienen la vertical del lugar en todo el planeta. Su rumbo es
    perpendicular a la dirección al polo.
  - Cada plano lleva un corrimiento propio de hasta ±0,4 s y una
    ondulación de 2,5 u (onda 220 u, medida en la esfera del mar para que
    siga vertical).
  - **En tramos** (ajuste del 2026-12-16; con planos continuos o cortados
    solo por ruido se leía una cuadrícula de calles):
    - cada plano se parte en tramos de 17–35 u;
    - cada tramo gira hasta ±13° y se corre de costado hasta ±0,12 s, en
      escalón (en échelon), solapándose un 15 % con el vecino.
  - **Una familia manda:**
    - la principal va a 8–16 u y existe en el 80 % de los tramos;
    - las otras van a 18–30 u y existen en el 35 %;
    - la principal tiene más del doble de puntos cerca de una fractura que
      cada una de las otras.
  - Donde no hay plano cerca, la distancia es 60 u (`noFracture`).
- **Costo:** 1,36 µs por punto (estrato y fractura juntos). Solo se usa
  detrás del interruptor y, en las etapas siguientes, al armar el campo
  de la región en el isolate; nada por cuadro.
- **Pruebas** (`cave_geology_test`): determinismo, espesores, dureza del
  35 al 65 %, inclinación ≤ 12°, fracturas verticales (< 1 u de corrimiento
  en 20 u de alto), cortadas (< 10 % de puntos sin ninguna cerca, 3–30 % a
  menos de 1 u), la familia principal domina y costo < 3 µs (1,3 µs solo;
  el margen es para la carga de correr todo en paralelo).
- **Foto** (`ALAS_GEOLOGIA=1`): los parches del terreno se pintan con la
  geología:
  - estrato duro claro (caliza) y blando ocre;
  - el plano entre estratos oscuro;
  - las fracturas casi negras.
  - Tomas `geologia_ladera_cerca` y `geologia_ladera_lejos` de
    `--foto-cueva` con `ALAS_FOTO_SALIDAS=1`.
  - Resultado: los estratos se leen como curvas de nivel en las lomas,
    como las bandas de las laderas calizas de las referencias. Las
    fracturas cruzan en tramos sueltos.
  - Las líneas se ven gruesas de lejos porque el parche pinta por vértice
    (~0,8–3 u). En la malla de la cueva (etapa 2 en adelante) la rejilla es
    de 0,5 u.
- **Nivel freático:** por región, como los acuíferos de v2 (etapa 3).

## 4. La red de galerías

- **El grafo:** sale de la red de v2 (de las bocas al centro, por niveles),
  pero cada arista sigue la intersección de un estrato blando con una
  fractura, para que los tramos tengan rumbo y nivel geológicos.
- **El perfil de sección** en cada punto, en coordenadas locales (lateral
  `s` y vertical `t` respecto del eje), según esté sobre o bajo el freático:
  - **Freático** (bajo el nivel): elipse ancha y aplastada (ancho de
    3–6 u, alto de 0,4–0,7 del ancho) con el techo pegado al plano del
    estrato, es decir, un techo plano.
  - **Vadoso** (sobre el nivel): un cañón (ancho de 0,8–2 u, alto de 3–8 u)
    con el eje que serpentea en el plano (onda de 6–14 u, amplitud de
    1–3 u).
  - **Cerradura:** la unión de los dos (el tubo freático arriba y el cañón
    abajo) donde el freático bajó.
- **Salas de colapso:** en los cruces de dos fracturas, el techo sube hasta
  el estrato duro siguiente (techo plano y escalonado) y el piso lleva
  **bloques de colapso**: poliedros angulosos de 1–5 u, rotados por
  semilla y apoyados sobre el piso (no esferas).
- **Pozos:** donde una fractura vertical cruza dos niveles.
- **Ruido** solo como detalle: festones de 0,2–0,5 u y una irregularidad
  de pared de hasta el 15 % del ancho (hoy 0,4 u fijos).

Todo se escribe como **SDF por primitiva**: cápsulas con perfil,
semiespacios de estrato, cajas giradas para los bloques. Se combinan con
uniones suaves acotadas (`smin` de radio ≤ 0,5 u), que conservan el
gradiente cerca de 1.

### 4.1 La galería freática (etapa 2, `PhreaticGallery`)

- **Techo:** el borde inferior del primer estrato duro que apoya sobre uno
  blando, encima del origen. Es el plano de estratificación, plano e
  inclinado con el pliegue; la galería disuelve el blando de abajo.
- **Marco:** la normal del estrato (gradiente de la altura estratigráfica)
  y dos direcciones en su plano. Lo lateral se mide en ese plano para que
  quede ⟂ a lo vertical: con lo lateral horizontal y 12° de inclinación,
  |∇| llegaba a 1,15.
- **Eje:** el rumbo de la familia principal de fracturas, con el
  serpenteo de la capa de irregularidad (§4.3): curvas de 15–40°. La
  distancia lateral es la exacta a la curva (Newton). Un eje en
  polilínea dejaba anillos en la pared, uno por cada unión.
- **Sección** (ajuste del 2026-12-16; el estadio redondo se leía como
  gota de plástico): un rectángulo con paredes verticales a ±W de costado,
  techo en el plano del estrato y piso de sedimento plano a −0,75 H.
  - H = (0,4–0,7) del ancho.
  - Ancho medio de 3 a 6 u por galería; a lo largo varía como dice §4.3.
  - Esquinas redondas (§4.3) y puntas con tapa plana.
- **Paredes en escalón (erosión diferencial):** la pared se arma en
  láminas de 1,4 ± 0,1 u.
  - Las de estratos duros se retraen ≤ 0,06 u. En los blandos, el 45 %
    son firmes (margas, ≤ 0,06 u) y el resto se retrae 0,3–0,45 u. Las
    duras quedan de repisa y bajo el techo queda una entrante.
  - Entre láminas el retroceso cambia con pendiente 0,36.
  - W = semiancho + retroceso + irregularidad, todo evaluado a la altura
    **recortada entre piso y techo**. Adentro de ese rango solo corre la
    pared de costado (|∇| = √(1 + W′²)); afuera no cambia, así que las
    aristas quedan exactas.
  - Probé un peso según el ángulo de la normal en una sección redonda, y
    variaba rápido en un radio chico: |∇| hasta 2.
- **Irregularidad:** 10 % del semiancho (era 15 %; el resto lo da la
  roca quebrada de §4.3), onda 9 u a lo largo y estirada ×5 en altura.
  - Va en coordenadas de la pared; un ruido 3D de la posición daba
    |∇| > 1,1 en el 5 % de los puntos.
  - Su pendiente vertical (~0,05) se suma a la de las láminas, y entre las
    dos quedan en ≤ 0,45.
- **Bloques caídos:** cada 4 u a lo largo, donde una fractura pasa a
  menos de 1,2 u del techo, caen 1–2 bloques.
  - Semilados de 0,15–0,45 u (el alto, la mitad), girados y tumbados por
    semilla, medio enterrados en el sedimento (centro a 0,1 del semialto
    sobre el piso).
  - Del color de la roca del techo de la que cayeron, no blancos.
  - Cada uno con una esquina cortada por un plano, para que se vea
    partido.
  - SDF: d = max(d, −caja), exacto.
- **Rugosidad y festones:** solo en el sombreado, no en el SDF; en el SDF
  romperían |∇|.
  - Dos ruidos de 0,3 y 0,12 u tuercen la normal, con una pendiente de
    relieve de ~0,2–0,3.
  - En el sedimento, un grano más suave.
  - Hoy vive en la foto (`tool/cave_photo_test.dart`). En la etapa 6 pasa
    al shader de la cueva.
- `surfaceAt` dice qué superficie es (pared, techo, sedimento, bloque),
  para pintar.
- **Números** (con la capa de §4.3):
  - |∇| entre 0,9 y 1,1 en el 99,7 % de los puntos a menos de 3 u de la
    pared (diferencias de paso 0,002 u: con 0,01 la diferencia cruza
    las aristas de las uniones y mide de menos);
  - 1,75 µs por punto (era 0,6–0,7: el Newton del eje y las facetas);
  - armar la galería, 9 ms;
  - el piso queda plano a ±0,05 u en > 97 % del eje;
  - el techo coincide con el plano del estrato a ≤ 0,05 u.
- **Pruebas:** `phreatic_gallery_test`.
- **Foto aislada:** `tool/cave_photo_test.dart`, un trazador de rayos
  sobre el SDF, sin el juego. Se corre con
  `CAVE_PHOTO_OUT=<carpeta> flutter test tool/cave_photo_test.dart`.
  Produce:
  - el corte ⟂ al eje, con los estratos y las fracturas pintados;
  - la vista de adentro a la luz de una linterna;
  - la vista mirando al techo.
- **Ajuste del pliegue:** con el pliegue medido en la esfera del mar,
  |∇h| = 1/cos(inclinación). La amplitud del pliegue bajó de 32 a 30 u:
  inclinación máxima 11,3° y media 4,3°, medidas con paso de 2 u. Con
  pasos chicos el ruido muestra saltos ínfimos que dan picos falsos.

### 4.2 Cañón y cerradura (etapa 3, `VadoseCanyon`, `KeyholeCave`)

- **Cañón:** el arroyo cortó hacia abajo el piso de la galería cuando
  bajó el agua.
  - Ancho 0,8–2 u (semiancho 0,4–1 u, ±25 % en ~12 u y ±10 % en ~4 u a
    lo largo).
  - Fondo plano de cantos a 3–6 u bajo el piso de sedimento del tubo, con
    las esquinas redondas (r 0,3 u).
    Sumando el alto del tubo, la cerradura mide 5–10 u.
  - Arriba termina 0,5 u sobre el piso del tubo, donde ya es aire.
- **Serpenteo:** dos senos sobre el eje de la galería.
  - El principal tiene onda de 6–14 u y amplitud de 1–2,2 u; el segundo
    es 1,6–2,4 veces más corto y del 15 al 30 % de alto.
  - Arriba el cañón ya serpentea dentro del ancho del tubo; el resto de
    la amplitud crece con la profundidad, con pendiente 0,2.
  - **Migra** con la profundidad (0,06 u a lo largo por u de bajada):
    cada nivel está corrido respecto del de arriba, como las curvas
    encajadas.
- **Distancia de costado exacta:** Newton sobre la curva de cada nivel, 6
  pasos como máximo. Con esta curvatura (radio de hasta 1,2 u) la de
  primer orden no alcanza.
- **Paredes:**
  - Las mismas láminas en escalón que la galería, al 60 %, recortadas
    entre fondo y techo.
  - Irregularidad del 8 % del semiancho, estirada ×12 en altura.
  - La pendiente vertical total (migración, crecimiento, láminas e
    irregularidad) queda en ≤ 0,45.
- **Cerradura:** la unión exacta (min) del tubo y el cañón.
  - Los bloques caídos que quedarían sobre el cañón se sacan; en la etapa
    4 caen al fondo.
  - El labio (donde el cañón corta el piso del tubo) se redondea con
    r 0,4 u de forma exacta (§4.3). Una unión suave (smin) bajaba |∇| al
    95 %.
- **Números** (con la capa de §4.3):
  - |∇| entre 0,9 y 1,1 en el 99,6 %;
  - 3,7 µs por punto (Newton del cañón y de la galería, que se calcula
    una vez y se comparte, y las facetas);
  - armar la cerradura, 3 ms.
  - Para la etapa 6: con este costo, una región se tiene que evaluar solo
    cerca de las galerías (caja de cada una), no en toda la rejilla.
- **Pruebas:** `vadose_canyon_test`.
  - Medidas del spec.
  - El cañón abre el piso del tubo y baja hasta el fondo en todo el
    largo.
  - Ancho del aire a media altura de 0,6 a 2,6 u.
  - Serpentea (el fondo va de lado a lado ≥ 2 u) y migra (corrimiento
    medio entre arriba y abajo > 0,1 u).
  - |∇| y costo.
- **Fotos** (`tool/cave_photo_test.dart`):
  - `cerradura_corte` y `cerradura_corte_b`: dos cortes, que muestran la
    ranura corrida;
  - `cerradura_desde_arriba`: desde el tubo mirando al cañón;
  - `canon_adentro`: cerca del fondo.
- La pendiente de las láminas de la galería bajó de 0,4 a 0,36, para dejar
  margen a la unión.

### 4.3 La capa de irregularidad común (`cave_shaping.dart`)

Ajuste del 2026-12-16: la galería se leía como pasillo de metro (recta,
de ancho constante, paredes a plomo). Estas piezas las usan el tubo, el
cañón y, desde la etapa 4, las salas. Todas son SDF exactos o casi; se
probó cada una contra |∇| ∈ [0,9; 1,1] en el 99 %.

- **Eje con curvas (`Meander`):** suma de senos de costado sobre el
  rumbo.
  - Una curva larga (onda 50–65 u, amplitud 2,2–3 u) y otra corta (onda
    18–26 u, amplitud 0,6–1 u). Medido en la semilla 42: giros de 26, 38,
    29 y 36° (y uno de 5°) entre extremos separados 8–16 u. La prueba pide
    ≥ 60 % de giros de 15° o más y ninguno de más de 45°.
  - Desde el eje no se ve más de 25 u: en ≥ 80 % de los puntos, el rayo
    a lo largo de la tangente choca con la pared antes de 25 u.
  - Distancia exacta a la curva por Newton (6 pasos, paso ≤ 1,5 u). La de
    primer orden no alcanza con esta curvatura.
- **Ancho en dos escalas:**
  - Escala larga: ±20 % del ancho medio, onda 16 u (más rápido rompe el
    SDF: |∇| = √(1 + W′²)).
  - Escala corta: las celdas de roca quebrada que se retraen o
    sobresalen (abajo).
  - Medido a media altura en el tubo de la semilla 42: p5 4,65 u, mediana
    5,9 u, p95 7,7 u.
- **Corrimiento por lámina:** cada lámina de la pared se corre además
  hasta ±0,12 u con un ruido propio a lo largo del eje (onda 7 u), así la
  pared no queda a plomo y cada repisa ondula distinto.
- **Esquinas:** la sección es un rectángulo redondeado exacto
  (`roundRect`): r 0,3–0,4 u techo-pared y 0,35–0,5 u piso-pared; en el
  fondo del cañón, 0,3 u. Las facetas rompen la curva.
- **Labio de la cerradura:** redondeado exacto, r 0,4 u. La roca del
  labio es un cuarto de plano; se le redondea la arista y el pedacito que
  se saca (dentro del cuadrado r × r, fuera de la roca redondeada) se une
  al aire. Es exacto donde las superficies son ⟂, que es el caso del
  labio.
- **Roca quebrada (`FacetRock`):** sin ella, componer primitivas
  redondeadas daba formas de CSG (plástico, almohadones, botella); a la
  roca le faltaba detalle quebrado en varias escalas.
  - Hay dos escalas de celdas de Voronoi: 2,5 u y 0,8 u.
  - Cada celda cuyo centro (corrido ±15 %) queda a menos de 0,3 celdas
    de una pared (no del piso de sedimento, el techo ni un bloque) define
    un plano de fractura. La normal es la de la pared (de diferencias del
    SDF de base) girada hasta 25°, primero hacia el plano del estrato o
    el polo de una familia de diaclasas y después un poco al azar.
  - Esa celda da una losa convexa: el plano del frente y dos pares de
    planos de costado, todo como max de planos (1-Lipschitz, |∇| = 1).
    - Semilados de 0,5–0,65 celdas: las losas vecinas se pisan y sus
      planos se cortan en aristas, como roca partida. Con 0,3–0,45 quedaban
      como baldosas sueltas pegadas a la pared.
    - Losa de roca: el frente sobresale 0,05–0,18 celdas y se compone con
      max.
    - Hueco: el fondo se mete 0,15–0,45 celdas y se compone con min. Se
      retrae el 45 % de las celdas grandes y el 20 % de las chicas; de ahí
      salen los nichos y entrantes.
  - Cada punto mira las 2 × 2 × 2 celdas cuyos centros lo rodean, por
    escala; más lejos de la pared que 1,2 celdas no mira esa escala. Las
    celdas se arman una vez y se guardan.
- **Techo:** solo la escala grande, con giro ≤ 8° hacia el estrato y
  frente de 0–0,06 celdas, así sigue leyéndose plano pero no como una
  lámina lisa. Junto a una diaclasa (a < 1,2 u), el 60 % de esas celdas
  es un bloque desprendido: un hueco de 0,15–0,3 celdas de hondo. En el
  tubo, el 95 % del techo queda a ≤ 0,3 u del plano del estrato.
- **Cañón** (en la malla quedaba demasiado quebrado; lo angosto lo
  cerraba):
  - Solo la escala grande, con giro ≤ 12°.
  - Las losas quedan 0,1 celdas detrás de la pared y el 60 % son
    huecos.
  - Lo mismo vale para el labio y lo que queda a menos de 1,8 u de la
    ranura.
- **Tope de cada losa:** una losa solo pone roca hasta lo que sobresale
  por diseño (frente + semilado · tan giro, ≤ 0,6 u; en el cañón,
  ≤ 0,12 u). Se calcula como min(−losa, d + tope), que sigue siendo
  1-Lipschitz. Sin el tope, una losa de un borde convexo tapaba la
  ranura del cañón entera.
- **Nada de roca suelta en el aire** (en el juego serían piedras
  flotantes). Se arregla en origen, no con un filtro de islas en la
  malla:
  - Primero los huecos y después las losas de roca, con el tope medido
    sobre la pared de base: roca = max(ahuecada, min(−losa, base + tope)).
    Al revés, un hueco cortaba una losa y le dejaba astillas sueltas.
  - Un hueco va solo donde hay roca maciza (≥ 0,15 u adentro) detrás, a
    media celda: en la escala grande, las 4 esquinas y el medio de su cara
    de atrás; en la chica (huecos ≤ 0,36 u), el medio. Si no, atravesaba
    una aleta delgada y le dejaba un pedazo suelto.
  - Una losa de roca llega hasta tocar la pared de base bajo sus 4
    esquinas (hasta 1 celda de hondo), y su tope se mide también contra
    su propia pared (detalles en §5.1).
  - Costo: un ~10 % más (medido contra la versión anterior en la misma
    máquina).
- **Sacados** (se leían blandos): la media caña del techo, que parecía
  una sábana colgada; los contrafuertes y nichos de cajas redondeadas,
  que parecían cojines de sillón.
- **Bloques:** del color de la roca del techo y medio enterrados (§4.1).
- **Números con facetas:**
  - |∇| entre 0,9 y 1,1: 99,7 % en el tubo y 99,6 % en la cerradura;
  - 1,75 µs por punto el tubo y 3,7 µs la cerradura (la prueba de costo
    falla si corre junto con un render: medir solo).
- **La malla:** el trazador también tira rayos contra la malla de picado
  como en el juego (surface nets sobre una rejilla de 0,5 u, caras
  planas), además de contra el SDF exacto. El dueño ve la malla, así que
  se juzga con la malla (`malla_*.png`).
- **Fotos:** `etapa_irregular/` (primera versión, con cajas redondeadas) y
  `etapa_facetas/` (roca quebrada, con las vistas de malla).

### 4.4 La sala de colapso (etapa 4, `CollapseRoom`, `CollapseCave`)

- **Dónde:** el primer cruce, desde un punto por semilla, de una diaclasa
  de otra familia (no la principal) con el techo del tubo, a ≥ 14 u de
  las puntas y con ≥ 25° respecto del rumbo.
- **Planta:** un paralelogramo entre dos pares de planos verticales.
  - Un par es de la galería: el ancho del tubo más 2,5–5 u de cada lado.
  - El otro es de la familia que cruza: 4–7 u de cada lado.
  - Cada lado tiene un ±20 % propio.
- **Techo escalonado:**
  - 1 o 2 escalones (60 % dos). Cada uno es un prisma con techo en el
    borde inferior de un estrato más arriba (`ceilingLayer + 1 + k`),
    plano.
  - Cada escalón entra 1,2–2,5 u por lado respecto del de abajo.
  - Semilla 42: techos a 3,0 y 8,3 u sobre el techo del tubo.
- **Piso:** el del tubo, con un cono de derrubios bajo el escalón alto.
  - Pendiente ≤ 0,45 y 1–2,5 u de alto.
  - Su SDF es max(plano del piso, cono / √(1 + pendiente²)), continuo en
    el borde.
- **Bloques de colapso:** poliedros angulosos de 1–5 u.
  - Losas del techo caído: más anchas que altas (alto 35–70 % del
    lado).
  - Una caja con tres esquinas de arriba cortadas por planos al 55–80 %
    del semidiagonal: max de planos. Nunca una de abajo, que le sacaba la
    parte hundida y lo dejaba flotando.
  - Girados y tumbados hasta ±17° por semilla, apoyados y hundidos un 40 %
    en el cono.
  - Uno por lugar (no se encajan), el 60 % bajo el escalón alto.
  - Uno cada ~9 u² de planta, entre 8 y 28.
- **Composición:** tubo ∪ sala (min exacto); el cono como roca también
  donde pasa el tubo (si no, el tubo lo dejaba hueco y los bloques
  colgaban sobre el vacío); los bloques de colapso, max con −bloque; después las facetas de §4.3. Las paredes de la sala llevan
  facetas de pared, sus techos las suaves y el cono, ninguna. Los bloques
  caídos del tubo que quedarían dentro de la sala se sacan.
- **Números** (semilla 42):
  - 2 escalones, 15 bloques;
  - |∇| entre 0,9 y 1,1 en el 99,4 % cerca de las paredes;
  - 0 celdas de roca suelta (antes del arreglo, 150 de 0,25 u: 2,3 u³);
  - 2,5–3,5 µs por punto en la caja de la sala (con la máquina cargada);
  - armar, 8–9 ms.
- **Pruebas** (`collapse_room_test`):
  - cruce de diaclasas a ≥ 25°;
  - techos en bordes de estrato y cada escalón más alto y más angosto;
  - el aire llega al techo del escalón alto (± 0,05 sin facetas);
  - sala de más de 6 u de alto;
  - bloques de 1–5 u, apoyados y medio hundidos, con al menos 2 de ≥ 2 u;
  - ninguna roca aislada: en una rejilla de 0,25 u sobre la caja de la
    sala, toda la roca llega al borde de la caja (relleno por inundación,
    26 vecinos: una astilla unida por una arista más fina que la rejilla
    sigue pegada);
  - |∇| y costo.
- **Fotos** (`etapa4/`, y `etapa4b/` sin roca suelta; juzgar en
  `malla_*`):
  - `sala_desde_tubo`, `sala_techo` y `sala_corte`;
  - la luz de relleno en el medio de la sala hace de las luces del juego.
- **Sin hacer todavía:** apilar bloques unos sobre otros con reposo
  físico. Hoy cada uno se apoya en el cono.

## 5. Bocas

Cada galería que llega al suelo natural elige su boca según dónde corta:

| Dónde | Boca | Forma |
|---|---|---|
| Ladera de más de 35° o acantilado | **Cornisa** | El techo es el estrato duro, que sobresale de 1 a 3 u. La boca es ancha y baja (ancho 2–4 × alto), con un talud de bloques al pie. |
| Ladera en la línea de una fractura | **Grieta** | Una ranura vertical de 0,8–2 u de ancho que sigue el plano de fractura hacia arriba y se cierra arriba con bordes rectos. |
| Terreno llano sobre una sala | **Dolina** | El techo hundido: un pozo de paredes casi verticales, con borde irregular dado por las fracturas, cono de bloques al fondo y vegetación en el borde. |

- Las entradas de ruido de v2 (§13.7) pasan a ser dolinas o cornisas
  según el lugar.
- Las rampas de salida de v2 (§4.1) se vuelven innecesarias donde el talud
  de bloques o la cornisa ya dan subida. Se mantienen donde la boca es un
  pozo.

### 5.1 Cómo se hizo (etapa 5, `CaveMouth`)

- **Qué boca** (`CaveMouth.choose`): llano (< 15°) sobre una sala,
  dolina; ladera de ≥ 35°, cornisa; ladera más suave en la línea de una
  fractura, grieta; el resto de las laderas, cornisa.
- **El suelo** de la foto aislada es local y sintético (un plano o un
  acantilado). En la etapa 6 lo da el terreno del planeta. Afuera la
  superficie es `GallerySurface.ground` y no se faceta.
- **Cornisa** (`CaveMouth.ledge`), en la punta del tubo:
  - Acantilado de 60–80°, de una meseta a 2–5 u sobre la cornisa hasta un
    valle a 2,5–5 u bajo el piso de la boca.
  - La cornisa es el estrato duro del techo, todo su espesor, y sobresale
    1–3 u de la cara (±25 % a lo largo, por ruido de 7 u).
  - Bajo ella, la capa blanda está comida 0,3–0,8 u en todo el
    acantilado y 1–2,5 u en la boca. La boca mide 2,2–4 × su alto (del
    piso del tubo al techo).
  - Un talud de derrubios (cono de 35°) contra el pie llega hasta 0,4 u
    bajo el labio: da subida, no hace falta rampa. Encima, 5–8 losas
    caídas de la cornisa (0,6–2,4 u, `CollapseBlock.tumbled`), hundidas
    la mitad.
- **Grieta** (`CaveMouth.crack`):
  - El plano: la fractura de la familia principal que pasa a menos de
    0,3 anchos del eje, buscando desde 6 u antes de la punta hacia
    adentro. La normal es la real del tramo (el gradiente de la
    distancia a la fractura), no el polo: los tramos giran hasta 13° y
    la traza puede ir hasta ~35° del tubo.
  - El tubo termina en un corte plano ⟂ al eje. Con la coordenada a lo
    largo de la curva, |∇| llegaba a 1,5 en las curvas.
  - La ranura es una cuña sobre el plano: 0,8–2 u al piso, con paredes
    que se juntan a 4–8 u, o antes en el borde de un estrato (dintel).
    Bordes rectos. Empieza 4 u adentro del tubo; sus paredes llevan las
    facetas del cañón, para no cerrarla.
  - La ladera, de 30–45°, cae a lo largo de la traza: la grieta sale
    derecho por la pendiente.
  - Donde sale la ranura hay un resalte de roca de 75°, 1 u más alto que
    ella y a ≥ 1,5 u sobre el techo del tubo. Sin él, en una ladera
    pareja la cuña salía como una zanja larga cuesta arriba, no como una
    grieta.
  - La ranura cruza 2,5–4,5 u de roca, más si la traza va cruzada al
    tubo, para que la punta del tubo no asome.
- **Dolina** (`CaveMouth.sinkhole`), sobre la sala de colapso de §4.4:
  - Suelo llano 2,5–5 u sobre el techo del escalón alto.
  - El pozo es un prisma por estrato, desde ese techo hasta el cielo,
    con la planta del escalón corrida por lado y por estrato. Los duros
    entran 0,2–0,7 u y sobresalen; los blandos salen hasta 0,4 u,
    comidos. Por eso el borde es quebrado y las paredes casi verticales.
  - Al fondo, el cono y los bloques de la sala.
  - **Puentes:** en cada borde entre dos prismas, y entre la sala y el
    primero, va un prisma con la intersección de sus plantas, ±1,4 u. No
    saca roca, pero sin él el min daba en pleno aire la distancia a la
    cara de adentro (el techo viejo de la sala, −0,4 u). Las facetas
    ponían ahí una lámina suelta.
  - `pit` da la planta por estrato, para la vegetación del borde (sin
    hacer).
- **Afuera, estilo Wind Waker** (nota del 2026-12-16; el juego toma Wind
  Waker HD como referencia):
  - Las caras de afuera (el acantilado y la cornisa, el resalte de la
    grieta, el pozo de la dolina) llevan solo la escala grande de facetas
    (2,5 u), con 15 % de huecos (`FacetKind.outdoor`).
  - Con las dos escalas, se veían cientos de astillas oscuras chicas;
    ahora se leen las capas y las losas grandes.
  - «Afuera» = una pared o techo a más de 0,5 u del tubo o la sala. Adentro
    queda igual. Las paredes de la ranura siguen con las facetas del
    cañón.
  - Foto: `bocas_estilo_ww.png` (antes | después, en malla).
- **Ninguna losa sobre el suelo llano:** después de las facetas se corta
  de nuevo con el suelo (el de la dolina y la meseta de la cornisa).
  Antes, el borde del pozo quedaba con losas blancas de hasta 0,6 u
  paradas sobre el pasto.
- **Nada suelto en el aire** (en todas las cuevas, §4.3):
  - Una losa de roca llega hasta tocar la pared de base bajo sus 4
    esquinas (hasta 1 celda de hondo). Antes medía 0,3 celdas y, sobre un
    pozo del piso, quedaba como lámina suelta.
  - Su tope se mide también contra su propia pared: una losa girada cuelga
    hasta 0,75 u en una punta, y esa punta quedaba suelta cerca de otra
    superficie.
- **Números** (semilla 42):

  | Boca | Datos | Roca suelta | \|∇\| en rango | Costo por punto |
  |---|---|---|---|---|
  | Cornisa | cara de 74°, sobresale 2,7 u, boca 6,1 × 2,5 u (2,4), talud a 1,1 u del labio, 5 losas | 0 | 99,7 % | 2,1 µs |
  | Grieta | 1,6 u al piso, cierra a 5,6 u, ladera de 40° con resalte, 5,6 u de roca | 0 | 99,7 % | 2,0 µs |
  | Dolina | 3 estratos, 4,5 u de techo | 0 | 99,6 % | 2,8 µs |

  Armar cuesta 3 ms la cornisa y la grieta, y 7 ms la dolina (con su
  sala).
- **Pruebas** (`cave_mouth_test`):
  - qué boca elige;
  - cornisa: 1–3 u de salida, boca de 2–4 × su alto, talud a < 1,6 u del
    labio;
  - grieta: 0,8–2 u, cerrada arriba, sin tramos tapados entre el tubo y
    la ladera;
  - dolina: aire del cielo hasta la sala, borde quebrado;
  - en las tres: cero roca suelta (inundación como en la sala), |∇| y
    costo.
- **Fotos** (`etapa5/`, `CAVE_PHOTO_ONLY=bocas`; juzgar en `malla_*`):
  - `cornisa_afuera` (de lejos: desde el valle, la boca se ve como el
    techo del alero; el talud la tapa de cerca), `cornisa_talud`,
    `cornisa_adentro` y `cornisa_perfil`;
  - `grieta_afuera` y `grieta_adentro`;
  - `dolina_borde` y `dolina_desde_abajo`;
  - con sol (sombra suave en el SDF, dura en la malla) y luz de cielo,
    tapada adentro con un rayo al cielo (si no, la cueva se veía gris
    desde afuera);
  - lo que queda fuera de la caja de la malla sale del SDF.
- **Sin hacer todavía:**
  - comparar con fotos reales: bajar referencias pide permiso;
  - la vegetación del borde de la dolina (Árboles);
  - las entradas de ruido de v2 → dolina o cornisa, en la etapa 6.

### 5.2 Bocas sobre el terreno real (paso 3 de §6.1, `CaveRamp`)

Las bocas de §5.1 traen su propio suelo (un plano o un acantilado), que no
calza con el del planeta. Para entrar a la red en el juego, por ahora,
una **bajada**:

- **La forma:** un pasillo recto de 35° que sube desde una galería del
  nivel de arriba hasta pasar 3 u el suelo.
  - Cápsula de radio 1,9 u cortada por un piso plano de sedimento a 1,1 u
    bajo el eje: 3 u de alto, ~3 u de ancho en el piso. Pasa el viajero
    con su montura.
  - Encima, las facetas del cañón (solo la escala grande, como los
    pozos: sin astillas).
  - El SDF de base es exacto (1-Lipschitz).
- **Dónde** (`CaveNetwork._addMouths`): en cada galería del nivel de
  arriba se prueba desde las dos puntas, siguiendo la galería, y desde 4
  puntos de su largo hacia cada costado. Gana la bajada más corta.
- **El arranque, sin escalón** (visto con el caminante de §7):
  - empieza a subir en la pared de la galería, no en su medio. Desde el
    medio, a la pared llegaba 1,5–3 u más alta que el piso;
  - si bajo el arranque hay piso más hondo (el cañón de una cerradura,
    otra galería), empieza atrás y abajo hasta él (hasta 6 u).
- **Reglas:**
  - a lo sumo 2 bocas por región, separadas ≥ 60 u;
  - hasta 70 u de largo;
  - el suelo ≥ 8 u sobre el mar en la boca (ni costa ni agua);
  - nunca pasa bajo el agua;
  - el tramo que sube del techo v3 (9 u) al suelo cabe en el disco de la
    boca (≤ 30 u de punta a punta);
  - el sitio queda a ≥ 14 u del borde de su región: quien busca bocas
    cerca de un punto mira solo su región.
- **Con el juego:** el sitio de cada boca (en la esfera del mar) es una
  «entrada» como las de v2 (`CaveField.entrancesNear`). Con eso sirve lo
  de v2:
  - el techo de las cuevas sube sobre el suelo en un disco de 18 u
    (`CaveWorldV3.mouthRadius`, contra 11 u en v2);
  - las ventanas del picado marcan sus secciones;
  - el terreno la pinta oscura de lejos.
  - Las rampas en hélice de v2 (§4.1) no van: la bajada ya se camina.
- **Nada flotando sobre el hoyo** (pedido del dueño, 2026-12-17: en v2
  quedaban pasto, flores, matas y árboles en el aire sobre las bocas):
  - `CaveField.openAt(x, y, z, suelo)` dice si la cueva abrió la
    superficie en esa columna: aire a 0,15, 0,5 o 1 u bajo el suelo
    natural.
  - Lejos de toda boca sale enseguida (`entrancesNear`); junto a una,
    mira el campo.
  - Es pura y determinista por semilla, sin lo picado. Sirve en v2 y en
    v3, en el isolate de la vegetación y en el hilo del juego.
  - Para afuera del picado, `caveSurfaceOf(config).openAt(x, y, z,
    suelo)` (`data/cave_v3_switch.dart`, `CaveSurface`) mira el campo y
    también las operaciones de las cuevas de picar (§16 de `picar.md`):
    los barrancos, las bocas grandes y las bajadas. Las fotos del dueño
    eran de esos barrancos.
    - Las operaciones de la región del punto y de sus 8 vecinas se arman
      la primera vez que se pregunta allí (un barranco cruza el borde).
      Quedan en un índice de celdas de 4 u, con solo las que tocan la
      franja de la superficie.
    - Lejos de todo: una búsqueda en el índice y la de las bocas.
    - Armar el índice de una región nueva cuesta ~1 s (9 cuevas de
      picar): va en el isolate de la vegetación, nunca en el hilo del
      juego.
  - La vegetación la usa para no poner pasto, flores, matas, rocas ni
    árboles sobre el hoyo (Árboles).
  - Medido (`cave_open_test.dart`, 6 regiones de la semilla 42):
    - las 9 bocas tienen su hoyo;
    - coincide con el campo exacto en el 99,91 % de 40 617 puntos
      alrededor de ellas;
    - 0 abiertos lejos de las bocas;
    - 1,2 µs por consulta lejos de las bocas (con el índice armado).
  - Barrancos (el mismo test, los de las primeras 6 regiones que tienen
    uno): los 6 tienen su hoyo; coincide con la densidad del mallador
    (todas las operaciones de la región, sin índice) en el 99,38 % de
    11 425 puntos; 0 abiertos de más a 60 u.
- **Medido en 60 regiones de la semilla 42** (2026-12-17):
  - hay boca en 21 regiones, 33 bocas, de 9 a 68 u de largo;
  - casi todo lo que no sale es agua o costa: el 59 % del planeta es
    agua y la mediana de la tierra está a 9 u sobre el mar;
  - en las 33, el eje es aire de punta a punta en la densidad completa
    (suelo y campo, lo que lee la física);
  - armar la red con el terreno real: mediana 23 ms (20 sin bocas), p90
    61 ms.
- **Falta:** la cornisa, la grieta y la dolina de §5.1 sobre el terreno
  real, eligiendo por la pendiente (§5).

## 6. Pregenerado y barato

- **Campo por región:** un SDF muestreado en una rejilla de 0,5 u solo
  donde hay cueva (lo demás es «roca», sin memoria). Se arma en un isolate
  al entrar la región en un radio de 250 u, en el orden en que el viajero
  se acerca.
  - Meta: armar una región en < 400 ms en el isolate.
  - Memoria: < 8 MB por región, cuantizado a int8 (±2 u en 1/64 u).
- **Malla:** de ese campo, por trozos y con LOD (entera < 40 u, media
  < 120 u, cuarta < 250 u). **Fundido** entre niveles y al aparecer, como
  el resto del mundo. Nada aparece de golpe.
- **Lo guardado:** solo las ediciones del jugador, como hoy. Al editar se
  remuestrea el campo del trozo y se remalla.
- **Metas medidas** contra v2, con la misma prueba `--foto-cueva`:
  - cargar la caverna: de 20 s a **< 3 s**;
  - caminando por la caverna: p99 ≤ 21 ms (igual o mejor) y draws ≤ 200
    (hoy 175–179 de picado en la caverna con pilares);
  - por la superficie: p99 ≤ 27 ms (lo de antes de las salidas);
  - cero «sección sin malla» bajo los pies en una corrida de vuelo bajo
    tierra a 25 u/s.

### 6.1 Plan de la etapa 6 (2026-12-16)

Medido en las etapas 2–5: el campo cuesta 2–3 µs por punto. Una región
de v2 (~400 u de lado y 70 u de alto) a 0,5 u tiene ~90 millones de
celdas: llenarla entera tarda minutos, no 400 ms. Por eso:

- **Banda angosta:** se guardan solo las celdas a < 1,5 u de la pared
  (lo demás es «aire lejos» o «roca lejos», sin memoria), en ladrillos
  de 8³ celdas (4 u), int8 en 1/64 u.
- **De grueso a fino:** primero una rejilla de 4 u con el campo base
  (sin facetas, más barato); solo se rellenan los ladrillos donde
  |d| < diagonal del ladrillo.
- **Por trozo, por delante:** se arman los ladrillos de los trozos de
  32 u en el orden en que se acerca el viajero (no la región entera de
  una vez), en el isolate. Meta: un trozo de 32 u con cueva en
  < 150 ms, y la red de la región (el grafo y sus piezas, sin muestrear)
  en < 30 ms.
- **La red (`CaveNetwork`):** por región, galerías freáticas y
  cerraduras en 2–3 niveles (techos de estrato duro a 14–80 u bajo el
  suelo), con rumbo por las familias de fractura; salas de colapso en los
  cruces; bocas donde una galería llega a la ladera (§5.1, regla de
  `CaveMouth.choose`). Para consultar el campo, cada pieza tiene su caja
  y se buscan las piezas por celda (sin recorrer todas).
- **Orden de trabajo:**
  1. la red y su foto desde arriba (offline);
  2. el campo por ladrillos, con su costo y memoria medidos;
  3. el interruptor `ALAS_CUEVAS_V3=1`: el mallador y la física leen el
     campo (§7);
  4. la medición contra v2 con `--foto-cueva`.

**Paso 1, la red (`CaveNetwork`, hecho):**

- Por región:
  - 2 niveles, o 3 en el 35 % de las regiones; techos a 24, 42 y 60 u
    (±4) bajo el suelo del centro, con la misma altura estratigráfica en
    toda la región.
  - En cada nivel, 2–3 galerías paralelas a la familia principal, a
    70–120 u entre sí.
  - Y 1–2 cruzadas por la familia más abierta (≥ 55°; si no hay, la
    principal girada 60–90°), cada una girada ±12°.
- Las paralelas se centran donde las cortan las cruzadas y siguen 8–58 u
  pasado el último cruce, a veces en T: no se lee una cuadrícula.
- El tipo, por galería: la principal es sala (25 %), cerradura (25 %) o
  freática; la cruzada, cerradura (30 %) o freática.
- La hondura: el techo queda a 12–80 u bajo el suelo. Si un extremo se
  sale, la galería se acorta desde ese lado; si queda en menos de 40 u,
  se saca.
- La consulta (`evaluate`):
  - El alcance de cada pieza es un eje con su serpenteo (un punto cada
    8 u), engordado de costado, arriba y abajo según su tipo (más el
    cañón de la cerradura y una esfera de 18 u en la sala).
  - Por ladrillo se guardan las piezas y los tramos del eje cercanos, y
    se evalúa de la más cercana a la más lejana: la propia pieza descarta
    a las demás.
- Medido en 6 regiones con el suelo sintético de la foto:
  - 6–14 piezas por región; armar la red 1–4 ms.
  - Cada nivel queda unido en un solo grupo (grupos = niveles).
  - Consulta, por ladrillos: ~6 µs por punto en un cruce y ~2 µs a lo
    largo de una sola galería.
- Foto: `etapa6/red_regiones.png` (planta de 480 u, un color por nivel).
- **Pozos (`CaveShaft`):**
  - Dónde: entre cada par de niveles, donde una galería de abajo pasa a
    ≤ 3 u en planta de una de arriba. Hasta 2 por par, a ≥ 40 u entre
    sí.
  - Del techo de abajo (0,5 u adentro del aire) al aire de arriba (1 u
    bajo su techo).
  - La planta es un paralelogramo con los lados en los planos de las dos
    familias de fractura, de 1–1,8 u de semilado.
  - Por estrato, como el pozo de la dolina: los duros entran hasta 0,5 u,
    los blandos salen hasta 0,4 u, y nunca queda más angosto que 0,8 u.
    Lleva puentes entre bandas.
  - Facetas del cañón: es angosto como la ranura de la grieta.
  - Medido: las 6 regiones quedan unidas en un solo grupo. 4 pozos de
    21–24 u de alto, con 0 celdas de roca suelta y |∇| en rango
    99,3–99,4 %.
  - **Con su bajada entre niveles** (2026-12-17): un pozo no se sube
    caminando, y en 59 regiones solo 20 de 123 niveles tenían bajada
    propia a la superficie. Caer por un pozo te dejaba abajo sin salida.
    Ahora, junto a los pozos de cada par de niveles va una bajada recta
    de 35° (`CaveRamp`, la de las bocas) del piso de abajo al de arriba
    (`CaveNetwork._levelRamp`).
    - Sale **de costado**, desde la pared de la galería de abajo (girada
      hasta 60°), o por una de sus puntas. Una que siguiera a lo largo de
      la galería tendría aire bajo su piso (el de la galería) y quedaba
      como una ranura en el techo, a 4 u sobre los pies.
    - Arriba llega al piso de la otra galería, a ≤ 30 % del ancho de su
      eje y lejos de sus puntas. De las que entran, va la que arranca
      más cerca del pozo.
    - Si no entra ninguna (ni por el pozo ni por otro par de galerías de
      esos niveles), **los pozos de ese par no van**: un pozo sin bajada
      es una trampa. En 59 regiones se cae 1 pozo de 108.
    - Medido: los 58 pares de niveles con pozo tienen su bajada. Armar
      la red cuesta lo mismo que antes (en la peor región, 48–58 ms con y
      sin las bajadas). El campo de un trozo, igual (74 / 135 / 16 ms).
- **Facetas (arreglo en origen, 2026-12-16):** una losa de la escala
  chica cuyo centro cae adentro de un hueco de la escala grande no va.
  - Se apoyaba en la pared que el hueco se comió y quedaba como una aleta
    suelta: 18 celdas en una galería freática de la red.
  - Va entera o nada: cortarla en el borde del hueco dejaba astillas.
  - Después del arreglo: 0 celdas sueltas en la sala, en las tres bocas
    y en los pozos.
- **Las bocas sobre el terreno real:** una bajada por ahora (§5.2).

**Paso 2, el campo por ladrillos (`CaveChunkField`, hecho):**

- Trozo de 32 u en ejes del mundo, con ladrillos de 8³ nodos cada 0,5 u.
- De grueso a fino, en cuatro pasadas:
  1. El centro de cada ladrillo dice si es todo roca, todo aire o con
     pared (cota de |∇| 1,25).
  2. Un ladrillo con pared se parte en 8 subladrillos de 4³ nodos.
  3. Cada subladrillo cerca de la pared se parte en 8 grupos de 2³.
  4. Solo los grupos cerca de la pared se evalúan nodo a nodo. Un
     subladrillo o grupo lejos guarda en cada nodo una cota segura desde
     su centro, a ≥ 0,65 u de la pared: así ningún paso de 0,5 u con
     cambio de signo toca un nodo acotado.
- **Margen de las facetas.** Cada punto mira solo las 2 × 2 × 2 celdas
  que lo rodean (§4.3). Por eso, en la roca detrás de un hueco de
  faceta, un punto que no ve esa celda da hasta 1,9 u de más
  (`FacetRock.maxRecessDrop`), y en el aire una losa que no ve sale hasta
  0,6 u (`maxSlabRise`). Toda cota desde un centro descuenta eso del lado
  que toca. Sin el margen, 1 nodo de 625 000 quedaba del lado malo y
  7700 pasados (hasta 1,97 u). Con el margen: 0 del lado malo y 3–6
  pasados apenas por encima de 0,45 u.
- Se guarda en int8 a 1/64 u (tope ±2 u), con la superficie por nodo.
  `sample` interpola trilineal.
- Medido en tres trozos sobre una cruzada, el 2026-12-17 (en frío: las
  losas se arman en el trozo; el mínimo de 4 corridas, con la máquina
  quieta):

  | | Tiempo | Ladrillos con pared | Memoria |
  |---|---|---|---|
  | El peor (en un cruce de dos cruzadas) | 142 ms (una corrida suelta: 142–159) | 116 | 119 KB |
  | El del medio | 35 ms | 68 | 71 KB |
  | El mejor | 18 ms | 41 | 44 KB |

  - Antes: 203 ms el peor. Lo que lo bajó:
    1. el tercer nivel de grupos (158 → 134 ms sin el margen);
    2. la cota de cada punto mira solo los tramos del eje que tocan su
       ladrillo (`CaveNetwork.narrow`), no los del trozo;
    3. la cerradura no evalúa el cañón donde el punto está tan arriba
       del piso del tubo que el cañón no puede ganar;
    4. el Newton del cañón arranca desde el punto del tubo;
    5. la clave de las celdas de faceta entra en un entero chico (con 64
       bits la VM la guardaba en caja: las facetas costaban el doble).
  - Error contra el campo exacto a < 1 u de la pared: mediana 0,02 u,
    p95 0,14 u.
  - La memoria queda muy por debajo de los 8 MB por región.
  - **Facetas compartidas por región: descartado.** Una sola `FacetRock`
    sobre la unión de las piezas salió peor: 455 ms, 32 µs por consulta y
    3 celdas sueltas en un pozo. Además, la raíz no eran las losas
    repetidas. Con el perfil: armar losas es ~30 ms del peor trozo; el
    resto es evaluar puntos (el SDF de la cerradura, ~2,5 µs, y el de la
    galería, ~1,3 µs).
- **Arreglado de paso: burbujas de aire de la cerradura.** El filete del
  labio no miraba el largo del cañón: más allá de su punta (y de la del
  tubo) dejaba aire en la roca, con saltos de 3,5 u en el SDF y cotas de
  pieza falsas. Ahora tiene tapas en las puntas del cañón.

**Paso 3, el interruptor (`ALAS_CUEVAS_V3=1`, hecho; falta medirlo en
el juego):**

- `CaveWorldV3` es el planeta en v3:
  - la red de cada región, armada cuando se pide;
  - y los trozos del campo, perezosos: cada ladrillo se arma la primera
    vez que alguien lo pide (`CaveChunkField.lazy`).
  - Lo usan el mallador y la ocupación (en sus isolates) y la física (en
    el hilo del juego). Cada uno arma lo suyo; dan lo mismo porque todo
    sale de la semilla.
  - **El hilo del juego nunca arma una red** (20–60 ms rompían los 60
    FPS; `waitForNetworks`):
    - las redes de las regiones a menos de 300 u del viajero (~1,5
      radios de región) se arman en un isolate (`buildCaveNetwork`) y se
      adoptan al llegar;
    - hasta entonces, el campo de esa región es «roca lejos» (+1,98):
      siempre hay dato, nunca «sin dato»;
    - medido: la red armada en el isolate da el mismo campo, punto por
      punto, que la armada aquí (`cave_world_v3_test.dart`; 73 ms con
      la ida y vuelta).
    - Falta medirlo en el juego: cero tirones de más de 20 ms al cruzar
      regiones.
  - **Hilos fijos del picado** (`DigWorkers`, 2026-12-17). Antes, cada
    trabajo del mallador, la ocupación, las cuevas y las redes abría un
    isolate nuevo (`compute`), que rehacía el suelo natural y las redes
    de las regiones que pisaba:
    - una sección costaba 40–240 ms; una tanda de ocupación, 30–120 ms;
    - volando bajo tierra a 25 u/s, los 201 cuadros del vuelo de
      `--foto-cueva` tenían la sección bajo los pies sin malla.
    - Ahora son 2 hilos que viven todo el juego y guardan lo armado
      (`DigBase.shared`, el campo y las redes de `caveFieldOf`). En
      caliente: la ocupación tarda 0–7 ms y 6 secciones nuevas 72–80 ms
      (en un isolate nuevo, las mismas 6 tardaban 150–585 ms).
    - Memoria: cada hilo guarda hasta 96 trozos del campo (~12 MB) y las
      redes que vio.
  - **Carga adelante:** las secciones de cueva se eligen y se ordenan
    desde donde estará el viajero en 0,6 s (a lo sumo 18 u adelante;
    `DigController._ahead`). Antes, las de atrás se llevaban la mitad de
    los trabajos.
  - **Medido en `--foto-cueva` v3** (vuelo de 141 u a 25 u/s):
    - antes, 201 de 201 cuadros con la sección bajo los pies sin malla;
    - con los hilos fijos y la carga adelante, 35 de 233. Todos al
      arrancar: el vuelo empezaba a 111 u de la caverna, un salto como
      reaparecer;
    - con 3 s quieto en la punta del camino (como v2, que vuela por la
      caverna donde ya estaba), **0 de 223**. Meta cumplida.
    - Caminando por la caverna, p99 22–28 ms (antes 24,9). Volando,
      40–43 FPS (v2: 47): el costo del cuadro al volar sigue abierto.
  - **El cuadro volando bajo tierra** (2026-12-17). La foto desglosa
    el vuelo como la caminata, con las partes finas (`SubLaps`) y cada
    pase de render, que antes solo salían con `--medir`.
    - Es CPU del hilo del juego. Volando: build mediana 20–24 ms,
      raster 2 ms, tick 8–12 ms y render 11–15 ms. Caminando: tick 3–5
      y render 7–10.
    - **Draws:** 135–146 en el pase principal y 115–126 en el de
      profundidad; caminando, 72 y 54. Eran secciones sueltas:
      - volando, ningún lote se armaba. Cada sección nueva renovaba la
        espera de `batchSettle` (0,75 s) y a 25 u/s un lote se cruza en
        0,4 s. Ahora un lote se arma apenas no le queda ninguna sección
        por mallar (la espera de 4 s del picado del jugador no cambia).
      - El recorte (cono y oclusión) saltaba las secciones de un lote
        todavía sin armar: se dibujaban todas. Ahora se recortan
        mientras están en la escena.
      - A mitad del vuelo, de 89 sueltas dibujadas se pasó a 41.
    - **Tick:** el picado se lleva 3,8–4 ms (caminando, 1,6–2):
      - trozos 2,1 ms, de los que las secciones de cueva son 1,4. La
        ocupación pendiente se ordenaba calculando el centro de cada
        sección; ahora usa la distancia del disco.
      - techo y cáscara, 1 ms.
      - El resto se reparte en recursos (caza, granja, vista) y
        criaturas, que cargan lo nuevo al avanzar.
    - **Resultado:** 42–47 FPS volando (v2: 47). Entre corridas iguales
      varía ±5 FPS (el vuelo dura 5,6 s). Caminando, 60 FPS y p99
      24–25 ms; por la superficie, 60 FPS y p99 27 ms. **Abierto:**
      llegar a 60 volando.
  - **Sin caída por una sección sin malla:** la física choca contra el
    campo (`_density`), no contra la malla. Una sección sin malla
    igual es sólida donde hay roca, y una región sin red es «roca
    lejos». Lo que falta es solo verse.
- Las piezas de una red nunca salen de su región (medido en 30 regiones).
  Un trozo pide solo las redes de las regiones que pisan sus 8 esquinas.
- `distance(x, y, z)` interpola la rejilla global de 0,5 u entre trozos.
  - Contra el exacto, a < 1 u de la pared: p95 0,14 u, peor 0,48 u.
  - En 1160 puntos, ningún signo cambiado.
  - En caliente, 0,22 µs por consulta.
- `CaveField.v3` reemplaza el ruido de v2 en todo lo que lee el campo:
  - `air`, `airCoarse`, `density` y `CaveLattice` (que no precalcula
    nada en v3);
  - el techo (9 u, o sobre el suelo junto a una boca);
  - el fondo (100 u) y las entradas (las bocas de §5.2).
  - Los diques de los acuíferos no van.
  - El mallador no corre los vértices (el campo ya es la rejilla
    interpolada).
- La ocupación de las secciones sale de las cotas de las piezas
  (`CaveWorldV3.reaches`), sin armar el campo.
- **La física no espera a la malla** (§7): con v3, el suelo, las paredes
  y la densidad leen el campo aunque la sección no tenga malla ni haya
  nada picado.
- Los ladrillos de roca o aire se clasifican con un margen más de 0,65 u
  (como los subladrillos), así ningún paso con cambio de signo toca un
  nodo acotado.
- **Las ediciones del jugador** siguen siendo las operaciones de hoy
  (`DigOp`), aplicadas encima del campo. El delta por ladrillo de abajo
  queda para después de medir.

**Evaluación por elemento** (nota del 2026-12-16): cada ladrillo evalúa
solo las piezas (galerías, salas y, después, bocas y pozos) cuyo alcance
lo toca, con los tramos del eje que le tocan (`piecesNear`), nunca el
campo entero. A lo largo de una galería sola se evalúa ~1,2 pieza por
punto.

**La física siempre tiene dato** (`distanceAt`):
- En un ladrillo con pared, la interpolación de los nodos.
- En uno todo roca o todo aire, «roca lejos» o «aire lejos» desde la
  distancia del centro (la rejilla de 4 u), con la cota segura:
  centro ∓ 1,25 × la semidiagonal ∓ el margen de las facetas (sigue del
  lado bueno).
- En un subladrillo o grupo sin pared, cada nodo guarda la cota desde su
  centro, sin evaluar.
- Nunca «sin dato»: ese era el origen de los pies congelados de v2.
- Test: en 3000 puntos al azar de un trozo, siempre finito y siempre del
  lado bueno. A más de 0,3 u de la pared no se pasa en más de 0,45 u (el
  error de interpolar en la banda).

**Ediciones del jugador (formato, se implementa en el paso 3):**
- Lo único que se guarda es un **delta por ladrillo** encima del campo de
  la semilla, como las operaciones de pico de hoy pero ya muestreadas.
- La clave es (trozo cx, cy, cz; ladrillo 0–511). El valor tiene:
  - `version` (int), que sube con cada edición del ladrillo;
  - `delta`: 512 valores int8 en 1/64 u, que se suman al nodo de la
    semilla y se recortan a ±2 u. Picar baja la distancia (más aire) y
    construir la sube;
  - `kinds` (opcional): 512 bytes con la superficie de lo construido; si
    falta, sale de la semilla.
- Un ladrillo editado siempre pasa a «con pared», aunque la semilla lo
  diera todo roca o todo aire.
- Se guarda y se sincroniza en el coop el delta comprimido (RLE: casi
  todo es 0). La misma semilla con los mismos deltas da el mismo campo
  en cualquier máquina.
- Las operaciones de hoy (`DigOp`) se pasan a deltas al aplicarlas,
  sobre los ladrillos que tocan, y se remalla solo la sección de esos
  ladrillos.

## 7. Colisión

- La física lee **el mismo campo muestreado** (interpolación trilineal de
  la rejilla de 0,5 u, más las ediciones del jugador), no el ruido
  analítico.
- Con un SDF:
  - `wallPush` es un solo paso (`p − n·d`) y un refinamiento;
  - el suelo es `surfaceBelow` sobre el campo;
  - la malla y la física coinciden en ≤ 0,1 u (la malla sale de la misma
    rejilla).
- La región se arma antes de que llegue el viajero (§6), así que la física
  nunca depende de que haya malla. Se van el «NaN, da la vuelta» y los
  pies congelados.
- **Pruebas:**
  - |∇SDF| entre 0,9 y 1,1 en el 99 % de las muestras dentro de 3 u de una
    pared;
  - un caminante recorre todas las galerías de 4 regiones sin trabarse ni
    atravesar paredes;
  - una criatura cae a una sala y camina.
- **Medido en v3** (`cave_v3_walk_test.dart`, 4 regiones de la semilla
  42 con boca, terreno real, 2026-12-17):
  - |∇| del campo exacto: **99,3 %** en rango (diferencias de 0,002 u,
    como en las etapas 2–5). Pasa.
  - La rejilla guarda exactamente la interpolación de los nodos exactos
    (0 puntos fuera de 0,05 u). Su |∇| a < 0,5 u de la pared queda en
    rango en el 64 %: las facetas chicas (0,8 u) son más finas que la
    celda (0,5 u) y la interpolación las alisa. Lo que importa es que la
    malla y la física leen lo mismo.
  - **El caminante busca camino** (2026-12-17). El de antes seguía la
    línea del eje y solo se corría 2,5 u de costado. De los 5 trabados
    que quedaban, 4 eran suyos: un bloque de sala que se rodea, un cañón
    serpenteante que no seguía y dos cañones que no salía por sus
    rampas. Ahora:
    - Una búsqueda en anchura sobre los pisos de cada pieza: celdas de
      0,5 u hasta 6 u del eje; cada nodo es un piso. Sube 0,35 u
      caminando y 1 u saltando (con aire arriba), baja cualquier altura y
      cruza de un salto un hoyo de hasta 3 u. Nunca con el cuerpo en la
      roca. Para bajar o seguir al ras alcanza con aire a 0,1 u (el
      viajero mide 0,2).
    - Pasa si llega de una punta a la otra en algún sentido. Una bajada
      que arranca sobre el cañón de una cerradura se baja; desde el
      fondo del cañón se sale por sus rampas, que quedan fuera del área
      de la bajada.
    - **Trampas:** nodos a los que se llega pero desde los que no se
      llega ni a la otra punta ni a salir del área (a otra pieza). Se
      buscan desde las dos puntas. Caer por un pozo sale del área: lo
      cubre la bajada entre niveles (§6.1) y su prueba.
    - **Medido:** 30 de 30 galerías y bajadas de punta a punta en 4
      regiones (con las 4 bajadas entre niveles nuevas) y 0 nodos trampa.
      El caso real que quedaba era el pozo: arreglado con la bajada.
  - **La criatura:** cae al piso en las 5 salas y camina en las 5. Ahora
    también busca camino: sin saltar, sube 0,35 u y baja hasta 1 u, y
    pasa si se aleja ≥ 2 u en ≥ 2 de 4 rumbos (se aleja 3,5–6 u). En
    línea recta se frenaba en el primer canto de una losa.
  - |∇| del campo exacto con las bajadas nuevas: 99,1 % (pasa).
- **Arreglado de paso:** `CaveNetwork.evaluate` dejaba de mirar piezas en
  cuanto una daba aire. En un cruce, la unión salía menos negativa que el
  mínimo (el signo, bien). Ahora solo se salta una pieza con cota
  positiva que no puede ganar.

## 8. Método (el del dueño)

Matemática propia en etapas, con **foto aislada de cada etapa**, lado a
lado con las referencias reales y con la meta de rendimiento medida contra
v2:

1. Estratos y fracturas solos, como cortes de color en una ladera.
2. Una galería freática con techo de estrato.
3. Cañón y cerradura.
4. Sala de colapso con bloques.
5. Las tres bocas (cornisa, grieta, dolina), cada una contra su foto.
6. Campo por región, mallado por delante y fundido: medición contra v2.
7. Colisión sobre el campo: pruebas de §7 y caminatas en vivo.

Cada etapa se commitea con sus fotos y números. Las etapas 1–5 no tocan el
juego (un modo de foto aislado), y la 6 y la 7 reemplazan a v2 detrás de
un interruptor hasta pasar las metas.

## 9. Lo que se mantiene de v2

- Los acuíferos.
- Las menas y los hongos.
- La luz horneada (§13).
- La cáscara (§13.9).
- La boca de lejos pintada en el terreno (§13.7.1, que pasa a dibujar la
  forma de la boca nueva).
