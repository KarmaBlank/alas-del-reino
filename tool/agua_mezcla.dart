// Mezcla de prueba del agua (`audio.md` §10.11): 20 s caminando en lo
// bajito, nadando y montando en el agua, con el piano de día de fondo,
// sintetizados con el mismo mezclador del juego (sin abrir el juego).
//
//   dart run tool/agua_mezcla.dart <carpeta> [nombre]
//
// Escribe <nombre>.wav (con música), <nombre>_agua.wav (solo agua) y
// <nombre>.txt con el pico y el RMS de cada tramo.
import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/audio/domain/ambient_director.dart';
import 'package:alas_del_reino/features/audio/domain/music/synth.dart';
import 'package:alas_del_reino/features/audio/domain/music_director.dart';
import 'package:alas_del_reino/features/audio/domain/sfx_rules.dart';
import 'package:alas_del_reino/features/audio/domain/world_sounds.dart'
    as sounds;

/// Un tramo de la escena.
typedef Tramo = ({String nombre, double desde, double hasta});

const tramos = <Tramo>[
  (nombre: 'caminando en lo bajito', desde: 0, hasta: 7),
  (nombre: 'nadando', desde: 7, hasta: 13),
  (nombre: 'montura vadeando', desde: 13, hasta: 17),
  (nombre: 'montura nadando', desde: 17, hasta: 20),
];

/// Los efectos de la escena, con su tiempo (s). Los mismos que manda el
/// juego (`music_controller.dart`, `world_game.dart`).
List<({double t, SfxEvent e})> escena() {
  final out = <({double t, SfxEvent e})>[];
  void add(double t, SfxEvent? e) {
    if (e != null) out.add((t: t, e: e));
  }

  // Caminando en lo bajito a 1,4 u/s: dos pasos por ciclo de zancada.
  final paso = 1 / (2 * SfxRules.travelerCycles(1.4));
  var pie = 0;
  for (var t = 0.3; t < 6.9; t += paso) {
    add(t, SfxEvent(SfxKind.step,
        surface: Surface.water,
        gain: 0.9,
        pitch: 0.85,
        pan: 0.5 + (pie == 0 ? -0.06 : 0.06)));
    pie ^= 1;
  }
  // Se mete a nadar y sale a los 6 s.
  add(7, sounds.splash(entering: true, down: 0.6, distance: 0.6));
  for (final (t, e) in nadar(7.2, 12.9, rapidez: 1.1, tamano: 0)) {
    add(t, e);
  }
  add(13, sounds.splash(entering: false, down: 0, distance: 0.6));
  // Montura (tamaño 1,6) al paso en el agua baja: 4 apoyos por ciclo.
  const tamano = 1.6;
  final tono = (0.75 / math.sqrt(tamano)).clamp(0.45, 0.9);
  for (var t = 13.4; t < 16.9; t += 0.21) {
    add(t, SfxEvent(SfxKind.step,
        surface: Surface.water, gain: 0.45, pitch: tono, pan: 0.5));
  }
  // …y nadando en lo hondo.
  for (final (t, e) in nadar(17.1, 20, rapidez: 1.6, tamano: tamano)) {
    add(t, e);
  }
  return out..sort((a, b) => a.t.compareTo(b.t));
}

/// Las brazadas mientras nada (§10.11; antes no sonaba nada), con la
/// misma regla que el juego a 60 cuadros por segundo.
Iterable<(double, SfxEvent)> nadar(double desde, double hasta,
    {required double rapidez, required double tamano}) sync* {
  final brazadas = sounds.SwimStrokes();
  const dt = 1 / 60;
  for (var t = desde; t < hasta; t += dt) {
    final e = brazadas.step(dt,
        swimming: true, speed: rapidez, size: tamano);
    if (e != null) yield (t, e);
  }
}

void main(List<String> args) {
  final dir = Directory(args.isEmpty ? '.' : args[0])
    ..createSync(recursive: true);
  final nombre = args.length > 1 ? args[1] : 'agua';
  final txt = StringBuffer();
  final eventos = escena();

  ({Float64List l, Float64List r}) render(
      {required bool musica, required bool agua, String? wav}) {
    const segundos = 20.0;
    final n = (segundos * musicRate).round();
    final m = MusicMixer({'day': MusicTheme.day.piece});
    if (agua) m.ambient.target = const AmbientLevels(water: 0.8, surf: 0.1);
    if (musica) m.play('day', fadeIn: 0.01);
    final l = Float64List(n), r = Float64List(n);
    final bytes = ByteData(44 + n * 4);
    const block = 256;
    final out = Int16List(block * 2);
    var next = 0;
    for (var done = 0; done < n; done += block) {
      final k = math.min(block, n - done);
      final t = done / musicRate;
      while (next < eventos.length && eventos[next].t <= t) {
        final e = eventos[next++].e;
        if (agua) m.sfx.play(e);
      }
      m.render(out, k);
      for (var i = 0; i < k; i++) {
        l[done + i] = out[2 * i] / 32767;
        r[done + i] = out[2 * i + 1] / 32767;
        bytes.setInt16(44 + (done + i) * 4, out[2 * i], Endian.little);
        bytes.setInt16(46 + (done + i) * 4, out[2 * i + 1], Endian.little);
      }
    }
    if (wav != null) {
      void tag(int at, String s) {
        for (var i = 0; i < 4; i++) {
          bytes.setUint8(at + i, s.codeUnitAt(i));
        }
      }

      tag(0, 'RIFF');
      bytes.setUint32(4, 36 + n * 4, Endian.little);
      tag(8, 'WAVE');
      tag(12, 'fmt ');
      bytes
        ..setUint32(16, 16, Endian.little)
        ..setUint16(20, 1, Endian.little)
        ..setUint16(22, 2, Endian.little)
        ..setUint32(24, musicRate, Endian.little)
        ..setUint32(28, musicRate * 4, Endian.little)
        ..setUint16(32, 4, Endian.little)
        ..setUint16(34, 16, Endian.little);
      tag(36, 'data');
      bytes.setUint32(40, n * 4, Endian.little);
      File('${dir.path}/$wav.wav')
          .writeAsBytesSync(bytes.buffer.asUint8List());
    }
    return (l: l, r: r);
  }

  String db(double x) =>
      x <= 1e-9 ? '−∞' : (20 * math.log(x) / math.ln10).toStringAsFixed(1);

  ({double peak, double rms}) medir(
      Float64List l, Float64List r, int a, int b) {
    var peak = 0.0, sum = 0.0;
    for (var i = a; i < b; i++) {
      peak = math.max(peak, math.max(l[i].abs(), r[i].abs()));
      sum += l[i] * l[i] + r[i] * r[i];
    }
    return (peak: peak, rms: math.sqrt(sum / (2 * math.max(1, b - a))));
  }

  final agua = render(musica: false, agua: true, wav: '${nombre}_agua');
  final todo = render(musica: true, agua: true, wav: nombre);
  final musica = render(musica: true, agua: false);
  txt.writeln('# $nombre: dBFS (volúmenes del juego: música, ambiente y '
      'efectos al 60 %)');
  txt.writeln('tramo | agua pico | agua RMS | música RMS | mezcla RMS');
  void fila(String nombre, int a, int b) {
    final w = medir(agua.l, agua.r, a, b);
    final mu = medir(musica.l, musica.r, a, b);
    final x = medir(todo.l, todo.r, a, b);
    txt.writeln('$nombre | ${db(w.peak)} | ${db(w.rms)} | '
        '${db(mu.rms)} | ${db(x.rms)}');
  }

  for (final t in tramos) {
    fila(t.nombre, (t.desde * musicRate).round(), (t.hasta * musicRate).round());
  }
  fila('20 s', 0, agua.l.length);
  File('${dir.path}/$nombre.txt').writeAsStringSync(txt.toString());
  stdout.write(txt);
}
