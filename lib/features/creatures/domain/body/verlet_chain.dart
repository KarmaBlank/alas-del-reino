import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Suelo local bajo una criatura (`criaturas.md` §4.7): un plano (punto y
/// normal) con curvatura y, si hay agua, la altura de su superficie sobre
/// ese plano. Los eslabones chocan contra él, no contra el terreno exacto.
///
/// La curvatura (§4.7.1) es una cuadrática en los ejes [tu] y [tv] del
/// plano: el suelo queda a ½(cuu·u² + 2·cuv·u·v + cvv·v²) sobre el plano.
/// Sin ella, en una hondonada o al subir una loma el terreno real queda
/// por encima del plano y la criatura lo atraviesa.
class LocalGround {
  LocalGround({
    Vector3? point,
    Vector3? normal,
    this.waterHeight = 0,
    Vector3? waterUp,
  }) : point = point ?? Vector3.zero(),
       normal = normal ?? Vector3(0, 1, 0),
       waterUp = (waterUp ?? normal ?? Vector3(0, 1, 0)).clone();

  /// Ajusta el parche al terreno alrededor de [p] con seis consultas a
  /// [groundAt] (el punto del suelo bajo un punto): el centro, dos pares
  /// opuestos a [reach] u y una diagonal. [up] es «arriba» en [p].
  factory LocalGround.fit(
    Vector3 p,
    Vector3 Function(Vector3 p) groundAt, {
    required Vector3 up,
    double reach = 0.6,
    double waterHeight = 0,
  }) {
    final s = math.max(0.3, reach);
    final c = groundAt(p);
    var t = up.cross(Vector3(0, 0, 1));
    if (t.length2 < 1e-6) t = up.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = up.cross(t)..normalize();
    final p1 = groundAt(c + t * s), p2 = groundAt(c - t * s);
    final p3 = groundAt(c + b * s), p4 = groundAt(c - b * s);
    var n = (p1 - p2).cross(p3 - p4);
    if (n.dot(up) < 0) n = -n;
    if (n.length2 < 1e-12) n = up.clone();
    n.normalize();
    // Pendiente muy fuerte: se mezcla con «arriba»; el plano local nunca
    // deja a una criatura parada de costado.
    if (n.dot(up) < 0.5) n = (n + up)..normalize();
    final g = LocalGround(
      point: c,
      normal: n,
      waterHeight: waterHeight,
      waterUp: up,
    );
    final tu = (t - n * t.dot(n))..normalize();
    final tv = n.cross(tu)..normalize();
    g.tu.setFrom(tu);
    g.tv.setFrom(tv);
    (double, double, double) local(Vector3 q) {
      final d = q - c;
      return (d.dot(n), d.dot(tu), d.dot(tv));
    }

    final (h1, u1, _) = local(p1);
    final (h2, u2, _) = local(p2);
    final (h3, _, v3) = local(p3);
    final (h4, _, v4) = local(p4);
    final top = maxCurvature / s;
    final uu = u1 * u1 + u2 * u2, vv = v3 * v3 + v4 * v4;
    g.cuu = uu > 1e-9 ? (2 * (h1 + h2) / uu).clamp(-top, top) : 0;
    g.cvv = vv > 1e-9 ? (2 * (h3 + h4) / vv).clamp(-top, top) : 0;
    final (h5, u5, v5) = local(groundAt(c + (t + b) * (s * math.sqrt1_2)));
    if ((u5 * v5).abs() > 1e-9) {
      g.cuv = ((h5 - 0.5 * (g.cuu * u5 * u5 + g.cvv * v5 * v5)) / (u5 * v5))
          .clamp(-top, top);
    }
    g.reach = s * 1.5;
    return g;
  }

  /// Tope de la curvatura (× 1/alcance): un barranco no la dispara.
  static const maxCurvature = 1.5;

  /// Un punto del suelo y su normal (también es «arriba» para la criatura).
  final Vector3 point;
  final Vector3 normal;

  /// Ejes del plano para la curvatura.
  final Vector3 tu = Vector3(1, 0, 0), tv = Vector3(0, 0, 1);

  /// Curvatura (1/u). 0: plano.
  double cuu = 0, cuv = 0, cvv = 0;

  /// Hasta dónde vale la curvatura (u); más lejos se mantiene la del borde.
  double reach = 1e9;

  /// Altura del agua sobre [point] en vertical ([waterUp]; 0: seco).
  double waterHeight;

  /// «Arriba» de verdad, para el agua (`criaturas.md` §7.3.8): la
  /// superficie es un nivel, no paralela al fondo. Con la normal del
  /// parche (inclinada en la playa, hasta 60°) el agua quedaba inclinada
  /// para la criatura: quieta montada, un extremo flotaba sobre la
  /// superficie como una columna y el cuerpo se enroscaba.
  final Vector3 waterUp;

  /// Altura de un punto sobre [point] en vertical: se compara con
  /// [waterHeight].
  double levelOf(double x, double y, double z) =>
      (x - point.x) * waterUp.x +
      (y - point.y) * waterUp.y +
      (z - point.z) * waterUp.z;

  /// Altura de [p] sobre el suelo.
  double heightOf(double x, double y, double z) {
    final dx = x - point.x, dy = y - point.y, dz = z - point.z;
    final h = dx * normal.x + dy * normal.y + dz * normal.z;
    if (cuu == 0 && cuv == 0 && cvv == 0) return h;
    final u = (dx * tu.x + dy * tu.y + dz * tu.z).clamp(-reach, reach);
    final v = (dx * tv.x + dy * tv.y + dz * tv.z).clamp(-reach, reach);
    return h - 0.5 * (cuu * u * u + 2 * cuv * u * v + cvv * v * v);
  }

  /// Para lo que va por el aire (`criaturas.md` §4.3.4): el mismo suelo
  /// debajo, pero a nivel en [k] (0 como es, 1 del todo). Volando alto,
  /// «arriba» es la vertical, no la inclinación de la loma de abajo.
  void levelOut(double k) {
    normal
      ..scale(1 - k)
      ..addScaled(waterUp, k)
      ..normalize();
    cuu *= 1 - k;
    cuv *= 1 - k;
    cvv *= 1 - k;
  }

  /// Copia [o] en este (sin crear objetos).
  void setFrom(LocalGround o) {
    point.setFrom(o.point);
    normal.setFrom(o.normal);
    tu.setFrom(o.tu);
    tv.setFrom(o.tv);
    cuu = o.cuu;
    cuv = o.cuv;
    cvv = o.cvv;
    reach = o.reach;
    waterHeight = o.waterHeight;
    waterUp.setFrom(o.waterUp);
  }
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
    this.maxTotalBend = math.pi,
    this.drag = 0.04,
    this.gravity = 9.8,
    this.straighten = 0.0,
    this.buoyancy = 1.0,
    this.pinned = true,
    this.maxSpeed = 10,
    this.relativeDrag = 0,
  }) : count = radii.length,
       lengths = Float64List.fromList(segmentLengths),
       radii = Float64List.fromList(radii),
       pos = Float64List(radii.length * 3),
       prev = Float64List(radii.length * 3),
       groundFix = Float64List(radii.length),
       fixAt = Float64List(radii.length * 3)
         ..fillRange(0, radii.length * 3, double.nan) {
    assert(segmentLengths.length == radii.length - 1);
    _cosMaxBend = math.cos(maxBend);
    _sinMaxBend = math.sin(maxBend);
    _cosMaxTotal = math.cos(maxTotalBend);
    _sinMaxTotal = math.sin(maxTotalBend);
  }

  final int count;

  /// Largo de cada tramo (count − 1) y radio de cada eslabón.
  final Float64List lengths, radii;

  /// Posición actual y anterior (x, y, z por eslabón).
  final Float64List pos, prev;

  /// Cuánto está el suelo real sobre el parche bajo cada eslabón (u,
  /// `criaturas.md` §4.7.1): lejos del centro (colas, serpientes) el
  /// parche curvo ya no alcanza; quien posee la cadena lo mide al
  /// refrescar el suelo. 0: el parche manda.
  final Float64List groundFix;

  /// Dónde se midió [groundFix] por última vez (NaN: nunca).
  final Float64List fixAt;

  /// Altura del eslabón [i] sobre el suelo, con [groundFix].
  double heightAt(LocalGround ground, int i) =>
      ground.heightOf(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]) -
      groundFix[i];

  /// Si el eslabón [i] está bajo el agua (`criaturas.md` §7.3.8). La
  /// superficie es un nivel: [LocalGround.waterHeight] en vertical, no
  /// sobre el suelo de cada eslabón. Con [groundFix] (lejos
  /// del parche, junto a la orilla) el suelo real sube: medido contra él,
  /// un eslabón ya sobre el agua seguía «en el agua», el empuje lo subía
  /// sin fin y la serpiente quieta se paraba como una columna.
  bool underWater(LocalGround ground, int i) {
    final w = ground.waterHeight;
    if (w <= 0) return false;
    final level = levelAt(ground, i);
    // Bajo la superficie y con agua encima del suelo real.
    return level < w && level - heightAt(ground, i) < w;
  }

  /// Altura del eslabón [i] en vertical ([LocalGround.levelOf]): lo que
  /// se compara con [LocalGround.waterHeight] (la superficie es un nivel).
  double levelAt(LocalGround ground, int i) =>
      ground.levelOf(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);

  /// Ángulo máximo entre dos tramos seguidos (rad): rigidez del gen.
  final double maxBend;
  late final double _cosMaxBend, _sinMaxBend;

  /// Ángulo máximo de cualquier tramo con el primero (rad, `criaturas.md`
  /// §4.2.1): la curva entera, sumando eslabones. Sin él, con muchos
  /// eslabones la cadena se enrosca (la cabeza da la vuelta al cuerpo).
  /// π: sin tope (serpientes, colas).
  final double maxTotalBend;
  late final double _cosMaxTotal, _sinMaxTotal;
  double _fx = 0, _fy = 0, _fz = 0;
  final Float64List _rootPrev = Float64List(3);

  /// Dirección del cuerpo del que cuelga la raíz (unitaria). Si
  /// [useRootDir], el primer tramo tampoco puede doblarse más de
  /// [maxBend] respecto de ella: una cola no se mete bajo la panza.
  final Float64List rootDir = Float64List(3);
  bool useRootDir = false;

  /// Arrastre por paso (0–1) en el aire; en el agua se multiplica ×4.
  final double drag;
  final double gravity;

  /// Cuánto quiere cada tramo seguir recto al anterior (0–1 por paso).
  final double straighten;

  /// Densidad relativa al agua: < 1 flota, > 1 se hunde.
  final double buoyancy;
  final bool pinned;

  /// Tope de velocidad de cada eslabón (u/s) relativo a la raíz: las
  /// restricciones meten energía cuando la raíz da un tirón, y sin tope
  /// una cola o una cinta se «dispara».
  final double maxSpeed;

  /// Arrastre por paso (0–1) de lo que se mueve distinto de la raíz: la
  /// cola conserva su inercia sin rebotar ni latiguear.
  final double relativeDrag;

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
    _rootPrev[0] = pos[0];
    _rootPrev[1] = pos[1];
    _rootPrev[2] = pos[2];
  }

  /// Mueve toda la cadena (sin velocidad), al teletransportar el cuerpo.
  /// Como [shift], pero cada eslabón se corre lo que diga [at] en su
  /// punto (un lomo que avanza y gira, `colosales.md` §12.6.4).
  void shiftEach(Vector3 Function(Vector3 p) at) {
    final p = Vector3.zero();
    for (var i = 0; i < count; i++) {
      p.setValues(pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);
      final d = at(p);
      pos[i * 3] += d.x;
      prev[i * 3] += d.x;
      pos[i * 3 + 1] += d.y;
      prev[i * 3 + 1] += d.y;
      pos[i * 3 + 2] += d.z;
      prev[i * 3 + 2] += d.z;
      if (i == 0) {
        _rootPrev[0] += d.x;
        _rootPrev[1] += d.y;
        _rootPrev[2] += d.z;
      }
    }
  }

  void shift(double dx, double dy, double dz) {
    for (var i = 0; i < count; i++) {
      pos[i * 3] += dx;
      prev[i * 3] += dx;
      pos[i * 3 + 1] += dy;
      prev[i * 3 + 1] += dy;
      pos[i * 3 + 2] += dz;
      prev[i * 3 + 2] += dz;
    }
    _rootPrev[0] += dx;
    _rootPrev[1] += dy;
    _rootPrev[2] += dz;
  }

  /// Corre el eslabón [i] en [by] (u); lo que sobra vuelve como velocidad.
  void push(int i, Vector3 by) {
    final k = i * 3;
    pos[k] += by.x;
    pos[k + 1] += by.y;
    pos[k + 2] += by.z;
    // Que quede corrido, no lanzado: la mitad pasa a velocidad en un paso.
    prev[k] += by.x * 0.9;
    prev[k + 1] += by.y * 0.9;
    prev[k + 2] += by.z * 0.9;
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
    // Velocidad de la raíz en este paso (la fija quien posee la cadena).
    final rootVx = pinned ? pos[0] - _rootPrev[0] : 0.0;
    final rootVy = pinned ? pos[1] - _rootPrev[1] : 0.0;
    final rootVz = pinned ? pos[2] - _rootPrev[2] : 0.0;
    _rootPrev[0] = pos[0];
    _rootPrev[1] = pos[1];
    _rootPrev[2] = pos[2];
    for (var i = start; i < count; i++) {
      final k = i * 3;
      final inWater = underWater(ground, i);
      final damp = 1 - (inWater ? math.min(0.6, drag * 4) : drag);
      // En el agua la gravedad se compensa con el empuje.
      final gEff = inWater ? g * (buoyancy - 1) : g;
      var vx = (pos[k] - prev[k]) * damp;
      var vy = (pos[k + 1] - prev[k + 1]) * damp;
      var vz = (pos[k + 2] - prev[k + 2]) * damp;
      // La velocidad se mide contra la de la raíz (la cola viaja con el
      // cuerpo); solo se acota lo que va de más.
      final keep = 1 - relativeDrag;
      final rx = (vx - rootVx) * keep, ry = (vy - rootVy) * keep;
      final rz = (vz - rootVz) * keep;
      vx = rootVx + rx;
      vy = rootVy + ry;
      vz = rootVz + rz;
      final rl = math.sqrt(rx * rx + ry * ry + rz * rz);
      final cap = maxSpeed * dt;
      if (rl > cap) {
        final f = cap / rl;
        vx = rootVx + rx * f;
        vy = rootVy + ry * f;
        vz = rootVz + rz * f;
      }
      prev[k] = pos[k];
      prev[k + 1] = pos[k + 1];
      prev[k + 2] = pos[k + 2];
      final dt2 = dt * dt;
      pos[k] += vx - up.x * gEff + windX * dt2;
      pos[k + 1] += vy - up.y * gEff + windY * dt2;
      pos[k + 2] += vz - up.z * gEff + windZ * dt2;
    }
    for (var it = 0; it < iterations; it++) {
      _distanceAndBend();
      _ground(ground);
    }
  }

  /// Lo más rápido que los resortes de pie (la cabeza, el lomo) llevan el
  /// cuerpo hacia su altura (u/s). Un suelo que cambia metros de golpe (el
  /// borde de un escalón de cueva, el parche que salta de nivel) se sigue
  /// en unos cuadros en vez de lanzarlo metros en un paso (2026-12-16).
  /// El tope duro (nada dentro del suelo) no tiene tope de rapidez.
  static const maxGroundLift = 12.0;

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
      if (i >= 2 || (useRootDir && pinned)) {
        double px, py, pz;
        if (i >= 2) {
          final p = (i - 2) * 3;
          px = pos[a] - pos[p];
          py = pos[a + 1] - pos[p + 1];
          pz = pos[a + 2] - pos[p + 2];
        } else {
          px = rootDir[0];
          py = rootDir[1];
          pz = rootDir[2];
        }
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
      // La curva entera: ningún tramo a más de [maxTotalBend] del primero.
      if (i == 1) {
        _fx = dx;
        _fy = dy;
        _fz = dz;
      } else if (maxTotalBend < math.pi) {
        final dot = dx * _fx + dy * _fy + dz * _fz;
        if (dot < _cosMaxTotal) {
          var qx = dx - _fx * dot, qy = dy - _fy * dot, qz = dz - _fz * dot;
          final ql = math.sqrt(qx * qx + qy * qy + qz * qz);
          if (ql > 1e-9) {
            qx /= ql;
            qy /= ql;
            qz /= ql;
            dx = _fx * _cosMaxTotal + qx * _sinMaxTotal;
            dy = _fy * _cosMaxTotal + qy * _sinMaxTotal;
            dz = _fz * _cosMaxTotal + qz * _sinMaxTotal;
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
      final h = heightAt(ground, i);
      final r = radii[i];
      if (h < r) {
        final push = r - h;
        pos[k] += n.x * push;
        pos[k + 1] += n.y * push;
        pos[k + 2] += n.z * push;
        // El empujón no es velocidad (si no, la cola rebota en el suelo):
        // lo que iba hacia abajo se pierde y el roce frena lo tangencial.
        final vx = pos[k] - prev[k], vy = pos[k + 1] - prev[k + 1];
        final vz = pos[k + 2] - prev[k + 2];
        final vn = vx * n.x + vy * n.y + vz * n.z;
        final keepN = math.max(0.0, vn - push);
        prev[k] = pos[k] - ((vx - n.x * vn) * 0.7 + n.x * keepN);
        prev[k + 1] = pos[k + 1] - ((vy - n.y * vn) * 0.7 + n.y * keepN);
        prev[k + 2] = pos[k + 2] - ((vz - n.z * vn) * 0.7 + n.z * keepN);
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
