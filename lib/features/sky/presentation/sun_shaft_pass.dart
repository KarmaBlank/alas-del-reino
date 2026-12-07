import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as public_gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;
// Como `CloudPass`: dibuja en texturas propias de un cuarto de resolución
// con el GPU del motor directo.
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/render_pass_compat.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/frame_transients.dart'
    show rendererSubmissions, uniformTransients;
// ignore: implementation_imports
import 'package:flutter_scene/src/scene_encoder.dart' show resolvePipeline;

/// Rayos de sol entre las nubes (`docs/specs/clouds.md` §8.2.8).
///
/// Tres pasos baratos, los dos primeros a un cuarto de ancho y alto:
/// 1. `sun_shafts_mask.frag`: cuánta luz del sol deja pasar cada
///    dirección (cielo abierto menos la capa de nubes, con la misma cuenta
///    que las sombras de las nubes en el suelo).
/// 2. `sun_shafts_blur.frag`: la estira hacia el sol en pantalla.
/// 3. `sun_shafts_composite.frag`: la suma dorada a la escena.
class SunShaftPass extends CustomRenderPass {
  SunShaftPass._(this._mask, this._blur, this._composite);

  /// Carga los shaders; null si no están (sin rayos, nada más).
  static Future<SunShaftPass?> load() async {
    try {
      final library = await public_gpu.loadShaderLibraryAsync(
        await public_gpu.resolveShaderBundleKey('clouds'),
      );
      final mask = library?['SunShaftsMaskFragment'];
      final blur = library?['SunShaftsBlurFragment'];
      final composite = library?['SunShaftsCompositeFragment'];
      if (mask == null || blur == null || composite == null) return null;
      return SunShaftPass._(mask, blur, composite);
    } catch (_) {
      return null;
    }
  }

  final gpu.Shader _mask;
  final gpu.Shader _blur;
  final gpu.Shader _composite;

  /// Fracción del ancho y alto de la vista de las texturas de rayos.
  static const resolutionScale = 0.25;

  /// Bloque `ShaftInfo` de la máscara (5 vec4): capa, escalas, viento con
  /// el tiempo en w, desfase de la semilla y el sol. Lo llena
  /// `CloudRenderer`.
  final Float32List info = Float32List(5 * 4);

  /// Bloque `BlurInfo` (2 vec4): el sol y (largo, caída).
  final Float32List blurInfo = Float32List.fromList(
      [0, 1, 0, 0, 0.85, 0.965, 0, 0]);

  /// El dorado de los rayos (rgb) y su fuerza (w), y el velo blanco de
  /// estar dentro de una nube (rgb, cuánto en w). Con los dos en 0 el pase
  /// no corre.
  final Float32List composite =
      Float32List.fromList([1, 0.85, 0.6, 0, 1, 1, 1, 0]);

  bool get _hasShafts => composite[3] > 0.001;

  gpu.Texture? _maskTex, _blurTex;
  gpu.UniformSlot? _depthSlot, _camSlot, _infoSlot;
  gpu.UniformSlot? _maskSlot, _blurCamSlot, _blurInfoSlot;

  static final gpu.SamplerOptions _nearest = gpu.SamplerOptions(
    minFilter: gpu.MinMagFilter.nearest,
    magFilter: gpu.MinMagFilter.nearest,
    widthAddressMode: gpu.SamplerAddressMode.clampToEdge,
    heightAddressMode: gpu.SamplerAddressMode.clampToEdge,
  );

  static final gpu.SamplerOptions _linear = gpu.SamplerOptions(
    minFilter: gpu.MinMagFilter.linear,
    magFilter: gpu.MinMagFilter.linear,
    widthAddressMode: gpu.SamplerAddressMode.clampToEdge,
    heightAddressMode: gpu.SamplerAddressMode.clampToEdge,
  );

  static final gpu.BufferView _quad = () {
    final buffer = gpu.gpuContext.createDeviceBufferWithCopy(
      ByteData.sublistView(Float32List.fromList(<double>[
        -1, -1, 1, -1, -1, 1, //
        -1, 1, 1, -1, 1, 1, //
      ])),
    );
    return gpu.BufferView(buffer, offsetInBytes: 0, lengthInBytes: 48);
  }();

  @override
  String get name => 'sun_shafts';

  @override
  RenderStage get stage => RenderStage.afterScene;

  @override
  Set<RenderInput> get inputs => const {RenderInput.depth};

  /// Si falló al dibujar: queda apagado (los rayos nunca tumban el juego).
  bool failed = false;

  @override
  void execute(RenderPassContext context) {
    if (failed || (!_hasShafts && composite[7] <= 0.001)) return;
    try {
      _execute(context);
    } catch (e, st) {
      failed = true;
      enabled = false;
      try {
        File('rayos_error.txt').writeAsStringSync('$e\n$st');
      } catch (_) {}
    }
  }

  gpu.Texture _target(gpu.Texture? old, int w, int h) {
    if (old != null && old.width == w && old.height == h) return old;
    return gpu.gpuContext.createTexture(
      gpu.StorageMode.devicePrivate,
      w,
      h,
      format: gpu.PixelFormat.r16g16b16a16Float,
      enableRenderTargetUsage: true,
      enableShaderReadUsage: true,
    );
  }

  void _execute(RenderPassContext context) {
    final depth = context.sceneDepthLinear;
    if (depth == null) return;
    final w =
        (context.dimensions.width * resolutionScale).ceil().clamp(1, 4096);
    final h =
        (context.dimensions.height * resolutionScale).ceil().clamp(1, 4096);
    final mask = _maskTex = _target(_maskTex, w, h);
    final blur = _blurTex = _target(_blurTex, w, h);
    final camera = context.cameraInfo;
    if (!_hasShafts) {
      // Solo el velo: la textura de rayos queda en negro.
      _clear ??= _target(null, 1, 1);
      _drawClear(_clear!);
      _composite3(context, depth, _clear!);
      return;
    }

    final commandBuffer = gpu.gpuContext.createCommandBuffer();
    // 1) La máscara.
    final p1 = commandBuffer.createRenderPass(
      gpu.RenderTarget.singleColor(gpu.ColorAttachment(texture: mask)),
    );
    p1.setColorBlendEnable(false);
    p1.bindPipeline(
        resolvePipeline(baseShaderLibrary['FullscreenVertex']!, _mask));
    bindVertexBufferCompat(p1, _quad, 6);
    p1.bindTexture(_depthSlot ??= _mask.getUniformSlot('input_depth'), depth,
        sampler: _nearest);
    p1.bindUniform(_camSlot ??= _mask.getUniformSlot('PostCameraInfo'),
        uniformTransients.emplace(camera));
    p1.bindUniform(_infoSlot ??= _mask.getUniformSlot('ShaftInfo'),
        uniformTransients.emplace(ByteData.sublistView(info)));
    drawCompat(p1, 6);

    // 2) Estirarla hacia el sol.
    final p2 = commandBuffer.createRenderPass(
      gpu.RenderTarget.singleColor(gpu.ColorAttachment(texture: blur)),
    );
    p2.setColorBlendEnable(false);
    p2.bindPipeline(
        resolvePipeline(baseShaderLibrary['FullscreenVertex']!, _blur));
    bindVertexBufferCompat(p2, _quad, 6);
    p2.bindTexture(_maskSlot ??= _blur.getUniformSlot('shaft_mask'), mask,
        sampler: _linear);
    p2.bindUniform(_blurCamSlot ??= _blur.getUniformSlot('PostCameraInfo'),
        uniformTransients.emplace(camera));
    p2.bindUniform(_blurInfoSlot ??= _blur.getUniformSlot('BlurInfo'),
        uniformTransients.emplace(ByteData.sublistView(blurInfo)));
    drawCompat(p2, 6);
    rendererSubmissions.submit(commandBuffer);

    // 3) Sumarla a la escena.
    _composite3(context, depth, blur);
  }

  gpu.Texture? _clear;
  bool _cleared = false;

  /// Deja en negro la textura de 1×1 que reemplaza a los rayos.
  void _drawClear(gpu.Texture tex) {
    if (_cleared) return;
    _cleared = true;
    final commandBuffer = gpu.gpuContext.createCommandBuffer();
    final pass = commandBuffer.createRenderPass(gpu.RenderTarget.singleColor(
      gpu.ColorAttachment(texture: tex, clearValue: vm.Vector4.zero()),
    ));
    pass.setColorBlendEnable(false);
    rendererSubmissions.submit(commandBuffer);
  }

  void _composite3(
      RenderPassContext context, gpu.Texture depth, gpu.Texture shafts) {
    context.applyShader(
      _composite,
      textures: {'input_depth': depth, 'shafts': shafts},
      samplers: {'input_depth': _nearest, 'shafts': _linear},
      uniforms: {'ShaftComposite': ByteData.sublistView(composite)},
    );
  }
}
