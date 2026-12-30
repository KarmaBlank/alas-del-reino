# GPU por sistema en Media (2026-12-06, noche)

RTX 5070 del dueño, calidad Media (escala 0,7), ventana 1264×681. GPU
ocupada por cuadro, media / p95, en ms. Se apagó cada sistema con
`WL_SIN` (solo deja de dibujarse; la lógica sigue). La CPU de estas
corridas tiene ruido: las otras sesiones corrían pruebas a la vez.

| Escenario | Todo | Sin nubes | Sin mar | Sin árboles ni pasto |
|---|---|---|---|---|
| día vuelo bajo | 3,07 / 3,52 | 2,14 / 2,77 | 1,39 / 1,86 | 1,85 / 2,36 |
| día giro | 3,23 / 3,90 | 1,98 / 2,27 | 3,94 / 6,14 | 2,49 / 3,76 |
| día subida a nubes | 5,29 / 6,86 | 1,60 / 1,92 | 4,47 / 6,76 | 4,38 / 6,85 |
| día picada | 2,93 / 3,66 | 1,85 / 2,19 | 1,93 / 5,10 | 1,85 / 2,77 |
| noche vuelo bajo | 1,84 / 2,67 | 0,71 / 0,90 | 1,04 / 1,42 | 1,32 / 1,68 |
| noche subida a nubes | 3,09 / 4,93 | 0,74 / 1,06 | 2,18 / 4,70 | 2,94 / 4,47 |

## Qué dice

- **Las nubes son el costo más grande**: 1–3,5 ms de 2–5. Volando
  dentro o cerca de ellas, casi todo el cuadro. Sin nubes, la GPU queda
  en 0,7–2,8 ms (≈ 60 en una 1060 en Media).
- **El mar (con su reflejo plano)**: ~1,5 ms volando bajo de día.
- **Árboles y pasto**: ~1 ms.
- Meta para la GTX 1060 en Media: ≤ ~2 ms de GPU en esta tarjeta.

## Opciones para las nubes (las decide el dueño: nada se toca sin que las vea)

1. **Menos pasos en Media y Baja** (`scales.z` ×1,5–2 además de la
   escala). Barato de hacer; más grano en los bordes.
2. **Nubes a media resolución** con un pase aparte y reescalado
   bilateral. Se ven casi iguales; necesita un render target en
   `flutter_scene` (trabajo de 1–2 días).
3. **Sombra propia más barata**: hoy cada muestra densa hace 2 miradas
   al sol con la forma completa. Con 1 mirada más una de cobertura se
   ahorra ~30 %; las bolitas pierden algo de volumen.
4. **Cortar antes**: terminar el rayo cuando la transmitancia baja de
   0,02 y acortar `far_fade` en Media.

Recomendación: 3 + 4 primero (sin cambiar el estilo a la vista), medir, y
si no alcanza, 2.
