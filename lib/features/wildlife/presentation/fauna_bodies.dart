import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/view_cone.dart';
import '../../creatures/data/creature_world_adapter.dart';
import '../../creatures/domain/body/creature_body.dart';
import '../../creatures/domain/creature_genome.dart';
import '../../creatures/domain/creature_lod.dart';
import '../../creatures/presentation/creature_crowd.dart';
import '../../creatures/presentation/creature_model.dart';
import '../../flight/domain/flight_world.dart';
import '../domain/fauna_bridge.dart';
import '../domain/fauna_hitbox.dart';
import '../domain/fauna_species.dart';
import '../domain/game_animals.dart';

/// Cuerpos de la fauna cercana (`fauna_por_planeta.md` §6, F3a): el mismo
/// generador y la misma animación procedural que las criaturas del
/// Códice. El `AnimalAgent` sigue siendo el cerebro (a dónde va, si come,
/// duerme o huye); el `CreatureBody` lo sigue con peso, a paso fijo.
///
/// Presupuesto (§6, «Rendimiento»): a lo más [maxBodies] cuerpos, los más
/// cercanos dentro de [reach] u; 1 llamada de dibujo cada uno, sombra solo
/// a menos de [shadowReach] u. Los demás siguen con el dibujo simple, y el
/// cambio entre uno y otro es un fundido (nada aparece de golpe).
class FaunaBodies {
  FaunaBodies(this.scene, FlightWorld world)
    : _world = FlightCreatureWorld(world);

  final Scene scene;
  final FlightCreatureWorld _world;

  /// Cuántos cuerpos y hasta dónde (u).
  static const maxBodies = 20;

  /// `--sin-cuerpos`: todos con el dibujo simple (la medición A/B).
  static bool off = false;
  static const reach = 30.0, leaveReach = 34.0;

  /// Sombra solo de cerca (y a lo más [maxShadows]).
  static const shadowReach = 12.0, maxShadows = 6;

  /// Fundido de entrada y salida (s).
  static const fadeTime = 0.5;

  /// Malla por especie (una por animal; F3b la varía por semilla).
  final Map<(AnimalKind, bool), Future<CreatureMeshData>> _meshes = {};
  final Map<int, _Body> _bodies = {};

  /// El fundido del cuerpo de [id] (0 si no tiene): el dibujo simple se
  /// dibuja con lo que falta.
  double shownOf(int id) => _bodies[id]?.shown ?? 0;

  /// Solo fotos: el centro del cuerpo de [id] (null sin cuerpo).
  vm.Vector3? centerOf(int id) => _bodies[id]?.body.center.clone();

  /// La caja de golpe del cuerpo de [id] tal como se dibuja
  /// (`FaunaHitbox`), o null si no tiene cuerpo a la vista (entonces vale
  /// la del dibujo simple, `AnimalHitbox`).
  List<(vm.Vector3, double)>? hitSpheres(int id) {
    final b = _bodies[id];
    if (b == null || b.shown < 0.5 || !b.posed) return null;
    return FaunaHitbox.of(b.body, b.shown_);
  }

  /// Lo que se ve, para las pruebas y el contador.
  int get count => _bodies.length;

  /// Un paso: crea, mueve y quita cuerpos según [animals] y la cámara.
  /// Los que [view] no ve no mueven sus huesos (sí su cuerpo y sus cajas
  /// de golpe).
  void update(double dt, Iterable<FaunaInput> animals, vm.Vector3 eye,
      [ViewCone? view]) {
    // Los más cercanos con cuerpo posible.
    final near = <(double, FaunaInput)>[];
    for (final a in animals) {
      if (a.hidden || FaunaSpecies.of(a.kind) == null) continue;
      final d = a.position.distanceTo(eye);
      final keep = _bodies.containsKey(a.id) ? leaveReach : reach;
      if (d < keep) near.add((d, a));
    }
    near.sort((x, y) => x.$1.compareTo(y.$1));
    final want = <int>{};
    for (var i = 0; i < near.length && i < (off ? 0 : maxBodies); i++) {
      want.add(near[i].$2.id);
    }
    var shadows = 0;
    for (final (d, a) in near) {
      if (!want.contains(a.id)) continue;
      var b = _bodies[a.id];
      // El mismo número con otro animal (se fue uno y vino otro): cuerpo
      // nuevo.
      if (b != null && b.kind != a.kind) {
        _drop(a.id);
        b = null;
      }
      b ??= _bodies[a.id] = _spawn(a);
      b.leaving = false;
      // Esquilada o con lana otra vez: el mismo esqueleto, otra malla.
      if (b.shorn != a.shorn) _dress(b, a.shorn);
      final shadow = d < shadowReach && shadows < maxShadows;
      if (shadow) shadows++;
      _step(b, a, dt, d, shadow, view);
    }
    // Los que salen: fundido y fuera.
    final gone = <int>[];
    for (final e in _bodies.entries) {
      final b = e.value;
      if (want.contains(e.key)) continue;
      b.leaving = true;
      b.fade = math.max(0, b.fade - dt / fadeTime);
      b.model?.root.visible = b.fade > 0;
      if (b.fade <= 0) gone.add(e.key);
    }
    gone.forEach(_drop);
  }

  void _drop(int id) {
    final b = _bodies.remove(id);
    if (b == null) return;
    b
      ..leaving = true
      ..fade = 0;
    final m = b.model;
    if (m != null) scene.remove(m.root);
  }

  /// Quita todo de la escena.
  void dispose() {
    for (final b in _bodies.values) {
      final m = b.model;
      if (m != null) scene.remove(m.root);
      b.leaving = true;
    }
    _bodies.clear();
  }

  _Body _spawn(FaunaInput a) {
    final s = FaunaSpecies.of(a.kind)!;
    final g = CreatureGenome(s, FaunaSpecies.meshSeed);
    final up = a.position.normalized();
    final body =
        CreatureBody(
            g,
            position: a.position,
            heading: a.heading,
            ground: _world.localGround(a.position),
          )
          ..footQuery = _world.groundPoint
          ..groundSource = (p, r) => _world.localGround(p, reach: r);
    final b = _Body(body, up, a.kind);
    _dress(b, a.shorn);
    return b;
  }

  /// Pone la malla de [b] (con o sin lana); la anterior sale al llegar
  /// la nueva.
  void _dress(_Body b, bool shorn) {
    b.shorn = shorn;
    final s = shorn
        ? FaunaSpecies.shornOf(b.kind)!
        : FaunaSpecies.of(b.kind)!;
    final g = CreatureGenome(s, FaunaSpecies.meshSeed);
    _meshes
        .putIfAbsent((b.kind, shorn), () => CreatureMeshData.ofAsync(g, false))
        .then((data) {
          if ((b.leaving && b.fade <= 0) || b.shorn != shorn) return;
          final c = g.palette.marks;
          final model = CreatureModel(
            crowd: CreatureCrowd.of(scene),
            data,
            glowColor: vm.Vector3(
              ((c >> 16) & 255) / 255,
              ((c >> 8) & 255) / 255,
              (c & 255) / 255,
            ),
          );
          final old = b.model;
          if (old != null) {
            scene.remove(old.root);
            b.posed = false;
          }
          b.model = model;
          scene.add(model.root);
        });
  }

  /// Desde esta rapidez (u/s) se posa en cada cuadro, interpolado.
  static const movingSpeed = 0.8;

  void _step(_Body b, FaunaInput a, double dt, double dist, bool shadow,
      ViewCone? view) {
    final body = b.body;
    FaunaBridge.drive(a, body);
    final hz = dist < shadowReach ? 60.0 : (dist < 22 ? 30.0 : 15.0);
    final steps = b.clock.advance(dt, hz);
    for (var i = 0; i < steps; i++) {
      body.step(1 / hz);
    }
    final model = b.model;
    // Sin malla todavía, sigue el dibujo simple.
    final target = model == null || a.fade < 1 ? 0.0 : 1.0;
    b.fade = (b.fade + (target > b.fade ? dt : -dt) / fadeTime).clamp(
      0.0,
      1.0,
    );
    if (model == null) return;
    model.root.visible = b.fade > 0;
    // Quietos, a 30 o 15 Hz se posan solo en el cuadro de su paso; en
    // movimiento, en cada cuadro e interpolados: si no, huyendo saltaban
    // ~0,4 u por pose (`criaturas.md` §5.2.4).
    final moving = a.speed > movingSpeed;
    if (b.fade <= 0 || (hz < 60 && !moving && steps == 0 && b.posed && !b.stale)) {
      return;
    }
    b.posed = true;
    model.castShadow = shadow;
    body.interpolatedFrames(
      hz < 60 && !moving ? 1 : b.clock.alpha,
      b.shown_,
    );
    // Fuera de la vista y sin sombra que asome: los huesos esperan.
    b.stale = !shadow &&
        (view?.hides(body.center, body.genome.size * 3) ?? false);
    if (b.stale) return;
    // Al morir se desvanece como el dibujo simple.
    final k = b.fade * a.fade * (a.dead ? (1 - a.dyingT / 3).clamp(0.0, 1.0) : 1);
    model.pose(b.shown_, k * k * (3 - 2 * k), body.center);
  }
}

class _Body {
  _Body(this.body, vm.Vector3 up, this.kind)
    : clock = StepClock(body.genome.seed + up.hashCode),
      shown_ = Float64List(body.frames.length);

  final CreatureBody body;
  final AnimalKind kind;
  final StepClock clock;
  final Float64List shown_;
  CreatureModel? model;
  double fade = 0;
  bool leaving = false, posed = false, shorn = false;

  /// Los huesos del dibujo quedaron atrás (no se veía).
  bool stale = false;

  /// Cuánto se ve el cuerpo (0–1).
  double get shown => fade;
}
