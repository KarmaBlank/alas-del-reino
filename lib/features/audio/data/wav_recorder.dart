import 'dart:typed_data';

/// Graba la mezcla en un `.wav` (16 bits estéreo) para el video por
/// cuadros (`trailer.md` §6): recibe bloques a [inRate] y los pasa a
/// [outRate] con interpolación lineal, sin cortes entre bloques. Dart
/// puro.
class WavRecorder {
  WavRecorder({required this.inRate, this.outRate = 48000});

  final int inRate, outRate;

  final BytesBuilder _data = BytesBuilder(copy: false);

  // La última muestra del bloque anterior (para interpolar el borde) y
  // dónde cae la próxima de salida, en muestras de entrada desde ella.
  double _prevL = 0, _prevR = 0, _pos = 0;
  bool _started = false;

  /// Muestras (estéreo) de salida grabadas.
  int get frames => _data.length ~/ 4;

  /// Agrega [count] muestras estéreo intercaladas de [block].
  void add(Int16List block, int count) {
    if (count <= 0) return;
    final step = inRate / outRate;
    final out = BytesBuilder(copy: false);
    final tmp = ByteData(4);
    if (!_started) {
      _started = true;
      _prevL = block[0].toDouble();
      _prevR = block[1].toDouble();
      _pos = 0;
    }
    // Índice -1 = la muestra previa; 0..count-1 = el bloque.
    double at(int i, int ch) =>
        i < 0 ? (ch == 0 ? _prevL : _prevR) : block[2 * i + ch].toDouble();
    // _pos cuenta desde la previa (índice -1).
    while (_pos < count) {
      final i = _pos.floor();
      final f = _pos - i;
      final l = at(i - 1, 0) + (at(i, 0) - at(i - 1, 0)) * f;
      final r = at(i - 1, 1) + (at(i, 1) - at(i - 1, 1)) * f;
      tmp
        ..setInt16(0, l.round().clamp(-32768, 32767), Endian.little)
        ..setInt16(2, r.round().clamp(-32768, 32767), Endian.little);
      out.add(Uint8List.fromList(tmp.buffer.asUint8List()));
      _pos += step;
    }
    _pos -= count;
    _prevL = block[2 * (count - 1)].toDouble();
    _prevR = block[2 * (count - 1) + 1].toDouble();
    _data.add(out.takeBytes());
  }

  /// El archivo completo (cabecera RIFF + datos).
  Uint8List toWav() {
    final data = _data.toBytes();
    final h = ByteData(44);
    void tag(int at, String s) {
      for (var i = 0; i < 4; i++) {
        h.setUint8(at + i, s.codeUnitAt(i));
      }
    }

    tag(0, 'RIFF');
    h.setUint32(4, 36 + data.length, Endian.little);
    tag(8, 'WAVE');
    tag(12, 'fmt ');
    h
      ..setUint32(16, 16, Endian.little)
      ..setUint16(20, 1, Endian.little) // PCM
      ..setUint16(22, 2, Endian.little)
      ..setUint32(24, outRate, Endian.little)
      ..setUint32(28, outRate * 4, Endian.little)
      ..setUint16(32, 4, Endian.little)
      ..setUint16(34, 16, Endian.little);
    tag(36, 'data');
    h.setUint32(40, data.length, Endian.little);
    return (BytesBuilder(copy: false)
          ..add(h.buffer.asUint8List())
          ..add(data))
        .toBytes();
  }
}
