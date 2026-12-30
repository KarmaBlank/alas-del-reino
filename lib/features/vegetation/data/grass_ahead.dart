import 'dart:typed_data';

import '../../../core/workers/frame_helper.dart';
import '../../../core/workers/shared_memory.dart';
import 'grass_ring_store.dart';

/// Lo que se ve de un anillo de hierba, hecho por el ayudante mientras el
/// hilo que dibuja prepara otra cosa (`rendimiento.md` §10.18): qué teselas
/// entran en la vista y sus registros ya juntos para la GPU.
class GrassAhead {
  GrassAhead(this.store);

  final GrassRingStore store;
  final FrameLane _lane = FrameLane(run, 9);

  /// Los cuatro costados de la vista. El plano cercano y el lejano no van:
  /// el cercano se ajusta más tarde, y una tesela que solo él deja afuera
  /// no se ve igual.
  static const sideFloats = 16;
  final Float64List _planes = SharedMemory.doubles(sideFloats);
  Int32List _slots = SharedMemory.ints(0);
  Float32List _packed = SharedMemory.floats(0);
  int _version = -1;

  /// Cuántas se ven y cuántas de esas están al revés (van al final).
  int count = 0, flippedCount = 0;

  /// Las casillas que se ven, en orden.
  Int32List get slots => Int32List.sublistView(_slots, 0, count);

  /// Los registros: primero las del derecho, después las del revés.
  Float32List get front => Float32List.sublistView(
      _packed, 0, (count - flippedCount) * GrassRingStore.recordFloats);
  Float32List get back => Float32List.sublistView(
      _packed,
      (count - flippedCount) * GrassRingStore.recordFloats,
      count * GrassRingStore.recordFloats);

  /// Pide la cuenta para la vista de [planes] (sus primeros
  /// [sideFloats] números).
  void post(Float64List planes) {
    _version = -1;
    final n = store.length;
    if (n == 0 || !_lane.idle) return;
    if (_slots.length < n) {
      final room = store.records.length ~/ GrassRingStore.recordFloats * 2;
      _slots = SharedMemory.ints(room);
      _packed = SharedMemory.floats(room * GrassRingStore.recordFloats);
    }
    _planes.setRange(0, sideFloats, planes);
    final used = <TypedData>[
      store.bounds, store.allRecords, store.allFlipped, //
      _planes, _slots, _packed,
    ];
    _lane.args[0] = n;
    for (var i = 0; i < used.length; i++) {
      _lane.args[1 + i] = SharedMemory.addressOf(used[i]);
    }
    _version = store.version;
    _lane.post(used);
  }

  /// Si lo pedido sirve para la vista de [planes]: los mismos costados,
  /// número por número, y la hierba sin tocar.
  bool take(Float64List planes) {
    if (_version != store.version || planes.length < sideFloats) return false;
    for (var i = 0; i < sideFloats; i++) {
      if (planes[i] != _planes[i]) return false;
    }
    if (!_lane.finish()) return false;
    count = _lane.args[7];
    flippedCount = _lane.args[8];
    return true;
  }

  /// La cuenta. Corre en el ayudante.
  static void run(Int64List a) {
    final n = a[0];
    const floats = GrassRingStore.recordFloats;
    final flipped = SharedMemory.bytesAt(a[3], n);
    final slots = SharedMemory.intsAt(a[5], n);
    final count = GrassRingStore.cut(SharedMemory.floatsAt(a[1], n * 6), n,
        SharedMemory.doublesAt(a[4], sideFloats), slots);
    var back = 0;
    for (var s = 0; s < count; s++) {
      back += flipped[slots[s]];
    }
    // De a cuatro números: la mitad de lo que tarda registro por registro.
    final from = Float32x4List.sublistView(
        SharedMemory.floatsAt(a[2], n * floats));
    final to = Float32x4List.sublistView(
        SharedMemory.floatsAt(a[6], count * floats));
    const quads = floats ~/ 4;
    var front = 0, behind = count - back;
    for (var s = 0; s < count; s++) {
      final slot = slots[s];
      final f = slot * quads;
      final t = (flipped[slot] == 0 ? front++ : behind++) * quads;
      for (var q = 0; q < quads; q++) {
        to[t + q] = from[f + q];
      }
    }
    a[7] = count;
    a[8] = back;
  }
}
