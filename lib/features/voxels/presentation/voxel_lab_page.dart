import 'dart:math' as math;

import 'package:flutter/foundation.dart';
import 'package:flutter/gestures.dart';
import 'package:flutter/services.dart';
import 'package:flutter_scene/scene.dart';
import 'package:material_ui/material_ui.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/presentation/mouse_capture.dart';
import '../domain/voxel_generator.dart';
import '../domain/voxel_material.dart';
import '../domain/voxel_ray.dart';
import '../domain/voxel_sim.dart';
import '../domain/voxel_world.dart';
import 'voxel_brush.dart';
import 'voxel_renderer.dart';

/// Parcela de prueba de voxels chiquititos (`micro_voxels.md` §7.1):
/// cámara libre, excavar, echar arena o agua, y ver la física.
class VoxelLabPage extends StatefulWidget {
  const VoxelLabPage({super.key});

  @override
  State<VoxelLabPage> createState() => _VoxelLabPageState();
}

enum _Tool {
  dig('Excavar'),
  sand('Arena'),
  water('Agua'),
  dirt('Tierra'),
  stone('Piedra');

  const _Tool(this.label);
  final String label;
}

class _VoxelLabPageState extends State<VoxelLabPage> {
  final Scene _scene = Scene();
  final MouseCapture _mouse = MouseCapture();
  late final Node _cameraNode;
  late final CameraComponent _camera;
  VoxelWorld? _world;
  VoxelSim? _sim;
  VoxelRenderer? _renderer;
  VoxelBrush? _brush;
  String _status = 'Generando la parcela…';
  Object? _error;

  vm.Vector3 _eye = vm.Vector3.zero();
  double _yaw = 0, _pitch = -0.35;
  _Tool _tool = _Tool.dig;
  int _radius = 14;
  bool _leftDown = false, _rightDown = false;
  double _since = 0, _simClock = 0, _time = 0;

  // Contador de cuadros.
  final ValueNotifier<String> _hud = ValueNotifier('');
  int _frames = 0;
  double _frameTime = 0, _worst = 0, _fps = 0, _worstMs = 0;
  double _simMs = 0;
  String _aim = '';
  // Hasta soltar el clic que capturó el mouse, no se usa la herramienta.
  bool _armed = false;

  @override
  void initState() {
    super.initState();
    _camera = CameraComponent(
      projection: PerspectiveProjection(near: 0.005, far: 60, fovRadiansY: 60 * math.pi / 180),
    );
    _cameraNode = Node(name: 'lab-camera')..addComponent(_camera);
    _scene.add(_cameraNode);
    _camera.makeActive();
    _setUpLight();
    _load();
  }

  @override
  void dispose() {
    _mouse.release();
    super.dispose();
  }

  Future<void> _load() async {
    try {
      final watch = Stopwatch()..start();
      final gen = await compute(_generate, 7);
      final world = gen.world;
      final genMs = watch.elapsedMilliseconds;
      final renderer = await VoxelRenderer.create(world);
      await renderer.buildAll();
      _scene.add(renderer.root);
      _brush = await VoxelBrush.create();
      _scene.add(_brush!.node);
      // Mirando el lago desde la orilla de enfrente, algo arriba.
      final w = world.sizeX * voxelSize;
      _eye = vm.Vector3(w * 0.55, gen.lakeLevel + 0.8, w * 0.55);
      _yaw = math.atan2(w * 0.32 - _eye.x, w * 0.34 - _eye.z);
      setState(() {
        _world = world;
        _sim = VoxelSim(world);
        _renderer = renderer;
        _status =
            'Parcela lista: generar $genMs ms, mallar ${watch.elapsedMilliseconds - genMs} ms';
      });
    } catch (e) {
      setState(() => _error = e);
    }
  }

  void _setUpLight() {
    final sun = vm.Vector3(-0.45, 0.75, -0.35)..normalize();
    final sky = GradientSkySource(
      sunDirection: sun,
      zenithColor: vm.Vector3(0.05, 0.28, 0.62),
      horizonColor: vm.Vector3(0.45, 0.7, 0.82),
      groundColor: vm.Vector3(0.35, 0.45, 0.4),
      sunColor: vm.Vector3(4.5, 3.9, 3.0),
      sunSharpness: 600,
    );
    final light = DirectionalLight(
      direction: -sun,
      intensity: 4.2,
      color: vm.Vector3(1.0, 0.9, 0.75),
      castsShadow: true,
      shadowMaxDistance: 20,
      shadowCascadeCount: 3,
      shadowMapResolution: 2048,
      shadowSoftness: 0.15,
    );
    _scene
      ..skybox = Skybox(sky)
      ..skyEnvironment = SkyEnvironment(sky)
      ..directionalLight = light;
    _scene.environmentSettings = EnvironmentSettings(
      skybox: _scene.skybox,
      skyEnvironment: _scene.skyEnvironment,
      environmentTransform: _scene.environmentTransform,
      toneMapping: ToneMappingMode.aces,
      exposure: 0.8,
      environmentIntensity: 0.5,
      colorGradingEnabled: true,
      saturation: 1.15,
      contrast: 1.05,
      bloomEnabled: true,
      bloomThreshold: 0.95,
      bloomIntensity: 0.3,
      fogEnabled: true,
      fogMode: FogMode.exponential,
      fogColor: vm.Vector3(0.55, 0.75, 0.8),
      fogDensity: 0.025,
      fogMaxOpacity: 0.8,
      ambientOcclusionEnabled: true,
      ambientOcclusionMethod: AmbientOcclusionMethod.groundTruth,
      ambientOcclusionIntensity: 0.8,
    );
  }

  vm.Vector3 get _forward => vm.Vector3(
    math.sin(_yaw) * math.cos(_pitch),
    math.sin(_pitch),
    math.cos(_yaw) * math.cos(_pitch),
  );

  void _tick(double dt) {
    _time += dt;
    _countFrame(dt);
    final (dx, dy) = _mouse.take();
    // El motor ve la derecha hacia +x (como en el planeta): mouse a la
    // derecha, la vista gira a la derecha.
    _yaw += dx * 0.0028;
    _pitch = (_pitch - dy * 0.0028).clamp(-1.5, 1.5);

    // Moverse: WASD en el plano, Espacio sube, Ctrl o C baja.
    final keys = HardwareKeyboard.instance.logicalKeysPressed;
    bool k(LogicalKeyboardKey key) => keys.contains(key);
    final flat = vm.Vector3(math.sin(_yaw), 0, math.cos(_yaw));
    final right = vm.Vector3(0, 1, 0).cross(flat);
    final move = vm.Vector3.zero();
    if (k(LogicalKeyboardKey.keyW)) move.add(flat);
    if (k(LogicalKeyboardKey.keyS)) move.sub(flat);
    if (k(LogicalKeyboardKey.keyD)) move.add(right);
    if (k(LogicalKeyboardKey.keyA)) move.sub(right);
    if (k(LogicalKeyboardKey.space)) move.y += 1;
    if (k(LogicalKeyboardKey.controlLeft) || k(LogicalKeyboardKey.keyC)) move.y -= 1;
    final fast = k(LogicalKeyboardKey.shiftLeft) || k(LogicalKeyboardKey.shiftRight);
    if (move.length2 > 0) {
      _eye += move.normalized() * ((fast ? 2.5 : 0.6) * dt);
    }
    _cameraNode.lookAtFrom(_eye, _eye + _forward, up: vm.Vector3(0, 1, 0));

    final world = _world, sim = _sim, renderer = _renderer;
    if (world == null || sim == null || renderer == null) return;

    // El pincel: dónde pega la mira y de qué tamaño (rojo: excavar).
    final aim = castVoxelRay(world, _eye, _forward, maxDistance: 12);
    final excavating = _tool == _Tool.dig || _rightDown;
    _brush?.show(
      aim == null
          ? null
          : excavating
          ? vm.Vector3(aim.x + 0.5, aim.y + 0.5, aim.z + 0.5) * voxelSize
          : vm.Vector3(aim.px + 0.5, aim.py + 0.5, aim.pz + 0.5) * voxelSize,
      (_tool == _Tool.water && !excavating
              ? math.max(1, math.min(4, _radius ~/ 4))
              : _radius) *
          voxelSize,
      excavating,
    );

    // Herramienta: con el botón apretado, cada 0,08 s (los botones se leen
    // de Windows: con el mouse capturado Flutter no recibe los clics).
    final b = _mouse.buttons();
    if (!b.left && !b.right) _armed = true;
    final pressed = _armed && (b.left || b.right);
    if (pressed && !(_leftDown || _rightDown)) _since = 1;
    _leftDown = _armed && b.left;
    _rightDown = _armed && b.right;
    _since += dt;
    if ((_leftDown || _rightDown) && _since > 0.08) {
      _since = 0;
      _use(world, sim, dig: _rightDown);
    }

    // Física a 30 pasos por segundo.
    _simClock += dt;
    if (_simClock > 1 / 30) {
      _simClock = 0;
      final w = Stopwatch()..start();
      sim.step(budget: 60000, maxMs: 4);
      _simMs = _simMs * 0.9 + w.elapsedMicroseconds / 1000 * 0.1;
    }
    renderer.update(_eye, _time);
  }

  void _use(VoxelWorld world, VoxelSim sim, {required bool dig}) {
    final tool = dig ? _Tool.dig : _tool;
    final hit = castVoxelRay(world, _eye, _forward, maxDistance: 12);
    if (hit == null) {
      _aim = 'nada a la vista (más cerca: < 12 u)';
      return;
    }
    _aim = 'usó ${tool.label.toLowerCase()} en ${hit.x}, ${hit.y}, ${hit.z}';
    switch (tool) {
      case _Tool.dig:
        sim.dig(hit.x, hit.y, hit.z, _radius);
      case _Tool.sand:
        sim.place(hit.px, hit.py, hit.pz, _radius, VoxelMaterial.sand);
      case _Tool.dirt:
        sim.place(hit.px, hit.py, hit.pz, _radius, VoxelMaterial.dirt);
      case _Tool.stone:
        sim.place(hit.px, hit.py, hit.pz, _radius, VoxelMaterial.stone);
      case _Tool.water:
        // Un chorro (no una esfera entera de agua cada 0,08 s: eso inundaba
        // todo y trababa el juego).
        sim.pour(hit.px, hit.py + 2, hit.pz, math.max(1, math.min(4, _radius ~/ 4)));
    }
  }

  void _countFrame(double dt) {
    _frames++;
    _frameTime += dt;
    _worst = math.max(_worst, dt);
    if (_frameTime >= 0.5) {
      _fps = _frames / _frameTime;
      _worstMs = _worst * 1000;
      _frames = 0;
      _frameTime = 0;
      _worst = 0;
      _hud.value = '${_fps.toStringAsFixed(0)} FPS · peor ${_worstMs.toStringAsFixed(0)} ms\n'
          'física ${_simMs.toStringAsFixed(1)} ms · celdas activas ${_sim?.pending ?? 0}\n'
          'rectángulos ${_renderer?.quads ?? 0}\n'
          '$_aim';
    }
  }

  KeyEventResult _onKey(FocusNode node, KeyEvent event) {
    if (event is! KeyDownEvent) return KeyEventResult.ignored;
    final key = event.logicalKey;
    if (key == LogicalKeyboardKey.escape) {
      _mouse.release();
      setState(() {});
      return KeyEventResult.handled;
    }
    if (key == LogicalKeyboardKey.keyL) {
      _mouse.release();
      // Abierta con `--parcela` no hay a dónde volver.
      if (Navigator.of(context).canPop()) Navigator.of(context).pop();
      return KeyEventResult.handled;
    }
    final tools = {
      LogicalKeyboardKey.digit1: _Tool.dig,
      LogicalKeyboardKey.digit2: _Tool.sand,
      LogicalKeyboardKey.digit3: _Tool.water,
      LogicalKeyboardKey.digit4: _Tool.dirt,
      LogicalKeyboardKey.digit5: _Tool.stone,
    };
    final t = tools[key];
    if (t != null) {
      setState(() => _tool = t);
      return KeyEventResult.handled;
    }
    return KeyEventResult.ignored;
  }

  @override
  Widget build(BuildContext context) {
    if (_error != null) {
      return Center(child: Text('No se pudo armar la parcela:\n$_error'));
    }
    return Focus(
      autofocus: true,
      onKeyEvent: _onKey,
      child: Stack(
        children: [
          Positioned.fill(
            child: Listener(
              onPointerDown: (e) {
                if (!_mouse.captured) {
                  _mouse.capture();
                  _armed = false;
                  setState(() {});
                }
              },
              onPointerSignal: (e) {
                if (e is PointerScrollEvent) {
                  setState(() {
                    _radius = (_radius - 2 * e.scrollDelta.dy.sign.toInt()).clamp(2, 60);
                  });
                }
              },
              child: MouseRegion(
                cursor: _mouse.captured ? SystemMouseCursors.none : MouseCursor.defer,
                child: SceneView(_scene, onTick: (_, dt) => _tick(dt)),
              ),
            ),
          ),
          // Mira al centro.
          if (_mouse.captured)
            const Center(
              child: SizedBox(
                width: 6,
                height: 6,
                child: DecoratedBox(
                  decoration: BoxDecoration(color: Colors.white70, shape: BoxShape.circle),
                ),
              ),
            ),
          Positioned(
            left: 16,
            top: 16,
            child: DecoratedBox(
              decoration: BoxDecoration(
                color: Colors.black.withValues(alpha: 0.35),
                borderRadius: BorderRadius.circular(8),
              ),
              child: Padding(
                padding: const EdgeInsets.all(10),
                child: DefaultTextStyle(
                  style: const TextStyle(color: Colors.white, fontSize: 12),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Parcela de voxels (prueba)',
                          style: TextStyle(fontWeight: FontWeight.bold)),
                      Text(_status),
                      Text('Herramienta: ${_tool.label} · radio $_radius cubitos (${(_radius * voxelSize * 100).toStringAsFixed(0)} cm)'),
                      ValueListenableBuilder(
                        valueListenable: _hud,
                        builder: (_, v, _) => Text(v),
                      ),
                      const SizedBox(height: 6),
                      const Text(
                        'Clic: capturar mouse · clic izq.: usar · clic der.: excavar\n'
                        '1 excavar · 2 arena · 3 agua · 4 tierra · 5 piedra · rueda: radio\n'
                        'WASD moverse · Espacio subir · C bajar · Shift rápido\n'
                        'Esc soltar mouse · L volver al planeta',
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

typedef _Generated = ({VoxelWorld world, double lakeLevel});

// Corre en un isolate.
_Generated _generate(int seed) {
  final g = VoxelGenerator(seed: seed);
  final world = g.build();
  return (world: world, lakeLevel: g.lakeLevel);
}
