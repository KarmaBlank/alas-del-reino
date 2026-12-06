import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Suelo local bajo una criatura (`criaturas.md` §4.7): un plano (punto y
/// normal) y, si hay agua, la altura de su superficie sobre ese plano.
/// Se recalcula a 10 Hz; los eslabones chocan contra él, no contra el
/// terreno exacto.
class LocalGround {
  LocalGround({Vector3? point, Vector3? normal, this.waterHeight = 0})
    : point = point ?? Vector3.zero(),
      normal = normal ?? Vector3(0, 1, 0);

  /// Un punto del suelo y su normal (también es «arriba» para la criatura).
  final Vector3 point;
  final Vector3 normal;

  /// Altura del agua sobre el suelo, a lo largo de la normal (0: seco).
  double waterHeight;

  /// Altura de [p] sobre el plano del suelo.
  double heightOf(double x, double y, double z) =>
      (x - point.x) * normal.x +
      (y - point.y) * normal.y +
      (z - point.z) * normal.z;
}

/// Una cadena de eslabones con integración de Verlet (`criaturas.md`
/// §4.2): columna, cola, cuello, tentáculo, bigote o cinta. Arreglos
/// planos: en el bucle no se crea ningún objeto.
///
/// El eslabón 0 es la raíz: si [pinned], lo mueve quien posee la cadena
/// (la locomoción o el eslabón del que cuelga) y la física no lo toca.
class VerletChain {
  VerletChain({
    required List<double> segmentLengths,
    required List<double> radii,
    this.maxBend = 0.6,
    this.drag = 0.04,
    this.gravity = 9.8,
    this.straighten = 0.0,
    this.buoyancy = 1.0,
    this.pinned = true,
  }) : count = radii.length,
       lengths = Float64List.fromList(segmentLengths),
       radii = Float64List.fromList(radii),
       pos = Float64List(radii.length * 3),
       prev = Float64List(radii.length * 3) {
    assert(segmentLengths.length == radii.length - 1);
    _cosMaxBend = math.cos(maxBend);
    _sinMaxBend = math.sin(maxBend);
  }

  final int count;

  /// Largo de cada tramo (count − 1) y radio de cada eslabón.
  final Float64List lengths, radii;

  /// Posición actual y anterior (x, y, z por eslabón).
  final Float64List pos, prev;

  /// Ángulo máximo entre dos tramos seguidos (rad): rigidez del gen.
  final double maxBend;
  late final double _cosMaxBend, _sinMaxBend;

  /// Arrastre por paso (0–1) en el aire; en el agua se multiplica ×4.
  final double drag;
  final double gravity;

  /// Cuánto quiere cada tramo seguir recto al anterior (0–1 por paso).
  final double straighten;

  /// Densidad relativa al agua: < 1 flota, > 1 se hunde.
  final double buoyancy;
  final bool pinned;

  /// Pone la cadena recta desde [root] en la dirección [dir], quieta.
  void layOut(Vector3 root, Vector3 dir) {
    final d = dir.normalized();
    var x = root.x, y = root.y, z = root.z;
    for (var i = 0; i < count; i++) {
      if (i > 0) {
        x += d.x * lengths[i - 1];
        y += d.y * lengths[i - 1];
        z += d.z * lengths[i - 1];
      }
      pos[i * 3] = prev[i * 3] = x;
      pos[i * 3 + 1] = prev[i * 3 + 1] = y;
      pos[i * 3 + 2] = prev[i * 3 + 2] = z;
    }
  }

  /// Mueve la raíz (eslabón 0) a [p]; su velocidad sale de la diferencia.
  void setRoot(double x, double y, double z) {
    pos[0] = x;
    pos[1] = y;
    pos[2] = z;
  }

  Vector3 point(int i) => Vector3(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);

  /// Un paso fijo de física: integra, aplica [iterations] veces las
  /// restricciones (distancia, ángulo, suelo y agua) en ese orden.
  void step(
    double dt,
    LocalGround ground, {
    int iterations = 3,
    double windX = 0,
    double windY = 0,
    double windZ = 0,
  }) {
    final up = ground.normal;
    final g = gravity * dt * dt;
    final start = pinned ? 1 : 0;
    for (var i = start; i < count; i++) {
      final k = i * 3;
      final h = ground.heightOf(pos[k], pos[k + 1], pos[k + 2]);
      final inWater = h < ground.waterHeight;
      final damp = 1 - (inWater ? math.min(0.6, drag * 4) : drag);
      // En el agua la gravedad se compensa con el empuje.
      final gEff = inWater ? g * (buoyancy - 1) : g;
      for (var a = 0; a < 3; a++) {
        final cur = pos[k + a];
        final vel = (cur - prev[k + a]) * damp;
        prev[k + a] = cur;
        final upA = a == 0 ? up.x : (a == 1 ? up.y : up.z);
        final windA = a == 0 ? windX : (a == 1 ? windY : windZ);
        pos[k + a] = cur + vel - upA * gEff + windA * dt * dt;
      }
    }
    for (var it = 0; it < iterations; it++) {
      _distanceAndBend();
      _ground(ground);
    }
  }

  void _distanceAndBend() {
    for (var i = 1; i < count; i++) {
      final a = (i - 1) * 3, b = i * 3;
      var dx = pos[b] - pos[a], dy = pos[b + 1] - pos[a + 1];
      var dz = pos[b + 2] - pos[a + 2];
      var len = math.sqrt(dx * dx + dy * dy + dz * dz);
      if (len < 1e-9) {
        dx = 0;
        dy = -1;
        dz = 0;
        len = 1;
      }
      dx /= len;
      dy /= len;
      dz /= len;
      // Ángulo con el tramo anterior: si pasa del tope, se rota hacia él.
      if (i >= 2) {
        final p = (i - 2) * 3;
        var px = pos[a] - pos[p], py = pos[a + 1] - pos[p + 1];
        var pz = pos[a + 2] - pos[p + 2];
        final pl = math.sqrt(px * px + py * py + pz * pz);
        if (pl > 1e-9) {
          px /= pl;
          py /= pl;
          pz /= pl;
          var dot = dx * px + dy * py + dz * pz;
          if (straighten > 0) {
            dx += (px - dx) * straighten;
            dy += (py - dy) * straighten;
            dz += (pz - dz) * straighten;
            final l2 = math.sqrt(dx * dx + dy * dy + dz * dz);
            dx /= l2;
            dy /= l2;
            dz /= l2;
            dot = dx * px + dy * py + dz * pz;
          }
          if (dot < _cosMaxBend) {
            // Componente perpendicular a la dirección anterior.
            var qx = dx - px * dot, qy = dy - py * dot, qz = dz - pz * dot;
            final ql = math.sqrt(qx * qx + qy * qy + qz * qz);
            if (ql > 1e-9) {
              qx /= ql;
              qy /= ql;
              qz /= ql;
            } else {
              qx = 0;
              qy = 1;
              qz = 0;
            }
            dx = px * _cosMaxBend + qx * _sinMaxBend;
            dy = py * _cosMaxBend + qy * _sinMaxBend;
            dz = pz * _cosMaxBend + qz * _sinMaxBend;
          }
        }
      }
      final l = lengths[i - 1];
      final tx = pos[a] + dx * l, ty = pos[a + 1] + dy * l;
      final tz = pos[a + 2] + dz * l;
      if (i == 1 && !pinned) {
        // Sin raíz fija, el primer tramo se reparte entre los dos.
        final mx = (pos[b] - tx) * 0.5, my = (pos[b + 1] - ty) * 0.5;
        final mz = (pos[b + 2] - tz) * 0.5;
        pos[a] += mx;
        pos[a + 1] += my;
        pos[a + 2] += mz;
        pos[b] = tx + mx;
        pos[b + 1] = ty + my;
        pos[b + 2] = tz + mz;
      } else {
        pos[b] = tx;
        pos[b + 1] = ty;
        pos[b + 2] = tz;
      }
    }
  }

  void _ground(LocalGround ground) {
    final n = ground.normal;
    final start = pinned ? 1 : 0;
    for (var i = start; i < count; i++) {
      final k = i * 3;
      final h = ground.heightOf(pos[k], pos[k + 1], pos[k + 2]);
      final r = radii[i];
      if (h < r) {
        final push = r - h;
        pos[k] += n.x * push;
        pos[k + 1] += n.y * push;
        pos[k + 2] += n.z * push;
        // Roce con el suelo: la velocidad tangencial se frena.
        prev[k] += (pos[k] - prev[k]) * 0.3;
        prev[k + 1] += (pos[k + 1] - prev[k + 1]) * 0.3;
        prev[k + 2] += (pos[k + 2] - prev[k + 2]) * 0.3;
      }
    }
  }

  /// Largo total actual (para los tests de que no se estira).
  double measuredLength() {
    var s = 0.0;
    for (var i = 1; i < count; i++) {
      final a = (i - 1) * 3, b = i * 3;
      final dx = pos[b] - pos[a], dy = pos[b + 1] - pos[a + 1];
      final dz = pos[b + 2] - pos[a + 2];
      s += math.sqrt(dx * dx + dy * dy + dz * dz);
    }
    return s;
  }

  double get restLength {
    var s = 0.0;
    for (final l in lengths) {
      s += l;
    }
    return s;
  }
}
