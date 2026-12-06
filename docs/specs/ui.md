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
| `parseKeyHints` | parte `'E  Recoger  ·  Clic  Cortar'` en teclas y acciones |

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

## 8. Fuera de alcance

Lo dibujado en el mundo (contorno del objetivo, aros, marcas) y el arte
de los íconos (`recursos.md` §8.4).

## 9. Pendiente (siguientes pasos, en orden)

1. **Fuente propia** (§6), si el dueño la aprueba.
2. **Rueda de compañeras** en papel, con borde de tinta.
3. **Radar** en papel y con inicial de cada jugador.
4. **Códice** con los tokens (hoy tiene su propio papel y marrón),
   búsqueda y progreso por familia (estudio §3.6).
5. **Pelea y aldeas** de oscuro cálido a papel.
6. **Panel de info y ajustes**: separar lo de jugador (ajustes) de lo de
   desarrollo (semilla, datos de vuelo).
7. **Ajustes de UI**: Tamaño del texto (100 / 125 / 150 %), HUD
   Completo / Mínimo / Nada.
8. **Glifos de mando** en `UiKey` cuando se juega con control.
9. **Columna de avisos de abajo al centro**: aviso de criatura y pista
   de construcción en una sola columna (hoy en alturas fijas).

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
