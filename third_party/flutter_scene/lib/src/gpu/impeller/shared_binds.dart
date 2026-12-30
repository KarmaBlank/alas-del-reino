part of '_gpu.dart';

// Off with ALAS_GRUPO=0, to compare costs.
final bool _useBindingSets = io.Platform.environment['ALAS_GRUPO'] != '0';

/// Textures and constant uniforms that many draws share, bound as one group.
///
/// Flutter GPU copies the shader metadata (names and member lists) of every
/// individually bound resource into each draw, and frees all those copies
/// when the garbage collector drops the pass. A [BindingSet] borrows the
/// metadata instead, so its draws copy nothing.
class SharedBinds {
  SharedBinds(this.textureSlots, this.textures, this.samplers, this.uniforms)
    : _set = _useBindingSets
          ? gpuContext.createBindingSet(
              uniforms: uniforms,
              textures: {
                for (var i = 0; i < textures.length; i++)
                  textureSlots[i]: TextureBinding(
                    textures[i],
                    sampler: samplers[i],
                  ),
              },
            )
          : null;

  final List<UniformSlot> textureSlots;
  final List<Texture> textures;
  final List<SamplerOptions> samplers;
  final Map<UniformSlot, BufferView> uniforms;
  final BindingSet? _set;

  /// Bound since the owner last looked; a group left unused is dropped.
  bool recent = true;

  void bind(RenderPass pass) {
    recent = true;
    final set = _set;
    if (set != null) {
      pass.bindSet(set);
      return;
    }
    for (var i = 0; i < textures.length; i++) {
      pass.bindTexture(textureSlots[i], textures[i], sampler: samplers[i]);
    }
    uniforms.forEach(pass.bindUniform);
  }
}
