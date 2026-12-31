# Cómo funciona la música de Worldloom

Explicación sencilla. Las reglas exactas están en
[specs/audio.md](specs/audio.md) §12 y el código en
[Soundscape.cs](../src/Features/Audio/Domain/Soundscape.cs).

## La idea

No hay canciones grabadas ni notas escritas. El juego **compone y toca la
música mientras juegas**: tira dados, pero solo pueden caer en notas que
combinan. Por eso siempre suena a Worldloom y nunca es igual.

## El algoritmo

```text
azar = dados(semilla)                 // otra cada vez que abres el juego

REPETIR SIEMPRE:
    silencio(4 a 20 s, a veces 0)     // la primera vez, 2 a 5 s
    tono = el anterior o un vecino
    sortear cuándo entra y sale cada capa

    DURANTE 120 a 240 s:
        el carácter se acerca de a poco al del lugar donde estás

        cada 8 a 23 s:                // ACORDE
            elegir 1 voz (a veces 2) y moverla un paso en la escala
            si choca con otra: probar de nuevo
            cada 3 acordes: sortear el bajo

        cada tanto:                   // MOTIVO
            si no hay: inventar 3 a 5 notas
            si ya hay: cambiarle UNA nota
            tocarlo con piano, vidrio o ambos

        sonido = cuerdas + coro + bajo + piano + vidrio
        salida = sonido + ecos + sala enorme
```

## Palabras

- **Escala**: el grupo de notas permitidas. Le da el ánimo a cada lugar.
- **Acorde**: varias notas a la vez. Aquí son cuatro voces.
- **Motivo**: una frase corta que se reconoce porque vuelve.
- **Semilla**: el número del que sale todo el azar. La misma semilla da la
  misma música.

## Cada lugar

| Lugar | Ánimo | Lo que más se oye |
|---|---|---|
| Día | abierto y luminoso | cuerdas y piano |
| Noche | grave y quieta | coro y bajo |
| Vuelo alto | agudo y brillante | cuerdas |
| Bosque | íntimo | vidrio y piano |
| Santuario | misterioso y lento | coro y vidrio |

Al cambiar de lugar nada se corta: la música se desliza hacia el otro ánimo.
En una pelea se apaga en 1,5 s y espera 25 s antes de volver.

## De dónde sale cada sonido

Todo son fórmulas, sin archivos de audio.

- **Cuerdas**: ondas sumadas, con dos músicos apenas desafinados.
- **Coro**: lo mismo, reforzando las frecuencias que distinguen una «u» de una «a».
- **Vidrio**: tonos que no son múltiplos exactos, como al tocar una copa.
- **Piano**: una onda que mueve a otra (síntesis FM), con golpe y cola larga.
- **Bajo**: casi una onda pura.
- **Ecos y sala**: copias atrasadas del sonido que se mezclan entre sí.

## De dónde salen las ideas

Son técnicas conocidas; el código es propio y no copia ninguna melodía.

| Parte | Idea |
|---|---|
| Se compone sola por reglas | música generativa (Brian Eno) |
| Mover una voz por vez | conducción de voces, armonía clásica |
| Repetir cambiando una nota | variación de motivos, minimalismo |
| Pasar a un tono vecino | círculo de quintas |
| Ratos sin música | Minecraft |
| Piano | síntesis FM (John Chowning) |

## Qué tocar para cambiarla

Todo en `Soundscape.cs`:

| Quiero… | Cambiar |
|---|---|
| más o menos silencio | `RestMin`, `RestMax` |
| pasajes más largos | `PassageMin`, `PassageMax` |
| otro ánimo en un lugar | su fila en `Mood.Of` |
| más volumen general | `Gain` |
| cómo cambia el acorde | `Change()` |
| cómo cambia el motivo | `Motif()` |

Para escucharla sin abrir el juego: `WL_MUSICA=carpeta Pruebas.exe MusicaMuestra`
deja un `.wav` de cada lugar.
