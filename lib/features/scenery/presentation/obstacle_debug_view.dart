import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/mesh_arrays.dart';
import '../domain/rock_hull.dart';
import '../domain/scenery_obstacles.dart';

/// `--choques` (`granja.md` §6.1): dibuja las formas sólidas cercanas
/// (cercas, piezas, comederos, gente, rocas y árboles) como cápsulas
/// translúcidas magenta, y la esfera del viajero en cian. Solo para
/// probar: no cambia nada del juego.
class ObstacleDebugView {
  ObstacleDebugView(this.scene, this.obstacles, this.player);

  /// Lo enciende `main.dart` con `--choques`.
  static bool on = false;

  /// Hasta dónde se dibuja (u) y cada cuánto se rearma (s).
  static const range = 10.0, every = 0.25;

  final Scene scene;
  /// Se pide cada vez: el mundo de vuelo se crea después que la página
  /// (`WorldGame.flightWorld` es `late`).
  final SceneryObstacles Function() obstacles;

  /// Centro y radio de la esfera del viajero (o de su montura).
  final ({vm.Vector3 at, double radius}) Function() player;

  Node? _node;
  double _t = 0;

  static final _mat = UnlitMaterial()
    ..alphaMode = AlphaMode.blend
    ..vertexColorWeight = 1;
  static final _solid = vm.Vector3(1, 0.15, 0.85),
      _me = vm.Vector3(0.1, 0.9, 1);

  void update(double dt) {
    _t -= dt;
    if (_t > 0) return;
    _t = every;
    final me = player();
    final origin = me.at.clone();
    final b = MeshBuilder();
    final solids = obstacles();
    solids.forEachNear(me.at, range, (o) {
      if (o.isRock) {
        _rock(b, solids, o, origin);
        return;
      }
      _capsule(b, o.center - origin, o.up, o.radius, o.halfLength,
          o.radius * o.squash, _solid, 0.3);
    });
    _capsule(b, vm.Vector3.zero(), origin.normalized(), me.radius, 0,
        me.radius, _me, 0.25);
    if (_node != null) scene.remove(_node!);
    final m = b.build();
    final geo = MeshGeometry.fromMeshData(MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    ));
    _node = Node(name: 'choques', mesh: Mesh(geo, _mat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..localTransform = vm.Matrix4.translation(origin);
    scene.add(_node!);
  }

  /// Cápsula de 8 lados: un tubo de largo 2·[half] y tapas de alto [cap]
  /// (el radio por el aplastado, en las rocas). Caras de los dos lados.
  static void _capsule(MeshBuilder b, vm.Vector3 c, vm.Vector3 up, double r,
      double half, double cap, vm.Vector3 color, double alpha) {
    const n = 8;
    var x = up.cross(vm.Vector3(0, 0, 1));
    if (x.length2 < 1e-6) x = up.cross(vm.Vector3(1, 0, 0));
    x.normalize();
    final z = up.cross(x)..normalize();
    // Anillos: punta, media tapa, borde del tubo (×2), media tapa, punta.
    final rings = <(double, double)>[
      (-half - cap, 0),
      (-half - cap * 0.7, r * 0.7),
      (-half, r),
      (half, r),
      (half + cap * 0.7, r * 0.7),
      (half + cap, 0),
    ];
    final ids = <List<int>>[];
    for (final (a, rr) in rings) {
      ids.add([
        for (var k = 0; k < n; k++)
          b.vertex(
            c +
                up * a +
                (x * math.cos(k * 2 * math.pi / n) +
                        z * math.sin(k * 2 * math.pi / n)) *
                    rr,
            up,
            color,
            alpha,
          ),
      ]);
    }
    for (var q = 0; q + 1 < ids.length; q++) {
      for (var k = 0; k < n; k++) {
        final a0 = ids[q][k], a1 = ids[q][(k + 1) % n];
        final b0 = ids[q + 1][k], b1 = ids[q + 1][(k + 1) % n];
        b
          ..triangle(a0, a1, b1)
          ..triangle(a0, b1, b0)
          ..triangle(a0, b1, a1)
          ..triangle(a0, b0, b1);
      }
    }
  }

  /// Una piedra: su poliedro exacto (`scenery_v2.md` §20.6), un pelín
  /// inflado para que se vea por encima de la malla.
  static void _rock(MeshBuilder b, SceneryObstacles solids, Obstacle o,
      vm.Vector3 origin) {
    final v = RockHull.variantOf(o.squash);
    if (v < 0 || v >= solids.rockFaces.length) return;
    final up = o.up;
    final x = RockHull.sideAxis(up, RockHull.yawOf(o.squash));
    final z = x.cross(up);
    final w = o.radius * 1.01;
    final c = o.center - origin;
    for (final f in solids.rockFaces[v]) {
      final ids = [
        for (final p in f) b.vertex(c + x * (p.x * w) + up * (p.y * w) +
            z * (p.z * w), up, _solid, 0.3),
      ];
      for (var i = 1; i + 1 < ids.length; i++) {
        b
          ..triangle(ids[0], ids[i], ids[i + 1])
          ..triangle(ids[0], ids[i + 1], ids[i]);
      }
    }
  }

  void dispose() {
    if (_node != null) scene.remove(_node!);
    _node = null;
  }
}
