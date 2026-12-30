# Iconografía del HUD

Estado: **Aprobado** (2026-12-16) los 5 íconos y su cableado (§4); el
rayo de bordes rectos (§3.3) espera el visto bueno del dueño.
El resto del HUD (§5) sigue en Borrador. Pedido del dueño el
2026-12-16: «empieza a agregar iconografía a todo: icono de hambre,
armadura, complemento, vida, estamina».

Sigue a `ui.md` (sistema «Cuaderno de viaje»): tokens de
`UiTokens.cs`, regla R5 (nunca solo color) y R1 (nada de colores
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
  (`src/Core/Ui/HudIconSdf.cs`, Dart puro). Lo único que se elige son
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
- **I6. Colores de estado** (los de las barras de `CombatHud.cs`;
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
- **Estamina:** rayo clásico de bordes rectos, `redondeo(polygon(P), 0,5)`.
  El dueño pidió (2026-12-16) que arriba no fuera curvo sino un corte
  recto, como el borde de arriba del escudo; las cápsulas que se
  afinaban quedaron descartadas.
  - **Polígono** (`sdPolygon`, exacto): la distancia al lado más
    cercano, `min |w − e·clamp(w·e/e·e, 0, 1)|`, con w = p − Vⱼ y
    e = Vᵢ − Vⱼ. El signo sale del número de cruces de una semirrecta
    horizontal.
  - **Los 7 vértices** salen de 9 parámetros: arriba t = 9, ancho
    a = 8, izquierda l = −2,2, pendiente de los flancos k = cot 63° ≈
    0,51, escalón derecho en y = 1,2, escalón izquierdo en y = −0,6,
    salto j = 5,2, punta en (−4; −8,8). Con ancho 6,4 y salto 4,6 se
    veía flaco a 16 px y no se leía el corte de arriba. Son:
    - V₁ = (l, t) y V₂ = (l + a, t): el corte recto;
    - V₃ = (l + a − k·(t − 1,2), 1,2) y V₄ = V₃ + (j, 0): el escalón
      derecho;
    - V₅ = la punta;
    - V₆ = V₇ + (j, 0) y V₇ = (l − k·(t + 0,6), −0,6): el escalón
      izquierdo.
  - **El redondeo 0,5** apenas gasta las esquinas: la punta sigue
    aguda a 16 px.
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

- **Maná** (gota, agregada el 2026-12-16 a pedido: el hueco sin ícono
  se notaba): `redondeo(circle((0; −2,6), 6,4) ∪ polygon(cuña), 0,4)`.
  La cuña va de la punta T = (0; 8,6) a los dos puntos de tangencia y
  cierra en el centro. Con l = 8,6 + 2,6 = 11,2 y sen α = 6,4/l, los
  puntos de tangencia están a l·cos α de la punta, girados ±α del eje:
  (±l·cos α·sen α, 8,6 − l·cos²α). Color #4A9BF0.

### 3.4 Objetos de la mochila (2026-12-28, pedido del dueño)

33 objetos no tenían dibujo y mostraban su inicial. Salen del mismo
sistema (`inventory/domain/ItemIconSdf.cs`), sin halo porque van
sobre papel, y se rasterizan una vez a 64 px en otro isolate al armar el
atlas. Fuente de verdad: los parámetros en ese archivo. Formas nuevas:

- **Caja** `box(c, a, b)` y **hoja** `leaf(A, B, w)`: intersección de dos
  círculos de radio r = (h² + w²)/(2w), con h = |AB|/2, que pasan por A
  y B. De ella salen plumas, orejas, brotes y el ojo.
- **Chaleco** (las tres armaduras) = `redondeo(box((0; −0,6), 6,9, 8),
  1,6) − circle((0; 10,4), 4) − circle((±11,4; 2,6), 4,6)`. Corteza:
  cuatro vetas; cuero: costura y cinturón; escamas: arcos de paso 4,6 en
  filas cada 3,6 corridas media escama.
- **Manto** = trapecio ∪ tres hojas. **Colmillo** = `circle((−0,8; 3,2),
  8,4) − circle((−3,6; 6,6), 8)`, cortado en y = 3,2.
- **Montón** (tierra, arena, nieve, barro, arcilla): tres círculos sobre
  un piso recto; cambia el color. **Bolsa** (cemento, harina): caja ∪
  cuello. **Bloques** (sillar, ladrillo, adobe): cajas redondeadas.
- **Cabeza** de animal de frente: elipse, orejas en hoja, hocico y dos
  puntos por ojo; cambian colores, orejas y cuernos (cápsulas que se
  afinan). La gallina va de perfil.
- Las líneas finas son segmentos con distancia + 0,35 (contorno de 1,0).

Hoja: `docs/art/iconos/objetos.png`. Un test pide que ningún objeto
quede sin dibujo.

**En duda (dueño, 2026-12-28):** «estás creando dibujos como tal». Es
cierto: son fórmulas, pero qué figura va y dónde se eligió a mano.
Alternativa propuesta, sin aprobar: que el ícono sea el **modelo 3D del
objeto**, siempre con el mismo ángulo y la misma luz. De 202 objetos, 43
tienen modelo; faltan 159 (82 materiales, 55 comidas y 22 herramientas y
equipo).

## 4. Hoja para aprobar

`docs/art/iconos/hud_iconos.png`: lado a lado, la versión anterior
(Path a mano, rechazada) y la nueva por SDF. Van a 96, 24, 20 y 16 px, y
a 16 px ampliado ×3 para ver cada píxel, a color y en papel, sobre papel,
cielo, bosque y noche.

![](../art/iconos/hud_iconos.png)

El rayo de bordes rectos, al lado del anterior y del escudo:
`docs/art/iconos/hud_rayo.png`.

![](../art/iconos/hud_rayo.png)

### 4.1 En el HUD

- **Imágenes:** `rasterHudIcon(icon, size)` da RGBA premultiplicado.
  `HudIconImages` (`src/Core/Ui/HudIconImage.cs`) lo convierte una
  vez por (ícono, px físicos, variante) con `decodeImageFromPixels` y lo
  guarda. Nada se calcula por cuadro; al quedar lista una imagen, avisa
  para repintar.
- **Barras** (`combate.md` §4.1.1): cada barra lleva su ícono de 18 px
  (× escala) en una columna de 22 px a su izquierda. A 16 px el rayo
  perdía el corte de arriba. Los íconos son:
  - corazón con la vida;
  - rayo con la estamina;
  - gota con el maná;
  - presa con la saciedad.
  El ícono toma la misma opacidad que su barra: se desvanece y late con
  ella.
- **Casillas de equipo** (`combate.md` §6): vacía y llena se distinguen
  de un vistazo. Antes las dos tenían el mismo fondo de papel y borde, y
  el dueño creía tener puesta la armadura con la casilla vacía
  (2026-12-16).
  - **Vacía:** sin fondo, solo un borde tenue (`inkFaint`, 0,8 px). La
    armadura y el complemento muestran su ícono en variante papel, de
    22 px; la mano, su inicial. Los dos van al 30 % de opacidad. El
    tooltip dice «Armadura: vacía. Equípala en Esc → Equipo» (igual con
    Mano y Complemento).
  - **Llena:** papel sólido (`paperSolid`), el objeto a color (28 px),
    borde de tinta (`inkSoft`, 1,2 px) y un punto de oro de 6 px arriba a
    la derecha. El tooltip es el nombre de la casilla.

  ![](../art/hud/casillas_equipo.png)
- **Tokens:** los colores son `UiColors.statHp`, `statStamina`,
  `statMana`, `statFood`, `statArmor`, `statTrinket` y `statGem`.
  `HudIconPalette` (Dart puro) repite los valores y un test verifica que
  coincidan.

## 5. Después (propuesta, a aprobar)

| Pieza | Íconos |
|---|---|
| Barra rápida (hotbar) | herramientas por tipo (hacha, pico, arco, caña, balde, antorcha), mano vacía |
| Criatura | lazo/vínculo, hambre de montura, cansancio, montar, seguir/quedarse |
| Radar y mapa | fogata, aldea, compañero, criatura salvaje, peligro, punto marcado |
| Tutoriales y avisos | mouse (clic izq./der., rueda), tecla, aviso, logro (estrella), día/noche |
| Estados | frío, mojado, envenenado, descansado (reaparición en la fogata) |

## 6. Pruebas

`pruebas/Core/Ui/HudIconSdfTest.cs`:
- las primitivas dan la distancia correcta en puntos conocidos;
- cada ícono deja libre el borde de su caja y cubre entre el 25 % y el
  80 % de ella;
- dos siluetas no comparten más del 90 % de lo que cubren entre las dos;
- relleno, contorno, halo y vacío salen del mismo campo en los puntos
  esperados del corazón;
- el rayo tiene arriba un corte recto horizontal (V₁ y V₂ a la misma
  altura) y la punta abajo de todo;
- los tokens `UiColors.stat*` coinciden con `HudIconPalette`;
- las barras llevan su ícono (vida, estamina, maná).

## Ícono del juego (2026-12-30, pedido del dueño)

Sale entero de una fórmula, sin nada dibujado: `python tools/icono.py` escribe
`assets/icono.png` e `instalador/icono.ico` (16 a 256 px).

- **El planeta es un mundo del juego**: `Pruebas.exe --icono
  tools/icono_planeta.txt <semilla> <giro>` guarda lo que da `TerrainSampler`
  visto de frente (hoy, semilla 3 y giro 180°). Con más de 46 % de tierra
  cerca, la puntada es de tierra y toma su color; si no, de mar.
- **Tejido**: dos familias de hilos cruzadas a 24° que pasan una sobre otra
  por turnos (`cos(π·v)`); se ve la que queda arriba.
- **Los hilos de oro** usan la onda de la pantalla de carga
  (`LoomAnimation.Y`, 2,1 vueltas): el telar que teje el mundo.
- Más chico, menos hilos y más gruesos (23 a 256 px, 5 a 16 px).
