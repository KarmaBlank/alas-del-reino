# Spec: Aldeas, entrenadores, liga y legendarios (fase 11)

**Estado: Aprobado** (2026-12-06, «con las recomendaciones»: el dueño
dijo «sigue» y la sesión principal pidió escribirlo con las
recomendaciones ya decididas). Paraguas: `loop_criaturas.md` §12.3 y
§7.5; datos de cultura de `mundo_vivo.md` §6.0–§6.3. Se apoya en el atlas
de `worldgen.md` §14 (sitios `settlement`, `sanctuary`, `ruin`, `nest`,
`arena`) y en los cuerpos procedurales de `criaturas.md` (fase 5).

## 1. Qué entra y qué no

Entra:
- **Aldeas** generadas por semilla: una o dos por continente, con la
  cultura de su región, casas, plaza, puesto de trueque y casa del
  maestro (si la hay).
- **Ciudad de la liga**: una sola, más grande, con estadio.
- **Aldeanos** con nombre, oficio, carácter, rutina de día y noche y su
  equipo de criaturas (como datos).
- **Trueque**, **maestros que enseñan** (recetas, piezas y melodías) y
  **encargos opcionales** (traer algo, mostrar una criatura).
- **Entrenadores** que te invitan a un duelo (puedes decir que no).
- **Liga**: 8 maestros en cualquier orden, 8 insignias, consejo de 4 y
  campeón en la ciudad.
- **8 legendarios** (#144–#151), con cuerpo procedural de la fase 5,
  hogar y condición para aparecer.
- Estado del jugador serializable (insignias, amistad, encargos, lo
  aprendido, legendarios), guardado por planeta.

No entra (va en otras fases y aquí queda el enganche):
- **La pelea en sí**: los duelos, los maestros, el consejo, el campeón y
  la pelea de guardián de los legendarios usan la zona y la regla «Por
  fases» de la fase 6 (`combate.md`). Aquí hay una interfaz chica,
  `DuelHost` (§8). Mientras no exista, un anfitrión de prueba avisa
  «los duelos llegan con el combate» y no da premios.
- **Domar al legendario** después de ganarle: lo hace la fase 5 o la 10
  con su doma por vínculo. Aquí queda marcado «vencido» y se avisa por
  `onLegendaryDefeated`.
- **Mascotas de los aldeanos dibujadas**: el equipo de cada aldeano es
  dato; se ve en el duelo.
- **Gremios, posadas, amistad con hitos de Ecos, charlas con plantillas
  ricas, historia y razas extintas** (`mundo_vivo.md` §7, §8, §18.0):
  quedan para después. Las ruinas siguen siendo solo sitios reservados.
- **Música propia de los legendarios** (fase 13).

## 2. Escala

El viajero mide ~0,2 u, así que 1 m ≈ 0,11 u.

| Cosa | Medida |
|---|---|
| Casa | 0,6–1,1 u de lado, 0,45–0,7 u de alto hasta el alero |
| Aldea | radio ~6–9 u, 8–14 edificios |
| Ciudad de la liga | radio ~16 u, 26–34 edificios, estadio de 3 u de radio |
| Aldeano | 0,19–0,23 u |
| Legendario | 2,5–6 u de largo (de 12 a 30 veces una criatura común) |

## 3. Culturas (datos, `mundo_vivo.md` §6.0)

Hay **13 filas de cultura**, una por inspiración, sin nombres reales.
Cada fila trae:
- sílabas para generar nombres;
- paleta de paredes, techos, adornos y ropa;
- estilo de techo: a dos aguas, a cuatro aguas, plano, cúpula, pagoda,
  cónico de paja o sobre pilotes;
- piezas especiales de la plaza: pozo, tótem, obelisco, menhir o
  fuente.

Cada continente elige su cultura por su carácter (`worldgen.md` §11) y
la semilla:

| Carácter | Culturas posibles |
|---|---|
| Praderas | Europa occidental, celta |
| Tierras altas | andina, china, nórdica |
| Archipiélago | polinesia, japonesa, griega |
| Volcánico | japonesa, mesoamericana |
| Mesetas | egipcia, persa, África occidental |
| Fiordos | nórdica, celta |
| Mar abierto | polinesia (en sus islas) |
| (la ciudad) | mezcla: india o persa |

El nombre de cada aldea, aldeano y maestro sale del generador de su
cultura y es distinto en cada mundo.

## 4. Dónde van (determinista por semilla)

- Se eligen entre los sitios `settlement` del atlas.
- **Aldeas**: dos por continente con tierra (una si tiene pocos sitios),
  separadas ≥ 3000 u y con suelo seco (≥ 2 u sobre el mar). Gana el sitio
  más plano.
- **Ciudad de la liga**: en el «continente central», que es el que tiene
  más sitios de aldea y no es mar abierto. Va en su sitio más plano.
- Resultado típico: ~18–22 aldeas y 1 ciudad por planeta.
- **Maestros**: 8 aldeas, repartidas en continentes distintos y nunca en
  la ciudad, tienen la casa de un maestro.
  - El nivel de cada maestro sube con la distancia al inicio, de 8 a 40.
  - El cartel lo muestra para que elijas cuándo ir.
- **Entrenadores**: 2–3 por aldea, parados en las afueras (justo pasando
  la última casa), más uno en cada pista (`track`) y arena (`arena`) a
  ≤ 2000 u de una aldea.
  - Estos últimos son «campamentos»: una aldea sin casas, con un solo
    entrenador. Seed 42: 20 aldeas, 1 ciudad y 43 campamentos.
- **Consejo y campeón**: esperan de pie en el ruedo del estadio.

## 5. Cómo se arma una aldea (gramática simple)

1. **Plaza** en el centro (radio 1,2 u) con su pieza de cultura.
2. **Anillos** de casas a 2,5–8 u, mirando a la plaza. Cada casa:
   - se prueba en su ángulo y radio y se descarta si la pendiente pasa
     de 0,35 o cae al agua;
   - lleva un zócalo que baja hasta el suelo más bajo de sus esquinas:
     nunca flota;
   - tiene 1–3 ventanas que brillan de noche.
3. **Edificios por función**:
   - puesto de trueque (toldo de color);
   - casa del sabio (enseña);
   - casa del maestro, con estandarte del color de su elemento;
   - las demás son viviendas.
   - La ciudad suma el **estadio**: un anillo de gradas alrededor de un
     ruedo plano. Ahí pelean el consejo y el campeón.
4. **Caminos**: no son malla. El terreno no cambia (sin tocar
   `density_field.dart`).

## 6. Aldeanos

- **6–12 por aldea y 20 en la ciudad.** Cada uno tiene:
  - nombre;
  - oficio: comerciante, sabio, maestro, entrenador o vecino;
  - carácter: amable, gruñón, curioso o tímido;
  - casa;
  - lugar de trabajo;
  - equipo de 1–3 criaturas, con número del Códice y nivel.
- **Rutina por la hora del mundo**:
  - 6–18 h, en su trabajo;
  - 18–21 h, en la plaza;
  - de noche, en su casa (no se dibujan).
  - Caminan entre puntos a 0,25 u/s y se quedan con un vaivén suave.
- **Charla**: una línea según el carácter, la hora y la amistad.
- **Amistad**: 0–100.
  - Sube +5 por charla (una vez por día del mundo), +15 por encargo y
    +2 por trueque.
  - Con 30 desbloquea la segunda oferta del comerciante. Con 60, la
    enseñanza del sabio.

## 7. Trueque, enseñanzas y encargos

- **Trueque**: cada comerciante tiene 3 ofertas de su cultura y su
  terreno; por ejemplo, 6 madera → 2 cuerda, o 4 piedra → 1 cristal.
  - Es la primera fuente de los objetos reservados: pluma, escama,
    concha, cristal.
  - Cada oferta se puede usar 3 veces por día del mundo.
- **Enseñanzas** (sabio): una receta o pieza de construcción de su
  cultura y, si hay un legendario de melodía cerca, **su melodía**
  (§9). Se guardan como ids en el estado: la fase 9 lee las piezas.
- **Encargos**: uno por aldeano con encargos (vecinos y sabios). Hay
  dos clases:
  - **traer** N de un material (lo pide y se lo das);
  - **mostrar** una criatura de cierta familia o especie (sacas tu
    compañera a ≤ 3 u).
  - Premio: objetos, amistad y, a veces, una pista del Códice (un texto
    con la dirección de un nido).
  - Son opcionales: nada se bloquea por no hacerlos.

## 8. Duelos: el enganche con el combate

```dart
enum DuelKind { trainer, master, council, champion, guardian }
class DuelCreature { int species; int level; int seed; }
class DuelRequest {
  String id; DuelKind kind; String title;
  Vector3 center; double zoneRadius;
  List<DuelCreature> team; bool coop;
}
class DuelOutcome { bool won; Set<String> playersInside; }
abstract interface class DuelHost {
  bool get busy;
  void requestDuel(DuelRequest r, void Function(DuelOutcome) onEnd);
}
```

- **Entrenadores**:
  - Si te ven a ≤ 5 u (frente a ellos), te **invitan**: «E acepta, Esc
    no». No insisten en 120 s.
  - Ganarles da materiales y +10 de amistad con su aldea. Se pueden
    volver a retar al otro día.
- **Maestros**: 8, cada uno de un elemento: fuego, viento, agua, planta,
  tierra, piedra, luz, más uno de familia (el arrecife). Su equipo sale
  de las especies implementadas de ese elemento.
  - Se retan en **cualquier orden**; ganar da su **insignia**.
  - En coop, la insignia es para todos los que estaban dentro
    (`playersInside`).
- **Consejo y campeón** (en el estadio): con las 8 insignias se reta al
  consejo (4, en cualquier orden) y, al vencerlo, al campeón. Niveles de
  45 a 60. Ganar la liga:
  - abre la condición de un legendario (§9);
  - deja en el estado la pieza de base «estandarte de campeón».

## 9. Legendarios (#144–#151)

- Son 8 especies propias, `SpeciesDef` en este feature, con planos de
  cuerpo de la fase 5: cuadrúpedo, serpiente o manta.
  - Grandes (2,5–6 u), con partes que brillan.
  - Sus nombres y mitos son inventados, inspirados en mitos, nunca
    copiados.
- Cada uno tiene **hogar** (un sitio del atlas) y **condición**:

| # | Hogar | Condición |
|---|---|---|
| 144 | santuario del continente de inicio | noche de luna llena (§9.1) |
| 145 | santuario de un continente de montaña | noche de luna llena |
| 146 | ruinas de un continente de mesetas o volcánico | atardecer, si aprendiste su **melodía** |
| 147 | ruinas de otro continente | atardecer, con su melodía |
| 148 | mar abierto (un farallón) | noche nublada (cobertura de nubes ≥ 0,5 sobre él) |
| 149 | estadio de la ciudad | mediodía, **después de ganar la liga** |
| 150 | nido en un pico | de día, con una compañera de su familia afuera |
| 151 | santuario más lejano del inicio | con 50 especies vinculadas en el Códice |

- **Luna**: ciclo de 8 días del mundo. Es llena el día 4 de cada ciclo,
  contando desde el día 0 del mundo. El día sale del tiempo del mundo
  sobre la duración del día.
- **Aparece** cuando se cumple la condición y estás a ≤ 400 u de su
  hogar:
  - crece desde cero en 2 s (nada aparece de golpe);
  - flota o reposa con su cuerpo procedural, mirándote;
  - con la condición rota se va con el mismo fundido.
  - Lleva una marca en pantalla con su nombre (o «???» si no lo has
    visto).
- A ≤ 6 u, «E: enfrentar». Abre una pelea de guardián (`DuelKind.guardian`,
  coop) y, al ganar, queda **vencido** para ese jugador y se llama a
  `onLegendaryDefeated`, para la doma de la fase 5/10.
- Uno por mundo y por jugador: en coop vuelve a aparecer para el
  siguiente.

### 9.4 Guardianes vivos y bien apoyados (2026-12-06)

Pedido del dueño: «Los dueños de los santuarios no reaccionan a nada y
como que algunos están medio enterrados». Aprobado por ese pedido.

- **Reposo** (nadie a < 28 u): echado (los de patas, gesto `sit`; las
  serpientes, tendidas en el suelo), respira (lo hace el cuerpo) y
  **mira alrededor**: cada 2,5–5,5 s cambia adónde mira (a los lados,
  a veces al cielo).
- **Al acercarte** (< 28 u): se **alza** y a los 0,4 s se **sacude**
  (1,2 s en total), con el aviso «*Nombre* se alza y te mira · Acércate
  y pulsa E para enfrentarlo» (solo si ya lo viste; la primera vez
  manda «Algo enorme te observa…»).
- **Te mira** y, si el cuerpo apunta a más de 0,5 rad de ti, **gira
  hacia ti** con pasos cortos (0,3 × tamaño u/s), sin alejarse más de
  2,5 u + tamaño de su lugar ni echarse encima (para a 0,6 × 6 u).
- Lejos de nuevo (> 42 u, histéresis): vuelve a echarse.
- La E y el objetivo único (`recursos.md` §5.1) lo apuntan como antes
  («E Enfrentar a *Nombre*», a ≤ 6 u + tamaño).
- **Pegados al suelo de verdad**:
  - El suelo del cuerpo es un **plano ancho**: cuatro puntos del suelo
    real (`floorRadius`) a ±½ tamaño del centro, no el de un punto ni la
    altura del atlas. Se recalcula a 10 Hz con el agua de verdad.
  - Las **serpientes** (#147, #151) ya no flotan sobre una columna de
    agua de mentira a la altura del atlas: se tienden en el suelo real
    (o nadan si ahí hay agua de verdad). Solo la **manta** (#148) sigue
    flotando sobre su farallón.
  - Cada pata apoyada vuelve a buscar el suelo real
    (`CreatureBody.settleFeet`) al aparecer y a 10 Hz: quieta, una
    pata no da pasos y se quedaba donde se apoyó al aparecer (con el
    terreno a medio cargar o en una loma, hundida). Si el apoyo real
    está a más de 3 % del tamaño, da un paso corto hasta él; muy lejos
    o dormida, se apoya de una. Lo mismo hacen las salvajes cercanas
    (< 45 u) cuando están quietas.
- Lógica en `GuardianMood` (`domain/guardian_mood.dart`, Dart puro con
  pruebas).

## 10. Dibujo y presupuesto

| | Draws en escena | Sombra | Reflejo | Lógica |
|---|---|---|---|---|
| Por aldea | 2 (casas y techos fusionados; ventanas que brillan) | 1, solo a < 300 u | 0 | — |
| Aldeanos (todos) | 2 (`InstancedMesh`: cuerpo y cabeza) | 0 | 0 | ≤ 0,15 ms |
| Legendario visible | 1–2 (malla con skinning de la fase 5) | 1 a < 60 u | 0 | ≤ 0,1 ms |

- **Aldea**: una malla fusionada (paredes, techos, zócalos, toldos y
  estandartes con color por vértice y caras planas, facetada) y otra de
  ventanas que brillan de noche (fundido entre las 17:30 y las 19 y al
  amanecer).
  - Material PBR con color por vértice, como las criaturas: no depende
    de los parámetros del terreno. Pasarla a la luz de la escenografía
    queda como mejora cuando esa API esté en `main`.
  - Se arma en un isolate.
  - Se carga a ≤ 1500 u y se suelta pasado 1800 u. A esa distancia, una
    casa de 0,6 u mide menos de un píxel: entra sin verse.
- **Aldeanos**: dos `InstancedMesh` para todos: el cuerpo, teñido con el
  color de la ropa de cada uno, y la cabeza con el sombrero.
  - Se animan por fórmula: paso, vaivén y giro hacia ti.
  - Solo a ≤ 120 u; aparecen y se van creciendo en 0,5 s.
  - Fuera del reflejo y sin sombra.
- **Legendario**: un `CreatureModel` (fase 5) con su `CreatureBody` a
  paso fijo de 60 Hz, solo cuando está visible.
- Todo esto queda fuera de la capa del reflejo del agua.

## 11. Teclas y pantalla

- **E** cerca de un aldeano (≤ 1,2 u): abre su panel con su nombre,
  oficio, línea de charla y opciones numeradas (1–4):
  - Trueque (cada oferta);
  - Aprender;
  - Encargo (aceptar o entregar);
  - Duelo.
  - Esc cierra.
- La invitación de un entrenador es un aviso: E acepta, Esc no.
- Marcas en pantalla:
  - el nombre de la aldea, a ≤ 60 u;
  - «Maestro · Nv 24 · agua», sobre el maestro;
  - el legendario, cuando aparece.

## 12. Estado y coop

- `VillageProgress` por planeta, en `%APPDATA%\alas_del_reino\aldeas.json`.
  Guarda:
  - insignias, consejo vencido y liga ganada;
  - amistad, encargos y su estado;
  - usos de trueque por día y enseñanzas aprendidas;
  - legendarios vistos y vencidos;
  - el último día en que se habló con cada aldeano.
- Es JSON plano, para que la sala del coop lo mande igual.
- Todo lo demás (aldeas, gente, equipos y ofertas) es función de la
  semilla: no se guarda ni se manda.

## 12.1 Medido (semilla 42)

- Armar todo (aldeas, gente, liga y hogares): ~0,2–0,4 s en un isolate,
  al cargar el planeta.
- 250 edificios y 254 aldeanos; una aldea son ~400–1500 triángulos.
- La rutina de 40 aldeanos cuesta ~26 µs por cuadro.

## 12.2 Enganche con otras fases

- **Fase 6 (combate)**: conectado desde `bfd6a74`. `CombatController`
  implementa `DuelHost` y `world_page` hace `_villages.duels = _combat`.
  `PendingDuelHost` queda solo como valor inicial del controlador.
- **Fase 5/10 (doma)**: escucha `onLegendaryDefeated`.
- **Códice**: desde `149feeb`, `speciesByNumber` también busca en
  `legends` (`villages/domain/legendaries.dart`), así que el Códice ve
  #144–#151.
- **Fase 9 (bases)**: lee las piezas aprendidas en
  `VillageProgress.learned`.
- **Coop**: `VillageProgress` es JSON plano; la sala puede mandarlo tal
  cual. La insignia de un maestro vencido en coop es para todos los de
  `DuelOutcome.playersInside`; repartirla le toca a la sala.

## 13. Tests

- **Determinismo**: la misma semilla da las mismas aldeas, nombres,
  equipos y ofertas.
- Una o dos aldeas por continente con tierra; una ciudad; 8 maestros
  en continentes distintos y en orden libre.
- Ninguna casa en el agua ni con pendiente > 0,35; el zócalo llega al
  suelo.
- Mallas: una aldea fusionada en ≤ 2 mallas y con caras hacia afuera.
- La rutina lleva al aldeano a casa de noche y al trabajo de día.
- **Trueque**: no se puede sin materiales y respeta el tope por día.
- **Encargos y amistad**: suben y desbloquean lo que dice §6.
- **Liga**: insignias en cualquier orden; el consejo exige 8; el campeón
  exige el consejo.
- **Legendarios**: cada condición se prueba a favor y en contra; la
  luna llena cae el día 4 del ciclo.
- `VillageProgress` va y vuelve por JSON.
- La lógica de los aldeanos por cuadro cuesta < 0,15 ms con 3 aldeas
  cerca.
