# Circuito tutorial de combate

Estado: **Borrador** (pedido del dueño por el orquestador de la fase 6,
2026-12-07; lo aprueba el orquestador en su nombre). Depende de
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
  - Sirve el primero en tierra firme (no agua) con pendiente < 15° en
    un radio de 6 u.
  - Si ninguno sirve, se usa el punto de inicio (siempre hay suelo ahí).
- **Despejado**: la escenografía no pone árboles, arbustos ni piedras a
  menos de 6 u de su centro. Se usa una exclusión por círculo, como la
  de las bases (`construccion.md`). Si la escenografía no tiene ese
  gancho, se agrega en `scenery/` con su test.
- **En `--prueba`**: el claro aparece a 4 u al costado de la fogata del
  kit (`guia.md` §6), en vez de buscarlo.
- **Qué hay**, mirando desde el centro hacia el inicio:

| Pieza | Dónde | Qué es |
|---|---|---|
| **Armero** | al centro, de cara al inicio | un estante de madera con los **4 estilos** colgados: espada y escudo, mandoble, arco (con 20 flechas) y bastón |
| **Muñeco 1 y 2** | a 3 u a cada lado del armero | el muñeco de práctica (`TrainingDummy`, §18.5): muestra el daño, se mece |
| **Muñeco de brazo** | a 4 u al frente | un muñeco con un brazo que barre lento, con ritmo fijo (§3) |
| **Diana** | a 12 u al fondo | un blanco redondo para el arco y los hechizos; marca dónde pegó |

- **Presupuesto**: todo junto ≤ 12 draws y < 0,3 ms por cuadro. Se
  dibuja solo a menos de 60 u. Las piezas no se rompen ni se recogen.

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
- **Elegir uno** te da ese juego de armas en la barra. El arco trae 20
  flechas; el bastón, sus hechizos activos de §17.8.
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
  según la semilla y el terreno (por `FlightWorld`). Dart puro.
- `lib/features/combat/domain/training_dummy.dart`: el brazo con ritmo
  (reusa el compás de §18.10).
- `lib/features/guide/presentation/`: el armero (la tira de 4), las
  piezas en la escena y la tarjeta.

## 9. Pruebas

- **El claro**:
  - la misma semilla da el mismo lugar;
  - siempre en tierra, entre 12 y 24 u, o en el inicio;
  - nada de escenografía a menos de 6 u.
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

## 10. Preguntas para aprobar

1. **¿Se empieza sin arma?** La partida nueva hoy no trae arma (solo
   `--prueba` trae el kit). El circuito sería la forma de tener la
   primera. Si el dueño prefiere empezar con la espada de madera, el
   armero da el **segundo** estilo en vez del primero.
2. **¿El circuito va antes del santuario?** Propongo que sea el paso 2
   (lo primero después de caminar), porque la montura de cerca del
   inicio se doma rendida tras una pelea.
3. **¿El muñeco de brazo de verdad no hace daño?** Propongo que solo
   gaste estamina, para que se pueda practicar sin miedo.
