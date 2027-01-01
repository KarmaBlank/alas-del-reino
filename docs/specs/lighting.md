# Spec: Iluminación dinámica

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `src/Features/Sky/` (sol, hora del día),
`src/Features/World/Presentation/SkyRig.cs`, materiales `.fmat`.

## 1. Objetivo

Luz que cambia y se mueve: el sol cruza el cielo, las nubes dejan pasar
la luz a ratos, hay sombras de hojas bajo los árboles y rayos de luz
entre las nubes.

## 2. Sol y hora del día

- Ciclo día/noche determinista (mismo reloj para todos en multijugador).
  Duración por decidir (propuesta: 24 min el día completo).
- Color del sol y del cielo según la altura del sol: amanecer cálido,
  mediodía blanco, atardecer naranja, noche azul con luna.
- El agua, la hierba y las nubes leen la misma dirección del sol.

## 3. Sombras

- Sombras en cascada del motor (`DirectionalLight`, 4 cascadas,
  distancia 150): del viajero, el terreno, los árboles y las rocas.
- **Nubes**: sombra suave que se mueve (ver `clouds.md` §5).
- **Hojas**: los árboles proyectan sombra con sus hojas recortadas; las
  copas dejan pasar luz moteada que se mueve con el viento.
- El agua **no recibe** las sombras del motor directamente (se veían como
  manchas, ver `water.md` §5); solo la sombra de nubes, suave.

## 4. Rayos de luz

Rayos entre las nubes y entre las hojas (`godRays` del motor) solo si
caben en el presupuesto; si no, se descartan primero.

## 5. Rendimiento

2 ms de GPU para sombras y luz. Las sombras estáticas se cachean
(`cacheStaticShadows`).

## 6. Decisiones del dueño

1. Ciclo de día y noche: sí, un día completo dura 24 min.
2. Los árboles van con la vegetación (spec de hierba, se amplía cuando
   lleguemos).

## 7. Implementado (2026-12-03; manda sobre los números de arriba)

Estilo: **Ghibli / Breath of the Wild / Europa** (decisión del dueño):
sol cálido y fuerte, sombras azuladas, colores saturados, neblina azul a
lo lejos.

- **Ciclo de día** (`DayCycle`): 24 min por día, empieza a las 8:30 en el
  meridiano de referencia, eje inclinado 0,35. Determinista (mismo reloj
  para todos en multijugador). El viajero aparece de mañana, con el sol de
  costado.
- **Cielo** (`SkyRig`): paletas de día, dorado y noche mezcladas por la
  altura del sol; el cielo se rota para que su "arriba" sea el tuyo. De
  noche alumbra la luna (del lado contrario, 0,45, sin sombras).
- **Sol**: intensidad 5,8 de día; sombras a 220 u, 4 cascadas, mapa de
  2048. El cielo rellena con intensidad 0,38: se nota de dónde viene
  la luz (con 0,6 todo se veía plano, como con cielo gris).
- **Imagen**: ACES, exposición 0,62 (más alta quemaba el pasto a un verde
  blanquecino), saturación 1,2, contraste 1,12, bloom suave, viñeta.
- **Neblina**: poca en el aire (0,00045, color del horizonte: lo
  lejano se pierde en azul). Dentro de una nube, un velo blanco suave.
- **Carácter del estilo**:
  - Sombras de color: en el terreno, el lado sin sol se rellena con el
    azul del cielo (35 % del albedo); nunca gris ni negro.
  - Borde de luz en los contornos (fresnel⁴, color del horizonte, más
    fuerte del lado del sol).
  - Sol dorado aun a mediodía; bloom suave (umbral 0,9, 0,32).
  - Perspectiva aérea: neblina azul 0,00045 (a 1000 u, ~36 %).
  - Color "pintado": el grano del terreno mueve el tono entre cálido y
    frío, no solo el brillo.
- **Terreno**: material facetado con brillo especular 0,15 (pasto y roca
  casi no brillan; con más, de canto reflejaba el cielo como un velo).

## Sombras de las nubes (2026-12-03)

El terreno y la hierba siguen el rayo hacia el sol hasta el medio de la
capa de nubes y miran la mancha de nube con el mismo ruido que el cielo
(`CloudShadow`, como el reflejo del agua): debajo, la luz del sol baja y
el color se oscurece a la mitad y se rellena de azul. Corren con el viento,
así se ven pasar por el suelo. Con el sol bajo se suavizan.

## Luz global de dos hemisferios (2026-12-03)

El relleno del terreno y la hierba ya no es un azul parejo: lo que mira
hacia arriba recibe el cielo (azul) y lo que mira de lado o hacia abajo,
la luz rebotada del suelo soleado (verde-ocre teñido del color del sol,
`bounce_color`). Es más fuerte donde no da el sol, sin apagarse del todo
al sol. Las sombras de las nubes se van apagando en las cimas que entran
en la capa (antes se cortaban de golpe a ~98 u y se veía una línea en las
montañas).

## Hacia la referencia del dueño (2026-12-03)

Referencia: una pradera de fantasía soleada (estilo propio, no copia).
- **Rayos de sol** del motor (god rays): intensidad 0,55, densidad 0,35,
  16 pasos hasta 160 u, del color del sol; solo de día y fuera del agua.
- **Resplandor**: bloom desde 0,8 con intensidad 0,42 (lo claro se derrama
  un poco, sobre todo hacia el sol).
- **Neblina verde-azulada**: el color de la perspectiva aérea mezcla el
  horizonte (70 %) con turquesa claro, para que las capas de montañas se
  pierdan en verde-azul como en la referencia.
- **Rendimiento**: el HUD muestra también el peor cuadro de cada medio
  segundo (el promedio de FPS escondía tirones).

## Cohesión acuarela (2026-12-03)

El dueño pidió que todo (nubes, terreno, rocas, hierba) se vea del mismo
cuadro, "como acuarela".
- **Sombras claras**: el relleno del terreno y la escenografía es
  `albedo · (ambiente · (0,5 − 0,34·sol) + 0,12·(1 − sol))`: la sombra
  conserva el color propio (una roca en sombra es gris azulada, no negra).
- **Terreno** con `facet` 0,75: se notan los triángulos pero sin aristas
  duras; rocas y árboles con 0,3 (redondeados).
- **Color**: saturación 1,14, contraste 1,02 (más suave que antes).
- **Nubes**: ver `clouds.md` §10.
- Segunda pasada hacia la referencia: sol más dorado (1; 0,9; 0,72),
  saturación 1,2, contraste 1,08, bloom 0,5; relleno de sombra
  `ambiente · (0,46 − 0,32·sol) + 0,08·(1 − sol)`. Prado más cálido
  (0,17; 0,42; 0,04) y pastizal (0,3; 0,42; 0,07).

## Tercera pasada: la imagen de referencia (2026-12-03)

- **Cielo** turquesa: cenit (0,03; 0,24; 0,58), horizonte cian claro
  (0,4; 0,7; 0,8). Disco del sol más ancho (nitidez 260) para un sol
  grande y deslumbrante.
- **Hora de inicio** 7,4 (sol bajo, ~20°) y el viajero aparece mirando
  **hacia el sol y a un lado**: contraluz, el sol entra en cuadro arriba.
- **Neblina** verde-cian (`horizonte·0,45 + (0,5; 0,78; 0,55)·0,55`),
  densidad 0,0007, con **resplandor hacia el sol** del motor
  (`fogSunInScatter` 0,55, exponente 5) y algo del color del cielo
  (0,25). Opacidad máxima 0,94.
- **Destello**: halo suave del motor (`lensFlare` 0,18, 2 fantasmas).
- Exposición 0,72, bloom desde 0,75 con 0,6. Oclusión ambiental 0,45
  (con más, las briznas se oscurecían contra el suelo).

## Menos deslumbre hacia el sol (2026-12-03)

Mirando al sol la pantalla quedaba casi blanca. Ahora: neblina hacia el
sol 0,28 (antes 0,55) y más concentrada (exponente 9), opacidad máxima
de la neblina 0,85, bloom desde 0,95 con intensidad 0,35, rayos 0,35,
halo 0,35; disco del sol más chico (nitidez 600) y menos intenso en el
cielo (4,5; 3,9; 3,0).

## Prado dorado de la referencia: la hora dorada (2026-12-04)

El dueño mandó una referencia (prado dorado, estilo BotW) y aclaró que es
un **atardecer**: lo dorado viene de la luz del sol bajo, **no** se cambia
el color del suelo. El ambiente depende de `goldenHour` (`SkyRig`: 1 con
el sol en el horizonte, 0 con el sol alto o de noche; `golden·daylight`).
Al mediodía queda como antes. Con `g = goldenHour`:
- Temperatura de color `0,05 + 0,12·g`.
- Exposición `0,72 + 0,3·g` y luz del cielo `0,38 + 0,15·g`: con el sol
  rasante, el prado quedaba oscuro.
- Relleno del cielo entibiado (`cielo·(1 − 0,45·g) + (0,95; 0,68; 0,45)·0,45·g`)
  y rebote del suelo `×(1 + 0,9·g)`: las sombras doradas y luminosas, no
  azules.
- Neblina: de día verde-cian (`(0,5; 0,78; 0,55)`); al atardecer azul
  lavanda (`(0,6; 0,66; 0,9)`): lo cercano dorado, lo lejano azul.
  Densidad `0,0007 + 0,0005·g`, resplandor hacia el sol `0,28 + 0,3·g`.
- Bloom `0,35 + 0,15·g`, rayos de sol `0,35 + 0,25·g`.

Para probar: tecla **T** adelanta 1 hora; `--hora N` empieza a la hora N
donde aparece el viajero (ahí son las 7:30 al empezar, mediodía a las 12
y se pone el sol a las ~18:05). La hora dorada va de ~16:30 a la puesta.

## Cel shading (2026-12-04)

El dueño pidió llevar el estilo de la referencia (BotW) al juego. El
terreno, las rocas, los árboles y el pasto reemplazan la luz del sol del
motor con el hook `Light()` de sus `.fmat`:
- **Dos tonos**: lleno al sol, `cel_mid` cerca del borde, nada del otro
  lado (ahí queda solo el relleno del cielo y el rebote). La sombra
  proyectada también entra con borde limpio. Sin brillo especular.
- En el pasto el borde es el doble de suave (manto pintado).
- **Sombra con color propio** (hook `Composite()`): lo que no recibe sol
  (lado oscuro y sombra proyectada) se tiñe de `cel_shadow`, frío, como
  en Wind Waker / BotW. Cuánto sol recibe se lee de la luz directa contra
  el máximo posible.
- **Terreno**: las bandas usan la normal mezclada al 85 % con el "arriba"
  del suelo. Con la normal de cada faceta salían parches de triángulos
  claros y oscuros (el dueño: "sombras medio raras").
- **Sombra proyectada** con borde algo suave (`smoothstep(0,1; 0,9)`).
  Con corte duro se veían los píxeles del mapa de sombras, en escalera.
- Ajustes en vivo en el panel (Esc suelta el mouse), `CelStyle`:
  - **Intensidad** (`cel`, 0 = luz realista de antes, 1 = cel): 1.
  - **Borde** (`cel_soft`): 0,1 (el dueño lo eligió el 2026-12-04; antes 0,02).
  - **Tono medio** (`cel_mid`): 0,6.
  - **Fuerza del sol** (`cel_gain`): 0,8. Con 1, todo lo que recibe sol
    quedaba al máximo y se veía lavado y amarillo.
  - **Sombra fría** (0 gris … 1 azul lavanda): 0,7, que da
    `cel_shadow = (1 − 0,55c; 1 − 0,4c; 1 − 0,02c)`.
  - **Colores planos** (`cel_flat`, Wind Waker): 0,6. El moteado del
    pasto del terreno se apaga hacia el tono medio, y las vetas de roca y
    corteza al 70 % de eso. Así cada superficie se ve de un color casi
    liso.
  - **Brillo de contorno** (`cel_rim`, BotW): 0,5. Borde neto
    (`smoothstep(0,72; 0,8)` de 1 − n·v) en las siluetas que reciben
    sol, de 25 % a 100 % según se mire hacia el sol. Va en terreno (con
    la normal mezclada al 50 % con el "arriba") y en árboles; en el pasto
    no, porque todo el prado lejano se veía de canto.
- Medido: no cuesta FPS (mismo resultado con y sin cel).
- El calentamiento de shaders hace **dos pasadas**: la primera solo
  espera los shaders que se cargan a pedido. Con una sola, el primer
  cuadro tardaba 18 s. Carga ~25 s.

## Hora del día en vivo (2026-12-04)

Slider **Hora del día** en el mismo panel: mientras se arrastra cambian el
sol, el cielo, la neblina y la luz. La hora es la **local** de donde está
el viajero (`DayCycle.localHour`); al elegir una hora, el reloj del mundo
se mueve lo mínimo (`secondsForLocalHour`, ±12 h). La luz ambiental del
cielo se re-hornea cada 0,5 s, así que va medio segundo atrás.

## Ambiente sin tirones (2026-12-04)

El dueño notaba micro-tirones al entrar y salir de las nubes. El ambiente
completo (`EnvironmentSettings`) se rearmaba en cada escalón de nube, al
entrar al agua y una vez por segundo.
- Ahora se arma **solo al cambiar de modo**. Lo que varía (exposición,
  temperatura, bloom, destello, rayos, color y densidad de la neblina) se
  ajusta cada cuadro, y solo si cambió.
- Destello y rayos de sol quedan siempre prendidos volando; de noche o
  bajo el agua bajan a 0. Prender un efecto nuevo puede pedir compilar
  un shader en pleno vuelo.
- La neblina de nube y la de bajo el agua entran y salen **suaves**
  (~0,2 s); antes iban en 4 escalones y de golpe.
- Agua con **margen**: se entra con la cámara 0,12 bajo la superficie y
  se sale 0,1 sobre ella. Rozando las olas, la vista parpadeaba.

## Reflejo de las nubes en el agua (2026-12-04)

El dueño veía "sombras de nubes" que parpadeaban sobre el agua al subir y
bajar un poco: eran los **reflejos de las nubes**, pintados con el tono de
sombra de la nube y muy sensibles al ángulo. Ahora:
- entran suave con el ángulo (`smoothstep(0, 0,35, subida)`, antes
  0,03–0,22);
- se desvanecen de 400 a 1800 u;
- tienen la mitad de intensidad (×0,6);
- son de color claro (nube al sol, 70–100 %).

## Fondo sumergido sin sombras en zigzag (2026-12-04)

- Bajo el nivel del mar (desde 1,5 u por debajo), el terreno (y rocas)
  usa luz difusa envolvente `0,55 + 0,45·n·l` sin sombra proyectada: en
  las paredes empinadas de los desniveles sumergidos el mapa de sombras
  salía en escalones (zigzag) y el agua lo dejaba a la vista. Bajo el
  agua la luz ya llega difusa, así que tampoco es "incorrecto".

## Precompilar también lo oculto (2026-12-04)

- El motor no precompila lo oculto. Antes de la precompilación se
  muestran las rayitas de velocidad, los hilos de viento y las
  corrientes (con al menos una mota), y después se vuelven a ocultar. Si
  no, al despegar por primera vez se compilaban y el juego se congelaba
  ~0,9 s.

## Una sola sombra de nubes, igual desde cualquier cámara (2026-12-04)

El dueño vio que al subir la cámara se iban las sombras de las nubes y
al bajarla volvían. Había dos sombras que no coincidían:

- la del pase de nubes (`clouds.gdshader`): un velo oscuro sobre el suelo,
  fuerte, pero que se veía mucho más con la cámara alta (el rayo cruza
  la capa y suma bruma);
- la de cada material (`CloudShadow`): solo oscurecía el color y no
  apagaba el sol del cel shading, así que de cerca casi no se notaba; y
  miraba la capa a 3/4 de su alto, por lo que caía en otro lugar.

Ahora hay una sola, la de los materiales (terreno, rocas y árboles,
hierba vieja y nueva, follaje):

- bajo la nube el sol baja a 20 % (`k *= 1 − 0,8·sombra` en el hook de
  luz), igual que en la sombra de un árbol: tono frío del cel incluido;
- mira la capa al 40 % de su alto, donde está el cuerpo de las nubes
  que se ven;
- el pase de nubes ya no dibuja sombra en el suelo (también ahorra 3
  muestras de ruido por píxel).

El agua de los lagos ya no recibe la sombra del velo; si hace falta, se
le agrega `CloudShadow` a `water.gdshader` más adelante.

## Sliders del cel shading que se notan (2026-12-04)

El dueño casi no notaba los sliders: «Borde» y «Tono medio» solo
actuaban en laderas de canto al sol, que en el terreno casi no hay
(se ilumina con un "arriba" suavizado). Ahora cada uno cambia algo
visible, y el panel dice qué y dónde mirarlo:

| Slider | Qué cambia |
|---|---|
| Intensidad | 0: luz realista con la normal de cada faceta (se ve el relieve). 1: dos tonos parejos. |
| Borde | Orilla de las sombras de nubes y de las proyectadas (árboles, rocas). |
| Tono medio | Cuánto sol queda bajo una nube (0,6 → 20 %) y en las laderas de canto. |
| Fuerza del sol | Brillo de lo que da el sol. |
| Sombra fría | Color de toda sombra (también la de nubes), de gris a lavanda. |
| Colores planos | Moteado del pasto del suelo y vetas de rocas y troncos. |
| Brillo de contorno | Borde claro en las siluetas; rango ×2 (por defecto 0,25 = lo de antes). |

- Botón **Valores por defecto**: vuelve todo (y la sensibilidad de la
  cámara) a lo de diseño. Con los valores por defecto el juego se ve
  igual que antes del cambio, salvo el Borde: el dueño fijó 0,1 (sombras
  de nubes y árboles con orilla más suave).

## Noche con luna (2026-12-05)

El dueño mandó una captura de noche: el pasto era una pared casi negra,
sin forma ni relieve, y no había luna en el cielo. La causa: de noche la
única luz era una "luna" de 0,45 × (0,35; 0,42; 0,6), el relleno del
cielo salía de un cielo casi negro (×0,15), el rebote del suelo valía 0 y
el contraluz del pasto también (`sunColor · daylight`).

Meta: una noche **legible y bonita** (Ghibli / BotW), no realista: azul
profunda, luz de luna fría y suave, el prado con forma y brillo plateado.

- **Luna**: siempre llena y estilizada, del lado contrario al sol
  (`SkyRig.moonDirection = −sol`). Se mueve con la hora: sale cuando se
  pone el sol, está alta a medianoche y se pone al amanecer.
  - **Disco** de ~2,2° (más grande que la real, como en las películas),
    blanco tibio con mares suaves y el borde algo más oscuro. Alrededor,
    un **halo** azulado suave. HDR: el bloom le da el resplandor.
  - Se dibuja en el pase de nubes (`clouds.gdshader`), **detrás** de ellas:
    las nubes la tapan y se iluminan con ella. No sale delante de montañas
    (profundidad de la escena) ni bajo el horizonte (esfera del planeta).
    No se refleja en el agua (el pase de nubes no entra al espejo).
  - Aparece con fundido: visible desde que el sol baja de −1° y entera a
    los −11° (`moonGlow`).
- **Luz de luna** (`moonlight` = `smoothstep(−0,1; −0,3; altura del
  sol)`): color (0,62; 0,74; 1), intensidad 1,7 · moonlight. Sin sombras
  proyectadas (como antes).
- **Sin saltos al cambiar sol ↔ luna**: la luz direccional cambia de
  dirección cuando `daylight` = 0,02. El sol se apaga antes de ese punto
  (`5,8 · daylight · smoothstep(0,02; 0,1; daylight)`) y la luna empieza
  en 0. En el crepúsculo, entre los dos, alumbra solo el cielo.
- **Cielo de noche** azul profundo en vez de casi negro: cenit
  (0,012; 0,03; 0,085), horizonte (0,05; 0,09; 0,17), suelo
  (0,03; 0,05; 0,09).
- **Relleno nocturno** (`night = 1 − daylight`): al relleno del cielo se
  suma (0,08; 0,12; 0,24) · night; al rebote del suelo,
  (0,03; 0,04; 0,06) · moonlight. Lo que no da la luna queda azul oscuro,
  nunca negro.
- **Imagen de noche**: exposición `+0,3 · night`, luz del cielo
  `+0,3 · night`, temperatura `−0,08 · night` (más fría).
- **Contraluz con la luna**: el pasto y las hojas reciben como
  `sun_color` el de la luna de noche (`SkyRig.glowColor`: sol · daylight
  de día, luna · moonlight · 0,5 de noche): mirando hacia la luna, las
  puntas brillan en plata. Las nubes se iluminan con la luna ·
  0,7 · moonlight (antes saltaban de 0,17 sol a 0,6 luna).
- **Pasto de noche**: ver `grass_v2.md` (brillo plateado en las puntas).

**Presupuesto**: CPU 0 ms (solo números por cuadro). GPU ≤ 0,1 ms: el
disco cuesta un producto punto por píxel del pase de nubes y 2 muestras
de ruido solo dentro del disco; el brillo del pasto, unas pocas
operaciones por píxel. 60 FPS en release, igual que de día.

## Sombras limpias (2026-12-06)

El dueño vio la sombra de los árboles sobre la hierba con grano y
puntitos duros, sobre todo en el borde sol/sombra. Tres causas, tres
arreglos:

- **Filtro del sol**: `DirectionalShadowFilter.bilinearPcf` en vez del
  Poisson girado por píxel (el ruido del giro, afilado después por el
  corte cel, era el grano). Mismas 16 lecturas; es un uniforme, no otra
  variante de shader. Penumbra `shadowSoftness` 0,16 (antes 0,25): con
  4 tomas, una penumbra ancha mostraría 4 copias.
- **Borde de pigmento** (`Watercolor` de `grass`, `grass_tiles` y
  `terrain`): se oscurecía donde `fwidth(lit)` era alto, y `lit` incluye
  la sombra proyectada; en cuadritos de 2 × 2 píxeles dejaba puntos en
  el borde. Ahora sigue `sun_face`, el lado del sol sin la sombra
  proyectada (relieve y hojas de pasto).
- **Grano de papel en la sombra**: 0,035 y suave (antes 0,12 y duro).

La sombra proyectada sigue fría (`cel_shadow`, azulada) y la de los
árboles toma la silueta dentada de las hojas (el pase de sombra recorta
igual que el de color).

## Neblina que baja con la altura (2026-12-09)

El dueño vio pálida la Manta (titán de cielo, su suelo a 450 u) mirada
desde el suelo: entre ella y el viajero hay ~600 u de neblina pareja
(0,0007 → ~35 % de velo, más el brillo del sol). Eligió **menos neblina
arriba**: el aire se aclara con la altura, como el real.

- **Modelo**: la densidad del aire cae con la altura,
  `ρ(h) = ρ₀ · e^(−h/H)`, con `ρ₀` la de siempre (0,0007 + hora dorada +
  lluvia) y escala **H = 160 u**. La niebla del motor es pareja (su
  «neblina por altura» usa el eje Y del mundo, que en un planeta no es
  arriba), así que cada cuadro se le pasa la densidad **media de un rayo
  típico** de la vista: el que sale de la cámara con la elevación de la
  mirada y recorre **D = 600 u**:
  `ρ = ρ₀ · e^(−h_c/H) · g(D·s/H)`, `g(x) = (1 − e^(−x)) / x` (g(0) = 1).
  - `h_c`: altura de la cámara sobre el suelo o el mar, **menos 20 u**
    (a pie, montado y en vuelo bajo no cambia nada).
  - `s`: seno de la elevación de la mirada sobre el horizonte local
    **menos un cuarto del campo de visión vertical** (~15°): mientras el
    horizonte ocupa la mitad baja de la pantalla, la neblina es la de
    siempre. Mirando abajo desde lo alto `g > 1` y la densidad vuelve
    hacia la del suelo (nunca pasa de `ρ₀`).
  - Piso: nunca menos del **12 %** de `ρ₀` (lo lejano sigue fundiéndose
    con el cielo).
- El brillo del sol en la neblina (`sunInScatter` 0,28 + hora dorada)
  baja con el mismo factor (con el sol detrás de la Manta, ese brillo
  era lo que más la blanqueaba: en las fotos, bajar solo la densidad
  apenas se notaba).
- **No cambia**: la neblina dentro de una nube, bajo el agua, el color
  de la perspectiva aérea ni el horizonte y los valles mirados a ras de
  suelo (con la mirada dentro de ±15° del horizonte y la cámara a menos
  de 20 u del suelo, el factor es exactamente 1).
- Ejemplos: desde el suelo mirando la Manta a 45° → ~45 % de la densidad
  (velo ~17 % en vez de ~35 %, y el brillo del sol a 45 %); volando a 400 u mirando al frente →
  ~16 %.
- `--neblina-plana`: la neblina de antes (para comparar en fotos).

**Presupuesto**: CPU < 0,01 ms (un `exp` y una raíz por cuadro, solo
números); GPU 0 (misma niebla del motor). 60 FPS en release
(medido 2026-12-09 con `--medir` en Alta: 16,7 ms de media por cuadro,
raster 2,6 ms; las vistas de `--foto-titanes` iguales con y sin
`--neblina-plana`).

## Sol de verdad y estrellas (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

El dueño: «que el sol se vea como un sol, un circulito ahí… y efectos
que no coman muchos recursos». Antes el sol era solo el resplandor
difuso del cielo del motor (`sunSharpness` 600) más el bloom.

### Disco del sol

- Se dibuja en el pase de nubes (`clouds_raymarch.frag`), donde ya
  estaba la luna. Así queda **detrás** de las nubes (lo atenúa lo que
  dejan pasar) y lo tapan montañas y titanes (la profundidad de la
  escena) y el planeta bajo el horizonte.
- **Mediodía**: radio de 0,6° (0,0105 rad), blanco tibio en HDR ×3,2,
  con borde suave (18 % del radio) y un halo cálido corto (35 % que cae
  con el radio, más un 6 % ancho). El resplandor ancho sigue siendo el
  del cielo del motor y el bloom.
- **Al bajar** (altura del sol de 0,3 a 0): el radio crece a 1° y el
  color pasa a naranja (1; 0,5; 0,18) ×2,6, con el halo naranja. Bajo
  el horizonte se funde entre −3,4° y 0°.
- **Cielo gris**: el disco se apaga como los rayos entre nubes
  (`shaftScale`: 1 − 0,95 · gloom).
- **Luna**: ya existía (§«Noche con luna»); ahora comparte la misma
  prueba de cielo abierto y la misma mezcla con lo que dejan pasar las
  nubes.

### Estrellas

- Celdas de 1/150 rad en la esfera del cielo. El 7 % tiene una estrella,
  con brillo variado, color de azulado a tibio y un titileo a
  frecuencia fija por estrella (solo cambia la amplitud, ±25 %).
- Aparecen con la luna (`moonGlow`), van detrás de las nubes y se
  apagan hacia el horizonte (altura 0,02–0,25).
- El cielo no gira: las estrellas quedan fijas mientras el sol y la luna
  pasan. Basta para el estilo; girarlas pide el eje del día.

### Efectos: qué se eligió

Varios de la lista ya estaban y no se duplicaron:
- bloom suave (umbral 0,95);
- destello de lente del motor (2 fantasmas, halo 0,35, intensidad
  0,18 · sol alto);
- rayos crepusculares: entre nubes (`clouds.md` §8.2.8) y en el aire
  (godRays);
- viñeta 0,2;
- aire dorado de contraluz en la hora dorada (`sunInScatter`).

Lo nuevo con más efecto por menos costo:
1. **Disco del sol**, más grande y naranja al ponerse.
2. **Estrellas** de noche.

Propuesto para después: **polen o motas al sol** (puntitos dorados
alrededor de la cámara de día, como las motas de bajo el agua de
`water.md` §6.2), si las fotos piden más vida.

### Calidad y presupuesto

- Calidad Baja (pasos de nube ×2): sin estrellas.
- El disco queda en todas las calidades. Cuesta un producto punto por
  píxel de cielo del pase de nubes a media resolución, y la cuenta
  completa solo a menos de 12 radios del sol.
- `--sin-sol` y `--sin-estrellas` los apagan para comparar.
- Presupuesto: ≤ 0,05 ms de GPU los dos juntos (de 0,5 ms para todo el
  pedido). Las estrellas cuestan 1 hash por píxel de cielo de noche, y 4
  más donde hay estrella. **Sin medir todavía.**
- El respaldo `clouds.gdshader` (si el pase no carga) no tiene sol ni
  estrellas; no se tocó.

### Fotos

`--foto-cielo <carpeta>` (con `--prueba`) saca:
- `sol_manana`;
- `sol_atardecer` (sol a 0,05, unos 3°);
- `sol_ocaso` (en el horizonte);
- `noche_estrellas`;
- `noche_luna`.

La cámara va a 1,8 u sobre el viajero. En `medidas.txt` quedan la hora,
la altura del sol y los ms de raster. Para comparar, se repite con
`--sin-sol --sin-estrellas`.

## Noche más oscura (2026-12-09, pedido del dueño; Borrador hasta que vea las fotos)

El dueño: «la luna brilla demasiado… debería ser un poco más oscura la
noche, para que tenga sentido usar una antorcha». Sigue sin ser negra:
azul profunda, con siluetas y relieve.

**Cambios** (mandan sobre «Noche con luna»):

| | Antes | Ahora |
|---|---|---|
| Luz de luna | 1,7 · moonlight | 0,85 · moonlight |
| Relleno nocturno | (0,08; 0,12; 0,24) | (0,042; 0,062; 0,13) |
| Rebote nocturno | (0,03; 0,04; 0,06) | (0,015; 0,02; 0,03) |
| Exposición de noche | +0,3 | +0,2 |
| Luz del cielo de noche | +0,3 | +0,12 |

Lo iluminado queda alrededor de la mitad.

**Fuego** (`FireLook`, `recursos.md` §9.2):
- Antorcha de noche: 5 → 7,5.
- Fogata de noche: 7 → 9.

Mismo alcance (6 y 8 u): con la noche a la mitad, el charco cálido
destaca unas tres veces más que antes contra el prado.

**Sin compensaciones**: no hay autoexposición (la exposición la fija
`_tuneLook` por hora) ni brillo de la interfaz que toque la escena.

**Luna**: siempre llena, todavía sin fases. Si se agregan, que la luz y
el disco escalen con la fase: nueva ×0,5, llena ×1,15.

**Fotos**: `--foto-cielo` saca también `noche_prado` y `noche_antorcha`,
la misma vista desde atrás del viajero, sin y con la antorcha
(`CampController.photoTorch`).

### Segunda vuelta (2026-12-11, con fotos en release)

Las fotos de la primera vuelta mostraron el prado casi igual que antes:
bajar la luna de 0,85 a 0,4 movió el pasto cercano de (66; 92; 0) a
(64; 89; 0) en sRGB. Lo que aclaraba la noche era la exposición
(0,92 de noche) y el relleno del cielo, no la luna.

| | Primera vuelta | Ahora (`NightLook`) |
|---|---|---|
| Luz de luna | 0,85 · moonlight | 0,4 · moonlight |
| Exposición de noche | (0,72 + 0,2 · night) | lo mismo · (1 − 0,5 · moonlight) |

- La exposición baja con `moonlight` (0 en el crepúsculo, 1 con la luna
  alta): el atardecer y la hora azul no cambian, y no hay salto.
- Medido en `noche_prado` / `noche_antorcha` (1280×720, Alta):
  - pasto cercano sin antorcha: (64; 89; 0) → (19–31; 38–49; 0);
  - con antorcha: (80; 100; 0);
  - el cielo queda azul profundo con estrellas;
  - las rocas grandes y las siluetas se siguen leyendo.
- La antorcha no cambia (`FireLook` 7,5): con el prado a un tercio, su
  charco ya hace falta para ver.
- `WL_LUNA` y `WL_NOCHE` cambian los dos números para comparar en fotos.
- Costo: 0 (dos multiplicaciones por cuadro). GPU medida igual que antes
  (noche ~3,4–3,9 ms en la RTX 5070, ~13–15 ms estimados en una
  GTX 1060).

**Fotos (`--foto-cielo`)**:
- El reloj de las vistas corre desde que terminó la carga
  (`WorldGame.planetLoading`), no desde que abrió la ventana.
- Cada vista queda quieta 1,2 s después de pedir la foto. Antes la
  captura de afuera llegaba tarde y salía la vista siguiente.

**Sol (pendiente del dueño)**: el disco existe (0,6°, ×3,2), pero mirando
al sol se lee poco:
- con bloom y rayos, el centro da 249 y el cielo a 40 px, 237;
- sin bloom ni rayos (prueba), 248 contra 220. Ahí se ve el puntito,
  pero la neblina del cielo lo sigue rodeando de blanco;
- angostar el resplandor del cielo (`sunSharpness` 600 → 2000) no
  cambió nada: no es eso.

Para que se lea como «un circulito» hay que bajar los rayos y el bloom
mirando al sol, o la neblina cerca del disco. Es una decisión de
aspecto: se deja para que el dueño elija mirando las fotos.

## Luz de verdad (2026-12-13, pedido del dueño; Borrador hasta que vea las fotos)

Pedido (punto 3 de `docs/TABLERO.md`):

- las luciérnagas, las plantas y las criaturas que brillan eran círculos
  brillantes que no alumbraban nada alrededor;
- en las cuevas había muchas plantas luminosas y la cueva seguía oscura.

Se quiere que esas fuentes iluminen el suelo, las paredes y las
criaturas cercanas, sobre todo en cuevas y de noche. También menos
luciérnagas, que recorran un área más amplia.

El dueño dormía; lo de abajo lo decidió Clima y queda en Borrador.

**Cómo, sin pasarse de los 60 FPS**:
- Son las mismas luces de verdad de la antorcha (`recursos.md` §9.2):
  `PointLight` del motor, elegidas por `LocalLightPicker`, con fundido
  de 0,5 s al entrar o salir. Nada aparece de golpe.
- El motor reparte las luces por celdas de la vista (froxels,
  `punctualLightClustering`). Cada píxel solo paga las luces que lo
  alcanzan, y estas tienen poco alcance (3,5–6 u).
- **Presupuesto por calidad**:

  | Calidad | Luces a la vez |
  |---|---|
  | Baja | 4 (como antes; sin luces de plantas de la superficie ni enjambres) |
  | Media | 8 |
  | Alta / automática | 12 |

  Si la calidad baja, las luces que sobran se apagan con fundido.
- **Peso**: se eligen por `peso / distancia²` a la cámara. El peso es la
  intensidad, salvo lo que parpadea: un enjambre usa un peso parejo
  (según cuántas luciérnagas tiene y la noche). Así no entra y sale del
  grupo con cada destello.
- **Agrupadas** (`GlowLights.cluster`, Dart puro):
  - las plantas de luz a menos de 2,2 u del centro de un grupo se suman
    a él;
  - el grupo es una luz en su centro, 0,3 u sobre el suelo;
  - el color es el promedio de las plantas; el alcance va de 3,5 u
    (sola) a 6 u (4 o más);
  - la intensidad es la de una planta × √(suma de tamaños), entre 0,6 y
    2,2 veces;
  - las de cueva no se juntan con las de la superficie;
  - se arman solo cuando cambia lo cercano, no cada cuadro.
- **El resto** (lo que no entra en el presupuesto) sigue como antes:
  - emisivo con bloom;
  - el halo de frente;
  - el charco falso pegado al suelo, que es la luz falsa barata.

**Números**:

| Fuente | Intensidad | Alcance | Color |
|---|---|---|---|
| Planta de la superficie (de noche, con su fundido del atardecer) | 3,0 | | su especie |
| Planta de cueva (siempre) | 1,6 (antes 3,5: lavaba la caverna, `cuevas_v2.md` §7) | | su especie |
| Enjambre de luciérnagas | (0,6 + 1,2 × brillo sumado) × noche | 4,5 u | cálido |
| Criatura que brilla (`palette.glow`) | (0,3 + 2,4 × oscuro) × (0,7 + 0,5 × tamaño) | 2,5 + 3 × tamaño | su brillo |
| Antorcha / fogata (sin cambio) | 5 / 7 de noche | 6 / 8 u | |
| Sala de cueva (sin cambio) | 3,4 | | |

- El enjambre está en el centro de lo que brilla en ese momento: la luz
  se mueve y late con ellas.
- La criatura que brilla tiene la luz en el centro del cuerpo. El
  cuerpo no se alumbra a sí mismo: su cara mira hacia afuera.
- **«Está oscuro aquí»**: `CampController.darkness` = el mayor entre la
  noche y el techo de roca (`WorldGame.cover`, con su fundido). La
  antorcha y la fogata usan ese valor en vez de la noche sola. En la
  cueva, de día, alumbran como de noche: era lo pendiente de §9.2.

**Luciérnagas**:

| | Antes | Ahora |
|---|---|---|
| Enjambres a la vez (Media / Alta) | 5 / 9 | 3 / 5 |
| Luciérnagas por enjambre | 6–15 | 3–6 |
| Radio del enjambre | 1,3 u | 3,6 u |
| Alto sobre el suelo | 0,08–0,6 u | 0,1–0,9 u |
| Velocidad máxima | 0,5 u/s | 0,8 u/s |
| Sueltas (`Insects`) | 40 a ≤ 16 u | 12 a ≤ 22 u, cada una se aleja hasta 2,4 u |

- En total, en Alta, unas 22 en enjambres en vez de unas 90.
- Las luciérnagas sueltas no tienen luz propia (son pocas y
  desparramadas): brillan solas con el bloom.

**Sin sombras** de estas luces, como la antorcha.

**Fotos** (2026-12-13, release, Alta, mismo exe; el «antes» con
`WL_LUZ_VIEJA=1`):
- `--foto-cueva` tiene una vista nueva, `caverna_plantas`: mira de cerca
  el grupo de plantas de cueva más notorio desde la cámara, desde el
  lado de la cámara.
  - Antes: solo el halo.
  - Ahora: el techo y la cornisa alrededor quedan teñidos de azul.
  - En la caverna había 11 luces: 10 grupos de plantas y la sala.
- `--foto-flora`, `noche_planta`: alrededor de la flor de luna, el pasto
  verde; donde están los enjambres, manchas cálidas. 7 luces.
- Las dos fotos anotan en su log qué luces locales estaban encendidas
  (`CampController.localLightsLine`).

**Costo medido**:

| `--foto-cueva` | Antes | Ahora |
|---|---|---|
| Entrar a la caverna (FPS de media / peor cuadro) | 59,0–59,4 / 45–48 ms | 60,0 / 39 ms |
| Cavar | 59,1 | 60,0 |
| Recorrer 480 u | 60,9 | 60,7 |

- El peor cuadro al entrar viene del armado del escenario y de las
  criaturas, antes y después: no de las luces.
- GPU en la noche de `--foto-flora` (nvidia-smi): no se ve diferencia
  por encima del ruido de la medición, ~1,3–3 ms en la RTX 5070.

## Noche como BotW (2026-12-13, pedido del dueño; Borrador hasta que vea las fotos)

El dueño: «la noche está un poco rara», con capturas de referencia de
*Breath of the Wild*. La nuestra salía azul marino arriba y negra abajo.
La referencia: cielo verde azulado oscuro con estrellas, luna chica con
un halo grande y suave, pasto y lomas en verde frío que se leen,
siluetas contra un cielo más claro que el suelo, neblina azulada en los
valles y la luna reflejada en el agua. Los números viven en
`NightLook` (dominio, con pruebas):

| | Antes | Ahora |
|---|---|---|
| Cielo arriba | (0,012; 0,03; 0,085) | (0,010; 0,040; 0,055) |
| Horizonte | (0,05; 0,09; 0,17) | (0,060; 0,150; 0,160) |
| Abajo | (0,03; 0,05; 0,09) | (0,035; 0,080; 0,085) |
| Color de la luna | (0,62; 0,74; 1) | (0,66; 0,86; 0,94) |
| Intensidad de la luna | 0,4 | 0,65 |
| Exposición con luna alta | ×0,5 | ×0,62 |
| Relleno del cielo | (0,042; 0,062; 0,13) | (0,065; 0,14; 0,13) |
| Rebote del suelo | (0,015; 0,02; 0,03) | (0,03; 0,055; 0,045) |
| Neblina | la del día, azul marino | + (0,05; 0,12; 0,13) y +0,0009 de densidad con la luna |

- **Luz pareja de noche** (2027-01-01): el suelo, el lomo de los titanes y los
  costados sin luna quedaban en negro puro (0 de 255) bajo nubes muy claras. Todo
  lo opaco suma `NightLook.Everywhere` (0,12; 0,17; 0,17) por su color, con seis
  partes de diez en gris (de noche casi no se ven colores) y un mínimo para la
  tierra oscura. Entra con el anochecer; no va bajo techo, en cuevas, bajo el agua
  ni en el agua. Medido: la mitad de abajo de la foto del titán pasa de (0; 38; 0) a
  (21; 72; 28) y la de una ladera en sombra, de 0 a (0; 15; 9); en la referencia
  hay (24; 37; 33).

- **Luna**: disco de 0,026 rad (antes 0,038) y halo más ancho y suave,
  color teal claro (`clouds_raymarch.frag`).
- **Luna en el agua**: `water.gdshader` y `lake.gdshader` suman un brillo de luna
  (del lado contrario al sol): un punto fuerte, un camino ancho y un
  velo suave, solo de noche. Con la luna alta (medianoche) se ve mirando
  hacia abajo; se luce más con la luna baja.
- La antorcha sigue siendo la luz cálida que destaca.
- Raster en las fotos (release, 1264×681): 1,1–1,3 ms antes y después.
  Fotos: `side-session-notes/…/noche_botw/cielo_*`, `lagos_*` y
  `comparar_noche.png`.

## Sombras quietas (2026-12-30, pedido del dueño)

El sol gira seguido, no a saltos (antes todas las sombras se corrían juntas),
y la sombra entra y sale con la luz del día en vez de aparecer.

**La sombra no depende de hacia dónde miras.** Godot descarta antes de dibujar
los objetos cuya sombra «no puede» caer en lo que ve la cámara
(`tighter_shadow_caster_culling`). Esa cuenta supone una cámara derecha y la
nuestra va en espejo: sus planos quedaban al revés y, según el ángulo, borraba
la sombra de un titán entero o la de árboles fuera de cuadro. Va **apagado** en
`project.godot` y la cuenta la hacemos nosotros (`Vista.Shine` y
`Vista.Shades`): el volumen de la vista, hasta donde hay sombras, alargado
hacia el sol; lo que queda afuera no se dibuja en las capas de sombra. En el
bosque tupido, en alta y a 1280×720: 30 millones de triángulos sin descarte
(4,0 ms de placa), 25 con el nuestro (3,8 ms), 15 con el de Godot (3,3 ms, con
sombras de menos). Se comprueba con `--foto-titan-pie <carpeta>`: mismo punto,
mirando a 0, 20, 40, 60 y 80° hacia abajo; el suelo tiene que seguir en sombra
en todas (con el descarte puesto, a 20° salía al sol).

## Rayos de sol (2026-12-30, pedido del dueño)

`rayos.gdshader`: además del resplandor cerrado, un lóbulo ancho para que se
vean sin mirar el sol de frente. La niebla que los enciende crece con la
distancia (30 u): lo cercano no se pone lechoso.

## Del día a la noche (2027-01-01, dueño)

«El cambio entre sol y luna es un poco abrupto.» El sol y la luna ya giran de verdad; lo brusco
era la luz. Cuando el sol se va, la luz principal pasa a venir de la luna, del lado contrario, y
al sol todavía le quedaba un 17 % de fuerza: las nubes, el mar y el terreno cambiaban en un
cuadro. Ahora esa luz llega a cero justo ahí y la de la luna crece desde cero (`SkyRig.Shine`), y
el violeta de las nubes se apaga con el sol (`CloudDusk`). Todos usan la misma dirección
(`SkyRig.LightDirection`).

Medido con 16 fotos seguidas de las nubes y el suelo, del atardecer a la noche: sin saltos.
