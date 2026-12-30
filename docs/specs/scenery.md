# Spec: Rocas y árboles (escenografía)

Estado: **Aprobado** (2026-12-03; el dueño pidió "el manto" con rocas y
pinos de su imagen de referencia).

> En revisión: [scenery_v2.md](scenery_v2.md) (Borrador) reemplaza §2–§5
> y §8 cuando se apruebe.

Código: `src/Features/Scenery/{data,presentation}/`, reutiliza
`assets/materials/terrain.gdshader`. Pruebas:
`pruebas/Features/Scenery/scenery_test.dart`.

## 1. Objetivo

Que la pradera tenga lo que tiene la referencia: **rocas grandes
redondeadas** sueltas, **pinos** y **arbustos/árboles de copa redonda**,
con la misma luz, sombras de nubes y colores que el terreno (todo se ve
del mismo mundo, como pintado a la acuarela).

## 2. Reparto (determinista por semilla)

- Rejilla de 24 × 24 celdas por parche; cada celda tira una semilla
  propia (`_seedFor`) y decide si pone algo: mismo mundo en cualquier
  máquina.
- Probabilidad de árbol por bioma: bosque 0,55 · bosque frío 0,5 ·
  pantano 0,12 · colinas 0,05 · prado 0,035 · tundra 0,02 · pastizal
  0,02. Un ruido de bosquecillos agrupa los árboles del prado en manchas.
- Rocas sobre todo en colinas (0,09) y roca (0,07); sueltas en el prado.
- Nada bajo el agua; no hay árboles en pendientes > 0,55.

## 3. Formas

- **Pino**: esbelto (2,6–3,5 × escala), tronco + **5 pisos** de ramas,
  cada uno con la falda caída y el borde **en puntas** (12 lados, una
  punta sí y una no), algo distinto entre pisos. Verde azulado oscuro,
  puntas más claras. Las normales salen del eje del árbol: se sombrea como
  un solo volumen suave. Debajo de cada piso, un disco oscuro que mira
  hacia abajo. Lejos: un solo cono de 6 lados.
- **Árbol de copa**: tronco y una copa de 5–7 racimos abultados; las
  normales de todos salen del centro de la copa (una sola nube de hojas,
  oscura abajo y clara arriba). Lejos: un racimo.
- **Roca**: bola deformada (octaesfera subdividida 1–2 veces), aplastada,
  gris cálido (0,42; 0,41; 0,37) × tono, **musgo verde arriba** y más
  oscura abajo (se asienta en el suelo, no flota).
- **Orientación**: todas las caras van en sentido antihorario visto desde
  afuera, como el terreno (la prueba lo revisa). Un marco local espejado
  dejaba rocas y copas al revés: se veía su interior.

## 4. Cómo se dibujan

- Parches de ~77 u (dos niveles más gruesos que los finos del terreno),
  armados en un isolate.
- **Cerca** (< 230 u): versión completa, proyecta sombras.
- **Lejos** (< 620 u): pocos triángulos, sin sombras.
- Mientras falta la versión que toca, se muestra la otra: nunca un hueco.
- Material del terreno con `facet` 0,3 (redondeado, no facetado).

## 5. Rendimiento

Dentro de las 2,5 ms de "hierba y árboles". Medido (release, ventana
maximizada, volando sobre el prado): 60 FPS, peor cuadro 17–22 ms.
Revisa cada 0,3 s, 4 parches por tanda, caché de 40 cerca / 260 lejos.

## 6. Colisión (implementado 2026-12-03)

- La versión cercana de cada parche trae, armadas en el mismo isolate, sus
  **formas sólidas**: cápsulas a lo largo del "arriba" (tronco y cuerpo
  de ramas del pino, algo más angosto que lo visible; tronco del frondoso)
  y elipsoides (copa del frondoso, rocas). 9 números por forma.
- `SceneryObstacles` (dominio) las guarda por parche; la escenografía las
  agrega al cargar lo cercano y las quita al olvidarlo.
- La física pregunta `FlightWorld.obstaclePush(posición, radio)` (cuerpo
  de 0,15): en el suelo se resbala por el costado; en el aire te saca, y
  si es desde arriba te posas, si es de frente o de lado frena.

**Al volver, siguen sólidas** (2026-12-30, pedido del dueño): una zona que se apagaba al alejarse perdía
sus cuerpos y no los recuperaba; se atravesaban las rocas. Prueba:
`RocaCuerpoTest`.

## 7. Pendiente

- Arbustos bajos y flores.

## 8. Hacia la referencia del dueño (2026-12-03, segunda pasada)

El dueño pidió árboles con **hojas y ramas** y rocas con **relieve y
textura**, como su imagen de referencia. Reemplaza lo dicho en §3 para la
versión cercana:

- **Follaje con tarjetas** (`assets/materials/foliage.gdshader`): cada tarjeta
  son 2 triángulos y el shader dibuja la forma y descarta el resto (sin
  texturas). Racimo de hojas anchas: 14 hojas en almendra con nervadura.
  Rama de pino: tallo y mechones de agujas en espina de pescado, con el
  borde mordido. La normal es la del volumen de la copa (sombreado suave
  de una sola masa) y hay contraluz (las hojas dejan pasar luz). Se
  mecen con el viento. Las tarjetas no proyectan sombra (cuesta mucho):
  la da el núcleo oscuro de cada copa.
- **Pino** cercano: tronco con corteza, núcleo oscuro de 3 pisos y 8
  pisos de 5–7 ramas caídas, cada una dos tarjetas cruzadas. Lejos: un
  cono.
- **Árbol frondoso**: tronco, una **rama** de corteza hacia cada uno de
  sus 13–16 racimos (3 tarjetas cruzadas cada uno) y un núcleo oscuro.
- **Arbustos** (nuevos, solo de cerca): copas chicas verde lima pegadas
  al suelo; bosque 0,1, pantano 0,06, colinas 0,045, prado 0,03…
- **Rocas en losa**: anchas y bajas (alto 0,36–0,6 del ancho), algo
  inclinadas, la cara de arriba recortada casi plana; gris azulado
  (0,25; 0,28; 0,32) con poco musgo. Las grandes con 512 caras.
- **Piedra y corteza pintadas** en `terrain.gdshader`, marcadas con el alfa
  del color (0,6 piedra, 0,3 corteza): vetas cálidas, manchas de liquen,
  grietas finas y **relieve** (bump mapping procedural); la piedra se
  sombrea con caras talladas (75 % facetada). La corteza, con vetas
  verticales.
- Alcance de lo cercano (tarjetas, formas sólidas, sombras): 150 u.

### Tercera pasada (2026-12-03)

El dueño vio "algo raro alrededor" de los árboles:

- **Árbol frondoso**: las hojas eran enormes y quedaban sueltas en el
  borde (la copa parecía hecha de estrellas). Ahora: núcleo a 2/3 de
  la copa (silueta llena), 13–16 racimos más chicos (radio 0,4–0,5 de
  la copa) pegados a su superficie, cada uno con **14 hojas chicas**; una
  rama de corteza por cada dos racimos. Arbustos: 7–9 racimos.
- **Pino**: el tronco llegaba al 97 % del alto y asomaba por arriba como
  un palo café; ahora acaba al 72 %, dentro de la copa.
- **Cuadros pálidos alrededor de las ramas**: el motor solo recorta la
  pasada de profundidad de un material con `alpha_to_coverage: true`;
  sin eso, el rectángulo entero de cada tarjeta tapaba el cielo. Ahora
  `foliage.gdshader` lo lleva.
- **Rocas**: las grietas con borde duro se veían como líneas punteadas
  (piezas de rompecabezas). Ahora son un surco suave y apenas más
  oscuras.

Medido (release, maximizado): 60–62 FPS en la pradera y volando a toda
velocidad sobre árboles; al reaparecer o entrar a zonas nuevas, unos
segundos de 52–58 FPS (peor cuadro ~30 ms) mientras se arman parches.
