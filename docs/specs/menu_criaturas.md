# Menú de criaturas: «Tus criaturas» en el Códice

Estado: **Aprobado** en lo pedido (pedido del dueño el 2026-12-07: «un
menú de criaturas donde se vea el progreso de cada una, qué se le puede
equipar, qué se le puede subir y qué habilidades tiene (qué hacen y
para qué te sirven o te ayudan, montado y a pie)»). Los datos (vínculo,
mejoras, equipo, habilidades) los define la fase 5 en `criaturas.md`
§17 y el menú los lee de `CompanionSheet` (§17.9).

Estilo: `ui.md` (sistema «Cuaderno de viaje»). Datos: `criaturas.md`
§7–§8 y §17, `combate.md` §6–§9.

> **Desde el 2026-12-31** «Tus criaturas» es un apartado de la mochila
> (`inventario.md` §2.4); la J queda para el Códice y el Diario.

## 1. Dónde vive y con qué tecla

**Recomendación (implementada): una pestaña dentro del libro de la J**,
no una tecla nueva.

- El libro de la **J** tiene dos páginas: **Tus criaturas** y
  **Códice**. Es el mismo lugar para todo lo de criaturas, y no gasta
  otra tecla (casi todo el teclado ya está usado; K sigue libre).
- La J abre el libro **en la última página que miraste**. La primera
  vez, si ya tienes alguna criatura, abre en **Tus criaturas**; si no,
  en el Códice.
- Con el libro abierto:

| Tecla | Qué hace |
|---|---|
| **Q** / **E** | página anterior / siguiente (Tus criaturas ⇄ Códice) |
| **←** / **→** | criatura anterior / siguiente (en Tus criaturas) |
| **↑** / **↓** | mejora anterior / siguiente |
| **Enter** | sube un rango la mejora elegida (gasta 1 punto) |
| **J** o **Esc** | cerrar |

- Mientras el libro está abierto, Q y E pasan página: no sueltan la
  habilidad ni interactúan (como el inventario con Tab, que también se
  queda con sus teclas). El juego no se pausa (R10).
- Una tecla directa (p. ej. K) queda como opción si el dueño la pide:
  abriría el libro ya en Tus criaturas.

## 2. Cómo se ve

Panel modal del sistema (`UiPanel`, velo y papel, fundido de entrada),
título «Códice», pestañas `UiChip` arriba entre `[Q]` y `[E]`.

```
┌ Códice ─────────────────────────────────────────────── [J] cerrar ┐
│ [Q] (Tus criaturas) ( Códice ) [E]                                  │
│ ┌● Bruma Nv 4 2 pt Afuera┐ ┌● Brasa Nv 2┐  ← →                      │
│ Bruma · Lumbrecola #017          │ Habilidades en la pelea          │
│ Agua / Viento · Adulta · ★★★☆☆   │ ┌ Salpicón  Agua ─────────────┐  │
│ Progreso  Nivel 4 ▓▓▓░ 52 / 80   │ │ Golpe corto y rápido…        │  │
│           Vínculo ▓▓░ ♥♥♥♡♡ 3/5  │ │ A pie: la usa sola           │  │
│ Mejoras (2 puntos)               │ │ Montado: clic izquierdo      │  │
│  Vida   ●●○·· +10 % [Enter] subir│ │ Te ayuda: …  Fuerte contra … │  │
│ Equipo  Silla: vacía · …         │ Fuera de la pelea: …             │
│ [Q E] página [← →] criatura [↑ ↓] mejora [Enter] subir [J] cerrar   │
└─────────────────────────────────────────────────────────────────────┘
```

- **Fichas del grupo** (hasta 4): mancha de su color, nombre, «Nv 4»,
  los puntos sin gastar («2 pt», en oro) y «Afuera» en texto (R5). La
  elegida lleva borde de oro. Con criaturas en el establo, «En el
  establo: 3».
- **Columna izquierda**: quién es, progreso, mejoras y equipo.
- **Columna derecha**: habilidades en la pelea y fuera de ella.
- Lado a lado si el panel mide ≥ 640 × escala (720p incluido); si no,
  una debajo de otra. El panel desplaza en vertical (nada se corta,
  `ui.md` R6).
- Sin criaturas: cómo conseguir la primera (comida favorita hasta 3
  corazones y mantener H, o vencer a una hostil y apoyarle la mano). El ave
  no entra aquí (tiene su propio equipo, `construccion.md` §13).

## 3. Progreso (`criaturas.md` §17.4–§17.5)

- Nombre, especie, número, elementos, etapa (cría, joven, adulta) y,
  si se monta, sus potenciales de montura en estrellas.
- **Nivel** con barra de experiencia «52 / 80» («máximo» al 30).
- **Vínculo**: barra y corazones `♥♥♥♡♡ 3 / 5`.
- Cómo se gana cada uno, en una línea.
- **Lo que aprenderá**: «Nivel 5: aprende Oleada» (`nextTechniques`).

## 4. Qué se le puede subir (`criaturas.md` §17.6)

> Quitado el 2026-12-31: ya no hay puntos; el nivel sube todo solo.

- «Mejoras» con los puntos libres a la derecha.
- Una fila por stat (Vida, Fuerza, Defensa, Rapidez): rangos `●●○··`
  (● subido, ○ se puede con los corazones de hoy, · necesita más
  corazones), lo que suma («+10 %») y qué sube.
- **↑ / ↓** eligen la fila (borde de oro); **Enter** la sube
  (`companion.raise`). Si no se puede, la fila dice por qué: «Sin
  puntos», «Más corazones» o «Al máximo».
- Se guarda al momento.

## 5. Habilidades: qué hacen y para qué te sirven (`criaturas.md` §17.8)

Por cada técnica que lleva, una tarjeta:

- Nombre y elemento (en texto).
- **Qué hace** (`AbilityInfo.what`).
- **Cuándo**, a pie primero y montado después: «A pie: la usa sola»,
  «A pie: Q, tú la sueltas», «Montado: clic izquierdo / clic derecho /
  Q (cargada)».
- **Te ayuda** (`helps`) y **Fuerte contra** (los elementos débiles a
  la suya).

**Fuera de la pelea** (`fieldAbilities`): llevarte por tierra, agua o
aire, y la de su elemento; las que aún no existen en el mundo dicen
«(pronto)» en gris.

## 6. Equipo (`criaturas.md` §17.7)

- Las tres casillas (Silla, Protección, Amuleto): lo puesto con su
  efecto, «vacía», o «no se monta» (silla en una que no se monta).
- Debajo, **qué se le puede poner** en cada una, con su efecto.
- Tu complemento si le ayuda: con el **Lazo de vínculo** puesto, «su
  habilidad carga 30 % más rápido»; si no, cómo conseguirlo
  (`combate.md` §6.2).
- Equipar y quitar desde el menú queda para cuando las piezas estén en
  el inventario (recetas de la sesión de crafteo); el dominio ya tiene
  `companion.equip` y `unequip`.

## 7. Rendimiento

Como el Códice: el libro solo se arma abierto (`AnimatedSwitcher` con
`SizedBox.shrink`); cerrado no cuesta nada. Abierto, una ficha es texto y
cajas: ≤ 0,3 ms (`ui.md` §5).

## 8. Tests

- `pruebas/Features/Creatures/CreatureMenuViewTest.cs`: el libro se
  arma sin desbordes a 720p y 1080p con 0, 1 y 4 criaturas; pestañas
  Q / E; ← → cambian de criatura; ↑ ↓ y Enter suben una mejora y
  gastan el punto; muestra habilidades a pie y montada.

## 9. Pendiente

- Equipar y quitar piezas desde el menú (§6), cuando estén en el
  inventario.
- Dibujo de la criatura en la ficha (textura 256×256, `criaturas.md`
  §8.2).
- El establo (fase 9) como tercera página o lista bajo el grupo.
- Ratón: hoy el libro se maneja con teclado (el ratón está capturado).
