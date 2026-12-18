import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'branch_skeleton.dart';
import 'cluster_geometry.dart';
import 'leaf_atlas.dart';
import 'leaf_geometry.dart';
import 'mesh_arrays.dart';

/// Topes de triángulos del árbol entero (`scenery_v2.md` §26.4): la meta
/// del 5× (≤ 37 000 triángulos de árboles por cuadro en el bosque denso;
/// las hojas sueltas y las ramitas del LOD0 tienen tope aparte). El LOD1
/// va a 220 (antes 120) por §3.13 de `vegetacion_matematica.md`: ~40
/// matas más chicas y ramas, para que el paso desde el LOD0 no se note.
const treeBudget = (lod0: 600, lod1: 220);

/// Las partes de la malla, en orden, como rangos de índices (de a 3 por
/// triángulo): la tala separa tocón, tronco caído y trozos sin regenerar
/// nada (§26.4).
class TreePart {
  const TreePart(this.name, this.start, this.end);
  final String name;

  /// Rango [start, end) en `indices`.
  final int start, end;
  int get triangles => (end - start) ~/ 3;
}

/// Un nivel de detalle del árbol: la malla y sus partes.
class TreeLod {
  TreeLod(this.mesh, this.parts,
      {this.twins = 0, this.leafFaces = 0, this.twigFaces = 0});
  final MeshArrays mesh;
  final List<TreePart> parts;

  /// Triángulos «cara de atrás» de los planos (mismos vértices, giro al
  /// revés; van al final de la copa). No cuentan en el tope.
  final int twins;

  /// Caras de las hojas sueltas (§3.9 de `vegetacion_matematica.md`, con
  /// sus caras de atrás). Tienen tope propio ([maxSingleLeaves]): las
  /// manda el sobredibujo, no el triángulo.
  final int leafFaces;

  /// Caras de las ramitas (§3.12): tope propio ([maxTwigFaces]).
  final int twigFaces;

  /// Caras de verdad: lo que cuenta en el tope del nivel.
  int get faces => mesh.triangleCount - twins - leafFaces - twigFaces;
  TreePart part(String name) => parts.firstWhere((p) => p.name == name);
}

/// El árbol de hoja matemático (§26.4).
class TreeMesh {
  TreeMesh(this.lod0, this.lod1, this.skeleton, this.crownCenter, this.crownRadii);
  final TreeLod lod0, lod1;
  final Skeleton skeleton;
  final Vector3 crownCenter, crownRadii;
}

/// Arma el árbol de hoja de la [seed] (§26.4):
///
/// 1. El esqueleto de §26.3.
/// 2. **La copa es una sola malla.** En cada punta del esqueleto crece un
///    racimo de hojas candidatas (la forma de crecer, §26.2), y la prueba
///    de visibilidad se hace con el árbol entero: una hoja tapada por las
///    de otros racimos no se dibuja. Se quedan las más expuestas y
///    repartidas hasta el tope.
/// 3. **La madera se poda por grosor:** lo que tapa la copa no se dibuja;
///    el radio de corte sube hasta entrar en el tope. Lados según el
///    grosor (6 / 4 / 3).
/// 4. Luz de copa: normal mezclada con la de la envolvente y oscuro por
///    dentro y abajo (AO por profundidad).
/// 5. Orden de la malla: tocón, tronco, ramas, raíces, copa.
TreeMesh buildTree(int seed,
    {SkeletonParams? params, Vector3? leafColor, int? lod0Budget}) {
  final s = params ?? SkeletonParams.oak;
  final sk = growSkeleton(s, seed);
  final rng = math.Random(seed * 7919 + 13);
  final green = leafColor ?? Vector3(0.27, 0.55, 0.2);
  final center = s.crownCenter, radii = s.crownRadii;

  // --- Racimos: las puntas más afuera y más repartidas ----------------
  // La copa de la referencia son ~10 matas de hojas. Cada punta del
  // esqueleto es un racimo posible; se eligen por muestreo del punto más
  // lejano (cobertura pareja) entre las de afuera de la copa: las de
  // adentro las tapan las demás (la prueba de visibilidad a nivel árbol).
  Vector3 q(Vector3 p) => Vector3((p.x - center.x) / radii.x,
      (p.y - center.y) / radii.y, (p.z - center.z) / radii.z);
  final outer = [
    for (final i in sk.tips)
      if (q(sk.nodes[i].p).length > 0.55) sk.nodes[i].p,
  ];
  if (outer.isEmpty) outer.addAll([for (final i in sk.tips) sk.nodes[i].p]);
  List<Vector3> spread(int n) {
    // Primero la más alta (la copa siempre tiene tope).
    final out = [outer.reduce((a, b) => a.y > b.y ? a : b)];
    while (out.length < n && out.length < outer.length) {
      Vector3? best;
      var bd = -1.0;
      for (final p in outer) {
        final d = out.map((o) => o.distanceTo(p)).reduce(math.min);
        if (d > bd) {
          bd = d;
          best = p;
        }
      }
      out.add(best!);
    }
    return out;
  }

  // Normal de la envolvente en p (afuera de la copa).
  Vector3 envNormal(Vector3 p) {
    final v = q(p);
    final n = Vector3(v.x / radii.x, v.y / radii.y, v.z / radii.z);
    return n.length2 < 1e-9 ? Vector3(0, 1, 0) : n.normalized();
  }

  // Una mata: [count] hojas en roseta que miran afuera, se pisan en el
  // centro (sin hueco) y caen un poco por el borde.
  List<LeafPlacement> clump(Vector3 tip, int count, double size) {
    final n = envNormal(tip);
    final t0 = n.cross(n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0))
      ..normalize();
    final t1 = n.cross(t0);
    final turn = rng.nextDouble() * 2 * math.pi;
    // Un poco hacia el centro: las matas vecinas se pisan.
    final base = center + (tip - center) * 0.85;
    return [
      for (var k = 0; k < count; k++)
        () {
          final a = turn + k * 2 * math.pi / count + (rng.nextDouble() - 0.5) * 0.5;
          final radial = t0 * math.cos(a) + t1 * math.sin(a);
          // Inclinada hacia afuera de la copa y un poco hacia abajo.
          // Domo: bien inclinada hacia afuera (se ve también de costado).
          final axis = (radial + n * 0.75 + Vector3(0, -0.1, 0))..normalize();
          final up = (n - axis * n.dot(axis))..normalize();
          final s = size * (0.85 + 0.3 * rng.nextDouble());
          return LeafPlacement(base - axis * s * 0.35, axis, up, s);
        }(),
    ];
  }

  // Luz de copa (§26.4.4).
  (Vector3, Vector3) shade(Vector3 p, Vector3 leafN, Vector3 _) {
    final q = Vector3((p.x - center.x) / radii.x, (p.y - center.y) / radii.y,
        (p.z - center.z) / radii.z);
    final depth = q.length.clamp(0.0, 1.0);
    final env = Vector3(q.x / radii.x, q.y / radii.y, q.z / radii.z)..normalize();
    final n = (env * 0.65 + leafN * 0.35)..normalize();
    final h = ((p.y - (center.y - radii.y)) / (2 * radii.y)).clamp(0.0, 1.0);
    return (n, green * ((0.55 + 0.45 * depth) * (0.78 + 0.22 * h)));
  }

  final leaf = LeafParams.of(LeafKind.oak);
  final leaf8 = buildLeaf(leaf.detail(plain: true, samples: 3, widthScale: 1.5),
      petiole: 0, color: green, rib: const [0, 0.5, 1]);
  final leaf6 = buildLeaf(leaf.detail(plain: true, samples: 2, widthScale: 1.5),
      petiole: 0, color: green, rib: const [0, 0.5, 1]);

  TreeLod lod({
    required int budget,
    required int woodBudget,
    required MeshArrays leafMesh,
    required int perClump,
    required double size,
    required bool roots,
    required int trunkSides,
  }) {
    final b = MeshBuilder();
    final parts = <TreePart>[];
    _wood(b, sk, parts, woodBudget, roots: roots, trunkSides: trunkSides);
    final start = b.triangleCount * 3;
    final leaves = (budget - b.triangleCount) ~/ leafMesh.triangleCount;
    for (final tip in spread(leaves ~/ perClump)) {
      for (final p in clump(tip, perClump, size)) {
        appendLeaf(b, leafMesh, p, shade: shade);
      }
    }
    parts.add(TreePart('copa', start, b.triangleCount * 3));
    return TreeLod(b.build(), parts);
  }

  return TreeMesh(
    // ~10 matas de 5 hojas de 8 triángulos.
    // (Con más tope, más matas y hojas más chicas: más frondoso.)
    () {
      final budget = lod0Budget ?? treeBudget.lod0;
      final k = math.sqrt(budget / treeBudget.lod0);
      return lod(budget: budget, woodBudget: (200 * math.min(k, 1.6)).round(),
          leafMesh: leaf8, perClump: (5 * k).round(), size: 1.8 / math.sqrt(k),
          roots: true, trunkSides: 6);
    }(),
    // ~5 matas de 3 hojas de 6, más grandes (la misma silueta).
    lod(budget: treeBudget.lod1, woodBudget: 30, leafMesh: leaf6,
        perClump: 3, size: 2.8, roots: false, trunkSides: 4),
    sk,
    center,
    radii,
  );
}

/// Alto del corte de la tala (el tocón queda debajo).
const stumpHeight = 0.6;

/// Alto del anillo a ras del suelo (donde muerde el hacha, §26.4).
const groundRingHeight = 0.12;

/// Radio del tronco a la altura [y] (sobre la base): el del primer nodo
/// arriba del pie, más el ensanche de la base que se apaga en ~0,25 u
/// (el pie está enterrado a −0,25 con todo el ensanche).
double trunkRadiusAt(Skeleton sk, double y) {
  final n = sk.nodes;
  final base = n.first;
  if (base.children.isEmpty) return base.radius;
  var main = base.children.first;
  for (final c in base.children) {
    if (n[c].radius > n[main].radius) main = c;
  }
  final trunk = n[main].radius;
  final flare = base.radius - trunk;
  return trunk + flare * math.exp(-(y - base.p.y) / 0.25);
}

/// La madera podada por grosor, en partes (tocón, tronco, ramas,
/// raíces). El radio de corte sube hasta que entra en [budget]. Devuelve
/// los nodos que dibujó (lo demás lo pueden dibujar las ramitas, §3.12).
Set<int> _wood(MeshBuilder b, Skeleton sk, List<TreePart> parts, int budget,
    {required bool roots, required int trunkSides, Set<int> keep = const {}}) {
  final nodes = sk.nodes;
  // La cadena del tronco: del pie, siempre por el hijo más grueso.
  final trunk = <int>[0];
  while (nodes[trunk.last].children.isNotEmpty) {
    final n = nodes[trunk.last];
    var main = n.children.first;
    for (final c in n.children) {
      if (nodes[c].radius > nodes[main].radius) main = c;
    }
    // El tronco termina en la primera horqueta de verdad (el hijo
    // principal ya no lleva casi todo el grosor): de ahí arriba son ramas.
    if (n.children.length > 1 && nodes[main].radius < n.radius * 0.85) break;
    trunk.add(main);
  }
  final inTrunk = trunk.toSet();
  var cut = 0.05;
  for (var guard = 0; guard < 40; guard++) {
    final probe = MeshBuilder();
    _emitWood(probe, sk, trunk, inTrunk, cut, null,
        roots: roots, trunkSides: trunkSides, keep: keep);
    if (probe.triangleCount <= budget) break;
    cut *= 1.12;
  }
  return _emitWood(b, sk, trunk, inTrunk, cut, parts,
      roots: roots, trunkSides: trunkSides, keep: keep);
}

/// Color de la corteza en [p] (§3.12): castaño oscuro, más claro arriba,
/// con una variación de ±12 % por nodo (antes beige plano en el juego).
Vector3 barkTint(Vector3 p) {
  const bark = (0.27, 0.17, 0.11);
  final h = math.sin(p.x * 12.9898 + p.y * 78.233 + p.z * 37.719) * 43758.5453;
  final jitter = 1 + 0.24 * (h - h.floorToDouble() - 0.5);
  final k = (0.78 + 0.22 * (p.y / 2).clamp(0.0, 1.0)) * jitter;
  return Vector3(bark.$1 * k, bark.$2 * k, bark.$3 * k);
}

Set<int> _emitWood(MeshBuilder b, Skeleton sk, List<int> trunk, Set<int> inTrunk,
    double cut, List<TreePart>? parts,
    {required bool roots, required int trunkSides, Set<int> keep = const {}}) {
  final nodes = sk.nodes;
  Vector3 tint(Vector3 p) => barkTint(p);
  // Las ramas, de 3 lados (las tapan las hojas); solo las madre muy
  // gruesas, de 4.
  int sidesOf(int i) => inTrunk.contains(i)
      ? trunkSides
      : (nodes[i].radius > 0.16 && trunkSides > 4 ? 4 : 3);

  List<int> ring(Vector3 c, Vector3 d, double r, int sides, {double h = 0}) {
    // h > 0: sección elíptica parada (aleta de raíz) de ancho r y alto h.
    final Vector3 e1, e2;
    if (h > 0) {
      e1 = Vector3(d.z, 0, -d.x)..normalize();
      e2 = d.cross(e1)..normalize();
    } else {
      final t0 = d.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
      e1 = (t0 - d * d.dot(t0))..normalize();
      e2 = d.cross(e1)..normalize();
    }
    final rh = h > 0 ? h : r;
    return [
      for (var k = 0; k < sides; k++)
        () {
          final a = k * 2 * math.pi / sides;
          final o = e1 * (r * math.cos(a)) + e2 * (rh * math.sin(a));
          final n = (e1 * (math.cos(a) / r) + e2 * (math.sin(a) / rh))..normalize();
          return b.vertex(c + o, n, tint(c), SurfaceMark.bark);
        }(),
    ];
  }

  void tube(List<int> lo, List<int> hi) {
    final s = lo.length;
    for (var k = 0; k < s; k++) {
      final k1 = (k + 1) % s;
      b
        ..triangle(lo[k], lo[k1], hi[k])
        ..triangle(lo[k1], hi[k1], hi[k]);
    }
  }

  void cap(List<int> r, Vector3 at, Vector3 d) {
    final tip = b.vertex(at, d, tint(at), SurfaceMark.bark);
    for (var k = 0; k < r.length; k++) {
      b.triangle(r[k], r[(k + 1) % r.length], tip);
    }
  }

  Vector3 dirAt(List<Vector3> chain, int j) {
    final a = j > 0 ? chain[j] - chain[j - 1] : chain[1] - chain[0];
    final c = j + 1 < chain.length ? chain[j + 1] - chain[j] : a;
    return (a.normalized() + c.normalized())..normalize();
  }

  // Una cadena de nodos como tubo (anillos en cada nodo).
  void chainTube(List<int> chain, Vector3? from, double? fromR) {
    final pts = [?from, for (final i in chain) nodes[i].p];
    final rs = [?fromR, for (final i in chain) nodes[i].radius];
    final sides = sidesOf(chain.first);
    List<int>? prev;
    for (var j = 0; j < pts.length; j++) {
      final r = ring(pts[j], dirAt(pts, j), rs[j], sides);
      if (prev != null) tube(prev, r);
      prev = r;
    }
    final last = pts.last, d = dirAt(pts, pts.length - 1);
    cap(prev!, last + d * rs.last * 1.5, d);
  }

  void mark(String name, int start) => parts?.add(TreePart(name, start, b.triangleCount * 3));

  // El tronco como lista de puntos y radios. En el detalle (§26.4, la
  // tala) van además anillos a ras del suelo y en el corte del tocón:
  // ahí muerde el hacha y ahí se parte (sin ellos el primer anillo podía
  // quedar a 1,6 u y la V no encontraba el fuste).
  final pts = [for (final i in trunk) nodes[i].p.clone()];
  final rs = [for (final i in trunk) nodes[i].radius];
  // Anillos que van sí o sí (además de las dobladas y las puntas).
  final force = List<bool>.filled(pts.length, false, growable: true);
  if (trunkSides > 4) {
    for (final y in const [groundRingHeight, stumpHeight]) {
      var j = 1;
      while (j < pts.length && pts[j].y <= y) {
        j++;
      }
      if (j >= pts.length) continue;
      // Ya hay un nodo a menos de 0,05: va ese.
      if ((pts[j - 1].y - y).abs() < 0.05 && j > 1) {
        force[j - 1] = true;
        continue;
      }
      if ((pts[j].y - y).abs() < 0.05) {
        force[j] = true;
        continue;
      }
      final a = pts[j - 1], c = pts[j];
      final f = (y - a.y) / (c.y - a.y);
      pts.insert(j, a + (c - a) * f);
      rs.insert(j, trunkRadiusAt(sk, y));
      force.insert(j, true);
    }
  }
  // Tocón (del pie al corte) y tronco (del corte arriba): partidos en el
  // anillo más cercano al corte.
  var split = 1;
  while (split < pts.length - 1 && pts[split].y < stumpHeight - 1e-9) {
    split++;
  }
  var start = b.triangleCount * 3;
  final base = ring(nodes[0].p, Vector3(0, 1, 0), nodes[0].radius, trunkSides);
  // Tapa de abajo.
  final bc = b.vertex(nodes[0].p, Vector3(0, -1, 0), tint(nodes[0].p), SurfaceMark.bark);
  for (var k = 0; k < base.length; k++) {
    b.triangle(bc, base[(k + 1) % base.length], base[k]);
  }
  // Anillos solo donde dobla (y en el corte); el LOD1, pie-corte-punta.
  final bends = _straighten(pts);
  bool keepRing(int j) =>
      j == split || j == pts.length - 1 || force[j] || (trunkSides > 4 && bends[j]);
  var prev = base;
  for (var j = 1; j <= split; j++) {
    if (!keepRing(j)) continue;
    final r = ring(pts[j], dirAt(pts, j), rs[j], trunkSides);
    tube(prev, r);
    prev = r;
  }
  mark('tocon', start);
  start = b.triangleCount * 3;
  for (var j = split + 1; j < pts.length; j++) {
    if (!keepRing(j)) continue;
    final r = ring(pts[j], dirAt(pts, j), rs[j], trunkSides);
    tube(prev, r);
    prev = r;
  }
  cap(prev, pts.last + dirAt(pts, pts.length - 1) * rs.last,
      dirAt(pts, pts.length - 1));
  mark('tronco', start);

  // Ramas: cada nodo guardado (radio ≥ cut) que nace de otro arma una
  // cadena por su hijo más grueso.
  start = b.triangleCount * 3;
  final done = <int>{...inTrunk};
  for (var i = 0; i < nodes.length; i++) {
    for (final c in nodes[i].children) {
      if (done.contains(c) || (nodes[c].radius < cut && !keep.contains(c))) continue;
      final chain = <int>[c];
      done.add(c);
      while (true) {
        final n = nodes[chain.last];
        int? next;
        for (final k in n.children) {
          if (done.contains(k) || (nodes[k].radius < cut && !keep.contains(k))) continue;
          if (next == null || nodes[k].radius > nodes[next].radius) next = k;
        }
        if (next == null) break;
        // Tramos casi rectos: se salta el anillo (menos triángulos).
        chain.add(next);
        done.add(next);
      }
      final simple = _straighten([for (final k in chain) nodes[k].p]);
      chainTube([for (var j = 0; j < chain.length; j++) if (simple[j]) chain[j]],
          nodes[i].p, nodes[c].radius);
    }
  }
  mark('ramas', start);

  start = b.triangleCount * 3;
  if (roots) {
    // 3 aletas de 4 lados, 3 anillos cada una.
    final rs = sk.roots;
    for (var k = 0; k < rs.length && k < 3; k++) {
      final root = rs[k * rs.length ~/ 3];
      final sel = [root[0], root[root.length ~/ 2], root.last];
      List<int>? p;
      for (var j = 0; j < sel.length; j++) {
        final (pt, w) = sel[j];
        final d = j + 1 < sel.length ? (sel[j + 1].$1 - pt).normalized() : (pt - sel[j - 1].$1).normalized();
        final r = ring(pt, d, w, 4, h: w * (2.6 - 2.0 * j / (sel.length - 1)));
        if (p != null) tube(p, r);
        p = r;
      }
      final (end, w) = sel.last;
      cap(p!, end + (end - sel[1].$1).normalized() * w, (end - sel[1].$1).normalized());
    }
  }
  mark('raices', start);
  return done;
}

/// Un prisma de 3 lados por los puntos [pts] con radios [rs], con la
/// punta en cono (las ramitas, §3.12).
void _prism(MeshBuilder b, List<Vector3> pts, List<double> rs) {
  List<int>? prev;
  Vector3 dirAt(int j) {
    final a = j > 0 ? pts[j] - pts[j - 1] : pts[1] - pts[0];
    final c = j + 1 < pts.length ? pts[j + 1] - pts[j] : a;
    return (a.normalized() + c.normalized())..normalize();
  }

  for (var j = 0; j < pts.length; j++) {
    final d = dirAt(j);
    final t0 = d.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1);
    final e1 = (t0 - d * d.dot(t0))..normalize();
    final e2 = d.cross(e1)..normalize();
    final c = barkTint(pts[j]);
    final ring = [
      for (var k = 0; k < 3; k++)
        () {
          final a = k * 2 * math.pi / 3;
          final o = e1 * math.cos(a) + e2 * math.sin(a);
          return b.vertex(pts[j] + o * rs[j], o, c, SurfaceMark.bark);
        }(),
    ];
    if (prev != null) {
      for (var k = 0; k < 3; k++) {
        final k1 = (k + 1) % 3;
        b
          ..triangle(prev[k], prev[k1], ring[k])
          ..triangle(prev[k1], ring[k1], ring[k]);
      }
    }
    prev = ring;
  }
  final d = dirAt(pts.length - 1);
  final tip = b.vertex(pts.last + d * (rs.last * 2), d, barkTint(pts.last), SurfaceMark.bark);
  for (var k = 0; k < 3; k++) {
    b.triangle(prev![k], prev[(k + 1) % 3], tip);
  }
}

/// Radio de una ramita: el del esqueleto un poco más fino (§3.12).
const twigRadiusScale = 0.75;

/// Las ramitas del esqueleto que la poda no dibujó (§3.12): cadenas por
/// el hijo más grueso, anillos solo donde dobla. Se cortan en el borde de
/// la copa ([center], [radii]): afuera no hay hojas y quedaban palos
/// pelados asomando.
void _skeletonTwigs(MeshBuilder b, Skeleton sk, Set<int> drawn, Vector3 center,
    Vector3 radii, List<Vector3> foliage) {
  final nodes = sk.nodes;
  // Solo las que llevan follaje (§3.12): un nodo hace falta si tiene una
  // hoja o una mata a ≤ 0,5 u, o si lleva a otro que hace falta. Así se
  // recortan las puntas peladas sin dejar ramitas sueltas.
  final need = List<bool>.filled(nodes.length, false);
  for (var i = nodes.length - 1; i >= 0; i--) {
    var near = false;
    for (final f in foliage) {
      if (f.distanceToSquared(nodes[i].p) < 0.25) {
        near = true;
        break;
      }
    }
    need[i] = near || nodes[i].children.any((c) => need[c]);
  }
  bool inside(int i) {
    final p = nodes[i].p;
    final ex = (p.x - center.x) / radii.x, ey = (p.y - center.y) / radii.y,
        ez = (p.z - center.z) / radii.z;
    return ex * ex + ey * ey + ez * ez <= 0.85; // (0,92 del radio)
  }

  final done = {...drawn};
  for (var i = 0; i < nodes.length; i++) {
    if (!done.contains(i)) continue;
    for (final c in nodes[i].children) {
      if (done.contains(c) || !inside(c) || !need[c]) continue;
      final chain = <int>[c];
      done.add(c);
      while (true) {
        int? next;
        for (final k in nodes[chain.last].children) {
          if (done.contains(k) || !inside(k) || !need[k]) continue;
          if (next == null || nodes[k].radius > nodes[next].radius) next = k;
        }
        if (next == null) break;
        chain.add(next);
        done.add(next);
      }
      final pts = [nodes[i].p, for (final k in chain) nodes[k].p];
      final rs = [nodes[c].radius, for (final k in chain) nodes[k].radius];
      final keep = _straighten(pts);
      _prism(b, [for (var j = 0; j < pts.length; j++) if (keep[j]) pts[j]],
          [for (var j = 0; j < pts.length; j++) if (keep[j]) rs[j] * twigRadiusScale]);
    }
  }
}

/// El punto del esqueleto (fuera de lo grueso) más cercano a [p].
Vector3 _nearestTwigPoint(Skeleton sk, Vector3 p) {
  final nodes = sk.nodes;
  var best = nodes.last.p;
  var bd = double.infinity;
  for (var i = 1; i < nodes.length; i++) {
    final par = nodes[i].parent;
    if (par < 0 || nodes[i].radius > 0.13) continue;
    final a = nodes[par].p, z = nodes[i].p;
    final s = z - a;
    final f = s.length2 < 1e-12 ? 0.0 : ((p - a).dot(s) / s.length2).clamp(0.0, 1.0);
    final q = a + s * f;
    final d = q.distanceTo(p);
    if (d < bd) {
      bd = d;
      best = q;
    }
  }
  return best;
}

/// Qué puntos de una cadena se quedan: los extremos y donde dobla > 15°.
List<bool> _straighten(List<Vector3> p) {
  final keep = List<bool>.filled(p.length, true);
  var last = 0;
  for (var j = 1; j < p.length - 1; j++) {
    final a = (p[j] - p[last]).normalized(), c = (p[j + 1] - p[j]).normalized();
    if (a.dot(c) > math.cos(22 * math.pi / 180)) {
      keep[j] = false;
    } else {
      last = j;
    }
  }
  return keep;
}

/// El árbol de hoja con la copa en **planos de matas** (§26.5): cada
/// plano es el octógono que abraza una mata del [atlas] (6 triángulos).
///
/// La copa va en **masas separadas** (5–8, como la referencia): cada rama
/// madre del esqueleto lleva la suya, alrededor de sus puntas, y entre
/// masa y masa quedan huecos por donde se ven las ramas. Los planos se
/// reparten por la mitad de afuera de cada masa (Fibonacci), mirando
/// afuera de ella con tope de cielo. Color por altura (arriba lima, abajo
/// y adentro verde azulado oscuro) con un tinte propio por masa.
/// Alpha-test, sin mezcla; dos caras y fundido por ángulo en el shader
/// (§26.5: un plano de canto se desvanece).
TreeMesh buildCardTree(int seed, ClumpAtlas atlas,
    {SkeletonParams? params, int planes0 = 54, int planes1 = 38,
    // Matas que miran a la cámara (§3.10 de vegetacion_matematica.md):
    // siempre de frente pintan su área entera, así que van más chicas y
    // con tope (1,45 → 1,0, 2,6 → 1,8, hasta 70 en el LOD0): la misma
    // silueta que los planos fijos con ~18 % menos fragmentos.
    // LOD1 (§3.13 de vegetacion_matematica.md): 38 matas de 1,3 (antes 20
    // de 1,8), ramas (madera 60, antes 30) y 14 % más claro, para que el
    // paso desde el LOD0 no se note; los mismos fragmentos.
    double size0 = 1.0, double size1 = 1.3, int singleLeaves = maxSingleLeaves,
    double backing = backingShare, double leavesPerClump = leavesPerClumpDefault,
    double fillSpacing = 0.45, int maxClumps0 = 70, int wood1 = 60,
    double tint1 = 1.14, int? budget1}) {
  final s = params ?? SkeletonParams.oakCards;
  final sk = growSkeleton(s, seed);
  final nodes = sk.nodes;
  final center = s.crownCenter, radii = s.crownRadii;
  final masses = crownMasses(sk);
  // Cada rama madre se dibuja hasta entrar en su masa (se la ve llegar),
  // aunque sea más fina que el corte de la poda.
  final reach = <int>{};
  for (final m in masses) {
    var i = m.branch;
    final path = <int>[];
    var j = i;
    while (j >= 0) {
      path.add(j);
      j = nodes[j].parent;
    }
    reach.addAll(path);
    while (nodes[i].children.isNotEmpty && nodes[i].p.distanceTo(m.center) > m.radius) {
      var next = nodes[i].children.first;
      for (final c in nodes[i].children) {
        if (nodes[c].p.distanceTo(m.center) < nodes[next].p.distanceTo(m.center)) next = c;
      }
      i = next;
      reach.add(i);
    }
  }

  int budgetOf(int planes) =>
      planes == planes0 ? treeBudget.lod0 : budget1 ?? treeBudget.lod1;

  TreeLod lod(int planes, double size, int woodBudget,
      {required bool roots, required int trunkSides, required int salt,
      int leaves = 0}) {
    final rng = math.Random(seed * 7919 + salt);
    final b = MeshBuilder();
    final parts = <TreePart>[];
    final drawn = _wood(b, sk, parts, woodBudget,
        roots: roots, trunkSides: trunkSides, keep: planes == planes0 ? reach : const {});
    final start = b.triangleCount * 3;
    // Tope de matas: el de triángulos y, en el LOD0, el del sobredibujo
    // (§4 de vegetacion_matematica.md).
    final room = math.min((budgetOf(planes) - b.triangleCount) ~/ (outlineSides - 2),
        planes == planes0 ? maxClumps0 : 1 << 30);
    // Se guardan unas matas para tapar los huecos vistos de costado.
    final fillers = room >= 30 ? 6 : 3;
    // Cada plano: dónde, hacia dónde mira, ancho, tinte y cuánto da afuera.
    // Cada plano: dónde, hacia dónde mira, ancho, tinte, cuánto da afuera,
    // y el centro y radio de la masa a la que pertenece (su envolvente:
    // de ahí sale la normal de cada vértice).
    final anchors = <(Vector3, Vector3, double, Vector3, double, Vector3, double)>[];
    final faces = <(int, int, int)>[];
    Vector3 tintOf() => Vector3(1 + (rng.nextDouble() - 0.5) * 0.16,
        1 + (rng.nextDouble() - 0.5) * 0.12, 1 + (rng.nextDouble() - 0.5) * 0.16);

    // 1) Masas: planos por masa según su radio² (al menos 3).
    final weights = [for (final m in masses) m.radius * m.radius];
    final total = weights.reduce((a, b) => a + b);
    final counts = [
      for (final w in weights) math.max(3, (planes * w / total).round()),
    ];
    while (counts.fold(0, (a, c) => a + c) > room - fillers) {
      var big = 0;
      for (var k = 1; k < counts.length; k++) {
        if (counts[k] > counts[big]) big = k;
      }
      if (counts[big] <= 2) break;
      counts[big]--;
    }
    for (var mi = 0; mi < masses.length; mi++) {
      final m = masses[mi];
      final tint = tintOf();
      final dirs = [
        for (final d in fibonacciSphere(counts[mi] * 3))
          if (d.dot(m.out) > -0.2) d,
      ]..sort((a, c) => c.dot(m.out).compareTo(a.dot(m.out)));
      final turn = Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
      for (final d0 in dirs.take(counts[mi])) {
        final d = (turn * d0)..normalize();
        anchors.add((m.center + d * (m.radius * 0.7), d, size, tint,
            (d.dot(m.out) * 0.5 + 0.5).clamp(0.0, 1.0), m.center, m.radius));
      }
    }

    // 2) Hojas a lo largo de las ramas y masas chicas en el borde: puntos
    // cada 0,5 u por todas las ramas de la copa (y las puntas), sobre todo
    // en su mitad de afuera. Se llenan primero los huecos más grandes
    // (el punto más lejano de todo plano ya puesto) hasta el tope: así
    // ninguna rama queda pelada y la silueta se abre irregular abajo.
    final pool = <Vector3>[];
    for (var i = 1; i < nodes.length; i++) {
      final a0 = nodes[nodes[i].parent].p, a1 = nodes[i].p;
      if (a1.y < s.crownBottom * 0.8) continue;
      final steps = math.max(1, (a0.distanceTo(a1) / 0.5).ceil());
      for (var k = 1; k <= steps; k++) {
        final p = a0 + (a1 - a0) * (k / steps);
        if (math.sqrt(p.x * p.x + p.z * p.z) < 0.7) continue; // pegado al tronco
        // Nada afuera de la copa: una rama que asoma por arriba llevaba
        // matas en fila (una tira diagonal arriba de la copa, 2026-12-15).
        final ex = (p.x - center.x) / radii.x, ey = (p.y - center.y) / radii.y,
            ez = (p.z - center.z) / radii.z;
        if (ex * ex + ey * ey + ez * ez > 1.0) continue;
        pool.add(p);
      }
    }
    final placed = [for (final a in anchors) a.$1];
    final small = size * 0.78;
    final dist = [
      for (final p in pool)
        placed.isEmpty ? 1e9 : placed.map((q) => q.distanceTo(p)).reduce(math.min),
    ];
    final smallTint = tintOf();
    while (anchors.length < room - fillers && pool.isNotEmpty) {
      var best = 0;
      for (var k = 1; k < pool.length; k++) {
        if (dist[k] > dist[best]) best = k;
      }
      if (dist[best] < small * fillSpacing) break; // ya está tupido
      final p = pool[best];
      final radial = Vector3(p.x, 0, p.z)..normalize();
      final d = (radial + Vector3(0, 0.35, 0) +
              Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5, rng.nextDouble() - 0.5) * 0.25)
        ..normalize();
      // Un poco afuera de la rama: la mata la tapa sin esconderla del todo.
      anchors.add((p + d * 0.2, d, small, smallTint, 0.8, p - d * (small * 0.5), small * 0.7));
      for (var k = 0; k < pool.length; k++) {
        dist[k] = math.min(dist[k], pool[k].distanceTo(p));
      }
    }

    // 3) Huecos vistos de 4 lados (§26.5): en cada azimut se proyectan
    // las matas (discos de 0,42 de su ancho) a una grilla de la silueta de
    // la copa; el hueco interior más grande de los 4 se tapa con una mata
    // que mira a ese lado. Así la copa se ve llena de frente y de costado,
    // no solo «en 3D».
    for (var f = 0; f < fillers && anchors.length < room; f++) {
      var bestGap = 0.0;
      Vector3? bestAt, bestView;
      for (var az = 0; az < 4; az++) {
        final a = az * math.pi / 2 + seed * 0.37;
        final view = Vector3(math.cos(a), 0, math.sin(a)); // hacia la cámara
        final right = Vector3(-view.z, 0, view.x);
        const g = 24;
        final rx = radii.x * 1.1, ry = radii.y * 1.1;
        final cover = List<bool>.filled(g * g, false);
        for (final (at, _, w, _, _, _, _) in anchors) {
          final u = (at - center).dot(right), v = at.y - center.y;
          final r = w * 0.42;
          for (var j = 0; j < g; j++) {
            for (var i = 0; i < g; i++) {
              final cu = (i + 0.5) / g * 2 * rx - rx, cv = (j + 0.5) / g * 2 * ry - ry;
              if ((cu - u) * (cu - u) + (cv - v) * (cv - v) < r * r) cover[j * g + i] = true;
            }
          }
        }
        for (var j = 0; j < g; j++) {
          for (var i = 0; i < g; i++) {
            final cu = (i + 0.5) / g * 2 * rx - rx, cv = (j + 0.5) / g * 2 * ry - ry;
            // Solo adentro de la silueta de la copa (elipse al 80 %).
            if ((cu / radii.x) * (cu / radii.x) + (cv / radii.y) * (cv / radii.y) > 0.64) continue;
            if (cover[j * g + i]) continue;
            var gap = double.infinity;
            for (var k = 0; k < g * g; k++) {
              if (!cover[k]) continue;
              final du = ((k % g) + 0.5) / g * 2 * rx - rx - cu;
              final dv = ((k ~/ g) + 0.5) / g * 2 * ry - ry - cv;
              gap = math.min(gap, du * du + dv * dv);
            }
            if (gap > bestGap) {
              bestGap = gap;
              bestView = view;
              bestAt = center + right * cu + Vector3(0, cv, 0) + view * (radii.x * 0.35);
            }
          }
        }
      }
      if (bestAt == null || math.sqrt(bestGap) < size * 0.15) break;
      anchors.add((bestAt, bestView!, size, tintOf(), 0.6,
          bestAt - bestView * (size * 0.6), size * 0.8));
    }

    final withLeaves = leaves > 0;
    for (final (at, _, size0, tint, outward, hub, hubR) in anchors) {
      // Con hojas sueltas, una parte de las matas queda de fondo (no se
      // funde de cerca, §3.9).
      final mark = withLeaves && rng.nextDouble() < backing
          ? SurfaceMark.cardBacking
          : SurfaceMark.cardLeaves;
      // La mata mira a la cámara (§3.10 de vegetacion_matematica.md): ya
      // no tiene normal de plano; lleva un giro propio chico en pantalla.
      final roll = (rng.nextDouble() * 2 - 1) * billboardRollMax;
      final w = size0 * (0.85 + 0.3 * rng.nextDouble());
      final variant = rng.nextInt(atlas.variants);
      // Color: alto → lima; abajo y adentro → verde azulado oscuro.
      final h = ((at.y - (center.y - radii.y)) / (2 * radii.y)).clamp(0.0, 1.0);
      // El lima de la cara al sol lo pone el shader (§26.5); aquí solo
      // algo por altura y lo de afuera de la masa.
      final warm = (0.25 * h + 0.45 * outward).clamp(0.0, 1.0);
      // Sin subir el azul abajo: en el juego LeafTone ya enfría la sombra
      // y se iba a turquesa (2026-12-15).
      final low = Vector3(0.74, 0.88, 0.7) * 0.82, high = Vector3(1.12, 1.1, 0.78);
      final c = (low + (high - low) * warm)
        ..multiply(tint)
        ..scale(0.8 + 0.2 * outward);
      // Normal de la envolvente en el centro de la mata (§26.5, el dueño:
      // «se ven súper planos»): la de la masa (esfera alrededor de su
      // centro) mezclada con la de la copa. El vértice le suma el abombado
      // hacia cada esquina (§3.10).
      final pm = (at - hub)..scale(1 / hubR);
      final pc = Vector3((at.x - center.x) / (radii.x * radii.x),
          (at.y - center.y) / (radii.y * radii.y), (at.z - center.z) / (radii.z * radii.z));
      final env = (pm.normalized() * 0.65 +
              (pc.length2 > 1e-9 ? pc.normalized() : pm.normalized()) * 0.35)
        ..normalize();
      // Oclusión por hondura: adentro de la copa y abajo de cada masa,
      // más oscuro.
      final e = math.sqrt(((at.x - center.x) / radii.x) * ((at.x - center.x) / radii.x) +
          ((at.y - center.y) / radii.y) * ((at.y - center.y) / radii.y) +
          ((at.z - center.z) / radii.z) * ((at.z - center.z) / radii.z));
      final s = ((e - 0.35) / 0.65).clamp(0.0, 1.0);
      final ao = (0.55 + 0.45 * s * s * (3 - 2 * s)) *
          (0.78 + 0.22 * (env.y * 0.5 + 0.5));
      final ids = [
        for (final uv in atlas.outlines[variant])
          () {
            final a = packBillboardUv(atlas.atlasUv(variant, uv), w, roll);
            // El borde de abajo de la mata, algo más oscuro.
            final k = 0.9 + 0.2 * (0.5 - uv.y);
            return b.vertex(at, env, c * (ao * k * (planes == planes0 ? 1 : tint1)), mark,
                u: a.x, v: a.y);
          }(),
      ];
      for (var j = 1; j + 1 < ids.length; j++) {
        b.triangle(ids[0], ids[j], ids[j + 1]);
        faces.add((ids[0], ids[j + 1], ids[j]));
      }
    }
    // La cara de atrás: los mismos vértices con el giro al revés (el
    // material recorta las caras de atrás). No cuenta en el tope: la GPU
    // la descarta al armar el triángulo si mira para el otro lado y los
    // vértices ya están transformados.
    for (final (i0, i1, i2) in faces) {
      b.triangle(i0, i1, i2);
    }
    parts.add(TreePart('copa', start, b.triangleCount * 3));
    // Ramitas (§3.12, solo el LOD0): las del esqueleto que la poda no
    // dibujó y una por mata, desde el esqueleto hasta pasar su centro.
    // Fuera del tope de matas.
    final twigs = <(Vector3, Vector3, double, double)>[];
    final stems = <(Vector3, Vector3)>[];
    var twigFaces = 0;
    if (planes == planes0) {
      for (final (at, _, w, _, _, _, _) in anchors) {
        final from = _nearestTwigPoint(sk, at);
        final toAt = at - from;
        final dir = toAt.length2 > 1e-6 ? toAt.normalized() : Vector3(0, 1, 0);
        final tip = at + dir * (w * 0.2);
        final total = tip.distanceTo(from);
        // Un solo tramo (9 triángulos); si la mata ya está sobre una
        // ramita del esqueleto, no hace falta.
        if (at.distanceTo(from) > 0.3) stems.add((from, tip));
        // Las hojas de la mata van en el último tramo de su ramita.
        final leafLen = math.min(w * 0.7, total);
        twigs.add((tip - dir * leafLen, dir, w, leafLen));
      }
    }
    // Las hojas primero (aparte): las ramitas se dibujan solo donde llevan
    // follaje (§3.12, las puntas peladas del borde).
    final lb = MeshBuilder();
    final foliage = [for (final a in anchors) a.$1];
    if (leaves > 0) {
      foliage.addAll(_singleLeaves(lb, sk, masses, atlas, rng, center, radii,
          leaves, twigs, leavesPerClump));
    }
    if (planes == planes0) {
      final ts = b.triangleCount * 3;
      _skeletonTwigs(b, sk, drawn, center, radii, foliage);
      for (final (from, tip) in stems) {
        _prism(b, [from, tip], [0.028, 0.014]);
      }
      parts.add(TreePart('ramitas', ts, b.triangleCount * 3));
      twigFaces = b.triangleCount - ts ~/ 3;
    }
    var leafFaces = 0;
    if (leaves > 0) {
      final ls = b.triangleCount * 3;
      b.append(lb.build());
      parts.add(TreePart('hojas', ls, b.triangleCount * 3));
      leafFaces = b.triangleCount - ls ~/ 3;
    }
    return TreeLod(b.build(), parts,
        twins: faces.length, leafFaces: leafFaces, twigFaces: twigFaces);
  }

  assert(nodes.isNotEmpty);
  return TreeMesh(
    lod(planes0, size0, 170, roots: true, trunkSides: 6, salt: 1,
        leaves: atlas.leafVariants > 0 ? singleLeaves : 0),
    lod(planes1, size1, wood1, roots: false, trunkSides: 4, salt: 2),
    sk,
    center,
    radii,
  );
}

/// Tope de hojas sueltas por árbol (§3.9 y §3.13): desde que de cerca se
/// suman encima de las matas, 400 (antes 600). Se ven igual y cuestan
/// menos a 6 u.
const maxSingleLeaves = 400;

/// Tope de caras de las ramitas por árbol (§3.12): medido ~1 200.
const maxTwigFaces = 1400;

/// Parte de las matas que queda de fondo detrás de las hojas sueltas.
const backingShare = 0.3;

/// Hojas por ramita de una mata de 1,0.
const leavesPerClumpDefault = 8.0;

/// Hojas sueltas del LOD0 (`vegetacion_matematica.md` §3.9): un quad por
/// hoja con una hoja del atlas, nacida en su ramita (el último 1,2 u de
/// cada rama terminal, una cada 0,14 u, girando de a 137,5°). Fijas en el
/// mundo: el pecíolo sale a ~50° y la lámina se abre hacia afuera de la
/// masa y hacia arriba, con caída y giro al azar. Sin las de adentro de su
/// masa ni de otra. Luz «lush»: 45 % la normal de la hoja, 55 % la de la
/// envolvente de su masa.
List<Vector3> _singleLeaves(MeshBuilder b, Skeleton sk, List<CrownMass> masses,
    ClumpAtlas atlas, math.Random rng, Vector3 center, Vector3 radii, int most,
    List<(Vector3, Vector3, double, double)> twigs, double perClump) {
  final nodes = sk.nodes;
  final up = Vector3(0, 1, 0);
  final faces = <(int, int, int)>[];
  CrownMass massOf(Vector3 p) {
    var best = masses.first;
    var bd = double.infinity;
    for (final m in masses) {
      final d = p.distanceTo(m.center) / m.radius;
      if (d < bd) {
        bd = d;
        best = m;
      }
    }
    return best;
  }

  // Cada punto candidato: dónde, hacia dónde va la ramita y su número
  // (para el ángulo áureo).
  final spots = <(Vector3, Vector3, int)>[];
  for (final tip in sk.tips) {
    var i = tip;
    var walked = 0.0, next = 0.0, k = 0;
    // En grupos hacia la punta (§3.12): el último 0,9 u, una cada 0,11.
    while (nodes[i].parent >= 0 && walked < 0.9) {
      final a = nodes[nodes[i].parent].p, z = nodes[i].p;
      final seg = z - a;
      final len = seg.length;
      if (len < 1e-6) break;
      final dir = seg / len;
      while (next <= walked + len && walked + len - next >= 0) {
        final p = z - dir * (next - walked);
        spots.add((p, dir, k++));
        next += 0.11;
        if (next > 0.9) break;
      }
      walked += len;
      i = nodes[i].parent;
    }
  }
  // La ramita de cada mata (§3.12): la que sale del esqueleto y pasa por
  // el centro de la mata; sus hojas van en su último tramo ([len]), giran
  // de a 137,5° y quedan a ≤ 0,2 del eje. Cuántas, por el área de la mata
  // (contra una de 1,0).
  for (final (base, dir, w, len) in twigs) {
    final count = math.max(3, (perClump * w * w).round());
    final p1 = dir.cross(dir.y.abs() < 0.9 ? up : Vector3(1, 0, 0))..normalize();
    final p2 = dir.cross(p1);
    for (var j = 0; j < count; j++) {
      final f = (j + 0.5) / count;
      final phi = j * goldenAngle;
      final r = math.min(0.2, w * 0.2) * math.sqrt(f);
      final p = base + dir * (len * f) + (p1 * math.cos(phi) + p2 * math.sin(phi)) * r;
      // Contadas desde la punta, como las del esqueleto.
      spots.add((p, dir, count - 1 - j));
    }
  }
  // Primero las puntas de todas las ramitas (§3.12): con el tope de hojas
  // al azar quedaban ramitas peladas hasta la punta. Por número desde la
  // punta y, en cada número, al azar.
  final placed = <Vector3>[];
  spots.shuffle(rng);
  final byK = <int, List<(Vector3, Vector3, int)>>{};
  for (final s in spots) {
    byK.putIfAbsent(s.$3, () => []).add(s);
  }
  spots
    ..clear()
    ..addAll([for (final k in byK.keys.toList()..sort()) ...byK[k]!]);
  var made = 0;
  for (final (p, dir, k) in spots) {
    if (made >= most) break;
    final m = massOf(p);
    final rel = p.distanceTo(m.center) / m.radius;
    if (rel < 0.55) continue; // adentro de su masa: no se ve
    var hidden = false;
    for (final o in masses) {
      if (!identical(o, m) && p.distanceTo(o.center) < 0.65 * o.radius) hidden = true;
    }
    if (hidden) continue;
    // Pecíolo: a ~50° de la ramita, girando por el ángulo áureo.
    final p1 = dir.cross(dir.y.abs() < 0.9 ? up : Vector3(1, 0, 0))..normalize();
    final p2 = dir.cross(p1);
    final phi = k * goldenAngle + rng.nextDouble() * 0.4;
    final side = p1 * math.cos(phi) + p2 * math.sin(phi);
    final petiole = (dir * math.cos(0.87) + side * math.sin(0.87))..normalize();
    final outward = (p - m.center)..normalize();
    // Lámina: sale del pecíolo y se abre hacia afuera y hacia la luz, con
    // caída al azar.
    final axis = (petiole * 0.5 + outward * 0.5 + up * 0.3)
      ..y -= (rng.nextDouble() - 0.3) * 0.5
      ..normalize();
    final roll = (rng.nextDouble() - 0.5) * 0.9;
    final want = (up * 0.6 + outward * 0.4)..normalize();
    var top = want - axis * want.dot(axis);
    if (top.length2 < 1e-6) top = axis.cross(p1);
    top.normalize();
    final across = axis.cross(top)..normalize();
    final nTop = (top * math.cos(roll) + across * math.sin(roll))..normalize();
    final widthDir = axis.cross(nTop)..normalize();
    final length = 0.40 + 0.12 * rng.nextDouble();
    final w = length * 1.15; // la casilla, con el pecíolo y el margen
    final mid = p + petiole * 0.02 + axis * (w * 0.47);
    // Sin hojas sueltas flotando (el giro de 12 u, 2026-12-15): la
    // lámina queda dentro de la copa (elipsoide al 105 %) y cerca de su
    // masa (≤ 1,3 radios). Las de las puntas que asoman arriba de la copa
    // se veían sueltas en el aire.
    final ex = (mid.x - center.x) / radii.x, ey = (mid.y - center.y) / radii.y,
        ez = (mid.z - center.z) / radii.z;
    if (ex * ex + ey * ey + ez * ez > 1.1 || mid.distanceTo(m.center) > 1.3 * m.radius) {
      continue;
    }
    final tile = atlas.leafTile(rng.nextInt(atlas.leafVariants));
    // Luz: 45 % la hoja, 55 % la envolvente de su masa (y la copa).
    final pc = Vector3((p.x - center.x) / (radii.x * radii.x),
        (p.y - center.y) / (radii.y * radii.y), (p.z - center.z) / (radii.z * radii.z));
    final env = (outward * 0.65 + (pc.length2 > 1e-9 ? pc.normalized() : outward) * 0.35)
      ..normalize();
    final n = (nTop * 0.45 + env * 0.55)..normalize();
    final e = math.sqrt(((p.x - center.x) / radii.x) * ((p.x - center.x) / radii.x) +
        ((p.y - center.y) / radii.y) * ((p.y - center.y) / radii.y) +
        ((p.z - center.z) / radii.z) * ((p.z - center.z) / radii.z));
    final s = ((e - 0.35) / 0.65).clamp(0.0, 1.0);
    final ao = (0.55 + 0.45 * s * s * (3 - 2 * s)) * (0.78 + 0.22 * (env.y * 0.5 + 0.5));
    final h = ((p.y - (center.y - radii.y)) / (2 * radii.y)).clamp(0.0, 1.0);
    final warm = (0.25 * h + 0.45 * (outward.dot(m.out) * 0.5 + 0.5)).clamp(0.0, 1.0);
    final low = Vector3(0.74, 0.88, 0.7) * 0.82, high = Vector3(1.12, 1.1, 0.78);
    final c = (low + (high - low) * warm)..scale(ao);
    final ids = [
      for (final uv in atlas.outlines[tile])
        () {
          final q = mid + axis * ((uv.x - 0.5) * w) + widthDir * ((uv.y - 0.5) * w);
          final a = packCardUv(atlas.atlasUv(tile, uv), nTop);
          return b.vertex(q, n, c, SurfaceMark.singleLeaf, u: a.x, v: a.y);
        }(),
    ];
    for (var j = 1; j + 1 < ids.length; j++) {
      b.triangle(ids[0], ids[j], ids[j + 1]);
      faces.add((ids[0], ids[j + 1], ids[j]));
    }
    made++;
    placed.add(p);
  }
  for (final (i0, i1, i2) in faces) {
    b.triangle(i0, i1, i2);
  }
  return placed;
}

/// Una masa de la copa: la rama madre que la lleva, sus puntas, el
/// centro, el radio y hacia dónde mira (afuera del tronco y algo arriba).
class CrownMass {
  CrownMass(this.branch, this.tips, this.center, this.radius, this.out);
  final int branch;
  final List<int> tips;
  final Vector3 center;
  final double radius;
  final Vector3 out;
}

/// Las masas de la copa (§26.5): se parte el esqueleto desde el pie,
/// siempre por el grupo con más puntas, hasta tener 5–8 ramas madre; los
/// grupos de menos de 3 puntas se suman a la masa más cercana.
List<CrownMass> crownMasses(Skeleton sk, {int target = 7, int most = 8}) {
  final nodes = sk.nodes;
  final tipsUnder = List<int>.filled(nodes.length, 0);
  for (var i = nodes.length - 1; i >= 0; i--) {
    tipsUnder[i] = nodes[i].children.isEmpty
        ? 1
        : nodes[i].children.fold(0, (a, c) => a + tipsUnder[c]);
  }
  // Baja por los tramos de un solo hijo.
  int settle(int i) {
    while (nodes[i].children.length == 1) {
      i = nodes[i].children.first;
    }
    return i;
  }

  var groups = [settle(0)];
  while (groups.length < target) {
    groups.sort((a, b) => tipsUnder[b].compareTo(tipsUnder[a]));
    final g = groups.first;
    if (nodes[g].children.isEmpty) break;
    final kids = [for (final c in nodes[g].children) settle(c)];
    if (groups.length - 1 + kids.length > most) break;
    groups = [...groups.skip(1), ...kids];
  }
  List<int> tipsOf(int g) {
    final out = <int>[];
    final stack = [g];
    while (stack.isNotEmpty) {
      final i = stack.removeLast();
      if (nodes[i].children.isEmpty) {
        out.add(i);
      } else {
        stack.addAll(nodes[i].children);
      }
    }
    return out;
  }

  Vector3 centroid(List<int> ids) =>
      ids.fold(Vector3.zero(), (a, i) => a + nodes[i].p) / ids.length.toDouble();
  final big = [for (final g in groups) if (tipsUnder[g] >= 3) (g, tipsOf(g))];
  if (big.isEmpty) big.add((groups.first, tipsOf(groups.first)));
  for (final g in groups) {
    if (tipsUnder[g] >= 3) continue;
    final c = centroid(tipsOf(g));
    var best = 0;
    for (var k = 1; k < big.length; k++) {
      if (centroid(big[k].$2).distanceTo(c) < centroid(big[best].$2).distanceTo(c)) best = k;
    }
    big[best].$2.addAll(tipsOf(g));
  }
  final axis = Vector3(0, 0, 0);
  return [
    for (final (g, tips) in big)
      () {
        final c = centroid(tips);
        final flat = Vector3(c.x - axis.x, 0, c.z - axis.z);
        final out = (flat.length2 > 1e-6 ? flat.normalized() : Vector3.zero()) + Vector3(0, 0.6, 0)
          ..normalize();
        var spread = 0.0;
        for (final i in tips) {
          spread = math.max(spread, nodes[i].p.distanceTo(c));
        }
        final r = (spread * 0.75).clamp(1.1, 2.0);
        // Afuera del tronco: las masas se separan y dejan ver las ramas.
        final away = out * 0.3;
        return CrownMass(g, tips, c + away, r, out);
      }(),
  ];
}

// --- Copa facetada (§3.16 de vegetacion_matematica.md) --------------------

/// Copa facetada del árbol de hoja (§3.16 de vegetacion_matematica.md;
/// el dueño, 2026-12-18: «formas simples, sin dibujos»). La madera es la
/// del roble de planos, con el mismo esqueleto: la tala corta el mismo
/// tronco. En cada masa de la copa va un racimo de **piezas facetadas**
/// (icosaedros aplanados y abollados), sin textura ni recorte alfa.
///
/// Etapa 2 (aprobada la 1 con «un poco más de huecos entre hojas»):
///
/// - Piezas más chicas y más afuera, separadas entre sí: entre pieza y
///   pieza de la misma masa se ve cielo y rama. Sin alma oscura.
/// - Color de [dark] a [light] por altura y por cuánto da afuera, con un
///   tinte propio por pieza (verdes amarillos y azulados, como el roble
///   de planos).
/// - Vértices compartidos por pieza: la faceta la pone el shader con la
///   normal de la cara (marca [SurfaceMark.facetLeaves]). La normal del
///   vértice es la de la pieza, la masa y la copa: luz que envuelve.
/// - Vaivén: cada pieza se mece entera, con su fase (uv.x) y su peso
///   (uv.y: más las de afuera y arriba).
/// - LOD1: las mismas piezas, en los mismos lugares, con menos caras
///   (octaedros) y la mitad más chica de ellas fuera. Sin bolas gruesas:
///   el salto desde el LOD0 es suave.
TreeMesh buildFacetTree(int seed,
    {SkeletonParams? params,
    Vector3? dark,
    Vector3? light,
    int piecesPerMass = 12,
    double pieceSize = 0.34,
    double flatten = 0.75,
    int wood0 = 170,
    int wood1 = 60}) {
  final s = params ?? SkeletonParams.oakCards;
  final sk = growSkeleton(s, seed);
  final center = s.crownCenter, radii = s.crownRadii;
  final masses = crownMasses(sk);
  // Cada rama madre se dibuja hasta entrar en su masa (como el roble de
  // planos): entre racimo y racimo se ve la rama que lo lleva.
  final nodes = sk.nodes;
  final reach = <int>{};
  for (final m in masses) {
    var i = m.branch;
    for (var j = i; j >= 0; j = nodes[j].parent) {
      reach.add(j);
    }
    while (nodes[i].children.isNotEmpty &&
        nodes[i].p.distanceTo(m.center) > m.radius * 0.6) {
      var next = nodes[i].children.first;
      for (final c in nodes[i].children) {
        if (nodes[c].p.distanceTo(m.center) <
            nodes[next].p.distanceTo(m.center)) {
          next = c;
        }
      }
      i = next;
      reach.add(i);
    }
  }
  final lo = dark ?? Vector3(0.09, 0.27, 0.08);
  final hi = light ?? Vector3(0.46, 0.78, 0.22);

  Vector3 crownNormal(Vector3 p) {
    final q = Vector3((p.x - center.x) / (radii.x * radii.x),
        (p.y - center.y) / (radii.y * radii.y),
        (p.z - center.z) / (radii.z * radii.z));
    return q.length2 > 1e-12 ? q.normalized() : Vector3(0, 1, 0);
  }

  // Las piezas, una sola vez: los dos LOD las ponen en el mismo lugar.
  final rng = math.Random(seed * 7919 + 5);
  final pieces = <_FacetPiece>[];
  for (final m in masses) {
    final h = ((m.center.y - (center.y - radii.y)) / (2 * radii.y))
        .clamp(0.0, 1.0);
    final dirs = [
      for (final d in fibonacciSphere(piecesPerMass * 2))
        if (d.dot(m.out) > -0.3) d,
    ]..sort((a, c) => c.dot(m.out).compareTo(a.dot(m.out)));
    final turn = Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
    for (final d0 in dirs.take(piecesPerMass)) {
      final d = (turn * d0)..normalize();
      final out = (d.dot(m.out) * 0.5 + 0.5).clamp(0.0, 1.0);
      final at = m.center + d * (m.radius * (0.62 + 0.16 * rng.nextDouble()));
      final r = m.radius * pieceSize * (0.8 + 0.4 * rng.nextDouble());
      final tone = (0.15 + 0.35 * h + 0.35 * out + 0.25 * (rng.nextDouble() - 0.5))
          .clamp(0.0, 1.0);
      // Tinte propio: hacia el amarillo o hacia el azul.
      final warm = rng.nextDouble() * 2 - 1;
      final tint = Vector3(1 + 0.12 * warm, 1 + 0.04 * rng.nextDouble(),
          1 - 0.18 * warm);
      final col = (lo + (hi - lo) * tone)..multiply(tint);
      final verts = [
        for (final v in facetIcosahedron())
          Vector3(v.x, v.y * flatten, v.z) *
              (0.86 + 0.28 * rng.nextDouble()),
      ];
      final rot = Matrix3.rotationY(rng.nextDouble() * 2 * math.pi);
      // De lejos, un antiprisma de la misma pieza: tapas planas y
      // contorno de hexágono (un octaedro de punta se leía como rombos).
      final octa = [
        for (final v in facetAntiprism) Vector3(v.x, v.y * flatten, v.z) * 1.18,
      ];
      pieces.add(_FacetPiece(
        at: at,
        radius: r,
        local: [for (final v in verts) rot * v],
        coarse: [for (final v in octa) rot * v],
        color: col,
        massC: m.center,
        massR: m.radius,
        phase: rng.nextDouble(),
        weight: (0.5 + 0.5 * out) * (0.6 + 0.4 * h),
      ));
    }
  }

  void draw(MeshBuilder b, _FacetPiece p, {required bool coarse}) {
    addFacetPiece(b, p.at, [for (final v in coarse ? p.coarse : p.local) v * p.radius],
        coarse ? facetAntiprismFaces : facetIcoFaces,
        phase: p.phase, weight: p.weight, vertex: (q, own) {
      final mass = (q - p.massC).length2 > 1e-12
          ? (q - p.massC).normalized()
          : Vector3(0, 1, 0);
      final n = (own * 0.35 + mass * 0.45 + crownNormal(q) * 0.2)
        ..normalize();
      // Algo más oscuro abajo de la pieza y hacia adentro de su masa.
      final under = 0.86 + 0.14 * (n.y * 0.5 + 0.5);
      final inner =
          0.85 + 0.15 * ((q - p.massC).length / p.massR).clamp(0.0, 1.0);
      return (n, p.color * (under * inner));
    });
  }

  TreeLod lod({required bool near}) {
    final b = MeshBuilder();
    final parts = <TreePart>[];
    _wood(b, sk, parts, near ? wood0 : wood1,
        roots: near, trunkSides: near ? 6 : 4, keep: reach);
    final start = b.triangleCount * 3;
    // De lejos, fuera la mitad más chica (las grandes tapan el hueco).
    final kept = near
        ? pieces
        : (List.of(pieces)..sort((a, c) => c.radius.compareTo(a.radius)))
            .take((pieces.length * 0.5).ceil());
    for (final p in kept) {
      draw(b, p, coarse: !near);
    }
    parts.add(TreePart('copa', start, b.triangleCount * 3));
    return TreeLod(b.build(), parts);
  }

  return TreeMesh(lod(near: true), lod(near: false), sk, center, radii);
}

class _FacetPiece {
  _FacetPiece({
    required this.at,
    required this.radius,
    required this.local,
    required this.coarse,
    required this.color,
    required this.massC,
    required this.massR,
    required this.phase,
    required this.weight,
  });
  final Vector3 at;
  final double radius;
  final List<Vector3> local, coarse;
  final Vector3 color, massC;
  final double massR, phase, weight;
}

/// Una pieza facetada (§3.16 de vegetacion_matematica.md) con vértices
/// compartidos: [local] son sus vértices relativos a [at] (ya escalados y
/// girados) y [faces] sus caras, que se orientan hacia afuera. [vertex]
/// da la normal y el color de cada vértice (con su punto y la dirección
/// desde el centro). Marca [SurfaceMark.facetLeaves]; el uv lleva la
/// fase y el peso del vaivén de la pieza entera.
void addFacetPiece(MeshBuilder b, Vector3 at, List<Vector3> local,
    List<(int, int, int)> faces,
    {required double phase,
    required double weight,
    required (Vector3, Vector3) Function(Vector3 q, Vector3 own) vertex}) {
  final ids = <int>[];
  for (final v in local) {
    final q = at + v;
    final own = v.length2 > 1e-12 ? v.normalized() : Vector3(0, 1, 0);
    final (n, c) = vertex(q, own);
    ids.add(b.vertex(q, n, c, SurfaceMark.facetLeaves, u: phase, v: weight));
  }
  for (final (i, j, k) in faces) {
    final pa = local[i], pb = local[j], pc = local[k];
    final outward = (pb - pa).cross(pc - pa).dot(pa + pb + pc) > 0;
    outward
        ? b.triangle(ids[i], ids[j], ids[k])
        : b.triangle(ids[i], ids[k], ids[j]);
  }
}

/// Antiprisma triangular (el LOD1 de cada pieza, 8 caras): un triángulo
/// arriba y otro abajo girado 60°.
final facetAntiprism = [
  for (var k = 0; k < 6; k++)
    Vector3(math.cos(k * math.pi / 3), k.isEven ? 0.6 : -0.6,
        math.sin(k * math.pi / 3)),
];
const facetAntiprismFaces = [
  (0, 2, 4), (1, 3, 5),
  (0, 1, 2), (2, 3, 4), (4, 5, 0),
  (1, 2, 3), (3, 4, 5), (5, 0, 1),
];

/// Bipirámide hexagonal (12 caras): un hexágono en el plano xz y un pico
/// arriba y otro abajo. Estirada en x y fina en y es una placa con nervio
/// (las frondas del pino facetado, §3.16).
final facetBipyramid = [
  for (var k = 0; k < 6; k++)
    Vector3(math.cos(k * math.pi / 3), 0, math.sin(k * math.pi / 3)),
  Vector3(0, 1, 0),
  Vector3(0, -1, 0),
];
const facetBipyramidFaces = [
  (6, 0, 1), (6, 1, 2), (6, 2, 3), (6, 3, 4), (6, 4, 5), (6, 5, 0),
  (7, 1, 0), (7, 2, 1), (7, 3, 2), (7, 4, 3), (7, 5, 4), (7, 0, 5),
];

/// Los 12 vértices del icosaedro de radio 1.
List<Vector3> facetIcosahedron() {
  final t = (1 + math.sqrt(5)) / 2;
  return [
    for (final v in [
      Vector3(-1, t, 0), Vector3(1, t, 0), Vector3(-1, -t, 0), Vector3(1, -t, 0),
      Vector3(0, -1, t), Vector3(0, 1, t), Vector3(0, -1, -t), Vector3(0, 1, -t),
      Vector3(t, 0, -1), Vector3(t, 0, 1), Vector3(-t, 0, -1), Vector3(-t, 0, 1),
    ])
      v.normalized(),
  ];
}

const facetIcoFaces = [
  (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
  (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
  (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
  (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1),
];
