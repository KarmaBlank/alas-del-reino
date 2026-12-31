# Spec: Cámara con mouse

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `src/Features/Flight/Presentation/FollowCamera.cs`,
lectura del mouse en `WorldPage.cs`.

## 1. Objetivo

Poder mirar a otro lado mientras se vuela hacia un lado: el mouse mueve la
cámara alrededor del viajero sin cambiar hacia dónde vuela.

## 2. Comportamiento

- **Mover el mouse** (sin botón, con el cursor capturado en la ventana)
  gira la cámara alrededor del viajero: horizontal libre (360°), vertical
  entre −60° y +75°.
- **Rueda**: acerca o aleja (de 1,2 a 8 u). *(Desde 2026-12-09 la
  rueda es la barra y F3 cambia la vista: `primera_persona.md` §3.2.)*
- Si no se toca el mouse por **2,5 s**, la cámara vuelve sola, suave, a
  quedar detrás del viajero (como en Sky). En el suelo vuelve más lento.
- **Esc** suelta el cursor; **clic** en la ventana lo vuelve a capturar.
- Los controles de vuelo no cambian: W/S inclina, A/D gira el viajero.
- La cámara no atraviesa el terreno ni el agua (ya lo hace, ver
  `FollowCamera.cs`). Con voxels, tampoco las paredes de cueva: se
  acerca al viajero si algo se interpone.

## 3. Opciones (para un futuro menú)

Sensibilidad, invertir eje vertical, tiempo de regreso automático.

## 4. Decisiones del dueño

1. La cámara es **solo para mirar** (estilo Sky): A/D sigue girando al
   viajero.

## 5. Implementado (2026-12-03)

- `MouseCapture` (`flight/presentation/MouseCapture.cs`): en Windows,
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
  *(Reemplazado: distancia fija y F3, `primera_persona.md` §3.2.)*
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

- F3 alterna 1.ª persona (0,25 s) → 3.ª detrás → 3.ª de frente
  (`primera_persona.md` §3.2; antes, la rueda pasado el mínimo). A pie la vista no vuelve sola atrás y WASD camina
  hacia donde miras.
- Montado en el ave, la cámara se aleja ×2,6.

- 2026-12-05 (pedido del dueño): slider **Campo de visión en primera
  persona** en el panel (40°–100° vertical, 50° por defecto; se guarda
  en `ajustes.json` como `fov_primera_persona`). La tercera persona
  sigue en 50°; al entrar y salir de la primera persona el campo de
  visión pasa suave. A toda velocidad se le suman los mismos 16°.

## 8. Cámara montada sin temblor (2026-12-08, pedido del dueño)

Corriendo montado en algunas criaturas, la cámara temblaba demasiado.

**Causa.** Montado, la cámara sigue la posición de la física de la
montura, y su altura cambia en cada faceta del terreno. A 10–15 u/s eso
es un temblor de 5–10 Hz. El ojo de la cámara casi no se suavizaba
(ritmo 8 + 1,4 × rapidez, casi rígido corriendo) y el punto al que mira
no se suavizaba nada. En 1.ª persona, además, los ojos llevan el rebote
de la silla.

**Arreglo** (`FollowCamera`, `SmoothFollow` en `src/Core/math`):

- Montado, la **altura** del ancla de la cámara pasa por un resorte
  crítico que además copia la **tendencia** de la altura (su velocidad
  suavizada en 0,25 s). La altura es la distancia al centro del planeta.
  El ancla es el punto desde donde se ubica la cámara y hacia donde mira.
  Los ojos en 1.ª persona pasan por otro resorte igual.
  - Una pendiente se sigue sin atraso: subiendo a 3,6 u/s, el error
    queda bajo 0,02 u.
  - El rebote de cada paso casi no pasa. Queda un balanceo leve, bajo y
    amortiguado: ~17 % de un rebote de 3 Hz y menos de 15 % de facetas a
    8 Hz.
  - En tierra o en el agua, ω = 4. En el aire, ω = 25, casi rígida para
    no atrasarse al subir o picar.
  - Nunca se aparta más de 0,06 × el tamaño de la cámara. Un salto de
    más de 3 u (teletransporte) la recoloca.
  - Sub-pasos de 1/120 s: da lo mismo a 30 o a 144 cuadros por segundo.
- A pie no cambia nada.
- **Siempre 3.ª persona al montar** (`primera_persona.md` §3, ya era
  así). Al montar, la cámara pasa a 3.ª y guarda lo que tenías a pie. Al
  desmontar vuelves a eso. Montado, solo vas a 1.ª si la eliges con
  F3.
- Test: `pruebas/Core/SmoothFollowTest.cs`.

## 10. Cambios del 2026-12-30

Montado se empieza en 1.ª persona (`primera_persona.md` §3.4), con los ojos 0,2 u
más altos; F3 cambia la vista. Volando, la cámara que vuelve sola sigue la nariz de
la montura y ya no se va hacia arriba; mirar abajo pica (`mount.md` §23).
