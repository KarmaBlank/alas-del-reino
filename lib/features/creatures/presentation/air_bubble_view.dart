import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../world/presentation/world_game.dart';
import '../domain/air_bubble.dart';

/// Dibuja la [AirBubble] (`criaturas.md` §18.6): una esfera de radio 1
/// escalada, con `bubble.fmat`. Un solo nodo; oculto cuando no se ve (sin
/// costo de dibujo fuera del agua).
class AirBubbleView {
  AirBubbleView(this.game) {
    loadFmatMaterial('assets/materials/bubble.fmat').then((m) {
      if (_disposed) return;
      _mat = m;
      final node = _node =
          Node(
              name: 'burbuja-montura',
              mesh: Mesh(SphereGeometry(radius: 1, segments: 32, rings: 18), m),
            )
            ..shadowCastingMode = ShadowCastingMode.off
            ..visible = false;
      game.scene.add(node);
      // Que el shader se compile al cargar, no al primer buceo.
      _warm = Node(
        name: 'burbuja-montura-warm',
        mesh: Mesh(SphereGeometry(radius: 1, segments: 32, rings: 18), m),
      );
      game.warmUpExtras.add(_warm!);
    });
  }

  /// Solo `--foto-doma`: la oculta para medir cuánto cuesta.
  static bool debugHidden = false;

  /// Solo `--foto-doma`: dibujada pero con alfa 0 (foto de control).
  static bool debugZeroAlpha = false;

  final WorldGame game;
  PreprocessedMaterial? _mat;
  Node? _node, _warm;
  bool _disposed = false;
  double _time = 0;

  void update(double dt, AirBubble b) {
    final node = _node, mat = _mat;
    if (node == null || mat == null) return;
    if (!b.visible || debugHidden) {
      node.visible = false;
      return;
    }
    _time += dt;
    final up = b.center.normalized();
    mat.parameters
      ..setFloat('time', _time)
      ..setFloat('fade', debugZeroAlpha ? 0 : b.shown)
      ..setVec3('camera', game.cameraPosition)
      ..setVec3('light', up)
      ..setFloat('inside', _inside(b));
    node
      ..visible = true
      ..position = b.center
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up)
      ..scale = vm.Vector3.all(b.radius);
  }

  /// 0 afuera – 1 con la cámara bien adentro (suave en el último 15 %
  /// del radio, para que no salte al cruzar el borde).
  double _inside(AirBubble b) {
    final d = game.cameraPosition.distanceTo(b.center) / b.radius;
    return ((1 - d) / 0.15).clamp(0.0, 1.0);
  }

  void dispose() {
    _disposed = true;
    final n = _node;
    if (n != null) game.scene.remove(n);
    final w = _warm;
    if (w != null) game.warmUpExtras.remove(w);
    _node = _warm = null;
  }
}
