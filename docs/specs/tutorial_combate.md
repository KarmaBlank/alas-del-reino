# Circuito tutorial de combate

Estado: **Aprobado** (2026-12-07; pedido del dueño por el orquestador
de la fase 6, que lo aprueba en su nombre: «cuando se aparece… que
elija de primera y ya está… facilito»). Depende de
`combate.md` (§4, §17, §18) y de `guia.md` §2.

> **2026-12-31, dueño: «quita todos esos pasos 1, 2 y 3 de la derecha».** El
> claro, el armero y los muñecos siguen; **la tarjeta con los pasos ya no se
> muestra**. Lo que sigue sobre la tarjeta, sus textos y su contador queda como
> historia; por dentro el circuito aún cuenta los golpes.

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
  - Si ninguno es tan plano, el más plano en tierra: en el punto de inicio
    el jugador nacía dentro del armero (2026-12-30). Solo si todo es agua, el
    punto de inicio.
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
| **Muñeco de brazo** | a 3,5 u al frente (§2.1) | un muñeco con un brazo que barre lento, con ritmo fijo, y **la diana de frente en el centro del pecho** (§3) |

Desde 2026-12-15 la diana ya no es una pieza aparte (estaba a 5,5 u al
fondo, del otro lado del muñeco, y no se entendía dónde pegar): está en
el pecho del muñeco de brazo. El punto del fondo queda solo para la
línea de tiro que se despeja (desde ahí el arco tira a ≥ 8 u).

- **Presupuesto**: todo junto ≤ 12 draws y < 0,3 ms por cuadro. Se
  dibuja solo a menos de 60 u. Las piezas no se rompen ni se recogen.
  Cada pieza es **una sola malla** con colores por vértice
  (`PracticePropMeshes`): muñecos 1 y 2, muñeco de brazo (cuerpo y
  brazo, que se mueve), diana y armero = **6 draws**; con el estandarte,
  **9** (antes 31: cada tabla, saco y anillo era su draw).

### 2.1 Encontrar el claro (prueba del dueño, 2026-12-07)

> **2026-12-28, dueño: «Sí, quítalos».** El juego no marca nada: se quitó
> el rombo ◇ con nombre y metros (armero y muñecos) y el del minimapa. El
> claro se encuentra por su estandarte y por el toldo del armero, y la
> tarjeta dice qué hacer en cada paso. Lo que sigue sobre marcas
> (`PracticeMarks`, `goals`, `radarBlips`) queda solo como historia.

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

- **El muñeco de brazo se distingue** (§3): brazo rojo y, desde
  2026-12-15, la diana en el pecho. Las marcas de la diana van sobre él:
  «Muñeco de paja · …» para pegar en cuerpo a cuerpo; «Diana · 3
  aciertos», «Diana · carga a tope», «Diana · pega y esquiva cuando
  brille», «Diana · desde 8 u», «Diana · hechizos cargados · clic
  derecho Barrera» y «Brazo · clic derecho bloquea».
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

El que te enseña a esquivar y a defenderte. Es un `TrainingDummy` con un
brazo y la diana en el pecho.

**Dueño, 2026-12-15** (0.5.4): «la diana está en otro lado del muñeco»
y el brazo «se mueve medio raro»; terminaba corriendo hacia el brazo
para esquivar. Pidió: «pego a la diana en el centro y esquivo. Y ya
está». Desde entonces:

- **La diana, en el centro del pecho y de frente**: discos crema, rojo,
  crema y centro rojo, de 0,18 u de radio (más ancha que el saco), a la
  altura del saco (0,36 u). Todo golpe al muñeco de brazo (de espada,
  flecha o hechizo) cuenta como golpe a la diana.
- **Un golpe lento y legible**, con ritmo fijo (un golpe cada **3 s**):
  1. **Quieto**: el brazo **cuelga** al costado, sin moverse (antes se
     mecía de lado y se leía raro).
  2. **Aviso, 0,6 s**: el brazo se **alza** por el costado en 0,15 s,
     se queda arriba **temblando** y **brilla** en ámbar a lo largo.
  3. **Barrido, 0,35 s**: de su derecha, por el frente, a su izquierda,
     a la altura del hombro. **Pega a la mitad**, en un arco de 90° al
     frente con 1,6 u de alcance.
- **Se esquiva con la esquiva normal, hacia cualquier lado**: cualquier
  esquiva que empieza **durante el aviso** o en la primera mitad del
  barrido lo esquiva (`ArmDummy.noteDodge`), aunque te hayas salido del
  alcance. Sale «¡Esquivado!».
- **Si te pega no pasa nada grave**: la vida no baja; cuesta 8 de
  estamina (antes 18) y un empujón suave. Solo hay que repetir; no se
  pierde lo que ya contaste.
- El bloqueo, el parry y la Barrera funcionan igual que en una pelea.
- Solo ataca si estás a menos de 3 u y de frente. Si te alejas, se
  queda quieto.
- **Se ve distinto** de los otros muñecos: el brazo es un listón
  **rojo** de 0,55 u y la diana en el pecho.

## 4. Pasos

La tarjeta es la de la guía (`guia.md` §1): un paso a la vez, «Combate
2 de 6», y avanza sola. Los ids se guardan, no los números.

| # | id | Paso | Se cumple cuando |
|---|---|---|---|
| 1 | `t_elegir` | Elige tu estilo en el armero (E) | tienes uno de los 4 juegos de armas en la barra |
| 2 | `t_atacar` | Pégale al muñeco (clic, clic, clic: el combo) | 3 golpes al muñeco; con arco o bastón, 3 aciertos a la diana |
| 3 | `t_fuerte` | Golpe fuerte (mantén clic y suelta) | 1 fuerte con carga ≥ 50 % que toca; arco: 1 flecha a tope; bastón: 1 hechizo cargado |
| 4 | `t_esquivar` | Pega 3 veces a la diana · esquiva el brazo cuando brille | 3 golpes a la diana del pecho (cualquier estilo) y 1 esquiva que evita el brazo |
| 5 | `t_defender` | Defiéndete del muñeco de brazo (según tu estilo, abajo) | lo de tu estilo |

**El contador siempre a la vista** (2026-12-15): debajo del título de
la tarjeta, en azul y aunque la tarjeta esté plegada
(`CombatCourse.progress`): «Golpes 1/3», «Diana 2/3 · Esquiva 0/1»,
«Bloqueos 1/2 · Parry 0/1», «Aciertos desde 8 u 1/3», «Hechizos 1/2 ·
Barrera 0/1». Cada cosa que cuenta refresca la tarjeta, aunque el paso
no avance.

**Los textos, para entenderse sin leer la spec** (2026-12-15):

| Paso | Título | Texto |
|---|---|---|
| 1 | Elige tu estilo | Este es el claro de práctica. En el armero hay cuatro estilos: toma uno, los otros se fabrican después. |
| 2 | Pégale al muñeco · Acierta a la diana | Tres golpes a un muñeco de paja: clic, clic, clic es el combo. · La diana está en el pecho del muñeco del brazo rojo. Acierta tres veces. |
| 3 | Golpe fuerte · Tiro a tope · Hechizo cargado | Mantén el clic para cargar, suéltalo y dale a un muñeco de paja. · Tensa del todo antes de soltar y acierta a la diana. |
| 4 | Pega 3 veces a la diana · esquiva el brazo cuando brille | La diana está en el pecho del muñeco del brazo rojo. Cuando el brazo se alza y brilla, esquiva hacia cualquier lado. Si te pega, no pasa nada: vuelve a intentarlo. |
| 5 | Bloquea el brazo · Dispara de lejos · Defiéndete con la Barrera | Frente al muñeco del brazo rojo: cuando brille, mantén clic derecho para bloquear (2 veces). Un parry: clic derecho justo cuando el brazo baja. · El arco no bloquea: aléjate al menos 8 u y acierta tres veces a su diana. · Dos hechizos cargados a la diana; cuando el brazo brille, la Barrera. |
| 6 | Mira tus barras | Abajo: tu vida, tu estamina y tu maná. Se recuperan solas. |
| 6 | `t_barras` | Mira tus barras: vida, estamina (y maná) | 4 s con las barras resaltadas, después de los otros |

**Defenderte, según tu estilo** (paso 5):

- **Espada y escudo, o mandoble**: 2 bloqueos (clic derecho) y 1 parry
  (clic derecho justo antes del golpe) contra el brazo.
- **Arco**: 3 aciertos a la diana desde ≥ 8 u. El arco no bloquea
  (§18.3); la esquiva del brazo ya la hizo en el paso 4.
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

- **Desde el 2026-12-28 no es un paso de la guía** (`guia.md` §2.2): el
  circuito aparece al acercarte al armero (< 9 u), se esconde al alejarte
  y sigue donde iba cuando vuelves. No frena los tres pasos del inicio.
- La primera arma que consigues sale con su aviso y recuerda el claro.
- F2 durante el circuito lo da por saltado, y lo dice: «Circuito saltado
  · el claro sigue ahí». Ya no oculta la guía.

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

- `src/Features/Guide/Domain/CombatCourse.cs`: los subpasos, el
  avance y las reglas de elegir y cambiar el arma. Dart puro, con tests.
- `src/Features/Guide/Domain/PracticeClearing.cs`: dónde va el claro
  según la semilla y el terreno (el suelo y el agua entran como
  funciones). Dart puro.
- `src/Features/Guide/Data/PracticeSite.cs`: el claro del planeta y
  lo que despeja la escenografía (`scenery/domain/SceneryKeepout.cs`).
- `src/Features/Combat/Domain/ArmDummy.cs`: el brazo con ritmo
  (el mismo compás de §18.10).
- `src/Features/Guide/Presentation/PracticeController.cs`: pone las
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
