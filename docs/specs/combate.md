# Spec: Combate por fases en zona y su coop (fases 6 y 7)

Estado: **Aprobado** (2026-12-06, «con las recomendaciones», por la
orden del dueño de seguir: «sigue»). **Implementado en `main`**, falta
probarlo jugando y medir los 60 FPS en release.

Paraguas: `loop_criaturas.md` §6, §9.6, §14.1, §15 y §19 (fases 6 y 7).
Criaturas: `criaturas.md`. Fase 3 (mesa de trabajo, objetos):
`recursos.md`. Si algo choca, manda este spec para las fases 6 y 7 y se
corrige el paraguas en el mismo cambio.

La regla se porta de **Ecos del Tiempo** (`echos-release`, solo lectura:
`docs/specs/turn_modes.md` §3 y §3.0, `battle_engine.dart`,
`session_engine.dart`, `combo_balance.md` §5, `elemental_reactions.md`).
Se porta **la regla**, no el código: aquí todo es mucho más chico.

Código nuevo: `lib/features/combat/{domain,presentation}`. El resto del
juego solo se toca con enganches chicos.

| Archivo | Qué tiene |
|---|---|
| `domain/fight_zone.dart` | Forma, radio, dentro/fuera, separación entre zonas, fundido |
| `domain/elements.dart` | Afinidades, estados y reacciones (portadas de Ecos) |
| `domain/techniques.dart` | Catálogo de técnicas y cuáles sabe cada criatura por nivel |
| `domain/combatant.dart` | Stats de pelea de una criatura, Pulso, quiebre, estados |
| `domain/phase_battle.dart` | La regla «Por fases» (rondas, comandos, unirse, salir, fin) |
| `domain/battle_clock.dart` | El reloj del anfitrión: pausa de planificación, 30 s, esperas, cola por orden de llegada, marcas sobre el jugador |
| `domain/night_stalker.dart` | Nocturnas que atacan al jugador sin compañera (tiempo real) |
| `domain/wild_strike.dart` | El tajo que abre la emboscada: advierte, carga, anticipa y conecta o no (§2.1) |
| `domain/combat_net.dart` | Mensajes de la sala (zonas, batalla, comandos, criaturas) |
| `domain/combat_items.dart` | Espada, arco, flechas y escama, con sus recetas de mesa |
| `presentation/combat_controller.dart` | Lo conecta al juego: abrir zonas, mover cuerpos, teclas, sala |
| `presentation/fight_zone_view.dart` | Pared de luz, marcas en el suelo y efectos (≤ 6 draws) |
| `presentation/combat_hud.dart` | Línea de tiempo, técnicas, Pulso y barras (widgets Flutter) |

---

## 1. Decisiones tomadas (las recomendaciones)

1. **Se porta Ecos tal cual** en la regla «Por fases», el **Pulso**, la
   **barra de quiebre** y las **reacciones** (pregunta 2 de §20 del
   paraguas, ya aprobada). Los números son los de Ecos salvo donde se
   dice.
2. **Los elementos de las criaturas** (7) ocupan los papeles de los de
   Ecos (§5): así las reacciones probadas se conservan.
3. **El jugador no pelea con sus manos**: en su turno manda a su
   compañera o montura (técnica, cambiar, defender, terminar) o dispara
   el arco (distrae). La espada solo **ahuyenta** nocturnas fuera de la
   zona (pregunta 4 del paraguas).
4. **Desafiar** es **clic derecho mirando** a una salvaje a < 25 u con
   la compañera fuera (o montado en una). Es siempre **primer golpe**: tu
   compañera llega primero.
5. **«Si yo pego, empiezo yo; si ella me pega, empieza ella, con un
   tajo»** (dueño, 2026-12-06). La territorial asustada **advierte** y,
   si sigues cerca, **carga y lanza un tajo**: la zona se abre en
   **emboscada solo si el tajo conecta** contigo o tu montura (§2.1).
   Pasar de largo, alejarte, esquivar o volar por encima nunca abre
   pelea. Hace falta compañera fuera o venir montado (criatura o ave,
   que pelea con sus técnicas de viento); sin ninguna, sigue como antes:
   amaga y se aparta.
6. **Nadie muere**: aguante 0 = cansada (se sienta). La salvaje queda en
   **calma** 30 s (la ventana de doma de `criaturas.md` §6).
7. **Sin trampas de precisión** en coop: la esquiva la decide la PC del
   que esquiva y el anfitrión la acepta (paraguas §15).
8. **Lo más simple donde había dudas** (anotado en §12).

## 2. Cuándo empieza (paraguas §6.1)

| Cómo | Iniciativa | Quién entra |
|---|---|---|
| Clic derecho mirando a una salvaje (< 25 u, con compañera fuera o montado en una criatura o en el ave) | **Primer golpe**: se salta la fase enemiga de la ronda 1 | Ella y su manada a < 15 u |
| Territorial asustada que **te conecta un tajo** (§2.1) y tienes con qué pelear | **Emboscada**: empieza la fase enemiga, la más rápida primero | Ella y su manada a < 15 u |
| Nocturna territorial que te busca (de noche, §9) y **te conecta un tajo**, con compañera | **Emboscada** | Ella sola |

- Después de abierta, **no entra ninguna salvaje más**.
- **Sin compañera ni montura**: la territorial te espanta (rugido y
  empujón suave, como hoy) y basta con alejarte. Nunca hay pelea contra
  el jugador solo. La nocturna sí te ataca en tiempo real (§9).
- Una salvaje en calma, dormida o domada no se puede desafiar.
- **Nunca por cercanía**: estar cerca, pasar corriendo o volar bajo no
  abre una zona; solo un golpe (el tuyo o el de ella).
- **En `--medir` las peleas van apagadas**: la territorial no advierte
  (sigue a lo suyo), no hay nocturnas que busquen, ni tajos ni zonas.
  Así el vuelo fijo mide siempre lo mismo.

### 2.1 El tajo de la territorial (`WildStrike`)

Dart puro (`domain/wild_strike.dart`); el controlador le pasa
posiciones y mueve el cuerpo con lo que pide. Una por criatura, **como
mucho 2 a la vez** (sumando nocturnas, §9).

| Fase | Qué hace | Cuánto | Sale |
|---|---|---|---|
| **Advierte** | Se planta mirándote, gruñe y **amaga** (avanza 1,5 u y se queda) | 3 s | Te alejas a **> 12 u** → se calma (nada). Al terminar: si estás a **≤ 8 u** (distancia de carga) y **a su altura** → carga; si no, se aparta como antes |
| **Carga** | Corre hacia ti a su rapidez de carrera | hasta 4 s | Llega a su **alcance** → anticipa. Te alejas a **> 16 u** o se acaba el tiempo → se rinde (nada) |
| **Anticipa** | Se frena, retrocede 0,3 u y se agacha; marca en el suelo donde estabas (radio 1,6) | **0,7 s** | → tajo |
| **Tajo** | Se lanza hacia la marca a 8 u/s (embestida procedural, como en la zona) | 0,3 s | Al final se decide si conecta |
| **Se repone** | Se aparta despacio | 1,5 s | Termina (la territorial vuelve a lo suyo y se aparta) |

- **Alcance** horizontal: **1,6 + 0,6 × tamaño** u desde su centro.
- **Altura del tajo**: **1,2 + 0,8 × tamaño** u sobre el suelo. Si
  vuelas (o tu ave vuela) **más alto**, ella **solo gruñe**: no carga y
  el tajo no te alcanza.
- **Conecta** si al final del tajo estás a ≤ **1,6 + tu radio** de la
  marca (en el plano del suelo), a su altura y **sin esquivar** (Ctrl, a
  pie o montado). Tu radio: 0,3 a pie, 0,5 × tamaño montado en una
  criatura, 0,6 en el ave.
- Anticipación + tajo = **1 s** desde que aparece la marca: el mismo
  aviso que las nocturnas (§9), suficiente para esquivar o salir.
- **Conecta → zona en emboscada** (la del §2). El tajo **no quita
  vida**: es el primer golpe de la pelea, que es entre criaturas. **No
  conecta → no pasa nada**: se repone y se aparta.
- Si guardas a la compañera o bajas de la montura a media carga, ella
  desiste (sin con qué pelear no hay zona; amaga y se aparta).
- Física a paso fijo: `WildStrike.step` avanza con el dt del cuadro en
  pasos de ≤ 1/30 s; el cuerpo sigue su meta a paso fijo como siempre.
- En coop, la territorial carga y abre zona solo en el anfitrión (§10),
  contra el jugador del anfitrión.

## 3. La zona de pelea (paraguas §6.2 y §6.4)

### 3.1 Forma y tamaño

- Radio: **12 u + 2 u por combatiente, máximo 24 u**
  (`FightZone.radiusFor`). Combatientes = salvajes + compañeras al abrir.
- **Tierra**: círculo en el suelo con pared de luz de **8 u** de alto que
  sigue el terreno (la pared se apoya en 32 puntos del suelo).
- **Aire** (el encuentro empieza con el jugador volando a > 6 u del
  suelo): **esfera**. Si toca el suelo, el suelo de dentro cuenta.
- **Agua** (el centro está sobre agua de > 1 u de hondo): **cilindro**
  desde el fondo hasta **6 u** sobre la superficie.

### 3.2 Dentro y fuera

- Dentro todo afecta; fuera, nada. Una técnica lanzada desde fuera (o
  hacia fuera) se ve, pero **se deshace en chispas** en la pared.
- Las salvajes de la pelea **no salen**: su cuerpo vuelve hacia dentro
  si la empujan cerca del borde (a 1 u de la pared).

### 3.3 Unirse y salir (Ecos `join` / `leave`)

- **Entrar es unirse**: entras con tu compañera fuera; si no tenías una
  fuera, sale la primera del grupo que pueda estar ahí (agua o tierra);
  si vienes montado, pelea tu montura. Si no tienes ninguna que pueda
  estar ahí, **no te unes** (la pared te deja pasar, pero solo miras).
- Quien entra actúa **desde la próxima fase de jugadores**, con Pulso 1.
- **Salir** (cruzar la pared hacia fuera) es **retirarse**: siempre se
  puede, sin castigo. Si tenías el turno, queda libre. Tu compañera
  sale contigo.

### 3.4 Fin

- **Victoria**: todas las salvajes cansadas.
- **Derrota**: todas las compañeras de dentro cansadas. Vuelven contigo
  (se levantan cansadas, sin castigo) y las salvajes vuelven a pastar.
- **Sin jugadores**: nadie queda dentro (se fueron, se desconectaron o
  se quedaron sin vida).
- La pared se desvanece en 0,6 s y las salvajes vuelven a su vida.

### 3.5 Visual

- La pared nace y se va con **fundido de 0,6 s** (nada aparece de
  golpe). Translúcida, **facetada** (32 caras × 4 filas, por las dos
  caras), con **runas** (caras más brillantes en las dos filas de abajo)
  que **laten** despacio; dorada en tierra, celeste en el aire y verde
  agua en el agua. Sin material nuevo: `UnlitMaterial` con color por
  vértice y alfa (nada que compilar en el build).
- La **línea de tiempo** se ve en el HUD de los que están dentro; desde
  fuera, a < 40 u, flota sobre la zona como un cartel chico.

### 3.6 Varias peleas

- Varias zonas pueden estar abiertas a la vez en el mundo, cada una con
  su batalla. Una nueva **no se abre a menos de 30 u** del borde de
  otra: la criatura sigue amagando y espera.

## 4. La regla «Por fases» (portada de Ecos)

### 4.1 Rondas

- Cada **ronda** = **FASE ENEMIGA** y después **FASE DE JUGADORES**.
- **Fase enemiga**: actúan las salvajes **de una en una, en orden de
  lista**. En emboscada, la más rápida va primero en la lista.
- **Fase de jugadores**: empiezan a la vez los turnos de todos los de
  dentro (estados que bajan, **Pulso +1**, quien está quebrado pierde la
  fase). Actúan **en cualquier orden: el primero que elige actúa
  primero**, sin esperar a los demás.
- Si hay una animación en curso, la acción **espera a que termine** y
  sale por orden de llegada (Ecos §3.0).
- La fase termina cuando todos los de dentro **actuaron o terminaron**.
- Durante la fase enemiga no corre nada de los jugadores (estados y
  esperas bajan solo en el turno propio).

### 4.2 Reloj (Ecos `session_engine`)

| Qué | Valor |
|---|---|
| Tiempo de turno | **30 s** |
| Pausa de planificación al abrir la fase de jugadores | el reloj arranca en **−2 s**; el primer comando aceptado lo pone en 0 |
| Al agotarse | los que faltan **se defienden** solos (Pulso +1, sin racha) |
| Espera tras una acción | **0,8 s** (la animación) |
| Espera tras el turno de una salvaje | **0,8 s**; si apunta al jugador, **1,0 s de marca** antes |

### 4.3 Comandos (en tu turno)

| Comando | Tecla | Qué hace |
|---|---|---|
| Técnica 1–4 | **1–4** | Tu compañera usa esa técnica contra la salvaje que miras (o la más cercana) |
| Defender | **5** | Mitad de daño y mitad de quiebre hasta tu próximo turno; **Pulso +2** (+1 si ya defendiste el turno anterior) |
| Cambiar de compañera | **6** | Sale la siguiente del grupo que pueda estar ahí; **gasta el turno** |
| Arco | **clic izquierdo** con el arco en la mano | Distrae (§7.2); gasta una flecha y el turno |
| Terminar turno | **Intro** | Cierras tu parte sin actuar |

Con la barra de herramientas ocupando 1–8, durante tu turno en una pelea
**1–6 son de la pelea**; fuera de tu turno vuelven a la barra.
Control: RT usa el arco o la espada como el clic; los comandos de turno
en el control quedan para el mapa de controles único (§12).

### 4.4 Iniciativa (Ecos `_applyInitiative`)

- **Primer golpe**: la ronda 1 empieza en la fase de jugadores (todas
  las salvajes cuentan como que ya actuaron).
- **Emboscada**: la más fuerte (mayor rapidez, luego mayor nivel) pasa
  a ser la primera de la lista y empieza la fase enemiga.

## 5. Elementos, estados y reacciones (Ecos)

### 5.1 Qué papel de Ecos toma cada elemento

| Criatura | Papel de Ecos | Estado que deja | Tipo |
|---|---|---|---|
| Fuego | fuego | **Quemadura** (acumula, tope 30) | mágico |
| Agua | agua | **Mojado** (2 turnos, se renueva) | mágico |
| Viento | electro | **Cargado** (1 turno, se renueva) | mágico |
| Planta | veneno | **Esporas** (acumula, tope 30) | mágico |
| Tierra | hielo | **Enlodado** (acumula, tope 5) | físico |
| Piedra | físico | — | físico |
| Luz | sagrado | **Luz** (acumula, tope 9; sin reacción, como en Ecos) | mágico |

- Quemadura y Esporas hacen daño al empezar el turno del afectado:
  **1 por pila** (como Ecos), y bajan 1 pila.
- **Enlodado**: −6 % de rapidez por pila y +10 % de quiebre por pila. Con
  **5 pilas** pierde su turno y queda **Quebradiza**: el próximo golpe
  físico hace ×1,5 y la libera; después 2 turnos sin poder enlodarse.
- **Luz**: cura 2 al aliado que la lleva al empezar su turno (en Ecos es
  la marca sagrada; aquí, de criaturas, cura en vez de herir).

### 5.2 Reacciones (una por golpe, decidida antes del daño)

| Estado en el blanco | Golpe de | Reacción (nombre aquí) | Efecto (Ecos) |
|---|---|---|---|
| Mojado | Viento | **Tormenta** (Electrocución) | ×1,5 daño, aturde 1 turno, quita Mojado |
| Esporas | Fuego | **Estallido** (Explosión tóxica, convergencia) | ver abajo |
| Mojado | Tierra | **Barro** (Congelación súbita) | Enlodado a 5 (pierde su turno), quita Mojado |
| Enlodado | Fuego | **Cocer** (Derretir) | ×1,5 daño, quita Enlodado |
| Cargado | Agua | **Cortocircuito** | 50 % del golpe salta a la siguiente del mismo bando, con su estado |
| Quemadura | Planta | **Combustión** (convergencia) | igual que Estallido |

- **Convergencia**: consume todas las pilas; daño = aguante máx. ×
  0,025 × pilas (×1,25 si es débil al elemento, ×0,5 si lo resiste),
  tope 70 % del aguante máx.; 30 % salpica a las de su bando.
- Reacción: **+8 de quiebre** y **+1 de Pulso** (una vez por acción).

### 5.3 Afinidades (débil ×1,5, resiste ×0,5)

| Defensa \ es débil a | |
|---|---|
| Fuego | Agua, Piedra |
| Agua | Planta, Viento |
| Planta | Fuego, Viento |
| Viento | Piedra |
| Tierra | Agua, Planta |
| Piedra | Tierra, Agua |
| Luz | — |

Cada una **resiste su propio elemento**. Con dos elementos se multiplican.
Golpe a una debilidad: **+1 de Pulso** (una vez por acción) y quiebre
×1,5.

### 5.4 Zona de agua (paraguas §6.4)

- Técnicas de **Agua ×1,25**, de **Fuego ×0,75**.
- Las terrestres en el agua están **lentas** (−30 % de rapidez) y, si
  el agua les pasa del pecho, **no pueden usar técnicas de embestida**
  (la tecla sale apagada). Mejor cambiar a una acuática.
- Bajo el agua el jugador respira si va montado en una acuática; si no,
  el aliento baja como siempre (`water.md`) sin salir de la pelea.

## 6. Criaturas en combate

### 6.1 Stats (de la especie, el individuo y el nivel)

Del genoma salen cuatro factores 0,9–1,1 (semilla del individuo) y del
tamaño uno más:

| Stat | Fórmula |
|---|---|
| Aguante máx. | `round((30 + 6·nivel) · fA · (0,8 + 0,2·tamaño))` |
| Fuerza | `(8 + 2·nivel) · fF` |
| Defensa | `(2 + 0,8·nivel) · fD` → % = `min(0,6; defensa × 0,03)` (Ecos) |
| Rapidez | `(6 + 0,5·nivel) · fR` (−6 % por pila de Enlodado; −30 % terrestre en agua) |

- **Nivel de una salvaje**: `2 + semilla % 5` (de 2 a 6) mientras no haya
  regiones con nivel (fase 11).
- **Daño**: `max(1, round(fuerza × poder × mult × (1 − defensa%)))`.
  `mult` multiplica afinidad, reacción, zona de agua, quebrada (+50 %),
  defendiendo (×0,5) y quiebre del jugador (×1,25).

### 6.2 Técnicas

- Cada especie sabe las técnicas de sus elementos según su nivel: la
  **básica** (nivel 1, cuesta 0 Pulso, da +1), la **segunda** (nivel 1),
  la **tercera** (nivel 5) y la **fuerte** (nivel 10, rompe). Las
  compañeras llevan **las cuatro últimas que aprendieron**.
- Poder, Pulso y quiebre:

| Clase | Poder | Pulso | Quiebre | Nota |
|---|---|---|---|---|
| Básica | 1,0 | 0 | 4 (6 físico) | Pulso +1 |
| Golpe | 1,4 | 1 | 4 (6 físico) | |
| Área | 0,8 × todas | 2 | 4 a cada una | área ×0,6 en Ecos → aquí 0,8 por ser bandos chicos |
| Embestida | 1,8 | 2 | 6 | **rompe** (si la blanco está fisurada, la quiebra); no se puede hundida |
| Al jugador | 1,2 | 1 | 4 | solo salvajes: apunta a un jugador con marca de 1 s (§8) |

- El catálogo concreto (nombres y efectos) está en
  `domain/techniques.dart`: 4 por elemento más la técnica al jugador.
- **Pulso**: máximo 5, empieza en 1, +1 al empezar el turno (Ecos). Las
  salvajes juegan con la misma regla.

### 6.3 Barra de quiebre (Ecos)

- **Salvajes** (dos pasos: fisurada y quebrada):
  - Umbral = 12 × (0,6 + 0,3 × nº de salvajes) × min(2, 1 + 0,25 ×
    quiebres previos).
  - Llena → **fisurada** (no sigue llenándose). Una técnica que **rompe**
    la **quiebra**: pierde su próximo turno y queda **vulnerable 2
    turnos** (+50 % de daño). Al terminar: barra a 0 y umbral +25 %.
  - Baja 10 % del umbral al empezar su turno. Fisurada que llega a su
    turno sin quebrarse vuelve al 50 %.
- **Compañeras** (el «quiebre del jugador» de Ecos): umbral 100 (+25 %
  por vez, tope ×2); cada golpe recibido suma `10 + 0,6 × (daño /
  aguante máx. × 100)` (mitad defendiendo). Llena: pierde su próximo
  turno y recibe ×1,25 dos turnos propios. Baja 10 % al empezar su
  turno.

### 6.4 Cansadas y después

- Aguante 0 = **cansada**: se sienta (gesto de sueño del cuerpo). Ya no
  actúa ni es blanco.
- La tuya, al terminar la pelea, se levanta y te sigue (aguante a la
  mitad; se recupera 1 por segundo fuera de pelea).
- La salvaje cansada queda **en calma 30 s** (`criaturas.md` §6): se deja
  acercar y la confianza sube ×4.
- **Experiencia** al ganar: cada compañera que peleó gana `10 × suma de
  niveles de las salvajes`. Sube de nivel con `20 × nivel` puntos; en
  niveles 5 y 10 aprende técnicas (aviso suave en el HUD).
- A veces un **material**: 1 de cada 3 victorias deja una **pluma**
  (aves) o una **escama** (las demás) en el inventario.

## 7. El jugador en la zona (paraguas §6.6)

### 7.1 Esquiva y marcas

- Las técnicas «al jugador» de las salvajes muestran una **marca en el
  suelo** (círculo de 2 u que se llena) **1 s antes** del golpe, donde
  estaba el jugador.
- Si al golpe sigues dentro de la marca y no estás en la ventana de
  esquiva (0,2 s de `FlightPhysics.invulnerable`) ni en el aire: te pega.
- **Golpe**: −15 de vida (§14.1), sacudida leve de cámara, **aturdido
  1,5 s** (no puedes esquivar ni mandar) y tu compañera pierde **1 de
  Pulso**. Con vida 0 sales de la pelea y reapareces (la compañera
  vuelve contigo).
- **Montado** la esquiva es de la montura: Ctrl da la misma ventana de
  0,2 s (la vuelta o el salto lateral se ven en la montura: pendiente
  de animar, §12).

### 7.2 Arco (distraer)

- En tu turno, con el **arco** en la mano y **flechas**, clic izquierdo
  mirando a una salvaje: la flecha vuela (0,4 s) y la salvaje **suma 3
  de quiebre** (como el «Quebrar» de Ecos, pero un poco más). **No hace
  daño**. Gasta la flecha y el turno.
- Fuera de una pelea, el arco solo dispara la flecha (la caza llega con
  la fase 8).

### 7.3 Espada (ahuyentar)

- Clic izquierdo con la espada: tajo de 0,35 s, alcance 2,5 u, cono de
  90°. A una **nocturna** que te ataca la **ahuyenta**: huye 12 s y no
  vuelve en ese tiempo.
- No hiere a criaturas del Códice. En una zona de pelea no hace nada
  (chispas en la salvaje).

## 8. Arco, espada y flechas (en la mesa de trabajo)

La **mesa de trabajo** es de la fase 9 (`construccion.md`: mueble de la
base y estación `Station.workbench`). Aquí solo lo que se hace en ella
(`domain/combat_items.dart`, que suman `Items.all` y `Recipes.all`):

| Objeto (id) | Tipo | Receta (mesa) | Se aprende |
|---|---|---|---|
| Espada de madera dura (`espada`) | herramienta | madera 3, pedernal 2, cuerda 1 | al tener cuerda |
| Arco (`arco`) | herramienta | palo 3, cuerda 3, resina 1 | al tener cuerda |
| Flechas ×4 (`flecha`) | material | palo 1, pedernal 1, hoja 2 | con el arco |
| Escama (`escama`) | material | — (premio de victoria, §6.4) | — |

## 9. Noche: las nocturnas que atacan (paraguas §9.6)

- De noche (nocturnidad > 0,75), las especies **nocturnas
  territoriales** te **buscan** a < 30 u.
- **Con compañera** (o montado en criatura o ave): te **cargan sin
  advertir** y lanzan el **tajo** de §2.1 (mismos números); solo si
  **conecta** se abre la zona en **emboscada** (§2). Si falla, se
  reponen y vuelven a cargar mientras estés a < 30 u y siga de noche.
- **Sin compañera**: te atacan **en tiempo real** (`NightStalker`):
  - se acercan a 2,5 u; **cargan 1 s** con una marca en el suelo; tajo;
    descansan 2 s; repiten;
  - el golpe: −12 de vida y la misma sacudida (sin aturdir);
  - **esquivas**, **saltas**, **te alejas** (> 30 u la pierde) o la
    **espada** la ahuyenta 12 s;
  - la **luz** de una fogata (8 u) o de tu antorcha (5 u) **las mantiene
    lejos**: no entran a ese radio y, si estaban, se apartan.
- Como mucho **2** nocturnas te buscan a la vez.

## 10. Coop (fase 7, paraguas §15)

### 10.1 Quién manda

| Qué | Quién | Cómo viaja |
|---|---|---|
| Salvajes (dónde, qué hacen) | Anfitrión | `f7salv`: estados de 16 bytes (`criaturas.md` §9.1) en base64, a 5 Hz las de < 150 u de algún jugador, 1 Hz hasta 400 u |
| Compañera de cada uno | Su dueño | `f7comp` a 5 Hz: especie, semilla, estado y posición relativa (12 bytes, §9.2 de criaturas, en base64) |
| Zonas y batallas | Anfitrión | `f6zona` al abrir (zona + combatientes), `f6bat` (estado de la batalla) en cada cambio, `f6fin` al cerrar |
| Comandos | Cada jugador | `f6cmd` al anfitrión; él valida «el primero que elige» y descarta lo que no toca |
| Entrar y salir | El invitado avisa | `f6entra` / `f6sale` al cruzar la pared; el anfitrión lo suma desde la próxima fase de jugadores |
| Golpe al jugador | La PC del jugador | `f6golpe` (pegó o esquivó); el anfitrión aplica el −1 de Pulso |
| Dormir juntos | Ya hecho en la fase 3 | `f3cama` / `f3dormir` (`recursos.md`) |

- El invitado **no piensa** a las salvajes de los mensajes: su cuerpo
  sigue la posición y el rumbo recibidos (interpolados) como si fueran
  su propio cerebro. Las que no recibe en 3 s se desvanecen.
- Las compañeras de los demás se dibujan con su propio cuerpo procedural
  (cuentan como salvajes en el presupuesto de draws, sin prioridad).
- **Lo que se lanza desde fuera** de una zona se dibuja en todas las PCs
  y no se aplica a nadie.
- Si el anfitrión se va: las peleas abiertas terminan (las compañeras
  vuelven) y cada uno sigue solo con sus salvajes.
- Solo, uno mismo es el anfitrión: el mismo código, sin red.

### 10.2 Ancho de banda

- Salvajes: ≤ 48 × 16 B × 5 Hz ≈ 3,8 KB/s (+ base64 ≈ 5 KB/s).
- Compañeras: 12 B × 5 Hz por jugador.
- Batalla: un estado compacto (~300 B) en cada cambio (≤ 3 por segundo).

## 11. Presupuesto (`presupuesto_fps.md`)

La zona, sus efectos y la UI suman **≤ 15 draws** y **≤ 0,5 ms** de
lógica.

| Parte | Draws | Nota |
|---|---|---|
| Pared de la zona | 1 por zona visible (≤ 2 dibujadas, la más cercana primero) | sin sombra, fuera del reflejo |
| Marcas en el suelo | 1 (instanciada) | todas las marcas de todas las zonas |
| Efectos de técnicas | 2 (instanciados: brillos y sólidos) | ≤ 200 partículas |
| Flechas | 1 (instanciada) | |
| Cartel de la línea de tiempo desde fuera | 0 (widget Flutter) | |
| **Total** | **≤ 6** | sobra margen |

- HUD: widgets Flutter que se reconstruyen **solo cuando cambia** la
  batalla (`ValueNotifier`), no cada cuadro. El reloj es una barra
  que se anima sola (`TweenAnimationBuilder`).
- Lógica: la batalla avanza por eventos (≤ 3 por segundo); el reloj y
  las marcas, cada cuadro, son unas sumas. Medido en test: ≤ 0,05 ms por
  cuadro con 3 zonas abiertas.
- Las salvajes en pelea usan su cuerpo de siempre (ya en el presupuesto
  de criaturas) y reciben prioridad de dibujo y 60 Hz mientras pelean.
- Nada aparece de golpe: pared y marcas con fundido; partículas que
  nacen y mueren con fundido de tamaño.

## 12. Lo simple que se eligió (dudas resueltas sin preguntar)

- La compañera va en un mensaje `f7comp` a 5 Hz y no dentro del
  snapshot binario del jugador: así no se cambia `player_snapshot.dart`.
  Usa el mismo formato de 12 bytes.
- La caída sentada del jugador aturdido es **aturdido 1,5 s** (no manda
  ni esquiva) sin pose propia: la pose llega con el arreglo de
  animación del viajero.
- La esquiva montada usa la ventana de la esquiva a pie; la vuelta de la
  montura se anima después.
- El nivel de las salvajes sale de la semilla (2–6) hasta que existan
  regiones (fase 11).
- La luz «Luz» de Ecos (sagrado) aquí cura un poco al aliado que la
  lleva; no tiene reacción, como en Ecos.
- Sin **sacudida de cámara** todavía (el juego no tiene una): el golpe se
  nota con el estallido, el aviso y la vida. Queda para el pulido.
- En coop, la **territorial que te conecta un tajo** abre zona solo con el anfitrión
  (las salvajes de los invitados no piensan: las manda él). Los
  invitados pueden **desafiar** (clic derecho), entrar a cualquier zona
  y las **nocturnas** también los cazan (cada PC mueve a la que la caza).
- El control: los comandos de turno con el control llegan con el mapa de
  controles único (`mundo_vivo.md` §12.2, fase 11).
- **Duelos** (`aldeas_y_liga.md` §8): `CombatController` implementa el
  `DuelHost` de la fase 11. `requestDuel` abre la zona en el centro
  pedido con el equipo rival (especie, nivel y semilla; hasta 4) como
  salvajes de un duelo (no se calman ni se doman: se van con fundido al
  terminar) y avisa `DuelOutcome(ganó, quiénes estuvieron dentro)`. Si no
  tienes compañera que pueda estar ahí, avisa y no abre.

## 13. Tests

- Regla «Por fases»: primer golpe y emboscada, fase enemiga en orden,
  fase de jugadores en cualquier orden, terminar turno, tiempo agotado
  (se defienden), unirse a mitad de ronda (desde la próxima fase de
  jugadores), salir con el turno, fin por victoria, derrota y sin
  jugadores.
- Reloj: pausa de −2 s cortada por el primer comando, 30 s, espera de
  animación y cola por orden de llegada.
- Pulso, quiebre (fisurar, quebrar, vulnerable, decaer), reacciones y
  convergencias, afinidades y zona de agua.
- Zona: radio, dentro/fuera en las tres formas, separación de 30 u.
- Nocturnas: marca, esquiva, luz que las aleja, espada que las ahuyenta.
- Tajo (§2.1): se calma si te alejas en la advertencia; carga solo a
  ≤ 8 u y a su altura; volando alto solo gruñe; esquivar o salir de la
  marca no conecta; conecta → emboscada; nocturna repite tras fallar.
- Sala: ida y vuelta de zona, batalla y comandos; dos comandos del mismo
  jugador en la misma fase (el segundo se descarta).
- Recetas nuevas (en la mesa de trabajo de la fase 9).
- Presupuesto: lógica de 3 zonas con 4 salvajes cada una < 0,05 ms.

## 14. Cambios

- 2026-12-06: **cuándo empieza** (§2, §2.1, §9): la emboscada ya no se
  abre por cercanía; la territorial advierte, carga y lanza un tajo, y
  la zona se abre solo si conecta. Igual las nocturnas con compañera.
  En `--medir` no hay peleas.

- 2026-12-06: spec nuevo y aprobado; implementación de las fases 6 y 7
  (dominio con tests, zona, HUD, teclas, nocturnas, sala). Falta probarlo
  jugando y medirlo en release (lo hace la sesión principal).
