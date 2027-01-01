# Spec: Coop por internet

Estado: **Aprobado** (2026-12-04): con las propuestas de §11. El
proyecto de Firebase es **el mismo de Ecos del Tiempo** (el dueño cambió
de idea: primero dijo uno nuevo).

Código previsto: `src/Features/Coop/{domain,data,presentation}`.

## 1. Objetivo

Dos a cuatro amigos, cada uno en su PC con Windows y en su casa, juegan
juntos en el mismo planeta. Se ven caminar, caer y volar en sus aves,
cada uno con la suya. Para entrar basta con un ejecutable y un código de
sala de 5 letras; no hace falta abrir puertos ni crear cuentas.

Como el juego es chill y sin combate, no hace falta precisión de
shooter: basta con que el otro se vea suave y cerca de donde está de
verdad.

## 2. Qué se comparte (y qué no)

Se aplica la decisión de arquitectura de `CLAUDE.md`: **se comparte la
semilla, nunca la malla**.

| Dato | Quién lo manda | Cuándo |
|---|---|---|
| Semilla del planeta (`PlanetConfig.seed`) | anfitrión | al entrar |
| Identificador del mundo (§9.2) | anfitrión | al entrar |
| Hora del mundo | anfitrión | al entrar y cada 10 s (corrige la deriva) |
| Semilla del ave de cada jugador | cada uno | al entrar y al cambiar de ave |
| Nombre y color del jugador | cada uno | al entrar |
| Estado del jugador (viajero + ave) | cada uno | 20 veces por segundo |
| Eventos (llamó al ave, montó, se bajó, salió) | cada uno | al ocurrir |

**No se comparten**: el terreno, la hierba, las nubes ni el agua. Cada
PC los genera igual desde la semilla. Los cambios al mundo (construir,
romper) llegarán con esas mecánicas y viajarán como eventos.

## 3. Conexión (como Ecos del Tiempo, que ya funciona en Windows)

- **WebRTC** (`libwebrtc`, con el puente propio de `nativo/webrtc`,
  `migracion_godot.md` §6.5) entre las PCs, con STUN público de
  Google (`stun.l.google.com:19302`).
- **Firestore solo para presentarse** (señalización): oferta,
  respuesta y candidatos ICE. En Windows se usa la **API REST** de
  Firestore por HTTP, no el plugin `cloud_firestore`: en escritorio el
  plugin perdía eventos y la entrada se colgaba (problema ya resuelto en
  Ecos). La API REST consulta cada 0,5 s mientras alguien entra y deja de
  consultar cuando la conexión ya está abierta.
- **Sala**: código de 5 caracteres sin letras confusas
  (`ABCDEFGHJKLMNPQRSTUVWXYZ23456789`). Se guarda en
  `rooms/{código}/peers/{id}` con sus candidatos, como en Ecos, y vence a
  las 6 h (`expiresAt`). El anfitrión la borra al cerrar.
- **Topología en estrella**: cada invitado se conecta solo al
  anfitrión, y el anfitrión reenvía. Con 4 jugadores son 3 conexiones.
- **Sin servidor TURN**: si las dos redes tienen NAT simétrico (algunas
  redes móviles o corporativas), no conectan. Se muestra «No se pudo
  conectar con la sala» y no se cuelga. Ver §11.

## 4. Canales y mensajes

Dos canales de datos por conexión. Aquí se corrige algo que en Ecos
causó un ping de 39 s por la cola:

1. **`estado`**: **no confiable y sin orden** (`ordered: false`,
   `maxRetransmits: 0`). Lleva el estado de cada jugador. Si un paquete
   se pierde, llega otro a los 50 ms; nunca se hace cola.
2. **`eventos`**: confiable y ordenado. Lleva el saludo, la hora, el
   cambio de ave, los eventos y la salida. Son pocos mensajes.

**Estado del jugador** en binario, 160 bytes:

- número de envío y hora de envío;
- posición, adelante, rapidez, subida e inclinación del viajero;
- modo (`grounded`, `falling`, …), voltereta, fase de pasos;
- montado o no, progreso de montar;
- posición, adelante, modo y fase de aleteo del ave.

Las posiciones van en 64 bits (a 12 500 u del centro, 32 bits dejan
saltitos de un milímetro). A 20 por segundo son unos 3,2 KB/s por
jugador. El anfitrión, con 3 invitados, sube unos 30 KB/s. Cabe en
cualquier conexión.

**Saludo**: `hola` (versión del protocolo, nombre, semilla del ave) →
`bienvenido` (semilla y terreno del planeta, identificador del mundo, hora, jugadores presentes) o
`rechazo` (sala llena o versión distinta: «Tu juego es de otra versión»).

## 5. Autoridad: cada uno manda en lo suyo

- **Cada PC simula solo a su jugador y a su ave**, con la misma física
  de 120 Hz de siempre. No hay predicción ni reconciliación: el juego no
  tiene choques entre jugadores ni combate que lo exijan.
- El anfitrión solo es dueño de la **hora del mundo** y de la lista de
  jugadores (y, más adelante, de los cambios al mundo).
- Sin anti-trampas: se juega con amigos.

## 6. Cómo se ven los otros

- **Interpolación con 100 ms de retraso**: se guardan los últimos
  estados recibidos y se dibuja entre dos de ellos, como el dibujo local
  entre pasos de física. Si falta un paquete, se extrapola como mucho
  150 ms y luego se espera.
- Los modelos son los mismos (`TravelerModel`, `BirdModel` con la
  semilla del otro), así que las animaciones procedurales salen solas
  del estado: caminar, paracaidista, picada, montado, aleteo.
- **Nada aparece de golpe** (regla de LOD con fundido):
  - al entrar o salir, el jugador y su ave aparecen y desaparecen con un
    fundido de 0,5 s (si el material no admite transparencia, se usa
    escala de 0 a 1, como un «pop» suave);
  - si el otro se salta más de 30 u (por lag), se desliza en 0,3 s en vez
    de teletransportarse.
- **Nombre flotante** sobre cada jugador, más tenue de lejos. Fuera de la
  pantalla, una flecha en el borde, como la del ave que viene.
- Más allá de 2 km no se dibuja (fundido) y solo queda la flecha.

### 6.1 Radar (pedido del dueño, v0.1.1; implementado)

«Un radar para ver dónde están los demás jugadores».

- Círculo abajo a la derecha, de 150 px, **solo en una sala con al menos
  otro jugador** y en vuelo/a pie (no en la vista de órbita). Visible
  siempre, también con el mouse capturado; no tapa nada importante.
- **Gira con la cámara**: arriba es hacia donde miras (en un planeta no
  hay norte útil). Tú eres un triángulo en el centro.
- Cada jugador es un punto de color (el mismo color siempre para el
  mismo jugador) con su nombre. La posición sale de proyectar al otro
  sobre el plano tangente del planeta donde estás; la distancia es la
  del arco sobre la superficie.
- Alcance: **600 u** al borde. Más lejos, el punto queda pegado al borde
  (un poco más chico) en su dirección, con la distancia debajo del
  nombre, así siempre se sabe hacia dónde ir.
- Altura: una flechita ▲ si el otro está más de 15 u más arriba, ▼ si
  está más abajo.
- Distancia en metros, a la escala del viajero (0,2 u ≈ 1,7 m, o sea
  1 u ≈ 8,5 m): «120 m», «3,4 km».
- Se refresca 10 veces por segundo (el estado llega a 20 Hz); el dibujo
  es un `CustomPaint`, sin costo apreciable.
- Cálculo en `coop/domain/Radar.cs` (Dart puro, con pruebas).

## 7. Pantallas

**Desde el 2026-12-30** «Jugar con amigos» está también en el menú principal
(`menu_principal.md`).

Al abrir el juego, una pantalla simple con el planeta de fondo:

- **Continuar · <mundo>** (antes «Jugar solo»): sigue en el mundo de
  ahora. **Mundos** abre la lista de mundos y «Nuevo mundo»
  (`mundos.md` §5, 2026-12-15).
- **Crear sala**: muestra el código grande, con un botón para copiarlo,
  y entra al mundo. Los demás aparecen cuando se unen.
- **Unirse**: un campo para el código (acepta minúsculas y espacios)
  y el nombre del jugador (se recuerda).

En el juego:

- **con el mouse suelto (Esc)** aparece, arriba a la derecha, el panel
  de la sala: código con botón para copiarlo, los jugadores, el ping y
  **Salir de la sala**. Jugando, la pantalla queda limpia: el panel de
  información del viajero también sale solo con Esc (pedido del dueño).
  Fuera de una sala, ese panel ofrece **Jugar con amigos**, que vuelve a
  abrir el inicio;
- **Salir de la sala** guarda lo del invitado y lo devuelve a su propio
  mundo, con la carga a todo el ancho (`mundos.md` §8);
- si el anfitrión se va o la sala se cae, los demás ven «El anfitrión cerró
  la sala» y siguen jugando solos en ese mundo, sin que nadie los mueva de
  donde estaban. En Esc tienen **Volver a mi mundo**. La migración de
  anfitrión queda para después.

## 8. Ejecutable para jugar

- Se reparte el zip de `build\windows\x64\runner\Release` (unos MB más
  que hoy por WebRTC). Se descomprime y se abre `alas_del_reino.exe`.
- La configuración de Firebase (id del proyecto y clave web) va dentro
  del ejecutable, como en Ecos. Las reglas de Firestore limitan qué se
  puede escribir y que todo vence a las 6 h.
- Windows puede mostrar «Windows protegió su PC» porque el ejecutable no
  está firmado: se entra con «Más información → Ejecutar de todas
  formas». Firmarlo queda para después.
- Para probar sin un amigo, se pueden abrir dos copias en la misma PC
  con `--jugador 2`, que cambia el nombre y el archivo de preferencias.
  Con `--sala-local` (o mientras no haya proyecto de Firebase) las
  salas son **locales**: UDP en 127.0.0.1, código `LOCAL`, solo para
  probar en una PC. `--crear-sala` y `--unirse CÓDIGO` entran sin pasar
  por el inicio.

## 9. De quién es el mundo

Guarda solo el anfitrión, y el invitado **nunca escribe el mundo de su
amigo sobre el suyo** (`WorldOwner.cs`), aunque tengan la misma semilla
(el primer mundo de todos es la 42) y aunque ya haya salido de la sala:

- Al entrar se desmonta el mundo propio y cada parte guarda lo suyo, como al
  cambiar de mundo. En el del amigo no se escriben recursos, obra, huerta,
  terreno, agua, estaciones, fauna ni puntos de reaparición.
- Si la sala se cae se sigue jugando en ese mundo, con un aviso de que ya no
  se guarda. Vuelve a escribir solo al cargar un mundo propio.
- La mochila, las criaturas y el mapa explorado son del jugador: se
  guardan siempre, en lo suyo de **ese** mundo (§9.2).

## 9.2 Lo del invitado va por mundo

Aprobado por el dueño el 2026-12-30 («tu inventario va por el mundo»,
`despues_de_migrar.md` §6).

- **Identificador del mundo** (`worlds/domain/WorldIdentity.cs`): 32 letras
  hexadecimales al azar. No sale del nombre, la fecha, la ruta ni la PC. Está
  en `identidad.json`, dentro de la carpeta del mundo; el que no lo tiene lo
  recibe al abrirse. Si no se puede leer o guardar, no se abre sala: con uno
  distinto cada vez, los invitados no encontrarían lo suyo.
- El anfitrión lo manda en `bienvenido` (`mundo`). El código de la sala
  cambia cada vez; esto no.
- **El invitado** guarda en su PC, en `visitas\<identificador>\`, con la misma
  forma que un mundo: mochila, recetas, equipo, vida, criaturas, Códice, mapa,
  guía y progreso. La primera vez llega sin nada; al volver encuentra lo que
  dejó, aunque cambie el código o el nombre del mundo.
- **Entrar** es un cambio de mundo (`Worlds.Visit`, `mundos.md` §8): primero
  saluda y, si lo aceptan, se guarda y desmonta lo propio y se monta el juego
  con la carpeta de la visita. Los dos guardados nunca están abiertos a la vez,
  así que no se pueden mezclar. Si la sala se cierra durante la carga, vuelve a
  su mundo, al menú, con el motivo.
- **Si la sala se cae**, lo del invitado se guarda en ese momento y se sigue
  guardando en la visita mientras juegue ahí.
- Estando de visita no se puede abrir una sala: el mundo no es suyo.
- **El identificador llega por la red**: antes de usarlo en una ruta tiene que
  ser exactamente 32 caracteres de `0-9a-f`. Cualquier otra cosa cuenta como si
  no hubiera llegado.
- **Anfitrión de una versión anterior** (no manda identificador): no se entra y
  se pide actualizar. Guardar por semilla mezclaría mundos de amigos distintos
  (el primero de todos es la 42), y entrar sin guardar perdería lo juntado. El
  mundo propio no se llega a tocar.
- Un invitado de versión anterior sí entra: guarda a su manera, en su PC.
- Lo que alguien juntó de invitado antes de esto queda en su propio mundo,
  donde ya estaba.

## 9.1 Rendimiento

- La red corre fuera del cuadro: los mensajes llegan por los callbacks
  de WebRTC y solo se copian a un buffer. Costo en el hilo principal:
  **≤ 0,3 ms por cuadro** con 4 jugadores.
- Cada jugador remoto suma un viajero y un ave, unas 3000–6000
  primitivas y pocas llamadas de dibujo. Con 3 remotos, la meta es
  **≤ 1 ms de GPU**, tomado del margen. Se mide en release antes de dar
  esto por terminado.
- La consulta por HTTP a Firestore solo corre mientras alguien entra.

## 10. Pruebas

Toda la lógica vive en `coop/domain`, en Dart puro, y se prueba sin red
con un transporte falso que pierde y desordena paquetes:

- codificar y decodificar el estado y los eventos (ida y vuelta exacta);
- interpolación: con un 20 % de paquetes perdidos y 80 ms de variación,
  el remoto no salta más de lo esperado;
- saludo: versión distinta → rechazo; sala llena → rechazo;
- el anfitrión reenvía a todos menos al que envió;
- la hora del mundo converge sin saltos.

Además, una prueba de humo contra el proyecto real de Firestore
(`tool/`): crear sala, unirse y borrarla. Y una prueba manual con dos
copias en la misma PC y otra entre dos casas.

## 11. Preguntas para el dueño

1. **Proyecto de Firebase**: ¿uno nuevo y propio para Alas del Reino
   (recomendado: cuotas y reglas aparte de Ecos) o reutilizamos el de
   Ecos del Tiempo? Si es nuevo, tienes que crearlo tú en la consola de
   Firebase (con Firestore activado) y pasarme el id del proyecto.
2. **Máximo de jugadores**: propongo **4**.
3. **TURN** (para que conecten las redes difíciles): ¿lo dejamos fuera
   por ahora, como en Ecos, o buscamos uno gratuito o pagado?
4. **Qué se hace juntos en la v1**: propongo solo verse, caminar y volar
   juntos. Ideas para después: subirse de pasajero en el ave de otro,
   saludar con un gesto y ver el ave del otro atraparlo.

## 12. Implementado (2026-12-04)

Código: `src/Features/Coop/`.

- `domain/` (Dart puro, probado): `CoopLink.cs` (conexión y
  transporte), `PlayerSnapshot.cs` (estado de 160 bytes),
  `RemotePlayer.cs` (interpolación con 100 ms de retraso, reloj de
  dibujo suave, extrapolación de 150 ms, deslizamiento de saltos de más
  de 30 u), `CoopSession.cs` (estrella; mensajes `hola`, `bienvenido`,
  `rechazo`, `entro`, `salio`, `ave`, `hora`, `ping`/`pong`, `adios`) y
  `WorldClockSync.cs`.
- `data/`: señalización REST de Firestore copiada de Ecos del Tiempo,
  `WebrtcTransport.cs` (dos canales negociados: id 1 `estado` sin
  orden ni reenvíos, id 2 `eventos`), `LocalUdpTransport.cs` (sala
  local) y `FirebaseConfig.cs` (**vacío hasta que exista el
  proyecto**). `firestore.rules` y `tool/coop_signaling_smoke.dart`.
- `presentation/`: `CoopController.cs`, `RemoteAvatar.cs` (mismo
  viajero y misma ave; aparecen y se van encogiéndose en 0,5 s),
  `CoopPanels.cs` (inicio y panel de sala).
- Al entrar, los invitados aparecen detrás del anfitrión, alternando
  lados (1,5 u al costado y 3 u atrás), y con su propia ave.
- Prueba con la PC sola: `Pruebas --sala crear <semilla> <segundos>` o
  `Pruebas --sala <CÓDIGO> <segundos>` es un segundo jugador sin ventana que
  entra por internet a la sala del juego (`pruebas/Sala.cs`).
- Arreglado de paso: las marcas sobre la imagen («E Montar», nombres)
  salían en espejo horizontal (`FollowCamera.project` usaba la
  izquierda como derecha).

Probado en el juego con la sala local (dos copias en esta PC):

- el invitado ve al anfitrión, con su nombre, su ave y sus cambios de
  ave en vivo, montar y despegar;
- al cerrar el anfitrión, el invitado ve «El anfitrión cerró la sala» y
  sigue jugando solo, a 60 FPS;
- con las dos copias abiertas, cada una va a 42–60 FPS (comparten la
  misma GPU). Una sola copia con otro jugador remoto queda por medir
  cuando se pruebe entre dos PCs.

- **Por internet**, con el Firestore de Ecos del Tiempo
  (`echos-del-tiempo`): `tool/coop_signaling_smoke.dart` da OK contra el
  proyecto real, y dos copias en esta PC se conectaron por WebRTC con un
  código real (el invitado ve al anfitrión con su nombre; el anfitrión
  ve a «Viajero 2», 0 ms).
- Se comparte la colección `rooms` y las reglas de Ecos, sin cambiarlas
  (mismo formato de documentos). Un código de Ecos escrito en Alas (o al
  revés) no conecta. Los códigos son al azar entre 33 millones, así que
  chocar es muy raro. Las lecturas cuentan en la misma cuota gratis
  (50 000 por día); solo se consulta mientras alguien entra.

Pendiente:

- Prueba entre dos casas.
- Salir de la sala del lado del invitado y la sala llena solo están
  probados en `flutter test`, no en el juego.
