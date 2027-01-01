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

## 12. La guarida (fase 1)

### 12.1 El lugar

- Una cueva de cada varias (`Grotto.DenOdds`) tiene, en la sala de medio camino de su
  garganta, un pasillo corto a una **cámara de 6,6–8 u de radio y 5–5,8 u de alto**, con
  una despensa al fondo. Todo a un mismo nivel, para pelear sin escalones.
- A poca hondura: entre 7 y 28 u bajo el pasto, siempre con techo de roca. La garganta
  sigue hacia la caverna grande: la guarida es un desvío.
- Es parte del campo de las cuevas (`cuevas_v2.md` §15): la ven igual la malla, la luz,
  la física y el pico. Si otra cueva se le mete, esa se queda sin guarida.
- No hay bestia si la boca está dentro de un pueblo o a menos de 250 u de donde empiezas.

### 12.2 El rastro

Sale de la boca hacia el pueblo más cercano (si no hay, por donde se camina), ~100 u:

- **Huellas** del tamaño de la bestia, con sus dedos, en una senda sin hierba.
- Una **cerca rota**, árboles tumbados con zarpazos, huesos; costillas grandes junto a la
  boca, que se ven de lejos.
- **De noche se la oye** hasta ~250 u, del lado donde está.
- **Faltan animales** a menos de 160 u de la boca.
- **La gente** de un pueblo a menos de 1 500 u cuenta lo que vio y hacia dónde.

Nada de esto sale en el mapa.

### 12.3 La bestia

La más grande de las territoriales de ese mundo que caben por el pasillo, y de las grandes
de su especie. Hay dos historias, por la semilla:

- **Brava** (2 de 3). Duerme en su nido. Agachado no te oye hasta tenerte encima;
  caminando te oye a 5 u y corriendo a 11. Si se despierta, ruge y pelea ahí mismo: la
  zona es la cámara. Salir por el pasillo es huir, y ella vuelve a dormir.
- **Herida** (1 de 3). Está echada, despierta y jadea: tiene una lanza clavada. Si te
  acercas corriendo, gruñe; si insistes o le pegas, pelea. Agachado, `E` se la saca: queda
  tranquila, confía en ti y se deja domar: `E  Súbete` si se monta, `Mantén H` si no (§11.1).

Vencida queda rendida y se va cuando te alejas. No se doma a la fuerza.

### 12.4 Lo que cambia

- En la despensa está **lo que se llevó**: cuero, comida, lingotes y a veces cristal. Se
  puede tomar sin despertarla.
- Vencida o curada: se borran las huellas, vuelve la hierba a la senda y los animales.
- El pueblo lo comenta y **te da algo** una vez. Después lo sigue recordando.
- Se guarda en `guaridas.json` del mundo. En coop la bestia la lleva el anfitrión, vale
  para todos y cada uno toma su parte.

### 12.5 Costo y detalles

- La bestia nace solo cuando **todo** el piso alrededor del nido está cargado: con un
  costado sin cargar una pata se apoyaba en el valle y quedaba colgada del techo.
- Una criatura que pelea en una cueva pregunta por la roca miles de veces por cuadro. A más
  de 0,9 u del viajero la respuesta sale de una rejilla de 0,25 u que recuerda lo calculado
  (`RockMemo`) e interpola; se olvida al picar. En la compilación de prueba la pelea pasó de
  24–41 FPS a 134–161.
- `--foto-guarida <carpeta>` la recorre entera (`ALAS_GUARIDA=brava` o `herida`).
- Las cuevas cambian de forma: protocolo de coop 5.
- Falta: probarla con dos copias del juego.
