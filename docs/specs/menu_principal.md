# Menú principal

Estado: **Aprobado** (2026-12-30; el dueño: «ahora sí, empieza con el menú
principal»). La propuesta salió de `despues_de_migrar.md` §7. Toca
`mundos.md` §5 y §7, `ui.md` §13.2 y `coop.md` §7.

## 1. Al abrir

- El fondo es **el último mundo jugado**, de verdad: se carga como siempre y
  la cámara lo pasea. Por eso «Continuar» entra al instante.
- Encima, a la izquierda: «Worldloom» y cinco entradas: **Continuar** (con el
  nombre del mundo), **Mundos**, **Jugar con amigos**, **Opciones** y
  **Salir**. Abajo a la derecha, la versión y las novedades.
- **En este orden** (2027-01-01, dueño: «de primero que cargue el fondo del menú, y salga el
  anuncio de los parches si no lo has visto; y cuando lo cierras, salgan las opciones»): se ve el
  mundo, salen las notas del parche si hay nuevas, y al cerrarlas aparecen «Worldloom» y las
  entradas. Sin notas nuevas, las opciones salen enseguida. Mientras tanto las teclas no hacen nada
  (`MainMenuController.Opening`). Solo al abrir el juego, no al volver de un mundo.
- Nada más en pantalla: ni barras, ni manos, ni minimapa, ni avisos.
- Teclado: ↑/↓ o W/S marcan, Enter o Espacio entran, Esc vuelve. Mando: la
  cruceta marca, A entra, B vuelve.

## 2. El paseo (`Domain/MenuStroll.cs`)

- La cámara recorre una vuelta cerrada de 35 u de radio a 0,9 u/s (~4 min), a
  5 u sobre el suelo más alto que tiene cerca y 2 u sobre las copas y los
  techos, así no se mete en nada. La altura va suavizada: sin saltos.
- Mira hacia adelante y un poco hacia afuera, y el giro cambia despacio.
- **Dónde**: entre 17 centros cerca del jugador (a 0, 20 y 45 u) gana el de
  mejor vista, con una cuenta: desnivel alrededor, algo de agua a la vista
  (lo ideal, 30 %) y camino sin escalones. Empieza donde el horizonte está
  más abierto. Misma semilla y mismo sitio, mismo paseo.
- Queda a menos de 80 u del jugador: ese terreno ya está cargado y al
  continuar no hay que esperar nada.
- Empieza a las **16:48**: luz de tarde.

## 3. No se juega ni avanza la partida

- El jugador queda quieto donde estaba: sin física, hambre, daño ni caída. Su
  cuerpo y su ave no se dibujan.
- La hora de la partida se guarda al abrir el menú y vuelve al cerrarlo
  (`WorldGame.PlayTime`). La edad del mundo (rebrote, cultivos), las máquinas,
  la granja, el agua y el combate no avanzan.
- Sí se mueven viento, nubes, mar, animales, criaturas y titanes. Las
  criaturas no ven al jugador.
- Entrar y salir del paseo va con un fundido a negro de 0,3 s: esconde el
  cambio de hora y de sitio.

## 4. Mundos

- Lista con nombre, semilla y última partida. En cada uno: **Jugar**,
  **Renombrar** y **Borrar**. «Nuevo mundo» como antes (`mundos.md` §5).
- Crear o abrir otro no cierra el juego: carga a todo el ancho y entras.
- **Borrar pide confirmar** y dice qué se pierde. La carpeta va a la
  **Papelera de reciclaje**, no se destruye.
- Borrar el mundo abierto: primero se abre el siguiente más reciente y se
  vuelve al menú, y recién ahí se borra (si no, el mundo se guardaría otra
  vez al cerrarse).
- «Mi primer mundo» no se puede borrar: vive en la misma carpeta que los
  ajustes (`mundos.md` §3). Se puede renombrar.

## 5. Jugar con amigos

- Tu nombre, **Crear sala** (en el mundo abierto) y **Unirse** con el código.
  Al entrar a una sala se cierra el menú.
- El mismo panel se abre desde la pausa, sobre el juego, sin pasar por el
  menú principal.

## 6. Salir

- La pausa ofrece **«Guardar y salir al menú»**: guarda todo, sale de la sala
  y vuelve al menú sin cerrar ni recargar. Si estaba de invitado en el mundo
  de otro, recarga el suyo, con todo como lo dejó (`coop.md` §9.2).
- El anfitrión de una sala recibe antes un aviso: la sala se cierra para
  todos.
- **«Salir»** solo está en el menú principal. Desmonta la partida (cada
  sistema guarda al soltarse), espera a que terminen de escribir y cierra. La
  X de la ventana hace lo mismo; apretarla otra vez cierra ya.

## 7. Costo

El menú no cuesta más que jugar: es el mismo mundo sin física del jugador ni
interfaz de juego. Medido en §9.

## 8. Limpieza de textos

La lista de textos, botones y paneles que ya no corresponden está en
`textos_viejos.md`. **No se quita nada hasta que el dueño la revise.**
