# Spec: Carreras de tierra y agua, cristales de habilidad, altar y arenas (fase 12)

> **En pausa (dueño 2026-12-11).** Las carreras de tierra y agua, sus
> pistas, el altar y los cristales se esconden del juego: el código y
> los sitios del atlas quedan, sin dibujarse ni largarse
> (`Paused.races`, `--con-carreras` para probar).

Estado: **Retirado** (2026-12-30: carreras y arenas se quitaron del juego,
`textos_viejos.md`; queda como historia). Antes: **Aprobado** (2026-12-06, «sigue con todo lo que queda», con mis
recomendaciones; tarea de la noche de la sesión principal). Baja a
números `loop_criaturas.md` §12.1–12.2 y §19 (fase 12), sobre lo que ya
corre de `coop_loop.md` §3 (carreras aéreas). Si algo choca, manda este
spec para la fase 12.

Código: `src/Features/Race/Domain/TerrainCourse.cs`,
`SkillCrystals.cs`, `RaceTracks.cs` (Dart puro);
`src/Features/Race/Presentation/TrackController.cs`, `track_view.dart`
y `GateMeshes.cs`; las arenas en `src/Features/Villages/Domain/Arenas.cs`
y en `VillageController`. `RaceController.cs`, `BuildingController.cs`
y `WorldPage.cs` solo reciben ganchos chicos.

## 1. Tres tipos de carrera

| Tipo | Montura | Puertas | Circuito |
|---|---|---|---|
| Aérea (la de hoy) | el ave | aros de luz | óvalo de 600 × 350 u, sube a las nubes |
| **Terrestre** | compañera de tierra o anfibia, montada | **arcos de piedra** (dos menhires y un dintel) | lazo de ~700 × 380 u por llanos, valles y costas |
| **Acuática** | compañera de agua o anfibia, montada | **pares de boyas** con una cinta de luz | lazo de ~600 × 350 u por mar, bahías o lagos |

- Se corre con lo que se monta: a pie o en el ave no se puede largar una
  terrestre ni una acuática («Monta una compañera de tierra»). Una
  anfibia corre las dos.
- Rapidez de referencia: tierra ~11–14 u/s y agua ~9–12 u/s
  (`MountTuning`). Una vuelta dura 60–90 s, como la aérea.
- Todo lo que ya funciona sigue igual: cuenta regresiva sincronizada,
  impulso al pasar una puerta, ayuda al último, rebufo, aletazo, poderes
  (ahora rombos de cristal que giran, como los de hoy), fantasma,
  revancha y podio. El HUD y el flujo son los de `RaceController`.

## 2. El circuito sobre el terreno (`TerrainCourse`)

Determinista: sale de la salida, el rumbo, el tipo y el planeta. Todos
arman el mismo, como el aéreo, y en la red solo viaja (salida, rumbo,
tipo).

- **Forma**: el óvalo del aéreo (con sus curvas en S) en el plano
  tangente, con 10 puertas. Se prueban 12 rumbos (girando de a 30°, con
  el pedido primero), con el óvalo hacia la derecha y hacia la izquierda,
  y en 5 tamaños (100 %, 70 %, 50 %, 35 %, 25 %). Se queda el primero que
  sirve.
- **Puertas que se acomodan**: cada puerta 1–9 puede correrse hacia
  adentro o afuera del óvalo (radio × 1; 0,85; 1,15; 0,7; 1,3; 0,55;
  1,45) y a lo largo de él (±0,12 y ±0,24 rad). Se toma la primera que
  cae en buen suelo y cuyo tramo desde la anterior sirve. La 10 es la
  salida (la meta). Así el lazo esquiva lagunas y cerros sin rehacerse.
- **Sirve si** cada tramo, muestreado cada 8 u (más la salida y cada
  puerta), cumple:
  - **tierra**: es tierra (≥ 0,6 u sobre el mar, fuera de lagos), con
    pendiente entre muestras ≤ 0,45. Así va por llanos, valles y laderas
    suaves, y rodea cerros y paredes. Un tramo puede **vadear** agua de
    ≤ 0,8 u de hondo (los llanos tienen muchos charcos); una puerta, no;
  - **agua**: es agua (mar o lago) con ≥ 1,2 u de hondo, para que la
    montura nade y no encalle. Se muestrea cada 4 u (un bajo angosto
    encalla).
- **Puertas**:
  - tierra: centro a 1,6 u sobre el suelo;
  - agua: centro a 1,2 u sobre el agua.
  El plano de cada puerta mira hacia donde va el circuito. Se cruza como
  un aro (radio de conteo 4,5 × 1,3 u), así que pasar entre los menhires
  cuenta.
- Si nada sirve: «Aquí no cabe un circuito» y no se larga.

## 3. Dónde se corre

- **Pistas del mundo**: cada sitio `track` del atlas (~200 por planeta)
  tiene un **poste de salida** (un poste de madera con banderín) y su
  circuito terrestre. Si el sitio cae en el bajo de la costa, el poste
  va a la tierra firme más cercana (≥ 1,6 u sobre el mar, a ≤ 200 u).
  Los que tienen agua honda a ≤ 400 u, con lugar para correr (un disco
  de 60 u de radio todo de ≥ 1,2 u de hondo, así no sale de una laguna
  chica), tienen además un **muelle de salida** y su circuito acuático,
  que empieza en esa agua. El rumbo sale del id del sitio (razón áurea), como en los
  santuarios.
- El circuito de cada pista a ≤ 1500 u se arma en un isolate (la más
  cercana primero, una a la vez, ~20 ms). Su poste aparece con fundido
  cuando el circuito está listo, con su nombre («Pista de tierra» o
  «Pista de agua»); si no cabe, no aparece. Se va con fundido.
- **E** a ≤ 6 u del poste (≤ 9 u del muelle), **montado** en una
  compañera, larga la carrera (en la sala, para todos: el invitado la
  pide y el anfitrión da la largada). Montado, esa E va antes que
  bajarse; a pie la E sigue siendo para montar. Con la compañera que no
  es («Monta una compañera de agua para correr aquí») no larga.
- Al largar, cada PC arma el mismo circuito (~20 ms, dentro de la cuenta
  regresiva de 5 s). Las puertas son el arco o las boyas y, en la que
  toca, el aro dorado de siempre (el dintel queda sobre él).
- La salida es la línea junto al poste. No hay teletransporte: cada uno
  corre desde donde está, y los que estén a ≤ 40 u del poste entran.
  Mover una criatura montada de un salto es de la fase 5, así que se
  deja así a propósito: es lo más simple y no rompe nada.
- Las aéreas siguen saliendo de los santuarios despiertos (C).

## 4. Cristales de habilidad

Se ganan en carreras y se **equipan en la montura** (un cristal por
montura: el ave y cada compañera). Solo valen en carrera y son chicos:
dan estilo, no ganan solos (regla «Justo» de `coop_loop.md` §3).

| Cristal | Efecto en carrera |
|---|---|
| Cristal de chispa | Larga con una Ráfaga en la mano |
| Cristal de escudo | Larga con un Escudo de viento puesto |
| Cristal de estela | Rebufo desde 1,5 × más lejos |
| Cristal de puerta | +25 % de impulso al pasar cada puerta |
| Cristal de brisa | Cada 3 puertas, un Viento a favor |
| Cristal de calma | Los poderes ajenos te frenan la mitad del tiempo |

- **Cómo se ganan** (chill: terminar vale, no hace falta ganar):
  - la **primera vez** que terminas el circuito de una pista, te da su
    cristal (cada pista tiene uno, por su semilla);
  - además, **cada 3 carreras terminadas** (de cualquier tipo, también
    las aéreas), uno al azar.
- Los repetidos se juntan (hasta 9 de cada uno). Equipar no gasta.
- **Equipar**: junto a un poste o muelle, con 1–6 se pone ese cristal en
  la montura actual (otra vez lo saca); a pie o en el ave es el del ave.
  El nombre del poste lo recuerda («E largar · 1–6 cristal»). Se guarda en
  `jugador_carreras.json`, junto con las pistas terminadas y los mejores
  tiempos. Es del jugador, no del mundo.
- En coop cada uno aplica sus cristales en su propia física, como los
  poderes. El aviso de la largada dice qué cristal lleva cada uno.

## 5. Altar de carreras (pieza de la fase 9)

- **E** sobre el altar (a pie) abre las pistas cercanas y el **panel del
  altar** (§5.1).
- **Abre los circuitos cercanos**: las pistas a ≤ 3000 u del altar
  quedan marcadas para siempre (en ese mundo). Su poste se ve desde
  3000 u y sale en la brújula. El panel las lista, con la distancia y
  el rumbo.
- Con el altar se juega con los amigos sin salir de la base: la largada
  es la de siempre, para toda la sala.

### 5.1 Panel del altar (2026-12-08, pedido del dueño: «terminar todo lo pendiente»)

El panel va abajo al centro, como el de un aldeano (`ui.md` §6, zona E).
**1–3** eligen, **Esc** u otra **E** lo cierran, y se cierra solo a más
de 10 u del altar.

| Tecla | Carrera | Qué hace |
|---|---|---|
| 1 | **Aérea** | Larga desde el altar, como un santuario (siempre se puede) |
| 2 | **De tierra** | Pone un **poste de salida** 4 u delante del altar, a la altura del altar (sobre el piso de la base). Si ya vas montado en una compañera de tierra, larga ya; si no, se larga con E en el poste, como en una pista |
| 3 | **De agua** | Pone un **muelle de salida** en el agua honda más cercana a ≤ 400 u (la regla del muelle de una pista, §3: disco de 60 u) y dice a cuánto y hacia dónde queda; se larga con E en el muelle, montado en una compañera de agua |

- El rumbo de salida sale del lugar del altar (redondeado a 1 u, razón
  áurea): la misma base da siempre los mismos circuitos, así el mejor
  tiempo sirve para la revancha.
- Los dos circuitos (tierra desde el altar y agua desde el muelle) se
  arman al abrir el panel, en un isolate (~40 ms), con `TerrainCourse`
  (§2). Mientras, sus líneas dicen «Buscando un circuito…»; si no cabe,
  queda en gris con el motivo («Aquí no cabe un circuito de tierra», «No
  hay agua honda a menos de 400 u»).
- Abajo, **Pistas abiertas**: las 5 más cercanas de las que abrió el
  altar, con la distancia, el rumbo («adelante a la izquierda»: respecto
  de la cámara, porque en el planeta no hay un norte que se vea), ✓ si
  ya la terminaste y tu mejor tiempo. Se actualiza cada 0,5 s.
- Las salidas del altar no son pistas del atlas: no dan el cristal de
  primera vez (sí cuentan para el «cada 3 carreras»). Viven mientras
  dure la partida; abrir el panel otra vez y elegir de nuevo las mueve.
- En coop, la largada es la de siempre (el invitado la pide al
  anfitrión con su salida y su `tipo`).
- Pruebas: el rumbo es tangente y el mismo cada vez; junto a pistas con
  muelle hay salida de tierra y de agua (el agua, honda y a ≤ 440 u, en
  la superficie); en tierra seca lejos del agua no hay de agua; el rumbo
  en palabras respeta la derecha de la cámara.

## 6. Arenas de duelos junto a las aldeas

- Cada aldea (no los campamentos) tiene una **arena**. Se busca a 60–160 u
  de su centro, fuera de su radio, en tierra plana: en 20 u de radio la
  pendiente es ≤ 0,15. Se prueban 16 rumbos × 3 distancias, por la
  semilla, y si nada sirve esa aldea no tiene arena.
- Se ve como un **círculo de piedras** de 14 u de radio, con dos
  estandartes del color de la cultura de la aldea. Es una malla por
  arena, cargada con la aldea.
- **El guardián**: una criatura grande (×1,5 de tamaño) que descansa
  echada en el centro. Su cuerpo en la arena es de la fase 5 y queda
  pendiente: hoy el nombre sobre la arena dice especie y nivel, y el
  cuerpo aparece en el duelo. La especie sale del Códice por la semilla de la
  aldea, entre las de tierra que viven en ese bioma (si no hay, una
  cualquiera de tierra). Su nivel es el de la región + 5: 10 cerca del
  inicio, hasta 45 lejos.
- **E** en el borde (a ± 4 u del círculo): «Retar al guardián». Abre un duelo de zona
  (`DuelKind.arena`, por el `DuelHost` del combate) con la regla de
  siempre (§6: nadie muere, se cansan). Es coop: entran todos los que
  estén en la zona.
- **Premio** al ganar: escama 2 y cristal 1, más 1 cristal (1 de 4).
  - El huevo llega con la fase 10 (nido incubador): hoy queda anotado y
    no se da.
  - Se puede retar **una vez por día de juego** por arena: después, «El
    guardián descansa hasta mañana».
- Perder no cuesta nada.

## 7. Presupuesto

| Qué | Dibujos |
|---|---|
| Puertas de una carrera (10 × 2 nodos, brillante y tenue) | igual que los aros de hoy: ≤ 20, solo corriendo |
| Postes y muelles cercanos | 1 por poste a ≤ 1500 u (son pocos: 0–3) |
| Arena cercana (≤ 1500 u, como la aldea) | 1 por arena, a lo sumo 2 |
| Guardián de la arena | el cuerpo de la fase 5 (1–2) |

- Las puertas son mallas facetadas chicas (arco ~120 triángulos, boya
  ~80), con el material de la escenografía. No entran al reflejo.
- CPU: el circuito se arma una vez, en un isolate. Por cuadro solo se
  cruza la puerta que toca, como hoy.
- Lógica ≤ 0,1 ms por cuadro fuera de carrera (postes cercanos cada
  0,5 s).

## 8. Red y guardado

- `carrera` y `pide` llevan además `tipo` (0 aire, 1 tierra, 2 agua).
  Quien no lo trae es aire (salas viejas).
- `jugador_carreras.json`: cristales, equipados por montura, pistas
  terminadas, carreras terminadas, mejores tiempos por pista y pistas
  abiertas por altares (por semilla de mundo).
- El estado de las arenas (último día retado) va en `aldeas.json`
  (`VillageProgress.arenaDay`).

## 9. Criterios de aceptación (tests)

- `TerrainCourse`: misma entrada, mismo circuito.
  - Tierra: cada puerta sobre tierra y cada tramo con pendiente ≤ 0,45.
  - Agua: todo en agua honda.
  - En el mar abierto no hay circuito de tierra, ni en un llano seco uno
    de agua.
  - Las vueltas miden ≤ 2500 u (las chicas, desde ~400 u: igual duran
    ~40 s a la rapidez de tierra).
- Pistas: semilla 42, ≥ 60 % de los sitios `track` tienen circuito de
  tierra, y hay al menos 10 de agua.
  - Medido (2026-12-06): tierra 18 de 22 (cada 10.ª pista), vueltas de
    417–1312 u, ~20 ms cada una; agua 109 muelles, 23 de las 24
    primeras con circuito.
- Cristales: primera vez por pista, cada 3 carreras, tope 9, uno por
  montura, efectos con sus números, JSON de ida y vuelta.
- Arenas: una por aldea (si cabe), fuera de su radio, en llano; el
  guardián es de tierra, con su nivel; una vez por día. Medido: 21 de 21
  aldeas tienen arena.
