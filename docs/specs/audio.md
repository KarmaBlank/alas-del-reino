# Spec: Sonido ambiental

Estado: **Borrador** (pendiente de aprobación del dueño).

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

## 7. Preguntas para el dueño

1. ¿Te parece bien empezar solo con ambiente (sin música)?
2. ¿Tienes sonidos propios o buscamos packs CC0?
