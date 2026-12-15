import 'dart:io';
import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

import '../../building/presentation/building_controller.dart';
import '../../creatures/domain/companion.dart';
import '../../creatures/domain/creature_family.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/presentation/creature_controller.dart';
import '../../farm/domain/farm_hands.dart';
import '../../farm/domain/helper_jobs.dart';
import '../../farm/presentation/farm_controller.dart';
import '../../flight/domain/flight_state.dart';
import '../../player/domain/traveler_body.dart';
import '../../world/presentation/world_game.dart';
import 'station_controller.dart';

/// `--prueba-puestos <carpeta>` (`progresion_y_automatizacion.md` §4,
/// fase B): con `--prueba`, arma un taller con leñera, dos hornos, un
/// cofre y un establo, pone una criatura de fuego en el establo y contrata
/// a una leñadora y a un herrero. Deja correr la cadena leña → carbón
/// vegetal → lingote y saca tres vistas: la criatura en el horno, la
/// leñadora con el hacha y el taller entero. Anota en `puestos.txt` lo que
/// hay en el cofre y quién atiende qué (BIEN / FALLA); cada vista lista
/// escribe su nombre en `estado.txt` y, al final, «fin».
class PostsProbe {
  PostsProbe({
    required this.game,
    required this.farm,
    required this.building,
    required this.stations,
  });

  /// Carpeta de las fotos y del registro; null: sin prueba.
  static String? dir;

  final WorldGame game;
  final FarmController farm;
  final BuildingController building;
  final StationController stations;

  double _clock = 0, _at = 0, _logT = 0;
  int _step = 0;
  bool _shot = false;
  final List<String> _log = [];
  vm.Vector3? _eye, _look;

  int? _base;
  final List<int> _ids = [];
  int _seed = 0;
  String _species = '';

  /// El taller (x, z en la base): leñera, horno de carbón, horno de
  /// lingotes, cofre al medio y el establo atrás.
  static const _layout = [
    ('lenera', 1.9, 0.0, math.pi),
    ('horno', 0.0, 0.0, math.pi),
    ('horno', 0.9, 0.0, math.pi),
    ('cofre', 0.9, 0.9, math.pi),
    ('establo', 3.6, -2.6, math.pi),
  ];

  int get _lenera => _ids[0];
  int get _hornoCarbon => _ids[1];
  int get _hornoLingote => _ids[2];
  int get _cofre => _ids[3];

  void frame(double dt) {
    _clock += dt;
    final eye = _eye, look = _look;
    if (eye != null && look != null) {
      game.followOverride(eye, (look - eye)..normalize(), 1);
    }
    if (_step >= 99) return;
    final t = _clock - _at;
    if (_step >= 2 && _step < 7) {
      _logT += dt;
      if (_logT >= 10) {
        _logT = 0;
        _progress();
      }
    }
    switch (_step) {
      case 0:
        final rider = game.localState.rider;
        if (_clock < 20 ||
            game.localState.mounted ||
            rider.mode != MotionMode.grounded) {
          return;
        }
        _found();
      case 1:
        if (t < 2) return;
        _hire();
        _overview();
        _step = 2;
        _at = _clock;
      case 2:
        // Que caminen a sus puestos y la cadena arranque.
        if (t < 45) return;
        if (farm.probeTrip('c:$_seed')?.attending != true && t < 90) return;
        _progress();
        _lookAt('c:$_seed', 'criatura_horno');
        _shoot('criatura_horno', 3);
      case 3:
        _afterShot(t, () {
          _step = 4;
          _at = _clock;
        });
      case 4:
        // La leñadora tiene que estar leñando (parada en el tajo).
        if (t < 2) return;
        final h = _hand('Ilse');
        // Parada en el tajo (el viaje a la leñera ya «atiende» al salir).
        final at = h == null
            ? null
            : farm.probeShown
                  .where((x) => x.who == 'h:${h.id}')
                  .map((x) => x.at)
                  .firstOrNull;
        final post = building.state.bases[_base]?.frame.toWorld(1.9, 0);
        final near = at != null && post != null && at.distanceTo(post) < 0.6;
        if (!near && t < 60) return;
        _lookAt(h == null ? '' : 'h:${h.id}', 'aldeano_hacha');
        _shoot('aldeano_hacha', 5);
      case 5:
        _afterShot(t, () {
          _overview();
          _step = 6;
          _at = _clock;
        });
      case 6:
        if (t < 60) return;
        _progress();
        _chain();
        _shoot('cadena', 7);
      case 7:
        _afterShot(t, _finish);
    }
  }

  // ── Pasos ──────────────────────────────────────────────────────────

  void _found() {
    // En 3.ª persona (sin el hacha del viajero delante) y sin la
    // compañera de afuera tapando la vista.
    game.zoom(1);
    if (CreatureController.live?.debugCompanion != null) {
      CreatureController.live!.toggleCompanion();
    }
    final base = _base = building.placeForPhoto(_layout);
    if (base == null) {
      _note(false, 'fundar el taller', 'no se pudo');
      return _finish();
    }
    _ids.addAll(List.generate(_layout.length, (i) => base + 1 + i));
    final chest = building.state.chests[_cofre];
    for (final (item, n) in const [
      ('mena_hierro', 12),
      ('hacha_cobre', 1),
      ('madera', 3),
    ]) {
      chest?.add(item, n);
    }
    for (final (station, recipe, n, keep) in [
      (_lenera, 'lena', 1, 30),
      (_hornoCarbon, 'carbon', 1, 10),
      (_hornoLingote, 'lingote_hierro', 6, null),
    ]) {
      stations.requestFromHelper({
        'k': 'est_pedir',
        'i': station,
        'r': recipe,
        'n': n,
        'm': ?keep,
      });
    }
    // Una criatura de fuego que camina (no ave ni pez), chica: sin
    // forjar ni leñar, solo el horno.
    final cc = CreatureController.live;
    final sp = codexSpecies
        .where(
          (s) =>
              s.elements.contains(CreatureElement.fire) &&
              s.plan != BodyPlan.bird &&
              s.plan != BodyPlan.fish &&
              s.plan != BodyPlan.manta &&
              s.mount != MountKind.air &&
              !s.aquatic,
        )
        .firstOrNull;
    if (cc == null || sp == null) {
      _note(false, 'criatura de fuego al establo', 'no hay especie');
    } else {
      _seed = 4242;
      _species = sp.name;
      cc.party.stable.add(
        Companion(genome: CreatureGenome(sp, _seed), name: sp.name),
      );
      farm.probeTask(_seed, FarmJob.smelt.name);
      _note(
        true,
        'criatura de fuego al establo',
        '#${sp.number} ${sp.name} (tarea Fundir)',
      );
    }
    _note(
      true,
      'taller con leñera, dos hornos, cofre y establo',
      'cofre: 12 menas de hierro, hacha de cobre, 3 maderas; pedidos: '
          'leña (mantener 30), carbón vegetal (mantener 10), 6 lingotes',
    );
    _step = 1;
    _at = _clock;
  }

  void _hire() {
    final base = _base!;
    final a = farm.probeHire(
      base,
      'Ilse',
      HandTrade.campo,
      0x6f8a3c,
      FarmJob.chop.name,
    );
    final b = farm.probeHire(
      base,
      'Bruno',
      HandTrade.herreria,
      0x8a4a2c,
      FarmJob.smelt.name,
    );
    _note(
      a != null && b != null,
      'contratar leñadora y herrero',
      '${a?.name ?? '—'} (${a?.task}) · ${b?.name ?? '—'} (${b?.task})',
    );
  }

  /// Lo que hay en el cofre, quién atiende y el hacha.
  void _progress() {
    final c = building.state.chests[_cofre];
    String n(String id) => '${c?.count(id) ?? 0}';
    final s = stations.state;
    String who(int id) {
      final q = s.queues[id];
      if (q == null) return '—';
      final w = q.workers.join(',');
      return '${w.isEmpty ? 'nadie' : w}${q.flames.isEmpty ? '' : ' 🔥'}';
    }

    final lq = s.queues[_lenera];
    _note(
      true,
      't=${_clock.round()} s',
      'madera ${n('madera')} · carbón ${n('carbon')} · menas '
          '${n('mena_hierro')} · lingotes ${n('lingote_hierro')} · hachas '
          'en cofre ${n('hacha_cobre')} | leñera: ${who(_lenera)}, hacha '
          '${lq?.axe ?? '—'} (${lq?.axeLeft ?? 0}) | horno carbón: '
          '${who(_hornoCarbon)} | horno lingotes: ${who(_hornoLingote)}',
    );
  }

  void _chain() {
    final c = building.state.chests[_cofre];
    final bars = c?.count('lingote_hierro') ?? 0;
    final q = stations.state.queues[_lenera];
    _note(bars > 0, 'la cadena da lingotes', '$bars lingotes en el cofre');
    _note(
      q?.hasAxe ?? false,
      'la leñera tomó el hacha del cofre',
      '${q?.axe ?? 'sin hacha'} · le quedan ${q?.axeLeft ?? 0}',
    );
  }

  // ── Cámara ─────────────────────────────────────────────────────────

  FarmHand? _hand(String name) => farm.handsShown
      .where((s) => s.h.name == name)
      .map((s) => s.h)
      .firstOrNull;

  /// El taller entero, de frente y un poco alto.
  void _overview() {
    final b = building.state.bases[_base];
    if (b == null) return;
    final up = b.frame.up;
    final center = b.frame.toWorld(1.2, 0.0);
    // El viajero y la compañera que lo sigue, lejos del cuadro.
    _put(b.frame.toWorld(1, -9));
    _eye = b.frame.toWorld(1.2, 4.0) + up * 2.2;
    _look = center + up * 0.1;
  }

  /// La cámara a [who] (`c:<semilla>` o `h:<id>`) y anota dónde está.
  void _lookAt(String who, String what) {
    final b = building.state.bases[_base];
    if (b == null) return;
    final at = farm.probeShown
        .where((s) => s.who == who)
        .map((s) => s.at)
        .firstOrNull;
    final trip = farm.probeTrip(who);
    final up = b.frame.up;
    final target = at ?? b.center;
    // De frente (del lado del viajero), un poco de costado y alto.
    final toMe = b.frame.toWorld(0, 3.2) - target;
    toMe.sub(up * toMe.dot(up));
    if (toMe.length2 < 1e-6) toMe.setFrom(b.frame.north);
    toMe.normalize();
    final side = up.cross(toMe)..normalize();
    _eye = target + toMe * 1.15 + side * 0.35 + up * 0.6;
    _look = target + up * 0.12;
    final names = {
      _lenera: 'leñera',
      _hornoCarbon: 'horno de carbón',
      _hornoLingote: 'horno de lingotes',
    };
    _note(
      at != null && (trip?.attending ?? false),
      what,
      at == null
          ? '$who no se ve'
          : '${who.startsWith('c:') ? _species : who} · '
                '${trip == null ? 'sin puesto' : '${names[trip.station] ?? trip.station} · ${trip.attending ? 'atiende' : 'de camino'}'}',
    );
  }

  // ── Vistas y registro ──────────────────────────────────────────────

  void _shoot(String name, int next) {
    _write('estado.txt', name);
    _shot = true;
    _step = next;
    _at = _clock;
  }

  void _afterShot(double t, void Function() then) {
    if (_shot && t < 1.5) return;
    _shot = false;
    then();
  }

  void _finish() {
    _eye = _look = null;
    game.followOverride(null, null, 0);
    final bad = _log.where((l) => l.startsWith('FALLA')).length;
    _log.insert(0, 'Prueba de puestos: ${_log.length - bad} bien, $bad fallas');
    _write('puestos.txt', '${_log.join('\n')}\n');
    _write('estado.txt', 'fin');
    _step = 99;
  }

  void _note(bool ok, String what, String detail) {
    _log.add('${ok ? 'BIEN ' : 'FALLA'}  $what  ·  $detail');
    _write('puestos.txt', '${_log.join('\n')}\n');
  }

  void _put(vm.Vector3 to) {
    final want = to + to.normalized() * TravelerBody.feetBelowCenter;
    game.carry(want - game.localState.rider.position);
  }

  void _write(String name, String text) {
    final d = dir;
    if (d == null) return;
    try {
      Directory(d).createSync(recursive: true);
      File('$d${Platform.pathSeparator}$name').writeAsStringSync(text);
    } on FileSystemException {
      // Sin carpeta: no hay registro.
    }
  }
}
