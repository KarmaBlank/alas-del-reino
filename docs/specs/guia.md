# Guía: primeros pasos y controles

Estado: **Aprobado** (pedido del dueño el 2026-12-06: «agrega un mini
tutorial de qué hay que hacer, no se ve un menú donde te diga los
controles»).

## 1. Qué resuelve

Quien entra por primera vez no sabe qué hacer ni qué teclas hay. La guía
tiene dos partes:

1. **Primeros pasos**: una tarjeta pequeña arriba a la derecha, debajo
   del contador de FPS. Dice un solo paso a la vez («Paso 3 de 9»), qué
   hacer y con qué teclas. **Avanza sola** cuando el juego ve que lo
   hiciste. No bloquea nada ni pausa.
2. **Controles (F1)**: un panel con todas las teclas por secciones. Se
   abre y se cierra con F1, y también se cierra con Esc.

## 2. Pasos

Antes del paso 1, en una partida nueva, la tarjeta muestra el mensaje de
inicio de `loop_criaturas.md` §3: «Este mundo es tuyo. Explora
libremente.» con las teclas básicas, 12 s o hasta que camines 2 u
(`codice_v2.md` §5b). Al terminar la guía, la tarjeta pasa a ser las
pistas del Códice (`codice_v2.md` §3).

Los pasos se cumplen en orden. Si ya cumpliste uno (por ejemplo, ya
tienes criaturas de otra partida), la guía lo salta sola.

**Desde el 2026-12-07 se empieza sin ave** (`mount.md` §16: el ave
nace salvaje en su nido y se doma con 3 bayas; a 40–110 u del inicio
anda una montura de tierra o agua, `combate.md` §14.3). Primero va lo
que se hace a pie y con esa montura; el ave y el vuelo, después.

| # | Paso | Se cumple cuando |
|---|---|---|
| 1 | Camina y mira (WASD, clic para el mouse). Dice también: «Ojo: las caídas altas lastiman. Si te quedas sin vida vuelves a la fogata que fijaste» (2026-12-13, `loop_criaturas.md` §14.1) | caminaste 15 u a pie |
| 2 | Aprende a pelear: el circuito del claro de práctica (`tutorial_combate.md`; la tarjeta muestra sus 6 subpasos) | lo terminaste o lo saltaste (F2), o es un guardado de antes del circuito |
| 3 | Despierta un santuario (corre por sus 3 puertas de luz; los de cerca del inicio son de tierra, `coop_loop.md` §4.1) | 1 santuario despierto |
| 4 | Encuentra una criatura (la montura de cerca del inicio; J abre el Códice) | 1 especie vista |
| 5 | Dómala (su comida favorita hasta 3 corazones, o rendida tras una pelea; luego mantén H, `criaturas.md` §17) | 1 especie vinculada |
| 6 | Móntala (E) | 3 s montado en una criatura, o ya volaste |
| 7 | Haz un hacha: palos (E), fibra de la hierba alta (mantén E) y pedernal entre los guijarros; ármala en el inventario (3 palos, 2 pedernales, 2 fibras) | tienes un hacha, o ya juntaste madera o tienes la fogata |
| 7b | Tala un árbol y junta piedra (hacha en la mano, clic al tronco; E recoge guijarros) | 3 de madera y 5 de piedra, o ya tienes la fogata |
| 8 | Arma y pon una fogata (Tab inventario, clic para ponerla); R mirándola la fija como tu reaparición (`recursos.md` §9.4) | hay una fogata puesta |
| 9 | Doma el ave de su nido (3 bayas, E junto a ella) | el ave es tuya, o ya volaste |
| 10 | Monta el ave y vuela (E, Espacio aletea) | 4 s en el aire montado |
| 11 | Junta plumas doradas (vuela a través de ellas) | 3 plumas |
| 12 | Funda tu base (B junto a la fogata) | 1 base |

- Cada paso tiene un **id** (`camina`, `combate`, `santuario`, `criatura`,
  `vinculo`, `montar`, `hacha`, `materiales`, `fogata`, `ave`, `volar`, `plumas`,
  `base`) y se guarda el id, no el número, así el orden puede cambiar.
- Un guardado viejo (solo el número, orden de 9 pasos): si estaba
  terminada sigue terminada; si no, vuelve al paso 1 y salta solo lo ya
  hecho.
- El circuito (`combate`, desde el 2026-12-07) guarda en `guia.json`,
  bajo `combate`, su subpaso, el estilo elegido y si usó el cambio
  (`tutorial_combate.md` §7). Sin `combate`: si la guía iba por
  `camina`, hace el circuito; si iba más adelante, es un guardado viejo
  y el paso queda hecho.

Al terminar dice «¡Listo! Ya sabes lo básico» 6 s y se esconde.

## 3. Reglas

- La tarjeta se oculta y vuelve con **F2** (H es de vincularse). Se
  recuerda entre partidas.
- El progreso (paso actual y si está oculta) se guarda en
  `%APPDATA%\alas_del_reino\guia.json`. Mundos distintos comparten la
  guía: es del jugador, no del planeta.
- La guía se revisa 4 veces por segundo con un temporizador, fuera del
  cuadro del juego. Costo: 0 draws, < 0,05 ms.
- Al cambiar de paso, la tarjeta hace un fundido en dos tiempos: el
  paso viejo se desvanece del todo (0,3 s) y recién entonces aparece el
  nuevo (0,3 s). Nunca se ven los dos textos encima (revisión del
  2026-12-07).
- La tarjeta no se muestra en la pantalla de inicio, en la vista del
  planeta ni construyendo.
- El texto largo de teclas del panel de info se reemplaza por un resumen
  corto y «F1: todos los controles».

## 4. Panel de controles (F1)

Secciones: A pie · Volando · Cámara · Recursos e inventario ·
Herramientas · Granja · Criaturas · Pelea (tiempo real) · Construir
(martillo) · Cofres y viaje · Pesca · Carreras · Otras · Control. Cada
tecla de `recursos.md` §8.3, `picar.md`, `water.md` §12.4, `granja.md`,
`criaturas.md`, `menu_criaturas.md`, `combate.md`, `construccion.md`,
`inventario.md` y `coop_loop.md` aparece en su sección.

**Revisión del 2026-12-07** (primera prueba del build): la Pelea es en
tiempo real (clic ataca, mantener clic carga, clic derecho bloquea, Q
habilidad, Ctrl esquiva; ya no hay turnos ni 1–5 ni Intro). X **silba**:
viene la compañera y, sin ella afuera, el ave. El panel se escribe con
las teclas que atiende el código (`world_page.dart` y `hammerKey`), no
de memoria.

**C agacha** (pedido del dueño, 2026-12-07; `primera_persona.md` §10):
mantener C agacha (A pie). Las carreras ya no van con C: se largan
cruzando volando el rayo dorado de un santuario despierto (y la revancha,
igual desde el podio); N abandona la carrera en curso o, si no hay,
pide otro circuito (`coop_loop.md` §3.1).

**Montura de agua** (pedido del dueño, 2026-12-08: «no sé cómo
conseguir una montura acuática»): la sección Criaturas suma la línea
«Montura de agua: en pantanos, orillas y bahías de la costa; se doma con
peces (pesca con caña) · el Códice dice dónde vive cada una»
(`criaturas.md` §5.1.1 y §8.2.1).

**Vista con F3** (pedido del dueño, 2026-12-09, `primera_persona.md`
§3.2; reemplaza el «Mayús + rueda» del 2026-12-06): la rueda solo
recorre la barra (a pie, también corriendo o saltando) y nunca hace
zoom; **F3** alterna 1.ª persona → 3.ª detrás → 3.ª de frente, a pie y
montado. En la sección Cámara: «F3 · cambiar la vista: 1.ª persona → 3.ª
detrás → 3.ª de frente»; en Recursos: «1–8 o rueda · elegir en la barra
(también corriendo o saltando)». Si una tecla cambia en un spec, se
cambia también aquí (`lib/features/guide/domain/controls.dart`).

## 5. Código

- `lib/features/guide/domain/guide.dart`: pasos y avance (Dart puro,
  con tests).
- `lib/features/guide/domain/controls.dart`: la lista de controles.
- `lib/features/guide/data/guide_store.dart`: guardar el progreso.
- `lib/features/guide/presentation/`: controlador, tarjeta y panel.

## 6. Modo de prueba (`--prueba`)

Para verificar rápido cada sistema sin juntar materiales (pedido de la
primera prueba del build, 2026-12-07). Se lanza como `--medir`:

```
alas_del_reino.exe --prueba
```

- **Mochila del kit** (`lib/features/camp/domain/test_kit.dart`,
  `TestKit`), que reemplaza la de la partida en memoria:
  - Barra: hacha, pico, martillo de obra, azada, regadera, espada,
    antorcha y balde.
  - Mochila de **64 casillas** (tres filas más que las 40 de siempre):
    caña, arco y 30 flechas, espada y escudo, mandoble, bastón, varita
    (`combate.md` §17; los hechizos activos de §17.8 se conocen sin pergamino), 3 jaulas, 20 dardos de sueño, 3
    fogatas, madera, piedra, palos, cuerda, fibra, resina, hojas, todos
    los materiales de obra (arcilla, sillar, ladrillo, teja, adobe,
    vidrio, grava, cemento) y tierra, **con sobra para construir
    cualquier plano del juego entero con su cimiento** (`construccion.md`
    §9.1; lo prueba `test_kit_test.dart`), 10 semillas de cada cultivo común, **cebo** (10 de
    cada cosecha común y 20 bayas: la comida de los animales de granja).
- **Una fogata** a 1,2 u delante del viajero la primera vez que pisa
  suelo (si no hay otra a menos de 6 u): sirve para descansar, la vista
  de obra (B) y el viaje.
- **Una criatura domada** (si no tienes ninguna): la primera especie
  hecha que se monta **en tierra** (para los combos en el suelo,
  `combate.md` §17.10), siempre la misma (semilla 7). V la saca. Antes
  era la primera montable a secas: el pichón de brasa, que no servía.
- **El ave empieza domada** (no en su nido): los combos aéreos se
  prueban sin juntar bayas. Con la compañera afuera el ave descansa,
  como siempre (`mount.md` §16): para volar, guarda la compañera (V).
- **Guardado aparte y desechable** (revisión del 2026-12-07: las piezas
  puestas en `--prueba` seguían al volver a abrir). Todos los guardados
  viven en `%APPDATA%\alas_del_reino\` y cada sistema arma la ruta con
  `APPDATA`; así que `--prueba` se **vuelve a lanzar a sí mismo** con
  `APPDATA` = `%APPDATA%\alas_del_reino_prueba` (con `--jugador N`,
  `…_prueba_N`) y el primer proceso se cierra antes de abrir la ventana
  (la ventana sale con el primer cuadro: no parpadea). Esa carpeta se
  **borra en cada arranque**: cada `--prueba` empieza de cero y nada
  (jugador, bases, piezas, cofres, granja, agua, criaturas, guía,
  aldeas, carreras) llega al guardado real. Solo se copia `ajustes.json`
  (calidad, ave, cámara, música). Código: `lib/core/session/
  test_sandbox.dart`.
- Además, por si no se pudiera relanzar, `TestMode` frena los guardados
  del jugador, `CampStore`, criaturas, combate y guía.
- Con `flutter run` la copia relanzada queda fuera del depurador: para
  depurar con el kit, lanzar el `.exe` o quitar `--prueba`.
- Sin el argumento no cambia nada (`TestMode.on` es false).
- Se combina con los demás (`--hora 21 --prueba`, `--calidad baja`).
