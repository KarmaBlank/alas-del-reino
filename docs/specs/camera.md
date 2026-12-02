# Spec: Cámara con mouse

Estado: **Borrador** (pendiente de aprobación del dueño).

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

## 4. Preguntas para el dueño

1. ¿Quieres que A/D gire hacia donde mira la cámara (estilo juego de
   acción), o que la cámara sea solo para mirar (estilo Sky)? Este spec
   asume **solo para mirar**.
