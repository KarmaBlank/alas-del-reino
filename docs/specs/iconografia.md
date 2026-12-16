# Iconografía del HUD

Estado: **Borrador** (pedido del dueño el 2026-12-17: «empieza a agregar
iconografía a todo: icono de hambre, armadura, complemento, vida,
estamina»). Se cablea al HUD después de que el dueño apruebe la hoja.

Sigue a `ui.md` (sistema «Cuaderno de viaje»): tokens de
`ui_tokens.dart`, regla R5 (nunca solo color) y R1 (nada de colores
sueltos fuera de los tokens).

## 1. Qué resuelve

Las barras del HUD (vida, estamina, maná, saciedad) se distinguen solo
por el color y la posición: rompe R5. La armadura y el complemento no
tienen ninguna marca. Cada estado lleva su ícono al lado.

## 2. Reglas

- **I1. Propios y por matemática.** Cada ícono es un `Path` en una grilla
  de diseño de 24 × 24, dibujado con `Canvas` (`lib/core/ui/hud_icons.dart`).
  Nada de assets ni fuentes de íconos de terceros. Escala a cualquier
  tamaño sin pixelarse.
- **I2. Se lee a 16–24 px.** Siluetas simples y cerradas, sin detalles
  más finos que 1,5 unidades de la grilla (1 px a 16 px). La forma
  sola dice qué es (R5): se reconoce en blanco y negro.
- **I3. Estilo de la UI.**
  - relleno del color del estado (el de su barra);
  - contorno de tinta (`UiColors.ink`) de 1,7 unidades, redondeado
    (uniones y puntas redondas);
  - brillo de papel (crema) arriba a la izquierda, la luz del juego;
  - **halo de papel** de 1,2 unidades alrededor del contorno, para
    leerse sobre el mundo (cielo, bosque, nieve, noche) sin caja detrás.
- **I4. Variante papel** (`mono`): relleno crema y detalles de tinta,
  para listas sobre papel, deshabilitado o daltonismo extremo.
- **I5. Colores de estado** (los de las barras de `combat_hud.dart`,
  que pasan a ser tokens `UiColors.stat*` al cablear):

| Ícono | Forma | Color |
|---|---|---|
| Vida | corazón | #D9473F |
| Estamina | rayo redondeado | #7BC25A |
| Hambre | presa (carne con hueso) | #D9A441 |
| Armadura | escudo de dos tonos con lomo | #8FA3B5 |
| Complemento | amuleto: cordón y medallón de oro con gema | #E0A63A, gema #3FA39A |

## 3. Geometría (grilla 24 × 24)

- **Vida:** dos lóbulos y punta por 6 cúbicas, de (2,8; 3,8) a
  (21,2; 20,6); brillo: elipse en (7,6; 8,2).
- **Estamina:** rayo de 6 vértices, (14,8; 2,4) → (4,8; 13,8) →
  (10,8; 13,8) → (9; 21,6) → (19,2; 9,8) → (13; 9,8).
- **Hambre:** la carne, en su eje u (a 45°, hacia el hueso) con centro
  en (9,8; 9,8): lomo redondo de medio ancho 5,6 atrás (u = −8,4) que se
  afina a 1,7 en el cuello (u = 6,4), 4 cúbicas. Redonda sola se leía
  como una lupa. El hueso es una barra de 6,4 × 3,6 a 45°
  con centro en (16,2; 16,2) y dos nudos de radio 2,2.
- **Armadura:** escudo de (4,2; 4,6) a (19,8; 4,6), hombros curvos hasta
  la punta (12; 21,4); la mitad derecha más oscura (×0,78); lomo de
  tinta al medio.
- **Complemento:** cordón en V de (6; 2,6) y (18; 2,6) a (12; 8,8);
  medallón de radio 6,6 en (12; 14,8); gema de radio 2,8 con brillo.

## 4. Hoja para aprobar

`docs/art/iconos/hud_iconos.png`: los 5 íconos a 16, 20 y 24 px, a
16 px ampliado ×3 para ver cada píxel, y en grande (96). Van a color y
en papel, sobre papel, cielo, bosque y noche.

![](../art/iconos/hud_iconos.png)

## 5. Después (propuesta, a aprobar)

| Pieza | Íconos |
|---|---|
| Barra rápida (hotbar) | herramientas por tipo (hacha, pico, arco, caña, balde, antorcha), mano vacía |
| Criatura | lazo/vínculo, hambre de montura, cansancio, montar, seguir/quedarse |
| Radar y mapa | fogata, aldea, compañero, criatura salvaje, peligro, punto marcado |
| Tutoriales y avisos | mouse (clic izq./der., rueda), tecla, aviso, logro (estrella), día/noche |
| Estados | frío, mojado, envenenado, descansado (reaparición en la fogata) |

## 6. Pruebas

`test/core/ui/hud_icons_test.dart`: cada ícono pinta dentro de su caja
y cubre entre el 25 % y el 80 % de ella. Dos siluetas no comparten más
del 90 % de lo que cubren entre las dos. El par más parecido es vida y
armadura, con 13 % de diferencia: la muesca del corazón contra los
hombros rectos del escudo.
