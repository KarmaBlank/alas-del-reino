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

## 2. El inicio: dos cosas rápidas

**Rehecha el 2026-12-28 a pedido del dueño:** «que te enseñe rapidito 2,
3 cosas, pero que mientras tú vayas haciendo, cuando agarres por primera
vez un hacha, una espada, te lo vaya diciendo». Antes eran 13 pasos en
fila; lo que enseñaban está ahora en los avisos de §2.1.

En una partida nueva sale primero el mensaje de inicio de
`loop_criaturas.md` §3 (12 s o hasta que camines 2 u) y luego:

| # | Paso (id) | Se cumple cuando |
|---|---|---|
| 1 | Camina y mira (`camina`) | caminaste 15 u a pie |
| 2 | Recoge y mira tu mochila (`recoge`): E recoge, recoger enseña recetas, Tab las muestra | tuviste 3 objetos y abriste la mochila |

- **Nadie manda al santuario** (dueño, 2026-12-28: «nada me lo tiene que
  marcar el juego»). Era el paso 3, con una marca ◇; se quitó. El viajero
  nuevo aparece mirando hacia el del inicio
  (`santuarios_y_mazmorras.md` §3) y va si le llama la atención.
  `LoopController.firstShrine` se llama al cargar el planeta, cuando
  todavía no hay viajero: no puede mirar `localState`.
- Nada de la guía corre mientras carga el mundo ni en la pantalla de
  inicio (la bienvenida gastaba sus 12 s detrás de la carga).
- Al terminar: «¡Listo! Lo demás te lo explico cuando lo hagas», con la
  meta del juego (el Códice, J). Dura 8 s. Después, las pistas del Códice
  (`codice_v2.md` §3).
- Se guarda el **id** del paso. Un guardado de los 13 pasos que iba por
  uno que ya no existe (también `santuario`) queda con el inicio terminado; `combate` pasa a
  `recoge`.

### 2.1 Avisos de primera vez

Una tarjeta en el mismo lugar, con el encabezado «Primera vez», cuando
agarras o haces algo por primera vez. Cada uno sale **una sola vez**.

- **Un objeto** avisa al llevarlo en la mano, o 5 s después de tenerlo en
  la mochila si no lo tomaste.
- **Un hecho** (domar, montar, volar, fundar…) avisa al ocurrir.
- **De a uno**: 10 s cada uno y 3 s de pausa entre dos. En una pelea solo
  salen los de pelear; los demás esperan.
- No salen durante el mensaje de inicio ni en el circuito del claro.
- Con la tarjeta oculta (F2) no salen y cuentan como vistos: al volver a
  mostrarla no llega una fila de avisos viejos.
- Lo que ya tenías al cargar una partida anterior cuenta como visto.
- El orden de la lista es la prioridad cuando hay varios pendientes.
- Se guardan en `guia.json`, `avisos` (lista de ids).
- Un aviso tiene título, una o dos frases cortas (≤ 170 letras) y las
  teclas. Nada de paneles que tapen el mundo.

La lista completa está en `guide/domain/FirstTips.cs`: pelea, poca
vida, armas, arco, hechizos, armadura, complemento, hacha, pico, caña,
azada, regadera, martillo, fogata, menas, lingotes, comida cruda, bayas
(el ave del nido), criatura domada, montar, volar, planear, gancho, noche, base,
estación (ayudantes y pedidos) y aldea.

### 2.2 El claro de práctica

Ya no es un paso: el circuito (`tutorial_combate.md`) empieza **cuando te
acercas** al armero (< 9 u) y se guarda solo al alejarte (> 14 u antes de
elegir arma, > 35 u después). Al volver sigue donde iba. F2 dentro del
circuito lo salta, sin ocultar la guía.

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

**Desde el 2026-12-30** (`textos_viejos.md`) lo que estás haciendo sale primero y
abierto (a pie, volando, construyendo, peleando); las demás secciones van
plegadas debajo y se abren con un clic. Ya no hay sección Carreras ni teclas de
prueba en la lista. Código: `ControlsPanel.cs`, con `ControlesTest.cs`.

Secciones: A pie · Volando · Cámara · Recursos e inventario ·
Herramientas · Granja · Criaturas · Pelea (tiempo real) · Construir
(martillo) · Cofres y viaje · Pesca · Otras · Control. Cada
tecla de `recursos.md` §8.3, `picar.md`, `water.md` §12.4, `granja.md`,
`criaturas.md`, `menu_criaturas.md`, `combate.md`, `construccion.md`,
`inventario.md` y `coop_loop.md` aparece en su sección.

**Revisión del 2026-12-07** (primera prueba del build): la Pelea es en
tiempo real (clic ataca, mantener clic carga, clic derecho bloquea, Q
habilidad, Ctrl esquiva; ya no hay turnos ni 1–5 ni Intro). X **silba**:
viene la compañera y, sin ella afuera, el ave. El panel se escribe con
las teclas que atiende el código (`WorldPage.cs` y `hammerKey`), no
de memoria.

**C agacha** (pedido del dueño, 2026-12-07; `primera_persona.md` §10):
mantener C agacha (A pie). Las carreras se quitaron del juego (2026-12-30).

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
cambia también aquí (`src/Features/Guide/Domain/Controls.cs`).

## 5. Código

- `src/Features/Guide/Domain/Guide.cs`: pasos y avance (Dart puro,
  con tests).
- `src/Features/Guide/Domain/FirstTips.cs`: los avisos de primera vez
  y su cola (Dart puro, con tests).
- `src/Features/Guide/Domain/Controls.cs`: la lista de controles.
- `src/Features/Guide/Data/GuideStore.cs`: guardar el progreso.
- `src/Features/Guide/Presentation/`: controlador, tarjeta y panel.
- `--foto-guia <carpeta>` (`GuidePhoto.cs`): una partida nueva de
  verdad, con cada paso, la primera hacha y la primera espada. Va sin
  `--prueba` (que regala las herramientas y taparía los avisos), con
  `APPDATA` en una carpeta vacía y `WORLDLOOM_PRUEBA=1`; sin eso no corre,
  para no tocar una partida real. **Pasarla antes de entregar**: es la
  única que prueba que un jugador nuevo puede entrar.

## 6. Modo de prueba (`--prueba`)

Para verificar rápido cada sistema sin juntar materiales (pedido de la
primera prueba del build, 2026-12-07). Se lanza como `--medir`:

```
alas_del_reino.exe --prueba
```

- **Mochila del kit** (`src/Features/Camp/Domain/TestKit.cs`,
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
    §9.1; lo prueba `TestKitTest.cs`), 10 semillas de cada cultivo común, **cebo** (10 de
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
  (calidad, ave, cámara, música). Código: `src/Core/Session/
  TestSandbox.cs`.
- Además, por si no se pudiera relanzar, `TestMode` frena los guardados
  del jugador, `CampStore`, criaturas, combate y guía.
- Con `flutter run` la copia relanzada queda fuera del depurador: para
  depurar con el kit, lanzar el `.exe` o quitar `--prueba`.
- Sin el argumento no cambia nada (`TestMode.on` es false).
- Se combina con los demás (`--hora 21 --prueba`, `--calidad baja`).
