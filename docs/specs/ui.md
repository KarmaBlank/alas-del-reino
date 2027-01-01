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
  `src/Core/Ui/UiTokens.cs` y, si existe, el componente de
  `src/Core/Ui/UiComponents.cs`. Nada de colores, tamaños ni tiempos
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

Los valores están en `UiTokens.cs` y en `sistema_ui.md` §3–§5:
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

## 4.1 Zonas en `WorldPage.cs`

Cada zona es **una columna**: lo que comparte zona se apila, nunca se
superpone (R6). `pruebas/Core/Ui/ZonesTest.cs` arma el HUD con las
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
| Centro | modal | menú de pausa (Esc, §13), inventario, Códice, F1, hojas de construcción, inicio, podio y cuenta de la carrera |

Desde el 2026-12-09 la zona A (arriba a la izquierda) solo tiene el
**panel de desarrollo** (F4, §13.4): jugando, nunca sale sola. Los
ajustes del jugador viven en Esc › Opciones (§13.3).

El panel de desarrollo (zona A) **termina encima de las barras** de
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

- `pruebas/Core/Ui/UiComponentsTest.cs`: `parseKeyHints`, que los
  componentes se armen sin desbordes a 720p, 1080p y 1440p, y el
  contraste de los colores de texto contra el papel (R4).
- `pruebas/Core/Ui/ZonesTest.cs`: zonas sin pisarse a 720p y 1080p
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
7. **Pesca y buceo** (`WildHud.cs`, pintado a mano): pasar sus
   colores a los tokens.

## 10. Hecho (2026-12-06)

- Tokens y componentes en `src/Core/Ui/`.
- `Notebook` y `uiScale` (`InventoryUi.cs`) leen los tokens: mismo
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
  (`world/presentation/QualityPicker.cs`) y **eligen al apretar** el
  botón del mouse, no al soltar: el tap de los chips esperaba el soltar y
  competía con el desplazamiento del panel y la captura del mouse. El
  elegido lleva ✓, borde y fondo de oro. Lo prueba
  `pruebas/Features/World/QualityPickerTest.cs`.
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
5. **Sin marcas de lugares en el mundo** (dueño, 2026-12-28): ni metas ◇,
   ni nombres de pueblos, ni distancias.

**Cómo se aplica** (`src/Features/Interaction/Domain/NoticeRules.cs`,
Dart puro, con tests):

- `NoticeRules.prompt` filtra todo lo que va bajo la mira: de un aviso
  `'A  ·  B'` quedan solo las partes que son una acción con su tecla,
  escrita como la lee `parseKeyHints`: la tecla (hasta 14 letras), **dos
  espacios** y la acción (`'Clic  Talar'`, `'H  Enlazar'`, `'RT
  Golpe'`). Lo demás es texto suelto (un estado, un nombre); si no queda
  ninguna acción, no hay aviso. (Revisado con ui-diseno el 2026-12-09: la
  primera versión tenía una lista de teclas que dejaba fuera H, J, K, N,
  Y, Z, Esc y los botones del control.) Lo pasa
  `CampController._updatePrompt`, por donde salen los avisos de todos los
  sistemas (cavar, balde, granja, aldeas, armero…).
- `NoticeLog` lleva la cuenta del punto 4; la usa `CampController.say`,
  por donde pasan los avisos de arriba de todos los sistemas.
- Cada sistema **además** quita en origen sus avisos de estado y sus
  «acércate» (el filtro es la red, no la excusa): un aviso nuevo se
  escribe ya con su tecla o no se escribe.

### 12.2 Solo la receta nueva (2026-12-30, dueño)

De todo lo que se descubre, el único aviso es el de una **receta nueva**. Titanes,
aldeas, criaturas vistas y zonas se anotan en silencio en el Códice o el mapa.

### 12.3 Q es el gancho (2026-12-30, dueño)

**Q** lanza el gancho, a pie y montado. **Z** es la habilidad cargada de tu
criatura (antes Q). La E sigue siendo hablar, abrir, recoger y montar.

### 12.1 Menos avisos (2026-12-30, pedido del dueño)

De arriba solo salen dos cosas: **por qué no se pudo** lo que intentaste y
**algo grande que ganaste**. Lo que ya se ve en el mundo no se escribe.

- Se quitaron: sale o vuelve tu ave o tu criatura, guardaste, montar (los
  controles salen la primera vez por especie), saltaste, bajaste, ¡fiu!, te
  recogió, se asustó, ya es adulta, volvió a descansar, viste o conoces una
  especie (se anota sola en el Códice), tarea del Códice hecha, ñam, buenos
  días, se apagó la antorcha, te persigue, esquivado y «+N cosa» repetido.
- **Segunda pasada (2026-12-31)**: también se quitaron qué comiste, qué come tu
  criatura, qué soltó un animal o una trampa (sale a la izquierda con lo recogido),
  ponerte o quitarte equipo, regadera llena, trampa lista, llegaste, al corral,
  especie estudiada y la guardia duerme.
- **Nada flota sobre las criaturas**: ni corazones ni texto. Los corazones
  salen en el aviso al darle de comer, y lo que puedes hacer («Mantén H
  Domar», «E Súbete», «E Acariciar»), bajo la mira.

### 12.4 Lo que te dan, al medio (2026-12-31, pedido del dueño)

El dueño: «cuando te acercas a un santuario no se entiende qué te dieron […] me
gustaría esa visual en medio de la pantalla, por cada cosa que te dan».

- Sale **grande y un poco arriba de la mira**: el dibujo con rayos de luz que
  giran lento, el nombre y, debajo, para qué sirve. 3,6 s; entra y se va con
  fundido.
- Para: el poder de un santuario, el cofre, el tesoro y el huevo de una mazmorra,
  los premios del Códice y el equipo raro, una criatura nueva y cada nivel suyo.
- **De a uno.** Si llegan varios, hacen fila; con la mochila abierta, esperan.
- Lo que recoges o fabricas tú sigue a la izquierda, chico (`LootFeedView`).
- Código: `Gifts.cs` y `GiftView.cs`.

### 12.5 Tercera pasada: dibujos y silencio (2027-01-01, pedido del dueño)

«Estos mensajes, ¿no son como muchos en el juego en general?», por la línea que decía qué
come un cerdo y adónde llevarlo.

- **Nada explica solo.** Junto al ganado ya no sale texto: agachado, o con comida o un lazo
  en la mano, sale **el dibujo** de lo que come (como con las salvajes, `criaturas.md`
  §17.10.10). En el corral, igual.
- La barra de la granja pasa por `NoticeRules.Prompt`, como la mira: solo acciones con su
  tecla. Excepción: el avance al faenar.
- Fuera los avisos que cuentan lo que ya se ve: se soltó el lazo, atado o suelto, dormida,
  tomaste tal arma, quitaste el andamio, esquina cancelada, desarmaste N, +N flechas,
  vivirán aquí, comió tal cosa.
- Los de copiar y pegar obra dicen una sola cosa corta; las teclas están en F1.
- **Lo que dice la gente al pasar** va como subtítulo, sin tarjeta, y como mucho cada 40 s.

### 12.6 Hablar con alguien (2027-01-01, pedido del dueño)

«Todos esos menús tienen que estar bien hechos, no así esas ventanitas normales.»
Código: `TalkMenu` (reglas), `TalkView` (dibujo), `TalkCamera` (encuadre).

**La escena.** La persona deja lo que hace, se gira y te mira; al terminar retoma su camino
andando, sin saltos. La cámara se acerca en 0,45 s hasta dejarla en el tercio izquierdo, de
la cintura para arriba; en primera y en tercera es la misma. El HUD entero se va con
fundido, y el aro del objetivo (`recursos.md` §5.1) también: rodeaba la cara. No se camina
mientras se habla; si te golpean, se corta.

**Lo que dice.** Abajo a la izquierda, sobre el mundo oscurecido, sin caja: su nombre
grande, su oficio y cinco corazones de amistad (20 cada uno, en vez de «amistad 35»), y su
frase grande, que aparece letra a letra (60 por segundo). E o clic la completa.

**Qué puedes hacer.** A la derecha, como el menú principal: una lista sin caja con la línea
de oro en la elegida. Lo que usa un objeto lleva su ícono, y debajo, chico, lo que cuesta o
lo que te falta. Orden: lo que pide, comerciar, aprender, duelo, encargo, charlar, consejo,
mudarse, contratar y adiós. Lo que aún no se puede sale tenue y dice por qué.

**Comerciar** es su propia pantalla: una fila por oferta con los dos dibujos (das → recibes),
los usos que quedan en puntos y «Escasea» o «Abunda» si el precio cambió por eso. Un clic la
elige y muestra abajo para qué sirve y cuánto tienes; el botón **Cambiar** lo hace. Se puede
repetir sin volver a elegir.

**Teclas**: W/S, flechas, rueda o mouse eligen; E, Intro, espacio o clic aceptan; los números
van directo; Esc vuelve o termina. Mando: cruceta, A y B.

### 12.7 Casi nada avisa (2027-01-01, dueño)

«Siguen saliendo muchas notificaciones de nada. Mejor como en Minecraft.»

- **Recetas nuevas**: un solo aviso chico para todas las que aprendas juntas, con hasta 4
  íconos, 3,5 s, y ninguno más en 20 s (`RecipeNews`). Lo demás está en la mesa.
- **Lo que recoges** sigue en su lista de un costado, como siempre.
- **Lo que no se puede hacer** («no alcanza la fuerza») va en una línea de texto sobre la
  barra, sin tarjeta, y se va sola (`PlainNotice`).
- **Fuera**: lo que se ve al pasar (soltaste, plantaste, comiste, se apagó), los puntos del
  Códice y los consejos.

## 13. Menú de pausa (Esc, 2026-12-09)

Pedido del dueño: «El menú del ESC. Hay que cambiarlo ya a un juego
normal.» Antes, Esc solo soltaba el mouse y a la izquierda salían los
paneles de depuración (viajero, ave, cel shading, hora) junto con los
ajustes. Código: `src/Features/Menu/` (reglas en
`domain/PauseMenu.cs`, vista en `presentation/PauseMenuView.cs`).

### 13.1 Qué hace Esc

- Jugando, **Esc** cierra primero lo que esté abierto (F1, inventario,
  Códice, paneles de aldea, cofre, construir…). Si no hay nada, abre el
  **menú de pausa** y suelta el mouse.
- **En solo el mundo se detiene** mientras el menú está abierto: no
  avanzan la física, las criaturas ni la hora (no se llama a
  `WorldGame.tick`). La música sigue.
- **En una sala del coop no se detiene**: los demás siguen jugando. El
  título dice «Menú» en vez de «En pausa» y una línea lo aclara.
- En la vista del planeta, Esc vuelve al mundo.

### 13.2 Pantalla principal

**Desde el 2026-12-30** la salida es «Salir al menú»: guarda y vuelve al menú
principal sin cerrar el juego (`menu_principal.md`).

Panel modal (`UiPanel`, ancho 460) con estas entradas, en orden:

| Entrada | Qué hace |
|---|---|
| Continuar | cierra y vuelve a capturar el mouse (igual que Esc) |
| Mapa | abre el mapa cartografiado (`mapa_y_marcas.md` §4); al cerrarlo se vuelve al juego. La vista del planeta queda en Mayús+M |
| Inventario | abre el inventario (Tab); al cerrarlo, se vuelve al juego |
| Códice | abre el libro de la J |
| Opciones | pasa a Opciones (§13.3) |
| Jugar con amigos | la pantalla de inicio del coop (crear sala o unirse) |
| Guardar y salir | guarda lo pendiente de recursos y mundo, sale de la sala y cierra el juego |

- Teclado: ↑/↓ (o W/S) marcan, Enter o Espacio entran y Esc cierra.
  Mando: Start abre y cierra, la cruceta marca, A entra y B vuelve.
- Con el menú abierto, el menú se queda con todas las teclas que se
  aprietan; las que se sueltan siguen de largo (nada queda apretado).
- Los clics no pasan al mundo y no capturan el mouse.
- Al pie: la versión y «Buscar actualización» (`distribution.md`).
- El punto de mira se oculta con el menú abierto (`recursos.md`
  §5.1.1).

### 13.3 Opciones

Pestañas (`UiChip`, ← y → las cambian). Todo se guarda al soltar en
`%APPDATA%\alas_del_reino\ajustes.json` (las mismas claves de antes):

- **Gráficos**: calidad (`QualityPicker`, `render_quality.md`) y
  campo de visión en primera persona.
- **Pantalla** (2026-12-13, pedido del dueño): «Ventana», «Pantalla
  completa» y «Ventana maximizada» (`UiChip`, la elegida resaltada).
  - **Pantalla completa** es sin bordes: la ventana pasa a `WS_POPUP` y
    cubre el monitor entero donde está (`MonitorFromWindow`,
    `rcMonitor`), barra de tareas incluida. Si cambia la resolución o el
    DPI, se vuelve a ajustar. Al volver a «Ventana», recupera el tamaño
    y la posición de antes (`GetWindowPlacement`).
  - **Alt+Enter**, en cualquier momento, entra a pantalla completa o
    vuelve a la ventana (normal o maximizada) de antes. F11 no: es de
    `--prueba`.
  - Se guarda en `ajustes.json` (clave `pantalla`: `ventana`, `completa`
    o `maximizada`). **La primera vez arranca en pantalla completa.**
    `--prueba` y los modos de foto siempre arrancan en ventana (van al
    monitor 2) y no guardan el cambio.
  - Código: `core/display/DisplayMode.cs` (Dart puro: arranque y
    Alt+Enter), `core/display/DisplayController.cs` (ajuste, atajo y
    canal `worldloom/pantalla`) y `windows/runner/flutter_window.cpp`
    (`ApplyMode`: estilo, `SetWindowPos`; mientras está la ventana de
    carga, el modo se aplica al mostrarse el juego). Pruebas:
    `pruebas/Core/DisplayTest.cs`.
- **Sonido**: música y ambiente (`audio.md` §8.4, §9.2).
- **Controles**: sensibilidad de la cámara, manejar el ave con teclas o
  con la cámara, invertir cámara, invertir vuelo, «Ver todas las teclas
  (F1)» y «Valores por defecto».
- **Accesibilidad**: **tamaño de la interfaz** del 80 % al 140 % (en
  pasos de 5 %; `UiScale.user` multiplica la escala de la ventana; clave
  `tamano_interfaz`) y mostrar u ocultar la tarjeta de primeros pasos
  (F2).
- **Idioma**: por ahora solo español; lo dice.
- Esc vuelve a la principal con «Opciones» marcada.

### 13.4 Panel de desarrollo (F4)

- El viajero (estado, altura, velocidad), el selector de ave, la hora
  del día y los deslizadores de cel shading y acuarela salen **solo con
  F4** (tecla de desarrollo), arriba a la izquierda. F4 otra vez los
  esconde. Nunca aparecen al apretar Esc.

### 13.5 Sin tarjetas a la derecha (2026-12-31, dueño)

Se quitaron la de primeros pasos, los avisos de primera vez, las pistas del
Códice y la del circuito. Solo queda la bienvenida (`guia.md` §2).

### 13.6 Pruebas

`pruebas/Features/Menu/PauseMenuTest.cs`: entradas y pestañas en
orden, la pausa solo en solo, Esc abre, vuelve y cierra, las flechas
dan la vuelta y qué entradas cierran el menú.
`pruebas/Features/Menu/PauseMenuViewTest.cs`: cerrado no responde a
clics, abierto muestra todas las entradas, en sala dice que el mundo
sigue, y cada pestaña de Opciones trae lo suyo.

### 13.7 Equipo

Desde el 2026-12-31 está en la mochila (`inventario.md` §2.3 y §2.4), no en este
menú. Lo puesto se ve sobre el viajero y viaja en la sala (`GearLook.cs`,
`combate.md` §18.34).

### 13.8 Ventana sin foco (Alt+Tab, 2026-12-15)

Pedido del dueño: con Alt+Tab el personaje seguía caminando solo y el
juego le comía los cuadros a la PC. Windows no manda el «soltar» de una
tecla que se suelta en otra ventana, así que para Flutter seguía apretada.

- **Foco**: `WindowFocus` (`menu/presentation`) escucha el ciclo de vida
  de la app. Con foco = `resumed`; al pasar a `inactive` (otra ventana al
  frente) o `hidden` (minimizada) lo pierde.
- **Al perderlo, se suelta todo**:
  - las teclas apretadas dejan de contar (`HeldKeys`, `core/input`) hasta
    su próximo evento: soltar, apretar o la repetición de una que de
    verdad se mantiene. Las leen el movimiento (`FlightKeyboard`), la
    cámara libre de construcción;
  - lo que se mantiene por eventos: vincular (H), la rueda (se cancela sin
    elegir), agacharse (C), interactuar (E) y faenar (F).
- **En solo el mundo se detiene** (como con el menú, §13.1): ni física, ni
  criaturas, ni hora. **En una sala del coop sigue**, sin entrada (ni
  teclas, ni mouse, ni mando).
- **Render a 10 cuadros por segundo** (`maxFrameRate` del `SceneView`):
  la PC queda libre para lo otro.
- **Al volver**: el primer paso es de un cuadro (1/60 s), sin el salto del
  tiempo que estuvo afuera.
- Las pruebas y la medición (`--prueba`, `--medir`) corren sin foco en el
  monitor 2: no se pausan. Con `ALAS_FOCO=1` sí (para probar esto).
- **Un solo estado de teclas** (`KeyLatch`, `core/input`; `HeldKeys` es
  su fachada, 2026-12-17): además de lo viejo tras perder el foco,
  - un toque corto (bajada y subida en el mismo cuadro) cuenta en ese
    cuadro (`down`; con FPS bajos se perdían toques);
  - lo mantenido por eventos (C, H, V, E, F) se suelta solo si su subida
    se pierde con foco (`lost`, cada cuadro).
- Pruebas: `window_focus_test`, `key_latch_test`.
- En el juego de verdad (release, `--prueba --jugador 2`, `ALAS_FOCO=1`,
  2026-12-15): W apretada con foco, el foco pasa a otra ventana y W se
  suelta allá. Las capturas sin foco a los 3 y a los 7 s son idénticas (el
  viajero quieto, el mundo detenido) y al volver no camina solo ni salta.
  Carga del juego (4 s): con foco 225 % de un núcleo y 25,9 % de la GPU
  3D; sin foco 57 % y 4,8 %. El contador de cuadros del HUD no se mueve
  sin foco (se actualiza en el paso del mundo). Capturas en
  `side-session-notes/…/foco2`.

#### 13.8.1 Teclas sin cola (2026-12-18)

Pedido del dueño: el juego debe responder igual a 30 FPS que a 60. Con
el hilo de la UI lento, las teclas de movimiento llegaban 3–4 s tarde y
seguían moviéndolo después de soltarlas, pero la cámara respondía.

**Causa.** En Windows, Flutter pasa los eventos de teclado de a uno: manda
uno y espera la respuesta del framework antes del siguiente. La repetición
automática de una tecla mantenida llena esa cola más rápido de lo que se
vacía, y `HardwareKeyboard.logicalKeysPressed` queda segundos atrás. El
mouse se lee directo de Windows y por eso no tenía el problema.

**Regla.**
- Las teclas del juego se leen con `GetAsyncKeyState`, una vez por cuadro
  y solo con la ventana al frente (`core/input/WinKeys.cs`, usado por
  `KeyLatch`). Son las letras, los números, el espacio, Shift, Ctrl, Alt,
  las flechas, Tab, Enter, Esc y Retroceso.
- Para esas teclas, el toque sale de comparar la lectura con la del cuadro
  anterior. Sus eventos atrasados no cuentan como toques nuevos.
- Cualquier otra tecla sigue llegando por los eventos de Flutter.
- El clic izquierdo, con el mouse capturado, también se lee de Windows
  cada cuadro (`_pollLeft` en `WorldPage.cs`), como ya pasaba con el
  derecho. Apretar y soltar salen de los bordes; el clic que captura el
  mouse no hace nada más. El medio sigue por eventos.
- **La entrada va primero** (2026-12-23): Windows entrega los mensajes
  publicados (tareas y cuadros de Flutter) antes que el mouse y el
  teclado. Con FPS bajos siempre hay uno pendiente y la entrada no salía
  de la cola: medido a 25 FPS, 0 de 6 clics en la pausa llegaban (6 de 6 a
  velocidad normal). El bucle del runner (`windows/runner/main.cpp`)
  atiende toda la entrada pendiente después de cada mensaje. Meta: un clic
  en un menú responde igual a 25 FPS que a 60.

- **Sin autorrepetición** (2026-12-18): el bucle de mensajes del runner
  descarta los `WM_KEYDOWN` repetidos (bit 30), salvo Retroceso, Supr y
  flechas, que se usan para editar texto. Así una tecla mantenida no
  llena la cola.
- **C (agacharse/deslizarse) y H (vincularse)** también se leen del estado
  real cada cuadro; por eventos, con FPS bajos, el deslizamiento fallaba.
- **El foco vuelve solo**: con el mouse capturado, si el foco del
  teclado quedó fuera del juego (un botón, un panel cerrado) y no se está
  escribiendo, se devuelve cada cuadro. Si no, el movimiento seguía, pero
  1–8, E o B no hacían nada.
- **Teclas sueltas sin cola** (2026-12-18): letras, números, espacio y
  F1–F12 se leen del estado de Windows cada cuadro. Al apretarlas o
  soltarlas se llama al manejador de teclas del juego en ese mismo cuadro;
  sus eventos de Flutter se descartan, salvo cuando se escribe en un campo.
  Shift y Ctrl también se leen así. Enter y las flechas siguen por
  eventos, porque los paneles con foco las usan primero.
- **Esc y Tab también** (2026-12-18): con FPS bajos no cerraban el
  inventario ni la cámara libre. En pausa se siguen leyendo (si no, Esc
  no cerraría el menú). Los eventos de Flutter solo se descartan mientras
  la lectura corre (≤ 250 ms desde la última); tras un hueco (sin foco,
  escribiendo) lo apretado se toma como ya visto, así el Tab del Alt+Tab
  no abre el inventario al volver.
- Los textos dicen **Shift**, no «Mayús».

### 13.9 Ocultar el HUD (F10) — 2026-12-17

- **F10** muestra u oculta el HUD, siempre. Las herramientas de
  desarrollo pasaron a F9 (`herramientas_dev.md` §1).
- Al ocultarlo, sale un aviso chico centrado abajo: «HUD oculto · F10 para
  mostrar». Se ve 3 s y se desvanece en el último 0,4 s.
- Con el HUD oculto, tocar una tecla de la barra (1–8) vuelve a mostrar el aviso
  2 s.
- Solo lo prende una tecla del jugador. Las fotos (`--foto`) ocultan el
  HUD por código y no lo muestran.
- Código: `world/presentation/KeyNotice.cs`.

### 13.10 Cambiar teclas (2026-12-31, pedido del dueño)

- Esc → Opciones → Controles → «Cambiar teclas»: clic en una acción y se aprieta
  la nueva. Esc la deja como estaba. «Volver a las teclas de siempre».
- **Es un intercambio**: si la nueva ya era de otra acción, esa se queda con la
  que se soltó, y lo dice. Nunca hay una acción sin tecla.
- No se usan Esc, Intro ni los números (salir, aceptar y la barra).
- Escribiendo en un cuadro, y las letras con Ctrl (Ctrl+C), van tal cual.
- Los avisos, el panel F1 y las pistas muestran la tecla nueva.
- Se guarda en `ajustes.json`, clave `teclas`.
- Código: `KeyMap.cs`. Se traduce en la entrada (eventos de `Juego.cs` y lectura
  de `WinKeys.cs`); el resto del juego sigue preguntando por la de siempre.

## 14. La ventanita al pasar el mouse (2026-12-30, pedido del dueño)

Una sola para todos los menús: `UiTip` (`src/Core/Ui/UiTip.cs`). Lo que explica
una casilla vive ahí y no en un texto fijo del panel.

- Va al lado de la casilla, hacia el centro de la pantalla, sin taparla ni
  salirse (`UiTip.Place`, prueba `UiTipTest`). 270 de ancho a 1080p, papel
  opaco. No recibe el mouse. Una a la vez.
- Con teclado o mando, la del foco queda puesta; el mouse le gana.

## 15. Cómo se escriben los textos (2026-12-31, pedido del dueño)

«Espada a tu medida, ese tipo de textos están raros». Los textos en pantalla son cortos,
directos y con las palabras que ya usan los juegos.

| Regla | No | Sí |
|---|---|---|
| Verbo y cosa | «Espada a tu medida» | «Forjar espada» |
| La palabra conocida | «Rapidez», «Golpe», «Complemento» | «Velocidad», «Daño», «Accesorio» |
| Qué hace, no cómo se siente | «Pincha desde lejos: mantiene al enemigo a distancia» | «Arma de largo alcance» |
| El aviso dice el problema | «Así se cae la pared» | «El hueco es demasiado grande» |
| El consejo dice qué hacer | «Un pico abre la roca…» | «Fabrica un pico para sacar minerales» |

El tono de cuento queda para lo que dicen los aldeanos, las historias de las razas y las
descripciones del Códice.
