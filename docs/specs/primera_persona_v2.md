# Spec: la primera persona con cuerpo

Estado: **Aprobado** (2026-12-30, «tu propuesta, perfecta, tal cual»). Pedido del dueño: «sacar referencias de
otros juegos… cómo maneja el cuerpo, las manos que se ven en cámara, porque
siento que lo estamos simulando medio raro». Reemplaza etapa
por etapa a `primera_persona.md` §4.

## 1. Cómo lo hacen los demás

- **Brazos aparte de la cámara.** Dos brazos sueltos, con su propio campo de
  visión y dibujados para no hundirse en las paredes. Encuadra muy bien; el
  cuerpo no existe, la sombra es de otro modelo y lo que se ve no es lo que
  pega. Es lo que tenemos.
- **Cuerpo completo.** La cámara va en los ojos del mismo cuerpo que ven los
  demás, sin la cabeza. Al mirar abajo se ven pecho, piernas y pies, y la
  sombra es la tuya. Cuesta más: el arma puede quedar fuera de cuadro.
- **Mezcla.** Cuerpo completo del pecho para abajo; los brazos son los del
  cuerpo, pero la mano se corrige para que lo que llevas quede en cuadro.

## 2. Por qué se siente raro el nuestro

- Mirando abajo no hay nadie: ni cuerpo ni pies.
- Las manos cuelgan de la cámara, no de unos hombros: giran con la vista como
  si estuvieran pegadas a los lentes.
- El campo de visión de las manos es otro: la herramienta se ve en un lugar y
  pega en otro. Parte de eso ya se arregló por separado (hacha, pico, espada).
- Va contra la regla «primera y tercera persona son lo mismo».

## 3. Propuesta: la mezcla

1. **Un solo cuerpo.** El viajero de 3.ª persona, sin cabeza para la cámara
   propia (su sombra la conserva). Mirando abajo se ven pecho, piernas y pies
   que pisan donde pisan.
2. **Los brazos salen de los hombros.** La mano va donde manda el golpe y el
   codo se resuelve por fórmula. La herramienta que se ve es la que pega, en
   las dos vistas.
3. **Encuadre.** En reposo la mano se acerca a la esquina de abajo a la
   derecha, como ahora. Al golpear manda el golpe.
4. **Contra una pared** el brazo se recoge; no se dibuja encima de todo.
5. **El cuerpo gira después que la vista**: hasta 50° gira solo la cabeza;
   más allá, los pies dan el paso.

## 4. Etapas, cada una con foto al lado de la de hoy

1. Cuerpo y pies al mirar abajo, con las manos de hoy.
2. Brazos desde los hombros con las manos vacías, el hacha y el pico.
3. Armas, arco, escudo, caña y antorcha.
4. Montado, nadando y planeando.

**Hecho (v0.20.0).** Las cuatro. Lo que se decidió al hacerlo:

- El cuerpo va 0,09 u atrás de los ojos: con menos, el pecho tapa los pies.
- Mirando a los pies el cuerpo se alinea antes: el giro de la cabeza sola baja
  de 50° a 12°, si no el codo queda delante de los ojos (`OwnBody.Limit`).
- La mano que no lleva nada cuelga del cuerpo y se mueve con el paso; la que
  lleva algo la pone la vista y el brazo la une al hombro (`HandView.Reach`).
- Si la mano va más lejos de lo que da el brazo, los huesos se estiran con el
  codo doblado, y el brazo entra por la esquina en vez de por el centro.
  **Desde la v0.25.0 el antebrazo no se estira** (dueño: «¿no es anatómicamente malo?»):
  mide a lo sumo 1,25 veces el de verdad, unos tres puños, y el codo queda a la vista.
  Lo que falta hasta el hombro lo pone el brazo de arriba, que ya sale del cuadro. Al
  estirarse, el hombro avanza y baja con el torso, para que la manga no pase pegada a los
  ojos ni se vea enorme.
- El brazo se esconde si la mano queda a más de 0,87 u del hombro (subiendo a una montura con
  el gancho). Se mide en el mundo, no en la vista encogida: antes se escondía al andar.
- Nadando, cayendo y montado el cuerpo cuelga de los ojos y no de los pies.
- El propio cuerpo no da sombra ni se refleja: eso lo hace el entero, con cabeza.
- Para comparar: `--sin-cuerpo` (la de antes) y `--primera` (montado, con
  `--foto-montura-quieta`).
- **Costo**: calidad alta, 1280×720, claro del inicio, mirando abajo: 7,0–7,1 ms
  por cuadro con cuerpo, 7,0–7,3 sin; la placa, 3,8 ms en los dos.
- Falta ver en pantalla: planeando con la tela.

Costo previsto: el viajero ya se dibuja en 3.ª persona, así que se cambia un
dibujo por otro. Se mide en cada etapa. Si una etapa se ve peor que hoy, no
entra.

## 5. Saltar mirando abajo (2026-12-31, lo notó el dueño)

De pie, el pecho se inclina solo un 35 % y el cuerpo gira con la vista. En el aire eso se
apagaba: el torso se echaba sobre la cámara y tapaba el suelo, y se veía la manga derecha
como una placa. Ahora un salto usa la misma corrección (`TravelerModel.Update`) y los
brazos van casi pegados. La caída larga y la tela siguen con su pose.

## 6. Mirar atrás montado (2027-01-01, dueño)

«Vi para atrás mientras montaba y pasó esto»: se veía el propio torso sin cabeza. Sentado, el cuerpo no
gira con la vista. Pasado el hombro, el torso y los brazos se ocultan; las piernas quedan. Prueba:
`CuerpoPropioTest`. Foto: `--foto-montura-quieta --primera` con `WL_ATRAS=1`.
