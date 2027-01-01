# Spec: combate v3 — armas que se juegan distinto, sin niveles

Estado: **Aprobado** (dueño, 2026-12-31: «Sí, y dale con todo, pruebas de calidad, pero ir publicando de una»). Lo hecho se marca
en sus fases.
Suma a `combate.md`, que sigue mandando en controles, tiempos y sensación.

Pedido del dueño (2026-12-31, resumido): combate tipo Tainted Grail, responsivo. El
arco funciona muy bien, «pero solo tiras flechas y ya está»: diferentes arcos y
flechas. **Sin niveles ni farmeo**: tu experiencia es lo que viviste en el mundo y
los materiales que conseguiste, que te dejan crear más cosas. «¿Y qué es lo único
que te impide usarlo? Nada, tú como jugador aprender a usarlo y ya está.»

## 1. Lo que hay hoy

**Bien, y no se toca**: tres golpes y el fuerte cargado, bloqueo, parry, esquiva,
estamina, postura y quiebre, daño donde toca la hoja, zonas del cuerpo, flecha con
física, ataques que se ven venir y los mismos controles para todo. El jugador ya
**no tiene nivel**.

**Lo que falta:**

- **Las armas de mano se quedan en la madera, el hueso y la piedra.** No hay espada
  de cobre ni de hierro: el hacha de hierro (8,5) pega más que la espada (8).
- **Los tres arcos son el mismo**, cada vez más fuerte. No se juegan distinto.
- **Hay una sola flecha.**
- **Los enemigos comparten cuatro ataques** físicos (mordida, zarpazo, embestida,
  salto) y casi ninguno te pide cambiar de táctica.
- **Las criaturas sí tienen nivel** (hasta 30), y el daño y la postura de las salvajes
  salen de ese número.

## 2. La regla

1. **Un arma nueva es otra forma de jugar**, no un número mayor. Si dos se juegan
   igual, sobra una.
2. **El material abre posibilidades y ayuda un poco.** Del primero al mejor, el daño
   sube como mucho **×1,5**. Quien domina la espada de madera puede vencer a todo.
3. **Nada te prohíbe usar algo.** Sin nivel, fuerza mínima ni puntos. Lo difícil se
   nota al usarlo: una ventana más corta, un peso, un tiempo.
4. **No se farmea.** Pelear no da puntos. Da materiales, recetas, historias y
   práctica.

## 3. Arcos

| Arco | Cómo se juega | Se paga con |
|---|---|---|
| **Corto** | Tensa rápido, se dispara corriendo y montado | Poco alcance |
| **Largo** | Lejos y fuerte; atraviesa a uno y sigue | Hay que plantarse, lento |
| **Doble curva** | A tensión media suelta dos o tres en abanico | Gasta más flechas |
| **Ballesta** | Queda cargada: un tiro listo y pesado, rompe guardias | Recargar te deja expuesto |

- Los tres de hoy pasan a ser el **material** de cualquiera: rústico, cobre, hierro y
  diamante.
- **La cuerda se elige al hacerlo**: fibra (normal), tendón (más fuerza y ruido) o
  seda (silencioso). Una pieza, un cambio que se siente.
- **Tiro justo**: soltar en el instante de tensión máxima da más quiebre. Mantener de
  más hace temblar el pulso.

## 4. Flechas

Se hacen por puñados y se cambian con la **R**, igual que los hechizos con el bastón.
En la mano se ve cuál es.

| Flecha | Qué hace | Con qué |
|---|---|---|
| **Pedernal** | La normal | Palo, pedernal |
| **Punta pesada** | Rompe corazas y quiebra; cae antes | Hierro |
| **De fuego** | Prende braseros, hierba seca y pelaje | Resina, fibra |
| **De hielo** | Enfría y frena; se combina con agua y rayo | Cristal |
| **De sueño** | Adormece sin herir | Bayas (el dardo que ya existe) |
| **Silbadora** | Suena donde cae: distrae o llama | Hueso |
| **De hilo** | Deja un hilo entre dos puntos: tropiezo o tirolesa | Hilo de urdimbre |

Se recuperan como hoy, salvo las que se gastan (fuego, hielo).

### 4.1 Hecho (2026-12-31): largo, corto y tres flechas

- **El largo son los tres arcos de siempre**, con su fuerza y su tiempo. Con la cuerda a
  tope (≥ 95 %) atraviesa a la primera criatura y sigue a ×0,8 de velocidad; a la segunda
  le hace ×0,6.
- **El corto** (`BowForm`) se hace en los mismos tres materiales. Tensa en 0,45 s y no en
  0,8, se camina al 85 % y no al 55 %, sale a 24, 31 o 38 u/s y pega menos por flecha. El
  daño sostenido queda a ±15 % del largo del mismo material (`FlechasTest`).
- **Pesada**: quiebre ×2,5, ×1,35 contra cuerpos duros, cae ×1,8. Lingote de hierro.
- **De fuego**: sale encendida, quema y prende lo que arde, daño ×0,8, no se recupera.
- **Silbadora**: daño ×0,3. Las salvajes a 18 u la oyen durante 7 s: van a ver si está en
  su territorio (la tímida solo mira) y mientras no te ven, pero te oyen igual.
- **R** pasa por las que llevas; si se acaba la elegida sale otra. La punta y las plumas
  cambian de color en la mano, en vuelo, tirada y en el ícono. La barra dice cuál es.
- La flecha viaja por el coop con su clase; una versión anterior la ve como normal.

Falta de §3 y §4: doble curva, ballesta, cuerdas, tiro justo, hielo, sueño e hilo.

## 5. Armas de mano

Cada una con **un gesto propio** en el golpe fuerte, y en cobre, hierro y diamante:

| Arma | Lo suyo |
|---|---|
| **Espada** | La equilibrada: tras un parry, contragolpe inmediato |
| **Espada y escudo** | El fuerte empuja con el escudo y abre guardias |
| **Mandoble** | Barre a varios; un golpe leve no corta su carga |
| **Lanza** | Se planta: quien embiste se ensarta. Sirve montado y se lanza |
| **Maza** | Contra corazas y piedra; aturde |
| **Dagas** (nueva) | Rápidas, cortas y mortales por la espalda |

- El fuego, el hielo y el rayo **se le ponen al arma** con aceites o runas, por un rato.
- **Las de maestro** (`vida_y_economia.md` §5.3) tienen un gesto distinto, no más daño.

### 5.1 La katana: pelear a puro parry (dueño, 2026-12-31)

«Imagínate alguien se crea una katana y se haga un Sekiro». Se forja (`forja_y_hechizos.md`)
y no es una espada con más daño: cambia **cómo** se gana.

- **No es un arma aparte**: es lo que sale de una hoja liviana, larga y curva
  (`forja_y_hechizos.md` §2.5). Todo lo de abajo lo tiene cualquier hoja liviana.
- **Ventana de parry** la más larga, hasta 0,26 s, y se puede encadenar: cada parry deja lista
  la hoja para el siguiente golpe de la cadena (§7.3), sin soltar y esperar.
- **Rompe la postura, no la vida**: cada parry quiebra 35 en vez de 25. Rota, un tajo
  final.
- **Lo que cuesta**: sostener el bloqueo casi no protege (pasa hasta 50 %) y gasta estamina ×1,45.
  Contra lo que no se puede desviar (una embestida de gigante, el fuego) hay que moverse.
- Se nota: chispa y campanada que sube de tono con cada parry seguido.
- Funciona porque las criaturas ahora encadenan 2 y 3 golpes con ritmo cambiado. Va con la
  forja.

## 6. Magia limpia

Pedido del dueño (2026-12-31): limpia, sin puntos, niveles ni experiencia. «Puedo
hacer esto, y si lo combino con esto, y pruebas…».

**Hoy** son 14 hechizos sueltos (7 se aprenden), con pergaminos de la mesa y un
recorrido con la R uno por uno. Mezcla movimiento, curas y daño en la misma lista.

**Se propone**: aprendes **siete elementos**, los mismos de Ecos del Tiempo, y cada uno
responde a los **mismos tres gestos**. Siete cosas que conseguir y nada que memorizar.

| Elemento | Clic: lanzar | Cargar a tope: lo grande | Clic derecho: defenderse |
|---|---|---|---|
| **Fuego** | Bola que quema | Hoguera en el suelo: el aire caliente **te sube planeando** | Aro de llamas |
| **Agua** | Chorro que moja y empuja | Ola | Remolino que desvía proyectiles |
| **Hielo** | Esquirla que frena | Escarcha en el suelo: **congela el agua** para cruzarla | Coraza de hielo que estalla al romperse |
| **Planta** | Espina con veneno | Raíces que atrapan | Zarzas: quien se acerca se envenena |
| **Rayo** | Chispa a lo que miras | Cae del cielo donde apuntas | Quien te toca se sacude |
| **Tierra** | Piedra que rompe corazas | **Pilar** que sube: escalón, tapón o salto | Muro |
| **Luz** | Cura a quien apuntas, también a tu criatura | Círculo que cura a todos | La Barrera de hoy |

- **R** cambia entre los que llevas a mano (hasta cuatro). El maná y los tiempos son los de hoy.
- **Los de movimiento dejan de ser hechizos**: Impulso y los demás pasan a los
  santuarios y sirven con cualquier arma (`santuarios_y_mazmorras.md` §7).
- El **bastón** hace lo grande más grande; la **varita**, todo más rápido.
- Los elementos se **consiguen en santuarios mayores**. No se fabrican. Los
  pergaminos que ya tengas te dan su elemento.

Y encima de esto, **crear los tuyos** en el telar: elemento, forma y remate. Junto con la
forja de armas y cetros está en `forja_y_hechizos.md`.

### 6.1 Sinergias (las de Ecos, en tiempo real)

El dueño (2026-12-31): «ves que en Ecos están estas sinergias por elementos, pues lo
mismo». El primer golpe deja un estado; el segundo lo detona. Seis ya están en
`Elements.cs`; faltan las de hielo.

| Primero | Después | Reacción | Está |
|---|---|---|---|
| Mojado | Rayo | **Tormenta**: ×1,5 y aturde | sí |
| Cargado | Agua | **Cortocircuito**: salta a otro | sí |
| Veneno | Fuego | **Estallido**: gasta el veneno, pega más cuanto más había | sí |
| Quemado | Planta | **Combustión**: igual, con la quemadura | sí |
| Mojado | Tierra | **Barro**: lo atrapa | sí |
| Barro | Fuego | **Cocer**: ×1,5 | sí |
| Mojado | Hielo | **Congelación súbita**: queda quieto | falta |
| Congelado | Fuego | **Derretir**: ×1,5 | falta |
| Congelado | Golpe pesado | **Quebradizo**: ×1,5 | falta |

- Vale para **todo lo que lleve elemento**: hechizo, flecha, bomba, arma imbuida, tu
  criatura, un amigo o el clima. Uno moja y otro electrocuta.
- **Es simétrico**: a ti te pasa lo mismo.

**El lugar cuenta** (hoy la reacción es solo sobre el enemigo):

- **Rayo en el agua**: corre por ella y alcanza a **todos los que la tocan**, con más
  daño cuanto más cerca; al que está metido le pega ×1,5. Lago, charco o suelo mojado
  por la lluvia. Si tú estás dentro, también a ti.
- **Hecho (2026-12-31)** en `WaterShock.cs`: estar en el agua moja en 1 s y la lluvia en 8;
  el rayo corre hasta 12 u por el agua, con 75 % pegado y 25 % en el borde. A ti y a los de
  tu lado les llega un tercio de eso, y a ti nunca más de 20. Se ve el camino del rayo.
- Fuego: prende hierba seca y en el agua se apaga. Hielo: congela la superficie, con los
  que estén dentro. Viento de Corriente: aviva el fuego y se lleva el veneno.
- Metal: quien lleva coraza sufre más el rayo.

Con el movimiento: hoguera, subes planeando, impulso hacia el enemigo y caes con el golpe
en picada. **Nadie te lo dice**: el Códice lo anota después de que te salga.

### 6.2 Debilidades y fortalezas

- Las de `Elements.WeakTo` (×1,5 y ×0,5) siguen, y se suman **corazas, zonas y conducta**
  (§7). Se intuyen mirando: lo peludo arde, lo que vive en el agua conduce.
- Al descubrir una, queda en el Códice y sale como ícono junto a su barra.

## 7. Enemigos que piden pensar

Es lo que más cambia el combate, y sin esto las flechas nuevas no sirven:

- **Acorazados**: por delante rebota. Punta pesada, maza o la espalda. **Hecho
  (2026-12-31)** en `Carapace`: las de piedra o tierra como primer elemento paran, en los
  75° de cada lado de su frente, todo golpe con quiebre menor que 2,5 (entra ×0,4 de daño
  y ×0,5 de quiebre, con chispas y ruido de metal). Pasan la flecha pesada, la maza, el
  mandoble, el pico, el golpe cargado y los hechizos; y todo, si está tambaleada o rota.
- **De manada**: se turnan y rodean.
- **Los que tiran**: obligan a cubrirse o acercarse.
- **Voladores**: arco, gancho o tu criatura.
- **Gente**: bandidos y guardianes que bloquean, hacen parry y se rinden.
- **La bestia de la guarida** (`mazmorras_v2.md` §7): un duelo largo, con partes que
  se rompen y conducta que cambia al herirla.

### 7.1 Quiénes son

- **Bestias** del lugar, que defienden lo suyo.
- **La noche**: hoy las nocturnas te buscan y la luz de la antorcha o la fogata las
  aleja. Se suma algo que solo existe a oscuras: se oye antes de verse, y el fuego
  sirve de arma contra ello.
- **Gente hostil**: bandidos y exiliados de cualquier raza de ese mundo. Pelean según
  su raza: los Roqueños aguantan y bloquean, los Silvanos disparan y se esconden, los
  Mareños buscan el agua, los Celestes atacan desde el aire. **Ninguna raza es
  mala entera**: hay bandos.
- **Lo que trae la amenaza** (`mundo_vivo.md` §15): criaturas y gente cambiadas por
  ella, con el mismo sello a la vista en todo ese mundo.

### 7.2 Que se sienta

Lo que ya hay (chispas, sacudida, retroceso, sonido por capas) llega a **todos** los
enemigos, y cada resultado se distingue aunque no mires el número:

| Pasa | Se ve | Se oye |
|---|---|---|
| Entra bien | El cuerpo cede donde tocó y se frena un instante | Golpe hondo |
| Rebota en coraza | El arma vuelve, chispa | Metal seco |
| Punto débil | Se dobla, chispa grande | Crujido propio |
| Rompes una parte | Se desprende y cambia cómo pelea | Quiebre |
| Lo desequilibras | Pierde el paso, queda abierto | Respiro cortado |
| Está por pegar | Se carga el cuerpo | Su aviso propio, con dirección |
| Se rinde o huye | Suelta el arma, cojea | Voz o quejido |

**Números al pegar** (dueño, 2026-12-31): saltan desde el punto que tocaste, con el
**color del elemento** y más grandes si es crítico, debilidad o reacción, que dice su
nombre. Los golpes seguidos se suman para no tapar la vista. Así la **barra de vida**
tiene sentido: se ve cuánto bajó cada golpe. Se pueden apagar en Opciones («Ver los números al pegar»). Es la única
excepción a «nada flota sobre las criaturas» (`ui.md` §12.1), y solo en pelea.

Heridos se mueven como heridos. Entre ellos se avisan, se cubren y se asustan.

Todos avisan con el cuerpo antes de pegar, como hoy. Se ve lo fuerte que es alguien
por **tamaño, cicatrices, coraza y conducta**, no por un número.

### 7.3 Que no se sientan lentos

El dueño: «cómo te atacan las criaturas […] se puede sentir muy sluggish». Medido con
una pelea simulada con el código del juego (2026-12-31, 60 s por caso):

| Caso | Lo que pasa |
|---|---|
| Una salvaje y tú quieto | **22–27 ataques por minuto**: uno cada 2,2–2,7 s. El 53–57 % del tiempo descansa o ronda |
| Te mueves de lado | **14–16 por minuto**. El 37–41 % del tiempo solo camina hacia ti |
| Le pegas cada 0,4 s, sin contar tu estamina | **Cero ataques en un minuto**: cada golpe leve le corta lo que hacía |

Causas: siempre hace el mismo ciclo entero (acercarse, plantarse, preparar, pegar,
descansar, rondar); se queda **quieta** mientras prepara; ataca **de a uno**, y un golpe
leve siempre la interrumpe.

Se propone:

- **Atacar en movimiento**: la mordida y el zarpazo se preparan corriendo. La embestida
  empieza lejos, no al llegar.
- **Cadenas de 2 y 3 golpes** con ritmo cambiado; el descanso largo solo al final, y ahí
  se castiga.
- **Aguante propio**: un golpe leve no corta un ataque ya lanzado. La cortan el fuerte, el
  parry, la postura rota y el punto débil. Tras dos golpes seguidos, se zafa o responde.
- **Reacciona a ti**: si te curas, tensas el arco o le das la espalda, aprovecha. Si
  huyes, te corta el paso.
- **Rondar es amenazar**: finta, gruñe, busca tu lado; nunca espera parada.
- **Se sigue leyendo**: el aviso no baja de 0,35 s. Más ritmo, no golpes injustos.
- Metas: descanso ≤ 30 % del tiempo; 30–40 ataques por minuto de una especie rápida y
  18–25 de una pesada; en manada, como mucho 2 preparando a la vez.
- **Tú también**: se mide lo mismo de tu lado (§10).

La prueba de esta tabla queda en la suite, con las metas como límite.

**Hecho (2026-12-31)**, `WildRhythm.cs`. La misma medida, después:

| Caso | Rápida | Media | Pesada |
|---|---|---|---|
| Tú quieto | 40 por minuto | 38 | 30 |
| De lado | 34 | 34 | 26 |
| Le pegas cada 0,4 s | 31 | 34 | 28 |
| Tres juntas, entre todas | 50 | 53 | 41 |

- Descanso: 31 % la rápida, 32 % la media y 43 % la pesada, que es la que se castiga.
- Como pega más seguido, **cada golpe pesa menos** (×0,65; el tope a tu montura bajó de
  5 % a 3 %): el daño por minuto queda parecido.
- **En grupo se turnan**: cada compañera que va por lo mismo le suma 1,6 s de espera.
- La que corre menos que tú no te alcanza: huir de una pesada sirve.
- Falta: la finta y el gruñido mientras ronda.

- **Las de cuerpo largo también atacan.** No se las deja acercarse más que el largo de su
  cuerpo, y desde ahí su golpe «no alcanzaba»: se quedaban plantadas. Ahora esa distancia
  (`HeldAt`) cuenta como llegar (2027-01-01).

### 7.4 Los efectos son luz (dueño, 2026-12-31: «los efectos están medio meh, ¿no?»)

Eran bolitas de seis caras y de cerca se veían hexágonos. Ahora, con matemática en la placa:

- **Chispa** (`chispa.gdshader`): un cuadrado de cara a la cámara con un corazón claro y un
  halo del color que se desvanece. Alargada es un trazo con las puntas redondas. Una malla
  y un dibujo para todas (tope 360).
- **Rayo** (`FightZoneView.Arc`): la línea se quiebra por la mitad tres veces, cada vez
  menos, con ramas; parpadea 3 veces con otra forma. Va de la mano al blanco, cae del cielo
  y corre **por la superficie del agua** entre las criaturas.
- **Onda** (`onda.gdshader`): el anillo y la cúpula se leen por el borde.
- Se dibujan **después del agua**; antes ella los tapaba.
- La luz de la mano que carga es la misma chispa.
- **Nadando a flote se ve el arma** en la mano, en 1.ª y 3.ª persona. Las herramientas no.

## 8. Pelear como tú quieras

- **Sigilo**: agacharse, el viento y el ruido cuentan. Se puede no pelear.
- **El lugar pelea**: hierba que arde, agua que conduce, rocas que caen, barrancos.
- **Tu criatura y el gancho** se encadenan con todo esto (`combate.md` §17.10).

## 9. No hay clases: eres lo que llevas

El dueño (2026-12-31): «no existen clases […] te equipas algo […] y te haces un rogue».
Sin niveles ni puntos: **lo que te pones, lo que conseguiste y lo que sabes hacer**.

- Llevas arma, armadura y **dos complementos** (hoy es uno). Con uno solo no se puede
  combinar.
- **Cada pieza cambia una regla**, no suma un porcentaje. Algunas dan una habilidad que
  se activa.

| Complemento | Qué cambia |
|---|---|
| Velo | Quieto y agachado, te vuelves invisible; atacar lo rompe |
| Sombra gemela | Apareces a la espalda del que miras, si no te vio |
| Daga del ausente | Por la espalda siempre es crítico |
| Corazón de tormenta | Tus golpes en mojado saltan a otro |
| Raíz honda | Parado no te mueven, y bloquear devuelve parte del golpe |
| Brasa fiel | Tu fuego no te quema, y arder te hace más rápido |
| Vínculo | Tu criatura hace la sinergia que tú empezaste |

| Si juntas | Te sale algo como |
|---|---|
| Velo + Daga del ausente + dagas | Pícaro |
| Corazón de tormenta + cetro de cobre + agua | Mago de tormentas |
| Raíz honda + escudo + coraza | Guardián |
| Vínculo + lanza + montura | Jinete |
| Arco largo + silbadora + Velo | Cazador |

- El juego **nunca nombra** estas clases. Cambias de estilo cambiando de equipo, fuera de
  pelea.
- **Por la espalda** ya cuenta sin nada: ×1,3, y más si no te vio. Se mide de verdad, por
  dónde tocó el arma.
- Los de hoy que solo dan un porcentaje (Colmillo, Ojo de halcón…) se rehacen con una
  regla propia; quien los tenga, los conserva.
- Salen de mazmorras, bestias, maestros y del taller, con los materiales de
  `forja_y_hechizos.md`.
- Tope: ninguna combinación pasa del ×1,5 de daño sostenido; lo prueba `StyleBalance`
  con todas las parejas.

### 9.1 La experiencia es tuya

- El **Códice** anota lo que aprendiste peleando: qué ataques tiene y a qué es débil
  cada criatura, después de verlo. Es saber, no bonificación.
- Un **maestro** enseña una técnica: una vez, mostrándola y practicándola con él.
- En el mundo te reconocen por lo que hiciste, no por un nivel.

## 10. Que se sienta responsivo

- Del clic a que se mueva el arma: ≤ 1 cuadro. A 30, 60 y 144 FPS pega en el mismo
  instante (paso fijo de hoy).
- La esquiva corta el final de cualquier golpe. Lo pulsado un poco antes de tiempo se
  recuerda **0,15 s** y luego se olvida, para que nada quede en cola.
- Igual en primera y tercera persona.
- `StyleBalance` se amplía: ningún arma se aleja más de ±15 % de las de su material, y
  entre el primero y el mejor nunca se pasa de ×1,5.

## 11. Fases

0. **Que las criaturas ataquen con ritmo** (§7.3): **hecha (2026-12-31)**.
1. **Sinergias en el agua y números por elemento: hechas (2026-12-31)**. **Arco corto y
   largo; flecha pesada, de fuego y silbadora: hechos (§4.1)**. **El
   acorazado (§7): hecho.**
2. **Armas de metal** con su gesto propio, y las dagas.
3. **Enemigos**: manada, los que tiran y la bestia de la guarida, junto con la fase 1
   de `mazmorras_v2.md`.
4. **La magia de siete elementos**, las sinergias que faltan y los complementos que cambian
   reglas.
5. **Gente hostil, la noche** y las técnicas de maestros.

Cada fase se prueba peleando de verdad, en las dos cámaras, y midiendo el tiempo de
respuesta.

## 12. Por decidir (con mi recomendación)

1. **¿Se quita también el nivel de las criaturas?** Sí: que se hagan fuertes por lo que
   viven contigo (técnicas que aprenden usándolas, vínculo, edad y tamaño). Lo de las
   salvajes pasaría a verse en el cuerpo. Las que ya tienes conservarían su fuerza.
   Detalle: `companeras_v2.md`.
