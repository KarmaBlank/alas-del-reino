# Estudio de la UI de Worldloom

Fecha: 2026-12-06. Pedido del dueño: «Haz un estudio de la UI, así como
se hizo con Ecos del Tiempo […] revisen Reddit, interfaces gráficas
minimalistas para juegos tipo chill, survival, taming de monstruos».

Qué hay en este documento:

1. por qué se hace (lo que pasó al probar);
2. cómo lo hizo Ecos del Tiempo y qué tomamos;
3. lo que dicen la web y Reddit, con fuentes;
4. el inventario de la UI actual, pieza por pieza;
5. los problemas encontrados;
6. las decisiones que salen de todo esto.

Salen dos documentos: el sistema de diseño
([`sistema_ui.md`](sistema_ui.md)) y el spec
([`../specs/ui.md`](../specs/ui.md)). La muestra visual está en
[`preview/sistema_ui.html`](preview/sistema_ui.html).

---

## 1. Por qué

El dueño probó el juego el 2026-12-06 y se quejó de tres cosas:

- avisos que tapaban la pantalla;
- no sabía los controles;
- no sabía qué hacer.

Ya se agregaron la guía (tarjeta «Primeros pasos» y panel F1,
`guia.md`) y los avisos de botín (`recursos.md` §8.2). Pero cada pieza
nació en una fase distinta y con su propio estilo. Hoy conviven **cuatro
lenguajes visuales** (§4.2) y algunas piezas se pisan en pantalla (§5).

## 2. Cómo lo hizo Ecos del Tiempo

Ecos del Tiempo (`../echos-del-tiempo`, solo lectura) tiene:

- `docs/specs/design_system.md`: principios, escalas (`DsSpace`,
  `DsText`), roles de color, estados, catálogo de componentes `Ds*` y la
  migración pantalla por pantalla.
- `docs/preview/ui_visual_rules.md`: 16 reglas medibles (tamaño de
  texto, contraste, espacio en pantalla, legibilidad), cada una con su
  test.
- `docs/preview/*.html`: maquetas para que el dueño las vea.
- `docs/design/*.png`: capturas de la galería de componentes.

Lo que tomamos:

- **Principio 0, minimalista**: una línea por dato; la información
  aparece cuando cambia algo; separar por espacio y color, no por
  cajas; íconos con etiqueta.
- **Escalas con nombre** y ningún número suelto.
- **Un componente por problema**: si dos pantallas necesitan lo mismo,
  usan la misma pieza.
- **Reglas medibles** con números (tamaño mínimo, contraste,
  presupuesto de pantalla).
- **Migración por piezas**, sin cambiar reglas del juego, con la spec
  al día.

Lo que **no** tomamos, porque Worldloom es otro juego:

- La estética pixel y cuadrada (radio 0) de Ecos. Aquí todo es papel,
  acuarela y esquinas suaves.
- Los paneles oscuros azules. Aquí el papel es claro y cálido
  (`recursos.md` §8.1 ya lo decía).
- Las bandas fijas alrededor del mapa. Aquí el mundo ocupa toda la
  pantalla y la UI flota encima solo cuando hace falta.

## 3. Lo que dice la web

Informe completo (unas 150 líneas, cada hallazgo con enlace):
`investigacion_ui_web.md` en la carpeta de notas de la sesión. Aquí va
lo que usamos, en palabras nuestras.

Nota sobre las fuentes: Reddit casi no aparece directo en los
buscadores; lo de r/gamedev llega por espejos o artículos que lo citan.
Mucho es opinión de jugadores (foros, mods, reseñas). Lo normativo son
las guías de Xbox (XAG) y Game Accessibility Guidelines (GAG).

### 3.1 HUD mínimo

- BotW nació con la idea de «solo la UI esencial». Al achicar la UI
  agregaron animación para que lo chico se note
  ([gamedeveloper](https://gamedeveloper.com/art/a-ui-ux-analysis-of-zelda-breath-of-the-wilds)).
- Su modo «Pro HUD» deja solo los corazones. Conviene ofrecer niveles
  **Completo / Mínimo / Nada**
  ([Shacknews](https://shacknews.com/article/98914/zelda-breath-of-the-wild-hud-pro-mode-gives-you-a-sparse-ui)).
- Journey no tiene HUD: la energía de vuelo está en la bufanda. Para
  nosotros: la estamina del ave, en el ave
  ([Wikipedia](https://en.wikipedia.org/wiki/Journey_(2012_video_game))).
- Sky oculta la UI hasta que se pide, pero tuvo que rehacer su
  onboarding: minimalismo no es «sin enseñar»
  ([Siliconera](https://siliconera.com/?p=793132)).
- Valheim oculta todo o nada (Ctrl+F3) y la gente pide capas
  ([Steam](https://steamcommunity.com/app/892970/discussions/0/3069747783680669650)).

### 3.2 Avisos de botín

- Juntar repetidos en una tarjeta que sube («+3 → +5 Madera»); los
  mods de Valheim y Minecraft existen porque los avisos llenaban la
  pantalla
  ([Nexus Valheim](https://www.nexusmods.com/valheim/mods/528),
  [PickupCard](https://www.curseforge.com/minecraft/mc-mods/pickupcard)).
- Tope de 4–6 visibles y salida más rápida cuando se acumulan
  ([ItemPickupList](https://thunderstore.io/c/riskofrain2/p/rfaael/ItemPickupList/)).
- **Zona fija que no pise nada**: el mod de Valheim lo cambió justo
  porque se solapaba con el HUD.
- Un sonido suave de recogida sirve cuando no se lee
  ([foro Stardew](https://forums.stardewvalley.net/threads/messages-at-bottom-left-of-screen-on-ipad.12174/latest)).

Nuestro feed (`recursos.md` §8.2) ya junta, topa en 5 y se va solo:
está bien encaminado.

### 3.3 Dónde va cada cosa

- Lo **temporal e importante va cerca de donde mira el jugador**; lo
  persistente en los bordes, grande y con poco texto
  ([GAG](https://gameaccessibilityguidelines.com/avoid-placing-essential-temporary-information-outside-the-players-eye-line/),
  [gamedeveloper](https://gamedeveloper.com/design/perceiving-without-looking-designing-huds-for-peripheral-vision)).
- Lo fijo en una esquina se termina ignorando
  ([gamedeveloper](https://gamedeveloper.com/design/my-personal-crusade-against-mini-maps-and-other-corner-based-hud-elements-in-immersive-games-)).
- De ahí salen **tres canales**: botín (lateral, chico, efímero),
  progreso (arriba al centro, uno a la vez) y crítico (cerca de la mira).

### 3.4 Avisos de interacción

- La tecla también es texto: mínimo 18 px a 1080p y escala con el resto
  ([XAG 101](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/101)).
- Sobre fondos claros (cielo, nubes) hace falta panel o contorno.
- **Un solo aviso a la vez**, sobre lo que se mira (ya lo hace
  `InteractPicker`, `recursos.md` §5.1).

### 3.5 Inventario, rueda y menús

- La peor queja de TotK es una lista lineal infinita (Fusionar)
  ([Digital Trends](https://www.digitaltrends.com/gaming/3-zelda-tears-of-the-kingdom-nitpicks/)).
- Valheim: inventario estrecho y quisquilloso; para un juego chill, ser
  generoso ([Kotaku](https://kotaku.com/1846349051)).
- Rueda radial: muy buena con mando, criticada con mouse. Ofrecer rueda
  + números + rueda del mouse a la vez; en coop no se pausa
  ([uxdesign.cc](https://uxdesign.cc/the-evolution-of-accessibility-weapons-wheel-f8fed0fed78e),
  [PC Gamer](https://pcgamer.com/which-is-better-switching-weapons-with-number-keys-or-the-scroll-wheel)).
- La UI de Palworld se siente de plantilla y abarrotada; una estética
  propia es ventaja ([PC Gamer](https://pcgamer.com/palworld-could-be-a-delight-if-it-wasnt-so-invested-in-being-awful)).
- Monster Hunter: íconos sin etiqueta = barrera para nuevos
  ([PC Gamer](https://pcgamer.com/games/action/monster-hunter-wilds-true-difficulty-isnt-the-battles-its-navigating-the-horrible-menus)).

### 3.6 Códice de 151

- Siluetas con «???» para lo no visto
  ([Dicefolk](https://dicefolk.wiki.gg/wiki/Compendium)).
- Entradas que se completan por etapas, como Terraria
  ([wiki](https://terraria.wiki.gg/wiki/Beastiary)).
- Lo que le falta al Paldeck: búsqueda, progreso visible en la lista y
  dónde vive cada una
  ([Comicbook](https://comicbook.com/gaming/news/palworld-pals-feature-reddit)).

### 3.7 Mapa

- Brújula o guía en el mundo antes que minimapa; mapa completo a mano
  ([Galaxus](https://www.galaxus.ch/en/page/the-minimap-has-got-to-go-30543)).
- En coop, marcas por apuntar y pulsar, pegadas al borde con flecha
  ([GamesRadar](https://gamesradar.com/the-apex-legends-ping-system-is-a-brilliant-solution-to-the-horror-of-playing-with-strangers-online)).

### 3.8 Tipografía y accesibilidad

- XAG 101: **18 px mínimo en PC a 1080p** (26 px jugando desde el sofá
  con mando), escalable al 200 %, al menos una fuente sin serifa,
  máximo 80 letras por línea.
- Contraste 4,5:1 para texto normal y 3:1 para grande
  ([XAG 102](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102)).
- Cassette Beasts se critica por texto chico y sin opciones
  ([Family Gaming DB](https://www.familygamingdatabase.com/accessibility/Cassette+Beasts)).
- Nada solo por color
  ([GAG](https://gameaccessibilityguidelines.com/ensure-no-essential-information-is-conveyed-by-a-fixed-colour-alone/));
  remapeo de acciones; daltonismo como Grounded
  ([Grounded](https://grounded.obsidian.net/news/grounded/accessibility-features)).

### 3.9 Enseñar sin muros de texto

- «Justo a tiempo»: enseñar cuando se usa algo por primera vez
  ([Roblox](https://create.roblox.com/docs/production/game-design/onboarding-techniques)).
- Un paso a la vez, unas 2 líneas, que se marque solo si ya lo
  hiciste, y un lugar para volver a consultarlo
  ([r/gamedev, espejo](https://redlib.hbubli.cc/r/gamedev/comments/1fex2yy/what_do_you_hate_about_game_tutorials),
  [GDevelop](https://gdevelop.io/blog/improve-game-tutorials)).
- Un solo objetivo visible, como BotW.

Nuestra guía (`guia.md`) ya cumple casi todo: un paso, avanza sola, F1
para volver a ver los controles. Le falta mostrar las teclas como
teclas (§5).

### 3.10 Lo que más se repite

1. Solo lo esencial; lo demás aparece cuando hace falta.
2. HUD por niveles (Completo / Mínimo / Nada).
3. Botín agrupado, con tope y efímero, en una zona fija.
4. Lo temporal importante, cerca de la mira; lo persistente, en bordes.
5. Texto ≥ 18 px a 1080p, escalable, con panel sobre el mundo.
6. Enseñar en contexto, un paso a la vez, con forma de reconsultar.
7. Un objetivo y guía en el mundo antes que marcadores.
8. Brújula antes que minimapa.
9. Nunca solo color; íconos con etiqueta; remapeo.
10. Listas grandes con búsqueda, filtros y progreso.

### 3.11 Juegos de referencia

| Juego | Tomar | Evitar |
|---|---|---|
| Breath of the Wild | UI esencial, Pro HUD, un objetivo, hitos | Muchos pasos repetidos |
| Tears of the Kingdom | Interacción directa con el mundo | Listas lineales infinitas |
| Journey | Recurso de vuelo en el cuerpo (bufanda) | — |
| Sky | UI oculta hasta que se pide | Creer que no hace falta enseñar |
| Alba | Registro de especies diegético (foto) | — |
| Stardew Valley | Sonido de recogida; nada se pierde | Avisos que tapan lo crítico |
| Valheim | Ocultar HUD | Todo o nada; avisos que se solapan |
| Grounded | Accesibilidad completa | — |
| Palworld | La escala del bestiario | Plantilla abarrotada; Paldeck sin búsqueda |
| Legends Arceus | Tareas por especie; equipo compacto en una esquina | Tareas repetitivas |
| Cassette Beasts | Estilo propio | Texto chico |
| Monster Hunter | — | Íconos sin etiqueta |

---

## 4. Inventario de la UI actual

Revisado en `lib/features/*/presentation/*` y en el `Stack` de
`world_page.dart` (líneas ~600–960, el 2026-12-06).

### 4.1 Pieza por pieza

Medidas a 1080p. «Papel» = `Notebook.card` (papel crema, tinta marrón).
«Oscuro» = caja negra translúcida con texto blanco.

| Pieza | Archivo | Dónde | Cuándo | Estilo |
|---|---|---|---|---|
| Panel de info (vuelo / planeta) y ajustes | `world_page.dart` `_FlightHud`, `_PlanetHud`, `_CameraSettings` | arriba izquierda, toda la altura | mouse suelto (Esc) | Oscuro (negro 35 %, radio 12), Material por defecto |
| Contador de FPS | `world_page.dart` `_FpsBadge` | arriba derecha | siempre | Oscuro (negro 35 %, radio 8), verde / ámbar / rojo |
| Primeros pasos | `guide/presentation/guide_views.dart` `GuideCard` | arriba derecha, bajo FPS (top 56) | a pie / volando, no construyendo | Oscuro azulado `0xC0141A24`, borde ámbar, 320 px |
| Sala coop | `coop/presentation/coop_panels.dart` `CoopRoomPanel` | arriba derecha (top 56) | mouse suelto | Oscuro (negro 35 %, radio 12) |
| Pantalla de inicio coop | `coop_panels.dart` `CoopStartPanel` | centro | al iniciar | Oscuro (negro 55 %, radio 16) |
| Versión y notas | `update/presentation/update_corner.dart` | abajo derecha | pantalla de inicio | Oscuro (negro 45 %), insignia naranja |
| Controles F1 | `guide_views.dart` `ControlsPanel` | centro, modal | F1 | Oscuro `0xEE141A24`, teclas celestes |
| Barra (8 casillas) | `inventory/presentation/inventory_ui.dart` `HotbarView` | abajo centro (bottom 18) | jugando | Papel; números blancos sobre el mundo sin sombra |
| Aviso bajo la mira | `inventory_ui.dart` `PromptView` | centro, 16 % abajo de la mira | hay objetivo | Papel, texto «E  Recoger…» sin tecla dibujada |
| Avisos cortos | `inventory_ui.dart` `ToastView` | arriba centro (top 64) | eventos | Papel, máx. 4 |
| Avisos de botín | `inventory/presentation/loot_feed_view.dart` | abajo izquierda (left 16, bottom 24) | algo entra a la mochila | Papel, pulso de oro, máx. 5 |
| Inventario + crafteo | `inventory_ui.dart` `InventoryPanel` | centro, modal | Tab | Papel (radio 18) |
| Arco de vida | `world_page.dart` `_HealthArc` | junto a la mira | vida < 100 % | Trazo crema / teja |
| Plumas, faroles, nivel | `loop/presentation/loop_controller.dart` `LoopHudView` | arriba centro (top 120) | al juntar | Texto sobre el mundo |
| Carrera | `race/presentation/race_hud.dart` | arriba centro y centro (cuenta 96 px) | en carrera | Texto con sombra negra; podio oscuro |
| Pesca, caza, buceo | `wildlife/presentation/wild_hud.dart` | centro / mira | pescando, buceando | Pintado a mano con papel y tinta (propio) |
| Construcción | `building/presentation/building_ui.dart` | abajo centro (barra de piezas), pista, hojas | B | Papel |
| Rueda de compañeras | `creatures/presentation/companion_wheel_view.dart` | centro | mantener V | Discos de color sobre negro 28 %, texto blanco |
| Quién está afuera | `companion_wheel_view.dart` `CompanionOutView` | abajo derecha (bottom 176) | hay compañera | Oscuro (negro 40 %, píldora) |
| Aviso de criaturas | `creatures/presentation/codex_view.dart` `CreatureHudView` | abajo centro (bottom 110) | eventos de criaturas | Oscuro (negro 45 %) |
| Códice (J) | `codex_view.dart` `CodexView` | centro, modal | J | Papel propio `0xfff3e6c8` con marco marrón de 6 px |
| Pelea | `combat/presentation/combat_hud.dart` | bordes y centro | en zona de pelea | Oscuro cálido `0x8C1E1A14`, texto crema |
| Aldeas | `villages/presentation/village_view.dart` | centro y abajo | junto a aldeanos | Oscuro cálido `0xE0201A14`, borde dorado |
| Radar coop | `coop/presentation/coop_radar.dart` | abajo derecha (16, 16) | siempre en vuelo | Círculo negro 55 %, puntos de color |
| Aviso de sistema (`_banner`) | `world_page.dart` | arriba centro (top 16) | errores, coop | Oscuro (negro 50 %) |
| Blanco al reaparecer / negro al dormir | `world_page.dart` | pantalla completa | eventos | Fundido |

### 4.2 Cuatro lenguajes visuales

1. **Papel del cuaderno** (`Notebook`): barra, avisos, botín,
   inventario, construcción. Es el que pide `recursos.md` §8.1.
2. **Paneles oscuros fríos** (negro 35–55 % o `0x141A24`, texto
   blanco): guía, F1, FPS, info, coop, actualización, criaturas.
   `recursos.md` §8.1 los prohíbe («nada de paneles oscuros»).
3. **Oscuro cálido** (`0x1E1A14`, crema): pelea y aldeas.
4. **Propios**: Códice (otro papel y otro marrón), pesca (pintado),
   carrera (texto con sombra negra).

### 4.3 Tipografía

- No hay fuente propia: `pubspec.yaml` no declara `fonts` y el tema
  (`app.dart`) usa el de Material. En Windows eso es **Segoe UI** (del
  sistema; no viaja con el juego ni tiene licencia para redistribuir).
- Tamaños sueltos: 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 30 y 96
  px, sin escala con nombre. Muchos están **por debajo de 16** (el
  mínimo de `recursos.md`) y de 18 (XAG): «F1 controles · F2 ocultar»
  a 10 px, «mantén V» a 11, detalles de criaturas a 12.
- Solo el papel escala con la ventana (`uiScale`); la guía, F1, las
  criaturas, la rueda y la pelea usan píxeles fijos.

## 5. Problemas encontrados

1. **Piezas que se pisan**: la tarjeta «Primeros pasos» y la sala coop
   iban las dos en `right: 16, top: 56`; con el mouse suelto se dibujaban
   una encima de la otra. (Arreglado en este cambio, §6.)
2. **Esquina inferior derecha llena**: radar (abajo), compañera afuera
   (bottom 176) y, en inicio, la versión, sin regla de quién va dónde.
3. **Abajo al centro se apilan tres cosas**: barra (bottom 18), aviso de
   criaturas (bottom 110) y la barra de construcción. Un aviso de
   criatura y el de botín pueden llegar juntos.
4. **Arriba al centro compiten** avisos cortos (top 64), plumas (top
   120), carrera y el aviso de sistema (top 16).
5. **Las teclas no parecen teclas**: «E  Recoger piedra» es texto plano;
   en la guía las teclas van mezcladas en una línea larga. El dueño no
   sabía los controles.
6. **Texto chico y sin escala** (§4.3).
7. **Cuatro estilos** (§4.2): el jugador no sabe qué es UI del juego y
   qué es de depuración.
8. **Cosas que aparecen de golpe**: el aviso bajo la mira entraba y salía
   sin fundido (memoria del dueño: «nada aparece de golpe»).
9. **Números de la barra** en blanco sin sombra: se pierden sobre el
   cielo o la nieve.
10. **Íconos sin etiqueta** en la rueda y el radar (solo color).

## 6. Decisiones

- **Un solo lenguaje: el cuaderno de viaje.** Papel cálido, tinta
  marrón, oro de acento y sombras azuladas. Lo oscuro queda solo para
  herramientas de desarrollo (FPS, info de depuración).
- **Zonas fijas** de la pantalla, con dueño cada una
  ([`sistema_ui.md`](sistema_ui.md) §6).
- **Tres canales de aviso**: botín (abajo izquierda), progreso (arriba
  centro, uno a la vez), interacción (bajo la mira, uno a la vez).
- **Teclas como píldoras** (`UiKey`) en todo aviso y en F1.
- **Escala de texto con cuatro roles** (26 / 20 / 18 / 16 a 1080p) y
  escala con la ventana en todas las piezas.
- **Fundidos siempre** con tiempos con nombre.
- **Fuente**: hoy Segoe UI del sistema. Se recomienda **Nunito** (OFL)
  para la UI y **Alegreya** (OFL) para los títulos del Códice, con
  **Atkinson Hyperlegible** (OFL) como opción de lectura. No se
  descargó nada: queda para que el dueño apruebe
  ([`sistema_ui.md`](sistema_ui.md) §3.4).

Hecho en este cambio (código, ver `ui.md` §10):

- tokens y componentes en `lib/core/ui/`;
- `Notebook` y `uiScale` pasan a leer los tokens (mismo aspecto);
- aviso bajo la mira con teclas dibujadas y fundido;
- avisos cortos con franja de color;
- guía y F1 en papel, con teclas;
- aviso de criaturas y «quién está afuera» en papel;
- guía y sala coop en la misma columna (ya no se pisan).
- números de la barra claros y con sombra azulada.
