# Spec: Criaturas — genoma, cuerpo procedural, vida salvaje, doma y Códice

Estado: **Aprobado** (2026-12-05, «Sí, apruébalo»), con todas las
recomendaciones de §14: familias aves, zorros (Japón) y arrecife
(Polinesia); 15 entradas en esta fase; nombres de trabajo; habilidades
del ave en una fase 5b; skinning como plan A; tope de 48 activas con 12
en detalle; tecla J; la territorial solo amaga hasta la fase 6. Fase 5
del paraguas (`loop_criaturas.md` §19), que detalla §4.4, §5, §5.1 y
§7.0–7.3.

Pedido del dueño (2026-12-05): **algoritmos de generación de organismos
como en *Rain World***. Cada individuo sale de un genoma, con variación
dentro de su familia. El cuerpo se anima solo: cadenas de segmentos con
física, patas con cinemática inversa que buscan dónde pisar, columnas y
colas que ondulan, cabeza que mira. **Nada de animaciones hechas a
mano.** Se toma la *técnica* (cuerpos de círculos unidos por
restricciones, pasos que se planifican, cadenas de Verlet), nunca sus
criaturas ni su arte.

Base que ya existe y se reutiliza:
- `mount/domain/BirdGenome.cs`: genoma de aves por linaje (semilla →
  ave), paletas, tinte y saturación.
- `mount/data/BirdMesh.cs`: mallas facetadas como arreglos planos
  (`MeshArrays`), con helpers de elipsoides, troncos y plumas.
- `mount/presentation/BirdModel.cs` y `WingSpring.cs`: partes que
  se mueven con fórmulas y resortes.

---

## 1. Qué entra en la fase 5 (y qué no)

Entra:
1. El **genoma de criaturas** (§2) y las **tres familias de partida**
   (§3), con su lista del Códice reservada.
2. El **cuerpo procedural** (§4): esqueleto de cadenas, IK de patas con
   planificación de pasos, columnas y colas que ondulan, nado, cabeza que
   mira, respiración; malla con *skinning* desde el genoma.
3. **Vida salvaje** (§5): aparición por zonas, IA simple a 10 Hz,
   temperamentos, día y noche, LOD con fundido.
4. **Doma por vínculo** (§6) y **compañeras** (§7): seguir, llamar,
   sacar y guardar, montar, cambiar de montura sin bajarse; terrestres y
   acuáticas en el agua (§4.4 del paraguas).
5. El **Códice** (§8).
6. Estado serializable y pensado para la sala (§9).

No entra (va en otra fase):
- Pelear (zona, técnicas, elementos en uso): fase 6. Aquí cada especie
  ya **declara** su elemento y su temperamento, pero la territorial que
  desafía todavía no abre una zona: solo amaga y se aparta (§6.2).
- Sincronizar de verdad por la red: fase 7. Aquí se deja el formato y
  los tests de ida y vuelta (§9).
- Huevos y crías, resto del Códice hasta 151: fase 10.
- Trabajo en la base (`mundo_vivo.md` §5): fase 9. El genoma ya trae
  las aptitudes para no rehacerlo.
- **Habilidades del ave** (§4.5 del paraguas): la tabla de fases las
  puso en la 5, pero son otro sistema (efectos y física de vuelo). Mi
  recomendación es sacarlas a una **fase 5b** justo después (pregunta 4
  de §14).

## 2. El genoma

### 2.1 Tres niveles de semilla

Igual que las aves, todo sale de semillas; nunca se guarda una malla.

| Nivel | Semilla | Qué decide | Dónde vive |
|---|---|---|---|
| **Familia** | fija en el código | plano de cuerpo, motivos de su cultura (patrones, adornos), paletas posibles, rangos de cada rasgo | `CreatureFamily` (tabla de datos) |
| **Especie** | fija por número del Códice (`speciesSeed = hash(familia, número)`) | proporciones, número de patas y colas, forma de cabeza, paleta, elemento, temperamento típico, comida favorita, montura o no, aptitudes | `SpeciesGenome` (igual en todos los mundos) |
| **Individuo** | `hash(semilla del planeta, celda, ranura, ciclo)` o la del huevo | variación chica: ±8 % en proporciones, ±0,03 vueltas de tono, dónde caen las manchas, temperamento propio (70 % el típico), stats al azar (§4.6 del paraguas), **variante rara** (1 de cada 256: paleta alternativa de la familia) | `CreatureGenome` (16 bytes: especie + semilla) |

Regla: **dos lobos de la misma especie se reconocen como la misma
especie** y a la vez se distinguen. La variación del individuo nunca
cambia la silueta grande (número de patas, colas, tipo de cabeza): eso
es de la especie.

### 2.2 Plano de cuerpo

Cada familia elige uno o dos **planos de cuerpo**; el plano decide qué
cadenas tiene el esqueleto (§4) y cómo se mueve.

| Plano | Columna | Patas | Apéndices | Se mueve |
|---|---|---|---|---|
| `quadruped` | 5–9 eslabones | 4, de 2 huesos + pie | 1–9 colas (cadenas), orejas, bigotes | camina, trota, galopa; algunos trepan |
| `biped` (chicos) | 3–4 | 2 | brazos cortos, cabeza grande | camina a saltitos |
| `serpent` | 12–24 | 0 (o 2–4 cortas) | aletas o crestas a lo largo | ondula en S, nada |
| `fish` | 6–10 | 0 | aletas (cadenas cortas), bigotes | nada ondulando de lado |
| `manta` | 3–4 + 2 alas planas (rejilla de 3×4) | 0 | cola-látigo | aletea en ola, planea bajo el agua |
| `tentacled` | 2 (manto) | 6–8 tentáculos (cadenas de 8) | — | camina con los tentáculos o nada a chorro |
| `bird` | la de `BirdGenome.cs` | 2 | alas, cola | lo de hoy (§3.1) |

### 2.3 Rasgos (genes)

Todos son números en rangos de la familia (como `BirdGenome`):

- **Tamaño** (`size`): de 0,15 u (un espíritu chico) a 4 u (una ballena
  guardiana). Las montables miden ≥ 0,9 u de lomo (el viajero mide 0,2).
- **Perfil de la columna**: radio de cada eslabón, como una curva de 4
  puntos de control (cuello, pecho, cadera, base de la cola). Da
  barrigones, esbeltos o de pecho ancho con el mismo código.
- **Patas**: largo del muslo y la pierna, grosor, ancho del paso,
  forma del pie (almohadilla, pezuña, garra, aleta).
- **Colas**: cuántas (1–9), largo en eslabones, rigidez (0 = cinta
  suelta, 1 = cola tiesa), grosor en la punta, punta especial (llama,
  mechón, aleta, farol).
- **Cabeza**: largo del hocico, ancho, orejas (puntiagudas, redondas,
  caídas, ninguna), cuernos o astas (cadena rígida ramificada), bigotes
  (cadenas sueltas), ojos (tamaño y separación).
- **Piel**: paleta (base, vientre, marcas, ojos, brillo), patrón
  (degradé lomo-vientre, franjas, manchas, anillos, motivo de la
  cultura), cuánto brillo propio y dónde (colas, ojos, marcas).
- **Comportamiento**: temperamento (tímida, curiosa, territorial,
  dormilona), hora activa (día, noche, crepúsculo, siempre), si va en
  grupo (solitaria, pareja, manada de 3–6, cardumen de 6–20).
- **Juego**: elemento, comida favorita, montable (y de qué tipo: tierra,
  agua, aire), aptitudes de trabajo (`mundo_vivo.md` §5.1), stats base de
  la especie (los techos de §4.6 del paraguas).

### 2.4 Cómo se ve: facetado, de su cultura, nunca copiado

- Facetado como el terreno y las aves: anillos de 6–8 lados alrededor de
  cada eslabón, caras planas con color por cara, sin texturas.
- El **motivo de la cultura** se pinta en los vértices (colores por cara)
  con reglas de la familia: p. ej. marcas rojas de santuario en la cara
  y las patas (Japón), bandas geométricas en zigzag (Polinesia).
- Ninguna especie se basa en un diseño de otro juego o película. Se
  parte del **mito** (un zorro de varias colas, un guardián de agua) y la
  forma la decide el genoma. Antes de cerrar cada especie se le muestra
  al dueño una lámina con 6 individuos (§12, galería).

## 3. Las familias de partida

Recomiendo tres familias que cubren **los tres reinos** (aire, tierra,
mar) y **los planos de cuerpo** que más prueban la técnica (§2.2), cada
una de una cultura distinta.

| # | Familia | Cultura | Reino | Planos | Por qué esta |
|---|---|---|---|---|---|
| 1 | **Aves míticas** | Asia oriental (China, Filipinas, India) | Aire | `bird` | Ya existe; se suma al Códice como salvaje |
| 2 | **Zorros y espíritus del bosque** | Japón | Tierra | `quadruped`, `biped` | Cuadrúpedos con IK y colas múltiples: la prueba más dura del cuerpo procedural |
| 3 | **Mantas, guardianes y peces del arrecife** | Polinesia | Mar | `manta`, `serpent`, `fish`, `tentacled`, `quadruped` (tortuga) | Nado, buceo y montura acuática; anfibia (tortuga) para el agua ↔ tierra |

Alternativa para la 3: **Criaturas de río** (Japón/China: carpas-dragón,
tortugas de río), que vive en lagos y ríos cerca del inicio pero repite
cultura con la 2 (pregunta 1 de §14).

### 3.1 Lista reservada en el Códice (propuesta)

Los números son fijos en todos los mundos. En la fase 5 se hacen las
marcadas con **●** (15 entradas); las demás quedan reservadas con su
silueta y se hacen en la fase 10. Los nombres son de trabajo y
originales; el dueño puede cambiarlos.

**Familia 1 — Aves míticas (#001–#011)**

| # | Nombre | Idea del mito | Elemento | Montura | Fase |
|---|---|---|---|---|---|
| 001 | Pichón de brasa | cría del fénix | Fuego | Aire (pichón) | ● |
| 002 | Fénix de cintas | Fenghuang / Hō-ō | Fuego | Aire | ● |
| 003 | Pichón de corona | cría de garuda | Viento | Aire (pichón) | ● |
| 004 | Garuda | rey de las aves | Viento | Aire | ● |
| 005 | Hamsa | cisne de los lagos | Agua | Aire | 10 |
| 006 | Adarna | ave cantora | Luz | Aire | 10 |
| 007–011 | Aves chicas (golondrina de nube, garza de niebla…) | — | varios | no | 10 |

**Familia 2 — Zorros y espíritus del bosque (#012–#022)**

| # | Nombre | Idea del mito | Plano | Elemento | Montura | Fase |
|---|---|---|---|---|---|---|
| 012 | Brote | espíritu de árbol (kodama) | `biped` 0,15 u, cabeza que traquetea | Planta | no | ● |
| 013 | Colafarol | zorro joven, 1 cola con fuego frío | `quadruped` 0,35 u | Fuego | no | ● |
| 014 | Trifarol | zorro de 3 colas | `quadruped` 0,7 u | Fuego | no | ● |
| 015 | Nuevefaroles | zorro de 9 colas, sabio | `quadruped` 1,3 u | Fuego/Luz | **Tierra** | ● |
| 016 | Tamborín | tanuki barrigón que tamborilea | `quadruped` 0,5 u | Tierra | no | ● |
| 017 | Guardasantuario | perro-león de los templos (komainu) | `quadruped` 1,4 u | Piedra | **Tierra** | ● |
| 018 | Filoviento | comadreja de viento (kamaitachi), columna larga | `quadruped` 0,4 u, 9 eslabones | Viento | no | 10 |
| 019–022 | tejón de musgo, mariposa-farol, ciervo de cedro… | — | — | — | — | 10 |

**Familia 3 — Mantas, guardianes y peces del arrecife (#023–#033)**

| # | Nombre | Idea del mito | Plano | Elemento | Montura | Fase |
|---|---|---|---|---|---|---|
| 023 | Chispa de arrecife | peces que van en cardumen | `fish` 0,12 u, cardumen de 10–20 | Agua | no | ● |
| 024 | Raya de marea | manta joven | `manta` 0,8 u | Agua | no | ● |
| 025 | Manta del velo | manta grande que lleva al viajero | `manta` 2,4 u | Agua/Viento | **Agua** (nada y bucea) | ● |
| 026 | Honu anciana | tortuga sabia que guía a los navegantes | `quadruped` 1,2 u, patas-aleta | Agua/Tierra | **Agua y tierra** (lenta en ambas) | ● |
| 027 | Guardián de la bahía | guardián de agua (taniwha) | `serpent` 3,5 u, 18 eslabones | Agua | **Agua** (rápida, bucea hondo) | ● |
| 028 | Tejecoral | pulpo que teje arrecifes | `tentacled` 0,6 u | Agua/Planta | no | 10 |
| 029–033 | cangrejo-concha, ballena guardiana… | — | — | — | — | 10 |

Así la fase 5 deja: **2 monturas de tierra** (zorro de 9 colas,
guardasantuario), **3 de agua** (manta, honu, guardián) y las aves que
ya vuelan. Seis planos de cuerpo probados: `bird`, `quadruped`,
`biped`, `fish`, `manta`, `serpent`.

### 3.2 Dónde viven

Hasta que la fase 4 reparta continentes y regiones, cada familia usa el
bioma: zorros y espíritus en **bosques y sus claros** (de noche, más
faroles); aves en **picos y acantilados**; las del arrecife en **mar
poco profundo cerca de la costa** (≤ 25 u de hondo) y el guardián en
**bahías y desembocaduras**. Cuando exista la región cultural
(`mundo_vivo.md` §6.0), la familia vive en la suya y, más rara, en las
vecinas.

**Montura de agua en la costa** (2026-12-08): además, la ranura de la
orilla (§5.1.1) asegura monturas de agua o anfibias en pantanos,
orillas y bahías, para que conseguir una no dependa de la suerte.

## 4. El cuerpo procedural

### 4.1 La idea (la técnica de *Rain World*, en 3D)

Una criatura **no tiene animaciones**: tiene un **cuerpo físico** hecho
de **eslabones** (esferas con masa y radio) unidos por restricciones, y
un **cerebro** que solo decide *a dónde* quiere ir y *a dónde mira*. El
resto sale solo:

```
cerebro (10 Hz) ──► meta: posición, rumbo, velocidad, punto de mirada
        │
        ▼
locomoción (60 Hz fijo) ──► empuja la cabeza/pecho hacia la meta
        │
        ▼
cuerpo (Verlet, 60 Hz fijo) ──► la columna sigue, la cola arrastra,
        │                         las patas buscan dónde pisar (IK)
        ▼
huesos ──► matrices de skinning ──► una malla por criatura en la GPU
```

### 4.2 Cadenas de eslabones (Verlet)

- Cada cadena (columna, cola, cuello, tentáculo, bigote, cinta) es una
  lista de puntos con **integración de Verlet** (posición actual y
  anterior, sin velocidades guardadas).
- Paso fijo de **60 Hz** (`dt = 1/60`), independiente de los FPS, con
  **interpolación** entre los dos últimos pasos al dibujar (regla de la
  física a paso fijo). Más de 4 pasos atrasados → se descartan (nunca se
  acumula la espiral de la muerte).
- Restricciones, en este orden, **3 iteraciones** por paso:
  1. **Distancia** entre eslabones vecinos (largo fijo).
  2. **Ángulo** máximo entre tramos (rigidez del gen, p. ej. 25° una
     cola tiesa, 70° una cinta).
  3. **Suelo y agua**: ningún eslabón por debajo del terreno + su radio
     (consulta a `FlightWorld`, ver §4.7); en el agua, empuje hacia
     arriba según la densidad de la especie y arrastre ×4.
- Fuerzas: gravedad, arrastre del aire, **viento** del clima (las colas y
  bigotes se mecen con él) y un **resorte hacia la pose de reposo**
  (cuánto quiere la cola volver a su curva natural).
- La **columna** no es libre: el pecho lo mueve la locomoción y los
  demás eslabones lo siguen («sigue al líder» con las restricciones). Por
  eso al girar el cuerpo se curva solo y la cola barre detrás.

#### 4.2.1 Tope de la columna entera (2026-12-09, pedido del dueño)

El dueño: «todavía se siguen dando vuelta, el cuello como que hace 360
grados. Probablemente tienen muchas particiones en la columna». La
columna es una sola cadena desde la cabeza (eslabón 0), con un tope de
0,45 rad por eslabón y ninguno para la curva entera: con 8–12 eslabones
la cabeza podía quedar a 200–300° de la cadera.

- **Tope total** (`VerletChain.maxTotalBend`): ningún tramo puede
  quedar a más de ese ángulo del primero (el del cuello). Se aplica
  después del tope por eslabón, en la misma pasada. Así la curva
  entera queda acotada, tenga los eslabones que tenga.
- **Con patas: 100°** (`CreatureBody.legBodyBend`), cuello incluido.
  La cabeza ya tenía sus topes de giro y cabeceo respecto del cuerpo
  (`HeadAim`, §4.5.4). Sin patas (serpientes, peces), sin tope: se
  enroscan.
- Sin amortiguación extra: un arrastre relativo (`relativeDrag`) de 3–6 %
  metía saltos al andar en el bípedo y en la de nueve colas
  (`body_quality_test`). Lo que estabiliza es el tope total, el lomo
  estirado nadando y, montada, mirar hacia el jinete (§7.3.8).
- No hay torsión que acumular: los marcos salen de las posiciones y del
  «arriba» del suelo en cada paso.
- No se bajó el número de eslabones: con el tope total, los que sobran
  ya no se enroscan y la malla queda suave.
- **Test** (`SpineLimitTest.cs`): cada especie con patas, 60 s de
  giros al azar de hasta media vuelta cada medio segundo, a pie y en
  agua honda. Ningún tramo pasa de 100° del primero y no hay NaN.

### 4.3 Patas: IK de dos huesos y pasos que se planifican

Cada pata tiene **cadera** (pegada a un eslabón de la columna), **dos
huesos** (muslo y pierna) y **pie**.

- **IK analítica de dos huesos** (ley del coseno): dada la cadera y el
  objetivo del pie, la rodilla queda en el plano que apunta hacia
  adelante (codo hacia atrás en las delanteras de los cuadrúpedos, como
  los animales de verdad). Si el objetivo no alcanza, la pata se estira
  recta hacia él.
- **Planificación de pasos** (lo que hace que *busque dónde pisar*):
  - Cada pie tiene un **punto ideal**: debajo de la cadera, adelantado
    según la velocidad (`v × tiempo de apoyo / 2`).
  - Mientras está apoyado, el pie **no se mueve** del suelo. Cuando el
    punto ideal se aleja más que el **largo de paso** (gen ×
    velocidad), el pie **levanta**.
  - Elige el nuevo apoyo: proyecta el punto ideal al terreno (consulta
    de altura y normal). Si cae en agua honda, en una pendiente de más
    de 50° o dentro de una roca, prueba 4 puntos cercanos y toma el
    mejor. Así los pies se apoyan en las piedras y suben escalones.
  - El pie viaja en **arco** (altura del arco ∝ largo de paso) en un
    tiempo de vuelo que baja con la velocidad.
  - **Coordinación**: una pata no levanta si su pareja diagonal (o la
    del mismo lado, según el andar) está en el aire. De ahí sale el
    andar al paso, de a una. El trote y el galope van a su hora del
    ciclo (§4.3.0). La regla cambia con la velocidad: `v / largo de
    pata` > 0,8 → trote; > 1,8 → galope.
- **El cuerpo se apoya en las patas**: la altura y la inclinación del
  pecho y la cadera salen del promedio de los pies apoyados (en una loma
  el cuerpo se inclina con ella; al subir una piedra se levanta).
- **Cansada o con hambre** (§4.2–4.3 del paraguas): paso más corto,
  cabeza baja (sale del mismo IK con otros números).

#### 4.3.0 Correr no es caminar rápido: zancada y galope (2026-12-10, pedido del dueño)

El dueño: «es como que solo caminan muchísimo más rápido… pasito,
pasito, pasito… que sea la velocidad, no que entre más rápido sean los
pasitos». Antes el largo de paso dejaba de crecer a `v / pata = 3`. Desde
ahí, más rapidez era solo pasos más seguidos: una montura corriendo daba
5–6 pasos por pata y por segundo. Ahora (`StepPlanner`, misma regla que
el viajero, `flight.md`, `Gait`):

- **Cadencia** (ciclos de cada pata por segundo, `cyclesFor`):
  - Al paso, como antes: `r / (0,45 + 0,25 r)`, con `r = v / largo de
    pata`.
  - Desde el trote (`r > 0,8`) crece con la potencia 0,32 de la rapidez:
    al doble, × 1,25.
- **Zancada** (`strideFor`): lo que avanza la pata en un ciclo, `v /
  cadencia`. Es de donde sale la rapidez.
- **Apoyo** (`dutyFor`): la parte del ciclo con el pie en el suelo. Es
  0,65 al paso y baja a 0,4 al galope. El apoyo nunca mide más de 0,9 ×
  la pata (`contactMax`); lo que sobra de la zancada se hace volando.
  - El pie pisa medio apoyo adelante de la cadera y despega medio apoyo
    atrás (`leadFor`).
  - El vuelo dura lo que queda del ciclo: zancada larga volada, no
    arrastrada.
- **Trote y galope a su hora**: cada pata despega en su momento del
  ciclo (`touchAt`) para pisar en su tiempo.
  - Al trote, en diagonal.
  - Al galope, tres tiempos, «ta-ta-tam»: una trasera; la otra trasera
    con la delantera opuesta; la delantera que guía. Después hay una
    fase con las cuatro en el aire, en que el cuerpo sube un poco.
  - A saltos (liebres, gacelas): las traseras juntas y después las
    delanteras.
  - Al paso sigue la regla por distancia de arriba (de a una), y sin
    moverse (girando en el lugar) también.
  - Si una pata queda muy atrás (más de 2,2 zancadas, un tirón), levanta
    igual.
- **El pie en vuelo**:
  - El arco sube con la zancada, a lo más 0,3 × la pata (más alto, el
    pie llegaba a la cadera y la rodilla se doblaba de golpe).
  - En los pasos de trote y galope nunca baja del suelo: pasa sobre las
    lomas.
- **Volando y nadando las patas no galopan**: usan el vuelo y el adelanto
  del paso de siempre.
- **Quieta no da pasos en el lugar**:
  - La distancia al punto ideal se mide en planta. Su altura es la del
    plano aproximado del suelo y en una loma no es la real.
  - Sin moverse, una pata pide 1,6 zancadas de distancia y 1 s apoyada
    antes de dar otro paso. Antes, en una loma, el vaivén de cada paso
    movía el ideal y una pata pisaba sin fin.
- **Menos vaivén**: corriendo, el cuerpo baja la mitad que al paso con
  cada pata en el aire (0,03 en vez de 0,06 × la altura de pie).
- **Transiciones suaves**: la histéresis de los andares sigue igual.
  Además, el tiempo de vuelo y el adelanto del pie se mezclan desde el
  paso hasta un trote franco (`r` de 0,8 a 1,2).
- **Las pisadas suenan al pisar** (`audio.md` §10.2): cada apoyo de la
  montura es un golpe suave, así el galope suena con su ritmo.
- **Test** (`CreatureCadenceTest.cs`):
  - La regla: al doble de rapidez, la cadencia sube × 1,2–1,3 y la
    zancada, más de × 1,5.
  - En el cuerpo, en todas las de patas no acuáticas, corriendo a la
    mitad y al total de su rapidez de montura: la cadencia medida sube a
    lo más 1,4 × lo que manda la rapidez lograda. Medido: × 1,20–1,31, y
    2–3,4 ciclos por segundo a toda carrera.
  - Al galope, las de cuatro patas pasan tiempo con las cuatro en el
    aire.

#### 4.3.2 Salto con su propia animación (2026-12-10, pedido del dueño)

El dueño: «cuando salta sigue con la animación de correr… animación de
salto. Todos los animales». Antes, al saltar montado, la criatura
entera subía rígida con las patas en pose de correr. Ahora el que la
lleva pone `CreatureBody.lift`: cuánto va lo dibujado sobre su apoyo.
Lo ponen el jinete que saltó (`_seatRider`) y el saltito de destrabarse
(`_hopOffset`). El cuerpo acomoda las patas:

- **Impulso**: al despegar, las traseras siguen en el suelo
  `pushTime` = 0,12 s (en lo dibujado, empujan) y las delanteras se
  recogen enseguida. En las de dos patas empujan las dos. Empujan desde
  el suelo bajo donde estaban: corriendo, alguna iba en el aire de su
  paso y antes se quedaba colgada ahí (el Cangrejo-concha).
- **Subiendo**: patas recogidas bajo el vientre. Las delanteras van
  hacia atrás y las traseras hacia adelante, a media altura de la
  cadera (como mucho media pata).
- **Cayendo**: se estiran hacia el suelo que viene, hasta casi rectas.
  Las delanteras, un poco adelante.
- **Aterrizaje**:
  - Las patas bajan al suelo en un instante, primero las delanteras
    (0,05 s; las traseras, 0,09 s).
  - El lomo carga el peso: baja hasta 0,18 × la altura de pie y se
    repone en `absorbTime` = 0,35 s.
  - En el aire y al aterrizar el lomo no se apoya en las patas
    recogidas, sino en el suelo.
  - La cabeza baja la mitad que el lomo (`landHead` = 0,5). Sin bajar,
    el cuerpo cabeceaba hacia arriba al aterrizar (el Onagro hasta 26°);
    bajando igual, la nariz se clavaba (el Tapir hasta 22°). Con la
    mitad, ninguna montura pasa de 10,3°.
- **Sin encabritarse** (2026-12-11, prueba del orquestador: «se para
  casi vertical, como canguro»): la cabeza buscaba su altura sobre los
  pies (`_feetHeight`) y, con las patas recogidas, subía media pata
  mientras el lomo se apoyaba en el suelo. El cuerpo se empinaba hasta
  54° (Nuevefaroles) y 69° (Ciervo de cedro). En el aire de un salto, la
  cabeza también se mide sobre el suelo: ahora el lomo se inclina como
  mucho 5,5° en el aire.
- **Corriendo cuesta arriba salta igual** (2026-12-11): en la ladera del
  lago el salto corriendo subía 0,18 u contra 1,79 u quieto. En el llano
  la física salta igual corriendo que quieta. Cuesta arriba, al despegar
  se perdía lo que subía por la cuesta, y el suelo subía debajo del
  salto (con pendiente 0,7, 0,26 u en vez de 1,54). Ahora al despegar se
  conserva el 80 % de esa subida (`FlightPhysics._slopeClimb`; cuesta
  abajo no resta; tope: la rapidez). Con pendiente 0,4 y 0,7 salta entre
  0,95 y 1,35 veces lo de quieta. Vale también a pie (`flight.md`).
- Volando y nadando no hay salto de patas: las voladoras ya recogen las
  suyas, y las acuáticas no tienen.
- **Test** (`CreatureJumpTest.cs`), en todas las de patas que no son
  aves ni acuáticas, quietas y corriendo, con un salto de 0,7 s tan alto
  como media pata:
  - Al despegar, una trasera sigue en el suelo dibujado.
  - Subiendo, todos los pies van más arriba que de pie.
  - Al aterrizar, el lomo baja (salvo las de vientre a ras, que no
    tienen dónde) y las patas apoyadas quedan en el suelo.
  - No hay NaN.
  - Con un salto alto como el del juego (2 patas en 0,9 s), el lomo no
    se inclina más de 12° en las monturas, ni más de 20° en las chicas de
    columna corta.
- **Test** (`SlopeJumpTest.cs`): Carnero, Jaguar y Ciervo, corriendo
  en el llano y cuesta arriba (0,4 y 0,7), saltan entre 0,95 y 1,35
  veces lo de quietas; a pie, cuesta abajo, al menos el 90 % del llano.
- **Fotos** (`--foto-salto <carpeta> [--jinete 40,46,21]`, `RiderPhoto`):
  - Busca un llano cerca: 32 u en línea recta sin agua, con la tierra a
    ±0,4 u de la del principio, también 3 u a cada lado.
  - Ahí monta la especie pedida y comprueba que es ella. `debugSummon`
    elegía la nueva como si estuviera en agua honda: una de tierra no se
    elegía y V sacaba la guardada de antes (salía siempre el
    Nuevefaroles del jugador 7).
  - Salta quieta y después corriendo por ese rumbo.
  - En cada instante (despegue, subiendo, arriba, cayendo, aterriza) el
    mundo se para 1,2 s, como el parón de un golpe (`slowTime`), y sale
    la foto de lado. El reloj del salto no cuenta lo parado.
  - La cámara va de lado, a 6 + 3,5 × tamaño u, mirando a media altura
    del salto: entra entera.
  - En `medidas.txt`: el alto del salto, cuánto bajó el lomo al
    aterrizar y si hubo NaN.

#### 4.3.3 Patas quietas en el aire (2026-12-13, pedido del dueño)

> «En el aire que no se muevan las patas de las criaturas, o muy poco.»

Vale para todas: las que vuelan (montadas o en la pelea), el ave del
jugador y las que planean o saltan.

- **Sin paso**: en el aire las patas no hacen el ciclo de caminar ni el
  de galope (`CreatureBody._flyLegs`; el planificador de pasos no corre).
- **Recogido al despegar**, en ~0,3 s (`legTuckTime`): dobladas y sueltas
  bajo el cuerpo, como un caballo en pleno salto (`airFoot`). Las de
  adelante, plegadas bajo el pecho; las de atrás, un poco más atrás y más
  largas. Las de dos patas, como las de atrás. La pose va en los ejes del
  cuerpo: si la nariz sube o baja, las patas la siguen.
  - Las de pezuña y garra pliegan también la caña hacia atrás: 70° las de
    adelante y 34° las de atrás (`airCannonFront`, `airCannonHind`).
  - Hasta el 2026-12-23 las de atrás iban estiradas a −57° con la caña
    vertical: parecían tablas y los codos asomaban sobre el lomo. El
    dueño: «se ve super raro las patas estiradas».
- **En vuelo** solo se balancean con la inercia: la aceleración del
  cuerpo (aleteo, arranque, giros) mueve un resorte amortiguado con tope
  de 0,04 rad (~2,3°) a cada lado (`legSwayMax`).
- **Al aterrizar**: si toca el suelo en menos de 0,4 s
  (`legReachTime`: la cadera más baja que el largo de la pata más lo que
  baja en 0,4 s), se estiran hacia el suelo, algo adelante. Al posarse,
  `_landFeet` las apoya una por una y retoman el paso.
- El salto (§4.3.2) ya recogía las patas; no cambia.
- **El ave del jugador** (`BirdModel`): recogidas hacia atrás en ~0,3 s,
  balanceo de pocos grados por el aleteo y el alabeo, y bajando a menos
  de 0,6 u + 0,4 s de caída del suelo se estiran hacia él.
- **No se despegan** (2026-12-23): hecho el 13 en otra rama, llegó a
  `obra-v3` cuando el dueño lo volvió a ver («las patas se despegan mucho
  y se mueve raro»). El paso seguía corriendo en el aire: cada pie quedaba
  clavado atrás y saltaba a alcanzar el cuerpo. En las aladas generadas,
  volando a 11 u/s, el pie más lejano pasa de 2,3–3,2× su distancia de pie
  a ≤ 1,5× (`air_legs_attached_test`).

#### 4.3.4 Por el aire de verdad (2026-12-23, pedido del dueño)

> «Las patas se despegan mucho y se mueve raro.»

Montada y planeando, el cuerpo seguía corriendo por el suelo y se
dibujaba subido: copiaba cada loma que pasaba por debajo.

- **Planeando, el cuerpo va en el aire** con el jinete (`liftOff`), igual
  que volando. En un salto corto sigue como antes (§7.3.2).
- **El lomo va pegado al jinete**: por el aire se sigue también la
  altura, y se apunta a la silla (`saddleRise`), no a los pies. El
  jinete se endereza 0,65 rad (`glideSitUp`): agachado se metía en el
  cuello.
  Se endereza según cuánto va por el aire (`airAmount`, suave), no según
  las alas: volando, «planea» se prende entre aletazos y el jinete
  cabeceaba ~27° dos veces por segundo (medido con `--foto-vuelo`, §20.9.6);
  y en las de membrana o vela, sin alas de plumas, no se enderezaba
  (`AirSitTest.cs`).
  Cayendo rápido el lomo también va a nivel (`_levelInAir` frena solo
  lo que se mueve distinto de la cabeza, §20.9.6).
- **En el aire, «arriba» es la vertical** (`LocalGround.levelOut`), no la
  inclinación del suelo de abajo. A menos de dos cuerpos de altura (largo
  del lomo + altura de pie) vuelve de a poco la inclinación real, y a
  menos de uno manda ella: roza lomas sin hundirse y se posa derecha.
- **De un salto al aire** no hay aterrizaje: los pies no buscan el suelo.
- **Te bajas en el aire**: ella baja planeando sola y no se la salta al
  suelo. Por el aire no se cambia de montura.
- Medido sobre lomas de ±0,8 u a 9 u/s (`air_level_test`): el lomo se
  sacudía 850–1050°/s; ahora 0. La inclinación queda a menos de 8° de su
  postura de pie.
- **Prueba** (`AirLegsTest.cs`): volando 8 s con arranque, aleteo
  (sube y baja a 1 Hz) y un giro, pasado el recogido la pata se mueve
  ≤ 5° (mide ~3–4°; antes, con el paso, daba vueltas enteras). Las de
  atrás quedan a menos de −35°; al bajar se estiran antes de tocar.
- **Fotos**: `despues_patas_pesada_de_lado` y `despues_patas_ave_de_lado`
  (`--foto-voladoras`).

#### 4.3.5 Rodillas que no se cruzan (2026-12-24)

Itor (garra, patas de 1,36 u con 1,09 u de lomo) se paraba con las
patas en X: la rodilla delantera dobla hacia atrás, la trasera hacia
adelante, y con 0,63 u entre hombro y cadera las dos se juntaban. Venía
de antes de los cambios de vuelo (está igual en obra-v3), y por dos
causas que se suman:

- **A 0,85 × la pata cada rodilla sale ~0,44 u** de su cadera: más de
  la mitad del espacio entre caderas.
- **El lomo se hunde al medio**: el soporte baja 10 % hacia el anca en
  las de garra y la gravedad contra el resorte quita otro ~4 % de la
  pata. Las caderas quedaban a 1,0 u con 1,35 u de pata.

La regla (`CreatureBody.standFor`, Dart puro): de pie, en una cuadrúpeda
de dos huesos (ni pezuña ni ave), cada rodilla sale a lo más **0,4 ×
el espacio entre caderas**. Si a 0,85 se pasaría, la altura de pie sube
lo justo (búsqueda binaria), con tope 0,97 × la pata. Esa altura es
**piso de todo el lomo** (`_standMin`, más el 4 % que se hunde): la
caída hacia el anca ya no la baja. La silla sube con ella
(`MountTuning.saddleHeight` usa `CreatureBody.uncrossedStand`,
guardada por individuo). Las demás no cambian.

- Cambia a 6 de 258 cuadrúpedas (el Códice y tres planetas): Itor va a
  0,93 × la pata y el lomo queda a 1,29–1,36 u (antes 0,96–1,32).
- **Prueba** (`UncrossedKneesTest.cs`): en todas las cuadrúpedas de
  dos huesos, a 2 s de pie, la rodilla delantera va delante de la
  trasera de su lado; en las que cambian, el centro del lomo queda a lo
  más 0,15 u (o 12 % de la pata) de la silla menos el radio del lomo.

#### 4.3.1 Hombros proporcionales (2026-12-07, pedido del dueño)

Antes las delanteras colgaban de un eslabón fijo (el 25 % de la
columna) a 0,75 × su radio de lado: quedaban juntas, cerca del anca, y a
veces en el cuello. Ahora:

- **El hombro va detrás de la cabeza y el cuello.** Su distancia desde la
  nariz es `largo × (0,16 + 0,45 × cuello)`, nunca menos de 1,3 × el radio
  de la cabeza. Se limita al **20–42 % del largo**. Cae entre dos
  eslabones: se interpola, no se redondea.
  - Cuello corto (0,05): ~20 %. Cuello medio (0,25): ~27 %. Cuello largo
    (0,4): ~34 %.
  - Las cabezonas de cuerpo corto quedan en el tope del 42 %.
- **De lado, al ancho del pecho**: 0,85 × el radio más ancho de la mitad
  delantera. Las caderas, a 0,8 × el más ancho del anca.
- Entre hombro y cadera queda **al menos el 55 % del largo**.
- La malla no cambia de reglas: las patas salen de los marcos de muslo y
  pierna, que ya nacen en el hombro nuevo.
- Pruebas: `pruebas/Features/Creatures/ProportionsTest.cs` (hombros,
  ojos y cuello).

### 4.4 Nado y ondulación

- **Peces, serpientes y el guardián**: a cada eslabón de la columna se le
  suma un desvío lateral
  `A(s) · sin(k·s − ω·t)`, con `s` la distancia desde la cabeza,
  amplitud `A` que crece hacia la cola y `ω` proporcional a la
  velocidad. En tierra, la serpiente avanza **en S** siguiendo el
  camino de la cabeza (sigue al líder sobre un rastro de puntos).
- **Mantas**: cada ala tiene 3 articulaciones de la raíz a la punta,
  puestas con fórmula (no con Verlet: no hace falta física para una ola
  regular): la altura es `sin(ω·t − k·x)` con amplitud que crece hacia la
  punta; el centro queda firme.
  Al planear bajo el agua la ola se calma.
- **Tortuga**: patas-aleta que reman en el agua (barren hacia atrás en
  el plano del cuerpo) y caminan torpes en tierra (mismo IK, paso corto).
- **Siempre casi horizontal en el agua** (corrección del dueño: las
  serpientes quedaban verticales, con la cabeza abajo):
  - La velocidad pedida se aplana: lo vertical no pasa de
    `0,25·|horizontal| + 0,08·tamaño` (rampa de ~15°, nunca en picada),
    aunque el cerebro pida huir hacia arriba.
  - Hay una franja cómoda de profundidad (ni rozando el fondo ni
    asomada). Dentro de ella no hay empuje, así que en reposo no deriva;
    fuera, vuelve despacio.
  - Flotación y arrastre por eslabón: cada eslabón sumergido va hacia la
    altura de la cabeza (resorte de 20/s), pierde la mitad de su
    velocidad vertical y casi todo lo que se mueve distinto de la
    cabeza. El cuerpo sigue el camino de la cabeza, sin latigazos.
  - La ondulación es solo de lado (en el plano), nunca hacia arriba.
  - La mirada de las acuáticas tiene topes más chicos (±70° de lado,
    ±20° arriba y abajo).
  - Test: 30 s con órdenes muy verticales; ningún tramo a más de 20° de
    la horizontal y la cola nunca sobre la cabeza.
- **Cardumen**: los peces chicos usan *boids* (separación, alineación,
  cohesión, huir del jugador) a 10 Hz y solo ondulan; no tienen esqueleto
  completo (§4.8).

### 4.5 Cabeza que mira, respiración y detalles vivos

- **Mirada**: el cerebro da un punto de interés (jugador, comida, otra
  criatura, ruido). El cuello gira hacia él con un **resorte** (rápido
  pero sin saltos) y con topes (§4.5.4: ±80° de lado, 40° arriba y 50°
  abajo); si pasa del tope, gira el cuerpo. Los ojos van primero, la
  cabeza después.
- **Respiración**: el pecho se infla y desinfla (escala del eslabón ±3 %)
  a un ritmo que sube con el cansancio.
- **Orejas, bigotes, colas y cintas**: cadenas sueltas con poca rigidez:
  reaccionan solas al giro, al viento y a los saltos.
- **Gestos** (no son animaciones: son metas para el mismo cuerpo): bajar
  la cabeza a comer, sentarse (la cadera baja, las traseras se pliegan),
  dormir enroscada (la columna se curva con un resorte hacia un círculo),
  sacudirse al salir del agua (la columna oscila rápido 0,6 s), apoyar la
  cabeza en la mano del viajero (§6.3).

### 4.5.1 El mismo cuidado que las aves (en cada plano de cuerpo)

- **Peso al pisar**: mientras una pata va en el aire, el cuerpo baja un
  poco (hasta 6 % del alto, más a mitad del paso).
- **Patas con peso**: un animal grande mueve las patas más despacio (el
  paso dura hasta 1,6× más con patas largas).
- **Rodillas**: el polo del IK está en el plano de la pata (perpendicular
  a cadera→pie), así que la rodilla no da la vuelta cuando el pie pasa
  muy adelante al galope. La rodilla nunca baja del suelo.
- **Lomo**: va con el cuerpo. Se amortigua lo que se mueve distinto de la
  cabeza, así que al girar el anca no se bambolea.
- **Colas con inercia que no se disparan**:
  - Tope de velocidad relativo a la raíz y arrastre relativo (35 % por
    paso).
  - Rigidez suave: un resorte de posición sin amortiguar bombea energía.
  - Salen del anca con un ángulo máximo, así que nunca se meten bajo la
    panza.
  - Al tocar el suelo no rebotan.
- **Cabeza en reposo**: sube y baja apenas con la respiración.
- **Marcos**: si un tramo queda casi vertical se usa la derecha del
  cuerpo, así que nunca se dan vuelta.
- Test por plano (bípedo, cuadrúpedos, pez, manta, tortuga, serpiente):
  - En reposo: quieto y sin temblor.
  - Caminando o nadando 12 s con arranques, giros y frenadas: nada bajo
    el suelo y ninguna articulación salta más de unas veces lo que el
    cuerpo avanza en un paso.

### 4.5.2 Animación con peso, al nivel del ave (2026-12-06)

Pedido del dueño: «Las animaciones un poco más». Todo es procedural, a
paso fijo y sin basura por cuadro (`CreatureBody`):

- **Anticipación**: quieta y le piden andar, se agacha un instante (4 %
  del alto, 0,08–0,16 s según el tamaño; las menores de 0,3 salen
  disparadas) y apenas avanza (25 %) mientras gira hacia donde va a
  salir. Montada no: manda el jinete. (Si se queda del todo quieta en la
  anticipación, las patas tienen que alcanzarla después a saltos: la
  prueba de estabilidad lo detecta.)
- **Peso al arrancar y frenar**: la aceleración hacia adelante,
  suavizada (`_surge`, −1 a 1), inclina el lomo: al arrancar el anca baja
  y el pecho sube; al frenar, al revés (hasta 9 % del alto en cada
  punta).
- **Curvas**: se inclina hacia dentro según la aceleración centrípeta
  (giro × rapidez / g × 1,2, tope 0,3 rad; nadando × 0,6, tope 0,35),
  con resorte. Más en el medio del lomo, la mitad en la cabeza.
- **Orejas con resorte**: dos articulaciones propias (al final de la
  lista, ≤ 64 en total). Se van hacia atrás con la rapidez y con el
  tirón al arrancar, la de afuera de la curva se abre, y en reposo una
  se sacude cada 3–8 s. La cola sigue con su cadena Verlet; las aletas
  van en la columna (nado e inclinación).
- **Reposo**: respira (ya estaba) y, si el cerebro no da adónde mirar,
  **mira alrededor** cada 2–5,5 s (a los lados, a veces arriba).
- **Cabeza al pisar**: baja y cabecea con el peso del paso (suavizado,
  para que no salte al levantar una pata).
- **Andares sin saltos**: histéresis del 6 % en los bordes paso ↔ trote
  ↔ galope; la duración y el arco del paso ya cambiaban de forma
  continua con la rapidez.
- **Patas sin deslizarse**: el pie apoyado queda fijo (IK de dos huesos)
  y, quieta, vuelve a buscar el suelo real (`settleFeet`).
- **Montura**: el jinete sube y baja con los pasos de la criatura
  (`riderBob`: la bajada del paso × 1,4 más un poco con el arranque y el
  frenado). Solo se dibuja (`WorldGame.creatureBob`); la física no lo
  ve. La cabeza de la montura cabecea con el paso.
- Pruebas: `AnimationTest.cs` (arranque y frenado, curva, orejas,
  mirada en reposo, rebote del jinete e histéresis) y las de estabilidad
  de siempre (ninguna articulación salta).

### 4.5.3 Ojos con expresión (2026-12-06)

- Cada ojo tiene su articulación (2 más por criatura, al final de la
  lista): el iris, la pupila y el brillo van en ella; el párpado y la
  ceja, en la cabeza. Si no caben en el tope de 64 articulaciones
  (Nuevefaroles, con nueve colas), quedan fijos en la cabeza.
- **Parpadeo**: cada 2–6 s, a veces doble, en 0,16 s (cierra rápido y
  abre más despacio). El marco del ojo se aplasta en su Y: el iris se
  vuelve una rendija y se ve el párpado. Dormida, cerrados; comiendo,
  entornados; cansada, caídos (hasta 40 %).
- **Mirada**: los ojos miran a lo que mira la cabeza o, si no hay, al
  jugador cuando está a < 10 u y la criatura no huye. Sin nada que
  mirar, saltitos chicos de la mirada cada 0,6–2,4 s. Tope ±0,45 rad de
  lado y ±0,25 arriba o abajo; los ojos llegan casi de golpe (18/s) pero
  sin teletransportarse.
- Costo: dos marcos más por cuerpo y un poco de lógica en el paso fijo.
- **Hundidos, no saltones (2026-12-07, pedido del dueño).**
  - Antes el globo salía 1,1 radios del cráneo y la cuenca 0,93: se
    veían saltones.
  - Ahora el globo se hunde 0,35 radios (asoma 0,65) y la cuenca 0,7
    (asoma ~0,5).
  - La cuenca sigue tapando el borde, así que del iris se ve casi todo.
- **Dentro de la cuenca (2026-12-15, dueño, 0.5.4).** El dueño dijo:
  «los ojos están muy fuera de la cuenca, son disturbantes».
  - Más chicos: 0,22 × el radio del cráneo en las bípedas (antes 0,3) y
    0,15 en las demás (antes 0,2).
  - Más hundidos: el globo asoma 0,3 radios (antes 0,65). La cuenca es
    un aro apenas más ancho que el ojo y asoma 0,25.
  - La pupila es chata, sobre el iris, y el brillo es más chico.
  - **Párpado de arriba**: una faceta de piel que tapa el tercio de
    arriba del globo. La ceja va sobre él.
  - Vale para todas las especies, las clásicas y las generadas de cada
    planeta (`CreatureBody.eyeSpot`).
- **No virolos (2026-12-07).** Antes la pupila y el brillo apuntaban por
  la normal del cráneo, hacia afuera, y cada ojo miraba a un lado.
  - Ahora apuntan a una mirada de reposo casi al frente (35 % normal y
    65 % adelante; el componente adelante pasa de 0,85).
  - Los dos ojos giran juntos, así que miran al mismo lado.
  - Entre las dos pupilas quedan menos de 40°.

### 4.5.4 Cuello y cabeza con topes reales (2026-12-07, pedido del dueño)

La cabeza llegaba a dar la vuelta entera. Causa: la mirada se acercaba
a la meta como un vector. Al pasar la meta de un lado al otro por
detrás, el camino más corto cruzaba la nuca, y las especies sin patas no
tenían tope.

- El giro (`lookYaw`) y el cabeceo (`lookPitch`) se guardan en radianes
  respecto del cuerpo. Se acercan a la meta por ese camino, así que
  nunca cruzan por detrás.
  - Desde el 2026-12-07 (`combate.md` §4.6.1) lo hacen con un resorte
    crítico (ω = 14 rad/s) y un tope de 360°/s (2π rad/s), en vez de
    5 rad/s lineal.
  - La cabeza va estabilizada en el mundo: el giro del cuerpo en el
    cuadro se descuenta del `lookYaw`.
  - El cuerpo gira con velocidad angular limitada: busca 20 × el error,
    con aceleración ≤ 40 rad/s², tope 6 / tamaño rad/s y nunca más de
    √(2 × 40 × error), para frenar a tiempo. Con ganancia
    más baja el cuerpo se atrasa respecto de su velocidad y las patas
    saltan de lado (`body_quality_test`).
  - Con `faceTarget` (la pelea), el cuerpo encara a su blanco en vez de
    a su velocidad.
- Un golpe le da un retroceso (`recoil`): un resorte crítico (ω = 16) en
  la posición de la cabeza que la columna sigue, más un alzar la cabeza.
- Si la meta queda detrás y del otro lado, la cabeza se queda en el tope
  del lado en que estaba.
- Topes por plano de cuerpo:

  | Plano | De lado | Arriba | Abajo |
  |---|---|---|---|
  | Con patas | ±80° (1,4 rad) | 40° (0,7) | 50° (0,9) |
  | Nadadoras | ±46° (0,8) | 20° (0,35) | 20° (0,35) |
  | Otras sin patas (serpiente…) | ±63° (1,1) | 40° | 50° |

- Comiendo, la cabeza baja a 1 rad. Cansada, 0,35 rad más.
- Si la meta pasa el tope, gira el cuerpo.
- La fauna de caza ya tenía tope (±1,2 rad, `pesca_y_cocina.md` §13.3).

### 4.5.5 La cabeza no gira a lo loco (2026-12-08, pedido del dueño)

Los animales seguían «girando la cabeza a lo loco».

**Causa.** El resorte de §4.5.4 se integraba con Euler explícito. Con
ω = 14, el paso es estable a 60 y 30 Hz. A 15 Hz (la banda de LOD de casi
todas las criaturas visibles, §4.8) es inestable: la cabeza oscila de
tope a tope a 360°/s sin parar. Con el modelo viejo cambia de sentido
75 veces en 5 s.

En la fauna de caza había una segunda causa: la amenaza justo detrás
daba un giro de ±180° que cambiaba de signo, y la cabeza saltaba de
+1,2 a −1,2 rad.

**Arreglo.** Las dos usan `HeadAim` (`src/Core/Math/HeadAim.cs`, Dart
puro).

- **Resorte crítico exacto.** Se resuelve en forma cerrada:
  x(t) = meta + (e₀ + (v₀ + ω·e₀)·t)·e^(−ωt). Se aplica en sub-pasos de
  como mucho 1/60 s, así es estable y da casi lo mismo a 60, 30, 15 o
  7 Hz.
- **Topes por especie.**
  - Ángulo: la tabla de §4.5.4. Fauna: ±1,2 rad, ω = 9.
  - Velocidad angular: 2π rad/s, con giro y cabeceo juntos.
  - Las grandes giran más lento: ω y el tope de velocidad se dividen por
    √tamaño (desde tamaño 1), con pisos de ω = 6 y 135°/s.
  - En el tope de ángulo, la velocidad hacia afuera se pierde.
- **Meta estable con histéresis.**
  - Zona muerta de 0,05 rad (~3°): un blanco que se mueve a saltos de
    10 Hz no la hace temblar.
  - Un cambio de meta de más de 0,5 rad (~29°) tiene que sostenerse
    0,2 s antes de seguirlo. Así, dos blancos que se alternan no la hacen
    ir y venir, y los ojos llegan antes que la cabeza (§4.5).
  - **Lado fijo detrás.** Con la meta detrás, la cabeza se queda en el
    tope del lado en que estaba. Cambia de lado solo cuando la meta
    vuelve del otro lado y a más de 0,6 rad del ±180°. El giro se envuelve
    a ±π antes de decidir.
- **Cuello y cabeza.** El giro se reparte: el cuello hace una parte (con
  patas 50 %, serpientes 60 %, nadadoras 25 %) y la cabeza el resto.
  - En el dibujo, el eslabón de la cabeza gira alrededor del siguiente
    eslabón esa parte, y la cabeza apunta a la mirada completa.
  - El cabeceo lo hace la cabeza; la altura del cuello ya la pone la
    columna.
- **Sin cambios:**
  - La cabeza sigue estabilizada en el mundo: el giro del cuerpo se
    descuenta.
  - El golpe alza la cabeza enseguida, sin esperar la meta.
  - El cuerpo sigue a paso fijo (§4.8).
- **Test** (`pruebas/Core/HeadAimTest.cs`):
  - 60 s con metas al azar a 60, 30, 15 y 7 Hz y tres tamaños, y 60 s
    con una criatura por plano de cuerpo a 60 y 15 Hz. Ni el ángulo ni
    la velocidad angular pasan del tope.
  - A 15 Hz llega a la meta sin pasarse.
  - Una meta detrás que tiembla entre ±179° no cambia de lado.
  - Dos metas que se alternan a 10 Hz no la hacen ir y venir.
  - Una meta que tiembla 3° no mueve la cabeza.

### 4.5.6 Cuello real y el cuerpo sigue lo que mira (2026-12-08, pedido del dueño)

La cabeza todavía «daba la vuelta entera». No era la mirada (§4.5.5),
sino la columna:
- La columna la lleva la cabeza, que va a la velocidad pedida. Al pedirle
  ir hacia atrás de golpe, la cabeza iba directo hacia atrás y la
  columna se plegaba 180° sobre el cuerpo.
- El frente del cuerpo (lo que mueve caderas y patas) giraba hasta
  6 / tamaño rad/s, mucho más rápido de lo que la columna lo seguía.
- Una sonda con todas las especies con patas (ir, volver de golpe,
  zigzag) daba un cuello de 180° en casi todas.

**Arreglo** (`CreatureBody`):
- **Gira antes de ir** (`walkCone` = 0,6 rad).
  - Con patas, sin blanco que encarar (`faceTarget`) y sin que la lleve
    otro (`accelScale` ≤ 1,5), solo avanza dentro de un cono alrededor
    de su frente.
  - Fuera del cono va por el borde, más lento: a 180° avanza al 20 %.
    Traza una curva corta en vez de recular o patinar de lado.
  - El cuerpo gira hacia donde le piden ir, no hacia donde ya va.
- **El frente no se adelanta a la columna** (`spineLead` = 0,6 rad,
  medido de la cabeza al centro de la columna).
  - Cerca del tope frena como al llegar a la meta (ω ≤ √(2·a·margen)).
  - Tope duro en +0,15 rad.
- **Girando despacio o quieta, gira la columna entera.**
  - La columna (posición y posición anterior, sin meterle velocidad)
    gira con el cuerpo alrededor de su centro, como mucho a `pivotTop`
    = 1,5 rad/s, en proporción a lo quieta que está.
  - Antes, al girar en el lugar solo giraban las patas.
- **Quieta, mira algo más allá del 80 % del tope de la cabeza** (tabla
  de §4.5.4): gira el cuerpo hacia ahí, despacio (1,5 rad/s), y la
  cabeza hace el resto dentro de su tope.
- Con la misma sonda: cuello ≤ ~55°, columna de punta a punta ≤ ~55°.

**Test** (`pruebas/Features/Creatures/NeckTurnTest.cs`):
- Todas las especies con patas van, vuelven de golpe y zigzaguean:
  cuello < 80° y columna < 90° (antes, 180°).
- Pedirle ir atrás: nunca va hacia donde tiene la cola y termina dada
  vuelta.
- Quieta, con algo detrás al costado: el cuerpo gira más de 40°, la
  columna queda alineada y la cabeza mira la meta dentro de su tope.
- `body_quality_test`: la tolerancia de una pata en el aire suma
  `pivotTop` × largo de pata por paso, porque girando en el lugar la
  cadera también se mueve.

### 4.5.8 Quieta, el tronco no se mueve (Aprobado, 2026-12-30, dueño)

- La columna cuelga de la cabeza. Al bajarla a comer se llevaba el tronco
  hacia adelante (el ciervo, 0,17 u), y en una ladera el anca se iba cuesta
  abajo sin que nadie girara.
- Parada (sin que le pidan andar, sin jinete, en el suelo), el tronco vuelve a
  donde quedó al detenerse: la cabeza baja **adelante** de las patas. Si gira
  en el lugar porque mira algo, el sitio gira con ella.
- Solo comiendo o en una ladera (o si ya estaba sujeta): de pie en llano no
  hace falta. La cabeza baja se adelanta un cuello, y los eslabones se quedan
  en el plano vertical del cuerpo.
- Un golpe, un salto o algo sólido que la empuja lo suelta.

### 4.6 De los eslabones a la malla: *skinning*

- Cada eslabón y hueso es una **articulación**. La malla se arma una sola
  vez desde el genoma (anillos facetados alrededor de cada eslabón,
  troncos en las patas, triángulos para orejas y aletas) con **pesos de
  skinning**: cada vértice se pega a 1–2 articulaciones vecinas.
- `flutter_scene` 0,24 ya trae `SkinnedGeometry` y `Skin` (matrices en
  una textura). Cada cuadro se escriben las matrices de las
  articulaciones (≤ 64 por criatura: el máximo es Nuevefaroles, con 9 colas de 5 eslabones = 62) y la criatura entera se dibuja en
  **1 llamada** (2 si tiene partes que brillan).
- Las caras siguen viéndose facetadas: las normales son por cara al
  armar la malla y el skinning solo las rota.
- **Detalle como el del ave** (pedido del dueño, 2026-12-06: «debería
  estar igual de detallada que la ave»), todo en la misma malla (no
  suma llamadas de dibujo):
  - Columna de 14 lados (6 en la media) con un **anillo abombado entre
    cada par de eslabones**: el lomo se ve redondo, el vientre un poco
    más chato y una cresta suave arriba.
  - **Color por vértice con degradé**: lomo algo más oscuro, flancos,
    vientre claro con paso suave, cara y pecho más claros, el patrón de
    la especie encima; patas que oscurecen hacia la pata («calcetín») y
    colas que van hacia el color de las marcas.
  - **Cubierta por capas** (sale del plano y la familia, sin dato
    nuevo): **pelaje** (mechones en filas alternadas que se montan,
    punta más clara) en zorros y espíritus; **escamas** (placas en rombo
    con el borde de atrás alzado y brillante) en peces, mantas y
    serpientes; **caparazón** de placas con borde oscuro en la tortuga
    (su cima queda a la altura del lomo: ahí va el viajero); **hojas**
    en Brote.
  - **Cabeza**: cráneo elipsoidal, hocico de tres anillos que se afina,
    nariz oscura con brillo, línea de la boca, **ojos con párpado, iris
    con degradé, pupila y un punto de brillo blanco**, cejas, orejas
    con volumen (pirámide de tres caras, el interior claro) y la gota
    que brilla pegada a la frente.
  - **Patas articuladas**: muslo con músculo, bola de rodilla, canilla
    que se afina, almohadilla y tres dedos con uñas claras. La pata
    queda bajo el tobillo para que, rígida con la canilla, no se hunda
    al girar.
  - La malla media (nivel B) no lleva pelaje, escamas, dedos ni ojos
    con capas (~150–720 triángulos).
- **Riesgo**: no se ha usado aún el skinning de `flutter_scene` con
  nuestros materiales en OpenGL ES (Windows). Lo primero que se programa
  es una **prueba de una criatura con skinning medida en release**. Si
  falla o es lento, el plan B es el de las aves: una malla rígida por
  eslabón (más llamadas de dibujo; se compensa bajando el detalle
  cercano a 8 criaturas).

#### 4.6.1 Una sola piel (2026-12-30, pedido del dueño)

El dueño: «las criaturas siguen pegando el cantazo horrible»; el terreno, el
cielo y la luz se ven increíbles y los cuerpos estaban «muy por debajo». Eran
tubos y bolas metidos unos en otros: se veía cada unión.

- **Técnica** (`src/Core/Skin/OneSkin.cs`): cada parte es un volumen con su
  distancia. Se funden con una unión suave, se saca la superficie con una
  grilla (surface nets), se relaja y cada punto toma color y hasta cuatro
  huesos según qué parte tiene cerca. 900 cuadros de cerca, 260 de lejos.
- **Se sigue viendo facetado**: la normal es mezcla de la cara y la curva
  (`Softness` 0,55).
- **Color**: lomo más hondo, vientre claro, sombra propia en los pliegues y
  manchas anchas de pincel. Lana con rulos de verdad; cerdas en el jabalí.
- La usan criaturas, animales, aldeanos, el viajero (`personaje.md`) y los
  titanes (`colosales.md` §12.6.7).
- **Precisión**: con más de un hueso por vértice las matrices no pueden ir en
  coordenadas del planeta: a 12 500 del centro, el redondeo de los pesos en la
  placa rompía la piel en tiras. `Skin.WritePose` escribe las poses respecto de
  la primera articulación (`Skin.Origin`) y el dibujo se traslada ahí.

#### 4.6.2 Cara serena, de espíritu del bosque (2026-12-30, pedido del dueño)

Primero pidió «más cute, no tan inquietante»; al ver los ojos grandes con
brillos dijo: «no tiernos, tienen ojos como de anime… tienen que ser ojos
místicos, como Princesa Mononoke». La película es referencia de ánimo: ninguna
forma se copia.
- Cabeza 10 % más grande que lo natural. Es una sola medida: la usan la malla,
  los marcos, la caja de golpe y el choque con las paredes.
- Hocico corto y relleno. Sin cachetes rosados.
- **Ojo**: almendra chica (1,05 veces el radio de `EyeSpot`; en dos patas,
  0,9), con el párpado de arriba más bajo y la punta de atrás más alta, borde
  oscuro que se pierde en la piel y pupila chica. Sin blanco y sin brillos.
  - Pezuña, aves y orejas que no son en punta: casi negro (30 % de su color).
  - Orejas en punta (zorros, lobos, felinos): su color, apagado; si era muy
    oscuro, ámbar.
- Reemplaza al iris con párpado pesado de §4.5.3; el parpadeo no cambia.

#### 4.6.3 Aletas, plumas, patas y cuernos (2026-12-30)

`src/Features/Creatures/Data/CreatureFins.cs`: hojas curvas con grosor en vez de
triángulos sueltos.
- Aletas y alas de manta: una sola lámina curva que nace dentro del cuerpo.
- Plumas en alas y colas de abanico; escamas apoyadas en la piel.
- Patas de almohadilla y tres dedos redondos, sin garras. La caña de las aves y
  las patas nacen bien adentro del muslo: al doblar no se ve el corte.
- Cuernos curvos con anillos.
- **Presupuesto**: nivel A, hasta 7 000 triángulos (antes 5 000), por las
  plumas de las aladas.

### 4.7 Cómo pregunta por el suelo (sin conocer el mundo)

Como la física de vuelo: a través de una interfaz chica,
`CreatureWorld` (altura y normal del terreno en un punto, nivel y hondura
del agua, viento). El planeta la implementa con un adaptador en
`src/Features/World/Data/`, igual que `FlightWorld` (pueden compartir
adaptador). Para que sea barato:
- Las consultas de los pies se hacen **solo al elegir un apoyo** (no
  cada paso de física).
- Los eslabones chocan contra un **suelo local** (plano con curvatura,
  §4.7.1), no contra el terreno exacto.

#### 4.7.1 Nada atraviesa el suelo al correr (2026-12-08, pedido del dueño)

Varias criaturas, al salir corriendo, traspasaban el suelo.

**Causa.**
- El suelo local era un plano medido a 10 Hz donde estaba la criatura.
  Corriendo a ~10 u/s, ese plano quedaba más de 1 u atrás. En una
  hondonada o al subir una loma, el terreno real quedaba por encima del
  plano.
- Además, la cabeza de las de patas seguía su altura con un resorte que
  se atrasa en las subidas.
- La cabeza de las serpientes no tenía ningún tope contra el suelo.
- El soporte del lomo podía dejar el vientre dibujado bajo el suelo.

**Arreglo.**
- **Parche curvo.** `LocalGround.fit` mide el terreno en seis puntos
  (`groundPoint`): el centro, dos pares opuestos y una diagonal.
  - Arma un plano con curvatura ½(cuu·u² + 2·cuv·u·v + cvv·v²).
  - La curvatura tiene tope (1,5 / alcance) y vale hasta 1,5 × el
    alcance.
  - El alcance es media columna, entre 0,6 y 1,5 u: más grande, ajusta
    peor cerca.
- **El cuerpo lo refresca solo** (`CreatureBody.groundSource`).
  - Lo mide adelantado 0,06 s a donde va.
  - Lo refresca cada 0,1 s, o antes si avanzó 0,2 + 0,1 × tamaño u.
  - Quieta y en seco, cada 0,5 s.
  - La primera vez, los pies se apoyan en el suelo real.
- **Eslabones lejanos** (más allá del 60 % del alcance y cerca del
  suelo: colas, serpientes) miden el suelo real con `footQuery`.
  - Guardan la diferencia con el parche en `groundFix`.
  - Vuelven a medir cuando el eslabón avanzó 0,04 u, en el punto
    adelantado.
  - Después del paso, los que quedaron cerca del suelo se miden donde
    terminaron. Si quedaron adentro, salen. Así nada queda dentro aunque
    se haya movido 0,7 u en un paso de 15 Hz.
- **Topes duros.**
  - La cabeza nunca queda bajo su radio (de patas, serpientes y otras).
  - El vientre dibujado (r × 0,81: la malla achata el anillo a
    0,9 × 0,9) nunca queda bajo el suelo.
- **Costo** (consulta ≈ 3,5 µs en prueba):
  - Quietas: ~40 consultas/s por criatura (antes 30).
  - Corriendo: ~170 (15 Hz) a ~390 (60 Hz).
  - La peor, la de nueve colas: ~2 000/s, ~7 ms/s.
- **Test** (`pruebas/Features/Creatures/GroundContactTest.cs`):
  - 1000 huidas de 3 s en lomas de hasta ~35°, a 60, 30 y 15 Hz, con las
    113 especies de tierra. Ningún eslabón (vientre dibujado, colas con
    su radio) ni pie baja del suelo más de 0,02 u. Lo peor medido fue
    0,013 u.
  - Con el plano viejo a 10 Hz se hundían más de 0,1 u.
- **Con el vuelo** (`combate.md` §18.19, 2026-12-08):
  - Volando bajo, el punto ideal de cada pata recogida nunca queda bajo
    el suelo: queda a 0,03 u o más.
  - La pasada final también corre en el aire: solo saca del suelo lo
    que quedó adentro (una cola que roza una loma) y no levanta nada.
  - Al aterrizar, cada pata baja al suelo real con un paso corto
    escalonado (0,12 + 0,04 × pata s). Si no, quieta, ninguna da un paso
    y el lomo queda sobre pies apoyados en el aire.
  - Test (`TakeoffLandingTest.cs`): todas las voladoras con patas, a
    60 y 15 Hz, en un ciclo posada → despegue → vuelo sobre lomas →
    rasante a 0,8 u → aterrizaje.
    - Ningún punto baja del suelo más de 0,02 u.
    - Despega más de 1 u.
    - Al aterrizar, los pies quedan a menos de 0,03 u del suelo.
    - El lomo queda a la altura de una posada ahí (± 0,05 × tamaño), así
      que ni flota ni se hunde.
- **Malla visible contra física.** La malla del terreno es un LOD de
  triángulos y la física mide la altura exacta.
  - Cerca de la cámara la celda mide ~0,6 u (`planet.md`: parche fino de
    ~19 u, con la resolución duplicada por `mergeLevels`).
  - La cuerda de una faceta se separa de la altura exacta κ·s²/8: en las
    lomas del test (κ ≤ 0,18), ~0,008 u. No hace falta corregirlo.
  - Lejos, los parches gruesos se separan más, pero ahí el cuerpo ya no
    se distingue. Si se notara, el arreglo va del lado del terreno, no
    de las criaturas.

#### 4.7.2 Nada sólido se atraviesa (2026-12-09, pedido del dueño)

Las del Códice (salvajes y compañera) caminaban a través de cercas,
rocas, árboles, piezas de la obra y titanes. Ahora chocan con las mismas
formas que el viajero (`FlightWorld.obstaclePush`: escenario, obra,
granja, santuarios y colosos), como el ganado de la granja
(`granja.md` §6.1).

- **Qué se prueba**: la cabeza, el pecho (¼ de la columna) y el centro,
  cada uno con su radio, y bajo cada uno una **esfera de patas**
  apoyada en el suelo (su radio, y nunca menos de 0,12 u): así no pasan
  por encima de una cerca de 0,35 u, y ni la más chica pasa por debajo
  (la del corral deja ~0,16 u libres).
- **Cómo sale**: solo de lado (el suelo sigue mandando en la altura).
  Si la forma la toca un poco de arriba (una roca baja bajo el lomo),
  el empuje de lado se estira (hasta 4 veces) para salir del todo. Se
  mueven la posición y la anterior del eslabón (no se le mete
  velocidad: no rebota), y a la cabeza se le quita la velocidad que
  entra en la forma: **se resbala** por el costado y rodea.
- **Quién**: solo las que dan pasos a 30 Hz o más (≤ 40 u; lejos no se
  ve, y el escenario sólido solo está cargado cerca). En el aire y las
  nadadoras, no. Se apaga durante el salto de la compañera trabada
  (§7.2).
- **Costo**: desde §4.7.5, 1 consulta por paso lejos de todo y el
  cuerpo entero solo cerca de algo sólido.
- Test: `CreatureSolidsTest.cs`.

#### 4.7.3 El suelo de cada una, a su altura (2026-12-16, pedido del dueño)

Las criaturas que caían a una cueva rebotaban, temblaban o cruzaban
paredes.

- **Causa.** `FlightCreatureWorld.groundPoint` preguntaba
  `FlightWorld.floorRadius`. En lo picado y en las cuevas eso es el suelo
  que el pico calcula para los pies del viajero (`picar.md` §6): lejos de
  él, la primera superficie desde 3,6 u sobre el suelo natural, o sea la
  de afuera.
  - Una criatura en la cueva recibía la superficie 14 u arriba.
  - Junto a un pozo, el plano local mezclaba ese suelo con el piso de la
    cueva y quedaba torcido.
  - El cerebro de los animales ya usaba su propia altura; su cuerpo no.
- **Ahora.** El suelo de un punto es el primero bajo su propia altura:
  `PlanetFlightWorld.floorRadiusFor(d, |p|)`, lo mismo que los cerebros de
  la fauna (`fauna_por_planeta.md` §8.1).
  - Si su sección aún no tiene malla (NaN), se usa el de antes.
  - Así cae por un pozo hasta el piso, aterriza y sigue.
- **Capa de las cuevas de ruido.** `DigController._groundFor` devolvía el
  suelo natural si el trozo no tenía operaciones. En las cuevas de ruido
  eso no vale.
  - Con los pies en su capa (`CaveField.inLayer`: más de `top − 2` u bajo
    el suelo natural), busca en la densidad con las cuevas, como ya hacía
    el viajero.
- **Prueba.** `pruebas/Features/Creatures/CreatureGroundCaveTest.cs`.

#### 4.7.4 Sin estallar en bordes ni paredes de cueva (2026-12-16, pedido del dueño)

Las que caían a una cueva «hacen una explosión de polígonos». Medido con
90 caminatas de 6 s en cuevas de ruido (con el suelo real por eslabón y
las paredes, como en el juego): 3,6 % de los tramos de la columna
estirados más de 1,5 ×, 0,47 % más de 3 ×, hasta × 36, y eslabones que
saltaban casi 5 u en un paso.

- **Metida en la roca.** La consulta del suelo empieza 0,35 u sobre el
  punto y, si ahí ya hay roca, da la cima del sólido (hasta 1 u más
  arriba). Con el centro dentro de una pared el cuerpo subía a esa cima,
  la siguiente consulta daba otra más arriba y atravesaba la roca: 126–
  254 u en 2 s.
  - Ahora un parche más de `CreatureBody.buriedRise` (0,4 u) sobre el
    centro no se toma: se queda el que tenía y la pared la empuja de lado.
  - Mientras tanto, lo que los pies y el lomo preguntan al mundo con esa
    misma firma vale el plano local.
- **Resortes sin tope.** La cabeza iba a su altura de pie a 12 × lo que
  faltaba por segundo, y el lomo a 20 ×. Si el suelo bajo ella cambiaba
  4 u (el borde de un escalón, el parche que salta de nivel) eso era
  60 u/s.
  - Ahora los dos resortes van a lo más a `VerletChain.maxGroundLift`
    (12 u/s). El tope duro (nada dentro del suelo, §4.7.1) sigue
    inmediato.
- **Ahora.** 1,4 % de tramos estirados más de 1,5 ×, 0,19 % más de 3 ×,
  hasta × 12. Bajando un escalón de 4 u, la chica pasó de × 48 a × 8 y la
  mediana de × 10 a × 2,5.
- **Lo que queda.**
  - Una grande cruzando un borde con medio cuerpo arriba todavía salta
    ~2 u cuando el parche cambia de nivel: un solo plano no sigue un
    risco.
  - Contra paredes estrechas el empuje de lado (§4.7.2) mueve cabeza,
    pecho y centro por separado y estira algo.
  - Se probó y se descartó (empeoraba): recortar la pendiente de las
    muestras del parche, acotar el empuje de lo sólido por paso y una
    caída rígida de las de patas.
- **Prueba.** `pruebas/Features/Creatures/CriaturaBordeTest.cs`.

#### 4.7.5 La obra no se atraviesa: cuerpo entero, patas, pisos y techos (pedido del dueño, obra-v3, 2026-12-18)

«Las criaturas tienen colisiones medio raras con las construcciones»: en
su foto, un ciervo grande queda metido en una pared y en un piso de la
obra v3. Medido con piezas de verdad (`PieceRecords.solids`, pared de
dos pisos): la cabeza y el centro se quedaban afuera, pero **las patas y
la grupa la cruzaban hasta 0,7 u** (Ciervo de musgo, tamaño 1,45). Había
tres causas:

1. **Solo 3 puntos de la columna** (§4.7.2). La grupa, el cuello y las
   patas no se probaban.
2. **Los pies elegían dónde pisar sin mirar lo sólido**: un paso largo
   apoyaba el pie del otro lado de la pared y la pata la cruzaba.
3. **Los pisos altos, los techos y los bloques por arriba** son solo
   superficies para pisar del viajero (`WalkSurfaces`), no formas
   sólidas (las del jinete se sacaron a propósito, §7 de
   `construccion.md`). La criatura pasaba a través.

Ahora, para las criaturas (salvajes y compañera):

- **Una consulta de cercanía por paso.** Primero se pregunta una sola
  esfera que envuelve todo el cuerpo (centro, media columna + patas).
  Si no toca nada (lo común), no se prueba más: sigue costando 1
  consulta. Las formas están guardadas por parche, cada una con su
  esfera envolvente (la obra: un parche por base), así que la consulta
  solo mira las formas de las bases y parches cercanos.
- **Cerca de algo sólido, el cuerpo entero**: cada eslabón de la
  columna (con su esfera de patas debajo, como en §4.7.2), **cada
  cadera** (van a los costados de la columna: la punta de una pared
  puede quedar entre la columna y una pata; se corre de lado el
  eslabón del que cuelga) y **cada pata** (el muslo y la caña de
  `hitSpheres`).
- **La pata metida** en algo sólido (el pie quedó del otro lado) **da un
  paso** hacia el suelo bajo su cadera, que siempre está del lado del
  cuerpo. Si ya iba en el aire (el arco del paso cruzaba la pared), el
  final del paso pasa a ese punto.
- **El pie no apoya donde hay algo sólido**: el punto de cada paso se
  prueba (una esfera de la caña, apoyada); si toca algo, el pie se
  queda en el último punto libre entre la cadera y ese punto (4
  muestras).
- **Pisos altos, techos y tapas de bloque**: se agregan como formas
  sólidas **solo para las criaturas** (`PieceRecords.creatureSolids`,
  en `PlanetFlightWorld.creatureObstacles`): una losa de cápsulas
  acostadas de 0,7 × 0,7 u bajo su tapa. Los suelos al ras del terreno
  no (se pisan: el pie se hunde 5 cm como mucho). El jinete no las ve
  (por eso no vuelven a empujar a las monturas por debajo).
- **Costo**: lejos de todo, 1 consulta por paso (antes 6). Cerca de
  algo sólido (una roca, un árbol o la obra a menos de su esfera), unas
  2 por eslabón más 3 por pata (~30 en un cuadrúpedo de 8 eslabones),
  solo en las que dan pasos a 30 Hz o más.
- **Prueba** (`CreatureObraTest.cs`, piezas de verdad): una pared de
  dos pisos de frente, a 45° y de costado, y una casa cerrada con la
  meta adentro, con una chica, una mediana, la más grande y los ciervos.
  La columna, la cabeza y las patas apoyadas nunca quedan más de 0,1 u
  dentro; una pata en el aire puede rozar la punta de una pared un
  instante (en total < 0,4 s de 10 s; medido: 0–0,25 s). Antes: hasta
  0,7 u, con la pata apoyada del otro lado.
- **Límite**: un piso alto **a la altura del lomo** frena a las de tamaño
  ≥ 1 (la prueba lo mide). Las chicas pasan rozando bajo su borde: lo
  que las empuja viene de arriba y el cuerpo solo se corrige de lado.
  Un piso más alto que el lomo pero más bajo que las caderas lo
  cruzan las patas. La compañera no va por debajo (§7.2.3: su camino lo
  prueba a la altura del lomo).

### 4.8 LOD del cuerpo (con fundido)

| Nivel | Distancia (cerca de la cámara) | Cuántas | Cuerpo | Dibujo |
|---|---|---|---|---|
| **A** | < 45 u | ≤ 12 | esqueleto completo, Verlet 60 Hz, IK con apoyos | malla completa (1 000–7 000 triángulos, §4.6.3), proyecta sombra |
| **B** | 45–150 u | ≤ 24 | mitad de eslabones, Verlet 30 Hz, pies con el plano local (sin buscar apoyo) | malla media (~800), sin sombra |
| **C** | 150–400 u | ≤ 40 | sin esqueleto: solo posición, rumbo y un vaivén con fórmula | silueta instanciada (~150), 1 llamada por especie |
| **D** | > 400 u | — | solo el cerebro a 2 Hz (o nada si no hay jugador cerca) | no se dibuja |

- Cada cambio de nivel es un **fundido de dithering de 0,5 s** (nada
  aparece de golpe), con histéresis de 10 % en las distancias para que no
  parpadee en el borde.
- Al subir de C a B se arma el esqueleto en la pose que dice la fórmula
  (sin saltos).
- Las compañeras propias van siempre en A mientras estén a la vista.

#### 4.8.1 La cámara no se mete en el cuerpo (2026-12-08, pedido del dueño)

En tercera persona, con la compañera afuera o peleando contra una
salvaje de cerca, la cámara quedaba dentro del cuerpo y las púas tapaban
media pantalla. Regla: si la cámara está a menos de `0,35 × tamaño +
0,3` u de alguna articulación de la criatura, esa criatura no se dibuja
ese cuadro; vuelve a verse al alejarse un 30 % más (sin parpadeo en el
borde). Montada nunca se oculta (la cámara va sobre ella a propósito).
En primera persona no se oculta ninguna: la cámara es los ojos del
viajero y la compañera de al lado tiene que verse para montarla a pie
(arreglo del 2026-12-08).
Costo: una distancia al centro por criatura y, solo si está cerca, una
por articulación.

## 5. Vida salvaje

### 5.1 Aparición (determinista)

- El planeta se reparte en **celdas de 256 u**. Cada celda tiene, según
  su bioma, hasta 7 **ranuras** de aparición (25 % sale vacía: ~5,3
  criaturas por celda; antes 6 ranuras y 35 %, ~3,9; 2026-12-07); la semilla de cada ranura
  es `hash(semilla del planeta, celda, ranura, ciclo)`, con `ciclo` que
  avanza cada 20 min de juego (las criaturas cambian, no se acaban).
- Qué especie sale lo decide una **tabla por bioma y hora** (día,
  crepúsculo, noche), con pesos. Así dos PCs con la misma semilla ven las
  mismas criaturas sin mandarse nada (§9).
- Se **activan** las ranuras de las celdas a < 400 u de algún jugador
  (tope **48 criaturas activas**, cardúmenes cuentan como 1) y se
  desactivan a > 450 u con fundido. Una criatura domada o en calma sale
  de la tabla de su ranura (la lista de cambios lo recuerda).
- Las salvajes no entran a una base (radio de la fogata) ni aparecen a
  < 30 u del jugador (nunca frente a la cara).

#### 5.1.1 La ranura de la orilla: montura de agua asegurada (2026-12-08)

Pedido del dueño: «no sé cómo conseguir una montura acuática». Antes
las montables de agua solo salían por peso en la tabla (×0,35 por ser
montables, y repartidas con todas las de su hábitat), y las acuáticas
que caían en tierra se descartaban al bajarlas al suelo: en la costa
casi nunca se veía una.

- La **ranura 0** de cada celda (`SpawnTable.shoreSlot`) es la de la
  orilla. Si su punto cae en **humedal** (pantano, playa, orilla de
  lago) o en **bahía** (agua de ≤ 6 u), la especie se elige solo entre
  las **monturas de agua o anfibias cuya favorita son los peces**
  (`SpawnTable.isShoreMount`), con sus pesos de hora y de región:
  - en el humedal (tierra), solo las **anfibias** (se pueden bajar al
    suelo seco): el **Guardián del juncal** (#063, dormilón: no huye);
  - en la bahía, las anfibias y las de agua que nadan: Guardián de la
    bahía (#027), Guardián del juncal (#063), Selkie (#082), Nāga del
    templo (#116) y Carpa-dragón (#124).
- Si no hay ninguna (otro hábitat), la ranura sigue como siempre. El
  azar de la ranura no cambia (mismo orden de tiradas): solo se filtra
  la lista, así que sigue siendo **determinista por semilla** y el id
  de 32 bits es el mismo.
- Con ~5,3 criaturas por celda de 256 u, en una costa hay del orden de
  una montura de agua por cada celda cuya ranura 0 cae en la orilla: a
  < 400 u (el radio de activación) de cualquier playa o pantano suele
  haber alguna. Aparecen con el fundido de siempre.
- **Cómo se doma** (§17): con **peces** (caña: 3 palos y 2 cuerdas;
  `pesca_y_cocina.md`). Pescado crudo en la mano junto a ella (< 8 u,
  también nadando o desde la orilla): +1 corazón cada uno; con 3,
  mantén H. Las territoriales (Nāga, Carpa-dragón, Guardián de la
  bahía) también se rinden tras una pelea (§17.3).
- Costo: ninguno nuevo (sin consultas extra al mundo; el filtro es una
  lista de a lo más 10 especies por ranura 0).

### 5.2 Cerebro (IA barata)

Máquina de estados chica, decidida a **10 Hz**, con las criaturas
repartidas en 6 grupos para que cada cuadro piense solo una parte:

| Estado | Qué hace | Sale de ahí cuando… |
|---|---|---|
| **Pastar / buscar** | camina despacio entre puntos al azar cerca de su ranura, baja la cabeza a comer | se cansa del lugar, ve algo, llega su hora de dormir |
| **Pasear** | va a otro punto de su zona; la manada sigue al guía | llega |
| **Dormir** | se enrosca en un lugar protegido (bajo un árbol, en un hueco) | amanece (o anochece, si es nocturna), ruido fuerte cerca |
| **Curiosear** | se acerca hasta 6 u del jugador y lo mira, ladea la cabeza | el jugador se mueve brusco, pasa el tiempo |
| **Huir** | se aleja corriendo, nadando o volando, mirando atrás | está a > 40 u, o la calma el canto o la comida |
| **Advertir** (territorial) | se planta, baja la cabeza, eriza la cola | el jugador retrocede, o en la fase 6 abre zona |
| **Cardumen / manada** | boids (peces) o seguir al guía (lobos, zorros) | — |
| **Calma** (tras pelear, fase 6) | sentada, cansada, se deja acercar | 30 s |

- **Percepción** (§5.2.1, 2026-12-07): vista en un cono de 200° y 20 u
  (10 de noche), oído según cómo se mueve el jugador (despacio 2 u,
  caminando 6, corriendo 12, volando bajo 20). Lo que la tapa no deja
  ver. El temperamento cambia los umbrales.
- **Movimiento**: *steering* (buscar, huir, deambular, separarse,
  rodear obstáculos con 3 rayos cortos hacia adelante a 10 Hz). Las
  acuáticas en 3D dentro del agua, sin salir del agua; las terrestres
  esquivan el agua honda.
- **Día y noche**: cada especie tiene su hora. De noche salen los
  faroles (los zorros brillan) y algunas nocturnas son territoriales
  (las que atacan de noche, fase 6).

#### 5.2.1 Agro: vista corta, esconderse y territorio (2026-12-07, pedido del dueño)

El dueño: el radio con el que un animal te ve y te ataca era demasiado
grande; tiene que haber forma de esconderse, y si te alejas o sales de
su territorio, que deje de seguirte.

| Qué | Antes | Ahora |
|---|---|---|
| Vista, de día / de noche | 35 / 18 u, cono 220° | **20 / 10 u**, cono **200°** |
| Oído: despacio / caminando / corriendo / volando bajo | 4 / 12 / 25 / 40 u | **2 / 6 / 12 / 20 u** |
| Irrumpir (advierte la territorial, huye la tímida) | < 10 u | **< 6 u** |
| Territorio | — | **1,5 × su radio de hogar** (30 u con el de 20) |

- **Esconderse.** Entre sus ojos y tu pecho se traza una línea de vista
  (`SightLine`).
  - Muestras cada 0,6 u, 24 como máximo, que se cortan si:
    - pasan bajo el terreno (una loma tapa);
    - o tocan un obstáculo del mundo (árbol, roca; `obstaclePush` con
      sonda de 0,12 u).
  - Tapado, **no te ve** y **te oye a la mitad**: caminando a 8 u
    detrás de un árbol, no se entera; corriendo a 5 u, sí.
  - Se calcula solo si estás dentro de su vista (a menos de 20 u y a
    más de 1,5) y a su ritmo de cerebro (10 Hz cerca).
- **Agacharse** (2026-12-07, `primera_persona.md` §10): mantener **C**
  agacha y entra por `PlayerMotion.crouched` (ya no cuenta caminar
  despacio). Agachado **dentro de pasto alto o junto a un arbusto** que
  llegue al 80 % de tus ojos agachados, la vista queda tapada como en
  §5.2.1 (`PlayerSighting.hidden`): no te ve y te oye a la mitad.
- **Territorio.**
  - Fuera de su territorio no le importas: la territorial no advierte y
    la curiosa no te sigue.
  - Si estaba advirtiendo y te escondes o sales de su terreno, se calma
    sin atacar.
  - Si ella misma salió de su territorio (siguiéndote), vuelve a casa
    caminando.
- **Nocturnas que cazan** (§9 de `combate.md`): solo te buscan si te
  perciben (con la línea de vista) y estás en su territorio
  (`nightHunters`).
  - La persecución en sí es de la pelea, que no se tocó. Su tope sigue
    en `WildStrike`: se rinde a 16 u (de día) y a 30 u (de noche).
  - Para cortarla al salir del territorio, la sesión de combate tiene
    `CreatureController.inTerritory(key, p)`.
- **Pruebas**: `pruebas/Features/Creatures/AggroTest.cs`.
- **Fauna de caza**: `pesca_y_cocina.md` §13.3.1 (también se esconde).

#### 5.2.3 La marca de las que te pueden atacar (2026-12-15, dueño, 0.5.4)

El dueño pidió una marca chica y sutil sobre los animales que te pueden
atacar, que salga solo cerca o cuando te detectan y que no ensucie la
pantalla (`HostileMark`, `HostileMarkView`).

- **Quién la tiene.** Las salvajes territoriales, y las nocturnas solo
  de noche. No la tienen la tuya, las que se van, las que mueve una pelea
  ni las que calmaste.
- **Cuándo se ve.**
  - A menos de 12 u, siempre.
  - Hasta 28 u, si te notó (advierte o te caza).
  - Aparece en ~0,3 s y se va en ~0,7 s.
  - Hasta 6 a la vez, las más cercanas.
- **Cómo es.**
  - Un rombo facetado de ocho caras, de 0,07 + 0,03 × tamaño de lado,
    alargado en vertical.
  - Va sobre la coronilla, gira despacio y sube y baja un poco.
  - Es ocre rojizo apagado, con opacidad 0,7, sin sombra ni brillo.
- **Costo:** un draw instanciado.

#### 5.2.4 Huir corriendo de frente (2026-12-15, dueño, 0.5.4)

El dueño vio animales que al alejarse caminaban de lado y se iban
«teletransportando paso a paso»; otros huían bien. Eran los animales de
caza con cuerpo (`wildlife`: ciervo, uro, oveja, cabra, cerdo, jabalí,
gallina, faisán). El conejo, el zorro y el cangrejo usan el dibujo
simple y huían bien. Hubo dos causas:

- **El cuerpo saltaba al cerebro y quedaba quieto.**
  - Al huir, el cerebro sale a 3,5–6 u/s. El cuerpo, de frente al
    jugador, primero gira (§4.5.6) y se atrasa.
  - Pasadas 1,5 u de atraso, `FaunaBridge` lo corría adonde estaba el
    cerebro y le ponía la velocidad en 0. Volvía a atrasarse en ~0,35 s,
    y así toda la huida: unos 10 saltos, sin llegar a correr.
  - Ahora el salto empieza a 1,5 + 0,6 × rapidez u y el cuerpo sigue con
    la velocidad pedida.
  - Huyendo (> 1,2 u/s), el cuerpo acelera ×1,5.
- **De 12 a 34 u no se interpolaba.**
  - A 30 Hz y a 15 Hz el cuerpo se posaba solo en el cuadro de su paso:
    a 6 u/s y 15 Hz eran saltos de 0,4 u.
  - Ahora, en movimiento (> 0,8 u/s), se posa en cada cuadro,
    interpolado.
  - En las criaturas del Códice, las que van a más de 2 u/s también.
- Prueba: cada animal con cuerpo arranca mirando al jugador y huye a
  5 u/s. Debe dar a lo sumo 1 salto, pasar de 3,5 u/s y mirar hacia
  donde corre. Antes daba 10 saltos.

#### 5.2.5 Los huesos no se estiran (2026-12-24, dueño)

El dueño seguía viendo animales de caza cuyas partes se despegaban al
correr. Medido con cada animal corriendo en llano y en lomas:

- **El pie en vuelo se atrasaba de la cadera.**
  - Salía y llegaba suavizado (3t² − 2t³), y eso se aparta de un avance
    parejo hasta un 9,6 % de la zancada.
  - En un animal chico y rápido la zancada mide 7 a 15 patas: el pie
    quedaba más lejos que el largo de la pata y el hueso se estiraba. En
    llano, el ciervo a 6 u/s: 102 % de mediana y 231 % de peor.
  - Ahora se suaviza solo lo que deja el atraso en 0,12 patas
    (`StepPlanner.softFor`). El paso lento queda igual.
- **Tope duro.** Si aun así el pie queda más lejos que muslo + pierna, se
  levanta hacia la cadera. Vale para todas las criaturas.
- **En lomas de más de 34° el cuerpo se torcía.** `_turnFirst` comparaba el
  frente a nivel con el rumbo inclinado: la loma sola ya lo sacaba del
  cono de avance (0,6 rad). Ahora compara los dos sobre la loma. El lomo
  de la gallina a 1,5 u/s en 37°: 116 % → 5 %.
- Prueba (`FaunaHuidaTest.cs`): cada animal con cuerpo, a su rapidez de
  huida, a 60 y a 25 cuadros por segundo, en llano y en lomas. Ningún
  hueso de la pata se estira más de un 5 %.

#### 5.2.6 La pata nunca pasa de su largo (Aprobado, 2026-12-30, dueño)

El dibujo ya no estiraba los huesos (§5.2.5), pero el pie calculado sí quedaba
más lejos que la pata (jabalí 9 % y conejo 15 % de las muestras al huir de
golpe): se arrastraba detrás del cuerpo.
- **Despega cuando se estira.** Un pie apoyado que llega al largo de la pata
  se levanta ahí mismo, sin esperar su hora del ciclo: al arrancar salen pasos
  cortos y rápidos, y la zancada crece con la rapidez.
- **Pisa adelante aunque acelere.** El que va en el aire corrige dónde va a
  pisar si la rapidez cambió desde que despegó.
- **En el aire, la cadera lo lleva**: nunca más lejos que la pata.
- **Corriendo el lomo baja** hasta 0,88 × la pata (los de pezuña van parados a
  0,97 y no les quedaba lugar para el apoyo). Montada no: la silla no cambia.
- Meta: 0 muestras por encima de 1,0 × el largo. Se mide y se prueba con
  arranque instantáneo (`--animales`, `AnimalesV2Test.cs`).

#### 5.2.7 Pacer con calma (Aprobado, 2026-12-30, dueño)

- `CreatureBrain` sorteaba en cada decisión si comía: 5,3 cambios por segundo.
- Ahora **pastar** es quedarse en un lugar 8–18 s; ahí come 4–9 s, levanta la
  cabeza 1,5–3,5 s y repite. **Pasear** es ir hasta el punto elegido (tope
  20 s). Al llegar, pasta.
- Sale de su semilla. Lo que se manda en la sala (§9.1) no cambia.

#### 5.2.8 Uniones de las patas (Aprobado, 2026-12-30, dueño)

Se mide si las mallas de partes vecinas se siguen tocando (`--uniones`,
`pruebas/RevisionUniones.cs`): quieta, comiendo, andando, corriendo, girando y
al arrancar.
- **La cadera va con su tramo de lomo**, no con el rumbo de la cabeza: en la
  curva la pata de atrás quedaba en el aire al lado del anca. Se inclina con el
  torso.
- **El frente del muslo sale del costado de la cadera.** Se tomaba del rumbo, y
  corriendo el muslo va casi paralelo a él: el hueso se retorcía sobre sí mismo
  y su raíz se salía del cuerpo.
- **La raíz del muslo nace dentro del torso** (a 0,3 de su radio). No agrega
  triángulos y por fuera se ve igual.
- Queda: en la curva más cerrada (correr y girar 2 rad/s a la vez) la pata de
  atrás de afuera se separa un instante en unas pocas especies, y una pieza del
  ala del toro alado.

## 6. Doma por vínculo

> **2026-12-07**: el cierre cambió a 3 corazones (60) y se suman los dos
> caminos del dueño (comida y rendirse tras la pelea). Ver §17.

Sigue §5 del paraguas al pie de la letra; aquí van los números.

### 6.1 Confianza

- Medidor **0–100 por jugador y por criatura** (en coop, cada uno el
  suyo). Se ve como un círculo suave sobre su cabeza solo si estás a
  < 12 u **y agachado**.
- **Acercarse con calma**: agachado, a < 8 u, sin correr ni volar y no a
  sus espaldas (fuera del cono de 220°): **+2/s** (curiosa +3, tímida
  +1,5 y solo si estás a > 3 u, dormilona +4 mientras duerme).
- **Comida**: la favorita **+25** (una vez cada 10 s), otra comida **+5**.
  Se lanza (cae cerca y la come con el gesto de comer) o se da en la
  mano a < 2 u.
- **Canto** de la adarna o melodías que calman: **+1/s** a todas a < 20 u.
- **Calma tras pelear** (fase 6): todo lo anterior ×4 durante 30 s.
- **Sustos**: correr, volar o saltar a < 10 u: tímida **huye** y pierde
  15; curiosa pierde 5; territorial **advierte**; dormilona nada. Un
  susto cuenta **una vez cada 4 s** (2026-12-29: restaba en cada tick y
  correr medio segundo borraba 3 corazones) y se dice: «Se asustó:
  corriste o saltaste cerca». La que te sigue o ya tiene 3 corazones no
  se asusta de que corras.
- **Alejarse**: a > 30 u baja **−0,5/s**, solo lo que lleva del corazón
  a medias: los llenos no se pierden. Si llegó a ≥ 70, **recuerda 30**: la próxima vez empieza
  ahí (también si cambia de ciclo: el recuerdo va por su semilla).

#### 6.1.1 Doma en el agua (2026-12-09, pedido del dueño)

El dueño, tras probar la v0.4: «no sé cómo domar a los animales
acuáticos. Me acerco, nada, no pasa nada». Había tres causas:

- En el agua no hay agacharse (la C bucea), así que nadar nunca era
  «acercarse con calma»; y bucear contaba como saltar (brusco: la tímida
  huía y perdía 15).
- Sin confianza no se veía nada sobre ella: los corazones salían recién
  con algo de confianza. No había pista de qué hacer.
- Mantén H miraba 3 u **al centro** y la comida 8 u al centro. La
  acuática salvaje nada a media agua (1,5 radios bajo la superficie); el
  Guardián de la bahía (#027, ~3,5 de tamaño) tiene el centro a más de
  3 u de quien flota encima, aunque su lomo esté al lado. H nunca la
  tomaba.

Ahora:

- **Nadar despacio cuenta como acercarse con calma**
  (`TrustRules.swimMotion`). En la superficie, hasta **1,6 u/s** (el nado
  normal va a ~1,2); buceando, hasta **1,8 u/s** (el nado libre bajo el
  agua va a 1,4 y rápido a 2,2, `pesca_y_cocina.md` §5.4). Más rápido
  cuenta como caminar: no suma pero tampoco asusta. Quieto en el agua,
  como quieto en tierra.
- **La pista**: a < 8 u del borde de su cuerpo, sin que huya ni te
  advierta, sobre la salvaje salen sus corazones (vacíos si aún no
  confía) y qué hacer: «Nada despacio a su lado · pez en la mano y clic» (acuática
  o tú en el agua) o «Agáchate (C) cerca · bayas o pez en la mano y clic» (en
  tierra). Con 3 corazones, «Mantén H», como siempre. El aviso del Códice
  al conocer una acuática dice lo mismo.
  Además, las etiquetas de las criaturas casi no se veían: pasaban la
  distancia en u donde la HUD espera 0–1 (opacidad 1 − 0,6 × lejanía), y
  a más de ~1,7 u quedaban transparentes. Ahora la lejanía es la
  distancia entre 12 u: enteras de cerca y al 40 % a 12 u.
- **Alcance al cuerpo, en 3D** (`TrustRules.bodyGap`, al borde del
  eslabón más cercano de la columna): Mantén H a **≤ 2,5 u**
  (`bondReach`) y la comida a **≤ 8 u** (`feedReach`).
- **La que confía sube**: la salvaje que te sigue (le diste de comer) o
  que ya tiene 3 corazones nada cerca de la superficie, como la
  compañera (§18.1), y queda a tu alcance.
- Costo: ninguno notable (el borde del cuerpo recorre la columna, ≤ 12
  eslabones, solo de las que están a < 12 u).
- **Prueba en juego**: `--prueba --foto-doma <carpeta>` busca agua con
  patos y los fotografía junto al viajero. Después pone un Guardián de
  la bahía en agua honda, se le acerca nadando despacio, le da peces,
  mantiene H hasta domarlo y lo saca con V. Anuncia cada vista en
  `estado.txt` y lo medido va a `medidas.txt`. Pruebas de dominio en
  `AquaticTamingTest.cs`.

### 6.2 La territorial en la fase 5

**Fase 6 hecha** (`combate.md` §2 y §2.1, regla del 2026-12-06): con
compañera fuera (o montado) la territorial advierte 3 s (gruñe y amaga);
si sigues a ≤ 8 u y a su altura, **carga y lanza un tajo** (anticipa
0,7 s con una marca, tajo 0,3 s). La zona se abre en emboscada **solo
si el tajo conecta**; si te alejas a > 12 u durante la advertencia, si
esquivas o si vuelas más alto que su tajo (1,2 + 0,8 × tamaño u), no
pasa nada. Sin compañera ni montura, sigue amagando y se aparta. En
`--medir` no advierte (las peleas van apagadas).

Hasta que exista la pelea (fase 6), la territorial que advierte **amaga**
(avanza 2 u, se planta, gruñe) y, si el jugador no retrocede en 3 s, se
**aparta**: no hace daño. Se puede domar solo con comida y calma (más
lento). En la fase 6 su advertencia abre la zona de pelea.

### 6.3 El gesto final

- Al llegar a 100, aparece **«Mantén E»**. Mientras lo mantienes (1,5 s)
  el viajero **extiende la mano** (brazo con IK de dos huesos hacia la
  frente de la criatura) y la criatura **se acerca y apoya la cabeza**
  (su cuello con el mismo IK de mirada, hacia la mano).
- Al soltar antes, no se pierde nada: se puede repetir.
- Al terminar: luz suave, la entrada del Códice pasa a **vinculada** y se
  pide un nombre (con uno sugerido por el generador de nombres de su
  cultura; se puede dejar).

## 7. Compañeras

### 7.1 Grupo, sacar y guardar

- Grupo de **4** además del ave (§5.1 del paraguas). Si el grupo está
  lleno, la nueva va al **establo** (hasta la fase 9, el establo es una
  lista en el inventario de criaturas).
- **V**: llama o guarda a la equipada (§7.4); montado, cambia a la
  siguiente montura del grupo. Cómo sale y cómo se va: §7.1.1. (Antes decía R; R quedó en el
  inventario y la tecla real es V desde la fase 5.)
- **La equipada**, siempre a la vista: abajo a la derecha, sobre el
  radar, un rótulo con su color, su nombre y «V llamar», «V despedir» o
  «V cambiar» (montado). Sin criaturas no hay rótulo.
- **Una sola fuera a la vez, contando el ave** (2026-12-07,
  `combate.md` §7.1): sacar una compañera manda al ave a descansar y
  llamar al ave guarda a la compañera. Se empieza sin ninguna.
- El toque de **V** ahora guarda e invoca, también al ave: §7.1.1.

#### 7.1.1 Despedir y llamar, con su cuerpo (2026-12-30; la tecla, 2026-12-09)

> **La guardada no vuelve a salir sola** (dueño, obra-v3, 2026-12-18:
> «a veces la guardás y vuelve a salir sola»). La causa: la que estaba
> afuera en la partida guardada queda pendiente para salir al cargar
> (`_pendingOut`), pero solo salía si no había otra afuera; si la
> había (venía del mundo de antes o la sacó la herramienta de
> desarrollo), quedaba esperando. Al guardar la de afuera, la
> pendiente salía sola. Ahora lo pendiente **se intenta una sola vez**,
> al cargar: si ya hay una afuera, se olvida. También se olvida en
> cuanto el jugador saca o guarda algo (V, Equipo). Al cargar otro
> mundo, la de afuera del mundo de antes se quita (no pasa al nuevo).

Pedido del dueño tras probar v0.4.0: «tiene que haber un botón para
guardar a la criatura que tenga afuera: el ave, una acuática,
cualquiera; solo puedo tener una afuera. Invocarla y desinvocarla.
[…] Si no la guardé, que haga lo que hace ahora».

- **La tecla es la V de siempre** (un toque). No choca con F3 (la vista),
  la rueda del ratón (la barra) ni la X (llamar).
  - **Con una afuera**, la despide, sea la compañera o el ave. Sirve a
    cualquier distancia: es la tuya y la ves en el rótulo.
  - **Sin ninguna afuera**, invoca la última que estuvo afuera
    (`CompanionParty.last`, o el ave si fue la última: `birdLast`).
  - **Montado no se guarda la montura.** En una criatura, el toque sigue
    cambiando a la siguiente montura (§7.4). En el ave dice «Primero
    bájate».
  - Si no la guardas, todo sigue igual: te sigue (§7.2.1), la X la llama
    y Equipo elige (§7.4).
- **Guardarla es despedirla** (dueño, 2026-12-30: «esto de absorberlos… está
  medio raro»; `Parting`, C# puro). Nada de luz que entra al cuerpo: se da
  vuelta y se va **caminando, nadando o volando** (las de alas), lejos de ti, y
  se funde con la distancia.
  - Empieza a fundirse a 5 u + 2 × su tamaño de donde estaba y deja de verse 9 u
    después. Encerrada, se funde igual entre los 7 y los 9 s.
  - No entra al agua si es de tierra ni sale si es de agua, y rodea barrancos y
    paredes; por donde va, sigue.
  - Mientras se va ya no cuenta: ni pelea, ni se monta, ni se acaricia.
  - Lo mismo cuando se va por otra: al cambiar de montura, al equipar otra desde
    el menú, en la pelea o al quedar donde no puede seguirte (§7.3.9).
- **Llamarla la trae igual** (`SummonPath`): entra a **14 u** de ti (o 10, o 7),
  a un costado y detrás de lo que ves, desde donde tenga camino libre, y viene
  corriendo, nadando o volando hasta su lugar.
  - En la pelea entra a 7 u: no hay tiempo para más.
  - Si todavía se estaba yendo, da la vuelta.
  - Sin ningún camino libre (una cueva angosta), aparece en su lugar con fundido.
  - Al cargar la partida, la que estaba afuera aparece a tu lado con fundido.
- **El ave** hace lo mismo volando: se aleja 6 s (~150 u) y vuelve desde 70 u, por
  detrás. Cayendo entra lanzada a 22 u y te atrapa en ~1 s.
- **En la sala** los demás ven lo mismo: cada PC hace la despedida desde donde
  estaba el dueño, y la posición de la que viene viaja hasta ±60 u (antes ±8). El
  estado del jugador dice si su ave descansa; antes los demás la veían quieta
  donde la guardó.
- **Su lugar** (`SummonSpot`, Dart puro; el mundo se pregunta por
  `SummonProbe`):
  - **Delante**, en la dirección de la cámara, con el borde de su cuerpo
    a **0,9 u (~3 m)** de ti, mirando hacia adelante.
  - Si ahí no cabe, prueba el doble de lejos y luego girando a tu
    alrededor (±35°, ±70°, ±110° y atrás) antes de rendirse.
  - Siempre a tu nivel: a ≤ max(1,5 u, su alto + 0,5 u) de ti. No sale
    al pie de un acantilado ni debajo del lomo de un titán.
- **Según dónde estás tú:**
  - **En el suelo** (también el lomo de un titán, el piso de una obra o
    un pedestal): las terrestres y las voladoras.
  - **En el agua**: solo las acuáticas (y las anfibias) y el ave, que
    queda flotando posada sobre el agua (`mount.md` §18.1).
  - **En el aire** (cayendo o planeando): el ave y las que
    vuelan (dueño, 2027-01-01: «en el aire debería poder llamar si vuela»). La
    que se monta llega de atrás y de abajo en 0,3 a 0,9 s (`AirCatch`), te
    atrapa y sigue volando con tu impulso; la que no se monta vuela a tu lado.
    A menos de 4 u del suelo es un salto: sale en el suelo.
  - Si no se puede: «Aquí no puede salir X».
- **Se decide por lo que hay bajo el punto de aparición**, no por el
  planeta:
  - el piso cuenta lo que se pisa: el terreno, el lomo de un titán y
    los pedestales (`PlanetFlightWorld.raised`). Lo que queda más alto que
    tu nivel es techo: con un titán del cielo encima, su lomo contaba como
    piso y en pleno campo decía «No hay espacio» (0.29.3);
  - el agua cuenta el mar, los lagos y el agua que pone el jugador
    (`liquidSurface`).
- **Espacio mínimo**, de su cuerpo (`SummonNeed.of`): largo de la
  columna × ancho del lomo × alto de pie. El ave posada mide
  1,6 × tamaño de largo.
  - **Terrestre**: la huella (5 × 3 puntos) tiene que ser piso a ±max(0,3 u,
    35 % del largo) del centro, sin agua de más de 0,3 u. Esferas a lo
    largo del cuerpo, a media altura y arriba, no pueden tocar nada
    sólido: un hueco estrecho no alcanza.
  - **Acuática**: toda la huella tiene que ser agua de **al menos media
    altura de hondo**. Un charco de 1 × 1 no alcanza; un estanque sí.
  - Si no cabe: «No hay espacio para X aquí».
- **En un titán viaja con él.** El piso del lomo cuenta como suelo para
  la que está encima (`FlightCreatureWorld.groundPoint`, hasta 1,5 u
  por encima de su punto: la que va por el terreno bajo un titán del
  cielo no sube a él). Cuando el lomo lleva al viajero
  (`WorldGame.carry`), la compañera parada en él se mueve lo mismo
  (`WorldGame.onCarried` → `CreatureBody.carry`, sin cortar el paso).
  - Es el mismo gancho que lleva al viajero, en el orden nuevo de
    `onColossusFrame`.
- **Se guarda en la partida** y viaja al coop en `criaturas.json`:
  `out` (la que está afuera), `last` y `bird`. Al cargar, la que estaba
  afuera vuelve a salir a tu lado. El ave guardada queda `resting`
  (`combate.json`).
- Pendiente:
  - El agua puesta sobre el lomo de un titán: hoy el agua de celdas
    solo existe sobre el terreno, así que ahí no sale la acuática.
  - Si saltas o vuelas fuera del lomo, el titán ya no lleva a la
    compañera. Se queda donde estaba, y la X o la V la traen.
- Tests:
  - `DespedidaTest.cs`: se aleja y se funde, encerrada también, no pisa el
    agua, de dónde entra la que llamas, el ave, y lo que viaja en la sala.
  - `SummonSpotTest.cs`: charco chico no, estanque sí, estanque
    poco hondo no, lomo sí, agua en el lomo sí, borde del lomo, hueco
    estrecho no, prueba alrededor, reglas por medio, el ave en agua y
    suelo.
  - `SummonStoreTest.cs`: `out`, `last` y `bird` en la partida;
    partida vieja; el cuerpo viaja con el lomo; medida de cada especie.
  - `BirdStoreTest.cs`: guardar el ave, montada no se guarda,
    invocarla en el suelo, y cayendo te atrapa.
- Sin probar aún en el juego.

### 7.2 Seguir y llamar

- **Seguir**: va a un punto detrás y al costado del jugador, a
  `1,5 + 1,2 × tamaño` u. Si el jugador se para, ella se para cerca y
  hace gestos (olfatea, se sienta, mira lo que mira el jugador). El
  puesto exacto está en §7.2.1.
  Esquiva al jugador con un radio de separación (nunca se le mete
  debajo).
- Va **a pie, nadando o volando** según su tipo y lo que hay: una
  terrestre no entra al agua honda (espera en la orilla y la rodea si
  puede); una acuática que no puede seguir por tierra **se guarda sola**
  con un fundido a > 60 u y vuelve a salir al acercarte al agua.
- **Llamar (G, silbido)**: viene a la carrera. A > 150 u (o sin camino)
  aparece a tu lado con el fundido de luz.
- **Trabada** (2026-12-09): como choca con lo sólido (§4.7.2), puede
  quedar contra una cerca o una roca. Si quiere moverse y en **3 s** no
  se acerca 0,25 u a su puesto (`FollowUnstuck`):
  1. **Rodea**: 1,5 s hacia un costado (75° del camino, cada vez del
     lado contrario a la anterior).
  2. Si vuelve a trabarse 3 s: **salta** hacia su puesto (0,9 s, el
     saltito de siempre, sin chocar mientras está en el aire).
  3. Si aún así sigue trabada 3 s: **aparece a tu lado** con el
     fundido de luz.
  - Al acercarse a su puesto (< 1 u) o al avanzar, vuelve a empezar.
  - Test: `FollowUnstuckTest.cs`.

#### 7.2.1 Cerca, pero no tan cerca (2026-12-09)

Pedido del dueño tras probar v0.4.0: «si se va a acercar que se acerque,
pero no tan cerca». Antes, el puesto salía de hacia dónde mira el
jugador. Al girar quieto, ella daba la vuelta a tu alrededor y pasaba a
tu costado o por delante. Ahora (`FollowPost`):

- **Caminando** (> 0,6 u/s): el puesto queda detrás de **hacia donde
  caminas**, no de hacia donde miras. Va del costado en que ya está, así
  no te cruza por delante.
- **Quieto**:
  - si ya está a ≤ 1,6 × su distancia de ti, **se queda donde está**: no
    te rodea ni se te pone delante;
  - si está más lejos, viene derecho desde donde está y para a su
    distancia, de su lado.
- **Nunca para más cerca de 0,8 u (~2,7 m)** de ti, al borde de su
  cuerpo. Su distancia es `max(1,5 + 1,2 × tamaño, 0,8 + media
  columna)`.
  - Si te le acercas tú (para montarla), no se aparta.
- Montarla con E: solo si es el objetivo bajo el punto de mira y estás a
  ≤ 0,5 u (~1,5 m) del borde de su cuerpo (`mount.md` §15.7).
  - El silbido que viene a recogerte (`combate.md` §17.10.5) no cambia:
    corre a tu costado y te monta sola.
- Test: `FollowPostTest.cs`.

#### 7.2.2 Montar con E, de cualquier tamaño (pedido del dueño, obra-v3, 2026-12-18)

«Montar es difícil con criaturas altas.» Antes valía solo el eslabón
del lomo más cercano, que en una alta va a 2–3 u de altura: mirando al
frente, quedaba fuera del cono de la E (7,5°). Ahora (`MountPickup.aim`):

- **Cerca**: a ≤ `0,5 + 0,3 × tamaño` u del borde de **cualquier parte**
  de su cuerpo, medido en planta: cabeza, columna, muslos, cañas y cola
  (`CreatureBody.hitSpheres`). Al lado de una alta, su pata o su flanco
  están cerca aunque el lomo esté lejos.
- Y una de dos:
  1. **Apuntas a cualquier parte** de su cuerpo (la pata, el cuello, la
     cabeza, el lomo): la más centrada en el cono de 7,5°.
  2. **Estás a su lado mirándola**: en planta, la vista apunta a ≤ 50°
     de ella, a cualquier altura (mirando al frente, arriba o abajo).
     El punto de la oferta queda en tu vista, a la profundidad de su
     cuerpo, así que la E la elige.
- De espaldas o más lejos, no. Sigue siendo tímida, como el ave: lo de
  enfrente (recoger, accionar) le gana, salvo que estés al lado
  mirándola.
- Test: `MountPickupTest.cs`, con la más alta, una mediana y la más
  baja de las terrestres: al lado mirando al frente, arriba y abajo
  monta; de espaldas o a 3 u, no.

#### 7.2.3 Rodea la obra para seguirte (pedido del dueño, obra-v3, 2026-12-18)

Con el jugador detrás de una pared, la compañera iba derecho y quedaba
empujando la pared. A los 3 s probaba un rodeo de costado, después un
salto (que **no choca**: caía dentro de la pared) y al final aparecía a
tu lado.

- **Busca un camino** (`SolidRoute`): si algo sólido corta la línea de
  su centro a su puesto (se mira cada 0,25 s, a la altura de las patas
  y del lomo), arma un camino en una grilla local alrededor de ella:
  celdas de su medio ancho (entre 0,25 y 0,6 u), A* de 8 vecinos sin
  cortar esquinas, hasta 1500 celdas exploradas. Cada celda pregunta lo
  sólido una vez, solo si el A* la visita. Va al punto más lejano del
  camino que ve derecho (de los 6 próximos).
  - **El ancho** es el del cuerpo con las caderas y el muslo
    (`CreatureBody.halfWidth`), no solo la columna: con la columna
    sola, el camino pasaba por donde se trababan las caderas.
  - Se prueba con el 85 % de ese ancho (el cuerpo se resbala un poco por
    los bordes; menos dejaba pasar el camino por rendijas donde el
    cuerpo no entra).
  - **Una puerta más angosta que la celda**: si el centro de la celda
    está tapado, se prueba corrido ⅓ de celda a cada lado y vale el
    punto libre (sin eso, la grilla casi nunca caía en el hueco).
- **Se rehace** cada 1 s mientras siga tapado, o antes si su puesto se
  movió más de 1,5 u.
- **Sin camino** (el jugador en una casa cerrada): **se frena** afuera,
  junto a la obra, mirándote; no empuja la pared. Si sales, te sigue.
- **El salto del destrabe no se hace cerca de algo sólido**: pasa
  directo a aparecer a tu lado (con el fundido de luz). Aparece en un
  lugar libre.
- La fauna salvaje no busca caminos (se resbala por el costado,
  §4.7.5); solo la compañera que te sigue.
- **Prueba** (`CreatureObraTest.cs`): una pared larga entre ella y su
  meta (derecho queda contra la pared; con el camino llega), una pared
  en L con la meta detrás del rincón y una casa de un piso con la puerta
  abierta: llega dando la vuelta o por la puerta, sin meterse. Con la
  casa cerrada, no hay camino y se frena afuera. Sin nada en el medio
  va derecho y no arma camino.
- **Pendiente de la obra** (no es de las criaturas): una pared del piso
  de arriba sobre una puerta, sin piso al lado, baja su faldón hasta el
  suelo (`PieceRecords._skirt`, «pared suelta») y **tapa el hueco de la
  puerta**, también para el viajero. Por eso la prueba usa una casa de
  un piso.

### 7.3 Montar

- **E mirándola y cerca** de una montable (§7.2.2: cualquier parte de
  su cuerpo, o al lado y mirándola; `mount.md` §15.7): el viajero sube (salto corto hacia la
  montura de 0,35 s; IK de las piernas a los costados del lomo).
- **Va sentado a horcajadas**, con la misma pose que en el ave
  (`TravelerModel.update(riding: true)`: piernas abiertas a los
  costados, rodillas dobladas, inclinado adelante según la rapidez), y
  la cadera pegada al lomo: `MountTuning.saddleHeight` es la altura de
  pie del cuerpo (patas × 0,85; el radio sin patas) más el radio del
  lomo y 0,015 u de montura. La física del viajero montado usa esa
  altura como `groundOffset`, y la montura lo sigue con el centro de
  la columna justo debajo. Una prueba lo comprueba con el cuerpo de pie
  de cada montable (2026-12-06: antes iba parado 0,12 u por encima).
- Cada tipo usa su física (todas a paso fijo, con `FlightTuning` o el
  equivalente de su tipo, escaladas por tamaño y stats de §4.6 del
  paraguas):
  - **Tierra**: correr como el viajero pero más rápido; salto según la
    especie; sprint = galope (gasta estamina, §4.2 del paraguas).
  - **Agua**: nada en la superficie; **C** o mirar abajo con sprint
    **bucea** con el jugador encima (el jugador respira mientras va
    montado); el guardián baja más hondo que la manta. **Nunca sale del
    agua** (§7.3.6).
  - **Anfibia** (honu): nada y camina, las dos lentas.
- **En el agua** (§4.4 del paraguas): la terrestre va al 70 % con el
  agua a las patas, 35 % al pecho, 10 % al lomo, con el aviso suave «Tu
  montura no nada bien». La acuática no sale del agua (§7.3.6); si
  quedó en tierra (la sacaste ahí), se arrastra a 0,6–1 u/s hasta el
  agua.
- Bajarse (E) deja al jugador de pie o nadando.

#### 7.3.1 Silla sobre la columna (2026-12-07)

Pedido del dueño: montado a veces flotabas sobre el lomo y, con el
vaivén de la columna, te metías en el cuerpo. La altura teórica
(`saddleHeight`) sigue siendo la de la física, pero **lo dibujado se
apoya en el lomo real**:

- **Dónde va la silla** (`CreatureBody.saddleAt`): en cuadrúpedos, a
  medio camino entre la cruz (los hombros, el eslabón de las patas
  delanteras) y el centro de la columna; en las serpientes, sobre el
  cuello (el primer cuarto, §7.3.6); en los demás, el centro. Se
  interpola entre eslabones.
- **Cada cuadro** se toma ese punto de los marcos ya interpolados
  (`saddleFrom`): posición, arriba y adelante del eslabón. El lomo está
  a `radio × 0,95` (`CreatureBody.backTop`) sobre la línea de la
  columna y el centro del jinete va `TravelerBody.saddleGap` más arriba
  (la pelvis dibujada baja 0,035 + 0,012 × 1,8 bajo el centro, más 1 cm
  de montura). Con el viajero ×1,8 de fase 3.
- El jinete se **dibuja desplazado** a ese punto (`creatureSeatShift`
  en `world_game`, tope 0,6 × el tamaño de la criatura) y **se inclina
  con el lomo** (cabeceo y alabeo del eslabón): sube y baja con el paso,
  se inclina en las cuestas, sin flotar ni hundirse. La física no se
  toca (sigue a paso fijo con `saddleHeight`).
- **Piernas según el lomo** (`TravelerBody.rideLegs(radio)`): con un
  lomo angosto (el ave) va agachado con los muslos adelante; con uno
  ancho (alce, elefante) abre los muslos por encima del costado y deja
  colgar las piernas (rodilla 2,2 → 1,3 rad, apertura 0,45 → 1,35). La
  rodilla siempre queda fuera del costado (`kneeOut > radio`).
  Sobre una criatura se usa la pierna a horcajadas por geometría
  (§7.3.7); esto queda para el ave.

#### 7.3.2 Saltar montado (2026-12-07)

- **Espacio** montado en tierra salta, con la física a paso fijo del
  jinete (la misma de a pie, `jumpLift` de `MountTuning`). La criatura
  dibujada sube con él (los marcos se levantan lo que el jinete está en
  el aire), así no se separan.
- Altura: `jumpLift = 4,5 × (0,8 + 0,4 × largo de patas)` (patas
  largas saltan más). Las anfibias saltan al 60 %.
- **No saltan** (`MountTuning.noJump`, por especie): Honu (#26),
  Guardián del juncal (#63), Hipopótamo de loto (#65), Selkie (#82),
  Tortuga gigante (#102) y Elefante blanco (#112): pesadas o de
  caparazón; sobre ellas Espacio no hace nada. Tampoco saltan las de
  menos de 2 patas ni las acuáticas (en el agua Espacio sigue siendo
  subir).

#### 7.3.3 Cámara montada (prueba de bab2621, 2026-12-08)

Al montar a Nuevefaroles la cámara se quedaba en 1.ª persona: el cambio
a 3.ª de `primera_persona.md` §3 solo miraba al ave, no a las criaturas.
En 1.ª, la cabeza de la montura tapaba medio cuadro abajo al centro.

- **Al montar cualquier montura** (el ave, una criatura de tierra, de
  agua o anfibia) se pasa a 3.ª (`RideCameraMode`). Montado, F3
  puede entrar a 1.ª a mano y se respeta. Al bajar se vuelve a 1.ª: a
  pie no hay 3.ª persona (`primera_persona.md` §3.3). Cambiar de montura con V no cuenta como bajar.
- **La 3.ª persona queda fuera del cuerpo** (`MountCamera.sizeFor`): el
  tamaño de la cámara es el de a pie (1,8) o, si la criatura es larga,
  el que deja la cámara (1,3 × tamaño detrás de la silla) a 0,7 u de la
  grupa más el 60 % de la cola más larga. Las nadadoras sin patas
  tienen tope 2,5 (§7.3.6): con la silla en el cuello la cola queda
  lejos y abajo, y la cámara queda centrada en el jinete (antes, con la
  silla al medio, el Guardián la llevaba a ~5, a 7 u del jinete).
- **Se ve entera con el jinete, como el ave** (dueño, obra-v3,
  2026-12-18: «la cámara de las monturas terrestres está demasiado
  cerca»). `MountCamera.frameFor` busca el tamaño de cámara más chico
  con el que **toda** la criatura en reposo (cabeza, columna, colas y
  los pies en el suelo bajo la silla, cada uno con su radio) cabe en el
  85 % del campo de visión de 3.ª persona (50° de alto, 16:9), con la
  cámara detrás y arriba del jinete como siempre. La distancia y la
  altura salen del tamaño de cada criatura: Onagro ~3,2 (antes 1,8),
  Elefante blanco ~5,7 (antes 2,1), Guardián del juncal ~7,2. Las
  nadadoras sin patas siguen con su tope de 2,5 (§7.3.6).
- **En el aire cuenta lo que miden sus patas, no el suelo** (dueño, 2027-01-01): llamada en plena
  caída, los «pies» quedaban a cientos de metros y la cámara se iba al máximo.
- **En 1.ª, la vista pasa por encima de su cabeza**, como en el ave
  (`mount.md` §2): sube suave hasta 0,08 u sobre lo alto de la cabeza.
  Los ojos del jinete van sentados.
- Test: `MountCameraTest.cs`. Revisa la regla de 1.ª y 3.ª, y que
  en cada montura de tierra y agua, quieta y caminando, la cámara quede
  fuera de las esferas del cuerpo y de la cola.

#### 7.3.4 Montura terrestre firme y con peso (2026-12-08, pedido del dueño)

Montado, el andar era «demasiado loco»:
- Llegaba al tope en ~0,3 s.
- Giraba 5 rad/s a toda carrera, sin importar el tamaño.
- La esquiva la daba vuelta de golpe hacia la dirección pedida, o daba
  un salto hacia atrás.

Ahora la física del jinete (`FlightTuning`) lleva peso por tamaño, con
s = √(tamaño acotado a 0,8–2,5), en `MountTuning`:

| Número | Terrestre y anfibia | A pie |
|---|---|---|
| Giro parada o al paso (`faceTurnRate`) | 3,2 / tamaño rad/s (anfibia ≤ 3) | 10 |
| Arranque (`groundResponse`) | 3 / s (1/s) | 8 |
| Frenado (`groundBrake`) | 4 / s (1/s) | 8 |
| Agarre de lado (`sideGrip`) | 18 / s u/s² | sin tope |
| Esquiva (`dodgeSideways`) | salto lateral de 1,2 × tamaño u | rodada |

- **Agarre.** A toda carrera gira como mucho `sideGrip / rapidez` rad/s,
  así una montura grande traza curvas en vez de pivotar. Como ya frenaba
  al girar mucho (avanza × cos del ángulo), un giro de 180° primero
  frena y después gira.
- **Esquiva lateral** (`combate.md` §14): salta al lado de la dirección
  pedida (sin dirección, a la derecha). No cambia hacia dónde mira ni
  frena; `FlightState.dodgeSide` guarda el lado.
- El cuerpo procedural montado sigue al jinete como antes (§7.3). La
  regla de «girar antes de ir» de §4.5.6 no se aplica montada: ahí manda
  el jinete.
- **Test** (`MountWeightTest.cs`):
  - La montura terrestre más chica tarda más de 0,5 s en llegar al 90 %
    del sprint, y la más grande más que ella.
  - A toda carrera, un giro de 180° no pasa del agarre.
  - La esquiva no cambia el frente y la mueve de lado.

#### 7.3.5 Montado no se atraviesa nada (2026-12-09, pedido del dueño)

La física del jinete ya probaba una esfera en la silla y otra de patas
apoyada en el suelo (`granja.md` §6.1). Pero la criatura es larga: la
cabeza y el pecho van ~½ columna por delante de la silla y entraban en
rocas, troncos y cercas antes de que la silla tocara nada.

- `FlightTuning.chestReach`: a esa distancia por delante (el pecho) y a
  0,8 de ella por detrás (la grupa) se prueban esferas del radio del
  cuerpo a dos alturas: a media altura entre el suelo y la silla, y
  abajo, con el centro a 0,15 u (`FlightPhysics.chestKnee`; así una
  cerca la toca de lado y no por arriba). Lo que empujen se suma al
  empuje de la silla (solo de lado), así que se resbala por el costado.
- Terrestre y anfibia: `chestReach = 0,4 × largo de la columna`
  (`MountTuning.chestReach`). A pie y en el ave vale 0 (no cambia).
- El cuerpo procedural montado también choca (§4.7.2): si algo se cuela
  entre las esferas, la cabeza se aparta en vez de atravesarlo.
- Test: `MountSolidsTest.cs`. Con la monta de tierra más chica y la
  más grande, se corre 6 s a toda carrera contra un tronco, una roca y
  una cerca. Ni la silla ni el pecho ni la grupa quedan dentro de la
  forma más de 0,03 u de lado (la de patas la prueba
  `farm_collision_test`), y el pecho no cruza la cerca. Sin pecho (como
  antes), la grande metía la cabeza al otro lado de la cerca.

#### 7.3.6 Montar en el agua: medio por especie (2026-12-09, pedido del dueño)

El dueño, montando al Guardián de la bahía: «la montura en el agua va,
pero malísima… si es un animal que solo puede nadar, no se puede salir
del agua… la culebra esta, ese va súper rápido y se sale y aparte vas
como muy atrás». Había cuatro problemas:
- La acuática salía a tierra arrastrándose.
- Al subir rápido de un buceo saltaba fuera del agua y caía en la playa.
- Llegaba a 12 u/s en ~0,3 s (el resorte de a pie, 8/s) y giraba 4 rad/s.
- La silla iba al medio de una columna de 8 u: el jinete quedaba 4 u
  detrás de la cabeza y la cámara a 7 u de él.

**Medios por especie.** Cada montable tiene un medio, que sale de
`MountKind` y del cuerpo:

| Medio | Quiénes | Agua | Tierra | Aire | Compañera afuera (§7.3.9) |
|---|---|---|---|---|---|
| Aire (`air`) | las aves | la roza planeando; no se posa (`mount.md` §18.2) | camina | vuela | te sigue por donde vayas |
| Tierra (`land`) | cuadrúpedas y bípedas de tierra | vadea hasta el largo de sus patas; más hondo es un muro (§7.3.8) | corre y salta | salta | se guarda si cruzas agua a más de 40 u de ella |
| Agua (`water`) | sin patas: Manta del velo, Guardián de la bahía, Nāga del templo, Carpa-dragón | nada y bucea | **no sale** | no | se guarda si te vas por tierra a más de 40 u |
| Agua y tierra (`amphibious`) | con patas: Honu, Guardián del juncal, Hipopótamo de loto, Selkie, Caballo del lago, Búfalo de agua | nada a ras, lenta; **no bucea** (§7.3.8) | camina y sale del agua | no (algunas saltan) | te sigue por donde vayas |

Las compañeras que no se montan siguen la misma regla según su cuerpo
(`CompanionReach.mediumOf`): las acuáticas (peces, mantas, serpientes
de bahía) son de agua; las que vuelan, de cualquier medio; las demás,
de tierra.

- Un test (`WaterMountTest.cs`) asegura que las de agua no tienen
  patas y que las anfibias sí. Una montura de agua con patas o una
  anfibia sin patas tendría que pensarse aparte.
- Las acuáticas que no se montan (peces, morenas) ya viven solo en el
  agua por su cerebro (§5.2); esto es la física del jinete.

**La orilla** (`FlightTuning.waterOnly`, `FlightPhysics._keepInWater`),
solo en las de agua:
- Se mira la silla y la cabeza, a `shoreReach` por delante: de la silla
  a la punta del hocico más 1,5 u de margen (`MountTuning.headReach`).
  Sin el margen, en la prueba en juego la cabeza nadando se adelantaba
  y quedaba sobre la playa, alzada por el pasto. Si alguna cae en
  tierra, se toman 8 muestras a 1,5 u alrededor de la cabeza para saber
  hacia dónde está la tierra.
- Del paso se saca lo que va hacia la tierra (se desliza a lo largo),
  más un empujoncito de 0,4 u/s de vuelta al agua.
- **Se frena** más cuanto más de frente: la rapidez pierde
  `(1 − a)² × 8` por segundo, con `a` la parte del paso que queda a lo
  largo (1 rozando, 0 de frente). Con `(1 − a)` sin cuadrado, en juego
  a 45° se deslizaba solo 2 u en 5 s. Al principio se recortaba la rapidez a
  lo que quedaba a lo largo, pero eso se acumulaba paso a paso: en
  diagonal se apagaba sola (en juego, 1,3 u en 5 s).
- El cuerpo gira de a poco (su `faceTurnRate`) a lo largo de la orilla,
  hacia el lado más cercano a donde miraba. De frente contra la orilla,
  se queda quieta mirando la playa.
- Buceando, igual. Al llegar a la superficie **queda flotando**: no hay
  salto fuera del agua (`breachMinClimb` no aplica).
- No salta: `jumpLift` = 0. En el agua, Espacio es dar brazada o subir.
- Costo: solo cerca de la costa, 2 consultas `isWater` por paso más 8
  cuando toca. Lejos de la orilla, 2.

**Rapidez y peso** (`MountTuning.forGenome`, `waterTop`), con h =
√(tamaño acotado a 0,8–2,5):

| Número | Antes | Ahora |
|---|---|---|
| Tope con Shift | 55 % del aire (12 u/s a 5★) | 35 % (7,7 u/s a 5★; Guardián 3★ ≈ 6,3) |
| Sin Shift | 50 % | 60 % del tope |
| Arranque / frenado (1/s) | 8 / 8 | 1,5 / h y 2 / h (~2,5 s al 90 %) |
| Giro parada (`faceTurnRate`) | 4 rad/s | 2,6 / h (Guardián ≈ 1,6) |
| Agarre de lado (`sideGrip`) | sin tope | 8 / h u/s²: a toda rapidez traza curvas de ~0,8 rad/s |
| Giro buceando (`airTurnRate`) | 1,4 | 1,6 / h |
| Cabeceo y vertical buceando (`pitchResponse`, `waterResponse`) | 3 y 2,5 | 1,8 y 1,8: entra y sale del buceo suave |
| Brazada (Espacio) | +25 % del tope | +12 % |

**El jinete en el cuello.**
- `CreatureBody.saddleAt`: en las serpientes va en el primer cuarto de
  la columna (`CreatureBody.saddleShare`); el Guardián lo lleva a ~2 u
  de la cabeza en vez de 4.
- Montada, lo que el cuerpo pone **bajo el jinete es la silla**
  (`CreatureBody.saddleSpine`) y no el centro de la columna (`_carry`).
  Así lo dibujado casi no se corre (`creatureSeatShift` ≈ 0) y el
  jinete queda donde lo pone la física: la cámara sigue a esa posición.
  Rige para todas las monturas.
- Cámara: tope 2,5 en las nadadoras sin patas (§7.3.3).

**Test** (`WaterMountTest.cs`): un mundo con mar hondo de un lado y
playa del otro. Con cada montura de agua:
- A toda rapidez contra la orilla durante 10 s, la silla nunca sale del
  agua, nunca cae y termina frenada (< 1 u/s), con la cabeza en el agua.
- En diagonal, se desliza más de 6 u a lo largo de la orilla.
- Al subir de un buceo a toda brazada, no salta: queda flotando.
- Su tope es ≤ 8 u/s y tarda más de 1 s en llegar al 90 %.
- Una anfibia, en cambio, sale a la playa.
- `mount_camera_test`: en las serpientes de agua la cámara es ≤ 2,5 y
  la silla va antes del 30 % de la columna; la cámara sigue fuera del
  cuerpo en todas.

**En juego** (`--prueba --foto-doma`, fases 16–18: tras bucear, 9 s de
vueltas con Shift, a toda rapidez hacia la orilla más cercana y 5 s en
diagonal contra ella), con el Guardián de la bahía 3★:
- Tope 6,25 u/s y la cabeza a 1,9 u del jinete (antes ~4).
- Contra la orilla frena a < 1 u/s, nunca sale del agua y la cabeza
  queda en el agua.
- En diagonal se desliza 22,6 u en 5 s, sin salir.
- Lo dibujado del jinete llega a correrse hasta 1,5 u de la física al
  girar fuerte (la columna va detrás del resorte), dentro del tope de
  0,6 × tamaño.
- La ondulación (§4.4) y la estela (§18.4) ya estaban. Lo que cambia la
  sensación es el peso: arranque, frenado, giro y cabeceo suaves.

#### 7.3.7 Pose a horcajadas desde todos los ángulos (2026-12-09, pedido del dueño)

El dueño, de espaldas en 3.ª persona sobre una terrestre: «se ve
rarísimo el personaje sentado así… de lado se ve bien, pero así parece
que está rota las piernas». La pierna salía de escalares (apertura en
z, balanceo en x, rodilla en x). Con la apertura grande (~1,35 rad) el
eje de la rodilla quedaba casi vertical. Al doblarla, la caña giraba
de lado en vez de colgar, y una pierna entraba en el cuerpo.

**Ahora la pierna sale del corte del cuerpo bajo la silla**:
- `CreatureBody.rideSection`: círculos (afuera, altura, radio) desde lo
  alto del lomo, en u. Son el lomo (la malla llega a 0,95 × radio, así
  que el círculo tiene ese radio, bajo lo alto) y, si las patas están a
  menos de 0,15 u de la silla a lo largo de la columna, la cadera y el
  muslo de las de un lado (radio de pata × 1,2).
- `TravelerBody.rideLeg(corte)`: la cadera va 1 cm sobre el lomo y
  0,034 u al costado. El muslo va un 30 % adelante y baja por el flanco
  lo más colgado que puede sin entrar (de −8° a 100° bajo la horizontal,
  mirando de la mitad a la rodilla). La caña va 12 % atrás y cuelga lo
  más vertical que puede sin entrar (de 0 a 80° hacia afuera). La piel
  cede un 40 % del radio de la pierna.
- De las dos direcciones sale la rotación de la cadera (manda −y al
  muslo y −z a la parte de la caña que no va con él) y el doblez de la
  rodilla (el ángulo entre ambas). Siempre es una rodilla que se dobla
  hacia atrás, nunca de lado. La izquierda es el espejo.
- Se calcula una vez por montura (`TravelerModel._straddle`) y se mezcla
  con la pose de antes según cuánto vas montado (`_ride`), con nlerp.
- El ave sigue con `rideLegs` (§7.3.1): agachado sobre un lomo angosto.

**Test** (`RiderLegsTest.cs`), con cada montable de tierra, anfibia
y de agua y dos semillas:
- La rotación de la cadera y la rodilla ponen el muslo y la caña donde
  dice la geometría (error < 1e-6), y la rodilla dobla entre 0 y 180°.
- Muslo y caña quedan fuera del corte. En las anchas (oso, elefante)
  la caña roza el flanco, a lo más 5 cm dentro de la piel que cede: va
  por el costado, como unas piernas sobre un barril.
- La rodilla queda por fuera de la cadera y el pie baja.

#### 7.3.8 La terrestre no entra a nadar; montar nadando (2026-12-09, pedido del dueño)

El dueño llevó una terrestre al lago: «se volvió loco en medio del
agua… empieza a girar de la nada». Y después: «si la montura no puede
entrar al agua, que no me deja entrar al agua, literalmente. Aunque yo
le dé adelante que no».

**El muro de agua honda** (`FlightTuning.wadeDepth`, `MountTuning
.wadeDepth`):
- Las de tierra (`land`, §7.3.6) vadean hasta el largo de sus patas
  (mínimo 0,2 u). Más hondo (superficie − fondo), el agua es un muro.
- Es la misma orilla de las de agua, con el medio al revés
  (`FlightPhysics._keepIn`). Se mira la silla y el pecho
  (`chestReach`) más adelante. Lo que va hacia el agua honda se saca
  del paso y se desliza a lo largo. Frena `(1 − a)² × 30` por segundo
  (`FlightPhysics.wallBrake`; con el 8 de las de agua seguían «corriendo»
  a 1,1–1,5 u/s contra el muro, porque arrancan con más fuerza) y gira
  a lo largo de la orilla.
- Si ya está en agua honda (cayó de un risco), no se la traba: sale
  nadando como antes.
- Las anfibias nadan (sin muro).

**Por qué se volvía loca** (simulada como montada en agua honda, con
`mount_in_water_test`):
- **El cuello parado.** Nadando, la cabeza flotaba a `0,9 × su radio`
  sobre el agua y el lomo más hundido (`floatSink`). En las grandes, esa
  diferencia es casi un tramo de columna: el primer tramo quedaba a
  67–73° y el resto colgaba bajo la cabeza como una cadena. Ahora la
  cabeza nadando sube a lo más 30° sobre el lomo
  (`CreatureBody.neckAfloat`). Además, cada eslabón va, en planta,
  detrás del anterior a lo largo del rumbo (`_stretchAfloat`, resorte de
  16/s que mueve posición y anterior, sin meter velocidad).
- **La media vuelta.** Montada, el cuerpo miraba hacia donde lo
  empujaba el resorte de la silla (`_carry`). Si se pasaba del jinete
  al frenar, el resorte pedía ir hacia atrás y el cuerpo daba media
  vuelta («empieza a girar de la nada»). Ahora mira hacia donde mira el
  jinete (`faceTarget`) y corrige de lado o hacia atrás sin girar. Al
  bajarte se suelta.
- La columna enroscada (§4.2.1) sumaba: con el tope total ya no pasa.

**Montada y quieta no gira** (pedido del dueño: «cuando me dejo de
mover encima de una montura… empiezan a girar en círculos en el mismo
lugar»). La nadadora sin patas no usaba `faceTarget` y giraba hacia la
velocidad del resorte de la silla. Como la silla va en el cuello, al
girar se corría la silla, el resorte la perseguía y daba vueltas. Ahora
toda montura mira hacia donde mira el jinete (las de agua, con su
cabeceo). No es la IA: montada, el cerebro no corre (`_carry`).

**Seguía girando y se paraba como una columna** (2026-12-10, el dueño:
«eso le pasa a todas las criaturas cuando estás montado y te quedas
quieto»; visto en el Guardián de la bahía junto a la orilla, de noche
con lluvia). La prueba de 30 s en mar hondo y con suelo plano no lo
atrapaba. En el juego (`--foto-montura-quieta`), quieta junto a la
orilla, la serpiente se enroscaba en U con la cabeza y la cola fuera del
agua (hasta 37 radios), la silla se alejaba hasta 1,8 u del jinete y, de
pronto, el jinete giraba 25° sin tocar nada. La causa era el agua, no el
giro: el cuerpo medía la superficie contra el suelo, no contra un nivel.
- El parche de suelo (`LocalGround`) guarda la hondura del agua en el
  centro, pero el cuerpo la comparaba con la altura sobre el fondo de
  cada eslabón (con `groundFix`, el suelo real lejos del parche) y a lo
  largo de la normal del parche, que en la playa se inclina hasta 60°.
  Donde el fondo sube, un eslabón ya fuera del agua seguía «en el agua»:
  el empuje lo subía sin fin. Donde baja, la cabeza quedaba hundida bajo
  el jinete y el resorte de la silla tiraba de ella.
- Ahora la superficie es un nivel: `LocalGround.waterUp` (el «arriba» de
  verdad) y `levelOf` dan la altura en vertical, y eso se compara con
  `waterHeight`. Un eslabón está en el agua si queda bajo ese nivel y el
  fondo real bajo él también (`VerletChain.underWater`). Así miden el
  empuje de la cadena, el tope de la cabeza de la nadadora, el nivel de
  su cuerpo (`_levelInWater`) y la cabeza y el lomo de las de patas
  nadando.
- `--foto-montura-quieta <carpeta> [--segundos N] [--jinete 40,27]`: el
  Carnero de tormenta, el Guardián y la Manta del velo (o las especies de
  `--jinete`; la de tierra va primero porque, después de guardar una de
  agua, V no la sacaba), cada una montada N s (3 min si no se dice) sin
  tocar nada (las de agua después de nadar hasta la orilla), con
  fotos cada 30 s. Cada segundo anota en `medidas.txt` el giro del jinete
  y del cuerpo, la distancia de la silla y cuánto asoma del agua. Para
  montar nadando se acerca hasta que alcanza la E (el borde del eslabón
  más cercano, como `tryMount`); con la distancia a la silla, a la Manta
  no llegaba. Aire no aplica: las de aire no se montan (solo el ave, que
  no tiene cuerpo de criatura).

**Enroscada en anillo y dando vueltas** (2026-12-11, tras el arreglo de
arriba): quieta 5 min, el Guardián ya no giraba ni asomaba, pero quedaba
enroscado en anillo (264° de curva sumando articulaciones) y con picos
sueltos de 1,5 a 23 radios fuera del agua. Pasaba tras girar en el lugar
y nadar (al volver hacia la orilla). La cadena sola, con el mismo suelo,
se enderezaba en segundos; con el resorte de la silla, nunca.
- El resorte medía el error en la silla (el cuello) y se lo aplicaba a la
  cabeza, que es la raíz de la cadena. Con el cuerpo doblado, mover la
  cabeza no lleva la silla hacia el mismo lado: la cabeza daba vueltas
  alrededor del jinete a ~4,7 u/s con el anillo detrás, estable para
  siempre. El rumbo no cambiaba (lo pone el jinete), por eso la prueba
  de giro no lo veía.
- Ahora las nadadoras llevan la **cabeza** a su lugar delante de la
  silla, a lo largo de hacia donde mira el jinete
  (`CreatureBody.rideError`, el arco de la columna hasta la silla); el
  cuerpo la sigue y se estira, y quieta la silla cae bajo el jinete. Las
  demás siguen por la silla.
- Montada y casi quieta (bajo 0,6 u/s × tamaño), la nadadora se estira
  despacio detrás de la cabeza en el plano del agua (`_stretchAfloat` a
  1,2/s, sin meter velocidad): recta o en curva suave, nunca enroscada.
- Si la cabeza topa con la superficie, se le acaba lo que subía. Quieta
  guardaba ~1,3 u/s hacia arriba que no la movían, pero que el agua le
  pasaba a cada eslabón como empuje.

**Bucear montado** (el dueño: «solo mi modelado buceó»):
- Las de agua: montada, el cuerpo sube y baja como el jinete
  (`CreatureBody.ridden`), sin la rampa de 15° ni la franja cómoda del
  nado libre. Con ellas, la Manta, la Nāga y la Carpa-dragón quedaban
  2–3 u arriba del jinete buceando; solo el Guardián lo seguía.
- Las anfibias **no bucean** por ahora (`surfaceDive: false`): su cuerpo
  de patas nada a ras del agua y con C bajaba solo el jinete. C no hace
  nada. Que un cuerpo de patas nade bajo el agua queda pendiente.

**Montar nadando** (`InteractPicker.gate`): el objetivo de la E solo se
buscaba a pie en el suelo y fuera del agua, así que nadando no salía
«E Montar». Ahora, nadando, se buscan las ofertas de los otros sistemas
(montar a la compañera) pero no lo propio del campamento (recoger,
sentarse). Montado o en el aire, nada.

**Tests**:
- `LandShoreTest.cs`: cada terrestre, desde la playa a toda
  carrera hacia el lago durante 10 s, vadea lo bajo y nunca pisa lo
  hondo, y termina frenada (< 1 u/s). En diagonal se desliza más de
  4 u.
- `MountInWaterTest.cs`: cada montura con patas llevada como
  montada (la velocidad del jinete más el resorte a la silla, el salto
  bajo el jinete a más de 3 u). Anda 1 s en seco, el agua sube en 2 s
  hasta 4 patas de hondo y nada 17 s girando a un lado y al otro, a su
  giro de a pie, con paradas. Sin NaN, ningún tramo estirado más de
  1,35× (dio ≤ 1,03), el rumbo a menos de 100° del jinete andando (dio
  ≤ 12°) y el cuello a menos de 40° (dio ≤ 38°; antes 67–73°).
- `SwimGateTest.cs`: nadando se buscan las ofertas de otros
  sistemas; montado o en el aire, nada.
- `RiddenWaterTest.cs`: con cada montura de agua, en mar hondo, la
  física del jinete y el cuerpo llevado como en `_carry`. Montada y sin
  tocar nada 30 s, ni el jinete ni el cuerpo giran más de 5°. Con C, el
  jinete bucea y la silla nunca queda más lejos de él que lo que se
  corre lo dibujado (0,6 × tamaño). Las anfibias no bucean.
- `IdleMountTest.cs`: montada y quieta 5 min, con la física del
  jinete, el cuerpo como en `_carry` (con `accelScale` 6), el suelo
  ajustado como en el juego (`LocalGround.fit`) y los eslabones lejanos
  sobre el suelo real (`footQuery`). Terrestres en tierra de frente al
  agua honda. Acuáticas al pie de la playa, en la pendiente y junto a la
  orilla de una bahía redonda, en agua calma y con olas de lluvia y
  viento (±0,25 u). Ni el jinete ni el cuerpo giran más de 5°, ningún
  eslabón asoma más de un radio sobre el agua (salvo donde se apoya en
  la playa) y la silla queda a lo más a 0,1 u más que lo que se corre lo
  dibujado (0,6 × tamaño). Sin el arreglo, en la pendiente asomaba 2,2
  radios. Además, las acuáticas giran en el lugar (90°, 143° y 180°) y
  nadan 1–3 s antes de quedarse quietas: la columna dobla menos de 30°
  en total y el cuerpo va a menos de 0,3 u/s (sin el arreglo, 264° y
  dando vueltas).

##### La serpiente montada no tiembla (2026-12-15, dueño, 0.5.4)

El dueño vio que la serpiente montada y quieta levantaba la cola de golpe
y temblaba. Las serpientes de agua de los planetas tienen cola de 4
eslabones (las clásicas no). Pasaba en dos lugares:

- **En tierra.**
  - Seguía en modo nado: la cabeza flotaba en el aire y el resorte de la
    silla la empujaba al suelo sin moverla. El lomo y la cola quedaban
    1–2 u arriba y se sacudían.
  - Ahora, montada y fuera del agua (más de 0,4 s, para no saltar de un
    modo al otro en la orilla), va como una de tierra:
    - el resorte de la silla, en planta;
    - mira hacia donde mira el jinete;
    - la cabeza baja despacio a ras del suelo (1,3 radios).
- **En la orilla misma.**
  - La cabeza quedaba en la cuña entre el fondo que sube y el tope de la
    superficie, y el resorte la seguía empujando: el lomo se doblaba
    hacia arriba.
  - Ahora, al topar con el fondo, se acaba lo que iba hacia él y lo que
    subía contra la superficie.
- Prueba: 6 serpientes de planeta, montadas y quietas 1 min, en lo hondo,
  junto a la playa, en la orilla y en tierra.
  - La punta de la cola se mueve a menos de 0,6 u/s respecto del cuerpo.
  - En tierra y en lo hondo, el cuerpo no empuja (< 0,3 u/s).

#### 7.3.9 La compañera que no puede seguirte vuelve a descansar (2026-12-09, pedido del dueño)

El dueño: «yo invoco una criatura acuática y me salí del mar y me alejo
y no hay donde la criatura me siga, pues se guarda automáticamente…
Si fuera acuática y terrestre, sale del agua y me sigue».

- Cada compañera tiene un medio (`CompanionReach.mediumOf`, tabla de
  §7.3.6): agua, tierra o cualquiera.
- Si estás sobre un medio que no es el suyo (sobre agua o sobre tierra,
  a pie, nadando o volando) y a más de **40 u** de ella
  (`CompanionReach.restAfter`), se va sola, con la misma despedida que
  V.
- Más cerca te espera en la orilla. Las de medio mixto te siguen
  siempre. Viniendo a recogerte (silbido) no se guarda.
- Antes, pasando 150 u la compañera aparecía en el suelo junto a ti,
  también una acuática en tierra. Ahora se guarda mucho antes.
- **Test** (`CompanionReachTest.cs`): la acuática se guarda si te
  vas por tierra pasando el radio, no antes ni sobre agua. La terrestre,
  si cruzas agua lejos de ella. Las mixtas, nunca.

#### 7.3.10 El jinete siempre pegado al lomo en el agua (2026-12-13, pedido del dueño)

El dueño, jugando: montado, al entrar al agua «la criatura baja (se
hunde o camina por el fondo) y el jinete queda arriba, flotando separado
del lomo». La física llevaba al jinete a la superficie del agua más la
altura de la silla de pie. El cuerpo vadeaba por el fondo o, en agua
honda, flotaba con el lomo a ras. El jinete quedaba unas 0,85 × las
patas por encima.

**Qué hace cada medio en el agua** (tabla de §7.3.6):

| Medio | Agua baja (hasta sus patas) | Agua honda |
|---|---|---|
| Aire (`air`, aves) | no se posa: alza el vuelo (`mount.md` §18.2) | igual |
| Tierra (`land`) | **vadea** por el fondo; el jinete va con ella, más abajo que en seco | **no entra**: es un muro (§7.3.8). Si cae en ella (de un risco), nada a flor de agua como la anfibia hasta salir |
| Agua (`water`) | no sale a tierra | nada y bucea, la silla en el cuello (§7.3.6) |
| Agua y tierra (`amphibious`) | vadea por el fondo | **nada en la superficie**: el lomo a flor de agua, el jinete encima con las piernas mojadas; no bucea |

Nadie «te baja en la orilla»: la de tierra se frena en el muro y bajas
con E, como en tierra.

**El anclaje** (`MountTuning.swimDepth`, `FlightTuning.swimDepth`):
- El jinete baja con el agua lo mismo que el cuerpo. En agua baja va
  sobre el fondo (la silla de pie). En agua honda, a
  `afloatSaddle` = el radio del lomo × (1 − `floatSink`) sobre el agua.
- `swimDepth` es la silla de pie menos la silla flotando: la hondura
  desde la que el jinete deja de ir por el fondo. Coincide con la del
  cuerpo, que nada cuando el agua pasa su altura de pie + 0,3 × el
  radio (`CreatureBody.swimAbove`).
- El asiento (§7.3.1) corrige lo que falta, hasta 0,6 × el tamaño.
- **Prueba** (`RiderAnchorTest.cs`): para cada montura de patas,
  con el cuerpo de verdad y la física montada, la distancia de la silla
  al jinete no pasa de la de tierra (+ 4 % del tamaño) en seco,
  vadeando y nadando. Sin el arreglo fallan 33 de las 34 pruebas.
- **Fotos**: Caballo del lago nadando y Caballo alado vadeando, en 3.ª
  persona, el jinete sobre el lomo.

#### 7.3.11 El jinete siempre pegado a la silla en lomas, escalones y saltos (pedido del dueño, obra-v3, 2026-12-18)

«Montado en pendientes o terreno raro, el personaje se sale de la
silla.» Medido con la física montada de verdad y el cuerpo de cada
montura (`RiderSlopeTest.cs`), corriendo a todo galope por una loma
de 31°: la silla quedaba hasta **1,5 u por encima y 0,7 u detrás** del
jinete (más de 1 × el tamaño), y el asiento (§7.3.1) solo corrige hasta
0,6 × el tamaño. Había dos causas de raíz:

1. **El lomo se sostenía sobre pies que quedaban lejos.** Al galope la
   zancada es de 3–4 u y los pies apoyados quedan hasta 5 u atrás. Su
   altura se medía contra el parche del suelo de la loma: los que
   seguían en el llano «estaban arriba» del plano inclinado y el lomo
   subía. Ahora, **montada y corriendo** (desde el trote franco,
   `StepPlanner.fastness`), el lomo se sostiene sobre el suelo bajo él;
   al paso sigue mostrando el peso en los pies, como siempre.
2. **Subiendo, el cuerpo perdía velocidad.** La velocidad deseada se
   pasaba al plano de la loma quitándole la parte de la normal, y eso
   le restaba ×cos² a lo que avanzaba (0,73 en 31°): el cuerpo se
   atrasaba del jinete en cada loma. Ahora, montada, conserva lo que
   avanza en planta y sube lo que haga falta (hasta 40°; más es un
   risco, no una loma).

Suelta no cambia nada (bajando un risco, seguir a los pies la frena).

- **Prueba** (`RiderSlopeTest.cs`): en cada montura de patas, en
  llano, loma, escalones de 0,35 u, bultos y saltando en la loma, la
  silla queda a menos de 0,6 × el tamaño del jinete (lo que el asiento
  corrige): ya no se ve despegado. Antes, la loma pasaba de 0,6–1,5 ×
  el tamaño en Ciervo de cedro, Reno, Caballo alado, Antílope, Camello,
  Onagro y Llama; ahora 0,2–0,4.

#### 7.3.12 Sentado sobre el lomo de verdad (2026-12-30, dueño)

En las de cruz alta, giba o lana el jinete quedaba hundido: usaba un tubo parejo.
La forma del lomo sale de un solo lugar para la piel y para la silla
(`CreatureBack`): ancho y alto en cada punto, con lana y silueta de pezuña.

### 7.4 Cambiar de montura sin bajarse

- **Se equipa desde el menú** (dueño, 2026-12-30: «imagínate que tienes
  20 criaturas, ¿cómo escala eso? Probablemente sea mejor equiparte la
  criatura desde ese menú»). La rueda de mantener V se quitó: no servía
  con muchas. Ahora hay **una equipada**, que es la que V llama o
  guarda, y se elige en Equipo → «Tus criaturas» (`ui.md` §13.7.1).
- Equipar con otra afuera: la de afuera se guarda y sale la nueva. Sin
  ninguna afuera, queda lista para la V.
- Una del **establo** también se equipa: entra al grupo y, con el grupo
  lleno, cambia lugar con la que estaba equipada
  (`CompanionParty.Equip`).
- Montado no se equipa: el menú dice «Bájate para cambiar». Montado, el
  toque de **V** pasa a la siguiente del grupo que se monta y puede estar
  ahí, y esa queda equipada.
- La anterior nunca desaparece de golpe: se desvanece mientras la nueva
  aparece (`_retireCompanion`).
- Al cambiar montado, la actual se guarda y la nueva aparece **debajo**
  del jugador con un fundido de 0,4 s, a la velocidad de la anterior
  (limitada a la de la nueva).
- Es lo que permite pasar de la terrestre a la acuática al llegar al
  agua (o al ave en un acantilado) sin hundirse.
- Si la equipada no puede salir ahí (una acuática en tierra seca), V lo
  dice y no sale.

### 7.5 Estamina, hambre y stats

Cada compañera montable usa la **estamina, la saciedad y las cuatro
stats** de la fase 1 (§4.2–4.3 y §4.6 del paraguas). Si la fase 1 aún no
dejó esas piezas en `domain/`, aquí se usa su interfaz y se completa
después; no se duplica.

## 8. El Códice

### 8.1 Datos

- **Entrada fija** (en el código, igual en todos los mundos): número,
  especie, familia, nombre, plano, elemento, temperamento típico, hora,
  biomas, comida favorita, tipo de montura, aptitudes.
- **Progreso por jugador** (en su partida): por número, el nivel
  (**vista**, **conocida**, **vinculada**), dónde y cuándo la vio por
  primera vez, si vio la variante rara, cuántas tiene.
- Pasos:
  - **Vista**: estuvo en tu pantalla a < 60 u (o a < 60 u de un amigo,
    en coop) al menos 1 s.
  - **Conocida**: te acercaste a < 8 u, la viste comer (se anota la
    favorita) o peleaste con ella.
  - **Vinculada**: la domaste (§6.3) o nació de un huevo tuyo (fase 10).
- Premios por hitos (10, 25, 50, 100, 151) los define la fase 9–11; aquí
  queda el contador y el evento.

### 8.2 Cómo se ve

- Tecla **J** (diario; C, R, G y E ya están usadas). Un libro de cuero en
  pantalla, dos páginas, con las 151 casillas por familia.
- El **dibujo** de cada entrada es la propia criatura generada, en una
  pose de reposo, dibujada **una vez** a una textura chica (256×256) al
  abrir la página y guardada en memoria:
  - vista: **silueta** oscura con «dónde la viste»;
  - conocida: dibujo en **sepia** con sus datos;
  - vinculada: a **color**, con sus técnicas (fase 6) y cómo crece.
- Las reservadas de la fase 10 muestran solo el número y «???».

#### 8.2.1 Pista de las montables (2026-12-08)

Para que el Códice dé un camino a cada montura (pedido del dueño: no
sabía cómo conseguir una acuática), la ficha de **toda especie montable
hecha** muestra, aunque esté en «???» (`Codex.hints`):

- «Montura de agua / de tierra / de aire / anfibia (agua y tierra) ·
  vive en …» con sus hábitats en palabras del jugador (bosques, picos,
  mar poco hondo de la costa, bahías, praderas, tierra seca, tierras
  frías, pantanos y orillas, rocas y colinas);
- las de agua y las anfibias, además, con qué se doman: «Se doma con
  peces (pesca con caña)» si su favorita son los peces; si no (algas),
  «acepta peces o bayas (más lento)», porque las algas aún no se pueden
  dar.

El nombre sigue en «???» hasta verla (§8.1).
- Con el libro abierto el juego sigue (coop) y la UI respeta su
  presupuesto (§21.5 del paraguas: ≤ 1 ms con la UI abierta).

## 9. Estado serializable y coop

Se cumple la tabla de §15 del paraguas: las **salvajes las manda el
anfitrión**, las **compañeras las manda su dueño**, y **la animación la
calcula cada PC sola** (el cuerpo procedural no viaja nunca).

### 9.1 Criatura salvaje: 16 bytes

| Campo | Bytes | Nota |
|---|---|---|
| id (celda + ranura + ciclo) | 4 | sale de la aparición determinista; cualquier PC lo reconstruye |
| posición | 6 | 3 × int16, relativa al centro de la celda, en pasos de 1/64 u |
| rumbo y velocidad | 2 | 8 bits cada uno |
| estado del cerebro + mirada | 2 | estado (4 bits), objetivo de mirada (12 bits: id local o jugador) |
| confianza del que más tiene | 1 | para el círculo de los demás; la de cada uno viaja aparte |
| banderas | 1 | dormida, en calma, rara, domada |

- A **5 Hz** las de < 150 u de algún jugador, a 1 Hz las de 150–400 u.
  48 × 16 bytes × 5 Hz ≈ **3,8 KB/s** (dentro de lo previsto en §15).
- El invitado **interpola** posición y rumbo; su cuerpo procedural
  sigue esa meta como si fuera su propio cerebro (por eso se ve igual de
  vivo aunque lleguen 5 por segundo).
- La **confianza** es de cada jugador: el invitado manda sus eventos
  («le di comida favorita a X», «estoy agachado cerca de X») y el
  anfitrión los aplica y le devuelve su valor. Si dos llegan a 100, doma
  el primero que el anfitrión procese; la otra sigue salvaje para el
  segundo como otra de la misma especie más adelante.

### 9.2 Compañera: en el snapshot del jugador

Se suman **12 bytes** al estado del jugador (`coop.md` §4): especie (2),
semilla del individuo (4), estado (1: fuera, montada, siguiendo,
llamada), posición relativa al jugador (3 × int8 en 1/16 u → 3) y rumbo
(1), 1 libre. Los demás la dibujan con su propio cuerpo procedural.

### 9.3 Partida guardada

- Por jugador: compañeras (especie, semilla, nombre, nivel, stats
  actuales, saciedad), establo, Códice. JSON con versión.
- Del mundo (anfitrión): ranuras «gastadas» (domadas) y recuerdos de
  confianza, en la lista de cambios sobre la semilla.
- Todo con test de **ida y vuelta** (serializar → leer → igual).

## 10. Rendimiento (30–50 criaturas en pantalla)

Meta fija: **60 FPS en GTX 1060**, medidos en release con el escenario
de §12.3. Caso de prueba: **48 activas** (12 en A, 24 en B, 12 en C, más
un cardumen de 20 peces).

### 10.1 CPU (hilo principal, ms por cuadro)

| Parte | ms | Cómo |
|---|---|---|
| Cerebros (10 Hz, en 6 grupos) | 0,25 | ~8 criaturas por cuadro, sin asignar memoria |
| Cuerpos nivel A (12 × ~40 puntos × 3 iteraciones × 1 paso) | 0,35 | `Float32List` planos, sin objetos `Vector3` en el bucle |
| Cuerpos nivel B (24, la mitad de puntos, 30 Hz) | 0,15 | |
| Matrices de skinning y subida (36 criaturas) | 0,25 | ≤ 64 matrices por criatura (casi todas < 30) |
| Nivel C (instancias) y fundidos | 0,05 | |
| Cardúmenes (boids 10 Hz) | 0,05 | rejilla espacial |
| **Total criaturas** | **≤ 1,1** | dentro de los 4 ms de CPU del README |

Esto reemplaza en §17 del paraguas «IA ≤ 0,6 ms» y la parte de criaturas
de «física ≤ 0,5 ms» por este reparto (mismo total, más criaturas).

### 10.2 GPU

| Parte | ms |
|---|---|
| Nivel A: 12 × ≤ 7 000 triángulos, skinning, con sombra | 0,35 |
| Nivel B: 24 × ~800 | 0,15 |
| Nivel C: ≤ 40 siluetas instanciadas | 0,05 |
| Brillos (colas de farol, marcas) | 0,05 |
| **Total criaturas** | **≤ 0,6** |

Cabe en la línea «Criaturas, zona de pelea, efectos, fuego: 1,0 ms» del
README (queda 0,4 para la zona de pelea y efectos de la fase 6).

- Llamadas de dibujo: ≤ 36 skinned (+ ≤ 12 de brillo) + 1 por especie
  en C ≈ **55**. Sombras solo nivel A (+12).
- Mallas armadas en un **isolate** (`data/`), con caché por (especie,
  semilla, nivel). Armar una nueva no puede tardar más de 1 cuadro en el
  hilo principal (solo subirla).
- Memoria: ≤ 40 mallas distintas vivas (~6 MB).

### 10.2.1 Presupuesto duro tras juntar las fases (2026-12-05)

La medición en Alta, con todas las fases juntas, no llegaba a 60 FPS:
1 600 draws por cuadro y 2,2 ms p95 de lógica de criaturas. La sesión
principal fijó el tope por sistema, que manda sobre las tablas de arriba.

| | Tope | Cómo (`domain/CreatureLod.cs`) |
|---|---|---|
| Draws en la escena | ≤ 30 | Se dibujan las más cercanas a < 110 u; cada una cuesta 1 (2 si brilla). Las que ya se ven siguen contando mientras se desvanecen. Una nueva más cercana hace irse a la más lejana. Se guardan 2 para la compañera. |
| Sombra | ≤ 8, solo a < 40 u | Las 8 más cercanas que se dibujan, con histéresis de 38 a 42 u. El resto tiene `ShadowCastingMode.off`. |
| Reflejo del agua | 0 | Las mallas van en la capa que el espejo excluye. |
| Lógica | ≤ 0,8 ms | Solo se simula el cuerpo de las que se dibujan o se desvanecen. Las 8 más cercanas van a 60 Hz, hasta 20 a 30 Hz y el resto a 15 Hz: ≤ 17 pasos por cuadro (0,14 ms en el test del peor caso). El cerebro va a 10 Hz cerca y a 1 Hz lejos, y el suelo se consulta a 10 Hz (cada 2 s si está quieta). Ambos se reparten entre cuadros con la semilla. |
| Basura | Sin `Vector3` nuevos en el IK, los pasos ni las caderas | Escritura en vectores de trabajo. Posar no crea cierres ni matrices. |

Test: `pruebas/Features/Creatures/BudgetTest.cs`.
- Simula 20 s con 60 criaturas: una pradera, un cardumen pegado a la
  cámara y un vuelo rápido.
- Comprueba que nunca pasan de 30 draws ni de 8 sombras, que lo lejano
  no gasta cuerpo y que el peor caso de cuerpos cabe.

Pendiente: las siluetas instanciadas del nivel C, que hoy no se
dibujan. Sin ellas no hay criaturas a más de 110 u.

### 10.3 Si no alcanza

En orden: bajar el tope de A a 8, B a 30 Hz → 20 Hz, triángulos de A a
3 000, sombras solo de las compañeras. Nunca subir el número de pasos de
física para «arreglar» algo visual.

### 10.4 Costo por cuadro tras la fase 10 (2026-12-06)

Con 132 especies, alas, ocho colas, ojos y crías la vuelta «criaturas»
subió a 0,74–0,97 ms p95 (antes 0,36). Meta: ≤ 0,5 ms p95. Reglas:

- **Pasos repartidos**: cada cuerpo lleva su `StepClock`, desfasado por
  la semilla; las de 15 y 30 Hz no dan el paso en el mismo cuadro.
- **Poses a la frecuencia del cuerpo**: a más de 30 u (30 Hz o menos)
  la malla se posa solo en el cuadro en que el cuerpo da su paso, sin
  interpolar. En cada cuadro solo las de 60 Hz, la compañera, las que
  aparecen o se van y la cría que da saltitos.
- **Sin basura en el paso fijo**: ojos, mirada y alas usan vectores
  propios; el punto que miran los ojos se calcula una vez por cuadro.
- **Huevos**: nacer y crecer se revisan una vez por segundo; los nidos
  quietos no se tocan; como mucho **un** rearmado de malla de cría por
  segundo (si a otra le toca, espera al siguiente).
- El hábitat (bioma y cultura) se pide solo al repoblar (cada 2 s) y
  queda en caché por punto: nada por cuadro. Desde 2026-12-12 también el
  hábitat entero (suelo, agua, altura; antes solo bioma y cultura): el
  repoblado costaba 15–31 ms en un cuadro (`picar.md` §15.3, el tirón al
  llegar a un lugar nuevo).
- **Aparecer de a poco**: las que el repoblado agrega van a una cola y se
  arman al menos 1 por cuadro, con 3 ms de presupuesto
  (`spawnBudgetMs`); antes se armaban todas en el mismo cuadro al llegar
  a un lugar nuevo. En el cuadro del repoblado no se arma ninguna.
- **Repoblado sin lo lejano** (2026-12-12): de las 875 ranuras del cubo
  de celdas (5 × 5 × 5 × 7), ~4 de cada 5 caen a más de 450 u y se
  descartaban después de mirar su hábitat. `SpawnTable.slot` recibe
  `near` y las corta antes, y las especies candidatas por (hábitat,
  hora, cultura) quedan en memoria. Mismo resultado (prueba en
  `RulesTest.cs`); tras un salto el repoblado bajó de 12–15 a ~5 ms.
- Prueba: `BodyCostTest.cs` (reparto de pasos y p95 del cuerpo con
  la selección de LOD real: 30 criaturas variadas, ~16 pasos por cuadro,
  ~0,3 ms p95 en el JIT de pruebas).

## 11. Dónde va el código

```
src/Features/Creatures/
  domain/
    CreatureFamily.cs      familias y especies (tablas de datos)
    CreatureGenome.cs      especie + individuo → rasgos
    Codex.cs                entradas fijas y progreso por jugador
    Trust.cs                reglas de confianza (§6)
    CreatureBrain.cs       estados y percepción (§5.2)
    SpawnTable.cs          aparición determinista (§5.1)
    CreatureWorld.cs       interfaz con el mundo (§4.7)
    body/
      VerletChain.cs       cadenas y restricciones
      LegIk.cs             IK de dos huesos y planificación de pasos
      CreatureBody.cs      arma el cuerpo de un plano y lo simula
      swim.dart               ondulación, mantas, remo
    Companion.cs            grupo, seguir, llamar, montar, cambiar
    CreatureStateCodec.cs 16 bytes de la salvaje, 12 de la compañera
  data/
    CreatureMesh.cs        malla facetada con pesos de skinning
    CreatureWorldAdapter.cs (o en src/Features/World/Data/)
  presentation/
    CreatureModel.cs       Skin + SkinnedGeometry, fundidos
    CreatureCrowd.cs       LOD A/B/C, instancias, presupuesto
    codex_page.dart           el libro
```

Las aves salvajes reutilizan `BirdGenome` y `BirdModel` tal cual; el
Códice las ve a través de un adaptador. No se toca `mount/` salvo para
exponer lo que haga falta (sin cambiar cómo vuela el ave).

## 12. Pruebas y medición

### 12.1 Tests (`flutter test`)

- **Genoma**: misma semilla → mismo genoma; 1 000 individuos de una
  especie dentro de sus rangos; la variación nunca cambia patas ni
  colas; la rara sale ~1/256.
- **Verlet**: tras 600 pasos, los largos de una cadena no se desvían más
  de 2 %; ningún eslabón bajo el suelo; mismo resultado con 30 o 144 FPS
  de entrada (paso fijo).
- **IK**: la pata alcanza un objetivo alcanzable con error < 1 mm; la
  rodilla dobla hacia el lado correcto; un objetivo lejano estira la
  pata sin NaN.
- **Pasos**: en 10 s de caminar recto nunca hay más de 2 pies en el aire
  (cuadrúpedo al trote); un pie apoyado no se desliza; el andar cambia a
  galope por encima del umbral.
- **Cerebro**: la tímida huye del jugador que corre; la dormilona no se
  despierta con el jugador agachado.
- **Confianza**: cada regla de §6.1 con números; el recuerdo de 30.
- **Aparición**: misma semilla y celda → mismas especies en dos
  «máquinas»; nunca más de 48 activas.
- **Códice**: vista → conocida → vinculada; nunca baja.
- **Coop**: ida y vuelta de los 16 y 12 bytes y de la partida guardada.
- **Rendimiento en test** (orientativo, no reemplaza la medición): 48
  cuerpos simulados 600 pasos en < 1,5 ms por paso en debug.

### 12.2 Galería

Una pantalla de prueba (como la galería de aves) con **6 individuos de
cada especie** caminando en círculo sobre una loma y un estanque, para
mostrársela al dueño antes de cerrar cada especie.

### 12.3 Medición en release

Escenario `--medir criaturas`: claro de bosque en la costa al mediodía
con 48 activas (§10). Se mide con `tool/medir.ps1` (`rendimiento.md`),
**preguntando antes al dueño** si se puede abrir el juego. El resultado
va a `rendimiento.md`.

## 13. Orden de trabajo dentro de la fase

1. **Prueba de skinning** en release (una criatura con 20 articulaciones
   moviéndose). Decide plan A o B (§4.6).
2. Cadenas de Verlet + IK + pasos, con tests (solo `domain/`).
3. Genoma y malla del **zorro** (Colafarol → Nuevefaroles) en la
   galería. Mostrar al dueño.
4. Mantas, guardián y peces (nado). Mostrar.
5. Brote, Tamborín, Guardasantuario, Honu. Mostrar.
6. Aparición, cerebro, LOD A/B/C con fundido. Medir.
7. Confianza, gesto final, Códice.
8. Compañeras: seguir, llamar, montar tierra y agua, cambiar de montura.
9. Formatos de coop y partida guardada con tests.
10. Medición final en release y actualización de este spec.

## 14. Preguntas al dueño (con mi recomendación)

1. **Familias de partida**: aves (Asia oriental, ya hechas), **zorros y
   espíritus** (Japón) y **mantas y guardianes del arrecife**
   (Polinesia). ¿O prefieres **criaturas de río** (carpas-dragón,
   tortugas) en lugar de Polinesia, que viven en lagos cerca del inicio
   pero repiten la cultura de Japón? Recomiendo Polinesia: cubre el mar,
   el buceo y cuatro planos de cuerpo distintos.
2. **Alcance**: 15 entradas del Códice en la fase 5 (§3.1) y el resto de
   las 33 reservadas para la fase 10. Recomiendo sí: es lo justo para
   probar cada plano de cuerpo, cada tipo de montura y la doma.
3. **Nombres de trabajo** (Colafarol, Nuevefaroles, Guardasantuario,
   Manta del velo, Honu anciana, Guardián de la bahía…): ¿te gustan o
   prefieres otro estilo? Recomiendo nombres en español que describan,
   como estos.
4. **Habilidades del ave** (§4.5 del paraguas): sacarlas a una **fase
   5b** justo después, para no mezclar el cuerpo procedural con efectos
   de vuelo. Recomiendo sí.
5. **Skinning de `flutter_scene`** como plan A (1 llamada por criatura) y
   partes rígidas como el ave de plan B. Recomiendo probar A primero.
6. **Tope de 48 activas** con 12 en detalle completo (A) para la GTX
   1060 (§4.8 y §10). Recomiendo sí; si en tu PC sobra, se sube.
7. **Tecla del Códice**: **J** (diario). ¿Otra?
8. **Sin pelea todavía**: en la fase 5 la territorial solo amaga y se
   aparta (§6.2). Recomiendo sí; la pelea llega con la fase 6.

## 15. Estado de la implementación (2026-12-05)

Hecho (con tests en `pruebas/Features/Creatures/`):
- Dominio completo: cadenas de Verlet, IK de dos huesos, planificador de
  pasos (paso, trote y galope salen solos), cuerpo por plano (cuadrúpedo,
  bípedo, pez, manta, serpiente), genoma de tres niveles, las 33 entradas
  reservadas con 15 hechas, confianza, Códice, aparición determinista,
  cerebro, grupo de compañeras, formatos de 16 y 12 bytes y partida en
  `%APPDATA%\alas_del_reino\criaturas.json`.
- Malla con skinning de `flutter_scene` (plan A), armada en un isolate.
- En el juego: salvajes alrededor del jugador, LOD, cerebro a 10 Hz,
  círculo de confianza sobre la cabeza, vínculo, Códice y la compañera
  que te sigue y viene al silbido.

Diferencias con lo escrito arriba (decididas al implementar):
- **Teclas**: R (reaparecer), G (hierba v2) y E (el ave) ya estaban
  tomadas. Por ahora: **H** (mantener) extiende la mano, **V** saca o
  guarda la compañera, **X** la llama, **J** abre el Códice. Se pasan a
  R/G/E cuando esas pruebas se retiren.
- **Agacharse** con C (`primera_persona.md` §10) o estar quieto cuenta
  como «con calma».
- **LOD**: el nivel lo da la frecuencia de la física (60, 30 y 10 Hz) y
  la malla (completa o reducida) se elige al aparecer; el fundido es de
  escala (como los avatares del coop), no de dithering. Las siluetas
  instanciadas del nivel C quedan para después de medir.
- **Gesto final**: la criatura se acerca y baja la cabeza a la mano; el
  brazo del viajero con IK falta (el modelo del viajero lo está tocando
  otra fase).
- **Grupos**: se dibujan hasta 3 (8 en un cardumen) por ranura.
- **Montar** (§7.3): **E** cerca de la compañera montable sube y
  montado baja (si no hay compañera, E sigue siendo del ave). El jinete
  usa la física del viajero a pie con los números de la montura
  (`MountTuning`: tope de tierra 65 % y de agua 55 % del aire, la peor
  25 % más lenta), así que nadar, bucear con el jinete encima y chocar ya
  funcionan; el cuerpo procedural va debajo y lo sigue con su andar. La
  terrestre en el agua va al 35 % fijo (no según la hondura todavía).
  El viajero va de pie en el lomo (la pose sentada espera al modelo del
  viajero).
- **Cambiar de montura** (§7.4): montado, **V** guarda la actual y saca
  debajo la siguiente montable del grupo que pueda estar ahí (en vez de
  la rueda, que llega con la UI de la fase 3).

- **Calidad del movimiento** (§4.4 y §4.5.1, tras probarlo el dueño):
  acuáticas siempre casi horizontales y el cuidado de las aves en cada
  plano, con tests en `BodyQualityTest.cs`.

- **Presupuesto de FPS** (§10.2.1): ≤ 30 draws, sombra solo cerca, nada
  en el reflejo y lógica acotada, con su test.

Falta:
- Estamina y hambre de las monturas de tierra y agua (las trae la fase
  1; hoy las criaturas montadas no se cansan).
- Dar comida (§6.1): la regla y `CreatureController.offerFood(Food)`
  están; falta que el inventario de la fase 3 la llame al usar una baya,
  fruta o pez cerca de una criatura.
- Dibujo de cada entrada del Códice (§8.2).
- Medición en release con `--medir criaturas` (§12.3).

## 16. Fase 10: el resto del Códice, huevos y crías (2026-12-06)

Estado: **Aprobado** (tareas de la noche: «sigue con todo lo que queda»,
fase 10 de `loop_criaturas.md` §19, con las recomendaciones de esta
sección). Prioridad: **variedad visible ya**.

### 16.1 Las 13 familias y su tierra

Cada familia vive sobre todo en el continente cuya cultura
(`aldeas_y_liga.md`, `Culture.forContinent`) es la suya: allí pesa ×1;
en los demás continentes, ×0,12 (rara, para que viajar valga la pena).
Las familias sin continente propio en un mundo salen igual, raras.

| # | Familia | Cultura | Números | Hábitats propios |
|---|---|---|---|---|
| 1 | Aves míticas | China | #001–#011 | picos (las salvajes son del ave, `mount.md`) |
| 2 | Zorros y espíritus del bosque | Japón | #012–#022 | bosque, bosque frío |
| 3 | Mantas, guardianes y peces del arrecife | Polinesia | #023–#033 | mar bajo, bahía |
| 4 | Lobos, renos y cabras de escarcha | Nórdica | #034–#044 | escarcha, roca |
| 5 | Jaguares y serpientes de jade | Mesoamérica | #045–#055 | bosque, humedal |
| 6 | Gatos, chacales y escarabajos del sol | Egipto | #056–#066 | seco, humedal |
| 7 | Caballos alados, grifos y toros de bronce | Grecia | #067–#077 | pradera, roca |
| 8 | Ciervos de musgo, selkies y perros de colina | Celta | #078–#088 | bosque, pradera, bahía |
| 9 | Llamas, vizcachas y osos de anteojos | Andina | #089–#099 | roca, picos, seco |
| 10 | Tortugas, camaleones y antílopes | África occidental | #100–#110 | seco, pradera |
| 11 | Elefantes, tigres y nāgas | India | #111–#121 | bosque, humedal, pradera |
| 12 | Carpas-dragón, kappas y qilin | China / Japón (río) | #122–#132 | humedal, bahía |
| 13 | Leones y toros alados | Persia | #133–#143 | seco, roca |

Las culturas sin familia propia (Europa occidental) toman la celta y
la griega. #144–#151 son los legendarios (fase 11, ya hechos).

### 16.2 Hábitats desde los biomas

`Habitat` suma **pradera** (pradera), **seco** (pradera seca y meseta),
**escarcha** (bosque frío, tundra y nieve), **humedal** (pantano y
orillas de lago) y **roca** (colinas, roca y acantilados), además de
bosque, picos, mar bajo y bahía. `FlightCreatureWorld.habitatAt` los
saca del bioma del muestreador (`TerrainSample.biome`) cuando el mundo es
el planeta; si no, por altura como antes. Picos sigue siendo por altura
(> 140 u).

### 16.3 Genes nuevos de silueta (y de andar)

Para que cada especie se reconozca de lejos, el genoma suma (todo
facetado y en la misma malla, sin draws nuevos):

- **Cuernos** (`HornStyle`): botones, curvos (carnero), rectos
  (antílope), astas ramificadas (ciervo, reno). En la cabeza.
- **Melena o púas** (`ManeStyle`): melena de mechones alrededor del
  cuello (león, caballo, qilin) o púas en el lomo (erizo, puercoespín).
- **Caparazón** (`shell`): domo de placas sobre el lomo (tortugas,
  escarabajos, armadillo, pangolín, kappa).
- **Alas de plumas** (`wings`) en cuadrúpedos y serpientes: dos
  articulaciones por lado. Plegadas junto al cuerpo respiran; al trotar
  se entreabren, al galopar baten despacio y al sacudirse se abren del
  todo. Todavía no vuelan (§16.7).
- **Andar a saltos** (`bounds`): liebres, vizcachas, ranas y gacelas
  apoyan las dos traseras juntas y las dos delanteras juntas al trotar y
  galopar (en vez de en diagonal).
- **Cuello largo** (llamas, camellos) y **trompa** (elefantes): con los
  genes de siempre (`neckLength`, `snout`).

### 16.4 La lista (nombres de trabajo, originales)

La tabla completa, con plano, tamaño, elemento, temperamento, hora,
grupo, comida, montura y hábitat, vive en el código
(`CreatureFamily.cs` y `CodexPhase10.cs`) y la prueba
`CodexTest.cs` revisa que esté entera. Resumen por familia (●
montable):

- **2** (resto): Filoviento, Tejón de musgo, Luciérnaga del cedro
  (bípedo con alas), Ciervo de cedro ●, Mono de las nieves.
- **3** (resto): Tejecoral (tentáculos), Cangrejo-concha, Pez globo,
  Pulpo de tinta, Morena del arrecife, Ballena guardiana (pez enorme).
- **4**: Copito, Lobo de ventisca, Aullador del norte ●, Cervatillo de
  escarcha, Reno de aurora ●, Cabra del trueno, Carnero de tormenta ●,
  Liebre de nieve, Lemming rúnico, Oso de escarcha ●, Serpiente del
  fiordo.
- **5**: Cachorro de jade, Jaguar de jade ●, Ocelote nocturno,
  Culebrilla de plumas, Serpiente emplumada (alas), Ajolote de cenote,
  Tapir de musgo ●, Mono del alba, Iguana de obsidiana, Rana de lluvia,
  Armadillo del sol.
- **6**: Gatito solar, Gato del sol, Esfinge menor ●, Chacal del ocaso,
  Chacal guía ●, Escarabajo solar, Escarabajo de bronce, Guardián del
  juncal ● (anfibio), Cobra de arena, Hipopótamo de loto ● (anfibio),
  Fénec de duna.
- **7**: Potrillo de nube, Caballo alado ●, Grifillo, Grifo ●, Ternero
  de bronce, Toro de bronce ●, Cabra del olivo, Perro del umbral, Hidra
  del pantano, Erizo de laurel, Delfín del Egeo.
- **8**: Cervato de musgo, Ciervo de musgo ●, Perro de las colinas,
  Selkie cachorro, Selkie ● (anfibia), Liebre lunar, Jabalí del roble,
  Gato de la colina, Nutria del arroyo, Caballo del lago ●, Tejón de
  turba.
- **9**: Llamita, Llama de carga ●, Vicuña dorada, Vizcacha, Osezno,
  Oso de anteojos ●, Puma de cumbre, Chinchilla de nube, Cuy de piedra,
  Lagarto de terraza, Serpiente arcoíris.
- **10**: Tortuguita astuta, Tortuga sabia, Tortuga gigante ●, Araña
  tejedora, Camaleón de hoja, Camaleón real, Antílope de rayas ●,
  Gacela saltarina, Mangosta de cobre, Puercoespín de lanzas, Leopardo
  de sombra.
- **11**: Elefantito, Elefante blanco ●, Cachorro de tigre, Tigre de
  brasas ●, Nāga joven, Nāga del templo ● (agua), Mono del templo, Ciervo
  moteado, Búfalo de agua ● (anfibio), Pangolín de bronce, Delfín de
  río.
- **12**: Alevín de carpa, Carpa dorada, Carpa-dragón ● (agua), Kappa,
  Tortuga de río, Salamandra gigante, Oso del bambú ●, Qilin joven,
  Qilin ●, Anguila farol, Cangrejo de río.
- **13**: Cachorro alado, León alado ●, Toro alado ●, Gacela del oasis,
  Camello de dunas ●, Onagro ●, Lince del desierto, Serpiente del oasis,
  Erizo del desierto, Mantícora menor, Peri (bípedo con alas).

Las aves #005–#011 siguen reservadas: las salvajes del cielo son las del
ave (`mount.md`) y se suman cuando ese sistema saque linajes nuevos.

- **Variante rara**: las especies sin paleta rara propia la sacan de la
  suya, clara y dorada, con brillo (1 de cada 256).

**Hecho (parte 1, 2026-12-06)**: 132 especies salvajes nuevas o
completadas (todas salvo las aves #005–#011), los cinco genes de
silueta, los hábitats desde el bioma con caché por punto y el peso por
cultura del continente. La malla más grande queda en ~3000 triángulos.
Pruebas: `CodexTest.cs` (cada especie arma cuerpo y malla, camina y
corre sin romperse; alas; saltos; rara) y `RulesTest.cs`.

### 16.5 Huevos y crías (`loop_criaturas.md` §7.4)

- **Nidos**: cada celda de aparición (§5.1) con un sitio del atlas cerca
  (santuario, nido, árbol gigante, ruinas, < 600 u) puede tener un nido
  en el suelo (1 de cada 3 ciclos de 20 min), con **un huevo** de una
  especie de esa familia y hábitat (determinista por semilla, celda y
  ciclo). Se ve como un nido de ramitas con el huevo del color de la
  especie (pintas de sus marcas): instanciado, 2 draws en total.
- **Tomarlo**: E sobre el nido. El huevo se lleva encima (hasta **3**),
  con su especie y semilla: cada uno es único, así que no pasa por el
  inventario de objetos apilables; lo guarda la partida de criaturas.
- **Incubar**: E con el huevo sobre un **nido incubador** de tu base (o
  a < 3 u de una fogata). Eclosiona tras **15 min de juego** (sigue
  contando lejos; en coop, en el anfitrión). Uno por lugar. Se guarda en
  la partida de criaturas (`criaturas.json`, clave `huevos`: los que
  llevas, los que se incuban con su punto, y los nidos vaciados del
  ciclo). Si el reloj del mundo vuelve atrás (otra partida), el huevo
  sigue desde ahí.
- **La cría**: sale del huevo con un saltito y un aviso. Entra al grupo
  con **confianza 100**, nivel 1 y **tamaño de cría** (40 % del mínimo
  de su especie, con la cabeza y los ojos un poco más grandes). Crece
  sola: **cría → joven** a los 30 min de juego con ella y **joven →
  adulta** a las 90 (se agranda despacio, sin saltos). La variante rara
  sale 1 de cada 64 (más que en la salvaje, 1 de 256). Del huevo nace la
  primera especie de su línea (la cría de la familia, por ejemplo
  Copito → Lobo de ventisca) y, al ser adulta, pasa a la siguiente
  etapa del Códice si la tiene: el Códice la marca vinculada en las dos.
- Una cría no se monta hasta que es adulta.

**Hecho (parte 2, 2026-12-06)**: nidos deterministas cerca de
santuarios, nidos, árboles gigantes y ruinas (`Eggs.cs`), dibujados en
2 draws instanciados con fundido de escala (`EggNestView.cs`); E
«Tomar el huevo»; E en el nido incubador de la base o junto a una
fogata; nace a los 15 min con aviso y entra al grupo; las crías del
grupo crecen en pasos de 5 % (se rearma la malla con fundido) y al ser
adultas pasan a la etapa siguiente y se pueden montar. Pruebas en
`EggsTest.cs`.

**Hecho (parte 3, 2026-12-06)**: la cría tiene la cabeza +30 % y los
ojos +20 % al nacer (se van igualando al crecer); si estás a < 60 u y no
hay otra afuera, sale del huevo con dos saltitos y te sigue; las del
establo también crecen (su malla se rearma con fundido); en la sala, el
byte 11 de la compañera lleva su tamaño de cría (5 bits, 0 = adulta,
compatible con las versiones viejas) y si salió de un huevo (bit 7),
así los demás la ven de su tamaño y color. Pruebas en
`ExpressionTest.cs`.

### 16.6 Presupuesto

Sin cambios: ≤ 30 draws de criaturas (§10.2.1), las especies nuevas
caben en el mismo tope (cada una sigue costando 1). Los genes nuevos
agregan ≤ 1500 triángulos al cuerpo detallado y ≤ 200 al reducido. Los
nidos: 2 draws instanciados. Lógica: las alas suman 4 marcos por
cuerpo, nada por cuadro sin alas.

### 16.7 Pendiente (Borrador)

- Monturas que vuelan sin ser aves (caballo alado, grifo, león alado,
  serpiente emplumada): hoy se montan por tierra.
- Las aves salvajes #005–#011.
- Insectos de seis y ocho patas (hoy escarabajos y arañas tienen
  cuatro).
- Padres: criar de dos compañeras (hoy solo huevos salvajes).
- Crías de otros jugadores que nacen en la sala: el saltito solo lo ve
  quien la incubó.

## 17. Doma v2 y ficha de la criatura (Aprobado, 2026-12-07)

Pedido del dueño: ahora que se empieza sin criatura, se doma por **dos
caminos** (cualquiera sirve) y el menú de criaturas (sesión ui-diseno)
muestra de cada una su progreso, qué se le equipa, qué se le sube y qué
hace cada habilidad. Reemplaza el cierre a 100 de §6.1 y §6.3; lo demás
de §6 (calma, sustos, recuerdo) sigue.

### 17.1 Corazones

- La confianza de una salvaje (0–100, por jugador) se muestra como
  **5 corazones** (20 cada uno). Sobre su cabeza: `♥♥♡♡♡`.
- Se puede domar al llegar a **3 corazones (60)** (`TrustRules.tameAt`).
- Recuerdo (§6.1): si llegó a **2 corazones (40)**, la próxima vez
  empieza en **1 corazón (20)** (antes 70 → 30).

### 17.2 Camino 1: por comida

> 2026-12-28: a la que **se monta** (adulta) la comida solo le gana la
> atención. Con 3 corazones te subes (E o H) y la aguantas encima:
> `doma_ganada.md`. La vencida (§17.3) y las que no se montan, como aquí.

- Darle comida: la **favorita suma 1 corazón (+20)**, otra comida +5;
  una vez cada 10 s (como antes). Tres favoritas bastan.
- **Te empieza a seguir**: cada comida le da **45 s** de seguirte
  (`TrustState.follow`). Camina detrás de ti a 2,5 u + su tamaño, sale
  de su territorio contigo y no te advierte. Deja de seguirte si se
  acaba el tiempo o si te alejas a > 30 u.
- **No se va mientras te la ganas** (2026-12-29): con 1 corazón o
  siguiéndote, y tú a menos de 60 u, no la quitan ni la hora ni el
  cambio de grupo (`TrustRules.stays`). En una sala, tampoco si se la
  está ganando otro (`doma_ganada.md` §6).
- Con 3 corazones aparece **«Mantén H»**: el gesto de §6.3 (1,5 s, la
  mano y la cabeza) y es tuya. Empieza con el **vínculo** que tenía
  (≥ 60, 3 corazones).
- Acercarse agachado y el canto siguen sumando (§6.1), más lento.

### 17.3 Camino 2: por pelea (se rinde)

- Para las hostiles (las que te atacan, `combate.md` §2). Si la
  derrotas queda **cansada y rendida 30 s** (no muere; la calma de
  `combate.md` §8.5).
- Rendida, te acercas y **le apoyas la mano** (a < 3 u, **«Mantén H»**,
  1,5 s). Acepta, se levanta y **se queda a tu lado con su mismo cuerpo**; la que
  tenías afuera se despide (§7.1.1). Es tuya sin importar su confianza.
  (2026-12-30; antes se deshacía en luz y entraba en tu mano.)
- Lo mismo con la que domas por comida y no se monta (§17.2).
- Si no puede quedarse (vas montado o la tuya está peleando; ver §17.10.9), se va
  caminando y te espera en el grupo o en el establo.
- En la sala los demás ven levantarse a la misma, sin que desaparezca y salga otra.
- Empieza con **2 corazones de vínculo (40)**: la peleaste, te respeta
  pero te conoce menos que la que alimentaste.
- Si pasan los 30 s sin tu mano, se levanta y vuelve a ser salvaje
  (con la confianza que tenía).

### 17.4 Vínculo de la compañera

- `Companion.bond` 0–100 = **5 corazones**. Nunca baja (juego chill).
- Sube: **darle de comer** (favorita +4, otra +1, cada 10 s; además
  repone saciedad: +30 y +15), **ganar una pelea con ella afuera** +3,
  **tenerla afuera o montarla** +1 cada 2 min.
- **No da fuerza** (`companeras_v2.md` §3.5): da confianza y obediencia.

### 17.5 Fuerza sin niveles (2026-12-31, aprobado por el dueño)

**No hay nivel ni experiencia** (`companeras_v2.md`). La fuerza sale del cuerpo:

- `BodyGrade.Of`: de 2 (la más chica de su especie) a 8 (la más grande), +3 por clase
  (mediana, grande, gigante). Una cría va de 1 a lo suyo mientras crece. Es un número de
  adentro: no se muestra.
- Vale **igual salvaje que tuya**. Lo lejos del inicio ya no la hace más fuerte.
- **Las técnicas** se saben de adulta (área y embestida); la cría, solo la básica.
- Ganar una pelea sube el **vínculo** (+3), nada más.
- Al montar, el equipo cuenta en la pelea igual que en el camino (`PalStats.Of`).

### 17.6 Las que venían de cuando había niveles

Nadie pierde nada: su fuerza es la mayor entre la de su cuerpo y su nivel guardado
(`Companion.Strength`), y conservan el `0,25 × (nivel − 1) / 29` que ya les sumaba, sin
el tope por corazones. Los puntos (`up`) se ignoran.

### 17.7 Equipo: 3 casillas (como el jugador)

| Casilla | Para qué | Quién |
|---|---|---|
| **Silla** (`saddle`) | montarla mejor | solo montables |
| **Protección** (`armor`) | recibe menos daño | todas |
| **Amuleto** (`charm`) | una pasiva | todas |

Piezas (`CreatureGear`):

| Pieza | Casilla | Efecto |
|---|---|---|
| Silla de cuero | silla | estamina +15 % |
| Silla de viaje | silla | rapidez montada +8 % |
| Silla de juncos | silla | la saciedad baja 25 % más lento |
| Testera de corteza | protección | daño recibido −10 % |
| Peto de escamas | protección | daño recibido −20 %, rapidez −5 % |
| Cascabel | amuleto | la habilidad que sueltas carga +20 % |
| Cinta roja | amuleto | daño de sus técnicas +10 % |
| Semilla viva | amuleto | recupera aguante el doble fuera de pelea |

Se fabrican en la mesa de trabajo (las recetas las pone la sesión de
crafteo; el dominio ya las conoce por id). Equipar devuelve la pieza que
se quitó al inventario.

### 17.8 Habilidades: qué hace cada una

Cada técnica que lleva (`Techniques.loadout`) se describe con **qué
hace**, **para qué te sirve** y **cuándo se usa**:

- **A pie** (`combate.md` §7.2): ella usa sola la básica (cada 1,6 s) y
  la segunda (golpe o área, cada 5 s).
- **Montado** (`combate.md` §9): clic izquierdo la básica, clic derecho
  la segunda, Q la cargada.
- **La que tú sueltas** (Q a pie, `combate.md` §7.3): la más fuerte que
  sepa (`MountMoves.strongest`).
- Se dice contra qué elementos es fuerte (`Elements.weakTo`).
- Además, **una habilidad fuera de pelea** según su forma: llevarte por
  tierra, agua o aire si es montable; y una de su elemento (luz de
  noche, romper rocas, encontrar bayas…), marcada «pronto» mientras no
  exista en el mundo.

### 17.9 API para el menú

- `CompanionSheet.of(companion)` (`creatures/domain/CompanionSheet.cs`):
  lo de la doma v2 que el menú lee, sin Flutter (la hoja de texto del
  menú, `CreatureSheet`, es de ui-diseno y lo recibe en sus
  `CreatureExtras`): nombre, especie, elementos,
  etapa; `level`, `xp`, `xpToNext`, `levelProgress`, `nextTechniques`;
  `bond`, `hearts`, `heartProgress`; `slots` (lo puesto y las opciones
  de cada casilla); `upgrades` (rango, tope, si se puede subir) y
  `points`; `abilities` (cada técnica con sus usos y textos) y
  `fieldAbilities`; `stars` (potenciales de montura).
- Para cambiar: `companion.equip(id)` / `companion.unequip(slot)` y
  `companion.raise(stat)`; devuelven si se pudo.
- `CompanionBoosts.of(companion)`: los multiplicadores que suman las
  mejoras y el equipo (vida, daño, daño recibido, rapidez, estamina,
  saciedad, carga, recuperación). El combate y las monturas los leen
  (los enganchan sus sesiones).

### 17.10 Guardado y coop

- `Companion.toJson` suma `bond`, `up` (rangos) y `gear` (casillas);
  una partida vieja sin `bond` empieza en 3 corazones (60).
- La confianza de las salvajes sigue siendo de cada jugador (§6.1). El
  tiempo de seguirte y la ventana de rendida no se guardan (duran
  segundos); en la sala, quien le da la mano primero se la queda, como en §5
  del paraguas.

### 17.11 Pruebas

`TamingTest.cs`: tres favoritas domables; seguir 45 s y dejar de
seguir lejos; rendida acepta sin confianza y empieza en 2
corazones; vínculo por comida, pelea y tiempo; mejoras con tope por
corazones y puntos; equipo por casilla (silla solo en montables);
`CompanionSheet` con habilidades y textos; ida y vuelta por JSON y
partida vieja.

## 17.10 Doma que se entiende (Aprobado, 2026-12-11, pedido del dueño)

El dueño: «¿cómo se doma a los animales? ¿Dándoles comida?
¿Acariciándolos? ¿O solo estando ahí cerca?… se ve un letrerito arriba
tan chiquitito». Las reglas de §6.1 y §17 no cambian; cambia **que se
vean**. Todo con los tokens y componentes de `ui.md` (R1–R11).

### 17.10.1 Aviso de la primera vez

- La primera vez que una salvaje que se puede domar está a < 12 u y a
  la vista (1 s en el cono de la cámara, como el «viste» del Códice),
  salen **tres imágenes, sin párrafos** (dueño, 2027-01-01), en una `UiCard`
  (`Alignment(0, −0,5)`). Muestran a **la criatura que tienes delante**, con su
  propia malla (`TamingScenes`, el retratista de `inventario.md` §2.3), y al viajero:
  1. Agachado cerca: `C`.
  2. Dándole de comer: `Clic` y los dibujos de lo que come **ella** (§17.10.10).
  3. Con 3 ♥: montado, `E`, si se gana aguantando encima; si no, con la mano en la
     cabeza, `H` mantén.
- No sale si ya confía en ti, si pelea, si es la bestia de una guarida
  (`mazmorras_v2.md` §12) ni cerca de una.
- Dura **10 s**, con fundido de entrada y salida (`UiMotion`), o hasta
  que lo cierras (2026-12-13, el dueño: «se queda mucho tiempo»): abajo
  a la derecha un botón **«Entendido»** con su tecla (`Enter`, en el
  mando *confirmar*) y una **X** en la esquina de arriba. Con el mouse
  libre se pueden pulsar los dos; con el mouse capturado (jugando) el
  clic es de la mano, así que la tecla es el camino. Lo que pase
  primero. No sale montado en el ave ni peleando.
- Una vez por jugador: `Codex.tameIntroSeen` se guarda con el Códice
  (`'i'`).

### 17.10.2 Corazones grandes

**Se quitaron del mundo el 2026-12-30** (pedido del dueño, `ui.md` §12.1): los
corazones van en el aviso al darle de comer.

- Sobre la cabeza de la salvaje, en vez del texto `♥♥♡♡♡`, van **5
  corazones dibujados** de 30 px a 1080p (× `UiScale`): llenos en rojo
  cálido con borde de tinta; vacíos solo con el borde. El siguiente se
  llena desde abajo con lo que lleva (`Hearts.progress`). Así se lee de
  lejos y no solo por el color (R5: lleno y vacío también son forma).
- Se ven a < 12 u, como antes, y se apagan hasta el 40 % al alejarse.
  Debajo, solo lo que puedes hacer: «Mantén H» al llegar a 3 ♥, o la
  pista corta mientras estás cerca y en calma.
- **Al subir un corazón**: ese corazón salta (escala 1 → 1,7 → 1 en
  0,6 s), con un aro de brillo que se abre y se apaga, y suena un
  **acorde suave sintetizado** (`SfxKind.heartUp`: dos notas de
  campanita, sol y re, ~−24 dBFS; nada de archivos de terceros).

### 17.10.3 La criatura responde

- **Gana un corazón**: levanta la cabeza y te mira 2,5 s (mira a tu
  cabeza, un poco más arriba).
- **Come**: se acerca y te sigue (§17.2); además va de inmediato hacia
  ti hasta 2,5 u + su tamaño.
- **Se asusta** (correr, volar bajo o saltar cerca, §6.1): se aparta.
  La curiosa retrocede 1,2 s alejándose de ti (antes solo perdía
  confianza y no se movía); la tímida huye y la territorial advierte,
  como antes.

### 17.10.4 Comida favorita

- La favorita sale en el Códice **apenas la conoces** (nivel «conocida»:
  la tuviste a < 8 u), no solo si la viste comerla: «Le encanta:
  bayas». El aviso de «Códice: conoces …» ya la dice.
- Al darle la favorita, además del aviso de arriba, flota sobre ella un
  **«¡Le encanta!»** grande (título, 26 px) 1,8 s, con fundido.
- **A quién va la comida** (`FoodClick`, 2026-12-12): a la salvaje más
  cercana a < 8 u del borde de su cuerpo. A pie, la compañera de afuera
  se la lleva solo si está a < 3 u y más cerca que la salvaje (§17.4).
  **Montado** en la compañera, la comida va a la salvaje si hay alguna a
  tiro; la montura la come solo si no hay ninguna (antes, como la
  montura siempre está a < 3 u del jinete, se la comía ella).

### 17.12 Domar con su comida (2026-12-13, pedido y aprobado por el dueño)

> 2026-12-28 (`progreso_doma.md` §4): las grandes y gigantes que no son
> raras piden platos cocinados.

Regla del juego: inmersivo y cozy. Se doma **con la comida en la mano**,
acercándote despacio (agachado suma, §6.1), con el clic de §17.10.4:
nada de menú.

- **Qué comida es cada cosa** (`TameDiet.foodOf`):
  - bayas: baya, arándano de sombra, frutilla de rocío;
  - frutas y verduras: calabaza del sendero, nabo del claro, papa de
    piedra, cebolla de cobre;
  - semillas y granos: trigo dorado (las semillas para sembrar **no**:
    en la mano siembran);
  - hongos: trufa, seta del reloj;
  - hojas tiernas (lo que piden las de algas): helecho dulce;
  - néctar (lo que piden las de miel): flor de cristal, flor rúnica,
    rosa del Reloj Quieto;
  - peces: cualquier pez.
- **Comunes**: aceptan cualquier comida; la de su tipo favorito suma 1
  corazón (+20), otra +5 (§17.2).
- **Raras** (13 especies, tabla de abajo): piden **un cultivo o un pez
  raro concreto**. Esa comida suma +20 (y ×4 en su ventana de calma,
  como siempre). Cualquier otra la **huele y no la quiere**: no suma
  nada, no se gasta y no cuenta los 10 s; avisa «La huele y no la
  quiere» con la pista.
- **Pista en el Códice**: apenas la **viste** (antes de conocerla), la
  ficha dice qué le gusta en palabras del mundo («Le gustan los peces
  dorados de los ríos»). Al conocerla o verla comer, el nombre exacto
  («Le encanta: Carpa dorada»).

| N.º | Especie | Pide | Pista |
|---|---|---|---|
| 2 | Fénix de cintas | frutilla de rocío | las frutas rojas que piden rocío |
| 4 | Garuda | atún real | los peces grandes de mar abierto |
| 15 | Nuevefaroles | trigo dorado | el grano dorado de la huerta |
| 25 | Manta del velo | lenguado | los peces chatos de las bahías |
| 38 | Reno de aurora | arándano de sombra | las bayas azules que crecen a la sombra |
| 42 | Oso de escarcha | pez farol | los peces de agua fría y honda, los que brillan |
| 68 | Caballo alado | trigo dorado | el grano dorado de la huerta |
| 70 | Grifo | atún real | los peces grandes de mar abierto |
| 112 | Elefante blanco | calabaza del sendero | las calabazas grandes de la huerta |
| 116 | Nāga del templo | pez luna de río | los peces que pican de noche en los ríos |
| 124 | Carpa-dragón | carpa dorada | los peces dorados de los ríos |
| 130 | Qilin | flor de cristal | las flores que brillan como hielo |
| 134 | León alado | atún real | los peces grandes de mar abierto |

- Pruebas (`TameDietTest.cs`): cada rara pide su comida (la otra no
  suma ni gasta); las comunes aceptan su tipo con +20; ninguna semilla
  de sembrar cuenta como comida; cada rara tiene pista y la ficha la
  muestra antes de conocerla.

### 17.13 Cada parte del cuerpo sirve (2026-12-13, pedido del dueño)

El dueño, del Caballo alado: «el alado» tiene alas chiquitas, no vuela y
es feo. ¿Por qué tiene alas, biológicamente? **Regla nueva:** cada parte
del cuerpo tiene una función que se ve en el juego. Alas significa que
vuela o al menos planea (saltar desde alto y bajar planeando). Si
tuviera alas y nadara, pasarían a aletas o membranas. Si no sirven, se
sacan.

**Revisión de los 151** (lista en las notas, `anatomia_coherente.md`):
- Tienen alas 11 sin ser aves (las aves y la manta ya vuelan o nadan
  con ellas). Las cuadrúpedas y bípedas ya volaban en la pelea
  (`CreatureFlight`, `combate.md` §18.19).
- **Planean montadas** las 5 monturas de tierra con alas (Esfinge menor,
  Caballo alado, Grifo, León alado, Toro alado; `MountTuning.glides`).
  Pasado un salto (cayendo más de ~2,6 u, cuando la bajada pasa
  `diveFromSink`), abren las alas:
  - bajan a lo más 2,5 u/s (`glideSink`; con W, 2,5 veces más rápido);
  - van adelante a 0,5 × 22 u/s × su rapidez (`glideSpeed`);
  - un salto en el llano no planea.
  Las alas se abren del todo y casi no baten (`CreatureBody.gliding`).
  Desde 25 u, el Caballo alado avanzó 95 u en 9,7 s.
- **Vuela** también la Serpiente emplumada (`CreatureFlight.canFly`):
  tenía alas y se quedaba en el suelo.
- **Alas más grandes**: las de cuadrúpedas pasan de 0,85 a 1,3 × el
  tamaño (`CreatureBody.wingSpan`), lo que sostendría el cuerpo.
- Ninguna con alas nada; no hizo falta pasar alas a aletas.
- **Montada en un salto**, el cuerpo sigue en el suelo y se dibuja subido
  (§7.3.2). Lejos del jinete se la salta bajo él solo en planta: saltarla
  al aire la dibujaba el doble de alto. Planeando va en el aire (§4.3.4).
- **Prueba** (`FunctionalAnatomyTest.cs`):
  - toda criatura con alas vuela o planea;
  - cada una que planea baja ≤ 2,6 u/s desde 30 u y llega 3 veces más
    lejos que una sin alas;
  - un salto en el llano no planea.

#### 17.13.1 Las alas se usan (2026-12-15, dueño, 0.5.4)

El dueño vio que el Cachorro alado tenía alas proporcionadas y nunca
volaba. Ahora vuelan las aladas que te acompañan y no se montan
(`CompanionFlight`). Montar a las grandes que vuelan queda para después.

- **Despegan si:**
  - estás a más de 3 u del suelo (planeando, saltando de un risco o
    volando montado): vuelan a tu costado, un poco atrás y abajo, y
    aterrizan contigo;
  - su puesto cae sobre agua;
  - entre ella y su puesto hay más de 2,5 u de desnivel;
  - están a más de 14 u de su puesto: te alcanzan volando, a 3 u del
    suelo, y no bajan hasta quedar a 4 u.
- **Vuelos cortos.** Cada 25–60 s, si está cerca y tú quieto, da un
  círculo de 4 s a 2,5 u.
- **Rapidez.** La suya (`CreatureFlight.speed`), o 1,15 × la tuya si te
  está alcanzando (hasta 30 u/s).
- **Despegar y aterrizar** usan los márgenes de las salvajes
  (`CreatureFlight.airborne`): baja volando y recién al llegar pisa.
- Parada sobre algo (una casa, un árbol) no cuenta como volar.

### 17.10.5 Acariciar

- Con **1 ♥ o más**, a ≤ 1,5 u del borde de su cuerpo y sin que huya,
  la E ofrece **«E  Acariciar»** (objetivo único de la E,
  `recursos.md` §5.1).
- Suma **+4** de confianza (`TrustRules.petGain`), una vez cada **8 s**
  (`petCooldown`; antes de eso la E no se ofrece).
- Gesto: tu mano se estira (en 1.ª persona, el gesto de agarrar de
  `HandView`) y la criatura entorna los ojos y acerca la cabeza a tu
  mano 1,2 s.

### 17.10.7 Se entiende por el cuerpo — Aprobado (2026-12-30)

El dueño: «muéstrame cómo es que el jugador va a entender que se puede capturar una
criatura, cómo la puede domar, cómo la puede montar». Sin textos nuevos:

1. **Sigue la comida de tu mano** con la cabeza y las orejas. Si le gusta, se
   acerca; si no, mira a otro lado. Así se sabe qué darle antes de gastarlo.
2. **Al comer se pone contenta**, y con cada corazón se queda más cerca y más quieta.
3. **Con la confianza llena te lo ofrece**: la que se monta se agacha y baja el lomo;
   la que no, baja la cabeza para tu mano.
4. **Subirse es la prueba** de `doma_ganada.md`. Si te faltan riendas, las manos se
   te resbalan.

### 17.10.8 Dar de comer se ve (2026-12-31, pedido del dueño)

La comida **sale de tu mano** en arco (0,45 s), ella la toma (0,85 s), le da
**tres mordiscos** con migas y sonido, y se achica con cada uno. Al terminar
(2,15 s) se llenan los corazones, **en una tarjeta de la pantalla** y no sobre
ella (`ui.md` §12.1), y se pone contenta. Reglas: `FeedGesture.cs`.

### 17.10.9 El momento en que se une a ti (2026-12-31, pedido del dueño)

- Mientras recibes su cabeza **está quieta**: la animación manda y su cerebro
  espera. Antes los dos se peleaban la mirada y temblaba.
- **Siempre se queda contigo.** Con el grupo lleno (4), la que tenías le deja su
  lugar y va al establo; antes la nueva se iba caminando y desaparecía. Solo se
  va si vas montado o la tuya está peleando.
- Medido con `--foto-doma-cuerpo`: 0 cambios de sentido de la cabeza en 1 s.

### 17.10.10 Qué come, a la vista (2027-01-01, pregunta del dueño)

«¿Asumimos que el jugador va a entender que solo las bayas sirven?» No: son lo favorito
de 8 de las 134 especies. Por eso se enseña lo de cada una (`Meals`):

- **Cerca (≤ 10 u), apuntándole, agachado o con comida en la mano**, abajo en la pantalla
  salen los dibujos de lo que come: lo que le encanta con ♥♥ y, si acepta otra cosa
  fácil, esa con ♥ (`DietHint`). Nunca sobre la criatura (`ui.md` §12.1).
- Las raras piden una sola cosa: sale solo esa. Las grandes, un plato cocinado; las
  gigantes, uno en su punto.
- Se va si le estás dando de comer (sale §17.10.8), si ya confía o si pelea.
- Prueba: `ComidasTest` revisa que lo mostrado le encanta de verdad a cada especie.

### 17.10.11 La E es para ella y el clic para ti (2027-01-01, dueño)

«Cuando tengo comida, no sé si me la voy a comer yo o se la va a comer el animal.»

- A pie, con comida en la mano y mirando a una criatura que la aceptaría, sale
  «E  Dar baya». **El clic siempre te la comes tú.** La E llega hasta `FeedReach`, también
  a las grandes.
- Si no la quiere, también se ofrece: al dársela dice por qué. Salvo que se deje acariciar:
  entonces la E acaricia.
- Montado no hay E libre: el clic se la da a la que miras o, si no, a tu montura, y el
  dibujo de la mano dice a quién.
- **El sonido de corazón** suena solo si acabas de darle algo o acariciarla. Sentado cerca
  también se encariña, y sonaba de la nada.
- **El gancho agarra todo el cuerpo**: cuello, cabeza, cuernos, alas y patas, con esferas
  que siguen los huesos que se ven. Antes solo la espalda.

### 17.10.6 Pruebas y fotos

- `TamingClarityTest.cs`: el aviso sale una vez y se guarda; los
  corazones saltan al subir y no al bajar; acariciar suma +4 con 1 ♥, 0
  sin corazones y 0 antes de 8 s; la curiosa asustada retrocede; el
  Códice muestra la favorita al conocerla.
- `--foto-doma-clara <carpeta>`: en un llano, una salvaje curiosa de
  tierra; fotos del aviso, de los corazones subiendo, de cuando te mira,
  de cuando se aparta, de acariciarla, de darle la favorita («¡Le
  encanta!»), del Códice con la favorita y de domarla con H.
- `FoodClickTest.cs`: bayas o pez en la mano fuera de pelea → el
  clic da de comer (en pelea sigue siendo de la pelea); a quién va a
  pie, nadando junto a una acuática y montado; y que sube la confianza.
- `--foto-comida-clic <carpeta>`: el clic de verdad (combate y luego la
  mano, como la página): bayas al Colafarol a pie en un llano y un pez a
  una acuática nadando a su lado; mide la confianza antes y después, que
  no empiece pelea y que se gaste una.

## 18. Criaturas y agua (Aprobado, 2026-12-07)

Pedido del dueño: subirse a las monturas acuáticas, nadar y bucear; y
que los animales entiendan el agua.

### 18.1 Monturas acuáticas

- Antes la acuática nadaba siempre a media agua (lejos de la
  superficie): no llegaba al jinete que nadaba y montada lo jalaba bajo
  el agua.
- **Te sigue a tu altura**: la compañera acuática nada hacia ti también
  en vertical (con su rampa suave de §4.4); si nadas arriba, sube a
  **nado de superficie** (`CreatureBody.surfaceSwim`): el lomo a ras del
  agua (centro a 0,6 × su radio bajo la superficie), la cabeza puede
  asomar.
- **E la monta** en el agua como a las demás (alcance desde su centro).
- **Montada** va en nado de superficie: el jinete sentado en el lomo,
  con las piernas en el agua. **C bucea** con el jinete (`mount.md`
  §18.4): la montura baja con él (el centro sigue al jinete, entre el
  fondo y la superficie); al soltar C sube sola. El jinete respira
  mientras va montado (§7.3).
- Las anfibias (honu) igual, más lentas.

### 18.2 Terrestres: el agua es la última opción

- **Cerebro**: al elegir a dónde pasear evita el agua (hasta 4 intentos;
  `CreatureBrain.avoid`). Las acuáticas evitan la tierra igual. Huyendo
  o siguiéndote puede entrar si no hay otra.
- **Cuerpo**: si el agua le pasa la altura de pie más un poco
  (`waterHeight > altura de pie + 0,3 × radio`), **nada en la
  superficie** (`CreatureBody.swimming`): el lomo flota a ras
  (−0,35 × radio), la cabeza afuera, las patas **pedalean** bajo el
  cuerpo (pasos cortos a media pata, sin buscar el fondo) y la columna
  ondula (§4.4). **Nunca se hunde**: en aguas bajas camina por el fondo
  como antes.
- Montada en agua honda pasa lo mismo (la física del jinete ya nadaba,
  §7.3).

### 18.3 Aves y voladoras

- Las aves no se paran en el agua (`mount.md` §18). Las criaturas con
  alas que caminan (grifo, caballo alado) siguen §18.2 mientras no
  vuelen (§16.7).

### 18.4 Se nota dónde toca el agua

- Cada criatura a < 40 u del jugador lleva su **`WakeEmitter`**
  (`water.md` §11.2) y lo avanza con su suelo local (10 Hz): al **entrar**
  al agua, chapuzón con gotas (más fuerte cuanto más rápido); **nadando
  o vadeando** en movimiento, estela en V; quieta, una onda suave cada
  1,4 s. Tamaño de la estela: 1,2 × su tamaño (0,3–3).
- Cuenta como «en el agua» si el cuerpo cruza la superficie (las patas de
  una que vadea, la que nada a ras); una nadadora honda no toca nada.
- Costo: sin consultas nuevas al mundo; los anillos son los 24 de
  `WaterRipples`.

### 18.5 Pruebas

`WaterLifeTest.cs`: la terrestre en agua honda flota con el lomo a
ras y no se hunde en 10 s; en agua baja camina por el fondo; el
cerebro evita metas en el agua; la acuática en nado de superficie sube
hasta el jinete.

### 18.6 Burbuja de aire al bucear montado (2026-12-09, pedido del dueño)

El dueño: «si tenés una criatura que pueda bucear y estás encima de él
y empezás a bucear, se te genera como una burbuja alrededor de que la
criatura te está protegiendo y te está generando oxígeno. Pero una
burbuja bien transparente, bien transparente».

- **Cuándo**: montado en tu criatura y bajo el agua (el viajero
  buceando, C en la superficie, §18.1). Entra con un fundido de 0,6 s
  y sale igual al subir a la superficie, al bajarte o al guardarla.
- **Qué envuelve**: al jinete y a todo el cuerpo de la criatura
  (`AirBubble.enclose`). El centro es el medio de la caja que contiene
  la columna y al jinete; el radio llega al borde más lejano más 0,25 u.
  Sigue a la montura cuadro a cuadro y el radio se acomoda en ~0,3 s si
  se estira o se encoge.
- **Cómo se ve** (`bubble.gdshader`): sin color. De frente nada; un borde
  fresnel tenue (hasta ~16 % justo de canto, cae rápido) con un temblor
  lento de película de jabón (solo luminosidad, sin arcoíris) y un
  brillo chico hacia arriba. Se dibujan las dos caras (con la cámara
  adentro también se ve el borde); la de atrás a la mitad, para que no
  se sume un disco lechoso. Sin escribir profundidad y sin sombra.
  **Desde adentro** no hay borde de canto: con la cámara adentro (la de
  montar suele estarlo) se suma un velo muy tenue, del 3 % más bandas
  finas que pasan (hasta 8 %), y el brillo de la luz en la cara
  interior. Entra suave en el último 15 % del radio.
  Foto de control con alfa 0 en `--foto-doma` (`control_alfa_cero`): la
  burbuja no deja disco ni mancha.
- **Oxígeno** (de Pesca, `pesca_y_cocina.md` §5.5): montado en cualquier
  criatura no baja (`WildController._updateBreath`, con
  `WorldGame.onCreature`). Si te bajas bajo el agua, empieza a bajar.
  La barra solo sale si no está llena, así que montado no se ve.
- **Coop**: no se manda nada. La burbuja se deriva de «montado y bajo el
  agua», que ya viaja con el estado del jugador.
- **Costo**: un nodo con una esfera de 32 × 18 (~1150 triángulos), oculto
  fuera del agua. Con la cámara adentro es una pasada de mezcla a
  pantalla casi completa. Medido en release con `--foto-doma` (ver
  `medidas.txt`): raster medio con y sin la burbuja.
- Pruebas: `AirBubbleTest.cs` (envuelve columna y jinete, fundido de
  entrada y salida, el radio no salta).

## 19. Cuerpos creíbles y cuáles se montan (Aprobado, 2026-12-13, pedido del dueño)

Pedido del dueño (punto 5 del tablero): casi todas las criaturas tienen el
cuerpo muy grande y las patas tan chicas que no podrían sostenerlo;
algunas giran la cabeza 360° y la columna se mueve «muy a lo loco»; y no
queda claro cuáles se montan. Todo sigue procedural, con física y
fórmulas. El dueño dormía: las cifras las decidí yo y quedan aquí.

### 19.1 Lo medido antes (Códice entero, 109 con patas)

- Radio de la pata ÷ radio del torso: 0,09–0,2 en casi todas las
  grandes (Selkie 0,09, Guardián del juncal 0,13, felinos 0,16–0,19).
  Un caballo real ronda 0,25–0,3 y un elefante 0,4.
- Pata más corta que el radio del torso en 20 especies (osos,
  hipopótamo, tortugas, jabalí, selkies): de pie, el vientre tocaba el
  suelo.
- Bípedas: las caderas iban en el último eslabón, detrás del centro de
  masa.
- Cabeza respecto de la cadera, en planta, con giros bruscos: hasta
  159° (Mangosta y Selkie cachorro, 9 eslabones); los felinos de 7
  eslabones, 117–127°. Un eslabón llegó a doblar 71° (tope 26°).
- Nadadoras: la cabeza llegaba a 163° de la cola aunque el cuerpo apenas
  doblara. El marco de la cabeza seguía la mirada pedida, no el cuello.

### 19.2 Proporciones (`BodyFit`, dominio, lo usa el genoma)

Masa del torso V = Σ π·rᵢ²·tramo (u³); cada pata carga V ÷ patas.

1. **Patas que levantan el cuerpo.** Largo de pata L ≥ 1,3 × el radio
   más ancho del anca y del pecho (de pie queda ≥ 0,1 R de aire bajo el
   vientre); con caparazón, 1,1. Si falta, la mitad se corrige alargando
   las patas y la otra mitad afinando el torso (√ del factor a cada
   lado).
2. **Grosor alométrico.** La sección de la pata sostiene el peso:
   r_pata ≥ √(0,16 · V ÷ (patas · π)). Sale sola la alometría: al doble
   de tamaño la pata engorda 2,8 veces (r ∝ tamaño^1,5); las chicas
   quedan finas, las grandes gruesas. Nunca se adelgaza una pata que ya
   era más gruesa.
3. **Torso que las patas aguantan.** El grosor tiene tope: 0,45 R del
   torso y 0,28 L. Si lo necesario pasa el tope, se afina el torso hasta
   que alcance.
4. **Patas bajo el centro de masa.** Bípedas: la cadera va en el centro
   de masa del torso (pesado por r²), no al final de la columna.
   Cuadrúpedas: el centro de masa queda entre hombros y caderas, con al
   menos un 10 % del tramo de margen a cada lado.

La malla usa el radio de `BodyFit` para muslo y canilla; la física, el
largo nuevo (altura de pie, paso, IK).

### 19.3 Giros con tope por articulación

- **Cabeza contra el cuello:** a lo más 80° (con patas), 60°
  (serpientes) y 40° (peces, mantas, pulpos) respecto del tramo del
  cuello. Se aplica al dibujar la cabeza: es el tope final, pase lo que
  pase con la meta.
- **Cabeza contra la cadera (con patas):** a lo más 110° en planta. Si
  la columna ya está doblada, la cabeza gira menos.
- **Columna que dobla poco a poco:** cada eslabón dobla a lo más
  1,6 × (tope total ÷ tramos), nunca más de 26°. Con más de 6
  eslabones, la columna se endurece: el enderezado sube en proporción a
  los eslabones (Selkie, Nutria, Mangosta, Filoviento).
- **Peces, mantas y pulpos:** la columna dobla a lo más 100° en total
  (antes, media vuelta). Las serpientes siguen pudiendo enroscarse.

### 19.4 Cuáles se montan

**Manda el cuerpo** (aprobado el 2026-12-30, `despues_de_migrar.md` §3;
`creatures/domain/MountRule.cs`). Se monta toda especie que mida **1,1 o más**
(el medio entre su tamaño menor y mayor) y tenga **dónde sentarse**: el lomo de
una de cuatro o dos patas o de una manta, o el cuello de una serpiente. Los
peces no, y las aves del jugador van aparte (`mount.md`).

- **Por dónde**: la nadadora, por el agua; la de patas y aletas, por tierra y
  agua; las demás, por tierra. La alada, además, planea (§17.13).
- Vale para los planetas generados y para el Códice clásico. El papel de la
  especie (montura, compañera, fauna) ya no lo decide.
- **Los mundos que ya existían no cambian**: mismo cuerpo, nombre, color,
  tamaño y aire; sale en los mismos sitios y con la misma frecuencia
  (`SpeciesDef.MountByBody` las aparta del reparto). La de patas y aletas deja
  de esquivar el agua, y así aparece también donde solo hay mar.
- Quedan **unas 44 por mundo** (32 de antes y 12 nuevas de media, medido en 60
  semillas). Las nuevas son casi todas de agua, de tundra o serpientes.
- **Clase y riendas** (`progreso_doma.md` §2): la nueva toma la clase de las de
  su tamaño y no ocupa puesto, así ninguna que ya tenías pasa a pedir más.
- Como toda montura, la salvaje se gana subiéndose (`doma_ganada.md`). La que
  ya era tuya se monta desde ahora.

Cómo se dice, igual en todas partes (todo sale de `SpeciesDef.Rideable`):

- **Códice:** cada ficha vista dice «⇧ Se monta: tierra» (aire, agua o
  anfibia) o «✕ No se monta», con forma y texto, no solo color (R5).
  Sale apenas la viste.
- **Al conocerla** (aviso «Códice: conoces …»): «Le encanta: bayas ·
  Se monta» o «· No se monta».
- **Sobre los corazones** al acercarte: una línea chica «Se monta» o
  «No se monta» debajo de los corazones.
- **Al domarla:** «X es tu compañera», con «Se monta: acércate y E» o
  «No se monta» (cría: «Se podrá montar de adulta»).

### 19.5 Pruebas y fotos

- `BodyFitTest.cs`, sobre el Códice entero: L ≥ 1,3 R (1,1 con
  caparazón), radio de pata ≥ el necesario y ≤ los topes, centro de masa
  entre las patas, bípedas con la cadera bajo el centro de masa, nunca
  más delgada que antes.
- `HeadLimitsTest.cs`: 40 s de giros bruscos por especie (con patas
  en seco, nadadoras en agua honda): cabeza contra cuello y contra
  cadera dentro del tope, ningún eslabón pasa 1,2 × su tope.
- `--foto-cuerpos <carpeta>`: hoja de fotos de lado de 12 criaturas
  variadas, antes y después.

### 19.6 Decisiones de la implementación (2026-12-13)

- Los hombros se adelantan por el centro de masa, pero nunca delante de
  `headRadius × 1,2` (siguen detrás de la cabeza, §4.3.1). En 29
  especies cabezonas y de cuerpo corto ese tope gana: su centro de masa
  queda a menos del 10 % de los hombros (nunca más de un 5 % delante).
- La cola sale del último anillo, que ahora es más fino: con patas más
  largas cae más al arrancar. La prueba de contacto (§4.7.1) mide desde
  0,5 s de carrera; desde ahí el peor caso es 0,019 u (antes 0,012 u).
- «✓ Se monta: …» lleva forma y texto, no solo color; «No se monta»
  va sin ícono. El aviso de conocida dice «· Se monta / · No se monta».

## 20. Monturas que vuelan y planean (Aprobado, 2026-12-23, pedido del dueño)

Pedido: las criaturas con alas vuelan con jinete y hay más monturas que
vuelan o planean. Se centra en el **Códice procedural del planeta**
(`PlanetCodex`/`PlanetSpecies`, el que juega el dueño); la lista clásica
queda en segundo plano (§20.8). **Aprobado por el dueño el 2026-12-23**
(«Sí, apruébalo», con las 3 respuestas de §20.10).

### 20.1 Lo que hay hoy (medido leyendo el código, 2026-12-23)

- `PlanetCodex.niches`: 143 ranuras en 8 biomas. En cada bioma, el
  primer ~20 % son monturas: **4 por bioma, 32 en total**, más las 8
  legendarias (todas montura).
- El reino aire sale en las **cumbres** (ranuras pares: 2 de sus 4
  monturas) y al azar en **bosque y pradera** (12 % por ranura: 0,96
  monturas aladas esperadas entre las 8; en un 36 % de los planetas,
  ninguna). Las legendarias de cumbres (#145) son de aire.
- `PlanetSpecies.make` (~l. 241 y 300): reino aire ⇒ cuadrúpeda **con
  alas** (`wings = realm == air`), pero **`MountKind.land`**. Ninguna
  montura generada vuela. Por §17.13 (`MountTuning.glides`: alas y
  tierra) planean **solo después de un salto o una caída**, bajando
  2,5 u/s: unas 3 por planeta.
- Las aladas que no se montan ya vuelan solas (`CompanionFlight`,
  §17.13.1) y en la pelea (`CreatureFlight`).
- `MountKind` es un solo valor (`none, air, land, water, amphibious`);
  `air` es el ave del jugador (`Ride`/`BirdPilot`, `mount.md`), con su
  propio cuerpo. `Codex.rideLabel` (Códice, ficha y F9 desde
  f8141f53) dice uno de esos cinco.

### 20.2 Cómo se monta: combinaciones de medios

`MountKind` pasa a ser **un conjunto de medios** más el estilo de aire
(dominio, `CreatureFamily.cs`):

```dart
enum AirStyle { none, glide, fly }
class MountWays { final bool ground, water; final AirStyle air; }
```

- **Tierra** (`ground`): corre (§7.3.4). **Agua** (`water`): nada y
  bucea (§7.3.6). **Aire**: `glide` planea (§20.4), `fly` vuela
  (§20.3).
- Las combinaciones de 1, 2 o 3: tierra · agua · aire · agua y tierra
  (las anfibias de hoy) · tierra y aire · tierra y planeo · agua y aire
  · agua, tierra y aire.
- Las de hoy se traducen igual: `land` = tierra; `water` = agua;
  `amphibious` = tierra y agua; `air` (aves del jugador) = aire, con
  agua (se posan y reman, `loop_criaturas.md` §4.4). El getter viejo
  `mount` queda mientras se migra (medio principal), para no tocar de
  golpe los 15 usos.
- `rideable` = algún medio. `MountWays` no se guarda: sale de la especie,
  que sale de la semilla.
- **`Codex.rideLabel`** lo dice entero, con forma y texto (R5):
  «✓ Se monta: tierra», «✓ Se monta: tierra · vuela», «✓ Se monta:
  tierra · planea», «✓ Se monta: agua y tierra» (como siempre se dijo
  de las anfibias), «✓ Se monta: agua · vuela» (el ave), «✓ Se monta:
  agua y tierra · vuela», «No se monta».
- **Las pistas** usan el mismo texto: la ficha, el aviso de conocida
  («· Se monta: vuela»), la línea sobre los corazones, el aviso al
  domarla y la habilidad de campo (`CompanionSheet`: «Vuela con
  jinete», «Planea con jinete»).
- La columna de **F9** (`DevToolsPanel.cs`) usa `rideLabel`, así que
  dice las combinaciones sin cambio propio. Se agrega un filtro por
  medio (tierra / agua / vuela / planea) para revisar un planeta.

### 20.3 Vuelo con jinete (`AirStyle.fly`)

Reusa la física del vuelo (`FlightPhysics`, la misma del ave montada y
del viajero, `flight.md` §3), con números de montura. El jinete ya va
montado con `MountTuning.forGenome`; para estas se llenan además los
números de aire y `canFly`. No hay un cuerpo nuevo: es el de la
criatura, con las alas que ya tiene.

- **En el suelo** es una montura de tierra (§7.3.4: galope, salto,
  estamina).
- **Despega desde el suelo**: Espacio en el aire después de un salto
  (o Espacio dos veces). Corriendo despega con la rapidez que llevaba.
- **En el aire**: aleteo con Espacio sin cargas (como el ave), picada,
  **sin techo** (sube tan alto como el ave, decisión del dueño del
  2026-12-23; el diseño aprobado decía 60 u y 45 la pesada) y Shift de
  impulso (estamina, §4.2 de `loop_criaturas`
  sin cambios: sin estamina vuela normal, sin boost).
- **Aterriza** al tocar el suelo; si llega rápida, frena corriendo (sin
  daño). Sobre el agua vuela sin problema; si la toca, rigen las
  reglas de las de tierra (`loop_criaturas.md` §4.4), salvo que también
  sea de agua.
- **Bajarse en el aire**: el jinete cae y planea con sus alas de luz,
  como al bajarse del ave.

| Número | Ave montada | Vuela con jinete | Pesada (tamaño ≥ 1,8) |
|---|---|---|---|
| Crucero (u/s) | 7 | 6 | 5,5 |
| Tope con impulso | 22 × rapidez | 22 × 0,85 × rapidez (14–18,7) | 22 × 0,75 × rapidez |
| Aleteo | 3,5 | 3,0 | 2,6 |
| Hundimiento planeando (u/s) | 0,25 | 0,4 | 0,5 |
| Techo | sin techo | sin techo (`MountTuning.flyCeiling` = null) | sin techo |
| Giro en el aire (rad/s) | el del ave | 1 / √tamaño (0,63–1,1) | más abierto (≤ 0,75) |
| Despegue | — | al galope, el primer aletazo rinde con la carrera | igual, con aleteo 2,6: le cuesta más |
| Vuelta al planeta (§4.6), medida con la estamina | 56 min (un ave de tamaño 0,9) | 74 min la mejor / 97 min la peor | 109 min la peor |

La rapidez es la de la estrella de Rapidez (`MountTuning._rapidity`,
75–100 %).

### 20.4 Planeo con jinete (`AirStyle.glide`)

Un medio nuevo. **No despega del suelo**: planea desde la altura y gana
altura con las corrientes térmicas. Parte del planeo tras un salto de
§17.13, que ya existe.

- **En el suelo** es una montura de tierra.
- **Abre el planeo** cayendo más de ~2,6 u (como hoy) o con Espacio en
  el aire si hay ≥ 3 u bajo ella (saltar de un risco, de una casa, de
  una loma). Un salto en el llano no planea. Espacio otra vez cierra el
  planeo (se deja caer).
- **Planeando**:
  - baja **1,2 u/s** (hoy 2,5: con eso solo «caía lento»). Al abrir las
    alas cayendo más rápido frena firme (~2 g, como antes), y después
    sube o baja suave;
  - va adelante a **0,5 × 22 × rapidez** (8,3–11 u/s): avanza 7–9 u por
    cada u que baja;
  - **S** pica: baja hasta 2,5 veces más rápido y gana rapidez hasta
    0,75 × 22;
  - **W** levanta la nariz: frena hasta 0,6 de la rapidez y se hunde más
    (se pierde altura; no se puede quedar quieta en el aire);
  - son las teclas del aire de siempre (`flight.md`, «Opciones de
    control»: W sube, S baja; con «Invertir vuelo», al revés). Antes de
    §20 el planeo tras un salto picaba con W; se corrige para que sea
    igual en el aire montando el ave, una voladora o una planeadora.
- **Térmicas** (`ThermalField`, las de `flight.md` §5): dentro de una
  columna sube con 0,8 × el empuje de la columna menos su bajada,
  hasta cerca de la cima de la columna (30–65 u sobre su pie). Es la
  manera de ganar altura.
  - Las columnas miden 3–6 u de radio y planea a 8–11 u/s: para quedarse
    adentro, **girando fuerte frena un 30 %** y gira a 2,4 rad/s (su
    vuelta queda de ~2,5–3 u de radio).
  - **Las alas toman la térmica**: vale la mejor de 7 muestras (el cuerpo
    y 6 puntos alrededor a 1 + 1,2 × su tamaño u).
  - Medido (prueba, columna de radio 5 y empuje 3,5 en el eje): girando
    en ella sube ~1 u/s, de 12 a ~40 u (donde la columna se apaga).
- **Shift en el aire, «remontar»**: sube 1,8 u/s mientras lo tengas y
  gasta 25/s de estamina, la misma barra de §4.2. Con la barra llena
  son 4 s, unas 7 u. **Sin estamina sigue planeando normal**: nunca cae
  ni pierde el planeo (la regla de §4.2). En el suelo, Shift es el
  galope.
- **Techo**: la cima de la térmica en que está; fuera de una térmica,
  remontar no sube más de 40 u sobre lo de debajo.
- **Amuleto de planeo** (`construccion.md`, hoy sin efecto en
  criaturas): baja 20 % más lento.
- **Al tocar el suelo** vuelve a tierra sin daño (baja a ≤ 1,2 u/s). Al
  tocar el agua, las reglas de las de tierra (`loop_criaturas.md`
  §4.4).

**Qué cuerpo planea** (§17.13: cada parte del cuerpo se ve y sirve):

| Parte | Dónde | Cómo se ve |
|---|---|---|
| **Membrana** (patagio) | bosque | piel entre pata delantera y trasera, de su color con el vientre más claro. Caminando va plegada contra el flanco; planeando, tensa entre las patas abiertas. |
| **Alas cortas** | pradera, cumbres | las alas de hoy (1,55 × el tamaño; el borrador decía 0,8 × leyendo mal el código: ya habían crecido para que sostuvieran, §17.13). Casi no baten; abiertas y quietas. Las que vuelan llevan las de volador (§20.9.4). |
| **Vela de costillas** | meseta seca | un abanico de piel a cada costado, sostenido por 5 costillas largas. Plegado, una franja de color en el flanco. |

### 20.5 Cuántas por planeta

Se decide **después de generar** cada especie y con un generador aparte
(§20.6). Dentro de un bioma se elige **la montura más chica** (`maxSize`)
que todavía no tenga medio de aire, para que no vuele un oso.

| Bioma (4 monturas) | Hoy | Propuesta |
|---|---|---|
| Pradera | 0–1 con alas (12 %) | **1 planea** (alas cortas), siempre: alcanzable temprano |
| Bosque | 0–1 con alas (12 %) | **2 planean** (membrana) |
| Meseta seca | 0 | **1 planea** (vela de costillas) |
| Cumbres | 2 con alas (planean tras un salto) | **2 vuelan** (las de alas) + **1 planea** (alas cortas) |
| Roquedal | 0 | **1 vuela** (alas grandes nuevas) |
| Tundra, pantano, bahía | 0 | 0 (siguen de tierra o agua) |
| Aladas al azar del 12 % en bosque y pradera | planean tras un salto | **planean** (con sus alas) |
| Legendarias | la de cumbres con alas | **vuelan** la de cumbres y la de roquedal; **planea** la de bosque |

- **Por planeta: 5 vuelan y 6–8 planean** (~1 más en promedio por el
  12 % al azar), unas **12 de 40 monturas**.
- **Temprano**: la que planea en la pradera y las dos del bosque. La
  primera que vuela está en roquedal o en cumbres, más tarde: el ave
  sigue siendo la voladora del comienzo.
- Las compañeras y la fauna no cambian.

### 20.6 Determinismo y partidas guardadas

- Cada especie se genera como hoy, con su generador de siempre
  (`mixSeed(seed, 0x51e5 + slot × 104729)`). **No se cambia el orden ni
  el número de tiradas** de `niches` ni de `make`: el 12 % del bosque y
  la pradera sigue tirando el mismo número para cada ranura.
- El medio de aire lo pone un paso nuevo, `PlanetFlight.assign` (dominio,
  puro): lee las especies ya hechas y elige por §20.5 (la más chica del
  bioma; empate, el número menor). **No tira ningún número**: no hace
  falta un generador propio. Agrega el medio y la parte del cuerpo con
  `PlanetSpecies.copy`.
- Por eso, en **mundos ya guardados**:
  - **nombres, colores, tamaños, números del Códice, dietas y hábitats
    no cambian**; tampoco las criaturas domadas, el diario ni las
    conocidas;
  - lo único que cambia es que unas 12 monturas por mundo **ganan su
    medio y su parte nueva** (membrana, vela o alas). Una domada que era
    de tierra aparece con membrana y planea. Es visible y se avisa en
    las notas de la versión.
- No hace falta versionar el Códice: ninguna especie cambia de
  identidad.
- **Coop**: los dos generan lo mismo desde la semilla, y ya se exige la
  misma versión del juego.

### 20.7 Capas, estado y presupuesto

- **domain**:
  - `MountWays`/`AirStyle` (`CreatureFamily.cs`);
  - `PlanetFlight.assign` (quién y con qué parte);
  - `MountTuning.forGenome`: números de aire para `fly` y de planeo para
    `glide`, con `canFly` y el nuevo `canTakeOff` (falso al planear);
  - `GlideLift` (pura): térmica × 0,8, remontar, techo y amuleto, que
    se suma en el paso de `FlightPhysics` cuando `glideSink > 0`;
  - `Codex.rideLabel` y las pistas (§20.2).
- **data**: `PlanetSpecies.copy` con la parte de planeo
  (`GlidePart { none, membrane, shortWings, ribSail }`) y la malla de
  la membrana y la vela (arreglos planos, como las alas).
- **presentation**: `creature_controller`/`creature_link` (montada en
  el aire: cámara de vuelo, velocímetro, líneas de viento), la
  animación de alas y partes (`CreatureBody.gliding` y el aleteo según
  el empuje, patas recogidas al volar), el texto en el Códice y F9.
- **Estado serializable para el coop** (`MountAirState`, viaja con la
  pose del jinete): `medium` (suelo, agua, vuelo, planeo), `wingOpen`
  0–1, `flapPhase` y `climbing` (remontando o en térmica, para las
  motas). La posición, la rapidez y el rumbo ya viajan con
  `FlightState`. La estamina sigue siendo local (§4.2). Las térmicas
  salen de la semilla y no viajan.
- **Presupuesto** (con 48 criaturas, release, GTX 1060):
  - física: la misma `FlightPhysics` del jinete, +0 ms. La térmica es
    la misma consulta que ya hace el viajero volando
    (`ThermalField.lift`: un producto punto por columna, 420, con
    descarte rápido), una vez por paso: < 0,02 ms;
  - partes: la membrana y la vela, una tira de ~12 vértices por
    criatura que se actualiza solo si está a < 60 u y abierta: < 0,05
    ms con todas a la vista;
  - **total ≤ 0,2 ms por cuadro**; 0 en las que no tienen medio de aire.

### 20.8 La lista clásica (segundo plano)

Para el Códice clásico (`CodexPhase10.cs`), con las mismas reglas:
- **vuelan**: Caballo alado, Grifo, León alado, Toro alado (pesado);
- **planea**: Esfinge menor (alas cortas);
- **aves del jugador**: Hamsa y Adarna se implementan (sus linajes ya
  existen en `BirdLineage`; faltan la ficha, el nido y la doma);
- son 4 aves + 2 + 4 + 1 = **11 que vuelan o planean**.
- **Hecho (2026-12-23)**: los 4 que vuelan y la Esfinge menor
  (`CodexPhase10.cs`, `air:`/`glide:` de `_sp`). El Toro alado es
  pesado solo de grande (tamaño 1,52–1,98: pesado desde 1,8). **Falta**:
  Hamsa y Adarna (nido, huevo y doma de aves: tarea aparte).

### 20.9 Pruebas (cuando se apruebe)

- `PlanetFlightTest.cs`, con 20 semillas:
  - 5 vuelan y 6–9 planean por planeta;
  - siempre hay 1 en la pradera que planea;
  - nombres, colores y tamaños iguales a los de antes del cambio;
  - ninguna de tundra, pantano ni bahía con aire.
- `MountGlideTest.cs`:
  - una que planea no sube desde el llano (ni con Shift);
  - desde 30 u avanza ≥ 7 u por u;
  - dentro de una térmica sube hasta su cima;
  - sin estamina sigue planeando a 1,2 u/s;
  - remontar con la barra llena sube ~7 u.
- `MountFlyTest.cs`:
  - despega desde el llano con salto + Espacio;
  - sin techo: pasa los picos más altos (> 220 u) y vuelve al crucero;
  - aterriza sin daño;
  - la vuelta al planeta da los tiempos de §20.3.
- `codex_ride_label_test.dart`: el texto de cada combinación.
- `FunctionalAnatomyTest.cs` (§17.13): toda parte de planeo se usa.

### 20.9.1 Etapa A hecha (2026-12-23, rama `monturas/vuelo`)

- `AirStyle`, `GlidePart` y `MountWays` (`CreatureFamily.cs`). Se
  mantiene `SpeciesDef.mount` (el medio de suelo o agua, que usan ~160
  líneas) y se agrega `airStyle`; `ways` junta los dos.
- `PlanetFlight.assign` y `assignLegends` (`PlanetFlight.cs`);
  `PlanetCodex.unassigned` da las especies sin aire para la prueba.
- `Codex.rideLabel`, `Codex.hints` y `CompanionSheet.fieldAbilities`
  («Vuela con jinete», «Planea con jinete») dicen la combinación.
- Hasta la etapa B, las que vuelan planean tras un salto, como antes
  (`MountTuning.glides`).
- Medido en 20 semillas (`PlanetFlightTest.cs`): **5 vuelan en cada
  planeta y planean 6–8** (6, 7 u 8; promedio 7); siempre una en la
  pradera; nombres, colores, tamaños, planos, dietas y hábitats iguales
  a los de antes.

### 20.9.2 Etapa B hecha: vuelo con jinete (2026-12-23)

Se porta de la rama sin juntar `voladoras-pesadas` (2026-12-13) la parte
de la física: el despegue según la carrera, la pérdida a poca rapidez y
el empuje de cada aletazo. Las alas de tres tramos de esa rama quedan
para la etapa D; aquí se usan las alas de hoy.

- **Física** (`FlightTuning`): `takeoffRun` (el primer aletazo rinde
  `flapLift × (0,5 + 0,5 × rapidez / takeoffRun)` sin regalar rapidez),
  `stallSpeed` y `stallSink` (por debajo de 4 u/s se hunde hasta 2 u/s
  más), `flapThrust` (+1 u/s adelante por aletazo) y `flapReady` (un
  aletazo nuevo solo cuando el anterior bajó del 35 %).
- **Números** (`MountTuning.forGenome` y `abilities`): los de la tabla de
  §20.3. Además: giro 1,0 / √tamaño rad/s (el ave, 1,5 / √tamaño),
  picada hasta 0,8 rad, cabeceo más lento (1,8), `takeoffRun` = 0,6 ×
  su galope. No se zambulle (`diveMinSink` infinito): al tocar el agua
  rigen las reglas de las de tierra.
- **Montada** (`Ride.setWalkerTuning(…, wings:)`): el jinete usa la misma
  `FlightPhysics` con `canFly` y las alas de la montura. Salta y Espacio:
  despega. En el aire el cuerpo va en 3D bajo la silla
  (`CreatureBody.airborne`, patas recogidas), con las alas abiertas
  entre aletazos (`gliding`). Con la cámara manejando (opción de Esc),
  va hacia donde miras, como el ave.
- **Bajarse en el aire**: el jinete cae como al saltar del ave y ella
  baja planeando sola (`_glideDown`). Volando no se cambia de montura.
- **Pruebas** (`MountFlyTest.cs`, 15 voladoras de 3 planetas):
  - al galope despega; parada, un aletazo no basta;
  - sin techo: aleteando con Shift pasa los 220 u (los picos llegan a
    200, `PlanetConfig.maxElevation`; prueba traída de heavy_flyer_test,
    61528a68) y sin teclas vuelve al crucero;
  - con Shift va al tope y no lo pasa;
  - aterriza y sigue corriendo a lo más a su galope.
- **Vuelta al planeta**, medida con la estamina (`MountStamina`, Shift
  siempre apretado, volando bajo 40 u: no depende del techo y no cambió
  con «sin techo»): la mejor (5★) a 17,6 u/s, 74 min; la peor (1★) a
  13,5 u/s, 97 min; la pesada peor a 12,0 u/s, 109 min. Un ave, 23,5
  u/s, 56 min.
- **Fotos**: `--foto-vuelo <carpeta>` con `--prueba --codice planeta
  --entrar` (`VueloPhoto`); `WorldGame.debugAir` da las teclas en el aire
  solo en modo foto. Notas: `monturas_vuelo/B_60fps` y `B_25fps`.
- **Medido en el juego** (release, Tuvuhur #95, tamaño 1,36):
  - despega a los 0,03 s de aletear al galope (13,5 u/s);
  - aleteando 45 s llega a 60,0 u (todavía con el techo de 60, antes de
    «sin techo»);
  - crucero 5,99 u/s; tope con Shift 16,4 u/s (lo de §20.3);
  - aterriza en 6,9 s picando y sigue corriendo a 12,5 u/s;
  - 58,9 FPS de promedio (el 5 % peor, 52,6). Volar no agrega dibujo:
    es el mismo cuerpo, en el aire.
  - **A 25 FPS** (`--cuadro-lento 25`, 24 FPS medidos): lo mismo (60,0
    u, 5,99, 16,4 u/s y aterriza en 7,0 s).
- Las alas de las fotos de B eran las de antes (planchas; plegadas
  parecían una tabla en el flanco) y en el aire las patas colgaban. Lo
  arreglan §20.9.4 (alas) y las patas quietas de obra-v3 (8492f655,
  §4.3.3).

### 20.9.3 Etapa C hecha: planeo, térmicas y remontar (2026-12-23)

- `FlightPhysics._fall`, cuando la montura tiene alas de planeo
  (`glideSink` > 0): el planeo de §20.4 reemplaza la caída con arrastre.
  - Números nuevos en `FlightTuning`: `glideDiveSpeed` (0,75 × 22 ×
    rapidez), `glideThermal` 0,8, `glideClimb` 1,8 u/s hasta
    `glideClimbCeiling` 40 u, `glideOpenHeight` 3 u, `glideTurnRate`
    2,4 rad/s y `glideCatch` (1 + 1,2 × tamaño).
  - `FlightState.wingsShut`: Espacio cierra o abre las alas en el aire;
    se apaga al tocar el suelo. Una montura sin alas de planeo no cambia
    nada (el viajero cae como siempre).
- Remontar usa la barra de estamina de siempre: en el aire, Shift solo
  vale si queda estamina (`_stepMountStamina`); sin ella sigue planeando.
- **Pruebas** (`MountGlideTest.cs`, 14 planeadoras de 2 planetas, 100
  pruebas):
  - no despega del llano ni con Espacio y Shift;
  - desde 30 u baja ≤ 1,2 u/s y avanza ≥ 7 u por u;
  - S pica (baja más de 2,4 u/s y gana rapidez), W frena;
  - girando en una térmica sube a más de 30 u y no pasa su cima;
  - remontar 4 s sube 4,5–8,5 u y no pasa de 40 u;
  - Espacio cierra (cae a más de 3 u/s) y vuelve a abrir el planeo;
  - saltar con Espacio desde 3 u o más abre el planeo.
- `FunctionalAnatomyTest.cs` (§17.13): la bajada se mide desde los
  3 s, con el planeo ya asentado (al abrir las alas frena de una caída
  más rápida).
- **Fotos**: `--foto-vuelo <carpeta> --planeo` (la de la pradera junto a
  una térmica).

### 20.9.4 Portado de voladoras-pesadas (2026-12-23)

La rama `voladoras-pesadas` (wl-monturas, 2026-12-13, nunca juntada)
respondía al pedido del dueño del 13 («que vuelen alto como las aves…
las aves son más ágiles»). No se junta (iba 402 commits atrás): se llevó
a mano sobre obra-v3, sin pisar lo que vino después (hombros, cámara de
montura, paso fijo). La rama y wl-monturas quedan sin borrar.

| De 61528a68 | Dónde quedó |
|---|---|
| Despegue por carrera, pérdida a poca rapidez, empuje del aletazo | `FlightTuning.takeoffRun`, `stallSpeed`, `stallSink`, `flapThrust`, `flapReady` (etapa B) |
| Giro más abierto que el ave, arranque lento, aterrizaje corriendo | `MountTuning.forGenome` (etapa B); prueba: gira > 1,8 × el radio del ave más grande |
| Sin techo, como el ave | `MountTuning.flyCeiling` = null; prueba: pasan los 220 u |
| Alas de tres tramos (brazo 0,28, antebrazo 0,30, mano con primarias) de 1,45 × el largo del cuerpo; coberteras, secundarias y primarias con el tono de las marcas; plegadas, un haz angosto en el flanco bajo los pies del jinete; aleteo lento que sigue al empuje (`flapDrive`) | `CreatureBody.wingLayout`, `_writeFlierWings`, `CreatureMesh._flierWings`, solo para `SpeciesDef.fliesMounted` (las que vuelan con jinete); las demás aladas siguen con las alas de 2 articulaciones de obra-v3 |

- **No se portó**: el cuerpo de volador (pecho +15 %, anca −20 %, patas
  −25 %): cambia las proporciones de criaturas ya generadas y no se
  pidió. Tampoco «se quita el planeo»: §20.4 lo mantiene para las que
  planean. Las patas quietas en el aire (c19d5173) ya estaban en obra-v3
  (8492f655).
- **Pruebas** (`FlierWingsTest.cs`, 15 voladoras de 3 planetas):
  giro > 1,8 × el del ave más grande; envergadura ≥ 2,5 × el largo del
  cuerpo; plegadas, ningún punto del ala a menos del radio del muslo de
  las piernas del jinete.
- Falta verlas en el juego (fotos) y medir su costo (etapa D).

### 20.9.5 Etapa D: membrana y vela (2026-12-23)

- **Planeando, en el aire de verdad**: lo hace obra-v3 (§4.3.4, a4e8df21,
  d8828e7b y 8829e653, juntados en monturas/vuelo): el cuerpo sale al aire
  con `liftOff`, el lomo va bajo el jinete (`saddleRise`) y el jinete se
  endereza. Al juntar, «por el aire» vale para las que vuelan (§20.3) y
  las que planean; aleteando, la fuerza del batido sigue al empuje
  (`flapDrive`) y Espacio cierra las alas (`!wingsShut`).
- **Membrana** (`CreatureMesh._membrane`): piel del flanco (las vértebras
  entre hombros y cadera) a la mitad de la caña de cada pata, por las dos
  caras, del color del cuerpo hacia el vientre. Cada borde va pegado a su
  hueso: sigue a las patas sin despegarse. Planeando, las cuatro patas se
  abren al costado (0,65 × pata afuera) y la piel queda tensa. En las de
  pezuña la caña sigue la línea de la pata hacia el costado, no el pliegue
  de vuelo de §4.3.3 (`airCannonFront/Hind`): plegada hacia atrás con la
  pata abierta quedaba vertical sobre la pezuña, un poste en cada punta
  (visto en un dibujo de los huesos de frente, sin juego).
- **Vela de costillas** (`JointKind.sail`, una articulación por costado,
  después de las alas; `CreatureMesh._ribSail`): abanico de 5 costillas
  de media columna de largo, ±54°. Plegada, las costillas atrás pegadas
  al flanco y el abanico cerrado (12 % de ancho): una franja de color.
  Abierta (planeando), hacia afuera y algo arriba.
- `CreatureBody.partOpen` (0–1) abre una y otra en 0,2 s.
- **Pruebas** (`GlidePartsTest.cs`, las del aire de 3 semillas, 85):
  - a su rapidez de verdad (tope con impulso volando, picada planeando:
    hasta 18,7 u/s) ningún pie se aleja más de 1,5 × de lo de pie ni
    salta entre cuadros (lo de §4.3.3);
  - la membrana, en la piel dibujada, no se estira más del doble;
  - planeando, las de membrana abren las patas (+0,4 × pata);
  - la vela plegada va atrás y abierta, afuera;
  - la malla se arma cerca y lejos.
- **Costo medido en la CPU** (prueba suelta, JIT, las mismas monturas
  con y sin su parte, `PlanetCodex.unassigned`; 48 cuerpos, todas del
  aire, el peor caso): caminando +0,063 ms por cuadro, en el aire +0,027
  ms. La malla: +12–16 triángulos la membrana, +36 la vela, +48 las alas
  cortas (las de hoy, con plumas más) y +144–192 las alas de volador
  (~2 100 → ~2 300). Dentro de los ≤ 0,2 ms.
- **Fotos**: `--foto-vuelo <carpeta> --planeo --parte membrane|ribSail|
  shortWings`. **Falta**: verlas en el juego y el costo en el juego
  (release, la GPU).

### 20.9.6 Guion de fotos y medida de B, C y D (2026-12-24)

`--foto-vuelo <carpeta>` (`VueloPhoto`) hace el recorrido entero y
deja una tabla por tramo en `medidas.txt`:

- **Voladora**: quieta, galope y despegue a aletazos, aletea 10 s,
  planea 8 s sin teclas, frena 4 s con W, pica con S, aterriza, vuelve a
  despegar y **te bajas en el aire** a ~14 u (cámara fija de costado);
  ella baja sola hasta posarse. Fotos `01`–`09`.
- **Planeadora** (`--planeo --parte …`): quieta, lanzada a 25 u, planea
  a la térmica, gira 18 s en ella, frena con W, pica con S, cierra y abre
  las alas, remonta con Shift, aterriza, relanzada a 16 u y te bajas en
  el aire. Fotos `p01`–`p12`.
- `--especie <nombre|número>` (`_` por espacio) elige la montura, también
  del Códice clásico (Caballo alado, Grifo).
- `--parado --especie Itor` (§4.3.5): la compañera (también de los
  planetas 7, 42 y 1234) parada, andando detrás del jinete y otra vez
  parada, de costado a la altura de las rodillas. Fotos `r01`–`r04`.
- **Por tramo** (cada cuadro dibujado): cuadros, ms del cuadro (promedio
  y p95), ms de las criaturas y de la montura (`SubLaps`
  `criaturas:propias`) y la **silla**: cuánto sube y baja el asiento
  respecto de la base del jinete, su cabeceo (rango y giro máximo en °/s)
  y los cuadros recortados (el asiento queda a más de 0,6 × tamaño: el
  jinete se hunde o flota). «Sin montura» y «montada quieta» son la
  base para el antes/después en el juego.
- El guion de la PC (`guion_vuelo.ps1`, en la carpeta de notas
  `monturas_vuelo/`) corre Caballo alado, Grifo, la primera alada del
  planeta y una planeadora de membrana, a 60 y a 25 FPS
  (`--cuadro-lento 25`), una por vez, y junta todo en `resumen.md`.
- La planeadora busca una térmica con llano alrededor (±3 u hasta
  30 u): junto a un barranco se posaba en la pared.
- **Medido en el release (2026-12-24)**, Caballo alado, Grifo, Tuvuhur
  (alado del planeta) y Grozis (membrana), a 60 y a 25 FPS:
  - todas hacen el recorrido: despegan al primer aletazo a ~14 u/s,
    suben ~25 u en 10 s, planean a −0,3 u/s, W frena de 6 a 3 u/s, S
    llega al tope de la spec, aterrizan, te bajas en el aire y ella se
    posa sola en 1,4–5,7 s;
  - **aleteando el jinete no se hunde**: el asiento sube y baja 0,07–0,15
    u, sin recortes a 60 FPS; cabecea 6–10° (antes del arreglo de
    `airAmount`, ~27° y 218°/s);
  - la montura cuesta 0,05–0,25 ms por cuadro y todas las criaturas
    0,5–2 ms; a 60 FPS el cuadro va a 16,6–18 ms en el aire (igual que
    sin montura);
  - picando a 25 FPS el asiento se recortaba en 13–28 de ~50 cuadros, y
    la de membrana, al posarse o cerrar las alas cerca del suelo,
    cabeceaba ±35° (hasta 470°/s). Arreglados abajo.
- **Jinete separado picando (arreglo, 2026-12-24)**. Medido armando el
  cuadro como en el juego (`AirSeatTest.cs`: jinete a 120 Hz
  interpolado, controlador una vez por cuadro, cuerpo a 60 Hz
  interpolado): la silla quedaba a 0,42 u del jinete a 60 FPS y a 0,92 a
  25 (Caballo alado; se corre hasta 0,89). No es el resorte (con el doble
  de fuerza, igual): la silla va atrás de la cabeza en la cadena y se
  queda más atrás cuanto más rápido va, y a 25 FPS el controlador pide la
  velocidad con un cuadro de atraso. Por el aire nada ata al cuerpo al
  suelo, así que **el cuerpo dibujado va justo bajo el jinete dibujado**
  (`CreatureBody.seatFramesAt`, tope 1,5 × tamaño, que no muerde: corre
  0,4–1,1 u); al posarse, lo corrido se apaga en ~0,25 s
  (`fadeSeatFrames`). La física sigue igual.
- **Cabeceo al posarse (arreglo)**. `_levelInAir` lleva cada vértebra a
  la altura de la cabeza (el lomo a nivel en el aire), pero frenaba un
  60 % de su velocidad vertical en cada paso, también la que comparte
  todo el cuerpo al bajar: a −9,5 u/s (picada, alas cerradas) el lomo
  quedaba ~1 u sobre la cabeza, de nariz a −50…−69°, y al tocar se
  enderezaba de golpe. Ahora frena solo lo que se mueve distinto de la
  cabeza: cayendo, nariz abajo a lo más ~11°; al posarse, ≤ 125°/s
  (`AirLandPitchTest.cs`, 9 planeadoras de 3 planetas y 2
  voladoras; antes, hasta 496°/s). En el último cuadro antes de tocar la
  cabeza llega a su tope en el aire y da un golpe de ~10° (queda).
- **Rayas oscuras (resuelto: son el ala)**. En el juego, con los hilos
  de viento apagados (`02b`, `WindWispsRenderer.debugHidden`), la raya
  sigue: es el ala de plumas del otro lado vista de canto desde abajo,
  con el envés en sombra y las plumas del color de las marcas (oscuras en
  Tuvuhur). No es el viento. Si se quiere más clara, es decisión de arte
  (§17.13.1), no un arreglo.
- **Tanda del 2026-12-24 en el juego** (`tanda2/`): picando a 25 FPS,
  0 recortes de 52 (Tuvuhur) y de 55 (Caballo alado; antes 13–28 de ~50).
  Grozis no pasa del aire al suelo ni una vez ya posada (columna
  «aire↔suelo»), pero en el suelo cabeceaba −47…+42° a 430°/s: se posó en
  una ladera de 38–43° y **daba vueltas en el lugar**.
- **Columna atada al rumbo, montada en el suelo (arreglo)**. Medido por
  etapa del paso (Grozis, ladera de 20°, 40 cuadros): el frente
  (`_forward`) quedaba fijo, pero la columna giraba −109° en la cadena
  (`spine.step`: −77° en la restricción de distancia y doblez) y la silla
  se corría 0,48 u hacia adelante; luego el resorte del jinete empujaba
  la cabeza hacia atrás y la cadena se plegaba como un remolque en
  reversa (en Caballo alado, −1°). En tierra el primer tramo de la
  columna iba suelto: nada la ataba al rumbo, solo seguía a la cabeza.
  Grozis lo sufría más por su columna corta y gruesa (8 vértebras de
  0,18 u con radio 0,50; Unjen, la siguiente, derivaba 22–39°). No
  venía de mezclar el frente a nivel con la loma: el frente estaba bien.
  Ahora, montada en el suelo, el primer tramo sale hacia atrás del frente
  con el doblez de siempre (`_tieSpineToHeading`, el `useRootDir` que ya
  usaban las colas). En `RiddenSlopeTest.cs` (planeadoras de 3
  planetas y el Caballo alado; quieta y andando; llano, 20° y 40°; 60 y
  25 FPS), Grozis pasa de rumbo 177–180° a 7–13°, con cabeceo ≤ 39°/s y la
  silla a ≤ 0,08 u; las demás no cambian. (Halmai queda a 15–27°, igual
  que antes.)
  En el juego (`tanda3/`, Grozis posada en una ladera de 36–41°, 2,5 s
  quieta): cabeceo fijo 43,5…44,6° a 60 FPS y 57,6…58,2° a 25, a lo más
  9°/s (antes −47…+42° a 430°/s); 0 recortes.

### 20.11 Todas las aladas vuelan (2026-12-30, pedido del dueño)

«No tienen ninguna otra limitante.» Reemplaza lo que §20.3 a §20.5 dicen distinto:

- **Toda criatura de tierra con alas, membrana o vela vuela con jinete**; ya no hay
  aladas que solo planeen (`SpeciesDef.FliesMounted`).
- Contra el ave solo cambian la **subida**, el **giro** y el **aguante**: las de
  alas chicas suben más lento y se cansan antes.
- Volar no es caer: con las alas abiertas mantiene la altura mientras avance.

### 20.10 Preguntas al dueño (respondidas: sí a las 3, 2026-12-23)

1. ¿La primera que vuela, tarde (roquedal/cumbres) y la que planea,
   temprano (pradera)? Mi recomendación: sí, el ave sigue siendo la del
   comienzo.
2. ¿Remontar con Shift (sube un poco gastando estamina) le parece bien,
   o el planeo sube solo con térmicas?
3. ¿Se acepta que en partidas guardadas ~12 monturas ganen membrana,
   vela o alas (§20.6), sin cambiar nada más?

## 21. Nacidas de su lugar (etapa 1 aprobada por el dueño, 2027-01-01)

El dueño, con una imagen de un ciervo dorado: «algo así deberían de generarse las criaturas». Es
referencia de ánimo: ninguna forma se copia.

**Por qué funciona esa imagen:** el cuerpo es simple y fino, y una sola parte es enorme y manda en la
silueta: la cornamenta es un tronco vivo, con hongos que brillan, flores encima, musgo que cuelga y
una melena de hojas. Parece nacida de su bosque. Las nuestras tienen el cuerpo bien hecho, pero los
adornos son chicos y casi iguales en todos los biomas.

**La regla:** cada especie sale de tres decisiones, por semilla.

1. **Una parte protagonista**, hasta 1,5 veces el largo del cuerpo: cornamenta, lomo, cola, melena o
   caparazón. Solo una; el resto, limpio.
2. **De qué está hecha**: el material de su bioma. Bosque: tronco y musgo. Nieve: hielo y escarcha.
   Seco: piedra en capas y espinas. Costa: coral. Volcánico: roca con grietas encendidas. Cavernas:
   cristal.
3. **Qué le crece encima**: lo que crece ahí de verdad (hongos, flores, hojas, cristales), con los
   colores de ese mundo, en racimos y hacia la luz. Uno solo de esos elementos puede brillar.

- Lo que crece usa las mismas fórmulas que la vegetación (hojas, flores, hongos), fundido en la piel
  de §4.6.1. Hojas y tallos se mecen con el viento y con el paso.
- Los ojos y la cara no cambian (§4.6.2). Una parte grande no estorba al montar ni al choque: se
  prueba con la montura, la caja de golpe y las puertas.
- Presupuesto: nivel A, hasta 9 000 triángulos (hoy 7 000); los mismos FPS con ocho cerca.
- Un mundo ya empezado conserva sus especies y sus nombres; solo cambia cómo se ven.

**Etapas, cada una con fotos al lado de la imagen:** 1) el ciervo de musgo entero; 2) un animal por
bioma con las mismas reglas; 3) todo el Códice; 4) los titanes, si gusta.
- **Etapa 1, el ciervo de musgo** (2027-01-01, `CreatureGrowth.cs`, aprobado como molde de las demás): cornamenta de
  dos ramas madre con cinco ramas y su horqueta cada una, copa de hojas en cada punta, flores, hongos ámbar
  que brillan, musgo colgante en matas y melena de hojas. Pelaje liso y dorado, sin marcas, para que mande la
  cornamenta. De lejos, la misma silueta con menos ramas y hojas. Hojas y musgo
  se mecen en la placa (`u_leaf_sway`). Hasta 9 000 triángulos (`CreatureMesh.Budget`). Montado en primera
  persona, las astas enmarcan la vista y el centro queda libre. Falta medir ocho cerca.
- **Luz a través** (2027-01-01, de un video que mandó el dueño): orejas, alas, aletas y hojas de la melena
  se encienden con el sol detrás, igual que ya lo hacen el pasto, las copas y las crestas de las olas. Va en
  el mismo dibujo de la piel, con la cuenta que usa el pasto; se mide y solo queda si no baja los FPS. Lo
  mismo para telas (toldos, capas y, cuando haya barcos, velas).
