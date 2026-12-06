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

Estado: **Aprobado** con las recomendaciones de abajo (pedido del dueño:
fase 13 de `loop_criaturas.md` §19, que detalla su §13). Código:
`lib/features/audio/`. Pruebas: `test/features/audio/`.

### 8.1 Reglas del dueño

- **Nada descargado**: todo se sintetiza en código (osciladores,
  envolventes, cuerdas pulsadas y una reverb propia). No hay archivos de
  sonido; `assets/audio/` sigue vacío.
- Las **melodías son las de Ecos del Tiempo** (repositorio hermano, solo
  lectura): sus partituras del DSL de `core/audio/music/` se copiaron a
  `domain/music/` (formato, ayudas de acordes, bajos y arpegios, e
  instrumentos), con las voces de 8 bits cambiadas por instrumentos
  sintetizados. Las notas no se tocan.
- **Sin paquete nuevo**: el proyecto no usa ninguno de audio y no hace
  falta. La salida en Windows es `winmm.dll` (`waveOut`) por `dart:ffi`,
  con 16 bits estéreo a 44,1 kHz. En otras plataformas, silencio (el
  juego es de Windows).

### 8.2 Temas

| Tema | Pieza de Ecos | Cuándo |
|---|---|---|
| Día | Mapa del mundo (`overworld`, 72 bpm, 6/8) | por defecto, con sol |
| Noche | Ecos del Tiempo (`title`, 80 bpm, 3/4) | luz del día < 0,25 |
| Vuelo alto | Pradera Esmeralda (`zone1`, 76 bpm) | volando a > 45 u del suelo |
| Bosque | Bosque Hondo (`zone2`, 92 bpm) | a pie o bajo en bosque, bosque frío o pantano |
| Santuario | Corazón del Tiempo (`zone10`, 76 bpm) | a < 60 u de un santuario |
| Pelea | Batalla (`battle`, 152 bpm) | hay una pelea mía en curso |

Prioridad: pelea > santuario > vuelo alto > bosque > noche > día.

### 8.3 Instrumentos (sintetizados)

- **Ocarina**: seno con un poco de 2.º armónico, soplo (ruido filtrado),
  vibrato retrasado y entrada desde abajo ("scoop").
- **Flauta / zampoña**: seno + armónicos impares suaves y más soplo.
- **Arpa, charango**: cuerda pulsada (Karplus-Strong) con el rasgueo de
  Ecos.
- **Cuerdas** (colchón): 6 armónicos en dos voces algo desafinadas,
  ataque lento y vibrato.
- **Piano suave / campana**: FM de dos operadores que se apaga.
- **Bajo**: seno redondo con 2.º y 3.er armónico.
- **Corno**: armónicos que se abren con la nota (metal y doble de Ecos).
- **Percusión suave**: bombo, tambor de escobilla, platillos de ruido
  filtrado y toms; todo bajo.
- **Reverb de sala grande** (Freeverb chico: 4 peines + 2 pasatodo por
  lado) en toda la mezcla y un limitador suave al final.

### 8.4 Mezcla y fundidos

- Cada tema tiene su volumen; cuando cambia el tema elegido, el viejo
  baja en 3 s y el nuevo sube en 3 s desde su principio. A la pelea se
  entra en 1,2 s y se sale en 4 s.
- **Histéresis**: un tema nuevo (salvo la pelea) tiene que seguir
  elegido 2 s antes de cambiar: rozar un umbral no hace saltar la
  música.
- Cada pieza se normaliza al arrancar: se sintetizan sus primeros 6 s y
  su ganancia lleva el valor eficaz a −20 dBFS. La pelea queda +2 dB.
- Volumen general de la música en Ajustes (0–100 %, por defecto 60 %),
  guardado en `ajustes.json` (`volumen_musica`).

### 8.5 Rendimiento

- La síntesis y la mezcla corren en **un isolate propio** que llena 8
  búferes de 2 048 muestras (≈ 0,37 s de colchón). El hilo principal
  solo elige el tema (cada 0,5 s mira bioma y santuarios) y manda un
  mensaje cuando cambia: ≪ 0,3 ms por cuadro (se mide en la vuelta
  `musica` de `--medir`).
- Voces simultáneas: tope 48 (se roba la más vieja).

### 8.6 Recomendaciones adoptadas

1. Síntesis **en vivo** en el isolate en vez de renderizar a PCM y
   guardar en caché (`loop_criaturas.md` §13): seis piezas de ~1 min en
   estéreo serían ~60 MB de memoria, y en vivo se puede cambiar de tema
   en cualquier momento sin esperar. El costo queda fuera del hilo del
   juego.
2. Música **continua** pero bajita (60 %): el «casi sin música» de §1 se
   retoma cuando exista el ambiente (§2), para no dejar silencio total.
3. Los jingles de Ecos (victoria, subir de nivel) quedan para después
   (domar, ganar una pelea).

### 8.7 Pruebas

Lectura de partituras (las seis piezas cargan, todas sus pistas miden
lo mismo); cada voz suena, sin NaN ni saturar; el bucle vuelve al
principio sin saltos; el director elige según la prioridad, con
histéresis, y la pelea entra al instante; los fundidos suman sin pasar
de 1.
