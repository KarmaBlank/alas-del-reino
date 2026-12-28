# Spec: Vuelo

Estado: **Aprobado (implementado)**.

> **Cambio del 2026-12-04 (`mount.md`)**: el viajero ya no aletea. A pie
> cae (caída libre, picada, planeo corto con alas de luz) y vuela lejos
> en su ave. La física de vuelo de abajo (§3–4) ahora es la del ave
> montada, con sus propios números. Las teclas 1–5 se quitaron.

Código: `lib/features/flight/domain/*` (física pura),
`lib/features/flight/presentation/{follow_camera,flyer_model,thermal_renderer,flight_keyboard}.dart`,
adaptador del mundo en `lib/features/world/data/planet_flight_world.dart`.

## 1. Principio

Volar se siente bien desde el minuto uno y **nunca es un suplicio llegar a
un lugar**. Al inicio se depende del planeo, de subir a lugares altos y
saltar; con la progresión sube el techo y crecen las cargas de aleteo,
hasta volar libremente. Los límites son suaves (nada de muros invisibles).

## 2. Modos (`MotionMode`)

- **grounded**: caminar (2,2), correr con Shift (4,2), nadar en la
  superficie (×0,55). Si el suelo baja más de 0,35 de un paso a otro, te
  caes del risco y pasas a planear. Espacio salta (empuje 3,2).
- **airborne**: planear y aletear (§3).
- **diving**: bajo el agua (ver `water.md` §6).

## 3. Aire

- Rapidez de crucero 4,5; mínima 1,5; **máxima 22**. Gravedad 7: picar da
  rapidez y subir la cuesta. Por debajo del crucero el aire te devuelve a
  él (arrastre 0,6); **por encima frena muy poco (0,08: la mitad del exceso se pierde en ~9 s)**: la rapidez de una
  picada dura y se cambia por altura al subir (jugar con el planeo).
- La nariz baja hasta **1,1 rad (~63°)** al picar; sube hasta 0,6. Con la
  picada a fondo se pasa de 4,5 a más de 16 en 3 s (test).
- La cámara va **pegada al viajero** (1,5 u detrás en el aire, 1,3 en el
  suelo), como en la referencia del dueño: más inmersiva. Con la rapidez
  se acerca hasta 0,35 u más, abre el campo de visión hasta 16° y vibra
  un poco con el viento; te sigue firme (no se queda atrás).
- **Líneas de viento** (`wind_lines.fmat`): 48 rayitas finas en un anillo
  alrededor de la mirada (el centro libre para ver al viajero) que pasan
  de adelante hacia atrás. Aparecen desde el 30 % de la rapidez extra y a
  toda velocidad son más largas, rápidas y visibles. La malla es fija; el
  shader las mueve.
- HUD: velocímetro (número y barra hasta el tope, dorada sobre 3/4).
- W/S inclina, A/D gira (1,4 rad/s) con alabeo.
- **Aleteo** (Espacio, gasta 1 carga): el empuje llega suave (ataque 8) y
  se apaga solo (decaimiento 1,5). Inercia vertical 4: nada es brusco.
- **Techo suave**, medido desde lo que hay **debajo** (suelo o agua), no
  desde el mar: con montañas de 120 se puede aletear en cualquier ladera.
  En la banda de 6 unidades bajo el techo, aleteos y
  corrientes rinden menos; sobre el techo, se hunde 1,5/s. En el techo el
  aleteo no gasta carga.
- Cargas: se recargan en el suelo (2,5/s), en corrientes ascendentes
  (1,2/s) y, en niveles altos, en el aire.
- Shift (desde nivel 3): impulso de aceleración 5.

## 4. Progresión de alas (`FlightAbilities`, teclas 1–5 temporales)

| Nivel | Cargas | Techo | Hundimiento al planear | Aleteo | Recarga en aire | Impulso |
|---|---|---|---|---|---|---|
| 1 | 2 | 16 | 0,60 | 2,6 | 0 | no |
| 2 | 3 | 24 | 0,50 | 2,8 | 0 | no |
| 3 | 4 | 36 | 0,42 | 3,0 | 0,05 | sí |
| 4 | 6 | 52 | 0,34 | 3,2 | 0,15 | sí |
| 5 | 10 | sin techo | 0,25 | 3,5 | 0,6 | sí |

## 5. Corrientes ascendentes (`ThermalField`)

420 columnas por planeta, deterministas por semilla, en tierra firme y
preferentemente en colinas; radio 3–6, altura 30–65, empuje 3–4,5. Se ven
como una columna tenue con motas doradas que suben.

Pendiente conocido: con el planeta de radio 2500 quedaron muy dispersas.
Hay que repartir más y dibujar solo las cercanas.

## 6. Interfaz con el mundo (`FlightWorld`)

La física solo pregunta: nivel del mar, superficie (suelo o agua con olas)
en una dirección, fondo bajo el agua, si es agua, y empuje del aire.
Cambiar a voxels amplía esta interfaz (ver `terrain_voxels.md` §5).

## 7. Criterios de aceptación

Tests en `test/features/flight/flight_physics_test.dart`: aleteo suave,
techo suave, aterrizaje, caída de riscos, zambullida y salida disparada.

## Cambios del 2026-12-03

- **Nivel 5 sin techo**: al máximo se vuela libre (el HUD ya no muestra
  "/ 80"; antes se podía pasar de 80 con impulso y confundía).
- **Cámara en picada** (referencia del dueño): en el aire la cámara va
  detrás de la dirección del vuelo (rumbo + 90 % de la inclinación,
  suavizada); en picada queda arriba y detrás mirando hacia donde caes.

## Corrientes visibles solo cerca (2026-12-04)

- Columnas y motas de las ~420 corrientes se muestran y mueven solo a
  menos de 700 u de la cámara (se revisa cada 0,5 s). Antes se movían
  las ~5900 motas del planeta cada cuadro: 2–8 ms de CPU, la mayor
  causa de las bajadas de FPS en vuelo.
- Meta de hardware: debe ir a 60 FPS en una PC tipo GTX 1060 + CPU de
  esa época + 8 GB de RAM. Lo que se haga por cuadro en la CPU se limita
  a lo cercano a la cámara.

## Física a paso fijo (2026-12-04)

Regla del dueño: la física nunca se ata a los FPS.

- La física de vuelo corre a **120 pasos por segundo fijos**
  (`FixedStep`, `features/flight/domain/fixed_step.dart`). Cada cuadro
  suma su tiempo real y corre los pasos que tocan (0, 1, 2…).
- Lo que se dibuja (viajero, cámara, pasto, rastro) es un punto **entre los
  dos últimos pasos** (`FlightState.setLerp`): suave a 30, 60 o 144 FPS.
- La misma entrada da **el mismo vuelo** a cualquier FPS (prueba: 30 y
  144 FPS terminan en el mismo lugar). Hace falta para el multijugador.
- Un toque de Espacio que cae en un cuadro sin paso de física no se
  pierde: lo recibe el paso siguiente.
- Una pausa de más de 0,25 s (ventana arrastrada) se descarta; hasta
  4 FPS el juego todavía va a tiempo real (antes, bajo 20 FPS se
  frenaba).
- Costo: ≤ 0,2 ms por cuadro (dos pasos a 60 FPS).
- Todo lo que se agregue y mueva cosas con física (ave montura, caída
  libre, NPCs) corre en este mismo bucle.

## Opciones de control (2026-12-05, v0.1.6, pedido del dueño)

En el panel de Esc (se guardan en `ajustes.json`):

- **Manejar el ave: con teclas** (como siempre: A/D giran, W sube, S
  baja) **o con la cámara**: el ave va hacia donde mira la cámara. El
  giro es el ángulo entre el rumbo del ave y el de la cámara (×2,5,
  hasta ±1); mirar hacia abajo pica y hacia arriba sube (inclinación de
  la cámara ×2,5). Las teclas se suman. En este modo el rumbo de la
  cámara no vuelve solo detrás del ave (si no, nunca giraría).
  2026-12-05 (pedido del dueño): tampoco vuelve la inclinación ni sigue
  la inclinación del vuelo; la cámara solo se mueve con el mouse o el
  stick. Antes, al soltar el mouse el ave se enderezaba sola, y en
  picada la cámara bajaba con el ave y la hacía picar más.
- **Invertir vuelo**: en el aire W baja y S sube (como un avión). En el
  suelo no cambia nada.
- **Invertir cámara**: mouse arriba mira abajo.

## Control (gamepad) (2026-12-05, pedido del dueño)

Paquete `gamepads` (Flame; Windows, eventos normalizados). Se suma al
teclado y al mouse; sin control, todo sigue igual.

- Stick izquierdo: como A/D y W/S (girar, subir/bajar, caminar). Zona
  muerta radial 0,18 reescalada (`stickDeadzone`). Invertir vuelo y
  manejar con la cámara valen igual.
- Stick derecho: la cámara, 2,6 rad/s a fondo (escalada por la
  sensibilidad de Esc; invertir cámara vale igual).
- A aletear/saltar · B o gatillo derecho impulso · X montar/bajarse/
  llamar · Y poder · LB aletazo · View carrera (revancha en el podio) ·
  RB carrera nueva · Start el panel (Esc).
- Al conectar o desconectar sale un aviso arriba («Control conectado:
  nombre»).
- En Esc, debajo de la versión, una línea fija: «Control: nombre» o
  «Control: ninguno detectado». En Windows se lee con GameInput
  (`gamepads_windows`): si Windows no ve el control (`joy.cpl`), el
  juego tampoco.

## Caminar con peso (2026-12-06, pedido del dueño: «el movimiento sigue siendo ortopédico»)

Solo en el dibujo del viajero (`traveler_model.dart`). La física no
cambia: sigue respondiendo al instante.

- **Giro en curva**: a pie, el cuerpo sigue el rumbo de la física con un
  resorte (tasa 14/s; 30/s esquivando). Ya no gira de golpe. Se inclina
  hacia dentro de la curva, más al correr (máx. 0,3 rad).
- **Arranque y frenada**: se echa adelante al acelerar y atrás al frenar
  (máx. 0,15 rad).
- **Paso**: cadencia propia de 0,6 + 0,5·rapidez vueltas/s (1,7
  caminando, 2,7 corriendo). La rodilla se dobla cuando la pierna va por
  el aire hacia adelante; antes se doblaba al apoyar, que era el defecto
  principal. Zancada de 0,45 rad caminando y 0,8 corriendo. Los codos se
  doblan más al correr.
- **Tronco**: los hombros giran con los brazos y la cabeza compensa para
  mirar al frente. El peso pasa de pierna a pierna y, quieto, se mece
  apenas.
- **Rebote**: suave, sin picos (antes era un `abs(sin)`). Caminando sube
  al pasar sobre la pierna de apoyo; corriendo baja ahí.

## Momentum a pie (2026-12-09, pedido del dueño)

El dueño: «la estamina que no se use para correr… que mantengas inercia…
que se sienta divertido moverse por el mapa. En tercera persona, el
rodar se ve horrible, muy barato». Cambia «Caminar con peso»: ahora la
**física** también tiene inercia, no solo el dibujo. Solo el viajero a
pie (`FlightTuning.footMomentum`, en `FlightTuning.traveler`); las
monturas siguen con su resorte (`criaturas.md` §7.3). Todo en el paso
fijo (1/60 s). Números en `flight/domain/foot_momentum.dart`, pruebas en
`test/features/flight/foot_momentum_test.dart`.

- **Correr es gratis**: Shift no gasta estamina (`combate.md` §4.1), ni
  agotado. La estamina la gastan solo atacar, cargar el fuerte, esquivar,
  bloquear y tensar el arco. Agotado se mueve al 70 % (caminando o
  corriendo). Nadar, bucear y trepar no gastan estamina: bucear gasta
  oxígeno (`pesca_y_cocina.md` §5.5) y no hay trepar.
- **Arranque y frenada en curva**: resorte con tope de aceleración.
  - Arrancar: 6/s, como mucho 9 u/s². De quieto llega al 90 % de correr
    (4,2) en ~0,5 s y al de caminar en < 0,45 s. Un paso nunca pasa de
    0,2 u/s.
  - Soltar o pedir menos: 9/s, como mucho 20 u/s². Corriendo resbala
    0,3–0,8 u y se para en < 0,75 s; soltar Shift baja al paso en
    < 0,3 s (preciso para pelear y construir).
  - Más rápido que correr sin soltar (lo ganado bajando): se pierde
    despacio, 1,5/s, así se lleva al llano.
- **Giro con derrape**: el cuerpo gira a 10 rad/s al paso y más ancho
  corriendo (10 / (1 + 0,4 · (rapidez − 2,2)): ~5,5 rad/s a 4,2). La
  velocidad vieja que ya no va hacia adelante queda como **derrape**
  (`FlightState.drift`) y se apaga con el agarre (8/s; 14/s en el agua;
  tope 5 u/s; × 0,3 contra una roca). Un giro de 90° corriendo sigue un
  poco hacia donde iba; media vuelta frena, gira y sale en 0,4–1,4 s. Al
  dibujar, el cuerpo se inclina hacia dentro de la curva («Caminar con
  peso»).
- **Laderas**: lo pedido se escala por la pendiente medida 0,4 u
  adelante: bajando hasta +55 % (pendiente 1:1), subiendo hasta −30 %.
- **Salto**: en el aire tras saltar o bajar un escalón a pie
  (`FlightState.hop`) casi no se frena (0,05/s, ~5 % en un salto). La
  caída de verdad y soltarse del ave frenan como antes (0,6/s).
- **Aterrizaje**: las piernas absorben (la flexión de «Caminar con peso»)
  y se sigue. Se conserva la rapidez hasta 1,6 × correr, × (1 − 0,04 ·
  (bajada − 3)) entre 3 y 13 u/s de bajada: saltar en el llano no pierde
  nada y una caída de 8 u/s deja 80 %.
- **Correr no es caminar rápido** (`player/domain/gait.dart`, dueño
  2026-12-09, la misma regla que las criaturas): la rapidez sale de una
  zancada más larga con fase en el aire; la cadencia sube poco. Hasta
  caminar, 0,6 + 0,5·rapidez ciclos/s (1,7 a 2,2 u/s); más rápido,
  1,7·(rapidez/2,2)^0,32: al doble, +25 % (2,1 ciclos/s corriendo, < 4,5
  pasos/s). El paso corriendo es ~1,6 × más largo y el muslo va de 0,45
  rad a ~0,9. Las pisadas usan la misma cadencia (`audio.md` §10.2), una
  por apoyo, más graves y un poco más bajas corriendo.
- **Voltereta hecha bolita** (`player/domain/roll_pose.dart`): antes el
  cuerpo daba una vuelta sobre la pelvis, a 0,22 u del suelo; la cabeza
  se hundía y la bolita flotaba. Ahora gira sobre el **centro de la
  bolita** (media espalda, 0,045 sobre la pelvis y 0,02 adelante en el
  modelo), apoyado a 0,19 u del suelo, con el mentón al pecho (0,7 rad) y
  brazos abrazando las rodillas. El giro arranca despacio, es rápido en
  medio y frena al pararse (2π·n·(u − 0,12·sin 2πu)). La rodada de la
  esquiva da **2 vueltas** (~2,4 u rodando sin patinar contra los 2 u que
  recorre) y la voltereta al caer fuerte, 1. Se hace bolita a 28/s al
  rodar.
- **Fotos**: `--foto-correr <carpeta>` busca un llano abierto y corre de
  costado a la cámara: 1 arranque, 2 corriendo, 3 giro con derrape, 4
  salto en el aire, 5 aterrizaje, 6 frenada, 7–9 rodada al 25/50/75 % (en
  cámara lenta × 0,15) y 10 bajando una loma si la hay. En
  `medidas.txt`: tiempos, derrape, rapidez al saltar y aterrizar, lo más
  bajo de la coronilla y la pelvis al rodar, y la rapidez bajando.
- **Pendiente**: la espalda no se curva (el modelo no tiene columna), así
  que la bolita es más grande que la de una persona de verdad.

## Saltar cuesta arriba (2026-12-11)

Al saltar sin alas (a pie o montado), se conserva el 80 % de lo que se
subía por la cuesta (`FlightPhysics._slopeClimb`): la cuesta medida
0,5 u adelante × la rapidez, entre 0 y la rapidez. Antes el salto
siempre iba hacia arriba como en el llano, y el suelo subía debajo de él:
corriendo montado por una ladera de 35° subía 0,26 u en vez de 1,54.
Cuesta abajo no resta. Pruebas en `slope_jump_test.dart`
(`criaturas.md` §4.3.2).

> Planear a pie y el gancho del viajero (2026-12-28) viven en la misma
> física: `santuarios_y_mazmorras.md` §3.1 y §3.2.

## Deslizarse con C (2026-12-09, pedido del dueño)

«Si vas corriendo y te agachas con la C, que te empieces a deslizar… si
estoy en una pendiente, me voy a ir deslizando.» Solo el viajero a pie
(con «Momentum a pie»); números en `FootSlide` (`foot_momentum.dart`),
pruebas en `test/features/flight/foot_slide_test.dart`.

- **Entrar**: C a pie en tierra a ≥ 3,2 u/s (corriendo). Caminando, C es
  agacharse como siempre. En el agua C sigue siendo bucear.
- **En llano**: se conserva la rapidez que traías y se pierde por roce,
  1,3 u/s²: desde correr se para en ~2,5 s y ~4 u.
- **En pendiente**: tira 0,8 de la gravedad (7) por la pendiente: bajando
  0,3 ya gana rapidez; tope 10 u/s. Sigue mientras mantengas C.
- **Dirección**: solo se corrige un poco, 1,2 rad/s hacia donde apuntas.
  Los giros dejan derrape como al correr.
- **Salir**: soltar C, o bajar de 1 u/s, lo levanta: sigue corriendo con
  lo que lleve (la curva de «Momentum a pie»). Saltar deslizando conserva
  el impulso (salto con `hop`).
- **Cómo se ve**: echado 0,55 rad atrás, 0,07 u más bajo, la pierna
  izquierda estirada adelante, la derecha doblada debajo y los brazos
  abiertos. La cámara baja con el agacharse de siempre. Mientras, no se
  dibuja agachado ni da pasos.
- **Polvo y sonido**: polvo de los pies cada 0,09 s
  (`particles.dust`) y un roce suave cada 0,11 s (`SfxKind.brush`, más
  fuerte con la rapidez). Sin pisadas mientras desliza.
- **Fotos**: `--foto-correr` suma la vista 11, deslizándose loma abajo.
