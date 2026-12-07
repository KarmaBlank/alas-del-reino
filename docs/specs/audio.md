# Spec: Sonido ambiental

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo). Música sintetizada: §8 (2026-12-06).

Código previsto: `lib/features/audio/{domain,data,presentation}/`,
sonidos en `assets/audio/`.

## 1. Objetivo

El "mood" de los Zelda recientes: **casi sin música, mucho ambiente**.
Se oye el mundo: olas, viento, agua, hojas y, más adelante, animales. La
música, cuando la haya, es escasa, de piano o cuerdas suaves, y aparece
en momentos.

## 2. Capas de ambiente (se mezclan según dónde estás)

| Capa | Cuándo suena más |
|---|---|
| Olas | Cerca del mar; más fuerte con oleaje alto, en la orilla, rompientes. |
| Agua tranquila | Cerca de lagos y ríos. |
| Viento | Siempre un poco; más fuerte en lo alto y volando rápido. |
| Vegetación | En prados y bosques (hojas, hierba con el viento). |
| Pájaros e insectos | Ambiente de día, según bioma (sin animales visibles todavía). |
| Noche | Grillos y viento suave (con el ciclo de día, `lighting.md`). |
| Bajo el agua | Todo apagado y grave, burbujas. |
| Dentro de nube | Viento amortiguado, blanco. |

El sistema de dominio calcula, con la posición del viajero y lo que hay
cerca (agua, bioma, altura, velocidad), **el volumen de cada capa**, y se
prueba con tests. La presentación solo reproduce y mezcla.

## 3. Sonidos del viajero

Pasos según el suelo, aleteo, viento en las alas según la rapidez,
zambullida y salida del agua, brazada, aterrizaje.

## 4. Espacial

Sonidos con posición (una ola que rompe a la izquierda suena a la
izquierda). Biblioteca prevista: `flutter_soloud` (bajo consumo, audio
3D, pensada para juegos). Se confirma con una prueba antes de adoptarla.

## 5. Origen de los sonidos

Solo sonidos **propios o con licencia libre** (CC0 o equivalente) y
anotados en `assets/audio/CREDITS.md`. Nada sacado de otros juegos.
Bajar archivos requiere la aprobación del dueño en cada caso.

## 6. Rendimiento

Mezcla en el hilo de audio; actualizar los volúmenes ≤ 0,2 ms por cuadro.

## 7. Decisiones del dueño

1. Se empieza solo con ambiente, sin música.
2. Se buscan packs CC0; cada descarga se aprueba antes.

## 8. Música sintetizada (fase 13, 2026-12-06)

> **Cambio de rumbo del dueño (2026-12-06, después de v0.2.2):** la
> música **no se llena de cosas de Ecos del Tiempo** ni suena a 8 bits.
> Tiene que ser como la de los Zelda recientes: **piano sutil, más
> ambiente que melodía**, que aparece y se va. **Por ahora sin música
> de pelea**: en la pelea, solo sonidos y efectos (se decide después).
> El reemplazo es §8.8 (aprobado el mismo día); §8.1–§8.7 ya lo
> reflejan. Del primer intento quedan el motor de síntesis, el isolate,
> los fundidos, la histéresis y el volumen.

Estado: **Aprobado** (fase 13 de `loop_criaturas.md` §19; piezas de
piano de §8.8). Código: `lib/features/audio/`. Pruebas:
`test/features/audio/`.

### 8.1 Reglas del dueño

- **Nada descargado**: todo se sintetiza en código (osciladores,
  envolventes y una reverb propia). No hay archivos de sonido;
  `assets/audio/` sigue vacío.
- **Piezas propias de piano sutil** (§8.8): ni melodías de Ecos del
  Tiempo ni de Zelda. De Ecos queda solo el formato de partitura (el DSL
  de `domain/music/`); sus piezas se borraron.
- **Sin música en la pelea** (§8.8.4).
- **Sin paquete nuevo**: la salida en Windows es `winmm.dll` (`waveOut`)
  por `dart:ffi`, con 16 bits estéreo a 44,1 kHz. En otras plataformas,
  silencio (el juego es de Windows).

### 8.2 Temas

Cinco temas (día, noche, vuelo alto, bosque, santuario): cuándo suena
cada uno, su carácter y sus silencios en §8.8.3. Prioridad: santuario >
vuelo alto > bosque > noche > día. En la pelea, silencio.

### 8.3 Instrumentos (sintetizados)

- **Piano suave** (FM con dos cuerdas por nota, golpe y cola larga,
  martillo, paneo por altura y toque humano): §8.8.5.
- **Colchón** (cuerdas con ataque y salida lentos, pasabajos a 900 Hz):
  solo noche, vuelo alto y santuario.
- El motor conserva las otras voces del primer intento (ocarina,
  flauta, cuerda pulsada, bajo, corno, percusión), sin uso hoy.
- **Reverb de sala grande** (Freeverb chico: 4 peines + 2 pasatodo por
  lado, mojado 0,28) en toda la mezcla y un limitador suave al final.

### 8.4 Mezcla y fundidos

- Cuando cambia el tema elegido, el viejo baja en 3 s y el nuevo sube
  en 3 s desde su silencio inicial (§8.8.2).
- **Histéresis**: un tema nuevo tiene que seguir elegido 2 s antes de
  cambiar: rozar un umbral no hace saltar la música.
- **Pelea**: la música se apaga en 1,5 s al instante; al terminar vuelve
  el tema que toque (con histéresis) subiendo en 4 s.
- Cada pieza se normaliza al arrancar con sus primeras frases sin los
  silencios (~8 s de sonido) a −23 dBFS (§8.8.6).
- Volumen general de la música en Ajustes (0–100 %, por defecto 60 %),
  guardado en `ajustes.json` (`volumen_musica`).

### 8.5 Rendimiento

- La síntesis y la mezcla corren en **un isolate propio** que llena 8
  búferes de 2 048 muestras (≈ 0,37 s de colchón). El hilo principal
  solo elige el tema (cada 0,5 s mira bioma y santuarios) y manda un
  mensaje cuando cambia: ≪ 0,3 ms por cuadro (se mide en la vuelta
  `musica` de `--medir`).
- Voces simultáneas: tope 48 por frase (se roba la más vieja).

### 8.6 Recomendaciones adoptadas

1. Síntesis **en vivo** en el isolate en vez de renderizar a PCM y
   guardar en caché (`loop_criaturas.md` §13): poca memoria y se puede
   cambiar de tema en cualquier momento. El costo queda fuera del hilo
   del juego.
2. **Frases al azar con silencios** (§8.8.8): la música suena cerca de
   la mitad del tiempo y el resto deja oír el ambiente.
3. Los jingles (domar, ganar una pelea) quedan para después, también de
   piano.

### 8.7 Pruebas

En §8.8.7.

### 8.8 Reemplazo: piano sutil (2026-12-06)

Estado: **Aprobado** por el dueño el 2026-12-06, tal cual. Reemplaza las
melodías de Ecos (§8.1 segundo punto, §8.2, la pelea de §8.4 y §8.6.2).
Código: `domain/music/pieces/` (una pieza por tema y `phrase.dart`),
`PiecePlayer` en `synth.dart`, `Piece` en `score.dart`.
Se conservan sin cambios: síntesis en vivo sin archivos ni paquetes
(§8.1), el isolate y `waveOut` (§8.5), el mezclador con sus fundidos, la
histéresis de 2 s, la reverb, el limitador y el volumen de Ajustes
(§8.4).

#### 8.8.1 Qué se busca

- **Más ambiente que melodía**, como el campo de los Zelda recientes:
  unas pocas notas de piano que aparecen, dejan resonar y se van. No hay
  un tema que se tararee ni una base continua; el silencio es parte de
  la música y el viento, el agua y los bichos se oyen entre frases.
- **Todo propio**: ninguna melodía de Zelda ni de Ecos del Tiempo, ni
  parecidas a propósito. Se toma solo el «cómo» (pocas notas, intervalos
  abiertos de 4.ª, 5.ª y 9.ª, registro medio-agudo, pedal largo,
  silencios), no las notas.
- **Nada de 8 bits**: sin pulsos, ocarinas, charangos, zampoñas,
  batería ni bajo marcado. Solo piano y, en algunos temas, un colchón muy
  suave.

#### 8.8.2 Cómo está hecha una pieza

- Cada tema es un **juego de frases cortas** (5 a 7 frases de 4 a 12 s,
  escritas en el DSL de `domain/music/`). La frase termina con notas que
  resuenan: el pedal no se corta al acabar.
- Entre frase y frase hay un **silencio al azar** dentro del rango de su
  tema (tabla de §8.8.3). La frase siguiente se elige al azar sin repetir
  la última ni la anterior: así no hay un bucle de un minuto que se
  reconozca.
- Al empezar un tema (o al volver de la pelea) primero hay 2 a 5 s de
  silencio y después la primera frase.
- El azar es determinista (semilla fija por tema) para las pruebas.

#### 8.8.3 Temas y cuándo suenan

| Tema | Cuándo | Carácter | Tono, tempo | Silencio entre frases |
|---|---|---|---|---|
| Día | por defecto, con sol | abierto y tranquilo; notas sueltas en el agudo sobre una nota grave que resuena | Re mayor (con 9.ª y lidio a veces), 66 bpm | **8 a 18 s** |
| Noche | luz del día < 0,25 | más lento, menos notas, más grave; colchón casi inaudible | La menor eólico, 54 bpm | **12 a 26 s** |
| Vuelo alto | volando a > 45 u del suelo | arpegios lentos que suben y quedan flotando, colchón abierto | Mi mayor (sus2/add9), 60 bpm | **5 a 12 s** |
| Bosque | a pie o bajo en bosque, bosque frío o pantano | gotas: notas cortas y separadas, pregunta arriba y respuesta abajo | Mi menor pentatónica (con dórico), 72 bpm | **10 a 22 s** |
| Santuario | a < 60 u de un santuario | misterioso y quieto: acordes de 4.ª, notas con eco, colchón grave sostenido | Do lidio / tonos enteros, 50 bpm | **4 a 10 s** |

- Prioridad: santuario > vuelo alto > bosque > noche > día (la misma de
  antes sin la pelea).
- Fundidos entre temas como hoy: el viejo baja en 3 s y el nuevo sube
  en 3 s; histéresis de 2 s.

#### 8.8.4 La pelea: sin música

- Se quita el tema «Pelea» (`battle_theme.dart` y su +2 dB). En la pelea
  solo suenan los efectos.
- Al empezar una pelea mía la música **se apaga en 1,5 s** (entra al
  instante, sin esperar la histéresis).
- Al terminar, vuelve el tema que toque con la histéresis de siempre,
  sube en 4 s y empieza por su silencio inicial (§8.8.2): no regresa de
  golpe al final del combate.

#### 8.8.5 Instrumentos

- **Piano suave, mejorado** (sigue siendo síntesis FM, no muestras):
  - dos cuerdas por nota apenas desafinadas (±0,1 %), que dan el batido
    lento de un piano de verdad;
  - caída en dos etapas: un golpe que baja rápido (~0,3 s) y una cola
    larga (3 a 6 s, más larga en los graves) mientras se sostiene;
  - el brillo se apaga con la nota (pasabajos que se cierra) y los
    golpes suaves suenan más opacos;
  - un toque de martillo muy bajo (ruido filtrado de 10 ms);
  - las notas graves un poco a la izquierda y las agudas a la derecha
    (±0,25), como sentado al piano;
  - **toque humano**: cada nota varía su fuerza ±12 % y su entrada 0 a 16 ms
    al azar (determinista).
- **Colchón muy suave** (solo noche, vuelo alto y santuario): la voz de
  cuerdas con ataque de 2 a 3 s, pasabajos a ~900 Hz y salida de 3 s,
  sostiene un acorde por frase unos 12 dB debajo del piano.
- Eco del piano solo en el santuario.
- Reverb y limitador: los mismos; la reverb sube un poco (mojado 0,22
  → 0,28) para que las notas queden flotando.

#### 8.8.6 Volumen y normalización

- Las piezas se normalizan con sus **primeras frases sin los silencios
  entre ellas** (si se midieran con los silencios quedarían demasiado
  fuertes): unos 8 s de sonido por tema, al cargar, como hoy.
- Medido en los WAV de muestra (volumen 100 %): pico 0,42–0,61 (sin
  limitar), −24 a −26 dBFS mientras suena, y suena entre el 41 % (bosque)
  y el 67 % (santuario) del tiempo.
- El objetivo baja de −20 a −23 dBFS: es fondo, no protagonista. El
  volumen de Ajustes (60 % por defecto) no cambia.

#### 8.8.7 Pruebas

- Los cinco temas cargan; cada frase tiene notas de piano y todas sus
  pistas miden lo mismo; ya no hay tema de pelea.
- Entre frases hay silencio dentro del rango de su tema y la frase
  siguiente nunca es la misma; la cola de una frase no se corta.
- El piano nuevo suena, sin NaN ni pasarse; dos notas iguales no salen
  idénticas (toque humano).
- Director: en pelea elige silencio al instante (1,5 s); al salir vuelve
  con histéresis y 4 s de subida; la prioridad del resto no cambia.
- Normalizada: ni muda ni saturada; se sintetiza más rápido que en
  tiempo real.

#### 8.8.8 Recomendaciones

1. **Frases al azar con silencios** en vez de un bucle con silencios
   escritos: rinde más con pocas notas y nunca suena igual dos veces.
2. **Piano FM mejorado** en vez de muestras de piano: muestras sería
   descargar archivos (regla de §8.1) y la FM con dos cuerdas, cola en
   dos etapas y toque humano ya suena a piano de sala.
3. Para escuchar sin abrir el juego, se dejan WAV de cada tema (≈ 60 s,
   con sus silencios) en la carpeta de notas, como en la fase 13.

## 9. Ambiente sintetizado: viento (2026-12-06)

Estado: **Aprobado** por el dueño el 2026-12-06, tal cual. Pedido del
dueño (2026-12-06): «sonidos quizás
ambientales de viento, algo así, porque todo es muy ambiental». Es la
primera capa de §2 (Viento, Vegetación, Dentro de nube) y reemplaza,
para estas capas, el plan de §4–§5 de usar archivos: aquí rige la regla
de §8.1, **nada descargado**, todo sintetizado (ruido filtrado) en el
mismo isolate y la misma salida de la música. Código:
`domain/ambient_director.dart` (niveles), `domain/music/ambient_synth.dart`
(síntesis), `MusicMixer.ambient`, `MusicController` (contexto y volumen)
y `WorldGame.cloudInside`. Pruebas: `test/features/audio/ambient_test.dart`.

### 9.1 Qué se oye

| Capa | Cómo se hace | Cuándo y cuánto |
|---|---|---|
| Viento | ruido rosado estéreo (dos ruidos distintos, uno por oído) por un pasabanda suave que se mueve con las ráfagas | siempre un poco; sube con el alto sobre el suelo (pleno a ≥ 120 u) y con la rapidez (pleno a 30 u/s, el tope de un ave grande) |
| Ráfagas | una curva lenta al azar (cada 4 a 10 s) que sube volumen y brillo del viento | más hondas en lo alto y volando; de noche, la mitad |
| Hojas | ruido agudo (2–6 kHz) con un temblor rápido al azar que sigue a las ráfagas | de día, en bosque, bosque frío o pantano, cerca del suelo (< 20 u); se va al anochecer |
| Dentro de nube | el viento pasa por un pasabajos que baja a ~600 Hz y suena un poco más bajo | según la densidad de nube donde está la cámara |

- **De noche, más quieto**: el viento baja a 60 %, las ráfagas a la
  mitad y no hay hojas.
- En la pelea el ambiente sigue (solo la música se calla, §8.8.4).

### 9.2 Mezcla

- **Bajo la música**: a pleno viento ronda −30 dBFS, unos 5 dB debajo de
  las frases de piano (§8.8.6). No pasa por la reverb de sala; sí por el
  limitador final.
- Medido con el volumen de Ambiente en 60 % (WAV de muestra): suelo de
  día −47 dBFS, bosque de día −43, noche a 60 u −46, nube −43, vuelo alto
  y rápido −35 (−30 al 100 %).
- **Sin cortes**: el hilo del juego manda cada 0,5 s los niveles
  buscados; el isolate los sigue con un fundido exponencial de ~1,5 s
  (0,8 s al entrar o salir de una nube, para que se note).
- Volumen propio en Ajustes: **«Ambiente»** (0–100 %, por defecto 60 %),
  guardado en `ajustes.json` (`volumen_ambiente`), aparte del de la
  música.

### 9.3 Rendimiento

En el isolate de la música: tres filtros de estado variable y unos
pocos ruidos por muestra, ≪ 1 % de un núcleo. En el hilo del juego, solo
calcular los niveles cada 0,5 s (vuelta `musica` de `--medir`).

### 9.4 Pruebas

El director de ambiente sube el viento con el alto y la rapidez, pone
hojas solo de día en bosque y cerca del suelo, aquieta la noche y apaga
dentro de la nube; la síntesis suena sin NaN ni pasarse y queda bajo la
música; los cambios de nivel van en rampa (ningún salto entre muestras
mayor que un tope); el volumen en 0 calla el ambiente.
