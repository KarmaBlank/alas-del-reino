# Guía: primeros pasos y controles

Estado: **Aprobado** (pedido del dueño el 2026-12-06: «agrega un mini
tutorial de qué hay que hacer, no se ve un menú donde te diga los
controles»).

## 1. Qué resuelve

Quien entra por primera vez tiene que poder empezar, y descubrir lo demás
solo. **Rehecha el 2026-12-31 a pedido del dueño:** «quita todos esos como
pasos 1, 2 y 3 de la derecha… un tutorial mínimo, como lo llevaría Terraria:
explica más o menos lo que hay que hacer, pero no llevarlo full de la mano».

No hay pasos numerados, tarjetas a la derecha ni avisos de primera vez. Queda:

1. **Una bienvenida** (§2): una línea con las cuatro teclas básicas.
2. **Un consejo, si lo pides** (§2.1): un aldeano o el panel de F1.
3. **Controles (F1)** (§4): todas las teclas, primero las de lo que estás haciendo.

## 2. La bienvenida

En un mundo nuevo, al terminar de cargar: «WASD caminar · ratón mirar · E
recoger · F1 controles». Dura 12 s o hasta que camines 2 u y no vuelve a salir.
Nada corre durante la carga.

- **Nadie manda a ningún lugar** (dueño, 2026-12-28: «nada me lo tiene que
  marcar el juego»). El viajero nuevo aparece mirando hacia el santuario del
  inicio (`santuarios_y_mazmorras.md` §3) y va si le llama la atención.
- Los dos pasos de antes (`camina`, `recoge`) siguen por dentro, sin mostrarse:
  dicen si el jugador recién empieza.

### 2.1 El consejo que se pide

Como el Guía de Terraria: `Advice.For` mira qué tienes y dice **una frase** con
lo que conviene ahora. Orienta sin dar un lugar, una marca ni un paso.

- **Dónde**: «¿Qué me aconsejas?» al hablar con un aldeano, y arriba en F1.
- **Orden** (vale lo primero que aún no cumples): herido, primeras
  herramientas, pico, fogata y martillo, mesa de trabajo (con el martillo y la
  Q), primera criatura, cobre y horno, hilos de los santuarios, una criatura que
  atienda las estaciones, hierro. Con todo hecho, una frase para explorar.

### 2.2 El claro de práctica

Sigue en el mundo, con su armero y sus muñecos, sin tarjeta ni pasos a la
vista: se toma un arma y se le pega al muñeco (`tutorial_combate.md`).

## 3. Reglas

- El progreso se guarda por id en `%APPDATA%\alas_del_reino\guia.json`. Un
  guardado de antes se lee igual; su lista `avisos` ya no se usa.
- Se revisa 4 veces por segundo, fuera del cuadro del juego. Costo: 0 draws.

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

- `Guide.cs`: si el jugador recién empieza y el guardado (puro, con tests).
- `src/Features/Guide/Domain/Advice.cs`: el consejo (puro, `ConsejoTest.cs`).
- `src/Features/Guide/Domain/Controls.cs`: la lista de controles.
- `src/Features/Guide/Data/GuideStore.cs`: guardar el progreso.
- `src/Features/Guide/Presentation/`: controlador, bienvenida y panel.
- `--foto-guia <carpeta>` (`GuidePhoto.cs`): una partida nueva de
  verdad. Va sin `--prueba` (que regala las herramientas), con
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
