import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';

/// Parámetros del esqueleto de un árbol (`scenery_v2.md` §26.3).
class SkeletonParams {
  const SkeletonParams({
    required this.height,
    required this.crownBottom,
    required this.crownCenter,
    required this.crownRadii,
    this.attractors = 450,
    this.step = 0.32,
    this.influence = 2.4,
    this.kill = 0.7,
    this.tipRadius = 0.034,
    this.roots = 5,
    this.upward = 0.12,
  });

  /// Alto total aproximado y dónde empieza la copa.
  final double height, crownBottom;

  /// La envolvente de la copa (elipsoide): adentro van los atractores.
  final Vector3 crownCenter, crownRadii;

  /// Colonización del espacio (Runions et al., 2007): cuántos puntos
  /// atractores, el largo de cada paso, el radio de influencia (un
  /// atractor tira del nodo más cercano dentro de él) y el de muerte (el
  /// atractor alcanzado se borra).
  final int attractors;
  final double step, influence, kill;

  /// Grosor de las puntas; el resto sale de la regla de Leonardo.
  final double tipRadius;

  /// Raíces que se abren al pie.
  final int roots;

  /// Tropismo: cuánto tira hacia arriba cada paso.
  final double upward;

  /// Roble con copa de planos (§26.5): copa más baja y ancha, que baja
  /// hasta la mitad del tronco como la referencia.
  static final oakCards = SkeletonParams(
    height: 7,
    crownBottom: 1.9,
    crownCenter: Vector3(0, 4.4, 0),
    crownRadii: Vector3(3.3, 2.6, 3.3),
    // Puntas más gruesas: por Leonardo, tronco y ramas madre ~1,5× (con
    // presencia, como la referencia).
    tipRadius: 0.05,
  );

  /// Roble de la referencia: copa ancha y baja.
  static final oak = SkeletonParams(
    height: 7,
    crownBottom: 2.3,
    crownCenter: Vector3(0, 4.7, 0),
    crownRadii: Vector3(3.1, 2.3, 3.1),
  );
}

/// Un nodo del esqueleto: posición, padre (−1 la raíz) y radio.
class BranchNode {
  BranchNode(this.p, this.parent);
  final Vector3 p;
  int parent;
  double radius = 0;
  final children = <int>[];
}

/// El esqueleto: nodos en árbol más las raíces aparte.
class Skeleton {
  Skeleton(this.nodes, this.roots);
  final List<BranchNode> nodes;

  /// Cada raíz: puntos del pie hacia afuera, con su radio.
  final List<List<(Vector3, double)>> roots;

  /// Las puntas (nodos sin hijos): donde van los racimos (§26.4).
  Iterable<int> get tips sync* {
    for (var i = 0; i < nodes.length; i++) {
      if (nodes[i].children.isEmpty) yield i;
    }
  }
}

/// Crece el esqueleto por colonización del espacio (§26.3):
///
/// 1. Atractores al azar (con [seed]) dentro del elipsoide de la copa.
/// 2. El tronco sube derecho desde el pie hasta que algún atractor queda
///    a menos de `influence` de la punta.
/// 3. Cada vuelta: cada atractor elige el nodo más cercano dentro de su
///    influencia; cada nodo elegido crece un paso hacia el promedio de
///    las direcciones a sus atractores (más un poco de tropismo hacia
///    arriba); los atractores a menos de `kill` de un nodo se borran.
/// 4. Se simplifican los tramos casi rectos (menos anillos, menos
///    triángulos) y el grosor sale de la regla de Leonardo da Vinci:
///    r_padre^2,5 = Σ r_hijo^2,5, desde las puntas.
/// 5. Raíces que se abren al pie, con la misma regla (su suma da el
///    tronco).
Skeleton growSkeleton(SkeletonParams s, int seed) {
  final rng = math.Random(seed);
  // 1) Atractores.
  final pts = <Vector3>[];
  while (pts.length < s.attractors) {
    final q = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
        rng.nextDouble() * 2 - 1);
    if (q.length2 > 1) continue;
    final p = s.crownCenter + Vector3(q.x * s.crownRadii.x, q.y * s.crownRadii.y,
        q.z * s.crownRadii.z);
    if (p.y < s.crownBottom) continue;
    pts.add(p);
  }
  // 2) El tronco, derecho (con un leve desvío por semilla).
  final nodes = <BranchNode>[BranchNode(Vector3.zero(), -1)];
  final lean = Vector3((rng.nextDouble() - 0.5) * 0.08, 1, (rng.nextDouble() - 0.5) * 0.08)
    ..normalize();
  bool near(Vector3 p) => pts.any((a) => a.distanceTo(p) < s.influence);
  while (!near(nodes.last.p) && nodes.last.p.y < s.height) {
    final n = BranchNode(nodes.last.p + lean * s.step, nodes.length - 1);
    nodes[n.parent].children.add(nodes.length);
    nodes.add(n);
  }
  // 3) Colonización.
  final up = Vector3(0, 1, 0);
  for (var iter = 0; iter < 200 && pts.isNotEmpty; iter++) {
    final pull = <int, Vector3>{};
    for (final a in pts) {
      var best = -1;
      var bd = s.influence;
      for (var i = 0; i < nodes.length; i++) {
        final d = nodes[i].p.distanceTo(a);
        if (d < bd) {
          bd = d;
          best = i;
        }
      }
      if (best < 0) continue;
      final dir = (a - nodes[best].p)..normalize();
      pull.update(best, (v) => v + dir, ifAbsent: () => dir);
    }
    if (pull.isEmpty) break;
    var grew = false;
    for (final MapEntry(key: i, value: v) in pull.entries) {
      final d = (v.normalized() + up * s.upward)..normalize();
      // Poda: nada que vuelva hacia adentro (> ~100° con la dirección
      // del padre, ni con la de 4 pasos atrás: eso arma rizos).
      if (_turnsBack(nodes, i, d)) continue;
      final p = nodes[i].p + d * s.step;
      // Dos atractores opuestos pueden dejar el nodo quieto: no repite.
      if (nodes.any((n) => n.p.distanceTo(p) < s.step * 0.3)) continue;
      nodes[i].children.add(nodes.length);
      nodes.add(BranchNode(p, i));
      grew = true;
    }
    pts.removeWhere((a) => nodes.any((n) => n.p.distanceTo(a) < s.kill));
    if (!grew) break;
  }
  // 4) Grosor por Leonardo (de las puntas al pie).
  for (var i = nodes.length - 1; i >= 0; i--) {
    final n = nodes[i];
    if (n.children.isEmpty) {
      n.radius = s.tipRadius;
    } else {
      var sum = 0.0;
      for (final c in n.children) {
        sum += math.pow(nodes[c].radius, 2.5);
      }
      n.radius = math.pow(sum, 1 / 2.5).toDouble();
    }
  }
  // Suavizado (Laplace) de los tramos: la colonización deja zigzag. Cada
  // nodo de un tramo se acerca al promedio de su padre y su hijo.
  for (var pass = 0; pass < 3; pass++) {
    final moved = [for (final n in nodes) n.p.clone()];
    for (var i = 1; i < nodes.length; i++) {
      final n = nodes[i];
      if (n.children.length != 1 || n.p.y < s.crownBottom * 0.8) continue;
      final avg = (nodes[n.parent].p + nodes[n.children.first].p) * 0.5;
      moved[i] = n.p * 0.4 + avg * 0.6;
    }
    for (var i = 0; i < nodes.length; i++) {
      nodes[i].p.setFrom(moved[i]);
    }
  }
  final simple = _spline(_simplify(nodes));
  // El pie se ensancha hacia las raíces (contrafuertes).
  for (final n in simple) {
    if (n.p.y < 0.9) {
      final k = (1 - n.p.y / 0.9).clamp(0.0, 1.0);
      n.radius *= 1 + 0.9 * k * k;
    }
  }
  // La base se hunde un poco (y la malla además la tapa).
  simple.first.p.y = -0.25;
  // 5) Raíces: Σ r^2,5 = r_tronco^2,5.
  final trunkR = nodes[0].radius;
  final rr = trunkR * math.pow(s.roots, -1 / 2.5);
  final roots = <List<(Vector3, double)>>[];
  final turn = rng.nextDouble() * 2 * math.pi;
  for (var k = 0; k < s.roots; k++) {
    final a = turn + (k + 0.3 * (rng.nextDouble() - 0.5)) * 2 * math.pi / s.roots;
    final out = Vector3(math.cos(a), 0, math.sin(a));
    final side = Vector3(-out.z, 0, out.x) * (trunkR * 0.35 * (rng.nextDouble() - 0.5));
    final reach = trunkR * (2.7 + 0.9 * rng.nextDouble());
    // Contrafuerte: nace alto dentro del tronco, baja en curva pegado al
    // suelo y se hunde; los puntos de control se pasan por Catmull-Rom.
    final c = [
      out * (trunkR * 0.1) + Vector3(0, trunkR * 1.8, 0),
      out * (trunkR * 1.0) + Vector3(0, trunkR * 0.7, 0) + side * 0.5,
      out * (trunkR * 2.0) + Vector3(0, trunkR * 0.12, 0) + side,
      out * reach + Vector3(0, -trunkR * 0.3, 0) + side * 0.6,
    ];
    final pts = <Vector3>[];
    for (var j = 0; j < c.length - 1; j++) {
      final p0 = j > 0 ? c[j - 1] : c[0] * 2 - c[1];
      final p3 = j + 2 < c.length ? c[j + 2] : c[j + 1] * 2 - c[j];
      for (var q = 0; q < 2; q++) {
        pts.add(catmullRom(p0, c[j], c[j + 1], p3, q / 2));
      }
    }
    pts.add(c.last);
    // Ancho (Σ r^2,5 = r_tronco^2,5 en el arranque, más grueso para
    // fundirse con el ensanche) que se afina en curva, no en recta.
    roots.add([
      for (var j = 0; j < pts.length; j++)
        (pts[j], rr * (0.4 + 1.0 * math.pow(1 - j / (pts.length - 1), 1.6))),
    ]);
  }
  return Skeleton(simple, roots);
}

/// ¿La dirección [d] que sale del nodo [i] vuelve hacia atrás (> ~100°)
/// respecto de su tramo o de los últimos 4 pasos?
bool _turnsBack(List<BranchNode> nodes, int i, Vector3 d) {
  const limit = -0.17; // cos 100°
  final par = nodes[i].parent;
  if (par < 0) return false;
  if (d.dot((nodes[i].p - nodes[par].p).normalized()) < limit) return true;
  var a = i;
  for (var k = 0; k < 4 && nodes[a].parent >= 0; k++) {
    a = nodes[a].parent;
  }
  final far = nodes[i].p - nodes[a].p;
  return far.length2 > 1e-6 && d.dot(far.normalized()) < limit;
}

/// Catmull-Rom uniforme entre [p1] y [p2].
Vector3 catmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, double t) {
  final t2 = t * t, t3 = t2 * t;
  return (p1 * 2 +
          (p2 - p0) * t +
          (p0 * 2 - p1 * 5 + p2 * 4 - p3) * t2 +
          (p1 * 3 - p0 - p2 * 3 + p3) * t3) *
      0.5;
}

int _mainChild(List<BranchNode> nodes, BranchNode n) {
  var main = n.children.first;
  for (final c in n.children) {
    if (nodes[c].radius > nodes[main].radius) main = c;
  }
  return main;
}

/// Curvas suaves (§26.3): donde un tramo se dobla (> 18° en alguna
/// punta), se agregan 1 o 2 nodos sobre un Catmull-Rom entre el abuelo,
/// el padre, el nodo y su hijo principal. Lo recto no gasta anillos.
List<BranchNode> _spline(List<BranchNode> nodes) {
  final out = <BranchNode>[];
  final index = <int, int>{};
  for (var i = 0; i < nodes.length; i++) {
    final n = nodes[i];
    if (n.parent < 0) {
      index[i] = out.length;
      out.add(BranchNode(n.p, -1)..radius = n.radius);
      continue;
    }
    final par = nodes[n.parent];
    final seg = n.p - par.p;
    final isMain = _mainChild(nodes, par) == i;
    // Las laterales arrancan derechas desde el padre.
    final p0 = isMain && par.parent >= 0 ? nodes[par.parent].p : par.p - seg;
    final p3 = n.children.isNotEmpty ? nodes[_mainChild(nodes, n)].p : n.p + seg;
    double bend(Vector3 a, Vector3 b) =>
        math.acos(a.normalized().dot(b.normalized()).clamp(-1.0, 1.0));
    final turn = math.max(bend(par.p - p0, seg), bend(seg, p3 - n.p));
    final k = turn > 40 * math.pi / 180 ? 2 : (turn > 18 * math.pi / 180 ? 1 : 0);
    var last = index[n.parent]!;
    for (var j = 1; j <= k; j++) {
      final f = j / (k + 1);
      // El radio del tramo (Leonardo se cumple en la bifurcación).
      final m = BranchNode(catmullRom(p0, par.p, n.p, p3, f), last)
        ..radius = n.radius;
      out[last].children.add(out.length);
      last = out.length;
      out.add(m);
    }
    final m = BranchNode(n.p, last)..radius = n.radius;
    out[last].children.add(out.length);
    index[i] = out.length;
    out.add(m);
  }
  return out;
}

/// Saca los nodos de tramos casi rectos (un hijo, giro < 12°), hasta 4
/// pasos seguidos: el árbol se ve igual con muchos menos anillos.
List<BranchNode> _simplify(List<BranchNode> nodes) {
  final keep = List<bool>.filled(nodes.length, true);
  final run = List<int>.filled(nodes.length, 0);
  for (var i = 1; i < nodes.length; i++) {
    final n = nodes[i];
    if (n.children.length != 1) continue;
    final par = nodes[n.parent], child = nodes[n.children.first];
    final a = (n.p - par.p).normalized(), b = (child.p - n.p).normalized();
    final pr = keep[n.parent] ? 0 : run[n.parent];
    if (a.dot(b) > math.cos(12 * math.pi / 180) && pr < 4) {
      keep[i] = false;
      run[i] = pr + 1;
    }
  }
  // Rearmado: cada nodo guardado cuelga del primer antepasado guardado.
  final index = <int, int>{};
  final out = <BranchNode>[];
  for (var i = 0; i < nodes.length; i++) {
    if (!keep[i]) continue;
    var par = nodes[i].parent;
    while (par >= 0 && !keep[par]) {
      par = nodes[par].parent;
    }
    final n = BranchNode(nodes[i].p, par < 0 ? -1 : index[par]!)
      ..radius = nodes[i].radius;
    index[i] = out.length;
    if (n.parent >= 0) out[n.parent].children.add(out.length);
    out.add(n);
  }
  return out;
}

/// Lados del tubo según el grosor (lo fino, con menos).
int _sides(double r) => r > 0.12 ? 7 : (r > 0.05 ? 5 : 3);

/// La malla de corteza del esqueleto (§26.3): un tubo por tramo. La rama
/// que sigue al padre (la más gruesa) comparte su anillo; las demás
/// nacen con un anillo propio dentro del padre. Color de corteza, más
/// oscuro al pie.
MeshArrays buildSkeletonMesh(Skeleton sk, {Vector3? bark}) {
  final color = bark ?? Vector3(0.36, 0.22, 0.13);
  final b = MeshBuilder();
  final nodes = sk.nodes;
  Vector3 tint(Vector3 p) => color * (0.75 + 0.25 * (p.y / 2).clamp(0.0, 1.0));
  Vector3 dirOf(int i) {
    final n = nodes[i];
    final d = Vector3.zero();
    if (n.parent >= 0) d.add((n.p - nodes[n.parent].p).normalized());
    if (n.children.isNotEmpty) {
      var main = n.children.first;
      for (final c in n.children) {
        if (nodes[c].radius > nodes[main].radius) main = c;
      }
      d.add((nodes[main].p - n.p).normalized());
    }
    return d.length2 > 1e-8 ? d.normalized() : Vector3(0, 1, 0);
  }

  List<int> ring(Vector3 c, Vector3 d, double r, int sides) {
    final t0 = d.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
    final e1 = (t0 - d * d.dot(t0))..normalize();
    final e2 = d.cross(e1)..normalize();
    return [
      for (var k = 0; k < sides; k++)
        () {
          final a = k * 2 * math.pi / sides;
          final o = e1 * math.cos(a) + e2 * math.sin(a);
          return b.vertex(c + o * r, o, tint(c), SurfaceMark.bark);
        }(),
    ];
  }

  void tube(List<int> lo, List<int> hi) {
    // Mismo número de lados (el del tramo).
    final s = lo.length;
    for (var k = 0; k < s; k++) {
      final k1 = (k + 1) % s;
      // Antihorario visto desde afuera: (lo[k1] − lo[k]) × (hi[k] − lo[k])
      // apunta hacia afuera.
      b
        ..triangle(lo[k], lo[k1], hi[k])
        ..triangle(lo[k1], hi[k1], hi[k]);
    }
  }

  // Anillo de cada nodo, con los lados de su grosor.
  final rings = <int, List<int>>{};
  for (var i = 0; i < nodes.length; i++) {
    rings[i] = ring(nodes[i].p, dirOf(i), nodes[i].radius, _sides(nodes[i].radius));
  }
  for (var i = 1; i < nodes.length; i++) {
    final n = nodes[i], par = nodes[n.parent];
    var main = par.children.first;
    for (final c in par.children) {
      if (nodes[c].radius > nodes[main].radius) main = c;
    }
    final sides = _sides(n.radius);
    // La que sigue al padre usa su anillo si tiene los mismos lados; si
    // no (o es una rama lateral), un anillo propio en el padre.
    final lo = i == main && rings[n.parent]!.length == sides
        ? rings[n.parent]!
        : ring(par.p, (n.p - par.p).normalized(), n.radius, sides);
    tube(lo, rings[i]!);
    // La punta, cerrada en un pico corto.
    if (n.children.isEmpty) {
      final tip = b.vertex(n.p + (n.p - par.p).normalized() * n.radius * 2,
          (n.p - par.p).normalized(), tint(n.p), SurfaceMark.bark);
      final r = rings[i]!;
      for (var k = 0; k < r.length; k++) {
        b.triangle(r[k], r[(k + 1) % r.length], tip);
      }
    }
  }
  // Base del tronco: tapa hacia abajo.
  final base = rings[0]!;
  final center = b.vertex(nodes[0].p, Vector3(0, -1, 0), tint(nodes[0].p), SurfaceMark.bark);
  for (var k = 0; k < base.length; k++) {
    b.triangle(center, base[(k + 1) % base.length], base[k]);
  }
  // Raíces: aletas (sección elíptica alta junto al tronco que se aplana
  // contra el piso), 6 lados, con la punta redondeada.
  for (final root in sk.roots) {
    List<int>? prev;
    for (var j = 0; j < root.length; j++) {
      final (p, w) = root[j];
      final f = j / (root.length - 1);
      final d = j + 1 < root.length
          ? (root[j + 1].$1 - p).normalized()
          : (p - root[j - 1].$1).normalized();
      final h = w * (2.6 - 2.0 * f);
      // La aleta queda siempre parada: el ancho va de costado (horizontal)
      // y el alto, perpendicular a eso y al recorrido (d × es: antihorario).
      final es = Vector3(d.z, 0, -d.x)..normalize();
      final eu = d.cross(es)..normalize();
      final cur = [
        for (var k = 0; k < 6; k++)
          () {
            final a = k * 2 * math.pi / 6;
            final o = es * (w * math.cos(a)) + eu * (h * math.sin(a));
            final nn = (es * (math.cos(a) / w) + eu * (math.sin(a) / h))..normalize();
            return b.vertex(p + o, nn, tint(p), SurfaceMark.bark);
          }(),
      ];
      if (prev != null) tube(prev, cur);
      prev = cur;
    }
    final (end, w) = root.last;
    final d = (end - root[root.length - 2].$1).normalized();
    final tip = b.vertex(end + d * w, d, tint(end), SurfaceMark.bark);
    for (var k = 0; k < 6; k++) {
      b.triangle(prev![k], prev[(k + 1) % 6], tip);
    }
  }
  return b.build();
}
