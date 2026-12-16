# Volver a la fogata

Estado: **Aprobado** (pedido del dueño el 2026-12-16, vía el orquestador:
«una habilidad de teletransportación que todos tengamos»).

Una habilidad que todos los jugadores tienen desde el inicio: te lleva a
la última fogata que encendiste o usaste. Sirve para salir de una cueva,
de un pozo o de cualquier atasco sin tener que morir.

## 1. Qué hace

- **Tecla P**. Está en el panel de controles (F1, «Otras»).
- **Adónde lleva**, en este orden:
  1. La última fogata **usada** que siga en pie. Cuenta como usada si
     estuviste a menos de 2,5 u de ella: al encenderla (ponerla),
     sentarte, cocinar o fijarla con R.
  2. Si no queda ninguna, el **punto de inicio** del planeta (el prado
     inicial).

  No es lo mismo que la reaparición (`recursos.md` §9.4). La reaparición
  sigue mandando al morir: la fogata fijada con R o el último lecho.
- **Se canaliza 3 s, quieto.**
  - Hay que estar de pie en el suelo y sin montar.
  - Si te movés más de 0,3 u del punto donde empezaste, se corta.
  - Si te pegan (pierdes vida), se corta.
  - Al cortarse no gasta la espera.
- **Efecto de luz suave**: la pantalla se aclara poco a poco hasta un
  velo blanco (55 %) durante la canalización. Al llegar, blanco pleno y
  se va en 0,8 s.
  - Es el mismo velo del fundido al reaparecer: no cuesta nada en la GPU.
- **Espera**: 4 min desde que llegas. Si apretás P antes, un aviso dice
  cuánto falta (`m:ss`).
- **Cartel en el HUD** (zona E, abajo al centro), en español e inglés:
  - mientras canaliza: «Volviendo a la fogata… 2,1 s»;
  - hondo en una cueva y con la habilidad lista: «P  Volver a la fogata»
    (es donde más se necesita).

## 2. Coop

- Cada jugador tiene la suya: su espera, su fogata y su viaje.
- Lo que se comparte es solo la posición, que ya viaja en su snapshot
  (`coop.md` §5). Nadie más se mueve.
- Las fogatas son del mundo compartido. Usar una del otro cuenta como
  usada por ti.

## 3. Reglas (Dart puro, `camp/domain/fire_recall.dart`)

- `FireRecall.start` dice si puede empezar: lista, en espera, no está en
  el suelo o va montado.
- `FireRecall.step` avanza un paso y devuelve qué pasó: nada, se cortó
  por moverse, se cortó por un golpe, o llegó.
- El velo (`glow`) va de 0 a 0,55 con suavizado durante los 3 s.
- Los textos están en `FireRecallText` (español, la fuente, e inglés).
  Cuando entre slang (`i18n`), pasan a sus archivos.
- Pruebas: `test/features/camp/fire_recall_test.dart`.

## 4. Lo que no hace

- No sirve montado, volando ni nadando: primero bájate o sal del agua.
- No lleva a otro jugador ni a un lecho.
- La espera no se guarda: al cargar la partida está lista.
