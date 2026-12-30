import 'features/belts/presentation/cintas_photo.dart';
import 'features/dungeons/presentation/templo_photo.dart';
import 'features/energy/presentation/energia_photo.dart';
import 'features/works/presentation/obra_photo.dart';
import 'features/scenery/data/plant_generator.dart' show PlantKind;
import 'features/scenery/presentation/scenery_renderer.dart';
import 'features/world/presentation/toma_fija.dart';

import 'dart:async' show unawaited;
import 'dart:io' show File, FileMode, Platform, exit;

// ignore: implementation_imports
import 'package:flutter_scene/src/render/shadow_receiver_culling.dart'
    show debugDisableShadowReceiverCulling;
import 'package:flutter_scene/scene.dart' show DrawCensus, Node, Scene;
import 'package:flutter/widgets.dart';

import 'app/app.dart';
import 'app/native_loading.dart';
import 'core/display/display_controller.dart';
import 'features/sky/presentation/cloud_shadow_params.dart';
import 'features/weather/presentation/weather_rig.dart';
import 'features/world/presentation/display_probe.dart';
import 'features/flight/data/camera_settings_store.dart';
import 'core/session/paused_features.dart';
import 'core/session/test_mode.dart';
import 'core/perf/mem_log.dart';
import 'core/perf/slow_zone.dart';
import 'core/workers/frame_helper.dart';
import 'core/workers/worker_pool.dart';
import 'core/session/test_sandbox.dart';
import 'features/guide/presentation/guide_photo.dart';
import 'features/inventory/presentation/recipe_photo.dart';
import 'features/stations/presentation/tiers_photo.dart';
import 'features/building/presentation/gear_photo.dart';
import 'features/wildlife/presentation/fauna_photo.dart';
import 'features/wildlife/presentation/fauna_bodies.dart';
import 'features/wildlife/presentation/herd_bench.dart';
import 'features/creatures/domain/planet_codex.dart';
import 'features/creatures/presentation/codice_photo.dart';
import 'features/creatures/presentation/doma_photo.dart';
import 'features/creatures/presentation/doma_clara_photo.dart';
import 'features/creatures/presentation/creature_controller.dart';
import 'features/creatures/presentation/doma_ganada_photo.dart';
import 'features/creatures/presentation/monturas_photo.dart';
import 'features/creatures/domain/creature_family.dart' show GlidePart;
import 'features/creatures/presentation/vuelo_photo.dart';
import 'features/creatures/presentation/rider_photo.dart';
import 'features/building/presentation/postes_photo.dart';
import 'features/building/presentation/building_controller.dart';
import 'features/stations/presentation/station_controller.dart';
import 'features/digging/presentation/dig_controller.dart';
import 'features/farm/presentation/recruit_probe.dart';
import 'features/stations/presentation/posts_probe.dart';
import 'features/camp/presentation/copa_photo.dart';
import 'features/planet/presentation/olas_photo.dart';
import 'features/planet/domain/sea_waves.dart';
import 'features/camp/presentation/pareja_photo.dart';
import 'features/camp/presentation/bosque_photo.dart';
import 'features/camp/presentation/flora_photo.dart';
import 'features/camp/presentation/piedra_photo.dart';
import 'features/villages/presentation/casas_photo.dart';
import 'features/villages/presentation/pueblo_photo.dart';
import 'features/fishing/domain/fishing_line.dart';
import 'features/fishing/presentation/nado_photo.dart';
import 'features/flight/presentation/vadeo_photo.dart';
import 'features/fishing/presentation/tension_photo.dart';
import 'features/cooking/presentation/cocina_photo.dart';
import 'features/raft/presentation/balsa_photo.dart';
import 'features/threads/presentation/hilos_photo.dart';
import 'features/flight/presentation/correr_photo.dart';
import 'features/mount/presentation/bird_photo.dart';
import 'features/camp/presentation/filo_photo.dart';
import 'features/camp/presentation/hacha_photo.dart';
import 'features/camp/presentation/tala_photo.dart';
import 'features/guide/presentation/muneco_photo.dart';
import 'features/colossi/presentation/colossus_controller.dart';
import 'features/colossi/presentation/colossus_view.dart';
import 'features/combat/presentation/golpe_photo.dart';
import 'features/combat/presentation/arrow_photo.dart';
import 'features/combat/presentation/bow_photo.dart';
import 'features/combat/presentation/spell_photo.dart';
import 'features/map/presentation/map_controller.dart';
import 'features/map/presentation/map_photo.dart';
import 'features/coop/presentation/coop_controller.dart';
import 'features/race/presentation/race_controller.dart';
import 'features/scenery/data/plant_generator.dart';
import 'features/scenery/presentation/obstacle_debug_view.dart';
import 'features/scenery/presentation/rock_photo.dart';
import 'features/scenery/presentation/slab_photo.dart';
import 'features/sky/presentation/cloud_photo.dart';
import 'features/combat/presentation/comida_clic_photo.dart';
import 'features/camp/presentation/semillas_photo.dart';
import 'features/player/presentation/caida_photo.dart';
import 'features/player/presentation/mano_photo.dart';
import 'features/creatures/presentation/cuerpos_photo.dart';
import 'features/creatures/presentation/pulido_photo.dart';
import 'features/creatures/presentation/creature_model.dart';
import 'features/sky/presentation/cloud_renderer.dart';
import 'features/weather/presentation/wind_photo.dart';
import 'features/sky/presentation/sky_photo.dart';
import 'features/audio/presentation/music_controller.dart';
import 'features/planet/presentation/lake_photo.dart';
import 'features/trailer/presentation/trailer_capture.dart';
import 'features/trailer/presentation/titan_clip.dart';
import 'features/trailer/presentation/trailer_director.dart';
import 'features/weather/presentation/leaf_drift_renderer.dart';
import 'features/world/domain/render_quality.dart';
import 'features/world/presentation/perf_probe.dart';
import 'features/world/presentation/world_game.dart';
import 'features/worlds/presentation/world_switch_probe.dart';
import 'features/worlds/presentation/worlds.dart';
import 'features/world/presentation/world_page.dart';

/// `--parcela`: abre directo la parcela de prueba de voxels
/// (`docs/specs/micro_voxels.md` §7.1).
/// `--prueba-vuelo`: el viajero vuela solo, rápido y bajo (para medir).
/// `--galeria-aves`: un ave de cada linaje frente al viajero (capturas).
/// `--registro`: anota los tirones en `perf_log.txt`.
/// `--medir [--calidad alta|media|baja]`: vuelo fijo que mide el
/// rendimiento y escribe `perf_medicion.json` (`rendimiento.md` §3).
/// `--hora N`: empieza a la hora N (0–24) donde aparece el viajero, para
/// ver el atardecer sin esperar.
/// `--sala-local`: el coop usa la sala local (dos copias en esta PC).
/// `--jugador N`: otro nombre guardado, para la segunda copia.
/// `--crear-sala` / `--unirse CÓDIGO`: entra al coop sin pasar por el
/// inicio (para probar).
/// `--prueba`: arranca con todas las herramientas, materiales de obra,
/// semillas, cebo, una fogata al lado y una criatura domada, en un
/// guardado aparte que se borra en cada arranque (`guia.md` §6).
Future<void> main(List<String> args) => SlowZone.run(() => _main(args));

Future<void> _main(List<String> args) async {
  NativeLoading.markStart();
  TestMode.on = args.contains('--prueba');
  // `--choques`: dibuja las formas sólidas cercanas (`granja.md` §6.1).
  ObstacleDebugView.on = args.contains('--choques');
  // `--foto-arco <carpeta>`: guion de capturas del arco (`combate.md`
  // §18.18); va con `--prueba` (no toca el guardado).
  final photo = args.indexOf('--foto-arco');
  if (photo >= 0 && photo + 1 < args.length) {
    BowPhoto.dir = args[photo + 1];
    TestMode.on = true;
  }
  // `--foto-armas <carpeta>`: lo mismo con reposo, golpe y bloqueo de
  // cada arma y herramienta (§18.23).
  // `--foto-mano <carpeta>`: cada arma mirando al suelo (§18.27).
  final ground = args.indexOf('--foto-mano');
  if (ground >= 0 && ground + 1 < args.length) {
    BowPhoto.dir = args[ground + 1];
    BowPhoto.ground = true;
    TestMode.on = true;
  }
  // `--foto-balde <carpeta>`: el balde colgado del asa (§18.28).
  final bucket = args.indexOf('--foto-balde');
  if (bucket >= 0 && bucket + 1 < args.length) {
    BowPhoto.dir = args[bucket + 1];
    BowPhoto.bucket = true;
    TestMode.on = true;
  }
  // `--foto-flecha <carpeta>`: la flecha con física y el fuego
  // (`combate.md` §18.30, `fuego.md`).
  final arrow = args.indexOf('--foto-flecha');
  if (arrow >= 0 && arrow + 1 < args.length) {
    ArrowPhoto.dir = args[arrow + 1];
    // `--foto-flecha-tiers`: clavadas desde 3 ángulos y 2 tiers de arco.
    ArrowPhoto.tiers = args.contains('--foto-flecha-tiers');
    TestMode.on = true;
  }
  // `--foto-hechizos <carpeta>`: cada hechizo en carga, disparo e
  // impacto (`combate.md` §18.31).
  final spells = args.indexOf('--foto-hechizos');
  if (spells >= 0 && spells + 1 < args.length) {
    SpellPhoto.dir = args[spells + 1];
    TestMode.on = true;
  }
  final arms = args.indexOf('--foto-armas');
  if (arms >= 0 && arms + 1 < args.length) {
    BowPhoto.dir = args[arms + 1];
    BowPhoto.weapons = true;
    TestMode.on = true;
  }
  // `--foto-titanes <carpeta>`: vistas fijas de los titanes (el lomo a
  // pie, desde 300 u, desde abajo y la sombra; `colosales.md` §12.7).
  final titans = args.indexOf('--foto-titanes');
  if (titans >= 0 && titans + 1 < args.length) {
    ColossusController.photoDir = args[titans + 1];
    if (ColossusController.campPhotos) {
      TrailerCapture.dir = ColossusController.photoDir;
    }
    ColossusController.crossPhoto = args.contains('--foto-titan-cruza');
    ColossusController.planetPhotos =
        args.contains('--foto-titanes-planeta') ||
        ColossusController.crossPhoto;
    // Cielo despejado: se juzgan siluetas (`fauna_por_planeta.md` §7.1).
    if (ColossusController.planetPhotos) WeatherRig.photoCoverage = 0.04;
    TestMode.on = true;
  }
  // `--foto-titan-sol <carpeta>`: la Manta delante del sol y su sombra
  // proyectada (`colosales.md` §12.7).
  final titanSun = args.indexOf('--foto-titan-sol');
  if (titanSun >= 0 && titanSun + 1 < args.length) {
    ColossusController.photoDir = args[titanSun + 1];
    ColossusController.sunPhotos = true;
    // Cielo despejado: que ninguna nube tape la sombra ni el cuerpo.
    WeatherRig.photoCoverage = 0.04;
    TestMode.on = true;
  }
  // `--sombra-titan-roja`: la sombra del titán en el suelo en rojo puro.
  TitanGroundShadow.debugRed = args.contains('--sombra-titan-roja');
  // `--sombra-titan-suave`: la sombra del suelo con el perfil de antes.
  TitanGroundShadow.oldProfile = args.contains('--sombra-titan-suave');
  // `--sombra-agua N`: la sombra en el agua (0 sin, 1 color, 2 y brillo).
  final waterShade = args.indexOf('--sombra-agua');
  if (waterShade >= 0 && waterShade + 1 < args.length) {
    TitanGroundShadow.waterStage =
        int.tryParse(args[waterShade + 1]) ?? TitanGroundShadow.waterStage;
  }
  // `--neblina-titan N`: etapa de la neblina a la sombra de un titán
  // (0: como antes; fotos lado a lado, `colosales.md` §12.3).
  final hazeCut = args.indexOf('--neblina-titan');
  if (hazeCut >= 0 && hazeCut + 1 < args.length) {
    WorldGame.titanHazeStage =
        int.tryParse(args[hazeCut + 1]) ?? WorldGame.titanHazeStage;
  }
  // `--foto-rocas <carpeta>`: vistas fijas de las piedras cerca del
  // inicio (`scenery_v2.md` §20.4).
  final rocks = args.indexOf('--foto-rocas');
  if (rocks >= 0 && rocks + 1 < args.length) {
    RockPhoto.dir = args[rocks + 1];
    TestMode.on = true;
  }
  // `--foto-losa <carpeta>`: pegado a la losa más grande, a pie en 1.ª y
  // 3.ª persona (`scenery_v2.md` §20.6).
  final slab = args.indexOf('--foto-losa');
  if (slab >= 0 && slab + 1 < args.length) {
    RockPhoto.dir = SlabPhoto.dir = args[slab + 1];
    TestMode.on = true;
  }
  // `--foto-muneco <carpeta>`: el muñeco de brazo del tutorial de
  // combate: la diana de frente, el aviso del brazo y la esquiva
  // (`tutorial_combate.md` §3).
  final muneco = args.indexOf('--foto-muneco');
  if (muneco >= 0 && muneco + 1 < args.length) {
    MunecoPhoto.dir = args[muneco + 1];
    TestMode.on = true;
    MunecoPhoto.start();
  }
  // `--foto-tala <carpeta>`: tala el árbol más grueso del inicio y saca
  // la muesca, la caída y el botín (`recursos.md` §5.11).
  final tala = args.indexOf('--foto-tala');
  if (tala >= 0 && tala + 1 < args.length) {
    TalaPhoto.dir = args[tala + 1];
    final kind = args.indexOf('--foto-tala-especie');
    if (kind >= 0 && kind + 1 < args.length) {
      TalaPhoto.kind = PlantKind.values.asNameMap()[args[kind + 1]];
    }
    // `--foto-tala-altura 0.4`: mira para pegarle a esa altura (§5.13).
    final at = args.indexOf('--foto-tala-altura');
    if (at >= 0 && at + 1 < args.length) {
      TalaPhoto.hitAt = double.tryParse(args[at + 1]);
    }
    TestMode.on = true;
    TalaPhoto.start();
  }
  // `--foto-filo <carpeta>`: el filo del hacha tocando el tronco de
  // verdad (`recursos.md` §5.17).
  final filo = args.indexOf('--foto-filo');
  if (filo >= 0 && filo + 1 < args.length) {
    FiloPhoto.dir = args[filo + 1];
    TestMode.on = true;
    FiloPhoto.start();
  }
  // `--foto-hacha <carpeta>`: el filo que se ve en 1.ª persona contra la
  // corteza (`recursos.md` §5.18).
  final hacha = args.indexOf('--foto-hacha');
  if (hacha >= 0 && hacha + 1 < args.length) {
    HachaPhoto.dir = args[hacha + 1];
    TestMode.on = true;
    HachaPhoto.start();
  }
  // `--foto-dev <carpeta>`: la pantalla de mundos y el panel de
  // herramientas de desarrollo (`herramientas_dev.md` §7).
  final devPhoto = args.indexOf('--foto-dev');
  if (devPhoto >= 0 && devPhoto + 1 < args.length) {
    WorldPage.devPhotoDir = args[devPhoto + 1];
    TestMode.on = true;
  }
  // `--foto-piedra <carpeta>`: pica la piedra mediana más cercana al
  // inicio y saca antes, a medio picar, partiéndose y el botín
  // (`recursos.md` §5.12).
  final piedra = args.indexOf('--foto-piedra');
  if (piedra >= 0 && piedra + 1 < args.length) {
    PiedraPhoto.dir = args[piedra + 1];
    PiedraPhoto.big = args.contains('--foto-piedra-grande');
    TestMode.on = true;
    PiedraPhoto.start();
  }
  // `--foto-flora <carpeta>`: el sauce (cerca, de lado, lejos y junto a
  // otro árbol), una planta de luz de noche y nenúfares
  // (`scenery_v2.md` §21–22, `water.md` §13).
  final flora = args.indexOf('--foto-flora');
  if (flora >= 0 && flora + 1 < args.length) {
    FloraPhoto.dir = args[flora + 1];
    TestMode.on = true;
    FloraPhoto.start();
  }
  // `--foto-bosque <carpeta>`: pinos, arbustos, rocas y un árbol con
  // viento fuerte, para comparar antes y después (`scenery_v2.md` §24).
  final bosque = args.indexOf('--foto-bosque');
  if (bosque >= 0 && bosque + 1 < args.length) {
    BosquePhoto.dir = args[bosque + 1];
    // `--roble`: la secuencia del roble nuevo (§26.5) en vez de pinos.
    BosquePhoto.oaks = args.contains('--roble');
    if (args.contains('--pino')) BosquePhoto.species = PlantKind.pine;
    // `--especie birch`: la secuencia de distancias sobre otra especie.
    final especie = args.indexOf('--especie');
    if (especie >= 0 && especie + 1 < args.length) {
      BosquePhoto.species =
          PlantKind.values.asNameMap()[args[especie + 1]] ??
          BosquePhoto.species;
    }
    final steps = args.indexOf('--distancias');
    if (steps >= 0 && steps + 1 < args.length) {
      BosquePhoto.steps = [
        for (final s in args[steps + 1].split(',')) double.parse(s),
      ];
    }
    // `--normales-copa`: las hojas de plano pintan su normal como color.
    SceneryRenderer.debugNormals = args.contains('--normales-copa');
    SceneryRenderer.debugFacing = args.contains('--facing-copa');
    SceneryRenderer.noSingleLeaves = args.contains('--sin-hojas-sueltas');
    TestMode.on = true;
    BosquePhoto.start();
  }
  // `--foto-pareja <carpeta>`: un roble y un abedul juntos en la pradera,
  // de día y de noche (`vegetacion_matematica.md` §3.16).
  final pareja = args.indexOf('--foto-pareja');
  if (pareja >= 0 && pareja + 1 < args.length) {
    ParejaPhoto.dir = args[pareja + 1];
    TestMode.on = true;
    ParejaPhoto.start();
  }
  // `--foto-copa <carpeta>`: el sol a través de una copa, mirando desde
  // abajo (`vegetacion_matematica.md` §3.17).
  final copa = args.indexOf('--foto-copa');
  if (copa >= 0 && copa + 1 < args.length) {
    CopaPhoto.dir = args[copa + 1];
    TestMode.on = true;
    CopaPhoto.start();
  }
  // `--olas N`: hasta qué etapa van las olas (`water.md` §19).
  final sea = args.indexOf('--olas');
  if (sea >= 0 && sea + 1 < args.length) {
    SeaWaves.stage = int.tryParse(args[sea + 1]) ?? SeaWaves.stage;
  }
  // `--foto-olas <carpeta>`: el mar abierto, etapa por etapa, desde los
  // mismos lugares (`water.md` §19.3).
  final olas = args.indexOf('--foto-olas');
  if (olas >= 0 && olas + 1 < args.length) {
    OlasPhoto.dir = args[olas + 1];
    TestMode.on = true;
    OlasPhoto.start();
  }
  // `--foto-doma <carpeta>`: patos junto al viajero y una acuática domada
  // de punta a punta, nadando (`criaturas.md` §6.1.1).
  final doma = args.indexOf('--foto-doma');
  if (doma >= 0 && doma + 1 < args.length) {
    DomaPhoto.dir = args[doma + 1];
    // `--jinete 40,42,87,27`: montado en esas especies (§7.3.7–§7.3.8).
    final jinete = args.indexOf('--jinete');
    if (jinete >= 0 && jinete + 1 < args.length) {
      DomaPhoto.riders = [
        for (final n in args[jinete + 1].split(',')) int.parse(n.trim()),
      ];
    }
    TestMode.on = true;
    DomaPhoto.start();
  }
  // `--foto-montura-quieta <carpeta> [--segundos 300] [--jinete 40]`:
  // montado sin tocar nada (3 min, o lo que diga `--segundos`) en una de
  // tierra y en dos de agua junto a la orilla, o en las de `--jinete`
  // (`criaturas.md` §7.3.8): fotos cada 30 s y el rumbo, la silla y la
  // columna cada 1 s.
  final quieta = args.indexOf('--foto-montura-quieta');
  if (quieta >= 0 && quieta + 1 < args.length) {
    DomaPhoto.dir = args[quieta + 1];
    // La de tierra primero: después de guardar una de agua, V no la sacaba.
    final only = args.indexOf('--jinete');
    DomaPhoto.riders = only >= 0 && only + 1 < args.length
        ? [for (final n in args[only + 1].split(',')) int.parse(n.trim())]
        : [40, 27, 25];
    final secs = args.indexOf('--segundos');
    RiderPhoto.idleSeconds = secs >= 0 && secs + 1 < args.length
        ? double.tryParse(args[secs + 1]) ?? 180
        : 180;
    TestMode.on = true;
    DomaPhoto.start();
  }
  // `--foto-salto <carpeta> [--jinete 40,46,21]`: montado, salta quieto y
  // corriendo; el mundo se congela en cada instante del salto para la foto
  // de lado (`criaturas.md` §4.3.2).
  final salto = args.indexOf('--foto-salto');
  if (salto >= 0 && salto + 1 < args.length) {
    DomaPhoto.dir = args[salto + 1];
    final only = args.indexOf('--jinete');
    DomaPhoto.riders = only >= 0 && only + 1 < args.length
        ? [for (final n in args[only + 1].split(',')) int.parse(n.trim())]
        : [40, 46, 21];
    RiderPhoto.jumpMode = true;
    TestMode.on = true;
    DomaPhoto.start();
  }
  // `--foto-doma-clara <carpeta>`: la doma que se entiende, de principio
  // a fin, con una salvaje curiosa en un llano (`criaturas.md` §17.10.6).
  final clara = args.indexOf('--foto-doma-clara');
  if (clara >= 0 && clara + 1 < args.length) {
    DomaPhoto.dir = args[clara + 1];
    DomaClaraPhoto.on = true;
    TestMode.on = true;
    DomaPhoto.start();
  }
  // `--foto-monturas <carpeta>`: domar con su comida, el Códice con la
  // pista y la estamina de la montura (`loop_criaturas.md` §4.2).
  final monturas = args.indexOf('--foto-monturas');
  if (monturas >= 0 && monturas + 1 < args.length) {
    MonturasPhoto.on = args[monturas + 1];
    MonturasPhoto.alas = args.contains('--alas');
    TestMode.on = true;
    MonturasPhoto.start();
  }
  // `--foto-vuelo <carpeta>`: una montura del planeta que vuela con
  // jinete despega, sube, va a su crucero y aterriza (`criaturas.md` §20.3).
  final vuelo = args.indexOf('--foto-vuelo');
  if (vuelo >= 0 && vuelo + 1 < args.length) {
    VueloPhoto.on = args[vuelo + 1];
    VueloPhoto.glide = args.contains('--planeo');
    VueloPhoto.stand = args.contains('--parado');
    final parte = args.indexOf('--parte');
    if (parte >= 0 && parte + 1 < args.length) {
      VueloPhoto.part = GlidePart.values.byName(args[parte + 1]);
    }
    final especie = args.indexOf('--especie');
    if (especie >= 0 && especie + 1 < args.length) {
      VueloPhoto.species = args[especie + 1];
    }
    TestMode.on = true;
    VueloPhoto.start();
  }
  // `--silueta`: las criaturas y la fauna en negro plano (juzgar el
  // contorno, `fauna_por_planeta.md` §6).
  if (args.contains('--silueta')) CreatureModel.silhouette = true;
  // `--foto-cuerpos <carpeta>`: 12 criaturas de lado y de tres cuartos,
  // para la hoja de proporciones (`criaturas.md` §19.5).
  final cuerpos = args.indexOf('--foto-cuerpos');
  if (cuerpos >= 0 && cuerpos + 1 < args.length) {
    DomaPhoto.dir = args[cuerpos + 1];
    CuerposPhoto.on = true;
    CuerposPhoto.trot = args.contains('--trote');
    // `--foto-cuerpos-especies 79,72,38`: otras especies que las de la hoja.
    // `--foto-planetas 20261214,777001`: las generadas de cada semilla
    // (`fauna_por_planeta.md` §6).
    final planets = args.indexOf('--foto-planetas');
    if (planets >= 0 && planets + 1 < args.length) {
      CuerposPhoto.planetSeeds = [
        for (final s in args[planets + 1].split(',')) int.parse(s),
      ];
    }
    final pick = args.indexOf('--foto-cuerpos-especies');
    if (pick >= 0 && pick + 1 < args.length) {
      CuerposPhoto.species = [
        for (final s in args[pick + 1].split(',')) int.parse(s.trim()),
      ];
    }
    TestMode.on = true;
    DomaPhoto.start();
  }
  // `--foto-mano-quieta <carpeta>`: bayas y pez en la mano, el aviso de
  // doma con su botón y la mano quieta al saltar (`primera_persona.md`
  // §12).
  final mano = args.indexOf('--foto-mano-quieta');
  if (mano >= 0 && mano + 1 < args.length) {
    ManoPhoto.on = args[mano + 1];
    TestMode.on = true;
    ManoPhoto.start();
  }
  // `--foto-caida <carpeta>`: fijar la fogata con R, caer 25 m y reaparecer
  // en la fogata (`loop_criaturas.md` §14.1).
  final caida = args.indexOf('--foto-caida');
  if (caida >= 0 && caida + 1 < args.length) {
    CaidaPhoto.on = args[caida + 1];
    TestMode.on = true;
    CaidaPhoto.start();
  }
  // `--foto-semillas <carpeta>`: plantar una bellota, sus etapas y talar
  // el adulto (`recursos.md` §5.16).
  final semillas = args.indexOf('--foto-semillas');
  if (semillas >= 0 && semillas + 1 < args.length) {
    SemillasPhoto.on = args[semillas + 1];
    TestMode.on = true;
    SemillasPhoto.start();
  }
  // `--foto-comida-clic <carpeta>`: bayas en tierra y un pez nadando con el
  // clic de verdad; sube la confianza y no hay pelea (§17.10.4).
  final comida = args.indexOf('--foto-comida-clic');
  if (comida >= 0 && comida + 1 < args.length) {
    ComidaClicPhoto.on = args[comida + 1];
    TestMode.on = true;
    ComidaClicPhoto.start();
  }
  // `--foto-vadeo <carpeta>`: caminar, vadear y nadar con la espada en la
  // mano, y la playa a ras del mar (`pesca_y_cocina.md` §5.4.2).
  final vadeo = args.indexOf('--foto-vadeo');
  if (vadeo >= 0 && vadeo + 1 < args.length) {
    VadeoPhoto.dir = args[vadeo + 1];
    TestMode.on = true;
    VadeoPhoto.start();
  }
  // `--foto-nado <carpeta>`: flotar, bucear a pie, el oxígeno y el pez a
  // mano (`pesca_y_cocina.md` §5.2–§5.5, §11).
  final nado = args.indexOf('--foto-nado');
  if (nado >= 0 && nado + 1 < args.length) {
    NadoPhoto.dir = args[nado + 1];
    TestMode.on = true;
    NadoPhoto.start();
  }
  // `--foto-ave <carpeta>`: el ave posada y el viajero en 3.ª y 1.ª
  // persona, de día y de noche (`rendimiento.md` §4.5).
  final ave = args.indexOf('--foto-ave');
  if (ave >= 0 && ave + 1 < args.length) {
    BirdPhoto.dir = args[ave + 1];
    TestMode.on = true;
    BirdPhoto.start();
  }
  // `--foto-correr <carpeta>`: arrancar, girar, saltar, frenar y rodar a
  // pie con inercia (`flight.md` «Momentum a pie»).
  final hilos = args.indexOf('--foto-hilos');
  if (hilos >= 0 && hilos + 1 < args.length) {
    HilosPhoto.dir = args[hilos + 1];
    TestMode.on = true;
    HilosPhoto.start();
  }
  // `--foto-templo <carpeta>`: recorre el templo más cercano
  // (`mazmorras.md`).
  final golpe = args.indexOf('--foto-golpe');
  if (golpe >= 0 && golpe + 1 < args.length) {
    GolpePhoto.dir = args[golpe + 1];
    TestMode.on = true;
    GolpePhoto.start();
  }
  // `--foto-energia <carpeta>`: molino, hilo, taladro y horno sobre una veta
  // (`energia_y_maquinas.md` §12).
  final energia = args.indexOf('--foto-energia');
  if (energia >= 0 && energia + 1 < args.length) {
    EnergiaPhoto.dir = args[energia + 1];
    TestMode.on = true;
    EnergiaPhoto.start();
  }
  // `--foto-postes <carpeta>`: postes y piso arrastrados con el martillo
  // en una ladera brava, y la copia pegada (`construccion_v3.md` §13).
  final postes = args.indexOf('--foto-postes');
  if (postes >= 0 && postes + 1 < args.length) {
    PostesPhoto.dir = args[postes + 1];
    TestMode.on = true;
    PostesPhoto.start();
  }
  // `--foto-obra-grande <carpeta>`: una torre del hilo de punta a punta
  // (`obras_grandes.md` §8).
  final obraGrande = args.indexOf('--foto-obra-grande');
  if (obraGrande >= 0 && obraGrande + 1 < args.length) {
    ObraPhoto.dir = args[obraGrande + 1];
    TestMode.on = true;
    ObraPhoto.start();
  }
  // `--foto-cintas <carpeta>`: una línea de cintas tendida a mano
  // (`cintas.md` §10).
  final cintas = args.indexOf('--foto-cintas');
  if (cintas >= 0 && cintas + 1 < args.length) {
    CintasPhoto.dir = args[cintas + 1];
    TestMode.on = true;
    CintasPhoto.start();
  }
  final templo = args.indexOf('--foto-templo');
  if (templo >= 0 && templo + 1 < args.length) {
    TemploPhoto.dir = args[templo + 1];
    TestMode.on = true;
    TemploPhoto.start();
  }
  // `--foto-balsa <carpeta>`: armar una balsa, remar, izar la vela y
  // soplar (`balsa_y_viento.md` §9).
  final balsa = args.indexOf('--foto-balsa');
  if (balsa >= 0 && balsa + 1 < args.length) {
    BalsaPhoto.dir = args[balsa + 1];
    TestMode.on = true;
    BalsaPhoto.start();
  }
  // Los guiones de antes doman con H, sin montarla.
  WildRide.off = args.contains('--foto-doma') ||
      args.contains('--foto-doma-clara') ||
      args.contains('--foto-monturas');
  // `--foto-doma-ganada <carpeta>`: aguantar encima a una de tierra, de
  // agua, una alada y el ave del inicio (`doma_ganada.md`).
  final ganada = args.indexOf('--foto-doma-ganada');
  if (ganada >= 0 && ganada + 1 < args.length) {
    DomaGanadaPhoto.dir = args[ganada + 1];
    TestMode.on = true;
    DomaGanadaPhoto.start();
  }
  final correr = args.indexOf('--foto-correr');
  if (correr >= 0 && correr + 1 < args.length) {
    CorrerPhoto.dir = args[correr + 1];
    TestMode.on = true;
    CorrerPhoto.start();
  }
  // `--foto-tension <carpeta>`: la caña con tensión a cada lado, el cruce
  // y la 1.ª persona (`pesca_y_cocina.md` §4.2.10).
  // `--foto-cocina <carpeta>`: la brocheta, la olla y el plato a la
  // montura (`pesca_y_cocina.md` §6.7).
  final cocina = args.indexOf('--foto-cocina');
  if (cocina >= 0 && cocina + 1 < args.length) {
    CocinaPhoto.on = args[cocina + 1];
    TestMode.on = true;
    CocinaPhoto.start();
  }
  final tension = args.indexOf('--foto-tension');
  if (tension >= 0 && tension + 1 < args.length) {
    TensionPhoto.dir = args[tension + 1];
    // `--sedal-viejo`: el sedal de antes de la pesca v3, para comparar.
    FishingLine.legacy = args.contains('--sedal-viejo');
    TestMode.on = true;
    TensionPhoto.start();
  }
  // `--foto-codice <carpeta>`: pistas, Códice y Diario (`codice_v2.md`).
  final codiceShot = args.indexOf('--foto-codice');
  if (codiceShot >= 0 && codiceShot + 1 < args.length) {
    CodicePhoto.dir = args[codiceShot + 1];
    TestMode.on = true;
    CodicePhoto.start();
  }
  // `--foto-guia <carpeta>`: el inicio y los avisos de primera vez
  // (`guia.md` §5).
  final guideShot = args.indexOf('--foto-guia');
  if (guideShot >= 0 && guideShot + 1 < args.length) {
    GuidePhoto.dir = args[guideShot + 1];
    GuidePhoto.start();
  }
  // `--foto-recetas <carpeta>`: la mochila con la lista de recetas, sin
  // buscar y buscando (`inventario.md` §2.1).
  final recipesShot = args.indexOf('--foto-recetas');
  if (recipesShot >= 0 && recipesShot + 1 < args.length) {
    RecipePhoto.dir = args[recipesShot + 1];
    TestMode.on = true;
    RecipePhoto.start();
  }
  // `--foto-tiers <carpeta>`: las herramientas de tier, sus recetas y la
  // barra de saciedad (`progresion_y_automatizacion.md` §2.2, §3.1).
  // `--foto-fauna <carpeta>`: cada animal de lado junto al viajero
  // (`fauna_por_planeta.md` §8.2).
  // `--rebano <carpeta>`: 20 animales sueltos a la vista, mide los
  // cuadros (`fauna_por_planeta.md` §6); `--sin-cuerpos`, sin esqueleto.
  FaunaBodies.off = args.contains('--sin-cuerpos');
  final herd = args.indexOf('--rebano');
  if (herd >= 0 && herd + 1 < args.length) {
    HerdBench.on = args[herd + 1];
    TestMode.on = true;
    HerdBench.start();
  }
  final faunaShot = args.indexOf('--foto-fauna');
  if (faunaShot >= 0 && faunaShot + 1 < args.length) {
    FaunaPhoto.on = args[faunaShot + 1];
    FaunaPhoto.trot = args.contains('--trote');
    FaunaPhoto.flee = args.contains('--huida');
    TestMode.on = true;
    FaunaPhoto.start();
  }
  // `--foto-pulido <carpeta>`: la marca de las que te pueden atacar y la
  // alada que te alcanza volando (`criaturas.md` §5.2.3, §17.13.1).
  final pulidoShot = args.indexOf('--foto-pulido');
  if (pulidoShot >= 0 && pulidoShot + 1 < args.length) {
    PulidoPhoto.on = args[pulidoShot + 1];
    TestMode.on = true;
    PulidoPhoto.start();
  }
  // `--foto-equipo <carpeta>`: «Equipo de tu criatura» con el ave y con
  // la compañera (`fauna_por_planeta.md` §5).
  final gearShot = args.indexOf('--foto-equipo');
  if (gearShot >= 0 && gearShot + 1 < args.length) {
    GearPhoto.dir = args[gearShot + 1];
    TestMode.on = true;
    GearPhoto.start();
  }
  final tiersShot = args.indexOf('--foto-tiers');
  if (tiersShot >= 0 && tiersShot + 1 < args.length) {
    TiersPhoto.dir = args[tiersShot + 1];
    TestMode.on = true;
    TiersPhoto.start();
  }
  // `--foto-estaciones <carpeta>`: arma un taller con las cinco estaciones
  // trabajando y pasa por sus vistas (`estaciones.md` §6).
  final stations = args.indexOf('--foto-estaciones');
  if (stations >= 0 && stations + 1 < args.length) {
    StationController.photoDir = args[stations + 1];
    TestMode.on = true;
  }
  // `--prueba-obra [carpeta]`: arma la obra de prueba delante, la recorre
  // a pie y montado, escribe `prueba_obra.txt` y pasa por tres vistas
  // (`construccion.md` §7.2).
  final yard = args.indexOf('--prueba-obra');
  if (yard >= 0) {
    BuildingController.probe = true;
    if (yard + 1 < args.length && !args[yard + 1].startsWith('--')) {
      BuildingController.probeDir = args[yard + 1];
    }
    TestMode.on = true;
  }
  // `--prueba-casas <carpeta>`: arma las casas de `aldeas_y_liga.md` §17
  // en el terreno y las fotografía de los dos lados.
  final town = args.indexOf('--prueba-casas');
  if (town >= 0 && town + 1 < args.length) {
    BuildingController.probe = true;
    BuildingController.townProbe = true;
    BuildingController.probeDir = args[town + 1];
    TestMode.on = true;
  }
  // `--foto-casas <carpeta>`: 3 casas en ladera de frente y de lado, con
  // FPS (`aldeas_y_liga.md` §14.11).
  final casas = args.indexOf('--foto-casas');
  if (casas >= 0 && casas + 1 < args.length) {
    CasasPhoto.dir = args[casas + 1];
    TestMode.on = true;
  }
  // `--foto-pueblo <carpeta>`: el pueblo de piezas, la plaza, una puerta,
  // el interior y un aldeano entrando (`aldeas_y_liga.md` §16.9).
  final pueblo = args.indexOf('--foto-pueblo');
  if (pueblo >= 0 && pueblo + 1 < args.length) {
    PuebloPhoto.dir = args[pueblo + 1];
    // Las fotos de la comparación (§10.8), sin el director del tráiler.
    if (Platform.environment['ALAS_ALDEA_AB'] != null ||
        Platform.environment['ALAS_FOTO_CASAS'] == '1') {
      TrailerCapture.dir = PuebloPhoto.dir;
    }
    TestMode.on = true;
  }
  // `--prueba-recluta <carpeta>`: invita a un aldeano a la base de punta a
  // punta y lo mira trabajar (`aldeas_y_liga.md` §15.7).
  final recruit = args.indexOf('--prueba-recluta');
  if (recruit >= 0 && recruit + 1 < args.length) {
    RecruitProbe.dir = args[recruit + 1];
    TestMode.on = true;
  }
  // `--prueba-puestos <carpeta>`: la leñera, los hornos y la cadena de la
  // fase B (`progresion_y_automatizacion.md` §4).
  final posts = args.indexOf('--prueba-puestos');
  if (posts >= 0 && posts + 1 < args.length) {
    PostsProbe.dir = args[posts + 1];
    TestMode.on = true;
  }
  // `--prueba-aplanar [carpeta]`: nivela una ladera de pasto con el pico,
  // ara una huerta encima y pasa por tres vistas (`picar.md` §12).
  final flat = args.indexOf('--prueba-aplanar');
  if (flat >= 0) {
    DigController.probe = true;
    if (flat + 1 < args.length && !args[flat + 1].startsWith('--')) {
      DigController.probeDir = args[flat + 1];
    }
    TestMode.on = true;
  }
  // `--foto-cueva <carpeta>`: una caverna con poza, cascada y flores, y
  // un pozo hacia abajo que da con mena (`picar.md` §15.3).
  final cave = args.indexOf('--foto-cueva');
  if (cave >= 0 && cave + 1 < args.length) {
    DigController.cavePhotoDir = args[cave + 1];
    TestMode.on = true;
  }
  // `--prueba-mundos <carpeta>`: crea dos mundos y va y viene entre ellos
  // sin cerrar el juego, con fotos, FPS y memoria (`mundos.md` §8.6).
  final worldsProbe = args.indexOf('--prueba-mundos');
  if (worldsProbe >= 0 && worldsProbe + 1 < args.length) {
    WorldSwitchProbe.dir = args[worldsProbe + 1];
    TestMode.on = true;
  }
  // `--prueba-rendimiento <carpeta> [--minutos N]`: juega sola y mide
  // FPS y memoria cada 30 s (`rendimiento.md` §9.3).
  final perf = args.indexOf('--prueba-rendimiento');
  if (perf >= 0 && perf + 1 < args.length) {
    PerfProbe.dir = args[perf + 1];
    final min = args.indexOf('--minutos');
    if (min >= 0 && min + 1 < args.length) {
      PerfProbe.minutes = double.tryParse(args[min + 1]) ?? PerfProbe.minutes;
    }
    MemLog.enabled = true;
    TestMode.on = true;
  }
  // `--entrar`: sin la pantalla de inicio (pruebas con teclas reales).
  WorldPage.autoEnter = args.contains('--entrar');
  // `--cuadro-lento <ms>`: cada cuadro tarda eso de más, como una PC
  // lenta; prueba de teclas sin cola (`ui.md` §13.8.1).
  final slow = args.indexOf('--cuadro-lento');
  if (slow >= 0 && slow + 1 < args.length) {
    WorldGame.slowFrameMs = int.tryParse(args[slow + 1]) ?? 0;
  }
  // `--prueba-lomo`: la prueba del lomo de los titanes al cargar
  // (`colosales.md` §12.6.2), a `prueba_lomo.txt`.
  if (args.contains('--prueba-lomo')) {
    ColossusController.deckProbe = true;
    TestMode.on = true;
  }
  // `--sin-mapa`: sin cartografía, minimapa ni haces (medir A/B,
  // `mapa_y_marcas.md` §8).
  MapController.off = args.contains('--sin-mapa');
  // Carreras y liga en pausa (dueño 2026-12-11): `--con-carreras` y
  // `--con-liga` las muestran para probar.
  Paused.races = !args.contains('--con-carreras');
  Paused.league = !args.contains('--con-liga');
  // `--foto-mapa <carpeta>`: minimapa, mapa grande, catalejo y haz
  // (`mapa_y_marcas.md` §9).
  final mapShots = args.indexOf('--foto-mapa');
  if (mapShots >= 0 && mapShots + 1 < args.length) {
    MapPhoto.dir = args[mapShots + 1];
    TestMode.on = true;
    MapPhoto.start();
  }
  // `--prueba-temblor`: mide el temblor del viajero quieto en el lomo de
  // tres titanes y escribe prueba_temblor.txt (`colosales.md` §12.6.3).
  if (args.contains('--prueba-temblor')) {
    ColossusController.jitterProbe = true;
    TestMode.on = true;
  }
  // `--temblor-viejo`: el titán se mueve después de dibujar al viajero,
  // como antes (para comparar).
  WorldGame.lateColossus = args.contains('--temblor-viejo');
  // `--foto-nubes <carpeta>`: una nube cruzando un cerro (tres fotos
  // seguidas), de lejos y la capa alta (`clouds.md` §13.1).
  final cloudShots = args.indexOf('--foto-nubes');
  if (cloudShots >= 0 && cloudShots + 1 < args.length) {
    CloudPhoto.dir = args[cloudShots + 1];
    TestMode.on = true;
  }
  // `--foto-rafaga <carpeta>`: una ráfaga pasando por el prado, cinco
  // fotos (`clima.md` §11.5).
  final gustShots = args.indexOf('--foto-rafaga');
  if (gustShots >= 0 && gustShots + 1 < args.length) {
    WindPhoto.dir = args[gustShots + 1];
    TestMode.on = true;
  }
  // `--foto-lagos <carpeta>`: el lago del tráiler y tres con cascada,
  // desde la orilla y desde el aire (`worldgen.md` §13.3).
  final lakeShots = args.indexOf('--foto-lagos');
  if (lakeShots >= 0 && lakeShots + 1 < args.length) {
    LakePhoto.dir = args[lakeShots + 1];
    TestMode.on = true;
    LakePhoto.start();
  }
  // `--foto-cielo <carpeta>`: el sol de día, al atardecer y al ponerse, y
  // las estrellas y la luna (`lighting.md`, «Sol de verdad y estrellas»).
  final skyShots = args.indexOf('--foto-cielo');
  if (skyShots >= 0 && skyShots + 1 < args.length) {
    SkyPhoto.dir = args[skyShots + 1];
    TestMode.on = true;
  }
  // `--video-trailer [carpeta] [--fotos]`: el tráiler de ~30 s que corre
  // solo, sin HUD, en Alta y despejado (`trailer.md`). Con
  // `--video-cuadros <carpeta>`, a paso fijo y guardando cada cuadro y el
  // audio (§6).
  String? argAfter(int i) =>
      i >= 0 && i + 1 < args.length && !args[i + 1].startsWith('--')
      ? args[i + 1]
      : null;
  final trailer = args.indexOf('--video-trailer');
  final frames = argAfter(args.indexOf('--video-cuadros'));
  if (trailer >= 0 || frames != null) {
    TrailerDirector.on = true;
    TrailerDirector.dir = argAfter(trailer) ?? frames;
    TrailerDirector.shots = args.contains('--fotos');
    // `--espejo`: en vez del tráiler, la prueba del espejo de los lagos
    // (`water.md` §14): fotos en calma, sin espejo y con viento, y sus ms.
    TrailerDirector.mirrorTest =
        args.contains('--espejo') || args.contains('--espejo-mar');
    TrailerDirector.seaTest = args.contains('--espejo-mar');
    // `--vuelo-sonido`: 60 s de vuelo sobre el agua (`audio.md` §10.9.4).
    TrailerDirector.soundFlight = args.contains('--vuelo-sonido');
    // `--clip-vuelo`: un vuelo montado, para las redes (§6.1).
    TrailerDirector.flightClip = args.contains('--clip-vuelo');
    // `--toma <a,b>` / `--tomas-fotos`: las tomas de los titanes (§6.2).
    final shot = argAfter(args.indexOf('--toma'));
    TitanClip.stills = args.contains('--tomas-fotos');
    TitanClip.on = shot != null || TitanClip.stills;
    TitanClip.wanted = shot?.split(',') ?? const [];
    TrailerCapture.vertical = args.contains('--vertical');
    if (frames != null) {
      TrailerCapture.dir = frames;
      MusicController.capture = true;
    }
    TestMode.on = true;
    TrailerDirector.start();
  }
  // `--sin-hojas`: sin hojas ni briznas al viento (`clima.md` §11.6).
  LeafDriftRenderer.enabled = !args.contains('--sin-hojas');
  // `--sin-sol` / `--sin-estrellas`: el cielo de antes (comparar).
  CloudRenderer.sunDisc = !args.contains('--sin-sol');
  CloudRenderer.stars = !args.contains('--sin-estrellas');
  // `--sin-capa-alta` / `--nubes-corte-duro`: las nubes de antes, sin la
  // capa alta o cortadas contra los cerros (`clouds.md` §12–13; comparar).
  CloudRenderer.highLayer =
      !args.contains('--sin-capa-alta') && !ColossusController.planetPhotos;
  CloudRenderer.softContact = !args.contains('--nubes-corte-duro');
  // `--sombra-titan-vieja`: la sombra del titán del cielo como antes
  // (comparar, `colosales.md` §12.3).
  ColossusView.oldSkyShadow = args.contains('--sombra-titan-vieja');
  // `--sin-sombra-nubes`: sin la sombra del titán en las nubes (comparar).
  ColossusController.noCloudShadow = args.contains('--sin-sombra-nubes');
  // `--neblina-plana`: la neblina de antes, pareja a toda altura (comparar).
  WorldGame.flatHaze = args.contains('--neblina-plana');
  // En las fotos de armas no sale el ave (§18.24).
  if (BowPhoto.on) WorldGame.hideBird = true;
  // `--prueba` corre con su propio APPDATA: se relanza aislado y este
  // proceso se cierra antes de abrir la ventana.
  if (TestMode.on && await TestSandbox.relaunch(args)) exit(0);
  // El mundo de esta partida (`mundos.md` §4): `--mundo <id>` o el último.
  // Antes de todo lo que lee un guardado.
  Worlds.args = args;
  Worlds.choose(args);
  CoopController.forceLocal = args.contains('--sala-local');
  final player = args.indexOf('--jugador');
  if (player >= 0 && player + 1 < args.length) {
    CoopController.profile = int.tryParse(args[player + 1]) ?? 1;
  }
  // Para probar sin tocar la pantalla de inicio.
  CoopController.autoCreate = args.contains('--crear-sala');
  final join = args.indexOf('--unirse');
  if (join >= 0) {
    CoopController.autoJoin = join + 1 < args.length ? args[join + 1] : 'LOCAL';
  }
  WorldGame.autopilot = args.contains('--prueba-vuelo');
  WorldGame.perfLog = args.contains('--registro');
  WorldGame.loadOnly = args.contains('--solo-carga');
  final titanSeed = args.indexOf('--titanes-semilla');
  if (titanSeed >= 0 && titanSeed + 1 < args.length) {
    WorldGame.titanSeedOverride = int.tryParse(args[titanSeed + 1]);
  }
  final codice = args.indexOf('--codice');
  if (codice >= 0 && codice + 1 < args.length) {
    WorldGame.codexOverride = args[codice + 1] == 'planeta'
        ? CodexMode.planet
        : CodexMode.classic;
  }
  final slice = args.indexOf('--precalentar');
  if (slice >= 0 && slice + 1 < args.length) {
    WorldGame.warmUpSliceUs = int.tryParse(args[slice + 1]) ?? 1;
  }
  final er = args.indexOf('--escala-render');
  if (er >= 0 && er + 1 < args.length) {
    WorldGame.renderScaleFactor = double.tryParse(args[er + 1]) ?? 1;
  }
  final q = args.indexOf('--calidad');
  final fixed = q >= 0 && q + 1 < args.length
      ? QualityMode.parse(switch (args[q + 1]) {
          'alta' => 'high',
          'media' => 'medium',
          'baja' => 'low',
          _ => null,
        })
      : QualityMode.auto;
  // `--calidad` sola fija la calidad (p. ej. con `--solo-carga`); `--medir`
  // sin ella mide en Alta.
  if (fixed != QualityMode.auto) WorldGame.measureQuality = fixed;
  if (args.contains('--medir')) {
    WorldGame.autopilot = true;
    WorldGame.measureQuality ??= QualityMode.high;
  }
  // `ALAS_ALTERNAR=0`: reflejo y sombras lejanas en todos los cuadros
  // (`rendimiento.md` §10.15).
  Scene.alternateFarWork = Platform.environment['ALAS_ALTERNAR'] != '0';
  // `ALAS_COMPARTIR=0`: cada pasada recorta y sube lo suyo (§10.17).
  // `ALAS_PLACA=0`: nada se dibuja entero desde la placa (§10.20).
  if (int.tryParse(Platform.environment['ALAS_PLACA'] ?? '') case final n?) {
    Scene.deviceBudget = n;
  }
  // `ALAS_DIBUJOS=1`: cuánto cuesta dibujar cada rama (§10.20).
  DrawCensus.on = Platform.environment['ALAS_DIBUJOS'] == '1';
  Scene.shareCuts = Platform.environment['ALAS_COMPARTIR'] != '0';
  // `ALAS_RECORRIDO=1`: el motor recorre todos los nodos, como el original,
  // para comparar (`rendimiento.md` §10, etapa 2).
  Node.debugFullPrePass = Platform.environment['ALAS_RECORRIDO'] == '1';
  // `ALAS_RECEPTORES=0`: las sombras sin recortar por lo que se ve.
  debugDisableShadowReceiverCulling =
      Platform.environment['ALAS_RECEPTORES'] == '0';
  // `ALAS_AUDITA=archivo`: en cada cuadro repite el recorrido entero y anota
  // lo que el corto no vio (una vez por nodo).
  if (Platform.environment['ALAS_AUDITA'] case final path?) {
    final seen = <String>{};
    final out = File(path)..writeAsStringSync('audita\n');
    Scene.debugOnPrePassMiss = (node, what) {
      if (seen.length < 300 && seen.add(node)) {
        out.writeAsStringSync('$node | $what\n', mode: FileMode.append);
      }
    };
  }
  // `--sin-sol-hojas`: copas opacas, para medir cuánto cuesta el sol que
  // las atraviesa (`vegetacion_matematica.md` §3.17).
  if (args.contains('--sin-sol-hojas')) SceneryRenderer.leafGlow = 0;
  // `--toma-bosque` (con `--medir`): la cámara quieta en el bosque más
  // tupido, para medir dos ramas en la misma toma (`scenery_v2.md` §26.5).
  if (args.contains('--toma-bosque')) {
    TomaFija.on = true;
    TomaFija.start();
  }
  WorldGame.birdDemo = args.contains('--prueba-ave'); // TEMPORAL
  WorldGame.birdGallery = args.contains('--galeria-aves'); // TEMPORAL
  RaceController.autoStart = args.contains('--prueba-carrera'); // TEMPORAL
  final hour = args.indexOf('--hora');
  if (hour >= 0 && hour + 1 < args.length) {
    WorldGame.startHour = double.tryParse(args[hour + 1]);
  }
  final times = args.indexOf('--tiempos-carga');
  if (times >= 0 && times + 1 < args.length) {
    NativeLoading.timesPath = args[times + 1];
  }
  final voxelLab = args.contains('--parcela');
  // Pantalla completa, ventana o maximizada (`ui.md` §13.3): la primera
  // vez, pantalla completa; `--prueba` y las fotos, en ventana.
  WidgetsFlutterBinding.ensureInitialized();
  // Los trabajadores se crean ya, en la carga: crearlos en pleno juego
  // congela la UI (`rendimiento.md` §9.6.2).
  unawaited(WorkerPool.shared.start());
  unawaited(WorkerPool.heavy.start());
  unawaited(FrameHelper.shared.start());
  DisplayController.live = DisplayController(
    load: CameraSettingsStore.loadDisplay,
    save: CameraSettingsStore.saveDisplay,
  )..start(test: TestMode.on);
  // `--prueba-pantalla <carpeta>`: pasa por cada modo y mide los FPS.
  final probe = args.indexOf('--prueba-pantalla');
  if (probe >= 0 && probe + 1 < args.length) {
    DisplayProbe.on = args[probe + 1];
    DisplayProbe.start();
  }
  runApp(AlasDelReinoApp(voxelLab: voxelLab));
  // `--parcela` no carga el planeta: muestra su ventana enseguida (la de
  // carga del runner espera el aviso, `rendimiento.md` §7.0.1).
  if (voxelLab) unawaited(NativeLoading.ready());
}
