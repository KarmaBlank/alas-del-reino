# Specs de Worldloom

Cada sistema se describe aquí **antes** de programarse (ver `CLAUDE.md`).

| Spec | Sistema | Estado |
|---|---|---|
| [migracion_godot.md](migracion_godot.md) | Pasar el juego de Flutter a Godot con C# | Aprobado (en curso) |
| [planet.md](planet.md) | Planeta procedural, escala, LOD del terreno | Aprobado (implementado) |
| [flight.md](flight.md) | Caminar, planear, aletear, progresión de alas, corrientes | Aprobado (implementado) |
| [water.md](water.md) | Mar, lagos, olas, reflejos, bucear; agua que reacciona (§11); agua líquida por celdas: canales, balde, cascadas y corriente (§12); lagos de montaña con espejo (§14) | Aprobado (implementado; §12 falta probarlo jugando y medirlo) |
| [terrain_voxels.md](terrain_voxels.md) | Terreno de voxels facetado, cuevas | Aprobado |
| [micro_voxels.md](micro_voxels.md) | Voxels chiquititos, arena y agua con física | En pausa (parcela de prueba hecha) |
| [camera.md](camera.md) | Cámara de vuelo con mouse | Aprobado (implementado) |
| [clouds.md](clouds.md) | Nubes volumétricas atravesables | Aprobado |
| [lighting.md](lighting.md) | Luz dinámica, sombras de nubes y hojas | Aprobado |
| [iluminacion.md](iluminacion.md) | Luz estilo BotW/Europa: luz común, ambiente de dos hemisferios, neblina al sol, contraluz | Borrador |
| [grass.md](grass.md) | Hierba que reacciona al viento y al jugador | Aprobado |
| [grass_v2.md](grass_v2.md) | Hierba v2: teselas instanciadas (sin tirones ni parpadeo) | Aprobado (prototipo en curso) |
| [scenery.md](scenery.md) | Rocas y árboles (escenografía) | Aprobado (implementado) |
| [scenery_v2.md](scenery_v2.md) | Escenografía v2: árboles, arbustos y piedras nuevos, LOD con fundido e impostores para bosques frondosos (fase 2) | Aprobado (pasos 1–7 y racimos pintados sin popping; falta la alfombra); §26 se mudó a vegetacion_matematica.md |
| [vegetacion_matematica.md](vegetacion_matematica.md) | Vegetación por matemática y por etapas: hoja paramétrica, ramita y roseta, esqueleto por colonización y Leonardo, roble con matas de atlas (SDF, erosión, luz de copa), LOD e impostor, presupuesto por calidad (Media en GTX 1060), lo descartado; luego pino, arbusto, rocas y flores | Aprobado (hoja, ramita, esqueleto, roble en el juego) · Borrador (hojas sueltas, matas a la cámara, calidad, otras especies) |
| [worldgen.md](worldgen.md) | Generador de mundo multi-ruido (cordilleras, valles, ríos, cuevas); parte 2: continentes con carácter y puntos de interés (agujas, arcos, cascadas, islas, cañones, lagos de montaña, volcanes) con API de consulta | Aprobado (parte 1: superficie implementada; parte 2, fase 4: implementada) |
| [audio.md](audio.md) | Sonido ambiental (olas, viento, agua, vegetación), viento sintetizado con brisas, música de piano sutil y efectos (pasos, combate, ave, agua y pesca, §10) | Aprobado |
| [personaje.md](personaje.md) | El cuerpo del viajero: una sola piel, cara y ropa | Aprobado (2026-12-30, implementado) |
| [mount.md](mount.md) | Primera/tercera persona, caminar, ave montura, caída libre | Aprobado |
| [coop.md](coop.md) | Coop por internet (WebRTC + Firestore para presentarse) | Aprobado |
| [distribution.md](distribution.md) | Instalador, actualizaciones y notas del parche | Aprobado |
| [render_quality.md](render_quality.md) | Calidad gráfica (resolución automática) | Implementado |
| [opciones_graficas.md](opciones_graficas.md) | Opciones gráficas avanzadas y «Buscar lo mejor para esta PC» | Aprobado (2026-12-30, implementado) |
| [santuarios_y_mazmorras.md](santuarios_y_mazmorras.md) | Santuarios que dan poderes (planear, gancho) en vez de plumas; mazmorras | Fases A y B hechas (2026-12-28; la B, en [mazmorras.md](mazmorras.md)); C–D en borrador |
| [coop_loop.md](coop_loop.md) | Loop jugable en coop (carreras aéreas, plumas, santuarios) | Aprobado · carreras quitadas (2026-12-30) |
| [loop_criaturas.md](loop_criaturas.md) | Rediseño del loop: Códice de 151 criaturas domables, zonas de pelea «Por fases» (Ecos) en coop, monturas con estamina y hambre, noche y reaparición, crafteo, bases, caza, cocina, pesca, aldeas y liga, carreras, música (paraguas con fases) | Aprobado (fase 0 hecha, falta probarla) |
| [recursos.md](recursos.md) | Fase 3: recursos, inventario, barra, crafteo y UI; tala estilo Valheim, fogata, antorcha, lecho, dormir, noche con luces locales, reaparición, guardado y coop | Aprobado (en curso) |
| [volver_a_la_fogata.md](volver_a_la_fogata.md) | Habilidad de todos: canalizar 3 s quieto y volver a la última fogata usada (o al inicio), espera de 4 min, coop | Aprobado (2026-12-16, pedido del dueño) |
| [primera_persona.md](primera_persona.md) | Fase 0/3: proporción del viajero (×1,8), 1.ª persona por defecto y 3.ª al montar, manos a la vista con lo que llevas, tajo horizontal con sacudida, hojas y franja de voxels | Aprobado (2026-12-07, pedido del dueño; implementado) |
| [pesca_y_cocina.md](pesca_y_cocina.md) | Fase 8: fauna de caza que huye (piezas instanciadas), trampas, pesca con el minijuego de Ecos en 3D, buceo con cardúmenes y aliento, cocina en la fogata con calidad y efectos | Aprobado (en curso; §13 fauna viva) |
| [clima.md](clima.md) | Clima por celdas, lluvia, tormentas, olas que rompen en la orilla, charcos como BotW, nieve que guarda huellas | Aprobado (2026-12-07, pedido del dueño; fases 1–6, nieve con huellas, ráfagas y lluvia bajo techo implementadas; falta medir) |
| [pulido_visual.md](pulido_visual.md) | Observaciones del dueño: parpadeo del agua en nubes, fundido de escenografía, ave en el agua, nubes reactivas, pasto, cascadas, bosques, stress test | Borrador |
| [guia.md](guia.md) | Primeros pasos (tutorial que avanza solo) y panel de controles F1 | Aprobado (implementado) |
| [tutorial_combate.md](tutorial_combate.md) | Circuito tutorial de combate: claro de práctica por semilla cerca del inicio, armero con los 4 estilos (eliges uno), muñecos, muñeco de brazo con ritmo y diana; 6 subpasos en 2–3 min dentro de la guía; F2 salta | Aprobado (2026-12-07; en implementación) |
| [mundos.md](mundos.md) | Varios mundos con su semilla y carpeta; «Mi primer mundo» es la partida de siempre sin mover nada; pantalla Mundos en el inicio; cambiar de mundo dentro del proceso (§8) | Aprobado (2026-12-15; §8 2026-12-18) |
| [herramientas_dev.md](herramientas_dev.md) | Herramientas de desarrollo (F10, tipo Too Many Items): objetos, criaturas, hora, clima, saltos, volar libre, sin daño, recetas; nada se guarda salvo lo que te diste; sello DEV | Aprobado (2026-12-15) |
| [iconografia.md](iconografia.md) | Íconos del HUD por fórmulas: SDF 2D de primitivas y operaciones (vida, estamina, maná, hambre, armadura, complemento); contorno, halo y brillo del mismo campo; variante papel; propuesta del resto del HUD | Aprobado (los 5, cableados en barras y casillas; falta el visto bueno del rayo nuevo) · Borrador (resto del HUD) |
| [ui.md](ui.md) | Sistema de UI «Cuaderno de viaje»: tokens, zonas de la pantalla, tres canales de aviso, teclas como píldoras, fundidos; estudio y sistema en `docs/design/` | Aprobado (base implementada; migración en curso) |
| [inventario.md](inventario.md) | Inventario y cofres: filtro, buscador y orden; panel del cofre; depósito rápido (K) que reparte solo; niveles de cofre; cofres apilados; coop | Aprobado |
| [menu_criaturas.md](menu_criaturas.md) | Menú de criaturas: página «Tus criaturas» en el libro de la J (Q/E página): progreso, vínculo, mejoras con Enter, equipo y habilidades a pie y montada, sobre `CompanionSheet` (`criaturas.md` §17) | Aprobado (implementado; espera el commit de doma v2) |
| [rendimiento.md](rendimiento.md) | Rendimiento en PCs gama baja-media: hardware objetivo de Steam, modo `--medir`, modelo de GPU | Aprobado |
| [mundo_vivo.md](mundo_vivo.md) | Mundo vivo: tres reinos, criaturas que trabajan, combate de acción tipo Sekiro, equipo de 3 casillas, razas y NPCs procedurales, gremios y oficios de vida, amenazas procedurales, ser rey, romance e hijos, prehistoria del mundo, regiones culturales y armas por región | Aprobado · rey, romance, hijos y gremios en pausa (dueño 2026-12-11) |
| [vision.md](vision.md) | la visión del juego; al aprobarse manda sobre los demás | Aprobado, por hacer |
| [vida_y_economia.md](vida_y_economia.md) | gente y criaturas como ecosistema, necesidades, oficios, tiendas propias, dinero de cobre, plata y oro | Aprobado, por hacer |
| [vida_en_el_mar.md](vida_en_el_mar.md) | vivir como pescador, barco propio, tormentas, peligros y puertos | Aprobado, por hacer |
| [vida_en_el_cielo.md](vida_en_el_cielo.md) | jinete del cielo, montañas sobre las nubes, islas flotantes y sus mazmorras | Aprobado, por hacer |
| [colosales.md](colosales.md) | Colosales: mapa de costo del terreno, corredores anchos por continente, rutas (A\*), paso a la vista del inicio en 10–20 min, el colosal terrestre que camina (tortuga, LOD, pasos con polvo), choque y lomo caminable con plaza, rumbo que esquiva lo construido, tres especies y temblor al pisar | Aprobado |
| [criaturas.md](criaturas.md) | Fase 5: genoma de criaturas, cuerpo procedural (cadenas de Verlet, IK de patas con pasos planificados, nado), familias de partida, vida salvaje, doma por vínculo, compañeras y monturas de tierra y agua, Códice, coop y presupuesto con 48 criaturas; monturas que vuelan y planean (§20) | Aprobado (en curso; §20, monturas que vuelan y planean, aprobado 2026-12-23, en monturas/vuelo) |
| [codice_v2.md](codice_v2.md) | Códice v2: tareas por especie, hitos con premio (plumas, recetas, pelaje raro, pista de legendarios), pistas cercanas en el HUD y Diario del planeta | Aprobado (en curso) |
| [combate.md](combate.md) | Fases 6 y 7, v2 (2026-12-07): combate de acción en tiempo real en primera persona; combo, fuerte, bloqueo y parry con cualquier cosa en la mano; estamina; espada y escudo, mandoble, arco, bastón y magia con maná (§17), los cuatro estilos equilibrados (§17.8; 3.ª persona y combos con la criatura en borrador, §17.9–17.10); arco con física; equipo de 3 casillas; compañera con IA y habilidad que sueltas (Q); habilidades de montura; una sola criatura afuera; se empieza sin criatura; zona como arena; coop (cada PC decide lo suyo) | Aprobado (2026-12-07, pedido del dueño; implementado 2026-12-08) |
| [companeras_v2.md](companeras_v2.md) | criaturas sin nivel: don, cuerpo, carácter y mañas aprendidas contigo | Aprobado, por hacer |
| [combate_v3.md](combate_v3.md) | arcos, flechas y armas que se juegan distinto, enemigos que piden táctica, sin niveles | Aprobado, por hacer |
| [forja_y_hechizos.md](forja_y_hechizos.md) | armas con forma, peso y golpe propios, cetros por material y hechizos creados en el telar | Aprobado, por hacer |
| [aldeas_y_liga.md](aldeas_y_liga.md) | Fase 11: aldeas por cultura, ciudad de la liga, aldeanos con rutina, trueque, enseñanzas y encargos, entrenadores, liga de 8 maestros con consejo y campeón, 8 legendarios con hogar y condición, enganche de duelos con el combate | Aprobado (2026-12-06; implementado, duelos conectados al combate) · liga y arenas en pausa (dueño 2026-12-11) |
| [construccion.md](construccion.md) | Construcción v2: martillo en 1.ª persona como Valheim sin reglas de soporte, grilla 3D que se prende y apaga, ~45 piezas en 7 materiales (sillar, ladrillo, teja, adobe, vidrio…), caminos pegados al terreno, escaleras inclinadas y de mano, planos del juego y propios como andamio; viaje, equipo, establo y macetas de la fase 9 (Anexo A) | Aprobado (2026-12-07; v2 implementada: d750767, 9d86820) |
| [construccion_v3.md](construccion_v3.md) | Construcción v3: kit de piezas por forma y material (vigas, techos 26°/45°, marcos, pilares), sin cubos, apoyo entre piezas, paredes editables con huecos 4 × 4, sin zonas, modo construcción con selección, copiar, pegar y planos; plantillas y migración | Aprobado (2026-12-17, por etapas) |
| [granja.md](granja.md) | Granja: huerta con azada, siembra, regadera y lluvia (cultivos de Ecos); gallina, oveja, cabra y cerdo trufero que se cazan o se capturan (atraer con comida, dardo de sueño, jaula); corral que se construye, crianza, productos y ayudantes que se ven trabajando: criaturas del establo y gente contratada en aldeas, con tareas que se asignan con E (arar estacas, sembrar del saco, regar, cosechar, cuidar animales) | Aprobado (2026-12-07, pedido del dueño; implementado 2026-12-08) |
| [picar.md](picar.md) | Picar al estilo Astroneer: el pico resta esferas de la densidad del suelo (cráteres redondos y facetados), el material en la mano las suma, Mayús aplana al nivel (corta y rellena, lo aplanado queda de tierra y se ara; terraplén propio; minería y roca dura); operaciones guardadas y compartidas en orden (migra la v1 de cubitos), trozos re-mallados en un isolate sin costura con el terreno, física sobre la densidad, API para las criaturas | Aprobado (2026-12-08, el orquestador por encargo del dueño; revisión del 2026-12-09 tras la prueba del dueño en una loma; `--prueba-aplanar`; §15 minería simple con bolsas de mena por trozo y cavernas con poza, cascada y flores, Aprobado 2026-12-11 por pedido del dueño) |
| [cuevas_v2.md](cuevas_v2.md) | Cuevas v2 estilo Caves & Cliffs: queso, espagueti y fideos dentro de la densidad del suelo, roca dura a 80 u, secciones 3D con fundido, acuíferos con nivel propio, menas que se leen; preparada para montañas v2 | Aprobado por el dueño el 2026-12-13 (parte 1 hecha: queso, espagueti, fideos, profundidad, menas y hongos; falta parte 2: acuíferos) |
| [cuevas_v3.md](cuevas_v3.md) | Cuevas naturales: galerías con perfil (cerradura, cañón, techo de estrato), salas de colapso, bocas por geología (cornisa, grieta, dolina), campo de distancia real precalculado por región, colisión sobre el mismo campo | Borrador (2026-12-16) |
| [carreras_tierra_agua.md](carreras_tierra_agua.md) | Fase 12: carreras terrestres y acuáticas con compañeras montadas (circuitos sobre el terreno desde las pistas del atlas), cristales de habilidad por montura, altar de carreras y arenas de duelos junto a las aldeas | Aprobado (2026-12-06; dominio implementado, presentación en curso) · **En pausa (dueño 2026-12-11)** |
| [fuego.md](fuego.md) | Fuego que se propaga por celdas (pasto verde poco, seco mucho, árboles largo; no cruza agua, la lluvia lo frena, no entra en bases, deja quemado que se recupera) y flechas con física que se clavan en madera, se rompen en piedra y se prenden al pasar por fuego | Aprobado (2026-12-09, pedido del dueño) |
| [doma_ganada.md](doma_ganada.md) | La doma se gana: a la salvaje que se monta hay que aguantarla encima; el ave del inicio vive en una cima y pide su primer vuelo | Aprobado (2026-12-28), fase 1 |
| [progreso_doma.md](progreso_doma.md) | Qué hace falta para cada tamaño de montura: riendas, comida y distancia; cuatro clases por mundo y una prueba por linaje de ave | Aprobado (dueño, 2026-12-28) |
| [golpes_reales.md](golpes_reales.md) | Tala alrededor del tronco con la grieta donde entra el filo, y combate con la hoja que se ve | Aprobado y hecho (2026-12-28) |
| [mazmorras.md](mazmorras.md) | El templo antiguo: foso, guardia, fuego y tesoro; uno cada 3 000 u por todo el planeta | Aprobado y hecho (2026-12-28) |
| [mazmorras_v2.md](mazmorras_v2.md) | mazmorras de cuento, de guaridas a varios pisos, con historia, secretos y la bestia que molesta al valle | Aprobado, por hacer |
| [balsa_y_viento.md](balsa_y_viento.md) | Balsa que se arma con el martillo y flota con las olas, remo, vela con el viento del clima y el hechizo Soplo | Aprobado (2026-12-28, pedido del dueño) |
| [energia_y_maquinas.md](energia_y_maquinas.md) | La urdimbre: molino de viento y rueda de agua, hilo de luz que se ata a mano de poste en poste, vetas vivas que no se agotan y taladros que las trabajan; las estaciones con hilo trabajan solas; con poca energía todo va más lento | Aprobado (2026-12-28, etapa 1) |
| [obras_grandes.md](obras_grandes.md) | Las torres del hilo: una por ruina, se despiertan y suben solas pieza por pieza con lo que se les trae (a mano o desde cofres); cuatro tramos con ofrendas de otras actividades; terminada da 12 pulsos y un hilo de luz al cielo, y con todas en pie el mundo queda tejido | Aprobado (2026-12-28) |
| [cintas.md](cintas.md) | Cintas que llevan cosas de cofre a cofre con la carga a la vista: se tienden con la mano como el hilo; el rodillo dobla, junta y reparte; con una cosa en la mano se elige qué lleva | Aprobado (2026-12-28) |
| [mapa_y_marcas.md](mapa_y_marcas.md) | Minimapa limpio (sin marcas del juego), cartografía que se revela donde estuviste y más desde lo alto, mapa grande en M, marcas del jugador con 6 íconos y haz de luz, catalejo crafteable que hace zoom y marca a lo lejos | Aprobado (2026-12-09, pedido del dueño) |
| [estaciones.md](estaciones.md) | Estaciones de crafteo bien hechas (mesa de trabajo, horno y fundición, telar, yunque, mesa de cantero) con cola de pedidos por estación (sueltos y permanentes), tiempo por unidad, materiales de los cofres de la base, quien atiende (viajero o ayudante de la granja), barra, fuego y chispas; metal: lingotes de cobre y de hierro, hacha y pico de hierro | Aprobado (2026-12-10, pedido del dueño) |
| [trailer.md](trailer.md) | Tráiler guionado `--video-trailer`: ~35 s sin cortes ni HUD, en Alta y despejado, con las mecánicas reales (orilla de un lago, timelapse de la noche, montar, subir hacia el titán sobre las nubes, soltarse, el ave te atrapa, bajar al lago y lanzar la caña); `estado.txt` «grabar»/«fin» para grabar con la barra de juegos | Aprobado (2026-12-10, pedido del dueño) |
| [menu_principal.md](menu_principal.md) | El menú al abrir el juego, con un mundo generado de fondo: continuar, mundos, jugar con amigos, opciones y salir | Aprobado (2026-12-30, pedido del dueño) |
| [primera_persona_v2.md](primera_persona_v2.md) | La 1.ª persona con el mismo cuerpo de la 3.ª: pies y pecho al mirar abajo, brazos que salen de los hombros | Aprobado, en curso (2026-12-30) |
| [textos_viejos.md](textos_viejos.md) | Lista de textos, botones y paneles viejos que se quitaron | Hecho (2026-12-30) |

## Presupuesto de rendimiento (60 FPS = 16,6 ms por cuadro)

Medido en build **release** en la PC del dueño. Es el reparto objetivo de
tiempo de **GPU**; cada spec visual dice cómo se mantiene dentro del suyo.

| Parte | ms |
|---|---|
| Terreno (LOD + voxels cercanos) | 3,0 |
| Agua (incluye la captura del reflejo plano) | 3,0 |
| Nubes | 2,6 |
| Hierba y árboles | 2,5 |
| Sombras y luz | 2,0 |
| Post-proceso (tono, bloom, niebla, AO) | 1,5 |
| Criaturas, zona de pelea, efectos, fuego | 1,0 |
| Margen | 1,0 |

CPU (Dart, hilo principal) por cuadro: ≤ 4 ms. Todo lo pesado (mallas,
voxels) se construye en isolates.

Un cambio que baje de 60 FPS no se da por terminado.
