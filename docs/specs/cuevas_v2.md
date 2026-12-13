# Cuevas v2: queso, espagueti y fideos (estilo Caves & Cliffs)

**Estado:** Aprobado por el dueño el 2026-12-13 («dale con todo», por el
orquestador). Reemplaza la forma de las cuevas de `picar.md` §13 y §16; lo
demás de `picar.md` (picar, guardar, compartir, física) sigue igual.

## 1. Qué pidió el dueño

> Un sistema grande de verdad, como Minecraft 1.18: cavernas enormes, no
> solo túneles.

La red de §16 son ~700 esferas restadas por región, todas en una capa fina
(la roca dura estaba a 12 u del suelo), con cavernas de 3,5–6 u y roca
maciza entre medio: el carver viejo de Minecraft. La v2 hace las cuevas
**dentro de la densidad del suelo**, un campo 3D que se evalúa punto por
punto, como el generador de ruido de 1.18.

## 2. Escala

(La roca dura pasa de 12 a 80 u: `DigOps.maxDepth` = `CaveField.bottom`.
Las redes de túneles de `picar.md` §16 siguen con su piso de 12 u,
`DigCaves.networkFloor`: no cambian.)

El viajero mide ~0,4–0,5 u (≈ 1,7 m: 1 u ≈ 4 m) y una montura de tierra
pide túneles de ~2,4 u de alto. Con eso:

| Cosa | Minecraft | Aquí |
|---|---|---|
| Roca dura (fondo) | ~130 bloques bajo la superficie | **80 u** bajo el suelo natural |
| Techo de las cuevas de ruido | — | empiezan a **14 u** (fundido hasta 20 u) |
| Caverna «queso» | 30–80 bloques | 15–45 u de ancho, 6–20 u de alto, con pilares |
| Túnel «espagueti» | 3–6 bloques | 2,4–4 u de diámetro (entra una montura) |
| «Fideo» | 1–2 bloques | 0,9–1,3 u (a pie; agachado en lo angosto) |

Entre 14 y 80 u caben 3–4 pisos de cuevas.

## 3. La densidad

`CaveField` (`lib/features/digging/domain/cave_field.dart`, Dart puro,
igual en el hilo del juego y en los isolates; sale solo de la semilla):

```
densidad(p) = min(suelo(p) − |p|,  −aire(p))   ← luego las operaciones del jugador (§6)
aire(p)     = máscara(p) · max(queso(p), espagueti(p), fideos(p))   (> 0 = hueco, en u aprox.)
```

- **Queso.** Ruido 3D fbm (2 octavas) de longitud de onda 48 u, aplastado
  en lo vertical (×1,6 de frecuencia: más anchas que altas). Hueco donde
  pasa un umbral; el resto del ruido deja **pilares** naturales. Un ruido
  lento (300 u) cambia el umbral: hay zonas con cavernas grandes y zonas
  macizas.
- **Espagueti.** Dos ruidos 3D `a`, `b` (onda 40 u): túnel donde
  `√(a² + b²)` es casi 0 (la intersección de dos superficies = una curva).
  El grosor respira con un tercer ruido. Se conectan entre sí y con el
  queso solos.
- **Fideos.** Lo mismo con onda 14 u, más finos y más seguidos.
- **Máscara.**
  - Por hondura `h = suelo − |p|`: 0 hasta 14 u, sube suave hasta 20 u,
    1 hasta 74 u, baja a 0 en 80 u (la roca dura queda maciza).
  - Por costa: 0 donde el suelo está a menos de 2 u sobre el mar, 1 desde
    6 u. Nunca hay cuevas bajo el mar abierto (los acuíferos, §8, las
    llenan de agua donde corresponda).
- Todo se expresa en «u de distancia aproximada» (el gradiente de cada
  término se normaliza con su onda): la física y la búsqueda del suelo
  siguen usando la densidad como distancia (`picar.md` §6).

**Rejilla de muestras (como Minecraft).** El ruido no se evalúa en cada
punto: se evalúa en los vértices de una rejilla cartesiana global de
**0,6 u** y se mezcla con un **B-spline cuadrático** (27 vértices por
punto). La mezcla *es* la definición: la malla, la física y las pruebas
leen exactamente el mismo campo. Con la mezcla trilineal del primer
intento la superficie se quebraba en cada plano de la rejilla y un túnel
se leía con anillos cada 0,6 u; el B-spline es suave (C¹). En el isolate
se precalcula la rejilla de la caja de la sección (con un vértice de
margen) y en el hilo del juego hay un caché chico de vértices.

**Preparada para montañas v2.** `CaveField` no sabe de cuevas en
particular: es «densidad 3D por punto» con la superficie como un término
más (`suelo − |p|`). Montañas v2 podrá agregar sus términos (salientes,
arcos, acantilados) en la misma función, sin cambiar el mallado ni la
física.

## 4. Entradas

Las cuevas de ruido **no rompen la superficie** (la máscara es 0 arriba de
14 u): el pasto nunca queda agujereado. Se entra por:

- Las **bocas guiadas** de §16, con una **bajada**: desde la caverna del
  medio de la red sale un túnel más (radio 1,5 u, entra una montura) hacia
  el hueco del ruido más cercano en el plano (de 24 a 60 u, que se alcance
  bajando como mucho 0,35 u por u, con al menos 1,2 u de hueco), guiado
  como los demás túneles (`DigCaves.descentGoal`, `DigCave.descents`). Se
  arma al final de la red, así lo de antes no cambia. Con la semilla 42,
  ~60 % de las redes tienen bajada.
- Los **pozos** de §16 con su rayo de sol, a las cavernas de la red.
- La red de túneles de §16 queda como «cuevas de superficie» (lo que se ve
  cerca de las bocas).

## 5. Mallado: trozos 3D («secciones»)

Antes un trozo era una columna de 2,4 × 2,4 u desde lo más hondo picado
hasta el aire. Con 80 u de cuevas eso no alcanza. Ahora:

- **Sección** = trozo de 16 × 16 columnas (2,4 × 2,4 u) × **64 capas**
  (9,6 u), contadas desde el radio del planeta (fijas: no dependen del
  suelo). Clave entera estable: trozo + índice de sección.
- Cada sección emite solo sus aristas (como los trozos de al lado ya lo
  hacían): dos secciones vecinas, arriba o al costado, comparten los
  vértices de la costura y no dejan rendija.
- Una **columna picada** (con operaciones del jugador) pide las secciones
  de su rango como antes; el terreno de alturas se hunde debajo cuando
  está la sección de la superficie.
- Las **cuevas** piden secciones alrededor del viajero **cuando está a
  más de 3 u bajo el suelo**: un disco de **26 u** y de **−22 a +22 u** en
  la vertical (nunca arriba de 14 u bajo el suelo). La lista se rehace
  solo si el viajero se movió 1,5 u (cuesta unos ms). Las vacías (todo
  roca) se descartan en un isolate con la rejilla (muestras cada 1,2 u,
  margen 1,8 u) y se recuerdan.
- Las secciones de cueva **no dan sombra** del sol (están bajo 14 u de
  roca): dibujarlas en cada cascada de sombra costaba la mitad del cuadro.
- De cada trabajo, las secciones de cueva se muestran de a **2 por
  cuadro** (subir 12 mallas juntas trababa ~45 ms); lo picado, enseguida.
- **Cáscara y neblina.** Hondo en la cueva (de 10 a 14 u bajo el suelo,
  `WorldGame.deepCave`), la neblina se vuelve casi negra (empieza a 7 u,
  tapa ~90 % a 20 u) y una esfera oscura de **20 u** alrededor de la
  cámara (sin luz, de las dos caras) tapa el cielo y la superficie: desde
  abajo el terreno de alturas no se dibuja, y más allá de lo cargado se
  veía el cielo.
- Cuando una sección con cueva toca un costado, se pide la vecina: las
  cuevas nunca quedan abiertas al vacío dentro del alcance.
- Todo en isolates, de cerca a lejos, hasta 2 trabajos a la vez.

**Fundido.** Una sección nueva entra disolviéndose en 0,5 s
(screen-door dither como `lod_fade.glsl`). Hay 8 materiales de
«cobertura» (`terrain.fmat` con `fade_cover` = 1/8 … 7/8) que copian el
estado del material compartido cada cuadro (`copyStateFrom`); una sección
que entra pasa por ellos y termina en el compartido. Al salir del alcance
se disuelve igual antes de soltarse.

## 6. Picar encima

Las operaciones del jugador (§4 de `picar.md`) se aplican sobre la nueva
densidad en el mismo orden; se guardan y se comparten igual. En coop solo
viajan la semilla y las operaciones. Picar dentro de una caverna re-malla
la sección (o las secciones) que toca. La roca dura (80 u) sigue sin poder
picarse.

## 7. Lo que se ve

- **Roca más oscura y natural.** La piedra de la pared de cueva (de las
  redes y del ruido) se multiplica por `caveRockShade` (0,62; 0,64; 0,70):
  gris frío oscuro con el «tono de pared» de §15.3, en vez de lila clara.
- **Sin anillos.** Las paredes salen del ruido, no de esferas. Aun así,
  un espagueti era un tubo perfecto y con las caras planas de la malla se
  leía con anillos: el campo suma una **aspereza** (`roughWave` 3,5 u,
  `roughAmp` ±0,3 u, un noveno valor de la rejilla) que corre la pared.
  (Los túneles de §16 siguen siendo esferas.)
- **Hongos y flores con luz real** (4/8/12 luces, como los de las redes):
  en los **puntos de piso** de cada sección. El isolate los busca en la
  densidad **sin lo picado** (no se mueven al picar): una columna al azar
  por celda de 8 × 8 columnas (1,2 u), cada piso que la cruza (roca abajo,
  ≥ 8 capas de hueco arriba, a más de 15 u bajo el suelo) con
  probabilidad 0,4; viajan en `DigChunkMesh.spots`. El pico arma con ellos
  la lista `CampController.noiseGlow` (1 de cada 5, flor de cueva), a lo
  sumo cada 0,5 s.
- **Rayo de sol** por los pozos, como §16.3.
- **Puntos de techo** (lugar para estalactitas, fuera de alcance por
  ahora): igual que los de piso (hueco abajo, probabilidad 0,35), en
  `DigChunkMesh.spots`; `DigController.ceilingSpots` da los de las
  secciones cargadas.

## 8. Acuíferos (parte 2)

Cada celda del subsuelo de 64 × 64 u (en el plano) y 24 u de alto tiene su
propio nivel de agua (de la semilla). Un hueco de ruido bajo ese nivel se
llena: lagos dentro de las cavernas con el agua de las pozas de §15.3.
Bajo el mar, el nivel es el del mar. Una celda puede no tener agua.

## 9. Menas (parte 2)

Las menas siguen siendo las vetas de `picar.md` §14 (no reaparecen: son
operaciones). En las paredes de las cuevas de ruido se leen mejor:
`wallSpeckRadius` sube de 0,14 a **0,24 u** y la celda de 0,9 a **1 u**,
con el punto en el 0,35–0,65 del medio (dos puntos a 0,7 u o más: entre
sus bordes queda más de una diagonal de la malla y nunca se juntan).
Manchas de 3–12 vértices, ~4 % del volumen. El cristal brilla un poco.

## 10. Rendimiento

- Meta: 60 FPS en GTX 1060 en release, sin tirones al moverse ni al saltar
  la cámara.
- Primera medida (4 090 secciones de 34 u, con sombra, fundido que
  cambiaba la malla cada cuadro): 15 FPS caminando, cuadros de 0,5–1,2 s
  al saltar. Con lo de §5 (26 u, sin sombra, de a 2 por cuadro, lista
  solo al moverse): ver §12.
- El hilo del juego nunca evalúa ruido para mallar; solo para la física
  (decenas de consultas por cuadro, con caché).
- Se mide en release con fotos (§12): media, peor cuadro y cuántos pasan
  de 17,2 ms; y el tiempo de mallado de una sección en el isolate.

## 11. Pruebas

- Determinista: la misma semilla da el mismo campo y las mismas mallas.
- Hay cavernas grandes: en una región de prueba, una componente de hueco
  de ≥ 15 u de ancho y volumen mínimo.
- Túneles conectados: el hueco grande de una zona es una sola componente
  (con los espaguetis), muestreado en rejilla.
- La superficie no se agujerea: a menos de 14 u del suelo el campo es
  macizo; las únicas aberturas son las bocas y los pozos. Nunca hay
  cueva bajo el mar abierto ni bajo la roca dura.
- La rejilla del isolate da lo mismo que el punto suelto.
- Lo que la ocupación descarta no tiene cueva.
- Las bocas bajan: más de 40 % de las redes tienen bajada, termina en un
  hueco del ruido bajo 14 u y la red sigue siendo una sola pieza.
- Acuíferos con nivel propio (parte 2).
- Picar sigue funcionando: una operación sobre una caverna cambia la
  densidad y re-malla.
- Las secciones vecinas comparten la costura (sin rendija).

## 12. Fotos: `ALAS_FOTO_V2=1` con `--foto-cueva <carpeta>`

Busca cerca la caverna queso más ancha (puntos con hueco ≥ 5,9 u entre
24 y 66 u de hondo; la más ancha de las 60 más cercanas) y deja al
viajero en su piso, así se cargan las secciones como al jugar. Fotos:
`caverna_queso` (vista amplia desde un costado), `tunel_espagueti` (hueco
de espagueti con queso macizo, que no sea de una red de §16, mirando a lo
largo del eje), `mena_pared` (la pared de la caverna con más puntos de
mena), `entrada` (una boca con bajada, desde afuera) y, en la parte 2,
el lago. Después camina 10 s por la caverna y salta de la superficie a
la caverna; `foto_v2.txt` dice la media, el peor cuadro, los cuadros
lentos con lo que tardó cada parte y el mallado en el isolate.
