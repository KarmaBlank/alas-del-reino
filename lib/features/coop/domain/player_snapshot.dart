import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_state.dart';
import '../../mount/domain/bird.dart';
import '../../mount/domain/ride.dart';

/// El estado de un jugador tal como viaja por el canal de estado
/// (`coop.md` §4): binario, ~150 bytes, 20 veces por segundo.
///
/// Lleva lo que hace falta para dibujarlo (viajero, ave, si va montado),
/// no lo que solo usa la física local (anclas del ave, temporizadores).
/// Las posiciones van en 64 bits: a 12 500 u del centro, 32 bits dejan
/// saltitos de un milímetro.
abstract final class PlayerSnapshot {
  /// Versión del formato; cambia junto con [wireVersion] del saludo.
  static const kind = 1;

  /// Tamaño exacto de un estado codificado.
  static const size = 1 + 1 + 4 + 8 + 1 + 4 + 2 * _flightSize + 1;
  static const _flightSize = 3 * 8 + 3 * 4 + 1 + 8 * 4 + 1;

  /// Codifica [s] del jugador [playerId] en el envío número [seq], con la
  /// hora de su reloj [time] (segundos).
  static Uint8List encode({
    required int playerId,
    required int seq,
    required double time,
    required RideState s,
  }) {
    final data = ByteData(size);
    var o = 0;
    data.setUint8(o, kind);
    o += 1;
    data.setUint8(o, playerId);
    o += 1;
    data.setUint32(o, seq & 0xffffffff);
    o += 4;
    data.setFloat64(o, time);
    o += 8;
    data.setUint8(o, (s.mounted ? 1 : 0) | (s.mounting ? 2 : 0));
    o += 1;
    data.setFloat32(o, s.mountT);
    o += 4;
    o = _writeFlight(data, o, s.rider);
    o = _writeFlight(data, o, s.bird.body);
    data.setUint8(o, s.bird.mode.index);
    return data.buffer.asUint8List();
  }

  /// Quién lo mandó (sin decodificar el resto). `null` si no es un estado.
  static int? playerOf(Uint8List bytes) =>
      bytes.length == size && bytes[0] == kind ? bytes[1] : null;

  /// Cambia el jugador de un estado ya codificado: el anfitrión lo pone
  /// según la conexión por la que llegó, nunca confía en el que trae.
  static void setPlayer(Uint8List bytes, int playerId) => bytes[1] = playerId;

  /// Decodifica en [into] (sin crear estados nuevos). Devuelve el número
  /// de envío y la hora del remitente, o `null` si no es un estado válido.
  static ({int seq, double time})? decode(Uint8List bytes, RideState into) {
    if (bytes.length != size || bytes[0] != kind) return null;
    final data = ByteData.sublistView(bytes);
    var o = 2;
    final seq = data.getUint32(o);
    o += 4;
    final time = data.getFloat64(o);
    o += 8;
    final flags = data.getUint8(o);
    o += 1;
    into.mounted = flags & 1 != 0;
    into.mountT = data.getFloat32(o);
    o += 4;
    if (flags & 2 == 0) into.mountT = -1;
    o = _readFlight(data, o, into.rider);
    o = _readFlight(data, o, into.bird.body);
    final mode = data.getUint8(o);
    into.bird.mode = mode < BirdMode.values.length
        ? BirdMode.values[mode]
        : BirdMode.waiting;
    if (!_finite(into.rider) || !_finite(into.bird.body)) return null;
    return (seq: seq, time: time);
  }

  static int _writeFlight(ByteData d, int o, FlightState f) {
    for (final v in [f.position.x, f.position.y, f.position.z]) {
      d.setFloat64(o, v);
      o += 8;
    }
    for (final v in [f.forward.x, f.forward.y, f.forward.z]) {
      d.setFloat32(o, v);
      o += 4;
    }
    d.setUint8(o, f.mode.index);
    o += 1;
    for (final v in [
      f.speed,
      f.pitchAngle,
      f.bank,
      f.climb,
      f.wingPhase,
      f.tumble,
      f.lift,
      f.flapPower,
    ]) {
      d.setFloat32(o, v);
      o += 4;
    }
    // Bit 1: en el agua; bit 2: flotando (`pesca_y_cocina.md` §5.4);
    // bits 3 y 4: planea o cuelga del gancho (una versión vieja no los
    // mira).
    d.setUint8(
        o,
        (f.inWater ? 1 : 0) |
            (f.afloat ? 2 : 0) |
            (f.gliding ? 4 : 0) |
            (f.hooked ? 8 : 0));
    return o + 1;
  }

  static int _readFlight(ByteData d, int o, FlightState f) {
    f.position.setValues(d.getFloat64(o), d.getFloat64(o + 8),
        d.getFloat64(o + 16));
    o += 24;
    f.forward.setValues(d.getFloat32(o), d.getFloat32(o + 4),
        d.getFloat32(o + 8));
    o += 12;
    final mode = d.getUint8(o);
    f.mode = mode < MotionMode.values.length
        ? MotionMode.values[mode]
        : MotionMode.grounded;
    o += 1;
    double next() {
      final v = d.getFloat32(o);
      o += 4;
      return v;
    }

    f
      ..speed = next()
      ..pitchAngle = next()
      ..bank = next()
      ..climb = next()
      ..wingPhase = next()
      ..tumble = next()
      ..lift = next()
      ..flapPower = next()
      ..inWater = d.getUint8(o) & 1 != 0
      ..afloat = d.getUint8(o) & 2 != 0
      ..gliding = d.getUint8(o) & 4 != 0
      ..hooked = d.getUint8(o) & 8 != 0;
    return o + 1;
  }

  static bool _finite(FlightState f) {
    bool ok(Vector3 v) => v.x.isFinite && v.y.isFinite && v.z.isFinite;
    return ok(f.position) &&
        ok(f.forward) &&
        f.forward.length2 > 0.25 &&
        f.speed.isFinite &&
        f.climb.isFinite &&
        f.wingPhase.isFinite;
  }
}
