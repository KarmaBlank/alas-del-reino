import 'dart:typed_data';

import '../../../core/workers/shared_memory.dart';
import 'grass_tile_data.dart';

/// Las teselas de un anillo de hierba, ya empaquetadas como las quiere la
/// GPU (`rendimiento.md` §4.10).
///
/// El motor, cuando cambia una sola instancia, rehace los datos de toda la
/// malla (~4000–5000 teselas, ~2 ms volando, en 1 de cada 4 cuadros). Aquí
/// poner, quitar o mover una tesela escribe solo lo suyo.
class GrassRingStore {
  /// [sourceFlipped]: si la malla base trae las caras al revés.
  GrassRingStore({this.sourceFlipped = false});

  final bool sourceFlipped;

  /// Matriz (16), color (4) y atributos (12): el registro del motor.
  static const recordFloats = 32;

  /// La caja de la malla en unidades de la tesela (x, z: cuadros; y: u).
  /// Con margen para lo que el shader mueve (alturas del suelo, inclinación,
  /// viento, empujón): si es justa, al girar se recortan teselas en el borde
  /// de la vista.
  static const boxCenter = (1.0, 0.25, 1.0), boxHalf = (2.0, 1.75, 2.0);

  Float32List _records = SharedMemory.floats(0);
  Float32List _bounds = SharedMemory.floats(0);
  Uint8List _flipped = SharedMemory.bytes(0);

  final List<int> ids = [];

  /// En qué casilla está cada tesela.
  final Map<int, int> _slotOf = {};

  /// Sube con cada cambio (para no repetir el recorte).
  int version = 0;

  int get length => ids.length;
  int? slotOf(int id) => _slotOf[id];

  Float32List? _recordsView;
  Uint8List? _flippedView;

  /// Los registros puestos, justos (son la misma memoria, no una copia).
  Float32List get records => _recordsView ??=
      Float32List.sublistView(_records, 0, length * recordFloats);

  /// 1 si a la tesela se le ven las caras al revés.
  Uint8List get flipped =>
      _flippedView ??= Uint8List.sublistView(_flipped, 0, length);

  /// Las cajas en el mundo: 6 floats por tesela (mín. y máx.).
  Float32List get bounds => _bounds;

  /// Los registros y las caras con el lugar de sobra, como están en la
  /// memoria que lee el ayudante (`GrassAhead`).
  Float32List get allRecords => _records;
  Uint8List get allFlipped => _flipped;

  void _resized() {
    _recordsView = null;
    _flippedView = null;
    version++;
  }

  void _grow() {
    if (length * recordFloats < _records.length) return;
    final n = length == 0 ? 256 : length * 2;
    _records = SharedMemory.floats(n * recordFloats)..setAll(0, _records);
    _bounds = SharedMemory.floats(n * 6)..setAll(0, _bounds);
    _flipped = SharedMemory.bytes(n)..setAll(0, _flipped);
  }

  /// Pone la tesela [id] ([data] de [buildGrassTile]) con la matriz
  /// [transform] (16 floats, por columnas).
  void add(int id, Float32List data, List<double> transform) {
    assert(!_slotOf.containsKey(id));
    _grow();
    final slot = length;
    ids.add(id);
    _slotOf[id] = slot;
    final o = slot * recordFloats;
    _records
      ..[o + 16] = data[28]
      ..[o + 17] = data[29]
      ..[o + 18] = data[30]
      ..[o + 19] = 1
      ..setRange(o + 20, o + 32, data, 16);
    _write(slot, transform);
    _resized();
  }

  /// Cambia solo la matriz de la tesela [id], si está.
  void setTransform(int id, List<double> transform) {
    final slot = _slotOf[id];
    if (slot == null) return;
    _write(slot, transform);
    version++;
  }

  void _write(int slot, List<double> m) {
    _records.setRange(slot * recordFloats, slot * recordFloats + 16, m);
    final (cx, cy, cz) = boxCenter;
    final (hx, hy, hz) = boxHalf;
    final b = slot * 6;
    for (var r = 0; r < 3; r++) {
      final x = m[r], y = m[4 + r], z = m[8 + r];
      final c = x * cx + y * cy + z * cz + m[12 + r];
      final h = x.abs() * hx + y.abs() * hy + z.abs() * hz;
      _bounds[b + r] = c - h;
      _bounds[b + 3 + r] = c + h;
    }
    final det = m[0] * (m[5] * m[10] - m[6] * m[9]) -
        m[4] * (m[1] * m[10] - m[2] * m[9]) +
        m[8] * (m[1] * m[6] - m[2] * m[5]);
    _flipped[slot] = sourceFlipped != (det < 0) ? 1 : 0;
  }

  /// Quita la tesela [id]: la última pasa a su casilla.
  void remove(int id) {
    final slot = _slotOf.remove(id);
    if (slot == null) return;
    final last = length - 1;
    if (slot != last) {
      _records.setRange(slot * recordFloats, (slot + 1) * recordFloats,
          _records, last * recordFloats);
      _bounds.setRange(slot * 6, (slot + 1) * 6, _bounds, last * 6);
      _flipped[slot] = _flipped[last];
      final moved = ids[last];
      ids[slot] = moved;
      _slotOf[moved] = slot;
    }
    ids.removeLast();
    _resized();
  }

  /// Junta en [out] las casillas que no quedan del todo detrás de algún
  /// plano ([planes]: normal y constante de cada uno, 4 números).
  void visible(Float64List planes, List<int> out) {
    if (_seen.length < length) _seen = Int32List(length * 2);
    final n = cut(_bounds, length, planes, _seen);
    out.clear();
    for (var i = 0; i < n; i++) {
      out.add(_seen[i]);
    }
  }

  Int32List _seen = Int32List(0);

  /// La cuenta de [visible] sobre [n] cajas; devuelve cuántas puso en [out].
  static int cut(Float32List b, int n, Float64List planes, Int32List out) {
    final p = planes.length;
    var seen = 0;
    for (var i = 0; i < n; i++) {
      final o = i * 6;
      var inside = true;
      for (var k = 0; k < p; k += 4) {
        final x = planes[k], y = planes[k + 1], z = planes[k + 2];
        if (x * b[x < 0 ? o : o + 3] +
                y * b[y < 0 ? o + 1 : o + 4] +
                z * b[z < 0 ? o + 2 : o + 5] +
                planes[k + 3] <
            0) {
          inside = false;
          break;
        }
      }
      if (inside) out[seen++] = i;
    }
    return seen;
  }
}
