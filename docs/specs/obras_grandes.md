# Spec: obras grandes (las torres del hilo)

**Estado:** Aprobado (dueño, 2026-12-28: «sí, diseña las obras grandes y
ataca los 3 puntos y publica») y programado.

Los tres puntos: producir mucho no tiene para qué, el final es difuso y las
actividades no se conectan.

## 1. La idea

El planeta está tejido y sus torres se cayeron con quienes las cuidaban. En
**cada ruina** del mundo queda el corazón de una torre. El jugador la
despierta, la abastece y la ve subir pieza por pieza. Terminada, suelta un
**hilo de luz al cielo** que se ve desde muy lejos. Con todas en pie, los
hilos se unen de torre en torre: el mundo vuelve a estar tejido.

- **Quien produce** tiene en qué gastar: cientos de sillares, lingotes,
  tejas.
- **Quien quiere una meta** la ve crecer en el horizonte.
- **Cada actividad aporta**: picar, fundir, cocinar, pescar, tejer y
  explorar.

Nada la marca de antemano y no es obligatoria. Lo que da se nota, pero no
hace falta para jugar.

## 2. Dónde

- Una torre por ruina (`VillageKind.ruin`): según la semilla, entre 1 y 8.
- El corazón se alza en el claro de la ruina, a 4,5 u o más de muros y
  calles, en el punto más llano de 40 candidatos (los mismos para todos).
- Es una piedra con una luz tibia que late; de noche se ve entre los muros.

## 3. Cómo se juega

1. **Despertar.** E en el corazón. Aparece el andamio azul del primer
   tramo.
2. **Traer.** Hay dos formas:
   - E en el corazón entrega de la mochila lo que sirva;
   - **toma solo de los cofres a 8 u**. Un taladro, un horno y un cofre al
     lado la alimentan sin nadie.
3. **Sube sola**, de abajo hacia arriba: una pieza cada 3 s. Con un hilo
   atado y **6 pulsos**, cinco veces más rápido (0,6 s). Con menos, en
   proporción.
4. Al completar un tramo aparece el siguiente.

Cada pieza cuesta **la mitad** que con el martillo (entera serían unas
2.300 piedras por torre: tedio). A cambio, desarmarla no devuelve nada.

Al mirar el corazón se lee **una sola cosa**: qué falta. «Tramo 2 de 4 ·
faltan 34 sillar, 6 lingote de hierro».

Las piezas son las de siempre: chocan, se suben, se copian y se desarman. Si
alguien quita una del tramo en curso, vuelve al andamio.

## 4. Los cuatro tramos

Cada tramo cuesta lo de sus piezas más una **ofrenda** de otra actividad.

| Tramo | Qué se alza | Ofrenda | Actividad |
|---|---|---|---|
| 1 Pie | Base de piedra con arcos en los cuatro lados | 20 leña o carbón | Talar |
| 2 Fuste | El cuerpo, con ventanas y escala por dentro | 12 lingotes de hierro, 12 de cobre | Picar, fundir, automatizar |
| 3 Cámara | Sala volada con galería alrededor | 8 platos cocinados, 8 pescados | Cocinar, pescar |
| 4 Corona | Aguja de tejas | 24 hilos de urdimbre, 6 brotes de luz | Tejer, explorar |

Los quemados no cuentan como plato.

## 5. Lo que da

- **12 pulsos gratis para siempre**: la torre terminada es una fuente y se
  le atan hilos. Es la más fuerte del juego.
- **Un mirador**: para planear, lanzarse con el gancho o echar a volar.
- **Un faro**: su hilo de luz orienta desde medio mundo.
- Con todas: los arcos de luz entre torres y el nombre de los que ayudaron
  en el aviso final.

## 6. Dibujo y presupuesto

- El hilo al cielo: un tubo de 3.000 u que se afina, con cuentas de luz que
  suben. De día es tenue; de noche brilla.
- Los arcos: 24 tramos por par, a 900 u de alto en el medio. Se une cada
  torre con la más cercana aún suelta (árbol mínimo).
- Aparecen con fundido de 6 s. Ancho mínimo en pantalla: 0,0032 × distancia
  (con 0,0015 se perdía a 300 u).
- Menos de 0,3 ms por cuadro (medido: 0,08 de media; hasta 6 ms el cuadro
  en que sube una pieza o empieza un tramo). El andamio se dibuja por grupos
  de 32 piezas: subir una rehace solo su grupo. La torre usa las tandas y el nivel lejano de
  las obras.

## 7. Estado y coop

- Manda el anfitrión. `obras.json` del mundo: por ruina, la base, el
  corazón, el nivel, el cimiento, el tramo, lo entregado y quiénes
  ayudaron.
- Cambios: `ob_nace`, `ob_despierta`, `ob_entrega`, `ob_gasta`, `ob_tramo`.
  Las piezas viajan como cualquier obra.
- Lo que falta se calcula de las piezas que hay, nunca se guarda aparte.
- Si el juego se cortó entre un guardado y otro: un corazón sin torre se
  retoma y una torre sin corazón se vuelve a poner.
- La torre no cuenta como base de nadie (contratar gente, la base más
  cercana).

## 8. Pruebas

- El plano entero se sostiene, sin piezas encimadas, en cada tramo.
- La torre se termina con lo justo y no gasta de más; a 30, 60 y 144
  cuadros tarda lo mismo.
- Guardar y cargar a medio tramo no pierde nada.
- Desarmar una pieza la devuelve al andamio.
- Hay un sitio para cada ruina en varias semillas.
