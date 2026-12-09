import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as public_gpu;
import 'package:flutter_scene/scene.dart';
// El pase dibuja en una textura propia de media resolución: para eso usa
// el GPU del motor directo (la fachada de pases solo dibuja a resolución
// completa). Son las mismas piezas que usan los pases del propio motor.
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/render_pass_compat.dart';
// ignore: implementation_imports
import 'package:flutter_scene/src/render/frame_transients.dart'
    show rendererSubmissions, uniformTransients;
// ignore: implementation_imports
import 'package:flutter_scene/src/scene_encoder.dart' show resolvePipeline;

/// Nubes a media resolución (`docs/specs/clouds.md` §3): el rayo de
/// `shaders/clouds_raymarch.frag` corre en una textura de la mitad de
/// ancho y alto, y `clouds_composite.frag` la pega sobre la escena con un
/// reescalado que respeta los bordes (profundidad). Es el truco de los
/// juegos grandes: la cuarta parte de los píxeles, casi la misma imagen.
class CloudPass extends CustomRenderPass {
  CloudPass._(this._raymarch, this._composite);

  /// Carga los shaders; null si no están (entonces se usa el material
  /// `clouds.fmat` de siempre, a resolución completa).
  static Future<CloudPass?> load() async {
    try {
      final library = await public_gpu.loadShaderLibraryAsync(
        await public_gpu.resolveShaderBundleKey('clouds'),
      );
      final raymarch = library?['CloudsRaymarchFragment'];
      final composite = library?['CloudsCompositeFragment'];
      if (raymarch == null || composite == null) return null;
      return CloudPass._(raymarch, composite);
    } catch (_) {
      return null;
    }
  }

  final gpu.Shader _raymarch;
  final gpu.Shader _composite;

  /// Qué fracción del ancho y alto de la vista usa la textura de nubes.
  double resolutionScale = 0.5;

  /// Los parámetros del rayo, en el orden del bloque `CloudInfo`
  /// (43 vec4). Los llena `CloudRenderer`.
  final Float32List info = Float32List(_infoFloats);
  static const _infoFloats = 43 * 4;

  gpu.Texture? _half;
  gpu.UniformSlot? _depthSlot, _cameraSlot, _infoSlot;

  static final gpu.SamplerOptions _nearest = gpu.SamplerOptions(
    minFilter: gpu.MinMagFilter.nearest,
    magFilter: gpu.MinMagFilter.nearest,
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
  String get name => 'clouds_half_res';

  @override
  RenderStage get stage => RenderStage.afterScene;

  @override
  Set<RenderInput> get inputs => const {RenderInput.depth};

  /// Si el pase falló al dibujar: queda apagado para siempre y
  /// [onFailed] avisa para volver al material de siempre (las nubes nunca
  /// deben tumbar el juego).
  bool failed = false;
  void Function()? onFailed;

  @override
  void execute(RenderPassContext context) {
    if (failed) return;
    try {
      _execute(context);
    } catch (e, st) {
      failed = true;
      enabled = false;
      try {
        File('nubes_error.txt').writeAsStringSync('$e\n$st');
      } catch (_) {}
      onFailed?.call();
    }
  }

  void _execute(RenderPassContext context) {
    final depth = context.sceneDepthLinear;
    if (depth == null) return;
    final w = (context.dimensions.width * resolutionScale).ceil().clamp(1, 8192);
    final h =
        (context.dimensions.height * resolutionScale).ceil().clamp(1, 8192);
    var half = _half;
    if (half == null || half.width != w || half.height != h) {
      half = _half = gpu.gpuContext.createTexture(
        gpu.StorageMode.devicePrivate,
        w,
        h,
        format: gpu.PixelFormat.r16g16b16a16Float,
        enableRenderTargetUsage: true,
        enableShaderReadUsage: true,
      );
    }
    final camera = context.cameraInfo;

    // 1) El rayo, a media resolución.
    final commandBuffer = gpu.gpuContext.createCommandBuffer();
    final pass = commandBuffer.createRenderPass(
      gpu.RenderTarget.singleColor(gpu.ColorAttachment(texture: half)),
    );
    pass.setColorBlendEnable(false);
    pass.bindPipeline(resolvePipeline(
        baseShaderLibrary['FullscreenVertex']!, _raymarch));
    bindVertexBufferCompat(pass, _quad, 6);
    pass.bindTexture(_depthSlot ??= _raymarch.getUniformSlot('input_depth'),
        depth,
        sampler: _nearest);
    pass.bindUniform(_cameraSlot ??= _raymarch.getUniformSlot('PostCameraInfo'),
        uniformTransients.emplace(camera));
    pass.bindUniform(_infoSlot ??= _raymarch.getUniformSlot('CloudInfo'),
        uniformTransients.emplace(ByteData.sublistView(info)));
    drawCompat(pass, 6);
    rendererSubmissions.submit(commandBuffer);

    // 2) Pegarlas sobre la escena.
    context.applyShader(
      _composite,
      textures: {'input_depth': depth, 'cloud_color': half},
      samplers: {'input_depth': _nearest, 'cloud_color': _nearest},
      uniforms: {
        'CompositeInfo': ByteData.sublistView(
            Float32List.fromList([w * 1.0, h * 1.0, 1 / w, 1 / h])),
      },
    );
  }
}
