import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_camera.dart';
import 'package:alas_del_reino/features/flight/domain/ride_camera_mode.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Lo más que la cámara de 3.ª persona (a 1,3 × [size] detrás de la silla
/// y 0,5 × [size] encima, como `FollowCamera` con la rueda en ×1) se mete
/// en el cuerpo de [b] (u, + = adentro; con 0,1 u de plano cercano).
double cameraInside(CreatureBody b, double size) {
  final p = Vector3.zero(), up = Vector3.zero(), fwd = Vector3.zero();
  b.saddleFrom(b.frames, p, up, fwd, gap: TravelerBody.saddleGap);
  final cam = p - fwd * (MountCamera.behind * size) + up * (0.5 * size);
  var worst = -double.infinity;
  for (final (_, c, r) in b.hitSpheres()) {
    worst = math.max(worst, r + 0.1 - cam.distanceTo(c));
  }
  return worst;
}

/// `primera_persona.md` §3 y `criaturas.md` §7.3.3.
void main() {
  group('1.ª o 3.ª persona al montar (RideCameraMode)', () {
    test('al montar pasa a 3.ª y al bajar vuelve a lo de a pie', () {
      final m = RideCameraMode();
      var fp = true; // a pie, en 1.ª (por defecto)
      fp = m.update(riding: true, firstPerson: fp) ?? fp;
      expect(fp, isFalse);
      // Montado, cuadros sin cambios: no toca nada.
      expect(m.update(riding: true, firstPerson: fp), isNull);
      fp = m.update(riding: false, firstPerson: fp) ?? fp;
      expect(fp, isTrue);
    });

    test('a pie siempre 1.ª: F3 solo cambia la vista montado (§3.3)', () {
      final m = RideCameraMode();
      expect(m.canCycle, isFalse);
      var fp = m.update(riding: true, firstPerson: true) ?? true;
      expect(fp, isFalse);
      expect(m.canCycle, isTrue);
      // Montado en 3.ª (o de frente): al bajar, 1.ª igual.
      fp = m.update(riding: false, firstPerson: fp) ?? fp;
      expect(fp, isTrue);
      expect(m.canCycle, isFalse);
    });

    test('montado, F3 puede entrar a 1.ª y eso se respeta', () {
      final m = RideCameraMode();
      var fp = m.update(riding: true, firstPerson: true) ?? true;
      fp = true; // F3
      for (var i = 0; i < 100; i++) {
        expect(m.update(riding: true, firstPerson: fp), isNull);
      }
      // Al bajar, lo de a pie (1.ª).
      expect(m.update(riding: false, firstPerson: fp), isTrue);
    });
  });

  group('La cámara montada no queda dentro de la criatura (§7.3.3)', () {
    final mounts = [
      for (final s in codexSpecies)
        if (s.implemented &&
            s.rideable &&
            s.mount != MountKind.air &&
            s.mount != MountKind.none)
          s,
    ];

    test('hay monturas de tierra y de agua', () {
      expect(mounts.where((s) => s.mount == MountKind.land), isNotEmpty);
      expect(
        mounts.where(
          (s) => s.mount == MountKind.water || s.mount == MountKind.amphibious,
        ),
        isNotEmpty,
      );
    });

    test('quieta y caminando, la cámara queda fuera del cuerpo y la cola', () {
      String? worstWho;
      var worst = -double.infinity;
      for (final s in mounts) {
        for (final seed in [1, 2]) {
          final g = CreatureGenome(s, seed);
          final b = CreatureBody(g, position: Vector3.zero());
          final size = MountCamera.sizeFor(b);
          for (var i = 0; i < 60 * 4; i++) {
            final t = i / 60;
            if (t > 1) {
              b.desiredVelocity.setValues(
                math.sin(t * 0.5) * 2 * g.size,
                0,
                math.cos(t * 0.5) * 2 * g.size,
              );
            }
            b.step(1 / 60);
            if (i % 6 != 0) continue;
            final d = cameraInside(b, size);
            if (d > worst) {
              worst = d;
              worstWho = '${s.name} #$seed t=${t.toStringAsFixed(1)}';
            }
          }
        }
      }
      expect(worst, lessThanOrEqualTo(0), reason: 'peor: $worstWho');
    });

    test('se ve entera con el jinete, de cualquier tamaño (§7.3.3)', () {
      // Dueño, obra-v3: «tiene que verse completa la criatura con el
      // jinete, como pasa con el ave». La cámara se aleja según lo que
      // mide cada una: la cabeza, la grupa, la cola y los pies en el
      // suelo caben en pantalla.
      for (final s in mounts.where((s) => s.legCount > 0)) {
        final g = CreatureGenome(s, 1);
        final b = CreatureBody(g, position: Vector3.zero());
        for (var i = 0; i < 60; i++) {
          b.step(1 / 60);
        }
        final size = MountCamera.sizeFor(b);
        final frame = MountCamera.frameFor(b);
        expect(size, greaterThanOrEqualTo(frame), reason: s.name);
        // Ni pegada (antes 1,8 para casi todas) ni a kilómetros.
        expect(size * MountCamera.perSize, inInclusiveRange(2.5, 12.0),
            reason: '${s.name}: ${size.toStringAsFixed(2)}');
      }
      // Una más grande se ve desde más lejos.
      SpeciesDef named(String n) => mounts.firstWhere((s) => s.name == n);
      double sizeOf(String n) {
        final b = CreatureBody(CreatureGenome(named(n), 1),
            position: Vector3.zero());
        for (var i = 0; i < 60; i++) {
          b.step(1 / 60);
        }
        return MountCamera.sizeFor(b);
      }

      expect(sizeOf('Elefante blanco'), greaterThan(sizeOf('Onagro')));
    });

    test('en las serpientes de agua la cámara va cerca del jinete', () {
      // Con la silla en el cuello (§7.3.6) la cola queda lejos y abajo:
      // la cámara no se aleja a 7 u (antes ~5 × 1,3) y sigue afuera.
      for (final s in mounts.where((s) => s.plan == BodyPlan.serpent)) {
        final b = CreatureBody(CreatureGenome(s, 1), position: Vector3.zero());
        expect(
          MountCamera.sizeFor(b),
          lessThanOrEqualTo(MountCamera.swimmerCap),
        );
        expect(
          b.saddleAt,
          lessThan((b.spine.count - 1) * 0.3),
          reason: s.name,
        );
      }
    });

    test('el piso es la cámara de a pie', () {
      expect(MountCamera.footSize, TravelerBody.cameraSize);
      for (final s in mounts) {
        final b = CreatureBody(CreatureGenome(s, 1), position: Vector3.zero());
        expect(
          MountCamera.sizeFor(b),
          greaterThanOrEqualTo(MountCamera.footSize),
        );
      }
    });
  });
}
