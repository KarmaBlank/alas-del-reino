# Spec: Primera persona, manos a la vista y tala con feedback

Estado: **Aprobado** (pedido del dueño, 2026-12-07). Las preguntas
abiertas (§7) van con mi recomendación, que es lo que se implementa
mientras el dueño no diga otra cosa.

Toca: `mount.md` §2 (cámara), `recursos.md` §5.2–5.4 (golpe, golpes por
árbol, caída) y la vista de 1.ª persona de la antorcha (§7.3) y la caña
(`pesca_y_cocina.md` §4).

## 1. Qué pidió el dueño

1. **Cámara**: la 1.ª persona se ve muy baja («puede que sea el tamaño
   del personaje»); falta proporción con el mundo, la hierba, los árboles
   y los animales. El juego se piensa **en 1.ª persona por defecto**, con
   la opción de alejar a 3.ª. **Al montar**, 3.ª persona.
2. **Manos a la vista** en 1.ª persona con lo que llevas (herramienta,
   arma o antorcha).
3. **Tala con feedback**: golpe de hacha **horizontal** (tajo de
   leñador); que se vea que golpeas el árbol (astillas, sacudida) y que
   **se va rompiendo** («para eso se hizo en voxels»); al final se rompe
   y **cae con física** (paso fijo).

## 2. Escala del viajero

Medido en el juego de hoy (antes del cambio):

| Qué | Alto | Respecto a los ojos (0,245 u del suelo) |
|---|---|---|
| Viajero | ~0,27 u | — |
| Hierba | 0,14–0,5 u | hasta 2× los ojos |
| Roble / árbol alto | 5–8 / 9–14 u | 20–57× (en la vida real, ~12×) |
| Ciervo (largo) | 0,35 u | más largo que el viajero alto |

El viajero es diminuto para el mundo (que ya está hecho a su escala de
árboles, aves y monturas). Se corrige **agrandando solo al viajero**:

- **Escala del viajero = 1,8** (`TravelerBody.scale`). Mide ~0,49 u y sus
  ojos quedan a **~0,44 u** del suelo: un roble de 5–8 u es 11–18 veces
  la altura de los ojos (como en la vida real), la hierba común (0,14–0,34
  u) llega de la rodilla al pecho y la más alta a los ojos (prado alto),
  un ciervo de 0,35 u queda como un corzo.
- **La física no cambia**: el cuerpo físico sigue con su centro a 0,12 u
  de los pies, su radio y sus velocidades. Solo se agranda el dibujo: el
  modelo se escala desde los pies (la raíz sube `0,12·(1,8 − 1)`) para
  que no se hunda. Montado, la pelvis queda en la montura (la raíz no
  sube; fundido con el montar).
- Lo que sale del tamaño del viajero escala con él: ojos (`eyeHeight ×
  1,8` sobre la altura de la cadera), pecho (desde donde se mide el
  alcance de la E: 0,35 → **0,55 u**), punto del golpe del hacha, altura
  del tajo en el árbol (**0,2 u** del suelo, a la cintura) y la cámara de
  3.ª persona (distancia y altura × 1,8).
- **Animales de caza** a escala con la vida real respecto a los ojos
  nuevos (`pesca_y_cocina.md` §13.1): conejo 0,07 → 0,12, jabalí 0,24 →
  0,36, faisán 0,08 → 0,14, zorro 0,16 → 0,2, uro 0,43 → 0,75, pato 0,09
  → 0,15. Ciervo, cangrejo y gorrión ya están bien.

## 3. Cámara

- **1.ª persona por defecto** al empezar (al reaparecer se respeta lo que
  elegiste a pie). **F3 cambia la vista** (§3.2); la rueda ya no.
- *(Reemplazado el 2026-12-30: montado también se empieza en 1.ª, §3.4.)*
  **Al montar se pasa a 3.ª** con cualquier montura: el ave o una
  criatura de tierra, agua o anfibia (`criaturas.md` §7.3.3; la
  transición de 0,25 s de siempre). Lo
  que elegiste a pie se guarda: al desmontar vuelves a eso (la vista de
  frente no se guarda: al montar o bajar queda detrás). **Desde §3.3, a
  pie es siempre 1.ª y al bajar se vuelve a 1.ª.** Montado, F3
  todavía puede entrar a 1.ª (los ojos sobre la cabeza del ave,
  `mount.md` §2).
- Ojos a pie: `0,12·(1,8 − 1) + 0,125·1,8 = 0,32 u` sobre el centro del
  cuerpo (0,44 u del suelo). Montado: `0,125·1,8` sobre la montura, más
  la subida sobre la cabeza del ave de §2.
- **Sacudida al golpear** (`recursos.md` §5.2): 0,035 rad de giro y
  0,02 rad de cabeceo al impacto, que se apagan en 0,15 s (resorte
  crítico). Solo en 1.ª persona; en 3.ª, la mitad.

### 3.1 La 3.ª persona entre rocas (prueba de 517606a, 2026-12-07)

El dueño, entre rocas, vio la cámara dentro de la roca o detrás de ella:
el viajero no se veía y solo flotaba el objeto de la mano. Además la
rueda alejaba hasta ×5,5 (~13 u a pie) y el viajero quedaba diminuto.

- **La cámara no entra en rocas, troncos ni lomas**
  (`CameraClearance`): del pecho del viajero a donde quiere ir la
  cámara se prueban **8 muestras**; en la primera tapada (bajo el
  terreno + 0,05 u, o una esfera de 0,06 × tamaño que toca una roca,
  un tronco o una copa, `FlightWorld.obstaclePush`) la cámara queda
  media muestra antes. Se acerca **al instante** y se vuelve a alejar
  con el suavizado de siempre. Solo en 3.ª persona (a pie y montado);
  los cuerpos de las criaturas siguen en `combate.md` §18.15.
- **Sin temblor** (2026-12-09, el dueño en un hoyo picado: «empiezo a
  temblar muchísimo»): el ojo que sigue al viajero es el **sin
  recortar**; el recorte se aplica aparte. Antes se guardaba el ojo
  recortado: al cuadro siguiente se alejaba, volvía a chocar y se
  recortaba de a 1/8 del brazo, sin parar, siempre que hubiera suelo
  detrás (un hoyo, una zanja). Entre la última muestra libre y la
  primera tapada se busca el borde por **bisección** (8 pasos) y la
  cámara queda 1/16 del brazo antes; ese largo baja al instante y vuelve
  a subir con 4/s (`CameraClearance.reachFine` y `follow`,
  `camera_clearance_test`).
- **Tope del alejamiento a pie: ×2,0** (~4,7 u). Montado, ×5,5 como
  antes. Al bajarte con más alejamiento, se ajusta al tope. (Desde §3.2
  la rueda no aleja: el alejamiento queda en ×1 y solo lo mueven la
  foto del arco y la galería de aves.)

### 3.2 F3 cambia la vista; la rueda es la barra (pedido del dueño, 2026-12-09)

Tras probar la v0.4.0: «el cambio de vista ya no sea con la rueda del
ratón, sino con F3, como el botón de Minecraft. Voy corriendo, le doy a
la rueda para cambiar de arma y me hace zoom en lugar de cambiar el
arma». La rueda solo recorría la barra con los pies en el suelo; en el
aire de cada paso de carrera, en un salto o nadando caía al zoom.

- **La rueda nunca hace zoom ni cambia la vista.** A pie (caminando,
  corriendo, saltando, cayendo o nadando, con o sin algo en la mano)
  **siempre recorre la barra** (o gira lo que se coloca). Construyendo
  sigue haciendo lo de la obra (`construccion.md`). Montado no hace
  nada. Mayús + rueda tampoco hace zoom ya.
- **F3 alterna la vista**, a pie y montado, en este orden:
  **1.ª persona → 3.ª detrás → 3.ª de frente → 1.ª**.
  - Entrar o salir de 1.ª usa la transición de 0,25 s de siempre.
  - De detrás a de frente la cámara **corta** al otro lado (como el
    botón de vista de los juegos de bloques): girar alrededor pasaría
    por el cuerpo del viajero.
  - **De frente**: la cámara queda delante del viajero, a la misma
    distancia y altura que detrás, mirándole la cara. El ratón la gira
    igual que detrás (sigue el mismo rumbo) y WASD camina según ese
    rumbo, así que W camina hacia la cámara. No sigue la inclinación
    del vuelo ni se pone sobre el hombro al apuntar.
- Distancia de la 3.ª persona: **fija** (×1, ≈1,3 u a pie, ×2,6
  montado en el ave). No hace falta otra tecla de zoom.
- Código: `CameraView` (`flight/domain/CameraView.cs`, con tests) y
  `FollowCamera.cycleView`.

### 3.3 A pie, siempre 1.ª persona (pedido del dueño, obra-v3, 2026-12-18)

Tras jugar obra-v3 6750c02: «si no vas en montura, no se puede pasar a
tercera persona».

- **A pie, la vista es siempre 1.ª persona.** F3 no hace nada a pie
  (ni caminando, ni nadando, ni cayendo).
- **Montado** (el ave o cualquier criatura) F3 alterna como en §3.2:
  1.ª → 3.ª detrás → 3.ª de frente → 1.ª. Al montar se pasa a 3.ª.
- **Al bajar se vuelve a 1.ª**, sin importar la vista que llevabas
  montado. (Antes se volvía a lo que tenías a pie, que podía ser 3.ª.)
- Las herramientas de fotos y el tráiler pueden seguir poniendo 3.ª a
  pie desde el código (`FollowCamera.zoom`, `footFirstPerson`): no son
  del jugador.
- Código: `RideCameraMode.canCycle` (el F3 de `WorldGame.cycleView`);
  test en `MountCameraTest.cs`.

### 3.4 Montado, en primera persona (2026-12-30, pedido del dueño)

«Ahora las monturas sean en primera persona, que se pueda cambiar con el F3.»

- Al montar cualquier cosa se empieza en 1.ª. F3 pasa a 3.ª y de vuelta, y se
  recuerda para la próxima montura (`RideCameraMode`).
- **Los ojos van 0,2 u más altos** que a pie, como en un caballo: la cabeza de la
  criatura queda abajo y no tapa el camino.
- **La mano va quieta**: sigue al ojo y no al lomo; antes temblaba con cada paso
  (`HandView.Seated`). El brazo nunca se estira más que su largo, tampoco al subir
  con el gancho (`MostReach`).
- Lo que se golpea o se pica llega **hasta donde llega la herramienta**: la
  distancia sale de la mano, no de los pies de la montura (`RockTuning.PickReach`,
  0,9 u hasta la cara de la piedra). Desde una alta, el suelo queda lejos.

### 3.5 El brazo mide lo que mide (2027-01-01, dueño)

«De repente se alargan demasiado los brazos. Debería haber un límite anatómico por bones.»

La mano se dibuja en el espacio de la vista y el hombro es el del cuerpo. Para unirlos, cada
hueso de la manga se estiraba, entre los dos hasta 11 largos. Ahora:

- El antebrazo no pasa de 1,25 largos y el brazo de arriba, de 4; su punta queda siempre
  fuera del cuadro.
- Si la mano queda más lejos que el brazo, **todo se acerca al ojo por su rayo**
  (`OwnBody.Within`): en pantalla la mano y lo que lleva se ven igual, y el brazo alcanza.
- El codo no cambia de lado de un cuadro al otro.

**Nadar.** El cuerpo nada acostado con la cabeza en los ojos: el hombro quedaba pegado a la
cámara y el brazo cruzaba la vista. En 1.ª persona las manos van por `SwimHands`, con la
misma fase que el cuerpo: arriba, crol; abajo, braza; quieto, reman despacio. **Montado en
una criatura que vuela**, los brazos van sueltos a los lados, como en tierra.

Pruebas: 20 000 posiciones al azar sin que ningún hueso pase de su largo, y la brazada sin
saltos (`Quejas0291Test`). Fotos: `WL_BRAZOS=1 --foto-nado`.

## 4. Manos a la vista (1.ª persona)

- **Dos antebrazos con mano** (manga de la túnica, piel, puño) pegados a
  la cámara, del mismo estilo facetado que el viajero. Se dibujan solo en
  1.ª persona (fundido con la transición: se esconden por debajo de la
  vista al pasar a 3.ª, no desaparecen de golpe).
- **Mano derecha**: lo que está en la casilla elegida de la barra. Hacha,
  caña o lo que traiga su propio modelo de vista (el combate puede poner
  el arma, `combate.md`, con `HandView.rightItem`). Las bayas y los
  peces se ven en la mano (§12.2). Con algo sin modelo (un objeto para
  colocar, otra comida) la mano va vacía y cerrada, baja.
  Con la mano vacía no se ve (aparece al recoger: baja hacia el objeto).
- **Mano izquierda**: la antorcha si está prendida (§7.3 de recursos); si
  no, no se ve. Con la derecha libre, la antorcha va **abajo a la
  derecha** (donde iría una herramienta); con algo en la derecha, abajo a
  la izquierda, en espejo.
- **Dónde y de qué tamaño** (revisión del 2026-12-07: la antorcha salía en
  el centro, alta, tapando media vista, y el puño era un bulto): como en
  los juegos de 1.ª persona, lo que llevas va **abajo a la derecha**, a
  (0,085; −0,092; 0,15) u de la cámara (derecha, arriba, adelante),
  medio fuera del borde, con brazos y objeto a **× 0,72**. Herramientas y
  antorcha van inclinadas hacia adelante (0,75 y 0,6 rad) y hacia afuera:
  la punta queda bajo el centro de la vista, nunca encima.
- **Mano reconocible**: palma, dedos doblados al frente (un tono más
  oscuro) y pulgar del lado de adentro; muñeca más fina que la manga.
- **Unida al cuerpo** (tercera revisión, 2026-12-07: «se ve como
  volando»; el antebrazo terminaba a media pantalla en un puño azul
  cortado con picos). El corte era el **plano cercano de la cámara**
  (0,1 u): la manga, corta, llegaba hasta él. Ahora:
  - La manga es **larga** (muñeca, puño de la manga más oscuro y manga
    que se ensancha hacia el codo) y sale por la esquina de abajo a la
    derecha: el borde de la pantalla la corta, nunca se ve su final.
  - Todo va **× 1,35 más lejos y más grande** (en pantalla se ve del
    mismo tamaño) y el antebrazo sale más de lado que hacia atrás
    (0,55; −0,6; −0,58): la manga cruza el borde de abajo antes de
    llegar a 0,1 u con cualquier campo de visión (hasta 100° + 16° de
    velocidad). Lo comprueba `HandPoseTest.cs`.
  - **Luz del mundo**: los brazos no son más claros que el entorno
    (colores un poco más apagados, sin brillo metálico) y se oscurecen
    de noche con él (× 0,92 de día; − 0,55 de noche, − 0,3 con la
    antorcha prendida).
  - **Colores en lineal** (2026-12-08, «mano blanca bajo el sol»): el
    motor toma `baseColorFactor` como lineal; la piel escrita en sRGB
    (0,8; 0,6; 0,47) salía casi blanca al sol. Ahora: piel #c4906c,
    dedos #aa7656, manga #2e4f8a y su puño #203a66, pasados a lineal
    (^2,2) y × 0,8 (como la tierra arada de `granja.md`).
- **La pose** (segunda revisión, 2026-12-07: salía un brazo azul
  horizontal desde la izquierda): el eje X del nodo de la cámara de
  flutter_scene es la **derecha** de la pantalla (arriba × adelante); se
  usaba adelante × arriba, que es la izquierda. En guardia el antebrazo
  sale del puño hacia la esquina de abajo a la derecha (atrás, abajo,
  derecha) y la herramienta apunta arriba y adelante, apenas hacia el
  centro, **de perfil** (el filo hacia adentro): se distingue el hacha
  del pico. La herramienta va fija en el puño; el brazo pasa de la
  guardia al tajo. Lo comprueba `pruebas/Features/Player/HandPoseTest.cs`.
- **Todo lo que se empuña se ve**: lo que no trae modelo propio (azada,
  regadera, espada, lanza, maza, arco, balde, caña) usa
  `ResourceMeshes.held`, con el mismo agarre que el hacha.
- **Con un arma** (espada, lanza, maza, arco) la mano sigue la pose del
  combate (`combate.md` §4.6, `HandView.weapon`): preparación, barrido y
  vuelta, también al aire; el arco se tensa y da un tirón al soltar.
- **No se ven las manos** en la pantalla de inicio ni en la vista de obra
  (B, cámara libre).
- **Movimiento procedural** (fórmulas, `alas-del-reino-animacion-
  procedural`):
  - Respiración: sube y baja 3 mm a 0,25 Hz.
  - Paso: con la cadencia del cuerpo, la mano dibuja un ocho (± 9 mm de
    lado, 7 mm hacia abajo al pisar, ± 3 mm adelante y atrás) y se
    alabea ± 0,035 rad; más grande al correr (× 1,8).
  - Inercia: al girar la vista, las manos se quedan atrás (resorte, hasta
    0,1 rad, también al mirar arriba o abajo) y vuelven.
  - En el aire y deslizando, **quieta** (§12.1, 2026-12-13): sin paso,
    sin subir ni atrasarse al saltar o caer (antes subía 2 cm y se
    atrasaba hasta 18 mm). Al aterrizar, un golpe hacia abajo de 12 mm
    que se apaga en 0,2 s.
  - Las distancias son a la escala de antes; en la vista van × 1,35
    como todo el brazo.
  - Cambiar de casilla: la mano baja fuera de la vista (0,15 s), cambia el
    objeto y sube (0,15 s).

## 5. Tala con feedback

### 5.1 Tajo horizontal

El golpe de 0,65 s de `recursos.md` §5.2 cambia de arco vertical a
**tajo horizontal**, de derecha a izquierda a la altura de la cintura,
como un leñador:

| Tramo | Tiempo | Qué pasa |
|---|---|---|
| Carga | 0–0,25 s | el hacha va atrás y a la derecha (hombro gira 70° hacia atrás), el torso gira 30° a la derecha, el filo queda horizontal |
| Tajo | 0,25–0,35 s | barre hacia la izquierda en curva *ease-in* cúbica; el torso devuelve el giro; **impacto a 0,33 s** |
| Rebote | 0,35–0,65 s | si pegó, el hacha rebota un 15 % del barrido (resorte) y vuelve a la guardia; si falló, sigue el barrido sin rebote |

Las mismas curvas (dominio puro, `ChopSwing`) mueven el brazo del
viajero en 3.ª persona y las manos de la vista en 1.ª.

### 5.2 Se ve que golpeas

- **Astillas**: 6–10 por golpe (como hoy) más **cubitos de madera**
  (§5.3) que saltan del lado del golpe.
- **Hojas**: cada golpe a un árbol suelta 4–8 hojas desde la copa (del
  color de la copa) que caen girando con el viento. El último tercio de
  los golpes suelta el doble.
- **Sacudida** de la cámara (§3) y el «tock» de siempre.
- **La copa no se mece todavía** (ver §7, pregunta 2).

### 5.3 Se va rompiendo: el corte en voxels

- En el tronco, a la altura del tajo, aparece una **franja de voxels**:
  un anillo de cubitos de corteza (12 alrededor × 3 de alto × 2 de hondo,
  hasta 72) pegado a la superficie del tronco (radio × 1,02), con el
  color de la corteza y la madera clara adentro.
- Cada golpe **arranca los cubitos** del lado golpeado, de afuera hacia
  adentro: salen volando como partículas con física (paso fijo, rebote
  en el suelo, fundido al morir) y dejan ver la cuña oscura de la muesca
  que ya existe (`recursos.md` §5.3), cada vez más honda. Cuántos se van
  sale de `golpes / golpes_para_derribar`: al último golpe queda un
  puente fino del lado opuesto (la bisagra).
- Determinista: el orden de qué cubitos se van sale del lado del golpe y
  del id del árbol. Mismo resultado en coop.
- La franja nace con el primer golpe (los cubitos crecen de 0 en 0,15 s)
  y, si la muesca se cierra (60 s sin golpes), se vuelve a llenar con
  fundido. Cuando el árbol cae, los que quedan se van con el tronco o
  quedan en el tocón (según el lado del corte).

### 5.4 Cae con física

Sin cambios de `recursos.md` §5.4 (bisagra y cuerpo rígido a paso fijo).
La dirección de caída sigue siendo la opuesta a la muesca, que ahora es
el lado de los cubitos arrancados.

## 6. Presupuesto (GTX 1060, 60 FPS)

| Qué | Draws | CPU por cuadro |
|---|---|---|
| Manos y objeto de vista (piezas de malla chicas) | ≤ 6 (solo en 1.ª) | ≤ 0,02 ms |
| Franja de voxels (todos los árboles golpeados, instanciada) | 1 | ≤ 0,02 ms (solo cambia al golpear) |
| Cubitos y hojas que vuelan | 0 (partículas de siempre, ≤ 600) | dentro de §5.8 |

- Sin reservas de memoria por cuadro en las manos ni en la franja.
- Nada aparece de golpe: manos, franja y cubitos con fundido.

## 7. Preguntas abiertas (con mi recomendación)

1. **¿Agrandar también aves, criaturas y muebles?** Con el viajero × 1,8
   el ave más chica (cuerpo 0,69 u) queda 1,4 veces el alto del viajero
   (un caballo grande). *Recomiendo* dejarlas así y mirarlo en el juego;
   si se ve chica, subir el rango de tamaño del ave a 0,8–1,3. El lecho y
   la fogata quedan chicos para un viajero más alto: *recomiendo*
   agrandarlos × 1,5 en otra pasada. Las criaturas son de su sesión.
2. **Copa que se mece al golpear**: los árboles son instancias de la
   escenografía y no se pueden mover de a uno. *Recomiendo* un «doble»:
   al primer golpe la escenografía esconde ese árbol
   (`SceneryPresence.scaleOf` = 0) y se dibuja el mismo prototipo como
   malla propia, partida a la altura del corte; la parte de arriba se
   mece con un resorte y al final es la que cae (con su copa). Necesita
   una API chica en `SceneryRenderer` (prototipo y transformación de un
   id), coordinada con la sesión de la escenografía.
3. **Ver el propio cuerpo al mirar abajo** en 1.ª persona: *recomiendo*
   que no por ahora (las manos alcanzan; el cuerpo entero choca con la
   cámara cerca del suelo).

## 8. Pruebas (dominio)

- `TravelerBody`: ojos, pecho y raíz con la escala; montado, la raíz no
  sube.
- `ChopSwing`: el tajo carga a la derecha, barre a la izquierda, el
  impacto es a 0,33 s, el rebote solo si pegó, sin saltos (continuo).
- `HandSway`: respiración y ocho del paso acotados; la inercia vuelve a
  0; cambiar de casilla baja y sube sin saltos.
- `NotchVoxels`: con 0 golpes no falta ninguno; con más golpes faltan más
  y siempre del lado golpeado; al último queda la bisagra; mismo
  resultado con la misma semilla.

## 9. Implementado (2026-12-07)

- Dominio (Dart puro, probado en `pruebas/Features/Player/PrimeraPersonaTest.cs`):
  `player/domain/TravelerBody.cs` (escala ×1,8, ojos, pecho, alcance,
  altura del tajo), `player/domain/HandSway.cs` (respiración, ocho del
  paso, inercia, aire y aterrizaje, cambio de casilla),
  `resources/domain/ChopSwing.cs` (tajo horizontal con rebote) y
  `resources/domain/NotchVoxels.cs` (franja 12 × 3 × 2).
- Cámara (`FollowCamera.cs`, `WorldGame.cs`): 1.ª persona por
  defecto, 3.ª al montar y vuelta a lo de a pie al desmontar; sacudida
  `cameraKick` al pegar (mitad en 3.ª). Ojos de `TravelerBody`.
- Modelo (`TravelerModel.cs`): raíz escalada ×1,8 y subida para que
  los pies no se hundan (montado no).
- Manos (`player/presentation/HandView.cs`): dos antebrazos con manga y
  puño en la capa sin reflejo y sin sombra; `rightItem`/`leftItem` son lo
  que se ve en cada mano (el combate puede poner su arma). La luz de la
  antorcha sale de `HandView.flameAt` en 1.ª persona.
- Tala (`CampController.cs`, `CampView.cs`): el brazo de 3.ª y las
  manos de 1.ª usan la misma `ChopSwing`; astillas, 4–8 hojas por golpe
  (el doble en el último tercio) y la franja de voxels (una tanda
  instanciada, 1 draw; se rehace solo al cambiar la hondura). El corte y
  el tocón quedan a `ResourceNode.cutHeight` (0,2 u, máx. ⅕ del árbol).
- Fauna (`GameAnimals.cs`): conejo, jabalí, faisán, zorro y uro a la
  escala nueva. **Pendiente**: el pato (`PondLife.cs`, lo tenía otra
  sesión abierto), aves y muebles (§7).

## 10. Agacharse (2026-12-07, pedido del dueño)

- **Mantener C** agacha; al soltarla te levantas. Solo a pie, en el
  suelo y fuera del agua (montado, nadando o en el aire, no).
- Todo con un resorte (12/s, sin saltos, `Crouch`): los ojos bajan al
  **58 %** de su altura sobre los pies (de ~0,44 a ~0,26 u, dentro del
  pasto alto); el cuerpo dobla rodillas, adelanta el torso y baja la
  raíz (`TravelerModel.crouch`).
- **Más lento**: el 45 % de caminar; con Shift agachado no corre.
- **Te escondes** (`criaturas.md` §4.5.x y §5.2.1): agachado cuentas
  como `PlayerMotion.crouched` (te oyen menos y la confianza sube
  acercándote así). Si además estás dentro de una mata de pasto alto o
  junto a un arbusto que llegue al 80 % de tus ojos agachados
  (`Crouch.hidden`, alto de la cubierta de `CampController`), las
  criaturas no te ven y te oyen a la mitad.
- Antes la C largaba carreras: ahora se largan cruzando el rayo de un
  santuario despierto (`coop_loop.md` §3.1, `guia.md` §4).
- Pendiente: agacharse con el mando (sugiero clic del stick izquierdo).

## 11. Agarrar con la mano (2026-12-07, pedido del dueño)

Al recoger, en 1.ª persona la mano libre se estira, se abre y se cierra
cuando el objeto le llega volando (`recursos.md` §5.9, `GrabGesture`,
`HandView.grab`). `HandView.grabAt` es a dónde vuela lo recogido.

## 12. Mano quieta y comida en la mano (2026-12-13, pedido del dueño)

Estado: Aprobado (pedido del dueño; detalles decididos por la sesión
mientras duerme, anotados aquí).

### 12.1 Mano quieta al saltar y al deslizarte

- El ocho del paso (§4) es **solo con los pies en el suelo y sin
  deslizar**. Al saltar, caer o deslizarte (`FlightState.sliding`) el
  paso se apaga con un resorte de 0,08 s (no se corta de golpe) y la
  mano queda quieta: sin ocho, sin alabeo.
- Tampoco se atrasa al subir o caer ni sube «para equilibrar» (lo que
  hacía antes en el aire): era lo que se leía como «a lo loco». Queda la
  respiración (3 mm) y la inercia al girar la vista (la mueve el
  jugador).
- Al aterrizar el golpe hacia abajo es más chico: 12 mm (antes 25) y se
  apaga en 0,2 s.
- Lo comprueba `hand_sway_test.dart`: saltando o deslizándose a toda
  carrera, la mano no se mueve más de 4 mm.

### 12.2 Bayas y peces en la mano

- Con bayas (`Items.baya`) o un pez (`pez_*`) en la casilla elegida se
  ven **en la mano derecha**, en 1.ª y en 3.ª persona, para que se
  entienda que se le pueden dar a una criatura (`criaturas.md` §17.10.4).
- Mallas facetadas en `ResourceMeshes.held` (así la vista las toma
  sola):
  - **Bayas**: un racimo de tres bayas rojas con un tallo y una hoja.
  - **Pez**: cuerpo en rombo de 6 lados, aleta de cola y ojo, del color
    de su especie (`FishDef.color`), con la panza más clara. Se lleva
    agarrado de la cabeza, de lado, con la cola en V al frente (agarrado
    del medio, en la vista se leía como un cristal).
- En 3.ª persona van en la mano derecha del cuerpo (`HeldFood`), con el
  antebrazo un poco al frente, como quien ofrece algo. No a caballo de
  otra cosa: se quitan montado en el ave, nadando o con otra cosa en la
  mano.

### 12.3 La mano no se redondea con el planeta (2027-01-01, dueño)

«Encima del titán sigo temblando.» A 12 500 u del centro, las posiciones van en pasos de 1 mm: a un
palmo de los ojos son 2 o 3 píxeles. En tierra quieta casi no se nota; sobre el titán, que se mueve
siempre, la mano vibraba sin parar.

- La mano y lo que lleva se ubican **desde los ojos** (`Node.EyeAt`, `Node.FromEye`) y se dibujan con
  `liso_ojo.gdshader`. Mismos colores que antes.
- Lo demás resta la cámara antes de girar (`WL_POSITION`), sin otro redondeo.
- Medido sobre 40 cuadros seguidos (`WL_RAFAGA`, a 960 × 540): la mano temblaba 0,76 px de media y
  2,4 en los peores; ahora 0,01 y 0,03.

## 13. Comer se ve (2026-12-30, pedido del dueño)

«No sabía que estaba comiendo.» La mano sube a la boca en 0,34 s, tres mordiscos
(0,42, 0,78 y 1,14 s) y baja; dura 1,6 s. En cada uno la comida se achica, salen
migas de su color y se oye el mordisco. Se gasta y llena **al tragar**, en el
último: si cambias de mano antes, no se pierde. Igual en 3.ª persona y para los
amigos (`EatGesture`).

**Forma de cada plato**: lo asado va en un palo con tres bocados y lo de olla en un
cuenco, del color del plato (`FoodMesh`). Antes caía en el guijarro de respaldo y
parecía que comías una piedra.
