import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../mount/data/mesh_arrays.dart';
import '../data/resource_meshes.dart';

/// Una partícula: astilla, hoja, viruta, chispa, llama o humo.
class _P {
  final vm.Vector3 pos = vm.Vector3.zero(), vel = vm.Vector3.zero();
  final vm.Vector4 color = vm.Vector4.zero();
  double age = 0, life = 0, size = 0, spin = 0, angle = 0;
  double gravity = 0, drag = 0, grow = 0;
  bool alive = false;
}

/// Partículas de la fase 3 (`recursos.md` §5.8): un solo sistema con dos
/// tandas instanciadas (sólidas con luz, y brillantes sin luz: chispas,
/// llamas y humo). Tope de [maxEach] vivas por tanda; las más viejas se
/// reciclan antes. Todo nace y muere con fundido de tamaño o alfa.
class ParticleSystem {
  ParticleSystem() {
    _solid = InstancedMesh(
      geometry: _geo(ResourceMeshes.flame()),
      material: PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
        ..roughnessFactor = 0.9,
    );
    _glowMat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1);
    _glow = InstancedMesh(
      geometry: _geo(ResourceMeshes.flame()),
      material: _glowMat,
    );
    for (var i = 0; i < maxEach; i++) {
      _solid.addInstance(_zero, color: vm.Vector4.zero());
      _glow.addInstance(_zero, color: vm.Vector4.zero());
      _solidP.add(_P());
      _glowP.add(_P());
    }
    _solidNode = Node(name: 'particulas')
      ..addComponent(InstancedMeshComponent(_solid))
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    _glowNode = Node(name: 'brillos')
      ..addComponent(InstancedMeshComponent(_glow))
      ..shadowCastingMode = ShadowCastingMode.off
      ..visible = false;
    root
      ..add(_solidNode)
      ..add(_glowNode);
  }

  static const maxEach = 300;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'particulas-fase3');
  late final Node _solidNode, _glowNode;
  late final InstancedMesh _solid, _glow;
  late final UnlitMaterial _glowMat;
  final List<_P> _solidP = [], _glowP = [];
  int _nextSolid = 0, _nextGlow = 0;
  final math.Random _rng = math.Random(7);

  /// Viento (u/s) que empuja hojas y humo.
  vm.Vector3 wind = vm.Vector3.zero();

  int get alive =>
      _solidP.where((p) => p.alive).length + _glowP.where((p) => p.alive).length;

  static MeshGeometry _geo(MeshArrays m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      );

  _P _take(bool glow) {
    final list = glow ? _glowP : _solidP;
    final i = glow ? _nextGlow : _nextSolid;
    // Busca una libre cerca del cursor; si no hay, recicla la siguiente
    // (la más vieja en orden de nacimiento).
    for (var k = 0; k < 8; k++) {
      final j = (i + k) % maxEach;
      if (!list[j].alive) {
        if (glow) {
          _nextGlow = (j + 1) % maxEach;
        } else {
          _nextSolid = (j + 1) % maxEach;
        }
        return list[j];
      }
    }
    if (glow) {
      _nextGlow = (i + 1) % maxEach;
    } else {
      _nextSolid = (i + 1) % maxEach;
    }
    return list[i];
  }

  vm.Vector3 _randUnit() {
    final z = _rng.nextDouble() * 2 - 1;
    final a = _rng.nextDouble() * 2 * math.pi;
    final r = math.sqrt(1 - z * z);
    return vm.Vector3(r * math.cos(a), r * math.sin(a), z);
  }

  /// Astillas de un golpe (6–10), saliendo hacia [out].
  void chips(vm.Vector3 at, vm.Vector3 out, vm.Vector3 up,
      {vm.Vector3? color, int count = 8, double speed = 0.6, double size = 1}) {
    final c = color ?? vm.Vector3(0.78, 0.6, 0.38);
    for (var k = 0; k < count; k++) {
      final p = _take(false)
        ..alive = true
        ..age = 0
        ..life = 0.6 + _rng.nextDouble() * 0.5
        ..size = (0.006 + _rng.nextDouble() * 0.006) * size
        ..gravity = 7
        ..drag = 0.5
        ..grow = 0
        ..spin = (_rng.nextDouble() - 0.5) * 20;
      p.pos.setFrom(at);
      p.vel.setFrom((out + _randUnit() * 0.6 + up * 0.5).normalized() *
          (speed * (0.6 + _rng.nextDouble() * 0.8)));
      final shade = 0.8 + _rng.nextDouble() * 0.3;
      p.color.setValues(c.x * shade, c.y * shade, c.z * shade, 1);
    }
  }

  /// Hojas que caen y vuelan con el viento (la copa que se deshace).
  void leaves(vm.Vector3 center, double radius, vm.Vector3 up, int count,
      {vm.Vector3? color}) {
    final c = color ?? vm.Vector3(0.3, 0.5, 0.2);
    for (var k = 0; k < count; k++) {
      final p = _take(false)
        ..alive = true
        ..age = 0
        ..life = 2 + _rng.nextDouble()
        ..size = 0.012 + _rng.nextDouble() * 0.01
        ..gravity = 1.2
        ..drag = 2.5
        ..grow = 0
        ..spin = (_rng.nextDouble() - 0.5) * 8;
      p.pos.setFrom(center + _randUnit() * (radius * _rng.nextDouble()));
      p.vel.setFrom(_randUnit() * 0.4 + up * 0.3);
      final shade = 0.75 + _rng.nextDouble() * 0.4;
      p.color.setValues(c.x * shade, c.y * shade, c.z * shade, 1);
    }
  }

  /// Llama de fuego o antorcha: [scale] 1 = fogata.
  /// [bright] > 1 la hace más brillante que el blanco (el bloom la abre;
  /// la antorcha de día, `recursos.md` §7.3).
  void flame(vm.Vector3 at, vm.Vector3 up, double scale,
      {vm.Vector3? lean, double bright = 1}) {
    final p = _take(true)
      ..alive = true
      ..age = 0
      ..life = 0.45 + _rng.nextDouble() * 0.3
      ..size = (0.018 + _rng.nextDouble() * 0.012) * scale
      ..gravity = -0.6 * scale
      ..drag = 1.5
      ..grow = -0.6
      ..spin = (_rng.nextDouble() - 0.5) * 3;
    p.pos.setFrom(at + _randUnit() * (0.01 * scale));
    p.vel.setFrom(up * (0.08 * scale) + (lean ?? vm.Vector3.zero()));
    final hot = _rng.nextDouble();
    p.color.setValues(
        bright, (0.45 + 0.45 * hot) * bright, (0.12 + 0.3 * hot) * bright, 0.85);
  }

  void spark(vm.Vector3 at, vm.Vector3 up, double scale) {
    final p = _take(true)
      ..alive = true
      ..age = 0
      ..life = 0.8 + _rng.nextDouble() * 0.8
      ..size = 0.003 * scale
      ..gravity = -0.25
      ..drag = 0.8
      ..grow = 0
      ..spin = 0;
    p.pos.setFrom(at);
    p.vel.setFrom(up * (0.15 + _rng.nextDouble() * 0.15) * scale +
        _randUnit() * 0.05);
    p.color.setValues(1, 0.7, 0.25, 1);
  }

  /// Chispas de un martillazo en el yunque (`estaciones.md` §3): saltan
  /// de [at] hacia arriba y a los lados, caen con gravedad y se apagan.
  void forgeSparks(vm.Vector3 at, vm.Vector3 up, int count) {
    for (var k = 0; k < count; k++) {
      final p = _take(true)
        ..alive = true
        ..age = 0
        ..life = 0.35 + _rng.nextDouble() * 0.35
        ..size = 0.0028 + _rng.nextDouble() * 0.0018
        ..gravity = 5
        ..drag = 0.4
        ..grow = -0.8
        ..spin = 0;
      p.pos.setFrom(at);
      p.vel.setFrom((up * 0.9 + _randUnit() * 0.7).normalized() *
          (0.9 + _rng.nextDouble() * 0.9));
      final hot = _rng.nextDouble();
      p.color.setValues(1.4, 0.75 + 0.35 * hot, 0.25 + 0.25 * hot, 1);
    }
  }

  /// Destello al recoger (`recursos.md` §5.9): chispas cálidas que se
  /// abren en anillo y se apagan rápido, para que se note en la mano.
  void glint(vm.Vector3 at, vm.Vector3 up, {int count = 10}) {
    for (var k = 0; k < count; k++) {
      final p = _take(true)
        ..alive = true
        ..age = 0
        ..life = 0.3 + _rng.nextDouble() * 0.2
        ..size = 0.005 + _rng.nextDouble() * 0.003
        ..gravity = 0
        ..drag = 6
        ..grow = 0
        ..spin = 0;
      p.pos.setFrom(at);
      p.vel.setFrom(_randUnit() * (0.5 + _rng.nextDouble() * 0.3) + up * 0.1);
      p.color.setValues(1, 0.92, 0.6, 1);
    }
  }

  /// Magia al guardar, domar o invocar una criatura (`criaturas.md`
  /// §7.1.1): chispas que salen de todo su cuerpo ([body], [radius]) y
  /// vuelan al pecho del jugador ([hand]), achicándose al llegar. Con
  /// [absorb] en false, al revés: salen de la mano y forman el cuerpo.
  /// [color]: 0xRRGGBB (se aclara hacia el blanco).
  void magic(
    vm.Vector3 body,
    double radius,
    vm.Vector3 hand, {
    bool absorb = true,
    int color = 0x9fe6ff,
  }) {
    final count = (36 + 30 * radius).clamp(36, 110).round();
    final r = ((color >> 16) & 0xff) / 255,
        g = ((color >> 8) & 0xff) / 255,
        b = (color & 0xff) / 255;
    for (var k = 0; k < count; k++) {
      final life = 0.55 + _rng.nextDouble() * 0.35;
      final cloud = body + _randUnit() * (radius * math.sqrt(_rng.nextDouble()));
      final from = absorb ? cloud : hand + _randUnit() * 0.04;
      final to = absorb ? hand + _randUnit() * 0.04 : cloud;
      final p = _take(true)
        ..alive = true
        // Salen escalonadas: la nube se deshace (o se arma) de a poco.
        ..age = -_rng.nextDouble() * 0.25
        ..life = life
        ..size = 0.008 + _rng.nextDouble() * 0.01
        ..gravity = 0
        ..drag = 0
        ..grow = absorb ? -0.7 : 0.6
        ..spin = (_rng.nextDouble() - 0.5) * 6;
      p.pos.setFrom(from);
      p.vel.setFrom((to - from)..scale(1 / life));
      final white = 0.35 + _rng.nextDouble() * 0.5;
      p.color.setValues(
        r + (1 - r) * white,
        g + (1 - g) * white,
        b + (1 - b) * white,
        0.9,
      );
    }
  }

  void smoke(vm.Vector3 at, vm.Vector3 up) {
    final p = _take(true)
      ..alive = true
      ..age = 0
      ..life = 3 + _rng.nextDouble() * 1.5
      ..size = 0.02
      ..gravity = -0.12
      ..drag = 0.6
      ..grow = 1.4
      ..spin = (_rng.nextDouble() - 0.5);
    p.pos.setFrom(at);
    p.vel.setFrom(up * 0.06);
    p.color.setValues(0.55, 0.55, 0.58, 0.16);
  }

  /// Una gota de grasa que cae de la brocheta al fuego
  /// (`pesca_y_cocina.md` §6.3). Sólida, dorada, cae rápido.
  void drip(vm.Vector3 at, vm.Vector3 up) {
    final p = _take(false)
      ..alive = true
      ..age = 0
      ..life = 0.3
      ..size = 0.0022
      ..gravity = 0.9
      ..drag = 0
      ..grow = 0
      ..spin = 0;
    p.pos.setFrom(at);
    p.vel.setFrom(up * -0.05);
    p.color.setValues(0.95, 0.72, 0.28, 1);
  }

  /// Una bocanada de vapor de la olla o de humo de lo que se cocina
  /// (`pesca_y_cocina.md` §6.3, §6.4). [dark] 0 vapor blanco, 1 humo de
  /// quemado; [strength] 0..1 su opacidad.
  void vapor(vm.Vector3 at, vm.Vector3 up,
      {double strength = 1, double dark = 0}) {
    final p = _take(true)
      ..alive = true
      ..age = 0
      ..life = 1.4 + _rng.nextDouble() * 0.8
      ..size = 0.008 + _rng.nextDouble() * 0.004
      ..gravity = -0.18
      ..drag = 0.9
      ..grow = 1.8
      ..spin = (_rng.nextDouble() - 0.5) * 1.5;
    p.pos.setFrom(at + _randUnit() * 0.006);
    p.vel.setFrom(up * 0.05 + _randUnit() * 0.01);
    final g = 0.95 - 0.7 * dark;
    p.color.setValues(g, g, g * 1.02, (0.22 + 0.13 * dark) * strength);
  }

  /// Vapor de la antorcha al bucear.
  void steam(vm.Vector3 at, vm.Vector3 up) {
    for (var k = 0; k < 12; k++) {
      final p = _take(true)
        ..alive = true
        ..age = 0
        ..life = 1 + _rng.nextDouble()
        ..size = 0.01
        ..gravity = -0.4
        ..drag = 1
        ..grow = 1.2
        ..spin = 0;
      p.pos.setFrom(at);
      p.vel.setFrom(up * 0.15 + _randUnit() * 0.1);
      p.color.setValues(0.92, 0.94, 0.96, 0.35);
    }
  }

  /// Polvo al colocar algo.
  void dust(vm.Vector3 at, vm.Vector3 up) {
    for (var k = 0; k < 10; k++) {
      final p = _take(true)
        ..alive = true
        ..age = 0
        ..life = 0.8
        ..size = 0.012
        ..gravity = 0.3
        ..drag = 2
        ..grow = 0.8
        ..spin = 0;
      p.pos.setFrom(at);
      final out = _randUnit();
      p.vel.setFrom((out - up * out.dot(up)) * 0.3 + up * 0.05);
      p.color.setValues(0.7, 0.62, 0.5, 0.35);
    }
  }

  final vm.Matrix4 _m = vm.Matrix4.identity();

  /// Avanza [dt] y sube las instancias que cambiaron.
  void update(double dt, vm.Vector3 camera) {
    _solidNode.visible = _step(_solidP, _solid, dt, camera);
    _glowNode.visible = _step(_glowP, _glow, dt, camera);
  }

  // Reusados (sin basura por partícula y cuadro).
  final vm.Vector3 _up = vm.Vector3.zero(), _d = vm.Vector3.zero();
  final vm.Quaternion _q = vm.Quaternion.identity();
  final vm.Vector4 _c = vm.Vector4.zero();

  /// Devuelve si queda alguna viva (si no, la tanda no se dibuja).
  bool _step(List<_P> list, InstancedMesh mesh, double dt, vm.Vector3 camera) {
    var any = false;
    for (var i = 0; i < list.length; i++) {
      final p = list[i];
      if (!p.alive) continue;
      p.age += dt;
      if (p.age < 0) {
        // Todavía no sale (salida escalonada de [magic]).
        mesh.setInstanceTransform(i, _zero);
        any = true;
        continue;
      }
      if (p.age >= p.life) {
        p.alive = false;
        mesh.setInstanceTransform(i, _zero);
        continue;
      }
      any = true;
      _up
        ..setFrom(p.pos)
        ..normalize();
      // Gravedad hacia el centro y arrastre hacia el viento.
      p.vel.addScaled(_up, -p.gravity * dt);
      _d
        ..setFrom(wind)
        ..sub(p.vel);
      p.vel.addScaled(_d, p.drag * dt * 0.3);
      p.pos.addScaled(p.vel, dt);
      p.angle += p.spin * dt;
      final t = p.age / p.life;
      // Nace y muere con fundido de tamaño.
      final fade = math.min(1.0, math.min(t * 6, (1 - t) * 3));
      final s = p.size * (1 + p.grow * t) * fade;
      _setFromTwo(_q, _up);
      _spinY(_q, p.angle);
      _m
        ..setFromTranslationRotation(p.pos, _q)
        ..scaleByDouble(s, s * 1.4, s, 1);
      mesh.setInstanceTransform(i, _m);
      if (p.color.w < 1) {
        _c.setValues(p.color.x, p.color.y, p.color.z, p.color.w * fade);
        mesh.setInstanceColor(i, _c);
      } else {
        mesh.setInstanceColor(i, p.color);
      }
    }
    return any;
  }

  /// q = q · giro de [angle] en su Y local (sin reservar memoria).
  static void _spinY(vm.Quaternion q, double angle) {
    final s = math.sin(angle / 2), c = math.cos(angle / 2);
    final x = q.x, y = q.y, z = q.z, w = q.w;
    q.setValues(c * x - s * z, c * y + s * w, c * z + s * x, c * w - s * y);
  }

  /// Gira +Y hasta [to] (unitario) sin reservar memoria.
  static void _setFromTwo(vm.Quaternion q, vm.Vector3 to) {
    // q = (Y × to, 1 + Y·to), normalizado; con to ≈ −Y, media vuelta en X.
    final w = 1 + to.y;
    if (w < 1e-6) {
      q.setValues(1, 0, 0, 0);
      return;
    }
    q.setValues(to.z, 0, -to.x, w);
    q.normalize();
  }
}
