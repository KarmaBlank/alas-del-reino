# Spec: Sonido ambiental

Estado: **Aprobado** (2026-12-02, con las propuestas de abajo). Música sintetizada: §8 (2026-12-06).

Código previsto: `src/Features/Audio/{domain,data,presentation}/`,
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

> **Las piezas escritas (§8.2, §8.8.2 a §8.8.4 y §10.7) se reemplazaron por
> §12** (2026-12-30): la música se compone sola. Siguen valiendo la salida, el
> hilo aparte, la prioridad de los lugares, la pelea sin música y el piano.

> **Cambio de rumbo del dueño (2026-12-06, después de v0.2.2):** la
> música **no se llena de cosas de Ecos del Tiempo** ni suena a 8 bits.
> Tiene que ser como la de los Zelda recientes: **piano sutil, más
> ambiente que melodía**, que aparece y se va. **Por ahora sin música
> de pelea**: en la pelea, solo sonidos y efectos (se decide después).
> El reemplazo es §8.8 (aprobado el mismo día); §8.1–§8.7 ya lo
> reflejan. Del primer intento quedan el motor de síntesis, el isolate,
> los fundidos, la histéresis y el volumen.

Estado: **Aprobado** (fase 13 de `loop_criaturas.md` §19; piezas de
piano de §8.8). Código: `src/Features/Audio/`. Pruebas:
`pruebas/Features/Audio/`.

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
Código: `domain/music/pieces/` (una pieza por tema y `Phrase.cs`),
`PiecePlayer` en `Synth.cs`, `Piece` en `Score.cs`.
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
`domain/AmbientDirector.cs` (niveles), `domain/music/AmbientSynth.cs`
(síntesis), `MusicMixer.ambient`, `MusicController` (contexto y volumen)
y `WorldGame.cloudInside`. Pruebas: `pruebas/Features/Audio/AmbientTest.cs`.

### 9.1 Qué se oye

| Capa | Cómo se hace | Cuándo y cuánto |
|---|---|---|
| Viento | ruido rosado estéreo (dos ruidos distintos, uno por oído) por un pasabanda suave que se mueve con las ráfagas | en calma casi nada; suena con las brisas (§9.5), más en lo alto, y con la rapidez (pleno a 30 u/s, el tope de un ave grande) |
| Ráfagas | una curva lenta al azar (cada 4 a 10 s) que sube volumen y brillo del viento | más hondas en lo alto y volando; de noche, la mitad |
| Hojas | ruido agudo (2–6 kHz) con un temblor rápido al azar que sigue a las ráfagas | con la brisa, de día, en bosque, bosque frío o pantano, cerca del suelo (< 20 u); se va al anochecer |
| Dentro de nube | el viento pasa por un pasabajos que baja a ~600 Hz y suena un poco más bajo | según la densidad de nube donde está la cámara |
| Bajo el agua | el mismo pasabajos al máximo, el viento a 40 % y sin hojas (`water.md` §6.2) | con la cámara bajo el agua, con su fundido; la música sigue igual |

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
`Breeze.at` cuesta ~50 ns y se llama dos o tres veces por cuadro.

### 9.4 Pruebas

El director de ambiente sube el viento con el alto y la rapidez, pone
hojas solo de día en bosque y cerca del suelo, aquieta la noche y apaga
dentro de la nube; la síntesis suena sin NaN ni pasarse y queda bajo la
música; los cambios de nivel van en rampa (ningún salto entre muestras
mayor que un tope); el volumen en 0 calla el ambiente.

### 9.5 Brisas: el viento solo cuando pasa una (2026-12-09)

Pedido del dueño al probar v0.4.0: «el sonido ambiental de viento se
escucha mucho. Debería solo escucharse cuando pase una brisa, y tiene
que ser un poco más sutil». Cuenta como aprobado; manda sobre §9.1 y
§9.2 donde choquen.

- **Brisas** (`sky/domain/Breeze.cs`, función pura del tiempo del
  mundo, sin estado; la misma para el sonido y lo que se ve): cada tramo
  de 40 s tiene una brisa de **4 a 8 s** que empieza al azar dejando 8 s
  de margen a cada lado, así que entre una y otra hay **16 a 56 s** de
  calma (~15 % del tiempo hay brisa). Sube y baja como un seno al
  cuadrado, con una cumbre de 0,6 a 1.
- **Calma**: el viento queda en 0,04 (−67 dBFS con Ambiente al 60 %:
  casi silencio) y las hojas en 8 %.
- **Con la brisa**: viento `0,04 + brisa·(0,4 + 0,3·alto)`, ráfagas más
  hondas y hojas plenas en el bosque. **En vuelo** sigue el viento de
  velocidad, al cuadrado de la rapidez (`0,8·(v/30)²`): caminar no
  sopla, volar rápido sí.
- **Más sutil**: ganancias `windGain` 0,2→0,14 y `leavesGain`
  0,09→0,065 (−3 dB).
- **Lo que se ve va junto**: los hilos de viento nacen sobre todo en la
  brisa (`clouds.md` §9) y el soplo de un hilo que nace en calma suena
  a 30 % (`0,3 + 0,7·brisa`). El pasto del shader (`grass_tiles.gdshader`)
  todavía no sigue la brisa: queda pendiente.
- Medido (RMS, Ambiente al 60 % / 100 %): calma −67 / −62 dBFS; brisa
  de 0,8 en el suelo −49 / −44, en el bosque −47 / −43, de noche
  −52 / −48, a 60 u −47 / −42; vuelo alto y rápido −41 / −37 (antes
  −35 / −30). Todo bajo la música (−27 dBFS).
- Sigue el volumen «Ambiente» y los fundidos de ~1,5 s de §9.2.
- **Lo manda el clima (2026-12-09, ampliación del dueño)**: el viento
  debe seguir el clima dinámico del lugar; cuando pasa una ráfaga se ve
  (hilos blancos, el pasto se mueve más) y se oye a la vez. El reloj de
  `Breeze` es solo el respaldo: el clima pone
  `GameSounds.windAt = (p, time) => (gust: 0..1, base: 0..1)` (ráfaga que
  pasa y fuerza base del viento en el jugador) y el sonido lee eso; los
  hilos reciben la misma ráfaga en `WindWispsRenderer.update(breeze:)`.
  Con la base del clima: viento
  `0,04 + 0,2·base + ráfaga·(0,4 + 0,3·alto + 0,2·base) + 0,8·(v/30)²`
  y ráfagas internas más hondas (`+0,2·base`): con tormenta, un fondo
  presente pero siempre bajo la música.

### 9.6 El agua: orilla, lago y mar (2026-12-13, TABLERO 16)

Pedido: sonidos de agua «suaves, chill, cozy: orilla, chapoteo, salto
del pez. Solo CC0 o hechos por nosotros». Todo sintetizado aquí, como el
viento: no hay archivos. Las capas «Olas» y «Agua tranquila» de §2 eran
plan; ahora suenan.

- **Cuánta agua** (`AmbientContext.water`): cada ½ s, 8 rumbos a 2, 5 y
  10 u del viajero (pesos 1; 0,7; 0,4) y el punto mismo; la fracción con
  agua × 1,4 (tope 1). En la orilla ≈ 0,5–1; tierra adentro, 0.
- **Mar o lago** (`sea`): la marejada (`TerrainSampler.swell`) más alta
  entre los puntos con agua (parado en la arena, la del punto mismo es
  casi 0).
- **Volumen** (`AmbientLevels.water`, Dart puro): agua cerca × (0,55 +
  0,45 × mar) × (1 + 0,3 × viento del clima); se va de 4 a 25 u de alto
  y bajo el agua queda a la mitad (y apagada por el pasabajos de siempre).
- **Cómo suena** (`AmbientSynth`, dos olas que se cruzan, cada una de
  un lado al azar entre 20 y 80 %):
  - Lago (`surf` 0): golpecitos cada 1,4–3 s, sube en 0,2–0,3 s y se va
    en 0,5–0,9 s; ruido rosa por un pasabanda de ~900 Hz.
  - Mar (`surf` 1): olas cada 5–8 s, suben en 1,1–1,7 s y se van en 2–3
    s; pasabanda de ~380 Hz más el siseo de la espuma (~2,4 kHz).
  - Ganancia 0,075 (desde §10.11, 0,021: −11 dB, más grave y solo cerca): rms ≈ −50 dBFS el lago y −46 el mar, picos ≈ −31
    (con 0,09 tapaba los plops: medido en el juego, `agua.wav`).
    Por debajo del viento pleno (−33…−40) y de la música (−27): se oye
    entre frases, no tapa nada.
- **Chapoteo** (rehecho en §10.11: plip, brazada y chapuzón más bajos): el de entrar y salir del agua y el pisar en lo bajito ya
  existían (§10.9.2, §10.2) y ya eran suaves; no cambian.
- Los niveles viajan al isolate con los del viento (6 números) y tienen
  el mismo fundido de 1,5 s.
- **Pruebas** (`AmbientTest.cs`): suena cerca del agua y nada lejos
  ni a 30 u de alto; el mar más que el lago; bajo el agua, menos; ida y
  vuelta por mensaje; la síntesis queda entre −52 y −32 dBFS, va y viene
  (la parte más baja < 60 % de la más alta) y sin cortes.

- **Lagos y charcos callados** (dueño 2026-12-18): el agua calma no
  suena. El ambiente de agua se multiplica por `smooth(0,3; 0,8; mar)`:
  solo la orilla del mar se oye, con olas largas. Pisar o nadar en
  agua conservan sus propios sonidos.

## 10. Efectos y música más sutil (2026-12-07)

Estado: **Aprobado** (pedido del dueño del 2026-12-07; lo que dijo
cuenta como aprobado). Todo sintetizado en el mismo isolate (§8.1,
§9): nada descargado. Código: `domain/SfxRules.cs` (qué y cuánto),
`domain/music/SfxSynth.cs` (síntesis), `presentation/GameSounds.cs`
(la puerta para el resto del juego) y `MusicController` (pasos, roce e
hilos). Pruebas: `pruebas/Features/Audio/SfxTest.cs`.

### 10.1 Pedido del dueño

1. **Pasos según el suelo**: tierra, pasto, roca, arena, agua poco honda
   y nieve; con la zancada real del viajero y de la montura. El viajero
   es 1,8 veces más grande y la vista por defecto es en 1.ª persona.
2. **Roce de hierbas** al cruzar pasto alto o arbustos.
3. **Soplo** cuando pasan los hilos de viento (`clouds.md` §9).
4. **Música más ambiental y sutil** («ahí, por ahí, sutil la
   musiquita»): más baja respecto al ambiente y frases más espaciadas.
5. **Recoger**: un sonido suave al recoger algo.
6. **Colosos**: un ¡pum! grave por pisada, más suave cuanto más lejos.

### 10.2 Pasos

- **Cuándo**: con la misma fase de pasos que anima al viajero
  (`Gait.cycles`: hasta caminar `0,6 + 0,5·rapidez` ciclos por segundo;
  más rápido crece con la potencia 0,32, así correr al doble da solo +25 %
  de pasos: la rapidez sale de la zancada, `flight.md` «Correr no es
  caminar rápido»; dos pasos por ciclo), y con la del ave en el suelo (8 rad/s,
  dos pasos por ciclo). Se cuentan aunque el modelo no se dibuje (1.ª
  persona). Solo pisando el suelo y moviéndose (> 0,2 u/s).
- **Suelo**, en este orden: pies bajo el nivel del mar → **agua**;
  color del suelo casi blanco de nieve → **nieve**; playa → **arena**;
  roca, acantilados, colinas y cordillera → **roca**; pradera, pradera
  seca y tundra → **pasto**; lo demás (bosques, pantano, meseta) →
  **tierra** (hojarasca y barro).
- **Cómo suena** (cada paso varía ±15 % de tono y fuerza):
  tierra, golpe sordo con un poco de ruido grave; pasto, golpe suave y
  crujido agudo corto; roca, clic seco; arena, roce grave sin golpe;
  agua, chapoteo con burbujas; nieve, crujido granulado.
- **Montado en una criatura** suenan sus patas, no un reloj: un golpe
  cada vez que una pata toca el suelo (`StepPlanner`, `criaturas.md`
  §4.3.0), así el galope suena «ta-ta-tam» y el paso, de a uno. Suave
  (fuerza 0,45, antes 0,9 del viajero a la cadencia de la montura, que
  sonaba seguido y fuerte). El tono baja con el tamaño (`0,75 / √tamaño`,
  entre 0,45 y 0,9). Antes, montado en una criatura sonaban los pasos del
  viajero a la rapidez de la montura: 8 por segundo corriendo. El roce
  de hierbas suena una vez cada 4 apoyos (un ciclo), no con cada pata.
- El viajero (1,8 ×) pisa más grave que antes; el ave, más grave y
  fuerte según su tamaño. Corriendo, cada apoyo suena más grave (tono
  0,85 → 0,75) y un poco más bajo (0,9 → 0,75), sin ráfaga de pasos. Izquierda y derecha alternan un poco en el
  estéreo. En 1.ª persona igual se oyen (son los pies propios).

### 10.3 Roce de hierbas

En pasto alto (nodos de hierba alta o arbustos a menos de 0,8 u) o en
pradera, cada paso suma un roce de hojas (ruido agudo de 0,25 s); más
fuerte con nodos cerca que con solo el bioma. A caballo de la montura,
lo mismo con sus pasos.

### 10.4 Soplo de los hilos de viento

Cuando nace un hilo que se ve (fuerza > 0,05), suena un soplo que dura
lo que el hilo vive (2,6–4,4 s): ruido por un pasabanda que sube y baja,
y que cruza el estéreo de un lado al otro. Bajo: pico ≈ −33 dBFS.

### 10.5 Recoger

Dos notas de campanita suave (seno con un poco de 2.º armónico), la
segunda una 5.ª arriba a los 70 ms, que se apagan en ~0,5 s. Suena una
vez por recogida (lo que entra al inventario), no por objeto.

### 10.6 Colosos

Reemplazado por **§13, la voz de los titanes** (2026-12-30).

### 10.7 Música más sutil

- La normalización baja de −23 a **−27 dBFS** (≈ 4 dB menos frente al
  ambiente y los efectos).
- Silencios entre frases ~×1,6: día 14–30 s, noche 20–40, vuelo alto
  8–18, bosque 16–34, santuario 7–16; silencio inicial 4–9 s.

### 10.8 Mezcla y latencia

- Los efectos van con el volumen de **Ambiente** (§9.2), sin reverb de
  sala y antes del limitador. Tope 24 efectos a la vez (se roba el más
  viejo).
- Para que el paso caiga con el pie, la salida pasa de 8 búferes de
  2 048 muestras (0,37 s) a **6 de 1 024 (≈ 0,14 s)**. Si se entrecorta en
  alguna PC, volver a 8 × 1 024.
- Niveles medidos (pico, volumen al 100 %): pasos −22 a −26 dBFS
  (tierra y roca los más fuertes, nieve el más suave), roce −26, soplo
  −33, recoger −21, coloso −10 a 15 u, −27 a 100 u y −51 a 350 u.
  Debajo de la música (−27 dBFS eficaz) y cerca del viento (§9.2).
- Los pasos, el roce y los hilos se miran **cada cuadro** (barato: unas
  sumas); el resto del ambiente y la música, cada 0,5 s como antes.

### 10.8.1 Sonidos del combate (2026-12-07, `combate.md` §4.4–4.7)

Mismos isolate y mezcla; tipos nuevos de `SfxKind` (al final de la
lista: los números viejos no cambian):

| Tipo | Qué es | Cómo |
|---|---|---|
| `swish` | Silbido del golpe al aire | Ruido por pasabanda que sube de 600 a 2 400 Hz en 0,16 s (el fuerte, ×0,7 de tono y 0,24 s) |
| `hitFlesh` | Golpe a carne o pelo | Seno grave que cae (110 → 60 Hz) + ruido apagado, 0,18 s |
| `hitHard` | Golpe a algo duro | Clic de ruido brillante (2,5 kHz) + dos parciales inarmónicos cortos, 0,15 s |
| `hitWet` | Golpe a algo mojado | El de carne + un chapoteo (pasabanda que sube), 0,25 s |
| `clang` | Bloqueo | Parciales metálicos (1 200, 1 870, 2 650 Hz) que se apagan en 0,35 s + clic |
| `parry` | Parry | Campanada brillante (2 637 y 3 951 Hz) con cola de 0,7 s + clic |
| `cloth` | Esquiva | Ruido por pasabanda 900 Hz con forma de soplo corto, 0,22 s |
| `bowString` | Soltar el arco (`combate.md` §17.3) | Chasquido de ruido (1,4 kHz) + zumbido grave que cae (180 Hz), 0,3 s |
| `spellFire` | Bola de fuego (`combate.md` §17.6) | Ruido grave que sopla (pasabajos 1,2 kHz) con chasquidos sueltos, 0,6 s |
| `spellIce` | Lanza de hielo | Parciales de cristal (2,1 / 3,1 / 4,2 kHz) que titilan a 18 Hz + siseo agudo, 0,6 s |
| `spellZap` | Rayo | Zumbido cuadrado de 110 Hz + chispazos de ruido cortado a saltos (3,5 kHz), 0,45 s |
| `spellEarth` | Puño de tierra | Golpe de 45 Hz que cae + retumbo grave, 0,7 s |
| `spellWater` | Ola | Chapoteo que sube de 500 a 2 000 Hz + burbuja, 0,5 s |
| `spellHeal` | Curar, aura, sanar, vigor | Tres notas que suben (sol, si, re), suaves, 0,9 s |
| `spellWind` | Impulso, paso fugaz, caída lenta | Soplo que sube y baja (0,4–1,8 kHz), 0,5 s |
| `hurt` | Te pegan (`combate.md` §4.6.1) | Golpe sordo en el pecho (55 Hz que cae) y un resoplido corto en la banda de la voz (1,1 kHz) a los 50 ms, 0,4 s |
| `pant` | Agotado (`combate.md` §4.1), cada 0,8 s | Inspira corto (0,15 s) y exhala más largo, aire en la banda de la voz (0,9 kHz), 0,55 s |
| `thump` | La capa grave del peso (`combate.md` §18.11) | Seno que cae de ~95 a 48 Hz en 0,3 s + golpe de ruido muy apagado (pasabajos 220 Hz) |

`pitch` cambia el tono (el fuerte suena más grave) y `gain` la fuerza.
Pico de cada uno por debajo de −6 dBFS al 100 %.

### 10.9 Ave, agua y pesca (2026-12-10)

Los que faltaban (pedido del dueño tras el tráiler v2). Como el resto:
sintetizados en `SfxSynth.cs`, nada grabado ni bajado (propios). Las
reglas de cuándo suenan viven en `audio/domain/WorldSounds.cs` (Dart
puro); el juego (`world_game`) y la pesca solo las llaman. Al pasar por
el mezclador, también quedan en el `audio.wav` de `--video-cuadros`.

Todos bajan con la distancia a la cámara (`1 / (1 + (d/½)²)`, ½ = 12 u;
15 u el agua; 40 u el grito) y se panean según el lado de la mirada.
Niveles medidos contra los pasos (pico ≈ −23 dBFS).

#### 10.9.1 El ave

- **Aleteo** (`flap`, pico ≈ −30 dBFS): aire y plumas, no tela: ruido
  en banda que cae de ~1600 a ~900 Hz, entrada suave de 35 ms (sin
  golpe), sin graves (−13 dB bajo 400 Hz), 0,24 s. **Solo suena en el
  despegue** (los 3 primeros golpes al dejar el suelo o el agua) **y al
  empezar a subir** tras 2,5 s sin aletear fuerte (2 golpes). Aleteando
  seguido —sostenerse sobre el agua a toques, crucero— no se repite cada
  golpe: queda el viento suave de abajo. Cada golpe varía al azar el tono
  (±7 %) y el volumen (0 a −3 dB), con semilla. El ave de montar es más
  grande: tono ×0,85.
  - *Por qué (2026-12-10):* el dueño: «el aleteo del ave mientras está
    encima del agua es demasiado exagerado y molesta al oído». Sobre el
    agua el ave planea rozando (`mount.md` §18.2) y el jugador aletea a
    toques para sostenerse; cada toque deja el empuje > 0,8 un rato y el
    ala bate a ~2,5 golpes por segundo, y antes sonaba cada golpe a −21
    dBFS con un «fum» grave (sábana sacudida). No había chapoteo extra:
    el ave en vuelo no entra ni sale del agua.
- **Viento en las plumas** (`glide`, pico ≈ −33 dBFS): planeando a más
  de 6 u/s o aleteando seguido, una banda que sube y baja, 1,8 s, cada
  ~3,2 s (±20 %, tono ±10 %); más fuerte cuanto más rápido (pleno a 25
  u/s), aleteando seguido al 60 %. En tierra o en el agua, nada.
- **Grito** al llamarla (`birdCall`, pico ≈ −18): voz propia de ave
  grande, un «kii» corto que sube (1500 → 2000 Hz) y un «iiiar» largo
  que cae a 1300 Hz con vibrato de 7 Hz, armónicos y un eco a 0,19 s.
  Contesta a los 0,3 s (más tarde de lejos, hasta +1,2 s); lejos se oye
  apagado (sin armónicos) pero nunca por debajo de 0,35.

#### 10.9.2 El agua

Un chapuzón (`splash`) cada vez que el viajero o el ave entran o salen
del agua (lo mismo que ya levanta el anillo con gotas, `water.md`
§11.2). Golpe de ruido grave, el rocío que sube de 450 a ~2600 Hz y de 3
a 6 burbujas (senos que suben y se apagan en ~30 ms). El tamaño:

| Caso | Tamaño | Pico |
|---|---|---|
| Caer de alto (≥ 8 u/s hacia abajo) | 1 | ≈ −11 dBFS |
| Entrar nadando o caminando | ~0,3–0,4 | ≈ −19 |
| Salir a la orilla | 0,18 | ≈ −28 |

El ave suena más grave (tono ÷ tamaño^¼). Dos chapuzones del mismo
cuerpo quedan al menos a 0,6 s (un ave que se mece en la orilla). El pisar dentro del agua
sigue siendo el paso con burbuja de §10.2.

#### 10.9.3 La pesca

- **Lance** (`lineCast`, pico ≈ −23): al soltar el clic (fase
  `flying`), el silbido de la caña y el zumbido del sedal que sale del
  carrete, cortado a ~60 → 20 golpes por segundo, 0,6 s.
- **Corcho** (`bobberPlop`, pico ≈ −20): al caer al agua (`flying →
  waiting`), una gota grave que sube de tono (260 Hz ×), una salpicadura
  corta y un anillo agudo a los 80 ms. En tierra no suena.

`FishingMinigame.onPhase` avisa cada cambio de fase; el audio lo conecta
con `GameSounds.install()`.

#### 10.9.4 Prueba en vuelo

`--video-cuadros <carpeta> --vuelo-sonido`: el ave llega al llamarla, se
monta y vuela 60 s de verdad (física real, sin guion de posición) sobre
el agua junto a la orilla del tráiler v2: 25 s a 5 u sobre el agua, 20 s
a 15 u y 15 s a 4 u, aleteando a toques cuando queda bajo, girando hacia
donde hay más agua. `medidas.txt` anota la altura cada ½ s con el
segundo del `audio.wav`. Meta: en crucero (después del despegue) las alas
y el viento en las plumas nunca pasan de −30 dBFS. Abrirlo con
`--jugador 9` (u otro número libre): cada `--prueba` sin él borra la
carpeta de prueba compartida y tumba el juego de otra sesión.

Medido el 2026-12-11 (62,6 s, 60 FPS, 0 cuadros lentos): 3–31 s a ~6 u
sobre el agua, luego a 15 u y el final sobre tierra. Separando lo tonal
(la música) de lo ruidoso (alas, viento, agua) en el espectrograma:
despegue −32,5 dBFS; en crucero lo ruidoso queda entre −38 y −49 dBFS
(los golpes al volver a subir, ~−42). Los únicos picos por encima de −30
caen justo en el ataque de las notas del piano (13–19, 41, 49–52 y 61 s,
hasta −14 dBFS): son la música, no el ave.

#### 10.9.5 Los peces a la vista (2026-12-13, TABLERO 16)

Un «plop» chico de agua (`fishPlop`, sintetizado) con cada salpicadura
del ambiente (`FishJumps.onSplash`): el pez que salta (0,8) y vuelve a
caer (1), los saltos y coletazos de la pelea (0,3–1) y el pato que
atrapa una sombra (0,7). Cuando una sombra sube a la superficie, uno
finito (0,3).

- Sonido: un seno que sube de tono (la gota que entra, 300–450 Hz ×
  tono), un rocío fino (pasabanda 2,6 kHz) y, en los grandes, una
  gotita que vuelve a caer a los 70 ms. Ataque de 3 ms; 0,2 s.
- Nivel: ≈ −22 dBFS el grande encima y −29 el chico, bajo el corcho
  (−20). Se oye a la mitad a 12 u (los saltos que se ven van de 6 a 25
  u) y nada a más de ~60 u (`WorldSounds.cs` `fishPlop`); las sombras
  que suben, solo a ≤ ~16 u (lejos eran un goteo sin parar: 41 plops en
  33 s).
- **Medido en el juego** (`--foto-nado` graba `agua.wav` sin sonar, sin
  música, del oleaje al final de los peces; `medidas.txt` anota cada
  plop con su hora): con el nivel de antes (0,16, ½ a 8 u) asomaban
  apenas 2–6 dB sobre el agua de la orilla. Con 0,26 el pico queda ≈ −30
  dBFS, 4–6 dB sobre los picos del fondo (agua y viento, rms ≈ −45):
  sutil, como se pidió; el alcance a 12 u le suma ~4 dB a los saltos de
  10–15 u. El tono varía al azar (× 0,85–1,2)
  para que no suene igual dos veces. Se panea con la mirada.
- La pelea no cambia; solo se oye.
- **Pruebas** (`WorldSoundsTest.cs`): suena, sin NaN, más bajo que
  el corcho, el chico menos que el grande, y lejos no suena.
- Desde §10.11, 9 dB más bajo (0,1) y el rocío a 1,4 kHz: ≈ −31 dBFS
  el grande.

### 10.11 Agua más sutil (2026-12-13)

Pedido del dueño, jugando: «ese sonido de agua es muy feo; sonidos de
agua más sutiles». Todo sigue sintetizado y propio (nada grabado); lo
que no sonara a agua suave preferimos que no suene.

- **Volumen**: todo el agua baja 10–14 dB y queda muy por debajo del
  piano (−33 dBFS RMS en la mezcla del juego). En la escena de prueba
  (abajo), el agua pasó de −47,3 a −58,4 dBFS RMS y de −24,4 a −38,4 de
  pico, ya con las brazadas nuevas; el piano no cambia.
- **Pisar en lo bajito** (`step` sobre agua): antes, ruido por un
  pasabanda que subía de 600 a 2 200 Hz (siseo) y una burbuja. Ahora un
  **plip**: una gota (seno de 300–520 Hz × tono que sube un poco, la
  burbuja que se cierra), un golpecito de agua (ruido por dos polos de
  ~650 Hz) y, la mitad de las veces, una gotita a los 70–120 ms. Ataques
  de 4–8 ms con medio coseno y cola que se apaga del todo: sin clics.
  0,3 s.
- **Nadar** (`swim`, nuevo; antes no sonaba nada): una **brazada**, un
  murmullo grave (ruido por dos polos de ~240 Hz y un remolino de ~420
  Hz) que sube en un tercio y se va despacio, con una o dos burbujas
  graves (170–300 Hz). ~1,1 s. Suena cada `1,7 − 0,3 × rapidez` s (entre
  0,95 y 1,7, ± 15 % al azar), solo en el agua, moviéndose (> 0,25 u/s)
  y sin bucear; la primera a los 0,35 s. Vale para el viajero, el ave y
  la montura (`SwimStrokes`, `WorldSounds.cs`; la llama
  `music_controller`).
- **Lo grande suena más grave, no más fuerte**: la brazada baja el tono
  a `1 / tamaño^0,35` (entre 0,6 y 1) y se espacia `√tamaño` (hasta
  × 1,6); su fuerza depende solo de la rapidez. El chapuzón ya no sube
  con el tamaño (antes × √tamaño, hasta 1,4) y sigue más grave
  (`1 / tamaño^¼`). Las patas de la montura en el agua baja ya bajaban
  de tono con el tamaño (§10.2).
- **Chapuzón**: −12 a −14 dB (nivel 0,6 → 0,18); el rocío sube solo
  hasta ~1,3 kHz (antes 2,6) y todo pasa por un pasabajos de 1,5–2,2
  kHz × tono.
- **Orilla y lago** (§9.6): −11 dB (`waterGain` 0,075 → 0,021), más
  grave (lago ~620 Hz, mar ~300 Hz; antes 900 y 380), la espuma del mar
  a 1,5 kHz y a un tercio, y un pasabajos de 1,1 kHz. **Solo cerca**: el
  «cuánta agua» entra con la potencia 1,5 (en la orilla misma igual; con
  media agua alrededor, a un tercio).
- **Pesca**: el corcho −6 dB (0,4 → 0,2, salpicadura a 1,1 kHz) y el pez
  −9 dB (§10.9.5); se siguen oyendo sobre la orilla, que bajó 11.
- **Variación**: cada plip y cada brazada cambian de tono (× 0,82–1,22)
  y de fuerza (× 0,65–1,05); el chapuzón, ± 10 %. La gotita del plip y
  las burbujas de la brazada caen a destiempo.

**Topes** (dBFS, un solo sonido con el volumen al 100 %; en el juego el
Ambiente va al 60 %, −4,4 dB más; el peor de 24 al azar):

| Sonido | Pico ≤ | RMS ≤ | Antes (pico / RMS) |
|---|---|---|---|
| Plip del viajero | −35 | −47 | −25,5 / −41,8 |
| Plip de la montura (tamaño 1,6) | −39 | −52 | −32 / −48,6 |
| Brazada | −36 | −51 | (no había) |
| Chapuzón al entrar | −31 | −46 | −20,7 / −36,7 |
| Chapuzón al caer de alto | −22 | −39 | −13,3 / −31 |
| Chapuzón al salir | −37 | −52 | −27,7 / −42,5 |
| Pez grande | −28 | −40 | −21,9 / −34,2 |
| Corcho | −22 | −36 | −18 / −32,9 |
| Orilla, lago (RMS de 17 s) | −38 | −60 | −31,3 / −50,8 |
| Orilla, mar | −38 | −55 | −28,1 / −44,8 |

Y que suene a agua suave: el plip, casi nada sobre 3 kHz (< 2 % de la
energía) y centroide < 900 Hz; la brazada, < 1 % sobre 2 kHz y
centroide < 450 Hz; el chapuzón, < 2 % sobre 4 kHz; la orilla, < 1 %
sobre 3 kHz. Sin clics: ningún salto entre muestras mayor al 15 % del
pico (10 % la brazada y la orilla).

**Escena de prueba** (`tool/agua_mezcla.dart`, sin abrir el juego: el
mismo mezclador, piano de día, volúmenes al 60 %). 20 s: 7 caminando en
lo bajito, 6 nadando (chapuzón al entrar y al salir), 4 con una montura
de tamaño 1,6 vadeando y 3 nadando. Escribe el WAV con música, el de
solo agua y el pico y RMS por tramo:

| Tramo | Agua antes (pico / RMS) | Agua ahora | Piano RMS |
|---|---|---|---|
| Caminando en lo bajito | −27,1 / −44,6 | −38,4 / −57,2 | −33,3 |
| Nadando | −24,4 / −50,2 | −39,3 / −59,7 | −33,6 |
| Montura vadeando | −31,5 / −47,8 | −41,6 / −58,5 | (entre frases) |
| Montura nadando | −38,7 / −56,8 | −43,7 / −59,3 | (entre frases) |
| 20 s | −24,4 / −47,3 | −38,4 / −58,4 | −35,3 |

**Pruebas** (`AguaSutilTest.cs`): cada sonido bajo su tope 24 veces
al azar; la orilla bajo −60/−55 RMS y audible (> −75); el plip, la
brazada, el chapuzón y la orilla sin agudos ni clics; plip, brazada y
chapuzón nunca iguales (> 1,5 dB y > 40 Hz de diferencia entre el más
alto y el más bajo); la brazada y el chapuzón de lo grande, más graves y
no más fuertes; las brazadas, ~1 cada 1,3 s nadando y ninguna quieto,
buceando o fuera del agua.

### 10.10 Pruebas

Suelo según bioma, agua y nieve; la zancada da dos pasos por ciclo y
ninguno quieto ni en el aire; cada efecto suena sin NaN ni pasarse; el
pum del coloso baja con la distancia, se calla lejos y llega con
retraso; la música queda más baja y con silencios más largos.

Ave, agua y pesca (`WorldSoundsTest.cs`): al despegar solo 3
golpes y luego viento suave; al volver a subir tras planear, 2; los
toques para sostenerse no suman golpes; cada golpe varía de tono y
volumen; nada en tierra ni con aleteo flojo; el viento al planear cada
~3 s, más suave lejos; 60 s de crucero sobre el agua sintetizados nunca
pasan de −30 dBFS; dos chapuzones del mismo cuerpo no se pisan (0,6 s); caer de alto suena más grande que
entrar nadando y que salir; el grito contesta con retraso y de lejos se
oye apagado; el pan sigue el lado de la mirada; la pesca avisa el lance
y el corcho una vez por cambio.

## 12. Música que se compone sola (2026-12-30)

Estado: **Aprobado** por el dueño tras oír la muestra (2026-12-30: «10 de 10»). Pedido: (2026-12-30: tonalidades a lo Kevin Penkin sin
copiarle, «algún tipo de algoritmo matemático que simule esa música ambiental. Y
que no sea la misma, pues que vaya cambiando de poquito. De repente no hay
música, como en el Minecraft»). Explicación sencilla: `docs/musica.md`. Código:
`src/Features/Audio/Domain/Soundscape.cs`.

### 12.1 Qué se busca

Texturas largas que se mueven despacio, armonía abierta y algo misteriosa,
voces, vidrio y unas pocas notas de piano en un espacio enorme. Se toma el
**cómo**, nunca una melodía: no hay ninguna nota escrita ni copiada.

### 12.2 Cómo se compone

- **Pasajes y silencio**: un pasaje dura 120 a 240 s, entra en 12 s y se va en 14.
  Después, una de tres veces (34 %) empieza el siguiente encima, sin silencio; las
  demás hay **4 a 20 s callados**, y contando los fundidos nunca se oye menos que
  un susurro por más de 30 s (dueño, 2026-12-30). Algunos pasajes (45 %) respiran
  4 a 9 s por dentro. Al entrar al mundo, 2 a 5 s de silencio; tras una pelea, 10.
- **El acorde** tiene cuatro voces y cambia cada 8 a 23 s: se mueven **una o dos,
  un solo paso** de la escala; las demás siguen sonando. Nunca quedan dos a medio
  tono ni se cruzan.
- **El motivo**: 3 a 5 notas que caminan por la escala. Vuelve cada tanto y **en
  cada vuelta cambia una sola nota**. Lo dice el piano, el vidrio o los dos.
- **Las capas** entran y salen a su hora dentro del pasaje.
- **La tonalidad** camina por quintas de un pasaje al siguiente.
- Cada vez que se abre el juego la semilla es otra. Con la misma semilla sale
  la misma música (pruebas y video).

### 12.3 Lugares

Los de §8.2, pero ya no son piezas: son un **carácter** (`Mood`) hacia el que la
música se desliza en unos segundos, sin cortar lo que suena.

| | Escala | Manda | Cambia de acorde |
|---|---|---|---|
| Día | lidia | cuerdas y piano | ~12 s |
| Noche | eólica, grave | coro y bajo | ~15 s |
| Vuelo alto | lidia, aguda y brillante | cuerdas | ~10 s |
| Bosque | dórica | vidrio y piano | ~13 s |
| Santuario | lidia con séptima menor | coro y vidrio | ~17 s |

### 12.4 Instrumentos (todo por fórmula)

- **Cuerdas**: 8 armónicos, dos músicos apenas desafinados, uno a cada lado, y
  cada voz respira a su ritmo. Una nota extra muy arriba, casi aire.
- **Coro**: 12 armónicos pesados por los formantes de una vocal que va de «u» a
  «a», con vibrato que aparece de a poco.
- **Vidrio**: parciales que no son múltiplos exactos, como una copa.
- **Piano**: el de §8.8.5. **Bajo**: casi un seno.
- **Ecos** que cruzan de un oído al otro y una **nave** (`Hall`) de ocho líneas
  con ~6 s de cola.

### 12.5 Nivel y costo

Entre −25 y −28,5 dBFS en los cinco lugares (la meta de §10.7, −27). Corre en el
hilo del sonido, a ~2,5 % de un núcleo; en silencio, nada.

### 12.6 Pruebas

`MusicTest`: duración de pasajes y silencios, que no se repita, que cambie de a
una o dos voces y de a una nota, nivel, picos y saltos, que cambiar de lugar no
corte, la pelea y la velocidad. `WL_MUSICA=carpeta Pruebas.exe MusicaMuestra` deja
un `.wav` de cada lugar para escucharlos.

## 13. La voz de los titanes (2026-12-30)

Estado: **Aprobado** (lo pidió el dueño: «que se escuchen sus pasos, de repente
hagan algún tipo de sonido como con un poco de eco, que se note una vibra, más
cosas por alrededor… tipo como Shadow of the Colossus»). Es referencia de ánimo:
soledad, tamaño y silencio; ningún sonido ni melodía se copia. Reemplaza §10.6,
que era un tono de 55 a 32 Hz (mudo en parlantes comunes) y a 150 u casi no
sonaba. Código: `src/Features/Audio/Domain/TitanVoice.cs` (qué y cuándo) y
`TitanSynth.cs` (cómo suena).

### 13.1 Qué se oye

| Sonido | Cuándo | Cómo |
|---|---|---|
| **Pisada** | cada pie que toca el suelo, hasta 1 600 u × tamaño | talón y planta que se apoyan uno tras otro: un empujón grave que casi no cambia de tono, tierra que se aplasta y terrones que caen sin ritmo (§13.6) |
| **Lo de alrededor** | con cada pisada a menos de 320 u × tamaño | piedritas que ruedan y hojas que tiemblan **donde está el jugador**, a los dos lados, un momento después del golpe |
| **Llamada** | una cada 1 min 40 s a 3 min 20 s entre todos los titanes, hasta 3 200 u × tamaño | un canto grave de 5 a 8 s que sube y se apaga. Si hay otro titán al alcance, 6 de cada 10 veces le contesta a los 7–11 s; una respuesta no pide otra (antes sí: dos titanes juntos llamaban 132 veces en 20 min) |
| **Crujido** | a menos de 260 u, cada 12 a 30 s | corteza y piedra que se doblan: golpecitos irregulares por tres resonancias |
| **Respiración** | a menos de 200 u de la cabeza, cada 10 a 18 s | aire que entra y sale, 4,5 s |
| **Presencia** | a menos de 700 u | un aire muy bajo que respira, y la música se retira hasta quedar en un tercio |

### 13.2 La voz de cada uno

Sale de su nombre: altura, largo, cuánto raspa y si al final cae o sube una
quinta. La semilla da siempre la misma voz. Los de tierra braman (46–62 Hz, con
raspado), los de mar cantan más alto (70–95) y los de cielo más todavía
(92–130), limpios.

### 13.3 Distancia y eco

- Fuerza `1 / (1 + (d / mitad)²)`: la mitad a 170 u × tamaño la pisada, 650 la
  llamada, 90 la respiración y 110 el crujido.
- El aire se come los agudos: pasabajos en `180 + 3 500·e^(−d/450)` Hz.
- Llega tarde: `d / 200` s, hasta 3 s. Lejos se ve el pie y después se oye.
- **El valle**: tres rebotes cada vez más oscuros (0,43, 0,81 y 1,37 s) que
  cruzan de un oído al otro y entran a una nave de ~6 s (`Hall`). De cerca manda
  el golpe; de lejos, el eco. Las pisadas mandan a los rebotes solo el 15 %: dejan
  cola, pero no tres copias de cada paso, que repetidas cansan.

### 13.4 Nivel, costo y pruebas

Con el volumen de Ambiente. Pisada cerca, pico entre −12 y −4 dBFS; llamada entre
−20 y −8. Sin titanes al alcance no calcula nada. `TitanVoiceTest`: más suave y
más tarde lejos, eco que sigue sonando cuando el golpe terminó, energía entre 90
y 400 Hz, voces distintas y repetibles, cadencia de llamadas y respuesta, niveles
sin saturar y costo. `WL_TITANES=carpeta Pruebas.exe TitanVoice` deja un `.wav`
de un paseo junto a uno.

### 13.5 En el menú principal

El mundo de fondo puede tener un titán al lado, y sus pasos repetidos tapaban
todo. Ahí **manda la música**: entra al segundo y entre pasajes descansa 6 a 12 s
(en el juego, minutos). De los titanes solo se oye la **llamada**, como si
estuviera a 2 200 u × tamaño o más; ni pasos, ni crujidos, ni respiración, y la
música no se retira. Al entrar al mundo todo vuelve a lo normal.

### 13.6 Pisadas de peso, no de tambor (2027-01-01, dueño)

«Las pisadas del titán se escuchan muy raros.» Un tono puro que caía de 82 a 38 Hz suena a
tambor electrónico, y las piedritas eran pitidos cortos. Ahora todo sale de ruido: el peso hace
sonar el suelo en tres resonancias que no son armónicas, primero el talón y después la planta, y
los terrones son golpes de ruido, sin nota. **La llamada** es un poco más seguida: cada 100 a 200 s
entre todos (antes 150 a 300).

## 14. El sonido del clima (2026-12-30, pedido del dueño)

La lluvia, el viento fuerte y los truenos no llegaban al audio: el clima cambiaba
en silencio. `StormSynth`, todo por fórmula:

- **Lluvia**: dos bandas de ruido (siseo y cuerpo) y gotas sueltas; crece con ella.
- **Viento fuerte**: ulula en dos notas que suben y bajan con soplos que nunca
  coinciden. Empieza con viento 0,35 y está entero en 0,9; la brisa sigue siendo
  la de antes (§10).
- **Trueno**: chasquido y hasta ocho retumbos. Llega **después** del relámpago,
  según su distancia, y lejos solo queda el retumbo (el aire se come los agudos).
- **Bajo techo** la lluvia queda afuera: sin agudos y más baja. Bajo el agua no
  llega; sobre las nubes no llueve.
- Los niveles se siguen con 1,6 s de suavizado: nada empieza de golpe. Con cielo
  limpio no se calcula nada.

Pruebas: `ManosYCieloTest` (se oye, no satura, con sol calla, bajo techo baja de
0,6, el trueno cercano es más fuerte).
