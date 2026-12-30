# Spec: lo que cambia después de migrar

Estado: **Aprobado** (pedidos del dueño, 2026-12-30; «lo demás, dale»). Al programarse, cada punto pasa a su spec (`criaturas.md`, `clouds.md`,
`clima.md`).

## 1. Movimiento de las criaturas

Pedido: «todavía están muy raros. Se ven muy raros».

- Mirar primero cuál es el problema: tira de fotos de una de cada cuerpo
  (cuadrúpedo, dos patas, serpiente, manta) parada, caminando, corriendo y
  girando, junto a la referencia de un animal real parecido.
- Medir en cada una: cuánto resbala el pie apoyado, cuánto se separan los
  huesos, y si el cuerpo carga el peso sobre las patas que apoyan.
- Sigue siendo todo por fórmulas y física, sin animaciones hechas a mano.
- Ya encontrado (igual en los dos motores, comprobado con huellas): **parados
  en una ladera, los animales giran solos**. En la ladera de prueba el ciervo
  termina 103° más allá, el jabalí 45°, el cerdo 40°, el uro 34°, la oveja 32°
  y la cabra 24°. Es de lo primero que hay que arreglar.

### Revisión del 2026-12-30 (v0.18.1)

El dueño preguntó si las animaciones, la IA y el aspecto de los animales
habían mejorado: **no, siguen igual** que en Flutter. Medido sin ventana con
`Pruebas --animales` (caza y granja); faltan las fotos.

- **De lejos (a más de 30 u, o pasados los 20 más cercanos)** se dibujan con
  piezas simples y **mueven las patas al revés**: el pie se levanta cuando va
  hacia atrás y baja cuando va hacia adelante (`AnimalRig.Pose`, `lift`). El
  pie de abajo se corre por el suelo entre el 36 y el 84 % de la zancada (el
  ciervo, 84 %).
- **Comiendo se dan vuelta solos**, también en el llano: el ciervo da casi
  media vuelta en pocos segundos. De pie no pasa. Bajar la cabeza corre el
  centro del cuerpo, `FaunaBridge.Drive` lo quiere devolver y el cuerpo cree
  que le piden caminar. En ladera pasa en las diez especies (57–180°).
- **Al salir corriendo de golpe la pata se estira** más que su largo: jabalí,
  9 % de las muestras; conejo, 15 % (arranque instantáneo, peor caso).
- **Las criaturas que pacen** sortean en cada decisión si comen
  (`CreatureBrain.Decide`): cambian 5,3 veces por segundo entre bajar y
  levantar la cabeza.
- **IA**: sin nadie cerca solo pasean y comen, a 3,4 u de su casa como mucho,
  y cambian 12–14 veces por minuto. No buscan agua, no van en grupo (solo se
  contagian el susto) y nadie caza a nadie.
- Bien: caminando cerca, el pie apoyado no resbala nada.

### Arreglado el 2026-12-30 (animales v2)

Lo aprobó el dueño. Cómo: `fauna_por_planeta.md` §8.6 y `criaturas.md` §4.5.8
y §5.2.6–8. Medido sin ventana; **falta verlo en el juego**.

| Medida | Antes | Ahora |
|---|---|---|
| Resbalón del pie en el dibujo simple | 36–84 % | 0,6–3,8 % (cangrejo, 4,9 %) |
| Giro en 20 s comiendo o de pie, llano y ladera | hasta 180° | 0,0° |
| Pata más larga que su largo al huir de golpe | 4–37 % de las muestras | 0 |
| Criatura que pace: cambios de cabeza por segundo | 5,3 | 0,3 |
| Especies con alguna unión abierta (de 153) | 72 | 20 (19 solo en la curva más cerrada) |

Los animales ahora van en manada, beben, descansan y el zorro acecha.
Queda: la pata de atrás de afuera en la curva más cerrada, y en el dibujo
simple las orejas del conejo al huir y dormir, la cabeza del ciervo dormido, una
pata de cada lado del cangrejo y las piezas que ya nacían sueltas (las patas de
la oveja, la cabra, el uro y el ciervo no llegan a tocar el cuerpo).

## 2. Guardar y atrapar: «absorber»

**Hecho el 2026-12-30**: `criaturas.md` §7.1.1 y §17.3. Falta verlo jugando.

Pedido: «esto de absorberlos… está medio raro».

Hoy: rendida, se mantiene H y se vuelve luz que entra al pecho del
jugador. La misma luz sirve para guardar y para sacar.

Propuesta: atrapar deja de ser absorber. Rendida, te acercas y apoyas la
mano; ella acepta y se levanta **a tu lado, con su cuerpo**. Guardarla es
despedirla: se va caminando, nadando o volando y se funde con la distancia;
llamarla la trae igual. Sin luz que entra al cuerpo.

## 3. Qué criaturas se montan

**Hecho el 2026-12-30**: `criaturas.md` §19.4. Quedan unas 44 por mundo.

Pedido: «hay criaturas que por su tamaño deberían de poder ser monturas».

Hoy (`planet_species.dart`): primero se sortea el papel (20 % montura, 30 %
compañera, el resto fauna) y **después** el tamaño según el papel: montura
1,1–1,9; compañera 0,3–0,9; fauna 0,15–1,1; ×1,12 en lo frío y ×1,4 la
serpiente. Por eso hay fauna más grande que una montura y no se deja montar.

Propuesta: **manda el cuerpo**. Se monta toda la que mida desde 1,1 y tenga
dónde sentarse (lomo o cuello). El papel deja de decidirlo. Lo que falta
para montarla (riendas, clase por tamaño) queda igual.

A cuidar: cuántas monturas quedan por mundo (hoy 32 de media; las clases se
reparten por puesto), y que las especies de los mundos ya creados no cambien
de cuerpo: solo se agrega que se montan.

## 4. Nubes como humo

Pedido: «las nubes que teníamos al principio… más como humo… como las del
Breath of the Wild».

- Comparar, con la misma cámara y hora, las de hoy con las de los commits
  `f2f63b20` (2026-12-03, las primeras) y `23d8efbd` (2026-12-05, las que
  aprobó con «sí, me encanta»), y que él elija de las fotos.
- Bordes deshilachados y blandos, sin contornos, tonos planos ni
  pinceladas (ya rechazados).

## 5. Clima que se ve venir

Pedido: «se tiene que ver cuando viene una tormenta a lo lejos, como
funciona en la vida real»; «el cambio debería ser solo si está cambiando el
clima».

Hoy: el clima ya existe por zonas de unos 2 km que el viento arrastra
(`WeatherField`), pero el cielo entero se dibuja con el del punto donde está
la cámara (`WeatherTracker`, suavizado en 1,5 s). Una tormenta lejana no se
ve nunca: aparece encima. Volando rápido se cruza una zona en segundos y el
cielo cambia de golpe.

Propuesta:

- La placa recibe un mapa del clima alrededor (un cuadro chico, que se
  actualiza de a poco) y **cada nube usa el clima de su lugar**: la tormenta
  es una masa oscura en el horizonte, con su cortina de lluvia y sus
  relámpagos, que se acerca con el viento y se va.
- Lo que sientes tú (lluvia, viento, luz gris) sigue siendo el de donde
  estás.
- Las nubes no cambian de forma ni de cantidad si el clima no cambia; el
  suavizado de la luz pasa de 1,5 s a algo acorde con el tamaño del frente.
- Determinista por semilla y hora, como hoy: en coop todos ven la misma
  tormenta en el mismo sitio.

## 6. El inventario es del mundo

Pedido: «tu inventario empieza desde cero… Como en Minecraft… Tu inventario
va por el mundo».

- Mundo nuevo: ya es así. Cada mundo guarda su mochila, recetas, equipo y
  criaturas en su carpeta (`mundos.md` §2), y uno nuevo arranca vacío.
- **Hecho el 2026-12-30** (`coop.md` §9.2). El mundo de un amigo: el invitado
  entraba con lo del mundo que tenía abierto. Ahora tiene su propio guardado para ese mundo: la primera vez
  llega sin nada, y al volver encuentra lo que dejó. Se guarda en la PC del
  invitado, por mundo del anfitrión (hace falta un identificador del mundo en
  el saludo: el código de la sala cambia cada vez).

## 7. Menú principal de videojuego

**Aprobado el 2026-12-30.** Su spec es `menu_principal.md`; los textos viejos,
`textos_viejos.md`.

Pedido (2026-12-30): «un menú del juego cuando abrís tipo Minecraft… que se vea
un mundo de fondo generado… cuando le des crear nuevo mundo no te cierre el
juego… que pueda salir al menú principal… Quitar cosas que no tienen sentido, de
cosas que quedaron viejas, de textos».

Hoy (visto en el código y en `mundos.md`): crear o cambiar de mundo ya no cierra
el juego (§8 de esa spec), pero el inicio es un panel sobre el mundo abierto, no
un menú aparte, y en la pausa solo hay «Guardar y salir», que cierra el juego.

Propuesta:

- **Al abrir**: un mundo generado de fondo, con la cámara paseando despacio por
  un lugar bonito, y encima el nombre del juego y pocas entradas: Continuar,
  Mundos, Jugar con amigos, Opciones, Salir. El fondo es un paseo: no se juega,
  no guarda nada y no gasta más que el juego.
- **Mundos**: lista, nuevo mundo (nombre y semilla), jugar, renombrar y borrar
  (borrar pide confirmar). Crear uno lo genera ahí mismo, con la carga a todo el
  ancho, y entras.
- **Pausa**: «Guardar y salir al menú» vuelve al menú principal sin cerrar el
  juego; «Salir del juego» queda solo en el menú principal. En una sala, el
  anfitrión recibe un aviso de que la cierra para todos.
- **Limpieza de textos**: lista de cada texto, botón y panel que ya no
  corresponde a cómo se juega hoy; él la revisa antes de quitar nada.

## Orden sugerido

5 y 4 juntos (las dos tocan las nubes), después 3 (corto), 2 y 1. El 7 no
depende de los otros: puede ir primero.

## 8. Defectos que ya traía el juego

Vistos al comparar foto con foto; están igual en los dos motores y no se
tocaron para no mezclar arreglos con la migración:

- Un hilo de luz de un píxel en la junta entre la pared y el zócalo de las
  mazmorras.
- La cinta que se lleva en la mano termina bajo el suelo si antes se tenía una
  herramienta: el puño escondido guarda la última posición.
- Los animales parados en una ladera giran solos (§1).

Una diferencia a propósito: Flutter alumbraba cada objeto con 16 luces como
mucho y en una aldea de noche algún farol no iluminaba el suelo. Aquí
alumbran todas (hasta 32).
