# Spec: Cámara con mouse

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `lib/features/flight/presentation/follow_camera.dart`,
lectura del mouse en `world_page.dart`.

## 1. Objetivo

Poder mirar a otro lado mientras se vuela hacia un lado: el mouse mueve la
cámara alrededor del viajero sin cambiar hacia dónde vuela.

## 2. Comportamiento

- **Mover el mouse** (sin botón, con el cursor capturado en la ventana)
  gira la cámara alrededor del viajero: horizontal libre (360°), vertical
  entre −60° y +75°.
- **Rueda**: acerca o aleja (de 1,2 a 8 u).
- Si no se toca el mouse por **2,5 s**, la cámara vuelve sola, suave, a
  quedar detrás del viajero (como en Sky). En el suelo vuelve más lento.
- **Esc** suelta el cursor; **clic** en la ventana lo vuelve a capturar.
- Los controles de vuelo no cambian: W/S inclina, A/D gira el viajero.
- La cámara no atraviesa el terreno ni el agua (ya lo hace, ver
  `follow_camera.dart`). Con voxels, tampoco las paredes de cueva: se
  acerca al viajero si algo se interpone.

## 3. Opciones (para un futuro menú)

Sensibilidad, invertir eje vertical, tiempo de regreso automático.

## 4. Decisiones del dueño

1. La cámara es **solo para mirar** (estilo Sky): A/D sigue girando al
   viajero.

## 5. Implementado (2026-12-03)

- `MouseCapture` (`flight/presentation/mouse_capture.dart`): en Windows,
  con `dart:ffi` contra user32 (sin paquetes): cada cuadro lee cuánto se
  movió el cursor desde el centro de la ventana y lo devuelve ahí;
  mientras está capturado el cursor se esconde y queda encerrado en la
  ventana. Solo actúa si la ventana del juego está al frente (si cambias
  de programa, se suelta solo).
- **Clic** captura, **Esc** suelta (y Tab, al ir a la vista del planeta).
- Sensibilidad 0,0032 rad/píxel; mouse a la derecha → la vista gira a
  la derecha (estaba al revés; corregido y probado en el juego); mouse
  arriba → la cámara baja y mira hacia arriba. Vertical entre −60° y +75° sobre el horizonte del
  viajero.
- **Rueda**: zoom ×0,85 a ×5,5 de la distancia normal (≈1,2 a 8 u).
- A los 2,5 s sin mover el mouse vuelve sola detrás (más lento en el
  suelo). Mirando a un lado, el viajero queda al centro de la imagen.

## 6. Rehecha con el dueño (2026-12-04)

Quejas: en el suelo no se podía mirar hacia arriba; mucha sensibilidad;
A/D movían también la cámara ("las teclas de movimiento solo deberían
mover al personaje").
- **Rumbo propio de la cámara**: solo el mouse lo gira. A/D giran al
  viajero y la cámara se queda. Si no tocas el mouse **1,2 s**, vuelve
  sola y suave detrás del viajero (0,6 rad/s en el suelo, más rápido
  volando rápido). La inclinación del vuelo solo se sigue estando detrás.
- **Mirar arriba en el suelo**: se mira desde donde la cámara *quería*
  estar; si el suelo la empuja hacia arriba, sigue mirando hacia arriba.
  Vertical hasta −85° (casi el cielo) y +75°.
- **Sensibilidad**: por defecto 0,0022 rad/píxel (antes 0,0032). Con el
  mouse suelto (Esc) aparece abajo a la izquierda un deslizador de ×0,2 a
  ×2,5; se guarda en `%APPDATA%\alas_del_reino\ajustes.json`.

## 7. Primera persona y ave (2026-12-04, `mount.md` §2)

- Rueda pasado el acercamiento mínimo → primera persona (0,25 s);
  hacia atrás sale. A pie la vista no vuelve sola atrás y WASD camina
  hacia donde miras.
- Montado en el ave, la cámara se aleja ×2,6.

- 2026-12-05 (pedido del dueño): slider **Campo de visión en primera
  persona** en el panel (40°–100° vertical, 50° por defecto; se guarda
  en `ajustes.json` como `fov_primera_persona`). La tercera persona
  sigue en 50°; al entrar y salir de la primera persona el campo de
  visión pasa suave. A toda velocidad se le suman los mismos 16°.
