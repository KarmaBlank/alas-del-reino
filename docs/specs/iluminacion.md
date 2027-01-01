# Spec: Luz estilo BotW / Europa — «la iluminación lo es todo»

**Estado: Borrador** (2026-12-15, encargo «Luz y rendimiento»). Pasa a
Aprobado cuando el dueño vea las fotos antes/después.

Pedido del dueño: una luz como la de *Breath of the Wild* y la de los
indies de estilo Ghibli (*Europa*). Le gusta cómo se ve hoy: se **suma**
luz, no se cambia el estilo (cel, acuarela, facetas). Base: `lighting.md`
(sol, cel, dos hemisferios, sombras de nubes, neblina que baja con la
altura); esta spec dice qué se reforzó y qué se arregló, con su fórmula y
su costo.

## 1. Luz común y derivadas

### 1.1 Un solo bloque de luz común

El motor solo deja `#include` de sus propios GLSL en los `.fmat`. La luz
común vive en `tool/luz_comun.glsl` y `dart run tool/luz_comun.dart` la
copia entre las marcas `// luz_comun:inicio` y `// luz_comun:fin` de:

- `terrain.gdshader`, `grass.gdshader`, `grass_tiles.gdshader`, `foliage.gdshader` y
  `scenery.gdshader` (rocas y árboles; la luz de las hojas de plano, `g_card`,
  queda como la dejó Árboles).
- `impostor.gdshader` lo lleva Árboles.

`pruebas/LuzComunTest.cs` falla si un material quedó con una copia
vieja.

| Función | Qué hace |
|---|---|
| `LcHemi(n, up, cielo, rebote)` | §2, ambiente de dos hemisferios |
| `LcVeil(cielo, lum)` | §2, velo de la sombra del color del cielo |
| `LcThrough(al_píxel, sol)` | §4, cuánta luz atraviesa con el sol detrás |
| `LcLime(color_sol)` | §4, la luz que atraviesa, lima |
| `LcTerminator(n·sol)` | §1.2, el borde de pigmento sin derivadas |
| `LcTemperature(…)` | §5b, contraste cálido / frío |
| `LcContact(h, alcance)` | §5c, el pie oscurecido |
| `LcGrade(c)` | §5d, gradación final |

### 1.2 Derivadas (`dFdx`, `dFdy`, `fwidth`)

- **Medido** (2026-12-15, diagnóstico que pintaba de magenta los píxeles
  sin derivada): en el terreno `cross(dFdx(v), dFdy(v))` **no** da 0. La
  normal de faceta funciona porque se calcula antes de cualquier
  `discard`.
- En GLSL las derivadas quedan **indefinidas después de un `discard` o
  dentro de un flujo que no es parejo entre píxeles vecinos**, y este
  driver (ANGLE) devuelve 0. Pasa en:
  - el borde de pigmento de la acuarela: `fwidth(sun_face)` o
    `fwidth(lit)` en `Composite`, que corre después de los descartes y de
    las luces. Estaba muerto en todos los materiales con cel;
  - `scenery.gdshader`: `fwidth(leaf_uv)` y la normal de faceta, después del
    `discard` del fundido;
  - `impostor.gdshader`: `dFdx(uv0)`, después del `discard` del fundido.
- **Regla**: una derivada se calcula en la primera línea de `Surface`,
  antes de todo `discard` y de todo `if`. Si el valor depende de la luz,
  se reemplaza por una cuenta directa.
- **Arreglo del borde de pigmento**: `LcTerminator(n·sol) =
  1 − smoothstep(0, 0,18, |n·sol|)`, con `n·sol` guardado en `Surface`
  (`g_ndl`). Es la franja donde la cara pasa de mirar al sol a darle la
  espalda. En el pasto va a la mitad, como antes.
- Pendiente (Árboles): subir las derivadas de `scenery` e `impostor` al
  principio de `Surface`.

## 2. Ambiente de dos hemisferios: la sombra no es gris

- `ambiente = mix(rebote, cielo, smoothstep(0,15, 1, (n·arriba)·0,5 + 0,5))`.
  - Arriba: `fill_color` (el cielo, que se entibia en la hora dorada).
  - Abajo y de lado: `bounce_color` (verde-ocre teñido del sol).
  - Antes el corte empezaba en 0,2; ahora en 0,15: un poco más de cielo
    en las laderas.
- **Velo de la sombra**: antes `vec3(0,08)` (gris neutro); ahora
  `LcVeil(cielo, 0,08)`, el color del cielo con ese mismo brillo. Una
  roca en sombra queda gris azulada, no gris.
- **Más luz en la sombra**:

  | Material | Antes | Ahora |
  |---|---|---|
  | Terreno y escenario | `ambiente · (0,46 − 0,32·sol)` | `ambiente · (0,62 − 0,40·sol)` |
  | Follaje | `0,42 − 0,28·sol`, velo 0,05 gris | `0,58 − 0,36·sol`, velo 0,06 de cielo |
  | Pasto (manto) | `0,34 + 0,15·nube` | `0,50 + 0,15·nube` |

- Costo: GPU ≈ 0, las mismas cuentas con otros números. CPU 0.

## 3. Neblina: dorada hacia el sol, azulada del otro lado

La neblina del motor es un color plano más un brillo hacia el sol:
`color += color_sol · (cos θ)^e · fuerza`. Sin tocar el motor:

- **Color base más azul**: el turquesa de la perspectiva aérea pasa de
  (0,5; 0,78; 0,55) a (0,46; 0,74; 0,66). Del lado contrario al sol la
  neblina queda azulada.
- **Brillo dorado más fuerte y más ancho**:
  - fuerza 0,28 → 0,34 (+ 0,3 en la hora dorada, como antes);
  - exponente 8 → 3 (`WorldGame.sunScatterExponent`). A 60° del sol,
    antes 0,4 %, ahora 12,5 %: el aire dorado abarca medio cielo.
- **A la sombra de un titán del cielo**, la fuerza baja con esa sombra
  donde está la cámara (`WorldGame.titanShade`, hasta 0): el aire de
  delante no recibe sol y el titán no se lava de gris a contraluz
  (`colosales.md` §12.3).
- Las capas por distancia y altura ya existen (`lighting.md`, «Neblina que
  baja con la altura»): el valle lejano se funde y lo alto se aclara.
- Costo: CPU < 0,01 ms (un número por cuadro). GPU 0 (la misma niebla
  del motor).

## 4. Contraluz y brillo de borde

- **Pasto**: ya se encendía mirando hacia el sol (`glow`, medido en el
  plano del suelo). Ahora la luz que atraviesa sale lima
  (`LcLime = color_sol · (0,85; 1; 0,42)`) y con fuerza 1,0 (antes 0,9 y
  del color del sol).
- **Hojas (follaje)**: antes `(cos θ)⁴ · 0,8` del color del sol; ahora
  `LcThrough = (cos θ)³` (más ancho) · `LcLime` · 1,0.
- **Brillo de borde**: ya existe en terreno, follaje y roble
  (`cel_rim`, más fuerte mirando hacia el sol). Sin cambios.
- Costo: GPU ≈ 0 (una potencia menos).

## 5. Sombras de nubes

Ya existen (`lighting.md`, «Sombras de las nubes» y «Una sola sombra de
nubes»), y en esta pasada no se tocan:

- miran la misma capa y el mismo ruido que las nubes del cielo
  (`cloud_scale`): son del tamaño de las nubes;
- corren con el viento (`cloud_wind · time`);
- el borde es suave (`0,03 + cel_soft · 8,5` ≈ 0,37);
- debajo, el sol baja y el color se rellena de azul.

## 5b. Contraste cálido / frío (capa 1, 2026-12-15)

Lo que más cambia la imagen. En el `Composite` de terreno, escenario,
follaje y pasto, después de sumar la luz:

`color += directa · (0,16; 0,08; −0,02) + albedo · cielo · 0,28 · (1 − sol)`

(`LcTemperature`):

- **Lo que da el sol**, un 8–16 % más fuerte y más cálido (rojo y verde
  arriba, azul apenas abajo): dorado.
- **La sombra** (proyectada y del lado oscuro): se levanta con el color
  del cielo sobre el propio. Queda azul verdosa, nunca apagada, y no baja
  de `0,28 · albedo · cielo`. Se ve la forma de la sombra, pero clara.
- En la cueva no actúa (`open = 1 − cave_amount` en el terreno).
- Costo: una suma y dos productos por píxel en cinco materiales;
  GPU ≈ 0 (bajo el ruido de la medición).
- Fotos: `luz/capa1/pradera/superficie_dia_antes.png` y
  `luz/capa1/bosque/bosque_pinos.png` contra `luz/antes/…`.

## 5c. Contacto con el suelo (capa 3, 2026-12-15)

- En `scenery.gdshader` (árboles, rocas, matas), un varying `base_h`: el alto
  del vértice sobre la base de la instancia,
  `max(y_modelo, 0) · |columna Y de la transformación|`.
- `color *= LcContact(base_h, 0,9) = mix(0,62; 1; smoothstep(0, 0,9, h))`:
  el pie se oscurece hasta 38 % en el primer 0,9 u y se asienta en el
  suelo.
- No hay disco en el terreno alrededor (costaría buscar las instancias
  cercanas por píxel); queda para la fase 2 si hace falta.
- Costo: un varying y un `smoothstep` por píxel del escenario.
- Fotos: `luz/capa34/` en las notas (pradera, bosque y roble).

## 5d. Gradación final suave (capa 4, 2026-12-15)

En los cinco materiales, al final del `Composite` (color lineal, antes
de la niebla y del tono del motor), `LcGrade`:

- `l` = luminancia; `medio = smoothstep(0,03; 0,2; l) · (1 − smoothstep(0,45; 0,9; l))`;
  `verde = clamp((g − max(r, b)) / g · 2; 0; 1)`.
- Saturación de los verdes medios: `mix(l, c, 1 + 0,15 · medio · verde)`.
- Levantamiento cálido de los medios tonos: `+ (0,012; 0,007; 0) · medio`.
- El cielo, el agua y las nubes no pasan por aquí (no tienen esta luz).
- Costo: ~12 operaciones por píxel.
- Fotos: `luz/capa34/` en las notas (pradera, bosque y roble).

## 6. Fotos y medición

- Antes y después, mismo build salvo el cambio, release, calidad Alta,
  11 h:
  - la pradera: `--foto-cueva`, vista `superficie_dia_antes`;
  - el bosque: `--foto-bosque`, y con `--roble`.
- Las fotos van en las notas de la sesión, en la carpeta `luz/`.
- Costo de las capas 1 a 4 juntas (2026-12-15, `--medir`, release,
  base 4ed17a1 contra f6fc34d, alternado, cuadro total en ms):

  | corrida | p50 | p95 | p99 |
  |---|---|---|---|
  | base 1 | 17,0 | 28,8 | 38,0 |
  | luz 1 | 17,4 | 30,6 | 42,0 |
  | base 2 | 16,9 | 27,8 | 36,3 |
  | luz 2 | 20,2 | 42,2 | 63,9 |

  La primera pareja da +0,4 ms en p50 (sobre la meta de ~0,3 ms). La
  segunda está contaminada: el orquestador abrió otro juego durante la
  corrida. Falta repetir en una ventana quieta; la medición se cortó al
  cerrar el día.
- Lo que sigue (fase 2): radiografía de GPU por pase con un proxy de
  1060, presets Baja/Media/Alta y más capas (AO, rayos, gradación por
  hora), cada una con su foto y su costo, aprobada por el dueño antes de
  seguir.

## 8. Paleta del pasto (2026-12-30, decisión del dueño)

**La de la versión de Flutter, tal cual.** Se probaron dos más apagadas,
buscando los números de *Breath of the Wild*, y el dueño las descartó («se ve
muy washed out; tienen que ser colores vivos»; «que es igual como lo teníamos
antes en Flutter»).

**Referencia fija para comparar color: *El castillo vagabundo*** (Studio
Ghibli). Verdes medidos (tono, saturación y valor HSV; medianas por tercios de
brillo) en los fotogramas que publica el estudio; las imágenes no se guardan
en el repo:

| | sombra | medio | luz |
|---|---|---|---|
| Prado al sol (fotograma 9) | 74°, 50, 49 | 74°, 46, 63 | 70°, 39, 73 |
| Prado al atardecer (32) | 86°, 58, 38 | 73°, 73, 45 | 69°, 73, 51 |
| Prado con flores (37) | 86°, 59, 49 | 85°, 62, 70 | 77°, 46, 87 |
| El juego, 16:30 | 69°, 92, 71 | 69°, 91, 78 | 67°, 81, 82 |
| El juego, 11:00, nublado | 98°, 99, 39 | 91°, 97, 45 | 77°, 96, 56 |

El tono al sol coincide; el juego es más saturado que la película y así lo
quiere el dueño.

- Los colores base viven solo en `BiomePalette` (`Biome.cs`): suelo, hojas de
  pasto, mapa y tapa verde de las rocas salen de ahí.
- Gradación (`LcGrade`) +15 % a los verdes medios; lavado de la sombra ×1,4.
- Hoja: base `tono × (0,62; 0,72; 0,8)`, punta `tono + (0,46; 0,34; 0,02)`.
- La hondura (`grass_v2.md`) y las manchas de viento (`clima.md` §11.8) son
  luz, no paleta: se quedan.

## 9. Lo gris a la sombra conserva su color (2026-12-30)

La roca y la tierra peladas a la sombra reciben el relleno del cielo **y** el
tinte frío del cel: una ladera mojada y nublada salía azul marino, casi negra.
De día, lo poco saturado (< 0,2 entero, 0,64 nada) lleva el 75 % de su
sombra a un gris apenas frío, 1,7 veces más claro. Lo verde, lo iluminado, la
noche y las cuevas no cambian.

## 10. Ánimo de *El castillo vagabundo* (2026-12-30, pedido del dueño)

Comparado con los fotogramas que publica el estudio (9, 35, 37, 48 y 49 de
día; 10 y 32 al atardecer; 11 nublado). HSV, medianas del cuadro entero; las
imágenes no se guardan en el repo.

| | Película | Juego antes | Ahora |
|---|---|---|---|
| Azul del cielo de día (tono, saturación) | 196–200°, 54–82 | 200°, 43 | 201°, 59 |
| Brillo medio al atardecer | 32–45 | 71 | 63 |
| Piso del bosque | tierra ocre | gris cemento | tierra ocre y hierba dorada |

- **Tierra** (`BiomePalette.Soil`): entre el pasto y la roca de una ladera hay
  tierra. El color de acantilado es solo de la pared (pendiente 0,35 a 0,8); lo
  plano de arriba es pasto con tierra. Solo color: ni alturas ni biomas.
- **Cielo de día**: cenit (0,012; 0,2; 0,56), horizonte (0,26; 0,6; 0,8).
- **Atardecer**: cenit (0,08; 0,16; 0,42), horizonte (0,95; 0,46; 0,2); menos
  exposición, rayos y neblina dorada, sol ×0,7: contraste en vez de lavado.
- **Tormenta**: el sol baja 86 % (antes 72) y la exposición 16 %. El
  **contraluz del pasto y de las hojas** (`SkyRig.GlowColor`) se apaga con el
  cielo tapado y con el sol puesto: seguía encendido en lima.
- Costo: ninguno por cuadro (son números).
- **Las nubes no se tocaron.** Medido en la misma vista: luz 82 contra 93–97 y
  sombra 64 contra 74–87; más grises y con más grano que las de la película.
  Cambiarlas lo decide el dueño.

## 11. El prado con el sol bajo (2026-12-31)

Al atardecer el prado se llenaba de manchitas oscuras: cada ondulación que miraba apenas al
otro lado del sol se apagaba entera. Con el sol a menos de 30° sobre el suelo:

- Suelo y pasto toman la luz según la forma general del terreno, no la de cada triángulo
  (`WlGroundNormal`), y el corte entre luz y sombra se vuelve un paso gradual.
- La malla que da la sombra del suelo va 1,1 u hundida (`TerrainShade.Sink`): los bultos no
  se hacen sombra; las lomas, las montañas y los hoyos, sí.
