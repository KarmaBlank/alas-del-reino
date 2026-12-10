import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../digging/data/dig_base.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../planet/domain/planet_config.dart';
import '../domain/base_border.dart';
import '../domain/base_grid.dart';

/// Las mallas del borde de una base (`construccion.md` §4.1), con los
/// vértices respecto del centro de la base (a radio 12 500 en 32 bits, las
/// coordenadas del mundo pierden el milímetro).
abstract final class BaseBorderMeshes {
  /// Alto del poste y lado (u): un poco más alto que el viajero (0,49).
  static const postHeight = 0.85, postSide = 0.07;

  /// El banderín: largo y alto (u).
  static const flagLength = 0.32, flagHeight = 0.2;

  static final Vector3 _wood = Vector3(0.30, 0.19, 0.10);

  /// El color del banderín de la base [id]: uno de 6 tonos tela.
  static Vector3 flagColor(int id) => _flags[id % _flags.length];

  static final _flags = [
    Vector3(0.62, 0.12, 0.08), // rojo
    Vector3(0.10, 0.28, 0.62), // azul
    Vector3(0.70, 0.52, 0.08), // ocre
    Vector3(0.12, 0.42, 0.18), // verde
    Vector3(0.42, 0.14, 0.48), // morado
    Vector3(0.80, 0.76, 0.66), // crudo
  ];

  /// Los postes del perímetro con su banderín. [ground]: radio del suelo
  /// en una dirección. Los banderines miran hacia afuera y se van al
  /// costado (todos al mismo lado del giro).
  static MeshArrays posts(BaseFrame f, double radius,
      double Function(Vector3 dir) ground, Vector3 flag) {
    final m = MeshArrays();
    final n = BaseBorder.postCount(radius);
    for (var k = 0; k < n; k++) {
      final a = 2 * math.pi * k / n;
      final p = BaseBorder.edgePoint(f, radius, a, ground);
      if (p == null) continue;
      final up = p.normalized();
      final out = (p - f.center)..addScaled(up, -(p - f.center).dot(up));
      if (out.length2 < 1e-9) continue;
      out.normalize();
      final side = up.cross(out)..normalize();
      // Un poco enterrado: en una ladera no queda colgando.
      final foot = p - up * 0.08 - f.center;
      _post(m, foot, up, out, side);
      final top = foot + up * (postHeight + 0.08);
      _flag(m, top - up * 0.03, up, side, flag);
    }
    return m;
  }

  static void _post(MeshArrays m, Vector3 foot, Vector3 up, Vector3 x,
      Vector3 z) {
    const h = postSide / 2;
    final hx = x * h, hz = z * h;
    final top = up * (postHeight + 0.08);
    final c = [
      foot - hx - hz,
      foot + hx - hz,
      foot + hx + hz,
      foot - hx + hz,
    ];
    final shade = _wood * 0.8;
    for (var k = 0; k < 4; k++) {
      final a = c[k], b = c[(k + 1) % 4];
      final col = k.isEven ? _wood : shade;
      m.tri(a, b, b + top, col, col, col);
      m.tri(a, b + top, a + top, col, col, col);
    }
    // La punta (una pirámide baja).
    final tip = foot + top + up * 0.06;
    for (var k = 0; k < 4; k++) {
      final a = c[k] + top, b = c[(k + 1) % 4] + top;
      m.tri(a, b, tip, _wood, _wood, _wood);
    }
  }

  static void _flag(MeshArrays m, Vector3 top, Vector3 up, Vector3 side,
      Vector3 color) {
    final a = top + side * (postSide / 2);
    final b = a - up * flagHeight;
    final tip = a + side * flagLength - up * (flagHeight * 0.5);
    final dark = color * 0.75;
    m.tri2(a, b, tip, color, dark, color);
  }

  /// El anillo del suelo: una cinta de [BaseBorder.ringWidth] que sigue el
  /// suelo, un poco levantada. Cortada donde el suelo no corta la esfera.
  static MeshArrays ring(BaseFrame f, double radius,
      double Function(Vector3 dir) ground) {
    final m = MeshArrays();
    final n = math.max(
        48, (2 * math.pi * radius / BaseBorder.ringStep).ceil());
    final col = Vector3(1, 1, 1);
    Vector3? prevIn, prevOut;
    Vector3? firstIn, firstOut;
    for (var k = 0; k <= n; k++) {
      final a = 2 * math.pi * (k % n) / n;
      final p = BaseBorder.edgePoint(f, radius, a, ground);
      if (p == null) {
        prevIn = prevOut = null;
        continue;
      }
      final up = p.normalized();
      final out = (p - f.center)..addScaled(up, -(p - f.center).dot(up));
      out.normalize();
      final lifted = p + up * 0.07 - f.center;
      final pin = lifted - out * (BaseBorder.ringWidth / 2);
      final pout = lifted + out * (BaseBorder.ringWidth / 2);
      if (k == n && firstIn != null) {
        // Cierra con el primero (sin rendija).
        if (prevIn != null) _band(m, prevIn, prevOut!, firstIn, firstOut!, col);
        break;
      }
      if (k == 0) {
        firstIn = pin;
        firstOut = pout;
      }
      if (prevIn != null) _band(m, prevIn, prevOut!, pin, pout, col);
      prevIn = pin;
      prevOut = pout;
    }
    return m;
  }

  /// Un tramo de cinta de frente hacia arriba (las dos caras: se ve
  /// igual desde abajo de una loma).
  static void _band(MeshArrays m, Vector3 aIn, Vector3 aOut, Vector3 bIn,
      Vector3 bOut, Vector3 col) {
    m.tri2(aIn, aOut, bOut, col, col, col);
    m.tri2(aIn, bOut, bIn, col, col, col);
  }
}

/// Un trabajo de borde para un isolate: el marco de la base, su radio y
/// qué armar (postes o anillo).
typedef BaseBorderJob = ({
  PlanetConfig config,
  List<double> center,
  List<double> up,
  List<double> east,
  double radius,
  int base,
  bool ring,
});

/// Corre en un isolate: arma los postes o el anillo sobre el suelo
/// natural (el de la malla facetada, `DigBase`).
MeshArrays buildBaseBorder(BaseBorderJob job) {
  final ground = DigBase.of(job.config);
  double at(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    return ground.radiusAt(f.face, f.u, f.v);
  }

  Vector3 v(List<double> l) => Vector3(l[0], l[1], l[2]);
  final frame = BaseFrame.axes(v(job.center), v(job.up), v(job.east));
  return job.ring
      ? BaseBorderMeshes.ring(frame, job.radius, at)
      : BaseBorderMeshes.posts(
          frame, job.radius, at, BaseBorderMeshes.flagColor(job.base));
}
