# Spec: Combate de acción en tiempo real (fases 6 y 7, v2)

Estado: **Aprobado** (2026-12-07). Lo que pidió el dueño ese día cuenta
como aprobado. Las dudas (§14) se resolvieron con la recomendación y se
pueden cambiar al probarlo. Reemplaza al combate «Por fases» de Ecos
(v1, 2026-12-06), que queda en el historial de git.

Paraguas: `loop_criaturas.md` §6 y §19. Criaturas: `criaturas.md`.
Montura y ave: `mount.md` §16. Equipo y recetas: §6 de este spec y
`recursos.md`. Si algo choca, manda este spec para el combate y se
corrige el otro en el mismo cambio.

## 0. Lo que pidió el dueño (2026-12-07)

- **Sensación**: simple, pero que se sienta bien, como un juego de
  acción en primera persona (el *feeling* de Skyrim o Tainted Grail: The
  Fall of Avalon, no su complejidad). También se juega en tercera.
- **Ataques con cualquier cosa en la mano**: combo de ataque débil,
  ataque fuerte y bloqueo, que es **parry** si lo haces justo a tiempo.
- **Arco**: tensar, soltar, la flecha vuela. Flechas crafteadas con
  materiales fáciles de encontrar.
- **Equipo de 3 casillas**: armadura, mano (herramienta o arma) y
  complemento (una pasiva).
- **Criaturas**: una sola afuera. Se empieza sin criatura (el ave deja
  de ser obligatoria) y la primera depende del bioma donde apareces.
  Montado usas las habilidades de la montura. A pie, tu criatura pelea
  sola y carga una habilidad que **tú sueltas** cuando quieras, para
  hacer combos. Roles libres.
- **Sigue**: la pelea empieza solo si un golpe conecta (tu golpe o el
  tajo de la salvaje). Nadie muere: se cansan.

**Segundo pedido (2026-12-07, tarde)**: que se sienta como *Tainted
Grail: The Fall of Avalon* y Skyrim, con **mucho feedback**, en 1.ª
persona con la mano de la vista:

1. Tajos que alternan dirección (derecha→izquierda, izquierda→derecha,
   **estocada**), con anticipación, barrido y retorno visibles; el
   fuerte se carga manteniendo y sale como un tajo pesado (§4.2–4.3).
2. Esquiva: paso rápido hacia donde caminas, invulnerable un momento,
   con cámara y sonido (§4.7).
3. Bloqueo: el arma sube en la vista; un golpe bloqueado gasta
   estamina, salta un chispazo y suena el metal (§4.4).
4. Parry: destello, cámara lenta 0,1 s, sonido propio y ventana de
   castigo (§4.4).
5. Cada golpe que acierta: parón, temblor de cámara, partículas,
   sonido según el material, la criatura retrocede y se tambalea, con
   su número de daño; al aire, silbido (§4.6).
6. **Estamina visible** que gastan atacar, esquivar y bloquear (§4.1).
   Reemplaza la postura del jugador (`mundo_vivo.md` §12.3 queda así
   cambiado por pedido del dueño); la postura de las salvajes sigue.
7. Para probarlo: una salvaje de práctica en `--prueba` (§4.8).

## 1. Archivos

| Archivo | Qué tiene |
|---|---|
| `domain/FixedStep.cs` | El paso fijo del combate (1/60 s) y su acumulador |
| `domain/Weapons.cs` | Perfil de cada cosa en la mano: daño, alcance, arco, velocidad, quiebre |
| `domain/Posture.cs` | La postura del jugador y de las salvajes (§4.1) |
| `domain/Melee.cs` | El jugador con el arma: combo débil, fuerte, bloqueo y parry (§4) |
| `domain/WeaponPose.cs` | La pose procedural de la mano para cada fase del golpe (§4.6) |
| `domain/Bow.cs` | Tensar, soltar y la flecha con física (§5) |
| `domain/Equipment.cs` | Las 3 casillas, armaduras y complementos (§6) |
| `domain/ActionFight.cs` | La pelea en tiempo real: salvajes, compañeras y sus cerebros (§7, §8), golpes, montura, fin |
| `domain/MountMoves.cs` | Las habilidades de la montura (§9) |
| `domain/FightZone.cs` | La zona (sin cambios de regla, §3) |
| `domain/WildStrike.cs` | El tajo que abre la emboscada (§2.1, sin cambios) |
| `domain/Elements.cs`, `Techniques.cs`, `Combatant.cs` | Se conservan: elementos, técnicas, stats |
| `domain/CombatNet.cs` | Mensajes de la sala (§11) |
| `domain/CombatItems.cs` | Armas, flechas, armaduras, complementos y recetas (§6.3) |
| `data/CombatStore.cs` | `combate.json`: equipo, ave y aguante (§12) |
| `presentation/CombatController.cs` | Lo conecta al juego |
| `presentation/CombatHud.cs` | Barras, carga de la habilidad, mira del arco, equipo |
| `presentation/FightZoneView.cs` | Pared, marcas, efectos y flechas (≤ 6 draws) |

`phase_battle.dart`, `battle_clock.dart` y `night_stalker.dart` se
borran (la regla por turnos y la nocturna a pie sola ya no existen).

## 2. Cuándo empieza (sin cambios de idea)

**Solo un golpe que conecta abre la pelea.** Estar cerca, pasar o volar
bajo nunca la abre.

| Cómo | Iniciativa | Quién entra |
|---|---|---|
| **Tu golpe conecta** con una salvaje (arma, flecha, habilidad de tu montura o de tu compañera que tú soltaste) | **Primer golpe**: el golpe cuenta y la salvaje queda tambaleada 0,6 s | Ella y su manada a < 15 u |
| El **tajo** de una territorial asustada **te conecta** (§2.1) | **Emboscada**: el tajo hace su daño y la salvaje sigue | Ella y su manada a < 15 u |
| Una **nocturna** que te busca te conecta su tajo (§10) | **Emboscada** | Ella sola |

- **Ya no hace falta compañera ni montura**: ahora peleas tú. Sin
  criatura, la pelea es tú contra ella.
- La compañera **nunca abre** una pelea por su cuenta: solo pelea dentro
  de una zona abierta.
- Una salvaje en calma, dormida, domada o de la fauna de caza no abre
  pelea (la fauna de caza tiene sus reglas en `pesca_y_cocina.md`).
- Después de abierta, **no entra ninguna salvaje más**.
- **En `--medir` no hay peleas** (ni tajos, ni nocturnas, ni zonas).

### 2.1 El tajo de la territorial (`WildStrike`)

Igual que en v1 (advierte 3 s, carga hasta 4 s, anticipa 0,7 s con la
marca en el suelo, tajo de 0,3 s, se repone 1,5 s; alcance 1,6 + 0,6 ×
tamaño; altura 1,2 + 0,8 × tamaño). Cambios:

- Pasa **siempre**, con o sin criatura (antes solo con compañera).
- **Conecta** si al final del tajo estás en la marca, a su altura y sin
  esquivar. **Bloquear** también cuenta: el tajo bloqueado conecta (abre
  la pelea) pero hace el daño bloqueado (§4.4); con **parry** no conecta
  y la pelea la abres **tú** (primer golpe, la salvaje tambaleada).
- Conecta → zona en **emboscada** y el tajo hace su daño (§8.3).

## 3. La zona (la arena)

La zona de v1 se queda como **arena**: dice quién está en la pelea,
cuándo termina, que no entren más salvajes y que las de dentro no se
vayan. Adentro todo es **tiempo real**.

- Forma y tamaño como en v1: radio 12 + 2 por combatiente (tope 24);
  tierra (círculo), aire (esfera), agua (cilindro).
- **Pared más baja y tenue**: **4 u** de alto (antes 8), translúcida, con
  fundido de 0,6 s. Que se note el borde sin tapar la pelea.
- **Entrar es unirse** (no hace falta criatura: entras tú, y tu criatura
  si está afuera). **Salir es retirarse**, siempre, sin castigo; tu
  criatura sale contigo.
- Las salvajes no salen: a 1 u de la pared vuelven hacia dentro.
- Varias zonas a la vez; una nueva no se abre a < 30 u de otra.

### 3.1 Fin

- **Victoria**: todas las salvajes cansadas. Quedan **en calma 30 s**
  (la ventana de doma, `criaturas.md` §6).
- **Derrota**: los jugadores de dentro se quedaron sin vida (reaparecen,
  §4.7) o salieron. Las salvajes vuelven a pastar con el aguante que
  tenían.
- Si **tu criatura se cansa**, la pelea **sigue**: tú peleas solo (o la
  cambias, §7.1). Se cansa, se sienta y se recupera al terminar.

## 4. El jugador con el arma en la mano

Todo a **paso fijo de 1/60 s** (`CombatStep`): el estado del jugador
avanza en pasos iguales aunque el cuadro dure otra cosa, así se siente
igual a 30 y a 144 FPS.

### 4.1 Estamina (tuya) y postura (de las salvajes)

**Cambio del 2026-12-07 (pedido del dueño, §0)**: antes el jugador no
tenía estamina sino postura (como Sekiro). Ahora tiene **estamina**,
como Skyrim o Tainted Grail: la gastan atacar, esquivar y bloquear.

**Tu estamina** (0–100, `PlayerStamina`). Pedido del dueño
(2026-12-07): «Si esquivas, se te va la resistencia. Si el arquero tensa
el arco, se le quita. Cuando bloqueas, te baja. Si haces parry, no te
baja».

| Qué | Gasta |
|---|---|
| Débil 1 o 2 | **10** |
| Estocada (débil 3) | **12** |
| Cargar el fuerte | **12/s** mientras cargas |
| Soltar el fuerte | **16 + 8 × carga** (24 a tope) |
| Esquiva | **20** |
| Mantener el bloqueo | **3/s** (y no se recupera mientras) |
| Bloquear un golpe | **14 × peso del golpe** (§8.2) × (1 − alivio de la Pluma ligera) |
| Parry | **nada**: te devuelve **10** |
| Tensar el arco | **5/s** mientras tensas (con 8/s el arco quedaba 24 % bajo la media de §17.8) |
| Soltar la flecha | **3** |
| Correr a pie (Shift) | **nada** (dueño, 2026-12-09: «la estamina que no se use para correr»; ver `flight.md` «Momentum a pie») |
| Cargar un hechizo | nada, pero **no se recupera** mientras cargas (el hechizo gasta maná) |
| La Barrera | maná (12/s), no estamina |

- **Se recupera** 35/s tras **0,7 s** sin gastar.
- **Con lo que quede**: una acción sale si te queda algo (> 0) y baja
  hasta 0. No hace falta tener el costo entero (se siente ágil).
- **Agotado** (llega a 0), hasta volver a **30**:
  - No atacas ni esquivas. Te mueves al **70 %** (caminando o
    corriendo: correr sigue permitido).
  - El fuerte que cargabas sale con la carga que tenía.
  - El arco no tensa más: la tensión baja sola (1,2/s) y la flecha sale
    torcida (hasta 0,04 rad).
  - La mano y el arma bajan (0,03) y tiemblan.
  - Se oye una respiración agitada (`SfxKind.pant`, cada 0,8 s).
  - Puedes bloquear, pero un golpe bloqueado sin estamina **rompe la
    guardia**: tambaleado **1 s**.
- **HUD (§4.1.1)**: las barras grandes, abajo a la izquierda.

### 4.1.1 Barras de vida, estamina y maná (pedido del dueño, 2026-12-07)

Las rayitas bajo la mira no se veían. Ahora van como en Skyrim o Tainted
Grail (`PlayerBarsView`):

- **Dónde**: abajo a la izquierda, sobre las casillas de equipo.
- **Medidas**: 220 × 8 px (× escala de la interfaz), con borde oscuro y
  fondo translúcido. Cada barra va centrada en una franja de 20 px. A su
  izquierda, en una columna de 22 px, lleva su ícono de 18 px
  (`iconografia.md` §4.1): corazón, rayo, gota y, en la saciedad, la
  presa.
- **Colores**: vida roja (#D9473F), estamina verde (#7BC25A) y maná azul
  (#4A9BF0). El maná se ve con bastón o varita, o si no está lleno.
- **Cuándo** (2026-12-18, el dueño): siempre en pelea. Fuera de pelea
  van **las tres juntas** (vida, estamina y hambre, y el maná si toca):
  si alguna se mueve (gastas estamina, te pegan, baja el hambre al
  juntar 1 %) se ven todas, siempre en su lugar; 1,5 s quietas, se
  difuminan todas aunque no estén llenas. Con vida < 25 % o hambre de
  aviso se quedan a la vista.
- **Nada junto a la mira**: el arco de vida alrededor de la mira se quitó
  (2026-12-18); la vida solo vive aquí. El arco de estamina de la montura
  sigue a la derecha de la mira mientras se monta.
- **Retraso al gastar** (como en los Souls): lo gastado queda en
  blanco 0,4 s y luego baja a 0,8 de la barra por segundo. Así se lee
  cuánto costó.
- **Agotado**: la estamina parpadea (3 Hz, de teja a verde). Con la vida
  < 25 %, la vida parpadea suave.
- Las rayitas bajo la mira se quitan.

**La postura de una salvaje** (su barra de quiebre, se ve sobre su
barra de aguante):

| Qué | Número |
|---|---|
| Tope | **30 + 4 × nivel** |
| Cada golpe | el **quiebre** del golpe (§4.5) × multiplicadores |
| Un parry tuyo | **+25** |
| Baja sola | **6/s** tras **1,5 s** sin recibir |
| Llena | **quebrada 2 s**: tambaleada, recibe **×1,5**, y un **fuerte** tuyo es **golpe decisivo ×2**. Luego vuelve a 0 y el tope sube 25 % (máx. ×2) |

### 4.2 Combo débil (clic izquierdo)

Tres golpes encadenados. Cada uno tiene **preparación**, **golpe**
(cuando corta) y **reposo**:

| Golpe | Preparación | Golpe | Reposo | Daño | Quiebre |
|---|---|---|---|---|---|
| 1 (derecha a izquierda) | 0,10 s | 0,08 s | 0,22 s | ×1,0 | ×1,0 |
| 2 (izquierda a derecha) | 0,10 s | 0,08 s | 0,22 s | ×1,0 | ×1,0 |
| 3 (**estocada** al frente) | 0,16 s | 0,10 s | 0,34 s | ×1,4 | ×1,6 |

- Un clic durante el golpe o el reposo **encola** el siguiente (se
  siente ágil, no hay que clicar al milisegundo).
- Sin clic en **0,45 s** tras el reposo, el combo vuelve al golpe 1.
- Los tiempos se escalan por la **velocidad del arma** (§4.5).
- Cada débil que conecta hace que la salvaje **se encoja 0,15 s**
  (interrumpe su preparación) y **retroceda 0,4 u** (la estocada 0,6 u).

### 4.3 Golpe fuerte (mantener clic izquierdo)

- Mantener el clic **≥ 0,28 s** empieza a **cargar** (el arma se va
  atrás). Se suelta para golpear. La carga llega a tope en **0,9 s**.
- Daño **×2,2**, **+50 %** a tope. Quiebre **×3**. Preparación 0,08 s,
  golpe 0,12 s, reposo 0,48 s.
- Un fuerte que conecta **tambalea** a la salvaje (0,5 s; 1,0 s a tope)
  y la hace **retroceder 1 u**.
- En la vista: el arma se va atrás y arriba a la derecha y tiembla
  más cuanto más cargas; al soltar baja en diagonal, pesada.
- Mientras cargas caminas al 60 %.

### 4.4 Bloqueo y parry (mantener clic derecho)

- **Bloquear**: el arma (o los brazos) al frente. Un golpe de frente
  (cono de **140°**, medido sobre el suelo, §18.14) bloqueado deja pasar el % de bloqueo del arma
  (§4.5) y te sube la postura. Caminas al 50 %. No se bloquea un golpe por la espalda.
- **Parry**: si el golpe llega en los **primeros 0,18 s** del bloqueo.
  No hace daño, te baja la postura, le sube 25 a la salvaje y la deja
  **tambaleada 1,2 s** (abierta): tu próximo golpe hace **×1,5** y es la mejor
  ventana para soltar la habilidad de tu criatura (§7.3).
- **Spamear no sirve**: volver a bloquear antes de 0,35 s de haber
  soltado no da ventana de parry.
- **Bloqueo, feedback**: el arma sube cruzada en la vista; el golpe la
  empuja atrás, gasta estamina (§4.1), salta un **chispazo** donde
  choca y suena **metal** (`SfxKind.clang`). Temblor leve de cámara.
- **Parry, feedback**: **destello** blanco de la vista (0,15 s), chispas
  grandes, **cámara lenta 0,1 s** (el mundo al 25 %), un sonido propio
  (campanada, `SfxKind.parry`) y el aviso «¡Parry!». La ventana de
  castigo es el tambaleo de 1,2 s: tus golpes hacen ×1,5.
- Con el arco tensado no se bloquea (el clic derecho cancela el tiro).

### 4.5 Cualquier cosa en la mano (`Weapons.profileOf`)

| En la mano | Daño base | Velocidad | Alcance | Arco | Quiebre | Bloqueo |
|---|---|---|---|---|---|---|
| Nada, comida o material | 3 | 1,15 | 1,1 u | 70° | 1 | 35 % |
| Antorcha | 4 | 1,05 | 1,4 u | 80° | 1 | 30 % (+quema 1 pila) |
| Caña de pesca | 3 | 1,0 | 1,6 u | 90° | 1 | 25 % |
| Hacha de piedra | 7 | 0,9 | 1,5 u | 90° | 2 | 25 % |
| Pico de piedra | 7 | 0,85 | 1,5 u | 70° | 2,5 | 25 % |
| Hacha de roca · cobre · hierro | 7,5 · 8 · 8,5 | 0,9 | 1,5 u | 90° | 2 | 25 % |
| Pico de cobre · hierro | 7,5 · 8 | 0,85 | 1,5 u | 70° | 2,5 | 25 % |
| **Espada de madera dura** | **8** | **1,0** | **1,8 u** | **100°** | **1,5** | **20 %** |
| **Lanza de hueso** | **9** | **0,9** | **2,4 u** | **40°** | **1,5** | **25 %** |
| **Maza de piedra** | **11** | **0,75** | **1,6 u** | **90°** | **3** | **20 %** |

- Las hachas y picos de metal (2026-12-28) no tenían perfil y pegaban
  como la mano vacía (3). Suben con su tier sin alcanzar a la espada:
  daño × velocidad ≤ 7,65 contra 8.
- «Bloqueo» = el daño que pasa al bloquear. Velocidad > 1 es más
  rápido. Alcance desde los ojos (primera persona) o el pecho (tercera).
- **Daño a una criatura** = `max(1, round(base × golpe × (1 −
  defensa%)))`, con los multiplicadores de §8.4 (tambaleada, expuesta,
  complemento).
- Con el hacha o el pico, **si no hay una criatura delante** (ni pelea),
  el clic tala o pica como siempre (`recursos.md`): no se pierde la
  herramienta por ser arma. Con la espada, la lanza, la maza o la mano
  vacía, el clic siempre golpea (en la mano vacía, si no hay criatura
  delante, recoge como antes).
- Con el **arco** el clic no golpea: tensa (§5).

### 4.6 Animación procedural de la mano (`WeaponPose`)

Nada de animaciones grabadas: la pose de la mano (giro, cabeceo, alabeo
y desplazamiento) sale de la fase y el progreso del golpe con curvas
suaves (`smoothstep`, sobretiro de 8 % en el golpe y retorno con
resorte):

- **Preparación**: el arma va atrás y arriba hacia el lado del golpe.
- **Golpe**: barre el arco del golpe en 0,08 s (rápido: se siente el
  peso), con un pequeño sobretiro.
- **Reposo**: vuelve con un resorte amortiguado.
- **Carga del fuerte**: atrás y arriba, con un temblor leve que crece
  con la carga.
- **Bloqueo**: al frente, cruzada; un golpe bloqueado la empuja atrás
  4 cm y vuelve.
- **Arco**: el brazo de la cuerda se aleja con la tensión.

La pose la dibuja la vista de mano de la fase 3 en primera persona y el
brazo del viajero en tercera (`WeaponPose` es Dart puro, la usan las
dos).

**En la mano de la vista** (2026-12-07: con la espada en la mano el
clic al aire no movía nada; la pose se calculaba y nadie la dibujaba):

- El golpe se ve **siempre**, también al aire y sin objetivo: el
  combate toma el clic con espada, lanza o maza en la mano aunque no
  haya nadie cerca.
- Un clic corto (apretar y soltar en el mismo cuadro) no se pierde: el
  combate lo retiene un paso fijo para que el arma vea el apretón y la
  suelta.
- Convención de `WeaponPose` en la vista (x derecha, y arriba, z
  adelante): **giro positivo lleva la punta a la izquierda**, cabeceo
  positivo la baja, alabeo positivo la inclina a la izquierda. Los
  desplazamientos se suman al lugar de la mano (abajo a la derecha,
  `primera_persona.md` §4).
- El brazo pasa de la guardia (punta arriba y adelante) al tajo (mango
  adelante) según cuánto gira o cabecea la pose: en preparación y golpe
  el arma queda tendida y barre de lado a lado (débiles 1 y 2), de
  arriba abajo (débil 3) o en diagonal (fuerte); en reposo vuelve a la
  guardia.
- **Arco**: al tensar, la mano se acerca al centro, sube un poco y se
  aleja hacia atrás; al soltar, un tirón hacia adelante que se apaga en
  0,25 s (no un corte en seco).
- Las herramientas (hacha, pico, azada) siguen con su tajo propio
  (`ChopSwing`); la pose del combate solo manda con un arma en la mano.
- **Estocada** (débil 3): la mano se recoge atrás y sale recta al
  frente, la punta adelante, y vuelve.

**Feedback de cada golpe que acierta** (pedido del 2026-12-07, §0):

| Qué | Débil | Estocada | Fuerte |
|---|---|---|---|
| **Parón** (el mundo se congela, `WorldGame.slowTime`) | 45 ms | 55 ms | 70 ms |
| **Temblor de cámara** (`cameraKick`, giro / cabeceo) | 0,02 / 0,012 rad | 0,015 / 0,02 | 0,05 / 0,03 |
| **Partículas** | chispas del color del material | igual | más y más grandes |
| **Retroceso** de la salvaje | 0,4 u | 0,6 u | 1 u |

- **Sonido de impacto** sintetizado según el material del cuerpo
  (`HitMaterial`): **carne** (golpe sordo y grave: la mayoría),
  **dura** (seco y brillante: elemento piedra o tierra, serpientes y
  tentaculadas con caparazón) y **agua** (golpe con chapoteo: peces,
  mantas y elemento agua). El fuerte suena más grave y fuerte.
- **Número de daño**: junto a la barra de la salvaje arriba al centro
  sale «−8» por 1 s (y la barra de aguante baja).
- **Al aire** (no tocó a nadie): un **silbido** (`SfxKind.swish`), más
  grave y largo el fuerte. Sin parón ni temblor.
- El parón dura poco y no cambia la regla: el paso fijo sigue contando
  igual, solo el mundo avanza más lento mientras dura.

### 4.6.1 Que cada golpe se sienta (pedido del dueño, 2026-12-07)

> «¿Se nota cuando le estás pegando a la criatura? ¿Se nota cuando la
> criatura te pega a ti? […] El feedback es lo esencial en los juegos.»

Todo es procedural (resortes y fórmulas), nunca un salto.

**Cuando tú le pegas** (`HitFeedback`):

| Golpe | Pausa de impacto | Retroceso de la cabeza (pico) | Flash en su malla |
|---|---|---|---|
| Débil 1 y 2 | 55 ms | 0,12 × tamaño | blanco, 0,08 s |
| Tercero | 65 ms | 0,18 × tamaño | blanco, 0,08 s |
| Fuerte | 75 + 15 × carga ms (≤ 90) | 0,28 × tamaño | rojo cálido, 0,1 s |
| Flecha o hechizo | — | 0,1 × tamaño (0,2 a tope) | blanco, 0,08 s |

- **El cuerpo reacciona**:
  - Un resorte crítico (ω = 16 rad/s) empuja la cabeza en la dirección
    del golpe. El torso la sigue por la cadena de la columna, así que no
    salta: se va y vuelve en ~0,25 s.
  - La cabeza también se alza (hasta 0,25 rad).
  - El empuje del cuerpo entero (§4.6, `knockback`) sigue igual.
- **El flash**: la malla de la criatura brilla 0,08 s y se apaga con
  fundido. No es un cartel.
- **Partículas y sonido**: ya estaban (chispas por material; sonido
  carnoso, duro o mojado, más grave en el fuerte).
- **Cámara y mano**:
  - El tirón de cámara ya estaba.
  - El arma rebota: la mano va 0,03 hacia atrás y se cabecea 0,1 rad, y
    vuelve en 0,15 s.
- **Número de daño**: §18.5.
- **Al aire**: solo el silbido, sin pausa, rebote ni reacción, para que
  se note la diferencia.

**Cuando ella te pega**:

- Pausa de 60 ms.
- Sacudida de cámara según el daño: 0,015 + 0,0015 × daño rad, con
  tope de 0,06.
- La mano y el arma se desacomodan: 0,05 hacia atrás y 0,04 hacia
  abajo, y vuelven en 0,25 s.
- Viñeta roja breve en el borde con la cuña de dirección (§18.4).
- Sonido de golpe recibido (`SfxKind.hurt`): un golpe sordo y un
  resoplido del viajero.
- **Bloqueado**:
  - El escudo o el arma se sacuden (`blockKick`), con chispas y madera
    o metal.
  - La estamina baja en la barra bajo la mira.
  - Pausa de 40 ms.
- **Parry**:
  - Destello y sonido agudo.
  - **Cámara lenta de 0,2 s a ×0,25**.
  - La criatura recibe el retroceso del fuerte (pico 0,28 × tamaño) y el
    flash, además del tambaleo de la regla.

**Movimiento fluido de la criatura** (`criaturas.md` §4.5.4):

- **La cabeza**:
  - Va hacia su meta con un resorte crítico (ω = 14 rad/s) y un tope de
    360°/s entre giro y cabeceo juntos.
  - Está **estabilizada en el mundo**: cuando el cuerpo gira, el cuello
    lo descuenta, así que la cabeza no se arrastra con él (de ahí venía
    el salto de 60°).
- **El cuerpo**:
  - Gira con una velocidad angular que busca 20 × el error, con
    aceleración ≤ 40 rad/s², un tope de 6 / tamaño rad/s (tamaño ≥ 0,6)
    y nunca más de √(2 × 40 × error), para frenar a tiempo.
    Arranca y frena con suavidad. Quieta, deja de girar: las patas
    plantadas no la siguen.
  - En pelea **encara a su blanco** aunque se mueva de lado o hacia
    atrás (al rodear o al recibir el empuje). Antes se volvía hacia su
    velocidad: daba media vuelta y la cabeza tenía que deshacerla.
- Preparación → golpe → reposo: las poses (alzar la cabeza, agacharse,
  bajar la cabeza) son metas del mismo cuerpo, con sus resortes.

### 4.7 Recibir golpes, vida y cansarse

- El golpe de una salvaje quita vida al jugador (§8.3) menos la
  **armadura** (§6.1).
- Tras un golpe: **tambaleado 0,25 s** (no ataca; puede bloquear y
  esquivar). Un golpe fuerte de salvaje que no bloqueas: 0,6 s.
- **Esquiva** (Ctrl; en el control, la de siempre): un paso rápido de
  2 u en 0,35 s hacia donde caminas (hacia atrás si estás quieto),
  **0,2 s invulnerable**. Gasta **20 de estamina**; agotado no sale.
  La cámara se inclina hacia el lado del paso (y baja un poco) y suena
  un **roce de ropa y aire** (`SfxKind.cloth`).
- Vida 0: «estás cansado», fundido y reapareces en tu fogata o cama sin
  perder nada (`loop_criaturas.md` §14.1). Sales de la pelea y tu
  criatura vuelve contigo.

### 4.8 Salvaje de práctica (`--prueba`)

Para probar todo esto sin buscar una pelea:

- Con `--prueba`, **F6** hace aparecer una salvaje de tierra del lugar
  (la que más sale ahí; si no hay, cualquiera de tierra) a **6 u
  delante** de ti, en el suelo.
- Entra en pelea contigo **de una** (se abre la zona como si la hubieras
  golpeado, sin el golpe): pelea, prepara sus golpes y no huye.
- Sin `--prueba` F6 no hace nada. Solo una a la vez: otra F6 la
  **quita** (§18.16); F8 la cambia por la de ritmo.
- **F7** pone (o quita) el muñeco de práctica: quieto, nunca ataca y
  muestra el daño de cada golpe (§18.5).

## 5. Arco

- Con el arco en la mano, **mantener clic izquierdo tensa** (0,8 s a
  tope; con el complemento *Ojo de halcón*, 0,56 s). **Soltar dispara**
  si la tensión es ≥ **0,2**; menos, no dispara (no gasta flecha).
- Clic derecho mientras tensas: **cancela** sin gastar flecha.
- Tensando caminas al 55 % y la mira se cierra con la tensión.
- **La flecha vuela con física** a paso fijo (`ArrowFlight`):
  - salida: `8 + 42 × tensión²` u/s (0,2 → 9,7; 0,6 → 23; 1 → 50)
    hacia donde miras (§5.0), desde los ojos;
  - gravedad **7 u/s²** (más suave que la real, para que se pueda
    apuntar a ojo);
  - vive **4 s** o hasta tocar el suelo (se clava y se desvanece en
    1 s);
  - toca a una criatura si pasa a menos de su radio (0,4 + 0,5 ×
    tamaño) de su centro.
- **Daño**: `3 + 11 × tensión` (tope 14). Quiebre 1,5. Una flecha a
  tope **tambalea** 0,3 s.

### 5.0 La tensión se siente (dueño, 2026-12-12)

**Bug:** «la flecha siempre sale a la misma fuerza sin importar la
tensión del arco». La tensión sí llegaba al tiro (clic → `BowDraw.step`
→ `_shoot` → `ArrowFlight.shoot`), pero:

- la flecha salía **derecho a la mira**, sin compensar la caída;
- desde la altura de la mano, un tiro casi horizontal toca el suelo a los
  **~0,7 s sea cual sea la velocidad** (lo fija la altura, no la
  salida). Las tres tensiones caían a la vez, pocas u más acá o más
  allá. Ni a tope llegaba a lo apuntado: todas se veían caídas.

**La causa de verdad** (medida en el juego, `--foto-flecha` con
`ALAS_ALCANCE=1`, 2026-12-12; lo de arriba se dedujo con una mano a
1,5 u y no era la escala real):

- el viajero mide ~0,5 u y la flecha sale a ~0,3 u del suelo;
- la cámara de 3.ª persona mira **6–12° abajo** por encuadre, y en 1.ª
  cualquier loma corta la vista;
- la mira (`_aimReach`) tocaba el piso a **~2 u delante del viajero** y
  la flecha iba ahí. 0,2 / 0,6 / 1 caían a **1,1 / 1,6 / 1,7 u**.

**Primer arreglo, reemplazado** (ver «La flecha va a la mira» más
abajo). (`ArrowFlight.aimPoint`, `aimGroundMin` = 12 u): si la mira
solo toca suelo a menos de 12 u del viajero (sin una criatura ni un
muñeco en el rayo), la flecha sale por el rumbo de la vista, **en
horizontal** (o hacia arriba si miras arriba), apuntando a 60 u. Así la
tensión decide hasta dónde llega. Una criatura en la mira, o un suelo a
12 u o más, siguen siendo el blanco.

**Medido en el juego** (3.ª persona, suelo parejo, clic de verdad):

| Tensión | Salida | Antes | Ahora |
|---|---|---|---|
| 0,2 | 10,2 u/s | 1,1 u | **1,3 u** |
| 0,6 | 24,4 u/s | 1,6 u | **31,4 u** |
| 1 | 50 u/s | 1,7 u | **79 u** (1.ª persona: 76 u) |

Fotos en `combate_v19\alcance_arreglo`:

- `alcance_02` / `_06` / `_10`: los tres tiros;
- `tensando_3p` y `tensando_1p`: la barra «Arco» del HUD a media tensión
  y el arco tenso;
- `tenso_tope_1p`: lo mismo a tope.

`notas.txt` anota por tiro la mira, las alturas y dónde cae.

**La flecha va a la mira (dueño, v0.5.2, 2026-12-13).** Queja: «la
flecha sigue saliendo recta, no respeta a dónde estoy apuntando». El
primer arreglo aplanaba el tiro: si miras abajo, la flecha salía recta
igual. Ahora:

- **Siempre va a lo que cruza la mira desde el ojo** (`aimPoint` =
  ojo + vista × alcance): un blanco, el suelo o, si nada, 60 u. Sale de
  la mano hacia ese punto, así se corrige el paralaje entre la mano y el
  ojo. Nunca se aplana: se quitó `aimGroundMin`.
- **Lo del encuadre lo arregla la cámara.** Al tensar, la vista de 3.ª
  persona sube a la de los ojos: `FollowCamera.aimLift` (0–1, sigue a la
  tensión; a pie, montado y en el aire). Con el mouse quieto, la mira
  queda horizontal y deja de tocar el suelo a 2 u.
- **La mira afinada**: donde el rayo toca el suelo se busca con
  bisección. Antes, con pasos de 0,5 u, la mira quedaba hasta 0,5 u más
  allá.
- **La flecha se queda donde cruza el suelo**, no al final del paso. A
  50 u/s un paso es 0,8 u, y quedaba pasada de la mira.
- Montado y cayendo se dispara por el mismo camino (`_shoot`). Cayendo,
  la flecha además hereda tu caída (§17.10.2).
- **Tests** (`arrow_physics_test`, grupo «la flecha va a la mira»; ojo
  a 0,44 u, la mano abajo a la derecha):

| Mira | A tope | A media tensión |
|---|---|---|
| Suelo a 3 u (8,4° abajo) | cae a 0,04 u de la mira | cae a 2,6 u (la mira a 3,0), rumbo −0,1° |
| Suelo a 6,6 u / 14 u | a 0,15 / 0,46 u | cae a 4,2 / 6,0 u, rumbo −0,9° / −0,8° |
| Blanco a 20 u / 60 u | pasa a 0,34 / 0,48 u de la mira | — |
| 30° hacia arriba | pasa a 0,33 u de la mira | mismo rumbo (−0,01°) |

**Además** (`ArrowFlight.aimFor`, `speedFor`):

- **Salida cuadrática**: `8 + 42 × tensión²` u/s. El último tramo de
  la tensión es el que la hace llegar.
- **A tope compensa la caída**: se levanta lo justo (el arco bajo de la
  balística) para caer en la mira. Sale larga y recta: < 4° sobre la
  línea a 40 u.
- **Floja no compensa**: sale derecho a la mira y cae corta.
  La compensación va con tensión² (0,2 → 4 %, 0,6 → 36 %, 1 → toda).
- Una mira en el suelo a 40 u, desde 1,5 u de alto (test
  `arrow_physics_test`): a tope cae a ~40; a 0,6, entre 15 y 32; a 0,2,
  a menos de la mitad que a 0,6. Sin compensar, ni a tope pasaba de 32.
- **Vida 16 s** (antes 12): a 50 u/s la vertical sube ~179 u y tarda
  ~14 s en volver. `ArrowWater.samples` 6 (antes 4): a 50 u/s sigue
  mirando cada ≤ 0,15 u.
- La tensión, 0,8 s a tope, y el daño no cambian (el equilibrio de
  estilos sigue igual). Se ve en el arco (la cuerda y la pose,
  `WeaponPose.bow`) y en el HUD (la barra de tensión, dorada a tope).
- `--foto-flecha` con `ALAS_ALCANCE=1`: tres tiros horizontales por el
  clic de verdad (0,2 / 0,6 / 1) y `notas.txt` anota la tensión, la
  salida y a cuánto cae cada uno.
- **Fuera de una pelea**, una flecha que toca a una salvaje **abre la
  pelea** (primer golpe, §2). A la fauna de caza la caza
  (`pesca_y_cocina.md`).
- Sin flechas: «No tienes flechas» y no tensa.
- Como mucho **24 flechas en vuelo** (todas las PCs): una sola malla
  instanciada.

### 5.0.1 Cazar con arco (dueño, 2026-12-13)

Tres quejas de main, jugando.

**«La receta de la flecha nunca apareció».** La receta existe (palo +
pedernal ×8, se aprende con el arco), pero solo se aprendía al recoger
con `CampController.receive` o al fabricar. El kit de `--prueba`, las
partidas guardadas con el arco ya en la mochila y cualquier
`inventory.add` directo no la enseñaban. Ahora:

- **todo lo que entra a la mochila enseña sus recetas** (en
  `Inventory.onGained`), venga de donde venga;
- **al cargar** (partida o kit de prueba), lo que ya está en la mochila
  enseña lo suyo (`Crafting.learnFromInventory`), con el aviso «Receta
  nueva».

**«Las flechas no les pegan a ciertos animales».** Recorrido por todas
las especies:

| Especies | Antes | Ahora |
|---|---|---|
| Caza: conejo, ciervo, jabalí, faisán, cangrejo, uro, zorro | **no eran blanco**: la flecha las atravesaba siempre (solo se cazaban con el hacha) | blanco con su volumen real |
| Granja salvaje: gallina de monte, oveja, cabra, cerdo | una esfera de medio largo a 0,3 largos del suelo, sin el tamaño del animal: no tocaba la cabeza (oveja, cabra, cerdo) y sobraba delante y detrás de los chicos | el volumen real, a su tamaño |

- **El volumen** (`AnimalHitbox`, `wildlife/domain/AnimalHitbox.cs`)
  sale de las piezas del rig: el torso y la cabeza. Lo largo va en
  esferas del grueso de lo corto, separadas ≤ 0,6 de ese grueso (entre
  dos, el borde baja < 5 %). Orejas, cuernos y patas finas (< 0,05
  largos) no cuentan. El cangrejo, de costado como se dibuja.
- **Una flecha a un animal de caza** cuenta como un golpe del hacha
  (`AnimalDef.hits`: un conejo, una; un uro, cuatro). A la granja la
  mata, como antes.
- **Tests** (`pruebas/Features/Wildlife/AnimalHitboxTest.cs`), las 11
  especies: una flecha a tope desde 10 u al centro del cuerpo pega; una
  justo dentro del borde del lomo pega; una por encima pasa. El ciervo y
  el uro, también en la grupa y el pecho.

**«El loot del animal no queda donde murió».** Iba directo a la mochila,
y lo que no cabía caía a los pies del jugador. Ahora (`HuntLoot`,
`CampController.dropLoot`) cae **donde estaba el cuerpo al morir**,
repartido a ≤ 0,15 u y apoyado en el suelo de ahí. Se recoge con el imán
como todo lo suelto.

- Muerto en el aire: cae al suelo de abajo.
- En el agua: queda en su superficie y flota.
- La granja manda la posición del cuerpo con el pedido `cazar`, y la
  autoridad la devuelve en `ida`.
- Test: muere a 25 u de donde nació y el botín queda a ≤ 0,3 u del
  cuerpo, a la altura del suelo.

### 5.0.2 Tiers de arco (dueño, 2026-12-15)

«Hoy no hay tiers: se hace con madera y cuerda y siempre rinde como uno
bueno». Los arcos siguen los tiers de `progresion_y_automatizacion.md`
§2 (`BowTiers`, `combat/domain/BowTiers.cs`):

| Tier | Arco | Id | Salida (u/s): floja → a tope | Curva | Daño | Se ve |
|---|---|---|---|---|---|---|
| 0 madera | **Rústico** | `arco` (el de siempre y el del armero) | 3 → 30 | tensión² | ×0,8 | madera sola |
| 2 cobre | **Reforzado** | `arco_cobre` | 6 → 40 | tensión^1,7 | ×1 | anillos y puntas de cobre |
| 3 hierro | **Compuesto** | `arco_hierro` | 12 → 52 | tensión^1,4 | ×1,25 | madera oscura, anillos y puntas de hierro |
| 4 ámbar | (más adelante, material raro) | — | — | — | — | — |

- **Salida = tensión × tier** y **la gravedad (7 u/s²) actúa siempre**:
  - el rústico flojo (15 %) cae casi al frente (< 1,6 u desde los
    ojos); a tope y a 30° llega lejos (> 60 u), pero menos de la mitad
    que el compuesto;
  - el compuesto flojo ya sale disparado (> 3,5 u, el triple que el
    rústico) y a tope a 30° pasa las 300 u. Es como el arco de antes (8 →
    50 u/s).
- La mira compensa igual (`aimFor` con el tier): a tope cae en la mira
  con cualquier arco.
- **Daño**: el de la tensión (§5) × el del tier (`Arrow.power`, viaja en
  el JSON como `k`).
- **Recetas de mejora en el banco** (mesa de trabajo), se aprenden con el
  lingote:
  - reforzado = arco rústico + 2 lingotes de cobre + 1 cuerda;
  - compuesto = arco reforzado + 2 lingotes de hierro + 1 cuerda + 1
    resina.
- La receta de la flecha la enseña cualquier arco.
- **Se ve el tier**: en la mano y en el cuerpo (`ResourceMeshes.bowLimbs`
  con el tier) y en el ícono (bandas del metal).
- Tests: `BowTiersTest.cs`.
- Fotos: `--foto-flecha <carpeta> --foto-flecha-tiers` muestra las clavadas
  desde 3 ángulos y dos salvas (rústico y compuesto, tensión 0,2 / 0,4 /
  0,6) vistas de costado.

### 5.0.3 La flecha clavada no se voltea (dueño, 2026-12-15)

«A veces queda bien orientada en la diana y otras queda clavada pero
girada en vertical». Eran dos fallas del dibujo, no de la física:

- Los lugares de la lista de flechas se corren cuando se va una, y la
  clavada no actualizaba su dirección: se quedaba con la de la flecha
  que antes ocupaba su lugar. Ahora **siempre** se dibuja con su
  velocidad; la clavada guarda la del impacto y no se recalcula.
- `Quaternion.fromTwoVectors` dejaba un giro sobre el eje que cambiaba
  según la dirección: las plumas quedaban a veces de costado o abajo.
  Ahora `ArrowPose.rotation`: la punta hacia la velocidad y las plumas
  (+Y de la malla) hacia el arriba del planeta. Sin giro al azar.
- Test: 20 tiros desde varios ángulos a una diana. La clavada apunta
  como la velocidad del impacto, las plumas quedan del lado de arriba y
  otro paso no la cambia (`ArrowPoseTest.cs`).

### 5.1 Flechas fáciles

- **Flechas ×8** con **palo 1 + pedernal 1**, **a mano** (sin mesa ni
  fogata): los dos están en cualquier bosque y orilla.
- Al tocar a una criatura o el suelo, **1 de cada 2 flechas se
  recupera** sola al inventario si pasas a < 3 u en 30 s (sin buscarla:
  aparece en el registro de botín).

## 6. Equipo: 3 casillas

| Casilla | Qué va | Cómo se cambia |
|---|---|---|
| **Armadura** | Una armadura (§6.1) | Seleccionarla en la barra y clic: se la pone y la anterior vuelve al inventario |
| **Mano** | Lo seleccionado en la barra (herramienta o arma) | Como siempre: 1–8 y la rueda |
| **Complemento** | Un complemento (§6.2) | Igual que la armadura |

- La **mano es la barra**: no hay una casilla aparte que duplique la
  barra; lo seleccionado es lo que llevas.
- Las tres se ven abajo a la izquierda, chicas (íconos de 28 px), y en
  el inventario.
- **Mayús + clic** con una armadura o complemento puesto y la mano
  vacía: se lo quita (vuelve al inventario).
- También se cambian en **Esc › Equipo** (`ui.md` §13.7): las 2
  ranuras con sus efectos; clic o arrastrar desde la mochila para
  ponerse y «Quitar» para sacarse una sola.
- Se guarda en `combate.json` del jugador (§12) y viaja en la sala para
  que los demás vean tu armadura (solo el id).

### 6.1 Armaduras

| Armadura (id) | Resta al daño | Extra | Receta |
|---|---|---|---|
| Ropa de viaje (sin nada) | 0 % | — | — |
| Peto de corteza (`peto_corteza`) | 15 % | — | madera 4, fibra 4 · a mano |
| Cota de cuero (`cota_cuero`) | 25 % | — | cuero 4, cuerda 2 · mesa |
| Cota de escamas (`cota_escamas`) | 35 % | caminas 8 % más lento | escama 6, cuero 2, cuerda 2 · mesa |
| Manto de plumas (`manto_plumas`) | 10 % | las caídas hacen la mitad | pluma 8, fibra 4 · mesa |

### 6.2 Complementos (una pasiva)

| Complemento (id) | Pasiva | Receta |
|---|---|---|
| Colmillo (`colmillo`) | +15 % de daño cuerpo a cuerpo | hueso 2, cuerda 1 · a mano |
| Pluma ligera (`pluma_ligera`) | bloquear te sube la postura 30 % menos | pluma 3, cuerda 1 · a mano |
| Brote (`brote`) | la vida empieza a volver tras 2 s (no 5) | hoja 6, resina 1 · a mano |
| Lazo de vínculo (`lazo`) | la habilidad de tu criatura carga 30 % más rápido | fibra 4, escama 1 · mesa |
| Ojo de halcón (`ojo_halcon`) | el arco tensa 30 % más rápido y la flecha cae la mitad | pluma 2, pedernal 2, resina 1 · mesa |

### 6.3 Armas nuevas (mesa de trabajo)

| Arma (id) | Receta |
|---|---|
| Espada de madera dura (`espada`) | madera 3, pedernal 2, cuerda 1 (como v1) |
| Lanza de hueso (`lanza`) | palo 2, hueso 2, cuerda 1 |
| Maza de piedra (`maza`) | madera 2, piedra 4, cuerda 1 |
| Arco (`arco`) | palo 3, cuerda 3, resina 1 (como v1) |

Todas se aprenden al tener cuerda (las de hueso, cuero, escama o pluma,
al tener ese material). Las armaduras y complementos son objetos de
casilla única (`ItemKind.tool`), así se seleccionan en la barra como
cualquier herramienta.

## 7. Criaturas en la pelea

### 7.1 Una sola afuera

- **Solo una criatura afuera a la vez**, contando el ave: si sacas una
  compañera, el ave se va a descansar (vuela lejos con fundido); si
  llamas al ave, la compañera se guarda (`criaturas.md` §7.1,
  `mount.md` §16).
- En una pelea, **V** cambia de criatura (la de afuera se guarda con su
  fundido y sale la otra a tu lado). **Cuesta**: la nueva llega
  **sin carga** de habilidad y no puede cambiarse otra vez en **8 s**.

### 7.2 A pie: tu criatura pelea sola

Su cerebro (`CompanionFightBrain`, §8.2):

- Elige blanco: **la salvaje que tú golpeaste último** (en 3 s); si no,
  la que te ataca; si no, la más cercana. Así **la diriges peleando**.
- Se acerca a su alcance y ataca con su **técnica básica** cada
  **1,6 s** (÷ su rapidez relativa) y con su **segunda técnica** cada
  **5 s**. Sus golpes usan la fórmula de `Combatant` (§8.4) con
  elementos, afinidades y reacciones.
- Cuando una salvaje prepara un golpe contra ella, a veces se aparta
  (**25 %**, más si su aguante está bajo).
- Cansada (aguante 0): se sienta a un lado. La pelea sigue.

### 7.3 Una tecla de órdenes (2026-12-31, reemplaza «la habilidad que tú sueltas»)

El dueño: «no se entiende cuando peleas con tu criatura […] que haya un botón
de darle órdenes rápidas». Ella pelea sola (§7.2) y suelta sola su habilidad;
tú solo tienes **una tecla: Z, o el clic de la rueda**.

- **Mirando a una salvaje: «¡a esa!»**. Va por ella **15 s** o hasta cansarla,
  aunque tú pegues a otra. Si tiene la habilidad lista, la suelta ahí mismo. Sin
  pelea abierta, la abre (hasta 14 u).
- **Sin mirar a ninguna: «¡conmigo!»**. Vuelve a tu lado y no ataca **10 s**.
  Otra vez, la suelta a pelear.
- **Su habilidad**: su técnica más fuerte, y tarda 0,5 s. Se carga en **14 s**,
  **+8 %** por golpe suyo que conecta, **+5 %** por golpe tuyo, **+15 %** por un
  parry tuyo. La suelta **apenas tú tambaleas** a su blanco o, si no pasa,
  después de esperarte **4 s**.
- **Combo**: sobre una tambaleada por ti (parry, fuerte o flecha a tope) hace
  **×1,5** y la **quiebra** 2,5 s. Al conectar, la deja **expuesta 3 s**: tus
  golpes hacen ×1,3 y suman el doble de postura.
- **En pantalla**, junto a su vida: la tecla con lo que haría ahora («¡A esa!»,
  «¡Conmigo!», «¡A pelear!»), qué está haciendo y la barra de su habilidad.
- **Montado**, Z sigue siendo la técnica cargada de la montura (§9).
- En la sala la orden viaja al anfitrión (`f6hab`) y se guarda con el combatiente.
- Código: `src/Features/Combat/Domain/PalOrders.cs`; pruebas `PalTest.cs`; foto
  `--foto-orden`.

### 7.4 Elementos (de v1)

Se conservan las afinidades (débil ×1,5, resiste ×0,5) y las
reacciones de v1, pero los estados duran **segundos**:

- **Mojado** 6 s, **Cargado** 3 s, **Aturdida** = tambaleada 1,5 s.
- **Quemadura** y **Esporas**: 1 de daño por pila cada **2 s** y bajan
  1 pila.
- **Enlodado**: −6 % de rapidez por pila; a 5 pilas, tambaleada 2 s y
  se limpia.
- **Luz**: en la compañera, +1 de aguante por pila cada 2 s.
- Reacciones: Tormenta y Cocer ×1,5; Barro tambalea 2 s; Estallido y
  Combustión convergen (aguante máx. × 0,025 × pilas, tope 70 %);
  Cortocircuito salta 50 % a la salvaje más cercana. Cada reacción
  suma **+10 %** de carga a la habilidad.
- **Zona de agua**: técnicas de agua ×1,25, de fuego ×0,75; terrestres
  lentas (−30 %).

## 8. Las salvajes en la pelea

### 8.1 Atención (agro)

- Cada salvaje lleva una **atención** por blanco (jugadores y
  compañeras): **+daño recibido** de ese blanco, **+5** al que la
  golpea primero, **×0,9 cada segundo**.
- Ataca al de mayor atención; cambia de blanco solo si otro la supera
  en **30 %** (no salta de uno a otro a cada rato).
- Por eso los roles salen solos: quien más pega, más atención recibe.

### 8.2 Su cerebro (`WildFightBrain`)

Estados: **acercarse → preparar → golpe → reponerse → rondar**.

| Estado | Qué hace | Cuánto |
|---|---|---|
| Acercarse | Va hacia su blanco a su rapidez de carrera | hasta llegar a su alcance |
| Preparar (*telegraph*) | Se frena, se agacha, gira hacia el blanco; **marca en el suelo** que se llena | **0,7–1,0 s** (más lenta = más tiempo) |
| Golpe | Se lanza en el arco de su golpe | 0,2 s |
| Reponerse | Abierta: un buen momento para pegarle | 0,8 s |
| Rondar | Se aparta un poco, mira, respira | 0,6–1,6 s al azar (semilla) |

- Dos tipos de golpe, elegidos por la semilla (determinista):
  - **Zarpazo** (cuerpo a cuerpo): alcance 1,4 + 0,6 × tamaño, cono de
    90°, peso 1.
  - **Técnica** (cada 3.er ataque, de su elemento): una marca circular
    de **2 u** donde estaba el blanco, 1,0 s; peso 1,5.
- **Tambaleada**: interrumpe la preparación; no ataca mientras dure.
- Las manadas no atacan todas a la vez: como mucho **2 preparando** al
  mismo blanco; las demás rondan.

### 8.3 Daño de las salvajes

- **Al jugador**: `(5 + 1,8 × nivel) × peso × (1 − armadura)`. Nivel 4,
  zarpazo, sin armadura: **≈ 12**; 8 golpes limpios te cansan.
- Bloqueado: el % de bloqueo del arma (§4.5). Parry: nada.
- **A una compañera**: la fórmula de `Combatant` (§8.4) con el poder del
  golpe (zarpazo 1,0, técnica 1,4).

### 8.4 Stats y daño entre criaturas (de v1)

- Stats de `Combatant.fromGenome` sin cambios (aguante máx., fuerza,
  defensa, rapidez). Nivel de una salvaje: por la semilla, la
  distancia al inicio y su clase (`progreso_doma.md` §5).
- Daño: `max(1, round(fuerza × poder × mult × (1 − defensa%)))`.
  `mult`: afinidad, reacción, agua, **tambaleada ×1,5**, **expuesta
  ×1,3** (solo golpes del jugador), complemento.
- **Rapidez relativa** = rapidez / 8: escala los tiempos de su cerebro
  (entre 0,75 y 1,3).

### 8.5 Después

- Ganar con ella afuera sube el **vínculo**; no hay experiencia ni nivel
  (`criaturas.md` §17.5).
- 1 de cada 3 victorias deja una **pluma** (aves) o una **escama**.
- La tuya vuelve con la mitad del aguante si se cansó; recupera 1 por
  segundo fuera de pelea.

## 9. Montado: las habilidades de la montura

Montado peleas **con la montura**: ella recibe los golpes (su aguante)
y tus clics son sus técnicas.

| Tecla | Qué hace | Recarga |
|---|---|---|
| **Clic izquierdo** | Su **técnica básica** hacia delante: alcance 1,6 + 0,8 × tamaño, cono 90°, poder 1,0 | 0,7 s ÷ rapidez relativa |
| **Clic derecho** | Su **segunda técnica**: la de golpe (proyectil al frente, 12 u) o la de área (radio 3 u alrededor) según la que sepa | 4 s |
| **Q** | Su **habilidad cargada** (la misma carga de §7.3): la embestida (avanza 6 u arrollando lo que toca, poder 1,8, tambalea 1,5 s) | carga |
| **Ctrl** | La montura esquiva (salto lateral, 0,25 s invulnerable) | 0,8 s |

- Los golpes a la montura los resuelve el bloqueo de la montura: **no
  bloquea**, solo esquiva. Por eso montado se pelea moviéndose.
- Montura cansada: **te bajas** solo (salto corto) y ella se sienta a
  un lado. Sigues a pie.
- **El ave** (si la tienes) pelea igual con el viento: Soplo, Cuchilla
  de aire y Picada.
- **Volando**, los clics van hacia donde miras (también hacia abajo):
  el ave puede picar sobre una salvaje del suelo.

### 9.1 Cómo se ve y se lee la pelea montada (pedido del dueño, 2026-12-08)

Las reglas de arriba ya estaban (`ActionFight.mountMove`,
`MountMoves`), y también el jinete con arco, hechizos o espada (§17.10)
y la embestida a > 8 u/s. Faltaba **ver quién pega**: solo se dibujaba
un rayo fino de la montura al blanco.

- **Qué hace cada tecla montado** (depende de lo que llevas en la mano):

  | Tecla | Sin arma | Con arco o bastón | Con espada, mandoble, lanza o maza |
  |---|---|---|---|
  | Clic | Técnica básica de la montura | Tu arco o tu hechizo | Tu tajo desde la silla |
  | Clic der. | Segunda técnica de la montura | Apuntar o la Barrera | Segunda técnica de la montura |
  | Q | Habilidad cargada de la montura | Igual | Igual |
  | Ctrl | La montura esquiva | Igual | Igual |

- **La montura se mueve al pegar** (`MountStrike`, procedural, sin
  memoria por cuadro). Cada golpe tiene tres tiempos: **prepara**
  (30 %, hacia atrás o arriba), **pega** (25 %, rápido) y **vuelve**
  (45 %, suave):
  - **Básica (mordisco o zarpazo, 0,35 s)**: el cuerpo se adelanta
    `0,35 × tamaño` u y la cabeza baja `0,5 × tamaño` u.
  - **Segunda de golpe (0,45 s)**: se encabrita (nariz arriba, la silla
    sube) y suelta al frente.
  - **Segunda de área (pisotón, 0,55 s)**: se alza `0,25 × tamaño` u y
    pisa con la cabeza baja.
  - **Embestida (Q, 0,6 s)**: el cuerpo se lanza `1 × tamaño` u adelante
    con la cabeza baja. Es un empujón visual del cuerpo: el jinete no se
    mueve más allá de lo que siga al lomo (la física de la montura no
    cambia).
  - El **jinete va con el lomo**: el cabeceo del golpe se suma al de la
    silla (`creatureSeatPitch`) y el rebote a `creatureBob`.
  - **La cámara acusa el golpe**: 0,015 rad (básica), 0,02 (golpe), 0,035
    (pisotón) y 0,04 (embestida).
  - El rayo del color del elemento hacia cada blanco sigue igual.
- **HUD montado** (`MountControls.slots`, en pelea): una fila con
  **Clic, Clic der., Q y Ctrl**, cada una con el nombre de lo que hace
  (la técnica de la montura, «Tu arco», «Tu tajo», «Apuntar»…) y una
  barrita de recarga (verde lista, dorada cargando). Q muestra la carga.
  Sin segunda técnica no aparece el clic derecho.
- **Test** (`mount_strike_test`): la curva del golpe; cada golpe se mueve
  > 0,2 u (la embestida > 1,2 u y el pisotón > 0,3 u de rebote) y vuelve a
  cero; qué golpe sale de cada tecla y técnica; la fila del HUD con
  recargas; con arco o tajo, el clic es del jinete.

### 9.2 Que la pelea montada dure y se lea (prueba en release, 2026-12-08)

Con `--prueba`, montado en Nuevefaroles (Nv 1) y F6: la montura se cansaba
en uno o dos golpes («Tu montura está cansada · Sigues a pie») y la pelea
montada duraba un segundo; el lobo salía encimado sobre la montura y una
roca; los nombres de las teclas salían cortados, Q dos veces, y la fila
tapaba la montura y chocaba con los avisos del Códice; al bajarse, la
cámara quedaba dentro del cuerpo de la montura.

- **Aguante montada** (`MountGuard`): el jinete la cubre. Recibe el
  **35 %** del golpe y nunca más del **6 % de su aguante** por golpe
  (5 % desde la segunda prueba, abajo): hacen falta 17 golpes o más para
  cansarla, así una pelea normal
  montado dura 30 s o más (a un golpe cada ~2 s). A pie no cambia nada.
- **Aviso antes de cansarse**: el aguante se ve siempre en una barra
  que baja (panel de la montura). Con **35 %** o menos se pone teja con
  «¡se cansa!» y sale una vez el aviso «Tu montura se cansa · Bájate con E
  o aléjate un rato»; vuelve a avisar si se repone por encima del 50 %.
- **Panel montado a la derecha**, sobre la barra (no al centro):
  nombre y nivel de la montura, su aguante y **una fila por tecla**
  (Clic, Clic der., Q, Ctrl) con el **nombre entero** y su recarga. Cada
  tecla sale una vez: montado no se muestra la fila «Q Habilidad» de
  siempre (la montura es tu criatura y su Q ya está en el panel).
- **F6 montado**: la salvaje de práctica sale a **6 u del borde de la
  montura** (no del jinete) y **en suelo libre**: prueba al frente y
  luego abriendo a los costados (±0,4, ±0,8, ±1,2 rad) y hasta 4 u más
  lejos, sin agua ni rocas o troncos (`obstaclePush` a 1,2 u).
- **Al bajarse** (con E o porque se cansa) la montura **se aparta a tu
  costado** (0,6 × tamaño + 0,7 u, `MountPickup.aside`): el jinete queda
  libre y la cámara no queda dentro de su cuerpo.
- **Test** (`mount_guard_test`): 17 golpes o más con golpes de 8 a 90,
  más de 30 s, el aviso una vez, F6 desde el borde, la montura fuera de
  su cuerpo al bajarse y cada tecla una vez con su nombre.

**Segunda prueba (bc97d2a, montado en el ave en el suelo con F6).**
Bajarse ya funciona y la barra se ve. Fallaba: el lobo salía pegado al
ala; los clics (Soplo) no se notaban y la barra del lobo no bajaba;
quieto, la montura avisaba «¡se cansa!» a los ~20 s; el panel chocaba
con la píldora «En tu ave · V cambiar» y con el radar.

- **F6 en el ave**: el ave no es una criatura y `ridden` daba null, así
  que se medía desde el jinete. Ahora en el ave la salvaje sale **6 u
  más allá de la punta del ala** (envergadura / 2 + 6,
  `MountGuard.birdGap`).
- **Se nota quién pega**: cuando tu montura golpea, sale el número de
  daño (grande), un destello grande en la salvaje, su retroceso y un
  golpe sordo; la barra de la salvaje baja con el daño. Si el clic de la
  montura no alcanza a nadie en pelea, avisa «Fuera de alcance ·
  Acércate: tu montura pega a N u» (la básica llega a 1,6 + 0,8 ×
  tamaño u, en un cono de 45°).
- **Aguante**: tope por golpe **5 %** (antes 6 %) y aviso con **30 %**
  (antes 35 %). Medido en una pelea simulada (salvaje 2 niveles arriba
  que muerde cada ~2,4 s, jinete quieto): avisa pasados los 30 s y se
  cansa pasados los 40 s (antes 26 s y 40 s). Si en el juego avisa
  antes, la montura entró a la pelea sin el aguante lleno.
- **Panel montado**: va en la misma columna de abajo a la derecha que la
  píldora del ave y el radar, arriba de ellas: ya no se pisan.
- **Test** (`action_fight_test`): la pelea montada simulada, quieto,
  avisa pasados 30 s y se cansa pasados 40 s. `mount_guard_test`: F6 en
  el ave fuera de la punta del ala.
- **Registro en `--prueba`** (`prueba_montura.log` en
  `%APPDATA%/alas_del_reino`, y en la consola de debug como `[montura]`):
  cada clic montado (la técnica, la salvaje más cerca del borde de la
  montura, cuántas al alcance y en la mira, y si salió o por qué no:
  sin pelea, montura que no cuenta como montada, cansada, recargando, o
  un arma del jinete en la mano, que hace pegar al jinete y no a la
  montura) y cada golpe que da o recibe la montura (quién, a quién, el
  daño y el aguante antes y después). Así se ve sin abrir el juego por
  qué un clic no hizo daño (`mount_log_test`).
- **A quién le pega la montura** (lo encontró el registro de 06b3a79: la
  salvaje estaba a 0,5–0,8 u, al costado, y el cono de la cámara no la
  veía): el golpe ya no apunta desde la cámara (`MountAim`).
  - Lo que está a menos de 1,2 u del borde de la montura recibe siempre.
  - Si no, el cono se mide **desde la montura**, en el plano del suelo,
    hacia donde mira la cámara (medio ángulo 45°; la embestida, 30°).
  - Si en el cono no hay nadie pero sí al alcance, apunta solo a la más
    cercana.
  - En el ave el borde es la punta del ala: el básico llega a 1,2 u de
    ella (alcance = máx(2,4; ala/2 + 1,2) desde el cuerpo).
  - «Fuera de alcance» solo sale si de verdad no hay nadie al alcance, y
    dice quién está más cerca y a cuánto («La Tortuga sabia está a 3,1
    u»; sin «acércate» desde `ui.md` §12). Test: `mount_aim_test`.

## 10. Noche: las nocturnas

- De noche (nocturnidad > 0,75) las nocturnas territoriales te
  **buscan** a < 30 u y te cargan con el **tajo** de §2.1, sin
  advertir. Si conecta, la zona se abre en emboscada; si falla, se
  reponen y vuelven a cargar.
- La **luz** de una fogata (8 u) o de tu antorcha (5 u) las mantiene
  lejos: no te cargan dentro de ese radio.
- Ya no hay ataque a pie sin zona (v1 §9): todas las peleas son en
  zona y con las mismas reglas.
- Como mucho **2** nocturnas te buscan a la vez.

## 11. Coop (fase 7)

Sin trampas de precisión: **cada PC decide lo suyo** y el anfitrión
lleva la cuenta.

| Qué | Quién | Mensaje |
|---|---|---|
| Salvajes (cuerpo, cerebro, aguante) | Anfitrión | `f7salv` (como v1) + `f6bat` a **10 Hz** mientras hay pelea: aguante, estados, intención (preparar, a quién, cuánto falta) |
| Tus golpes, flechas y habilidades | Tu PC los resuelve contra la salvaje que ve | `f6dano` (zona, salvaje, daño, quiebre, tambalea, elemento, origen) |
| Golpes a ti | El anfitrión avisa la preparación; tu PC decide si bloqueaste, hiciste parry o esquivaste | `f6golpe` (resultado) |
| Tu criatura | El anfitrión piensa su cerebro (como el de las salvajes); tu PC mueve el cuerpo hacia la meta que llega en `f6bat` | `f7comp` (posición) |
| Golpes a tu criatura | Anfitrión | dentro de `f6bat` |
| Entrar y salir | Tú avisas | `f6entra` / `f6sale` |
| Abrir | Tú avisas tu golpe o el tajo | `f6reto` (salvaje, emboscada, aire) |
| Habilidad (Q), técnicas montado, golpes a tu montura, cambiar criatura | Tú avisas | `f6hab`, `f6mov`, `f6mont`, `f6cria` |
| Flechas de los demás | Quien dispara | Pendiente (`f6flecha`): por ahora cada PC dibuja solo las suyas; el daño llega igual por `f6dano` |

- El anfitrión aplica los `f6dano` en orden de llegada; un daño a una
  salvaje ya cansada se ignora.
- Ancho de banda en pelea: `f6bat` ≈ 120 B × 10 Hz por zona.
- Solo, uno mismo es el anfitrión: el mismo código, sin red.
- **Todo el estado es serializable**: `ActionFight.toJson`, `Equipment`,
  la carga de la habilidad y el estado del cerebro de cada salvaje.

## 12. Guardado y migración

- `combate.json` (junto a `criaturas.json`):
  `{v: 2, equipo: {armadura, complemento}, ave: 'domada'|'salvaje',
  hp: {semilla: aguante}}`.
- **Migración**: si no existe y ya hay `criaturas.json` o un inventario
  guardado (una partida vieja), `ave = 'domada'`: **conservas tu ave**.
  Si es una partida nueva, `ave = 'salvaje'` (§14, pregunta 2).

## 13. Presupuesto (60 FPS en una GTX 1060)

| Parte | Draws | ms CPU |
|---|---|---|
| Pared (≤ 2 zonas dibujadas) | 2 | — |
| Marcas en el suelo | 1 (instanciada) | — |
| Efectos (chispas, golpes) | 2 (instanciados, ≤ 200 partículas) | — |
| Flechas (≤ 24) | 1 (instanciada) | ≤ 0,02 |
| Lógica de pelea (3 zonas × 4 salvajes + 4 compañeras) | — | ≤ **0,15** |
| HUD (widgets que cambian ≤ 10 veces por segundo) | 0 | ≤ 0,1 |
| **Total** | **≤ 6** | **≤ 0,3** |

- Las salvajes en pelea usan su cuerpo de siempre con prioridad de
  dibujo y 60 Hz.
- Nada aparece de golpe: pared, marcas y flechas con fundido.
- Test de presupuesto: 600 pasos de la lógica de 3 zonas < 0,15 ms por
  cuadro en promedio.

## 14. Preguntas abiertas (implementadas con la recomendación)

1. **¿Se queda la zona de luz?** Sí, como arena (§3), más baja (4 u) y
   tenue. Ordena el coop, la doma y el final. *Alternativa*: sin pared,
   con un radio invisible (se pierde el «quién está dentro»).
2. **¿Cómo se vuela sin ave?** El ave grande pasa a ser una
   **salvaje cerca de donde apareces** (posada en un alto a 120–260 u,
   según la semilla): **E con 3 bayas** la doma y es tuya (montura
   voladora). Mientras, se camina, se corre y se monta lo que domes.
   Las aéreas del Códice siguen sin montarse (pendiente: necesitan la
   física del ave, otra sesión).
3. **¿La primera criatura según el bioma?** Ya pasa: el Códice reparte
   por bioma (`criaturas.md` §16.2) y el punto de inicio sale de la
   semilla. Se asegura que **a < 150 u del inicio** haya al menos una
   especie **montable de tierra o agua** de ese bioma (la que más
   aparece ahí), para que la primera montura no dependa de la suerte.
4. **Números de postura y aguante** (sin estamina, `mundo_vivo.md`
   §12.3): los de §4.1, §8.3 y §8.4. Meta:
   una salvaje de nivel 4 dura **~25 s** contra ti solo con espada,
   **~12 s** con tu criatura y tú juntos.
5. **Migración**: las partidas viejas conservan su ave (§12).
6. **¿La mano es una casilla aparte?** No: es lo seleccionado de la
   barra (§6). Así no hay dos lugares para lo mismo.
7. **Teclas**: clic izquierdo ataca (mantener: fuerte; con arco:
   tensar), clic derecho bloquea, **Q** suelta la habilidad, Ctrl
   esquiva, V cambia de criatura. Q era el poder de carrera: en una
   carrera sigue siendo el poder (no hay pelea en carrera).
   **Control**: RT ataca (mantener: fuerte; con arco: tensar). LT ya es
   esquivar, así que bloquear y la habilidad con el control quedan
   **pendientes** de elegir botón (al implementar se vio el choque).
8. **Duelos** (`aldeas_y_liga.md` §8): mismas reglas en tiempo real; tú
   también puedes pegarle al equipo rival (es pelea de equipo).
9. **¿Desafiar con clic derecho?** Ya no: el clic derecho es bloquear.
   Se desafía pegando (§2).

## 15. Tests

- Paso fijo: el mismo combo da el mismo resultado a 30 y a 144 FPS.
- Combo: tres golpes encolados, vuelta al 1 tras 0,45 s, tiempos por
  velocidad del arma.
- Fuerte: carga desde 0,28 s, tope a 0,9 s, daño y quiebre.
- Bloqueo y parry: ventana de 0,18 s, cono de 140° sobre el suelo, por la espalda no
  bloquea, spam sin ventana.
- Postura: bloquear la sube, parry la baja, se rompe la guardia al
  llenarse, baja sola tras 1 s; la de la salvaje quiebra y su tope
  sube.
- Arco: tensión mínima, velocidad, gravedad, toca a una criatura, cae
  al suelo, sin flechas no tensa, cancelar no gasta.
- Equipo: poner, cambiar, quitar, ida y vuelta JSON; armadura que
  resta; complementos.
- Pelea: primer golpe tambalea, emboscada, atención y cambio de blanco
  con 30 %, como mucho 2 preparando, tambaleada interrumpe, victoria,
  derrota, la compañera cansada no termina la pelea.
- Compañera: elige el blanco que golpeaste, carga (sola, por golpes,
  por parry), Q a medias no hace nada, combo ×1,5 sobre tambaleada,
  expuesta ×1,3.
- Montura: recargas, cansada te baja.
- Sala: ida y vuelta de `ActionFight`, `f6dano` a una cansada se
  ignora.
- Presupuesto de lógica (§13).

## 16. Cambios

- 2026-12-07 (noche): §17, tipos de arma (espada y escudo, mandoble,
  arco que se siente, bastón y varita) y magia con maná (pedido del
  dueño).
- 2026-12-07 (tarde): sensación Tainted Grail/Skyrim (§0, segundo
  pedido): **estamina** del jugador en vez de postura (§4.1), estocada
  como débil 3, encogerse y retroceder con cada golpe, feedback de
  bloqueo y parry (chispazo, metal, destello, cámara lenta 0,1 s),
  parón 45–70 ms y temblor, sonidos sintetizados por material, silbido
  al aire, número de daño, esquiva con costo, cámara y roce (§4.7) y
  la salvaje de práctica con F6 en `--prueba` (§4.8).
- 2026-12-07: se empieza sin criatura: ave salvaje en su nido (E con 3
  bayas, `mount.md` §16), una sola afuera (sale una compañera → el ave
  descansa), migración por `combate.json` (`'domada'`, `'salvaje'`,
  `'descansa'`) y la **montura del inicio** (§14.3,
  `SpawnTable.starterMount`): a 40–110 u del inicio, la montable de
  tierra o agua con más peso ahí; usa la ranura reservada 7 (las celdas
  usan 0–5), sale a cualquier hora y, domada, no vuelve.

- 2026-12-07: al implementar: los cerebros de las compañeras los piensa
  el anfitrión (§11); el arco no golpea (§4.5); el control aún no
  bloquea ni suelta la habilidad (§14.7); `CombatStore.cs` (§1). En
  pelea, cambiar de criatura durante la espera de 8 s entra al
  terminarla.

- 2026-12-07: **v2, tiempo real** (pedido del dueño). Reemplaza la
  regla «Por fases» de Ecos: el jugador pelea con el arma, arco con
  física, 3 casillas de equipo, compañera con IA y habilidad comandada,
  habilidades de montura, una sola criatura afuera y se empieza sin
  criatura.
- 2026-12-06: v1 «Por fases» y el tajo que abre la emboscada.

## 17. Tipos de arma y magia (pedido del dueño, 2026-12-07)

Estado: **Aprobado** (pedido del dueño; referencia *Tainted Grail: The
Fall of Avalon*). Se implementa por partes, un commit cada una (§17.7).
Todo en 1.ª persona con la mano de la vista y con el feedback de §4.6.

### 17.1 Cómo entra en las 3 casillas

La casilla de **mano** sigue siendo lo seleccionado en la barra (§6).
Para no sumar una cuarta casilla, cada **juego de armas es un solo
objeto** que ocupa las dos manos de la vista:

| Objeto (id) | Mano derecha | Mano izquierda | Clase |
|---|---|---|---|
| Espada de madera dura (`espada`), lanza, maza | el arma | libre (antorcha si la llevas) | una mano |
| **Espada y escudo** (`espada_escudo`) | espada | **escudo** | una mano + escudo |
| **Mandoble** (`mandoble`) | la espada, tomada con las dos | sobre el pomo | dos manos |
| Arco (`arco`) | la cuerda | **el arco** | arco |
| **Bastón** (`baston`) / **Varita** (`varita`) | el bastón o la varita | **mano de hechizos** | lanzador |

`WeaponProfile.kind` (`WeaponKind`: `oneHand`, `shield`, `twoHand`,
`bow`, `caster`) dice cuál es. Con espada y escudo, mandoble, arco o
bastón la antorcha no se lleva (la izquierda está ocupada): se apaga
sola con el aviso «Necesitas la mano izquierda».

### 17.2 Espada y escudo, mandoble

| | Espada | **Espada y escudo** | **Mandoble** |
|---|---|---|---|
| Daño base | 8 | **7** (8 en §4.1, 7 de nuevo con las fases de §18.8) | **9** (era 14, luego 10; §17.8 y §4.1) |
| Velocidad | 1,0 | **1,15** (combo rápido) | **0,7** (lento y pesado) |
| Alcance | 1,8 u | 1,7 u | **2,6 u** |
| Arco | 100° | 100° | **130°** |
| Quiebre | 1,5 | 1,3 | **3** |
| Bloqueo (daño que pasa) | 30 % | **5 %** | 30 % |
| Estamina al bloquear | ×1 | **×0,5** | ×1,2 |
| Ventana de parry (2026-12-31) | **0,22 s** | 0,12 s | **0,10 s** |
| Estamina de los golpes | ×1 | ×0,9 | **×1,4** |

- **La espada sola es la del parry; el escudo, para aguantar** (dueño, 2026-12-31:
  «el escudo en sí es para tanquear»). La espada tiene la ventana más larga y deja pasar
  más si solo la sostienes; el escudo casi no deja pasar nada y su parry es corto. Lanza
  0,18 s, maza 0,12 s, herramientas y antorcha 0,15 s.
- **Escudo**: al bloquear sube el escudo (izquierda) al frente, grande
  en la vista; el golpe bloqueado lo empuja y suena a **madera**
  (`clang` más grave). El parry con escudo es un empujón del escudo.
- **Mandoble**: los tajos son más amplios (la pose barre ×1,3) y se
  toma con las dos manos (la izquierda bajo la derecha). El fuerte del
  mandoble tambalea **0,8 s** (1,4 s a tope).
- Recetas (mesa): espada y escudo = espada 1 + madera 4 + cuero 2;
  mandoble = madera 5, pedernal 4, cuerda 2.

### 17.3 Arco que se siente bien

Sigue §5, y además:

- **Tensar**: el arco va en la **izquierda**, al centro; la derecha
  toma la cuerda y la lleva hacia la mejilla con la tensión.
- **Zoom leve**: tensando, el campo de visión baja hasta **−15 %** a
  tope (`WorldGame.aimZoom`, suave).
- **Mira que se cierra**: un círculo de 4 marcas alrededor de la mira
  que pasa de 26 px a 4 px con la tensión (dorada a tope).
- **Estela**: cada flecha deja una estela corta y clara (las últimas
  posiciones, 0,15 s), en el mismo dibujo instanciado.
- **Se clava**: la flecha que toca a una criatura queda clavada en ella
  (sigue su cuerpo) 3 s y se desvanece; en el suelo, como antes.
- **Al acertar**: sonido de impacto según el material (§4.6), la
  criatura se encoge (§4.2) y un **hit-marker** (una X chica en la
  mira, 0,25 s; dorada si fue a tope).
- **Flechas a la vista**: junto a la mira, «🏹 12» mientras llevas el
  arco (teja si quedan < 5).
- Soltar: tirón de la mano (§4.6) y un **chasquido** de cuerda
  (`SfxKind.bowString`).

### 17.4 Bastón y varita: la mano de hechizos

- Con bastón o varita en la mano, **clic izquierdo** carga el hechizo
  elegido en la **mano izquierda** (mantener) y **soltar lo lanza**.
  Cada hechizo tiene su carga mínima; soltar antes no lanza ni gasta.
- **Clic derecho**: **Barrera** (si la tienes): un escudo de luz al
  frente mientras lo mantienes; bloquea todo lo frontal y gasta maná
  (no estamina). **No hay parry con bastón**: la defensa es esquivar o
  la barrera.
- El bastón también golpea suave si no tienes maná para nada (como un
  palo: daño 5, sin parry). Cada golpe que conecta devuelve **8 de
  maná** (§17.8).
- **Varita**: carga **30 % más rápido** y el hechizo hace **−20 %**.
  **Bastón**: normal, y +10 u de alcance a los proyectiles.
- Recetas (mesa): bastón = palo 3, resina 2, pedernal 1; varita =
  palo 1, resina 2, pluma 1.

### 17.5 Maná y elegir hechizo

- **Maná** 0–100, barra azul bajo la de estamina (solo con bastón o
  varita, o si no está llena). Vuelve **6/s** tras **1,5 s** sin gastar
  (lento a propósito) y **+8** por cada golpe del bastón o la varita que
  conecta (§17.8).
- **Los hechizos se aprenden** con pergaminos (`pergamino_<id>`,
  objetos del inventario): tener el pergamino = conocerlo. Se hacen en
  la mesa con hoja 4, resina 1 y algo del elemento (§17.6).
- **Elegir**: **R** pasa al siguiente hechizo conocido, **Mayús+R** al
  anterior; el elegido sale junto a la mira con su nombre y su costo
  (gris si no alcanza el maná).
- Se guarda en `combate.json`: el maná y el hechizo elegido.

### 17.6 Los hechizos

Carga = cuánto hay que mantener; con más carga (hasta 1 s) los de daño
hacen hasta ×2. Todos con **sonido sintetizado propio** y **efecto
visual** (chispas del color del elemento en la mano mientras carga, el
proyectil o el anillo, y un estallido al llegar).

| Hechizo (id) | Tipo | Maná | Carga | Qué hace |
|---|---|---|---|---|
| Impulso (`impulso`) | movimiento | 25 | 0,2 s | salto largo: te lanza hacia donde miras (8 u adelante, 4 arriba); espera 3 s |
| Paso fugaz (`paso_fugaz`) | movimiento | 20 | 0,1 s | blink: apareces hasta 6 u adelante (no atraviesa paredes ni el suelo); espera 2 s |
| Caída lenta (`caida_lenta`) | movimiento | 15 | 0,2 s | 6 s cayendo a 2 u/s como mucho, sin daño de caída |
| Curar (`curar`) | soporte jugadores | 35 | 0,8 s | +20 de vida a ti y a los jugadores a < 6 u; espera 12 s |
| Aura escudo (`aura`) | soporte jugadores | 40 | 0,8 s | a ti y a los jugadores a < 6 u: absorbe 15 de daño por 8 s; espera 20 s |
| Sanar criatura (`sanar`) | soporte criaturas | 30 | 0,6 s | +35 % del aguante de tu compañera (a < 20 u); espera 10 s |
| Vigor (`vigor`) | soporte criaturas | 30 | 0,6 s | tu compañera: +20 % de daño 8 s y su **próxima habilidad (Q) ×1,5**; espera 15 s |
| Bola de fuego (`fuego`) | daño | 20 | 0,3 s | proyectil, daño 10 (×2 cargado), **quema** (1 pila) |
| Lanza de hielo (`hielo`) | daño | 20 | 0,3 s | proyectil, daño 8, **ralentiza** 40 % por 3 s |
| Rayo (`rayo`) | daño | 25 | 0,4 s | instantáneo a lo que miras (< 18 u), daño 11, **encoge** 0,4 s y deja **cargada**; sobre mojada: **Tormenta** |
| Puño de tierra (`tierra`) | daño | 25 | 0,5 s | onda al frente (cono 60°, 5 u), daño 8, **empuja** 3 u, quiebre ×3 |
| Ola (`agua`) | daño | 15 | 0,3 s | proyectil, daño 8, **moja** y **apaga** la quemadura; sobre cargada: **Cortocircuito** |
| Barrera (`barrera`) | defensa | 12/s | — | clic derecho mantenido (§17.4) |
| Soplo (`soplo`) | movimiento | 15 | 0,1 s | cono de viento de 14 u: llena velas y empuja lo que flota, sin daño (`balsa_y_viento.md` §5); espera 0,8 s |

- Los de daño **abren pelea** como un golpe (§2) y pasan por la
  **afinidad** de elementos (§7.4: fuego a planta pega más, a agua
  menos; el fuego pierde 25 % en zona de agua) y por las **reacciones**
  (§5.2): mojar con la Ola y luego el Rayo es **Tormenta** (×1,5 y
  tambalea 1,5 s); cargar con el Rayo y luego la Ola es
  **Cortocircuito** (salta a la salvaje más cercana). Si el jugador
  tiene criatura afuera, la reacción le carga la habilidad como una
  suya.
- **Coop**: curar y el aura viajan como mensaje (`CombatNet.spell`: id,
  dónde, carga) y cada PC aplica lo suyo; el aura se guarda en el
  estado del jugador (serializable). El daño a salvajes va por el
  anfitrión como cualquier golpe.
- Recetas de pergaminos: hoja 4 + resina 1 + fuego: brasa (o pedernal 2)
  · hielo/agua: fibra 2 · rayo: pluma 2 · tierra: piedra 4 · movimiento:
  pluma 1 · soplo: fibra 4 · curar/aura/sanar/vigor: baya 4 · barrera: piedra 2. Se
  aprenden al tener resina. Los pergaminos son de 1 por casilla.

### 17.6.1 Cómo quedó (parte 3)

- **R / Mayús+R** eligen hechizo **solo con bastón o varita en la
  mano**; sin ellos, Mayús+R sigue siendo reaparecer (prueba).
- **Varita**: daño 2, sin parry; **bastón**: daño 4, alcance 1,8, sin
  parry. Con el hechizo elegido sin maná (y sin cargar), el clic pincha.
- **Rayo**: instantáneo a lo que miras (la misma puntería de las
  flechas); **tierra**: cono frente a ti, quiebre ×3 y empuje de 3 u en
  0,25 s; **fuego, hielo, agua**: proyectiles rectos a 22 u/s por 1,4 s
  (+10 u con bastón), con estela de chispas del color del hechizo. El
  fuego a carga completa deja 2 pilas de quemadura.
- **Hielo**: la salvaje corre ×0,6 durante 3 s (`Fighter.slow`, en la
  sala). **Vigor**: `Fighter.vigor` (+20 % a sus golpes) y
  `boostNext` (×1,5 a su próxima Q o a la cargada montada), en la sala.
  Vigor fuera de pelea no se lanza (devuelve el maná).
- **Sanar** fuera de pelea repone el aguante guardado de tu criatura
  afuera (a < 20 u); sin criatura cerca o ya entera, no se lanza.
- **Paso fugaz**: avanza de a 0,5 u y se detiene ante una loma más alta
  que 0,6 u o un obstáculo (`FlightWorld.obstaclePush`); en el suelo
  queda pegado al suelo. **Impulso**: cae con subida 9 u/s y 8 u/s
  adelante. **Caída lenta**: 6 s sin bajar más rápido que 2 u/s y sin
  daño de caída.
- **Aura**: absorbe antes que la vida; se guarda en `combate.json`
  (`aura`: lo que queda y su tiempo) con el maná (`mana`) y el hechizo
  (`hechizo`). **Barrera**: para todo golpe frontal (cuenta como
  bloqueado para la sala), sin gastar estamina; destello azul y metal
  agudo.
- **Mano**: la izquierda abierta con una luz del color del hechizo que
  crece y titila con la carga; con la Barrera, al centro y aplastada de
  frente. **HUD**: barra de maná azul bajo la de estamina (con bastón o
  varita, o si no está llena) y el hechizo con su costo a la izquierda
  de la mira (gris si no alcanza).
- **Coop**: `CombatNet.spell` es `f6hech` (`s` id, `p` dónde, `c` carga,
  `z` la zona si es para la criatura).
- Pendiente: los otros jugadores no ven tus proyectiles (como las
  flechas) ni tu luz en la mano; la vista en 3.ª persona no la muestra.

### 17.8 Equilibrio: fácil de entrar, difícil de dominar (2026-12-07)

Pedido del dueño: los hechizos estaban rotos frente al arco y las
espadas; **los cuatro estilos valen lo mismo** y ninguno es la opción
obvia. La magia no domina en daño: lo que la hace distinta es la
utilidad, y la paga con maná, carga y esperas.

**Pocos hechizos, bien hechos.** Hoy se aprenden **6** (uno o dos por
tipo): **Impulso** (movimiento), **Curar** (jugadores), **Vigor**
(criatura), **Ola** y **Rayo** (daño, que se combinan) y la
**Barrera** (defensa, clic derecho). Los otros 7 siguen en el catálogo
(`Spells.all`) sin receta de pergamino: llegan más adelante, uno a uno.
`--prueba` conoce solo los activos.

**Números comparables por estilo** (`StyleBalance`, simulado con las
clases de verdad a paso fijo, 30 s contra un blanco quieto al alcance,
sin defensa ni afinidad, con el mejor ritmo de cada uno; incluye
agotarse y recuperar estamina o maná):

| Estilo | Daño/s sostenido | Alcance | Defensa | Riesgo | Costo |
|---|---|---|---|---|---|
| Espada y escudo | **14,6** (§18.8) | 1,7 u | la mejor: pasa 5 %, estamina ×0,5; parry corto, 0,12 s | bajo: siempre puede cubrirse | estamina ×0,9 |
| Mandoble | **14,9** (§18.8) | 2,6 u, arco 130° | floja: pasa 30 %, parry 0,10 s | alto: lento, se compromete | estamina ×1,4 |
| Arco | **13,0** (a tope cada 0,8 s, y espera cuando se agota) | hasta ~60 u | ninguna: esquivar | medio: cerca es débil | flechas (1 de 2 vuelve) |
| Bastón y magia | **13,5** (Ola a tope mientras alcance + pinchar) | 22–40 u (hechizos), 1,8 u (palo) | Barrera (maná) y esquivar; sin parry | alto: cargar te frena ×0,5 y un golpe corta la carga | maná: 6/s y +8 por golpe |
| Media | **14,0** (2026-12-07, con la estamina de §4.1 y las fases de §18.8) | | | | |

Un test (`StyleBalanceTest.cs`) pide que **ningún estilo se
aleje más de ±15 %** de la media. Si se cambia un número de arma,
hechizo, estamina o maná, el test dice si rompió el equilibrio.

**Lanzar es arriesgado:** mientras cargas caminas a la mitad; si te
pegan cargando **pierdes la carga** (no el maná); los de apoyo tienen
**espera** (Curar 12 s, Vigor 15 s, Impulso 3 s) y sus números son
modestos (Curar +20, Aura 15 de escudo).

**Fácil de entrar: los mismos controles para todos los estilos.**
Clic ataca o lanza · mantener carga (el fuerte, el arco, el hechizo) ·
clic derecho bloquea, apunta (arco) o levanta la Barrera · Ctrl
esquiva · R cambia de hechizo (solo con bastón o varita). Nada más:
un novato pelea bien al minuto.

**Difícil de dominar: el tiempo y la lectura, no los menús.**
- **Parry perfecto** (ventana de cada arma) y **esquiva justa**.
- **Cancelar con la esquiva**: la esquiva corta el reposo de un golpe o
  la carga del fuerte (no la preparación ni el golpe ya lanzado) y la
  carga de un hechizo.
- **Tiro a tope** (tambalea 0,3 s); el tiro a la cabeza queda para
  después (hace falta saber dónde está la cabeza de cada plan).
- **Combinar elementos**: Ola → Rayo (Tormenta), Rayo → Ola
  (Cortocircuito), y las técnicas de tu criatura sobre lo que dejan.
- **Mezclar**: el bastón pincha entre hechizos para recuperar maná.

### 17.9 Tercera persona (pedido del dueño, 2026-12-07) — **Aprobado**

El juego es en 1.ª persona, pero al **montar** pasa a 3.ª y todo el
combate tiene que verse y sentirse igual de bien ahí.

- **Cámara a pie:** hoy hay 1.ª y 3.ª (`firstPersonAmount`). El combate
  ya funciona en las dos (los golpes salen de `_eye`/`_lookDir`, no de
  la mano); falta que el **cuerpo** lo muestre.
- **El cuerpo del viajero anima cada acción** (con fórmulas, como la
  mano de la vista, sin esqueleto nuevo): el tajo débil y el fuerte
  (hombro y codo derechos siguen `WeaponPose`), el escudo arriba (brazo
  izquierdo al frente), tensar el arco (brazo izquierdo extendido, el
  derecho a la mejilla), cargar el hechizo (palma izquierda al frente
  con la luz del elemento) y la esquiva (agacharse y rodar).
- **Apuntar en 3.ª:** al tensar el arco o cargar un hechizo la cámara
  se pone **sobre el hombro** (se acerca y corre a la derecha ~0,4 u) y
  la mira del arco sale al centro; el hit-marker, los números de daño,
  el parón y las chispas no cambian.
- **Montado:** las mismas teclas (§17.10); el jinete anima disparar o
  lanzar sobre la montura.
- `--prueba`: la tecla de cámara (la de siempre) deja probarlo a pie.

**Cómo quedó (parte 1, 2026-12-07): el cuerpo a pie y la cámara sobre
el hombro.**

- **Brazos con IK de dos huesos** (`ArmIk`, Dart puro). Cada mano va a
  su meta y el codo sale hacia un polo (abajo, afuera y atrás), así no
  cruza el pecho. Lo que lleva en la mano se orienta solo: su −Y por
  donde apunta y su +X por su lado ancho.
- **Las metas** (`BodyArms`, Dart puro, en los ejes del tronco):
  - **La derecha** sigue la pose del golpe de la vista de 1.ª persona
    (`HandView.bladeForBody`): la guardia delante del pecho a la derecha,
    más el corrimiento de la mano ×0,35, y la hoja por la misma dirección
    que en la vista. Así el tajo, el fuerte y la estocada se leen igual
    en las dos cámaras.
  - **Escudo**: delante del pecho; al cubrirse sube y se adelanta.
  - **Mandoble**: la izquierda en el mango, 0,022 debajo de la derecha.
  - **Arco**: el tronco de lado (−0,45 rad a tope) y la izquierda tendida
    hacia la mira, que baja con la vista. El arco va casi vertical y la
    derecha va de la cuerda a la mejilla según la tensión.
  - **Bastón o varita**: la palma izquierda al frente al cargar, con la
    luz del elemento.
  - El tronco gira con el tajo (0,3·giro, tope 0,5 rad).
- **Lo que se ve**: las mismas mallas de la vista a la escala del modelo
  (espada, espada y escudo, mandoble, lanza, maza, arco, bastón,
  varita). Las herramientas y la antorcha siguen con su animación.
- **Sobre el hombro**: al tensar el arco o cargar un hechizo en 3.ª
  persona, la cámara se acerca un 45 % y se corre 0,4 u a la derecha
  (`FollowCamera.shoulderAim`). El punto al que mira se corre igual, así
  la mira queda al centro. En 1.ª persona no cambia nada.
- **Parte 2 (con §17.10)**: montado con arco o bastón, el cuerpo del
  jinete usa las mismas metas (tensar, palma con la luz). La esquiva ya
  rueda con el cuerpo (`TravelerModel`).
- **Test**: `arm_ik_test` (la mano llega, el codo al polo, el objeto
  apunta) y `body_arms_test` (guardia, tajo de derecha a izquierda,
  arco, escudo y mandoble). La vista de prueba está en
  `cuerpo_3p.png`, en las notas de la fase 6.

### 17.10 Combos con tu criatura en el aire, en tierra y en el agua (pedido del dueño, 2026-12-07) — **Aprobado**

El ejemplo del dueño: vuelas en el ave, ves un volador debajo, **te
sueltas en pleno vuelo**, caes en picada **disparando hacia abajo**, el
enemigo herido te persigue, **silbas** y el ave te **atrapa en el
aire**, y sigues peleando montado. Lo mismo en tierra y agua.

1. **Soltarse en el aire**: la tecla de bajarse (E) volando te suelta;
   caes con la física de caída de siempre (paso fijo) y el ave sigue
   cerca, planeando en círculo bajo ti.
2. **Armas en caída libre**: el arco y los hechizos funcionan cayendo;
   las flechas **heredan la velocidad de caída**. Al tensar en el aire,
   **tiempo bala** opcional: 0,5 s a 0,4× de velocidad, cuesta 20 de
   estamina, una vez por caída.
3. **El ave te atrapa**: **X** (silbar) en el aire y el ave baja en
   picada y te recoge **sin daño de caída**. Ventana generosa (llega si
   silbas con > 1,2 s de caída por delante); tarde, caes con el daño de
   siempre. Silbar en el último medio segundo o sobre el enemigo es el
   rescate **justo** (destello y sonido, §6).
4. **Pelear montado**: la montura ataca con su habilidad (§9, clic, clic
   derecho y Q de siempre); el jinete **dispara el arco o lanza
   hechizos** montado con las mismas teclas (con espada, tajos
   laterales). **Embestir** con la montura a > 8 u/s hace daño (peso ×
   rapidez). Los **voladores salvajes** persiguen y atacan en el aire.
5. **En tierra**: saltar desde la montura al galope con un **ataque en
   caída** (clic en el aire: golpe hacia abajo ×1,5) y silbar para que
   te recoja al correr. **En agua**: saltar desde la montura acuática y
   volver a montarla nadando (X).
6. **Recompensa**: golpe en caída, tiro en el aire y rescate justo dan
   **+25 % de daño** al siguiente golpe (o el rescate, un destello y
   sonido propio) para que se sienta que lo hiciste bien.

Reglas: mismas teclas de siempre; el dominio es el tiempo; equilibrado
con §17.8 (los extras no pasan del +25 %); 60 FPS; el estado (cayendo
de la montura, tiempo bala usado, ave en camino) se serializa para el
coop. `--prueba` trae el ave domada y un **volador de práctica**.

**Cómo quedó (parte 1, 2026-12-07).**

- **Ya estaba en `Ride`** (`mount.md`): E en vuelo te suelta con la
  velocidad del ave, que da vueltas a tu lado; X cayendo la llama y te
  atrapa en el aire sin daño de caída. Nuevo: si viene de lejos acelera
  (hasta 60 u/s) para llegar a tiempo, y X cayendo llama siempre al ave,
  aunque tengas una compañera afuera.
- **`AerialCombo`** (Dart puro, se serializa: `cae`, `bala`, `silbo`,
  `extra`) lleva la caída, el tiempo bala, el silbido y el +25 %.
  - **Tiempo bala**: al empezar a tensar o cargar cayendo, 0,5 s a 0,4×,
    cuesta 20 de estamina, una vez por caída, si quedan ≥ 0,8 s de caída.
  - **Silbido**: el tiempo hasta el suelo sale de la misma caída libre
    de `FlightPhysics` (gravedad 7, velocidad final 12). Con ≥ 1,7 s es
    normal; entre 1,2 y 1,7 s, o con una salvaje debajo (a < 4 u de
    lado), es el **rescate justo**; con < 1,2 s, tarde. Cuenta el primer
    silbido.
  - **Rescate justo**: destello, campanada, cámara lenta 0,3 s y el
    +25 % al siguiente golpe.
- **Flechas cayendo**: heredan tu velocidad. Si aciertan, es un **tiro
  en el aire** (+25 % al siguiente golpe).
- **Golpe en caída**: un tajo bajando a > 3 u/s pega ×1,5 (aguante
  ×1,3). Si toca, +25 % al siguiente golpe. Los +25 % no se suman: es
  uno a la vez y se gasta en el siguiente golpe que da.
- **Jinete con arco o bastón**: montado con arco o bastón en la mano,
  el clic y el clic derecho son del jinete (tensar y apuntar, cargar y
  la Barrera). Q sigue siendo de la montura. Con otra arma, la montura
  pelea como siempre (§9).
- **Embestir**: dentro de una pelea tuya, la montura a > 8 u/s pega
  peso × rapidez × 0,9 a lo que toca, una vez por segundo a cada salvaje.
**Parte 2 (2026-12-08).**

- **Jinete con espada** (y espada y escudo, mandoble, lanza, maza):
  montado, el clic es **el tajo del jinete** desde la silla, con
  **+0,6 + 0,5 × tamaño de la montura** de alcance (la silla te sube y
  te aleja del suelo). No hay bloqueo montado: el clic derecho y Q
  siguen siendo de la montura. El cuerpo en 3.ª persona y la mano de la
  vista llevan el arma montado, como a pie.
- **En tierra, te recoge al correr**: a pie con una montura de tierra
  afuera, **X** la llama a recogerte (acelera ×6). Si en 8 s llega a la
  distancia de montar, **te monta sola** («¡… te recogió!»). Sirve para
  saltar de la montura al galope, pegar en caída y que te levante.
  Mientras viene corre a tu **costado** (a `0,3 × tamaño` u), no a su
  puesto de seguir: ese queda detrás a ~`1,1 × (1,5 + 1,2 × tamaño)` u,
  fuera del alcance de montar (`1,2 + 1,6 × tamaño`, medido al centro
  del cuerpo), y antes del arreglo del 2026-12-08 nunca llegaba.
- **En el agua, volver a montar nadando**: lo mismo con una montura de
  agua mientras nadas.
- El «viene a recogerte» dura 8 s y no se guarda: al cargar no hay
  silbido en curso.
- **Parte 3 (2026-12-08)**: las voladoras salvajes que persiguen en el
  aire y la voladora de práctica de `--prueba` (F6 volando): ver
  §18.19.

### 17.7 Partes (un commit cada una)

1. Espada y escudo y mandoble (§17.1–17.2), con su mano de la vista.
2. El arco de §17.3.
3. Bastón, varita, maná, pergaminos y los hechizos de §17.4–17.6.
4. `--prueba` trae todo: espada y escudo, mandoble, arco, bastón,
   varita, y conoce los hechizos activos (§17.8). Los 13 pergaminos no cabían en
   la mochila (39 de 40 casillas ya iban ocupadas), así que en
   `--prueba` los hechizos se conocen sin pergamino, y la mochila tiene
   48 casillas (una fila más) para que entren las armas y quede lugar.

## 18. Encuentro continuo y ataques que se ven venir (pedido del dueño, 2026-12-07)

«Sigue mostrándose como si estuviéramos en el combate por turnos.» La
pelea es un **encuentro continuo en el mundo**, no una sala. La zona
(§3) sigue existiendo por dentro (quién está, el coop), pero no se
anuncia.

### 18.1 Sin carteles de turnos

- Fuera: los carteles «¡Pelea!», «¡Emboscada!», «Entraste a la pelea»,
  «Te retiraste», «¡Ganaste!», «La pelea terminó», «¡Combo!»,
  «¡Parry!», «¡Guardia rota!» y las pistas de estado («Peleas solo · V
  saca a tu criatura»…). El registro de la izquierda tampoco se
  muestra.
- La **pared de la zona** no se ve; solo aparece tenue cuando estás a
  menos de 3 u del borde (para que sepas que de ahí no pasa).
- Arriba, en vez de una tarjeta con nombres y niveles: una **barra
  discreta** (aguante y postura, sin tarjeta) de la salvaje que te
  ataca o a la que le pegaste; «Quebrada» solo cuando lo está.
- Lo demás se lee **en el cuerpo**: la pose de la preparación (§18.2),
  el destello, el retroceso, las chispas y los números de daño.
- **Tus barras** bajo la mira: vida (crema, roja si baja), estamina
  (verde) y maná (azul, con bastón o varita); se ven en pelea o cuando
  no están llenas.

### 18.2 Patrones por especie (como Monster Hunter, en 1.ª persona)

Cada salvaje tiene **2 o 3 ataques propios** que repite en un orden
fijo (su patrón): el jugador lo aprende y reacciona. Cada ataque tiene
**preparación legible en el cuerpo → golpe → recuperación** (la
ventana para castigar).

| Ataque | Preparación (s) | En el cuerpo | Alcance | Peso | Recuperación (s) |
|---|---|---|---|---|---|
| **Mordida** | 0,45 | echa la cabeza atrás; brillo blanco en la boca | su zarpazo ×1 | 0,8 | 0,55 |
| **Zarpazo en barrido** | 0,65 | se agacha y se carga a un lado; brillo naranja en las garras | ×1,25, arco 160° | 1,1 | 0,7 |
| **Embestida** | 0,9 | baja la cabeza y raspa el suelo; brillo rojo | se lanza 4 u | 1,4 | 1,0 |
| **Salto** | 0,8 | se agacha hondo; brillo violeta | cae a 5,5 u | 1,3 | 1,1 |

- Patrón por especie (fijo por especie, igual en todas las PCs): la
  mordida siempre; las de tamaño ≥ 1 suman el zarpazo; según la especie,
  la embestida o el salto. Ej.: mordida → zarpazo → embestida.
- Las preparaciones se escalan con la rapidez (`rel`) como antes; la
  técnica elemental (cada 3.º, §7.4) sigue y prepara con su brillo del
  elemento.
- **De frente y en cuadro**: la salvaje se acerca hasta su alcance (no
  más), prepara quieta y de cara al blanco, y entre ataques da un **paso
  lateral lento** manteniendo la distancia. **Nunca** se mete a menos
  de su radio + 0,6 u del jugador (ni en la embestida: frena antes), así
  no se pega a la cámara ni lo atraviesa.
- La salvaje de práctica (F6) es de **tamaño mediano** (0,8–1,3) y usa
  su patrón de 2–3 ataques.

### 18.3 El golpe se resuelve contra lo que llevas

| Estilo | Defensa | Se ve y se oye |
|---|---|---|
| Espada y escudo | bloqueo (pasa 5 %) y parry 0,12 s | el golpe pega en el **escudo**, que se sacude; chispas y madera. El parry **empuja con el escudo** |
| Mandoble | bloqueo flojo (pasa 30 %) y parry 0,10 s | el golpe choca contra la **hoja**, que retrocede; chispas de metal |
| Arco | **sin bloqueo ni parry**: esquiva (paso rápido con invulnerabilidad) | clic derecho **apunta** (zoom y mira); la esquiva suelta la cuerda sin gastar la flecha (antes lo hacía el clic derecho) |
| Bastón / varita | **sin parry**: esquiva o Barrera | la Barrera absorbe con destello azul |

El HUD y las pistas no ofrecen la defensa que no aplica.

### 18.4 Recibir un golpe

Sin tapar la escena: **sacudida** de cámara y mano, **viñeta roja breve
en el borde** (0,35 s; nunca un velo en toda la pantalla) y una **marca
de dirección** en el borde que indica de dónde vino.


### 18.5 Que se vea bien lo nuevo y el muñeco de práctica (prueba en juego, 2026-12-07)

- **Íconos dibujados** (`IconAtlas.cs`), sin hexágonos con letra:
  - espada y escudo: escudo redondo y espada cruzada;
  - mandoble: hoja larga y ancha;
  - bastón: vara con gema azul;
  - varita: con estrella dorada;
  - pergaminos: un rollo con el sello del color de su hechizo.
- **Arco en 1.ª persona**: lo arma la mano, no una malla fija.
  - Dos brazos curvos que se doblan con la tensión (las puntas van
    atrás 0,03 × escala y adentro un 10 % a tope).
  - Una cuerda clara que va de las puntas al puño derecho: recta en
    reposo y en V hacia la mejilla al tensar.
  - Una flecha montada (astil, punta y plumas rojas) mientras se tensa.
  - La malla del arco en el mundo también es más curva y su cuerda se
    ve.
- **Hechizos que se leen**:
  - Colores saturados con el canal más fuerte ≤ 1,4; pasar de ahí lava
    el color a blanco:
    - fuego: rojo y naranja, con núcleo amarillo;
    - hielo: celeste;
    - rayo: violeta con núcleo blanco;
    - tierra: café, con polvo;
    - agua: azul;
    - curación: verde;
    - apoyo: dorado.
  - El proyectil nace a 1 u delante y abajo de la vista. Así el destello
    no tapa el centro y se lo ve salir.
  - En vuelo deja un **núcleo** grande y claro más la estela de su color.
  - Al chocar, un estallido de dos capas: su color y su núcleo (la tierra
    suma polvo).
- **Mano de hechizos**: abierta, con la palma arriba, cuatro dedos en
  abanico y el pulgar (no un puño). Los dedos se abren más al cargar.
  - La luz es más grande (×1,6) y con un halo translúcido.
  - El color se lleva a que su canal más fuerte valga 1: saturado, no
    pastel.
- **Muñeco de práctica (F7, solo `--prueba`)**:
  - Aparece un poste con saco de paja a 3 u delante, en el suelo. Otra F7
    lo quita.
  - Nunca se mueve, nunca ataca, nunca se cansa (vuelve a estar entero
    tras cada golpe) y no se tambalea ni se quiebra. Así el número es el
    del golpe solo.
  - Cada golpe pasa por la misma cuenta que una salvaje de nivel 1 sin
    defensa ni elemento (×1): combo, carga, hechizos, estados y
    reacciones (mojar y luego rayo da Tormenta ×1,5).
  - Tras 4 s sin golpes se le van los estados.
  - Lo tocan todas las armas: cuerpo a cuerpo, flechas (se clavan),
    proyectiles, rayo y tierra.
  - Se mece al recibir.
  - No entra en ninguna pelea ni va por la red.
  - Más adelante puede ser un objeto construible de la base (fase 9).
- **Números de daño**: cada golpe tuyo (al muñeco o a una salvaje en
  pelea) muestra su número junto a la mira.
  - Sube y se apaga en 1 s.
  - Dorado y más grande si fue a tope o con reacción.

### 18.6 Ajustes tras probar a1d968a (2026-12-07)

- **Partículas de la técnica**:
  - Colores saturados con el canal más fuerte ≤ 1,4 (antes se lavaban a
    blanco o rosa).
  - Estallidos chicos y suaves.
  - **Nunca en la cara de la cámara**: cada chispa se achica y se
    desvanece entre 1,4 u y 0,5 u de la cámara. Más cerca no se dibuja;
    a lo sumo, un borde.
- **Brillo de preparación**:
  - Más grande (0,1 a 0,26) y pulsando a 6 Hz.
  - En la embestida y el salto, además, una **estela de destellos en el
    suelo** que va de la salvaje hacia donde va a caer. Así el patrón se
    lee de un vistazo.
- **No llena el cuadro**:
  - Al dar su golpe avanza solo hasta su alcance: se queda a la
    distancia mayor entre el 85 % de su alcance y `minGap`.
  - La embestida y el salto también paran ahí, así que el jugador le
    sigue viendo la cabeza.


### 18.7 El arco se lee y la manga no se estira (prueba de 01d8d37, 2026-12-07)

**El arco**. Seguía viéndose como un palo recto vertical y el dueño vio
que «al tensar, es como si el modelo girara a la izquierda».

- **Causa**: la curva y la cuerda iban en el plano de la vista (hacia la
  cámara); de atrás era una raya. Además, la mano izquierda se corría con
  la tensión.
- **Brazo izquierdo**:
  - Tendido, con el arco a la izquierda del centro: x = −0,07, arriba
    0,06 y adelante 0,08, × `depth`.
  - **Quieto**: no se mueve ni gira con la tensión.
- **Inclinación fija** de 10° (la punta de arriba hacia la izquierda).
- **El plano del arco**:
  - Va hacia la mano derecha (unos 37° hacia la derecha y atrás). Así
    se ve la curva de costado.
  - Se curva más cuanto más tensas.
- **La mano derecha**:
  - En reposo, en la cuerda (0,02 a la derecha y 0,03 atrás del puño
    izquierdo).
  - A tope, en la mejilla (0,075 a la derecha, 0,005 abajo y 0,1 atrás).
  - La cuerda forma una **V** de las puntas a esa mano.
- **La flecha**:
  - Sale de la cuerda hacia la mira (la dirección del ojo a un punto
    30 u al frente, desde la cuerda).
  - Mide 0,36, con astil de 0,0018 y punta y plumas visibles.
  - Cuerda de 0,0012 (× escala del viajero).

**La manga** se estiraba como un papel («un plano azul enorme»):

- **Causa**: las poses del tajo giraban el antebrazo hacia la cámara.
  La manga, larga, pasaba por el ojo y la cortaba el plano cercano.
- **Arreglo**: el codo queda siempre en un cono seguro: hacia la
  derecha (x ≥ 0,2), hacia abajo (y ≤ −0,25) y no adelante (z ≤ 0,2),
  en los ejes de la vista.
  - Si una pose lo saca, el antebrazo (con la manga) gira lo mínimo
    hasta el borde del cono (`HandView.sleeveFix`).
  - El arma recibe el giro inverso en el puño: la muñeca se dobla, y la
    punta y el barrido del golpe quedan iguales.
  - Afuera estaban el final del preparado del débil 1, el débil 2 y el
    fuerte (codo hasta 0,7 fuera del cono).
  - Probado en todas las poses de todos los golpes
    (`pruebas/Features/Combat/SleeveTest.cs`).
  - El «giro de cámara» que se veía en el tajo era esa manga cruzando
    la vista; la cámara solo da el sacudón chico del acierto (§4.6.1).

**Las flechas en `--prueba`**: no son infinitas. Cada tiro gasta una y
vuelve 1 de cada 2 que aciertan en algo (§5.1). Contra el muñeco, que
siempre se acierta, bajan despacio.

### 18.8 El daño sale del contacto (pedido del dueño, 2026-12-07)

El dueño, al probar 0142549: «¿Dónde está el rango del golpe? […] le
hiciste daño aunque la criatura estaba lejos». La vara es la sensación
de Skyrim y de *Tainted Grail: The Fall of Avalon*: sistemas simples,
pero lo que se ve es lo que pasa.

**Causa**: el golpe del jugador se resolvía entero en el primer cuadro
del tajo con un cono abstracto (`Weapons.inArc`), y la salvaje frenaba a
su alcance (`strikeGap`) y pegaba sin tocar.

**El golpe del jugador** (`BladeSweep`, dominio):

- **La hoja visible define el golpe.**
  - Cada paso fijo de la fase activa, la mano y la punta del arma en la
    vista (`HandView.bladeInView`, ejes de la cámara) dan dos rayos desde
    el ojo.
  - La hoja en el mundo va del rayo de la mano (a 0,35 u) al de la punta,
    hasta el alcance del arma (`WeaponProfile.reach`, 1,1–2,6 u). Es lo
    mismo que se ve en pantalla, extendido a su largo de juego.
- **Barrido**: entre el paso anterior y el actual se prueban 4 posiciones
  intermedias (la hoja no atraviesa a nadie entre cuadros). Grosor de la
  hoja: 0,08 u.
- **Contacto**: la esfera del blanco (centro y radio de la criatura o del
  muñeco) contra ese segmento.
  - Cada blanco se toca una vez por tajo.
  - El daño, las chispas y el número salen **en el punto de contacto**,
    el cuadro en que la hoja llega.
  - Si la hoja no llega: no hay daño, solo el silbido.
- **El silbido** suena siempre al empezar la fase activa; el choque
  (carne, duro o mojado) se suma al contacto.

**El tajo se ve** (tiempos base, ÷ `speed` del arma; el mandoble, 0,7,
es más lento):

| Golpe | Preparación | Activo | Recuperación |
|---|---|---|---|
| Débil 1 y 2 | 0,14 | 0,12 | 0,24 |
| Débil 3 (estocada) | 0,18 | 0,12 | 0,30 |
| Fuerte (tras la carga) | 0,12 | 0,16 | 0,45 |

- **Preparación**: el arma va atrás y arriba (se ve venir).
- **Activo**: un arco amplio que cruza el centro de la pantalla (giro de
  ±1,15 rad en los débiles), con una curva pareja (suavizado
  cúbico), no todo en el primer cuadro.
- **Recuperación**: vuelve a la guardia con el resorte de §4.6.
- El daño por segundo de §17.8 se mantiene: con la nueva cadencia se
  reajusta el daño de cada arma (tabla de §17.8).

**La salvaje te pega físicamente** (`ActionFight`):

- La preparación sigue igual: quieta, a su distancia, de cara.
- **Al golpear avanza y llega**: la mordida y el zarpazo se lanzan hasta
  quedar a `touchGap` = radio + 0,2 u de donde apuntó, en
  `biteTime` = 0,18 s; la embestida y el salto, igual, en 0,35 s.
- **El golpe se resuelve al llegar**: te alcanza si estás a ≤ radio +
  0,45 × alcance del ataque + tu radio de su cuerpo **real** en ese
  cuadro, y en su ángulo. Si esquivaste o te apartaste, falla en el aire.
- Después vuelve atrás, a su `strikeGap`, para la ventana de castigo.
- Sin disco en el suelo para el cuerpo a cuerpo: se lee en el cuerpo.

**A distancia y en área** (técnicas):

- **El área se marca en rojo** (`FightZoneView.areaRed`) durante la
  preparación: el disco entero tenue (0,1) y otro que se llena (0,22).
  Antes era naranja a 0,6 ×1,4 de brillo: de pie adentro, en 1.ª persona,
  teñía toda la mitad de abajo de la pantalla («el velo naranja»).
- **El proyectil se ve venir**: 0,35 s antes del impacto sale de la
  cabeza de la salvaje una bola de chispas del color del elemento que
  llega justo al caer el daño. El daño cae solo dentro del área.

**Las nubes blancas al preparar**: eran el aviso de la mordida (siempre
el primer ataque). Su color era casi blanco (1,3; 1,3; 1,15) y el brillo
pulsante de la cabeza dejaba manchas de hasta 0,26 u, más un estallido
grande de 40 chispas al golpear. Ahora:

- La mordida es ámbar (1,4; 0,8; 0,15).
- El brillo de la cabeza mide 0,05 + 0,08 × avance (u).
- El golpe suelta un estallido normal.

**La manga en el primer cuadro del tajo**: es lo que corrigió §18.7
(92f2533; la prueba fue sobre 0142549). Con los arcos más amplios de
aquí sigue probada en todas las poses.

**Lanzarse de verdad**: `CombatDrive.dash` sube la aceleración del
cuerpo ×`CreatureBody.dashAccel` (8) y no frena al acercarse; mientras
se lanza, el límite «nunca encima del jugador» baja de `minGap` a
`touchGap`.

**Tests**: el aire más allá del alcance no hace daño; la hoja que pasa
lejos de la esfera no la toca; el barrido no se salta un blanco entre
dos cuadros; la mordida esquivada o de la que te apartaste no hace daño;
la salvaje llega a `touchGap` antes de pegar.

### 18.9 El arco como en Skyrim y barras con el muñeco (prueba de 92f2533, 2026-12-07)

**El arco** se veía mal: los dos antebrazos se cruzaban al centro, las
manos se juntaban en la empuñadura y el arco era un palo vertical de casi
la mitad de la pantalla (de y = 245 a 640 en 1456 × 819), sin flecha a
la vista.

- **Causa**: §18.7 medía la mano derecha desde la izquierda. A tope
  quedaba en x ≈ 0, delante de la cara y junto al arco. El arco medía
  0,35 u a 0,3 u del ojo, y la flecha apuntaba desde el centro: quedaba
  detrás del arco.
- **Ahora** (`HandView.bowLayout`, todo en los ejes de la cámara, u, con
  el campo vertical de 50°):
  - **La derecha a tope en la mejilla**: (0,033; −0,05; 0,17) (antes
    (0,03; −0,03; 0,12), ver §18.14), abajo a la
    derecha, cerca de la cámara (`bowAnchor`). Suelta, fuera de cuadro
    abajo a la derecha.
  - **El tirón**: al empezar a tensar, la derecha lleva la flecha a la
    cuerda (hasta 0,15 de tensión). Después tira hasta la mejilla por
    fuera, a la derecha (+0,07 u en el medio): nunca cruza delante del
    arco.
  - **La flecha** sale de la mano hacia la mira (un punto a 8 u al
    frente). Mide 0,37 u y su astil es más grueso.
  - **La izquierda** queda quieta, tendida a 0,40 u y apenas a la
    izquierda del centro. Va justo a la izquierda y debajo de donde la
    flecha cruza el arco, así la flecha descansa junto a ella.
  - **El arco**: medio arco de 0,073 u (ocupa ~40 % del alto), con una
    inclinación fija de 14° (antes 10°). Así el brazo de arriba pasa a la
    izquierda de la mira y no la tapa.
  - **La curva y la cuerda**: el plano del arco va hacia la mejilla. La
    curva crece con la tensión y la cuerda abre una V de las puntas a la
    mano.
- **Test** (`pruebas/Features/Player/BowViewTest.cs`, medido en la
  pantalla):
  - el alto del arco entre 30 y 50 %;
  - el puño quieto;
  - la mano a tope abajo a la derecha y lejos del puño;
  - la flecha visible, junto al puño y apuntando a la mira;
  - la derecha nunca pasa delante del arco;
  - el arco no tapa la mira.
- **Vistas de prueba** (proyección de los mismos puntos):
  `arco_vista_{0,1,2}.png` en las notas compartidas de la fase 6.

**Las barras fuera de pelea**: el dueño no las vio tensando el arco contra
el muñeco. Revisado:

- el gasto del arco;
- el refresco del HUD (cada 0,1 s);
- la regla «se ve mientras no esté llena»: una prueba de widget confirma
  que aparece.

Además, ahora **el muñeco cuenta como pelea** para las barras: con el
muñeco puesto se ven siempre.

### 18.10 Cuerpos que no se atraviesan, tajo y destello, salvaje de ritmo (prueba de d48d745, 2026-12-07)

**Colisión** (el dueño: «estás atravesando al enemigo; cuando te ataca,
tu cuerpo queda adentro»).

- **El jugador** es una cápsula vertical de radio 0,3 u
  (`BodyContact.playerRadius`), de los pies a los ojos (§18.14). **La
  criatura** son sus esferas: el cuerpo (su radio) y todas las de
  §18.12, agrandadas para cubrir la malla (§18.14).
- **A paso fijo**, después de la pelea, el controlador saca al jugador
  de cada esfera por el costado (un corte horizontal de la esfera a la
  altura del jugador). Hace hasta 3 pasadas. Lo hace con 0,12 u extra
  (`cameraMargin`), para que la cámara, en los ojos, nunca entre en la
  malla. El muñeco no cuenta.
- **El tirón del ataque** frena en `touchGap` = radio + 0,3 + 0,05. Ya
  no llega a meterse en ti.
- **Si cae encima** (salto) con los centros alineados, sales hacia un
  costado (hacia atrás de donde miras). Nunca quedas adentro.
- **El golpe empuja hacia atrás según su peso**, repartido en 0,15 s:
  - recibido o guardia rota: 0,22·peso u;
  - bloqueado: 0,1·peso u;
  - con parry: nada.
  - La embestida y el salto pesan más, así que empujan más.
- **Test** (`wild_moves_test`): en 20 s de pelea, con tamaños 0,6, 1 y
  1,6, los centros nunca quedan más cerca que la suma de radios − 0,05.
  Y si cae encima, sale de costado.

**Destello**: ya no pinta a la criatura de blanco puro. Es un tinte de
~30 % hacia blanco cálido (el fuerte: 35 % hacia rojo), que se apaga en
k².

**El tajo ligero** se sentía corto:

- **Preparación**: la hoja va de lado, alta y arriba a la derecha
  (punta en (0,70; 0,69; 0,22) de la mano), ya a la vista.
- **El brazo** se estira en el primer tercio de la fase activa.
- **El barrido deja una estela de filo**: chispas finas en el 55, 78 y
  100 % de la hoja, en 3 pasos por cuadro, de vida 0,16 s. Son
  blanco-azuladas, ámbar en el fuerte. Se desvanecen cerca de la cámara
  a menos de 0,4 u.

**F8, la salvaje de ritmo** (solo `--prueba`), para medir guardia,
parry y esquiva con un compás conocido:

- Aparece a 3 u delante, al ras del suelo, y entra en pelea. No se
  mueve de su sitio: solo gira (§18.14); si te alejas, su sitio pasa a
  3 u de ti (§18.15).
- Suelta **solo la mordida de frente**, nunca técnica, con un golpe
  cada **2,5 s exactos** desde que aparece (`rhythmPeriod`):
  - **preparación de 0,8 s** (`rhythmWindup`);
  - **el tirón de 0,18 s**;
  - **el impacto justo en el múltiplo**.
- Ni el parry ni el aturdido le cambian el compás.
- **Registra cada mordida** en el depurador (`[ritmo] …`) y en
  `%APPDATA%/alas_del_reino/prueba_ritmo.log` (en `--prueba`, la carpeta
  del sandbox). Cada línea dice: «golpe t=5.00 s → bloqueado | parry |
  esquivado | recibido | fuera de alcance, daño 1.3, estamina 80 → 66».
- **Test** (`rhythm_wild_test`):
  - los impactos en 2,5, 5, 7,5 y 10 s (± un paso);
  - la preparación empieza 0,98 s antes;
  - no se aparta de su sitio (§18.14);
  - su compás viaja en la sala.

### 18.11 La vista con peso y el sonido en capas (vara Skyrim / Tainted Grail, 2026-12-07)

**La vista con peso** (`WeightyView.of`, Dart puro). El combate pide
cada cuadro una inclinación, un cabeceo y un avance. La cámara los
sigue en ~0,04 s; en 3.ª persona, la mitad. Los brazos van pegados a la
cámara, así que el cuerpo se inclina con ella.

- **El tajo** lleva el peso al lado donde se alza la hoja. En la
  preparación, 70 % de la inclinación (el 1.º a la derecha, el 2.º a la
  izquierda). En el golpe cruza al otro lado y en el reposo vuelve.
  - **A dos manos**: 4° de inclinación.
  - **Una mano y escudo**: 40 % de eso.
  - **La estocada** no se inclina; avanza 0,04 u.
- **El fuerte**:
  - al cargar se recoge (0,03 u atrás, el lado del arma abajo);
  - al soltarse empuja la cámara al frente, hasta 0,11·(0,6 + 0,4·carga)
    u, y cabecea 0,045 rad hacia abajo;
  - inclinación de 6°;
  - a dos manos, el avance ×1,3, con un tope de ~0,115 u, dentro del
    margen de la cámara de §18.10.
- **El arco tenso** cierra el campo de visión hasta un **20 %** (antes
  15 %).
- Bastón y varita, bloqueo, aturdido y montado: la vista quieta.
- Sin saltos: de un paso al otro (60 por fase) cambia menos de 0,03.

**El sonido en capas** (`ImpactLayers`). Cada golpe del jugador suma
tres capas:

1. **El silbido** al soltar el tajo. A dos manos suena ×0,82 de tono y
   ×1,15 de fuerza.
2. **El choque según el material** (carne, duro, mojado), si toca. A
   dos manos, ×0,9 de tono.
3. **La capa grave** (`SfxKind.thump`, `audio.md` §10.8.1), que crece
   con el peso:

| Golpe | Fuerza | Tono |
|---|---|---|
| Tajo ligero | 0,35 | 1 |
| Estocada | 0,5 | 1 |
| Fuerte | 0,8 + 0,4·carga | 0,8 |

A dos manos, ×1,3 de fuerza (tope 1,4) y ×0,85 de tono.

**Lo que te llega** también tiene su capa grave, que crece con el peso
del golpe:

| Resultado | Fuerza | Tono |
|---|---|---|
| Bloqueado | 0,45·peso | 1,1 |
| Recibido | 0,7·peso | 0,9 |
| Guardia rota | 0,9·peso | 0,85 |
| Parry | — (solo la campanada) | — |

**Test**: `weighty_view_test`.

### 18.12 Esferas por parte del cuerpo (vara Skyrim / Tainted Grail, 2026-12-07)

Antes la criatura era **una sola esfera** (centro y `Fighter.radius`)
para el contacto. Ahora la hoja y las flechas tocan **su cuerpo real**,
en esferas por parte. Las da `CreatureBody.hitSpheres()`, Dart puro:

- **la cabeza** (su radio de cráneo);
- **cada eslabón de la columna** (su radio, con un mínimo de 0,04 u);
- **cada pata**, en dos esferas entre la cadera y el pie: el muslo a un
  tercio y la caña a dos tercios, de radio 0,14·largo de pata (mínimo
  0,05 u);
- **cada eslabón de las colas**.

| Parte | Daño | Desequilibrio | Se lee |
|---|---|---|---|
| Cabeza | ×1,3 | ×1,2 | número grande y chispa grande |
| Torso | ×1 | ×1 | — |
| Pata | ×0,85 | ×1,3 (las patas tumban) | — |
| Cola | ×0,7 | ×0,6 | — |

- **La hoja** (`HitParts.sweep`): en el primer subpaso que toca, gana la
  parte más metida en la hoja (la distancia menos el radio). El golpe
  sale con `PlayerHit.scaled(daño, desequilibrio)` de esa parte.
- **La flecha**: la parte más cercana a donde se clavó
  (`HitParts.nearest`). Su vuelo sigue chocando contra la esfera de
  blanco de §17.3.
- **El muñeco** y las criaturas sin cuerpo cargado siguen siendo una
  sola esfera de torso.
- **No cambia**: el golpe de la salvaje contra el jugador, que sigue
  midiendo su cuerpo como en §18.8; la colisión de §18.10 (cuerpo y
  cabeza); el equilibrio del §14.
- **Test** (`hit_parts_test`):
  - 12 especies dan cabeza, columna, una esfera de muslo por pata y la
    cola;
  - el centro cae dentro de alguna esfera;
  - un tajo a la altura de la cabeza toca la cabeza, uno bajo toca la
    pata y uno por arriba no toca nada;
  - `scaled` multiplica daño y desequilibrio.

### 18.13 La rendición y el cansancio con peso (vara Skyrim / Tainted Grail, 2026-12-07)

Antes, la salvaje que se cansaba se echaba a dormir en el acto y solo lo
anunciaba una línea del registro. Ahora (`Surrender`, Dart puro):

- **El golpe que la cansa se siente**, si estás a menos de 30 u:
  - el tiempo se frena a 0,25 durante 0,45 s;
  - la cabeza destella grande;
  - suena la capa grave (`thump`) honda: fuerza 1,2, tono 0,7;
  - la cámara cabecea;
  - el registro dice «X se rinde».
- **Cae en tres tiempos**, contados desde que se cansa:
  1. **se tambalea** de pie hasta 0,35 s;
  2. **se sienta** hasta 1 s;
  3. **se echa**.
- **Al echarse golpea el suelo**: polvo a sus pies y un grave, más hondo
  cuanto más grande (fuerza 0,5 + 0,3·tamaño, tono 1,15 − 0,25·tamaño).
  Se oye a menos de 25 u.
- Tu compañera cansada cae igual, sin el frenazo.
- **Antes, gastada**: con menos del 30 % de vida se nota. Cuánto se
  nota va de 0 a 1 (gastada = (0,3 − vida)/0,3).
  - **Más lenta**, hasta −25 %.
  - **La cabeza baja**: mira hasta 0,75 u más abajo.
  - **Resopla**: una nube de aliento en la cabeza cada 1,6 a 0,9 s. A
    menos de 8 u también se oye (`pant`, suave, más grave si es grande).
  - Lo lento solo afecta su cuerpo en la presentación; los tiempos del
    cerebro y el equilibrio no cambian.
- **Test**: `surrender_test`.

### 18.14 Arreglos de la prueba dura de 2e589f8 (2026-12-07)

**El arco en el juego** (el dueño: «una cruz chiquita suelto; tensado,
un polígono beige enorme; sin cuerda en V ni flecha»).

- **Causa**: §18.9 medía todo con el campo vertical de **50°** y el
  juego del dueño va a **~100°** (se configura de 40 a 100°). El arco
  quedaba en ~15 % del alto y la mano a 0,12 u del ojo, pegada al plano
  cercano (0,1), se veía como un polígono enorme.
- **Ahora**: `HandView.bowForFov` pasa cada punto del arco al campo de
  visión del juego (`fovY` de la cámara): la misma x, y y la
  profundidad × tan(25°)/tan(fov/2), así se ve igual en pantalla con
  cualquier campo. Nada queda a menos de **0,16 u** (`minDepth`): si un
  punto queda más cerca, se corre por su rayo (en pantalla no cambia).
- **La mejilla** (`bowAnchor`) baja a (0,033; −0,05; 0,17).
- **Test** (`bow_view_test`): con 100° cada punto cae a < 0,5 px de
  donde cae con 50°, nada más cerca de 0,16 u y el arco ocupa 30–50 %
  del alto.

**F8, la salvaje de ritmo** (el dueño: «aparece lejos, se mueve y
muerde de lado»).

- Aparece a **3 u delante, al ras del suelo** (su sitio queda a la
  altura del terreno bajo ella).
- **No se mueve**: solo gira hacia ti. El tirón ya no la desplaza; si
  algo la saca de su sitio, vuelve a 6 u/s.
- Su mordida alcanza **3,6 u** (`rhythmReach`) desde el centro, para
  que a 3 u te llegue sin moverse.
- **Test** (`rhythm_wild_test`): no se aparta de su sitio (< 1e-6 u).

**El bloqueo y las salvajes que rodean** (el dueño: «con el escudo
arriba me pegaron igual, el golpe vino de costado»).

- **El cono** se mide **sobre el suelo**: la mirada y la dirección a la
  salvaje se aplanan antes de compararlas. Antes la inclinación de la
  cámara y la altura de la salvaje achicaban el cono. Y se abre a
  **140°** (`blockFrontCos` 0,34). Vale igual para la Barrera y el
  brazo del muñeco.
- **Rondar** (§18.2) es un paso de lado corto: **0,3 u**
  (`circleSide`, antes 0,8), al **15 %** de su carrera (antes 25 %),
  durante 0,4–1,0 s (antes 0,6–1,6 s). Ya no te rodea.
- **Test** (`wild_circle_test`): en 20 s de pelea, con 5 semillas, la
  salvaje no se aleja más de **45°** de donde empezó (con los valores
  de antes llegaba a ~64°).

**El lobo sobre la cámara** (el dueño: «queda encima de la cámara o te
atraviesa»).

- **El jugador es una cápsula** de los pies (0,12 u bajo su centro) a
  los ojos con margen (0,45 u sobre él) (`BodyContact.below` y
  `above`). Antes era un punto en el centro: un cuerpo a la altura de
  la cámara no lo empujaba.
- **La criatura son todas sus esferas** (§18.12: cabeza, columna,
  patas y cola) × **1,15** (`visibleScale`), para cubrir la malla que se
  ve.
- **Frena según su largo real**: la distancia que guarda (y a la que
  frena el tirón o el salto) suma lo que su cuerpo pasa de su radio
  nominal (`BodyContact.extent`): una salvaje larga frena antes y su
  cabeza no te cae encima. Su alcance de contacto suma lo mismo, para
  que el golpe siga llegando.
- **Test** (`wild_moves_test`): la cápsula ve una esfera a la altura de
  los ojos que un punto no ve; el largo de un cuerpo es su esfera más
  lejana sobre el suelo.

**El clic derecho** (el dueño: «el primer clic derecho tras capturar no
bloquea; con el izquierdo apretado no bloquea»).

- Con el mouse capturado, el derecho también se lee de Windows en cada
  cuadro (`MouseCapture.buttons`): apretarlo bloquea (o apunta) y
  soltarlo lo suelta, aunque Flutter no mande el clic.
- Con el izquierdo apretado, Flutter no manda otro `onPointerDown`:
  el derecho se toma también del cambio de botones al mover.
- Llegue por donde llegue, el clic derecho se usa **una vez** por
  apretón.
- El clic que captura el mouse sigue sin hacer nada más.

### 18.15 Bloqueo y parry contra F8 (prueba de 2a42101, 2026-12-07)

**Un golpe contaba dos veces** (registro: «parry» y, en el mismo
golpe, «bloqueado» cobrando estamina).

- **Causa**: al resolver el parry, la pelea tambalea a la salvaje y
  agrega eventos a la lista que el controlador estaba recorriendo. La
  vuelta se cortaba sin limpiarla y el mismo impacto se jugaba otra vez
  al cuadro siguiente, ya sin el parry armado.
- **Ahora**: los eventos se sacan de la lista antes de jugarlos. Además
  cada golpe de una salvaje se resuelve **una sola vez** por víctima:
  otro impacto de la misma salvaje en menos de 0,3 s no cuenta.

**La ventana del parry y el compás.**

- Todo cuenta en **tiempo de juego**: el compás de F8, la guardia y la
  ventana del parry (0,22 s con escudo, 0,10 con el mandoble). La
  ventana se mide **contra el contacto**: el impacto y el registro son
  el mismo instante (el mismo paso). Entra si alzaste la guardia hace
  ≤ la ventana y el parry estaba armado (no se arma si la soltaste hace
  < 0,35 s: sin spam).
- La cámara lenta del parry (0,2 s a 0,25) y el parón del bloqueo
  frenan el tiempo de juego. Por eso, **en tiempo real**, el compás se
  corre ~0,15 s después de cada parry (y un poco tras cada bloqueo). Un
  desfase medido en tiempo real no sirve: mide con el registro.
- **El registro** suma, al contacto: «escudo arriba hace X s (parry
  armado | sin armar)» o «escudo abajo».

**F8 se quedaba quieta y no se podía reiniciar.**

- Se cansaba (sin aguante) y quedaba al lado tuyo sin pegar, con la
  pelea abierta. Ahora **nunca se cansa**: bajo el 20 % de su aguante
  se repone entera.
- **F8 siempre**: con la de ritmo en pelea, F8 la **quita** («Salvaje de
  ritmo guardada»); otra vez F8 la pone. F6 con la de ritmo la cambia
  por la de práctica (desde §18.16, F6 con la suya la quita). Con una pelea de verdad sigue «Ya estás peleando».

**F8 se quedaba lejos** («fuera de alcance» 40 veces, a 6–8 u).

- Si la distancia de su sitio a ti cambia más de **0,75 u** de **3 u**
  (`rhythmGap`, `rhythmSlack`), su sitio pasa a 3 u de ti, del lado en
  que está, y camina hasta ahí (6 u/s). Siempre queda a su distancia
  de golpe; el compás no cambia.

**La cámara dentro del lomo.**

- El choque no contaba a las salvajes **cansadas** (se saltaban como
  blanco y también como cuerpo): la F8 cansada quedaba atravesable.
  Ahora el cuerpo de una cansada también empuja.
- En **3.ª persona** la cámara, detrás del viajero, también se prueba
  contra las esferas (con margen 0,12 u): si entra en un cuerpo, el
  viajero se aparta lo mismo.

**F8 no te sigue lejos**: si te alejas más de **15 u** de donde
apareció, se guarda sola («te alejaste · F8 la vuelve a poner»). Antes
te seguía hasta el claro de práctica.

**El salto no te cruza**: si te acercas durante su preparación, la
marca queda detrás de ti y el tirón o el salto te pasaba por encima.
Ahora, si el camino de la salvaje a su meta pasa a menos de su
distancia de ti, la meta queda a esa distancia **del lado de donde
viene**.

**Tests** (`rhythm_wild_test`): si te alejas a 7 u, se pone a 3 u y te
vuelve a alcanzar; 200 golpes fuertes no la cansan; la línea del
registro con el escudo.

### 18.16 Estela, nubecitas y daño del mandoble (prueba de 517606a, 2026-12-07)

**La estela del tajo salía lejos, en el cielo** (una fila de bolitas en
diagonal, al pegar pegado al muñeco).

- **Causa**: la estela se dibujaba sobre el segmento del golpe (de la
  mano a la punta **al alcance del arma**, 1,7–2,6 u), no sobre la hoja
  que se ve, que en 1.ª persona queda a 0,2–0,6 u del ojo. Con la punta
  alzada, ese segmento sube; el muñeco tapa la parte baja y queda solo
  una fila de puntos «en el cielo».
- **Ahora**, en 1.ª persona, la estela va **pegada a la hoja de la
  vista** (`HandView.bladeWorld`: del puño a la punta por el −Y del
  arma): 3 posiciones entre el cuadro anterior y este, en la mitad de
  afuera de la hoja; puntos de 0,009 u con fundido cercano corto (nada
  a 0,06 u, entera a 0,17 u). El golpe sigue resolviéndose con el
  segmento al alcance (§18.8); solo cambia el dibujo. En 3.ª persona,
  como antes.

**Las nubecitas del golpe fuerte tapaban media pantalla.**

- El estallido de tus golpes cuerpo a cuerpo va a **1/3 del tamaño y
  de la apertura** y dura **60 %** (0,54 s el grande, 0,33 s el chico).
  Los demás estallidos (hechizos, quiebres, la salvaje) no cambian.

**Mandoble contra espada y escudo** («9 contra 7, siendo mucho más
lento»): es lo buscado. El mandoble pega más por golpe y menos veces
(velocidad 0,7 contra 1,15); el daño por segundo sostenido de §17.8
queda parejo: **14,9 contra 14,6** (`style_balance_test`, ±15 % de la
media). No se cambia.

**F6 no se quitaba** (el lobo seguía y pegaba, también con poca vida):
F6 ahora alterna como F8. Con una de práctica en la escena (en pelea o
no), **la misma tecla la guarda** («Salvaje de práctica guardada · F6
la vuelve a poner»); la otra tecla la cambia por la suya.

**La 3.ª persona entre rocas** y el tope de la rueda a pie: en
`primera_persona.md` §3.1. **El ave y la montura de tierra en
`--prueba`**, para los combos de §17.10: en `guia.md` §6.

### 18.17 El arco entero, en 1.ª y 3.ª persona (prueba de e2e9469, 2026-12-08)

El dueño: el arco «se ve horrible». Revisado de punta a punta (cómo se
sostiene, cuerda y flecha al tensar, tensar y soltar, la flecha en
vuelo y clavada, el corte con la cámara y la mira). Lo que estaba mal y
cómo quedó:

**1.ª persona** (`HandView.bowLayout` y `_buildBow`; medido a 0,4 u del
ojo con 50°, que con `bowForFov` se ve igual con 100°):

- **Grosores**: la flecha medía 20 px de grueso en el arco y 47 px junto
  a la mano, la cuerda 12 px y los brazos del arco 26 px (un tronco, una
  soga y un palo de escoba; las vistas de prueba de §18.9 eran líneas
  finas y no lo mostraban). Ahora: brazo **~14 px** en el agarre y ~8 en
  la punta, cuerda **~3 px**, astil **~6 px**. Punta de la flecha en
  rombo de ~0,02 u y plumas de ~0,05 u, proporcionales al largo.
- **Proporciones**: la flecha medía 0,37 u, **2,5 arcos**, y asomaba
  0,14 u delante del arco. Ahora mide **0,265 u** y a tope asoma
  ~0,035 u delante del agarre. El arco crece a medio arco de **0,10 u**
  (**~55 % del alto**, antes 40 %); el brazo de arriba sigue pasando a
  la izquierda de la mira.
- **La flecha en la mano desde que empieza a tensar**: antes aparecía
  recién al 15 % de tensión, de golpe sobre la cuerda. Ahora sube con la
  derecha desde abajo y se monta en la cuerda.
- **Soltar**: el tirón llegaba a la vista multiplicado por 0,05 (se
  leía de `weapon.z`) y la mano saltaba en un cuadro de la mejilla a
  fuera de cuadro. Ahora `WeaponPose.bow` lleva el tirón en `extend` y
  la mano, en 0,25 s: el primer 30 % **sigue hacia atrás y afuera de la
  mejilla** (`bowFollow`) y el resto baja fuera de cuadro. La cuerda
  vuelve y **vibra** (3 vaivenes de 0,006 u que se apagan).
- **Test** (`bow_view_test`): alto 45–65 %, la flecha asoma < 0,06 u, la
  flecha va en la mano desde el 5 % de tensión, el tirón sale de la
  mejilla, pasa por `bowFollow` y termina abajo, y la cuerda vibra.

**La flecha en vuelo y clavada** (`FightZoneView.arrows`, `ArrowMesh`):

- Era una **esfera estirada marrón de 0,7 u** (el doble de alto que el
  viajero) y sin luz. Ahora es **una flecha**: astil, punta de pedernal
  en rombo y dos plumas rojas cruzadas, **0,2 u** (~55 % del viajero,
  un poco más que una real para que se lea lejos), facetada y con luz;
  sigue en 1 draw instanciado. La estela sale de las plumas.
- **Nacía en el centro de la cámara a 0,3 u** y el primer cuadro tapaba
  la pantalla con la mancha. Ahora **sale de la flecha que se ve en el
  arco**: en 1.ª persona, por el mismo rayo de la punta de la vista a
  0,6 u del ojo (mismo punto de la pantalla, ya de tamaño real); en 3.ª,
  de la punta de la flecha del cuerpo. Y **va a lo que marca la mira**:
  el primer blanco o suelo del rayo de la vista (hasta 60 u), así no
  se desvía por salir de otro lado.
- **Clavada**: la punta entra 0,04 u. En una criatura, la esfera de
  acierto es más grande que el cuerpo y la flecha quedaba flotando:
  ahora entra hasta el 45 % del radio (sin pasar el punto más cercano
  al centro).

**3.ª persona** (`BodyWeapon`, `BodyArms.bow`):

- **La izquierda agarraba la cuerda**: la malla del arco tenía el origen
  en el medio de la cuerda. Ahora el origen es el **agarre**
  (`ResourceMeshes.bowLimbs`, más grueso en el agarre que en las
  puntas, curva de 0,022) y la cuerda en reposo va 0,022 detrás.
- **La cuerda era fija** (recta, horneada en la malla) mientras la
  derecha tensaba en el aire. Ahora son **dos tramos** de las puntas a
  la mano derecha mientras tensa, y recta detrás del agarre al soltar.
- **Flecha montada** de la mano al agarre que asoma 0,01 delante; al
  soltar no hay (salió volando). 4 draws el arco del cuerpo (antes 1).

**La mira**: sin cambios (4 marcas que se cierran de 26 a 4 px). Ahora
la flecha va de verdad a su centro también en 3.ª persona.

### 18.18 El arco rehecho, encordado y con su curva (prueba de e2e9469, 2026-12-08)

> **La pose (lugar, inclinación, mejilla, giro de la curva) la reemplazan
> §18.20 y §18.21**; el modelo, la cuerda, el encordado y el soltar siguen como
> acá.

Con capturas del juego: en reposo era **un palo recto** delante de la
mira; tenso, la cuerda era **una barra blanca gruesa**, la mano derecha
enorme abajo a la derecha y el arco casi no se veía; **no había flecha
encordada**; el arco iba abajo al centro **tapando la mira**; al soltar
volvía a ser un palo, sin vibrar ni flecha saliendo. Se rehízo modelo y
pose (`HandView._buildBow`, `bowLayout`; referencia de pose: arco casi
vertical a la izquierda, la flecha apunta a la mira y la mano que tira
llega a la mejilla):

- **Modelo**: cada brazo son **5 tramos** que se afinan del agarre a la
  punta (~14 a ~6 px a 0,4 u), madera en **2 tonos** (cuerpo castaño y
  puntas recurvas de cuerno oscuro) y **agarre forrado** en cuero. La
  curva es una parábola hacia la cuerda (0,032 u en la punta; +0,026 a
  tope) con **recurva** en el último 28 % (0,016 u hacia afuera; la
  mitad a tope). La cuerda mide **~1,5 px** y es de **cáñamo crudo**
  (lineal 0,3 / 0,25 / 0,15: con sol ya no sale blanca). Flecha: astil,
  punta en rombo y plumas rojas.
- **La curva se ve**: de canto (el plano del arco pasando por el ojo) la
  curva iba hacia la cámara y el arco era una línea. El arco gira
  **55°** sobre su eje (`bowTwist`): la curva mira a la derecha y atrás;
  el agarre se aparta > 12 px de la recta entre las puntas en reposo y
  más a tope.
- **Lugar**: inclinado **20°**, el agarre a **0,4 u** del ojo, abajo a
  la izquierda (30–47 % del ancho); la punta de arriba queda bajo la
  mira y > 60 px a su izquierda: **la mira siempre libre**. El arco
  ocupa 40–70 % del alto.
- **Encordada desde que tomas el arco**: con flechas en la mochila la
  derecha ya tiene la flecha en la cuerda, un poco tirada (`bowReady`: el
  **40 %** del camino a la mejilla, así no tapa el puño). Sin flechas, la derecha queda fuera de cuadro y no hay
  flecha. La flecha **siempre apunta a la mira** (su línea pasa por el
  centro de la pantalla) y cruza el arco junto al puño.
- **Tensar con easing** (`1 − (1 − d)²`: rápido al principio, lento al
  final) hasta la mejilla: **bajo el ojo, apenas a la izquierda y fuera
  de cuadro** (`bowAnchor` −0,035, −0,11, 0,15): ni el borde del puño
  entra en la pantalla; la cuerda sale del cuadro hacia la mano.
- **Soltar** (0,25 s): la mano sigue atrás (`bowFollow`) el primer
  25 %, la cuerda vuelve y **vibra** (3 vaivenes), sin flecha en el
  arco (salió volando, §18.17); al final la mano vuelve a la cuerda con
  **otra flecha** (si quedan).
- **3.ª persona** (`BodyWeapon`): también **encordada en reposo** si
  quedan flechas (asoma su largo entero delante del agarre); al soltar
  no hay hasta la próxima.
- **Test** (`bow_view_test`): alto, lugar y mira libre; la curva se ve;
  el puño no se mueve; encordada en reposo (y nada sin flechas); la mano
  tensa fuera de cuadro; la flecha por la mira en reposo, a medias y a
  tope; el easing; soltar con vibración y flecha nueva; igual con 100°.

### 18.19 Voladoras salvajes que te persiguen en el aire (§17.10 parte 3, 2026-12-08)

Lo que faltaba de §17.10: «los voladores salvajes persiguen y atacan
en el aire» y el volador de práctica de `--prueba`.

- **Quién vuela** (`CreatureFlight.canFly`): las de **alas con patas**
  (cuatro patas o bípedas): grifo y grifillo, león y toro alados con su
  cachorro, caballo alado y potrillo de nube, esfinge menor, peri y la
  luciérnaga del cedro. La serpiente emplumada no (nada a su modo). Las
  aves (#1–#11) siguen siendo el ave del jugador, no salvajes de pelea.
- **El cuerpo en el aire** (`CreatureBody.airborne`): la cabeza sigue
  la velocidad pedida en 3D (sin pegarse al suelo, que queda solo de
  tope a su radio + media pata), el lomo se nivela detrás de la cabeza
  (`_levelInAir`, más suave que en el agua: se inclina al subir o
  bajar), las patas van **recogidas** a 0,35 de su largo bajo la cadera
  sin buscar el suelo y las **alas baten a tope**. No se empuja contra
  el suelo (`_settleFarLinks` y el tope del vientre quedan para cuando
  pisa).
- **Despegar y aterrizar** (lo decide la pelea al moverla,
  `_applyDrive`): despega si su meta queda a **> 1,5 u** del suelo;
  aterriza recién cuando la meta queda a **< 0,6 u** y ella a **< 1 u**
  (baja volando y luego pisa; sin parpadeo en el borde). Sin pelea que
  la mueva, la que volaba **baja planeando** (3 u/s adelante y 3 u/s
  abajo) y aterriza.
- **Rapidez en el aire**: **9 + 3 × tamaño** u/s (tope tamaño 2):
  10–15 u/s, alcanza al ave planeando pero no en picada. En una zona de
  aire es la rapidez de su luchador.
- **Te persigue**: volando a **< 20 u** del suelo y sin pelea, cada
  0,5 s se busca la **territorial con alas** más cercana a **< 14 u**;
  sale a perseguirte («¡Te persigue!») y se abre la pelea en el aire
  (zona esfera, la de siempre al pelear volando, §3). La misma no vuelve
  a salir hasta **45 s** después. Más arriba de 20 u no te ve.
- **Pega en el aire**: su golpe te alcanza a cualquier altura si vuela
  (antes, a pie o cayendo, un golpe se perdía si estabas más alto que
  `WildStrike.heightFor`). Montado, el golpe va a la montura (3D, como
  siempre). Tú le contestas con arco o hechizos montado o cayendo
  (§17.10 parte 1), o embistiendo con el ave a > 8 u/s.
- **Práctica** (`--prueba`): **F6 volando** pone la **voladora de
  práctica** 10 u adelante a tu altura: la territorial de cuatro patas
  con alas de tamaño más cerca de 1,5 (`SpawnTable.practiceFlier`, el
  grifo o el león alado), ya en el aire; la pelea se abre sola. F6 otra
  vez la guarda, como la de tierra.
- **Coop y guardado**: `airborne` es estado del cuerpo (se recalcula de
  la meta cada cuadro, no se guarda); la pelea en el aire ya se
  sincroniza como las demás.
- **Test** (`flight_test`): quién vuela; despegar y aterrizar con
  margen; rapidez 10–15 u/s; la de práctica; un grifo sube 3 s sin NaN,
  con el lomo parejo y las patas lejos del suelo, baja planeando, deja
  de volar al tocar fondo y queda sobre el suelo.

### 18.20 El arco se alza al tensar (prueba de bab2621, 2026-12-08)

> **El reposo (bajo con la flecha encordada) y la curva a la derecha los
> reemplaza §18.21.**

En el juego (no en `--foto-arco`) el arco seguía sin leerse: en reposo y
a tope la pose era casi igual, el arco abajo al centro como un palo curvo,
el puño derecho un cubo que tapaba la mitad, al tensar **no subía** a la
altura de los ojos, la cuerda no se veía tirada y la flecha no se
alineaba con la mira. Se rehízo la pose de §18.18 (el modelo queda) al
modo de los juegos de 1.ª persona con arco (`HandView.bowLayout`):

- **Dos poses**: el arco se arma **alzado** y se **baja** con un giro
  rígido en torno al puño (`raise` 1 → 0): +30° de inclinación a la
  izquierda, la punta 15° hacia adelante y el puño corrido
  (−0,06, −0,06, −0,01) u. Como es rígido, la flecha encordada nunca se
  sale de la cuerda.
- **Reposo = bajo**: el arco cruzado abajo a la izquierda, con la flecha
  encordada. Distinto a simple vista del tensado (el puño > 60 px más a
  la izquierda y más abajo; la punta de arriba bajo la mira).
- **Alzado al tensar y un rato al soltar**: sube en cuanto hay tensión o
  tirón de soltar y queda arriba **0,6 s** después de soltar (por si
  tiras otra). Sube rápido (`1 − e^(−14 dt)`) y baja tranquilo
  (`e^(−5 dt)`).
- **Alzado**: casi vertical (**25°**) a la izquierda de la mira, el agarre
  a **0,5 u** del ojo, apenas a la izquierda y debajo de la mira
  (55–72 % del alto); la punta de arriba **sube más que la mira** y a su
  izquierda; ningún brazo pasa a menos de 45 px de la mira. Mide
  0,15 u por brazo (55–80 % del alto). La curva mira **atrás y a la
  derecha** (`bowTwist` 50°): el arco se lee como una C y el brazo de
  abajo se abre a la derecha, lejos de la mano que tira.
- **La cuerda en V hasta la mano**: a tope la derecha queda **en la
  mejilla, cerca de la cámara** (`bowAnchor` −0,0056, −0,054, 0,2 u:
  abajo, 72–90 % del alto, apenas a la izquierda del centro) y se ve; las
  dos mitades de la cuerda abren > 30°. Con el arco el puño derecho va a
  **×0,75** (de cerca tapaba medio arco).
- **La flecha apunta justo a la mira**: su línea pasa por el centro de
  la pantalla desde que se alza; la punta asoma delante del arco, debajo
  de la mira.
- **Zoom**: ya estaba (§18.11): a tope el campo de visión se cierra un
  20 %.
- **Temblor**: a tope más de **1,5 s**, el pulso tiembla y crece hasta
  **~1,5 mm** en otro 1,5 s (`bowTremor`, dos senos por eje). Solo se
  ve; la flecha sale igual a la mira.
- **Soltar**: como §18.18 (la mano sigue atrás, la cuerda vibra, otra
  flecha); la que vuela sale de la punta de la del arco (§18.17).
- **Test** (`bow_view_test`): alzado grande, a la izquierda, a la
  altura de la mira y con la mira libre; reposo bajo y distinto; la
  curva; el puño quieto al tensar; encordada en las dos poses; la V con
  la mano abajo cerca de la cámara; la flecha por la mira; el easing;
  soltar; el temblor; igual con 100°.

### 18.21 Que se lea «arco» de un vistazo (pedido del dueño, 2026-12-08)

> **El reposo de acá quedó aprobado. El tensado lo reemplaza §18.22.**

Con 1d248a3 el dueño seguía viendo el arco feo: «tiene que verse como un
arco». Referencia: el arco clásico de los juegos de 1.ª persona (en
reposo se ve de costado, la D entera; al tensar sube, se acerca y la
cuerda viene hacia la cámara). Con malla y arte propios (§18.18):

- **De perfil**: el arco gira **75°** sobre su eje (`bowTwist`) con la
  curva hacia la **izquierda**: se ven las dos palas curvas, la
  empuñadura y la cuerda apartada > 25 px de ella. Inclinación alzado
  **12°**.
- **Reposo**: en la izquierda, abajo a la izquierda, casi vertical (+10°)
  y **más lejos** (+0,08 u): entero en pantalla. **Cuerda recta y sin
  flecha**; la derecha, fuera de cuadro. En 3.ª persona tampoco hay
  flecha hasta tensar.
- **Tensar** (0,8 s): el primer **15 %** (`bowNockPart`) la derecha trae
  la flecha desde abajo y la **encaja** en el centro de la cuerda (se ve
  desde la mitad de ese tramo); el resto la tira hasta la mejilla con
  easing y las palas se doblan. El arco sube y **se acerca** (§18.20:
  sube rápido, baja tranquilo, alzado 0,6 s tras soltar).
- **A tope**: cuerda en V hasta la mano, cerca de la cámara; la flecha
  apunta **justo a la mira** y asoma **0,06 u** delante del arco; el puño
  izquierdo va 0,024 u bajo la flecha (no la tapa). Zoom −20 % (§18.11)
  y temblor mínimo tras 1,5 s (§18.20).
- **Soltar**: la mano sigue atrás y **baja** fuera de cuadro; la cuerda
  vuelve a quedar recta y vibra; no hay flecha nueva hasta tensar otra
  vez.
- `--foto-arco` suma el paso **encaja** (tensión 0,12).
- **Test** (`bow_view_test`): alzado a la izquierda con la mira libre;
  reposo abajo a la izquierda, más lejos, de perfil, cuerda recta, sin
  flecha y la mano fuera; encajar la flecha; la V; la flecha por la mira;
  easing; soltar; temblor; igual con 100°.

### 18.22 El tensado clásico, sin manos encima (fotos de 8fc0fc4, 2026-12-08)

> **El tensado de acá lo reemplaza §18.23** (pedido del dueño con la
> referencia de *Tainted Grail*).

Con `--foto-arco` en release (100° de campo de visión): **el reposo quedó
aprobado** (palas curvas y cuerda recta; algo oscuro y fino). Tensado,
**no se leía**: los dos antebrazos salían juntos de abajo al centro y
tapaban la empuñadura y la mitad baja del arco; la flecha y la V de la
cuerda no se veían; solo asomaba la pala de arriba. Pose nueva
(`HandView.bowLayout`, medida en la vista de diseño de 50°, 1456 × 819;
con otro campo de visión se proyecta igual, §18.9):

1. **Arco alzado**: la empuñadura **~25 px a la izquierda y ~55 px abajo
   de la mira**, a 0,5 u; **las dos palas enteras** en pantalla; la de
   arriba sube más que la mira, a su izquierda, sin tocarla. Inclinación
   12°, el mismo perfil del reposo aprobado (el arco ya no gira al
   alzarse, solo se mueve).
2. **Brazo izquierdo por abajo a la izquierda**: con el arco alzado el
   codo va a (−0,8, −0,5, −0,3) (de lado, no al centro); en reposo, la
   guardia de siempre (aprobada), con transición suave.
3. **Flecha visible y más gruesa** (astil ×2, punta y plumas más anchas):
   sale de la mano derecha, abajo a la derecha, **pasa justo arriba del
   puño** (donde descansa) y a tope **la punta queda junto a la mira**
   (< 45 px). La derecha tira por esa misma línea, así que la flecha
   siempre cruza la empuñadura; las plumas quedan junto a la mano.
4. **Mano derecha abajo a la derecha, cerca de la cámara** (`bowAnchor`:
   ~150 px a la derecha y ~360 abajo de la mira, a 0,24 u); el codo sale
   por abajo a la derecha. La **cuerda en V** de las dos puntas a esa
   mano (> 25°), más gruesa (×1,8) y **clara** (cáñamo claro, lineal
   0,75 / 0,68 / 0,5): se ve sobre el pasto.
5. **Ninguna mano tapa el arco ni la flecha**: la derecha queda a más de
   su medio puño de las dos palas.

- **Más grueso y claro también en reposo**: palas ×1,4, empuñadura ×1,4,
  madera más clara (lineal 0,55 / 0,28 / 0,1) y puntas de cuerno menos
  negras.
- **Encajar** (el primer 15 %): la derecha trae la flecha hasta apenas
  detrás de la empuñadura, sobre la línea del tiro; la cuerda sigue recta
  hasta que la toma.
- **Lo que no se puede a la vez**: con la mano abajo a la derecha y la
  empuñadura a la izquierda de la mira, la línea de la flecha no puede
  pasar exacto por el centro (iría de derecha a izquierda). Queda como en
  los juegos de 1.ª persona: la punta **junto** a la mira y la flecha que
  vuela sale igual hacia el centro.
- **3.ª persona**: la pose ya tendía el brazo izquierdo a la mira y
  llevaba la derecha a la mejilla (`BodyArms.bow`); lo diminuto era la
  cámara de `--foto-arco` (alejada a tope y sin «sobre el hombro»). Ahora
  la foto va cerca y, con la pose del guion, entra sobre el hombro como
  al tensar de verdad.
- **Test** (`bow_view_test`): alzado con las dos palas enteras, la
  empuñadura abajo a la izquierda de la mira y la mira libre; reposo
  como §18.21; encajar; la mano abajo a la derecha, la V y ninguna mano
  sobre las palas; la flecha por la empuñadura con la punta junto a la
  mira; easing; soltar; temblor; 100°.

### 18.23 Armas en 1.ª persona: encuadre, tamaño y agarre (pedido del dueño, 2026-12-08)

Pedido: «Las armas, cómo se ven en primera persona, el agarre, se ve
horrible. Mira cómo se ve en Tainted Grail». Se toma de esa referencia
el **encuadre, el tamaño y el agarre**, no los modelos (arte nuestro,
facetado). Notas y enlaces: `referencia_armas_1a_persona.md` en la
carpeta de notas.

1. **Campo de visión propio de 65°** (`HandView.viewFov`): manos y armas
   cuelgan de un nodo de la cámara que estira x e y en
   `tan(fov/2)/tan(32,5°)` (×1,87 con los 100° del dueño). Se proyectan
   como con 65° sea cual sea el del mundo, sin acercarse al plano
   cercano (z no cambia). Antes, con 100°, todo se veía a menos de la
   mitad y estirado. El arco sigue con su vista de diseño de 50°
   (`bowForFov(…, viewFov)`), así el reposo aprobado no cambia.
2. **Grandes y desde la esquina**: lo de la derecha va ×1,5 de ancho,
   ×1,3 de largo y ×1,9 de grueso (`viewItemScale`). El puño queda en la
   esquina de abajo a la derecha (`holdY` −0,078 × `depth`), se ve el
   puño y un antebrazo corto que sale por el borde, y la hoja sube en
   diagonal (15–45° desde la vertical) hasta el **tercio de arriba**.
   Vale para espada, maza, lanza, mandoble y las herramientas (hacha,
   pico, azada, martillo), que comparten la guardia.
3. **Escudo**: en guardia abajo a la izquierda, de tres cuartos (girado
   0,3 rad hacia adentro, se ve el frente); al bloquear se adelanta al
   centro sin subir: tapa la mitad de abajo con el borde de arriba
   justo bajo la mira y ocupa más de un cuarto del ancho.
4. **Arco tensado** (reemplaza §18.22): el arco grande y **casi
   acostado** (83° desde la vertical, la pala de arriba a la derecha,
   sube ~7°) cruza la parte de abajo de la pantalla; la izquierda en la
   empuñadura, abajo y apenas a la izquierda de la mira, con el codo
   por abajo a la izquierda; la derecha a tope **abajo al centro**, cerca
   de la cámara; la cuerda en V de las dos puntas a esa mano; la flecha
   sale de la mano, pasa justo arriba del puño y sube hacia la mira (la
   punta, debajo y cerca). El arco es una pieza rígida que pasa del
   marco del reposo (el aprobado, §18.21) al del tensado con [raise].
5. **3.ª persona**: sin cambios (`BodyArms.bow`: brazo izquierdo
   tendido a la mira, la derecha a la mejilla).
6. **`--foto-armas <carpeta>`** (con `--prueba`, como `--foto-arco`):
   reposo, golpe (a media pasada, `WeaponPose.swingFrame`) y bloqueo de
   espada, mandoble, lanza y maza; reposo, golpe y bloqueo con escudo;
   reposo y golpe de hacha, pico, azada y martillo; y el arco en reposo
   y tensado en 1.ª y 3.ª persona. Escribe cada nombre en `estado.txt`.
- ~~Pendiente: los arcos del golpe~~ → resuelto en §18.24 (tajos en
  diagonal).
- **Test** (`weapon_view_test`, `bow_view_test`): el estiramiento por
  campo de visión; el puño en la esquina y la punta en el tercio de
  arriba; la escala de la vista; el escudo en guardia y bloqueando; la
  izquierda en el mango a dos manos; el arco tensado acostado, la mano
  abajo al centro, la V y la flecha hacia la mira.

### 18.24 La vista con luz propia, manos con dedos y tajos en diagonal (fotos de 0fc6097, 2026-12-08)

Las fotos en release de §18.23 mostraron el tamaño y la entrada desde la
esquina bien, pero todo casi negro (a contraluz o en la sombra del
jugador), las manos como bloques con un tubo azul oscuro enorme de manga,
el tajo que «empuja un palo» y, en el arco, el puño tapando la flecha y
la cuerda fuera de cuadro. Referencia: Tainted Grail
(`referencia_armas_1a_persona.md`), donde las armas siempre se ven bien
iluminadas.

- **Luz propia**: todo lo de la vista (manos, arco, flecha, escudo y lo
  que lleva la derecha) se dibuja **sin luz del mundo** (material sin
  luz) y no recibe sombras. Los colores llevan la luz **horneada**: las
  manos, por cara, desde arriba y desde la cámara, con un mínimo de 0,62
  (`HandMesh.shade`), así ninguna cara sale negra; las armas ya traen
  caras claras y oscuras en sus colores por vértice. Ganancia
  `HandView.viewGain` = 1,35 (≈ una cara de frente al sol del mundo con
  la exposición de día), por el mismo atenuado de noche y cueva de
  antes. Lo que llega a la mano con su material iluminado del mundo pasa
  a este material al tomarlo (`_adopt`).
- **Colores que se leen**: la espada «de madera dura» es de madera clara
  con el filo más claro, guarda de madera oscura y mango de cuero; el
  mandoble, de acero claro con el filo brillante; la lanza de hueso, con
  la punta de marfil; el escudo, de tablones claros con las juntas
  marcadas, una tabla cruzada, el umbo y **el borde de metal**, y la
  correa de cuero atrás. El plano de las hojas (caras ±Z) va con el
  color claro (antes salía con el oscuro de los costados).
- **Manos** (`player/data/HandMesh.cs`, Dart puro): el puño con la
  palma y **cuatro dedos que envuelven el mango** en tres tramos
  (nudillos arriba, el medio por delante, las puntas abajo), en dos tonos
  alternos para que se lea cada dedo; el pulgar cruza por delante del
  lado de adentro. El antebrazo es **corto y fino**: un brazal de cuero
  con su correa clara y la manga azul clara, 0,15 u de malla (la mitad
  de antes) y ~1,1 cm de radio. La piel es un tostado claro.
- **Tajos en diagonal** (reemplaza los arcos de §18.10): en los débiles 1
  y 2 y el fuerte, la hoja va **de canto** cruzando la pantalla: la
  punta sale de una esquina de arriba, pasa junto a la mira a media
  pasada y termina en la esquina contraria de abajo, y la mano baja de la
  orilla derecha al borde de abajo. En toda la pasada el avance de la
  hoja hacia el fondo queda entre 0,05 y 0,65 (nunca de punta a la
  cámara ni de frente). El débil 1 va de arriba a la derecha a abajo a
  la izquierda; el 2 vuelve de arriba a la izquierda a abajo a la
  derecha; el fuerte cae casi vertical. Los tajos barren todo junto con
  la curva (sin el estirón del primer tercio, que queda solo para la
  estocada). La mano se adelanta hasta ~0,3 × prof. en la vista; el
  cuerpo en 3.ª persona usa la misma pose con la mano a lo más 0,1 ×
  prof. del pecho (`HandView.bodyReach`), al alcance del brazo. El
  contacto (§18.8) sigue saliendo de la hoja que se ve.
- **Escudo bloqueando**: la espada baja `shieldSwordDrop` = 0,16 u con
  la subida del escudo y sale de cuadro detrás de él.
- **Arco tensado**: el arco algo más lejos (puño en z 0,34) para que la
  cuerda y las dos palas queden enteras en pantalla; el puño derecho
  más chico y **debajo de la flecha** (0,012 u), sin taparla; la flecha
  más gruesa y clara, con la punta de metal claro y plumas roja y blanca;
  la cuerda clara; la madera café clara; el codo izquierdo sale por
  abajo (no cruza media pantalla).
- **Fotos** (`--foto-armas`, `--foto-arco`): sin el ave
  (`WorldGame.hideBird`) y sin los paneles de depuración (F10).
- **Test**: `hand_mesh_test` (luz horneada sin caras negras, dedos
  alrededor del mango, antebrazo corto y fino); `weapon_hand_test` (el
  débil 1 en diagonal y de canto, pasando junto a la mira; el 2 de
  vuelta); `blade_contact_test` (el barrido no salta un blanco chico
  puesto en el camino de la punta); `bow_view_test` (el arco tensado
  entero en pantalla); `hand_pose_test` (piel y manga claras).

### 18.25 Encuadre del reposo como la referencia: puño en la esquina y la mira libre (pedido del dueño, 2026-12-08)

El dueño: «la posición y el ángulo se ven mal». En las fotos de
armas_0fc6097 todo quedaba en el centro: la cabeza del hacha y la del
pico tapaban la mira (y a quien le hablas en los pueblos), la espada
subía casi recta y el mango parecía pegado al dorso de un bloque.
Medidas contra la referencia (Tainted Grail, ss_9c00e471 y ss_64b45ad0),
con la vista a 65° y 16:9:

- **El reposo de la derecha**: el puño al ~80 % del ancho y ~95 % del alto
  (`holdX/Y/Z` = 0,151 / −0,127 / 0,222 × prof., más lejos que antes); la
  punta o la cabeza al ~62–68 % del ancho y 40–50 % del alto. **Nada pasa
  por el círculo de la mira** (radio 15 % del alto). La hoja va
  inclinada ~35° hacia el centro y la punta algo adelante (se aleja de la
  cámara; `_headUp` = (−0,38; 0,8; 0,45)).
- **El objeto en el puño**: el filo al frente y a la izquierda
  (−0,85; 0; 0,5): la espada muestra su cara plana casi de frente, con la
  guarda casi horizontal, y la cabeza de las herramientas se ve de tres
  cuartos. Lo que lleva la derecha va ×1,4 de ancho, ×1,1 de largo y ×1,6
  de grueso (antes ×1,5/1,3/1,9). Lo largo se acorta en la vista
  (`viewFit`: mandoble 0,75, lanza 0,8) para no pasar por la mira.
- **El puño cierra el mango**: la malla del puño gira 90° sobre el eje
  del antebrazo (`fistTurn`): los dedos se cierran alrededor del eje Y
  del brazo, por donde pasa el mango, y el mango sale por arriba y por
  abajo del puño; el dorso mira afuera y el pulgar cierra arriba. El
  antebrazo sale hacia abajo a la derecha (`_toElbow` = (0,35; −0,55;
  −0,75)) y se ve poco en reposo.
- **Escudo**: el encuadre aprobado en §18.23 se conserva con sus propias
  constantes (`_shieldX/Y/Z`, no las del reposo de la derecha). En reposo
  va más a la orilla y abajo, inclinado y de tres cuartos; al bloquear,
  al centro abajo, y la espada baja `shieldSwordDrop` = 0,3 u y queda
  detrás.
- **Arco en reposo**: a la izquierda (~27 % del ancho,
  `bowRestFist` x = −0,29), casi vertical con la punta de arriba ~10°
  hacia la derecha (`bowLowRoll` = −22°), la cuerda a la vista.
- **Tajos**: los de §18.24 se reajustaron a la nueva guardia (mismas
  metas en pantalla: diagonal de esquina a esquina con la punta junto a
  la mira, la hoja nunca de frente).
- **Test** (`weapon_view_test`): el puño en la esquina, la punta en su
  recuadro, la hoja entera fuera del círculo de la mira, inclinada
  25–45°, la punta adelante y la cara plana hacia la cámara.
- **Pendiente**: verlo en el juego con `--foto-armas` (las comprobaciones
  de esta sección son proyecciones de la geometría).

### 18.26 Luz de llave, tajo grande y arco tensado hacia la mira (fotos de d92d1b8, 2026-12-08)

En las fotos de d92d1b8 la vista salía plana y sobreexpuesta, la espada
en reposo de canto, el tajo chico y lejos (la mano se salía de cuadro),
la cabeza del hacha sobre la mira y el arco tensado enorme, con la
flecha hacia arriba a la izquierda y la cuerda fuera de pantalla.

- **Luz de llave horneada**: lo que se lleva en la vista se hornea con
  una luz de llave fija en la cámara (`HandView.keyLight` = (−0,45;
  0,75; −0,5), de arriba a la izquierda y desde atrás) llevada al marco
  del objeto en su pose de reposo (`HandMesh.relit`): cada cara lleva
  ambiente 0,42 + difusa y un brillo chico (exponente 12, 25 %). El lado
  en sombra queda a ~1:2–1:3 del lado iluminado. Ganancia de la vista
  1,0 (antes subía y lo lavaba todo). Mallas conocidas por el nombre del
  nodo de vista (`bakeSource`): hacha, antorcha, escudo, pico y todo
  `vista-<id>`.
- **Colores**: la espada de madera dura más oscura (hoja 0,74/0,52/0,3,
  filo más claro), el mandoble de acero gris azulado con el filo
  brillante, el cuero más oscuro.
- **Tajo grande y cerca**: los tres golpes se reajustaron con la mano
  casi a la profundidad del reposo (z del golpe en ±0,06) y la mano
  siempre en cuadro (|x| ≤ 0,85, y ≥ −0,88 en NDC): la hoja mide ≥ 0,9
  NDC en pantalla y cruza de arriba a la derecha hacia abajo a la
  izquierda (el débil 2, al revés). `viewBlade` = 0,16 × prof. (el largo
  real de la espada en la vista; antes 0,3).
- **Hacha y azada**: se alargan en la vista (`viewFit` hacha 1,2, azada
  1,35) para que la cabeza quede a la derecha de la mira, a su altura,
  con el filo a la izquierda y de tres cuartos.
- **Arco tensado**: el puño del arco más lejos (`bowFist` = (−0,012;
  −0,045; 0,52), a z ≈ 0,38 en la vista a 65°) y apenas bajo la mira; el
  arco entero entra en 35–75 % del ancho. La mano de la cuerda abajo al
  centro (`bowAnchor` = (−0,0025; −0,105; 0,3)): la flecha va de la mano
  a la empuñadura, paralela a la vista, con la punta justo bajo la mira,
  y la cuerda forma una V corta hasta la mano. El brazo izquierdo usa
  una manga más larga (`bowSleeve` = 0,4) para llegar del borde de
  abajo a la izquierda hasta la empuñadura.
- **Fotos sin paneles**: con `--foto-armas` (`BowPhoto.on`) no salen el
  panel de información ni la columna de «Primeros pasos».
- **Tests**: `bow_view_test` (el arco tensado en 35–75 % del ancho, la
  empuñadura justo bajo la mira), `weapon_hand_test` (las diagonales de
  los tajos con los nuevos márgenes) y `blade_contact_test`.
- **Pendiente**: verlo en el juego con `--foto-armas` (lo de esta
  sección se comprobó con proyecciones de la geometría).
- **Segunda vuelta (fotos de acc70f0)**: la espada en reposo mostraba el
  canto. El filo en el puño gira más hacia abajo a la izquierda
  (−0,85; −0,35; 0,25), casi perpendicular a la hoja en pantalla, y la
  hoja de madera es más ancha (0,0124 → 0,0164 con los filos): se lee la
  cara. Los tres tajos se reajustaron a ese agarre (la hoja nunca de
  frente: su componente hacia adelante ≥ 0,08).

### 18.27 La mano no entra en el mundo (nota del dueño en v0.4.0, 2026-12-09)

El dueño: «Lo que llevo en la mano, si bajo la cámara, traspasa el suelo.
Todavía». Mirando abajo con la espada, el pasto tapaba el puño y la
guarda y solo quedaba una tabla de madera cortada por el suelo.

- **Por qué no es una pasada aparte**: el motor (flutter_scene 0.24) deja
  dibujar otra vista encima (`RenderView.order`), pero cada vista dibuja
  el cielo (`Scene.skybox`) y taparía el mundo. El paso propio
  (`CustomRenderPass.drawObjects`) solo pinta siluetas planas. Y en
  Windows la profundidad es de 24 bits: no hay profundidad flotante
  invertida que haga gratis un plano cercano muy chico.
- **Lo que se hace — encoger la vista hacia los ojos** (`ViewTuck`): la
  mano, el antebrazo y lo que llevan se escalan alrededor del ojo por un
  mismo factor `s`. Cada punto sigue en su rayo, así que **en pantalla
  no cambia nada**; solo queda más cerca que el mundo. Cada cuadro, tras
  posar las manos, se prueban puntos de lo que se ve: los puños, el
  objeto a lo largo del mango y los dos lados de una cabeza, y las puntas
  del arco. Se busca el `s` más grande (de 0,2 a 1, búsqueda binaria de 8
  pasos) con el que ninguno queda dentro de algo sólido: bajo el suelo o
  el agua (`surfaceRadius`) o en una piedra, tronco, pared o coloso
  (`obstaclePush`). Sin suelo ni nada a 1,2 u de los ojos (en vuelo) no
  se mira.
- **Plano cercano**: mientras la vista está encogida (`s < 1`), la
  cámara usa el plano cercano ajustado (0,035 u, `FollowCamera.tightNear`)
  para no cortar el puño. Lo que se corta es solo el antebrazo hacia
  atrás, que ya salía de cuadro.
- **Costo**: casi siempre son ~12 consultas por cuadro (todo libre a
  tamaño completo); mirando al suelo, unas 100.
- **Fotos** (`--foto-mano <carpeta>`, con `--prueba`): cada arma mirando
  al suelo todo lo que deja la cámara (~63°: la cámara no baja más de
  1,1 rad), en reposo y a media pasada, más el hacha, la azada y el arco
  tensado. Pegado a una piedra o una pared y montado se prueba a mano.
- **Test**: `view_tuck_test` (encoge justo hasta salir del suelo, no se
  mueve nada en pantalla, se queda en el mínimo si no alcanza).

### 18.28 El balde cuelga del asa (nota del dueño, 2026-12-09)

El dueño: «la lleva sujetada de manera vertical en donde si hubiera agua
se caería». El balde iba fijo en el puño como un mango (a lo largo del
antebrazo, de lado) y en 3.ª persona no se veía.

- **Malla** (`ResourceMeshes.held('balde')`): el puño en lo alto de un asa
  de metal (medio arco de un lado de la boca al otro); la boca 0,03 bajo
  el puño (`bucketRim`) y el fondo a 0,065. Con agua, el disco azul un
  poco bajo la boca: mirando abajo se ve dentro.
- **Nivelado** (`HangPose.level`): la boca va **siempre hacia arriba del
  mundo**, mires adonde mires; el asa sigue el mango del puño, sin dejar
  de estar horizontal.
- **1.ª persona** (`HandView.carryPlace`): el puño de lado (el asa cruza
  los dedos), más arriba, más adentro y más lejos que la guardia
  (`carryLift` 0,11, `carryIn` 0,03 y `carryOut` 0,09, × `depth`). Así el
  balde entero queda abajo a la derecha (al frente: del 63 al 80 % del
  ancho y del 55 al 95 % del alto) y no tapa media vista. El balde vacío
  y el lleno son el mismo para la mano: se cambian sin bajarla.
- **3.ª persona** (`HeldBucket.body`): cuelga de la mano derecha con el
  brazo al costado, nivelado, con el asa de adelante atrás. Como la
  antorcha, se ubica en el mundo y se pasa al espacio del codo.
- **Al echar el agua** (`HangPose.tilt`, `CampController.pourHeld`, desde
  el balde de `water.md` §12.4): se inclina hacia adelante hasta 1,75 rad
  (la boca pasa un poco del frente, hacia abajo) en 0,25 s, se queda y
  vuelve en los últimos 0,3 s (0,9 s en total). En la vista el puño se
  adelanta 0,05 × `depth`; en el cuerpo el brazo sube al frente.
- La regadera es de la granja (su propio modelo de herramienta, `granja.md`)
  y no cambia aquí.
- **El clic es del balde**: con balde, balde con agua, regadera o azada en
  la mano y sin pelea propia, el combate no se queda el clic aunque haya
  salvajes o cosas cerca (antes pegaba con los puños y el balde no se
  llenaba).
- **Fotos**: `--foto-balde` (todo lo de arriba) y, en `--foto-armas`,
  `balde_vacio`, `balde_lleno` y `balde_lleno_echa`.
- **Tests**: `hang_pose_test` (boca arriba, asa nivelada, inclinación al
  frente, curva de la inclinación) y `bucket_view_test` (el balde entero a
  la vista, la boca arriba mirando a 0°, 34°, 63° y hacia arriba, y al
  frente al echar).

### 18.29 Herramientas a la orilla y con el filo al frente (nota del dueño, 2026-12-09)

El dueño, con el pico en la mano: «están como muy en el centro y muy
apuntando hacia adelante… el hacha se ve muy de lado… que el filo vea
hacia el frente, igual el pico». Con la guardia de las armas (§18.25),
las herramientas tenían el mango tumbado unos 35° hacia la mira y
adelante, y el filo hacia la izquierda. Así se veía la cara del hacha
entera, como de perfil. Además, el hacha (× 1,2) y la azada (× 1,35) se
alargaban hasta la altura de la mira (§18.26).

- **Guardia propia de las herramientas** (`HandView.toolViews`: hacha,
  pico, martillo, azada y regadera):
  - **Mango casi derecho**: ~25° hacia adentro en pantalla y apenas
    adelante (`_toolHeadUp` (−0,3; 0,92; 0,18)).
  - **Filo del hacha y punta del pico al frente**, girados ~23° hacia
    adentro (`_toolEdge` (−0,45; 0; 0,9)). Se ve algo de la cara, lo
    justo para que se lea la silueta.
- **Las armas no cambian.** Sus tajos están medidos desde su guardia,
  `_armGuard`. Los golpes de las herramientas terminan en la misma pose
  del mundo que antes (`_toolStrike` y `_toolStrikeDown` se definen
  desde su agarre).
- **Encuadre en reposo**, con la vista a 65°:
  - el puño en la misma esquina de siempre (~80 % del ancho y ~95 % del
    alto, brazo corto);
  - la cabeza a la orilla: su centro a la derecha del 62 % del ancho y
    bajo la mitad del alto;
  - nada de la herramienta a la izquierda del 58 %, por encima del 42 %
    del alto ni dentro del círculo de la mira.
  - Medido: hacha 67 % y 57 %, pico 72 % y 57 %, azada 68 % y 51 %.
- **Largos de la vista** (`viewFit`): el hacha vuelve a × 1, la azada
  queda en × 1,1 y el pico baja a × 0,9.
- **El FOV no cambia.** La vista ya se dibuja con su propio campo de
  65° (§18.23), sea cual sea el del mundo. La deformación venía del
  ángulo de la herramienta, no del FOV.
- **ViewTuck (§18.27) y golpes** siguen igual. La antorcha y el balde
  tienen sus propias poses.
- **Tests**: `tool_view_test` cubre:
  - qué cuenta como herramienta;
  - la cabeza a la orilla, medida con las mallas del hacha, el pico y
    la azada;
  - el mango casi derecho;
  - el filo al frente con algo de cara;
  - el golpe en la misma pose de antes.
- **Fotos**: `hacha_reposo`, `pico_reposo`, `azada_reposo`,
  `martillo_reposo` y sus golpes en `--foto-armas`; `suelo_hacha` y
  `suelo_azada` en `--foto-mano`.

### 18.30 La flecha con física y según dónde cae (nota del dueño, 2026-12-09)

El dueño: «no se ve la flecha que sale. Es como una línea. Si disparo
hacia arriba completamente, la línea sigue saliendo de frente».

- **Antes:**
  - **Hacia arriba salía de frente.** La flecha salía con el rumbo de la
    cámara (`cameraHeading`), que es horizontal.
  - **Se veía como una línea.** Detrás de una flecha de 0,2 u iba una
    estela de hasta 5 u.
  - **Se perdía al caer.** Al tocar el suelo se clavaba 1 s y
    desaparecía, fuera de lo que fuera.

**Ahora:**

- **Sale por donde mira la cámara**, con su inclinación
  (`CombatController._aimDir`, la columna adelante de la cámara). Hacia
  arriba sale hacia arriba.
- **Balística, a paso fijo.**
  - **Física:** salida de 8 + 42 × tensión² (tope 50 u/s, §5.0) y
    gravedad 7 u/s² hacia el centro del planeta.
  - **Vida de 16 s** (antes 4 s, luego 12): tirada vertical sube ~179 u,
    se frena y vuelve a caer cerca de donde salió.
  - **Alcance:** a 45° y tensión plena llega a ~357 u; con menos
    tensión, mucho menos.
  - **Orientación:** sigue su velocidad (ya lo hacía).
- **Estela corta**: lo de 0,03 s, tope 0,9 u y más fina. Ahora se ve la
  flecha, no una raya.
- **Según dónde cae** (`ArrowSurface`, `ArrowFlight.step`):
  - **Criatura:** como antes. Daño por tensión, se clava 3 s y 1 de
    cada 2 se recupera.
  - **Madera** (árboles, troncos, construcciones; lo que no es piedra
    en `flightWorld.obstacles`, cruzado con `SceneryObstacles.firstAlong`
    sin saltarse troncos finos): se clava, entra 0,04 u y **se queda
    10 min**. Se recoge al pasar a menos de 0,9 u (`pickNear`, aviso
    «+1 flecha»).
  - **Piedra** (las rocas, y el suelo de los biomas de roca y
    acantilado): **se rompe** con astillas grises y desaparece.
  - **Tierra, arena o pasto:** cae y **queda tirada** como objeto suelto
    del mundo (`camp.dropAt`, el mensaje `soltar` de siempre). Se recoge
    igual que lo demás y viaja en el coop.
  - **Agua** (el mar o un lago de celdas, `water.md` §12): **se hunde**
    con una salpicadura. Los lagos se miran con `cellWaterAt` en 4
    muestras del tramo (`ArrowWater.firstWet`), así no los cruza de un
    salto (§18.32).
  - **Los titanes** no cuentan como madera: sus formas se saltan.
- **Flecha de fuego** (`fuego.md`): la que pasa cerca de una fogata o de
  una celda que arde se prende. Al caer, prende lo que arde y se
  consume; si no prende nada, se apaga y cae como cualquiera.
- **Serializable:**
  - `Arrow.toJson` y `fromJson` guardan id, posición, velocidad,
    tensión, edad, clavada y encendida;
  - `ArrowFlight.toJson` y `loadJson` guardan las clavadas en madera;
  - la física es determinista (sin azar).
- **Coop** (el dueño: «que las flechas sí se vean en coop»):
  - **Al disparar,** quien dispara manda `f7flecha` con la flecha
    (posición, velocidad, tensión, gravedad y si va encendida). Los demás
    la simulan con la misma física, que es determinista y no usa azar, y
    la ven volar.
  - **Al caer manda quien disparó.** Hace el daño, deja lo tirado y
    prende. Después manda `f7flechafin`:
    - clavada en madera: la flecha entera, que queda igual para todos;
    - en una criatura: los demás no la dejan clavada en madera;
    - si no, se acabó: rota, hundida, tirada en tierra o consumida.
  - **Las copias de los demás solo se ven y se oyen:** sin daño, sin
    soltar y sin prender.
  - **Tiradas en tierra:** son objetos sueltos del mundo (`soltar`) y
    viajan como siempre.
  - **Recoger:** `f7recoge` lleva dueño e id. La saca para todos.
  - **Guardado:** las clavadas en madera se guardan con el mundo
    (`extra.flechas`, `CampController.worldExtra`) y viajan al que entra
    en `f3mundo`.
  - **Tests:** `arrow_coop_test`.
- **Tope de 48 flechas** en vuelo o clavadas (antes 24); con más, se va
  la más vieja.
- **Tests** (`arrow_physics_test`):
  - sube, se frena y vuelve;
  - más tensión, más lejos;
  - en madera se clava, se queda y se recoge;
  - en piedra se rompe, en tierra cae y en agua se hunde;
  - la criatura delante del árbol se lleva la flecha;
  - se prende al pasar por fuego;
  - las clavadas se guardan y vuelven.

### 18.30.1 Se clava en el tronco (2026-12-30, pedido del dueño)

La flecha se clava en la madera: el tronco es un cono del pie a la copa
(`TrunkHit.Along`) y la bola de hojas no la frena. Vale para el árbol en pie,
el tocón y el tronco caído. Prueba: `FlechaTroncoTest`.

### 18.31 Hechizos que se leen de un vistazo (pedido del dueño, 2026-12-09)

El dueño: «a los hechizos ponles efectos más claros y más convincentes.
Que se note que estás lanzando un hechizo». Antes había chispas sueltas
al soltar, la luz de la mano crecía con la carga y el impacto era un
estallido de chispas.

Ahora cada hechizo tiene cinco momentos. Cada uno con su color y su
forma (`SpellLook`, `combat/domain/SpellLook.cs`):

1. **Pose y mano encendida.**
   - **3.ª persona:** como hasta ahora, la izquierda sube con la luz
     (`BodyArms`).
   - **1.ª persona:** la luz de la mano (`HandView._spell`) late más
     fuerte a carga plena.
2. **Carga.** El color del elemento se junta en la mano:
   - **1.ª persona:** motas (`HandView`, 5 motas) giran alrededor de la
     luz y se cierran hacia ella a medida que carga; a carga plena giran
     rápido y pegadas.
   - **3.ª persona:** motas del mundo (`FightZoneView.gather`) caen
     hacia la luz del cuerpo desde 0,4 u. Son unas 12 por segundo al
     empezar y 30 a carga plena.
   - **Coop:** los demás ven la carga sobre tu mano (§18.33).
3. **Disparo.**
   - Un destello en la mano: el núcleo grande y breve (0,12 s) más 6
     chispas.
   - En la vista, la luz de la mano se infla al soltar
     (`HandView.castFlash`, 0,2 s).
   - Un retroceso de cámara mayor que antes, que crece con la carga.
   - El sonido del elemento, como antes.
4. **Proyectil.** La estela del núcleo (§17.6.2) más una estela propia
   del elemento:
   - **fuego:** brasas que suben;
   - **hielo:** escarcha clara;
   - **agua:** gotas;
   - **rayo:** destello en la línea, como antes.
5. **Impacto.** El estallido de antes, más:
   - un **anillo** que se abre plano sobre el suelo
     (`FightZoneView.ring`, ≤ 8 a la vez, 1 draw);
   - **motas** propias del elemento;
   - una **luz breve** del color (`CampController.lightHooks`, entre las
     4 luces de siempre).

| Hechizo | Forma | Anillo (u, s) | Luz (alcance, s) | Extra |
|---|---|---|---|---|
| Bola de fuego | fuego | 1,3 · 0,45 | 6 · 0,4 | brasas que suben; en el suelo **prende el pasto** (`fuego.md`) |
| Lanza de hielo | hielo | 1,0 · 0,4 | 5 · 0,3 | astillas claras |
| Ola (agua) | agua | 1,6 · 0,55 | 4 · 0,3 | gotas que suben y caen |
| Rayo | rayo | 0,9 · 0,25 | 7 · 0,15 | destello blanco grande en el blanco |
| Puño de tierra | tierra | 2,0 · 0,6 | — | polvo claro |
| Curar, Sanar | curación | 1,1 · 0,7 | 4 · 0,5 | motas verdes que suben en columna |
| Vigor, Aura | guarda | 1,1 · 0,7 | 4 · 0,5 | motas doradas que suben |
| Impulso, Paso fugaz, Caída lenta | viento | 0,9 · 0,35 | — | — |

**Presupuesto:**
- todo sale de las chispas de siempre (tope 200, 1 draw) y de los
  anillos (tope 8, 1 draw);
- un hechizo suma a lo más 60 chispas (carga 30/s, impacto ≤ 60) y una
  luz;
- `spell_look_test` comprueba los topes;
- < 0,3 ms por hechizo.

**Más:**
- la Bola de fuego que cae al suelo prende el pasto (`fuego.md`);
- con `--foto-hechizos` se pueden lanzar también los del catálogo que
  todavía no se aprenden (fuego, hielo, tierra), solo para las fotos.

**Fotos:**
- `--foto-hechizos` saca cada hechizo activo en 1.ª persona en sus tres
  momentos: `<id>_carga`, `<id>_disparo` e `<id>_impacto`;
- la bola de fuego, también en 3.ª persona.


### 18.32 Fotos que encuadran lo suyo y hechizos más claros (pedido del dueño, 2026-12-10)

El dueño: «a los hechizos ponles efectos más claros y más convincentes.
Que se note que estás lanzando un hechizo». Además, en las fotos de
`--foto-armas` la manga tapaba media pantalla y las de `--foto-flecha`
no mostraban lo que nombraban.

**Golpe de trabajo con la manga en su cono.**
- El golpe de hacha o pico (`ChopSwing`) arma el brazo con
  `HandView.swingArm` y le aplica `sleeveFix` como el reposo (§18.27).
- La herramienta se corrige en la mano: la punta queda donde estaba.
- `sleeve_test` recorre el golpe entero: el codo nunca sale del cono.

**Fotos con pausa (`PhotoHold`).**
- La captura llega 0,3–0,5 s después de `estado.txt`. Al escribirlo, el
  combate y el guion quedan quietos 1,1 s: la foto muestra ese instante.

**`--foto-flecha`, cada toma con lo suyo.**
- Antes de empezar lleva al viajero fuera de la base de la prueba (en
  su radio no arde nada): 8 u más allá del primer árbol a ≥ 40 u. Busca
  el rumbo con menos piedras y troncos en los primeros 7 u y mira hacia
  ahí todo el guion. Lo que pasa se anota en `notas.txt` y los fallos en
  `errores.txt` (el guion ya no se queda quieto si algo falla).
- `tiro_frente` y `flecha_fuego`: la flecha cruza de perfil a 0,75 u
  frente a la cámara.
- `tiro_arriba`, `tiro_arriba_cae`, `flecha_tirada`.
- `fuego_prende`, `fuego_crece`, `fuego_lejos` y `quemado`, en 3.ª
  persona desde atrás: el pasto prende en tres puntos en abanico.
- `arbol`, `flecha_clavada` y `arbol_arde`: lleva al viajero a 2,5 u del
  árbol de pie más cercano, de hoja ancha si hay (las ramas bajas del
  pino tapan la flecha); la flecha sale desde 1,2 u al costado para
  quedar clavada en diagonal, y después el árbol se prende.
- La armadura va puesta (cota de escamas y un complemento): las tomas en
  3.ª persona la muestran (§18.34).

**Hechizos.** Además de §18.31:
- **Al soltar:** un anillo de frente hacia la mira (0,22 u, 0,3 s).
- **Al impactar:** anillo, **cúpula** (media esfera que se infla y se
  desvanece, `FightZoneView.dome`, ≤ 4, 1 draw) y destello. Más, según
  el elemento:
  - **fuego:** estelas de brasas;
  - **hielo:** astillas en punta y escarcha;
  - **agua:** una columna que salpica;
  - **rayo:** cae del cielo en zigzag con una rama
    (`FightZoneView.lightning`), con destello grande y estelas; sin
    blanco, pega en el suelo de la mira;
  - **viento:** anillo doble y rachas.
- Las chispas alargadas (`streaks`, `spikes`) se orientan por su eje.
- **Presupuesto:** `SpellLook.budget` suma los extras (rayo 8, hielo 7)
  y sigue bajo el tope; `spell_look_test` lo comprueba.
- `--foto-hechizos` mira hacia la piedra o el tronco más cercano a
  3,5–8 u (en campo abierto el hechizo se iba lejos) y saca el impacto
  0,2 s después de que pega de verdad (respaldo a 3,6 s): el destello de
  0,12 s ya pasó y se ven el anillo, la cúpula y las motas.
- La cúpula es translúcida (alfa 0,45) y no sale en curar ni en guardar,
  que caen sobre uno: tapaba toda la vista.

**Pulido (pedido del orquestador, 2026-12-11).**
- **Impulso:** una onda de aire clara: además del anillo del suelo, uno
  de pie alrededor del cuerpo hacia donde empuja, y mientras sale
  disparado (0,45 s) un anillo cada 0,09 s que lo sigue
  (`_windWake`). La onda del suelo quedaba atrás y no se veía. La foto
  del impulso es en 3.ª persona (`impulso_3p_*`).
- **Hielo y agua:** anillo, cúpula y luz más grandes; astillas más
  largas y gruesas; la columna de agua más brillante y de gotas mayores.
- **La flecha quieta** (clavada o tirada) se dibuja ×1,5 y las plumas
  son más claras y altas: a tamaño real el pasto la tapaba.
- **Arreglo:** la flecha que cae en tierra queda como objeto suelto y se
  dibujaba con el guijarro de respaldo. Ahora es una flecha acostada
  (`ResourceMeshes.item`, `dropped_arrow_test`).
- **Fotos:** `armadura` (3.ª persona lo más cerca, §18.34); la flecha
  clavada a 1,7 u del árbol; `pasto_bajo` lleva al viajero al lugar más
  ralo a ≤ 64 u (playa, roca, meseta) y ahí sale `flecha_tirada`,
  mirando al punto donde cae.

### 18.33 La carga del hechizo se ve en coop (2026-12-10)

- Mientras cargas, mandas `f7carga` cada 0,2 s con el hechizo y la
  carga (`ChargeSender`).
- Los demás (`RemoteCharges`) dibujan motas que se cierran en la mano de
  tu viajero, con un destello cada 0,1 s. Sin mensaje en 0,7 s, se
  olvida.
- `remote_charge_test`.

### 18.34 La armadura sobre el viajero (2026-12-10)

- Lo puesto se ve en 3.ª persona (`GearLook.of`): peto o cota del tono
  de la armadura, hombreras, cinturón, la capa del manto de plumas y el
  dije del complemento. Son nodos del `TravelerModel` (`setGear`).
- **Coop:** `f7equipo` con armadura y complemento al cambiar y cada 4 s;
  cada avatar remoto se viste igual.
- `gear_look_test`.

## 19. Golpes por volumen (Combate v2, pedido del dueño 2026-12-13)

«El filo del hacha tiene su volumen y pega solo donde toca»; al talar,
el corte se abre donde entró el filo, y lo mismo para pelear con espada,
flecha y lo demás.

- **Todo golpe es un volumen que se barre a paso fijo** (1/60 s, nunca
  por cuadro). Entre un paso y el siguiente se prueba el camino
  completo, para que un golpe rápido no atraviese el blanco. Nada de
  áreas.
- **Espada, mandoble, bastón y puños** (§18.8, §18.12): ya iban así. La
  hoja visible, extendida a su alcance, se barre en 4 subpasos
  (`BladeSweep`, `HitParts.sweep`) contra las esferas del cuerpo de cada
  criatura (cabeza, torso, patas, cola). El golpe cae en el punto de la
  hoja que tocó.
- **Flecha** (§5, §18.30): ya iba así. Cada paso es un segmento que se
  prueba contra las esferas de las criaturas, los troncos y las piedras
  (`obstacles.firstAlong`) y el agua; se clava donde lo cruza.
- **Hacha (nuevo, `recursos.md` §5.14)**: el tajo ya no es el arco de
  ±75° que se evaluaba una sola vez en el impacto (`ToolSweep`).
  - La hoja es una **cápsula** (`ChopBlade`, `resources/domain/ToolBlade.cs`):
    radial al cuerpo, de 0,3 a 0,72 u del eje, 0,05 u de medio grosor.
    Sigue el barrido de la animación (`ChopSwing.sweepAt`), de atrás a
    la derecha hacia la izquierda.
  - Solo corta mientras barre (`ChopSwing.cutFrom`–`cutTo`, 0,25–0,35 s
    del tajo). Cada paso fijo se barre del ángulo anterior al de ahora,
    en subpasos de ≤ 0,06 rad (4 cm en la punta).
  - Le pega a los volúmenes de lo que hay: troncos en pie (cápsula de la
    base a la copa), arbustos, matas, tocones y troncos caídos. Gana lo
    que la hoja encuentra primero.
  - **La altura de la hoja la fija la mira al empezar el tajo**, donde la
    vista cruza lo que apuntas (§5.13). El brazo de 3.ª persona sube o
    baja hasta esa altura.
  - **La muesca se abre a la altura y del lado donde entró el filo**: la
    altura, en el eje del tronco; el lado, el ángulo del punto de
    contacto (`'a'` del pedido `golpe`), ya no el lado desde donde mira
    el viajero. Las astillas salen de ese punto.
  - **La animación se queda donde tocó** (`ChopSwing.pose(hitAt:)`) y
    rebota desde ahí. Antes se clavaba siempre al frente.
  - Lo de los animales y la granja (`onSwingImpact`) y lo chico del suelo
    por la mira siguen en el impacto, si la hoja no tocó nada antes. El
    pico y las herramientas de otros sistemas tienen sus reglas
    (`picar.md` §6).
- **Costo**: la hoja del hacha se prueba solo 6 pasos por tajo, contra lo
  que hay a < 1,7 u. Son unas decenas de pruebas segmento-segmento: nada
  frente al presupuesto de lógica (§13).
- **Medido en el juego** (`--foto-tala` con `--foto-tala-altura`,
  1.ª persona, `combate_v20`):

| Mira a | Muesca y corte | Lado del contacto | Muesca dibujada | Viajero |
|---|---|---|---|---|
| 0,45 u | 0,43 u | 153° (mal: espejado) | 125° | 92° |
| 0,10 u | 0,08 u | 153° (mal: espejado) | 126° | 92° |
| 0,30 u (corregido) | 0,24 u | 52° | 52° | 113° |
| 0,30 u (corregido, otro árbol) | 0,28 u | 32° | −43° | 92° |

  - La hoja tocó con el barrido a 29°, a los 0,317 s.
  - **Arreglo del lado (2026-12-13, dueño):** la derecha de la hoja era
    `adelante × arriba`, o sea la izquierda. Ahora es `arriba × adelante`,
    como la cámara y `_bladeWorld`. El contacto queda 60° a la **derecha**
    del viajero (los ángulos crecen hacia la izquierda), donde entra el
    filo que barre de derecha a izquierda. Antes quedaba 61° a la
    izquierda. Foto: `combate_v20/tala_choque5/muesca_desde_viajero_zoom.png`.
  - La muesca dibujada va en el contacto si ahí no hay raíces (52° → 52°).
    En un árbol con la base llena de raíces, se corre al hueco libre más
    cercano, del mismo lado (32° → −43°; `recursos.md` §5.14).
  - Raster de la caída: 1,2 ms (p95 1,7).
- **Tests**: `pruebas/Features/Resources/ToolBladeTest.cs`.
  - Pega a la altura de la hoja y del lado derecho.
  - Lejos, detrás o por encima de una mata, no pega.
  - Un tajo entero en un solo paso no atraviesa un tronco fino de 0,02 u
    (sin el barrido, las puntas del paso no lo ven).
  - De dos troncos, pega primero el que encuentra antes.
  - La animación se queda donde tocó.

## Teclas del 2026-12-30

El gancho es la **Q** y la habilidad cargada de la criatura la **Z** (`ui.md` §12.3).
Donde este spec diga Q para la habilidad, léase Z.
