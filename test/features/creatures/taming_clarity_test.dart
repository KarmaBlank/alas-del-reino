import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/music/sfx_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart'
    show musicRate;
import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/trust.dart';
import 'package:flutter_test/flutter_test.dart';

/// La doma que se entiende (`criaturas.md` §17.10).
void main() {
  group('Aviso de la primera vez (§17.10.1)', () {
    test('se guarda con el Códice y no vuelve a salir', () {
      final c = Codex();
      expect(c.tameIntroSeen, isFalse);
      c.tameIntroSeen = true;
      final back = Codex.fromJson(c.toJson());
      expect(back.tameIntroSeen, isTrue);
      // Uno viejo, sin la marca: aún no lo vio.
      expect(Codex.fromJson({'v': 1, 'e': {}}).tameIntroSeen, isFalse);
    });
  });

  group('Corazones que saltan (§17.10.2)', () {
    test('salta al subir, no al bajar ni en la primera lectura', () {
      final p = HeartPulse();
      expect(p.update(2, 0), isFalse, reason: 'ya tenía 2 de antes');
      expect(p.t(0.1), 0);
      expect(p.update(3, 1), isTrue);
      expect(p.which, 2);
      expect(p.t(1.3), closeTo(0.5, 1e-9));
      expect(p.scale(1.3), closeTo(1.7, 1e-9));
      expect(p.t(1 + HeartPulse.time), 0, reason: 'ya terminó');
      expect(p.update(2, 2), isFalse, reason: 'bajar no salta');
      expect(p.t(2.1), 0);
    });

    test('el sonido del corazón es suave y se apaga', () {
      final synth = SfxSynth()
        ..volume = 1
        ..play(const SfxEvent(SfxKind.heartUp));
      var peak = 0.0, tail = 0.0;
      const n = musicRate;
      for (var done = 0; done < n; done += 1024) {
        final k = math.min(1024, n - done);
        final l = Float64List(k), r = Float64List(k);
        synth.render(l, r, k);
        for (var i = 0; i < k; i++) {
          final v = l[i].abs();
          if (v > peak) peak = v;
          if (done + i > n * 0.9 && v > tail) tail = v;
        }
      }
      expect(peak, greaterThan(0.005), reason: 'suena');
      expect(peak, lessThan(0.15), reason: 'suave (≈ −24 dBFS)');
      expect(tail, lessThan(peak * 0.05), reason: 'se apaga en 1 s');
    });
  });

  group('Acariciar (§17.10.5)', () {
    test('sin corazones no suma; con 1 ♥ suma +4, una vez cada 8 s', () {
      final none = TrustState(value: 10);
      expect(none.canPet, isFalse);
      expect(TrustRules.pet(none), 0);
      expect(none.value, 10);

      final s = TrustState(value: 40);
      expect(s.canPet, isTrue);
      expect(TrustRules.pet(s), TrustRules.petGain);
      expect(s.value, 44);
      expect(s.canPet, isFalse);
      expect(TrustRules.pet(s), 0, reason: 'antes de 8 s');
      const calm = TrustContext(distance: 50);
      TrustRules.tick(s, Temperament.curious, calm, 7.9);
      expect(s.canPet, isFalse);
      TrustRules.tick(s, Temperament.curious, calm, 0.2);
      expect(s.canPet, isTrue);
      expect(TrustRules.pet(s), TrustRules.petGain);
    });
  });

  group('Se aparta asustada (§17.10.3)', () {
    test('la curiosa retrocede; la tímida huye; la territorial advierte', () {
      const scare = TrustContext(distance: 5, abrupt: true);
      TrustReaction react(Temperament t) =>
          TrustRules.tick(TrustState(value: 30), t, scare, 0.1);
      expect(react(Temperament.curious), TrustReaction.backOff);
      expect(react(Temperament.shy), TrustReaction.flee);
      expect(react(Temperament.territorial), TrustReaction.warn);
    });
  });

  group('Comida favorita en el Códice (§17.10.4)', () {
    test('conocerla ya dice qué le encanta, sin verla comer', () {
      final c = Codex()..markKnown(13);
      expect(c.entry(13).favoriteKnown, isTrue);
      expect(Codex.foodLabel(Food.berries), 'bayas');
      expect(Codex.foodLabel(Food.fish), 'peces');
    });
  });
}
