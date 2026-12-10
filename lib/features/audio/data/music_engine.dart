import 'dart:async';
import 'dart:io';
import 'dart:isolate';
import 'dart:typed_data';

import '../domain/ambient_director.dart';
import '../domain/music/synth.dart';
import '../domain/sfx_rules.dart';
import '../domain/music_director.dart';
import 'wav_recorder.dart';
import 'wave_out.dart';

/// El isolate de la música (`audio.md` §8.5): sintetiza, mezcla y llena
/// los búferes de `waveOut`. El hilo del juego solo le manda mensajes:
///
/// - `{'play': tema o null, 'in': s, 'out': s}`: cambio de tema;
/// - `{'volume': 0..1}`;
/// - `{'ambient': [viento, ráfagas, hojas, nube]}`: niveles buscados del
///   ambiente (`audio.md` §9), cada uno 0..1;
/// - `{'ambientVolume': 0..1}`: también el de los efectos (§10.8);
/// - `{'sfx': [...]}`: un efecto (`SfxEvent.toList`);
/// - `{'stop': true}`: cierra la salida y termina.
///
/// Con [capture] (el video por cuadros, `trailer.md` §6) no suena: la
/// mezcla avanza con el tiempo simulado y se graba en un `.wav`:
///
/// - `{'render': s}`: avanza s segundos (un cuadro, 1/60);
/// - `{'record': true}`: desde ahora se graba (false: deja de grabar);
/// - `{'save': ruta, 'reply': SendPort}`: escribe el `.wav` y contesta
///   true (o false si no pudo).
///
/// Devuelve su puerto, o null si no hay salida (otra plataforma).
Future<SendPort?> spawnMusicEngine({bool capture = false}) async {
  if (!Platform.isWindows && !capture) return null;
  final rx = ReceivePort();
  try {
    await Isolate.spawn(capture ? _captureMain : _engineMain, rx.sendPort,
        debugName: 'musica');
    final first = await rx.first.timeout(const Duration(seconds: 10));
    return first is SendPort ? first : null;
  } catch (_) {
    rx.close();
    return null;
  }
}

/// Los mensajes comunes a las dos salidas (volumen, ambiente, efectos,
/// tema).
void _apply(MusicMixer mixer, Map<dynamic, dynamic> m) {
  final v = m['volume'];
  if (v is num) mixer.volume = v.toDouble();
  final av = m['ambientVolume'];
  if (av is num) {
    mixer.ambient.volume = av.toDouble();
    mixer.sfx.volume = av.toDouble();
  }
  final fx = m['sfx'];
  if (fx is List) {
    final e = SfxEvent.fromList(fx);
    if (e != null) mixer.sfx.play(e);
  }
  final amb = m['ambient'];
  if (amb is List) mixer.ambient.target = AmbientLevels.fromList(amb);
  if (m.containsKey('play')) {
    mixer.play(m['play'] as String?,
        fadeIn: (m['in'] as num?)?.toDouble() ?? 3,
        fadeOut: (m['out'] as num?)?.toDouble() ?? 3);
  }
}

/// El video por cuadros (`trailer.md` §6): sin placa, al paso del juego.
void _captureMain(SendPort reply) {
  final rx = ReceivePort();
  final mixer = MusicMixer(musicThemes)..warmUp();
  reply.send(rx.sendPort);
  final rec = WavRecorder(inRate: musicRate);
  var recording = false;
  var acc = 0.0;
  var block = Int16List(0);
  rx.listen((m) {
    if (m is! Map) return;
    _apply(mixer, m);
    final dt = m['render'];
    if (dt is num) {
      acc += dt * musicRate;
      final n = acc.floor();
      acc -= n;
      if (n > 0) {
        if (block.length < n * 2) block = Int16List(n * 2);
        mixer.render(block, n);
        if (recording) rec.add(block, n);
      }
    }
    final record = m['record'];
    if (record is bool) recording = record;
    final path = m['save'];
    if (path is String) {
      var ok = true;
      try {
        File(path).writeAsBytesSync(rec.toWav());
      } on FileSystemException {
        ok = false;
      }
      (m['reply'] as SendPort?)?.send(ok);
    }
    if (m['stop'] == true) rx.close();
  });
}

void _engineMain(SendPort reply) {
  // 6 × 1 024 (≈ 0,14 s): que el paso caiga con el pie (§10.8).
  final out = WaveOut.open(rate: musicRate, frames: 1024, buffers: 6);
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
    _apply(mixer, m);
    if (m['stop'] == true) {
      timer?.cancel();
      out.close();
      rx.close();
    }
  });
  // Llena cada búfer libre; con 6 de ~23 ms hay ~0,14 s de colchón.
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
