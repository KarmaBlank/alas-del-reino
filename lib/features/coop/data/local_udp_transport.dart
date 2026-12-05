import 'dart:async';
import 'dart:convert';
import 'dart:io';
import 'dart:typed_data';

import '../domain/coop_link.dart';

/// Sala local para probar sin internet ni Firebase (`coop.md` §8): dos
/// copias del juego en la misma PC, por UDP en 127.0.0.1. El código de
/// la sala es siempre [code].
///
/// Cada datagrama empieza con un byte de tipo: 0 saludo, 1 estado,
/// 2 evento, 3 adiós, 4 latido. En la propia PC no se pierden paquetes,
/// así que los eventos van igual que el estado (sin reenvíos).
class LocalUdpTransport implements CoopTransport {
  static const code = 'LOCAL';
  static const port = 47777;

  /// Sin noticias del otro en este tiempo: se fue.
  static const timeout = Duration(seconds: 6);
  static const beat = Duration(seconds: 1);

  RawDatagramSocket? _socket;
  final Map<String, _UdpLink> _peers = {};
  Timer? _beat;

  @override
  Future<String> host(void Function(CoopLink link) onPeer) async {
    final RawDatagramSocket socket;
    try {
      socket = await RawDatagramSocket.bind(
          InternetAddress.loopbackIPv4, port);
    } on SocketException {
      throw const CoopException(
          'Ya hay una sala local abierta en esta PC (otra copia del juego).');
    }
    _socket = socket;
    socket.listen((e) {
      if (e != RawSocketEvent.read) return;
      final d = socket.receive();
      if (d == null || d.data.isEmpty) return;
      final key = '${d.address.address}:${d.port}';
      var link = _peers[key];
      if (link == null) {
        if (d.data[0] != 0) return;
        link = _peers[key] = _UdpLink(socket, d.address, d.port,
            onClosed: () => _peers.remove(key));
        link.send(0, Uint8List(0));
        onPeer(link);
        return;
      }
      link.receive(d.data);
    });
    _startBeat();
    return code;
  }

  @override
  Future<CoopLink> join(String roomCode) async {
    if (roomCode != code) {
      throw const CoopException('La sala local se llama LOCAL.');
    }
    final socket =
        await RawDatagramSocket.bind(InternetAddress.loopbackIPv4, 0);
    _socket = socket;
    final link = _UdpLink(socket, InternetAddress.loopbackIPv4, port,
        onClosed: () {});
    final welcomed = Completer<void>();
    socket.listen((e) {
      if (e != RawSocketEvent.read) return;
      final d = socket.receive();
      if (d == null || d.data.isEmpty || d.port != port) return;
      if (d.data[0] == 0) {
        if (!welcomed.isCompleted) welcomed.complete();
        return;
      }
      link.receive(d.data);
    });
    // Hasta 10 s: la otra copia puede estar todavía generando el mundo.
    for (var i = 0; i < 50 && !welcomed.isCompleted; i++) {
      link.send(0, Uint8List(0));
      await Future.any([
        welcomed.future,
        Future<void>.delayed(const Duration(milliseconds: 200)),
      ]);
    }
    if (!welcomed.isCompleted) {
      socket.close();
      throw const CoopException('No hay ninguna sala local abierta. '
          'Abre otra copia del juego y crea la sala primero.');
    }
    _peers['host'] = link;
    _startBeat();
    return link;
  }

  void _startBeat() {
    _beat = Timer.periodic(beat, (_) {
      for (final l in [..._peers.values]) {
        l.tick();
      }
    });
  }

  @override
  Future<void> close() async {
    _beat?.cancel();
    for (final l in [..._peers.values]) {
      await l.close();
    }
    _peers.clear();
    _socket?.close();
    _socket = null;
  }
}

class _UdpLink implements CoopLink {
  _UdpLink(this._socket, this._address, this._port,
      {required this._onClosed});

  final RawDatagramSocket _socket;
  final InternetAddress _address;
  final int _port;
  final void Function() _onClosed;
  final _states = StreamController<Uint8List>();
  final _events = StreamController<String>();
  final _closed = Completer<void>();
  DateTime _heard = DateTime.now();

  void send(int type, Uint8List body) {
    if (_closed.isCompleted) return;
    final out = Uint8List(body.length + 1)
      ..[0] = type
      ..setRange(1, body.length + 1, body);
    try {
      _socket.send(out, _address, _port);
    } on Object {
      // socket cerrado
    }
  }

  void receive(Uint8List data) {
    _heard = DateTime.now();
    final body = Uint8List.sublistView(data, 1);
    switch (data[0]) {
      case 1:
        if (!_states.isClosed) _states.add(Uint8List.fromList(body));
      case 2:
        if (!_events.isClosed) _events.add(utf8.decode(body));
      case 3:
        unawaited(close());
    }
  }

  void tick() {
    if (DateTime.now().difference(_heard) > LocalUdpTransport.timeout) {
      unawaited(close());
      return;
    }
    send(4, Uint8List(0));
  }

  @override
  Stream<Uint8List> get states => _states.stream;
  @override
  Stream<String> get events => _events.stream;
  @override
  Future<void> get closed => _closed.future;

  @override
  void sendState(Uint8List bytes) => send(1, bytes);

  @override
  void sendEvent(String text) => send(2, utf8.encode(text));

  @override
  Future<void> close() async {
    if (_closed.isCompleted) return;
    send(3, Uint8List(0));
    _closed.complete();
    unawaited(_states.close());
    unawaited(_events.close());
    _onClosed();
  }
}
