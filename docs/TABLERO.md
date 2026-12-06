# Tablero de Worldloom: quién hace qué ahora

Un solo lugar para ver todo el trabajo en curso. Lo mantiene la sesión
principal: cada vez que una sesión termina algo, se actualiza aquí.
Última actualización: 2026-12-05.

## Cómo se trabaja

- La **sesión principal** reparte, junta, compila el release, mide los
  60 FPS y publica versiones. Es la única que corre
  `flutter build windows` y abre el juego, porque `build/` es compartido.
- Cada fase corre en su **propia sesión** de Claude, en la misma carpeta y
  sobre `main`. Cada una commitea solo sus archivos. No se crean
  worktrees; si alguno se crea, se borra al terminar, junto con su rama.
- El dueño prueba cuando algo está listo y manda sus notas a la sesión
  principal. Ella las reparte.

## En curso

| Fase | Qué es | Spec | Sesión | Estado |
|---|---|---|---|---|
| Loop coop | Plumas de luz, nivel de vuelo con impulso y estela, santuarios con faroles | `coop_loop.md` §2, §4, §5 | principal | Programado, falta compilar y probar |
| 2 | Árboles, arbustos y piedras nuevos | `scenery_v2.md` | Fase 2 | Aprobado, programando |
| 3 | Recursos, talar, crafteo, fogata, noche y reaparición | `recursos.md` | Fase 3 | Aprobado, programando |
| 4 | Continentes y puntos de interés | `worldgen.md` §10–§20 | Fase 4 | Aprobado, programando |
| 5 | Criaturas procedurales (estilo Rain World), Códice y doma | `criaturas.md` | Fase 5 | Aprobado, programando |

## Listo para que el dueño pruebe

- (nada todavía: cuando una fase termine, va aquí con su commit)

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
