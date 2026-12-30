# Spec: pasar Worldloom a Godot

**Estado:** Aprobado (dueño, 2026-12-29: «Sí, empieza»). El dueño: «mígrame el juego así
exactamente como está, pero en Godot. O sea, a nivel mecánico, jugable y
visual».

## 1. Objetivo y qué cuenta como «igual»

El mismo juego, con las mismas partidas guardadas, en otro motor. No se
agrega, quita ni rediseña nada durante la migración.

- **Mecánica:** las mismas pruebas de `pruebas/` pasan en Godot, con los
  mismos números.
- **Mundo:** la misma semilla da el mismo planeta, cuevas, especies y
  aldeas. Se compara por huella contra el juego de hoy.
- **Visual:** foto lado a lado, misma semilla, hora, cámara y calidad.
- **Rendimiento:** medido en release en la misma ruta; nunca peor.

## 2. Qué hay que pasar (medido)

| Parte | Líneas | Cómo |
|---|---|---|
| Código sin motor (reglas, mundo, física, guardado) | 160 200 | Traductor automático de Dart a C# |
| Código con motor o interfaz | 103 500, de las que ~23 000 son solo fotos de prueba | Traductor sobre dos capas propias escritas a mano (`src/Motor` y `src/Interfaz`) |
| Shaders propios | 22 `.fmat` y 5 `.frag` | A mano, uno por uno |
| Pruebas | 484 archivos, 467 sin interfaz | Traductor automático |
| Arte | ninguno: todo es procedural | Nada |

## 3. Decisiones

- **Godot 4.8 con C# y .NET 10.** El dueño, 2026-12-29: «si sale bien, yo
  puedo tocar código… usa la misma arquitectura. La misma SDD por completo».
  Además es lo más parecido a Dart y tiene hilos de verdad.
- **Dos capas propias sin Godot**, `src/Motor` (escena) y `src/Interfaz`
  (interfaz), con la forma de las que usaba el juego. Así también se traduce
  lo que dibuja, no solo las reglas. `src/Godot` es lo único que habla con
  Godot: lee esas dos capas y las dibuja.
- **Traductor, no copia a mano**, para lo que no toca el motor: misma
  cuenta, sin errores de transcripción, y se vuelve a correr si el juego
  de hoy recibe un arreglo.
- **Mismo azar:** `Random`, enteros de 64 bits, `hashCode` donde decida
  algo y redondeos se reproducen como en Dart. Si no, cambia el mundo.
- **La física sigue siendo la nuestra** (paso fijo de 120 Hz), no la de
  Godot: cambiarla cambiaría cómo se siente.
- **Proyecto aparte** (`worldloom-godot`). El juego de Flutter sigue
  funcionando hasta que el nuevo lo iguale y el dueño lo apruebe.

## 4. Etapas

Cada una termina con algo comprobable.

1. **Traductor** y las pruebas de reglas pasando en C#.
2. **Caminar por el planeta:** terreno, cielo, cámara y viajero. Primera
   comparación de fotos y de FPS: aquí se decide si se sigue.
3. **Todo lo visual:** agua, nubes, pasto, árboles, cuevas, criaturas,
   clima.
4. **Todo lo jugable:** picar, talar, construir, doma, combate, granja,
   aldeas, máquinas, mazmorras, titanes.
5. **Interfaz, sonido y mandos.**
6. **Coop, partidas viejas, instalador y actualizador.**
7. **Comparación completa** y cambio de juego, con el sí del dueño.

## 5. Riesgos

- **Lo visual** no sale igual solo: la luz y los tonos de Godot son
  otros. Se ajusta con fotos, material por material.
- **Coop:** se usa la misma biblioteca de WebRTC que el juego de Flutter
  (`libwebrtc.dll`) con un puente propio en C (`nativo/webrtc`, §6.5). Que
  un juego de Flutter y uno de Godot jueguen juntos no está probado.
- **Reglas que dependen del orden** de mapas y conjuntos de Dart: el
  traductor usa colecciones que conservan el orden.
- **El motor no arregla solo los tirones.** Da hilos y menos trabajo por
  dibujo, pero se comprueba en la etapa 2, no se supone.

## 6. Cómo quedó hecho

### 6.1 Sombras

La cuenta es la del juego de Flutter. Cada material aparta el punto de su
propia superficie antes de buscar la sombra: `n · (0,02 + 0,16 · pendiente)`,
con `pendiente = min(√(1 − c²) / c², 8)` y `c = max(n · sol, 0,15)`
(`WlShadowOffset`, en `motor.gdshaderinc`). El margen propio de Godot queda en
0,02 y el de la normal en 0. Da sombra la cara que mira al sol: como las mallas
van al revés por el espejo de la cámara, la luz lleva
`light_set_reverse_cull_face_mode`.

### 6.2 Luces cercanas

Antorchas, fogatas y hongos no son luces de Godot: van en una textura
(`wl_lights`, tres píxeles por luz, hasta 32) y las suma el mismo material con
la caída del juego de Flutter.

### 6.3 Efectos de pantalla (`src/Godot/Efectos.cs`)

Profundidad, nubes, rayos entre nubes, brillo, destello y tono final, en ese
orden, con los mismos sombreadores. En calidad alta se suman la sombra de
contacto (`Contacto.cs`, a media resolución), los rayos de sol en el aire
(`Rayos.cs`) y el reflejo del agua (`Espejo.cs`).

Los bordes: en alta, MSAA ×4; en media y baja, el mismo suavizado del juego de
Flutter (FXAA) en una pasada propia (`assets/passes/bordes.frag`), no el de
Godot.

Con MSAA, la profundidad del borde de la mano es un promedio que no
corresponde a nada, y el agua, que mira corrida por la refracción, la veía como
una línea de puntos. `GetSceneDepth` mira también los cuatro vecinos y se queda
con el que esté delante.

### 6.4 Hilos

En Dart cada hilo tenía su copia de todo; en C# comparten la memoria. Un dato
fijo que se usa de borrador y lo tocan dos hilos ensucia el mundo: pasó con el
color del terreno (164 de 288 trozos distintos con ocho hilos). Regla: ese
dato es de cada hilo y se anota en `tools/por_hilo.txt`.

- `python tools/compartidos.py Domain Data` lista los que faltan.
- `Pruebas --hilos` arma los mismos trozos en fila y con ocho hilos; tienen que
  salir iguales bit a bit.

### 6.5 Coop

`nativo/webrtc/puente.cc` ofrece `libwebrtc` como funciones en C;
`WebrtcNative.cs` las usa. Al salir hay que apagarla antes de cerrar el
proceso. Junto al `.exe` van `worldloom_rtc.dll`, `libwebrtc.dll` y su
licencia. `Pruebas --rtc [firestore]` une dos jugadores de verdad.
`Pruebas --sala crear <semilla> <segundos>` y `Pruebas --sala <CÓDIGO>
<segundos>` son un segundo jugador sin ventana, por internet, para probar el
juego abierto como invitado (`--unirse <CÓDIGO>`) o anfitrión (`--crear-sala`).

### 6.6 Instalador y actualización

`instalador/alas_del_reino.iss`: el mismo `AppId`, el mismo nombre de `.exe` y
de instalador, y una versión mayor. Por eso el juego de Flutter lo recibe como
una actualización normal. Se instala encima, borra lo del motor anterior y no
toca lo guardado (`%APPDATA%\alas_del_reino`).

Para probar la actualización sin tocar la instalación de nadie, se compila el
mismo `.iss` con otro `AppId`, otro nombre y otra carpeta: una vez con los
archivos de la v0.17.0 y otra con los nuevos, y se instala el segundo encima
del primero con las órdenes del actualizador (`/VERYSILENT … /RELAUNCH`).
