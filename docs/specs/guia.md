# Guía: primeros pasos y controles

Estado: **Aprobado** (pedido del dueño el 2026-12-06: «agrega un mini
tutorial de qué hay que hacer, no se ve un menú donde te diga los
controles»).

## 1. Qué resuelve

Quien entra por primera vez no sabe qué hacer ni qué teclas hay. La guía
tiene dos partes:

1. **Primeros pasos**: una tarjeta pequeña arriba a la derecha, debajo
   del contador de FPS. Dice un solo paso a la vez («Paso 3 de 9»), qué
   hacer y con qué teclas. **Avanza sola** cuando el juego ve que lo
   hiciste. No bloquea nada ni pausa.
2. **Controles (F1)**: un panel con todas las teclas por secciones. Se
   abre y se cierra con F1, y también se cierra con Esc.

## 2. Pasos

Los pasos se cumplen en orden. Si ya cumpliste uno (por ejemplo, ya
tienes criaturas de otra partida), la guía lo salta sola.

**Desde el 2026-12-07 se empieza sin ave** (`mount.md` §16: el ave
nace salvaje en su nido y se doma con 3 bayas; a 40–110 u del inicio
anda una montura de tierra o agua, `combate.md` §14.3). Primero va lo
que se hace a pie y con esa montura; el ave y el vuelo, después.

| # | Paso | Se cumple cuando |
|---|---|---|
| 1 | Camina y mira (WASD, clic para el mouse) | caminaste 15 u a pie |
| 2 | Despierta un santuario (corre por sus 3 puertas de luz; los de cerca del inicio son de tierra, `coop_loop.md` §4.1) | 1 santuario despierto |
| 3 | Encuentra una criatura (la montura de cerca del inicio; J abre el Códice) | 1 especie vista |
| 4 | Gánate su confianza (mantén H con la mano extendida) | 1 especie vinculada |
| 5 | Móntala (E) | 3 s montado en una criatura, o ya volaste |
| 6 | Junta madera y piedra (clic a árboles y rocas, E recoge) | 3 de madera y 5 de piedra, o ya tienes la fogata |
| 7 | Arma y pon una fogata (Tab inventario, clic para ponerla) | hay una fogata puesta |
| 8 | Doma el ave de su nido (3 bayas, E junto a ella) | el ave es tuya, o ya volaste |
| 9 | Monta el ave y vuela (E, Espacio aletea) | 4 s en el aire montado |
| 10 | Junta plumas doradas (vuela a través de ellas) | 3 plumas |
| 11 | Funda tu base (B junto a la fogata) | 1 base |

- Cada paso tiene un **id** (`camina`, `santuario`, `criatura`,
  `vinculo`, `montar`, `materiales`, `fogata`, `ave`, `volar`, `plumas`,
  `base`) y se guarda el id, no el número, así el orden puede cambiar.
- Un guardado viejo (solo el número, orden de 9 pasos): si estaba
  terminada sigue terminada; si no, vuelve al paso 1 y salta solo lo ya
  hecho.
- Cuando fase5 cambie la doma (pelea o comida), se ajusta el texto del
  paso 4; lo que cuenta (especie vinculada) es el mismo.

Al terminar dice «¡Listo! Ya sabes lo básico» 6 s y se esconde.

## 3. Reglas

- La tarjeta se oculta y vuelve con **F2** (H es de vincularse). Se
  recuerda entre partidas.
- El progreso (paso actual y si está oculta) se guarda en
  `%APPDATA%\alas_del_reino\guia.json`. Mundos distintos comparten la
  guía: es del jugador, no del planeta.
- La guía se revisa 4 veces por segundo con un temporizador, fuera del
  cuadro del juego. Costo: 0 draws, < 0,05 ms.
- Al cambiar de paso, la tarjeta hace un fundido corto (nada aparece de
  golpe).
- La tarjeta no se muestra en la pantalla de inicio, en la vista del
  planeta ni construyendo.
- El texto largo de teclas del panel de info se reemplaza por un resumen
  corto y «F1: todos los controles».

## 4. Panel de controles (F1)

Secciones: A pie · Volando · Recursos e inventario · Criaturas · Pelea ·
Construir y viajar · Pesca · Carreras · Otras. Cada tecla de
`recursos.md` §8.3, `criaturas.md`, `combate.md`, `construccion.md` y
`coop_loop.md` aparece una vez.

**C agacha** (pedido del dueño, 2026-12-07; `primera_persona.md` §10):
mantener C agacha (A pie). Las carreras ya no van con C: se largan
cruzando volando el rayo dorado de un santuario despierto (y la revancha,
igual desde el podio); N abandona la carrera en curso o, si no hay,
pide otro circuito (`coop_loop.md` §3.1).

**Zoom a pie** (pedido del dueño, 2026-12-06): a pie la rueda recorre la
barra, así que **Mayús + rueda** hace zoom siempre (volando, la rueda
sola sigue haciendo zoom). Si una tecla cambia en un spec, se
cambia también aquí (`lib/features/guide/domain/controls.dart`).

## 5. Código

- `lib/features/guide/domain/guide.dart`: pasos y avance (Dart puro,
  con tests).
- `lib/features/guide/domain/controls.dart`: la lista de controles.
- `lib/features/guide/data/guide_store.dart`: guardar el progreso.
- `lib/features/guide/presentation/`: controlador, tarjeta y panel.
