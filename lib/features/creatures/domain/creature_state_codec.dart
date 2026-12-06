import 'dart:math' as math;
import 'dart:typed_data';

/// Una salvaje en el mensaje de la sala (`combate.md` §10): su clave en
/// el controlador, especie y semilla (así el invitado arma el mismo
/// cuerpo) y su estado de 16 bytes.
typedef WildEntry = ({String key, int species, int seed, WildCreatureState state});

/// Banderas de una salvaje (§9.1).
abstract final class WildFlags {
  static const asleep = 1, calm = 2, rare = 4, tamed = 8;
}

/// Estado compacto de una criatura salvaje para la sala (`criaturas.md`
/// §9.1): 16 bytes. Lo manda el anfitrión; el cuerpo procedural no viaja.
class WildCreatureState {
  WildCreatureState({
    required this.id,
    required this.x,
    required this.y,
    required this.z,
    required this.heading,
    required this.speed,
    required this.brainState,
    required this.lookTarget,
    required this.topTrust,
    required this.flags,
  });

  static const byteLength = 16;

  /// Paso de la posición: 1/64 u, relativa al centro de la celda.
  static const posStep = 1 / 64;

  /// Tope de velocidad que se puede mandar (u/s).
  static const maxSpeed = 32.0;

  final int id;

  /// Posición relativa al centro de su celda (u).
  final double x, y, z;

  /// Rumbo en radianes (−π..π) y velocidad (u/s).
  final double heading, speed;
  final int brainState;

  /// Objetivo de mirada (12 bits: id local de criatura o de jugador).
  final int lookTarget;
  final int topTrust;
  final int flags;

  Uint8List encode() {
    final b = ByteData(byteLength);
    b.setUint32(0, id & 0xffffffff, Endian.little);
    b.setInt16(4, _q(x), Endian.little);
    b.setInt16(6, _q(y), Endian.little);
    b.setInt16(8, _q(z), Endian.little);
    final h = ((heading + math.pi) / (2 * math.pi) * 256).round() & 255;
    b.setUint8(10, h);
    b.setUint8(11, (speed.clamp(0, maxSpeed) / maxSpeed * 255).round());
    b.setUint16(
      12,
      (brainState & 0xf) | ((lookTarget & 0xfff) << 4),
      Endian.little,
    );
    b.setUint8(14, topTrust.clamp(0, 255));
    b.setUint8(15, flags & 255);
    return b.buffer.asUint8List();
  }

  factory WildCreatureState.decode(Uint8List bytes) {
    final b = ByteData.sublistView(bytes);
    final bl = b.getUint16(12, Endian.little);
    return WildCreatureState(
      id: b.getUint32(0, Endian.little),
      x: b.getInt16(4, Endian.little) * posStep,
      y: b.getInt16(6, Endian.little) * posStep,
      z: b.getInt16(8, Endian.little) * posStep,
      heading: b.getUint8(10) / 256 * 2 * math.pi - math.pi,
      speed: b.getUint8(11) / 255 * maxSpeed,
      brainState: bl & 0xf,
      lookTarget: bl >> 4,
      topTrust: b.getUint8(14),
      flags: b.getUint8(15),
    );
  }

  static int _q(double v) => (v / posStep).round().clamp(-32768, 32767);
}

/// La compañera fuera, dentro del estado del jugador (§9.2): 12 bytes.
class CompanionSnapshot {
  CompanionSnapshot({
    required this.species,
    required this.seed,
    required this.mode,
    required this.dx,
    required this.dy,
    required this.dz,
    required this.heading,
    this.growth = 1,
    this.hatched = false,
  });

  static const byteLength = 12;
  static const posStep = 1 / 16;

  /// Tamaño de cría (0,4–1, en pasos de 5 %) y si salió de un huevo
  /// (`criaturas.md` §16.5): los demás la ven de su tamaño y color.
  final double growth;
  final bool hatched;

  /// Número del Códice (0 = ninguna fuera) y semilla del individuo.
  final int species, seed;

  /// 0 guardada, 1 siguiendo, 2 montada, 3 llamada.
  final int mode;

  /// Posición relativa al jugador (u, ±8).
  final double dx, dy, dz;
  final double heading;

  Uint8List encode() {
    final b = ByteData(byteLength);
    b.setUint16(0, species, Endian.little);
    b.setUint32(2, seed & 0xffffffff, Endian.little);
    b.setUint8(6, mode);
    b.setInt8(7, _q(dx));
    b.setInt8(8, _q(dy));
    b.setInt8(9, _q(dz));
    b.setUint8(10, ((heading + math.pi) / (2 * math.pi) * 256).round() & 255);
    // Byte 11: 0 = adulta salvaje (lo que mandaban las versiones viejas).
    b.setUint8(
      11,
      (hatched ? 0x80 : 0) | (growth < 1 ? (growth * 20).round() & 0x1f : 0),
    );
    return b.buffer.asUint8List();
  }

  factory CompanionSnapshot.decode(Uint8List bytes) {
    final b = ByteData.sublistView(bytes);
    return CompanionSnapshot(
      species: b.getUint16(0, Endian.little),
      seed: b.getUint32(2, Endian.little),
      mode: b.getUint8(6),
      dx: b.getInt8(7) * posStep,
      dy: b.getInt8(8) * posStep,
      dz: b.getInt8(9) * posStep,
      heading: b.getUint8(10) / 256 * 2 * math.pi - math.pi,
      growth: switch (b.getUint8(11) & 0x1f) {
        0 => 1.0,
        final g => g / 20,
      },
      hatched: b.getUint8(11) & 0x80 != 0,
    );
  }

  static int _q(double v) => (v / posStep).round().clamp(-128, 127);
}
