import 'dart:async';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_webrtc/flutter_webrtc.dart';

import '../domain/coop_link.dart';
import '../domain/coop_session.dart' show wireVersion;
import 'signaling_service.dart';

/// Salas por internet (`coop.md` §3): WebRTC entre las PCs y Firestore
/// solo para presentarse. Basado en la sesión WebRTC de Ecos del Tiempo,
/// con dos canales en vez de uno (§4):
///
/// - `estado` sin orden y sin reenvíos: un estado viejo no sirve, y así
///   nunca se hace cola (en Ecos, un solo canal confiable llegó a 39 s de
///   ping);
/// - `eventos` confiable y ordenado.
///
/// Los dos canales son «negociados» (mismo id en los dos lados): no hace
/// falta esperar a que el otro los anuncie.
class WebRtcTransport implements CoopTransport {
  WebRtcTransport({required this._signaling, math.Random? random})
      : _random = random ?? math.Random();

  final SignalingService _signaling;
  final math.Random _random;

  static const _config = <String, dynamic>{
    'iceServers': [
      {'urls': 'stun:stun.l.google.com:19302'},
    ],
  };

  /// Sin 0/O ni 1/I (`coop.md` §3).
  static const codeAlphabet = 'ABCDEFGHJKLMNPQRSTUVWXYZ23456789';
  static const joinTimeout = Duration(seconds: 20);
  static const hostLinkTimeout = Duration(seconds: 30);
  static const maxPending = 6;

  String? _code;
  bool _host = false;
  String? _clientPeerId;
  final _links = <_RtcLink>{};
  final _subs = <StreamSubscription<Object?>>[];

  String _randomCode() => List.generate(
      5, (_) => codeAlphabet[_random.nextInt(codeAlphabet.length)]).join();

  // ── Anfitrión ─────────────────────────────────────────────────────

  @override
  Future<String> host(void Function(CoopLink link) onPeer) async {
    _host = true;
    String? code;
    try {
      for (var i = 0; i < 8 && code == null; i++) {
        final c = _randomCode();
        if (await _signaling.createRoom(c, version: wireVersion)) code = c;
      }
    } on SignalingException catch (e) {
      throw CoopException('No se pudo crear la sala: ${e.message}');
    } on Object catch (e) {
      throw CoopException('Error de red al crear la sala ($e). '
          '¿Tienes internet?');
    }
    if (code == null) {
      throw const CoopException('No se pudo crear la sala. Prueba de nuevo.');
    }
    final room = code;
    _code = room;
    _subs.add(_signaling.watchOffers(room).listen(
          (offer) => unawaited(_accept(room, offer, onPeer)),
          onError: (Object _) {},
        ));
    return room;
  }

  Future<void> _accept(
      String code, PeerOffer offer, void Function(CoopLink) onPeer) async {
    if (_links.where((l) => !l.opened).length >= maxPending) return;
    _RtcLink? built;
    try {
      final pc = await createPeerConnection(_config);
      final link = built = _RtcLink(pc, onClosed: _links.remove);
      _links.add(link);
      final ice = _IceQueue(pc);
      pc.onIceCandidate = (c) {
        if (c.candidate == null) return;
        unawaited(_signaling
            .addCandidate(code, offer.peerId,
                fromHost: true,
                candidate: Map<String, dynamic>.from(c.toMap() as Map))
            .catchError((Object _) {}));
      };
      await link.openChannels(onOpen: () {
        link.stopSignaling();
        onPeer(link);
      });
      link.expireUnlessOpen(hostLinkTimeout);
      await pc
          .setRemoteDescription(RTCSessionDescription(offer.sdp, offer.type));
      ice.remoteReady();
      final answer = await pc.createAnswer();
      await pc.setLocalDescription(answer);
      await _signaling.publishAnswer(
          code, offer.peerId, answer.sdp ?? '', answer.type ?? 'answer');
      link.addSubscription(_signaling
          .watchCandidates(code, offer.peerId, fromHost: false)
          .listen(ice.add, onError: (Object _) {}));
    } on Object {
      await built?.close();
    }
  }

  // ── Invitado ──────────────────────────────────────────────────────

  @override
  Future<CoopLink> join(String code) async {
    final c = code;
    _code = c;
    if (c.length != 5) {
      throw const CoopException('El código de la sala tiene 5 letras.');
    }
    try {
      if (!await _signaling.roomExists(c)) {
        throw CoopException(
            'Sala $c no encontrada. ¿El anfitrión sigue con el juego abierto?');
      }
    } on CoopException {
      rethrow;
    } on SignalingException catch (e) {
      throw CoopException(e.message);
    } on Object catch (e) {
      throw CoopException('Error de red: $e');
    }

    final pc = await createPeerConnection(_config);
    final link = _RtcLink(pc, onClosed: _links.remove);
    _links.add(link);
    final ice = _IceQueue(pc);
    final pendingLocal = <Map<String, dynamic>>[];
    String? peerId;
    pc.onIceCandidate = (cand) {
      if (cand.candidate == null) return;
      final m = Map<String, dynamic>.from(cand.toMap() as Map);
      final id = peerId;
      if (id == null) {
        pendingLocal.add(m);
      } else {
        unawaited(_signaling
            .addCandidate(c, id, fromHost: false, candidate: m)
            .catchError((Object _) {}));
      }
    };
    final opened = Completer<void>();
    await link.openChannels(onOpen: () {
      link.stopSignaling();
      if (!opened.isCompleted) opened.complete();
    });

    try {
      final offer = await pc.createOffer();
      await pc.setLocalDescription(offer);
      final id = await _signaling.createPeer(
          c, offer.sdp ?? '', offer.type ?? 'offer');
      peerId = id;
      _clientPeerId = id;
      for (final m in pendingLocal) {
        unawaited(_signaling
            .addCandidate(c, id, fromHost: false, candidate: m)
            .catchError((Object _) {}));
      }
      pendingLocal.clear();
      link.addSubscription(_signaling.watchAnswer(c, id).listen((a) async {
        if (ice.ready) return;
        await pc.setRemoteDescription(RTCSessionDescription(a.sdp, a.type));
        ice.remoteReady();
      }, onError: (Object _) {}));
      link.addSubscription(_signaling
          .watchCandidates(c, id, fromHost: true)
          .listen(ice.add, onError: (Object _) {}));
      await opened.future.timeout(joinTimeout);
    } on SignalingException catch (e) {
      await link.close();
      await _cleanupClientDoc();
      throw CoopException('No se pudo conectar a la sala $c: ${e.message}');
    } on Object {
      await link.close();
      await _cleanupClientDoc();
      throw CoopException('No se pudo conectar con la sala $c. Puede ser la '
          'red (algunas redes no dejan conectar directo) o que el anfitrión '
          'ya no esté.');
    }
    Timer(const Duration(seconds: 5), () => unawaited(_cleanupClientDoc()));
    return link;
  }

  Future<void> _cleanupClientDoc() async {
    final code = _code, id = _clientPeerId;
    _clientPeerId = null;
    if (code == null || id == null) return;
    try {
      await _signaling.deletePeer(code, id);
    } on Object {
      // Sin red o sin sala: lo limpia el vencimiento de 6 h.
    }
  }

  @override
  Future<void> close() async {
    for (final s in _subs) {
      await s.cancel();
    }
    _subs.clear();
    for (final l in [..._links]) {
      await l.close();
    }
    _links.clear();
    final code = _code;
    if (_host && code != null) {
      try {
        await _signaling.closeRoom(code);
      } on Object {
        // Sin red: lo limpia el vencimiento.
      }
    } else {
      await _cleanupClientDoc();
    }
  }
}

/// Candidatos ICE que llegan antes que la descripción remota.
class _IceQueue {
  _IceQueue(this.pc);
  final RTCPeerConnection pc;
  final _pending = <RTCIceCandidate>[];
  bool ready = false;

  void add(Map<String, dynamic> m) {
    final cand = m['candidate'];
    if (cand is! String) return;
    final idx = m['sdpMLineIndex'];
    final c = RTCIceCandidate(
        cand, m['sdpMid'] as String?, idx is num ? idx.toInt() : null);
    if (ready) {
      unawaited(pc.addCandidate(c).catchError((Object _) {}));
    } else {
      _pending.add(c);
    }
  }

  void remoteReady() {
    ready = true;
    for (final c in _pending) {
      unawaited(pc.addCandidate(c).catchError((Object _) {}));
    }
    _pending.clear();
  }
}

/// Una `RTCPeerConnection` con sus dos canales, como [CoopLink].
class _RtcLink implements CoopLink {
  _RtcLink(this._pc, {required this._onClosed}) {
    _pc.onConnectionState = (s) {
      if (s == RTCPeerConnectionState.RTCPeerConnectionStateFailed ||
          s == RTCPeerConnectionState.RTCPeerConnectionStateClosed) {
        // («Disconnected» puede ser un corte de un segundo: se espera.)
        unawaited(close());
      }
    };
  }

  final RTCPeerConnection _pc;
  final void Function(_RtcLink) _onClosed;
  RTCDataChannel? _state, _events;
  final _statesIn = StreamController<Uint8List>();
  final _eventsIn = StreamController<String>();
  final _closed = Completer<void>();
  final _subs = <StreamSubscription<Object?>>[];
  bool opened = false;
  Timer? _expiry;

  /// Crea los dos canales negociados; [onOpen] cuando los dos abren.
  Future<void> openChannels({required void Function() onOpen}) async {
    final state = _state = await _pc.createDataChannel(
      'estado',
      RTCDataChannelInit()
        ..negotiated = true
        ..id = 1
        ..ordered = false
        ..maxRetransmits = 0,
    );
    final events = _events = await _pc.createDataChannel(
      'eventos',
      RTCDataChannelInit()
        ..negotiated = true
        ..id = 2
        ..ordered = true,
    );
    void check() {
      if (opened || _closed.isCompleted) return;
      if (state.state == RTCDataChannelState.RTCDataChannelOpen &&
          events.state == RTCDataChannelState.RTCDataChannelOpen) {
        opened = true;
        onOpen();
      }
    }

    state.onMessage = (m) {
      if (m.isBinary && !_statesIn.isClosed) _statesIn.add(m.binary);
    };
    events.onMessage = (m) {
      if (!m.isBinary && !_eventsIn.isClosed) _eventsIn.add(m.text);
    };
    for (final ch in [state, events]) {
      ch.onDataChannelState = (s) {
        if (s == RTCDataChannelState.RTCDataChannelOpen) check();
        if (s == RTCDataChannelState.RTCDataChannelClosed) unawaited(close());
      };
    }
    check();
  }

  void addSubscription(StreamSubscription<Object?> s) {
    if (_closed.isCompleted || opened) {
      unawaited(s.cancel());
    } else {
      _subs.add(s);
    }
  }

  void stopSignaling() {
    _expiry?.cancel();
    for (final s in _subs) {
      unawaited(s.cancel());
    }
    _subs.clear();
  }

  void expireUnlessOpen(Duration after) {
    _expiry?.cancel();
    _expiry = Timer(after, () {
      if (!opened) unawaited(close());
    });
  }

  @override
  Stream<Uint8List> get states => _statesIn.stream;
  @override
  Stream<String> get events => _eventsIn.stream;
  @override
  Future<void> get closed => _closed.future;

  @override
  void sendState(Uint8List bytes) {
    final ch = _state;
    if (!opened || _closed.isCompleted || ch == null) return;
    // Si el canal acumula (red lenta), se salta este: llega otro en 50 ms.
    if ((ch.bufferedAmount ?? 0) > 16 * 1024) return;
    unawaited(ch
        .send(RTCDataChannelMessage.fromBinary(bytes))
        .catchError((Object _) {}));
  }

  @override
  void sendEvent(String text) {
    final ch = _events;
    if (!opened || _closed.isCompleted || ch == null) return;
    unawaited(ch.send(RTCDataChannelMessage(text)).catchError((Object _) {}));
  }

  @override
  Future<void> close() async {
    if (_closed.isCompleted) return;
    _closed.complete();
    _expiry?.cancel();
    for (final s in _subs) {
      unawaited(s.cancel());
    }
    _subs.clear();
    for (final ch in [_state, _events]) {
      try {
        await ch?.close();
      } on Object {
        // ya cerrado
      }
    }
    try {
      await _pc.close();
      await _pc.dispose();
    } on Object {
      // ya cerrado
    }
    if (!_statesIn.isClosed) unawaited(_statesIn.close());
    if (!_eventsIn.isClosed) unawaited(_eventsIn.close());
    _onClosed(this);
  }
}
