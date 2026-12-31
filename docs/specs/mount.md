# Spec: Primera/tercera persona y ave montura

Estado: **Aprobado** (2026-12-04, con las cuatro propuestas de §8 y las
alas hacia atrás en picada, §4).

Código previsto: `src/Features/Mount/{domain,presentation}` (ave y
montar), `src/Features/Flight/Domain/` (caminar, saltar, caída libre),
`flight/presentation/FollowCamera.cs` (primera persona).

## 1. Objetivo

Recorrer el mundo a pie, en primera o en tercera persona. Volar lejos
sobre un ave grande que es tu compañera: te espera, viene cuando la
llamas y te atrapa en el aire. Todo se siente suave y nada castiga.

## 2. Cámara: primera y tercera persona

> 2026-12-07: a pie se empieza en 1.ª persona y al montar se pasa a 3.ª;
> escala del viajero y ojos en `primera_persona.md` §2–3.

- **F3** (desde 2026-12-09, `primera_persona.md` §3.2; antes la rueda
  pasado el acercamiento mínimo): alterna **primera persona** (a la
  altura de los ojos del viajero), 3.ª detrás y 3.ª de frente.
- El paso entre las dos dura 0,25 s, con un fundido rápido del cuerpo
  del viajero para que la cámara no lo atraviese. Nada cambia de golpe.
- En primera persona el mouse mira (horizontal libre, vertical −85°…+85°),
  y **W va hacia donde miras**. El cuerpo gira con la mirada.
- Montado, en primera persona se ve la cabeza y el cuello del ave por
  delante, y en tercera persona la cámara se aleja para que quepa el ave.
  - 2026-12-05 (pedido del dueño: «hay monturas que en primera persona no
    dejan ver»): los ojos suben hasta quedar un poco por encima de lo más
    alto de la cabeza del ave, con la cresta (`BirdModel.headTop`, +0,08 ×
    tamaño). La subida se suaviza (15 % por cuadro) para que el cabeceo
    del ave no la haga saltar.

## 3. A pie: caminar, correr, saltar

Ya existe en el modo `grounded` (caminar 2,2, correr con Shift 4,2,
saltar con Espacio 3,2). Se cambia lo siguiente:

- En el suelo **W/S/A/D mueven en relación a la cámara** (como en
  cualquier juego en tercera persona). El viajero gira suave hacia donde
  camina. Hoy A/D lo giran sobre su eje.
- Al arrancar y frenar hay aceleración (0,15 s): no se detiene en seco.
- El salto alcanza unas 0,7 u, una vez y media la altura del viajero.
- **¿Las alas propias se quedan?** Ver §8, pregunta 1.

## 4. El ave

- Un ave grande y redonda, de unas 2,5 u de punta a punta de ala (unas
  12 veces el viajero). Se arma con primitivas, como el viajero, en
  colores del mismo estilo (cel, contorno).
- **Toda su animación es procedural**: aleteo según el empuje, alas
  abiertas al planear, cuello que mira a donde va, patas que se recogen
  al volar. En el suelo respira, mueve la cabeza, se acicala y da
  pasitos, con un temporizador al azar para cada cosa (la semilla es
  fija, así es determinista).
- **En picada las alas se van hacia atrás solas** (pedido del dueño): el
  barrido de las alas sale de la física, no de una animación fija. La
  presión del aire (∝ rapidez², con la inclinación hacia abajo) empuja
  las alas hacia atrás y las pliega contra el cuerpo; al salir de la
  picada se vuelven a abrir con un resorte amortiguado. Lo mismo pasa
  con los brazos y las alas de luz del viajero en caída libre.
- **Física a paso fijo**: el ave corre en el mismo bucle de 120 Hz que
  el viajero (`flight.md`, «Física a paso fijo»).
- Montada, el ave usa la física de vuelo que ya existe (planeo, aleteo,
  picada, techo suave), con sus propios números:
  - crucero 7 (el viajero va a 4,5), tope 26;
  - sin cargas de aleteo: aletea cuanto quieras;
  - techo alto (como el nivel 5).
  Así cruzar el planeta no es un suplicio.

## 5. Montar y desmontar

- **Montar**: a menos de 1,5 u del ave aparece un aviso `E Montar` sobre
  ella. Con E el viajero salta a su lomo en una curva de 0,4 s, sin
  teletransporte.
  - El dueño dijo que se monta «por el lado». Propuesta: el aviso sale
    desde cualquier lado, y si estás frente a la cabeza el viajero da la
    vuelta solo. Ver §8, pregunta 2.
- **Desmontar con E** en cualquier momento:
  - En el suelo: el viajero baja a un costado.
  - En el aire: el viajero sale con la velocidad del ave y pasa a
    **caída libre** (§6). El ave sigue sola, planea en círculos y espera.

## 6. Caída libre y clavado

- Al soltarte en el aire caes con los brazos abiertos (*skydive*):
  gravedad 7, velocidad final ≈12, y W/A/S/D te mueven un poco hacia los
  lados.
- **Picada (W sostenido)**: brazos pegados, cabeza abajo, velocidad
  final ≈30. Las líneas de viento y la cámara reaccionan como en la
  picada de vuelo.
- Si caes al agua desde la picada, entras de clavado y buceas un poco
  (como la zambullida de `water.md` §6).
- Caer al suelo no hace daño (juego chill). Por encima de cierta
  velocidad el viajero rueda, con animación procedural, y se levanta.

## 7. Llamar al ave

- **E** (sin el ave cerca para montar) **la llama**. El ave viene volando
  sola desde donde esté, aunque esté lejos, y no aparece de golpe:
  - Si está a más de 400 u, entra volando desde el borde de la niebla en
    la dirección donde estaba.
  - Su ruta es la física de vuelo con un piloto simple: rumbo a ti,
    subiendo por encima del terreno.
- **En el suelo**: aterriza a unos 2 u de ti, de frente, y espera.
- **En caída libre**: se pone debajo de ti, igualando tu velocidad, y te
  **atrapa**. Montas solo cuando la distancia baja de 0,8 u. El piloto
  predice dónde estarás en 1 s, así que llega aunque caigas rápido.
  - Si no llega antes de que toques el suelo, no pasa nada: aterriza a
    tu lado.
- Mientras viene, una señal suave en el borde de la pantalla dice desde
  dónde llega.
- Si estás sin ave y no la llamas, se queda donde la dejaste. Si te
  alejas más de 2000 u, vuelve sola a buscarte. Ver §8, pregunta 3.
  - **Reemplazado por §15 (Aprobado, 2026-12-07)**: se queda en un radio
    a tu alrededor, te sigue por arriba si quedas lejos y la X la llama.

## 8. Decisiones del dueño (aprobadas las propuestas)

1. **Alas propias**: hoy el viajero vuela con sus alas de luz (niveles
   1–5). Con el ave, ¿el viajero conserva su planeo propio, más corto,
   para jugar con la caída libre, o el vuelo largo es solo con el ave?
   Propuesta: se queda con un **planeo corto** (las alas de luz se
   abren con Espacio en caída libre) y sin aleteo; volar lejos, con el
   ave.
2. **Montar por el lado**: ¿solo por los costados o desde cualquier lado?
3. **Si te alejas del ave**: ¿vuelve sola a buscarte, o se queda
   esperando hasta que la llames?
4. **Primera persona**: ¿con la rueda (al pasar del acercamiento
   mínimo, como propongo), o con una tecla aparte (V)?

## 9. Multijugador (después)

El estado del ave es parte del estado del jugador: posición, velocidad,
modo (esperando, viniendo, montada, en círculos) y semilla de sus
animaciones. Se serializa como `FlightState`.

## 10. Rendimiento

- Ave: unas 30 primitivas, un solo nodo raíz, sin sombra extra
  proyectada (≤ 0,2 ms de GPU).
- Física y piloto: un paso más del bucle fijo, ≤ 0,1 ms de CPU.
- 60 FPS firmes en release, en la meta de GTX 1060.

## 11. Criterios de aceptación

- F3 pasa de tercera a primera persona y vuelve, sin saltos.
- En el suelo, WASD mueve en relación a la cámara.
- Montar y desmontar con E, en el suelo y en el aire.
- La caída libre y la picada se sienten distintas; el ave atrapa al
  viajero en el aire (prueba: soltarse a 60 u y llamarla).
- Prueba de dominio: el piloto atrapa a un viajero que cae, a 30 y a
  144 FPS, con el mismo resultado.
- Llamarla desde lejos: llega volando, sin aparecer de golpe.

## 12. Implementado (2026-12-04)

Código: `src/Features/Mount/Domain/{bird,bird_pilot,ride}.dart` (reglas,
puras y probadas), `mount/presentation/{bird_model,wing_spring}.dart`,
cambios en `FlightPhysics.cs` (modo `falling`, caminar con `walk`),
`FollowCamera.cs` (primera persona, `project`) y `WorldGame.cs`.

- **Un solo estado del jugador** (`RideState`): viajero + ave + si va
  montado. Corre en el bucle de 120 Hz y el dibujo interpola entre pasos.
- **Viajero sin aleteo** (`canFly: false`): todo lo que deja el suelo
  (saltar, caer de un risco, salir del agua) pasa a `falling`.
  - Brazos abiertos: velocidad final 12 (arrastre ∝ v²). **W**: de
    cabeza, hasta 30. **S**: se abre y frena (8). (El planeo con
    Espacio se quitó en §13: el viajero ya no tiene alas.)
  - A/D giran. Salto ≈ 0,7 u (prueba).
  - Al agua con fuerza: clavado (buceo). Al suelo a más de 9 u/s:
    voltereta de 0,9 s, sin control y sin daño.
  - Las teclas 1–5 (niveles de alas) ya no existen; la progresión se
    replanteará para el planeo y el ave.
- **A pie, WASD según la cámara**: el cuerpo gira hacia donde camina
  (10 rad/s; el ave, 4). En primera persona la vista no vuelve sola.
- **Ave montada**: la física de vuelo de siempre con la física
  del genoma (§13.2: crucero 6 + tamaño, tope 22 + 3·tamaño, cuerpo y
  radio escalados) y
  `birdAbilities` (aleteos sin límite, sin techo). No se zambulle: en el
  agua flota.
- **Ave sola** (`BirdPilot`): seguidor con aceleración ≤ 28 u/s², vuela
  al menos 4 u sobre el suelo salvo al posarse.
  - Llamada en el suelo: llega por arriba y se posa a ~1,7 u, mirándote.
  - Llamada cayendo: apunta con su **lomo** (no su centro: en picada el
    lomo va de lado) a donde estarás, a tu velocidad, y te atrapa a
    menos de 0,8 u. En el juego: llamada a 131 u de altura, te atrapa en
    4,5 s.
  - Te bajas en el aire: da vueltas (radio 10, 15 u sobre el suelo como
    mínimo) 10 s y luego se posa debajo.
  - Más de 400 u: entra desde 380 u, del lado donde estaba, a 30 de
    altura. Más de 2000 u: viene sola (quitado en §15: ahora te sigue
    por arriba desde 60 u).
- **Montar**: «E Montar» a menos de `0,6 + 1,6·tamaño` u (sobre el
  suelo) y **nunca menos de 2 u** (`Ride.mountNear`, 2026-12-06: con el
  ave chica a ~1 u, la E la llamaba en vez de montarla; `recursos.md`
  §5.1); E se revisa antes que el salto. Sube en una curva de 0,4 s que
  pasa por el costado; desde más de 1,5 u, 0,15 s más por cada u extra.
- **Alas en picada**: resorte amortiguado (`WingSpring`, a 120 Hz fijos)
  con objetivo ∝ presión (v²) × qué tan de cabeza va. Ave: hasta
  1,15 rad hacia atrás, con la mano un 40 % más; viajero: hasta 1,3 rad.
  Al abrirse, el resorte las devuelve con un pequeño rebote.
- **Modelo del ave**: ~30 primitivas facetadas (crema, pizarra, rosa,
  pico dorado) con un poco de luz propia (con solo PBR se veía gris como
  una roca). Animación: aleteo con la mano retrasada al brazo, alas
  plegadas en el suelo (brazo atrás, mano doblada hacia adelante), patas
  recogidas al volar, cola que se abre y se inclina con el alabeo,
  cabeza nivelada en vuelo, y en el suelo respira, mira alrededor, se
  acicala y da pasitos (gestos al azar con semilla fija).
- **Cámara**: montado, todo ×2,6 de lejos. F3 →
  primera persona (0,25 s); el viajero se esconde y el ave se ve
  adelante.
- **HUD**: estado (A pie, Caída libre, Picada, Alas de luz, Volando en
  el ave…), «El ave viene volando…», «E Montar» sobre el ave (dentro de
  la imagen) y una flecha en el borde mientras viene.
- Rendimiento: 62 FPS en release, peor cuadro 17 ms, en vuelo montado.
- Prueba: `--prueba-ave` (TEMPORAL) recorre montar, volar, soltarse,
  llamarla y primera persona solo.
- Pendiente: el «fundido» del cuerpo en primera persona es un corte a
  mitad de la transición (el material no tiene transparencia).

## 13. Viajero humano y aves míticas generadas (2026-12-04, pedido del dueño)

Referencia del dueño: una niña agachada sobre el lomo de un águila
gigante, de plumas en capas (bronce, cobre, pizarra), volando sobre las
nubes al atardecer.

### 13.1 El viajero: una persona, sin alas

- Cuerpo con piernas, brazos, torso, cabeza y una coleta, armado con
  primitivas. Mide ~0,28 u. **No tiene alas** (se quitan las alas de luz
  y el planeo corto con Espacio).
- **Todo procedural**, desde el estado de la física:
  - Caminar y correr: zancada según la rapidez (brazos opuestos a las
    piernas, más amplio al correr); saltar: rodillas recogidas.
  - **Caída libre (paracaidista)**: boca abajo, brazos abiertos y
    doblados hacia arriba, piernas abiertas con rodillas dobladas.
  - **Picada**: la presión del aire (∝ v²) lleva los brazos **hacia
    atrás**, pegados al cuerpo, y junta las piernas; con resorte, como
    las alas del ave. S (frenar) abre todo.
  - Montado: agachado sobre el lomo, rodillas dobladas, manos en las
    plumas, inclinado hacia adelante según la rapidez.
  - Voltereta al caer fuerte: hecho bolita; nadar y bucear: brazadas.
  - **Saltar no es picada**: W y S solo cuentan como picada y frenado
    cuando ya baja a más de 6 u/s (`diveFromSink`). Antes, saltar
    caminando con W lo ponía de cabeza.
  - **Cámara cayendo**: sigue solo un 35 % de la inclinación (montado,
    90 %). Apuntar al suelo mareaba.
  - La coleta es una cadena de resortes que el viento empuja hacia atrás.

### 13.2 Aves míticas generadas

- Un **genoma** por semilla (`BirdGenome`, dominio puro, determinista):
  tamaño, paleta, largo de alas, cola (abanico o plumas largas de
  fénix), penacho, cuello, pico y patrón de bandas. Mismas semillas,
  misma ave en cualquier máquina (multijugador: solo se comparte la
  semilla).
- **Tamaño mínimo para montar**: el cuerpo mide al menos 0,69 u de largo
  (2,5 veces el viajero: cabe agachado en el lomo). Rango de escala
  0,65–1,15 (cuerpo de 2,5 a 4,5 veces el viajero, envergadura ~2,2–4 u).
  Con 0,9–1,6 el viajero se veía diminuto. La física (altura del lomo, radio, alcance para montar,
  distancia de la cámara) escala con el tamaño.
- **Paletas míticas**: bronce dorado (la referencia), fénix carmesí,
  escarcha, esmeralda, crepúsculo violeta, obsidiana y brasa, nieve y
  oro, tormenta; con un poco de variación por ave. Algunas tienen las
  puntas encendidas (brillo propio).
- **Plumas en capas** (como la referencia): cada ala lleva coberteras
  en dos filas, secundarias largas y primarias como dedos abiertos en la
  mano; plumas escalonadas en el lomo y un collar en el cuello; cabeza
  de rapaz con ceja marcada y pico ganchudo. Cada pluma es facetada
  (nervio central) con color de base a punta. Las mallas se arman en
  Dart puro (`mount/data`) y se dibujan como pocas mallas con color por
  vértice (pocas llamadas de dibujo).
- Plegadas en el suelo, las alas quedan de canto a los costados con las
  plumas hacia atrás y abajo.
- **B** (temporal): genera otra ave al lado, para ver variantes.

### 13.3 Implementado (2026-12-04)

Código: `mount/domain/BirdGenome.cs` (genoma y paletas),
`mount/data/{mesh_arrays,bird_mesh}.dart` (mallas en Dart puro, 800–6000
triángulos por ave), `mount/presentation/BirdModel.cs` y
`flight/presentation/TravelerModel.cs` (reemplaza al viajero alado).

- Probado en el juego con `--prueba-ave`: aves de varias paletas junto
  al viajero, montar, volar, soltarse, caída libre (brazos y piernas
  abiertos), picada (brazos hacia atrás) y el ave que te atrapa.
- Rendimiento: 60 FPS, peor cuadro 18–21 ms a ras de suelo y montado; a
  más de 100 u de altura bajó a 54–58 FPS (peor 32 ms) mirando el
  planeta desde arriba: hay que revisarlo (parece del terreno lejano, no
  del ave).
- Pendiente: en el aleteo cercano las primarias se ven muy largas desde
  la cámara de atrás; las aves de prueba de B aparecen fuera de cuadro.

## 14. Linajes de aves míticas asiáticas (2026-12-05, pedido del dueño)

Pedido: «que las aves se parezcan a esto», con una lámina de aves
míticas de Asia (Fenghuang de China, Garuda de Indonesia e India, Hongsa
de Tailandia, Hō-ō de Japón, Ibong Adarna de Filipinas). Se toman las
**ideas de los mitos** (dominio público): siluetas, adornos y colores.
**No se copia el dibujo de la lámina**: las aves siguen siendo
facetadas, generadas por semilla y con el estilo del juego.

### 14.1 Cuatro linajes

Cada genoma elige primero un **linaje** y, dentro de él, una paleta y las
proporciones. Todas siguen siendo montables (§13.2: tamaño, cuerpo y
física no cambian).

| Linaje | Inspirado en | Silueta | Adornos |
|---|---|---|---|
| **Fénix** | Fenghuang, Hō-ō | cuerpo esbelto, cuello largo, pico corto | penacho en abanico con puntas de ojo; **3–5 cintas largas** en la cola (2–3 veces el cuerpo) que ondean, con bandas de color y un ojo en la punta |
| **Garuda** | Garuda | rapaz grande y ancha, pico ganchudo | **corona** de puntas doradas; alas en franjas de colores (rojo, oro, verde o azul); cola en abanico con puntas de oro |
| **Hamsa** | Hongsa | cisne redondo, **cuello en S**, pico recto | penacho que se **enrosca** hacia atrás; puntas de las primarias curvadas hacia arriba; cola de llamas que se enroscan hacia arriba |
| **Adarna** | Ibong Adarna | ave cantora mediana | plumaje **arcoíris** (cada fila del ala de otro color); cola larga de plumas de llama en abanico, que ondean; penacho |

### 14.2 Colores

- Paletas por linaje, varias por cada uno (p. ej. fénix: carmesí y jade,
  bermellón y turquesa; garuda: oro y carmín, oro y esmeralda, bronce;
  hamsa: violeta y turquesa, nieve y oro; adarna: arcoíris cálido,
  arcoíris frío).
- Las alas pueden llevar **un color por fila** (coberteras chicas,
  grandes, secundarias) y las primarias en degradado.
- Las puntas encendidas (brillo propio) siguen como hoy en las paletas de
  fuego.

### 14.3 Animación (procedural, `alas-del-reino-animacion-procedural`)

- Las **cintas** y las plumas largas de la cola son cadenas de 4
  tramos. Una onda las recorre de la base a la punta. Su fuerza crece
  con la rapidez y se calma en el suelo. Al subir, se arquean hacia
  abajo; al bajar, hacia arriba. Al girar, se abren hacia afuera de la
  curva. Todo sale de fórmulas, sin cuadros clave.
- **Lejos de la cámara** (revisión del 2026-12-07: al girar volando en
  3.ª persona, las plumas largas cruzaban la pantalla de cerca como
  barras de colores): cada cinta mide su distancia a la cámara (del tramo
  base–punta); a menos de **0,5 × tamaño** se recoge hacia su base y a
  **0,18 × tamaño** ya no se ve, con fundido (≈ 0,1 s). La cola se acorta
  igual, hasta el 40 % de su largo (no desaparece).
- Lo demás se mueve como en §12 (alas, cabeza, patas, cola).

### 14.4 Presupuesto

- 1 500–9 000 triángulos por ave (antes 800–6 000).
- Hasta 4 cintas de 4 tramos: +16 nodos y llamadas de dibujo por ave (se
  ven 1–4 aves: < 70 llamadas extra). Sin texturas nuevas.
- Sigue a 60 FPS en la PC del dueño; en la 1060 la calidad automática
  (`render_quality.md`) no debe tener que bajar por las aves.

### 14.5 Pruebas

- `--galeria-aves` (TEMPORAL): un ave de cada linaje en fila frente al
  viajero, para capturas.
- Pruebas de dominio: misma semilla, mismo linaje y paleta; con 300
  semillas salen los 4 linajes y todas las paletas; la malla cabe en el
  presupuesto.

### 14.6 Implementado (2026-12-05)

Código: `mount/domain/BirdGenome.cs` (`BirdLineage`, 14 paletas en 4
linajes, `rainbowColor`, `firstSeedOf`), `mount/data/BirdMesh.cs`
(cuello de cisne como tubo continuo, picos por linaje, corona, penacho en
abanico y en voluta, alas con franjas y primarias arcoíris, puntas
curvadas, cadenas de cintas y llamas, primitivas `_ribbon`, `_curl` y
`_disc`), `mount/presentation/BirdModel.cs` (`_animateRibbons`).

- Colores: la luz del cielo y el rebote del pasto lavaban los rojos y los
  oros hacia el oliva (medido: carmín c8361f se veía de8a25). Los
  colores del ave se saturan ×1,4 y el brillo propio gris bajó a la
  mitad.
- Las cintas, planas, de perfil se veían como hilos: ahora son más
  anchas y se tuercen ±0,5 rad por tramo.
- Galería probada en el juego (`--galeria-aves`, en vuelo y de perfil).
- **Rendimiento**: en la galería, las 4 aves extra se muestran y se
  esconden cada 15 s con la misma vista. Los FPS no cambian (12–14 en las
  dos fases). La medición se hizo con Deadlock abierto, que compartía la
  GPU: sin las aves el juego también caía de 60 a ~15. Las aves no son el
  costo.
- **Pendiente**: el ala plegada en el suelo, cuyo hueso se ve como una
  tabla.

### 14.7 Elegir tu ave (v0.1.5)

- En el panel de Esc: «Tu ave · nombre», un botón por linaje (fénix,
  garuda, hamsa, adarna) y «Otra» para otra del mismo linaje.
- La semilla elegida se guarda (`CameraSettingsStore`, clave `ave`) y se
  usa al abrir el juego y al entrar a una sala (si no eligió, la de
  siempre según el planeta y el lugar en la sala).

## 15. Quietecilla cerca, salvo que la llames (Aprobado, 2026-12-07)

**Estado: Aprobado** (el dueño lo probó en el juego: «se siente bien», 2026-12-07). Pedido del dueño: el ave te seguía demasiado de
cerca y, como la E le daba prioridad a «montar ave», a veces no podías
recoger ni accionar nada. En sus palabras: «que se quede por ahí
quietecilla, a no ser que yo la llame». Los números son la
recomendación; se afinan al probarlo.

### 15.1 Radio de estancia

| Qué | Número | Por qué |
|---|---|---|
| Radio de estancia (sobre el suelo) | **12 u** | A la vista (unas 60 alturas del viajero), pero lejos de tus manos. |
| Se acerca si quedas a más de | **16 u** | Un margen de 4 u para que no salte a cada paso. |
| Se posa a | **8 u** de ti | Cerca, nunca a la par; del lado por donde viene, girada 0,5 rad para no quedar en tu camino. |
| Vuelo corto para acercarse | ≤ **12 u/s** | Tranquilo. |

- **Dentro del radio** se queda donde está, haciendo lo suyo: posada,
  respirando, mirando alrededor, acicalándose y dando pasitos (los
  gestos de §12). No te va detrás ni a la par.
- **Si sales del radio** (más de 16 u), despega con un saltito, hace un
  vuelo corto y se posa a 8 u de ti. Si sigues caminando, lo repite.
  - Decisión: siempre un vuelo corto. Caminar con el ave pedía física de
    suelo propia y se ve igual de bien.
- Con el viajero en caída libre no decide nada: espera.

### 15.2 Muy, muy lejos: te sigue por arriba

| Qué | Número |
|---|---|
| Despega y te escolta si quedas a más de | **60 u** |
| Altura de sus vueltas | **30 u** sobre el suelo que pisas, y al menos 18 u sobre ti |
| Radio de las vueltas | **10 u**, centradas sobre ti, con tu velocidad sumada |
| Rapidez máxima | **34 u/s**: alcanza a una montura de tierra |
| Baja a posarse si te quedas quieto (< 1 u/s) | **5 s**, a 8 u de ti |

- Modo nuevo `BirdMode.escort`. Va al final del `enum`, porque el coop
  manda el índice y así un par viejo lo lee como `waiting`.
- Mientras baja a posarse (`landing`), si vuelves a quedar a más de
  60 u, vuelve a la escolta.
- Reemplaza a «más de 2000 u: viene sola» (§7).

### 15.3 Llamarla (X)

- **X la llama** (y silba a la compañera, `criaturas.md` §7.2). Viene
  **rapidito, a 26 u/s** (antes 18), hasta donde estás, y se posa a tu
  lado (a ~0,6 + 1,2 × tamaño u, de frente: §12), lista para montar.
  - Desde la escolta baja directo.
  - A más de 400 u sigue entrando desde la niebla (§7).
  - Montado o subiendo, la X no le hace nada al ave.
- Cayendo, la X también la llama para que te atrape (§7).
- La E sin nada delante sigue sirviendo: monta si está a su alcance y
  si no, la llama.

### 15.4 La E: lo de delante gana

`recursos.md` §5.1 sigue mandando (un solo objetivo, cono de 15°). Con
dos cambios:

- **El ave es una oferta tímida** (`InteractOffer.shyNear`). Cede ante
  cualquier otro objetivo en el cono. Solo compite como antes si:
  - la miras **de frente**: su centro cae en el cono, sin descontarle
    su tamaño (antes bastaba con que su borde asomara);
  - y estás **cerca**: a ≤ alcance de montar + su altura sobre el suelo.
- **Sin nada más en el cono**, el ave vuelve a ser el objetivo («si no
  hay nada más que hacer»).
- **Algo delante pero lejos**: la E no hace nada y, desde `ui.md` §12
  (2026-12-09), no hay aviso (antes, «Rama · acércate»).
  Ya no cae en llamar al ave. Pero **si el ave está al lado y esperando,
  la E la monta** aunque no la mires de frente: es tu montura (prueba de
  26b15b8, 2026-12-08). Antes, en ese caso, el aviso decía «E Montar» y
  la E no hacía nada.
  - **Reemplazado el 2026-12-09 (§15.7)**: ya no se monta sin mirarla.
- **El aviso y la E usan la misma regla** (`InteractChoice`, en este
  orden): lo de la fase 3 al alcance; lo de otro sistema al alcance
  (montar es uno de esos desde §15.7); «acércate» (la E no hace nada);
  llamar al ave. Lo que dice el aviso es lo que hace la E.
  Test: `InteractRuleTest.cs`.

### 15.5 Pruebas

- `pruebas/Features/Mount/BirdStayTest.cs`:
  - quieta dentro del radio;
  - no te va detrás;
  - fuera del radio se posa entre 7 y 12 u, sin quedar para montar;
  - escolta a más de 30 × 0,7 u de alto y baja al quedarte quieto;
  - la X desde arriba llega en < 8 s, lista para montar;
  - montado, la X no hace nada;
  - mismo resultado a 30 y a 144 FPS (paso fijo).
- `pruebas/Features/Interaction/ShyBirdTest.cs`:
  - la rama le gana al ave que asoma;
  - sola, el ave es el objetivo;
  - de frente y cerca compite;
  - de frente pero lejos cede.

### 15.6 Implementado (2026-12-07)

- `mount/domain/Ride.cs`:
  - constantes de §15.1–15.3;
  - `call()` público para la X;
  - `_restSpot`, `_escort` y `_takeOff`;
  - `_approach` con rapidez por parámetro.
- `mount/domain/Bird.cs`: `BirdMode.escort`.
- `interaction/domain/InteractTarget.cs`: `shyNear` y el selector en
  dos pasadas.
- `interaction/presentation/BirdOffer.cs`: el ave como oferta tímida.
- `camp/presentation/CampController.cs`: la E no cae al ave si lo de
  delante está lejos.
- `creatures/presentation/CreatureController.cs`: el silbido (X) llama
  también al ave.
- `world/presentation/WorldGame.cs`: `callBird()`, aplicado en el
  paso fijo antes de `Ride.step`.
- Sin probar aún en el juego.

### 15.7 Montar solo lo que miras, y de cerca (2026-12-09)

Nota del dueño tras probar v0.4.0: «si se va a acercar que se acerque,
pero no tan cerca. Se me pone al lado y sale el prompt de montar cuando
intento recoger otra cosa que tengo enfrente; como el ave se movía atrás
mío, prioriza el ave. Y para montarme tengo que estar más cerca».

- **Sin regla aparte por cercanía.** El ave y la compañera montable son
  objetivos más de la E (`recursos.md` §5.1 y §5.1.1). Solo se montan si
  son **el objetivo bajo el punto de mira**. Si están detrás o a un lado,
  fuera de la vista, no sale «E Montar». Se quitó `InteractChoice.mount`,
  que montaba el ave al lado aunque miraras otra cosa (§15.4).
- **Lo de enfrente gana**: las dos son ofertas tímidas (`shyNear`).
  Ceden ante cualquier otro objetivo en el cono, salvo que las mires de
  frente y estés a su alcance de montar.
- **Alcance: ~1,5 m de su cuerpo** (`Ride.mountGap` =
  `MountPickup.bodyGap` = **0,5 u**), medido en planta:
  - el ave: hasta su cápsula cola–pecho (`Ride.bodyGap`, la misma de
    `keepOutOfBird`);
  - la compañera: hasta el borde del eslabón de su columna más cercano
    (`MountPickup.nearestLink`).
  - Antes: ≥ 2 u al centro del ave y 1,2 + 1,6 × tamaño al centro de la
    compañera.
- **La E sin mirarla no la trae a tu lado.** Sin objetivo bajo la mira,
  la E ya no llama al ave si está esperando a < 16 u (el radio de
  §15.1): ya está ahí. Esto la traía a tu lado al fallar la E sobre
  algo. Más lejos, la E sin objetivo la sigue llamando. La X sigue igual.
  - Cómo: `WorldGame.interact(aimed:)` y `Ride.aimed`. La oferta del ave
    pasa `aimed: true`; la E sin objetivo, false.
- **Llamada (X)**: se posa de frente con el pecho a ~0,2–0,45 u de ti
  (`Ride.callGap`), a un paso y dentro del alcance. Antes se posaba a
  0,6 + 1,2 × tamaño de su centro.
- Lo que te sigue se queda más lejos: `criaturas.md` §7.2.1. El ave ya
  se posaba a 8 u (§15.1).
- Tests:
  - `MountNearTest.cs`: a 0,4 u monta y a 0,7 u no; sin mirarla y
    cerca, la E no la monta ni la llama; lejos sí la llama.
  - `InteractRuleTest.cs`: no hay elección «montar».
  - `RideTest.cs`: la llamada la deja a un paso.
- Sin probar aún en el juego.

## 16. El ave deja de ser obligatoria (Aprobado, 2026-12-07)

Pedido del dueño: **se empieza sin criatura** y **solo una criatura
afuera a la vez**. Detalle en `combate.md` §7.1, §12 y §14.

### 16.1 Salvaje, domada o descansando

> 2026-12-28 (`doma_ganada.md` §5): el nido está en una cumbre a
> 300–700 u y las 3 bayas solo la dejan montar; es tuya si aguantas su
> primer vuelo (`Ride.tryWild` / `endWild`), con riendas de cobre
> (`progreso_doma.md` §3).

`RideState.status` (`BirdStatus`):

| Estado | Qué pasa |
|---|---|
| `wild` (partida nueva) | El ave está **posada en su nido**, un alto a 120–260 u del inicio (de la semilla del planeta). No te sigue, no viene con la X, no te atrapa al caer y no se monta. Si te acercas a **< 3 u** con **3 bayas**, la E la doma («E Dar bayas»): pasa a `tame`. Sin bayas: «Tiene hambre: tráele 3 bayas». |
| `tame` | Como siempre (§15): se queda cerca, la X la llama, la montas. |
| `resting` | Es tuya, pero hay una compañera afuera: **despega y se va** (vuelo hacia arriba y lejos, 6 s, y se funde al final). También con V (`criaturas.md` §7.1.1). No responde a la E ni te atrapa al caer. La **X** (o equiparla, `criaturas.md` §7.4) guarda a la compañera y la trae: vuelve a `tame` y viene como al llamarla. |

- **Al implementar** (2026-12-07): la **X** con una compañera afuera
  sigue llamando a la compañera (§7.2 de `criaturas.md`); al ave que
  descansa la trae **equiparla** (guarda a la compañera), o
  la X cuando no hay compañera afuera. La salvaje no
  sale en Equipo. El nido es el punto más alto de 16
  elegidos con la semilla a 120–260 u del inicio del planeta
  (`Ride.nestFor`); al reaparecer la salvaje vuelve a su nido. Código:
  `RideState.status`, `Ride.canTame/tame/rest/hidden`,
  `WorldGame.setBirdStatus`, `birdOffers(feed:)`.
- **Migración**: una partida vieja (ya tiene `criaturas.json` o un
  inventario guardado) empieza con el ave `tame`. Lo guarda
  `combate.json` (`ave`).
- En `--medir` el ave es siempre `tame` (el vuelo fijo la necesita).
- En coop, cada uno lleva el estado de su ave; la de un invitado sin
  ave no se dibuja (pendiente: viajar el estado en el snapshot).

### 16.2 Pruebas

- Salvaje: no te sigue ni viene con la X; con 3 bayas la E la doma y
  gasta las bayas; sin bayas no.
- Descansando: no se monta ni te atrapa; la X la vuelve `tame`.

## 17. Montado en criaturas: silla y salto (2026-12-07)

El ave sigue igual. En las criaturas terrestres el jinete se dibuja
apoyado en el lomo real de la columna procedural, inclinado con ella y
con las piernas abiertas según el ancho del lomo; se puede saltar salvo
en las especies pesadas. Detalle en `criaturas.md` §7.3.1 y §7.3.2.

## 18. El ave no se para en el agua; bucear montado (Aprobado, 2026-12-07)

Pedido del dueño: las aves se paraban encima del agua como si fuera
tierra. Un ave **se posa solo en tierra**; sobre el agua se queda
aleteando, rozándola.

### 18.1 El ave sola

- Al posarse (llega a tu lado, se aparta a su radio de estancia o baja
  de dar vueltas) busca **tierra** cerca del punto que quería: el punto
  mismo y, si es agua, 8 rumbos a 3, 6, 10 y 14 u (`BirdPilot.dryNear`).
  Se posa en la primera seca.
- Si no hay tierra a ≤ 14 u (en medio de un lago o del mar) se queda
  **suspendida**: a `0,5 + 0,5 × tamaño` u sobre el agua, aleteando
  suave y meciéndose ±0,15 u (`BirdPilot.hover`, a paso fijo). Cuenta
  como esperando (radio de estancia, X la llama, E la monta).
- Las patas casi rozan: su estela (`water.md` §11.2) levanta rocío bajo
  ella (§18.3).

### 18.2 El ave montada

- Bajar despacio al agua **no la posa**: queda planeando a ras, a 0,3 u
  del agua y con la rapidez mínima (`FlightTuning.hoverOverWater`); se
  sube aleteando. Rozando deja rocío y estela (§18.3).
- Bajarse sobre el agua: el viajero cae y nada; el ave queda suspendida
  (§18.1).

### 18.3 Se nota dónde toca el agua

El enganche ya existe: `water.md` §11 (de la sesión de clima). Quien
toca el agua llama `WorldGame.waterRipples.touch(punto, fuerza,
{splash})` o, mejor, lleva su `WakeEmitter`, que decide solo cuándo
dejar estela, rocío o chapuzón.

- El viajero y el ave ya lo tienen (`WorldGame._touchWater`): el ave
  suspendida o rozando el agua queda a < 2,5 u, así que levanta rocío y
  deja estela sola.
- Las criaturas llevan uno cada una (`criaturas.md` §18.4).
- Bucear y salir con la montura de agua: el chapuzón lo da la estela del
  viajero (entra y sale del agua).

### 18.4 Bucear montado (monturas de agua)

- Montado en una de agua o anfibia, **mantener C** en la superficie
  **bucea** con el jinete encima (`FlightInput.descend`,
  `FlightTuning.surfaceDive`); bajo el agua, C mantiene la nariz abajo;
  soltándola, sube sola despacio (su flotación). Espacio da brazadas.
  W/S cabecean como antes. Detalle en `criaturas.md` §18.1.
- En tierra, a pie y en las terrestres, C sigue siendo agacharse
  (`primera_persona.md` §10). En el agua no agacha: **a pie, flotando en
  agua honda, C bucea** y bajo el agua C baja y Espacio sube
  (`pesca_y_cocina.md` §5.5).

### 18.5 Pruebas

`WaterLifeTest.cs`: el ave busca tierra cerca y, sin tierra, queda
suspendida sobre el agua sin bajar a ella; montada rozando no se posa;
C bucea solo con `surfaceDive`.

## 19. A pie no te metes en el ave (2026-12-08, pedido del dueño)

En 1.ª persona, retroceder contra el ave posada metía la cámara en sus
plumas: nada empujaba al viajero fuera del ave.

- `Ride.keepOutOfBird`, después de caminar en cada paso:
  - El cuerpo del ave es una cápsula en planta, de la cola (−0,6 ×
    tamaño) al pecho (+0,3 × tamaño), con radio 0,8 ×
    `BirdGenome.bodyRadius`.
  - Si el viajero queda a menos de eso + su radio + 0,12 u de margen
    para el ojo (`birdCameraMargin`), se lo saca de lado sin cambiar su
    altura.
  - Con el ave en el aire (más de 1,2 × tamaño + 0,3 u de altura), no
    hace nada.
- Montar sigue igual: la E monta hasta 2 u (§15.4), mucho más que el
  margen.
- Test: `pruebas/Features/Mount/BirdKeepOutTest.cs`. Caminando 3 s
  contra el costado y contra la cola, con cuatro aves, el viajero no
  entra en el margen. Sin el arreglo llegaba a 2 mm del eje.

## 23. Picar mirando y monturas en primera persona (2026-12-30, pedido del dueño)

Montado se va en 1.ª persona (`primera_persona.md` §3.4). En el aire, **mirar
abajo baja la nariz** (`DiveLook`): hasta 0,4 rad bajo el horizonte es mirar el
paisaje; desde 0,9 la nariz va justo adonde miras, hasta derecho abajo (90°). La
velocidad sale de la misma física del vuelo: cuanto más empinado, más rápido. En
3.ª persona se pica con su tecla, como siempre.

Al soltar la cámara volando ya no se va sola hacia arriba: sigue la nariz de la
montura, no su cola. Aletear tampoco la inclina.
