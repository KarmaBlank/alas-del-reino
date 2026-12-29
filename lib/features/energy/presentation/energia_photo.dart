import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/domain/base_grid.dart';
import '../../building/domain/build_materials.dart';
import '../../building/domain/pieces.dart';
import '../../building/presentation/building_controller.dart';
import '../../camp/presentation/camp_controller.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../stations/presentation/station_controller.dart';
import '../../world/presentation/world_game.dart';
import '../domain/energy_items.dart';
import '../domain/energy_state.dart';
import '../domain/vein_field.dart';
import 'energy_controller.dart';

/// `--foto-energia <carpeta>` (`energia_y_maquinas.md` §12) con `--prueba`:
/// va a la veta de cobre más cercana, arma molino, postes, dos taladros,
/// cofre y horno, ata el hilo con la mano y deja trabajar la línea. Lo
/// medido va a `medidas.txt`.
class EnergiaPhoto {
  EnergiaPhoto._();

  static String? dir;
  static EnergiaPhoto? _run;

  static void start() {
    if (dir == null || _run != null) return;
    final run = _run = EnergiaPhoto._();
    unawaited(run._go());
  }

  late WorldGame game;
  double _clock = 0;
  int _frames = 0;
  vm.Vector3? _eye, _look;

  FlightState get _me => game.localState.rider;
  EnergyController get _energy => EnergyController.live!;

  Future<void> _go() async {
    while (CampController.live?.game.loadTimes.containsKey('shaders') != true) {
      await _wait(200);
    }
    game = CampController.live!.game;
    final previous = game.onBuildFrame;
    game.onBuildFrame = (dt) {
      previous?.call(dt);
      _clock += dt;
      _frames++;
      if (_hold case final h?) _aim(h);
      final e = _eye, l = _look;
      if (e != null && l != null) {
        game.followOverride(e, (l - e)..normalize(), 1);
      }
    };
    await _wait(9000);
    if (Platform.environment['WL_RUEDA'] == '1') {
      while (_energy.veins == null) {
        await _wait(100);
      }
      game
        ..setHour(10)
        ..firstPersonView = true;
      await _wheel(_me.position.clone());
      return _write('estado.txt', 'fin');
    }
    try {
      await _all();
    } catch (e, s) {
      _log('FALLÓ: $e\n$s');
    }
    _write('estado.txt', 'fin');
  }

  Future<void> _all() async {
    final camp = CampController.live!, build = BuildingController.live!;
    game
      ..setHour(9.5)
      ..firstPersonView = true;
    game.weather?.windBaseOverride = 0.45;
    if (game.birdOut) game.storeBird();
    if (CreatureController.live?.debugCompanion != null) {
      CreatureController.live!.toggleCompanion();
    }
    while (_energy.veins == null) {
      await _wait(100);
    }
    final field = _energy.veins!, from = _me.position.clone();
    LivingVein? v;
    for (final (x, y, z) in field.cellsNear(from, 2400)) {
      final c = field.at(x, y, z);
      await _wait(1);
      if (c == null || c.kind != VeinKind.cobre) continue;
      if (v == null ||
          c.position.distanceTo(from) < v.position.distanceTo(from)) {
        v = c;
      }
    }
    if (v == null) return _log('Sin veta de cobre.');
    _log('Veta de ${v.kind.label} a ${v.position.distanceTo(from).round()} u, '
        'alto ${v.size.toStringAsFixed(1)} u.');
    final up = v.position.normalized();
    var out = from - v.position;
    out = (out - up * out.dot(up))..normalize();
    // De lejos: ¿llama la atención?
    _stand(v.position + out * 300, -out);
    await _game(8);
    _cam(v.position + out * 300 + up * 1.2, v.position + up * 3);
    await _game(1);
    await _shot('0_a300');
    _stand(v.position + out * 75, -out);
    await _game(9);
    _cam(v.position + out * 75 + up * 1.2, v.position + up * 2);
    await _game(1);
    await _shot('1_lejos');
    _cam(v.position + out * 11 + up * 1.4, v.position + up * v.size * 0.45);
    await _game(1);
    await _shot('2_veta');

    if (Platform.environment['WL_MARTILLO'] == '1') {
      return _byHammer(v, out);
    }

    // La línea: todo en el marco de la base (centro donde estoy parado).
    final stand = v.position + out * (v.radius + 5);
    _stand(stand, -out);
    await _game(1.5);
    final frame = BaseFrame(_me.position.clone(), _me.position.normalized());
    final o = frame.toLocal(v.position);
    final len = math.sqrt(o.x * o.x + o.z * o.z);
    final ux = o.x / len, uz = o.z / len; // hacia la veta
    (double, double) at(double ahead, double side) =>
        (ux * ahead - uz * side, uz * ahead + ux * side);
    final edge = len - v.radius;
    final spots = <(String, double, double)>[
      (Pieces.molino, -10.0, -4.0),
      (Pieces.posteHilo, -3.0, 2.0),
      (Pieces.taladro, edge - 0.7, 0.9),
      (Pieces.taladro, edge - 0.7, -0.9),
      (Pieces.cofre, edge - 2.6, 0.0),
      (Pieces.horno, edge - 3.6, -2.2),
    ];
    final base = build.placeForPhoto([
      for (final (type, a, s) in spots)
        () {
          final (x, z) = at(a, s);
          return (type, x, z, math.atan2(-uz, -ux));
        }(),
    ]);
    if (base == null) return _log('No se pudo armar la obra.');
    final ids = [for (final p in build.state.piecesOf(base)) p.id];
    final [mill, post, drillA, drillB, chest, kiln] = ids;
    _log('Sitios: rueda aquí: '
        '${_energy.siteProblem(Pieces.of(Pieces.ruedaAgua)!, stand)}; '
        'taladro lejos: '
        '${_energy.siteProblem(Pieces.of(Pieces.taladro)!, stand - out * -20)}; '
        'taladro junto: ${_energy.siteProblem(Pieces.of(Pieces.taladro)!, frame.toWorld(at(edge - 0.6, 0).$1, at(edge - 0.6, 0).$2))}.');
    camp.receive({EnergyItems.hilo: 30});
    build.state.chests[chest]!
      ..add('carbon', 20)
      ..add('madera', 10);
    await _game(1);
    final slot =
        camp.inventory.slots.indexWhere((s) => s?.id == EnergyItems.hilo);
    camp.selected.value = slot;
    _log('Hilo en la casilla $slot; sin atar: ${_energy.statusOf(drillA)}.');

    // Atar con la E de verdad, caminando de una a otra.
    _eye = _look = null;
    final before = camp.inventory.count(EnergyItems.hilo);
    for (final (i, id) in [mill, post, drillA, drillA, drillB].indexed) {
      await _tie(id, frame, first: i == 0);
      if (i == 0) {
        // A medio camino con el hilo en la mano.
        final m = _foot(mill), p = _foot(post);
        _stand(m + (p - m) * 0.55, m - p);
        await _game(1);
        _aim(m + frame.up * 2);
        await _game(0.3);
        await _shot('3_hilo_en_mano');
      }
    }
    await _tie(post, frame);
    await _tie(kiln, frame);
    _log('Hilos: ${_energy.state.links.length} tramos, gasté '
        '${before - camp.inventory.count(EnergyItems.hilo)}.');
    if (Platform.environment['WL_FORZAR'] != '1') {
      StationController.live?.requestFromHelper(
          {'k': 'est_pedir', 'i': kiln, 'r': 'lingote_cobre', 'n': 1, 'm': 50});
    }
    camp.selected.value = (slot + 1) % 8;
    await _game(3);
    _report(mill, post, drillA, kiln);

    if (Platform.environment['WL_FORZAR'] == '1') {
      return _forced(frame, out, drillA, kiln, chest, post, slot);
    }
    final mid = frame.toWorld(at(1, 0).$1, at(1, 0).$2);
    final sideways = frame.up.cross(out);
    _energy
      ..worstUs = 0
      ..worstOf.clear()
      ..totalUs = 0
      ..slow = 0
      ..frames = 0;
    _cam(mid + sideways * 15 + out * 9 + frame.up * 5, mid + frame.up * 1.4);
    await _game(1);
    await _shot('4_linea');
    await _fps('La línea entera');
    final d = _foot(drillA);
    _cam(d + sideways * 1.9 + out * 1.6 + frame.up * 1.3, d + frame.up * 0.7);
    await _game(1.2);
    await _shot('5_taladro');
    await _fps('El taladro de cerca');
    final m = _foot(mill);
    _cam(m + out * -7 + sideways * 5 + frame.up * 1.6, m + frame.up * 2.7);
    await _game(1);
    await _shot('6_molino');
    final c = build.state.chests[chest]!;
    String has() => 'mena ${c.count('mena_cobre')}, lingotes '
        '${c.count('lingote_cobre')}, carbón ${c.count('carbon')}';
    _log('Cofre a los ${_clock.round()} s: ${has()}.');
    await _game(35);
    _log('Cofre a los ${_clock.round()} s: ${has()}.');
    _report(mill, post, drillA, kiln);
    // Poco viento: frena, no corta.
    game.weather?.windBaseOverride = 0.0;
    await _game(3);
    _log('Sin viento:');
    _report(mill, post, drillA, kiln);
    game.weather?.windBaseOverride = 0.45;
    game.setHour(22.5);
    _cam(mid + sideways * 13 + out * 8 + frame.up * 3.4, mid + frame.up * 1.2);
    await _game(3);
    await _shot('7_noche');
    await _fps('De noche');
    final n = math.max(1, _energy.frames);
    _log('Costo de la energía: medio ${(_energy.totalUs / n).round()} µs, '
        'peor ${_energy.worstUs} µs; ${_energy.worstOf}; '
        '${_energy.slow} de $n cuadros pasan de 1 ms.');
    // Desarmar el poste: vuelve el hilo.
    final had = camp.inventory.count(EnergyItems.hilo);
    build.state.pieces.remove(post);
    await _game(1);
    _log('Al quitar el poste: ${_energy.state.links.length} tramos, volvieron '
        '${camp.inventory.count(EnergyItems.hilo) - had} hilos.');
    game.setHour(16);
    await _wheel(v.position);
    final again = EnergyState()..loadJson(_energy.state.toJson());
    _log('Guardar y cargar: ${again.links.length} tramos.');
  }

  vm.Vector3? _hold;

  /// `WL_FORZAR=1`: el cristal en el taladro y el horno con la E de verdad,
  /// y una línea de postes de hierro (§5.1, §5.2).
  Future<void> _forced(BaseFrame f, vm.Vector3 out, int drill, int kiln,
      int chest, int post, int slot) async {
    final camp = CampController.live!, build = BuildingController.live!;
    final side = f.up.cross(out), box = build.state.chests[chest]!;
    int gems() => camp.inventory.count('cristal');
    int ore() => box.count('mena_cobre');
    final inv = camp.inventory;
    final free = inv.slots.indexWhere((s) => s?.id == 'cristal');
    if (free < 0) camp.receive({'cristal': 3});
    await _game(0.3);
    final gem = inv.slots.indexWhere((s) => s?.id == 'cristal');
    var before = ore();
    await _game(24);
    _log('Sin forzar, 24 s: +${ore() - before} de mena. '
        '${_energy.statusOf(drill)}.');
    camp.selected.value = gem;
    if (gem >= 8 || camp.heldStack?.id != 'cristal') {
      _log('El cristal quedó en la casilla $gem: lo cambio de lugar.');
      final a = inv.slots[0];
      inv.slots[0] = inv.slots[gem];
      inv.slots[gem] = a;
      camp.selected.value = 1;
      await _game(0.2);
      camp.selected.value = 0;
    }
    await _game(0.4);
    final had = gems();
    await _tie(drill, f);
    _log('Cristales $had → ${gems()}. ${_energy.statusOf(drill)}.');
    await _game(1);
    final d = _foot(drill);
    _cam(d + side * 1.7 + out * 1.5 + f.up * 1.2, d + f.up * 0.9);
    await _game(1.5);
    await _shot('f1_taladro');
    before = ore();
    await _game(24);
    _log('Forzado y sin pulsos de sobra, 24 s: +${ore() - before}. '
        '${_energy.statusOf(post)}.');
    // Dos calderas con fuego al poste: ahora alcanza.
    _eye = _look = null;
    _stand(_foot(post) + side * 5, out);
    await _game(1.2);
    final hot = build.placeForPhoto(
        [(Pieces.caldera, 0, 0, 0), (Pieces.caldera, 1.8, 0, 0)])!;
    for (final p in build.state.piecesOf(hot).toList()) {
      _energy.debugLink(p.id, post);
      _energy.state.fires[p.id] = 290;
    }
    await _game(1);
    before = ore();
    await _game(24);
    _log('Forzado y alcanza, 24 s: +${ore() - before}. '
        '${_energy.statusOf(drill)}. ${_energy.statusOf(post)}.');
    StationController.live?.requestFromHelper(
        {'k': 'est_pedir', 'i': kiln, 'r': 'lingote_cobre', 'n': 1, 'm': 50});
    await _game(1.5);
    camp.selected.value = 0;
    await _tie(kiln, f);
    _log('${_energy.statusOf(kiln)}. Velocidad '
        '${StationController.live!.state.queues[kiln]!.speed}. '
        'Cristales ${gems()}.');
    final k = _foot(kiln);
    _cam(k + side * -1.4 + out * 1.9 + f.up * 1.1, k + f.up * 0.6);
    await _game(1.5);
    await _shot('f2_horno');
    _eye = _look = null;
    await _tie(kiln, f);
    _log('Sacado del horno: cristales ${gems()}; ${_energy.statusOf(kiln)}.');

    // Postes de hierro: dos, a 28 u, y el de madera al lado del primero.
    final from = _me.position.clone();
    _stand(from + side * 14, out);
    await _game(1.5);
    final base = build.placeForPhoto([
      (Pieces.posteHierro, 0, 0, 0.3),
      (Pieces.posteHilo, 1.6, 0, 0),
      (Pieces.posteHierro, 0, -28, 0.3),
    ])!;
    final [a, w, b] = [for (final p in build.state.piecesOf(base)) p.id];
    camp.receive({EnergyItems.hilo: 20});
    final reel = inv.slots.indexWhere((s) => s?.id == EnergyItems.hilo);
    camp.selected.value = reel;
    await _game(0.6);
    final g = build.state.bases[base]!.frame;
    await _tie(a, g);
    await _tie(b, g);
    await _tie(b, g);
    _log('${_energy.statusOf(a)}. ${_energy.statusOf(w)}.');
    final pa = _foot(a), pb = _foot(b);
    final along = (pb - pa).normalized(), off = g.up.cross(along);
    _cam(pa - along * 4 + off * 3 + g.up * 1.4, pa + along * 8 + g.up * 2);
    await _game(1.5);
    await _shot('f3_postes');
    _cam(pa - along * 1.8 + off * 1.6 + g.up * 2.6, pa + g.up * 1.8);
    await _game(1);
    await _shot('f4_hierro');
    await _fps('Con los postes');
    game.setHour(22.5);
    _cam(d + side * 1.7 + out * 1.5 + f.up * 1.2, d + f.up * 0.9);
    await _game(2);
    await _shot('f5_noche');
    await _fps('Taladro forzado de noche');
    final n = math.max(1, _energy.frames);
    _log('Costo de la energía: medio ${(_energy.totalUs / n).round()} µs.');
  }

  /// Con el martillo de verdad: apuntar, ver el fantasma y clic.
  Future<void> _byHammer(LivingVein v, vm.Vector3 out) async {
    final camp = CampController.live!, build = BuildingController.live!;
    final up = v.position.normalized();
    // La mochila del jugador de prueba viene llena: sin lugar, lo que se
    // recibe cae al suelo y el martillo dice «Te faltan materiales».
    final inv = camp.inventory;
    _log('Mochila: ${inv.slots.where((s) => s != null).length} de '
        '${inv.size} ocupadas.');
    for (final id in [for (final s in inv.slots) ?s?.id]) {
      inv.remove(id, inv.count(id));
    }
    camp.receive({
      BuildMaterials.martillo: 1,
      'carbon_mineral': 10,
      'madera': 90,
      'piedra': 40,
      'tela': 10,
      'cuerda': 10,
      'lingote_cobre': 20,
      'lingote_hierro': 10,
      EnergyItems.hilo: 30,
    });
    int slot(String id) =>
        camp.inventory.slots.indexWhere((s) => s?.id == id);
    camp.selected.value = slot(BuildMaterials.martillo);
    await _game(0.5);
    vm.Vector3 floor(vm.Vector3 p) {
      final d = p.normalized();
      return d * game.flightWorld.surfaceRadius(d);
    }

    Future<int?> put(String type, vm.Vector3 at, vm.Vector3 from,
        {String? shot}) async {
      final had = build.state.pieces.values.map((p) => p.id).toSet();
      final target = floor(at);
      _stand(from, at - from);
      build.debugPick(type);
      await _game(0.6);
      _hold = target;
      await _game(0.5);
      final why = build.debugAim;
      if (shot != null) await _shot(shot);
      build.debugClick();
      await _game(0.5);
      _hold = null;
      final now = build.state.pieces.values.where((p) => !had.contains(p.id));
      _log('  dice: ${build.hint.value}');
      _log('Martillo, ${Pieces.of(type)!.name}: '
          '${why ?? 'bien'} → ${now.isEmpty ? 'no se puso' : 'puesta'}.');
      return now.isEmpty ? null : now.first.id;
    }

    final side = up.cross(out);
    final edge = v.position + out * v.radius;
    await put(Pieces.taladro, edge + out * 6, edge + out * 8.2);
    await put(Pieces.ruedaAgua, edge + out * 6, edge + out * 8.2);
    final drill = await put(
        Pieces.taladro, edge + out * 0.9, edge + out * 3,
        shot: 'm1_taladro');
    final chest = await put(Pieces.cofre, edge + out * 2.6 + side * 1.6,
        edge + out * 4.6 + side * 1.6);
    final post = await put(Pieces.posteHilo, edge + out * 5 - side * 1.5,
        edge + out * 7 - side * 1.5, shot: 'm2_poste');
    final mill = await put(Pieces.molino, edge + out * 11 - side * 3,
        edge + out * 14 - side * 3, shot: 'm3_molino');
    final boiler = await put(Pieces.caldera, edge + out * 6 + side * 1.6,
        edge + out * 8 + side * 1.6, shot: 'm3_caldera');
    if (drill == null ||
        chest == null ||
        post == null ||
        mill == null ||
        boiler == null) {
      return _log('MARTILLO: falta alguna pieza.');
    }
    camp.selected.value = slot(EnergyItems.hilo);
    final f = build.state.bases[build.state.pieces[drill]!.base]!.frame;
    await _tie(mill, f);
    await _tie(post, f);
    await _tie(drill, f);
    await _game(1);
    void all(String when) {
      _log('$when:');
      for (final id in [mill, boiler, post, drill]) {
        _log('  ${_energy.statusOf(id)}');
      }
    }

    all('Solo con el molino');
    await _tie(post, f);
    await _tie(boiler, f);
    await _game(1);
    all('Con la caldera apagada');
    camp.selected.value = slot('carbon_mineral');
    await _game(0.5);
    await _tie(boiler, f);
    await _game(1);
    all('Con carbón');
    final b = _foot(boiler), fr = f.direction(0);
    _cam(b + out * 2.2 + side * 1.6 + up * 1.2, b + up * 0.6);
    await _game(2);
    await _shot('m5_caldera');
    _cam(b + fr * 0.1 + fr.cross(up) * 2.6 + up * 0.7, b + up * 0.55);
    await _game(1);
    await _shot('m5_boca');
    // Sin molino, la caldera sola mueve el taladro.
    build.state.pieces.remove(mill);
    final fire = _energy.state.fires[boiler];
    await _game(14);
    all('Sin molino, 14 s después');
    _log('Fuego: $fire → ${_energy.state.fires[boiler]} s.');
    game.setHour(22.5);
    await _game(1);
    await _shot('m6_noche');
    await _fps('Caldera de noche');
    game.setHour(9.5);
    _log('MARTILLO: cofre con ${build.state.chests[chest]!.count(v.kind.item)}'
        ' de mena.');
    final d = _foot(drill);
    _cam(d + out * 7 + side * 6 + up * 3, d + up);
    await _game(1);
    await _shot('m4_todo');
  }

  /// Una rueda en el río más cercano a [near].
  Future<void> _wheel(vm.Vector3 near) async {
    final up = near.normalized();
    final e1 = up.cross(vm.Vector3(0.3, 1, 0.2))..normalize();
    final e2 = up.cross(e1);
    final wheel = Pieces.of(Pieces.ruedaAgua)!;
    for (var r = 60.0; r < 500; r += 6) {
      for (var k = 0; k < 24; k++) {
        final a = k * math.pi / 12;
        final d =
            (near + (e1 * math.cos(a) + e2 * math.sin(a)) * r).normalized();
        final sea = game.flightWorld.sampler.config.radius;
        final p = d * game.flightWorld.surfaceRadius(d);
        if ((p.length - sea).abs() > 0.4 || !game.flightWorld.isWater(d)) {
          continue;
        }
        if (_energy.siteProblem(wheel, p) != null) continue;
        _stand(p, e1);
        _me.position.setFrom(p);
        await _game(0.3);
        final build = BuildingController.live!;
        final base = build.placeForPhoto(
            [(Pieces.ruedaAgua, 0.0, 0.0, 0.7)],
            onWater: true);
        if (base == null) return _log('No se pudo poner la rueda.');
        final id = build.state.piecesOf(base).first.id;
        final at = _foot(id);
        _stand(at + e1 * 8, -e1);
        _cam(at + e1 * 4 + e2 * 3 + d * 1.6, at + d * 0.5);
        await _game(4);
        _log('Rueda a ${r.round()} u: ${_energy.statusOf(id)}.');
        await _shot('8_rueda');
        _cam(at + e1 * 9 + e2 * 6 + d * 3, at + d * 0.5);
        await _game(1);
        await _shot('9_rueda_lejos');
        return;
      }
      await _wait(1);
    }
    _log('Sin río cerca.');
  }

  Future<void> _tie(int id, BaseFrame f, {bool first = false}) async {
    final p = _foot(id);
    final side = f.direction(1.1 + id * 0.7);
    // De un lado donde no estorbe la roca.
    final v = _energy.veins!.touching(p, 4);
    var off = side;
    if (v != null) {
      final away = p - v.position;
      off = (away - f.up * away.dot(f.up))..normalize();
    }
    _stand(p + off * 1.5, -off);
    await _game(0.8);
    _aim(p + f.up * 0.5);
    await _game(0.4);
    final camp = CampController.live!;
    final label = camp.debugFocusLabel;
    camp
      ..interactDown()
      ..interactUp();
    await _game(0.3);
    _log('E en ${_name(id)}: «$label» → ${_energy.state.links.length} tramos, '
        'punta en ${_energy.carrying == null ? 'nada' : _name(_energy.carrying!)}.');
  }

  String _name(int id) =>
      BuildingController.live!.state.pieces[id]?.def.name ?? '$id';

  void _report(int mill, int post, int drill, int kiln) {
    for (final id in [mill, post, drill, kiln]) {
      _log('  ${_energy.statusOf(id)}');
    }
  }

  vm.Vector3 _foot(int id) {
    final s = BuildingController.live!.state, p = s.pieces[id]!;
    return s.bases[p.base]!.frame.toWorld(p.x, p.z, p.h);
  }

  void _cam(vm.Vector3 eye, vm.Vector3 look) {
    final d = eye.normalized();
    final low = game.flightWorld.surfaceRadius(d) + 0.6;
    _eye = eye.length < low ? d * low : eye;
    _look = look;
  }

  void _stand(vm.Vector3 near, vm.Vector3 heading) {
    game.followOverride(null, null, 0);
    _eye = _look = null;
    final d = near.normalized();
    final flat = heading - d * heading.dot(d);
    _me
      ..position.setFrom(d * (game.flightWorld.surfaceRadius(d) + 0.12))
      ..forward = flat.normalized()
      ..speed = 0
      ..climb = 0
      ..mode = MotionMode.grounded;
  }

  void _aim(vm.Vector3 target) {
    final eye = game.cameraPosition;
    final up = eye.normalized();
    final to = target - eye;
    final flat = to - up * to.dot(up);
    final h = game.cameraHeading;
    if (flat.length2 < 1e-8 || h.length2 < 1e-8) return;
    final want = flat.normalized();
    final yaw = math.atan2(h.cross(want).dot(up), h.dot(want));
    final pitch = -math.atan2(to.dot(up), flat.length);
    game.look(yaw / FollowCamera.sensitivity,
        (pitch - game.lookPitch) / FollowCamera.sensitivity);
  }

  Future<void> _fps(String what) async {
    final sw = Stopwatch()..start();
    final f0 = _frames;
    await _wait(4000);
    _log('$what: ${((_frames - f0) / sw.elapsedMilliseconds * 1000).toStringAsFixed(1)} FPS.');
  }

  Future<void> _wait(int ms) => Future.delayed(Duration(milliseconds: ms));

  Future<void> _game(double s) async {
    final to = _clock + s;
    while (_clock < to) {
      await _wait(4);
    }
  }

  Future<void> _shot(String name) async {
    _write('estado.txt', name);
    await _wait(1100);
  }

  void _write(String file, String text) =>
      File('$dir/$file').writeAsStringSync(text);
  void _log(String s) =>
      File('$dir/medidas.txt').writeAsStringSync('$s\n', mode: FileMode.append);
}
