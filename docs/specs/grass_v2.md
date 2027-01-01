# Hierba v2: teselas instanciadas

**Estado: Aprobado** (2026-12-04). Reemplazaría la carga por parches de
`grass.md` (lo visual y la interacción de ese spec se conservan).

## Por qué

La hierba actual arma cada parche del terreno (~19 u) en hilos, lo sube a
la GPU en pedazos, lo hace crecer con materiales aparte y cambia entre
versión cercana y lejana. Son muchas piezas móviles:

- **Tirones** al subir parches, ordenar, calcular centros con el ruido
  del mundo en el hilo principal (hasta 5 ms por cuadro).
- **Parpadeo en la periferia**: los desvanecidos se miden desde la cámara,
  que gira alrededor del viajero; al girar, la distancia a lo de los
  lados cambia varios metros y las matas se prenden y se apagan.
- **Pasto que aparece de golpe** cuando un parche llega tarde.
- No cabe en la meta de hardware (GTX 1060, 8 GB, ver `flight.md`).

## La idea (como lo resuelven los mundos abiertos)

1. **Una sola malla de "tesela"** para todo el planeta: 4×4 cuadros de la
   rejilla del terreno fino (~2,4 × 2,4 u), con las briznas y flores en
   coordenadas de la tesela (posición 0..1, alto, rango, tipo). Se sube a
   la GPU **una vez**.
2. **Cada tesela del suelo es una instancia** con pocos datos: su esquina
   y ejes, las **25 alturas** del suelo (5×5 vértices del terreno) y
   cuánto prado hay en cada una. El shader pone cada brizna sobre la
   **misma faceta** que dibuja el terreno: nunca flota ni se hunde.
3. **Anillo fijo alrededor del viajero**: al moverse, solo se calculan las
   teselas que entran por el borde (decenas por segundo, en un hilo) y se
   escriben en su casilla. Nada se arma, sube ni crece; las que entran lo
   hacen por el borde lejano, donde las briznas ya miden 0: **no hay
   aparición posible**. Las teselas de cada cara salen de las coordenadas
   (u, v) del viajero en esa cara (`faceCoords`, Newton sobre la
   proyección del cubo a la esfera). Newton queda dentro de |u|, |v| ≤ 1,2,
   donde la proyección existe, y una cara con el viajero más allá de 1,1
   no aporta teselas. Antes, ~10 % del planeta (puntos de la cara vecina)
   daba NaN, la revisión rompía en el hilo y el pasto quedaba quieto
   (2026-12-17).
   **Sin pasto sobre las bocas de las cuevas (2026-12-17).** El dueño vio
   un piso de pasto colgado cruzando una grieta.
   - **La máscara:** cada tesela lleva una de 4 × 4 celdas de medio
     cuadro (~0,6 u; `grassOpenMask`), en la parte entera de la densidad
     (`hc.y`; la densidad queda en la fracción, en pasos de 1/256). El
     shader no dibuja briznas ni flores cuya raíz caiga en una celda
     apagada.
   - **Cómo se arma:** mira 13 × 13 puntos (cada ~0,3 u, hasta una celda
     más allá de la tesela: si el hueco empezaba en la de al lado, quedaba
     una franja colgada, 2026-12-28) sobre el mismo
     suelo de facetas que dibuja el shader (`grassGroundAt`) con
     `SurfaceOpenings.openAt`. Apaga cada celda con un punto abierto, y
     también sus vecinas: una brizna entre dos puntos puede caer en la
     grieta. Una tesela abierta entera no se arma.
   - **Test** (`OpeningsTest.cs`, desde adentro): junto a 9 bocas v3,
     de 9559 teselas, 280 llevan máscara, y las 22 067 raíces que caen
     sobre aire quedan todas apagadas.
   - **Costo:** 15 → 44 µs por tesela, en el hilo del pasto. Bajaría con
     una pregunta barata de «algo cerca» que vea también los barrancos.
4. **Nivel de detalle en el shader**, medido **desde el viajero** (no
   desde la cámara): girar la cámara no cambia nada. Dos mallas de tesela,
   completa y rala (20 % de las briznas), cada una con sus instancias; el
   cambio ocurre donde la completa ya solo muestra ese 20 %.
5. **Más allá**, el terreno ya tiene el color del prado (alfombra): el fin
   de la hierba no se nota.
6. **Recorte por instancia** (el motor lo trae): solo se dibuja lo que
   está en vista.

## Lo que se conserva (interacción y look)

- Viento, empujón del viajero, aire de las alas y rastro: igual que hoy,
  en el shader.
- Cel shading, sombras del sol (recibe, no proyecta) y de las nubes.
- Flores: son otro tipo de brizna dentro de la tesela.
- **Futuro, ya previsto**: cortar o quemar es cambiar un número de la
  instancia (estado + desde cuándo); el shader la dibuja cortada,
  quemada o volviendo a crecer. Otros jugadores u objetos empujan como el
  viajero (una zona por cada uno).

## Presupuesto

- **CPU: < 0,5 ms por cuadro, siempre** (solo actualizar parámetros y,
  de vez en cuando, unas teselas nuevas).
- **GPU: ≤ 2 ms** en la PC del dueño, con margen para una GTX 1060.
- **Calidad** (baja / media / alta): cambia la densidad de la tesela y el
  alcance, sin cambiar el sistema.

## Plan

1. Prototipo al lado del sistema actual (tecla para alternar) y medir FPS
   y look en el mismo vuelo de prueba.
2. Si gana, reemplazar y borrar lo viejo (`grass_workers`, versiones
   cerca/lejos, crecimiento, centros).

## Prototipo (2026-12-04)

Hecho y funcionando al lado de la hierba de siempre: **G** alterna entre
las dos (por defecto, la nueva).

- **Tesela**: 2×2 cuadros del terreno fino (~1,2 u), 3 versiones de la
  misma lista de matas: completa (todas), media (rango < 0,45) y rala
  (rango < 0,2). `GrassTileMesh.cs`.
- **Instancia**: matriz (ejes de la rejilla + "arriba" + origen), 9 alturas
  y densidad / alto / momento en que apareció en 3 `vec4`, color del prado
  en el color de la instancia. Las briznas se arman en el shader
  (`grass_tiles.gdshader`) sobre el mismo triángulo que el terreno (probado:
  a menos de 1 cm de sus vértices). Cada tesela gira o se refleja según su
  posición: no se nota la repetición.
- **Anillos** (centro de la tesela al viajero): completa < 16 u (partida
  en dos desde 2026-12-27: con hojas de 7 tramos < 8 u y de 3 hasta 16 u,
  «Hojas curvas y matas»), media < 36 u, rala < 52 u, con 0,6 u de histéresis. Cada rango de matas se
  desvanece (encogiéndose a la raíz) antes del borde donde la tesela pasa
  a una versión sin ellas: 8–15 u las de rango alto, 15–35 u las medias,
  35–50,5 u las bajas. Lejos, las briznas se ensanchan (hasta ×2,5) para
  que el prado siga tupido con menos matas.
- **Nunca de golpe**: toda tesela nueva crece 0,6 s desde que aparece,
  aunque llegue tarde. Volando alto se desvanece toda (22–36 u sobre el
  suelo) y solo después se quitan las teselas.
- **Un hilo aparte** (`GrassTileManager.cs`) lleva toda la cuenta: qué
  teselas hay, en qué anillo va cada una y los datos de las nuevas (~11 µs
  cada una). El hilo principal solo aplica los cambios (decenas por
  revisión). Primera versión: recorrer las ~11 000 teselas en el hilo
  principal costaba 4–8 ms por revisión.

**Medido** (vuelo de prueba, 75 s, release): 60,2 FPS de media, ningún
cuadro de más de 34 ms; la hierba cuesta 0,0–0,1 ms por cuadro en el hilo
principal, más 0,2–1 ms al aplicar cambios (unas 10 veces por segundo).
La de siempre costaba 2–8 ms. ~670 / 2 700 / 3 000 teselas en los anillos.

Falta: comparar el look con la de siempre (G) y, si gana, borrar la vieja.

### Crecimiento con reloj propio (2026-12-04)

- El crecimiento de 0,6 s de las teselas nuevas usa un reloj propio que
  solo avanza (`grow_clock`), no la hora del mundo. Al mover la hora del
  día el reloj del mundo salta hasta ±12 h (también hacia atrás), y el
  pasto quedaba en altura 0: «al poner la noche desaparece el pasto».

### Pasto de noche (2026-12-05)

De noche el prado era una pared casi negra (ver `lighting.md`, «Noche
con luna»). Además de la luz de luna y el relleno nocturno:

- Parámetro `night` (= `moonlight` del cielo, 0 de día).
- **Brillo plateado** en las puntas: `emisivo += (albedo + (0,06; 0,09;
  0,14)) · luna · punta² · (0,35 + 0,65 · ráfaga) · night · 0,8`. Las
  olas del viento recorren el prado como un brillo de plata: se ve la
  forma del manto y cada mata tiene base oscura y punta clara.
- El contraluz de siempre (mirando hacia la luz) usa el color de la luna
  de noche: hacia la luna, el prado brilla.
- Presupuesto: < 0,05 ms de GPU (unas pocas operaciones por píxel).

### Bajo tierra (2026-12-16, pedido del dueño)

Desde una cueva se veía pasto flotando: briznas en el aire, dentro de un
pozo y pegadas a sus paredes. La hierba solo nace sobre suelo real.

**1. Sin pasto sobre el hueco de una entrada.**
- Causa: el hueco de una entrada de las cuevas de ruido lo abre
  `CaveField` (`cuevas_v2.md` §13.7: el techo sube sobre el suelo). Su
  operación `window` no cambia la densidad, y el pasto
  (`DigController._caveCutsGrass`) miraba solo las operaciones.
- Ahora, en los trozos con una entrada, mira la densidad con las cuevas
  de ruido en sus 5 puntos, 0,4 u bajo el suelo. Si hay aire, la tesela se
  esconde.
- Las entradas cuentan siempre, también las que recorta el shader.
- Costo: solo en los trozos con entrada, una consulta de `topAt` por
  punto. El ruido de 27 vértices se lee solo donde el techo sube.
- Prueba: `pruebas/Features/Digging/PastoEntradaTest.cs`.

**2. Sin prado a través de la roca.**
- Causa: el terreno de arriba visto desde abajo no se dibuja (una cara),
  la roca sin mallar tampoco, y las briznas son de dos caras. Desde la
  cueva se veía el prado de arriba.
- Ahora la hierba se encoge con el mismo fundido que al volar alto
  (`reach`), multiplicado por `1 − grassBuried`:
  - `deepCave` suavizado: lo mismo que pone la cáscara y deja de dibujar
    la superficie;
  - techo de roca (`cover`) entre 3 y 8 u bajo el suelo natural;
  - sin techo, entre 14 y 18 u: el fondo de un pozo natural.
- Un hoyo del pico a cielo abierto (hasta 12 u) y un túnel a menos de 3 u
  conservan la hierba de afuera.
- La hondura de la cámara la pone el pico en `WorldGame.caveDepth`.
- Costo: ninguno en la GPU (un parámetro); en la CPU, unas operaciones
  por cuadro.
- Prueba: `pruebas/Features/Vegetation/GrassBurialTest.cs`.


## Hojas anchas y flores (2026-12-17)

El dueño se queda con el pasto actual (no el WW) y pide dos retoques.
Van en `grass_tiles.gdshader`, sin cambiar la malla.
- **Hojas anchas:** ~30 % de las matas tienen la base de sus briznas
  1,7–2× más ancha, mezcladas con las finas. La tirada es por mata (un
  hash de su raíz en celdas de 1/7 u), no por brizna.
- **Más flores:** la malla ya traía el doble de flores
  (`grassFlowerShare`). Antes se veía la mitad en todo el prado. Ahora
  la otra mitad también sale, pero en manchones grandes y suaves (un
  ruido de baja frecuencia más un poco del amontonamiento de las matas):
  campos de flores aquí y allá, no parejo.
- Los pétalos se abren un poco más (0,016 u en vez de 0,01) y son 12 %
  más vivos (los rombos del pasto WW, a medias).
- **Costo:** medido en la toma del bosque, calidad Media, 2 corridas
  alternadas de cada uno (con una versión intermedia de los mismos
  cambios, de umbrales más tímidos).
  - GPU media: 6,07 y 6,75 ms antes; 6,71 y 6,36 ms después.
  - Cuadro p95: 17,7 ms en los dos.
  - La diferencia (+0,13 ms de media) está dentro del ruido entre
    corridas de la misma compilación (~0,7 ms).

## Puntas de menos de un píxel (2026-12-27)

**Problema.** La hoja era un triángulo que terminaba en ancho cero. Con la
pasada única (`rendimiento.md` §10.10) el suavizado es FXAA, que no ve lo que
mide menos de un píxel: la punta quedaba en puntitos amarillos.

**Solución** (`grass_tiles.gdshader`, uniforme `thin`; solo con la pasada única,
en Alta con MSAA vale 0 y no hace nada):

- La hoja es una tira de cuatro lados o más: la punta tiene dos vértices.
- Ancho mínimo: `min_w = ½ · px · k · d / √(1 − a²)`, con `px` lo que mide un
  píxel a 1 u, `d` la distancia, `a` cuánto apunta el ancho de la hoja hacia
  la cámara (de canto se ensancha más, con tope) y `k` = 0,7 píxeles.
- Lo que era más angosto que eso, `lost = min_w / half_w`, se acorta
  (× 0,25) y se funde con el tono del prado (× 0,8): es la cobertura que MSAA
  promediaba. Sin el fundido, el prado lejano se llenaba de puntas claras.
- `px` sale del alto real de la imagen: en las capturas es 1080, no la
  ventana.

**Descartado:** ensanchar la hoja sin darle dos vértices a la punta (el final
seguía por debajo del píxel); ancho mínimo de 1 píxel entero (hojas romas); y
una sola cara vista de los dos lados: el motor le quita el sol a la cara de
atrás y el pasto salía oscuro. Cada hoja lleva sus dos caras de frente.

`ALAS_PASTO_PX=ancho,fundido,corte` para comparar.

## Hojas curvas y matas (aprobado por el dueño, 2026-12-27)

Lo que faltaba de la técnica de Ghost of Tsushima.

**Curva.** La hoja va en tramos (`buildGrassTileMesh`, `rows`): 7 a menos de
8 u, 3 hasta 16 u, 1 más lejos. Con `t` de 0 (raíz) a 1 (punta) y `c` cuánto
se curva:

- alto: `0,94 h · mix(t, t(2 − t), 0,35 c)`;
- caída: `lean · mix(t, t², 0,6 c)`, con `lean` 15 % mayor;
- ancho: entre el triángulo de siempre y `half_w (1 − t²)`: guarda cuerpo
  hasta más arriba;
- el viento, el rastro y la nieve la doblan con `mix(t, t², 0,5 c)`.

`c` baja de 1 a 0 entre 8 y 14 u, antes de que la tesela pase a la versión de
un tramo: con `c` = 0 todo es lineal en `t` y la hoja es la recta de siempre,
así el cambio no se ve. Con 3 tramos de cerca se notaba una esquina en cada
unión; por eso son 7 ahí.

**Matas.** El suelo se parte en manchones de ~0,6 u de borde irregular
(`floor(1,6 p + 0,45 sin(2,7 p.yzx))`). Cada uno saca un ángulo de su número y
sus hojas se tumban hacia ahí (peso 0,6, junto al viento 0,75 y el abanico de
la mata 0,45).

`ALAS_PASTO_FORMA=curva,mata` (0–1 cada una) para comparar.

**Pruebas:** `GrassTileTest.cs` (la hoja con tramos tiene los mismos
extremos; anillos con margen).

**Medido (2026-12-28, PC del dueño, calidad media, a 60 FPS):** a pie, igual
que antes: el armado más el dibujo por cuadro (p95) da 15,4 / 15,9 / 16,9 ms
al caminar, talar y picar (antes 15,2 / 16,2 / 16,8). Uso de la GPU 25 % a
2095 MHz (antes 21 % a 1900): incluye también las casas nuevas. Titileo en la
toma del prado, píxeles que saltan más de 24 / 60 niveles: 3,88 % / 0,21 %
(pasto anterior 4,39 % / 0,27 %). Falta medir en una GTX 1060.

## En Godot (2026-12-30)

Cada hoja va una sola vez y se ve por los dos lados, con la normal que antes
tenía el lado a la vista. Cada anillo se dibuja en 5 partes: la malla sin las
matas de rango alto que, a esa distancia, `FadeLimit` ya dejó en cero. La foto es
la misma. Detalle y medidas en `rendimiento.md` §10.22. Si cambia `FadeLimit`,
hay que cambiar `GrassRingComponent.RankAt`, que es su inversa.

## Hondura (2026-12-30, pedido del dueño)

Entre las matas no entra el cielo: la raíz queda en 0,42–0,56 de luz (más
hondo donde la mata es tupida) y se abre hasta 1 al 80 % del alto. Cada borde
de la hoja mira hacia su lado, así se lee redondeada. De 20 a 48 u se funde
con el tono medio (0,86). Colores: `iluminacion.md` §8. Bajo una nube la luz
viene de todo el cielo: la hondura se abre un 60 % y la hoja aclara un 45 %
(si no, las raíces salían negras).

Sobre tierra u hojarasca la hoja sigue siendo verde: con el color del suelo, en
el bosque salía casi negra.

## Hasta dónde se ve (2026-12-30, pedido del dueño)

En Alta las matas ralas siguen **1,7 veces más lejos** (de 52 a unas 88 u): son las
de rango bajo, pocas y anchas, y se achican de a poco hasta el final. En Media y
Baja, donde siempre.

## Densidad (2026-12-30, pedido del dueño)

Opción «Densidad de la hierba»: 25, 50, 100, 150 o 200 % de las matas de siempre.
La malla de la tesela saca las matas en orden, así que con menos quedan las primeras
y con más se agregan al final: ninguna se mueve. Las mallas se arman en otro hilo y
se cambian juntas. En un prado, a 720p en Debug en la PC del dueño: 298, 241, 216,
188 y 162 FPS. Fotos: `WL_HIERBA=25,50,100` la va cambiando cada 5 s.

## Bajo los pisos (2026-12-30, pedido del dueño)

El pasto y las flores atravesaban las tablas de un piso construido. Ahora **no sale
la mata que no cabe bajo la pieza**: a ras del suelo no queda ninguna; bajo un piso
levantado quedan las bajas, y desde ~1,2 u todas.

- Tapan el suelo las piezas de celda que no son techo: pisos, bloques, escaleras y
  caminos (`FloorMask.Covers`). La que quedó enterrada más de 0,15 u no corta nada:
  la hierba crece por encima.
- Un mapa de 512 × 512 celdas de 0,175 u (un cuarto de piso; ~90 u de lado) en el
  marco de la obra más cercana dice el hueco bajo la pieza en cada celda. **Lo lee la
  placa, mata por mata**, en el shader de la hierba. Entran todas las obras fijas que
  caigan en el cuadro; las balsas y las obras sobre un titán no, porque ahí no hay hierba.
- La CPU lo rehace solo cuando cambia una pieza: el suelo bajo cada pieza se mide una
  vez, hasta 40 piezas por cuadro.

## El pasto llega hasta la boca de la cueva (2027-01-01)

Cada entrada lleva una «ventana» de 12 u de radio que solo avisa dónde mirar. El pasto la tomaba
por un hoyo picado y dejaba un círculo pelado de 24 u alrededor de una boca de 2 o 3. Ahora la
ventana no cuenta: las briznas se recortan por el hueco de verdad (la máscara de la tesela).
