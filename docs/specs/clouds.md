# Spec: Nubes volumétricas

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `src/Features/Sky/{domain,presentation}/`,
`assets/materials/clouds.gdshader`.

## 1. Objetivo

Nubes con volumen de verdad: se puede volar hacia ellas, **atravesarlas**
y verlas desde adentro. El jugador **las aparta** al pasar (deja un hueco
que se cierra solo). Hacen **sombra** en el suelo y el agua, y **se
reflejan** en el agua.

## 2. Forma

- Una capa de nubes entre 40 y 70 u sobre el mar (alcanzable desde el
  nivel 3 de alas, techo 36+, y con corrientes ascendentes).
- Densidad 3D determinista por semilla: ruido de formas grandes (cúmulos)
  menos ruido de detalle (bordes deshilachados), con un mapa de cobertura
  que se mueve con el viento (~3,4 u/s; a 1 u/s no se notaba que
  pasaban ni sus sombras).
- Facetado no: las nubes son suaves, contrastan con el terreno.

## 3. Cómo se dibujan

- **Raymarching** en un shader: por cada píxel se avanza por la capa de
  nubes acumulando densidad y luz (dispersión hacia el sol más
  brillante, *silver lining*).
- A **media o cuarta resolución** y luego escalado, con pasos limitados
  (≤ 48 por píxel) y ruido de inicio para evitar bandas.
- Respeta la profundidad de la escena: una montaña tapa la nube.
- Lejos se aplanan en una capa más barata.

## 4. Interacción con el jugador

- Al estar dentro: niebla blanca alrededor, sonido amortiguado (cuando
  haya audio) y gotitas en la cámara.
- **Apartar**: el shader recibe las últimas ~16 posiciones del jugador.
  Cerca de ellas la densidad se resta (un túnel con la forma del paso),
  y el hueco se cierra en ~6 s. Es solo visual: no se comparte en
  multijugador (cada uno ve sus propios huecos y los de los demás
  jugadores cercanos).
- Las nubes no frenan el vuelo. Por decidir: dar un poco de carga de
  aleteo al cruzarlas.

### 4.1 Estelas de todo lo que vuela (2026-12-05, manda sobre lo de arriba)

Pedido del dueño: «si paso una nube, ¡pum!, hacia arriba; y si salto
del ave y caigo, también tengo que abrirla»; «que todos en el online
vean cómo los demás deforman las nubes», y lo mismo para aves salvajes,
la base voladora o lo que vuele.

- **Empujadores** (`CloudWakes`, `sky/domain/CloudWake.cs`): todo lo
  que cruza la capa deja una estela, cada uno con su **tamaño** (1 = el
  viajero solo):

  | Empujador | Tamaño |
  |---|---|
  | viajero solo, a pie o cayendo | 0,8 |
  | ave, sola o con el jugador encima | 1,2 |
  | ave salvaje (cuando exista) | según su tamaño |
  | base voladora, colosal | 3–6 |

  Montado se anota solo el ave.
- **Online**: cada PC dibuja las estelas a partir de las posiciones que
  ya recibe de los demás (jugadores y sus aves). No se manda nada nuevo
  por la red. Como todos ven a los demás en el mismo lugar, ven los
  mismos huecos. El coop entrega esas posiciones con el enganche
  `WorldGame.cloudMovers`.
- **Forma**: cada estela tiene hasta 6 puntos fijos más la cabeza, que
  va pegada al cuerpo. El hueco es un **tubo** entre puntos
  consecutivos (cápsulas), sin cuentas sueltas a alta velocidad.
  - Se fija un punto cada `heal / 5` s: así el más viejo ya se cerró
    cuando sale de la lista y nada reaparece de golpe.
  - Los puntos se guardan **en el espacio del viento**: el hueco viaja
    con la nube en lugar de deslizarse por ella.
- **¡Pum!**:
  - en el primer 1,6 s el hueco es hasta 1,5 veces más grande y su
    centro sube un poco: la nube se abre de golpe hacia arriba;
  - después se va cerrando en 8 s (radio `6,5 · tamaño · √fuerza`);
  - la nube apartada se amontona en el **borde** del hueco (más
    densidad en un anillo).
- **Rendimiento**: el shader recibe hasta **12 tubos**, los más cercanos
  a la cámara, y una esfera que los envuelve a todos. Los pasos del rayo
  fuera de esa esfera no miran los tubos: casi todos los píxeles no pagan
  nada.

## 5. Sombras y reflejos

> 2026-12-04: la sombra en el suelo la dibuja solo cada material
> (`CloudShadow`), no el pase de nubes: dependía de la altura de la cámara
> (ver `lighting.md`, «Una sola sombra de nubes»).

- **Sombra**: los materiales de terreno, agua y hierba preguntan "¿hay
  nube entre este punto y el sol?" con una versión barata de la misma
  densidad (una sola muestra en la capa). Sombras suaves que se mueven
  con el viento.
- **Reflejo en el agua**: la captura del reflejo plano incluye las nubes
  (o, si sale caro, el agua lee las nubes directo con un rayo reflejado
  de pocos pasos).

## 6. Rendimiento

Dentro de 3 ms de GPU. Si no se alcanza: bajar la resolución del
raymarching, los pasos, o dibujar las nubes lejanas como capa plana.
Primero un **prototipo medido** antes de pulir.

## 7. Decisiones del dueño

1. Capa entre 40 y 70 u.
2. Cielo medio cubierto.

## 8. Implementado (2026-12-03; manda sobre los números de arriba)

Referencia del dueño: un video de nubes volumétricas (cúmulos en torres
separadas, tipo coliflor, que se atraviesan). Estilo general:
Ghibli / Breath of the Wild / Europa.

- **Dibujo**: `assets/materials/clouds.gdshader` sobre una esfera de radio 3
  pegada a la cámara, en su propia capa (el espejo del agua no la ve).
  Cada píxel recorre su rayo por la capa (cáscara entre mar + 50 y
  mar + 170), cortado por la profundidad de la escena y por la esfera del
  mar. Recorre **los dos tramos** del rayo: mirando al horizonte desde
  dentro o encima de la capa, el rayo sale por abajo y vuelve a entrar más
  lejos (si no, se ve una línea recta).
- **Pasos**: hasta 112, de 0,8 u cerca a 28 u lejos (crecen 4,5 % con la
  distancia); a la mitad dentro de la nube a menos de 250 u; ×2,5 en aire
  limpio. Desfase por píxel fijo (ruido de gradiente intercalado).
  - 2026-12-05: si un paso largo de aire limpio cae dentro de una mancha,
    el rayo vuelve atrás el 95 % de ese paso y recorre el tramo con
    pasos finos. Desde lo alto se saltaba pedazos de nube y quedaban
    huecos de borde duro.
  - 2026-12-05: el pase de nubes se dibuja **después del agua**
    (`renderOrder = 100`). Si no, mirando desde arriba de la capa el mar
    se pintaba encima de la nube y esta solo quedaba sobre la tierra
    (parecía transparente y la tierra «color nube»).
- **Forma** (igual en `CloudField` de Dart):
  - Manchas de ruido de 220 u, cobertura 0,45, orilla de 0,2: torres
    separadas con cielo entre ellas.
  - Cada mancha es un **domo**: más alto en el centro, con la cima
    redondeada antes del tope de la capa (nunca cortada plana); panza curva que
    sube hacia la orilla (no hay una base plana común).
  - Bolitas de 28 u con huecos por dentro (un racimo de nubecitas) y
    **coliflor** de 7 u tallada en las orillas.
- **Nivel de detalle**: de 150 a 500 u se apagan la coliflor y la octava
  fina, y las orillas se suavizan; de 150 u a 1200 u se adelgazan y toman
  el color del horizonte. Lejos los pasos son largos: con orillas filosas
  se veían píxeles sueltos.
- **Luz**: dos miradas cortas hacia el sol (3 y 8 u, reusando la mancha
  del punto) y una larga de cobertura (30 u); luz que rebota dentro (la
  nube no queda negra por dentro); bordes más oscuros que el corazón;
  base gris azulada, cimas con todo el cielo; brillo plateado a
  contraluz. De noche las alumbra la luna.
- **Atravesarlas**: dentro, solo un velo blanco suave (0,002 + 0,01 por
  escalón); lo demás lo dibuja el pase. El viajero abre un hueco de 6,5 u
  que se cierra en 8 s.
- **Sombra en el suelo**: en el mismo shader (fuerza 0,45).
- **Reflejo en el agua**: el espejo de la escena no captura las nubes
  (van pegadas a la cámara), así que `water.gdshader` sigue el rayo reflejado
  hasta **dos alturas** de la capa (22 % y 48 %) y mira si ahí está el
  **domo** de una nube (la forma de `Cumulus`, sin bolitas). Se apaga
  cerca del horizonte (ahí mandan las montañas del espejo) y a lo lejos.
  - 2026-12-05: con el Fresnel de verdad, una nube a 30° sobre el
    horizonte se reflejaba al 5 % y el dueño no la veía. Las nubes tienen
    un **piso propio** en el agua: 22 % + 50 % × (1 − cos del ángulo),
    menos donde el agua deja ver el fondo. Ese piso solo vale con la
    cámara **debajo de la capa** y a menos de 250–700 u del agua: desde
    arriba (primera persona, campo de visión amplio) quedaban manchas
    blancas planas en el mar, cortadas por la costa, sin su nube. La
    orilla del domo es más blanda y el reflejo se apaga a 400–1200 u.
- **Rendimiento medido**: 60 FPS en release con nubes a la vista.

### 8.1 Nubes baratas (2026-12-06, el dueño aprobó; manda sobre lo de arriba)

Medido en la RTX 5070 en Media, las nubes eran 1–3,5 ms de 2–5 ms de
GPU: una GTX 1060 no llegaba a 60 (`docs/perf/2026-12-06-gpu-por-sistema.md`).
El dueño pidió los trucos de los juegos grandes (su referencia: las nubes
de Zelda TotK, que se ven muy bien sin costar mucho): **lo bonito está en
el color** (sol dorado, sombra azul, borde plateado) y eso no se toca;
lo que se abarata es el cálculo del volumen.

1. **Sombra propia con una mirada**: una a 5 u con la forma (antes dos,
   a 3 y 8 u) más la larga de cobertura a 30 u, con el mismo peso total.
2. **Corte temprano**: cuando a la nube le falta menos del 6 % para ser
   opaca, lo que falta se pinta con la luz de ese paso y el rayo termina.
3. **Media resolución** (`CloudPass`, `shaders/clouds_raymarch.frag` y
   `clouds_composite.frag`): el mismo rayo corre en un pase de pantalla
   sobre una textura de la mitad de ancho y alto (la cuarta parte de
   los píxeles), después de la escena. Se pega encima con un reescalado
   **bilateral**: cada píxel pesa los 4 texeles de nube más cercanos
   según cuánto se parece su profundidad, así el borde de una montaña
   delante de una nube queda nítido.
   - El material `clouds.gdshader` queda de **respaldo** (si el pase no
     carga, se dibuja como antes). Densidad y luz deben ser iguales en
     los dos y en `CloudField`.
   - Pendiente si hace falta: repartir el rayo entre cuadros (como
     Horizon Zero Dawn: 1 de cada 16 píxeles por cuadro, el resto
     reusado del anterior).
   - Los shaders del pase se compilan en GLSL ES **3.00**
     (`glesLanguageVersion: 300` en `hook/build.dart`), el mismo dialecto
     que el vértice de pantalla del motor: con el de por omisión (1.00)
     OpenGL no enlaza el programa y el dibujo falla. Si el pase falla
     igual, se apaga solo, vuelve la esfera y deja el error en
     `nubes_error.txt` (las nubes nunca tumban el juego).
   - **F9** alterna media resolución / completas para comparar
     (quitada en §14).
4. **Medido** (RTX 5070, Media, ms de GPU media por cuadro; reportes
   `docs/perf/2026-12-06-media-nubes-paso1.md` y `-paso2.md`):

   | Escenario | v0.2.2 | Pasos 1–2 | + media resolución |
   |---|---|---|---|
   | día, subida a nubes | 5,38 | 4,36 | 3,08 |
   | noche, subida a nubes | 3,44 | 2,84 | 1,55 |
   | día, vuelo bajo | 2,94 | 3,15 | 2,37 |
   | noche, vuelo bajo | 2,16 | 2,38 | 1,60 |

   El pase cuesta 0,07–0,11 ms de CPU por cuadro. Defectos que vio el
   dueño: granulado en el borde (el ruido que reparte los pasos del rayo,
   a 2×2 píxeles) y un «slime» que se mueve dentro al acercarse. Siguiente
   paso: §8.2 (Borrador).

### 8.2 Bollos probados y descartados; rayos de sol entre nubes (2026-12-06, manda sobre lo de arriba)

Pedido del dueño: nubes como las de Tears of the Kingdom, sin perder
visibilidad ni tener cortes, y rayos de sol que pasen entre ellas.

**Lo que se probó.** Una reconstrucción del render de TotK
(KingRenderingSharp) dice que sus nubes no son volumen: son geometría
con máscaras, ruido que se desplaza, una paleta de 4 colores y un
fundido por distancia. Con esa idea se armó un prototipo de **bollos**:
- cuadrados que miran a la cámara, en una red fija del mundo;
- la densidad la ponía el mismo `CloudField`.

**Por qué se descartó** (dueño, 2026-12-06):
- de lado se veían como imágenes cuadradas y cortadas;
- se movían demasiado y no se veían naturales;
- al cruzarlas aparecía una «esfera» vacía alrededor de la cámara.

Se volvió al rayo de §8.1. El código del prototipo no queda en el repo.

**Sin rastro** (dueño, 2026-12-06; manda sobre §4 y §4.1). Las nubes se
cruzan sin que nada se abra ni se mueva: «que se note que estoy adentro,
sin que reaccione». `WorldGame` ya no anota estelas y le pasa al shader
cero tubos. La niebla de adentro usa la densidad sin huecos.
`CloudWakes` (dominio y pruebas) queda por si se retoma.

**Rayos de sol entre las nubes** (`SunShaftPass`,
`sky/presentation/SunShaftPass.cs`; shaders `sun_shafts_*.frag` en
el paquete `clouds`). Son tres pasos; los dos primeros van a **un cuarto
de resolución**:

1. **Máscara** (`sun_shafts_mask.frag`): cuánta luz deja pasar cada
   dirección.
   - Solo el cielo abierto da luz: lo opaco (árboles, lomas, titanes) la
     tapa, así que también salen rayos entre las copas. Cielo abierto es
     profundidad de 3000 a 3800 u (fundido) como el sol del pase de nubes;
     antes lo era desde 600–1500 u, y un titán del cielo a esa distancia
     (`colosales.md` §12.3) contaba como cielo: el resplandor del sol
     salía encima de su cuerpo (dueño, 2026-12-18).
   - Estando bajo la sombra de un titán, la fuerza baja con ella
     (`CloudRenderer.titanShade`, `colosales.md` §12.3).
   - La capa se mira con `coverageAt` en 4 puntos del tramo dentro de la
     capa (los primeros 700 u). Es la misma cuenta de las sombras en el
     suelo, así que los rayos salen de los huecos que se ven.
   - La luz se refuerza cerca del sol: `0,35·μ³² + 1·μ¹⁶⁰` (2026-12-07: con μ⁸ el cielo despejado alrededor del sol se volvía un velo lechoso sobre el pasto al mirar al sol).
2. **Desenfoque radial** (`sun_shafts_blur.frag`): 24 muestras hacia el
   sol en pantalla.
   - Largo 0,85 del camino y caída 0,965 por muestra.
   - Desfase fijo por píxel, sin chisporroteo.
   - Se apaga de espaldas al sol o con el sol muy fuera de cuadro.
3. **Suma dorada** (`sun_shafts_composite.frag`): solo aclara.
   - Fuerza `0,6 × día`; en la suma se desvanecen con la profundidad (nada a menos de 40 u, todo desde 450 u) para no dejar velo sobre el pasto y lo cercano.
   - Color del sol × (1; 0,88; 0,62).

**Cuándo se apaga:** de noche (sol bajo el horizonte), en calidad Baja
(pasos de nube ×2) o con las nubes ocultas (`WL_SIN=nubes`). Si falla al
dibujar, se apaga solo y escribe `rayos_error.txt`.

**Presupuesto:** ≤ 0,3 ms en una GTX 1060. Pendiente de medir.
`scene.godRays` del motor sigue para colinas y hojas.

F9 vuelve a ser rayo ½ / rayo completo, como en §8.1.

## 9. Hilos de viento (implementado 2026-12-03)

Soplos blancos cortos y curvos que pasan cerca del viajero a favor del
viento (el mismo de las nubes), al estilo de las películas de Ghibli.
Sutiles: 8 como máximo, tramo de ~0,6 u (a la escala del viajero, que
mide ~0,2), 22 % de opacidad, más gruesos al medio y afinados en las
puntas. Recorren un camino de 2,4 u que se abre en arco hacia un lado
(uno sí y otro no, a cada lado) y riza un poco de alto; aparecen y se
borran suave en los extremos del camino y de su vida. Cada uno vive
2,6–4,4 s (avanza ~0,8 u/s) y descansa 0,5–4 s; nacen hasta 2,5 u
del lado de donde viene el viento y a los costados, entre 0,1 y 0,7 u sobre el viajero, y renacen
si quedan a más de 7 u. Se borran de cerca (< 1,2 u, no tapan la
cámara) y de lejos (6–10 u: nada de hilos de un píxel cruzando el pasto).
Se ven de día, cerca del suelo (se apagan entre 6 y 26 u de altura) y se
apagan al ir rápido (ahí están las rayitas de velocidad). Antes
(2026-12-03) medían ~2 u y casi rectos sobre 6 u: a la escala del
viajero se veían como rayas blancas largas que cruzaban el pasto
(2026-12-08). Las ráfagas de tormenta (`clima.md` §10.9) no se dibujan
con esto: empujan sin dibujo propio. Código: `sky/domain/WindWisps.cs`,
`sky/presentation/WindWispsRenderer.cs`, `wind_wisps.gdshader`.

**Con las brisas (2026-12-09, `audio.md` §9.5)**: los hilos nacen sobre
todo cuando pasa una brisa (`sky/domain/Breeze.cs`, cada 16–56 s,
de 4–8 s): ahí descansan solo 0,2–1,2 s y se ven ~2 por segundo. En
calma, cada vez que a un hilo le tocaba nacer solo nace con 6 % de
probabilidad (si no, vuelve a probar en 1–3 s): queda uno suelto cada
varios segundos. Así lo que se ve y el viento que se oye llegan juntos.

**Que se vean (2026-12-13, `clima.md` §11.7)**: en calma, 7,5 % (antes
6 %: uno cada ~3 s); alfa 0,32 (antes 0,22), ancho ×1,3 y se borran
entre 8 y 14 u (antes 6–10). Siguen cortos y curvos, sin cruzar el
pasto como rayas.

## 10. Look acuarela (2026-12-03)

Para que las nubes peguen con la pradera pintada:
- La luz del sol dentro de la nube nunca baja del 42 % de una
  transmisión suave (`max(exp(-d), 0,42·exp(-0,2·d))`): panzas claras,
  sin núcleos grises duros.
- El ambiente de abajo se tiñe de lavanda (cielo bajo × (0,82; 0,86;
  1,05)) y el de arriba es el cielo alto × 1,2.
- El oscurecimiento por densidad ("pliegues") se limita al 25 %.


## 11. Sombra del titán del cielo (2026-12-08, el dueño aprobó: «Sí, pásala»)

- El titán del cielo más cercano (a ≤ 4 km de la cámara) oscurece las
  nubes que tiene debajo (`colosales.md` §12.4): una elipse suave con la
  forma de su cuerpo y aletas vista desde el sol (centro, medio ancho y
  eje en `titan_shadow` / `titan_axis`; eje.w = 0 sin titán).
- En esas nubes apaga el 72 % del sol y enfría su cielo (× (0,8; 0,88;
  1,04)): la sombra es azul, no gris, y el sol dorado sigue en las demás
  (la regla de §10 y de las nubes de TotK). Penumbra que se abre con la
  distancia bajo el titán.
- Va en `clouds_raymarch.frag` y en `clouds.gdshader` (la misma cuenta,
  `TitanShade`).
- **Costo**: ~20 operaciones por muestra de nube, solo donde hay nube; sin
  rayos nuevos ni texturas. A 60 FPS en la PC de pruebas con y sin
  sombra; falta medirlo con `--medir` en una GTX 1060.
- `--sin-sombra-nubes` la apaga (opción de prueba, para comparar).

## 12. Capa alta, entre los titanes (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

> Reemplazada por §19 (2027-01-01).

Pedido: «agrega un nivel más de nubes a la altura de los titanes, más o
menos en medio de los titanes». Los titanes del cielo vuelan con el
suelo del cuerpo a ~450 u (`colosales.md`); la capa de §8 queda debajo.

- **Forma** (`HighClouds` en `sky/domain/CloudField.cs`, `HighDensity`
  en `shaders/clouds_raymarch.frag`; la misma cuenta):
  - Rala a cada altura: cobertura 0,42 con orilla de 0,1 (la baja: 0,45
    y 0,2), manchas de 340 u, bolitas de 40 u, siempre algo blanda
    (lod 0,5: sin la octava fina ni la coliflor). Hay alguna nube en ~18 %
    de las columnas del cielo (la baja, ~16 %), pero a una altura dada
    solo en 3–5 %: repartidas en alto.
    - 2026-12-09, primera prueba (201fcaf): con 0,3 y orilla de 0,2 el
      ruido (que casi no pasa de 0,75) solo cruzaba el umbral en el 7 %
      del cielo y ninguna mancha tenía corazón: no se veía ninguna nube.
  - Cada mancha **flota a su altura**: base entre 360 y 510 u (ruido de
    900 u), domo de 80 u. Unas quedan enteras bajo el titán, otras
    enteras encima y otras lo cruzan: el titán pasa entre nubes.
  - Cáscara de 350 a 600 u. Corre con el viento 1,35 veces más rápido que
    la baja (se nota que está más lejos).
  - Sigue al clima a la mitad: `coverageFor(baja) = 0,42 + (baja − 0,45)
    × 0,5`, entre 0,25 y 0,65.
- **Luz**: la misma receta que la baja (`CloudLit`: sol dorado, sombra
  lavanda, cimas con el cielo, borde plateado y la sombra del titán de
  §11). Una mirada al sol a 8 u con la forma y una larga con la cobertura.
  Neblina desde 450 u hasta 2400 u (más tarde que la baja: está más alta).
- **Orden**: con la cámara bajo el tope de la capa baja, la alta va
  detrás; más arriba, delante. Si la de delante ya tapa (≥ 98 %), la otra
  no se recorre.
- **Pasos**: hasta 64; 6–70 u en aire limpio, 2–12 u dentro de una
  mancha, con la vuelta atrás de §8 al caer en una. Desde el suelo, el
  rayo solo la alcanza mirando a más de ~10° sobre el horizonte (a 2400 u
  se apaga).
- **Dentro**: el velo blanco de la cámara (`_cloudInside`) toma la mayor
  de las dos densidades.
- **Falta**: no hace sombra en el suelo (`CloudShadow` de los materiales)
  ni pasa por la máscara de los rayos de sol; el respaldo `clouds.gdshader`
  no la tiene (la regla del dueño: ese archivo no se toca sin medir).
- `--sin-capa-alta` la apaga (para comparar con el mismo juego).
- **Presupuesto**: la capa baja medida en §8.1 más ≤ 0,5 ms de GPU con la
  capa alta a la vista desde el lomo de la Manta (GTX 1060, Media).
  **Sin medir todavía**.

## 13. Nubes que chocan con un cerro (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

Pedido: «las nubes que van a chocar con una montaña no deberían
desaparecer: deberían deformarse un poco para pasar, o solo atravesarla».

**Por qué se apagaban.** El rayo de la nube termina en lo primero sólido
(la profundidad de la escena, §3). Una nube que entra en un cerro queda
recortada por la ladera: lo que está dentro de la roca no se dibuja y,
mientras avanza, parece que el cerro se la come. No había un fundido ni
una densidad que cayera a cero: era el corte duro contra el suelo.

**Ahora** (`Contact` y el manto en `clouds_raymarch.frag`):
1. **Borde suave**: en los últimos `w = 3 + 0,03·t` u (hasta 30 u) antes
   de lo sólido, la nube se desvanece en vez de cortarse en seco.
2. **Manto en la ladera**: donde lo sólido cae dentro de la capa, la nube
   que queda en la ladera y la de `w` u más adentro se pintan sobre la
   ladera como un manto (opacidad `1 − e^(−densidad·w·0,5)`, con la
   misma luz). Así la nube que entra en el cerro lo envuelve y sale del
   otro lado; no desaparece.
   - Solo a más de 15–40 u de la cámara: el ave y el viajero dentro de
     una nube no quedan cubiertos de blanco.
   - Cuesta dos densidades y una mirada al sol, solo en los píxeles de
     cerro dentro de la capa.
3. La capa alta tiene el borde suave (los titanes la cruzan), sin manto.
- `--nubes-corte-duro` vuelve al corte de antes (para comparar).
- **Falta**: una deformación de verdad (la nube que sube por la ladera)
  necesitaría la altura del terreno dentro del shader; con el manto se ve
  que la nube rodea el cerro sin ese costo.

### 13.1 Fotos y medida

- `--foto-nubes <carpeta>` (con `--prueba`; `sky/presentation/CloudPhoto.cs`):
  busca a menos de 3 km del inicio una cima entre 60 y 165 u sobre el
  mar, la que tenga más nube cruzándola en los próximos 20–36 s (si
  ninguna, la más alta), y pone la cámara de costado al viento, a 150 u.
  Saca `monte_0`, `monte_1`, `monte_2` (a los 22, 28 y 34 s: el terreno
  de allá tiene tiempo de cargar), `monte_lejos` (330 u) y `capa_alta`
  (desde la cima, mirando arriba). Anota en `medidas.txt` cuántas cimas
  vio, el cerro elegido y los ms de raster de cada vista. (201fcaf
  buscaba a 1000 u entre 80 y 160 u y no encontró ninguna.)
- La capa alta desde el lomo de la Manta: `--foto-titanes` (`colosales.md`
  §12.7) con y sin `--sin-capa-alta`.

## 14. Un solo render y subir sin cortes (2026-12-13, pedido del dueño; Borrador hasta que vea las fotos)

El dueño: las nubes «se cortan, desaparecen y reaparecen por partes» al
subir volando; el render actual le gusta («así debería quedar»): dejar
solo ese y quitar el otro.

- **Un solo render**: el pase de media resolución (`CloudPass`,
  `shaders/clouds_raymarch.frag` + `clouds_composite.frag`). Se quitaron
  la esfera con `assets/materials/clouds.gdshader` (el respaldo de §8.1) y la
  tecla **F9** que alternaba entre los dos (también de la guía de
  controles). Lo que §§8.1–13 dicen de `clouds.gdshader` queda como historia.
  Si el pase no carga o falla al dibujar: **sin nubes** y el error en
  `nubes_error.txt` (las nubes nunca tumban el juego). Decisión mía con
  el dueño durmiendo: preferí eso a mantener un segundo render que se ve
  distinto.
- **Velo dentro de la nube** (`CloudVeil`, dominio): la neblina blanca
  que tapa el paisaje con la cámara dentro de una nube entraba y salía en
  ~0,2 s y era espesa (0,012: a 300 u un gris plano). Cruzando bollos con
  huecos, la densidad en la cámara va y viene, y la vista entera se
  apagaba y volvía por partes. Ahora ritmo 1,5/s (~0,7 s) y densidad
  0,0015 + 0,0035 × nube: el volumen lo pone el pase de nubes; el velo
  solo suaviza.
- **Medida** (`WL_CIELO=vuelo` con `--foto-cielo`: sube 12 u/s y avanza
  10 u/s desde el suelo hasta encima de la capa, una foto cada 0,6 s;
  `WL_CIELO=subida` hace 24 fotos quietas a alturas fijas). En la subida
  recta de las fotos no apareció un corte de golpe ni antes ni después:
  la diferencia entre fotos seguidas es pareja (la mayor, al salir de la
  capa, es el paisaje que aparece). Lo que el dueño vio por partes encaja
  con el velo rápido al cruzar bollos y con el cambio de render; si
  vuelve a verse, falta capturarlo en vuelo libre con el ave.
- Raster de nubes: 1,31 ms antes, 1,43 ms después (p95 1,85 → 2,0; ruido
  de medida, no cambió el shader del vuelo). Fotos:
  `side-session-notes/…/noche_botw/vuelo_antes|vuelo_despues`.

## 15. Humo, y cada nube con el clima de su lugar

Estado: **Hecho** (pedido del dueño, 2026-12-30: «nubes más como humo… como
las del Breath of the Wild»; «el cambio debería ser solo si está cambiando el
clima… se tiene que ver cuando viene una tormenta a lo lejos»).

### 15.1 Humo

Las nubes tenían orillas redondas, como de masa. En `Density`, cerca:

- el aire **tuerce** el espacio de la nube (`Swirl`, remolinos de 34 u, hasta
  20 u);
- las orillas se deshacen en **hebras** (cresta de dos ruidos, de 11 y 4 u) y
  se transparentan; el corazón queda blando y lleno;
- la receta del color (§8) no cambia. Sin contornos ni tonos planos.

La capa alta lleva lo mismo, con remolinos de 52 u y hebras de 16 u.

### 15.2 El mapa del clima (`WeatherMap`, dominio)

- Antes todo el cielo se pintaba con el clima de donde estaba la cámara: por
  eso las nubes cambiaban de golpe y una tormenta no se veía venir.
- Ahora la placa recibe un cuadro de 40 × 40 puntos y 3800 u de medio lado
  alrededor de la cámara, con cuán cargado está el aire en cada uno ahora y
  dentro de 2 s, y mezcla los dos. La CPU arma el siguiente de a pocas filas
  por cuadro. Sale de `WeatherState.IntensityAt`: misma semilla y hora, mismo
  cielo para todos.
- Cada muestra de nube saca de ahí su cobertura, base, tope y luz. Si el clima
  no cambia, las nubes solo viajan con el viento.
- Lo que se siente (lluvia, viento, luz gris, sombra en el suelo) sigue siendo
  lo de donde está el jugador. La luz pasa de un clima a otro en ~4 s
  (`WeatherTracker.Ease`, antes 1,5).

### 15.3 La tormenta a lo lejos

- Donde el aire está muy cargado la capa sube de 170 a **900 u**: una torre.
  Con 380 u quedaba detrás de cualquier cerro.
- Sus bultos son cinco veces los de siempre (los chicos, de lejos, eran
  granos), su contorno se rompe en torres de ~300 u y la panza es oscura.
- Se ve hasta 3600 u; las demás nubes se siguen apagando a 1200. El alcance
  crece solo si hay algo cargado en el mapa.
- Debajo cuelga la **cortina de lluvia**, en franjas que el viento inclina, y
  adentro destellan relámpagos (función del lugar y del reloj).
- Fuera de la capa de cada lugar el rayo va a pasos largos: el cascarón abarca
  la capa más alta y la más baja que haya a la vista.

Para las fotos: `WL_TORMENTA=distancia,rumbo` pone una tormenta ahí.

### 15.4 Costo

Alta, 1280 × 720, RTX 5070, el cuadro entero de la placa: antes 3,3–3,8 ms;
despejado 3,4–3,9; tormenta a la vista 3,7–4,6; debajo de ella 4,1–4,8. Son números de
la Sonda, que dice menos de lo real (`rendimiento.md` §10.23). Falta medirlo
en una GTX 1060.

### 9.1.1 Los trazos blancos, en Godot (2026-12-30, dueño)

No se veían nunca: al entrar a un mundo el reloj vuelve a empezar y esperaban la
hora vieja. Ahora, si el reloj salta más de 5 s, se vuelven a repartir. Tres de
cada cuatro cruzan **delante de los ojos**, de 3,5 a 11,5 u, a media altura. Con
brisa sale la mitad que con viento.

## 16. Cúmulos pintados (estilo Ghibli)

Estado: **Aprobado** (el dueño, 2026-12-30: «si no, las dejamos como estudio
Ghibli, mientras no cuesten más, y ya», con el atardecer menos rosa). Son las
nubes del juego; `WL_NUBES=humo` muestra las de §15 para comparar.

La forma de Ghibli con las orillas que se deshacen de *Breath of the Wild*.
Siempre con volumen y degradé: **sin tonos planos, contornos ni pinceladas**, ya
descartados. De su devolución: los bordes que se desvanecen, sí; los bordes muy
definidos («como un líquido»), no.

### 16.1 Forma

- **Torres** (`Tower`): domos de ~110 u que no cambian con la altura, unos mucho
  más altos que otros. Es la silueta.
- **Bollos** de tres tamaños encima (58, 27 y 10 u; la capa alta, 70, 32 y 12, y
  el doble de alta). Cada uno con su radio, de 0,62 a 1,2: parejos parecían
  palomitas. Los chicos, solo cerca de la orilla.
- **Base casi plana**, que entra de a poco para que vista de canto no tenga
  dientes.
- **Orillas de humo** (`Wisps`): hebras de 13 y 5 u que comen el borde. La capa
  alta, hebras de 34 y 13 u, y más transparente.
- **Con el cielo más cubierto se abren claros** entre torre y torre: si no, la
  mancha se cierra en una sábana sin forma.

### 16.2 Luz

- La sombra sale de cuán adentro de la nube queda un punto corrido hacia el sol
  (`g_depth`, continuo). Con la densidad cortada se veía una trama.
- De día, casi blanco al sol y sombra clara turquesa en manchas grandes.
- **La panza**: clara en la orilla y en sombra donde la nube es gruesa.
- **Atardecer**: sombra violeta azulada, borde crema y dorado, y la panza se
  enciende del lado del sol. Nada rosa.

### 16.3 Clima

**La tormenta sigue siendo la de §15.** Donde el aire se va cargando (0,35 a 0,6)
las dos formas se funden: nunca cambia de golpe.

### 16.4 Cómo se dibuja sin que cueste más

- Los bollos y el ruido se calculan **una vez** (`CloudPuffs`: cubo de 128³ con
  dos números por punto, 4 MB, se repite sin costura) y la placa los lee.
  Calculados en cada paso sumaban 1,4 ms.
- Al entrar a una nube se busca el borde exacto partiendo el paso en cuatro; con
  eso los pasos lejos de la orilla son más largos.
- `PaintedClouds` hace la misma cuenta en C# para la niebla al volar adentro: si
  cambia `Heap`, cambia ahí.

**Medido** (2026-12-30, RTX 5070, 1080p Alta, `--gpu-profile`, cuadro de placa):

| | Estas | Las de §15 |
|---|---|---|
| Pradera, 11 h | 5,09 ms | 4,98 ms |
| Pradera, 17:36 | 6,50 ms | 6,91 ms |

Falta medir en una placa chica.

### 16.9 La tormenta costaba tres veces más (2026-12-30)

Corriendo bajo una tormenta, 1080p y Alta en la RTX 5070, las nubes gastaban
4,8 a 5,8 ms contra 1,5 con cielo limpio, y el juego bajaba a 100–116 FPS.
Dentro de la torre el rayo daba los pasos finos de las nubes de siempre, cuando
sus bultos son cinco veces más grandes; y torcía el aire con ruido calculado en
cada paso.

- En la torre el paso fino es hasta 2,2 veces más largo (`TowerOf`); la orilla se
  sigue buscando exacta, aparte.
- El remolino y las hebras leen el mismo ruido ya calculado (`SoftNoise`).

Quedó en 2,3 a 4,0 ms, con la misma foto.

### 16.10 Sin granos (2026-12-30, dueño)

Desde ciertos ángulos la nube se veía a puntos. El rayo gastaba el 70 % de sus
pasos en la niebla de cerca y cruzaba la nube del fondo a zancadas, cada píxel con
otra. Los pasos siguen ahora lo que mide un píxel a esa distancia (0,021 a 0,034
por u, con tope 14 a 26 u), y al tocar una nube el borde se afina con seis
mitades. Mismo costo.

### 16.11 Atravesar una nube (2026-12-30, dueño)

Por dentro ya no es un velo parejo: hay **huecos** y bancos más densos (la misma
forma de la nube, más suelta), y por los huecos entra la luz del sol o de la luna.
De noche las orillas de los huecos se aclaran con ella. En Debug a 720p cuesta de
3,1 a 5,4 ms de placa con la pantalla llena. Fotos: `--foto-nubes <carpeta>` con
`WL_DENTRO=1`.

### 16.12 La tormenta también es pintada (2027-01-01, dueño)

> Reemplazada por §19 (2027-01-01).

«Las nubes se siguen viendo granuladas», y una imagen de cúmulos altísimos: «¿podemos recrear algo
así?». Era una sola cosa: lo granulado era **la torre de tormenta vista de lejos**, que seguía con
la forma vieja (§15) y parecía roca derretida con puntitos.

- **Los mismos bollos, cinco veces más grandes** (`kPuffStorm` 290 u, `HeapHere`). En la orilla de
  la tormenta las dos formas se funden. Cima crema y encendida, sombra azul violeta; la panza y el
  cielo de quien está debajo siguen oscuros.
- **De dónde salían los granos**, en orden de peso:
  - hebras de 5 u a 1500 u de distancia, más finas que un píxel: se apagan según lo que mide el
    píxel (`Seen`);
  - la búsqueda de la orilla usaba la carga del clima de otro punto del rayo: cada píxel hallaba
    otra orilla;
  - en la orilla justa el redondeo decía «afuera» y el paso siguiente era un salto largo (`edge`);
  - bordes demasiado duros para bultos tan grandes: ahí la niebla es más rala.
- **Al pegarlas** se miran 16 texeles con una curva suave y la regla de la profundidad. De noche se
  saltea donde solo hay estrellas: son puntos y se borraban.
- **Costo.** El ruido de la tormenta sale de la textura ya calculada; la mancha se calcula cada 24 u
  del rayo; dentro de la torre los pasos son a su escala (9 u); y con el suavizado alcanza con
  0,42 de resolución en vez de 0,5. En Debug, las nubes del fondo del menú: toda la placa de
  10,3 a 7,7 ms. Corriendo en la tormenta, de 8,0 a 5,5 ms.

## 17. Sin granos, sin cortes y abierto en la montaña (2027-01-01, dueño)

«Las nubes se veían increíbles, ahora se ven demasiado pixeladas.» Eran dos cosas:

- **Al rayo se le acababan los pasos.** Los gastaba en aire vacío y terminaba a zancadas de
  150 u, distintas en cada píxel. Ahora lo que falta se reparte entre los pasos que quedan
  (`Share`, 200 pasos) y, muy por encima o por debajo de donde puede haber nube, salta lo
  justo para llegar (`g_gap`).
- **Delante de una montaña lejana** el último paso se pasaba de largo, y un píxel hallaba
  nube y el de al lado no. Ahora se mira justo antes de la ladera (`touched`).

Cuesta lo mismo: en el mismo lugar, 162–177 FPS contra 173–193 de la v0.29.0, dentro de lo
que varía una corrida.

### 17.1 La tormenta no borra las nubes que había

El techo de la capa y el alcance del dibujo salían de lo más cargado del cielo entero: al
asomar una tormenta cambiaban en un cuadro. Ahora van a lo más 0,05 por segundo
(`WeatherMap.Seen`).

### 17.2 Color al caer el sol

Ver `lighting.md`, «Del día a la noche».

### 17.3 El cielo se abre alrededor de las montañas grandes

Las nubes bajas van a unas 50 u del suelo: desde el valle tapaban siempre la cumbre. A menos
de 1250 u de ella hay menos nubes, y a 1800 u son las de siempre (`MountainSky`). Desde 0,5
de carga no se quita nada: una tormenta tapa la montaña igual.

## 18. Cúmulos gigantes en el horizonte (2027-01-01, dueño)

> Reemplazada por §19 (2027-01-01).

«¿Podemos recrear algo así?» y una imagen de cúmulos altísimos: crema encendido de un lado,
sombra azul violeta del otro y durazno en el medio. La §16.12 solo cambió la torre de tormenta;
el cielo de un día lindo seguía igual.

- **Dónde.** `CloudTowers`: 620 lugares parejos en el planeta; un tercio tiene uno. Crece, dura y se
  deshace en 18 a 30 minutos, y el siguiente es otro. Sale de la semilla y del reloj: en coop son
  los mismos.
- **Cómo es.** Seis formas pintadas con fórmulas una sola vez, aparte, mientras se entra al mundo:
  columnas de masas apiladas, cada una con bollos y bollitos. Se pintan de atrás hacia adelante; cada
  bollo tiene el borde de arriba nítido y se pierde en niebla hacia abajo. De frente los bordes se
  funden (si no, parecían burbujas).
- **La luz** no va en la imagen: trae hacia dónde mira cada bollo y cuánto cielo le llega, y la placa
  pone el color de la hora (`cumulo.gdshader`). Con el sol alto o a la espalda se lo corre a un
  costado: si no, todo queda blanco parejo.
- **Detrás de todo.** Van sobre el cielo y debajo de las nubes de siempre, que no cambian. Por eso el
  cielo se dibuja ahora antes que todo lo transparente.
- **Límite.** Son carteles: no se entra en ellos. Entre 2700 y 1700 u se deshacen de a poco. Las
  nubes que se atraviesan siguen siendo las de §16.
- **Estrellas, sol y luna** los pinta el pase de las nubes, después. Una segunda placa
  (`cumulo_fondo`) deja la silueta en la profundidad, a 3900, y ahí no se pintan. El resplandor sí
  la cruza.
- **La curva del planeta** los escondía desde el suelo: el pie se alza 0,6 de lo que baja
  (`CloudTowers.Rise`).
- **Costo** medido en la versión exportada, prendiendo y apagando (1080p Alta, RTX 5070):
  unos 0,1 ms por cuadro.
- **Que combinen con las de siempre** (dueño, 2027-01-01: «¿por qué unas se ven más como bollos que
  otras?»). Las de §16 marcan más sus bollos (0,6 y 0,52 en vez de 0,46 y 0,42), pierden menos orilla
  en hebras (0,65 en vez de 0,85) y a contraluz los pliegues quedan hondos y azulados. Las torres, al
  revés: la imagen se lee algo borrosa y el resplandor del sol las lava.
- **Con el cielo gris** se apagan; bajo tierra no se dibujan.
- Fotos: `--foto-mira sol` con `WL_ALTO=110 WL_GIRO=2` (las cuatro direcciones).

De noche las de cerca se tiñen por (0,42; 0,68; 0,72), el verde azulado de las
torres: salían blancas al lado de ellas (`PaintedLit`).

### 18.1 Todas del mismo estilo (2027-01-01, dueño)

«Es que tienen que ser todas del mismo estilo.» Las de cerca seguían siendo tiras largas,
blancas y celestes, con bolitas en la orilla; las torres, masas redondas de luz crema y sombra lila.
Las dos cosas salen ahora de la misma receta:

- **Los mismos tres tonos** de `cumulo.gdshader`: sombra azul, paso lila y luz crema, según cuánto
  sale cada bollo y cuánto sol le da (`PaintedLit`). Con el sol bajo mandan los del atardecer
  y de noche el verde azulado, como en las torres.
- **Masas redondas.** Cada domo corta su pedazo de la mancha y baja hasta la base (`dome` en
  `Heap`). Los bollos son más grandes (66 u las bajas, 104 las altas) y los chiquitos, la mitad.
- **Las altas** pierden menos orilla en hebras y marcan sus bollos como las demás.
- `PaintedClouds` hace la misma cuenta para saber si algo está dentro de una nube.

Regla para lo que venga: una nube nueva usa estos tonos y estas masas, o no va.

## 19. Una sola clase de nube, y todas en el planeta (2027-01-01, dueño)

«Solo las nubes de bollo… y que no haya nubes de fondo, solo nubes en el planeta.» Reemplaza a la
capa de siempre (§12 y §16.1), a las torres de tormenta pintadas (§16.12) y a los carteles del
horizonte (§18). De esas secciones queda la luz; lo demás es historia.

- **Dónde están** (`SkyClouds`): 2800 lugares parejos en el planeta. Cada uno tiene nube o no según
  la semilla, la hora y el clima de ahí; crece, dura y se deshace en 18 a 30 minutos. El viento las
  lleva a 3,4 u/s. La que se ve a lo lejos está ahí: volando se llega. En coop son las mismas.
- **La forma** (`CloudShapes`): cuatro, calculadas una vez al entrar. Columnas de masas con bollos y
  bollitos, guardadas como volumen: en cada punto, a cuánto está la orilla y hacia dónde mira. Por eso
  son iguales de lejos, de cerca, desde arriba y por dentro.
- **El dibujo** (`clouds_raymarch.frag`, `MarchBuns`): el rayo salta hasta la orilla más cercana, así
  el aire limpio no cuesta y no hay granos. La orilla es vapor, más ancha en las grandes.
- **La luz** (`BunLit`): sombra azul, paso lila y luz crema (§18.1). De cerca se suman bollos de
  58 y 24 u: una masa de 800 u vista desde abajo se leía como una pared lisa.
- **Alturas**: la panza va de 190 a 380 u sobre el mar; una de cada cinco, chica, a 400–590; las de
  tormenta bajan a 130–190 y crecen hasta cerrarse.
- **Nada aparece de golpe** (`CloudKeeper.Ease`): si el clima cambia de repente, cada nube tarda
  medio minuto. La que se forma o se deshace es vapor fino; encogida nomás, se partía en bolitas.
- **Sombra** en el suelo y **reflejo** en el agua salen de las mismas nubes: un plano dibujado aparte
  (`CloudShade`) que leen todos los materiales (`WlCloudShade`).
- Pruebas: `NubesTest`. Fotos: `--foto-mira contra` con `WL_ALTO=110 WL_GIRO=2`.
