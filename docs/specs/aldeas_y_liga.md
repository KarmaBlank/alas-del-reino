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

> Desde la v0.29.0 la rutina del día, los oficios y de qué hablan están en
> `vida_y_economia.md` §13. Lo de abajo queda para nombres, carácter y amistad.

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

> Desde la v0.29.0 los encargos de **traer** salen de lo que de verdad falta en el
> almacén del pueblo, y el trueque cambia con lo que falta o sobra (`vida_y_economia.md` §13.4).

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

> **En pausa (dueño 2026-12-11).** La liga (los 8 maestros, el consejo
> y el campeón) y las arenas de duelo se esconden: no salen sus personas,
> carteles ni duelos (`Paused.league`, `Paused.races`; `--con-liga` y
> `--con-carreras` para probar). La ciudad, el estadio y lo demás de las
> aldeas quedan. El legendario que pide haber ganado la liga (§9) no se
> puede conseguir mientras tanto.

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
- Lógica en `GuardianMood` (`domain/GuardianMood.cs`, Dart puro con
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

> Desde la v0.29.0, hablar y comerciar se ven como dice `ui.md` §12.6.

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
  `legends` (`villages/domain/Legendaries.cs`), así que el Códice ve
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

## 14. Asentamientos al azar, razas y vida (Aprobado, pedido del dueño 2026-12-08)

Pedido del dueño: «que se creen ciudades, pueblos de manera random en el
mundo; puede ser que se creen, puede ser que no, pero tiene que haber
vida. Puede ser que haya razas que no existan, o que ya existan, o que
existieron». Implementa una parte de `mundo_vivo.md` §6.1–§6.3, §8 y
§18.0. Las aldeas de la liga (§4) siguen igual; esto **suma** lugares
alrededor.

### 14.1 Razas (`villages/domain/Folk.cs`)

Cada mundo arma su **lista de razas** con la semilla (`FolkRoster.of`).
Todas son originales.

- **Las cinco de siempre** (§6.1 de `mundo_vivo.md`): Llaneros
  (praderas), Roqueños (montaña), Silvanos (bosque), Mareños (costa) y
  Celestes (picos).
- **Razas nuevas**: 2–3 por mundo, con nombre inventado por sílabas
  (p. ej. «Musgarros», «Tejeluces»), su hábitat, su cuerpo y su color.
  Son **raras**: solo viven en caseríos, pocos.
- **Razas que existieron**: 1–2 por mundo.
  - Siempre hay una raza antigua inventada que se extinguió.
  - Con 35 % de probabilidad también se extingue una de las cinco
    (nunca los Llaneros, que son los del inicio).
  - Una raza extinta no tiene gente: donde viviría, el sitio queda vacío
    o en ruinas.
  - Garantía: como mucho dos extintas y siempre quedan al menos cuatro
    vivas.
- **Cuerpo**: alto (0,78–1,3), ancho (0,8–1,3) y color de piel por raza.
  Se aplica a la misma malla del aldeano como escala y tinte de la
  instancia: no hay draws nuevos. Los Roqueños son bajos y anchos; los
  Silvanos, altos y finos; los Celestes, altos y pálidos; los Mareños,
  de piel verdeazul.
- Las aldeas de la liga también tienen raza (la de su terreno, si está
  viva). La ciudad de la liga y las ciudades grandes mezclan: 70 % de su
  raza y 30 % de otras vivas.

### 14.2 Dónde y de qué tamaño (`VillagePlanner`)

Después de las aldeas de la liga, se recorren los sitios `settlement`
del atlas (en orden de semilla):

- Cada continente tira un **ánimo de poblado** (0,25–1; el mar abierto,
  0,15): hay continentes llenos de vida y otros casi vacíos.
- Cada sitio **existe o no** con probabilidad `0,5 × ánimo`. Por eso en
  otro mundo el mismo lugar puede estar vacío.
- Separación: ≥ 900 u de cualquier otro asentamiento (≥ 1200 u de una
  ciudad). Suelo seco y ≥ 2 u sobre el mar.
- **Tamaño**:

  | Tamaño | Prob. | Casas | Gente | Extra |
  |---|---|---|---|---|
  | Caserío (`hamlet`) | ~60 % | 3–6 | 3–6 | Huerta (§14.10) |
  | Pueblo (`town`) | ~32 % | 9–14 | 10–14 | Calle, plaza, torre, puesto de trueque, sabio |
  | Ciudad (`metropolis`) | ~8 %, máx. 3, sitio plano | 40–60 | 28–36 | Calles, muralla, 2 torres, mercado, sabio, mezcla de razas |

- **Raza del lugar** por el terreno: > 60 u de alto, picos; > 28 u,
  montaña; costa (< 5 u o agua a 60 u), costa; húmedo y templado,
  bosque; si no, pradera. Un 15 % de los caseríos es de una raza rara
  de ese hábitat (o de cualquiera, si ninguna lo comparte). Si la raza
  del hábitat está extinta, el sitio queda vacío.
- Tope: 90 asentamientos nuevos por mundo. Medido: la semilla 42 llega
  al tope (58 caseríos, 30 pueblos y 3 ciudades); la 1234 también.
- Los umbrales de terreno salen de medir los sitios: son llanos y bajos
  (mediana ~6 u sobre el mar), así que picos es > 16 u, montaña > 10 u y
  costa < 3 u o con mar a 40 u. Bosque: humedad > 0,25 y temperatura
  > −0,3.
- La cultura (techos, colores, nombres) sigue siendo la del continente;
  la raza cambia el cuerpo, la escala de las casas (Roqueños ×0,85,
  Celestes ×1,1) y lo que cuentan.
- Los asentamientos nuevos **no** tienen arena ni maestro; solo los
  pueblos y ciudades pueden tener un entrenador.

### 14.3 Ruinas de las razas que existieron

- Cada raza extinta deja **una ciudad muerta** y 1–3 ruinas chicas en
  sitios `ruin` del atlas, lejos de los asentamientos (≥ 900 u) y de los
  hogares de legendarios (≥ 80 u).
- Ruinas (`VillageKind.ruin`): muros rotos sin techo (`BuildingKind.ruin`),
  una o dos **torres rotas** altas (3–6 u, se ven de lejos) y **3
  estelas** (`BuildingKind.stele`).
- **Historia que se lee** (`FolkHistory.cs`, `FolkChronicle`): cada
  raza tiene su crónica por semilla: fundación (hace 300–900 años), su
  época buena (qué criatura domaban, qué hacían), su caída (guerra con
  otra raza, plaga, el despertar de un colosal, el mar que subió o se
  fueron al cielo) y su legado. Las tres estelas cuentan fundación,
  época y caída; E cerca (≤ 1,5 u) abre el panel con el texto.
- Leer una estela la guarda en `VillageProgress.lore` y la primera de
  cada raza avisa «Nuevo en la Crónica: los …».
- **Un sobreviviente** (50 %): un ermitaño de la raza extinta vive solo
  en un caserío de una casa cerca de su ciudad muerta y cuenta la caída.
- Los sabios de los pueblos vivos cuentan una línea de la historia de su
  raza o de una raza perdida.

### 14.4 Vida

> Ver también `vida_y_economia.md` §13 (oficios, almacén y rutinas).

- **Rutina** (§6) para todos: trabajan de día, plaza al atardecer,
  duermen de noche en casa (no se dibujan; las ventanas se encienden).
- **Trabajan de verdad**: al llegar a su trabajo, los vecinos y
  comerciantes se agachan y se alzan en un ritmo (cavar, martillar)
  en vez de quedarse quietos. Es fórmula, sin huesos.
- **Sereno**: en los pueblos y ciudades, uno trabaja de noche (horario
  corrido 12 h) y da vueltas por la plaza (`Villager.patrol`).
- **Hablan solos**: cada ~3 s, el aldeano más cercano a ≤ 10 u dice una
  línea corta durante 3,5 s (`VillageChatter`). Va en **un solo globo**
  con fondo, abajo al centro donde sale el panel del aldeano («Nombre ·
  raza» y la frase en letra de cuerpo); nunca dos a la vez y se esconde
  al abrir un panel. Prueba del 2026-12-08: como marca sobre la cabeza
  salía chica y dos frases se encimaban. Son saludos
  según la hora, su oficio, su raza, rumores de otro asentamiento
  cercano («Hay un caserío de Silvanos a unas 1200 u al este») o de
  ruinas («Dicen que los Antiguos vivían al norte»). Los rumores ayudan
  a encontrar lugares volando.
- El panel de cada aldeano dice su raza («vecino de Tirvanel ·
  Roqueños») y los sabios tienen la opción «Historia de los …».
- Tinte de piel: los Llaneros son la malla de referencia; las demás
  razas tiñen la cabeza con su piel dividida por la de ellos, canal por
  canal (el sombrero se tiñe un poco también).
- Si un pueblo no tiene lugar para su torre en la ladera, queda sin
  torre (la prueba pide ≥ 80 % con torre).

### 14.5 Que se vean desde lejos y se encuentren al volar

- **Humo de chimeneas** (`data/SmokeMesh.cs`): una sola
  `InstancedMesh` **translúcida** de bocanadas chicas (icosaedro de 20
  triángulos, de blanco cálido arriba a gris azulado abajo) para todos
  los asentamientos con gente a ≤ 3500 u.
  - Columnas: caserío 1 (10 u de alto), aldea o pueblo 2 (14 u), ciudad
    4 (20 u); 10 bocanadas cada una. Nacen chicas (15 % de su tamaño) y
    con alfa 0,5, crecen hasta 0,9–1,6 u de radio, se inclinan con el
    viento y se desvanecen al subir (alfa por instancia, ~14 s por
    columna). Prueba en el juego del 2026-12-08: las esferas opacas
    grandes parecían rocas flotando.
  - Entre 3000 y 3500 u la columna se encoge hasta desaparecer: fundido.
  - El color sigue al día: de noche casi no se ve.
- **Luces de noche desde lejos**: otra `InstancedMesh` de puntos
  cálidos (emisivos), uno por chimenea, a 200–3500 u. Crecen con la
  distancia para medir ~3 px y se funden con la noche (17:30–19 h y al
  amanecer) y al acercarse (< 300 u ya se ven las ventanas de verdad).
- **Torres**: los pueblos y ciudades tienen torre o campanario (2,5–4 u)
  y las ruinas torres rotas; van en la malla de la aldea.
- **Carga por tamaño**: la malla de un caserío se carga a ≤ 1300 u, la
  de un pueblo a ≤ 1600 u y la de una ciudad o ruina a ≤ 2000 u (se
  suelta pasado 2300 u). Con la escala de §14.10, una casa de ~2 u mide
  ~1,5 px a esa distancia. El humo es el LOD lejano.
- **Sin marcas** (dueño, 2026-12-28): ni la brújula ni la pantalla dicen
  dónde hay un pueblo, cómo se llama ni a cuánto está. Se ve por el humo,
  las luces y las torres.
- **Llegar**: a ≤ 60 u por primera vez, aviso «Llegaste a Tirvanel ·
  pueblo de Roqueños» y se guarda en `VillageProgress.visited`.

### 14.6 Presupuesto

| | Draws | Lógica |
|---|---|---|
| Humo (todos) | 1 | ≤ 0,05 ms (≤ 320 bocanadas) |
| Luces lejanas (todas) | 1 | ≤ 0,02 ms |
| Mallas de asentamientos cercanos | 2 por trozo; ciudad ~5 trozos, caserío 1 | subir 1 trozo por cuadro |
| Aldeanos | los mismos 2 de §10 | ≤ 0,15 ms |
| Charla suelta | 0 (un globo del HUD) | despreciable |

- Armar el mundo de las aldeas con los asentamientos nuevos: ≤ 1 s en
  el isolate al cargar el planeta (medido en la prueba, en debug:
  0,4–0,8 s).
- Los colosales esquivan también los asentamientos nuevos y las ruinas
  (`ProtectedZones.fromVillages` los recorre todos): ~190 zonas en vez
  de ~70.
- Nada nuevo en el reflejo ni en la sombra.
- **Carga sin tirón**: se arma un asentamiento a la vez, el más cercano
  primero, en un isolate, partido en trozos de ~4000 vértices (edificios
  enteros, `VillageMeshBuilder.buildParts`); el controlador sube **un
  trozo por cuadro**. Prueba del 2026-12-08: al llegar a una ciudad
  bajaba a 40–43 FPS unos segundos. Una ciudad pesa ~17 000 vértices
  (~5 trozos). Los trozos también se recortan por cámara dentro de la
  ciudad.

### 14.7 Coop y guardado

- Todo (razas, asentamientos, ruinas, crónicas, charlas) es función de
  la semilla y la hora: no se manda.
- `VillageProgress` suma `visited` (ids de asentamientos) y `lore` (ids
  de estelas leídas); JSON plano, compatible con lo guardado antes.

### 14.8 Pruebas (`pruebas/Features/Villages/SettlementsTest.cs`)

- La misma semilla da las mismas razas, asentamientos y crónicas; otra
  semilla cambia qué sitios tienen gente.
- 1–2 razas extintas, ≥ 4 vivas, los Llaneros siempre vivos; 2–3 raras.
- Hay caseríos y pueblos; las ciudades nuevas son ≤ 3; separación
  ≥ 900 u.
- Ningún asentamiento es de una raza extinta; cada extinta tiene su
  ciudad muerta con 3 estelas y sin gente.
- Toda casa nueva cumple §13 (seco, pendiente, zócalo).
- La rutina de un sereno lo tiene afuera de noche; el trabajador marca
  `working` al llegar.
- Las charlas no repiten la misma línea dos veces seguidas y los rumores
  nombran un lugar que existe.
- `VillageProgress` con `visited` y `lore` va y vuelve por JSON y lee el
  JSON viejo sin ellos.
- El armado entero tarda < 2 s en la prueba (debug).

### 14.9 Atajo de prueba

Solo con `--prueba`, **F12** te deja **a pie y desmontado** (el ave
espera a tu lado, como al reaparecer) en el borde del asentamiento más
cercano del tipo que toca, ~4 u pasando su última casa, en seco y
mirando a su centro. El punto queda pasando el edificio más lejano
(muralla incluida), a ≥ 3 u de todo muro y calle (`Village.clearOf`) y
en suelo parejo; si no hay a 4 u, prueba a 7 y a 11. Prueba del
2026-12-08: en un pueblo de nieve te dejó junto a una franja gris que
cruzaba la vista. Cada pulsación pasa al siguiente: caserío, pueblo,
ciudad, ruina (si no hay de un tipo, salta al otro). Un aviso dice cuál
es, su raza y a cuánto estaba. F11 es de los titanes (`colosales.md`).
Prueba del 2026-12-08: dejarte volando no servía (el ave seguía de largo
y no se veía nada).

### 14.10 Escala y trazado (prueba en el juego del 2026-12-08)

En la prueba, la «ciudad» eran ~15 casitas sueltas del tamaño de un
arbusto y el «pueblo», 6 cajitas oscuras. Causa: las aldeas se
diseñaron para el viajero de 0,2 u y hoy mide 0,49 u
(`primera_persona.md` §2).

- **Escala**: todo el trazado de las aldeas del mundo va × 2,45
  (`VillageScale.k`): casas de ~1,5–2,6 u de lado y 1,1–1,7 u de pared
  (la puerta, al 62 % de la pared, es más alta que el viajero; la
  cumbrera, al menos el doble), aldeanos de ~0,5 u que caminan a
  0,25 × 2,45 u/s, plaza, estadio y distancias de la rutina igual.
  - Las mallas se arman en medidas de modelo (`Building.scaledDown`) y
    el marco del edificio las agranda desde su piso: puertas, ventanas,
    aleros y adornos escalan solos.
  - El pueblo del lomo (`colosales.md` §10) queda con escala 1.
  - Las paredes tienen más luz propia (emisivo 0,08): de lejos se leían
    oscuras.
- **Caserío**: 3–6 casas juntas alrededor de un patio (radio ~5–6 u),
  mirando al centro, con 1–2 **huertas** (surcos con matas y cerco) y un
  sendero. Sus vecinos trabajan en la huerta, que es como la tuya
  (`granja.md` §4.8).
- **Pueblo**: **una calle** recta que cruza una plaza; casas a los dos
  lados mirando a la calle; mercado y sabio a los lados de la plaza y la
  torre en una esquina. 9–14 casas.
- **Ciudad**: **cuadrícula** de 3 calles a lo largo y 3 de costado
  (cuadras de ~9 u), plaza grande con mercado, sabio y 2 torres, 40–60
  casas en fila a los dos lados de cada calle, y **muralla** cuadrada con
  almenas, puertas donde salen las calles principales y torres en las
  puertas y las esquinas. 28–36 personas.
- **Calles**: cinta del color del camino que sigue el suelo, con faldón
  de 0,5 × k hacia abajo para que no flote (`Village.streets`). La cinta
  es plana de lado a lado: cada punto se apoya en lo más alto entre el
  centro y los dos bordes, así en una ladera no queda medio enterrada
  (se veía como una franja gris cortada por la nieve).
- Las aldeas de la liga y las ruinas siguen en anillos, solo más grandes.
- **Pendiente**: las casas, como siempre (0,35); la muralla y sus
  torres aceptan 0,6.
- **Claro sin árboles**: cada asentamiento registra un claro
  (`SceneryClearings`, en `scenery/domain/SceneryKeepout.cs`) de
  radio = borde del edificio más lejano + 10 u (las ruinas + 3 u: el
  bosque encima es parte de su encanto). La escenografía y los árboles
  que se talan no ponen nada adentro. Prueba del 2026-12-08: un caserío
  quedó tapado por el bosque. Los parches lejanos armados antes de que
  termine el plan (< 1 s al cargar) pueden tener árboles; la versión
  cercana se arma después y sale despejada. El pasto sigue.

## 15. Reclutar aldeanos para tu base (Aprobado, pedido del dueño 2026-12-10)

Pedido: el crafteo se automatiza con criaturas o NPCs. Los NPCs son
aldeanos que **reclutas** en su asentamiento **por amistad, por un pago
o por una misión**; **se mudan a tu base**, donde necesitan **una cama o
una casita**, y **trabajan donde los asigne la granja** (`granja.md` §9,
estaciones de crafteo de `recursos.md`). Su aspecto y su raza salen de
las razas de §14.1. Esta sección es el lado de las aldeas; dónde viven y
qué hacen en la base es de la granja.

### 15.1 Quién se puede reclutar

- Vecinos, comerciantes y entrenadores de los asentamientos con gente
  (`RecruitRules.canRecruit`). Los maestros de la liga, los sabios, el
  ermitaño y las ruinas, no.
- Se muda **la persona misma**: deja de verse en su asentamiento (la
  aldea pregunta `isRecruited`) y vuelve a su casa si la granja la
  despide.

### 15.2 Las tres vías

En el panel del aldeano, la opción **«Invitar a vivir en tu base»** abre
otro panel con las tres vías (1–3) y «Volver». Siempre lo mismo para la
misma semilla (`RecruitRules.terms`, por el id del aldeano):

| Vía | Qué pide |
|---|---|
| **Amistad** | amistad ≥ 60 (charlar a diario, encargos, regalos). Gratis. |
| **Pago** | desde amistad 20: madera 8–12, cuerda 2–4 y 4–7 de lo de su tierra (costa: concha; bosque: resina; montaña: pedernal; cumbres: piedra; llanura: fibra); los comerciantes, también 2–3 cuero. No hay monedas. |
| **Misión** | desde amistad 20: una de tres, aceptada primero (se guarda en `VillageProgress.recruitMissions`): **traer** cuero, carne, plumas o bayas (se entregan al mudarse); **ir a conocer** el asentamiento con gente más cercano (vale haber llegado, §14.5); o **leer una estela** de las ruinas más cercanas (§14.3). |

- Si falta algo, la opción lo dice («Te falta cuerda ×3», «Todavía no:
  Ve a conocer Tirvanel (pueblo) y vuelve»).
- El texto de la misión dice el lugar; la brújula ya marca los 2
  asentamientos cercanos (§14.5).

### 15.3 Mudarse

- Antes de cobrar nada, la aldea pregunta a la granja si se puede
  mudar (`recruitCheck`): sin base, sin cama o casita libre en ella, o
  la base llena, la opción dice por qué y no se saca nada de la mochila.
  Los motivos dicen también qué hacer: «Primero funda una base: pon la
  primera pieza con el martillo», «Necesita un lecho libre en <base>:
  fabrica un lecho y ponlo dentro de la base», «En <base> ya viven 3:
  despide a alguien o funda otra base».
- **A qué base se muda** (`FarmController._recruitBase`, 2026-12-11):
  la más cercana **que tenga lugar y un lecho libre**, por lejos que
  quede la aldea; si ninguna, la más cercana (para decir qué le falta).
  Antes solo se miraban las bases a ≤ 2 000 u y desde una aldea lejana
  decía «Primero funda una base» aunque tuvieras una (lo encontró
  `--prueba-recluta`: la aldea estaba a 2 800 u).
- Si se puede: se saca el pago (o lo traído), la granja la agrega a la
  base (`recruitMove`) y el panel dice «Se muda a <base>» con una frase
  suya («Junto mis cosas y voy»).
- **Cama o casita**: una por residente. La cuenta la granja: un
  **lecho** (`Items.lecho`, de `recursos.md`) puesto dentro de la base o
  una casita de construcción, cuando exista.

### 15.4 Lo que recibe la granja (`Recruit`, `villages/domain/Recruit.cs`)

`villagerId`, `villageId`, `villageName`, `name`, `folk` (id de la
raza), `folkName`, `tint` (ropa), `skin` (piel 0xRRGGBB), `tall` y
`wide` (cuerpo de su raza, relativos a `PersonMesh`), `trade` («vecino»,
«comerciante», «hortelano»…), `craft` (`RecruitCraft`: huerta, herrería,
telar o carpintería) y `way` (la vía). El oficio: comerciantes, telar;
gente de caserío, huerta; razas de montaña y cumbres, casi siempre
herrería; del bosque, casi siempre carpintería; el resto, por su id. En
qué estación trabaja cada oficio lo decide la granja. Se dibuja con
`PersonMesh` como en la aldea: ancho × `wide`, alto × `tall`, cabeza
teñida con `RecruitLook.headTint(skin)`; todo a la escala de las
aldeas (× `VillageScale.k`).

Ganchos en `VillageController` (los engancha `world_page` con la
granja; si son null, la opción no aparece):

- `String? Function(Recruit) recruitCheck`: null o el motivo.
- `String Function(Recruit) recruitMove`: la muda; devuelve el texto.
- `bool Function(String villagerId) isRecruited`: ya vive en una base.

### 15.5 Coop y guardado

- Quién vive en qué base lo decide el anfitrión en el estado de la
  granja (`FarmState.hands`, `granja.md` §9.6): un solo lugar, va por
  coop. Las aldeas solo guardan las misiones aceptadas (por jugador).
- Las razas, lo que pide cada aldeano y su aspecto salen de la semilla:
  no se mandan.

### 15.6 Pruebas (`pruebas/Features/Villages/RecruitTest.cs`)

- Maestros, sabios y ruinas no se reclutan; hay > 50 reclutables.
- Lo que pide es fijo por semilla, con objetos que existen, y las
  misiones apuntan a lugares reales (con gente o ruinas con estelas);
  salen las tres clases de misión.
- Las tres vías se bloquean y se abren según amistad, mochila y misión.
- El `Recruit` lleva la raza viva y el cuerpo de su raza;
  `headTint` de la piel de la malla es (1, 1, 1).
- Las misiones aceptadas van y vuelven por JSON.

### 15.7 Prueba en el juego (`--prueba-recluta <carpeta>`, 2026-12-11)

Con `--prueba` implícito (`RecruitProbe`,
`farm/presentation/RecruitProbe.cs`), a los 20 s y con el viajero
parado:

1. Funda al pie del viajero una base con mesa de trabajo, horno, telar,
   yunque y cofre (con materiales y pedidos en cada estación) y ara una
   huerta de 3 × 3 al lado. **Sin lecho.**
2. Va junto al aldeano reclutable de día más cercano (de preferencia
   uno de oficio, no de huerta, para verlo en una estación) y abre su
   panel: tiene que estar «Invitar a vivir en tu base».
3. Prueba lo que falta, en orden: amistad (no alcanza), pago con
   amistad 20 (dice qué falta), aceptar la misión y, con amistad 60,
   la base sin lecho («Necesita un lecho libre…»).
4. Pone un lecho en la base, lo invita por amistad y comprueba que se
   mudó (`isRecruited`).
5. Vuelve a la base: aparece (`FarmController.handsShown`) y a los 30 s
   está trabajando (dice junto a qué estación).

Escribe **`recluta.txt`** («Prueba de reclutar: N bien, M fallas» y una
línea BIEN o FALLA por paso, con el mensaje del panel) y pide una foto
por paso en `estado.txt`: `recluta_1_aldeano`, `recluta_2_falta_amistad`,
`recluta_3_pago`, `recluta_4_mision`, `recluta_5_falta_lecho`,
`recluta_6_se_muda`, `aldeano_llega` y `aldeano_trabaja`; al final,
«fin». Primera corrida en `--release` (2026-12-11): 9 bien y 0 fallas;
Cairach, comerciante de una aldea a 2 800 u, se mudó y tejió en el
telar.

### 14.11 Casas en ladera (pedido del 2026-12-12)

En la prueba las casas de una aldea en ladera se veían torcidas y con
huecos. Las casas siempre van **verticales** (su marco sigue la
vertical del planeta); el desnivel lo tapa la piedra:

- **Zócalo de piedra**: el suelo se mide en 9 puntos (esquinas, medios
  de cada lado y centro, 0,05 × k más afuera que la pared). El zócalo
  baja hasta 0,3 × k bajo el punto más bajo y el piso queda 0,05 × k
  sobre el más alto, así el facetado del terreno no lo deja flotar ni
  entierra la pared. Es gris piedra (apenas del tono de la pared) con
  una **hilada de remate** más oscura bajo el piso.
- **Escalones**: si el suelo delante de la puerta (`Building.door`,
  medido a 0,35 × k de la pared) queda ≥ 0,05 × k bajo el piso, salen
  escalones de piedra hasta el suelo: uno cada ≤ 0,15 u, hasta 8.
- La pendiente máxima de las casas sigue en 0,35. Las torres de la
  plaza aceptan 0,6, como la muralla (con el muestreo fino, 1 de cada 5
  pueblos se quedaba sin torre).
- Sin draws nuevos: zócalo, remate y escalones van en la malla sólida.
- Foto: `--foto-casas <carpeta>` busca el asentamiento cercano con más
  desnivel bajo 3 casas y saca cada una de frente y de lado, con FPS y
  raster en `medidas.txt`.

## 16. Pueblos de verdad y casas con interior (pedido del dueño 2026-12-13, puntos 9 y 18; Borrador hasta que vea las fotos)

Pedido (`docs/TABLERO.md`, lista del 2026-12-13):

- **9**: los pueblos ya se generan bien; ahora se rehacen para que se
  vean como pueblos de verdad: calles, plaza, un pozo en el centro,
  huertas; vivos y acogedores, estilo Ghibli/Europa, bien apoyados en el
  terreno (nada flota ni se entierra).
- **18**: casas de los aldeanos en las que se entra como en Minecraft,
  **armadas con las mismas piezas del sistema de construcción**
  (`construccion.md` §5). «Nada de modelos aparte». Puerta que se abre;
  adentro lecho, mesa, cofre y luz cálida; el aldeano entra y sale
  según la hora.

### 16.1 La casa (`FolkHouses`, `villages/domain/FolkHouse.cs`, Dart puro)

- Cada edificio `house` de un asentamiento con gente (aldea, ciudad de
  la liga, caserío, pueblo y ciudad) es un **plano de piezas** del
  catálogo de construcción (`Pieces.all`, sin piezas nuevas) en el marco
  de la casa (`BaseFrame`, vertical como las obras del jugador). El
  lecho de paja (`Items.lecho`) es el del campamento.
- **Medidas** en celdas de la grilla (0,7 u, nivel 0,735 u): **fondo 2**
  (el techo a dos aguas es de una celda por faldón, §9.1 de
  construcción) y **ancho 3, 4 o 5**. Las casas de pueblo y ciudad de
  ancho 4 tienen a veces (35 %) **dos pisos**: escalera adentro, piso
  alto de tablas y el techo encima.
- **Frente**: la pared del lado de la calle (o de la plaza) lleva la
  puerta al medio (ancho impar) o en la segunda celda (par) y ventanas;
  atrás, ventanas alternadas con pared; los costados son hastiales.
- **Estilo por cultura** (pares de pared y techo que ya existen):

  | Estilo | Pared, ventana, puerta | Hastial y techo | Suelo | Culturas (techo de la cultura) |
  |---|---|---|---|---|
  | Madera | pared, ventana, puerta | hastial de madera, techo de paja | suelo de madera | a dos aguas, cadera, pagoda, palafito |
  | Ladrillo | pared y ventana de ladrillo, puerta | hastial de ladrillo, tejas | suelo de ladrillo | cúpula |
  | Sillar | pared y ventana de sillar, puerta | hastial de ladrillo, tejas | suelo de sillar | plano |
  | Adobe | pared de adobe, ventana y puerta redondas | hastial de madera, techo de paja | suelo de madera | cono |

  Una de cada cinco casas toma el estilo vecino (Madera ↔ Ladrillo,
  Sillar ↔ Adobe): el pueblo no sale todo igual.
- **Adentro**, contra la pared del fondo (la entrada y una celda junto a
  ella quedan libres para pasar):
  - el **lecho de paja** (× 2,45: mide 0,59 u, del tamaño del viajero);
  - **mesa** y **banco**;
  - **cofre**;
  - **farol** en un rincón: de noche alumbra con **luz de verdad**
    (§16.5).
  En la casa de dos pisos el lecho y el farol van arriba y la mesa,
  abajo.
- **Asiento en el terreno**: el mismo de los planos del jugador
  (`PlanSeat`, construcción §9.2): el piso va 0,02 u sobre el punto más
  alto de la huella (nada lo atraviesa); bajo cada celda donde el suelo
  queda más de 0,12 u abajo, **cimiento** de bloques de piedra hasta el
  terreno; si la puerta queda más de 0,15 u sobre el suelo de afuera,
  **escalera** de entrada (con cimiento). Si pide más de 2 bloques, la
  casa no va ahí y el planificador prueba otro lugar.
- **Determinismo**: todo sale de la semilla (un generador propio por
  casa, `seed × 7919 + aldea × 104729 + casa`); no se guarda nada.

### 16.2 El pueblo (`VillagePlanner._layout`)

- Las casas usan las medidas de la grilla (ancho = celdas × 0,7, fondo
  1,4 u) y miran a la calle o a la plaza como antes.
- **Plaza del pozo** en el centro de caseríos, pueblos y ciudades: el
  plano «Plaza del pozo» de construcción (losas, pozo de muro bajo,
  cuatro columnas, faroles y bancos), asentado igual que una casa. La
  pieza de la cultura (tótem, obelisco, menhir) queda en las aldeas de
  la liga.
- La plaza no se asienta con `PlanSeat`: cada pieza apoya en su propio
  suelo (el borde del pozo en el más bajo de sus puntas, hundido 0,03 u),
  así no flota en las lomas.
- **Faroles** a lo largo de las calles, cada ~6 u, alternando los lados.
- **Huertas** con **valla de tablas** (con portón) alrededor, en los
  caseríos (1–2) y en los pueblos (1–2, detrás de las casas). Sus
  vecinos trabajan ahí.
- Calles, mercado, sabio, torres y muralla, como en §14.10. Entre casa y
  casa de una calle queda un pasillo de 0,3–0,6 × k (0,7–1,5 u): cada
  casa se lee sola, nada de hileras pegadas.
- Adentro de la planta de cada casa no crece pasto (se esconden las
  teselas de hierba cuyo centro cae en la planta + 0,25 u).

### 16.3 La puerta

- Es la `puerta` (o `puerta_redonda`) de construcción, con su hoja
  (§7.3 de construcción). Se **abre sola** cuando el viajero o un
  aldeano llega a menos de 1,1 u del umbral y se cierra cuando no queda
  nadie: gira hacia adentro en 0,45 s con aceleración suave.
- Cerrada, la hoja choca (las mismas cápsulas de `PieceRecords.solids`).

### 16.4 Choques, pisos y cámara

- Las piezas de las casas (y de la plaza y las vallas) a menos de 40 u
  del viajero chocan como las de una obra: `PieceRecords.solids` en
  `flightWorld.obstacles` (paredes, marcos de puerta, hoja cerrada,
  muebles, cimiento).
- El piso de adentro (y la escalera de entrada y la de dos pisos) se
  pisa con `WalkSurfaces` (`flightWorld.floors`), con el golpe de
  cabeza contra el techo al saltar, como en las obras.
- **Cámara**: no atraviesa paredes (ya mira `obstaclePush`) ni el techo:
  el volumen entre el alto de pared y la cumbrera de cada casa cercana
  es sólido para la cámara (`flightWorld.cameraSolids`). En 3.ª persona
  adentro, la cámara se acerca al viajero.
- Mesa, banco y cofre chocan como en construcción; el farol y el lecho
  no (se pasa por encima del lecho).

### 16.5 Luz cálida

- De noche (y al atardecer) el farol de cada casa a menos de 60 u pide
  una **luz de verdad** (`LocalLightPicker`, `lighting.md`): naranja
  cálido (1, 0,66, 0,34), alcance 3,5 u, intensidad 2,2 con un parpadeo
  suave; entra y sale con el fundido de 0,5 s del elector. Los faroles
  de la calle piden la suya (alcance 5 u, intensidad 2,6). El elector se
  queda con las mejores según la calidad (4, 8 o 12).
- La pieza del farol, de noche, se aclara × 1,5 (como en las obras).
- Las ventanas brillan de noche como antes (cuadros cálidos detrás del
  vidrio), así el pueblo se ve habitado de lejos.

### 16.6 El aldeano entra y sale

- Su casa (`Villager.home`) es un punto **adentro**, junto al lecho. Sus
  caminos pasan por la puerta: casa → umbral → afuera → trabajo a la
  mañana; plaza → afuera → umbral → adentro a la noche
  (`Villager.indoors`).
- Adentro **se sigue viendo** (antes desaparecía en su casa): se lo ve
  por la puerta y las ventanas, de pie junto al lecho.
- Las horas son las de §6 (`Routine`); la puerta se abre a su paso.

### 16.7 Dibujo y presupuesto

- Las piezas se dibujan con sus mallas de construcción en una capa
  instanciada propia (`FolkHouseView`, el material `scenery.gdshader`
  enganchado a la luz del mundo): **dos niveles** (la pieza entera y su
  malla simple de ≤ 12 triángulos, `PieceMeshes.lod`) que se funden
  entre 60 y 80 u de la cámara; sombra solo el nivel cercano.
- Las casas a más de 150 u cargan solo el nivel simple. Cada
  asentamiento se desvanece entre su alcance − 200 u y su alcance.
  Todo entra con el fundido de 0,5 s del material: nada aparece de golpe.
- Un dibujo por tipo de pieza y nivel (no por casa): un pueblo usa
  ~25 tipos.
- Meta: 60 FPS en Baja con un pueblo de 14 casas a la vista (medido en
  release, en `medidas.txt` de la foto).

### 16.8 Pruebas (`pruebas/Features/Villages/FolkHouseTest.cs`)

- Toda pieza de una casa es de `Pieces.all` (o el lecho).
- No flota ni se entierra: en lomas de hasta 0,35, el piso queda sobre
  el terreno en toda la huella y cada celda del piso que queda más de
  0,12 u sobre el suelo tiene cimiento hasta él.
- Se entra sin trabarse: con la física de verdad (`probeWalk`) el
  viajero camina desde la calle, sube la escalera de entrada si la hay,
  cruza la puerta abierta y llega al lecho; con la puerta cerrada no
  pasa.
- La hoja abierta queda adentro de la casa.
- El mismo plano y la misma semilla dan las mismas casas.

### 16.9 Fotos (`--foto-pueblo <carpeta>`)

Busca el pueblo más cercano con casas y saca: el pueblo de lejos, la
plaza, una puerta abriéndose, el interior en 1.ª y en 3.ª persona y un
aldeano entrando a su casa al anochecer. Anota FPS y raster en
`medidas.txt`.

### 16.10 A todas las casas con puerta se entra (2027-01-01, dueño)

«Hay casas a las que podía entrar y hay otras a las que no.» El mercado, la casa del sabio
y la del maestro eran de adorno. Ahora son casas de piezas como las demás, con su puerta y
su interior, y afuera llevan lo que dice de quién son: el puesto, el farol o las banderas.
Usan su propio azar: nada más de la aldea cambia de lugar. Si el terreno no da para la casa
de piezas, queda la de antes (menos de 1 de cada 10). La torre de vigía no tenía por dónde
entrar y llevaba una puerta pintada: se quitó.

## 17. Casas con carácter (estilo aprobado por el dueño con imágenes, 2026-12-27; falta medir el costo)

Pedido: las casas de las aldeas y de los titanes «son muy simples y se ven
muy feas comparado con lo que puede llegar a construir un jugador».

### 17.1 Las casas (`TownHouses`, `building/domain/TownHouses.cs`, Dart puro)

Solo piezas de `Pieces.all`, puestas en la grilla como las pondría un
jugador: cada casa es un `Blueprint` que se puede copiar.

| Plano | Celdas | Piezas | Qué la distingue |
|---|---|---|---|
| `casa_granja` | 8 × 6 | 127 | L, ala de dos pisos, chimenea, huerto cercado |
| `posada` | 8 × 5 | 227 | galería con postes, piso alto volado, dos frentes altos, altillo |
| `casa_sabio` | 7 × 5 | 206 | torre de 4 pisos con balcón y aguja, casa de tierra al pie |
| `herreria` | 6 × 7 | 101 | taller abierto con fragua, vivienda de ladrillo |

El campamento del lomo del titán está en `colosales.md` §10.4.

### 17.2 Formas

- **Techo a 45°**: con caballete en x sobre un fondo de d celdas, la fila r
  (0 en el alero) va en el nivel `n + r` y su simétrica mira al revés. Con
  d impar, la del medio es cumbrera, en el nivel `n + d~/2 − 1` (nace
  donde termina la última fila).
- **Techo cruzado** de 2 celdas (los frentes): el faldón de la fila del
  frente gira 90° y en la fila siguiente va la esquina interior, que es el
  mayor de los dos planos: así los dos techos se cortan sin hueco.
- **Aguja** de n × n (n par): la vuelta r lleva cuatro esquinas exteriores
  y faldones entre ellas, en el nivel `n0 + r`.
- **Capas**: base de piedra, piso alto de otro material con vigas y postes
  de tronco a la vista, techo con alero y chimenea por fuera.

### 17.3 Reglas

- Ninguna pieza va donde ya hay otra (las vigas aparte).
- Todas se sostienen (`BuildSupport`) en plano y en pendientes de hasta
  0,25; los techos anchos llevan pies derechos adentro.
- `PlanSeat.doorsOf` da también las puertas que miran a un **patio** del
  plano (con piso de un lado y nada, o un camino, del otro): en ladera
  llevan su escalinata.

### 17.4 En las aldeas

- **Dónde** (`VillagePlanner`, después de colocar todo lo demás y con su
  propio azar: nada más se mueve): en pueblos, ciudades y aldeas, la posada
  y la herrería ocupan el lugar de la casa común más cercana a la plaza
  donde entren, la casa del sabio el de la suya y la granja el de la casa
  más lejana. En un caserío, solo la granja (60 %). En las ruinas, ninguna.
- **Cómo entran**: el frente queda en la línea de la casa que reemplazan;
  se prueban hasta 4 celdas a cada lado. No pisan calle, plaza, agua ni otro
  edificio; pueden llevarse hasta 2 casas comunes que queden debajo, si
  siguen quedando 4 o más (2 en un caserío). Si la ladera pide pilares o más
  de 1 u de cimiento, no se ponen ahí.
- **Se leen de las piezas** (`FolkHouse.grand`): techo para la cámara, techo
  para la lluvia, pasto escondido (solo bajo piso y camino: en el patio y el
  huerto hay pasto), y pisos altos. La escalera de mano de la torre se trepa
  como en las obras.
- **Todas las puertas tienen hoja** y se abren al acercarse, no solo la
  principal. El dueño y la rutina usan la principal, y cruzan el patio por
  `FolkHouse.approach`.
- Vallas, macetas, faroles y bancos del patio apoyan en el suelo.
- Vigas y hastiales de 45° no bajan su choque hasta el suelo: antes tapaban
  la puerta de abajo (también en las obras del jugador).
- Presupuesto: 60 FPS con el pueblo entero a la vista; la malla unida y el
  nivel simple son los de §16.7.

### 17.5 Pruebas (`pruebas/Features/Building/TownHousesTest.cs`)

Piezas del catálogo y dentro de la huella; ninguna repetida; ninguna suelta
en pendientes 0, 0,08, 0,15 y 0,25; escalones en las puertas de patio.

`GrandHouseTest.cs`: en llano y en tres laderas se entra caminando a
cada una, se llega al lugar del dueño, se sale, y la hoja cerrada no se
atraviesa; en el mundo de la semilla 42 hay de las cuatro y ninguna pisa a
otra casa. `TownHousesBuildTest.cs`: el jugador puede construirlas
enteras, pieza por pieza.

### 17.6 Verlas en el juego

- `--prueba-casas <carpeta>`: arma las cinco en el terreno de verdad con las
  reglas del jugador; lo construido y los FPS van a `casas.txt`.
- `--foto-pueblo <carpeta>` con `ALAS_FOTO_CASAS=1`: las de un pueblo, por
  fuera y por dentro. `ALAS_SIN_HUD=1` saca el HUD y las manos.
- `--foto-titanes <carpeta>` con `ALAS_FOTO_TITAN=campamento`: el del lomo.

## 18. Cada raza con su cuerpo (Aprobado con el diseño entero, 2026-12-31)

Hasta la 0.23.0 toda la gente era el mismo muñeco de conos, estirado y
teñido por raza, y al caminar no movía las piernas. Ahora cada raza se
reconoce **de lejos por la silueta** y de cerca por la cara y lo que lleva.

### 18.1 La forma (`FolkForm`, `src/Features/Villages/Domain/FolkForm.cs`)

Sale de la raza y la semilla; no se guarda. Lo alto y ancho siguen siendo los
de §14.1, pero repartidos: un Roqueño no es un Llanero aplastado, tiene la
cabeza grande y las piernas cortas; un Silvano, las piernas largas.

| Raza | Silueta | Cara | Lleva |
|---|---|---|---|
| Llaneros | la de siempre | orejas redondas, pecas | sombrero de paja de ala ancha, pañuelo |
| Roqueños | bajos y anchos, brazos gruesos | nariz grande, cejas gruesas, barba trenzada | hombreras de piedra, delantal de cuero |
| Silvanos | altos, finos, piernas largas | orejas largas en punta | cuernos de rama con hojas, capa de hojas |
| Mareños | cola de pez corta, descalzos | orejas de aleta, cresta, agallas | collar de conchas |
| Celestes | altos, cuello largo | copete de plumas, ojos claros | manto de plumas en los hombros |

Las **razas raras** arman la suya por semilla con las mismas partes más otras
que nadie de las cinco tiene (hocico, cuernos curvos, orejas de felpa, cola
larga, sombrero de hongo): dos rasgos de cabeza y uno de cuerpo, siempre
distintos entre las raras del mismo mundo.

Cada raza tiene **tres vestuarios**: túnica y pantalón, vestido largo con pelo
largo, y anciano (pelo blanco, hábito y bastón) para el sabio. El color de la
ropa es el de cada uno; el pelo cambia de tono por persona.

### 18.2 El dibujo (`FolkSkin`, `Data/`)

- Una sola piel (`criaturas.md` §4.6.1), como el viajero: nada de partes
  sueltas. Hasta 4 800 triángulos con todo lo que lleva puesto.
- Se arma en otro hilo la primera vez que hace falta; la gente entra con el
  fundido de siempre cuando su cuerpo está listo.
- Cada punto lleva a qué parte sigue (brazo, pierna, cabeza, ruedo, cola) y
  cuánto. **La placa la mueve** (`gente.gdshader`): paso con rodillas y brazos
  a contrapaso, trabajo con los brazos, cabeza que mira alrededor y ropa y
  cola que acompañan. La CPU solo da lugar, fase y qué hace.
- Copias por raza y vestuario: un pueblo son hasta 3 dibujos; una ciudad
  mezclada, hasta 18.
- La misma gente en las aldeas, en el campamento del titán y en tu base.
- **Pruebas** (`pruebas/GenteTest.cs`): misma semilla, misma gente; ninguna
  raza repite forma en 59 mundos; cuerpos en presupuesto, con los pies en el
  suelo y del alto de su raza. `--foto-gente <carpeta>` los pone en fila.

## 19. Cada raza con su pueblo (Aprobado con el diseño entero, 2026-12-31)

El mercado, la casa del sabio, el salón y las torres eran cajas lisas del
color de la cultura. Ahora dicen de lejos **quién vive ahí**.

### 19.1 El oficio (`FolkCraft`, `src/Features/Villages/Domain/FolkCraft.cs`)

| Raza | Edificios | Torre |
|---|---|---|
| Llaneros | entramado de madera, revoque y paja gruesa | campanario con campana |
| Roqueños | hiladas de piedra, contrafuertes, techo de losas, vetas que brillan | torreón de ocho lados con el fuego de la forja arriba |
| Silvanos | troncos vivos en las esquinas y copa de hojas | árbol hueco con dos plataformas y peldaños en caracol |
| Mareños | muro encalado en óvalo y techo de caracola | faro a franjas con lámpara |
| Celestes | paredes claras y tejas largas como plumas | aguja que se abre en un nido con alas |
| Raras con hongo | tallo y sombrero con lunares | hongo gigante con otros a los lados |
| Raras con cuernos | muro con franja y cuernos que lo abrazan | torre de seis lados coronada de cuernos |
| Las demás raras | tienda de pieles con costillas | andamio con una tienda arriba |

Los colores de la cultura se mezclan con los de la raza: dos pueblos de la
misma raza se parecen, pero no son iguales.

### 19.2 El dibujo (`FolkBuildings.cs`, `Data/`)

Perfiles girados, vigas y cajas. Hasta 2 600 triángulos por edificio, en la
malla del pueblo: ningún dibujo nuevo. El mercado tiene toldo a rayas y mesas
con cestas; el salón, dos estandartes; la casa del sabio, un farol. Choques:
los de siempre, por la huella.

### 19.3 Las casas de la gente

Siguen siendo **solo de piezas del jugador** (§17). El material sale de la
raza: sillar para Roqueños y Celestes, troncos para Silvanos, adobe para
Mareños; los Llaneros, el de su cultura. Una de cada cinco sigue siendo de
otro. La columna de sillar (que también construye el jugador) pasó de caja a
columna de verdad: basa, fuste con éntasis y capitel.

### 19.4 Las razas raras

Solo viven en caseríos, que no tenían torre: ahora llevan una chica, del lado
contrario al sendero, para que se note que ahí hay algo distinto.

### 19.5 Pruebas y fotos

`GenteTest.cs`: cada oficio arma sus tres edificios sin puntos rotos, desde
bajo el suelo y en presupuesto. `ALAS_FOTO_CASAS=1 ALAS_FOTO_RAZAS=0,1,…` con
`--foto-gente`: el pueblo de cada raza de lejos y desde la plaza.

### 19.6 Las calles (`FolkStreets.cs`)

Eran tablas lisas con un escalón en cada cruce. Ahora todas comparten **una
sola superficie** (en un cruce pesa más la calle cuyo centro está más cerca): tierra pisada con dos
huellas, tono que varía, orilla irregular que baja al pasto y piedras sueltas.
Una calle larga se sube por partes, como los edificios.

**Van a ras del suelo** (2026-12-31, el dueño: «¿por qué los caminos de las aldeas
están elevados?»). Eran planas de lado a lado y se apoyaban en lo más alto: en
ladera, la otra orilla quedaba en el aire, como un terraplén, y tapaba la plaza.
Ahora siguen el suelo también a lo ancho (`Village.StreetGround`: cinco alturas por
punto), y la hierba no crece encima (`VillageRoads`, con el mapa de
[grass_v2.md](grass_v2.md), «Bajo los pisos»); en la orilla se mete un poco.
El **empedrado de la plaza** también: lo tapaba la calle, y sus losas planas se
enterraban en la ladera. Ahora cada losa se inclina con su suelo
(`Village.PlazaGround`), en ciudades, pueblos y caseríos.

### 19.7 Volumen y material (pedido del dueño, 2026-12-31: «¿no crees que se ven planos?»)

- **Edificios** (`pueblo.gdshader`, `FolkSurface.cs`): cada cara dice de qué es
  en su UV (material × 256 + 128 + lo que corre; y = lo que sube). La placa
  dibuja por fórmula piedra en hiladas, tabla con veta, paja en capas, revoque
  con humedad, tela con pliegues, corteza, hoja, tierra y pluma, y con su
  relieve inclina la normal. El dibujo se apaga antes de medir menos que un
  píxel: no hace grano de lejos.
- **Rincones:** al armar la malla se cuenta, desde cada vértice, cuántos de 22
  rumbos tapa el propio edificio o el suelo, y ese tanto se oscurece. No cuesta
  nada al dibujar. Los edificios de raza ahora dan sombra.
- **Gente** (`gente.gdshader`): pliegues que caen del cinto y se arrugan en la
  cintura, mechones en el pelo, menos luz abajo que arriba y un filo de cielo en
  el contorno. Se funde entre 5 y 14 u.

**Medido** (exportado, 1080p Alta, RTX 5070, ciudad de los Mareños, vista
quieta: `ALAS_FOTO_QUIETO=11 WL_PARTES=5`): 96 FPS desde lo alto y 110–115 en la
plaza. Sin la malla de los edificios da lo mismo: pesan el pasto (~2,1 ms), los
árboles (~2,0 ms) y las sombras (~2,3 ms). Después se bajó
el costo del reflejo del agua: ~142 en la plaza (`rendimiento.md` §11).

## 20. La capital: una raza que llegó lejos (Borrador, 2026-12-31)

El dueño: «¿puede que alguna raza haya evolucionado tanto que tenga una ciudad
grande, grande?». Hoy la mayor tiene 40–60 casas, ~30 personas y ~22 u de radio.

- **En algunos mundos, no en todos**, y como mucho una: la semilla dice si una raza
  llegó tan lejos, cuál y por qué (su historia, `mundo_vivo.md` §18). En otro mundo
  de esa raza puede quedar solo la ciudad muerta.
- **Tamaño:** ~120 u de radio, 200 a 300 edificios y 100 a 150 personas.
- **Forma según la raza y el terreno**, no una cuadrícula agrandada: terrazas talladas
  en la montaña, árboles unidos por puentes, canales y muelles, agujas entre nubes.
- **En ladera** (del segundo video del dueño): casas una sobre otra, techos empinados,
  escalinatas y muros de contención. Sirve también para los pueblos de montaña.
- **Barrios:** puerta y mercado grande, talleres, casas, puerto si hay agua, jardines y
  arriba el palacio o templo. Se ve desde ~2500 u: nadie la marca en el mapa.
- **Para qué sirve:** es donde se acuñan las monedas y están los mejores herreros,
  restaurantes, gremios y encargos; cabeza de un reino cuando lleguen los reinos.
- **Costo:** de lejos, una sola malla por barrio que se funde con la de cerca; la gente
  ya se anima en la placa. Meta: 144 FPS adentro, a 1080p en Alta.
- **Orden:** primero una, de la raza que elija la semilla de prueba, con fotos y FPS.
