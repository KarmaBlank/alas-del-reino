# Spec: mazmorras (el templo antiguo)

**Estado:** Aprobado (dueño, 2026-12-28: «de una con las mazmorras y todo»).
Detalle de la fase B de `santuarios_y_mazmorras.md`. Hecha: el primer
templo, repartido por todo el planeta.

## 1. Qué es

Un templo de sillar que se ve de lejos, con cinco salas y un tesoro. Se
resuelve en 5–10 minutos, solo o con amigos. No usa menús ni marcas: ves la
torre, vas, y cada sala se entiende mirando.

Está hecho con las **piezas de construcción**, por el mismo camino que las
casas de aldea (`FolkTowns`): dibujo unido, choques, pisos, escaleras y
techos que la cámara no atraviesa. No son del jugador, así que el pico, el
martillo y el fuego no las tocan.

## 2. Las salas

Celdas de 0,7 u y niveles de 0,735 u; 14 celdas de ancho (9,8 u) y 68 de
fondo (47,6 u), sobre un podio de 3 niveles. La torre del tesoro llega a 28
niveles (20,6 u): pasa las copas y se ve desde el bosque.

| Sala | Celdas | Qué hay | Cómo se pasa |
|---|---|---|---|
| Atrio | 8 | columnas y dos braseros encendidos | escalinata y a caminar |
| Galerías | 14 | un laberinto a oscuras, distinto en cada una | seguir las antorchas |
| Foso | 14 | falta el piso; abajo, 2,2 u de caída | pilares: saltos rectos de una celda de hueco; planear; gancho |
| Guardia | 16 | salvajes del lugar y una abertura en el techo | cansarlas a todas |
| Fuego | 10 | cuatro braseros apagados | prenderlos con antorcha, flecha o fuego |
| Tesoro | 6 | el cofre, bajo la torre | abrirlo; se abre la salida de atrás |

- Caer al foso no hace daño: una escalera de mano devuelve a la entrada.
- Guardia y fuego se cierran con una **losa** que baja al suelo cuando la
  sala está resuelta. Ninguna sala pide un poder.
- Los braseros son cuatro muros bajos con la llama en el medio.
- La guardia: 2 salvajes territoriales de una especie de tierra del mundo (3
  a más de 4 000 u del inicio), del nivel que toca a esa distancia. No se
  doman, así que no llevan pista encima.
- La abertura del techo es un atajo a la guardia: vale.

### 2.1 Las galerías

Pedido del dueño (2026-12-28): «que sea el camino de una mazmorra».
Pasillos de dos celdas en una cuadrícula de 7 × 7, con techo bajo (3
niveles). Salen de la semilla: siempre hay un camino, y uno solo, de la
entrada al fondo. **Las antorchas marcan ese camino**; lo oscuro no lleva a
la salida. En el rincón ciego más hondo hay un cofre chico (1–2 de cristal y
4–8 de carbón), una vez por jugador: el premio de quien se desvía.

### 2.2 Que se note que es una mazmorra

- Piedra vieja: el tono de las piezas baja a la mitad, y el sillar se mezcla
  en manchas con piedra tosca.
- Sin ventanas en las salas. Adentro la luz de afuera se apaga con el mismo
  fundido de las cuevas y mandan las llamas; la guardia tiene la abertura
  del techo.
- Antorchas de pie en las galerías, el foso y la guardia.
- Bloques caídos y pilares rotos contra los muros, sin tapar el paso.

### 2.3 Los bordes

Quien salta corto no queda colgado del labio de un pilar o de un muro:
resbala a 0,8 u/s y cae. Vale para todo borde del juego, no solo aquí.

## 3. Dónde

Una por celda de 3 000 u, con la semilla: 154–167 por planeta (medido en
tres semillas). Hace falta un lugar seco donde el suelo no cambie más de 3 u
en la huella, lejos de aldeas y santuarios. El frente mira al lado donde el
suelo está más cerca del piso. **Los lagos cuentan como agua** aunque su
fondo esté sobre el mar (el primero que se probó salió hundido en uno); los
santuarios siguen la misma regla.

Una escalinata ancha no lleva baranda entre peldaños vecinos: el jugador se
atascaba en la junta. Vale también para las que construye el jugador.

## 4. Premio y guardado

El cofre da una vez por jugador y mundo: un **huevo de una especie de
cualquier lugar del planeta** (también de las que viven lejos), 4–6 de
cristal y 3–5 lingotes de cobre o de hierro. Nada de eso es exclusivo: quien
no explora lo consigue por otro lado. Se guardan las que resolviste; una
resuelta queda abierta y sin guardia.

## 5. Con amigos

Lo que se abre, se abre para todos los de la sala: guardia vencida, cada
brasero y el cofre viajan como eventos. El premio es para cada uno. La pelea la lleva el
anfitrión; si no está en la sala, la guardia duerme y la losa se abre sola a
los pocos segundos: nadie queda trabado.

## 6. Presupuesto

≤ 0,3 ms de CPU por cuadro adentro, 0 a más de 1 500 u. Armar una no da
tirones: se sube de a trozos.
