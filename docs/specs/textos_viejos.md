# Lista: textos, botones y paneles que quedaron viejos

Estado: **Borrador** (2026-12-30). El dueño pidió «quitar cosas que quedaron
viejas, de textos y cosas así» y revisa esta lista **antes** de que se quite
nada. Lo que ya se quitó por pedido suyo (avisos y corazones) está en `ui.md`
§12.1 y no se repite aquí.

La columna «Se ve» dice si hoy llega a la pantalla de quien juega.

## Propongo quitar

| Qué | Dónde | Se ve | Por qué |
|---|---|---|---|
| Carreras: anillos, rayo dorado, altar, arena, sus textos y su sección en Controles | `Race/`, `LoopController`, `ArenaController`, `Controls` | No: apagadas; solo con `--con-carreras` | Fuera de alcance desde el 2026-12-11. Es bastante código que nadie usa |
| «inventario (en carrera, poder)» y «abandonar · carrera nueva · ajustes» | Controles, sección Control | Sí | Hablan de carreras aunque estén apagadas |
| «Shift+T adelantar una hora», «Shift+R reaparecer», «Shift+B otra ave», «F9 herramientas de desarrollo» | Controles, sección Otras | Sí | Son de prueba: que sigan andando, pero fuera de la lista de quien juega |
| «ocultar / mostrar «Primeros pasos»» | Controles (F2) | Sí | Ya no hay primeros pasos: es la tarjeta de tres cosas |
| «… (pronto)» junto a una habilidad | Menú de la criatura | Sí | Promete algo que no existe. Se muestra cuando ande |
| Tarjeta «Jugar con amigos» fija a la derecha | Partida | Sí | Ya está en el menú principal y en Esc |

## Propongo cambiar

| Dice | Propongo | Dónde |
|---|---|---|
| «Este mundo es tuyo. Explora libremente.» con una frase larga debajo | Solo las teclas, unos segundos, la primera vez en cada mundo | Tarjeta de arriba a la derecha |
| Diez secciones de controles a la vez | Las de lo que estás haciendo primero, el resto plegado | F1 |

## No tocar

Textos internos de medición (`flutter_build`, `flutter_raster`): no se ven y
cambiarlos rompe los guiones que leen los registros.
