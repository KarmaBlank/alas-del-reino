# UI: sistema «Cuaderno de viaje»

Estado: **Aprobado** (pedido del dueño el 2026-12-06: «Haz un estudio de
la UI, así como se hizo con Ecos del Tiempo […] creó un sistema de
diseño para todo. Pues haz lo mismo»; dejó dicho seguir mientras
duerme).

Estudio: [`../design/ui_estudio.md`](../design/ui_estudio.md). Porqué y
ejemplos: [`../design/sistema_ui.md`](../design/sistema_ui.md). Muestra:
[`../design/preview/sistema_ui.html`](../design/preview/sistema_ui.html).

Reemplaza a `recursos.md` §8.1 como fuente del estilo (la sección sigue
valiendo y apunta aquí).

## 1. Qué resuelve

Al probar (2026-12-06) el dueño encontró avisos que tapaban la pantalla
y no sabía los controles ni qué hacer. La UI tiene cuatro estilos
distintos, piezas que se dibujan en el mismo lugar, teclas que no se ven
como teclas y texto de 10–13 px (estudio §4–§5).

## 2. Reglas

- **R1. Un estilo.** Toda pieza de UI del juego usa los tokens de
  `lib/core/ui/ui_tokens.dart` y, si existe, el componente de
  `lib/core/ui/ui_components.dart`. Nada de colores, tamaños ni tiempos
  sueltos en código nuevo. Excepción: herramientas de desarrollo (FPS,
  panel de info).
- **R2. Papel, no oscuro.** Superficies de papel (`UiColors.paper`).
  Paneles oscuros solo en herramientas de desarrollo.
- **R3. Texto.** Roles de `UiText`: Título 26, Subtítulo 20, Cuerpo 18,
  Detalle 16 (px a 1080p). Nada de lectura por debajo de 16. Todo se
  multiplica por `UiScale.of` (alto / 1080, entre 0,7 y 1,6).
- **R4. Contraste.** Texto ≥ 4,5:1 contra su fondo (tabla de
  `sistema_ui.md` §3); desactivado ≥ 3:1. Texto directo sobre el mundo
  solo con `UiShadows.text`.
- **R5. Nunca solo color.** Lo que dice el color también lo dice un
  texto o un ícono.
- **R6. Zonas.** Cada pieza va en su zona (`sistema_ui.md` §6). Dos
  piezas no pueden ocupar el mismo rectángulo al mismo tiempo; si
  comparten zona, van en una columna.
- **R7. Fundidos.** Nada aparece ni se va de golpe: `UiMotion.enter`
  (250 ms), `exit` (400), `change` (300), `quick` (140). Nunca 0.
- **R8. Teclas.** Toda acción con tecla se muestra con `UiKey` al lado
  de la acción. Los avisos se escriben `'E  Acción  ·  Clic  Otra'`
  (`parseKeyHints`).
- **R9. Avisos.** Tres canales:
  - interacción: bajo la mira, uno solo (`UiPrompt`);
  - progreso: arriba al centro, máx. 4, 2,5 s (`UiToast`);
  - botín: abajo a la izquierda, máx. 5, 3 s (`recursos.md` §8.2).
  Ningún aviso tapa la mira ni abre una ventana en pleno vuelo.
- **R10. Modales.** Inventario, Códice, F1 y aldeano usan velo
  (`UiColors.scrim`) y papel sólido; uno a la vez; el juego no se pausa.
- **R11. Solo avisos que sirven** (pedido del dueño, 2026-12-09; §12).
  Bajo la mira, solo la acción que puedes hacer **ahora** con su tecla;
  nada de «acércate» ni de estados («ya sacudido», «balde lleno: mira…»).
  Herramienta equivocada: «Necesitas un pico / un hacha» **al hacer
  clic**, una vez. Un clic que no hace nada, en silencio. Ningún aviso
  se repite mientras sigas en la misma situación.

## 3. Tokens

Los valores están en `ui_tokens.dart` y en `sistema_ui.md` §3–§5:
`UiColors`, `UiSpace`, `UiRadius`, `UiFontSize`, `UiText`, `UiShadows`,
`UiMotion`, `UiScale`. Cambiar un valor se hace allí y en
`sistema_ui.md` a la vez.

## 4. Componentes

| Componente | Qué es |
|---|---|
| `UiCard` | tarjeta de papel con borde de tinta y sombra azul; `highlight` lleva el borde al oro |
| `UiKey` | píldora de tecla (≥ 26 × 26 px) |
| `UiKeyHint` | tecla + acción en una línea |
| `UiPrompt` | aviso de interacción con teclas |
| `UiToast` | aviso corto con franja de color |
| `UiPanel` | panel modal con velo, título y pista de cierre |
| `UiSectionTitle` | título de sección con línea fina |
| `UiFade` | mostrar u ocultar con fundido |
| `UiEnter` | entrar con fundido y deslizamiento corto al montarse |
| `UiButton` | botón de papel; `primary` con relleno de oro (uno por panel) |
| `UiChip` | pestaña o filtro en píldora |
| `UiKeyLegend` | fila de pistas `[tecla] acción` al pie de un panel |
| `UiPaperTheme` | tema de Material sobre papel para campos, botones, deslizadores e interruptores |
| `parseKeyHints` | parte `'E  Recoger  ·  Clic  Cortar'` en teclas y acciones |

## 4.1 Zonas en `world_page.dart`

Cada zona es **una columna**: lo que comparte zona se apila, nunca se
superpone (R6). `test/core/ui/zones_test.dart` arma el HUD con las
mismas posiciones y el peor contenido (explorando, en carrera, peleando,
con un aldeano) y revisa a 1280×720 y 1920×1080 que ninguna zona pise a
otra ni se salga de la pantalla.

| Zona | Posición | Contenido, de arriba abajo |
|---|---|---|
| B | arriba al centro, `top: 16` | aviso del sistema, carrera (`RaceTopView`), línea de tiempo de la pelea, avisos cortos, plumas y faroles, avisos de aldeas |
| C | arriba a la derecha, `top: 56` | guía; con el mouse suelto, la sala coop |
| D | centro, `Alignment(0, 0.16)`; con la caña en la mano baja a `(0, 0.3)` (`pesca_y_cocina.md` §4.2.9) | aviso de interacción; **se aparta** (fundido) si la zona E tiene un panel (aldeano o pelea) |
| E | abajo al centro, `bottom: 24 + 80 × escala` | panel de la pelea, panel del aldeano, avisos de criaturas, pista de construir |
| — | abajo al centro, `bottom: 18` | la barra; se oculta construyendo (va la barra de piezas) |
| F | abajo a la derecha | compañera afuera y radar |
| G | abajo a la izquierda | avisos de botín |
| — | a la izquierda, al medio | registro de la pelea |
| Centro | modal | inventario, Códice, F1, hojas de construcción, inicio, podio y cuenta de la carrera |

Pendiente conocido: con el mouse suelto, el panel de info y ajustes
(zona A) puede tapar el botín de los últimos 3 s.

El panel de info y ajustes (zona A) **termina encima de las barras** de
vida, estamina y maná y del equipo (abajo a la izquierda): se mide su
alto en el cuadro anterior y el panel deja ese espacio + 30 px. Nunca
se pisan (prueba del dueño, 2026-12-07); si la ventana es baja, los
ajustes se desplazan.

## 5. Rendimiento

La UI es Flutter sobre la escena: sin draws de la GPU del mundo. Cada
pieza que cambia cada cuadro va en `RepaintBoundary` (botín, barra,
aviso). Las sombras son de un solo `BoxShadow` chico; nada de
`BackdropFilter`. Presupuesto: **≤ 0,3 ms por cuadro** de UI jugando
(dentro del margen de `rendimiento.md`).

## 6. Fuente

Hoy la del sistema (Segoe UI en Windows). Recomendada (OFL, sin
descargar hasta que el dueño apruebe): Nunito para la UI, Alegreya para
títulos del Códice, Atkinson Hyperlegible como opción de lectura
(`sistema_ui.md` §4.4).

## 7. Tests

- `test/core/ui/ui_components_test.dart`: `parseKeyHints`, que los
  componentes se armen sin desbordes a 720p, 1080p y 1440p, y el
  contraste de los colores de texto contra el papel (R4).
- `test/core/ui/zones_test.dart`: zonas sin pisarse a 720p y 1080p
  (§4.1).

## 8. Fuera de alcance

Lo dibujado en el mundo (contorno del objetivo, aros, marcas) y el arte
de los íconos (`recursos.md` §8.4).

## 9. Pendiente (siguientes pasos, en orden)

1. **Fuente propia** (§6), si el dueño la aprueba.
2. **Rueda de compañeras** en papel, con borde de tinta.
3. **Ajustes de UI**: Tamaño del texto (100 / 125 / 150 %), HUD
   Completo / Mínimo / Nada.
4. **Panel de info y ajustes**: separar lo de jugador (ajustes) de lo de
   desarrollo (semilla, datos de vuelo, cel shading).
5. **Glifos de mando** en `UiKey` cuando se juega con control.
6. **Códice**: búsqueda y filtros (estudio §3.6).
7. **Pesca y buceo** (`wild_hud.dart`, pintado a mano): pasar sus
   colores a los tokens.

## 10. Hecho (2026-12-06)

- Tokens y componentes en `lib/core/ui/`.
- `Notebook` y `uiScale` (`inventory_ui.dart`) leen los tokens: mismo
  aspecto; `missing` sube a 3,6:1.
- Aviso bajo la mira (`PromptView`) con `UiPrompt`: teclas dibujadas y
  fundido al aparecer y cambiar.
- Avisos cortos (`ToastView`) con `UiToast`.
- Números de la barra claros, 13 px y con sombra azulada.
- Guía (`GuideCard`) en papel, con `[F1] controles  [F2] ocultar`; F1
  (`ControlsPanel`) con `UiPanel`, secciones y cada tecla en `UiKey`.
- Aviso de criaturas (`CreatureHudView`) y «quién está afuera»
  (`CompanionOutView`, con `[V] mantén`) en papel.
- La guía y la sala coop van en una columna arriba a la derecha (antes
  se superponían con el mouse suelto).

## 11. Migración del resto (2026-12-06, noche)

- **Inventario y crafteo**: panel modal con velo y fundido (antes la
  tarjeta se estiraba a toda la pantalla y aparecía de golpe); `UiChip`
  en las pestañas, `UiButton` primario «Fabricar», ingredientes que
  faltan en teja, teclas al pie con `UiKeyLegend`.
- **Códice**: `UiPanel` con fundido; progreso por familia («3 / 12»);
  fichas de papel: «???» en papel hundido si no la viste, mancha de su
  color y nombre si la viste, datos si la conoces, borde de oro y
  «Vinculada» si es tuya (antes: texto blanco sobre su color, 11 px).
- **Aldeas**: avisos en la zona B (`VillageNoticeView`) y panel del
  aldeano en la zona E (`VillagePanelView`) con opciones como `[1] …`.
- **Construcción**: pista como `UiPrompt` (zona E fuera del modo, sobre
  la barra de piezas dentro); título, costo y leyenda de teclas del
  sistema; hojas de cofre, viaje y equipo del ave como panel modal con
  `UiButton`.
- **Carrera**: `RaceTopView` (tiempo, aro, lugar, flecha, `[Q]` poder,
  `[F]` aletazo) en la zona B; cuenta grande y podio en el centro.
- **Plumas y santuarios**: tarjeta en la zona B, borde de oro al subir de
  nivel; se va con fundido (antes desaparecía de golpe).
- **Pelea**: `CombatTimelineView` (zona B), `CombatBottomView` (zona E,
  técnicas con `[tecla]`, Pulso con «3/5», ancho máx. 520) y
  `CombatLogView` (izquierda). Barras de vida (musgo) y quiebre (azul,
  oro fisurada, teja quebrada) con el estado también en texto.
- **Radar**: papel con borde de tinta, nombres en tinta; crece con la
  ventana.
- **Inicio, sala coop y actualización**: papel con `UiPaperTheme`
  (campos, botones y avisos en tinta, oro y teja); notas del parche en
  papel.
- **Ajustes y panel de info**: `_Panel` de papel con `UiPaperTheme`;
  texto a 16 px (antes 10,5–12) y anchos que crecen con la ventana.
  Revisión del 2026-12-07 (los botones de calidad no respondían): el
  panel sale con Esc (mouse suelto) y **no con el inventario abierto**
  (su velo lo tapaba y se comía los clics); sus clics no pasan al mundo;
  sus controles no toman el foco del teclado (Espacio volvía a apretar el
  último botón tocado); la calidad se marca escuchando al juego; y
  `--calidad` sola ya no deja los botones sin efecto (solo `--medir` fija
  la calidad, y lo dice en el panel). Segunda revisión (2026-12-08,
  seguían sin responder): los botones de calidad son `QualityPicker`
  (`world/presentation/quality_picker.dart`) y **eligen al apretar** el
  botón del mouse, no al soltar: el tap de los chips esperaba el soltar y
  competía con el desplazamiento del panel y la captura del mouse. El
  elegido lleva ✓, borde y fondo de oro. Lo prueba
  `test/features/world/quality_picker_test.dart`.
- `UiKey` ya no se estira a todo el alto dentro de una fila (se veía
  como una columna en el aviso bajo la mira).

## 12. Solo avisos que sirven (R11, 2026-12-09)

Queja del dueño: «salen muchos prompts abajo… acércate, o balde lleno,
mira el suelo para hacerlo»; «cada rato me sale arriba un snack bar de
balde vacío… ya lo subiste, mañana tendrá más». En su foto, mirando un
arbusto con el pico, salían a la vez «Arbusto (ya sacudido)», «Clic
Picar · Mantener Zanja o túnel» y la marca del Armero. El estado ya se
ve en el mundo; el texto solo debe decir lo que puedes hacer.

**La regla, para todo sistema que muestre un aviso:**

1. **Bajo la mira (zona D) solo van acciones posibles ahora**, con su
   tecla delante: `'Clic  Talar'`, `'E  Montar'`, `'Mantén E
   Desarmar'`, y sobre un objetivo **a tu alcance**. Nada de:
   - «X · acércate» ni ningún «acércate» (lejos no hay aviso);
   - estados o nombres sueltos: «Arbusto (ya sacudido)», «Tocón»,
     «Tronco», «Balde lleno: mira el suelo…», «Hay muy poca agua»,
     «No se puede colocar aquí» (el fantasma ya se ve rojo);
   - «Necesitas un hacha» flotando: eso va al hacer clic (punto 2).
2. **Herramienta equivocada: un aviso breve arriba al hacer clic.**
   Hacha (o mano) sobre una roca → «Necesitas un pico»; pico, azada u
   otra herramienta (o mano) sobre un árbol, tocón o tronco →
   «Necesitas un hacha». Una vez (punto 4), nunca flotando.
3. **Un clic o una E que no hacen nada, en silencio.** Llenar el balde
   en tierra, sacudir un arbusto ya sacudido, E sobre un árbol con el
   hacha en la mano (el aviso ya dice «Clic Talar»).
4. **Nada de repetir.** Un aviso de arriba (zona B) con el mismo texto
   no vuelve a salir hasta **6 s** después de la última vez que se
   pidió: si sigues haciendo clic en lo mismo, sigue callado.
5. **Las marcas del mundo no tapan el centro.** Las metas ◇ del claro
   de práctica se atenúan (hasta 25 %) cerca del centro de la pantalla
   y a menos de 4 m, donde manda el aviso de la E.

**Cómo se aplica** (`lib/features/interaction/domain/notice_rules.dart`,
Dart puro, con tests):

- `NoticeRules.prompt` filtra todo lo que va bajo la mira: de un aviso
  `'A  ·  B'` quedan solo las partes que empiezan con una tecla (`Clic`,
  `Clic derecho`, `E`, `Mantén`, `Mantener`, `Suelta`, `F`, `R`, `Q`, `T`,
  `X`, `V`, `G`, `C`, `B`, `Tab`, `Espacio`, `Rueda`, `Ctrl`, `Mayús`, un
  número); si no queda ninguna, no hay aviso. Lo pasa
  `CampController._updatePrompt`, por donde salen los avisos de todos los
  sistemas (cavar, balde, granja, aldeas, armero…).
- `NoticeLog` lleva la cuenta del punto 4; la usa `CampController.say`,
  por donde pasan los avisos de arriba de todos los sistemas.
- Cada sistema **además** quita en origen sus avisos de estado y sus
  «acércate» (el filtro es la red, no la excusa): un aviso nuevo se
  escribe ya con su tecla o no se escribe.

