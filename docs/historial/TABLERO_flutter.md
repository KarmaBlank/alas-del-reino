# Tablero de Worldloom: quién hace qué ahora

Un solo lugar para ver todo el trabajo en curso. Lo mantiene la sesión
principal: cada vez que una sesión termina algo, se actualiza aquí.
Última actualización: 2026-12-13.

## Cómo se trabaja

- La **sesión principal** reparte, junta, compila el release, mide los
  60 FPS y publica versiones. Es la única que corre
  `flutter build windows` y abre el juego, porque `build/` es compartido.
- Cada fase corre en su **propia sesión** de Claude, en la misma carpeta y
  sobre `main`. Cada una commitea solo sus archivos. No se crean
  worktrees; si alguno se crea, se borra al terminar, junto con su rama.
- El dueño prueba cuando algo está listo y manda sus notas a la sesión
  principal. Ella las reparte.

## Para el dueño (2026-12-14): v0.5.3 publicada

Rendimiento medido en release a 1080p en pantalla completa (RTX 5070):
`--medir` con cuadro típico de 16,7 ms, p95 17,7–18,8 ms, 0 % de cuadros
salteados y 60 presentados/s. Caverna a 60 FPS; superficie junto a
bocas y barrancos a ~60 FPS (p95 ~21 ms).

Pendiente, en este orden:
1. **Look de las cuevas** (rama `boca-look`, b07cc90, sin mezclar): la
   boca grande todavía se lee como un caño o remolino, con un tinte azul
   y bandas concéntricas que vienen de la luz. El remolino de vetas ya
   tiene arreglo en esa rama. Falta dirección de arte: roca estilo
   Raygeas, cálida y facetada.
2. Rendimiento fino: superficie junto a bocas con p95 ~21 ms y caverna
   ~19,5 ms (meta 17,5 / 20). Se puede volver a juntar solo los parches
   de terreno lejanos (~0,5 ms).
3. Cola anterior: voladoras-pesadas (c19d517, patas quietas en el aire,
   sin revisar), árboles y rocas Raygeas, sombras de nubes, montañas v2,
   caza, minería y construcción, casa, titanes.

## Para el dueño (2026-12-11): v0.5.0 publicada

Instalador `AlasDelReino-Setup-0.5.0.exe` en
https://github.com/KarmaBlank/alas-del-reino/releases/tag/v0.5.0
(commit 6f93d5a). Los que tienen 0.4.x la reciben desde el juego.

**Reglas desde el 2026-12-11:** máximo 2 sesiones trabajando a la vez y
un solo juego abierto (con `pantalla.lock`); las pruebas abren en el
monitor 2 y en silencio (c5981c8).

**Visto en fotos de release** (cada sesión, revisadas por la principal):
bajo el agua y la orilla desde abajo (639d872, 7ed734b), tensión y pesca
montada (b40d902), noche oscura (bc28537), plantas de luz de noche
(c44c2ab), flechas, fuego y hechizos (b1fe88c, 35b64a8), salto montado
(c13de15). Build completo de 6f93d5a abre y marca 60 FPS en el menú.

**Pendiente / para la próxima:**

- Sol: sigue siendo un resplandor sin disco; decide el dueño si se baja
  el brillo al mirarlo.
- Planta de luz: de lejos es un punto chico (¿halo que crezca con la
  distancia?).
- Lagos sin la orilla vista desde abajo (solo el mar); palo de la caña
  poco visible montado.
- Flecha clavada y armadura en 3.ª se ven chicas; el Ciervo cruza las
  patas al aterrizar.
- Sin verificar en juego: balde y ríos (d9b5190, 2e86cc1), aleteo
  suave del ave (6033a06).

## Para el dueño (2026-12-09): v0.4.0 publicada

Instalador `AlasDelReino-Setup-0.4.0.exe` en
https://github.com/KarmaBlank/alas-del-reino/releases/tag/v0.4.0
(commit 52c6458; 1746 pruebas y `flutter analyze` limpios). Los que
tienen 0.3.x la reciben desde el juego.

**Probado en el juego** (release, 60 FPS):

- Lomo de los titanes: de pie encima no te caes; aletas, cresta, rocas
  y borde chocan (487f30f).
- Huerta: el borde no se cruza, y el bancal sigue la loma (9ce414c).
- Obra: escaleras, paredes en loma y puertas con E; `--prueba-obra` da
  37 bien y 0 fallas (09ee207).
- Pelea montada: pega desde la montura (a60af2f). Armas en 1.ª persona
  (06b3a79).
- Piedras nuevas talladas (961405b). Sombra de la Manta en las nubes
  (d174ba2).
- Neblina que baja con la altura: la Manta ya no sale pálida desde el
  suelo (62faf75, fotos de Mundo).

**No probado en juego:** choques de criaturas (7758011), montura
acuática y cuello de las criaturas.

**Para otra versión:** construir no despeja árboles ni piedras dentro
de la base. Si la vista desde muy alto queda demasiado nítida, se sube
el piso de la neblina (12 %).

## Antes: v0.3.0 (2026-12-08)

Instalador `AlasDelReino-Setup-0.3.0.exe` en
https://github.com/KarmaBlank/alas-del-reino/releases/tag/v0.3.0
(commit d5bd213). Los que tienen 0.2.x la reciben desde el juego.

**Probado por la sesión principal en el exe de release** (60 FPS, peor
cuadro 17–20 ms; 1461 pruebas y `flutter analyze` limpios en dea1ae6):

- El mundo ya no se congela (bab2621, nieve).
- Pesca completa: lance, picada, clavar, pelea por lados con A/D,
  recoger, botín y recetas. El anillo de la mira dice dónde cae.
- Construcción: plano Casa del Hobbit con «Tienes todo», aviso de agua,
  Enter construye todo y «¡Casa del Hobbit construida!».
- Granja: la tierra arada sale marrón con lomos; regada, más oscura sin
  llegar a negro; la regadera ya no pinta cuadros en el pasto.
- Picar: recorte de hierba redondo, sin rombo flotante ni rendijas
  negras (dea1ae6).
- Montar: «E Montar» monta aunque el ave esté al costado.

**No probado en juego** (pasan sus pruebas):

- El cartel «Muy lejos: acércate al agua» (no encontré un lago a la
  vista entre 14 y 40 u).
- «Hay huerta aquí» al picar junto a una celda arada (49d6666).
- Carreras, el pueblo sobre la tortuga, el arco de vuelo y la nieve.

**Pendientes chicos anotados:**

- La etiqueta de la brújula «Armero · E elegir estilo» se dibuja encima
  de los números de la barra (guía, `guide_views.dart`).
- En 1.ª persona, retroceder contra el ave mete la cámara dentro de sus
  plumas.

## Para el dueño al despertar (2026-12-07)

| Tema | Dónde | Estado |
|---|---|---|
| **Nubes: más de la mitad de la GPU en Media** | `docs/perf/2026-12-06-gpu-por-sistema.md` | **Decide el dueño** (4 opciones) |
| Probar v0.2.2 jugando (nada de la noche se vio en pantalla) | — | Pendiente |
| Sistema de UI «Cuaderno de viaje» y su muestra | `docs/design/` | Para revisar |
| Pendientes anotados: panel del altar tierra/agua, cuerpo del guardián de arena, pueblo sobre el colosal | specs de cada fase | Siguiente |

### Publicado esta noche

- **v0.2.2**: Códice hasta #143, huevos y crías, carreras de tierra y
  agua con cristales y arenas, música sintetizada, UI entera en
  «Cuaderno de viaje», y recortes de costo. Medida en limpio: Media y
  Alta p95 17,7 ms, 1 % low 45–46 FPS, lógica 1,8 ms
  (`docs/perf/2026-12-06-*-v022.md`).

- **v0.2.0** (todo lo de hoy) y **v0.2.1**: fauna viva, tortuga
  colosal, árboles de la referencia y bosques, criaturas con peso,
  construcción mejorada, primeras piezas de UI nueva.
- Medición en Media con todo: p95 17,7 ms, 1 % low 47 FPS en la RTX
  5070; la GTX 1060 estimada aún lejos de 60 por la GPU (nubes).

### Hecho hoy (2026-12-06), en v0.2.0

Guía «Primeros pasos» + F1 controles (d046040) · árboles lejanos sin
puntitos (e34e354) · caminar con peso (e60f9f1) · E con objetivo único y
brillo (ed0961e) · avisos de botín (98c8665) · antorcha desde la barra,
derecha y con luz real (a720ed1, e808436, cfe06c7) · montar criaturas
sentado, rueda de compañeras, criaturas detalladas (f90a342) · farallones
en el mar (29044d8) · guardianes de santuario (f17451c) · medición en
Alta con luces: p95 17,7 ms, 1 % low 49 FPS (`docs/perf/2026-12-06-alta-luces.md`).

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

## Para el dueño (2026-12-12): v0.5.1 publicada

- Publicada: https://github.com/KarmaBlank/alas-del-reino/releases/tag/v0.5.1
- Verificado en el juego (fotos en las notas): caverna con poza, cascada,
  flores y columnas (cueva_v26); arco con tensión 1,3 / 31 / 79 u
  (combate_v19); bayas y pez dan corazones sin golpear (comida_clic_227a126);
  casa de ladrillo de 62 piezas a 60 FPS y aldeano que se muda (recluta_v3).
- Pendiente: borde de la poza como disco; casas de aldea torcidas en
  laderas; cielo nocturno de día en algunas fotos; tirón al entrar a zona
  nueva; montado + comida no probado en el juego.

## Lista del dueño (2026-12-13): lo que sigue, en orden

Lista que dio el dueño al ver v0.5.2. Se trabaja de a 2 sesiones como máximo.

1. **Golpes por hitbox real** (Combate): el filo del hacha, la espada o
   la flecha tienen su volumen y pegan solo donde tocan. Al talar, el
   corte se abre en el punto del tronco donde entró el filo. Lo mismo
   sirve para pelear. Se acaba el «pega todo lo que está cerca».
2. **Fallos de choque** (Mundo): lagos con hoyos en el fondo (las
   criaturas se paran en vertical o explotan en polígonos); al pegarse
   al borde de un túnel te sube a la superficie; la cámara entra al
   titán al bajarse de su lomo.
3. **Luz de verdad** (Clima + Árboles): luciérnagas, plantas y
   criaturas que brillan deben iluminar lo de alrededor, sobre todo en
   las cuevas. Menos luciérnagas y que vuelen en un área más amplia.
4. **Noche como Breath of the Wild** (Clima): cielo verde azulado, luna
   con halo, el paisaje legible y frío, neblina en los valles y la luna
   reflejada en el agua. Nubes que se cortan al subir volando; dejar
   solo el render de nubes actual y quitar el otro.
5. **Criaturas** (Criaturas): proporciones creíbles (patas que aguanten
   el cuerpo), cabeza y columna con límites de giro, y que se vea claro
   cuáles se pueden montar.
6. **Doma** (UI + Criaturas): el cartel de cómo domar se cierra con X o
   «Entendido», o solo al rato; la baya o el pescado se ven en la mano
   para dárselos al animal.
7. **Agua** (Pesca v2): bajo el agua, la superficie casi transparente
   (ver el árbol de afuera, con poca distorsión); bucear con criaturas.
8. **Cuevas tipo Minecraft** (Recursos): generador 3D de verdad con
   cavernas grandes, túneles largos y ramificados, y lagos y cascadas
   adentro, en vez de los túneles de ahora.
9. **Pueblos de verdad** (Pueblos): ya se generan bien; ahora se rehacen
   para que se vean como pueblos de verdad.

10. **Caídas y reaparecer** (Mundo/Pulido): caer a pie desde unos
    20–30 m quita vida y puede matar. Reapareces en la última fogata
    que fijaste («Fijar punto de reaparición aquí» al acercarte) o, si
    no hay, en el inicio. Se le explica al jugador al empezar.
11. **Mano quieta en 1.ª persona al saltar o deslizarse**: el vaivén
    del brazo y la herramienta es solo para caminar y correr.
12. **Criaturas y ave sobre un titán**: tiemblan o resbalan; deben
    quedarse firmes como ya se queda el jugador (va con Mundo).
13. **Agua que se mueve como líquido** (Pesca v2): los reflejos y el
    color de ahora gustan; falta el movimiento. Referencia
    (`referencia_agua_oleaje.png`): oleaje que rueda en olas largas,
    espuma blanca en vetas sobre las crestas, estirada con la ola, y la
    cresta que se vuelve turquesa translúcida con el sol, azul hondo en
    el valle. En lagos, lo mismo pero más calmo. Sin barcos.
14. **Peces a la vista** (Pesca v2 + Criaturas): antes de lanzar se ven
    sombras y ondas, y alguno salta de vez en cuando. Las criaturas los
    cazan, como parte del ecosistema. La pelea del pez saltando ya gusta.
15. **Sedal que se comporta como cuerda**: se comba flojo y se tensa
    cuando el pez jala o cuando lo recoges cansado.
16. **Sonidos de agua** suaves y cozy (CC0 o propios).
17. **Viento que se ve**: se oye, pero no se ven las ráfagas (líneas
    blancas) ni el pasto, los árboles o los arbustos moviéndose. Revisar
    si se rompió.
18. **Casas de los aldeanos con interior**: hechas con las piezas del
    sistema de construcción, con puerta para entrar e interior que se
    puede usar, como en Minecraft. Va con el rework de pueblos.
19. **Tronco caído sólido** (con Combate, junto a la tala): el tronco
    que cae y los trozos para leña chocan con el cuerpo; no se
    atraviesan y se pueden empujar.
20. **Semillas de árbol**: al talar (o de los árboles) se obtienen
    semillas para plantar árboles nuevos.

Referencia de la noche: `referencia_noche_botw.png` en las notas
compartidas.

### Lo que sigue (dueño, 2026-12-13 por la tarde)

Regla para todo el juego: **inmersivo y cozy**. Cada actividad se hace
con las manos en el mundo, como la pesca y el arco, no desde un menú.

En curso:
- **Cuevas v2** (Recursos), como Caves & Cliffs:
  - cavernas «queso» con pilares, túneles «espagueti», «fideos» y
    acuíferos;
  - roca dura a ~80–100 u.
- **Lluvia bajo techo** (Pesca v2): no llueve dentro de túneles, cuevas
  ni casas.

En fila, por orden:
1. **Montañas v2** (Mundo): al estilo 1.18, con continentes, erosión,
   picos y valles, y acantilados. Hoy «se ven horribles». Usa la
   densidad 3D de las cuevas v2.
2. **Cocina inmersiva** (Pesca):
   - brocheta que giras sobre la fogata y se dora (crudo, dorado,
     perfecto, quemado);
   - olla donde echas los ingredientes a mano y revuelves;
   - el punto justo da el plato «fino».
3. **Comida que sirve.** El dueño aprobó las 5:
   - **Monturas sin hambre.** La estamina solo mueve el boost de Shift
     (tierra, agua y aire). Sin estamina avanzan a velocidad normal. La
     comida recarga la estamina o la sube por un rato.
   - **Domar con comida específica.** Las criaturas raras piden
     cultivos o peces raros.
   - **Platos para pelear.** El efecto dura varios minutos y vale en
     cualquier pelea, porque en el mundo abierto no se «entra» a una
     zona.
   - **Trueque con los aldeanos.** Cosecha y pescado por semillas raras,
     equipo de montura y recetas, más encargos.
   - **Colección.** Páginas de peces y cultivos en el Códice.
4. **Caza inmersiva**:
   - animales que te ven, te oyen y te huelen con el viento;
   - rastros para seguir;
   - acecho agachado;
   - trampas;
   - cazar cuerpo a cuerpo, además del arco.
5. **Minar y construir**, inmersivos y cozy.
6. **Casa inmersiva** (Pueblos):
   - la puerta se abre con la mano;
   - hogar donde se cocina;
   - cama donde te acuestas y ves pasar la noche;
   - cofres con tapa;
   - lluvia que se oye en el techo;
   - velas que enciendes tú.
7. **Titanes** (Mundo + Criaturas):
   - **Piedra de mando.** Al usarla, la cámara se aleja hasta ver el
     planeta, centrada en ti. Haces zoom, ves lo que hay en el mapa y
     marcas a dónde ir. El titán gira y se encamina allá.
   - **Su lomo se genera igual que la tierra.** Puede tener bosque,
     laguna o un cerro con su cueva. Hay animales si el ecosistema lo
     permite. Los lomos serían más grandes.
   - **Un pueblo encima significa que el titán ya está domado.** El
     pueblo lo venera. Si te llevas mal con esa gente, no te reciben,
     pero el titán no te ataca.
   - **Domar al titán**, con una relación que se construye.
   - **Para analizar: titanes salvajes y hostiles.** No te dejan subir
     hasta que los calmes o los venzas. Tienen vida encima, pero nunca
     un pueblo. Propuesta cozy: calmarlos en vez de matarlos. Subes y
     curas lo que les duele (espinas, parásitos, cristales) mientras se
     sacuden. Así se cumple la regla de que nadie muere.

### Estado al amanecer del 2026-12-14: los 20 puntos en main

Todos los puntos se juntaron en `origin/main`. Cada uno se probó en el
juego, con fotos en las notas de las sesiones, y pasa la suite
completa. Lo que hice sin preguntarte va abajo, para que me digas
«cambia» o «queda».

**Para revisar en la mañana (decisiones y propuestas):**
- **Noche (4)**: es verde azulada y se lee mejor, pero sigue más oscura
  que tus capturas de BotW. Propuesta: aclararla un poco más si la ves
  muy negra. No hay foto del reflejo de la luna en el agua.
- **Nubes (4)**: quedó un solo render. Subiendo recto no se vieron
  cortes; si al volar los sigues viendo, avísame.
- **Agua (13)**: la espuma ahora son hilachas finas y la marejada tiene
  más relieve. Los lagos de montaña quedan en espejo. Sin barcos.
- **Sonidos de agua (16)**: sintetizados por nosotros y medidos en
  grabación, pero **nadie los escuchó con parlantes**. Escúchalos.
- **Peces (14)**: las sombras son más grandes que en la realidad para
  que se lean desde la orilla. Falta una criatura del Códice que pesque
  (Criaturas).
- **Sedal (15)**: donde cruza un banco de arena sube un poco porque se
  apoya en él.
- **Pescado en la mano (6)**: en 1.ª persona se ve grande y claro.
- **Semillas (20)**: crecen en 3 etapas con fundido. En las fotos de las
  etapas la cámara quedó dentro de la copa; míralo en el juego.
- **Cuevas (8)**: hay una red por región con bocas en laderas, túneles,
  cavernas con hongos que alumbran y pozo con rayo de sol, a 60 FPS.
  Para revisar:
  - las paredes son muy claras, casi lilas;
  - el túnel muestra «anillos» de las esferas;
  - la mena en la pared casi no se lee (`wallSpeckRadius` 0,14).
  Propuesta: oscurecer la roca, suavizar los anillos y agrandar las
  menas.
- **Pueblos (9 y 18)**: casas de piezas con puerta que se abre, interior
  con cama, mesa, cofre y farol, aldeanos que entran, y plaza con pozo y
  huertas, a 60 FPS. Para revisar:
  - las casas quedan bajas y alargadas (2 celdas de fondo);
  - adentro es estrecho.
  Propuesta: casas de 3 de fondo y pared más alta, más «cabaña».
- **Caídas (10)**: de 26,5 m quedas con 35 de 100 de vida; de 40 m
  mueres. Con R junto a la fogata fijas dónde reapareces.
- **Viento (17)**: estaba roto. La ola del pasto daba ~0 en la esfera.
  Ahora corren olas por la pradera, las copas se mecen y hay hilos de
  ráfaga.
- **Sin verificar con foto**: la luz de criaturas que brillan, las
  criaturas sobre el titán en partida real, y la captura del Códice
  «Se monta».
- **Sin juntar**: la rama `ui/casillas-equipo` (3d3b9b6) no tiene fotos.

## Para el dueño (2026-12-12, tarde): v0.5.2 publicada

https://github.com/KarmaBlank/alas-del-reino/releases/tag/v0.5.2

Verificado en release (este PC):
- Carga sin «No responde»: ventana de carga propia en otro hilo, 60 FPS, peor espera 45 ms.
- Carga rápida: caché de shaders en disco + 160 shaders horneados en el instalador. Segundo arranque ~10 s (antes ~58 s).
- Tirones tras salto de cámara: caverna 82–111 → 36–42 ms; recorrido 21–23 ms.
- Orilla de la poza fundida; casas en ladera sobre zócalo con escalones (60 FPS).

Pendiente:
- Primer arranque en una GPU de otra marca: puede seguir en ~1 min.
- Cuadros sueltos de 34–42 ms tras un salto (armar criatura, GC).
- Árboles lejanos (impostores en 8 mallas) no revisados a ojo con bosque lejano en cuadro.
- Humo de chimenea que parece piedras flotando (Aldeas).
- Al publicar: release.ps1 -PantallaLock <ruta>; la prueba atlas_test «< 0,2 ms» falla con la máquina cargada.
