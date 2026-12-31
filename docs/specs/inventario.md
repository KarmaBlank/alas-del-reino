# Inventario y cofres: filtro, orden, depósito rápido, niveles y pilas

Estado: **Aprobado** (pedido del dueño el 2026-12-07: «un inventario
bonito como el de Ecos del Tiempo, con filtro y ordenamiento; cofres con
el mismo inventario bonito; si estás cerca de un cofre, dejar los
materiales en los cofres cercanos de tu base, que se ordene solo y cada
cosa vaya al cofre donde tiene que ir; subir de nivel los cofres para
más capacidad; apilar cofres para que el almacén se vea ordenado»).

Amplía `recursos.md` §4 y §8 (inventario) y `construccion.md` §6 y §12
(cofres). Estilo: `ui.md`. El cofre se **coloca** como pieza de
construcción (sesión «construcción libre»); lo que guarda, su nivel, su
tipo, el depósito y su UI son de este spec.

## 1. Qué toma de Ecos del Tiempo

De la pestaña Inventario de Ecos (`inventory_tab.dart`, solo lectura):

- **Grilla de casillas cuadradas** con el ícono grande, el número abajo a
  la derecha y el borde que se ilumina al pasar el mouse.
- **Ficha al pasar el mouse**: nombre, tipo y para qué sirve. Una segunda
  línea dice el efecto con números en armas, armaduras, complementos y
  herramientas (2026-12-28, pedido del dueño), y qué llevas puesto en esa
  ranura para comparar. La misma línea sale en el detalle de la receta,
  antes de fabricar. Los textos salen de `CharacterSheet.itemLines`.
- **Buscador** que ignora mayúsculas y tildes; todas las palabras tienen
  que aparecer (`foldSearch`).
- **Ordenar** con las claves como píldoras; la última usada lleva el borde
  de oro.
- Con filtro o búsqueda, **lo que coincide se junta** al principio de la
  grilla y **lo demás se esconde** (huecos apagados mantienen el tamaño
  del panel): así la Tierra se encuentra entre 40 casillas. La barra
  (1–8) no se filtra. Las flechas recorren lo que se ve. Al borrar el
  filtro todo vuelve a su casilla (filtrar no mueve nada).
  (Cambió el 2026-12-08: atenuar no se notaba en el juego.)
- Mientras se escribe en el buscador las teclas son del texto, no del
  juego (Esc sale del buscador).

Todo en papel del «Cuaderno de viaje» (no los colores de Ecos).

### 1.1 Sin texto al pie (2026-12-30, pedido del dueño)

El pie del panel (la ficha y la lista de teclas) se quitó. Todo va en la
ventanita (`ui.md` §14, `ItemCards`): nombre, categoría, cuántas hay, sus
números y las dos teclas que no se adivinan. Vale igual en el cofre. El
buscador y el orden comparten fila.

## 2. Categorías y filtro

Cada objeto cae en **una** categoría (`StorageCategory.of`):

| Categoría | Qué entra |
|---|---|
| **Materiales** | `ItemKind.material` que no es equipo |
| **Comida** | `ItemKind.food` (bayas, pescado, platos, huevos…) |
| **Herramientas** | `ItemKind.tool` y `light` que no son equipo (hacha, pico, caña, antorcha…) |
| **Equipo** | armas, arco, flechas, armaduras y complementos (`CombatItems`) |
| **Construcción** | `ItemKind.placeable` (fogata, lecho, trampa, piezas) |

- Filtro: **Todo** y una píldora (`UiChip`) por categoría, con cuántas
  casillas tiene cada una («Comida 3»).
- Buscador: escribe y filtra por nombre (y por el nombre de la
  categoría). **/** enfoca el buscador; **Esc** lo vacía y, vacío, cierra.

### 2.1 Buscador y lista de recetas (2026-12-13)

Pedido del dueño: que la lista de recetas se note que sigue y que se
pueda buscar. Vale para el crafteo de la mochila (Tab) y para el panel
de cada estación.

- **Buscador arriba de la lista**: filtra mientras escribes, sin
  distinguir mayúsculas ni tildes («pedernal» encuentra «Pedernal»), por
  el nombre de lo que se fabrica **y por sus ingredientes** («palo»
  muestra todo lo que usa palos). Con varias palabras, tienen que estar
  todas. En la mochila busca en **todas las pestañas**: mientras hay
  algo escrito ninguna pestaña se marca, y elegir una borra la búsqueda.
- **Limpiar**: la **X** del campo o **Esc** lo vacían; otro **Esc** con
  el campo vacío lo suelta. Sin resultados dice «Ninguna receta coincide
  con «…»».
- **Escribiendo, nada llega al juego**: mientras el campo tiene el foco,
  las teclas no mueven al viajero ni disparan atajos (E, Q, Espacio…).
  **Tab** no saca el foco del campo. Una sola regla para todo campo de
  texto: `TypingGuard` (la usa `world_page`).
- **Se nota que sigue**: barra de desplazamiento **siempre a la vista**
  (pista y pulgar), un **fundido** de papel arriba o abajo cuando hay más
  receta de ese lado, y se mueve con la **rueda**, **arrastrando** la
  lista con el mouse o arrastrando la barra.
- **Alto**: en la mochila la columna de crafteo mide lo mismo que la
  grilla y la lista llega hasta el fondo del panel (sin receta elegida,
  10–12 recetas a la vista a 1080p; con una elegida, su ficha va abajo).
  Filas compactas (ícono 28, nombre en una línea) y todo por `UiScale`.
  Prueba: `pruebas/Features/Inventory/CraftingLayoutTest.cs` (720p,
  1080p y 1440p).
- **El panel no cambia de tamaño** al pasar por los objetos: la ficha mide
  lo que la grilla y su texto baja a dos líneas. Antes un texto largo (un
  arma, una armadura) ensanchaba el panel, corría la casilla de debajo del
  mouse, la ficha cambiaba y todo parpadeaba (2026-12-29). Lo prueba el mismo
  archivo, con todos los objetos del juego.
- Código: `inventory/domain/RecipeSearch.cs` (`RecipeSearch`, Dart
  puro, usa `StorageQuery.fold`), `inventory/presentation/RecipeList.cs`
  (`RecipeSearchField`, `HintedScrollList`), `core/ui/TypingGuard.cs`;
  los usan `InventoryUi.cs` y `stations/presentation/StationPanel.cs`.
- Pruebas: `pruebas/Features/Inventory/RecipeSearchTest.cs` (filtro sin
  tildes, por ingrediente y por nombre, todas las palabras; las teclas
  no llegan al juego al escribir, Tab incluido; Esc limpia y suelta; la
  X; barra visible; rueda y arrastre).

### 2.2 El crafteo es una cuadrícula (2026-12-30, pedido del dueño)

- Seis íconos por fila en vez de una lista con nombres; las pestañas también
  son íconos. El nombre, lo que lleva (lo que falta, en rojo) y dónde se hace
  van en la ventanita.
- **Primero lo que se puede hacer ya**, y lo demás apagado. El orden se calcula
  al abrir, cambiar de pestaña o buscar, no al fabricar: nada salta bajo el
  mouse.
- **Clic fabrica una; mantener, varias** (cada 0,25 s). Ya no hay botón ni
  ficha. Con flechas se recorre en las cuatro direcciones y Enter fabrica.
- Reemplaza de §2.1 lo que habla de filas compactas y de la ficha.

### 2.3 Lo puesto y tus criaturas, a la izquierda (2026-12-31, pedido del dueño)

El dueño: «debería ser en el menú de inventario, así como en Minecraft tienes tu
equipamiento, y tiene que estar tu criatura por ahí fácilmente para swapearla […]
arrastrando. O con Ctrl+clic». La pantalla Equipo del menú de Esc ya no existe.

- **Puesto**: tu armadura y tu complemento.
- **Va contigo**: la criatura que V llama, con su retrato, y sus 4 lugares
  (montura, alforjas y 2 amuletos). Clic en las alforjas las abre.
- **Tus criaturas**: todas las demás (ave, grupo y establo).
- **Arrastrar** pone y quita: del bolso a su lugar, de su lugar al bolso, y una
  criatura sobre la que va contigo las cambia. **Ctrl+clic** hace lo mismo solo.
- Un lugar vacío muestra apagado qué va ahí; el que recibe, se marca de oro.
- El **retrato** es la malla de esa criatura pintada una vez en otro hilo
  (`Portrait.cs`, 160 px); mientras tanto, un punto de su color.
- Código: `WornColumn.cs`. Foto: `--foto-equipo`.

### 2.4 El apartado «Criaturas» (2026-12-31, pedido del dueño)

El dueño: «que haya otro apartado de criaturas para ver bien su nivel, que al
final ¿de qué sirve que suban de nivel?». Dos pestañas arriba: **Mochila** y
**Criaturas**. Reemplaza la página «Tus criaturas» del libro de la J.

- A la izquierda, todas con su retrato y su nivel. Clic la muestra.
- A la derecha: corazones, «Que vaya contigo», la barra de nivel, y **vida,
  fuerza, defensa y rapidez con lo que serán en el nivel siguiente** (54 → 60).
  Son los mismos números con que entra a pelear (`PalStats`).
- Sin puntos para repartir: el nivel sube todo solo (`criaturas.md` §17.6).
- Sus ataques y en qué nivel aprende los que faltan.
- Código: `PalsPage.cs`.

## 3. Orden

`StorageSort` (píldoras **Ordenar**, o **R** repite la última):

| Clave | Cómo ordena |
|---|---|
| **Tipo** (por defecto) | categoría, después nombre |
| **Nombre** | alfabético sin tildes |
| **Cantidad** | el total de mayor a menor, después nombre |

- Ordenar **junta las pilas** del mismo objeto y no toca la **barra**
  (casillas 0–7 del jugador).
- En un cofre, ordenar es un pedido al anfitrión (`cofre_orden`, §8),
  así todos ven lo mismo.

## 4. Cofres: el mismo inventario bonito

Al abrir un cofre (E), un panel modal con **dos columnas**:

- Izquierda, el **cofre**: título («Cofre de materiales · Nivel 2»),
  ocupación «18 / 36», filtro, buscador y orden propios, y la grilla.
- Derecha, la **mochila** (sin la barra), con su filtro.
- Si el cofre está en una **pila** (§7), arriba van pestañas
  «Abajo · Medio · Arriba» con `[1]`–`[4]` para pasar de uno a otro
  (Q y E ya mueven la cámara).

Teclado y ratón:

| Acción | Ratón | Teclado |
|---|---|---|
| Pasar una pila al otro lado | clic | flechas + Enter |
| Cambiar de lado | — | Tab (o flechas por el borde) |
| Pila (§7) | pestaña | 1–4 |
| Buscar | buscador | / |
| Depósito rápido (§5) | botón «Depositar» | **K** |
| Tomar todo lo filtrado | botón «Tomar» | **T** |
| Ordenar | píldoras «Ordenar» | **R** |
| Tipo del cofre (§6.2) | píldora «Tipo: …» (clic: el siguiente) | — |
| Subir de nivel (§6.1) | botón «Mejorar» | **U** |
| Cerrar | ✕ | Esc o E |

## 5. Depósito rápido

**Cerca de un cofre de tu base** (cuando la E lo tiene de objetivo) el
aviso dice `E  Abrir cofre  ·  K  Depositar`. **K** (o el botón dentro
del panel) deja lo de la **mochila** en los **cofres de esa base a ≤ 6 u**
del jugador: un almacén (la celda mide 0,4 u y la base, 12–40 u de
radio). No la D: es caminar; la K estaba libre.

Qué se deja: todo lo de la mochila (casillas 8–39) **menos herramientas,
luz y equipo**. La barra (0–7) nunca se toca.

Adónde va cada objeto (`QuickDeposit.plan`, en este orden, hasta que no
quede o no quepa):

1. Cofres que **ya tienen ese objeto**, primero el que tiene más.
2. Cofres cuyo **tipo** es su categoría (§6.2).
3. Cofres en **Auto** cuya categoría dominante es la suya.
4. Un cofre en **Auto vacío**: queda «de» esa categoría desde ahora.
5. Si nada de eso, **se queda en la mochila** («No hay un cofre para
   Comida»): no se mezclan cosas al azar.

Dentro de cada paso, el cofre más cercano primero y, en una pila, de
abajo arriba. Después de depositar, **cada cofre tocado se ordena** por
Tipo (se ordena solo).

Aviso al terminar (zona B, `UiToast`): «Depositaste 64 en 3 cofres» y,
si sobró, «Quedó en la mochila: Comida (sin cofre)».

## 6. Niveles y tipo del cofre

### 6.1 Niveles

| Nivel | Casillas | Cómo se sube | Dónde |
|---|---|---|---|
| 1 | 24 | al construirlo | — |
| 2 | 36 | madera 8, cuerda 3, resina 2 | a mano |
| 3 | 48 | madera 10, piedra 8, cuero 4, cuerda 4 | mesa de trabajo en la base |

- Se paga del inventario y, si falta, de los cofres de la base (como
  construir, `construccion.md` §6).
- Nada se pierde: las casillas nuevas aparecen al final.
- El cofre se ve más grande con el nivel (herrajes; arte de
  construcción). Desarmarlo devuelve el costo del nivel 1 (los niveles
  no se devuelven, como en todo juego chill: el cofre ya lo valía).

### 6.2 Tipo

Cada cofre tiene un **tipo**: **Auto** (por defecto) o una categoría de
§2. El tipo se ve en su título y en un **cartelito** de color sobre el
cofre en el mundo (arte de construcción), con su nombre en texto (R5).
Sirve para el depósito rápido (§5): «este cofre es de comida».

## 7. Apilar cofres

- Al colocar un cofre apuntando **encima de otro**, se apila: misma
  posición y giro que el de abajo, a la altura de su tapa
  (`ChestStacks.snap`). Hasta **4** de alto.
- Una **pila** es una columna de cofres (`ChestStacks.columns`): se abre
  cualquiera y el panel muestra la pila con pestañas (§4).
- No se puede desarmar uno que tiene otro encima («Saca primero el de
  arriba»).
- En el depósito rápido, una pila se llena de abajo arriba.

## 8. Estado serializable y coop

Todo pasa por el anfitrión (`BuildAuthority`), como el comando `cofre`
de `construccion.md` §12. Pedidos nuevos:

| Pedido | Qué lleva | Qué valida el anfitrión |
|---|---|---|
| `cofre_nivel` | cofre, nivel nuevo, pago (inventario y cofres) | nivel = actual + 1, mesa si es 3, el pago está |
| `cofre_tipo` | cofre, categoría o null | el cofre existe |
| `cofre_orden` | cofre, clave | el cofre existe |
| `deposito` | `{cofre: {objeto: n}}` | cada cofre existe y cabe; lo pagado lo tiene el jugador |

- `BuildState.chestMeta` (`{nivel, tipo}` por cofre) se guarda en
  `bases.json` como `cofres_meta`; uno viejo sin meta es nivel 1, Auto.
- Al subir de nivel, el inventario del cofre se rearma con más casillas
  (`ChestRules.resize`) conservando lo que tenía en sus casillas.
- El orden de las casillas de un cofre es determinista (mismas reglas
  en todas las PCs).

## 9. Rendimiento

La UI es Flutter: se arma solo abierta. Filtro y orden son listas de 48
casillas: < 0,1 ms. El depósito rápido planea en Dart puro (los
cofres a ≤ 6 u × 48 casillas) al pulsar K, nunca por cuadro.

## 10. Código

- `src/Features/Storage/Domain/`: `StorageCategory.cs` (categorías,
  buscador y orden), `ChestRules.cs` (niveles, tipo, meta, resize),
  `QuickDeposit.cs` (el plan), `ChestStacks.cs` (apilar y
  columnas).
- `src/Features/Storage/Presentation/StorageGrid.cs`: la grilla
  bonita con filtro, buscador y orden, para la mochila y los cofres.
- `building`: `BuildState` (meta y comandos), `BuildAuthority`
  (validar), `BuildingController` (abrir el panel, K) y `building_ui`.

## 11. Pruebas

- `pruebas/Features/Storage/storage_category_test.dart`: categorías,
  buscador sin tildes, orden por tipo, nombre y cantidad, la barra no se
  toca.
- `pruebas/Features/Storage/quick_deposit_test.dart`: los cinco pasos de
  §5, no deja herramientas ni la barra, sin cofre se queda, pilas de
  abajo arriba, nada se duplica ni se pierde.
- `pruebas/Features/Storage/chest_rules_test.dart`: niveles y costos,
  resize sin perder nada, meta por JSON y partida vieja.
- `pruebas/Features/Storage/chest_stacks_test.dart`: apilar encima, tope 4,
  columnas.
- `pruebas/Features/Storage/storage_grid_test.dart`: la grilla se arma a
  720p y 1080p, filtro junta y esconde, buscar.
- Coop: los cuatro pedidos aplicados en dos `BuildState` dan lo mismo.

## 12. Pendiente

- Arte: cofre de nivel 2 y 3, cartelito del tipo (construcción).
- Glifos de mando para K, T, U.
- Pasar la mitad de una pila (clic derecho / Mayús + Enter) y todas las
  de un objeto (Mayús + clic).
- Depósito a cofres de otra base (no: solo la base donde estás).
