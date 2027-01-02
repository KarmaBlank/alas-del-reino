# Herramientas de desarrollo (tipo Too Many Items)

Estado: **Aprobado** (2026-12-15). Lo pidió el dueño por medio del
orquestador, para «probar más fácil».

## 1. Cómo se abre

- En **Ajustes** está el interruptor **«Herramientas de desarrollo
  (F9)»**.
  - Viene **apagado** por defecto.
  - Se guarda en `ajustes.json` como `herramientas_dev`.
  - Al apagarlo se apaga todo lo de §4.
- Con el ajuste prendido, **F9** abre y cierra el panel; **Esc** también
  lo cierra. Mientras está abierto, el mouse queda suelto.
- Con el ajuste apagado, F9 muestra el aviso de abajo «Herramientas de
  desarrollo: prendelas en Ajustes» (3 s).
- **F10 es siempre el HUD** (2026-12-17). Antes, con el ajuste prendido,
  F10 abría el panel y el HUD pasaba a Mayús+F10; el dueño escondió el HUD
  sin querer y no encontraba la barra. Ver `ui.md` §13.9.
- **Como invitado en una sala no está disponible**: no se abre y, al entrar
  como invitado, se apaga todo.
- El código está en `devtools/domain/DevTools.cs` (estado y categorías)
  y `devtools/presentation/DevToolsPanel.cs` (panel). La página del
  mundo le pasa un `DevHost` con lo que el panel le pide al juego.

## 2. Objetos

- Una grilla con **todos los objetos del juego** (`Items.all`), cada uno con
  su ícono y su nombre al pasar el mouse.
- Tiene un **buscador** que busca en el nombre o el id, sin distinguir
  mayúsculas ni tildes.
- Se filtra por **categoría**. Cada objeto cae en una sola:

| Categoría | Qué entra |
|---|---|
| Herramientas | herramientas y luces |
| Armas | todo lo que tiene perfil de arma |
| Materiales | el resto |
| Semillas | ids con «semilla» |
| Comida | comida |
| Equipo de criatura | `GearItems` |
| Piezas | lo que se coloca |

- **Clic da 1; Mayús+clic da el montón completo** (el `stack` del objeto).
- Va por `CampController.receive`, como si lo juntaras: avisos, recetas
  nuevas y lo que no cabe cae a los pies.

## 3. Criaturas

- La **lista del Códice del planeta** (`PlanetCodex.active`: clásico o el
  de la semilla), con buscador por nombre o número.
  - **«Salvaje»** la hace aparecer 5 u delante de ti, mirándote.
  - **«Domada»** la suma al grupo, la marca en el Códice y sale junto a ti
    si no hay otra afuera.
- **Titanes**: «Ir» te deja junto al más cercano; otra vez, el siguiente.
  Usa el mismo salto que F11 en `--prueba`.
- **Granja** (gallina, oveja, cabra, cerdo) y **fauna** (conejo, ciervo,
  jabalí, faisán, cangrejo, uro, zorro): «Aparecer» lo pone 4 u delante,
  libre.

**Filtros** (2026-12-30, pedido del dueño): se montan, vuelan, nadan y terrestres, combinables con el
buscador. **Volando**, Shift va más rápido y no gasta estamina.

## 4. Mundo

- **Hora del día**: un deslizador de 0 a 24 h, en vivo.
- **Clima**: despejado, nublado, lluvia o tormenta (`WeatherRig.force`).
- **Ir a…**:
  - la **boca de cueva** más cercana: busca hasta 8 celdas de 90 u y solo
    cuenta las que abren, y te deja a 7 u, de frente;
  - la **caverna** más cercana: te deja adentro, en el piso;
  - el **titán** más cercano;
  - la **aldea** más cercana: cada vez pasa al siguiente tipo.
- Interruptores:
  - **Volar libre**: el viajero vuela sin gravedad ni choques. Espacio
    sube, C baja y Mayús va rápido; nunca baja del suelo.
  - **Sin daño**: `Health.hurt` no quita vida (combate, caídas, ahogo).
  - **Recetas: todas**: se ven todas las recetas mientras esté prendido,
    pero no se aprenden.

## 5. Qué se guarda

- **Nada de esto se guarda como trampa permanente**: los interruptores de
  §4 viven en memoria y se apagan al cerrar el juego.
- Solo quedan los **objetos que te diste** y las **criaturas domadas** con
  el panel, igual que si los hubieras conseguido jugando.

## 6. Sello «DEV»

- Mientras el panel está abierto o algún interruptor está prendido, aparece
  un sello chico **«DEV»** a la izquierda del contador de FPS.

## 7. Pruebas

- `DevToolsTest.cs` comprueba:
  - que el ajuste viene apagado y que el invitado no tiene acceso;
  - que cada objeto cae en una sola categoría y que el buscador funciona;
  - que el clic da 1 y Mayús+clic el montón;
  - que sin daño, volar libre y recetas se prenden y se apagan sin dejar
    nada.
- Fotos: `--foto-dev <carpeta>` (con `--prueba`). Saca las tres pestañas
  del panel y la pantalla de mundos.

## 8. Pruebas en pantalla (2026-12-30)

`tools/jugar.sh` abre la prueba en el **monitor 2** (`WL_MONITOR=0` para el
principal). El juego instalado abre en el principal. Fotos nuevas:
`WL_DISTANCIA=shortest` fija la distancia de dibujado (`short`, `medium`, `long`).
`--foto-recoger <carpeta>` recoge tres piedras y anota si se fueron.
