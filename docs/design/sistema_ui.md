# Sistema de UI «Cuaderno de viaje»

Versión 1 (2026-12-06). Sale del estudio [`ui_estudio.md`](ui_estudio.md).
Lo obligatorio (reglas y números que el código cumple) está en el spec
[`../specs/ui.md`](../specs/ui.md); este documento explica el porqué y
cómo se ve. Muestra visual: [`preview/sistema_ui.html`](preview/sistema_ui.html).

Código: `lib/core/ui/ui_tokens.dart` (tokens) y
`lib/core/ui/ui_components.dart` (componentes).

## 1. La idea en una línea

La UI es **el cuaderno de viaje del viajero**: hojas de papel cálido con
tinta marrón y un toque de oro, que aparecen con un fundido cuando hacen
falta y se van cuando no. El mundo es la pantalla; el cuaderno solo
anota encima.

## 2. Principios

0. **Minimalista** (manda sobre todo lo demás):
   - jugando, en pantalla solo lo que sirve **ahora**;
   - un dato aparece cuando cambia algo (vida solo si no está llena,
     botín solo al recoger, compañera solo si está afuera);
   - una línea por aviso; lo largo va a F1, al Códice o al inventario;
   - separar por espacio, no por cajas dentro de cajas.
1. **Un solo lenguaje**: todo es papel del cuaderno. Lo oscuro queda
   solo para herramientas de desarrollo (FPS, info de depuración).
2. **Cada zona tiene dueño** (§6): dos piezas nunca se dibujan en el
   mismo lugar a la vez.
3. **Nada aparece ni se va de golpe** (§5): fundido siempre.
4. **Las teclas se ven como teclas**: toda acción con tecla muestra una
   píldora (`UiKey`) al lado de lo que hace.
5. **Lo temporal cerca de la mira, lo persistente en los bordes.**
6. **Se lee siempre**: texto ≥ 16 px a 1080p (cuerpo 18, como pide XAG),
   contraste ≥ 4,5:1, panel de papel detrás de todo texto sobre el
   mundo, y nunca información solo por color.
7. **Escala con la ventana**: todo se multiplica por `UiScale.of`
   (alto / 1080, entre 0,7 y 1,6).
8. **Original**: inspirado en el tono de Ghibli y BotW, sin copiar sus
   piezas, íconos ni tipografías.

## 3. Paleta

Papel cálido, tinta marrón, oro de acento y acuarelas apagadas. Las
sombras son **azuladas**, nunca grises ni negras (como el sol dorado y
la sombra azul de las nubes).

| Token | Hex | Uso | Contraste sobre papel |
|---|---|---|---|
| `paper` | `#F5EBD1` al 92 % | fondo de tarjetas | — |
| `paperSolid` | `#F5EBD1` | píldoras de tecla, paneles modales | — |
| `paperDeep` | `#E9DCBC` | fila elegida, hundido | — |
| `ink` | `#3D2E1F` | texto principal, bordes fuertes | 11,0:1 |
| `inkMuted` | `#6E5C48` | texto secundario (Detalle) | 5,4:1 |
| `inkSoft` | `#3D2E1F` al 60 % | bordes de tarjeta (no texto) | 3,5:1 |
| `inkFaint` | `#3D2E1F` al 40 % | separadores | 2,2:1 |
| `missing` | `#857868` | lo que falta o está desactivado | 3,6:1 |
| `gold` | `#E0A63A` | borde de lo elegido, pulso, barra de progreso (no texto) | 1,8:1 |
| `goldInk` | `#8A5A12` | rótulos y títulos de sección | 5,0:1 |
| `sky` | `#2F5E7E` | teclas en texto, lo que se puede hacer | 5,9:1 |
| `moss` | `#436B31` | logro, vínculo, «listo» | 5,2:1 |
| `ember` | `#B0412E` | peligro, no alcanza | 4,9:1 |
| `shadow` | `#2B3A55` al 25 % | sombra de tarjetas | — |
| `scrim` | `#141E2E` al 40 % | velo detrás de un panel modal | — |
| `onWorld` | `#FFF8EA` | texto claro sobre el mundo, **siempre** con sombra azulada | — |

Reglas:

- El oro es **acento**: bordes y barras. Para texto dorado se usa
  `goldInk`.
- Rojo y verde nunca solos: van con texto («Falta 2 piedra») o con un
  ícono.
- Texto claro directo sobre el mundo solo en lo grande y breve (cuenta
  de carrera, números de la barra), con `UiShadows.text`. Sobre cielo
  claro el blanco da 1,3:1: sin sombra no se lee.

## 4. Tipografía

### 4.1 Roles

Cuatro roles y nada fuera de la escala. Tamaños a 1080p (× escala).

| Rol | Tamaño | Peso | Color | Uso |
|---|---|---|---|---|
| Título | 26 | 700 | `ink` | título de un panel (Controles, Mochila, Códice) |
| Subtítulo | 20 | 700 | `ink` o `goldInk` | título de tarjeta, sección |
| Cuerpo | 18 | 500 | `ink` | avisos, acciones, filas |
| Detalle | 16 | 500 | `inkMuted` | dato secundario, total del botín, pistas |
| Rótulo | 16 | 700 | `goldInk` | «Primeros pasos · 3 de 9» |
| Tecla | 16 | 700 | `ink` | dentro de `UiKey` |

`tiny` (13) existe solo para el contador de FPS, que no es lectura.

### 4.2 Escala con la resolución

`UiScale.of(context)` = alto de la ventana / 1080, entre 0,7 y 1,6.
A 720p el cuerpo mide 12,6 px (lo mismo que 18 a 1080p en proporción);
a 1440p, 24 px. Pendiente (spec §9): una opción **Tamaño del texto**
(100 / 125 / 150 %) que multiplique encima, como pide XAG.

### 4.3 Escritura

- Frases cortas, en minúscula normal; mayúsculas solo al empezar.
- Verbo primero en las acciones: «Recoger piedra», no «Piedra
  (recoger)».
- Alineado a la izquierda en bloques; centrado solo en avisos de una
  línea.
- Máximo ~60 letras por línea en tarjetas; 80 en el Códice.

### 4.4 Fuente

Hoy: **Segoe UI** (la de Windows, porque el juego no declara fuente).
Se lee bien, pero no es nuestra ni viaja con el juego.

Recomendación (todas con licencia libre **SIL Open Font License**, se
pueden incluir en el instalador). **No se descargó nada**: queda para
que el dueño apruebe.

| Fuente | Para qué | Por qué |
|---|---|---|
| **Nunito** | toda la UI | sin serifa, redondeada y cálida, muy legible a 16–18 px, muchos pesos, acentos del español completos |
| **Alegreya** | títulos del Códice y del cuaderno | serifa caligráfica con aire de libro antiguo; solo en títulos ≥ 20 px |
| **Atkinson Hyperlegible** | opción «Fuente de lectura» | hecha para baja visión; la misma que ofrece Ecos |

Si se aprueba: `assets/fonts/` con los `.ttf`, `fonts:` en
`pubspec.yaml` y `fontFamily` en `UiText._base`. Costo: ~0,5 MB y nada
en el cuadro.

## 5. Espacio, forma, sombra y movimiento

### 5.1 Espacios (`UiSpace`)

| Token | px a 1080p | Uso |
|---|---|---|
| `xs` | 4 | entre ícono y texto, entre líneas de una tarjeta |
| `sm` | 8 | entre tecla y acción, padding vertical de avisos |
| `md` | 12 | padding horizontal de tarjetas |
| `lg` | 16 | padding de la guía, entre acciones de un aviso |
| `xl` | 24 | padding de paneles modales, entre columnas |
| `edge` | 16 | margen con los bordes de la pantalla |

### 5.2 Radios (`UiRadius`)

`sm` 6 (teclas, casillas chicas) · `md` 10 (tarjetas y avisos) ·
`lg` 16 (paneles modales, píldoras). Todo es redondeado y suave; los
círculos, solo para criaturas y el radar.

### 5.3 Bordes y sombras

- Tarjeta: borde `inkSoft` de 1,6 px; elegida o en pulso, `gold` de
  2,8 px.
- Sombra: `shadow` (azul) con desenfoque 10 y caída 3. Nada de sombras
  grandes ni desenfoques de fondo (cuestan y no son del estilo).
- Tecla: borde `ink` de 1,4 px y una «base» de 2 px más oscura abajo.

### 5.4 Movimiento (`UiMotion`)

| Token | ms | Uso |
|---|---|---|
| `enter` | 250 | aparecer (fundido + deslizamiento corto de ≤ 14 px) |
| `exit` | 400 | irse (fundido) |
| `change` | 300 | cambiar el contenido de algo que ya está (paso de la guía) |
| `quick` | 140 | responder a una tecla (rueda, aviso bajo la mira) |

Curvas: entrar `easeOutCubic`, salir `easeInCubic`. **Nunca 0 ms.**
Un pulso de oro de 0,3 s marca lo que cambió (botín que se suma).

## 6. Zonas de la pantalla

```
┌──────────────────────────────────────────────────────────────┐
│ [A] info / ajustes      [B] progreso (1 a la vez)   [C] FPS   │
│     (solo con Esc)          plumas · carrera         guía     │
│                                                      sala coop│
│                                                               │
│                           ·  mira                             │
│                     [D] aviso de interacción                  │
│                         rueda (mantener V)                    │
│                                                               │
│                     [E] aviso de criatura           [F]       │
│ [G] botín (máx 5)       barra (8 casillas)     compañera      │
│                                                    radar      │
└──────────────────────────────────────────────────────────────┘
```

| Zona | Dónde | Dueño | Regla |
|---|---|---|---|
| A | arriba izquierda | panel de info y ajustes | solo con el mouse suelto |
| B | arriba centro | avisos de progreso (receta nueva, Códice), plumas, carrera | **uno a la vez** en lo posible; máx. 4 apilados |
| C | arriba derecha | FPS; debajo, en una columna: guía y sala coop | la columna crece hacia abajo; nada se superpone |
| D | centro, bajo la mira | aviso de interacción; rueda de compañeras; arco de vida | uno solo; nunca un panel |
| E | abajo centro, sobre la barra | panel de la pelea, panel del aldeano, avisos de criaturas, pista de construcción | columna; con un panel, la zona D se aparta |
| — | abajo centro | barra de 8 casillas, barra de piezas | fija |
| F | abajo derecha | radar y, encima, la compañera afuera | columna |
| G | abajo izquierda | avisos de botín | máx. 5, los nuevos abajo |
| Centro | modal | inventario, Códice, F1, aldeano | uno a la vez, con velo; el mundo sigue |

Márgenes: `edge` (16) con los bordes. Lo modal deja ver el mundo
detrás (coop: el juego no se pausa).

## 7. Componentes

Todos en `lib/core/ui/ui_components.dart`.

### 7.1 Tarjeta (`UiCard`)

Papel, borde de tinta suave, radio `md`, sombra azul. `highlight` (0–1)
lleva el borde al oro (elegido, pulso). Es la base de todo lo demás.
Nunca una tarjeta dentro de otra.

### 7.2 Píldora de tecla (`UiKey`)

Papel sólido, borde de tinta, texto Tecla, mínimo 26 × 26 px. Para
teclas («E», «Tab», «F1») y para ratón («Clic», «Mantén clic»). Con
mando, el mismo componente mostrará el glifo del botón (pendiente).

### 7.3 Aviso de interacción (`UiPrompt`)

Una tarjeta chica bajo la mira con una o dos acciones:
`[E] Recoger piedra   [Clic] Cortar`. Se escribe como en los specs:
`'E  Recoger piedra  ·  Clic  Cortar'` (dos espacios entre tecla y
acción; `  ·  ` entre acciones). Lo que no tiene tecla va como texto
(«Suelta para lanzar»). Entra y sale con fundido `quick`.

### 7.4 Aviso corto (`UiToast`)

Una línea en una tarjeta, con una franja de 4 px a la izquierda del
color del tipo (oro: progreso; musgo: logro; teja: problema). Arriba al
centro, máx. 4, se van en 2,5 s.

### 7.5 Avisos de botín (`LootFeedView`)

Tarjeta con ícono, «+N Nombre» en Cuerpo y el total en Detalle. Ya
cumple el sistema: entra con deslizamiento, suma con pulso de oro, máx.
5, 3 s. Zona G.

### 7.6 Barra (`HotbarView`)

8 casillas de papel (52 px), la elegida con borde de oro; cantidad
abajo a la derecha en tinta. El número de casilla va debajo en
`onWorld` **con sombra azulada** (13 px; es un número, no lectura). Montado o
volando, más tenue.

### 7.7 Rueda (`CompanionWheelView`)

Centro de la pantalla, mientras se mantiene la tecla. Cada ranura:
disco del color de la criatura **con su nombre** (nunca solo color), la
elegida crece y lleva aro de oro. Pendiente: discos con borde de tinta
sobre un círculo de papel en vez del negro 28 %.

### 7.8 Panel modal (`UiPanel`)

Velo `scrim`, tarjeta de papel sólido grande (radio `lg`), Título a la
izquierda y la pista de cierre («F1 o Esc cerrar») a la derecha;
secciones con `UiSectionTitle` (Subtítulo `goldInk` y línea fina).
Entra con fundido `enter`, sale con `quick`.

### 7.9 Radar (`CoopRadar`)

Círculo de papel abajo a la derecha, con borde de tinta y anillos
tenues; cada punto lleva el nombre del jugador en tinta además del
color. Crece con la ventana.

### 7.10 Íconos

Dibujados a mano en código (atlas procedural, `recursos.md` §8.4):
trazo de tinta + relleno de acuarela plana de 2–3 tonos. Siempre con
etiqueta o tooltip la primera vez.

### 7.11 Guía (`GuideCard`)

Tarjeta de 340 px en la zona C: Rótulo («Primeros pasos · 3 de 9»),
Subtítulo (qué hacer), Cuerpo (una o dos líneas) y las teclas en `sky`;
al pie `[F1] controles  [F2] ocultar`.

## 8. Cuándo mostrar y cuándo ocultar

| Pieza | Aparece | Se va |
|---|---|---|
| Info y ajustes | Esc (mouse suelto) | al capturar el mouse |
| Guía | a pie o volando, no construyendo | F2, al terminar los pasos (6 s), construyendo |
| Aviso de interacción | hay un objetivo de la E | no hay objetivo |
| Avisos cortos | un evento de progreso | 2,5 s |
| Botín | algo entra a la mochila | 3 s (se reinicia si se suma) |
| Vida | vida < 100 % | al llenarse |
| Compañera afuera | hay una afuera | al guardarla |
| Rueda | mantener V | al soltar |
| Radar | en vuelo con más jugadores | — |
| Barra | jugando | `toggleHud` |
| Modales | su tecla | su tecla o Esc |

Pendiente: un ajuste **HUD: Completo / Mínimo / Nada** (Mínimo deja
solo la mira, la vida y los avisos de interacción).

## 9. Lo que no es parte del sistema

- El contador de FPS y el panel de info son **herramientas**: pueden
  seguir oscuros, pero respetan sus zonas.
- Lo que se dibuja **en el mundo** (contorno del objetivo, aros,
  santuarios, marcas de carrera) sigue `pulido_visual.md` y los specs de
  cada sistema.
