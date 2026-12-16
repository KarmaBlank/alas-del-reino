# Iconografía del HUD

Estado: **Borrador** (pedido del dueño el 2026-12-16: «empieza a agregar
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

- **I1. Fórmulas, no dibujo.** El dueño no quiere arte inventado
  (2026-12-16: «no generes arte; usa fórmulas matemáticas»). Cada ícono
  es un **campo de distancia con signo** `d(x, y)` (SDF 2D; d < 0
  adentro) armado con primitivas y operaciones, y se rasteriza en código
  (`lib/core/ui/hud_icon_sdf.dart`, Dart puro). Lo único que se elige son
  los **parámetros de cada primitiva** (radios, centros, ángulos,
  largos), escritos en §3. Nada de `Path` con coordenadas a ojo, assets
  ni fuentes de íconos de terceros.
- **I2. Grilla.** 24 × 24 con el origen al centro, x a la derecha e
  **y hacia arriba** (como en las fórmulas). Un píxel de salida a
  `size` px mide 24/size unidades; el borde se suaviza con 4 × 4
  muestras por píxel.
- **I3. Se lee a 16–24 px.** Siluetas cerradas, sin piezas más finas que
  1,5 unidades (1 px a 16 px). La forma sola dice qué es (R5).
- **I4. Contorno, halo y brillo salen del mismo campo** (no se dibujan
  aparte). Con `s` = 1,7 (contorno) y `h` = 1,2 (halo), en cada punto y
  para cada capa de abajo arriba:

| Zona | Condición | Color |
|---|---|---|
| afuera | min d ≥ s/2 + h | transparente |
| halo | s/2 ≤ min d < s/2 + h | papel #F5EBD1 |
| contorno | \|d\| < s/2 | tinta #3D2E1F |
| relleno | d ≤ −s/2 | color del estado (x > 0: el segundo tono, si lo hay) |
| brillo | −3,6 < d < −1,4 y n̂·ℓ > 0,75 | relleno mezclado 85 % con papel |

  n̂ = ∇d/|∇d| (diferencias centrales, ε = 0,05) es la normal hacia
  afuera; ℓ = (−1, 1)/√2 es la luz del juego, arriba a la izquierda. El
  brillo queda como una media luna pegada al borde iluminado.
- **I5. Variante papel** (`mono`): relleno crema y detalles de tinta,
  para listas sobre papel, deshabilitado o daltonismo extremo.
- **I6. Colores de estado** (los de las barras de `combat_hud.dart`;
  pasan a tokens `UiColors.stat*` al cablear):

| Ícono | Forma | Color |
|---|---|---|
| Vida | corazón | #D9473F |
| Estamina | rayo | #7BC25A |
| Hambre | presa (carne con hueso) | #D9A441; hueso papel |
| Armadura | escudo de dos tonos | #8FA3B5; mitad derecha ×0,78 |
| Complemento | amuleto | #E0A63A; gema #3FA39A; cordón tinta |

## 3. Fórmulas

### 3.1 Primitivas (Inigo Quilez, «2D distance functions»)

- **Círculo:** `circle(p; c, r) = |p − c| − r`.
- **Elipse** de semiejes a (sobre el ángulo θ) y b: con q = p − c rotado
  por −θ, `ellipse = (|(q.x/a, q.y/b)| − 1)·min(a, b)` (exacta en el
  borde, que es lo que pinta el contorno).
- **Cápsula de radios distintos** de A (radio ra) a B (radio rb): con
  h = |B − A|, q en el eje del tramo (q.y a lo largo, q.x = |costado|),
  β = (ra − rb)/h, α = √(1 − β²) y k = −β·q.x + α·q.y:
  `k < 0 → |q| − ra`; `k > α·h → |q − (0, h)| − rb`; si no,
  `α·q.x + β·q.y − ra`.
- **Corazón** (`sdHeart`, punta en el origen, alto ≈ 1,1): con x = |x|,
  si x + y > 1, `|p − (¼, ¾)| − √2/4`; si no,
  `√min(|p − (0, 1)|², |p − ½·max(x + y, 0)·(1, 1)|²)·signo(x − y)`.
- **Arco** de A a B que se comba f: con la cuerda de largo l,
  `r = ((l/2)² + f²)/(2f)` y el centro a r − f de la mitad de la cuerda,
  del lado contrario a la comba. Del lado de la comba, `||p − c| − r|`;
  del otro, la distancia a la punta más cercana. Es una línea de grosor
  0: el contorno (|d| < s/2) le da el ancho.

### 3.2 Operaciones

`unión = min(a, b)` · `resta = max(a, −b)` ·
`intersección = max(a, b)` · `redondeo(d, r) = d − r`.

### 3.3 Los cinco

- **Vida:** `d = 15,3 · heart(x/15,3, (y + 8,6)/15,3)`: corazón de escala
  15,3 con la punta en (0; −8,6).
- **Estamina:** polilínea paramétrica de 3 tramos desde P₀ = (0; 7), con
  Pᵢ₊₁ = Pᵢ + Lᵢ·(cos θᵢ, sen θᵢ), θ = (243°, 0°, 243°) y
  L = (8,2; 7,5; 10). Unión de 3 cápsulas con radios en los vértices
  (2,4; 2,0; 1,7; 0,3): gruesa arriba y en punta abajo. Alto:
  2,4 + (8,2 + 10)·sen 63° + 0,3 ≈ 18,9, que cabe con el halo.
- **Hambre:** carne ∪ hueso, en dos capas (el hueso abajo):
  - carne = `ellipse(c = (−2,8; 2,8), a = 7, b = 5,2, θ = −45°)`;
  - hueso = `capsule((1,2; −1,2) → (5,2; −5,2), 1,8)` ∪ dos cóndilos
    `circle(E ± 1,7·n̂⊥, 2,1)` con E = (5,2; −5,2) y n̂⊥ = (1, 1)/√2.
- **Armadura** (ojiva): `redondeo(circle((14,63; 8,4), 22,43 − 1) ∩
  circle((−14,63; 8,4), 22,43 − 1) ∩ {y − 7,4}, 1)`. Los centros salen
  de pedir lados verticales en x = ±7,8 (c = R − 7,8) y la punta en
  (0; −8,6) (R² − c² = 17²). El redondeo 1 evita que el halo salga en
  cuña en la punta. Dos tonos: el relleno cambia en el semiplano x > 0.
- **Complemento:** tres capas:
  - cordón = `arc(A = (−6; 9,4), B = (0; 3,4), f = 1,2)` evaluado en
    (−|x|, y): simetría, los dos arcos con una fórmula;
  - medallón = `circle((0; −2,8), 6,6) − circle((0; −2,8), 3,4)` (anillo);
  - gema = `circle((0; −2,8), 2,6)`.

## 4. Hoja para aprobar

`docs/art/iconos/hud_iconos.png`: lado a lado, la versión anterior
(Path a mano, rechazada) y la nueva por SDF. Van a 96, 24, 20 y 16 px, y
a 16 px ampliado ×3 para ver cada píxel, a color y en papel, sobre papel,
cielo, bosque y noche.

![](../art/iconos/hud_iconos.png)

Para cablear: `rasterHudIcon(icon, size)` da RGBA premultiplicado; el
HUD lo convierte una vez por tamaño con `decodeImageFromPixels` y lo
guarda (5 íconos × 2 variantes × pocos tamaños: nada por cuadro).

## 5. Después (propuesta, a aprobar)

| Pieza | Íconos |
|---|---|
| Barra rápida (hotbar) | herramientas por tipo (hacha, pico, arco, caña, balde, antorcha), mano vacía |
| Criatura | lazo/vínculo, hambre de montura, cansancio, montar, seguir/quedarse |
| Radar y mapa | fogata, aldea, compañero, criatura salvaje, peligro, punto marcado |
| Tutoriales y avisos | mouse (clic izq./der., rueda), tecla, aviso, logro (estrella), día/noche |
| Estados | frío, mojado, envenenado, descansado (reaparición en la fogata) |

## 6. Pruebas

`test/core/ui/hud_icon_sdf_test.dart`:
- las primitivas dan la distancia correcta en puntos conocidos;
- cada ícono deja libre el borde de su caja y cubre entre el 25 % y el
  80 % de ella;
- dos siluetas no comparten más del 90 % de lo que cubren entre las dos;
- relleno, contorno, halo y vacío salen del mismo campo en los puntos
  esperados del corazón.
