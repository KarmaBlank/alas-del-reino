import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_lod.dart';

/// Registro de un objeto instanciado de la escenografía v2 (árbol,
/// arbusto o piedra; `scenery_v2.md` §5), de a [recordStride] números en
/// un `Float32List`:
///
/// - 0..15: la matriz (columnas): ejes × escala y la base en el suelo;
/// - 16..19 `fade`: nacimiento (lo pone quien lo muestra), inicio y fin
///   del fundido de salida, nivel (lo pone quien lo muestra);
/// - 20..23 `look`: tono (rgb) y cuánto musgo (a; solo piedras);
/// - 24..27 `moss`: color del musgo (rgb) y cuánto lo mece el viento (w);
/// - 28: prototipo (especie y variante: índice en su capa);
/// - 29: alto del objeto en el mundo (u); 30: radio del tronco (u);
/// - 31: 1 si tiene bayas.
const recordStride = 32;

/// Primer número de los atributos de instancia de `scenery.fmat`.
const recordAttributesOffset = 16;

/// Cuántos números de atributos (fade, look, moss).
const recordAttributesLength = 12;

/// Capas del reparto (`scenery_v2.md` §2).
abstract final class SceneryLayer {
  static const canopy = 0;
  static const understory = 1;
  static const rocks = 2;
}

/// Id estable de un objeto: parche + capa + celda (`scenery_v2.md` §2).
/// Lo usa la tala (fase 3) y viaja en el coop.
int sceneryObjectId(PatchKey key, int layer, int cell) =>
    ((((key.face * 1024 + key.x) * 1024 + key.y) * 4 + layer) * 1024) + cell;

/// El parche de un id (con el nivel de los parches de escenografía).
PatchKey sceneryPatchOf(int id, int level) {
  final rest = id ~/ (1024 * 4);
  final y = rest % 1024;
  final x = (rest ~/ 1024) % 1024;
  final face = rest ~/ (1024 * 1024);
  return PatchKey(face, level, x, y);
}

/// Escribe en [out] la matriz de un objeto con ejes [x], [up], [z] (de
/// mano derecha), escala [scale] (en el alto, [upScale] si se da) y base
/// [base].
void addMatrix(List<double> out, Vector3 x, Vector3 up, Vector3 z,
    double scale, Vector3 base, {double? upScale}) {
  final sy = upScale ?? scale;
  out
    ..addAll([x.x * scale, x.y * scale, x.z * scale, 0])
    ..addAll([up.x * sy, up.y * sy, up.z * sy, 0])
    ..addAll([z.x * scale, z.y * scale, z.z * scale, 0])
    ..addAll([base.x, base.y, base.z, 1]);
}

/// Prototipo del registro en [offset].
int prototypeOf(Float32List records, int offset) =>
    records[offset + 28].round();

/// Base (en el suelo) del registro en [offset].
Vector3 baseOf(Float32List records, int offset) =>
    Vector3(records[offset + 12], records[offset + 13], records[offset + 14]);

/// "Arriba" (sin escala) del registro en [offset].
Vector3 upOf(Float32List records, int offset) => Vector3(
  records[offset + 4],
  records[offset + 5],
  records[offset + 6],
).normalized();

/// Escala (de lado) del registro en [offset].
double scaleOf(Float32List records, int offset) => Vector3(
  records[offset],
  records[offset + 1],
  records[offset + 2],
).length;

/// Una tangente cualquiera a [up].
Vector3 tangentOf(Vector3 up) {
  final t = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0));
  return t..normalize();
}

/// Ejes (x, arriba, z) de mano derecha alrededor de [up], girados [yaw].
/// Si no son de mano derecha la malla sale espejada y sus caras miran
/// hacia adentro.
(Vector3, Vector3, Vector3) frameAround(Vector3 up, double yaw) {
  final t1 = tangentOf(up);
  final t2 = up.cross(t1);
  final x = t1 * math.cos(yaw) + t2 * math.sin(yaw);
  final z = x.cross(up);
  return (x, up, z);
}
