import 'dart:async';
import 'dart:io';
import 'dart:isolate';
import 'dart:typed_data';

import 'shared_memory.dart';

/// Una cuenta para el ayudante: lee y escribe por las direcciones de [args].
/// Función de nivel superior o estática, sin guardar nada entre llamadas.
typedef FrameJob = void Function(Int64List args);

/// Un núcleo que adelanta cuentas del cuadro que se está armando
/// (`rendimiento.md` §10.18).
///
/// `WorkerPool` contesta uno o varios cuadros después, con el resultado
/// copiado. Esto es para lo que hace falta en el mismo cuadro: los datos
/// están en [SharedMemory], el aviso cuesta ~1 µs y el que dibuja recoge el
/// resultado cuando le toca. Si no está, hace la cuenta él: nunca se dibuja
/// algo distinto por usar el ayudante.
final class FrameHelper {
  FrameHelper._();

  static final shared = FrameHelper._();

  /// `ALAS_AYUDANTE=0`: todo en el hilo que dibuja (para comparar).
  static bool enabled = Platform.environment['ALAS_AYUDANTE'] != '0';

  SendPort? _out;
  Future<void>? _starting;
  bool get ready => _out != null && enabled;

  /// Crea el isolate (en la carga: crear uno en pleno juego frena todo).
  Future<void> start() => _starting ??= _spawn();

  Future<void> _spawn() async {
    if (!enabled || !SharedMemory.available) return;
    final first = ReceivePort();
    await Isolate.spawn(_main, first.sendPort, debugName: 'ayudante');
    _out = await first.first as SendPort;
  }

  static void _main(SendPort back) {
    final inbox = RawReceivePort();
    inbox.handler = (Object? m) {
      final (job, address, length, turn) = m! as (FrameJob, int, int, int);
      final block = SharedMemory.wordsAt(address, length);
      var ok = 1;
      try {
        job(Int64List.sublistView(block, FrameLane.head));
      } catch (_) {
        ok = 0;
      }
      block[1] = ok;
      _publish(block, turn);
    };
    back.send(inbox.sendPort);
  }

  /// Aparte para que el compilador no la adelante a lo que escribió el
  /// trabajo.
  @pragma('vm:never-inline')
  static void _publish(Int64List block, int turn) => block[0] = turn;
}

/// Un trabajo que se repite cada cuadro, de a uno a la vez.
final class FrameLane {
  FrameLane(this.job, int argCount)
      : _block = SharedMemory.words(head + argCount);

  /// Lo primero del bloque: el último turno hecho y si salió bien.
  static const head = 2;

  final FrameJob job;
  final Int64List _block;
  late final Int64List args = Int64List.sublistView(_block, head);
  int _turn = 0;

  /// Lo que el ayudante lee ahora: no se puede soltar hasta que termine,
  /// aunque aquí ya no se use.
  static final List<(FrameLane, List<Object>)> _held = [];

  /// Cuántas veces se recogió hecho, cuántas hubo que esperar y cuántas no
  /// llegó (para medir).
  static int taken = 0, waited = 0, missed = 0, waitedUs = 0;

  /// Hasta cuánto se espera una cuenta que ya está en camino (µs): por la
  /// mitad, hacerla de nuevo cuesta más.
  static int patienceUs = 300;

  bool get idle => _read(_block) == _turn;

  /// Manda la cuenta con los [args] ya puestos. [using]: las listas que
  /// lee o escribe. Solo con [idle].
  void post(List<Object> using) {
    assert(idle);
    _held.removeWhere((h) => h.$1.idle);
    _held.add((this, using));
    _turn++;
    FrameHelper.shared._out!
        .send((job, SharedMemory.addressOf(_block), _block.length, _turn));
  }

  /// Si la última cuenta está lista. Si falta, la espera a lo sumo
  /// [patienceUs].
  bool finish() {
    if (_turn == 0) return false;
    if (!idle) {
      waited++;
      final sw = Stopwatch()..start();
      while (!idle) {
        if (sw.elapsedMicroseconds > patienceUs) {
          missed++;
          waitedUs += sw.elapsedMicroseconds;
          return false;
        }
      }
      waitedUs += sw.elapsedMicroseconds;
    }
    taken++;
    return _block[1] == 1;
  }

  /// Aparte para que se lea de la memoria en cada vuelta.
  @pragma('vm:never-inline')
  static int _read(Int64List block) => block[0];
}
