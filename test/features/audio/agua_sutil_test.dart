// El agua más sutil (`audio.md` §10.11): topes de pico y RMS de cada
// sonido, sin agudos, sin clics, que varíe y que lo grande suene grave y
// no fuerte.
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/ambient_director.dart';
import 'package:alas_del_reino/features/audio/domain/music/ambient_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/sfx_synth.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/audio/domain/world_sounds.dart';
import 'package:flutter_test/flutter_test.dart';

double db(double x) => 20 * math.log(math.max(x, 1e-12)) / math.ln10;

/// Un sonido medido (canal izquierdo, volumen al 100 %).
class Medida {
  Medida(this.x);
  final Float64List x;

  double get peak => x.fold(0.0, (m, v) => math.max(m, v.abs()));

  /// RMS mientras suena (hasta la última muestra audible).
  double get rms {
    var last = 0;
    for (var i = 0; i < x.length; i++) {
      if (x[i].abs() > 1e-6) last = i;
    }
    var s = 0.0;
    for (var i = 0; i <= last; i++) {
      s += x[i] * x[i];
    }
    return math.sqrt(s / math.max(1, last + 1));
  }

  /// El salto más grande entre dos muestras, relativo al pico: un clic
  /// es un salto grande.
  double get jump {
    var j = 0.0;
    for (var i = 1; i < x.length; i++) {
      j = math.max(j, (x[i] - x[i - 1]).abs());
    }
    return j / math.max(peak, 1e-12);
  }

  /// Fracción de la energía sobre [hz] y el centroide (Hz).
  ({double above, double centroid}) spectrum(double hz) {
    const n = 8192;
    final re = Float64List(n), im = Float64List(n);
    for (var i = 0; i < math.min(n, x.length); i++) {
      // Hann: que el borde de la ventana no sume agudos falsos.
      re[i] = x[i] * (0.5 - 0.5 * math.cos(2 * math.pi * i / (n - 1)));
    }
    _fft(re, im);
    var total = 0.0, high = 0.0, moment = 0.0;
    for (var k = 1; k < n ~/ 2; k++) {
      final p = re[k] * re[k] + im[k] * im[k];
      final f = k * musicRate / n;
      total += p;
      moment += p * f;
      if (f > hz) high += p;
    }
    return (above: high / total, centroid: moment / total);
  }
}

void _fft(Float64List re, Float64List im) {
  final n = re.length;
  for (var i = 1, j = 0; i < n; i++) {
    var bit = n >> 1;
    for (; j & bit != 0; bit >>= 1) {
      j ^= bit;
    }
    j ^= bit;
    if (i < j) {
      var t = re[i];
      re[i] = re[j];
      re[j] = t;
      t = im[i];
      im[i] = im[j];
      im[j] = t;
    }
  }
  for (var len = 2; len <= n; len <<= 1) {
    final a = -2 * math.pi / len;
    for (var i = 0; i < n; i += len) {
      for (var k = 0; k < len ~/ 2; k++) {
        final c = math.cos(a * k), s = math.sin(a * k);
        final ur = re[i + k], ui = im[i + k];
        final vr = re[i + k + len ~/ 2] * c - im[i + k + len ~/ 2] * s;
        final vi = re[i + k + len ~/ 2] * s + im[i + k + len ~/ 2] * c;
        re[i + k] = ur + vr;
        im[i + k] = ui + vi;
        re[i + k + len ~/ 2] = ur - vr;
        im[i + k + len ~/ 2] = ui - vi;
      }
    }
  }
}

/// [count] veces [e] (cada una con su azar), una tras otra.
List<Medida> tocar(SfxEvent e, {int count = 24, double seconds = 2}) {
  final s = SfxSynth()..volume = 1;
  final n = (seconds * musicRate).round();
  return [
    for (var k = 0; k < count; k++)
      () {
        s.play(e);
        final l = Float64List(n), r = Float64List(n);
        s.render(l, r, n);
        return Medida(l);
      }(),
  ];
}

/// Topes de §10.11 (dBFS, volumen al 100 %, el peor de 24).
const topes = <String, ({double peak, double rms})>{
  'plip': (peak: -35, rms: -47),
  'montura vadeando': (peak: -39, rms: -52),
  'brazada': (peak: -36, rms: -51),
  'chapuzón entrar': (peak: -31, rms: -46),
  'chapuzón caer': (peak: -22, rms: -39),
  'chapuzón salir': (peak: -37, rms: -52),
  'pez': (peak: -28, rms: -40),
  'corcho': (peak: -22, rms: -36),
};

void main() {
  final brazadas = SwimStrokes();
  final sonidos = <String, SfxEvent>{
    'plip': const SfxEvent(SfxKind.step,
        surface: Surface.water, gain: 0.9, pitch: 0.85),
    'montura vadeando': SfxEvent(SfxKind.step,
        surface: Surface.water, gain: 0.45, pitch: 0.75 / math.sqrt(1.6)),
    'brazada': brazadas.step(1, swimming: true, speed: 3)!,
    'chapuzón entrar': splash(entering: true, down: 0.6, distance: 0)!,
    'chapuzón caer': splash(entering: true, down: 12, distance: 0)!,
    'chapuzón salir': splash(entering: false, down: 0, distance: 0)!,
    'pez': fishPlop(size: 1, distance: 0)!,
    'corcho': const SfxEvent(SfxKind.bobberPlop, gain: 1),
  };

  group('topes (§10.11)', () {
    for (final MapEntry(key: name, value: e) in sonidos.entries) {
      test('$name: pico y RMS bajo el tope', () {
        final tope = topes[name]!;
        for (final m in tocar(e)) {
          expect(db(m.peak), lessThanOrEqualTo(tope.peak), reason: name);
          expect(db(m.rms), lessThanOrEqualTo(tope.rms), reason: name);
          expect(m.peak, greaterThan(1e-4), reason: '$name suena');
        }
      });
    }

    test('la orilla: un lamido de fondo bajo −58 dBFS RMS', () {
      for (final surf in [0.0, 1.0]) {
        final a = AmbientSynth()
          ..volume = 1
          ..target = AmbientLevels(water: 1, surf: surf);
        final n = (20 * musicRate).round();
        final l = Float64List(n), r = Float64List(n);
        a.render(l, r, n);
        final m = Medida(Float64List.sublistView(l, 3 * musicRate));
        expect(db(m.rms), lessThanOrEqualTo(surf > 0 ? -55 : -60),
            reason: 'surf $surf');
        expect(db(m.peak), lessThanOrEqualTo(-38), reason: 'surf $surf');
        expect(db(m.rms), greaterThan(-75), reason: 'se oye, surf $surf');
        // Suave: casi nada sobre 3 kHz, sin saltos.
        expect(m.spectrum(3000).above, lessThan(0.01), reason: 'surf $surf');
        expect(m.jump, lessThan(0.1), reason: 'surf $surf');
      }
    });
  });

  group('suena a agua suave (§10.11)', () {
    test('el plip: redondo, sin siseo y sin clic', () {
      for (final m in tocar(sonidos['plip']!)) {
        final s = m.spectrum(3000);
        expect(s.above, lessThan(0.02), reason: 'sin ruido agudo');
        expect(s.centroid, lessThan(900));
        expect(m.jump, lessThan(0.15), reason: 'sin clic');
        // Empieza y termina en silencio.
        expect(m.x.first.abs(), lessThan(m.peak * 0.02));
      }
    });

    test('la brazada: un murmullo grave, sin clic', () {
      for (final m in tocar(sonidos['brazada']!)) {
        final s = m.spectrum(2000);
        expect(s.above, lessThan(0.01));
        expect(s.centroid, lessThan(450));
        expect(m.jump, lessThan(0.1));
      }
    });

    test('el chapuzón: apagado (antes subía a 2,6 kHz)', () {
      for (final m in tocar(sonidos['chapuzón entrar']!, count: 8)) {
        expect(m.spectrum(4000).above, lessThan(0.02));
      }
    });

    test('nunca dos iguales: tono y fuerza al azar', () {
      for (final name in ['plip', 'brazada', 'chapuzón entrar']) {
        final ms = tocar(sonidos[name]!, count: 16);
        final peaks = ms.map((m) => db(m.peak)).toList();
        final tones = ms.map((m) => m.spectrum(20000).centroid).toList();
        double spread(List<double> v) =>
            v.reduce(math.max) - v.reduce(math.min);
        expect(spread(peaks), greaterThan(1.5), reason: '$name: fuerza');
        expect(spread(tones), greaterThan(40), reason: '$name: tono');
      }
    });
  });

  group('la montura grande (§10.11)', () {
    test('su brazada es más grave, no más fuerte', () {
      final r = SwimStrokes(), big = SwimStrokes();
      final small = r.step(1, swimming: true, speed: 1.6)!;
      final large = big.step(1, swimming: true, speed: 1.6, size: 3)!;
      expect(large.pitch, lessThan(small.pitch * 0.75));
      expect(large.gain, closeTo(small.gain, 1e-9));
      double mean(List<double> v) => v.reduce((a, b) => a + b) / v.length;
      final ms = tocar(small, count: 12), ml = tocar(large, count: 12);
      expect(mean([for (final m in ml) m.spectrum(20000).centroid]),
          lessThan(mean([for (final m in ms) m.spectrum(20000).centroid])));
      expect(mean([for (final m in ml) db(m.rms)]),
          lessThanOrEqualTo(mean([for (final m in ms) db(m.rms)]) + 0.5));
    });

    test('su chapuzón también: más grave, igual de fuerte', () {
      final one = splash(entering: true, down: 1, distance: 0)!;
      final two = splash(entering: true, down: 1, distance: 0, size: 2.5)!;
      expect(two.gain, closeTo(one.gain, 1e-9));
      expect(two.pitch, lessThan(one.pitch));
    });
  });

  group('las brazadas (§10.11)', () {
    test('suenan nadando y moviéndose; quieto, buceando o fuera, no', () {
      final s = SwimStrokes();
      var n = 0;
      for (var i = 0; i < 600; i++) {
        if (s.step(1 / 60, swimming: true, speed: 1.2) != null) n++;
      }
      // 10 s a ~1,3 s por brazada.
      expect(n, inInclusiveRange(6, 10));
      for (var i = 0; i < 600; i++) {
        expect(s.step(1 / 60, swimming: true, speed: 0.1), isNull);
        expect(s.step(1 / 60, swimming: false, speed: 2), isNull);
      }
    });

    test('la primera llega pronto; lo grande, más espaciado', () {
      final s = SwimStrokes();
      var t = 0.0;
      while (s.step(1 / 60, swimming: true, speed: 1) == null) {
        t += 1 / 60;
      }
      expect(t, closeTo(SwimStrokes.firstAt, 0.03));
      expect(SwimStrokes.interval(1, 3), greaterThan(SwimStrokes.interval(1, 0)));
      expect(SwimStrokes.interval(3, 0), lessThan(SwimStrokes.interval(0.5, 0)));
    });
  });
}
