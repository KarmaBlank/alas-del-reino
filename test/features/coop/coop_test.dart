import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/coop/domain/coop_link.dart';
import 'package:alas_del_reino/features/coop/domain/coop_session.dart';
import 'package:alas_del_reino/features/coop/domain/player_snapshot.dart';
import 'package:alas_del_reino/features/coop/domain/remote_player.dart';
import 'package:alas_del_reino/features/coop/domain/world_clock_sync.dart';
import 'package:alas_del_reino/features/flight/domain/flight_state.dart';
import 'package:alas_del_reino/features/mount/domain/bird.dart';
import 'package:alas_del_reino/features/mount/domain/bird_genome.dart';
import 'package:alas_del_reino/features/mount/domain/ride.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

import 'memory_transport.dart';

const _r = 12500.0;

RideState _state({double x = 0}) => RideState(
      rider: FlightState(
        position: Vector3(x, _r, 0),
        forward: Vector3(1, 0, 0),
      ),
      bird: BirdState(
        genome: BirdGenome.fromSeed(1),
        body: FlightState(
          position: Vector3(x + 1, _r, 0),
          forward: Vector3(1, 0, 0),
        ),
      ),
    );

/// Un jugador que corre a 10 u/s por +x (lo bastante recto a esta escala).
RideState _runnerAt(double t) {
  final s = _state(x: 10 * t);
  s.rider
    ..speed = 10
    ..wingPhase = t * 6;
  return s;
}

void main() {
  test('el estado se codifica y decodifica igual', () {
    final s = _state(x: 3.25)
      ..mounted = true
      ..mountT = -1;
    s.rider
      ..mode = MotionMode.falling
      ..speed = 7.5
      ..climb = -11
      ..pitchAngle = -0.4
      ..tumble = 0.2
      ..inWater = true;
    s.bird.body
      ..mode = MotionMode.airborne
      ..bank = 0.3
      ..wingPhase = 123.5;
    s.bird.mode = BirdMode.mounted;
    final bytes =
        PlayerSnapshot.encode(playerId: 2, seq: 77, time: 12.5, s: s);
    expect(bytes.length, PlayerSnapshot.size);
    expect(PlayerSnapshot.playerOf(bytes), 2);
    final out = _state();
    final meta = PlayerSnapshot.decode(bytes, out)!;
    expect(meta.seq, 77);
    expect(meta.time, 12.5);
    expect(out.mounted, isTrue);
    expect(out.mounting, isFalse);
    expect(out.rider.position.x, 3.25); // 64 bits: exacto
    expect(out.rider.mode, MotionMode.falling);
    expect(out.rider.climb, closeTo(-11, 1e-5));
    expect(out.rider.inWater, isTrue);
    expect(out.bird.body.wingPhase, closeTo(123.5, 1e-4));
    expect(out.bird.mode, BirdMode.mounted);
  });

  test('basura o tamaño equivocado no se decodifica', () {
    expect(PlayerSnapshot.decode(Uint8List(10), _state()), isNull);
    final bytes = PlayerSnapshot.encode(
        playerId: 1, seq: 1, time: 0, s: _state()..rider.speed = double.nan);
    expect(PlayerSnapshot.decode(bytes, _state()), isNull);
  });

  test('con 20 % de pérdida y 80 ms de variación el otro se ve suave', () {
    final random = math.Random(5);
    final player = RemotePlayer(id: 1, name: 'Ana', birdSeed: 1);
    // Llegadas: cada 50 ms, con 30–110 ms de viaje, 20 % perdidas.
    final arrivals = <(double, Uint8List)>[];
    for (var i = 0; i < 200; i++) {
      final sent = i * 0.05;
      if (random.nextDouble() < 0.2) continue;
      final travel = 0.03 + random.nextDouble() * 0.08;
      arrivals.add((
        sent + travel,
        PlayerSnapshot.encode(
            playerId: 1, seq: i, time: 1000 + sent, s: _runnerAt(sent)),
      ));
    }
    arrivals.sort((a, b) => a.$1.compareTo(b.$1));
    var next = 0;
    double? lastX;
    var worstError = 0.0, worstStep = 0.0;
    for (var frame = 0; frame < 9.5 * 60; frame++) {
      final now = frame / 60;
      while (next < arrivals.length && arrivals[next].$1 <= now) {
        player.receive(arrivals[next].$2, now);
        next++;
      }
      player.update(now, 1 / 60);
      if (!player.hasState || now < 1) continue;
      final x = player.view.rider.position.x;
      // Se dibuja ~100–200 ms atrás de lo real, sin saltos.
      final error = (x - 10 * (now - 0.15)).abs();
      worstError = math.max(worstError, error);
      if (lastX != null) worstStep = math.max(worstStep, (x - lastX).abs());
      lastX = x;
    }
    expect(worstError, lessThan(1.2));
    // A 10 u/s son 0,17 por cuadro; nunca más del doble.
    expect(worstStep, lessThan(0.34));
  });

  test('un salto grande se desliza en vez de teletransportar', () {
    final player = RemotePlayer(id: 1, name: 'Ana', birdSeed: 1);
    double? lastX;
    var worstStep = 0.0;
    for (var frame = 0; frame < 120; frame++) {
      final now = frame / 60;
      if (frame % 3 == 0) {
        final x = now < 1 ? 0.0 : 100.0;
        player.receive(
            PlayerSnapshot.encode(
                playerId: 1, seq: frame, time: now, s: _state(x: x)),
            now);
      }
      player.update(now, 1 / 60);
      final x = player.view.rider.position.x;
      if (lastX != null) worstStep = math.max(worstStep, (x - lastX).abs());
      lastX = x;
    }
    expect(lastX, closeTo(100, 1e-6));
    expect(worstStep, lessThan(20)); // 100 u repartidas en 0,3 s
  });

  group('sala', () {
    Future<void> settle() => pumpEventQueue();

    Future<CoopSession> openHost(MemoryHub hub) => CoopSession.host(
          hub.transport(),
          name: 'Anfitrión',
          birdSeed: 10,
          planetSeed: 42,
          worldTime: () => 500,
        );

    test('el invitado recibe planeta, hora y jugadores', () async {
      final hub = MemoryHub();
      final host = await openHost(hub);
      double? clock;
      final guest = await CoopSession.join(hub.transport(), host.code,
          name: 'Ana', birdSeed: 20);
      guest.onClock = (t) => clock = t;
      expect(guest.localId, 1);
      expect(guest.planetSeed, 42);
      expect(guest.players[0]!.name, 'Anfitrión');
      expect(guest.players[0]!.birdSeed, 10);
      await settle();
      expect(host.players[1]!.name, 'Ana');
      // La hora llega con el primer update del anfitrión.
      host.update(0, 0, _state());
      await settle();
      expect(clock, 500);
    });

    test('el anfitrión reenvía a todos menos al que envió', () async {
      final hub = MemoryHub();
      final host = await openHost(hub);
      final a = await CoopSession.join(hub.transport(), host.code,
          name: 'Ana', birdSeed: 20);
      final b = await CoopSession.join(hub.transport(), host.code,
          name: 'Beto', birdSeed: 30);
      await settle();
      expect(a.players.keys, unorderedEquals([0, 2]));
      expect(b.players.keys, unorderedEquals([0, 1]));
      a.update(1, 0.05, _state(x: 7));
      await settle();
      host.update(1, 0.05, _state(x: 3));
      await settle();
      b.update(1.2, 0, _state());
      a.update(1.2, 0, _state());
      expect(host.players[1]!.hasState, isTrue);
      expect(b.players[1]!.hasState, isTrue);
      expect(b.players[1]!.view.rider.position.x, 7);
      expect(a.players[0]!.view.rider.position.x, 3);
      expect(a.players[1], isNull); // nunca se ve a sí mismo
    });

    test('cambiar de ave se ve en los demás', () async {
      final hub = MemoryHub();
      final host = await openHost(hub);
      final a = await CoopSession.join(hub.transport(), host.code,
          name: 'Ana', birdSeed: 20);
      final b = await CoopSession.join(hub.transport(), host.code,
          name: 'Beto', birdSeed: 30);
      await settle();
      a.setBird(99);
      await settle();
      expect(host.players[1]!.birdSeed, 99);
      expect(b.players[1]!.birdSeed, 99);
    });

    test('sala llena y versión distinta: rechazo con motivo', () async {
      final hub = MemoryHub();
      final host = await openHost(hub);
      for (var i = 0; i < maxPlayers - 1; i++) {
        await CoopSession.join(hub.transport(), host.code,
            name: 'J$i', birdSeed: i);
      }
      await expectLater(
        CoopSession.join(hub.transport(), host.code,
            name: 'Uno más', birdSeed: 5),
        throwsA(isA<CoopException>().having(
            (e) => e.message, 'motivo', contains('llena'))),
      );
    });

    test('al irse alguien, los demás lo dejan de ver', () async {
      final hub = MemoryHub();
      final host = await openHost(hub);
      final a = await CoopSession.join(hub.transport(), host.code,
          name: 'Ana', birdSeed: 20);
      final b = await CoopSession.join(hub.transport(), host.code,
          name: 'Beto', birdSeed: 30);
      await settle();
      await a.leave();
      await settle();
      expect(host.players.containsKey(1), isFalse);
      expect(b.players.containsKey(1), isFalse);
      String? why;
      b.onClosed = (r) => why = r;
      await host.leave();
      await settle();
      expect(why, contains('cerró'));
      expect(b.players, isEmpty);
    });

    test('el código acepta minúsculas y espacios', () {
      expect(CoopSession.normalizeCode(' ab c d e '), 'ABCDE');
    });
  });

  test('la hora del mundo converge sin saltos', () {
    final sync = WorldClockSync()..receive(1000);
    var local = 1000.0 - 20;
    var worstStep = 0.0;
    for (var i = 0; i < 60 * 30; i++) {
      final next = sync.advance(local, 1 / 60);
      worstStep = math.max(worstStep, next - local);
      local = next;
    }
    expect(local, closeTo(1000 + 30, 0.1));
    expect(worstStep, lessThan(0.2)); // nunca más de ~12 cuadros de golpe
    // Al entrar muy lejos, se pone de una vez.
    final fresh = WorldClockSync()..receive(5000);
    expect(fresh.advance(0, 1 / 60), closeTo(5000 + 1 / 60, 1e-9));
  });
}
