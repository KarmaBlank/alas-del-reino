# Energía y máquinas

**Estado:** Aprobado (dueño, 2026-12-28: «Energía y máquinas»). Etapa 1.
§5.1 y §5.2: aprobado (dueño, 2026-12-28: «Sí, sigue», a la pregunta «¿Sigo
con forzar las máquinas y el poste de hierro?»).
Detalla `progresion_y_automatizacion.md` §5, §6.1 y §6.2 (energía). Donde
difieran, manda este. Lo de §6.3 (telares de paso) **no** está aprobado.

## 1. Qué es

El segundo camino para automatizar: en vez de criaturas y gente, el viento
y el agua. Un molino hila la fuerza del viento en **hilo de urdimbre**, el
hilo del que está tejido el mundo; tú cuelgas ese hilo de poste en poste y
lo que ate se mueve. Se ve entero: aspas, hilo, máquina y lo que sale.

El lazo completo de la etapa 1:

> veta viva → taladro → cofre → horno con energía → cofre

Los dos caminos conviven: una estación con hilo también la puede atender
una criatura, y suman.

## 2. Reglas que no se rompen

- **Nada de menús.** Se construye con el martillo y se ata con la mano.
- **Poca energía frena, nunca corta** ni rompe nada.
- Hay una fuente que sirve en todos lados (la caldera) y gasta; las
  gratis dependen del lugar.
- El juego no marca las vetas: se ven de lejos.
- Lo caro del final (tiers 4 y 5, ámbar, hebra) no sale de una máquina.

## 3. De dónde sale (fuentes)

La unidad es el **pulso**. El dueño (2026-12-28): «tendría que ser fácil de
entrar y un ceiling alto», «que diga más fácil esto genera X pulsos». Cada
fuente da **siempre lo mismo en el mismo sitio**: el clima no cambia las
cuentas. Se elige por el lugar:

| Fuente | Genera | Dónde | A cambio |
|---|---|---|---|
| Caldera | 4 | Donde sea, también bajo tierra | Quema leña o carbón |
| Molino | 1 a 6 según el sitio | Al aire libre | Hay que buscar la altura |
| Rueda de agua | hasta 5 | En un río | Atada al río |

Todo va redondeado a medio pulso.

- **Caldera.** Con leña o carbón en la mano, **E** echa hasta 5. Aguanta
  300 s de fuego. A toda fuerza duran: carbón mineral 30 s, carbón vegetal
  25, madera 20, resina 10, palo 5. Sola toma **carbón** de los cofres de
  al lado; la madera no, para no quemar la de construir. Quema solo lo que
  las fuentes gratis no cubren y, si nadie pide, no gasta. Así un taladro
  de carbón mantiene dos calderas.
- **Molino.** 3 en lo llano. Se compara el suelo con el promedio de 8
  puntos a 60 u: sube 1 pulso cada 5 u por encima (cerro, cresta) y baja 1
  cada 7,5 u por debajo (valle), entre 1 y 6. En la costa (3 de los 8
  puntos en agua) suma 1,5. En el lomo de un titán da 6; en una balsa, 4.
  **Bajo tierra no se puede poner.** El viento de cada momento solo mueve
  las aspas.
- **Rueda.** `5 × corriente / 0,9`, con la mejor corriente a 2,5 u. Fuera
  de un río no se puede poner.
- Dos molinos a menos de 6 u se tapan el viento: cada vecino quita 25 %
  (mínimo 40 %).
- **Antes de poner:** con la pieza en el martillo se lee «Aquí genera 4,5
  pulsos» y las aspas del fantasma ya giran a esa velocidad.

## 4. El hilo

- Se hace en el telar: 2 fibra y 1 cristal dan 6 hilos.
- Con el hilo en la mano, **E** en un poste, fuente o máquina ata la
  punta. El hilo cuelga de tu mano mientras caminas. **E** en el
  siguiente la ata ahí. Atar a algo ya unido lo desata y devuelve el hilo.
- **E** al primero otra vez, guardar el hilo o alejarse más de 36 u
  suelta la punta sin gastar.
- Un tramo mide 18 u como mucho y cuesta 1 hilo cada 6 u.
- Cada poste aguanta 6 hilos; lo demás, 4. Por el hilo pasan los pulsos
  que sean: no hay tope ni se quema (el dueño preguntó; igual que en
  Satisfactory). Al mirar un poste se lee «4 de 6 hilos».
- Desarmar una pieza devuelve sus hilos a quien los ató (o al anfitrión, si
  ya no está en la sala).
- Entre obras distintas se puede, salvo que una se mueva (balsa, lomo de
  titán): ahí, solo dentro de la misma.

## 5. La red

- Todo lo unido es una red. Se numera **solo al atar o desatar**, por
  componentes. Nada avanza hilo por hilo.
- `fuerza = min(1, lo que dan / lo que piden)`. Cada máquina trabaja a esa
  velocidad. Se recalcula 4 veces por segundo.
- Lo que no trabaja no pide: un horno sin pedidos no gasta.

| Pide | Pulsos |
|---|---|
| Taladro | 2 |
| Horno, yunque, telar, mesas | 1 |

- Una estación con hilo avanza como si la atendiera un viajero (velocidad
  1 × fuerza) y suma con quien la atienda, hasta el tope de siempre (2).
  El horno sigue quemando combustible: por eso vale una veta de carbón.
  La leñera no se conecta: leñar es de criaturas y gente.

### 5.1 Forzar una máquina

Para quien quiere exprimir un sitio: una veta admite solo tres taladros.

- Con un **cristal** en la mano, **E** en un taladro o una estación con
  hilo lo engasta: «Forzar: doble de rápido, usa 6 pulsos». Otra vez **E**
  con un cristal en la mano y vuelve el que estaba puesto.
- Forzada va al **doble** y pide el **triple**. Un taladro: 10 por minuto
  por 6 pulsos. Una estación: velocidad 2 por 3 pulsos; con quien la
  atienda llega a 3 en vez de 2.
- Conviene cuando falta lugar o veta y sobra energía. Si la red no alcanza,
  frena a todos por igual, como siempre, y la forzada puede quedar más
  lenta que antes. Por eso avisa antes: «Forzar: usa 6 pulsos y a tu red le
  faltarían 3,5».
- El cristal no se gasta. Desarmar la máquina lo devuelve a quien lo puso,
  o al anfitrión. El corazón de una torre no se fuerza.
- Se ve: el cristal flota encima de la máquina y late, saltan chispas y la
  barrena golpea al doble y más agudo.

### 5.2 Poste de hierro

- 3 lingotes de hierro y 1 de cobre. Mide casi el doble que el de madera.
- Aguanta **10 hilos** (el de madera, 6) y un tramo que empiece o termine
  en él llega a **30 u** (los demás, 18). Tira más tenso: cuelga 5 % de lo
  que mide.
- Cuesta el mismo hilo por u. La punta que llevas se suelta a las 36 u.

## 6. Vetas vivas

- Peñascos de 6 a 9 u (con 3 a 5 no se veían a 75 u) con la mena a la vista. No se agotan.
- Una por celda de 800 u donde quepa (tierra seca, pendiente suave, lejos
  de aldeas, templos, santuarios y del inicio). Salen de la semilla.
- Cobre 30 %, hierro 30 %, carbón 25 %, piedra 15 %. La más cercana al
  inicio es de cobre o de piedra.
- Se ven desde 600 u. De noche la mena brilla un poco.
- A mano no dan nada: el valor es poner un taladro.

## 7. Taladro

- Va a menos de 1,6 u del borde de una veta viva; si no, el martillo dice
  «Aquí no hay veta viva». El brazo se gira solo hacia la roca. Tres por veta como mucho.
- Saca 1 de mena cada 12 s con fuerza 1. Va al cofre más cercano a 8 u que
  lo acepte (la regla de `PostRules`). Sin cofre o llenos, para y no pide.
- La barrena baja, gira y salta polvo. Con poca fuerza gira más lento.

## 8. Cómo se ve

- **Aspas** de tela que giran según el viento, de cara a él; la **rueda**
  gira con la corriente; la **barrena** con la fuerza.
- **Hilo:** cuelga con su propio peso y es dorado. Cuentas de luz corren de
  la fuente a la máquina, más grandes y con el hilo más dorado cuanta más energía pasa. Sin
  energía queda pálido y quieto.
- **Caldera:** fuego que se ve por la boca, luz y humo mientras quema.
- Cerca de una pieza (3 u), la que mires dice una sola cosa:
  - fuente: «Molino de viento · genera 6 pulsos»; caldera apagada: «sin
    fuego: échale leña o carbón»;
  - poste: «4 de 6 hilos · genera 10 · usa 8 · sobran 2» (o «faltan 3»);
  - máquina: qué le falta (hilo, pulsos, cofre, lugar, pedido, material)
    o, si va bien, «usa 2 pulsos» y cuánto saca por minuto.
- Todo procedural y en tiempo real, nunca por cuadro.

## 9. Guardado y coop

- `energia.json` del mundo: los hilos (par de piezas), el fuego que le
  queda a cada caldera y las máquinas forzadas. Las redes se
  arman al cargar; el avance de un taladro no se guarda. Se guarda sin
  esperar al disco (esperarlo costaba un cuadro de 7 ms).
- Decide el anfitrión: el invitado pide atar y desatar, y recibe los
  cambios. Quien entra recibe los hilos. Lo que saca un taladro viaja como
  un cambio (cofre, objeto, cantidad).

## 10. Costo

- Reglas: 200 máquinas y 400 hilos, menos de 0,3 ms por revisión (4 por
  segundo).
- Dibujo: se dibuja a menos de 140 u, con tope de 1 500 tramos. Menos de
  0,4 ms por cuadro en una obra de 12 máquinas y 40 hilos.
- Medido (2026-12-28, release, 7 piezas y 4 hilos sobre la veta): 0,11 ms
  por cuadro de media, 0,59 el peor, 60 FPS de día y de noche. Falta
  medir en vivo una obra grande.
- Tope de 24 taladros por obra, para que nadie funda su partida.

## 11. Después (no en esta etapa)

Las cintas ya tienen su spec (`cintas.md`). Lo próximo: solar junto
con batería. Que los ríos y las crestas muestren su fuerza en el
mundo (vetas de corriente, pasto más tumbado). Además: separador, fuelle, aspersor, bomba,
puertas, elevador, palancas y sensores; llevar carga entre obras; titán.
Cada una pide su parte aquí antes de programarse.

## 12. Pruebas

- Dominio: numerar redes, fuerza, topes de hilo, rechazo, desarmar,
  cofres, taladro sin cofre, guardar y cargar, mismo resultado en dos PCs.
- En vivo (`--foto-energia`): una veta con molino, postes, taladro, cofre y
  horno. Se mira que el cofre reciba mena y lingotes, y los FPS.
