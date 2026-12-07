import 'dart:async';
import 'dart:io';
import 'dart:isolate';

import '../domain/ambient_director.dart';
import '../domain/music/synth.dart';
import '../domain/music_director.dart';
import 'wave_out.dart';

/// El isolate de la música (`audio.md` §8.5): sintetiza, mezcla y llena
/// los búferes de `waveOut`. El hilo del juego solo le manda mensajes:
///
/// - `{'play': tema o null, 'in': s, 'out': s}`: cambio de tema;
/// - `{'volume': 0..1}`;
/// - `{'ambient': [viento, ráfagas, hojas, nube]}`: niveles buscados del
///   ambiente (`audio.md` §9), cada uno 0..1;
/// - `{'ambientVolume': 0..1}`;
/// - `{'stop': true}`: cierra la salida y termina.
///
/// Devuelve su puerto, o null si no hay salida (otra plataforma).
Future<SendPort?> spawnMusicEngine() async {
  if (!Platform.isWindows) return null;
  final rx = ReceivePort();
  try {
    await Isolate.spawn(_engineMain, rx.sendPort, debugName: 'musica');
    final first = await rx.first.timeout(const Duration(seconds: 10));
    return first is SendPort ? first : null;
  } catch (_) {
    rx.close();
    return null;
  }
}

void _engineMain(SendPort reply) {
  final out = WaveOut.open(rate: musicRate);
  if (out == null) {
    reply.send(null);
    return;
  }
  final rx = ReceivePort();
  reply.send(rx.sendPort);
  // Sin tema de pelea (§8.8.4): en la pelea el director manda silencio.
  final mixer = MusicMixer(musicThemes);
  Timer? timer;
  rx.listen((m) {
    if (m is! Map) return;
    final v = m['volume'];
    if (v is num) mixer.volume = v.toDouble();
    final av = m['ambientVolume'];
    if (av is num) mixer.ambient.volume = av.toDouble();
    final amb = m['ambient'];
    if (amb is List) mixer.ambient.target = AmbientLevels.fromList(amb);
    if (m.containsKey('play')) {
      mixer.play(m['play'] as String?,
          fadeIn: (m['in'] as num?)?.toDouble() ?? 3,
          fadeOut: (m['out'] as num?)?.toDouble() ?? 3);
    }
    if (m['stop'] == true) {
      timer?.cancel();
      out.close();
      rx.close();
    }
  });
  // Llena cada búfer libre; con 8 de ~46 ms hay ~0,37 s de colchón.
  void pump() {
    for (var b = out.freeBuffer(); b != null; b = out.freeBuffer()) {
      mixer.render(b, out.frames);
      out.submit();
    }
  }

  // Arma todas las piezas y mide su ganancia antes de empezar a sonar
  // (unos segundos de silencio al cargar): después nada traba el bombeo.
  mixer.warmUp();
  timer = Timer.periodic(const Duration(milliseconds: 10), (_) => pump());
}
