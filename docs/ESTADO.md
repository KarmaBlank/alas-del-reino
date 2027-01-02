# Dónde quedamos

Última actualización: 2027-01-01. El plan completo está en
[specs/migracion_godot.md](specs/migracion_godot.md).

**La v0.31.0 está publicada (2027-01-01)** en las releases de GitHub; quien tiene
la v0.17.0 o posterior se actualiza desde el juego. El código de Godot
está en la rama `godot` de ese mismo repo; `main` sigue siendo el de Flutter.

## Hacia dónde va

El diseño entero quedó aprobado el 2026-12-31: `specs/vision.md` manda sobre los demás.
Hecho: razas y pueblos que se ven distintos (`aldeas_y_liga.md` §18 y §19). Arcos y
flechas (`combate_v3.md` §4.1). Guaridas con su bestia (`mazmorras_v2.md` §12). El pueblo vivo (`vida_y_economia.md` §13). Sigue: **prueba chica del agua que choca y se derrama** (`water.md` §26, solo si se quedan los 144 FPS), **monedas y restaurante**, caravanas y ecosistema,
amenaza y reinos, mar, cielo, forja y hechizos, mañas y dones.

## La v0.31.0 (2027-01-01)

| Qué | Spec |
|---|---|
| Una sola clase de nube, todas en el planeta | `clouds.md` §19 |
| Entradas de cueva que se ven (mundos de terreno 5) | `cuevas_v2.md` §15.11 |
| Barrancos de roca | `cuevas_v2.md` §4.2 |
| Titanes que no atraviesan montañas | `colosales.md` §12.3.1 |
| Mirar atrás montado, cámara al llamar en el aire | `primera_persona_v2.md` §6, `criaturas.md` §7.3.3 |
| Animales junto a paredes | `fauna_por_planeta.md` §8.12 |

Sin comprobar: GTX 1060, dos copias en línea y los 144 FPS con la PC libre.

## La v0.30.0 (2027-01-01)

| Qué | Spec |
|---|---|
| Cordilleras por todo el mundo en los mundos nuevos (terreno 5) | `worldgen.md` §24 |
| Los animales junto a un hoyo ya no frenan el juego | `rendimiento.md` §12.4 |

Las cascadas naturales son una cortina dibujada, no agua del juego: va con la prueba chica del agua.
Sin comprobar: GTX 1060, dos copias en línea en un mundo con cordilleras.

## La v0.29.5 (2027-01-01)

| Qué | Spec |
|---|---|
| Sobre el titán: tu criatura va con él, la vista no salta | `colosales.md` §12.6.11 |
| La mano se ubica desde los ojos y no tiembla | `primera_persona.md` §12.3 |
| Todas las nubes, los mismos tonos y masas | `clouds.md` §18.1 |

Sin comprobar: GTX 1060.

## La v0.29.4 (2027-01-01)

| Qué | Spec |
|---|---|
| Huertas de vecinos iguales a las del jugador, en aldeas y titán | `granja.md` §4.8 |
| Regla general: lo del mundo es lo mismo que puede crear el jugador | `vision.md` §3 |
| Llamar en el aire a una criatura que vuela; un titán encima no estorba | `criaturas.md` §7.1.1 |
| Las nubes de cerca y las torres, de la misma familia | `clouds.md` §18 |
| Luz pareja de noche | `lighting.md`, «Noche como BotW» |

Falta pasar por la regla general: carpas, secaderos, fogata y faroles del pueblo del titán son
solo un adorno. Sin comprobar: la huerta entre dos copias en línea, GTX 1060.

## La v0.29.3 (2027-01-01)

| Qué | Spec |
|---|---|
| Cúmulos gigantes en el horizonte | `clouds.md` §18 |
| El ciervo de musgo, primera criatura nacida de su lugar | `criaturas.md` §21 |

Sin comprobar: ocho ciervos cerca, GTX 1060, dos copias en línea.

## La v0.29.2 (2027-01-01)

| Qué | Spec |
|---|---|
| La torre de tormenta, con los bollos pintados; nubes sin granos y más baratas | `clouds.md` §16.12 |
| Paredes de roca por píxel y columnas quebradas (terreno 4, protocolo 8) | `worldgen.md` §23 |
| Entrar a un mundo nuevo con lo cercano ya armado | `rendimiento.md` §12.2 |
| Al abrir: el mundo, las notas del parche y después las opciones | `menu_principal.md` §1 |

Sin comprobar: GTX 1060, dos copias en línea y los 144 FPS con la PC libre.

## La v0.29.1 (2027-01-01)

Lo que el dueño encontró jugando la 0.29.0. Una prueba por queja: `Quejas0291Test`.

| Qué | Spec |
|---|---|
| Mundos nuevos: se empieza viendo una montaña grande y una cueva (terreno 3) | `worldgen.md` §22.7 |
| Nubes sin granos, tormenta sin cortes, cielo abierto en la montaña | `clouds.md` §17 |
| Del día a la noche, de a poco | `lighting.md` «Del día a la noche» |
| Manchas de viento más anchas; hojas y olas sin saltos | `clima.md` §11.8.3, `scenery_v2.md` §26.6, `water.md` §25 |
| El brazo no se estira; nadar y volar en 1.ª persona | `primera_persona.md` §3.5 |
| E le da de comer, clic te lo comes; el gancho agarra todo el cuerpo | `criaturas.md` §17.10.11 |
| Quieta sobre el titán; pisadas y llamada | `colosales.md` §12.6.10, `audio.md` §13.6 |
| Casas a las que se entra; rocas que no pierden el choque | `aldeas_y_liga.md` §16.10, `recursos.md` §5.25 |
| Casi nada avisa; investigar no regala cosas | `ui.md` §12.7, `codice_v2.md` §2 |
| El pasto llega hasta la boca de las cuevas | `grass_v2.md` (final) |
| Cerca de cuevas, de 130 a 209 FPS | `rendimiento.md` §12.1 |
| Partida en línea: todos con la misma versión (protocolo 7) | `CoopSession.WireVersion` |

Sin comprobar: nadie escuchó las pisadas nuevas (solo pruebas de sonido), GTX 1060, dos copias en línea.

## La v0.29.0 (2027-01-01)

| Qué | Spec |
|---|---|
| Cada vecino con su oficio, su puesto, su herramienta y su día | `vida_y_economia.md` §13.3 |
| Almacén del pueblo con lo que hay de verdad; falta y sobra, y la gente cambia de oficio | §13.1 |
| Lo que piden es lo que falta; ayudar se nota (la fragua se enciende) | §13.4 |
| Ofertas del comerciante según lo que falta o sobra; cuentan lo que pasó | §13.4 |
| Hablar con alguien es una escena, y comerciar tiene su pantalla | `ui.md` §12.6 |
| Menos mensajes: dibujos en vez de texto | `ui.md` §12.5 |
| La gente camina parejo (hora exacta por cuadro) y se le habla mirándola a la cara | `WorldGame.HourNow`, `TalkMenu.Aimed` |
| Partida en línea: versión 6 | `coop.md` |

Sin probar: dos jugadores en el mismo pueblo (solo con pruebas), la charla con mando de verdad y sobre un titán, GTX 1060.

## La v0.28.0 (2027-01-01)

| Qué | Spec |
|---|---|
| Guaridas: rastro, cámara, bestia brava o herida, botín, el pueblo lo cuenta | `mazmorras_v2.md` §12 |
| Cómo se doma, en tres imágenes; qué come cada una, a la vista | `criaturas.md` §17.10.1 y §17.10.10 |
| Las de cuerpo largo ya no se quedan sin atacar | `combate_v3.md` §7.3 |
| La roca para criaturas sale de una rejilla (`RockMemo`) | `mazmorras_v2.md` §12.5 |

Falta: la guarida con dos copias del juego.

## La v0.27.1 (2026-12-31)

| Qué | Spec |
|---|---|
| Mundos nuevos para todos, una vez; los de antes quedan en `mundos_viejos` | `mundos.md` §9 |

## La v0.27.0 (2026-12-31)

| Qué | Spec |
|---|---|
| Arco corto y largo; flecha pesada, de fuego y silbadora, con R | `combate_v3.md` §4.1 |
| Acorazados: de frente rebota lo flojo | `combate_v3.md` §7 |
| Medido qué frena; los tirones de 145 ms eran de la herramienta | `rendimiento.md` §12 |

## La v0.26.0 (2026-12-31)

Solo en mundos nuevos: cada mundo guarda el terreno con que nació.

| Qué | Spec |
|---|---|
| Montañas grandes con surcos de erosión y columnas de roca | `worldgen.md` §22.2 |
| Surcos en las montañas de siempre, y ríos que no las aplastan | `worldgen.md` §22.1 y §22.3 |
| Hoyas con cascada y repisa en espiral | `worldgen.md` §22.4 |
| Protocolo de coop 4: el anfitrión manda su terreno | `worldgen.md` §22.5 |

## La v0.25.0 (2026-12-31)

| Qué | Spec |
|---|---|
| Espada a tu medida en el yunque: largo, ancho, curva, mango, guarda, forro y material | `forja_y_hechizos.md` §2.5 |
| Hojas livianas: otros golpes y parry en cadena | `combate_v3.md` §5.1 |
| Cuatro formas de escudo | `forja_y_hechizos.md` §2.6 |
| La Barrera del mago, desde el principio, cubre a los suyos | `forja_y_hechizos.md` §2.7 |
| Textos en pantalla más cortos y comunes | `ui.md` §15 |

## La v0.24.1 (2026-12-31)

| Qué | Spec |
|---|---|
| El reflejo del agua cuesta la tercera parte: ciudad a ~142 FPS, lago a 168 | `rendimiento.md` §11 |
| Las calles van a ras del suelo y sin pasto encima | `aldeas_y_liga.md` §19.6 |
| Borradores: montañas con erosión y columnas gigantes; la capital de una raza | `worldgen.md` §22, `aldeas_y_liga.md` §20 |

## La v0.24.0 (2026-12-31)

| Qué | Spec |
|---|---|
| Cada raza con su cuerpo, animado en la placa | `aldeas_y_liga.md` §18 |
| Mercado, salón, casa del sabio y torre de cada raza; casas de su material | `aldeas_y_liga.md` §19 |
| Materiales con relieve, rincones con sombra y ropa con pliegues | `aldeas_y_liga.md` §19.7 |
| El claro del lomo de cada titán, vivo | `colosales.md` §10.5 |

## La v0.23.0 (2026-12-31)

| Qué | Spec |
|---|---|
| Las criaturas atacan con ritmo, en cadena, y se turnan en grupo | `combate_v3.md` §7.3 |
| El rayo corre por el agua; números con el color del elemento | `combate_v3.md` §6.1 y §7.2 |
| Efectos de pelea hechos de luz; el arma se ve nadando | `combate_v3.md` §7.4 |
| La espada sola es la del parry; el escudo, para aguantar | `combate.md` §17.2 |
| Criaturas sin nivel ni experiencia: la fuerza está en el cuerpo | `criaturas.md` §17.5, `companeras_v2.md` |
| Los animales comen solos; líneas que explican el corral | `granja.md` §7.1 y §7.2 |
| Estaciones: para qué sirven, quién las atiende | `construccion.md` §5.2.1, `estaciones.md` §4.2 |
| Cavar más rápido en el procesador | `cuevas_v2.md` §15.10 |

## La v0.22.0 (2026-12-31)

Pedido del dueño (2026-12-31): revisar que todas las mecánicas funcionen de verdad.

| Qué | Spec |
|---|---|
| Cuevitas que se abren en cavernas enormes; de todas se sale caminando | `cuevas_v2.md` §15 |
| El lago de una cueva es la misma agua: aspecto, espejo y físicas (nadar, bucear) | `water.md` §20 |
| Hoyos angostos o desparejos: el cuerpo ya no queda colgado ni atravesado | `picar.md` §6.2 |
| Sin pasos 1, 2, 3 ni avisos arriba: tutorial mínimo; los aldeanos aconsejan | `guia.md` |

Las cuevas cambian de lugar en los mundos que ya existen; lo construido se queda.

De un hoyo hondo se sale poniendo material bajo los pies al saltar; trepar se quitó
(`picar.md` §6.3).

## La v0.20.1 (2026-12-30)

Lo que el dueño encontró jugando la 0.20.0. Cada punto en su spec:

| Qué | Spec |
|---|---|
| Lo que recoges desaparece: los ids de 62 bits perdían los últimos al aplicar un cambio | `recursos.md` §5.22 |
| La piedra partida ya no deja su choque | `recursos.md` §5.23 |
| Monturas en 1.ª persona (F3 cambia), ojos más altos, mano quieta, picada mirando abajo | `primera_persona.md` §3.4, `mount.md` §23 |
| Todas las aladas vuelan; jinete sobre el lomo | `criaturas.md` §20.11 y §7.3.12 |
| Q gancho, Z habilidad de la criatura; solo se avisa la receta nueva | `ui.md` §12.2 y §12.3 |
| Lluvia, viento y truenos suenan; más música y menos silencio; música y titanes lejanos en el menú | `audio.md` §12.2, §13.5 y §14 |
| Mar con otra capa de olas y tormenta oscura | `water.md` §24 |
| Viento visible en el prado y trazos blancos | `clima.md` §11.8.1, `clouds.md` §9.1.1 |
| Nubes sin granos y con huecos por dentro | `clouds.md` §16.10 y §16.11 |
| Hierba hasta más lejos y opción de densidad | `grass_v2.md` |
| Copas de hojas puntudas | `vegetacion_matematica.md` §3.19 |
| Comer se ve; herramientas de su metal | `primera_persona.md` §13, `recursos.md` §5.24 |
| Titanes sin huecos, sin trabas y sin temblor | `colosales.md` §12.6.8 |
| Cortar un arbusto se siente: vaivén, hojas y sonido | `recursos.md` §5.7.2 |
| Sin reglas de apoyo: se pone y se quita donde sea; no hay fantasma naranja | `construccion_v3.md` §4 |
| Al construir, a un costado lo que pide la pieza; sin grilla, las paredes giran de a 15° | `construccion_v3.md` §3 y §7.1 |
| Mesas: un clic muestra qué es; se encarga con «Pedir» | `estaciones.md` §4 |
| Gotas de lluvia finas | `clima.md` §10.3 |
| Animales que rodean las rocas | `fauna_por_planeta.md` §8.10 |

**Sigue, para la v0.21.0** (pedido del dueño, 2026-12-30):

- **Hecho**: el pasto y las flores ya no atraviesan los pisos (`grass_v2.md`, «Bajo los pisos»).
- Con la grilla, tras borrar piezas, la nueva a veces salía más arriba y en rojo
  («como que sigue algo ahí»). El rojo era la regla de apoyo, quitada; en las
  pruebas el lugar borrado queda libre. Falta que el dueño lo confirme jugando.
- **Hecho**: la criatura muestra con el cuerpo cómo se la doma; dar de comer se ve; al
  unirse no tiembla ni desaparece (`criaturas.md` §17.10.7 a §17.10.9).
- **Hecho**: lo puesto y tus criaturas en la mochila, con arrastrar y Ctrl+clic, y un
  apartado con su nivel (`inventario.md` §2.3 y §2.4).
- **Hecho**: tu criatura pelea sola y una tecla le da órdenes (`combate.md` §7.3); el
  nivel sube todo solo (sin puntos) y su equipo cuenta en la pelea.
- **Hecho**: lo que te dan, en grande y al medio (`ui.md` §12.4).
- **Hecho**: cambiar teclas (`ui.md` §13.10).
- **Hecho**: distancia de dibujado de ocho pasos con neblina y hierba que ralea, y
  reflejos en niveles (`opciones_graficas.md` §2.1 y §2.2). Falta medirlo en una
  GTX 1060: iba a 30–40 FPS y la meta es 60.

`cuevas_v3.md` queda sin uso: la reemplaza `cuevas_v2.md` §15.

## La v0.20.0 (2026-12-30)

El dueño aprobó todo lo que quedaba pendiente. Va hecho:

| Qué | Spec |
|---|---|
| Colores como en Flutter; referencia fija: *El castillo vagabundo* | `iluminacion.md` §8 |
| Fuera las carreras, las teclas de prueba y los textos viejos; F1 abre lo que estás haciendo | `textos_viejos.md`, `guia.md` §4 |
| La sombra ya no desaparece según hacia dónde miras | `lighting.md` |
| Primera persona con cuerpo: pecho, piernas y pies al mirar abajo, y brazos que salen de los hombros | `primera_persona_v2.md` |
| El invitado tiene su mochila, equipo y criaturas por cada mundo de un amigo. Falta verlo entre dos copias | `coop.md` §9.2 |
| Se monta toda criatura de 1,1 o más con dónde sentarse: unas 44 por mundo. Falta verlas montadas | `criaturas.md` §19.4 |
| Domar es apoyar la mano y la criatura se queda a tu lado; V la despide y la llama, y va y viene con su cuerpo. Falta verlo | `criaturas.md` §7.1.1 y §17.3 |
| Nubes como humo; cada nube usa el clima de su lugar y la tormenta se ve venir | `clouds.md` §15, `clima.md` |
| Animales: pies que no resbalan, uniones, manadas, beber y acechar | `fauna_por_planeta.md` §8.6, `criaturas.md` |
| Domar con la mano, despedir y llamar con su cuerpo; monturas según el cuerpo | `criaturas.md` §7.1.1, §17.3 y §19.4 |
| El inventario del invitado es de cada mundo | `coop.md` §9.2 |
| Opciones gráficas avanzadas y «Buscar lo mejor para esta PC» | `opciones_graficas.md` |
| Color y ánimo comparados con *El castillo vagabundo*: tierra en el bosque, cielo más azul, atardecer con contraste, tormenta oscura | `iluminacion.md` §10 |
| Los charcos se ven (no se dibujaba ninguno) y reflejan el cielo y las luces | `clima.md` §10.6 |
| Nubes estilo Ghibli (`clouds.md` §16) | Puestas; cuestan lo mismo que las anteriores (`WL_NUBES=humo` para comparar) |
| Música que se compone sola (`audio.md` §12) | Hecha y aprobada; explicada en `docs/musica.md` |
| Doma, monturas y llamar | Recorridas en juego (`--foto-doma`, `--foto-monturas`): bien. Anillos del agua más suaves, Códice sin nada encima |
| Criaturas y animales de una sola piel, con cara serena y ojos de espíritu; los chicos, más grandes | `criaturas.md` §4.6.1 a §4.6.3, `fauna_por_planeta.md` §8.7 |
| Titanes ancestrales, cada especie con su silueta | `colosales.md` §12.6.7 |
| Voz de los titanes: pisadas, llamadas y eco de valle | `audio.md` §13 |
| Personaje nuevo | `personaje.md` |
| Árboles con hojas de cerca y sauce de varas | `vegetacion_matematica.md` §3.18 |
| Meta del dueño: 144 FPS en Alta a 1080p en su PC | `rendimiento.md` §10.23 |

Sigue: **cuevas naturales** (`cuevas_v3.md`): están programadas detrás de
`ALAS_CUEVAS_V3=1` y en Godot cargan y corren, pero falta mirarlas con luz,
mejorar las bocas y decidir si reemplazan a las de hoy. Con ellas va la prueba
chica de vóxeles en la placa.

## La v0.19.0 (2026-12-30)

Primera versión que cambia el juego desde la migración, todo pedido del dueño.
Cada punto está en su spec:

| Qué | Spec |
|---|---|
| Menú principal con un mundo de fondo | `menu_principal.md` |
| Equipo: lo tuyo y lo de tus criaturas; V llama a la equipada (sin rueda ni tecla G) | `ui.md` §13.7.1, `criaturas.md` §7.4 |
| Mochila y crafteo con ventanitas; menos avisos | `inventario.md` §1.1 y §2.2, `ui.md` §12.1 y §14 |
| Paleta del pasto, hondura y manchas de viento | `iluminacion.md` §8, `grass_v2.md`, `clima.md` §11.8 |
| Espuma y olas de orilla; rizado sin cuadrícula en los lagos | `water.md` §23 |
| Roca gris a la sombra sin azul marino | `iluminacion.md` §9 |
| El mundo nuevo no empieza dentro del armero | `tutorial_combate.md` §2 |
| Rayos de sol y sombras quietas | `lighting.md` |
| El tronco que cae es el del árbol; flechas clavadas | `recursos.md` §5.11.7, `combate.md` §18.30.1 |
| Picar, trepar y no ver a través de la roca | `picar.md` §6.1 y §7.1 |
| Titanes sin huecos entre sus partes | `colosales.md` §12.6.6 |
| Ícono por fórmula | `iconografia.md` |

Lo que esperaba al dueño ya está aprobado; sigue arriba. Queda de
`despues_de_migrar.md` (animales, captura, monturas, nubes y clima).


## Etapas

| # | Etapa | Estado |
|---|---|---|
| 1 | Traductor de Dart a C# y pruebas de reglas | Hecha. Todo compila y la suite pasa |
| 2 | Caminar por el planeta: terreno, cielo, cámara, viajero | Hecha |
| 3 | Todo lo visual | Hecha. Comparado foto a foto con el de Flutter: mar, bosque, aldeas, mazmorra, cintas, fauna, cuevas |
| 4 | Todo lo jugable | Hecha: es el mismo código, traducido, con las mismas pruebas |
| 5 | Interfaz, sonido, mandos | Hecha |
| 6 | Coop, partidas viejas, instalador, actualizador | WebRTC propio (`nativo/webrtc`), instalador con `tools/exportar.sh X.Y.Z` |
| 7 | Comparación completa y cambio de juego | Ver «Medidas» |

## Medidas

RTX 5070, 1264×681, calidad alta, sin VSync (2026-12-30):

| Lugar | Un cuadro | CPU | GPU |
|---|---|---|---|
| Mar | 3,3–3,9 ms | | |
| Pradera (exe exportado, 1280×720) | 6,4 ms | 4,8 ms | 3,3 ms |
| Bosque | 5,9–7,4 ms | 3,1–3,7 ms | ~3,7 ms |
| Mazmorra | 7,9 ms | 5,6 ms | |
| Cintas | 8,0 ms | 5,4 ms | 4,8 ms |

Manda la CPU: media y baja dan casi lo mismo que alta. Cargar un mundo tarda
11–13 s. **Falta medir en una GTX 1060**, que es la meta.

Probado con el exe exportado: online por internet como invitado y como
anfitrión; las partidas de la v0.17.0 abren sin perder nada; actualización
silenciosa encima de la v0.17.0 (11 s, abre sola); sonido grabado; cerrar con
la X; teclado, mouse, menús, buscador y mando con entradas simuladas
(`WL_TECLAS`). Sin probar: un mando físico y el teclado real a través de
Windows (las entradas simuladas entran justo después de esas llamadas).

## Probar sin manos

`tools/jugar.sh` abre el juego en el monitor 2, en silencio. Variables:

- `WL_EXE=dist/juego/alas_del_reino.exe`: el exportado en vez del proyecto.
- `WL_FOTOS="24=a.png;30=b.png"`: fotos a esos segundos; la última cierra.
  Guardar una foto traba un cuadro ~140 ms: no es un tirón del juego.
- `WL_TECLAS="20=clic:0.1;24=W:4;30=toca640,300:0.1;33=escribe:hola;`
  `36=eje1,-1:3;40=boton0:0.1"`: teclas, clics, texto y mando. Ver `Sonda.cs`.
- `WL_SONIDO=archivo`: graba lo que sonaría.

La salida dice «tirón» si un cuadro pasa de 40 ms.

Las clases escritas a mano que definen `Equals` tienen que definir también
`==`: el código traducido compara con `==`, como en Dart. Sin eso, las teclas
de un toque (M, J…) no hacían nada.

Abierto: con `ALAS_CUEVAS_V3=1` (cuevas experimentales, apagadas en el juego)
el motor avisa «Uniforms were never supplied for set (3)» al bajar volando.

Pruebas (v0.18.0): 4188 bien, 8 mal, 4 saltadas. De las 8, cinco son límites
de tiempo con 8 en paralelo; a solas quedan dos por poco (armar la red de
cuevas 36 ms de 30; geología 3,13 µs de 3). Dos buscan la versión en la carpeta
de Flutter y una es algo que solo existe en Dart (mandar entre isolates).

## Aprovechar Godot

El dueño, 2026-12-30: con un motor hecho para videojuegos «aquí podemos
utilizar todas las técnicas», y el juego «no debería de ser muy demandante ni
de CPU ni de GPU». Primero queda igual al de Flutter; después se acelera, un
cambio a la vez, medido y sin que cambie cómo se ve:

- Que la GPU elija qué pasto y árboles dibujar (hoy lo hace la CPU).
- Mallas más simples a lo lejos, siempre con fundido.
- Que Godot descarte lo que tapan los cerros.
- Repartir más trabajo entre los núcleos.

## Qué hay que saber del juego de Flutter

- La fuente que lee el traductor es `../wl-obra` (rama `obra-v3`, commit
  `6ccb7e2a`): la v0.17.0 publicada más el arreglo de los animales que
  flotaban.
- Los arreglos de la doma (sala, corazones, aguantar) y de quedarse trabado en
  un hoyo salen de la rama `doma-online` (`../wl-doma`, commit `a43a0a9c`), que
  parte de ese mismo commit. Ya están aquí y probados en el juego. Quien vuelva a
  traducir esos archivos tiene que leerlos de ahí.

## Pendientes que vienen de Flutter

Aprobado y pospuesto: vaciar un lago hacia una cueva.

Esperan respuesta del dueño: simplificar el inventario; teletransportes y
marcos de viaje para objetos; que el fuego levante aire y el hielo congele el
agua; pesca con propósito; niveles de progreso y peligro; titán como base
móvil; segunda fase de la doma ganada.

## Riesgos anotados

- En Dart, `sublistView` y `.buffer` comparten memoria; aquí hay sitios donde
  se copia (51 usos por revisar).
- Los isolates de Dart no comparten nada; aquí son hilos y comparten lo
  estático. Las cachés que cada hilo necesita propias están en
  `tools/por_hilo.txt`; un choque entre hilos se arregla ahí.
- `Object.hash` no da los mismos números que en Dart.
- La vista del motor viejo es zurda: la cámara de Godot va con la base
  espejada, y con eso cambia qué cara del triángulo es la de afuera.

`historial/` guarda el tablero y las medidas viejas de Flutter.

## Pedidos para después de migrar

Movimiento de criaturas, nubes como humo y clima que se ve venir: en
`docs/specs/despues_de_migrar.md`.
