import 'dart:ffi';
import 'dart:io';
import 'dart:typed_data';

/// Salida de audio de Windows (`winmm.dll`, `waveOut`) por `dart:ffi`, sin
/// paquetes (`audio.md` §8.1): 16 bits estéreo en [buffers] búferes de
/// [frames] muestras que se vuelven a llenar cuando la placa los termina.
///
/// Se usa desde un solo isolate (el de la música).
class WaveOut {
  WaveOut._(this._handle, this._headers, this._data, this.frames);

  /// Abre el dispositivo por defecto, o null si no hay (u otra
  /// plataforma).
  static WaveOut? open({int rate = 44100, int frames = 2048, int buffers = 8}) {
    if (!Platform.isWindows) return null;
    try {
      _Api.instance;
    } catch (_) {
      return null;
    }
    final api = _Api.instance;
    final fmt = api.alloc(sizeOf<_WaveFormatEx>()).cast<_WaveFormatEx>();
    fmt.ref
      ..wFormatTag = 1 // PCM
      ..nChannels = 2
      ..nSamplesPerSec = rate
      ..nAvgBytesPerSec = rate * 4
      ..nBlockAlign = 4
      ..wBitsPerSample = 16
      ..cbSize = 0;
    final handle = api.alloc(sizeOf<IntPtr>()).cast<IntPtr>();
    final res = api.waveOutOpen(handle, _waveMapper, fmt, 0, 0, 0);
    api.free(fmt.cast());
    final h = handle.value;
    api.free(handle.cast());
    if (res != 0) return null;
    final headers = <Pointer<_WaveHdr>>[];
    final data = <Int16List>[];
    final bytes = frames * 4;
    for (var i = 0; i < buffers; i++) {
      final buf = api.alloc(bytes).cast<Int16>();
      final hdr = api.alloc(sizeOf<_WaveHdr>()).cast<_WaveHdr>();
      hdr.ref
        ..lpData = buf
        ..dwBufferLength = bytes
        // Libre para llenar desde el principio.
        ..dwFlags = 0;
      api.waveOutPrepareHeader(h, hdr, sizeOf<_WaveHdr>());
      hdr.ref.dwFlags |= _whdrDone;
      headers.add(hdr);
      data.add(buf.asTypedList(frames * 2));
    }
    return WaveOut._(h, headers, data, frames);
  }

  static const _waveMapper = 0xFFFFFFFF;
  static const _whdrDone = 0x1;

  final int _handle;
  final List<Pointer<_WaveHdr>> _headers;
  final List<Int16List> _data;

  /// Muestras (estéreo) por búfer.
  final int frames;
  int _next = 0;
  bool _closed = false;

  /// El próximo búfer libre para llenar (en orden), o null si la placa
  /// todavía los tiene todos.
  Int16List? freeBuffer() {
    if (_closed) return null;
    final hdr = _headers[_next];
    return hdr.ref.dwFlags & _whdrDone != 0 ? _data[_next] : null;
  }

  /// Manda a sonar el búfer que dio [freeBuffer].
  void submit() {
    final hdr = _headers[_next];
    hdr.ref.dwFlags &= ~_whdrDone;
    _Api.instance.waveOutWrite(_handle, hdr, sizeOf<_WaveHdr>());
    _next = (_next + 1) % _headers.length;
  }

  void close() {
    if (_closed) return;
    _closed = true;
    final api = _Api.instance;
    api.waveOutReset(_handle);
    for (final hdr in _headers) {
      api.waveOutUnprepareHeader(_handle, hdr, sizeOf<_WaveHdr>());
      api.free(hdr.ref.lpData.cast());
      api.free(hdr.cast());
    }
    api.waveOutClose(_handle);
  }
}

// WAVEFORMATEX (18 bytes; los campos caen igual con o sin empaquetar).
final class _WaveFormatEx extends Struct {
  @Uint16()
  external int wFormatTag;
  @Uint16()
  external int nChannels;
  @Uint32()
  external int nSamplesPerSec;
  @Uint32()
  external int nAvgBytesPerSec;
  @Uint16()
  external int nBlockAlign;
  @Uint16()
  external int wBitsPerSample;
  @Uint16()
  external int cbSize;
}

// WAVEHDR (48 bytes en 64 bits).
final class _WaveHdr extends Struct {
  external Pointer<Int16> lpData;
  @Uint32()
  external int dwBufferLength;
  @Uint32()
  external int dwBytesRecorded;
  @IntPtr()
  external int dwUser;
  @Uint32()
  external int dwFlags;
  @Uint32()
  external int dwLoops;
  external Pointer<Void> lpNext;
  @IntPtr()
  external int reserved;
}

typedef _OpenC = Uint32 Function(Pointer<IntPtr>, Uint32, Pointer<_WaveFormatEx>,
    IntPtr, IntPtr, Uint32);
typedef _OpenD = int Function(
    Pointer<IntPtr>, int, Pointer<_WaveFormatEx>, int, int, int);
typedef _HdrC = Uint32 Function(IntPtr, Pointer<_WaveHdr>, Uint32);
typedef _HdrD = int Function(int, Pointer<_WaveHdr>, int);
typedef _HC = Uint32 Function(IntPtr);
typedef _HD = int Function(int);
typedef _AllocC = Pointer<Void> Function(Uint32, IntPtr);
typedef _AllocD = Pointer<Void> Function(int, int);
typedef _FreeC = Pointer<Void> Function(Pointer<Void>);
typedef _FreeD = Pointer<Void> Function(Pointer<Void>);

class _Api {
  _Api._() {
    final mm = DynamicLibrary.open('winmm.dll');
    final k32 = DynamicLibrary.open('kernel32.dll');
    waveOutOpen = mm.lookupFunction<_OpenC, _OpenD>('waveOutOpen');
    waveOutPrepareHeader =
        mm.lookupFunction<_HdrC, _HdrD>('waveOutPrepareHeader');
    waveOutUnprepareHeader =
        mm.lookupFunction<_HdrC, _HdrD>('waveOutUnprepareHeader');
    waveOutWrite = mm.lookupFunction<_HdrC, _HdrD>('waveOutWrite');
    waveOutReset = mm.lookupFunction<_HC, _HD>('waveOutReset');
    waveOutClose = mm.lookupFunction<_HC, _HD>('waveOutClose');
    _globalAlloc = k32.lookupFunction<_AllocC, _AllocD>('GlobalAlloc');
    _globalFree = k32.lookupFunction<_FreeC, _FreeD>('GlobalFree');
  }

  static final _Api instance = _Api._();

  late final _OpenD waveOutOpen;
  late final _HdrD waveOutPrepareHeader, waveOutUnprepareHeader, waveOutWrite;
  late final _HD waveOutReset, waveOutClose;
  late final _AllocD _globalAlloc;
  late final _FreeD _globalFree;

  /// Memoria fija y en cero (GMEM_FIXED | GMEM_ZEROINIT).
  Pointer<Uint8> alloc(int bytes) => _globalAlloc(0x40, bytes).cast();

  void free(Pointer<Void> p) => _globalFree(p);
}
