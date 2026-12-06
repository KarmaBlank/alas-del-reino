# Spec: Escenografía v2 — bosques frondosos con impostores

Estado: **Borrador** (2026-12-05). Fase 2 de `loop_criaturas.md` §19
(detalla §16). Al aprobarse reemplaza §2–§5 y §8 de `scenery.md`; la
colisión (§6) se conserva.

Código: `lib/features/scenery/`, `assets/materials/scenery.fmat` e
`impostor.fmat` (nuevos). Pruebas: `test/features/scenery/`.

## 1. Objetivo

Bosques frondosos de árboles altos, arte nuevo hecho **uno por uno** (el
dueño ve cada uno antes del siguiente), **nada aparece de golpe** y
**60 FPS en una GTX 1060 en Media**. Técnica de la referencia del dueño
(el short de los «árboles de imagen»): cerca el árbol de verdad, a media
distancia una malla simple, lejos un **impostor** (imagen que mira a la
cámara). Estilo Ghibli/BotW: copas como masas facetadas con el cel y la
acuarela de `foliage.fmat`; corteza y piedra pintadas como hoy.

## 2. Contenido

| Árbol | Alto (u) | Biomas |
|---|---|---|
| Árbol alto del bosque | 9–14 | bosque (dosel), pantano |
| Roble | 5–8 | prado (arboledas), colinas |
| Pino de pisos | 7–12 (enano 3–5) | bosque frío, colinas, tundra |
| Abedul | 6–9 | prado, bosque frío |
| Sauce | 5–7 | pantano, orillas |
| Gigante | 40–60 | solo punto de interés (fase 4) |

- **Arbustos**: mata redonda, mata de bayas (las de la fase 1), helecho,
  mata seca.
- **Piedras**: icosaedro subdividido + ruido + estratos + musgo según la
  normal; guijarro, roca, peñón y losa.
- **Reparto** determinista por parche: dosel en rejilla de 4,8 u,
  sotobosque de 2,4 u. Un ruido de ~300 u da bosque cerrado (0,85),
  abierto (0,45) y claros. Sin árboles bajo el agua ni en pendiente
  > 0,55. Cada objeto tiene un id = (parche, capa, celda), para talar en
  la fase 3 y para el coop.

## 3. Generación (isolate, al cargar)

6 variantes por especie desde la semilla. **Ramas** por colonización de
espacio; **copa** = unión suave de esferas en las puntas, abollada con
ruido y pasada a malla facetada con marching cubes; color por cara
(oscuro abajo y adentro). Viento: la copa entera se mece con el tronco,
igual en todos los niveles. En el mundo, cada árbol es una **instancia**
de una variante (giro, escala ±20 %, tinte).

## 4. Niveles y fundidos

| Nivel | Árbol | Desde (Media) |
|---|---|---|
| LOD0 | ramas + copa fina, ≤ 2 500 tri, sombra | 0 |
| LOD1 | tronco + copa gruesa, ≤ 250 tri, sombra hasta 150 u | 45 u |
| Impostor | 2 tri | 160 u |
| Alfombra | color de copas pintado en `terrain.fmat` | 900 u |

Alta: × 1,4 las distancias; Baja: × 0,7. Arbustos y piedras chicas: LOD0,
LOD1 y desaparecen (90–120 u); los peñones llegan a 900 u.

- **Entre niveles**: en una banda los dos se dibujan y cada píxel elige
  uno con dithering (Bayer 4 × 4 + ruido por instancia). Depende solo de
  la distancia: sin estado, nunca hueco ni doble.
- **Parches nuevos** entran con el mismo dithering en 0,5 s (arregla
  `pulido_visual.md` §1.2). Un parche solo se borra ya fuera de alcance.

## 5. Impostores

- **Qué guardan**: cada variante vista desde N × N direcciones de la
  media esfera de arriba (mapa octaédrico): color sin luz + cobertura, y
  normal + profundidad. Se **iluminan en vivo** (sol, cel, nubes, noche).
  Media: 6 × 6 vistas de 64 px, 4 variantes por especie → dos atlas de
  2048² (~32 MB). Alta 8 × 8 de 96 px; Baja 48 px.
- **Captura**: rasterizador propio en Dart, en isolates (determinista y
  con tests). El `RenderTexture` del motor entrega la imagen ya
  iluminada; queda como plan B con `linearColor`. ~1–3 s la primera vez;
  caché en disco (`%APPDATA%`) para que luego cargue en < 0,3 s.
- **Dibujo**: un `InstancedMesh` de un cuadro por bloque de 4 × 4
  parches; atributos por instancia (variante, escala, tinte, fase de
  viento, nacimiento). El vertex shader lo orienta a la cámara y elige la
  vista; el fragment descarta sin cobertura (`alpha_to_coverage`) e
  ilumina como las copas. Alta mezcla 3 vistas; Media y Baja usan la más
  cercana. Sin sombras.

Cerca (< 200 u): un `InstancedMesh` por especie, variante y nivel, con
recorte por instancia. Las instancias se arman en el isolate y se suben
en tandas (≤ 1 ms por cuadro).

## 6. Presupuesto

- **GPU** (1060, Media): escenografía ≤ **1,15 ms** dentro de las 2,5 ms
  de «hierba y árboles» (LOD0/1 0,45 · sombras 0,25 · impostores 0,25 ·
  arbustos y piedras 0,15 · alfombra 0,05).
- **CPU** hilo principal: ≤ 0,3 ms por cuadro de media, ≤ 1 ms al subir
  instancias; dibujos de escenografía **≤ los de hoy** (columna `draws`
  de `--medir`).
- **Medición**: escenario nuevo «bosque frondoso» en `--medir` (vuelo
  bajo 40 s + 20 s a pie). p95 ≤ 17,5 ms y la 1060 estimada en 60 con
  Media.

## 7. Pruebas

Determinismo; densidad (bosque cerrado ≥ 0,03 árboles/u², claros 0);
nada bajo el agua; caras antihorarias; copa cerrada y bajo el tope de
triángulos; ramas conexas y que se afinan; impostor con cobertura en
todas las vistas y normales hacia la vista; pesos del fundido que suman
1; formas de colisión alrededor del tronco.

## 8. Orden

1. Base (instancias, fundidos) con las **piedras** nuevas → 2. **Roble**
→ 3. **Impostores** → 4. **Árbol alto** + bosque frondoso + medición →
5. Pino → 6. Abedul y sauce → 7. Arbustos → 8. Alfombra. Las especies aún
no rehechas siguen con el arte de hoy.

## 9. Preguntas al dueño (recomendación)

1. ¿Dosel de 9–14 u (hoy 2,2–6)? **Sí.**
2. ¿Borde de hojas sueltas en la copa de cerca? **Probar sin él primero.**
3. ¿Caché de impostores en disco (~30 MB)? **Sí.**
4. ¿Una vitrina (`--vitrina roble`) para mostrarte cada especie, abierta
   solo cuando me digas? **Sí.**
