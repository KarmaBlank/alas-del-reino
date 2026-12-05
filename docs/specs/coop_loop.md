# Spec: Loop jugable en coop (con carreras aéreas)

Estado: **Borrador** (2026-12-04). Pedido del dueño: «genera un loop
jugable para jugar en coop» y «un modo de carreras aéreas». No se
implementa hasta que el dueño apruebe las preguntas de §8.

Encaja con la visión: RPG chill de fantasía, **sin combate**, el vuelo es
el centro y nunca debe ser un suplicio llegar a un lugar.

## 1. El loop en una frase

**Volar juntos hacia un lugar que llama la atención, despertarlo entre
todos y ganar algo que te deja volar más lejos.**

Una sesión típica (20–40 min, 2–4 jugadores):

1. Entran a la sala; el radar muestra dónde está cada uno.
2. A lo lejos se ve un **santuario dormido** (columna de luz tenue en una
   cima, isla o lago). Vuelan hacia allá juntando **plumas de luz** en el
   camino.
3. **Lo despiertan entre todos** (§4): un desafío corto que pide
   coordinarse, nunca reflejos de combate.
4. El santuario despierto abre su **circuito de carrera** (§3) y deja una
   recompensa para cada uno.
5. Corren el circuito (tantas veces como quieran); el mejor tiempo de la
   sala queda en el santuario.
6. Con las plumas mejoran el vuelo (§5): más techo y más cargas de
   impulso. Así llegan a santuarios más altos y lejanos, y el loop vuelve
   a empezar.

## 2. Plumas de luz (lo que se junta)

- Motas brillantes que flotan en lugares lindos: cimas, bajo puentes de
  roca, entre las nubes, sobre lagos. Se ven de lejos (brillo suave, con
  fundido, nada aparece de golpe).
- Sus lugares salen de la **semilla del planeta**: todos ven las mismas.
- **Cada jugador junta las suyas** (propuesta): si tú la tomas, tu amigo
  la sigue viendo y también puede tomarla. Nadie le «roba» al otro.
- Se guardan por jugador en `%APPDATA%\alas_del_reino\progreso.json`
  (por planeta). En la sala solo se manda «tomé la pluma N» para un
  destello que ven todos.

## 3. Carreras aéreas

- **Circuito**: 8–14 **aros de viento** (anillos de luz) entre puntos del
  terreno: entre montañas, por un cañón, rozando un lago, atravesando
  nubes. Generado por la semilla y el santuario, siempre volable con el
  ave (sin pasar por dentro de la roca, curvas que se pueden tomar a la
  rapidez de crucero).
- **Empezar**: cualquiera en la sala toca el santuario y elige
  **Carrera**. Los que estén cerca (≤ 150 u) entran; los demás ven un
  aviso «Carrera en el santuario de X» y pueden ir a mirar.
- **Salida**: todos aparecen montados en una línea de salida, con cuenta
  regresiva **3, 2, 1, ¡ya!** sincronizada con la hora de la sala (igual
  que el reloj del mundo, `coop.md` §5).
- **En carrera**: el siguiente aro brilla y una flecha en el borde de la
  pantalla lo señala si no se ve; el radar muestra a los rivales. Pasar un
  aro da un pequeño **impulso** (premia la línea limpia, no castiga el
  error). Saltarse un aro: hay que volver a él (sin descalificar).
- **Atajo amable**: quien va último recibe un poco más de impulso en cada
  aro (*rubber band* suave) para que la carrera sea divertida entre
  amigos de niveles distintos.
- **Meta**: tiempo de cada uno, podio de la sala y **mejor tiempo
  personal** guardado. Ganar no da más plumas que terminar (chill): da un
  adorno del santuario (p. ej. estela de color del ave).
- **Fantasma**: en las contrarreloj solo, el recorrido de tu mejor
  vuelta se ve como un ave translúcida.
- **Red**: eventos por el canal `eventos` (`carrera` con circuito y hora
  de salida, `aro` con índice y tiempo, `meta` con el total). Cada uno
  mide su propio tiempo con la hora de la sala; el anfitrión arma el
  podio.

## 4. Santuarios dormidos (lo cooperativo)

Uno por región (cada ~1,5 km), en un lugar destacado. Para despertarlo
hay que hacer **una** de estas cosas (cambia según el santuario):

- **Faroles**: 2–4 faroles alrededor; hay que encenderlos **casi al mismo
  tiempo** (ventana de 5 s). Solo se puede, pero con amigos es fácil.
- **Viento compartido**: subir en espiral por una corriente que solo se
  enciende mientras haya alguien en el centro.
- **Ofrenda**: llevar volando 3 luces sueltas desde lugares cercanos (cada
  jugador puede cargar una).

Al despertar: el santuario se ilumina (fundido de 3 s), el cielo de la
zona cambia un poco y queda marcado en el radar para siempre. Despierto
para todos los de la sala; el estado del mundo lo guarda el anfitrión
(`coop.md` §2: «cambios de los jugadores»).

## 5. Progresión (usa la del vuelo, `flight.md`)

- Las plumas suben el **nivel de vuelo** ya previsto: más techo y más
  cargas de impulso, hasta volar libre.
- Umbrales propuestos: nivel 2 con 10 plumas, 3 con 30, 4 con 60, 5
  (libre) con 100. En una sesión de 30 min se juntan unas 15–25.
- Nunca se pierde nada. Sin inventario ni hambre por ahora (la
  supervivencia queda para después, como está acordado).

## 6. Qué se ve en pantalla

- Contador de plumas discreto arriba a la izquierda (sale 3 s al juntar
  una, luego se esconde, como el resto del HUD).
- Santuarios en el radar (ícono de luz; dormido apagado, despierto
  dorado).
- Carrera: tiempo grande arriba al centro, aro actual/total y posición.

## 7. Fases de entrega (cada una se juega sola)

1. **Carreras aéreas** (lo que pidió el dueño): un circuito de prueba
   cerca del inicio, aros, salida sincronizada, tiempos, podio,
   contrarreloj solo. Sin santuarios aún: se empieza desde un poste de
   salida.
2. **Plumas y progresión del vuelo**: juntar, guardar, subir de nivel.
3. **Santuarios**: despertarlos en coop, que abran su circuito.

## 8. Preguntas para el dueño

1. **Orden**: ¿empiezo por las carreras (fase 1) como propongo?
2. **Plumas**: ¿cada jugador junta las suyas (propuesta) o son
   compartidas (si uno la toma, desaparece para todos)?
3. **Recompensa**: ¿las plumas suben el vuelo (techo y cargas, propuesta)
   o solo dan adornos (estelas, colores del ave)?
4. **Carreras**: ¿solo montado en el ave (propuesta), o también una
   categoría a pie planeando?
5. **Rubber band**: ¿ayuda suave al que va último (propuesta) o carrera
   pura?
