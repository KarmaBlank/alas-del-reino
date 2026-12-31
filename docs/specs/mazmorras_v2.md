# Spec: mazmorras v2 — mazmorras de cuento de fantasía

Estado: **Aprobado** (dueño, 2026-12-31: «Sí, y dale con todo, pruebas de calidad, pero ir publicando de una»). Lo hecho se marca
en sus fases.
Reemplaza el plano fijo de `mazmorras.md` y concreta las fases B y D de
`santuarios_y_mazmorras.md`.

Pedido del dueño (2026-12-31, resumido): que sean como las de los cuentos de
fantasía y Dungeons & Dragons. Unas pequeñas, con algún tesoro; otras con una
criatura que molesta al valle, y te lo cuenta alguien o te das cuenta tú; otras
con **pisos**.

## 1. Qué falla hoy

- **Hay un solo plano**: las 154–167 del planeta son el mismo templo de sillar, con
  las mismas seis salas, en el mismo orden y en línea recta. Solo cambian el
  laberinto, la guardia y el premio.
- **Un solo piso.** No se baja a ningún lado.
- **No tiene historia**: nadie la construyó, nadie vive ahí y al valle le da igual.
- **No hay decisiones**: un solo rincón ciego con cofre; ni secretos ni atajos.
- **Se ve pobre** (recorrido con fotos, 2026-12-31): seis salas rectangulares del mismo
  ladrillo, techo liso, casi vacías y con luz pareja; nada da miedo ni curiosidad. La
  guardia fueron dos cabras y el tesoro, un cofre solo en una sala pelada.
- **Tirón** al entrar a la guardia: 560 ms en el peor cuadro, en la versión de
  desarrollo y con la PC ocupada. Falta medirlo en release.

## 2. La regla de la que sale todo: tres preguntas

Antes que las salas, la semilla contesta esto, y las respuestas mandan sobre la
forma, los objetos y el peligro:

1. **¿Quién la hizo y para qué?** Una raza viva o extinta de ese mundo: tumba,
   mina, prisión, templo, biblioteca, fortaleza. O nadie: es una guarida.
2. **¿Qué le pasó?** Se inundó, se derrumbó, la sellaron, la olvidaron, la saquearon.
3. **¿Quién vive ahí ahora?** Una bestia, una manada, bandidos, un guardián que
   sigue cumpliendo su encargo, o nadie.

Una mina de Roqueños, derrumbada, donde anida una bestia, se entiende sin leer
nada: vagones, vigas rotas, huesos y rasguños.

## 3. Tamaños

| Tamaño | Pisos | Salas | Tiempo | Cada cuánto |
|---|---|---|---|---|
| **Guarida** | 1 | 1–4 | 2–6 min | La más común |
| **Mazmorra** | 2–3 | 8–15 | 15–30 min | Normal |
| **Gran mazmorra** | 4–6 | 25–40 | Más de una sesión | Una por continente |

- El total se queda en una cada ~3 000 u. Se reparten 55 % guaridas y 45 %
  mazmorras; las grandes van aparte.
- Una gran mazmorra guarda el avance: en cada piso hay un lugar para descansar, y
  se abre un **atajo** a la entrada.

## 4. Los lugares

| Tema | Cómo se ve | Lo suyo |
|---|---|---|
| **Guarida** | Cueva con huesos, nido y rasguños | La bestia y lo que se llevó |
| **Cripta** | Escalera que baja, nichos, estatuas | Puertas selladas, silencio |
| **Mina perdida** | Vigas, rieles, pozos | Derrumbes, mena fina a la vista |
| **Templo hundido** | Columnas y agua | Bucear, bajar el nivel del agua |
| **Fortaleza** | Muros, rastrillos, torres | Se sube en vez de bajar |
| **Árbol hueco** | Raíces y pisos dentro de un tronco enorme | Trepar por dentro, luz por las grietas |

El tema sale del bioma y de la raza de la zona. Las razas de `aldeas_y_liga.md` §14
construyen con su estilo, así que una cripta de Silvanos no se parece a una de
Roqueños.

## 5. Cómo se arma

1. **Primero el recorrido, después las paredes.** La semilla hace un grafo: entrada,
   camino, llaves y cerrojos, desvíos, secreto, corazón y salida. Siempre se
   comprueba que se puede terminar.
2. **Nunca una fila.** Hay al menos un anillo (dos caminos al mismo sitio), un desvío
   con premio y un atajo que se abre desde adentro.
3. **Se reparte en pisos**, unidos por escaleras, pozos, derrumbes o agua. Desde
   arriba **se alcanza a ver** algo de abajo: da ganas y orienta.
4. **Salas de formas y alturas distintas**: redondas, largas, con balcón, una cripta
   baja que se abre a un salón enorme. Nada de cajas iguales.
5. **Lo viejo**: la semilla la envejece según lo que le pasó (§2).

Las paredes trabajadas son piezas de construcción; las naturales salen del mismo
terreno que las cuevas. El pico no rompe la piedra antigua
(`santuarios_y_mazmorras.md` §4). El agua es la misma de todo el juego.

## 6. Qué hay adentro

- **Cerrojos físicos**: una palanca lejos, una losa con peso, una reja que levanta tu
  criatura, un brasero, agua que sube o baja. La llave es algo del mundo, no un menú.
- **Trampas que se ven**: placas gastadas, agujeros en la pared, huesos en el suelo.
  Quien mira no cae. Lastiman o te mandan a otro piso.
- **Secretos**: una corriente de aire que mueve la antorcha, una pared de otro tono,
  un sonido hueco.
- **Luz**: a oscuras de verdad. La antorcha y lo que prendes importan.
- **Ninguna pide un poder concreto** para terminarse. Los poderes abren desvíos.
- **Quien vive ahí hace su vida**: duerme, come, patrulla. Se puede entrar en
  silencio.

## 7. La bestia que molesta al valle

Es lo que une la mazmorra con el mundo (`vida_y_economia.md`):

- **Se nota aunque nadie te lo diga**: faltan animales, hay huellas, cercas rotas,
  árboles quemados, y de noche se oye. El rastro lleva a la guarida.
- **O te lo cuentan**: el pastor que perdió ovejas, el viajero que no pasó. Hablan de
  lo que vieron; no aparece ninguna marca en el mapa.
- **Hay más de una salida**: vencerla, echarla, o descubrir qué le pasa. A veces está
  herida o defiende crías.
- **El valle cambia**: vuelven los animales, se abre el camino, te lo agradecen y lo
  recuerdan.
- **Si no haces nada**, sigue: el pueblo vende menos o manda a un aventurero. Nunca
  arrasa un pueblo por tu ausencia.

## 8. El tesoro

- Acorde al lugar: en la tumba, las cosas del enterrado; en la mina, mena; en la
  guarida, lo que la bestia se llevó.
- Monedas antiguas y, a veces, un diamante (`vida_y_economia.md` §5.6).
- **Una pieza con nombre e historia** en cada mazmorra de 2 pisos o más, hecha por
  quien la construyó. Se puede usar, exponer en tu casa o vender.
- Cada desvío tiene algo. Un cofre vacío lo está porque alguien llegó antes, y se nota.
- En coop, el premio sigue siendo para cada uno.

## 9. Que corra bien

- Solo se arma y se dibuja el piso donde estás y lo que se ve por los huecos.
- Se genera fuera del hilo principal al acercarte y se sube a trozos.
- Meta: ≤ 0,3 ms de CPU por cuadro adentro, como hoy. Se mide.
- Se guardan solo los cambios: puertas, cofres, quién vive y el piso alcanzado.

## 10. Fases

1. **La bestia y su guarida**: rastro en el valle, guarida de 1–4 salas y el valle que
   cambia. Es corta y prueba lo más importante.
2. **Mina perdida y cripta de 2–3 pisos**, con recorrido, llaves, secretos y atajos.
3. **Los demás temas**, cada uno con fotos.
4. **La gran mazmorra** de cada continente.

El templo de hoy se queda hasta que la fase 2 lo reemplace.

**Pruebas**: 1 000 mazmorras por tema en tres semillas, y todas se pueden terminar;
ninguna es una fila; dos vecinas no comparten tema y recorrido. Y entrar a verlas:
fotos de cada una, de día y a oscuras.

## 11. Por decidir (con mi recomendación)

1. **¿Se puede domar a la bestia de la guarida?** Sí, si descubres qué le pasa y la
   ayudas. Hoy la guardia del templo no se doma, y esa se queda igual.
2. **¿Qué pasa si caes adentro?** Vuelves al último lugar de descanso de la mazmorra,
   sin perder nada.
