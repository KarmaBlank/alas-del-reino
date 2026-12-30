import 'dart:ffi';
import 'dart:typed_data';

/// Números que dos isolates leen sin copiarlos (`rendimiento.md` §10.18).
///
/// La memoria sale del sistema, no de Dart: el otro isolate la abre por su
/// dirección. Se libera sola cuando nadie más usa la lista de aquí.
abstract final class SharedMemory {
  /// Solo en Windows de 64 bits, donde lo escrito antes de un aviso ya se ve
  /// cuando se ve el aviso. En otro lado, listas comunes y nadie las comparte.
  static final bool available = Abi.current() == Abi.windowsX64;

  static final _lib = DynamicLibrary.open('ucrtbase.dll');
  static final _calloc = _lib.lookupFunction<
      Pointer<Void> Function(Size, Size),
      Pointer<Void> Function(int, int)>('calloc', isLeaf: true);
  static final _free =
      _lib.lookup<NativeFunction<Void Function(Pointer<Void>)>>('free');

  /// La dirección de cada lista de aquí.
  static final Expando<int> _addresses = Expando('SharedMemory');

  static Pointer<Void> _take(int bytes) {
    final p = _calloc(bytes == 0 ? 16 : bytes, 1);
    if (p == nullptr) throw OutOfMemoryError();
    return p;
  }

  static Float32List floats(int n) {
    if (!available) return Float32List(n);
    final p = _take(n * 4);
    final list = p.cast<Float>().asTypedList(n, finalizer: _free);
    _addresses[list] = p.address;
    return list;
  }

  static Uint8List bytes(int n) {
    if (!available) return Uint8List(n);
    final p = _take(n);
    final list = p.cast<Uint8>().asTypedList(n, finalizer: _free);
    _addresses[list] = p.address;
    return list;
  }

  static Int64List words(int n) {
    if (!available) return Int64List(n);
    final p = _take(n * 8);
    final list = p.cast<Int64>().asTypedList(n, finalizer: _free);
    _addresses[list] = p.address;
    return list;
  }

  static Int32List ints(int n) {
    if (!available) return Int32List(n);
    final p = _take(n * 4);
    final list = p.cast<Int32>().asTypedList(n, finalizer: _free);
    _addresses[list] = p.address;
    return list;
  }

  static Float64List doubles(int n) {
    if (!available) return Float64List(n);
    final p = _take(n * 8);
    final list = p.cast<Double>().asTypedList(n, finalizer: _free);
    _addresses[list] = p.address;
    return list;
  }

  /// La dirección de una lista hecha aquí, para el otro isolate.
  static int addressOf(TypedData list) => _addresses[list]!;

  /// Lo mismo, visto desde el otro isolate. Vale mientras quien la hizo la
  /// tenga a mano.
  static Float32List floatsAt(int address, int n) =>
      Pointer<Float>.fromAddress(address).asTypedList(n);
  static Uint8List bytesAt(int address, int n) =>
      Pointer<Uint8>.fromAddress(address).asTypedList(n);
  static Int64List wordsAt(int address, int n) =>
      Pointer<Int64>.fromAddress(address).asTypedList(n);
  static Int32List intsAt(int address, int n) =>
      Pointer<Int32>.fromAddress(address).asTypedList(n);
  static Float64List doublesAt(int address, int n) =>
      Pointer<Double>.fromAddress(address).asTypedList(n);
}
