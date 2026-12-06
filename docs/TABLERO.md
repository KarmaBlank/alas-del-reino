# Tablero de Worldloom: quién hace qué ahora

Un solo lugar para ver todo el trabajo en curso. Lo mantiene la sesión
principal: cada vez que una sesión termina algo, se actualiza aquí.
Última actualización: 2026-12-05 (noche).

## Cómo se trabaja

- La **sesión principal** reparte, junta, compila el release, mide los
  60 FPS y publica versiones. Es la única que corre
  `flutter build windows` y abre el juego, porque `build/` es compartido.
- Cada fase corre en su **propia sesión** de Claude, en la misma carpeta y
  sobre `main`. Cada una commitea solo sus archivos. No se crean
  worktrees; si alguno se crea, se borra al terminar, junto con su rama.
- El dueño prueba cuando algo está listo y manda sus notas a la sesión
  principal. Ella las reparte.

## En curso (desde 2026-12-06)

| Fase | Qué es | Spec | Sesión | Estado |
|---|---|---|---|---|
| 6–7 | Combate por fases en zona, arco y espada, nocturnas, y su coop | `combate.md` | Fase 5 (criaturas) | Lista para probar (bfd6a74) |
| 8 | Caza, pesca, buceo y cocina | `pesca_y_cocina.md` | Fase 3 (recursos) | Lista para probar (d51f37f, en bfd6a74/6b406d4) |
| 9 | Bases, construcción, establo, viaje rápido | `construccion.md` | Fase 2 (escenografía) | Lista para probar (6b406d4) |
| 11 | Aldeas, entrenadores, liga y legendarios | `aldeas_y_liga.md` | Fase 4 (mundo) | Lista para probar (adcdfc4, 149feeb, 0ea9a6f) |
| — | GPU de la acuarela y las nubes en Alta | `pulido_visual.md`, `clouds.md` | principal | Papel más barato (c2c24dd); nubes sin tocar |
| — | Medir en Media con la PC libre | — | principal | Esperando que el dueño avise |

Ya hechas y probadas por el dueño: fases 2, 3, 4 y 5, plumas, santuarios y
carreras en santuarios (ver abajo).

## Urgente: 60 FPS (2026-12-05)

Con todo junto, el juego no llega a 60 en Alta: p95 27 ms y 1 % low de
29 FPS. La medición está en `docs/perf/2026-12-05-alta-fases.md`.

- La causa es la CPU dibujando: unos 1.600 draws por cuadro, cuando
  antes eran 429.
- Cada fase tiene su tope de draws y de milisegundos.
- Arreglos en curso:
  - Fase 2, escenografía: instanciar y menos sombra.
  - Fase 3, recursos: instanciar.
  - Fase 4, puntos de interés: fusionar mallas.
  - Fase 5, criaturas: menos draws y menos lógica (hoy 2,2 ms).
  - Principal: santuarios, hecho en b28e071.

Después de los arreglos (f58604a, `docs/perf/2026-12-05-alta-presupuesto.md`):

- Los draws bajaron de ~1.600 a 589.
- p50 de 16,7 ms (60 FPS), p95 de 19,5 ms y 1 % low de 37 FPS. Todavía no
  son 60 firmes.

Falta:
- **GPU** de 2,5 a 9,3 ms por las tarjetas de las copas: lo arregla la
  fase 2.
- **Copia del atlas** en cada isolate, que cuesta unos 2 ms en el hilo
  principal: lo arregla la fase 4.

## Listo para que el dueño pruebe

- **Fase 5, criaturas** (797f85a): criaturas salvajes animadas con física,
  confianza y vínculo, Códice (J), compañera (V la saca, X la llama),
  montar de tierra o agua (E) y cambiar de montura (V montado).
  Abierta para el dueño el 2026-12-05.
- **Loop coop** (4065a3f, 6fb5f72): plumas, nivel de vuelo, santuarios y
  carreras en los santuarios. Abierto para el dueño el 2026-12-05.

- **Fase 2, escenografía** (4b0c664): árboles, arbustos y piedras v2 con
  impostores y fundido.
- **Fase 3, recursos** (803f782, 57deff3): inventario, barra, crafteo,
  tala conectada a los árboles v2, troncos, fogata, lecho, antorcha,
  noche, dormir y reaparecer.
- **Fase 4, mundo** (16cfc63, 2bb624b): continentes, puntos de interés,
  lagos de montaña y carreras desde las pistas.
- Falta medir los 60 FPS con todo junto.

## Después (tabla de `loop_criaturas.md` §19)

6–7. Combate por fases en zona y su coop · 8. Caza y cocina ·
9. Bases · 10. Resto del Códice · 11. Aldeas y liga · 12. Carreras
nuevas · 13. Música.

## Pendientes conocidos

- Las carreras ya salen de los santuarios despiertos, cada uno con su
  circuito. Faltan las pistas de carreras (fase 4) y el altar de la base
  (fase 12).
- En coop, la estela del ave solo la ve quien la lleva; falta mandarla a
  los demás.
