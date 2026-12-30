# Spec: Hierba interactiva

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo).

Código previsto: `src/Features/Vegetation/{domain,data,presentation}/`,
`assets/materials/grass.gdshader`.

## 1. Objetivo

Hierba viva que se mueve con el viento y **reacciona**: se aparta al
caminar, se aplasta al aterrizar y se agita con el viento de las alas al
pasar volando bajo. La referencia del dueño es la hierba de los Zelda
recientes. La de este juego será propia, con el estilo facetado del
terreno.

## 2. Forma y reparto

- Briznas o matas de pocos triángulos (3–5), facetadas, con el color del
  bioma (más clara en la punta).
- En todos los biomas de pasto, cada uno con su densidad y alto: prado
  tupido y alto; pastizal seco y pantano algo menos; tundra rala y baja;
  colinas y bosques poca. Nada en playa, roca, nieve, mesetas ni bajo el
  agua, ni en lo empinado. Más tupida donde hay humedad.
- Se dibujan **solo cerca** (≤ 40 u) con instancing por trozos de
  terreno; más lejos, el color del terreno simula la hierba. La densidad
  baja con la distancia, sin un corte visible.
- Determinista por semilla (la misma mata en el mismo lugar para todos).

## 3. Movimiento (en el shader de vértices)

- **Viento**: ondas que recorren el prado (ráfagas visibles a lo lejos)
  más un temblor fino.
- **Jugador**: el shader recibe la posición del viajero y su velocidad;
  la hierba se dobla alejándose de él y se recupera con resorte (~1 s).
- **Alas**: volando bajo (< 3 u), el aire de las alas aplasta la hierba
  bajo el viajero en un círculo y la hace ondear.
- **Rastro**: por donde pasó el viajero la hierba queda doblada y se
  levanta sola en ~1,2 s (los últimos 8 puntos por donde pasó tocándola).

## 4. Interacción futura

Cortar hierba y recolectar (supervivencia), flores y bichitos que salen
al pasar. Fuera de este spec.

## 5. Rendimiento

2,5 ms de GPU junto con los árboles. Instancing, sin sombras propias en
cada brizna (solo las recibe), y menos densidad si baja de 60 FPS.

## 6. Decisiones del dueño

1. Hierba alta (hasta la cintura del viajero), como en la referencia.
2. Flores mezcladas desde el inicio, pocas.

## 7. Implementado (2026-12-03)

- `vegetation/data/GrassPatchBuilder.cs`: un trozo por parche fino
  del terreno (nivel máximo, ~15 u), sobre **la misma rejilla** que el
  terreno: cada mata se apoya en el triángulo que se dibuja. Hasta 80
  matas/u² (un manto; la humedad la sube de 70 % a 100 %; tundra 0,85);
  cada mata son 6 briznas delgadas de un triángulo en abanico (0,09–0,19 u
  de alto por mata; cada brizna con su alto ×0,65–1,25, medio ancho
  0,009–0,016 u e inclinación al azar, fijos por hash),
  base del tono del suelo y punta clara y amarillenta. Flores (3,5 % de las matas):
  blancas, amarillas, rosas y lilas. Semilla propia por parche, estable
  entre ejecuciones.
- Manchas de 2–6 u: zonas hasta 30 % más altas y algo más claras y
  amarillentas, otras bajas y más verdes (el prado no es parejo).
- `grass.gdshader`: **brisa sutil y continua** (decisión del dueño, 2026-12-03:
  nada de ráfagas que van y vienen; los vientos fuertes, con el clima).
  Olas anchas y suaves que corren a favor del viento, **el mismo que lleva
  las nubes** (`CloudField.wind`), que aclaran un poco las puntas; sopla
  hasta 1,75× más en lo alto (de 5 a 120 u sobre el radio) + temblor; el
  viajero la aparta (radio ~0,35 u); volando a < 3 u el aire de las alas
  la aplasta y la hace ondear (radio ~1,8 u). Se ilumina con el "arriba"
  del suelo (manto parejo, como BotW) y el relleno azul de las sombras.
  Desaparece de a poco por rango: las de rango < 0,2 llegan a ~77 u;
  las demás se van entre 34 y 12 u. De lejos las puntas se apagan al
  tono del suelo (sin velo blanco).
- `GrassRenderer`: dos versiones por parche: **cercana** (todas las
  matas, < 46 u) y **lejana** (solo rango < 0,2, < 96 u). No espera al terreno: busca sus propios parches (un
  `TerrainLod` propio) y además prepara la hierba donde estará el viajero
  en 1,2 s (al caer en picada ya está hecha al llegar). Revisa cada 0,1 s,
  8 trozos por tanda en un isolate; mientras falta una versión deja la
  otra (sin huecos). Guarda hasta 72 cercanos y 190 lejanos.
  Con la cámara a más de 14 u sobre el suelo no pone la versión lejana
  (desde arriba es solo granulado y bajaba a 48 FPS en picada); a más de
  40 u, ninguna (salvo la que prepara donde vas a llegar).
- `vegetation/domain/GrassTrail.cs`: el rastro (`trail0..7` del
  shader); se anota al caminar o volar a < 0,15 u, cada 0,12 u, y se
  levanta con fuerza (1 − edad)².
- Medido: 59–61 FPS en release sobre un prado.

## Look de pradera pintada (2026-12-03)

- Colores más verdes y saturados: prado (0,12; 0,42; 0,05), pastizal seco
  (0,24; 0,42; 0,08), tundra (0,17; 0,33; 0,12), colinas (0,13; 0,26; 0,07).
- Base de cada brizna al 82 % del color (profundidad) y punta clara
  verde-amarilla.
- Cada brizna lleva su normal inclinada hacia donde se dobla; el material
  mezcla 65 % de esa normal con el "arriba" del suelo: las que se inclinan
  hacia el sol brillan y las otras quedan en sombra, y el prado se ve en
  mechones de luz y sombra.
- El cálculo de qué parches hacen falta guarda la altura de cada parche
  (antes recalculaba cientos de alturas cada 0,1 s en el hilo principal).
- **Manto pintado** en el terreno (`terrain.gdshader`, `Carpet`): donde el
  suelo es verde, un ruido de dos escalas oscurece el color entre 62 % y
  108 % (mechones claros y oscuros), y se apaga con la distancia.
- **Precarga**: al cargar el mundo se arma la hierba alrededor del
  viajero antes de mostrarlo (antes aparecía pelado unos segundos).

## Sin parpadeo (2026-12-03)

- Los cortes por altura de la cámara tienen **margen** (histéresis): la
  hierba lejana se quita sobre 18 u y vuelve bajo 15; toda la hierba se
  quita sobre 40 y vuelve bajo 36. Antes era un solo umbral (14 y 40) y,
  volando cerca, se prendía y apagaba sin parar.
- Antes de quitarla, el shader ya la desvaneció: `far_fade` (de 10 a
  15 u de altura) acorta el alcance de la lejana y `near_fade` (de 28 a
  36) el de toda. Nunca aparece ni desaparece de golpe.
- Los parches "predichos" (hacia donde vas) solo se piden si la hierba
  cercana está prendida, y un parche nunca se muestra en sus dos
  versiones a la vez.
- Color: base más oscura y verde azulada, punta cálida (amarillo verdoso)
  y menos luz de relleno: mechones de luz y sombra más marcados.

## Sin popping (2026-12-03, tercera pasada)

El dueño vio un salto muy fuerte del césped al moverse. Causas y arreglo:

- Las matas de rango < 0,2 eran 1,8× más anchas **solo en la versión
  lejana**: al cambiar un parche de lejano a cercano cambiaban de ancho
  de golpe. Ahora son 1,5× más anchas **en las dos versiones**
  (`grassFarRank`, `grassFarWidth` en `GrassPatchBuilder.cs`).
- Un parche (~15 u) tiene matas hasta ~10 u más cerca que su centro: con
  el borde de la versión cercana a 40 u y el desvanecido a 34 u, matas
  todavía visibles aparecían o se iban con el parche. Ahora los bordes
  van más allá de los desvanecidos: cercana < 46 u (se desvanece a 34),
  lejana < 96 u (se desvanece a 80). Los parches finos del `TerrainLod`
  de la hierba llegan a ~115 u (`splitFactor` 8).

## Pasto largo y peinado (2026-12-03, referencia del dueño)

- 4 briznas por mata, **largas** (0,13–0,27 u × bioma) y **curvas** (dos
  tramos: base, medio a 60 % del alto, punta que cae hacia adelante 35–
  75 % del alto). 72 matas por u².
- **Peinadas por el viento** (el mismo de las nubes): cada brizna mira
  75 % hacia el viento y 45 % hacia su lado al azar. Se ve una alfombra
  inclinada, no matas en estrella.
- **Verde lima**: prado (0,27; 0,56; 0,05), pastizal (0,4; 0,55; 0,08),
  colinas (0,2; 0,4; 0,07), tundra (0,22; 0,42; 0,12); base verde
  azulada, punta amarilla.
- **Contraluz**: mirando hacia el lado del sol (medido en el plano del
  suelo), la luz atraviesa las briznas y el prado se enciende
  (`sun_color` × cuadrado del ángulo, más en las puntas).
- Normal: 35 % la de la brizna, 65 % el "arriba" del suelo (antes 65/35:
  las briznas salían más oscuras que el suelo).

## Briznas delgadas y altas (2026-12-03, cuarta pasada)

El dueño: las briznas anchas y dobladas parecían "L" puntiagudas. Ahora:
104 matas por u², 4 briznas por mata, **delgadas** (media anchura
0,0075–0,013 u; las de rango < 0,2, 1,7× para que se lean de lejos),
**altas y variadas** (`(0,14 + 0,2·tall²)` × bioma × 0,55–1,45), casi
rectas con la punta apenas vencida (8–32 % del alto) y menos peinadas
(75 % hacia su lado, 40 % hacia el viento). Al cargar se arma solo la
primera tanda de hierba (lo más cercano); el resto llega jugando.

## Carga suave y hojas anchas (2026-12-03)

El dueño: al ir rápido la hierba no alcanzaba a cargar, bajaban los FPS
y luego aparecía de golpe; y la quería "suave", como un prado de hojas
(referencia: pasto largo de hoja, punta amarilla, peinado por el viento).

Medido antes: un parche cercano (~24 u) traía **461 mil vértices** y
tardaba **0,8 s** en armarse; se armaban de a 8 en un isolate nuevo cada
vez (`compute`) y se subían los 8 a la GPU en el mismo cuadro.

Ahora:
- **Hilos fijos** (`GrassWorkers`, 2): viven todo el juego con su propio
  muestreador, arman **de a un parche** (siempre el más cercano que
  falta, también donde vas a estar en 0,6 s y 1,2 s) y lo devuelven sin
  copiar (`TransferableTypedData`). Hasta 2 pedidos por hilo.
- **Uno por cuadro a la GPU**, el más cercano primero.
- **Crece desde el suelo**: cada parche nuevo usa por 0,7 s uno de 12
  materiales "de crecimiento" con su `appear` (de −0,25 a 1,25): salen
  primero las matas de rango bajo. Si antes estaba la versión lejana,
  solo crecen las que esa no tenía. Después vuelve al material común.
- **Armado con arreglos tipados** (no listas de `double`): 0,8 s → ~0,2 s
  por parche.
- **Hojas anchas**: 3 hojas por mata en forma de lanza (angosta en la
  base, ancha a 62 % del alto, en punta vencida), medio ancho
  0,012–0,021 u; punta más clara y amarilla. Densidad 92 matas/u².
  ~300 mil vértices por parche cercano.
- Medido en release: 60 FPS, peor cuadro 21 ms, parado en un prado.

### Segunda vuelta: tirones al volar rápido (2026-12-03)

El dueño: "todavía falla". Con un vuelo automático (`--prueba-vuelo`:
nivel de alas 5, rápido, a 2–4 u del suelo, girando sobre el prado
inicial) y un registro por segundo se vio:
- **Subir un parche a la GPU costaba 8–12 ms del hilo principal** en un
  solo cuadro (con lo demás, cuadros de 33 ms). El motor guardaba una
  copia de todo en memoria (`retainCpuData`) y recorría los vértices para
  la caja. Ahora: `MeshGeometry.fromArrays` sin copia, con la caja ya
  calculada en el hilo de la hierba, y **cada parche cercano llega en 4
  pedazos** (cuadrantes) que se suben de a uno por cuadro; el parche se
  muestra cuando están todos. Subida máxima medida: **2,4 ms**.
- Los parches que salían del alcance y volvían **volvían a crecer**: se
  veía pasto "cargando" todo el tiempo. Ahora crece solo la primera vez
  que se muestra un parche recién hecho.
- Medido en release (77 s de vuelo): **60,5 FPS de media, 0 huecos** a
  menos de 30 u; los tirones de >30 ms que quedan (~1 cada 10 s) también
  salen con la hierba invisible: no son de la hierba.

### Tercera vuelta: pinceladas y sin cuentas de más (2026-12-04)

El dueño: las hojas anchas con la punta doblada no le gustan; quiere
briznas **delgadas como pinceladas**, de la misma altura, apenas
vencidas por su peso. Y al llegar volando a una isla notaba un
micro-tirón (60 → 57).
- **Brizna = un triángulo** (3 vértices, 2 caras): medio ancho en la base
  0,0055–0,009 u, en punta, casi derecha (inclinación 6–22 % del alto
  hacia el lado peinado). 4 por mata. Antes: hojas de 5 vértices y 6
  triángulos con la punta doblada. ~20 % menos vértices y la mitad de
  triángulos por brizna.
- **Interacción solo donde hay alguien**: el shader recibe `interact`
  (centro y radio que cubren al viajero, su rastro y el aire de las
  alas). Fuera de esa zona no calcula empujón, rastro ni alas; antes lo
  hacía cada vértice de todo el prado. No hay física de colisión: todo
  es dibujo. Con varios jugadores, una zona por cada uno.

### Cuarta vuelta: inclinadas y sin base gorda (2026-12-04)

El dueño: mejor más delgadas, pero **muy rectas**; deben ir un poco
inclinadas. Y la base "de donde salen 3" se nota gorda. Referencia:
prado dorado y tupido al sol, con florecitas (estilo BotW).
- **Inclinación** 28–60 % del alto, sobre todo hacia el lado del viento
  (dirección = 0,45 hacia afuera + 0,75 peinada): el prado se ve
  peinado, como la referencia. Antes 6–22 %.
- **Cada brizna nace en su propio punto**, a 1,2–5,2 cm del centro de la
  mata (antes 0,6–2,1 cm: las 4 salían casi del mismo sitio y la base se
  leía como un bulto). Medio ancho en la base 0,0045–0,0075 u.
- **Color**: base más oscura, del tono del suelo (se pierde en él), y
  punta dorada (`c + (0,46; 0,34; 0,02)·(0,65 + 0,35·mancha)`).
- Densidad: se probó 112 matas/u², pero volando bajo daba cuadros de
  33–50 ms. Queda en **92**.
- Falta para la referencia: el **suelo** del prado sigue verde saturado y
  domina la imagen; el tono dorado pasa por cambiar el color del terreno
  (decisión global de estilo, ver `lighting.md`).
- **Flores**: 7 % de las matas (antes 3,5 %), más chicas (radio 1,4 cm).

### Bordes de la vista y flores (2026-12-04)

- El pasto **aparecía y desaparecía en el borde de la vista** al girar:
  la caja de cada parche se medía sin lo que el shader mueve las briznas
  (viento, empujón, alas), y el motor recortaba parches que aún se veían.
  Ahora la caja lleva **0,3 u de margen**.
- **Flores**: con la cámara baja se veían como rombos planos de color.
  Ahora son chiquitas (radio 1 cm), de 5 pétalos en copa (levantados
  0,5 cm) y con centro amarillo en las blancas. 5 % de las matas.
