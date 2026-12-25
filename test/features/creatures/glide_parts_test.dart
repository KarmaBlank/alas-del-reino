import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// [p] (en el mundo de [rest]) llevado por la articulación [j] de [rest]
/// a [now]: como lo dibuja la malla con piel (un hueso por vértice).
Vector3 _skin(Float64List rest, Float64List now, int j, Vector3 p) {
  final o = j * 12;
  Vector3 axis(Float64List f, int k) =>
      Vector3(f[o + k], f[o + k + 1], f[o + k + 2]);
  final d = p - axis(rest, 0);
  final x = axis(rest, 3), y = axis(rest, 6), z = axis(rest, 9);
  final lx = d.dot(x) / x.length2,
      ly = d.dot(y) / y.length2,
      lz = d.dot(z) / z.length2;
  return axis(now, 0) +
      axis(now, 3) * lx +
      axis(now, 6) * ly +
      axis(now, 9) * lz;
}

/// `criaturas.md` §20.4 y §4.3.3: las partes de planeo (membrana, vela)
/// se abren planeando y siguen al cuerpo; ninguna montura del aire suelta
/// las patas a su rapidez de verdad (hasta el tope con impulso).
void main() {
  final air = <SpeciesDef>[];
  for (final seed in const [7, 42, 1234]) {
    final c = PlanetCodex.generate(seed);
    air.addAll(
      [
        ...c.species,
        ...c.legends.map((l) => l.species),
      ].where((s) => MountTuning.flies(s) || MountTuning.glides(s)),
    );
  }

  test('hay de cada parte', () {
    for (final part in GlidePart.values.skip(1)) {
      expect(
        air.where((s) => s.glidePart == part),
        isNotEmpty,
        reason: part.name,
      );
    }
  });

  for (final s in air) {
    final g = CreatureGenome(s, 1);
    final t = MountTuning.forGenome(g)!;
    // La más rápida que va en el aire: el tope con impulso volando, la
    // picada planeando.
    final top = MountTuning.flies(s)
        ? t.maxSpeed
        : math.max(t.glideDiveSpeed, t.glideSpeed);

    test('${s.name} (${s.glidePart.name}): a ${top.toStringAsFixed(1)} u/s '
        'las patas y la membrana no se despegan', () {
      final b = CreatureBody(
        g,
        position: Vector3.zero(),
        ground: LocalGround(),
      );
      final rest = Float64List.fromList(b.frames);
      final planted = [for (final f in b.feet) f.planted.clone()];
      for (var i = 0; i < 30; i++) {
        b.step(1 / 60);
      }
      var restReach = 0.0;
      for (final f in b.feet) {
        restReach = math.max(restReach, f.position.distanceTo(b.center));
      }
      // La membrana: de la mitad de la caña a la vértebra del medio, como
      // la dibuja `CreatureMesh._membrane`.
      final membrane = <(int, Vector3, int, Vector3, double)>[];
      if (s.glidePart == GlidePart.membrane && b.feet.length == 4) {
        final a = b.legAnchors;
        final mid = ((a.first.ceil() + a.last.floor()) / 2).round();
        for (final l in const [0, 1, 2, 3]) {
          final thigh = b.joints.indexWhere(
            (j) => j.kind == JointKind.thigh && j.chain == l,
          );
          final o = (thigh + 1) * 12;
          final knee = Vector3(rest[o], rest[o + 1], rest[o + 2]);
          final leg = knee + (planted[l] - knee) * (l < 2 ? 0.55 : 0.45);
          final mo = mid * 12;
          final flank = Vector3(rest[mo], rest[mo + 1], rest[mo + 2]);
          membrane.add((thigh + 1, leg, mid, flank, leg.distanceTo(flank)));
        }
      }
      b.teleport(b.center + Vector3(0, 60, 0));
      b.airborne = true;
      b.gliding = MountTuning.glides(s);
      var far = 0.0, jump = 0.0, stretch = 0.0;
      final prev = <Vector3>[];
      for (var i = 0; i < 360; i++) {
        final time = i / 60;
        b.desiredVelocity.setValues(math.min(top, 4 + 6 * time), -1.2, 0);
        b.step(1 / 60);
        if (time < 1) continue;
        final rel = [for (final f in b.feet) f.position - b.center];
        for (var l = 0; l < rel.length; l++) {
          far = math.max(far, rel[l].length);
          if (prev.isNotEmpty) {
            jump = math.max(jump, rel[l].distanceTo(prev[l]));
          }
        }
        prev
          ..clear()
          ..addAll(rel);
        for (final (jl, leg, jf, flank, d0) in membrane) {
          final d = _skin(
            rest,
            b.frames,
            jl,
            leg,
          ).distanceTo(_skin(rest, b.frames, jf, flank));
          stretch = math.max(stretch, d / d0);
        }
      }
      expect(far, lessThan(restReach * 1.5), reason: s.name);
      expect(jump, lessThan(g.legLength * 0.06), reason: s.name);
      if (membrane.isNotEmpty) {
        // Abierta se estira, pero no se despega (antes de tensarse más del
        // doble se rompería la piel).
        expect(
          stretch,
          lessThan(2.0),
          reason: '${s.name}: membrana ${stretch.toStringAsFixed(2)}×',
        );
      }
    });

    if (s.glidePart == GlidePart.membrane) {
      test('${s.name}: planeando abre las patas hacia el costado', () {
        final b = CreatureBody(
          g,
          position: Vector3.zero(),
          ground: LocalGround(),
        );
        for (var i = 0; i < 30; i++) {
          b.step(1 / 60);
        }
        double spread() {
          final up = Vector3(0, 1, 0);
          final fwd = (b.spine.point(0) - b.spine.point(b.spine.count - 1))
            ..normalize();
          final right = up.cross(fwd)..normalize();
          var w = 0.0;
          for (final f in b.feet) {
            w = math.max(w, (f.position - b.center).dot(right).abs());
          }
          return w;
        }

        final standing = spread();
        b.teleport(b.center + Vector3(0, 60, 0));
        b
          ..airborne = true
          ..gliding = true;
        for (var i = 0; i < 180; i++) {
          b.desiredVelocity.setValues(8, -1.2, 0);
          b.step(1 / 60);
        }
        expect(
          spread(),
          greaterThan(standing + 0.4 * g.legLength),
          reason: s.name,
        );
      });
    }

    if (s.glidePart == GlidePart.ribSail) {
      test('${s.name}: la vela se abre planeando y se pliega al flanco', () {
        final b = CreatureBody(
          g,
          position: Vector3.zero(),
          ground: LocalGround(),
        );
        final sail = b.joints.indexWhere(
          (j) => j.kind == JointKind.sail && j.side == 1,
        );
        expect(sail, greaterThan(0));
        Vector3 ribs() {
          final o = sail * 12;
          return Vector3(b.frames[o + 9], b.frames[o + 10], b.frames[o + 11]);
        }

        for (var i = 0; i < 60; i++) {
          b.step(1 / 60);
        }
        final fwd = (b.spine.point(0) - b.spine.point(b.spine.count - 1))
          ..normalize();
        expect(b.partOpen, lessThan(0.05));
        expect(ribs().dot(fwd), lessThan(-0.8), reason: 'plegada, atrás');
        b
          ..airborne = true
          ..gliding = true;
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        expect(b.partOpen, greaterThan(0.95));
        expect(ribs().dot(fwd).abs(), lessThan(0.3), reason: 'abierta, afuera');
      });
    }

    test('${s.name}: la malla se arma (cerca y lejos)', () {
      expect(CreatureMesh(g).main, isNotNull);
      expect(CreatureMesh(g, reduced: true).main, isNotNull);
    });
  }
}
