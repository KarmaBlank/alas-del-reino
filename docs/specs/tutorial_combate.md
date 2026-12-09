# Circuito tutorial de combate

Estado: **Aprobado** (2026-12-07; pedido del dueño por el orquestador
de la fase 6, que lo aprueba en su nombre: «cuando se aparece… que
elija de primera y ya está… facilito»). Depende de
`combate.md` (§4, §17, §18) y de `guia.md` §2.

## 1. Qué resuelve

Hoy nadie te enseña a pelear: la guía (`guia.md`) solo dice las teclas.
El combate v2 tiene combo, fuerte, esquiva, bloqueo, parry, arco y
hechizos, y cada estilo se defiende distinto. El circuito enseña lo
básico **en 2 a 3 minutos**, con algo a qué pegarle y algo que te ataca
despacio, y te deja **elegir tu primer estilo**.

- **No bloquea nada**: puedes irte cuando quieras. La tarjeta sigue
  hasta que lo termines o lo saltes.
- **F2 lo salta** (igual que oculta la guía).
- Se aprende **haciendo**, como la guía: cada paso avanza solo cuando el
  juego ve que lo hiciste.

## 2. El claro de práctica

- **Dónde**: un claro cerca del inicio, **determinista por la semilla**
  del planeta (`PlanetConfig.seed`). Mismo lugar en todas las PCs, sin
  guardar nada del mundo.
  - Se buscan candidatos en anillos de 12 a 24 u del punto de inicio. El
    ángulo de partida sale del hash de la semilla.
  - Sirve, en tierra firme (no agua), con pendiente < 15° en un radio
    de 6 u, el más plano (§2.1) **a la vista desde el inicio**: ninguna loma tapa
    la línea de los ojos (0,45 u sobre el suelo) al armero
    (`PracticeClearing.inSight`). Si ninguno está a la vista, el primero
    en tierra y plano.
  - Si ninguno sirve, se usa el punto de inicio (siempre hay suelo ahí).
- **Despejado**: la escenografía no pone árboles, arbustos ni piedras
  en el claro ni en la línea de tiro: una cápsula de **6 u** de radio
  del muñeco de brazo a la diana (`SceneryKeepout`, en
  `scenery/domain/`). El claro sale solo del terreno y la semilla
  (`PracticeSite`), así que cada isolate de la escenografía lo calcula
  igual y no hace falta guardar nada.
  - Se probó elegir un lugar que ya estuviera vacío: en un pinar cerrado
    (semilla 7) no hay ninguno a 12–24 u, por eso se despeja.
- **En `--prueba`**: el mismo claro (queda a 12–24 u del inicio).
- **Qué hay**, mirando desde el centro hacia el inicio:

| Pieza | Dónde | Qué es |
|---|---|---|
| **Armero** | al centro, de cara al inicio | un puesto con **toldo a rayas rojas y crema** (1,56 × 0,62 u, a 1 u) y un **estante a la altura del pecho** (0,33 u, paño azul) con los **4 estilos de pie**: espada y escudo, mandoble, arco (con 20 flechas) y bastón con orbe |
| **Muñeco 1 y 2** | a 2,5 u a cada lado del armero (§2.1) | el muñeco de práctica (`TrainingDummy`, §18.5): muestra el daño, se mece |
| **Muñeco de brazo** | a 3,5 u al frente (§2.1) | un muñeco con un brazo que barre lento, con ritmo fijo (§3) |
| **Diana** | a 5,5 u al fondo (§2.1) | un blanco redondo para el arco y los hechizos; marca dónde pegó |

- **Presupuesto**: todo junto ≤ 12 draws y < 0,3 ms por cuadro. Se
  dibuja solo a menos de 60 u. Las piezas no se rompen ni se recogen.
  Cada pieza es **una sola malla** con colores por vértice
  (`PracticePropMeshes`): muñecos 1 y 2, muñeco de brazo (cuerpo y
  brazo, que se mueve), diana y armero = **6 draws**; con el estandarte,
  **9** (antes 31: cada tabla, saco y anillo era su draw).

### 2.1 Encontrar el claro (prueba del dueño, 2026-12-07)

El dueño dio una vuelta completa desde el inicio y no vio el claro:
«cerca del inicio» no basta para un jugador nuevo.

- **Marca en la brújula** (el radar de arriba): mientras dura el
  circuito, un **rombo naranja ⟡ «Claro de práctica»**, junto al
  santuario. Lejos va al borde con su distancia, como los santuarios
  (`PracticeController.radarBlips`, id −2).
- **Estandarte visible de lejos**: a la izquierda del armero, un poste
  de **3,2 u** con un **banderín naranja** (0,9 × 0,5 u) que ondea y una
  **luz suave** arriba que late. Se ve hasta **400 u**. 3 draws más (el
  resto del claro sigue a 60 u).
- **La tarjeta** dice: «Sigue la marca ⟡ en la brújula hasta el claro
  de práctica (su estandarte se ve de lejos)».

**Segunda prueba** (el dueño llegó al estandarte, pero el claro estaba
en una ladera, las piezas desparramadas y perdió de vista el armero; E
no avisaba nada y la brújula, de cerca, no guía):

- **Plano**: de los candidatos se toma **el más plano** a la vista (la
  pendiente más fuerte en 8 direcciones, a 3 y a 6 u), no el primero
  que sirve; a igual pendiente (por grado), el primero. No se allana el
  terreno: el claro sale del terreno natural, igual en todas las PCs.
- **Compacto**: todo a **≤ 6 u** del armero y del estandarte: muñecos a
  2,5 u a cada lado, el de brazo a 3,5 u al frente, la diana a 5,5 u
  al fondo.
- **El armero avisa desde 3 u**: «E Elegir estilo» (antes 1,6 u).
- **Mientras toca elegir estilo**, una marca en pantalla sobre el
  armero: «⟡ Armero · E elegir estilo» (se ve a < 60 u, más tenue
  lejos). Adentro del claro la brújula ya no guía; esta marca sí.

**Tercera prueba** (517606a: elegir no dejaba el arma a mano y, en los
subpasos 2–6, uno se perdía; el muñeco de brazo no se encontraba):

- **Una marca por subpaso**, como la del armero, sobre la pieza que
  toca (`PracticeController.goals`; el ⟡ de esta tabla ahora es el
  rombo dorado de la cuarta prueba):

  | Subpaso | Cuerpo a cuerpo | Arco o bastón |
  |---|---|---|
  | Elegir | «⟡ Armero · E elegir estilo» | igual |
  | Atacar | «⟡ Muñeco · clic, clic, clic» (el más cercano) | «⟡ Diana · 3 aciertos» |
  | Fuerte | «⟡ Muñeco · mantén clic y suelta» | «⟡ Diana · carga a tope» |
  | Esquivar | «⟡ Muñeco de brazo · Ctrl esquiva» | igual |
  | Defenderte | «⟡ Muñeco de brazo · clic derecho bloquea» | arco: diana «desde 8 u» y brazo «Ctrl esquiva»; bastón: diana «2 hechizos cargados» y brazo «clic derecho Barrera» |
  | Barras | sin marca | sin marca |

- **El muñeco de brazo se distingue** (§3): brazo y banda rojos, y en
  reposo mece el brazo despacio.
- **Elegir deja el arma en la barra y en la mano** (§5).
- El claro sigue saliendo del terreno natural (no se allana): en un
  inicio de lomas, el más plano a la vista puede tener algo de
  pendiente (hasta 15°).

**Cuarta prueba** (e2e9469: el orquestador no vio la marca sobre el
armero; de cerca el punto de la brújula queda en el centro; el armero
no se distinguía ni desde arriba):

- **La marca ◇ siempre a la vista** (`PracticeMarks`): un **rombo
  dorado** de ~30 px con borde, dibujado (no una letra: el «⟡» podía
  no estar en la fuente) y, debajo, el nombre y **los metros que
  faltan** (enteros bajo 100 m, de a 10 m hasta 1 km y después en km:
  «1,6 km», «162 km»; 1 u = 8,5 m). Sin límite de distancia
  (antes < 60 u y texto chico y tenue). Fuera de cuadro o detrás queda
  **en el borde, del lado donde está, con una flecha**. Nunca baja a la
  zona de la barra y el equipo (abajo): queda arriba de ellos, sin
  tapar los números de la barra (2026-12-08). Flota sobre el
  toldo del armero (1,35 u), la cabeza del muñeco (0,95 u) o el disco
  de la diana (1 u). Sobre el armero dura **hasta que eliges estilo**.
- **Un armero que se lee**: toldo a rayas rojas y crema que se ve desde
  arriba y de lejos, estante al pecho con paño azul y los 4 estilos de
  pie y grandes (espada y escudo, mandoble, arco curvo con cuerda,
  bastón con orbe azul). Sigue en **1 draw**. El estandarte se corre a
  1,05 u a la izquierda para no chocar con el toldo.
- **El viajero nuevo aparece mirando al claro** (`WorldGame.spawnLookAt`):
  sin fogata ni cama y mientras el circuito no terminó, el viajero mira
  al armero (antes, de lado al sol).

## 3. El muñeco de brazo

El que te enseña a defenderte. Es un `TrainingDummy` con un brazo.

- **Ritmo fijo**, como la salvaje de ritmo F8 (§18.10): un barrido
  frontal cada **3 s**.
  - La preparación dura **1 s**: el brazo se alza y brilla en ámbar, como
    la mordida.
  - El brazo pega en un arco de 90° al frente, con 1,6 u de alcance.
- **No hace daño de vida**. Te pega como una salvaje de nivel 1, con su
  estamina, su empuje y su sacudida, pero la vida no baja. El
  bloqueo, el parry, la Barrera y la esquiva funcionan igual que en una
  pelea.
- Solo ataca si estás a menos de 3 u y de frente. Si te alejas, se
  queda quieto.
- **Se ve distinto** de los otros muñecos (§2.1, tercera prueba): el
  brazo es un listón **rojo** de 0,55 u y lleva una **banda roja** en el
  saco. Quieto, **mece el brazo** de lado (±0,5 rad, despacio), para que
  se lea de lejos como el que barre.

## 4. Pasos

La tarjeta es la de la guía (`guia.md` §1): un paso a la vez, «Combate
2 de 6», y avanza sola. Los ids se guardan, no los números.

| # | id | Paso | Se cumple cuando |
|---|---|---|---|
| 1 | `t_elegir` | Elige tu estilo en el armero (E) | tienes uno de los 4 juegos de armas en la barra |
| 2 | `t_atacar` | Pégale al muñeco (clic, clic, clic: el combo) | 3 golpes al muñeco; con arco o bastón, 3 aciertos a la diana |
| 3 | `t_fuerte` | Golpe fuerte (mantén clic y suelta) | 1 fuerte con carga ≥ 50 % que toca; arco: 1 flecha a tope; bastón: 1 hechizo cargado |
| 4 | `t_esquivar` | Esquiva (Ctrl) | 2 esquivas, o 1 que evita el brazo |
| 5 | `t_defender` | Defiéndete del muñeco de brazo (según tu estilo, abajo) | lo de tu estilo |
| 6 | `t_barras` | Mira tus barras: vida, estamina (y maná) | 4 s con las barras resaltadas, después de los otros |

**Defenderte, según tu estilo** (paso 5):

- **Espada y escudo, o mandoble**: 2 bloqueos (clic derecho) y 1 parry
  (clic derecho justo antes del golpe) contra el brazo.
- **Arco**: 3 aciertos a la diana desde ≥ 8 u, y esquivar el brazo una
  vez. El arco no bloquea (§18.3).
- **Bastón**: 2 hechizos cargados a la diana y levantar la Barrera (clic
  derecho) contra el brazo una vez.

**Tiempo**: el circuito entero dura 2 a 3 minutos. Un test del dominio
lo recorre con entradas simuladas y mide que no pase de 3 minutos.

Al terminar dice «¡Listo para pelear! Los otros estilos se fabrican en
la mesa (§17.2)» durante 6 s y se esconde.

## 5. Elegir el arma

- **E en el armero** abre una tira con los 4 estilos. Cada uno muestra
  su ícono y una línea: «defensa firme», «golpes anchos y lentos»,
  «de lejos, sin bloqueo», «hechizos con maná».
- **Elegir uno** te da ese juego de armas **en la barra y en la mano**,
  listo para el subpaso 2. Si la barra está llena, toma el lugar de
  otra arma de pelea (la espada del kit de `--prueba`); si no hay
  ninguna, el de lo que llevabas en la mano, que va a la mochila
  (`Inventory.bringToBar`). El arco trae 20 flechas; el bastón, sus
  hechizos activos de §17.8.
- **Los otros estilos se consiguen jugando**, con sus recetas
  (`combate.md` §6.3, §17.2). El armero no los vuelve a dar.
- **Cambiar una vez**: mientras el circuito no esté terminado, puedes
  devolver tu arma en el armero y elegir otra. Después de terminarlo,
  una sola vez más.
- **Guardado viejo** (de antes del circuito): la primera vez que pasas
  por el armero puedes elegir un estilo aunque ya tengas armas, y
  **cambiarlo una vez**. El circuito se ofrece, pero no se fuerza: si
  la guía ya estaba terminada, la tarjeta dice «Hay un claro de
  práctica cerca del inicio» y nada más.
- **Coop**: cada jugador elige su arma; **el armero nunca se agota**.
  Lo que eligió cada uno se guarda en el jugador, no en el mundo. Los
  muñecos y la diana son de cada PC: tus golpes no los ve el otro, y
  así no hay nada que sincronizar.

## 6. Cómo encaja en la guía (`guia.md` §2)

- El circuito es **el paso 2 de la guía** (`combate`), justo después de
  `camina`. La tarjeta muestra los subpasos de §4 en su lugar y, al
  terminar o saltar, sigue con `santuario`.
- Se marca hecho si terminaste los 6 subpasos, si lo saltaste con F2, o
  si es un guardado viejo con la guía terminada.
- F2 sigue ocultando la tarjeta. Durante el circuito, F2 además lo da
  por saltado, y lo dice: «Circuito saltado · el claro sigue ahí».

## 7. Estado y guardado

- **En el jugador** (`guia.json`, `guia.md` §3):
  - `combate`: el subpaso actual (id), o «hecho» o «saltado»;
  - `arma`: el estilo elegido;
  - `cambio`: si ya usó el cambio.
- **El mundo no guarda nada**: el claro sale de la semilla, y los
  muñecos y la diana no cambian.
- **Coop**: solo se comparte la semilla, como siempre. No hay mensajes
  nuevos.

## 8. Código (propuesto)

- `lib/features/guide/domain/combat_course.dart`: los subpasos, el
  avance y las reglas de elegir y cambiar el arma. Dart puro, con tests.
- `lib/features/guide/domain/practice_clearing.dart`: dónde va el claro
  según la semilla y el terreno (el suelo y el agua entran como
  funciones). Dart puro.
- `lib/features/guide/data/practice_site.dart`: el claro del planeta y
  lo que despeja la escenografía (`scenery/domain/scenery_keepout.dart`).
- `lib/features/combat/domain/arm_dummy.dart`: el brazo con ritmo
  (el mismo compás de §18.10).
- `lib/features/guide/presentation/practice_controller.dart`: pone las
  piezas, el armero (E, la tira de 4) y le pasa al circuito lo que pasa
  en el combate. Las piezas se dibujan en `FightZoneView`; los golpes
  y el brazo los atiende `CombatController`.

## 9. Pruebas

- **El claro**:
  - la misma semilla da el mismo lugar;
  - siempre en tierra, entre 12 y 24 u, o en el inicio;
  - la escenografía no pone nada en el claro ni en la línea de tiro.
- **Los subpasos**:
  - avanzan con los hechos de su estilo y no con los de otro;
  - un recorrido simulado de cada estilo termina en ≤ 3 min;
  - F2 lo salta;
  - un guardado viejo se migra.
- **El arma**:
  - se elige una sola vez y se cambia una sola vez;
  - con dos jugadores, cada uno tiene la suya y el armero no se agota.
- **El brazo**:
  - pega cada 3 s exactos;
  - no baja la vida;
  - bloquear, el parry, la Barrera y esquivar dan su resultado.

## 10. Decisiones (al aprobar, 2026-12-07)

1. **Se empieza sin arma**: el armero da la primera.
2. **El circuito es el paso 2 de la guía**: justo después de caminar y
   antes del santuario.
3. **El muñeco de brazo no quita vida**: solo estamina.
