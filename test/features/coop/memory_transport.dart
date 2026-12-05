import 'dart:async';
import 'dart:typed_data';

import 'package:alas_del_reino/features/coop/domain/coop_link.dart';

/// Salas en memoria para las pruebas: sin red, mismo comportamiento.
class MemoryHub {
  final Map<String, void Function(CoopLink)> _rooms = {};
  int _next = 0;

  CoopTransport transport() => _MemoryTransport(this);
}

class _MemoryTransport implements CoopTransport {
  _MemoryTransport(this.hub);
  final MemoryHub hub;
  String? _code;

  @override
  Future<String> host(void Function(CoopLink link) onPeer) async {
    final code = 'SALA${hub._next++}';
    hub._rooms[code] = onPeer;
    _code = code;
    return code;
  }

  @override
  Future<CoopLink> join(String code) async {
    final onPeer = hub._rooms[code];
    if (onPeer == null) throw CoopException('Sala $code no encontrada.');
    final (a, b) = MemoryLink.pair();
    onPeer(b);
    return a;
  }

  @override
  Future<void> close() async {
    final code = _code;
    if (code != null) hub._rooms.remove(code);
  }
}

class MemoryLink implements CoopLink {
  MemoryLink._();

  static (MemoryLink, MemoryLink) pair() {
    final a = MemoryLink._(), b = MemoryLink._();
    a._other = b;
    b._other = a;
    return (a, b);
  }

  late MemoryLink _other;
  final _states = StreamController<Uint8List>();
  final _events = StreamController<String>();
  final _closed = Completer<void>();

  @override
  Stream<Uint8List> get states => _states.stream;
  @override
  Stream<String> get events => _events.stream;
  @override
  Future<void> get closed => _closed.future;

  @override
  void sendState(Uint8List bytes) {
    if (_closed.isCompleted || _other._closed.isCompleted) return;
    _other._states.add(Uint8List.fromList(bytes));
  }

  @override
  void sendEvent(String text) {
    if (_closed.isCompleted || _other._closed.isCompleted) return;
    _other._events.add(text);
  }

  @override
  Future<void> close() async {
    for (final l in [this, _other]) {
      if (!l._closed.isCompleted) l._closed.complete();
    }
  }
}
